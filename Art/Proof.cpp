// NOCTURNE offline turntable renderer. Build on Linux with Embree 4 and zlib.
// Reads camera and instance transforms from Blender and the exact binary used in-game.
// No post-composited equipment or artwork. All display units except the geometry are linear.
#include <cstdint>
#include <cmath>
#include <vector>
#include <array>
#include <string>
#include <cstring>
#include <algorithm>
#include <iostream>
#include <fstream>
#include <unordered_map>
#include <stdexcept>
#include <zlib.h>
#include <arpa/inet.h>
using namespace std;
struct Vec {
 float x=0,y=0,z=0;
 Vec operator+(Vec a)const{return {x+a.x,y+a.y,z+a.z};}
 Vec operator-(Vec a)const{return {x-a.x,y-a.y,z-a.z};}
 Vec operator*(Vec a)const{return {x*a.x,y*a.y,z*a.z};}
 Vec operator*(float f)const{return {x*f,y*f,z*f};}
 float dot(Vec a)const{return x*a.x+y*a.y+z*a.z;}
 Vec cross(Vec a)const{return {y*a.z-z*a.y,z*a.x-x*a.z,x*a.y-y*a.x};}
 float len2()const{return dot(*this);}
 Vec unit()const{return *this*(1.f/sqrtf(max(1.e-24f,len2())));}
};
using u32=uint32_t;
using byte8=unsigned char;
constexpr Vec white{1,1,1},black{0,0,0};
float sat(float v){return min(1.f,max(0.f,v));}
float sq(float a){return a*a;}
float fifth(float a){return sq(sq(a))*a;}
Vec lerp(Vec a,Vec b,float t){return a+(b-a)*t;}
struct Xf {
 Vec a,b,c,pos;
 void load(istream &f){f>>a.x>>b.x>>c.x>>pos.x>>a.y>>b.y>>c.y>>pos.y>>a.z>>b.z>>c.z>>pos.z;}
 Vec dir(Vec v)const{return a*v.x+b*v.y+c*v.z;}
 Vec nrm(Vec v)const{return dir({v.x/a.len2(),v.y/b.len2(),v.z/c.len2()}).unit();}
};
// Narrow C ABI for the triangle-only, one-level Embree scene. No instancing.
struct alignas(16) Ray { Vec o;float near; Vec d;float time=0;float far=20;u32 mask=~0u,id=0,flags=0;};
struct alignas(16) RayHit {Ray r;Vec ng;float u,v;u32 face,geo=~0u;u32 spare[64]={};};
extern "C" {
void* rtcNewDevice(const char*); void* rtcNewScene(void*); void* rtcNewGeometry(void*,u32);
void* rtcSetNewGeometryBuffer(void*,u32,u32,u32,size_t,size_t);
void rtcCommitGeometry(void*); u32 rtcAttachGeometry(void*,void*);
void rtcReleaseGeometry(void*); void rtcReleaseDevice(void*); void rtcReleaseScene(void*);
void rtcCommitScene(void*);void rtcIntersect1(void*,RayHit*,void*);void rtcOccluded1(void*,Ray*,void*);
int rtcGetDeviceError(void*);
}
void *dev,*scene;
struct Vertex {Vec p,n;float u,v;};
struct Face {u32 a,b,c;};
struct Model {vector<Vertex> v;vector<Face> f;};
unordered_map<string,Model> models;
vector<Vertex> vertices;
vector<Face> faces;
struct Tex {
 vector<byte8> pixels;
 void read(string s){
  ifstream f("Assets/noc-"+s+".tga",ios::binary);
  pixels.resize(4096*4096*4);f.seekg(18);
  if(!f.read((char*)pixels.data(),pixels.size()))throw runtime_error(s);
 }
 Vec get(int index)const {
  const byte8 *p=&pixels[4*index];return {p[2]/255.f,p[1]/255.f,p[0]/255.f};
 }
 Vec sample(int x,int y,float a,float b)const{
  int i=x+4096*y;
  return lerp(lerp(get(i),get(i+1),a),lerp(get(i+4096),get(i+4097),a),b);
 }
};
Tex base,bump,finish;
void asset(){
 ifstream f("Assets/nocturne.geo",ios::binary);u32 magic,n;
 auto read=[&](void*p,size_t count){if(!f.read((char*)p,count))throw runtime_error("truncated geo");};
 read(&magic,4);read(&n,4);if(magic!=0x34434f4e||(n!=28&&n!=29))throw runtime_error("geometry version");
 for(u32 j=0;j<n;j++){
  char key[13]={};u32 v,t;
  read(key,12);read(&v,4);read(&t,4);
  if(v>(string(key)=="chest"?305000:115000)||t>(string(key)=="chest"?1125000:450000)||t%3)throw runtime_error("bad index count");
  auto&m=models[key];m.v.resize(v);m.f.resize(t/3);read(m.v.data(),v*32);read(m.f.data(),t*4);
  for(auto a:m.f)if(max({a.a,a.b,a.c})>=v)throw runtime_error("bad indices");
 }
 base.read("albedo");bump.read("normal");finish.read("finish");
}
int w,h; float width;
Xf cam;
bool flat,stageNight,hasFloor;
string tag;
void stage(const char* file){
 ifstream in(file);
 if(!(in>>w>>h>>width>>tag))throw runtime_error("missing camera");
 if(h>w)width*=float(w)/h;
 flat=tag=="sheet";stageNight=tag=="patrol";
 hasFloor=tag=="suit"||stageNight||tag=="clothes";
 cam.load(in);string key;
 while(in>>key){
  Xf x;x.load(in);if(!in)throw runtime_error("bad pose");
  auto&m=models.at(key);u32 n=vertices.size();
  for(auto a:m.v)vertices.push_back({x.dir(a.p)+x.pos,x.nrm(a.n),a.u,a.v});
  for(auto t:m.f)faces.push_back({n+t.a,n+t.b,n+t.c});
 }
 dev=rtcNewDevice("threads=7");scene=rtcNewScene(dev);auto g=rtcNewGeometry(dev,0);
 auto p=(Vec*)rtcSetNewGeometryBuffer(g,1,0,0x9003,12,vertices.size());
 auto t=(Face*)rtcSetNewGeometryBuffer(g,0,0,0x5003,12,faces.size());
 if(!p||!t||rtcGetDeviceError(dev))throw runtime_error("geometry allocation");
 for(size_t j=0;j<vertices.size();j++)p[j]=vertices[j].p;
 copy(faces.begin(),faces.end(),t);rtcCommitGeometry(g);rtcAttachGeometry(scene,g);rtcReleaseGeometry(g);rtcCommitScene(scene);
 if(rtcGetDeviceError(dev))throw runtime_error("Embree build");
 cerr<<vertices.size()<<" transformed vertices, "<<faces.size()<<" triangles"<<endl;
}
u32 mixbits(u32 x){x^=x>>16;x*=0x7feb352du;x^=x>>15;x*=0x846ca68bu;return x^(x>>16);}
float noise(u32 x){return (mixbits(x)>>8)*5.96046448e-8f;}
float fract(float a){return a-floorf(a);}
Vec hemisphere(Vec n,Vec tangent,Vec binorm,float u,float v){
 float a=v*6.28318531f;return n*sqrtf(1-u)+(tangent*cosf(a)+binorm*sinf(a))*sqrtf(u);
}
bool clear(Vec p,Vec d,float dist){
 Ray r{p,.000065f,d,0,dist};rtcOccluded1(scene,&r,nullptr);return r.far>0.f;
}
struct Lobe {Vec d,c;float strength,spread;};
vector<Lobe> lights;
void rig(){
 lights={
  {{-.67f,.72f,.81f},{1,.962f,.92f},.47f,.44f},
  {{.68f,.42f,1},{.96f,.96f,1},.24f,.45f},
  {{-.92f,.62f,-.58f},{1,.90f,.83f},1.75f,.234f},
  {{.94f,.38f,-.71f},{1,.96f,.93f},.86f,.21f},
  {{-.95f,-.16f,.12f},{1,.96f,.95f},.24f,.25f},
  {{.13f,1,-.05f},{1,.91f,.86f},.51f,.54f}};
 for(auto &l:lights){l.d=l.d.unit();if(stageNight){l.strength*=l.d.z<0?1.42f:.55f;l.c=l.d.x<0?Vec{1,.72f,.44f}:Vec{.65f,.83f,1};}}
}
#ifdef FILM
struct Factors{float ao,shadow[6];};
vector<Factors> approx;
float accent=1, keypower=1;
void bake(){
 approx.resize(vertices.size());
 #pragma omp parallel for schedule(dynamic,256)
 for(int i=0;i<int(vertices.size());i++){
  auto &factor=approx[i];auto &v=vertices[i];Vec n=v.n.unit();
  Vec tx=(fabs(n.y)>.9f?Vec{1,0,0}:Vec{0,1,0}).cross(n).unit();
  Vec ty=n.cross(tx),p=v.p+n*.00012f;
  u32 seed=mixbits(i);float ru=noise(seed),rv=noise(seed+13);
  for(int j=0;j<12;j++){
   auto d=hemisphere(n,tx,ty,fract(ru+j*.75487766f),fract(rv+j*.56984029f));
   if(clear(p,d,.092f))factor.ao+=1/12.f;
  }
  for(int j=0;j<6;j++){
   auto &lamp=lights[j];float value=0;
   if(n.dot(lamp.d)>-.19f)for(int k=0;k<4;k++){
    float q=k+j*17.f;
    Vec shift{fract(ru+q*.7548776f)-.5f,fract(rv+q*.5698403f)-.5f,fract(ru+rv+q*.41357f)-.5f};
    if(clear(p,(lamp.d+shift*(lamp.spread*1.63f)).unit(),.68f))value+=.25f;
   }
   factor.shadow[j]=.06f+.94f*value;
  }
 }
}
#endif
Vec surface(RayHit& hit,u32 seed,int sample,int rays){
 auto tr=faces[hit.face];auto &a=vertices[tr.a],&b=vertices[tr.b],&c=vertices[tr.c];
 float i=hit.u,j=hit.v,k=1-i-j;
 Vec pos=hit.r.o+hit.r.d*hit.r.far,v=hit.r.d*-1;
 Vec n=(a.n*k+b.n*i+c.n*j).unit(),ng=hit.ng.unit();
 if(ng.dot(v)<0)ng=ng*-1;
 if(n.dot(ng)<0)n=n*-1;
 Vec source=pos+ng*.00009f;
 float sx=clamp(4096*(a.u*k+b.u*i+c.u*j)-.5f,0.f,4094.99f),sy=clamp(4096*(a.v*k+b.v*i+c.v*j)-.5f,0.f,4094.99f);
 int x=int(sx),y=int(sy),id=x/1024+4*(y/1024);
 Vec color=base.sample(x,y,sx-x,sy-y),normal=bump.sample(x,y,sx-x,sy-y);
 color=color*color;
 const auto *pix=&finish.pixels[(x+4096*y)*4];
 color=color*(.38f+.62f*(pix[1]/255.f));
 float metal=pix[2]/255.f,roughness=1-pix[3]/255.f;
 Vec e=b.p-a.p,f=c.p-a.p;
 float signUV=((b.u-a.u)*(c.v-a.v)-(b.v-a.v)*(c.u-a.u))>0?1:-1;
 Vec tangent=(e*(c.v-a.v)-f*(b.v-a.v))*signUV;
 tangent=(tangent-n*tangent.dot(n)).unit();
 Vec bitan=n.cross(tangent);
 if(bitan.dot((f*(b.u-a.u)-e*(c.u-a.u))*signUV)<0)bitan=bitan*-1;
 Vec norm=(n+(tangent*(normal.x-.5f)+bitan*(normal.y-.5f))*1.36f).unit();
 float ao=0;
 const float ru=noise(seed),rv=noise(seed+113);
#ifdef FILM
 auto &a1=approx[tr.a], &b1=approx[tr.b], &c1=approx[tr.c];
 ao=a1.ao*k+b1.ao*i+c1.ao*j;
#else
 for(int l=0;l<rays;l++){
  float t=sample*rays+l;
  Vec d=hemisphere(n,tangent,bitan,fract(ru+t*.75487766f),fract(rv+t*.56984029f));
  if(clear(source,d,.084f))ao++;
 }
 ao=ao/rays;
#endif
 float nv=sat(norm.dot(v));
 float edge=fifth(1-nv);
 Vec f0=lerp(white*.035f,color,metal);
 Vec out=color*(.031f+.222f*ao);
 
 for(unsigned l=0;l<lights.size();l++){
  auto &lamp=lights[l];Vec d=lamp.d;
  float nl=norm.dot(d);
  if(nl<-.28f)continue;
  Vec half=(d+v).unit();
  float nh=sat(norm.dot(half)),vh=sat(v.dot(half));
  Vec fres=lerp(f0,white,fifth(1-vh));
  float alpha2=sq(roughness*roughness)+sq(lamp.spread*.45f);
  float ggx=.25f*alpha2/max(.00007f,sq(1+(alpha2-1)*nh*nh));
  float vi=sq(roughness+1)*.125f;
  float geometry=sat(nl+.07f)/((nv*(1-vi)+vi)*(sat(nl)*(1-vi)+vi));
  Vec value=(color*((1-.48f*metal)*sat(nl)) + fres*(ggx*geometry*.92f))*lamp.c;
  if(value.len2()<.0000008f)continue;
#ifdef FILM
  float shadow=(a1.shadow[l]*k+b1.shadow[l]*i+c1.shadow[l]*j)*(l==2?accent:keypower);
#else
  float t=sample+l*17.f;
  Vec shift{fract(ru+t*.7548776f)-.5f,fract(rv+t*.5698403f)-.5f,fract(ru+rv+t*.41357f)-.5f};
  float shadow=clear(source,(d+shift*(lamp.spread*1.63f)).unit(),.68f)?1.f:.06f;
#endif
  out=out+value*(lamp.strength*shadow);

 }
 out=out*(.31f+.69f*ao);
 out=out+white*((edge*.065f+sq(1-nv)*.020f)*ao*(.27f+.95f*metal));
 // Softbox edge returns from behind, plus a long overhead strip.
 float backlit=sq(sat(-norm.x*.91f+.40f*norm.y-.17f*norm.z));
 float studio=sat(.032f*norm.x+.84f*norm.y+.5f*norm.z);
 Vec strip{1,.93f,.87f};
 // Strip reflectors along the vertical dihedral and an overhead silk.
 // Integrate an elliptical lobe about the reflection axis.
 Vec refl=norm*(2*nv)-v;
 auto panel=[&](Vec axis,float width,float height){
  Vec center=axis.unit(), side=center.cross({0,1,0}).unit(),yaxis=side.cross(center);
  float q=refl.dot(center);
  if(q<=0)return 0.f;
  return expf(-(sq(refl.dot(side)/width)+sq(refl.dot(yaxis)/height)))*min(1.f,q*2.7f);
 };
 float gloss=sat(1.f-roughness);
 float isCloth=(id==4||id==5||id==10||id==11||id==13)?.39f:id==15?.57f:1.f;
 float p1=panel({-.94f,.22f,-.89f},.16f+.33f*roughness,.60f);
 float p2=panel({.89f,.35f,-.54f},.11f+.27f*roughness,.52f);
 float p3=panel({-.28f,.95f,.30f},.57f,.23f+.14f*roughness);
 float p4=panel({-.81f,.81f,.32f},.33f,.44f);
 float p5=panel({-.075f,.76f,-1.15f},.82f,.16f+.3f*roughness);
 float fr=sat(.092f+.80f*sq(1-nv)+.17f*metal+.06f*gloss);
 float reflected=fr*isCloth*sq(ao)*(.65f*p1+.35f*p2+.37f*p3+.17f*p4+.45f*p5);
 out=out+strip*(reflected*(.50f+gloss));
 out=out+color*(.34f*ao*sat(-norm.x)*sat(norm.y+.8f));
 if(id==2)out=out+color*.13f;
 
 out=out+strip*(ao*(.080f*backlit*sq(1-nv)+.22f*backlit*edge+.010f*sq(sq(studio))));
 if(id==8)out=out*.285f+color*.53f;
 if(id==6)out=out*.76f;
 if(id==0||id==1||id==12)out=out*.86f;
 out=out*Vec{.965f,.948f,.937f};
 if(id==7)out=out+color*.23f;
 if(stageNight)out=out*.82f;
 return out;
}
Vec background(Vec o,Vec d,float u,float v,u32 seed,int sample,int rays){
 float shade=flat?.502f:.559f-.135f*(1.02f*u*u+1.12f*v*v)-.019f*v;
 if(stageNight)shade*=.58f;
 Vec bg{shade*1.04f,shade*.985f,shade*.995f};
 if(hasFloor&&d.y<0){
  Vec p=o+d*((-1.3472f-o.y)/d.y);
  if(p.z>-1.45f){
   float t=sat((p.z+1.45f)*.735f);t=t*t*(3-2*t);
   float vis=0;
   float ru=noise(seed+98),rv=noise(seed+267);
   for(int l=0;l<rays;l++){
    float q=sample*rays+l;
    Vec a=hemisphere({0,1,0},{1,0,0},{0,0,1},fract(ru+q*.75487766f),fract(rv+q*.56984029f));
    if(!clear(p,a,.56f))vis+=1.f;
    if(!clear(p,a,.152f))vis+=.72f;
    if(!clear(p,(Vec{-.62f,.72f,.60f}+a*.68f).unit(),.53f))vis+=.34f;
   }
   float floor=sat(1.f-1.10f*vis/(1.72f*rays));
   float grain=noise(int(p.x*407)*70571u+int(p.z*432))*.044f+noise(seed)*.035f-.039f;
   float val=(.586f+grain*1.03f-.087f*u*u)*(stageNight?.61f:1)*floor;
   bg=lerp(bg,{val*1.042f,val,val*1.006f},t);
  }
 }
 return bg*bg;
}
void png(string file,const vector<byte8>&data){
 ofstream out(file,ios::binary);out.write("\x89PNG\r\n\x1a\n",8);
 auto chunk=[&](string type,const byte8*p,int n){
  u32 len=htonl(n);out.write((char*)&len,4);out.write(type.data(),4);
  u32 crc=crc32(0,(const byte8*)type.data(),4);
  if(n){out.write((char*)p,n);crc=crc32(crc,p,n);}
  crc=htonl(crc);out.write((char*)&crc,4);
 };
 byte8 head[13]={0,0,0,0,0,0,0,0,8,2,0,0,0};
 if(tag=="atlas")head[9]=6;
 u32 a=htonl(w),b=htonl(h);memcpy(head,&a,4);memcpy(head+4,&b,4);chunk("IHDR",head,13);
 uLongf n=compressBound(data.size());vector<byte8> d(n);
 if(compress2(d.data(),&n,data.data(),data.size(),5)!=Z_OK)throw runtime_error("zlib");
 chunk("IDAT",d.data(),n);chunk("IEND",nullptr,0);
 if(!out)throw runtime_error("PNG write");
}
#ifndef FILM
int main(int argc,char**argv){
 if(argc<4){cerr<<"proof scene.stage output.png samples [occlusion rays] [width]\n";return 1;}
 asset();stage(argv[1]);rig();
 int samples=clamp(atoi(argv[3]),1,512),rays=argc>4?clamp(atoi(argv[4]),1,48):3;
 if(argc>5){int k=atoi(argv[5]);h=lround(h*double(k)/w);w=k;}
 if(w<=0||h<=0||w>8192||h>8192)throw runtime_error("resolution");
 bool atlas=tag=="atlas";int stride=atlas?4:3;vector<byte8>pixels((stride*w+1)*h,0);
 #pragma omp parallel for schedule(dynamic,4)
 for(int y=0;y<h;y++)for(int x=0;x<w;x++){
  u32 seed=mixbits(y*w+x);Vec pixel;int covered=0;float du=noise(seed+3),dv=noise(seed+7);
  for(int s=0;s<samples;s++){
   float dx=fract(du+s*.754877667f),dy=fract(dv+s*.56984029f);
   float u=(x+dx)/w-.5f,v=.5f-(y+dy)/h;
   RayHit hit;hit.r=Ray{cam.pos+cam.a*(u*width)+cam.b*(v*width*h/w),.001f,cam.c*-1};
   rtcIntersect1(scene,&hit,nullptr);
   if(atlas&&hit.geo==~0u)continue;
   covered++;
   Vec result=hit.geo!=~0u?surface(hit,seed,s,rays):background(hit.r.o,hit.r.d,u*2,v*2,seed,s,rays);
   pixel=pixel+result;
  }
  auto encode=[&](float v)->byte8{
   v=sqrtf(max(0.f,v/max(1,covered)));if(v>.68f)v=.68f+.32f*(1.f-expf(-3.125f*(v-.68f)));
   return lround(sat(v)*255);
  };
  auto p=&pixels[y*(stride*w+1)+1+stride*x];
  if(atlas){
   p[3]=lround(255.f*covered/samples);
   pixel=pixel*1.52f;
  }p[0]=encode(pixel.x);p[1]=encode(pixel.y);p[2]=encode(pixel.z);
 }
 png(argv[2],pixels);rtcReleaseScene(scene);rtcReleaseDevice(dev);
}
#endif

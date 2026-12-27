// Animated camera pass over the very same mesh buffers. Run from the source directory.
#define FILM
#include "Proof.cpp"
#include <chrono>
struct Lens{
 Vec focus;float yaw,pitch,span,bias;
};
struct Shot{int first,last; Lens a,b;};
const Shot sequence[]={
 {0,19,{{-.245,.038,.158}, 24, 8,.256, .01},{{-.235,.025,.165}, 12, 9,.275, .02}},
 {19,38,{{-.466,-.106,.108},-47,5,.416,-.03},{{-.461,-.067,.109},-37,6,.45, -.02}},
 {38,64,{{-.580,.323,.151},-45, 0,.27,-.01},{{-.555,.313,.144},-28, 2,.32,.02}},
 {64,121,{{-.521,.312,.077},-15, 3,.737,-.02},{{-.483,.274,.03},10,6,.96, .07}},
 {121,171,{{-.243,-.384,.181}, 28,-9,.45, .05},{{-.245,-.251,.182},-5, 4,.51, .0}},
 {171,218,{{ .480,.040,.011},-15, 4,1.18, -.03},{{.461,-.129,.032},14,-3,1.55, .02}},
 {218,282,{{-.514,.318,.098},-53,-6,.493, .03},{{-.510,.313,.072},-16,-1,.621, .05}},
 {282,384,{{-.452,.076,.05},17,3,1.94,.188},{{-.447,.044,.058},-5,-3,2.4,.202}}
};
int main(int argc,char**argv){
 if(argc<6)return 1;
 int frames=atoi(argv[2]),last=atoi(argv[3]),step=atoi(argv[4]);
 asset();stage(argv[1]);rig();
 w=atoi(argv[5]);h=w*9/16;
 int aa=argc>6?atoi(argv[6]):1;
 if(w<160||w>4096||step<=0||frames<0||last>384||aa<1||aa>8)return 1;
 auto then=chrono::steady_clock::now();
 lights[2].c={1,.52f,.20f};lights[2].strength*=2;
 lights[3].c={.44f,.77f,1}; lights[3].strength*=1.24f;
 lights[1].c={.66f,.84f,1};
 lights[4].c={1,.72f,.55f};lights[4].strength*=2;
 bake();cerr<<"Visibility baked"<<endl;
 vector<byte8> pixels(w*h*3);
 for(int frame=frames;frame<last;frame+=step){
  auto &shot=*find_if(begin(sequence),end(sequence),[&](Shot q){return q.first<=frame && frame<q.last;});
  auto &a=shot.a,&b=shot.b;
  float t=(frame-shot.first+.5f)/(shot.last-shot.first);
  float e=t*.38f+.62f*t*t*(3-2*t);
  auto blend=[&](float x,float y){return x+e*(y-x);};
  float yaw=blend(a.yaw,b.yaw)*.017453293f,pitch=blend(a.pitch,b.pitch)*.017453293f;
  float span=blend(a.span,b.span);
  Vec focus=lerp(a.focus,b.focus,e);
  Vec dir=Vec{sinf(yaw)*cosf(pitch),sinf(pitch),cosf(yaw)*cosf(pitch)}.unit(),right=Vec{0,1,0}.cross(dir).unit(),up=dir.cross(right);
  float dist=span*2.35f;
  if(frame>=171&&frame<218)focus.x+=4;
  Vec origin=focus+dir*dist;
  float shift=blend(a.bias,b.bias);
  accent=.6f+1.5f*sq(cosf(t*2.6f+.3f));
  keypower=.87f+.30f*sinf(t*3.f);
  float fade=sat((384-frame)/18.f)*sat((frame+2)/7.f);
  #pragma omp parallel for schedule(dynamic,8)
  for(int y=0;y<h;y++)for(int x=0;x<w;x++){
   u32 seed=mixbits(y*w+x);Vec pixel;
   float u=(x+.5f)/w-.5f, v=.5f-(y+.5f)/h;
   if(fabs(v)<.397f) {
    for(int s=0;s<aa;s++){
     float du=aa==1?0:fract(.25f+.5f*s)-.5f,dv=aa==1?0:fract(.25f+.7548776f*s)-.5f;
     Vec vector=(right*((u-shift+du/w)*span)+up*((v+dv/h)*span*h/w)-dir*dist).unit();
     RayHit hit;hit.r=Ray{origin,.0005f,vector};
     rtcIntersect1(scene,&hit,nullptr);
     Vec c;
     if(hit.geo!=~0u){
      c=surface(hit,seed,s,1)*Vec{1.07f,1.09f,1.14f};
      float glow=sq(sat((hit.r.far-dist)*1.8f/span));
      c=c+Vec{.014,.027,.035}*glow;
     } else {
      float wash=expf(-4.2f*(sq(u-shift-.04f)+sq(v-.08f)));
      c=Vec{.009,.019,.027}*(wash*1.8f)+Vec{.11,.05,.016}*expf(-10.f*(sq(u-shift+.31f)+sq(v-.03f)));
     }
     pixel=pixel+c;
    }
    float grain=(noise(seed+frame*35557)-.5f)*.018f;
    float window=1-.55f*sat(2.4f*(u*u+v*v));
    if(frame>=282)window*=.11f+.89f*sat((u+.12f)*4.3f);
    auto enc=[&](float val){
     float f=sqrtf(max(0.f,val/aa));
     if(f>.66f)f=.66f+.34f*(1.f-expf(-(f-.66f)*2.94f));
     return byte8(lroundf(255*sat((f*window+grain)*fade)));
    };
    auto p=&pixels[(y*w+x)*3];p[0]=enc(pixel.x);p[1]=enc(pixel.y);p[2]=enc(pixel.z);
   }
  }
  if(fwrite(pixels.data(),1,pixels.size(),stdout)!=pixels.size())return 2;
  if(frame%12==0||step>1)cerr<<frame<<" "<<chrono::duration<double>(chrono::steady_clock::now()-then).count()<<"s"<<endl;
 }
 rtcReleaseScene(scene);rtcReleaseDevice(dev);
}

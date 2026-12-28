"""Portable NOCTURNE 0.4 asset tests. Run using Python 3.10+ without extra packages."""
from pathlib import Path
import math, struct, wave, re
root=Path(__file__).resolve().parents[1]
assets=root/'Assets'
def marks():
    """Match external surfaces to FinishWear, in local mm as passed to Pin."""
    text=(root/'Client/Condition.cs').read_text(encoding="utf-8").split('switch (label)')[1]
    result={}
    for k,sub in re.findall(r'case "([a-z]+)":(.*?)break;',text,re.S):
        for j,call in enumerate(re.findall(r'\bPin\((.*?)\);',sub,re.S)):
            name=('pauldron','brace','tasset','greave')[j] if k=='guard' else k
            row=[float(x.strip().rstrip('f')) for x in call.split(',')[1:]]
            result.setdefault(name,[]).append((row[:3],row[3:6] or [0.,0.,1.]))
    assert sum(map(len,result.values()))==18
    return result
anchors=marks()
def check_anchor(label,points,indices,position,normal):
    # Intersect a projection through the anchor from the outside.
    axis=max(range(3),key=lambda j:abs(normal[j]))
    direction=1 if normal[axis]>0 else -1
    i,j=(axis+1)%3,(axis+2)%3
    x,y=position[i]/1000,position[j]/1000
    hit=-math.inf
    for t in range(0,len(indices),3):
        a,b,c=(points[k] for k in indices[t:t+3])
        if not (min(a[i],b[i],c[i])<=x<=max(a[i],b[i],c[i]) and min(a[j],b[j],c[j])<=y<=max(a[j],b[j],c[j])):continue
        u,v,w,z=b[i]-a[i],b[j]-a[j],c[i]-a[i],c[j]-a[j]
        d=u*z-v*w
        if abs(d)<1e-16:continue
        p=((x-a[i])*z-(y-a[j])*w)/d
        q=(u*(y-a[j])-v*(x-a[i]))/d
        if p>=-1e-6 and q>=-1e-6 and p+q<=1.000001:
            height=a[axis]+p*(b[axis]-a[axis])+q*(c[axis]-a[axis])
            hit=max(hit,1000*direction*height)
    assert abs(position[axis]*direction-hit)<.02,(label,position,hit)
    assert .995<sum(k*k for k in normal)<1.005

with (assets/'nocturne.geo').open('rb') as mesh:
    def unpack(fmt):
        fmt='<'+fmt
        return struct.unpack(fmt,mesh.read(struct.calcsize(fmt)))
    assert unpack("II")== (0x34434f4e,29)
    counts={}
    names=set()
    faces=0
    vertices=0
    labels=['helmet', 'quad', 'jacket', 'chest', 'rig', 'pack', 'waist', 'hip', 'sleeve', 'pauldron', 'cuff', 'brace', 'thigh', 'tasset', 'shin', 'greave', 'hard', 'soft', 'scuff', 'impact', 'boot', 'glove', 'proximal', 'middle', 'tip', 'thumbbase', 'thumbmid', 'thumbtip', 'plaincap']
    loader=(root/'Client/Geometry.cs').read_text()
    assert re.findall('"([a-z]+)"',next(x for x in loader.splitlines() if 'string[] labels =' in x))==labels
    for expected in labels:
        name,n,m=unpack("12sII")
        name=name.rstrip(b'\0').decode()
        assert name==expected and name not in names and 3<=n<=(305000 if name=="chest" else 115000) and m%3==0 and 3<=m<=(1125000 if name=="chest" else 450000)
        names.add(name)
        counts[name]=n
        pts=[];uv=[]
        for v in range(n):
            xyz=unpack("8f")
            assert all(math.isfinite(x) for x in xyz)
            assert sum(x*x for x in xyz[:3])<4
            assert .95<sum(x*x for x in xyz[3:6])<1.05
            if name=='chest' and .478<xyz[-1]<.497:
                assert .0849<=xyz[-2]<=.1651 and .4792<=xyz[-1]<=.4963
            elif name=='chest' and .25<xyz[-2]<.50 and .25<xyz[-1]<.273:
                # The only low-V exception in tile 5 is the three thread swatches.
                assert .018 < 4*xyz[-1]-1 < .080
                assert min(abs(4*xyz[-2]-1-c) for c in (.176,.500,.824))<.126
            else:
                assert all(.023 < v%0.25 < .227 for v in xyz[-2:])
            uv.append(xyz[6:])
            pts.append(xyz[:3])
        if name in ('plaincap','pauldron'):
            gold=sum(int(u*4)+4*int(v*4)==7 for u,v in uv)
            assert (name=='pauldron') == (gold>0)
            if name=='pauldron':
                reference_cap=set(p for p,(u,v) in zip(pts,uv) if int(u*4)+4*int(v*4)!=7)
                wear=list(anchors[name])
            else:
                assert reference_cap==set(pts)
        indices=unpack(str(m)+'I')
        assert max(indices)<n and min(indices)>=0
        assert all(len({pts[u] for u in indices[t:t+3]})==3 for t in range(0,m,3))
        for t in range(0,m,3):
            (x,y),(a,b),(c,d)=[uv[j] for j in indices[t:t+3]]
            assert abs((a-x)*(d-y)-(c-x)*(b-y))>=1e-15
            assert int(4*x)==int(4*a)==int(4*c) and int(4*y)==int(4*b)==int(4*d)
        if name=='plaincap':
            for pos,norm in wear:check_anchor(name,pts,indices,pos,norm)
            print('Pauldron pair registered. Sole insignia on positive X, same wear anchor on both sides.')
        for pos,norm in anchors.pop(name,()):check_anchor(name,pts,indices,pos,norm)
        faces+=m//3
        vertices+=n
    assert mesh.read()==b'' and names==set(labels)
code=(root/'Client/HandMesh.cs').read_text(encoding="utf-8")
segments=re.findall('"([a-z]+)"',code.split('string[] segments =')[1].split('};')[0])
assert segments==['glove','thumbbase','thumbmid','thumbtip']+['proximal','middle','tip']*4
handcount=sum(counts[name] for name in segments)
assert handcount<65535 and handcount>0
print("Single animated glove,",len(segments),"joints,",handcount,"vertices. 16-bit indices OK.")
assert not anchors
print('All 18 local wear markers match exterior mesh surfaces within 0.02 mm')
print(len(names),"meshes,",vertices,"vertices,",faces,"triangles")
for key in ('albedo','normal','finish'):
    data=(assets/('noc-'+key+'.tga')).read_bytes()
    assert len(data)==67108882 and data[:3]==bytes([0,0,2]) and struct.unpack('<HHBB',data[12:18])==(4096,4096,32,8)
    if key=='normal':
        assert min(data[18::4])>190 and set(data[21::4])=={255}
        assert len(set(data[19::4]))>80 and len(set(data[20::4]))>80
    elif key=='finish':
        assert min(data[20::4])==0 and max(data[20::4])>=200 and len(set(data[21::4]))>=95
    else:
        assert len(set(data[20::4]))>100 and set(data[21::4])=={255}
print('16 material zones, UV projection, tangent determinants, 4096x4096 colour / normals / metallic-smoothness OK')
png=(assets/'NOC.png').read_bytes()
assert png[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>IIBB',png[16:26])==(1536,1152,8,6)
print("RGBA atlas 1536x1152. See IconTests for all 12 sprites, wear states and slot layout.")
def pcm(name):
    with wave.open(str(assets/name)) as f:
        assert (f.getframerate(),f.getsampwidth(),f.getnchannels())==(24000,2,1)
        n=f.getnframes()
        data=struct.unpack('<'+str(n)+'h',f.readframes(n))
        assert 1000<max(map(abs,data))<32767
        return data
a,b=pcm('noc-alert.wav'),pcm('noc-pa.wav')
hot=[max(map(abs,a[i:i+240]))>800 for i in range(0,len(a),240)]
assert sum(x and not y for x,y in zip(hot,[False]+hot))==3
length=(len(a)+round(.16*24000)+len(b))/24000
assert 11.588<length<11.590 and 12-length>.4
print(f"PA 3 tones + 160 ms gap + RU voice, {length:.4f} s, {12-length:.4f} s headroom")

tag=(assets/'black-clearance.png').read_bytes()
assert tag[:8]==b'\x89PNG\r\n\x1a\n' and struct.unpack('>IIBB',tag[16:26])==(1612,976,8,6)
voice=pcm('noc-sweep.wav')
sec=(len(a)+round(.16*24000)+len(voice))/24000
assert 13.316<sec<13.318
print(f"Black Clearance 1612x976 RGBA, Sweep PA {sec:.4f} s, minimum lead {sec+.4:.4f} s")

"""Verify the Q4 Thermal silhouette and eight landmarks against the approved drawing.
Requires NumPy. The reference stage is the same one used for the studio proof.
The default snapshot is Prism. Use --drape for the 0.5.0 snapshot.
Pass another .stage file as the first argument to inspect an alternate camera.
"""
from pathlib import Path
import numpy as np
import struct
import sys
ROOT=Path(__file__).resolve().parents[1]
GUIDE=ROOT/'Art'/'Reference'
def readfiles(base):
 path=ROOT
 f=(path/'Assets/nocturne.geo').open('rb')
 data={}
 for _ in range(struct.unpack('<II',f.read(8))[1]):
  k,n,m=struct.unpack('<12sII',f.read(20));k=k.decode().rstrip('\0')
  a=np.frombuffer(f.read(n*32),'<f4').reshape(n,8)
  idx=np.frombuffer(f.read(m*4),'<u4').reshape(-1,3)
  data[k]=a[:,:3].astype(float)*1000,idx,a[:,6:]
 lines=[r.split() for r in Path(base).read_text().splitlines()]
 def unpack(row):
  mat=np.array(row,float).reshape(3,4);mat[:,3]*=1000;return mat
 cam=unpack(lines[1])
 A=np.diag([1,-1])@cam[:,:3].T[:2]*(1.536/float(lines[0][2]));B=[768,512]-A@cam[:,3]
 objects=[(s[0],unpack(s[1:])) for s in lines[2:]]
 def project(mat,pts):
  return np.array(pts)@(A@mat[:,:3]).T+(B+A@mat[:,3])
 return data,objects,project
def pins(d,o,p):
 # Five drainage eyelet rims (metal 6) below the upper chest pockets.
 out=[]
 for label in ('rig','chest'):
  tag,m=next(i for i in o if i[0]==label)
  xyz,_,uv=d[tag]
  mats=(uv*4).astype(int)@[1,4]
  if label=='rig':
   s=xyz[(mats==6)&(xyz[:,1]<-185)&(xyz[:,2]>122)]
   for x in range(-2,3):
    q=s[np.abs(s[:,0]-x*51)<21]
    assert len(q)>18
    out.append(p(m,[(q.min(0)+q.max(0))/2])[0])
  else:
   mask=(xyz[:,2]>157)&(np.abs(xyz[:,0])<25)
   for y,z in [(117,168),(79,174),(38,167)]:
    # On the upper V, track only the original metal rail. The TPU backing
    # and contrasting ID occupy the old bounding rectangle, offset to the right.
    target=mask&(abs(xyz[:,1]-y)<8)&(abs(xyz[:,2]-z)<3)
    if y==117:target &= np.isin(mats,(3,6))
    sel=xyz[target]
    depth=sel[:,2].max()
    q=sel[sel[:,2]>depth-.87]
    out.append(p(m,[(q.min(0)+q.max(0))/2])[0])
 return np.array(out)
def outlines(d,o,p):
 out=[]
 for label,boxes,rows in CUTS:
  for (tag,m),(name,L,R) in zip([i for i in o if i[0]==label],boxes):
   pts=p(m,d[tag][0]); t=pts[d[tag][1]]
   a,b=np.roll(t,1,axis=1).reshape(-1,2).T;c,e=t.reshape(-1,2).T
   for y in rows:
    i=(np.minimum(b,e)<y+.5)&(np.maximum(b,e)>=y+.5)
    x=a[i]+(c[i]-a[i])*(y+.5-b[i])/(e[i]-b[i])
    out.append([x.min(),x.max()])
 return np.array(out)
CUTS=[('helmet',[('front',300,568),('rear',935,1200)],list(range(15,100,4))), ('boot',[('LF',199,417),('RF',464,695),('RR',1054,1318),('LR',817,1021)],list(range(912,977,4)))]


def sketch_edges():
 """Optional. Requires the ImageMagick command 'magick' to decode the original drawing."""
 import subprocess
 data=subprocess.check_output(['magick',str(GUIDE/'NOCTURNE.png'),'-colorspace','gray','-depth','8','gray:-'])
 q=np.frombuffer(data,'u1').reshape(1024,1536)
 ref=[]
 for k,(label,objs,rows) in enumerate(CUTS):
  for j,(name,L,R) in enumerate(objs):
   for y in rows:
    def cut(sig):
     delta=sig-np.median(sig[:19])
     if k==0:return np.where(abs(delta)>12)[0][0]
     candidates=(abs(delta[:len(sig)-8])>12)&(np.convolve((abs(delta)>19).astype(int),np.ones(9),"valid")>=3)
     return np.where(candidates)[0][0]
    ref.append([L+cut(q[y,L:R]),R-cut(q[y,L:R][::-1])])
 return np.array(ref)

if __name__=="__main__":
 drape='--drape' in sys.argv
 if drape:sys.argv.remove('--drape')
 version='0.5.0' if drape else 'Prism'
 if '--reference' in sys.argv:
  sys.argv.remove('--reference')
  samples=np.loadtxt(GUIDE/'Samples.csv',delimiter=',',skiprows=1)
  assert np.array_equal(sketch_edges(),samples[:,3:5])
  print("Drawing: 224 edge positions reproduced from NOCTURNE.png")
 stage=Path(sys.argv[1]) if len(sys.argv)>1 else GUIDE/'suit.stage'
 t=np.loadtxt(GUIDE/'Samples.csv',delimiter=',',skiprows=1)
 m=np.loadtxt(GUIDE/'Landmarks.csv',delimiter=',',skiprows=1)
 d=readfiles(stage)
 assert t.shape==(112,9) and m.shape==(8,6)
 paths=np.array([[k,j,y] for k,(_,boxes,rows) in enumerate(CUTS) for j in range(len(boxes)) for y in rows])
 assert np.array_equal(paths,t[:,:3])
 b=outlines(*d)
 c=pins(*d)
 if len(sys.argv)==1:
  expected=np.vstack((t[:,7:9],m[:,4:6])) if drape else np.loadtxt(GUIDE/'Prism.csv',delimiter=',')
  assert expected.shape==(120,2)
  assert np.max(abs(expected-np.vstack((b,c))))<.0001
  # The snapshot checks reproducibility. Also enforce fit against the original drawing.
  if not drape:
   for part in (0,1):
    j=t[:,0]==part
    assert np.abs(t[j,3:5]-b[j]).mean()<2.0
   assert np.linalg.norm(c-m[:,:2],axis=1).max()<2.0
 for k,label in enumerate(('Helmet','Boots')):
  j=t[:,0]==k
  a=np.abs(t[j,5:7]-t[j,3:5]);v=np.abs(b[j]-t[j,3:5])
  print(f"{label} per-edge MAE in px, {v.size} samples. Bias {a.mean():.2f}, {version} {v.mean():.2f}, max {v.max():.2f}")
 for j,label in [(slice(0,5),'Rig eyelets'),(slice(5,8),'Sternum')]:
  a,v=[np.linalg.norm((x-m[:,:2])[j],axis=1) for x in [m[:,2:4],c]]
  print(f"{label} mean Euclidean error in px, {len(a)} samples. Bias {a.mean():.2f}, {version} {v.mean():.2f}, max {v.max():.2f}")

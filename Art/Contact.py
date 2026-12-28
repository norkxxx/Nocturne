"""Local two-radius, cosine-weighted cavity bake. No world lights or cross-equipment shadows.
blender -b --python-exit-code 1 --python Art/Contact.py -- 0 staging [shard total]
"""
import numpy as np,sys,struct,math
from mathutils.bvhtree import BVHTree
from mathutils import Vector
from pathlib import Path
art=Path(__file__).resolve().parent
assets=art.parent/'Assets'
args=sys.argv[sys.argv.index('--')+1:]
level=int(args[0]);work=Path(args[1])/('ao'+str(level));work.mkdir(parents=True,exist_ok=True)
shard,total=map(int,args[2:4] if len(args)>2 else [0,1])
count=(40,32,28,24)[level]
def cast(p,n,faces):
 tree=BVHTree.FromPolygons(p.tolist(),faces.tolist(),all_triangles=True)
 n=n/np.linalg.norm(n,axis=1)[:,None]
 t=np.cross(n,np.where((abs(n[:,1])<.9)[:,None],[0,1,0],[1,0,0]))
 t/=np.linalg.norm(t,axis=1)[:,None]
 b=np.cross(n,t)
 result=np.zeros(len(n))
 # Start off the supporting surface. Rotate the sample disk with position,
 # keeping split vertices on the same side of each seam deterministic.
 angle=(p@np.array([7411.,14337.,3559.]))%(math.pi*2)
 origins=list(map(Vector,(p+n*.000115).tolist()))
 ray=tree.ray_cast
 for j in range(count):
  r=math.sqrt((j+.5)/count)
  a=angle+j*2.39996323
  ds=n*math.sqrt(1-r*r)+t*(r*np.cos(a))[:,None]+b*(r*np.sin(a))[:,None]
  hit=np.fromiter((ray(o,d,.038)[3] or .05 for o,d in zip(origins,ds.tolist())),float,count=len(p))
  result+=.55*np.exp(-hit/.0042)+.45*np.maximum(0,1-hit/.038)**1.65
 result/=count
 # A short, edge-aware filter suppresses sampling noise without copying the
 # dark inner wall across a hard seam to the exposed outer plate.
 a=faces.ravel();b=np.roll(faces,1,axis=1).ravel()
 w=np.maximum(0,(n[a]*n[b]).sum(1))**4*np.exp(-np.linalg.norm(p[a]-p[b],axis=1)/.008)
 for _ in range(2):
  result=(result*2.5+np.bincount(a,weights=w*result[b],minlength=len(p))+np.bincount(b,weights=w*result[a],minlength=len(p)))/(2.5+np.bincount(a,weights=w,minlength=len(p))+np.bincount(b,weights=w,minlength=len(p)))
 return result
source=assets/('nocturne.geo','nocturne.mid','nocturne.lod','nocturne.horizon')[level]
with source.open('rb') as f:
 magic,n=struct.unpack('<II',f.read(8))
 frames=[]
 for k in range(n):
  raw=f.read(20)
  name,nv,ni=struct.unpack('<12sII',raw);key=name.decode().rstrip(chr(0))
  v=np.fromfile(f,'<f4',count=nv*8).reshape(nv,8)
  tri=np.fromfile(f,'<i4',count=ni).reshape(-1,3)
  dest=work/(key+'.raw')
  if total==-1:
   batch=dest.read_bytes();assert len(batch)==nv
   frames.extend((raw,batch));continue
  if k%total!=shard or dest.exists():continue
  if key in ['hard','soft','impact','scuff']:ao=np.zeros(nv)
  else:ao=cast(v[:,:3].astype('d'),v[:,3:6].astype('d'),tri)
  tile=np.floor(v[:,6:]*4).astype('i')@[1,4]
  ao[np.isin(tile,[8,9])]=0.
  assert np.isfinite(ao).all()
  dest.write_bytes(np.rint(np.clip(ao,0,1)*255).astype('u1').tobytes())
  print(level,key,nv,round(ao.mean(),3),round(ao.max(),3),flush=True)
 if total==-1:
  (assets/'Distance'/('contact'+str(level)+'.nca')).write_bytes(struct.pack('<III',0x31414f4e,level,n)+b''.join(frames))

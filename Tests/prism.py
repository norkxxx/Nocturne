"""Offline geometry validation and distance check. No build, Unity or EFT needed."""
from pathlib import Path
import numpy as np, struct,collections,sys
root=Path(__file__).resolve().parents[1]
a=root/'Assets'
poses=[line.split() for line in (root/'Art/Release/q4.stage').read_text().splitlines()[2:60]]
counts=collections.Counter(q[0] for q in poses)
def read(k):
 path=a/('nocturne.geo','nocturne.mid','nocturne.lod','nocturne.horizon')[k]
 meshes={}
 with path.open('rb') as f:
  magic,n=struct.unpack('<II',f.read(8))
  assert magic==0x34434f4e and n==(25 if k else 29)
  for _ in range(n):
   name,nv,ni=struct.unpack('<12sII',f.read(20));name=name.decode().rstrip(chr(0))
   assert name not in meshes and 3<=nv<=(305000 if name=="chest" else 115000) and 3<=ni<=(1125000 if name=="chest" else 450000) and ni%3==0
   v=np.fromfile(f,'<f4',count=nv*8).reshape((nv,8))
   t=np.fromfile(f,'<u4',count=ni).reshape(-1,3)
   assert np.isfinite(v).all() and t.max()<nv and np.all(abs(v[:,:3])<2)
   assert np.max(abs(np.linalg.norm(v[:,3:6],axis=1)-1))<.025
   uv=v[:,6:].astype(np.float64); assert uv.min()>0 and uv.max()<1
   tiles=(uv*4).astype(int)@[1,4]
   assert np.all(tiles[t]==tiles[t[:,:1]]),(k,name,'cross tile')
   tri=v[t,:3].astype(np.float64);e,f2=tri[:,1]-tri[:,0],tri[:,2]-tri[:,0]
   assert (np.linalg.norm(np.cross(e,f2),axis=1)>1.e-12).all(),(k,name,'area')
   ux,uy=(uv[t[:,1]]-uv[t[:,0]]).T;vx,vy=(uv[t[:,2]]-uv[t[:,0]]).T
   assert np.min(np.abs(ux*vy-uy*vx))>=1e-15,(k,name,'tangent')
   if name=='helmet':
    glass=tiles[t[:,0]]==8;assert glass.sum()>32
    assert (np.abs(np.sign(tri[glass,:,0]).sum(1))==3).all()
    assert abs(np.sign(tri[glass,0,0]).sum())<6
   meshes[name]=(v,t)
  assert f.read()==b''
 assert set(meshes)>=set(counts)
 return meshes
def maps(k):
 path=a/'Distance'/str(k) if k else a
 for key in ('albedo','finish','normal'):
  n=4096>>k
  b=(path/('noc-'+key+'.tga')).read_bytes()
  assert len(b)==18+n*n*4 and b[:3]==bytes([0,0,2]) and b[12:18]==struct.pack('<HHBB',n,n,32,8)
  q=np.frombuffer(b,'u1',offset=18).reshape(n,n,4)
  if k:
   p=np.fromfile(a/('noc-'+key+'.tga'),'u1',offset=18).reshape(4096,4096,4)
   # Independent reference, averaged per packed channel on both axes.
   src=p.reshape(n,1<<k,n,1<<k,4).mean(axis=(1,3))
   diff=np.abs(src-q)
   assert diff.mean()<(2 if key=='albedo' else .51),(k,key,diff.mean())
   if key!='albedo':assert diff.max()<=1.01
  if key=='normal':assert np.min(q[:,:,0])>=128
  if key=='finish':assert q[:,:,3].std()>25 and q[:,:,2].std()>30
  if key=='albedo':assert np.min(q[:,:,3])==255
def totals(m):
 return tuple(sum(counts[q]*len(m[q][i]) for q in counts) for i in [0,1])
if __name__=='__main__':
 prev=None
 for k in range(4):
  m=read(k);vertex,tri=totals(m);maps(k)
  if prev:
   assert vertex<prev[0] and abs(2*tri-prev[1])<=2
   for q in counts:
    assert len(m[q][0])<len(last[q][0]) and len(m[q][1])<len(last[q][1]),(k,q,'shared geometry')
  print(f'LOD{k} {vertex:,} vertices {tri:,} triangles x{len(poses)} instances (incl pair parts) | {4096>>k} px x3 maps | bank {sum(len(v) for v,t in m.values()):,} v / {sum(len(t) for v,t in m.values()):,} t',flush=True)
  prev=vertex,tri;last=m

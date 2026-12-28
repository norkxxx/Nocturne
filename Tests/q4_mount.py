"""Check the Q4 bridge in helmet-local space. Blender, no Unity build."""
from pathlib import Path
import numpy as np,sys,struct
from mathutils.bvhtree import BVHTree
root=Path(__file__).resolve().parents[1]
def bvh(x,f):
 ids,t=np.unique(f.reshape(-1),return_inverse=True)
 return BVHTree.FromPolygons(x[ids].tolist(),t.reshape(-1,3).tolist(),all_triangles=True)
def mesh(f,id):
 name,n,m=struct.unpack('<12sII',f.read(20))
 assert name.rstrip(b'\0')==id
 v=np.fromfile(f,'<f4',n*8).reshape(n,8)
 return v[:,:3].astype(float)*1000,np.fromfile(f,'<u4',m).reshape(-1,3),v[:,6:].astype(float)
poses=(root/'Art/Release/q4.stage').read_text().splitlines()[2:]
def pose(j):
 return np.vstack([np.array(poses[j].split()[1:],float).reshape(3,4),[0,0,0,1]])
def relative(j):
 p=np.linalg.inv(pose(j))@pose(j+1)
 assert np.max(abs(p[:3,3]*1000-[0,40,133]))<.001
 return p[:3,:3]
up=relative(next(j for j,line in enumerate(poses) if line.startswith('helmet ')))
down=relative(64)
assert abs(np.degrees(np.arctan2(up[2,1],up[1,1]))+86)<.001 and np.max(abs(down-np.eye(3)))<1e-6
for k,name in enumerate(['geo','mid','lod','horizon']):
 with open(root/'Assets'/('nocturne.'+name),'rb') as f:
  f.read(8);h,ht,hu=mesh(f,b'helmet');z,zt,zu=mesh(f,b'quad')
 glass=((zu*4).astype(int)@[1,4])==9
 eye=((hu*4).astype(int)@[1,4])==8
 # Actual iris centres from UV to local mm.
 centers=[]
 for sign in (-1,1):
  sel=eye&(h[:,0]*sign>0)
  pt=np.linalg.lstsq(np.c_[hu[sel],np.ones(sel.sum())],h[sel,:2],rcond=None)[0]
  centers.append(np.array([.125+3.6/444,.625+1.8/352,1])@pt)
 hm=bvh(h,ht)
 # Exclude the mounting interface. Above 27 mm includes the moving bridge,
 # its four cylinders and all objective glass.
 free=zt[(z[zt,2]>27).all(axis=1)]
 for r in [down,up]:
  q=z@r.T+[0,40,133]
  pairs=hm.overlap(bvh(q,free))
  assert not pairs,(k,len(pairs))
 deployed=z@down.T+[0,40,133]
 ys=[]
 for j in [-3,-1,1,3]:
  yaw=np.radians(7*j)
  axis=27*j+np.sign(j)*18.8
  sel=glass&(abs(z[:,0]-axis-34*np.sin(yaw))<18)
  assert sel.sum()>20
  # The optical axis runs through the centre of each projected UV disk.
  M=np.c_[zu[sel]-[.375,.625],np.ones(sel.sum())]
  y=np.linalg.lstsq(M,deployed[sel,1],rcond=None)[0][-1]
  assert np.max(abs((zu[sel,1]-.625)*168+6.8-deployed[sel,1]))<.25
  ys.append(y)
 dy=max(abs(v-c[1]) for v in ys for c in centers)
 assert dy < .25,(k,ys,centers)
 print('LOD',k,'/ visor vs Q4 max vertical offset (mm)',round(dy,5),'/ lens centers Y',np.round(ys,4),'/ free bridge and barrels vs helmet, down and up: 0 pairs')

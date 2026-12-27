"""Static cut check in millimetres. Cast radial probes at the common origin of
jacket and carrier in the exported suit. Against the uninterrupted inner carrier
envelope only. No rigid plates, pack, or pockets from the rig in this test."""
from pathlib import Path
import numpy as np,sys
from contour import readfiles, GUIDE
def outer(d,name,rings,angles,base=False):
 xyz,tri,uv=d[name]
 if base:
  # First solid of chest is the carrier substrate. Its tile is 5.
  kind=((4*uv).astype(int)@[1,4])[tri]
  tri=tri[:np.flatnonzero((kind!=5).any(1))[0]]
 hits=[]
 triangles=xyz[tri]
 low=triangles[:,:,1].min(1)
 high=triangles[:,:,1].max(1)
 rays=np.stack([np.sin(angles),np.cos(angles)],axis=0)
 ortho=rays[::-1]*np.array([[1],[-1]])
 for y in rings:
  t=triangles[(low<y)&(high>=y)]
  a=t.reshape(-1,3)
  b=np.roll(t,-1,axis=1).reshape(-1,3)
  pick=(a[:,1]<y)^(b[:,1]<y)
  a,b=a[pick],b[pick]
  v=a+(b-a)*((y-a[:,1])/(b[:,1]-a[:,1]))[:,None]
  s=v[:,::2].reshape(-1,2,2)
  u=s[:,0]@ortho
  v=s[:,1]@ortho
  q=(u<0)^(v<0)
  alpha=np.divide(u,u-v,out=np.zeros_like(u),where=q)
  dist=s[:,0]@rays+alpha*((s[:,1]-s[:,0])@rays)
  hits.append(np.max(np.where(q,dist,0),axis=0))
 return np.array(hits)
def measure(d):
 rings=np.arange(-210,101,5)+.07
 angles=np.radians(np.arange(0,360,3)+.21)
 shell=outer(d,'chest',rings,angles,True)
 fabric=outer(d,'jacket',rings,angles)
 assert np.min(shell)>90 and np.min(fabric)>80
 return shell-fabric,rings
if __name__=='__main__':
 d,o,p=readfiles(GUIDE/'suit.stage')
 gap,levels=measure(d)
 print('Carrier to jacket, n =',gap.size,'protrusions:',(gap<0).sum(),'gap min/median/max mm:',np.round([gap.min(),np.median(gap),gap.max()],2))
 if '--scan' in sys.argv:
  for i in range(0,len(levels),4):print(round(levels[i]),*(round(x.min()) for x in np.array_split(gap[i:i+4],12,axis=1)))

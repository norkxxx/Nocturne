"""Surface distance for the reduced models, sampled in both directions.
blender -b --python-exit-code 1 --python Tests/surface_distance.py
Compare each part in its own object space, not against unrelated neighbours.
These are sampled errors, not a Hausdorff bound or tests of the game camera.
"""
from pathlib import Path
import numpy as np
from mathutils.bvhtree import BVHTree
import sys
sys.path.insert(0,str(Path(__file__).resolve().parent))
from prism import read,counts

def mesh(source):
 v,t=source
 xyz=v[:,:3].astype('d')*1000
 return xyz,t

def sample(source,rng,n):
 xyz,t=source
 p=xyz[t]
 a=np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1)
 tri=p[rng.choice(len(t),n,p=a/a.sum())]
 x,y=rng.random((2,n,1));x=np.sqrt(x)
 return (1-x)*tri[:,0]+x*(1-y)*tri[:,1]+x*y*tri[:,2]

def tree(source):
 xyz,f=source
 return BVHTree.FromPolygons(xyz.tolist(),f.tolist(),all_triangles=True,epsilon=0)

def discrepancy(pts,bvh):
 find=bvh.find_nearest
 return np.fromiter((find(point)[3] for point in pts.tolist()),float,count=len(pts))

def main():
 rng=np.random.default_rng(9541)
 levels=[read(k) for k in range(4)]
 n=4096
 by_level={k:{} for k in (1,2,3)}
 for name in counts:
  zero=mesh(levels[0][name])
  original=tree(zero)
  samples=sample(zero,rng,n)
  for k in by_level:
   low=mesh(levels[k][name])
   by_level[k][name]=np.concatenate((discrepancy(samples,tree(low)),discrepancy(sample(low,rng,n),original)))
 for k,parts in by_level.items():
  values=np.concatenate(list(parts.values()))
  worst=max(parts,key=lambda x:parts[x].max())
  print('LOD%d / %d samples / median %.4f, p95 %.4f, p99 %.4f, max %.4f mm (%s)'%
         (k,len(values),*np.percentile(values,[50,95,99,100]),worst),flush=True)
  assert len(parts)==25 and np.isfinite(values).all()
  assert np.percentile(values,99)<1.5 and values.max()<10
if __name__=='__main__':main()

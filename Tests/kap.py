"""Blender, no game. Check the actual fitted KAP shells and their contact with the jacket."""
from pathlib import Path
import numpy as np,sys,json
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent))
from prism import root,read
table=json.loads((root/'Art/Materials/kap.json').read_text())
def bvh(x,f):
 return BVHTree.FromPolygons((1000*x[:,:3]).tolist(),f.tolist(),all_triangles=True)
for k in range(4):
 m=read(k); v,t=m['chest']; coat,sewn=m['jacket']
 j=bvh(coat,sewn)
 tile=(v[:,6:]*4).astype('i')@[1,4]
 porous=(tile[t[:,0]]==4)&(v[t[:,0],1]<.101)&(v[t[:,0],7]<.478)
 face=t[porous]
 assert len(face)>500
 w=bvh(v,face)
 pairs=j.overlap(w)
 print('LOD',k,'/ jacket vs raised knit faces',len(face),'/ intersecting pairs',len(pairs),flush=True)
 if pairs:
  print(coat[sewn[[a for a,b in pairs[:1]]],:3]*1000)
 assert not pairs
 if k:continue
 assert min(a for a,b in table.values())==99730
 ends=[(i,j) for i,j in table.values()]
 assert ends[-1][1]==len(t) and all(j==p for (i,j),(p,q) in zip(ends,ends[1:]))
 assert len(t)-ends[0][0]==188240
 allpads=t[ends[0][0]:]
 substrate=bvh(v,t[:2048])
 exterior=bvh(v,t[2048:ends[0][0]])
 gaps=[];crowns=[];safe=[]
 for height in range(-202,101,4):
  for deg in np.arange(.25,360,1.5):
   unit=(np.sin(np.radians(deg)),0,np.cos(np.radians(deg)))
   p=(0,height,0)
   shell=substrate.ray_cast(p,unit)[3]
   hard=exterior.ray_cast(p,unit)[3]
   face=w.ray_cast(p,unit)[3]
   if shell and hard:safe.append(hard-shell)
   if shell and face:
    cloth=j.ray_cast(np.array(unit)*300+p,tuple(-x for x in unit))[3]
    assert cloth is not None
    crowns.append(shell-face)
    gaps.append(face-(300-cloth))
 print('Shell to knit, radial depth p05 / median / p95 (mm)',np.round(np.percentile(crowns,[5,50,95]),2),'rays',len(crowns),flush=True)
 print('Cloth to knit radial clearance, min / median (mm)',np.round(np.percentile(gaps,[0,50]),2),'minimum exterior stop (mm)',round(min(safe),3),'probes',len(safe),flush=True)
 assert min(gaps)>0 and min(safe)>0 and np.median(crowns)>10
 hits=j.overlap(bvh(v,allpads))
 print('LOD0 / jacket vs all KAP solids',len(allpads),'/ intersecting pairs',len(hits),flush=True)
 if hits:print(coat[sewn[[a for a,b in hits[:1]]],:3]*1000)
 assert not hits
 # No overlap between complete independent cassettes or adjacent raised foam modules.
 parts={}
 for key,n in [('Back',6),('Front',6),('Left',3),('Right',3)]:
  cells=[]
  spans=[t[i:j] for label,(i,j) in table.items() if label.startswith(key+'/')]
  parts[key]=bvh(v,np.concatenate(spans))
  for c in range(n):
   name=key+'/Cell %02d/'%(c+1)
   fields=[t[i:j] for label,(i,j) in table.items() if label.startswith(name)]
   assert len(fields)==3
   tri=fields[1]
   uv=v[tri,:][:,:,6:]*4
   assert np.all(tile[tri[:800]]==4)
   assert np.min(np.ptp(uv[:800].reshape(-1,2),axis=0))>.77
   assert np.ptp(v[tri,1])>.05
   cells.append(bvh(v,np.concatenate(fields)))
  for i,cell in enumerate(cells):
   for near in cells[:i]:assert not cell.overlap(near), (key,i)
  print(key,n,'separate bolsters. No intersections between neighbouring cells.')
 for key,part in parts.items():
  for other,item in parts.items():
   if key<other:assert not part.overlap(item),(key,other)
 print('4 independent cassettes. No intersections between cassettes.')

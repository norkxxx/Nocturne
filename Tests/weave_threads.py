"""L0 stitch attachment and atlas isolation, including the downsampled surface maps."""
import sys,json
import numpy as np
from pathlib import Path
from mathutils.bvhtree import BVHTree
sys.path.insert(0,str(Path(__file__).parent))
from prism import root,read
x,t=read(0)['chest']
def tree(t):
 ids,remap=np.unique(t,return_inverse=True)
 return BVHTree.FromPolygons((1000*x[ids,:3]).tolist(),remap.reshape(-1,3).tolist(),all_triangles=True)
ranges=json.loads((root/'Art/Materials/kap.json').read_text())
uv=x[:,6:]*4
tile=uv.astype(int)@[1,4]
inset=uv-[1,1]
dyed=(tile==5)&(inset[:,1]<.093)
panels=t[min(r[0] for r in ranges.values()):]
assert not np.isin(tile[panels],[1,3,7]).any()
assert not dyed[t[:len(t)-len(panels)]].any()
assert (dyed[t]==dyed[t[:,0:1]]).all()
faces=set()
threads=0
for part in ['Back','Front','Left','Right']:
 base=tree(t[slice(*ranges[part+'/Backing'])])
 for i in range(1,7 if part in ('Back','Front') else 4):
  s=part+'/Cell %02d/'%i
  skirt=tree(t[slice(*ranges[s+'Skirt'])])
  face=t[slice(*ranges[s+'Spacer'])]
  foam=tree(face)
  assert base.overlap(skirt) and foam.overlap(skirt),s
  assert (tile[face[:800]]==4).all()
  faces.add(np.unique(uv[face[:800].ravel()],axis=0).tobytes())
  shell=t[slice(*ranges[s+'Welt'])]
  stitches=shell[dyed[shell[:,0]]&(abs(inset[shell[:,0],0]-.5)<.16)]
  assert len(stitches)>40*16 and len(stitches)%16==0
  contact={b//16 for a,b in foam.overlap(tree(stitches))}
  assert len(contact)==len(stitches)//16,(s,len(contact),len(stitches)//16)
  threads+=len(contact)
assert len(faces)==18
print('18 independent spacer UVs and 18 attached skirts, perimeter stitches in contact:',threads,flush=True)
for k in range(4):
 if k:
  x,t=read(k)['chest']
  uv=x[:,6:]*4
  inset=uv-[1,1]
  tile=uv.astype(int)@[1,4]
  dyed=(tile==5)&(inset[:,1]<.093)
 lane=np.where(dyed,np.floor(inset[:,0]*3)+1,0)
 assert np.all(np.ptp(lane[t],axis=1)==0),k
 assert np.max(np.abs(inset[dyed,1]-.049)) < .031,k
 assert np.min(np.abs((inset[dyed,0]*3+.5)%1-.5))>.12,k
 print('LOD',k,'graphite, ecru and amber thread triangles',*[int((lane[t[:,0]]==w).sum()) for w in (1,2,3)])
 n=4096>>k
 folder=root/'Assets' if k==0 else root/'Assets/Distance'/str(k)
 finish=np.memmap(folder/'noc-finish.tga',mode='r',dtype='u1',shape=(n,n,4),offset=18)
 for center in [.176,.5,.824]:
  sel=dyed&(abs(inset[:,0]-center)<.15)
  assert sel.any()
  # Probe the entire bounding rectangle including bilinear neighbours.
  a,b=(uv[sel].min(axis=0)*n/4-.5).astype(int)
  c,d=np.ceil(uv[sel].max(axis=0)*n/4-.5).astype(int)
  sample=finish[b:d+1,a:c+1]
  assert sample[:,:,2].max()==0 and sample[:,:,0].min()>225 and sample[:,:,3].max()<95,(k,center)
 print('LOD',k,'all 3 thread swatches isolated, metallic=0, fibre>225, smoothness<95')

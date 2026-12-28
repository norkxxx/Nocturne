"""Audit closed N-02 pad shells, counting the stitch meshes after UV splitting."""
from pathlib import Path
import collections,json,struct
import numpy as np
root=Path(__file__).resolve().parents[1]
with open(root/'Assets/nocturne.geo','rb') as f:
 n=struct.unpack('<II',f.read(8))[1]
 for _ in range(n):
  name,N,I=struct.unpack('<12sII',f.read(20))
  v=np.fromfile(f,'<f4',N*8).reshape(-1,8)
  t=np.fromfile(f,'<u4',I).reshape(-1,3)
  if name.rstrip(b'\0')==b'chest':break
 else:raise ValueError('chest')
layout=json.loads((root/'Art/Materials/kap.json').read_text())
count=collections.Counter()
pieces=0
for key,(a,b) in layout.items():
 # Weld only identical position triples within a single named layer.
 pts=v[t[a:b],:3].reshape(-1,3)
 _,ind=np.unique(pts,axis=0,return_inverse=True)
 ids=ind.reshape(-1,3)
 links=np.arange(len(pts))
 while True:
  flat=links[ids]
  lo=flat.min(1)
  if (lo==flat.max(1)).all():break
  np.minimum.at(links,flat,lo[:,None])
  links=links[links]
 _,sizes=np.unique(flat[:,0],return_counts=True)
 pieces+=len(sizes)
 # Each thread uses two four-point sections plus two end caps (16 triangles).
 count[key.split('/')[0]]+=int(np.count_nonzero(sizes==16))
 edges=np.vstack((ids[:,[0,1]],ids[:,[1,2]],ids[:,[2,0]]))
 _,multiplicity=np.unique(np.sort(edges,axis=1),axis=0,return_counts=True)
 assert np.all(multiplicity==2),key
 assert len(np.unique(edges,axis=0))==len(edges),key
assert len(layout)==60 and len(count)==4 and sum(count.values())==2546
print('KAP-02 / LOD0 /',len(layout),'groups /',pieces,'closed components / zero boundary or misoriented edges')
print('Individual stitches',sum(count.values()),dict(count))

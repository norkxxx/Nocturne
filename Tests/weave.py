"""QA of self-shadowing and surface data against all four shipped mesh banks."""
from pathlib import Path
import numpy as np
from prism import root, a, read, totals, counts
from struct import unpack
import sys
sys.path.insert(0,str(root/'Art'))
from ContactData import contact_fields
last=None
area_by_level=[]
for k in range(4):
 m=read(k); fields=contact_fields(a,k)
 assert list(m)==list(fields)
 interior={};pairs={};active=0;z=0
 with (a/'Distance'/f'contact{k}.nca').open('rb') as f:
  f.seek(12)
  for id,(v,t) in m.items():
   code,nv,ni=unpack('<12sII',f.read(20))
   assert code.rstrip(b'\0').decode()==id and (nv,ni)==(len(v),t.size)
   f.seek(nv,1)
   tile=(v[:,6:]*4).astype('i')@[1,4]
   dark=np.frombuffer(fields[id],dtype='u1')
   assert len(dark)==len(v)
   if id not in counts:
    assert not dark.any()
    continue
   clear=np.isin(tile,[8,9])
   assert not dark[clear].any()
   assert np.ptp(dark)>24,(k,id,dark.min(),dark.max())
   z+=np.count_nonzero(dark)
   active+=len(dark)
   if (tile==4).any():interior[id]=int(np.count_nonzero(tile[t[:,0]]==4))
   # Integrate visibility over the surface, independent of changes in vertex density.
   xyz=v[t,:3]
   weights=np.linalg.norm(np.cross(xyz[:,1]-xyz[:,0],xyz[:,2]-xyz[:,0]),axis=1).astype('d')
   pairs[id]=np.average(dark[t].mean(axis=1),weights=weights)/255
   if last is not None:
    assert abs(len(t)*2-last[id])<=max(40,.006*last[id]),(k,id,len(t),last[id])
  assert not f.read(1)
 print('LOD',k,'/ nonzero contact',z,'of',active,'/ padded faces',interior,flush=True)
 assert {'helmet','chest','rig','pauldron','plaincap'}<=interior.keys()
 assert min(interior.values())>0
 if k:
  err={name:abs(pairs[name]-area_by_level[0][name]) for name in pairs}
  key=max(err,key=err.get)
  print('Worst area-weighted mean occlusion change vs L0',key,round(err[key],5))
  assert err[key]<.003
 area_by_level.append(pairs)
 last={id:len(t) for id,(v,t) in m.items()}
 size=4096>>k
 folder=a/'Distance'/str(k) if k else a
 finish=np.memmap(folder/'noc-finish.tga','u1',mode='r',offset=18,shape=(size,size,4))
 liner=finish[size//4:size//2,:size//4]
 assert liner[:,:,0].min()>220 and liner[:,:,1].std()>8
 assert finish[:size//4,:size//4,0].max()==0
 assert finish[:,:,1].mean()>180 and finish[:,:,1].min()<200
 normals=np.memmap(folder/'noc-normal.tga','u1',mode='r',offset=18,shape=(size,size,4))
 assert np.min(normals[:,:,0])>200
 for y in range(0,size,128):
  n=normals[y:y+128,:,:3].astype('f')/127.5-1
  norm=np.linalg.norm(n,axis=2)
  assert norm.max()<1.015 and norm.min()>(.99 if not k else .78)
 print('Material',size,'/ normal vectors bounded, liner cavity std',round(liner[:,:,1].std(),2))
 print('Tri count',totals(m)[1],'index + vertex bytes (56 B + index width)', sum(len(v)*56 + t.size*(2 if len(v)<=65534 else 4) for v,t in m.values()))

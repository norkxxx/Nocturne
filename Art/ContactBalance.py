"""Normalise the average cavity per part to L0 after all Contact.py batches finish.
Vertices on tiny seams must not have the same weight as a large plate. Preserve both
ends of the range, zero in glass, and rank order of all other local details.
"""
import numpy as np
from pathlib import Path
from ContactData import contact_fields
import struct
assets=Path(__file__).resolve().parents[1]/'Assets'

def weights(v,tri):
 p=v[tri,:3].astype('d')
 a=np.linalg.norm(np.cross(p[:,1]-p[:,0],p[:,2]-p[:,0]),axis=1)
 w=np.bincount(tri.ravel(),weights=a.repeat(3),minlength=len(v))
 return w/w.sum()

def calibrate(raw,w,ref):
 # Solve through a small histogram so the result is independent of triangulation density.
 h=np.bincount(raw,weights=w,minlength=256)
 x=np.arange(256,dtype='d')/255
 if abs(h@x-ref)<.001:return raw
 lo,hi=.45,2.4
 for _ in range(24):
  power=(lo+hi)*.5
  if h@(x**power)>ref:lo=power
  else:hi=power
 return np.rint(255*x**((lo+hi)*.5)).astype('u1')[raw]

def main():
 target={}
 for k,suffix in enumerate(('geo','mid','lod','horizon')):
  fields=contact_fields(assets,k)
  dest=assets/'Distance'/('contact%d.nca'%k)
  parts=[struct.pack('<III',0x31414f4e,k,len(fields))]
  with (assets/('nocturne.'+suffix)).open('rb') as f:
   assert struct.unpack('<II',f.read(8))==(0x34434f4e,len(fields))
   for key,field in fields.items():
    header=f.read(20)
    id,nv,ni=struct.unpack('<12sII',header)
    assert id.decode().rstrip(chr(0))==key and nv==len(field)
    v=np.fromfile(f,'<f4',count=nv*8).reshape(nv,8)
    tri=np.fromfile(f,'<i4',count=ni).reshape(-1,3)
    w=weights(v,tri)
    raw=np.frombuffer(field,dtype='u1')
    mean=w@raw/255
    if not k:
     target[key]=mean
     continue
    fixed=calibrate(raw,w,target[key])
    err=abs(w@fixed/255-target[key])
    if abs(mean-target[key])>.01:
     print('LOD',k,key,'mean delta',round(abs(mean-target[key]),5),'to',round(err,5),flush=True)
    assert err<.003,(k,key,mean,target[key],err)
    assert (fixed[raw==0]==0).all() and (fixed[raw==255]==255).all()
    parts.extend((header,fixed.tobytes()))
   assert not f.read(1)
  if k:
   tmp=dest.with_suffix('.tmp')
   tmp.write_bytes(b''.join(parts))
   tmp.replace(dest)

 print('All four banks, area-weighted absolute cavity error < 0.003. Glass and endpoints preserved.')
if __name__=='__main__':main()

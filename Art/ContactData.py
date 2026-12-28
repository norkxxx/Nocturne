"""Read the same per-part cavity data used by the game. One byte per exported vertex."""
import struct
from array import array

def contact_fields(assets, level):
 fields={}
 with (assets/'Distance'/('contact%d.nca'%level)).open('rb') as f:
  magic,k,n=struct.unpack('<III',f.read(12))
  assert magic==0x31414f4e and k==level and n==(25 if level else 29)
  for _ in range(n):
   key,nv,ni=struct.unpack('<12sII',f.read(20))
   name=key.rstrip(b'\0').decode()
   assert name not in fields and 0<nv<=(305000 if name=="chest" else 115000) and ni%3==0
   data=array('B')
   data.fromfile(f,nv)
   fields[name]=data
  assert not f.read(1)
 return fields

def attach_contact(mesh, field):
 assert len(mesh.vertices)==len(field)
 attr=mesh.attributes.new('NOC_Cavity','FLOAT','POINT')
 attr.data.foreach_set('value',array('f',(x/255 for x in field)))

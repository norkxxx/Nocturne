"""Reopen the four panels in Blender and compare every group to the KAP layout."""
import bpy,numpy as np,json
from pathlib import Path
art=Path(__file__).resolve().parents[1]/'Art'
table=json.loads((art/'Materials/kap.json').read_text())
scene=bpy.context.scene
assert set(o.name for o in scene.objects if o.type=='MESH')==set(table)|{'Paper'}
assert len(table)==60 and len(scene.collection.children)==4
for m in ('albedo','finish','normal'):
 image=next(i for i in bpy.data.images if m+'.tga' in i.name)
 assert image.filepath=='//Assets/noc-'+m+'.tga' and tuple(image.size)==(4096,4096)
n=0
for key,(a,b) in table.items():
 ob=scene.objects[key];mesh=ob.data
 assert ob['first_triangle']==a and ob['end_exclusive']==b
 assert len(mesh.polygons)==b-a and len(mesh.loops)==3*(b-a)
 assert len(mesh.uv_layers.active.data)==len(mesh.loops)
 assert len(mesh.attributes['NOC_Cavity'].data)==len(mesh.vertices)
 assert len(mesh.materials)==1
 assert ob.users_collection[0].name==key.split('/')[0]
 n+=b-a
assert n==188240
print('KAP-02 / 4 panels / 60 object groups /',n,'triangles / 3 local 4K atlases OK')
# Check the handedness and all original face corners after moving the four
# panels apart for display. In particular no shared indices can be moved twice.
import struct,sys,math
from mathutils import Matrix
sys.path.insert(0,str(art))
from ContactData import contact_fields
folder=art.parent/'Assets'
with (folder/'nocturne.geo').open('rb') as f:
 for _ in range(struct.unpack('<II',f.read(8))[1]):
  tag,n,m=struct.unpack('<12sII',f.read(20))
  v=np.fromfile(f,'<f4',n*8).reshape(-1,8)
  t=np.fromfile(f,'<i4',m).reshape(-1,3)
  if tag.rstrip(b'\0')==b'chest':break
 else:raise ValueError('chest')
field=np.frombuffer(contact_fields(folder,0)['chest'],dtype='u1')
for panel,x,deg in (('Back',-.171,5),('Front',.171,175),('Right',-.435,101),('Left',.435,-101)):
 rotation=np.asarray(Matrix.Rotation(math.radians(deg),3,'Y'))
 for key,(a,b) in table.items():
  if not key.startswith(panel+'/'):continue
  obj=scene.objects[key]
  mesh=obj.data
  p=np.empty((len(mesh.vertices),3),'f')
  mesh.vertices.foreach_get('co',p.ravel())
  tri=np.empty(len(mesh.loops),'i')
  mesh.loops.foreach_get('vertex_index',tri)
  uv=np.empty((len(tri),2),'f')
  mesh.uv_layers.active.data.foreach_get('uv',uv.ravel())
  shade=np.empty(len(p),'f')
  mesh.attributes['NOC_Cavity'].data.foreach_get('value',shade)
  source=t[a:b].ravel()
  world=p[tri]+np.array(obj.location)
  target=v[source,:3]@rotation.T+[x,0,0]
  assert np.max(np.abs(world-target))<.000001,key
  assert np.array_equal(uv,v[source,6:]),key
  assert np.array_equal(np.rint(shade[tri]*255),field[source]),key
print('KAP-02 / all 564720 face corners match geometry to 1 micron, exact UVs and cavity bytes.')

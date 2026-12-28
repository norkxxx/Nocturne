"""Reopen NOC-Weave.blend, verify all LOD scenes, external maps, and triangle streams."""
import bpy,sys,numpy as np
from pathlib import Path
here=Path(__file__).resolve().parent
sys.path[:0]=[str(here),str(here.parent/'Art')]
from prism import read,a,counts,poses,totals
from ContactData import contact_fields
from collections import Counter
assert len(bpy.data.scenes)==4
assert not bpy.data.texts
camera=bpy.data.scenes[0].camera
for k,scene in enumerate(sorted(bpy.data.scenes,key=lambda x:x.name)):
 # Inactive scenes load unevaluated. Resolve transforms before reading matrix_world.
 scene.view_layers[0].update()
 assert scene.name.startswith('LOD '+str(k)) and scene.camera==camera
 objs=[o for o in scene.objects if o.type=='MESH' and o.name!='Paper']
 assert len(objs)==58
 name=lambda o:o.data.name.split('.')[0]
 assert Counter(map(name,objs))==counts
 bank=read(k);fields=contact_fields(a,k)
 v,t=totals(bank)
 assert sum(len(o.data.polygons) for o in objs)==t==scene['triangles']
 assert sum(len(o.data.vertices) for o in objs)==v
 assert scene['atlas']==4096>>k
 # Compare instance transforms as unordered lists. Some objects share a mesh.
 def sorted_rows(rows):return sorted(tuple(np.round(x,5)) for x in rows)
 for key in counts:
  expected=sorted_rows([np.array(row[1:],dtype='d').reshape(3,4).ravel()+[0,0,0,.188,0,0,0,0,0,0,0,0] for row in poses if row[0]==key])
  actual=sorted_rows([np.asarray(o.matrix_world)[:3,:].ravel() for o in objs if name(o)==key])
  assert np.allclose(expected,actual,atol=.00002),key
 for mesh in set(o.data for o in objs):
  id=mesh.name.split('.')[0]
  points,tri=bank[id]
  idx=np.empty(len(mesh.loops),'i')
  mesh.loops.foreach_get('vertex_index',idx)
  assert np.array_equal(idx,tri.ravel())
  coords=np.empty(len(points)*3,'f');mesh.vertices.foreach_get('co',coords)
  assert np.array_equal(coords.reshape(-1,3),points[:,:3])
  uv=np.empty(len(idx)*2,'f');mesh.uv_layers.active.data.foreach_get('uv',uv)
  assert np.array_equal(uv.reshape(-1,2),points[idx,6:])
  c=np.empty(len(points),'f')
  mesh.attributes['NOC_Cavity'].data.foreach_get('value',c)
  assert np.array_equal(np.rint(c*255),np.frombuffer(fields[id],'u1'))
  assert len(mesh.materials)==(2 if id in ['quad','helmet'] else 1)
  nodes=mesh.materials[0].node_tree.nodes
  assert any(getattr(n,'attribute_name','')=='NOC_Cavity' for n in nodes)
  files={Path(bpy.path.abspath(n.image.filepath)).resolve() for n in nodes if n.type=='TEX_IMAGE'}
  base=a/'Distance'/str(k) if k else a
  assert files=={base/('noc-'+x+'.tga') for x in ('albedo','finish','normal')}
  assert all(f.is_file() for f in files)
 print('Studio',scene.name, v,'vertices',t,'triangles / positions, poses, indices, UV, contact and relative atlas paths OK',flush=True)

import bpy,struct,pathlib
from array import array
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[1]
s=bpy.context.scene
print('Scene',len(s.objects),[g.name for g in s.collection.children])
assert sum(o.type=='MESH' and not o.hide_render and not o.name.startswith('Plane') for o in s.objects)==114
assert len([i for i in bpy.data.images if i.packed_file and i.size[0]==4096])==3
for img in bpy.data.images:
 if img.packed_file and img.name=='NOCTURNE.png':
  assert img.packed_file.data==(root/'Art/Reference/NOCTURNE.png').read_bytes()
 elif img.packed_file:
  assert img.packed_file.data==(root/'Assets'/img.name).read_bytes()
with open(root/'Assets/nocturne.geo','rb') as f:
 magic,n=struct.unpack('<II',f.read(8))
 assert n==29
 for j in range(n):
  b,v,q=struct.unpack('<12sII',f.read(20));name=b.rstrip(b'\0').decode()
  mesh=bpy.data.meshes[name]
  assert v==len(mesh.vertices) and q==len(mesh.polygons)*3,(name,v,q)
  verts=list(struct.iter_unpack('<8f',f.read(32*v)))
  assert all(tuple(obj.co)==point[:3] for obj,point in zip(mesh.vertices,verts))
  tri=struct.unpack('<%dI'%q,f.read(4*q))
  assert all(tuple(obj.vertices)==tri[3*k:3*k+3] for k,obj in enumerate(mesh.polygons))
  assert len(mesh.uv_layers)==1
  tex=array('f',[0])*(2*q)
  mesh.uv_layers.active.data.foreach_get('uv',tex)
  assert tex==array('f',(c for i in tri for c in verts[i][6:])),name
 assert not f.read(1)
print('All triangle corner UVs match the game atlas coordinates exactly.')
bg=s.camera.data.background_images
assert len(bg)==1 and bg[0].image.packed_file and bg[0].alpha==.5 and bg[0].display_depth=='FRONT'
assert not bg[0].show_background_image
for side in ('Front','Back'):
 for label in ('sleeve','pauldron','cuff','brace','thigh','tasset','shin','greave','boot','glove'):
  paired=[o for o in s.objects if o.type=='MESH' and o.name.startswith(side+'   /   ') and (o.data==bpy.data.meshes[label] or (label=="pauldron" and o.data==bpy.data.meshes["plaincap"]))]
  if label=='pauldron':assert all((o.matrix_world.to_3x3().determinant()<0)==(o.data.name=='plaincap') for o in paired)
  assert len(paired)==2,(side,label,len(paired))
  assert sorted(1 if o.matrix_world.to_3x3().determinant()>0 else -1 for o in paired)==[-1,1],(side,label)
 h=s.objects[side+'   /   helmet'];q=s.objects[side+'   /   quad']
 assert (h.matrix_world@Vector((0,.040,.133))-q.matrix_world.translation).length<1e-6
 assert q.hide_render and q.hide_get()
print('Packed Blender check passed. All 29 meshes match client positions and indices. Three embedded PBR maps. Q4 is aligned on both helmets. Opposite handedness verified on 20 pairs.')

"""Rear shell vs boot cuff on the two static, mirrored Blender stands."""
import bpy
from mathutils.bvhtree import BVHTree
from mathutils import Vector
root=pathlib.Path(__file__).resolve().parents[1]
s=bpy.context.scene
bg=s.camera.data.background_images
assert len(bg)==1 and bg[0].image.packed_file and bg[0].alpha==.5 and bg[0].display_depth=='FRONT'
assert not bg[0].show_background_image
for side in ('Front','Back'):
 def pieces(name):
  return [o for o in s.objects if o.type=='MESH' and o.name.startswith(side+'   /   ') and o.data.name==name]
 assert len(pieces('greave'))==len(pieces('boot'))==2
 for guard in pieces('greave'):
  boot=min(pieces('boot'),key=lambda b:(b.matrix_world.translation-guard.matrix_world.translation).length)
  def bvh(obj,posterior):
   co=[v.co.copy() for v in obj.data.vertices]
   xyz=[obj.matrix_world@x for x in co]
   faces=[tuple(f.vertices) for f in obj.data.polygons if not posterior or all(co[k].z<-.021 and co[k].y<.122 for k in f.vertices)]
   return BVHTree.FromPolygons(xyz,faces,all_triangles=True),[xyz[k] for k in set(j for face in faces for j in face)]
  a,p=bvh(guard,True)
  b,q=bvh(boot,False)
  d=min([b.find_nearest(t)[3] for t in p]+[a.find_nearest(t)[3] for t in q])
  print(guard.name,boot.name,'intersections',len(a.overlap(b)),'sampled clearance (mm)',round(d*1000,3),'tested vertices',len(p))
  assert not a.overlap(b),guard.name
  assert d>.004,guard.name

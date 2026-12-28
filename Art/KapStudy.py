"""Exploded pad study. Split the exact LOD 0 indices for selection in Blender.
The contact field, split normals and UVs are copied without recomputing the surfaces.
"""
from pathlib import Path
import numpy as np,bpy
from ContactData import attach_contact
from Study import arrange

def save_pads(scene,obj,table,path,assets):
 assert path.parent==assets.parent and path.suffix=='.blend'
 m=obj.data
 scene.name='N-02 | KAP-02'
 def grab(seq,field,k,dtype='f'):
  dst=np.empty((len(seq),k),dtype=dtype)
  seq.foreach_get(field,dst.ravel())
  return dst
 pos=grab(m.vertices,'co',3)
 idx=grab(m.loops,'vertex_index',1,'i').ravel()
 uv=grab(m.uv_layers.active.data,'uv',2)
 ao=grab(m.attributes['NOC_Cavity'].data,'value',1).ravel()
 norm=grab(m.corner_normals,'vector',3)
 owners={}
 offset=0
 for key,(a,b) in table.items():
  group=key.split('/')[0]
  if group not in owners:
   c=bpy.data.collections.new(group)
   scene.collection.children.link(c)
   owners[group]=c
  k=3*(b-a)
  sl=slice(offset,offset+k)
  ids,faces=np.unique(idx[sl],return_inverse=True)
  points=pos[ids]
  pivot=points.mean(0)
  mesh=bpy.data.meshes.new(key)
  mesh.from_pydata((points-pivot).tolist(),[],faces.reshape(-1,3).tolist())
  mesh.update()
  mesh.uv_layers.new()
  mesh.uv_layers.active.data.foreach_set('uv',uv[sl].ravel())
  mesh.polygons.foreach_set('use_smooth',np.ones(b-a,dtype=bool))
  mesh.normals_split_custom_set(norm[sl].tolist())
  attach_contact(mesh,np.rint(ao[ids]*255).astype('u1'))
  mesh.materials.append(m.materials[0])
  ob=bpy.data.objects.new(key,mesh)
  owners[group].objects.link(ob)
  ob.location=pivot
  ob['first_triangle']=a
  ob['end_exclusive']=b
  offset+=k
 assert offset==len(idx)
 bpy.data.objects.remove(obj,do_unlink=True)
 bpy.data.meshes.remove(m)
 for image in bpy.data.images:
  if image.source!='FILE':continue
  if image.filepath.endswith('studio.exr'):image.pack()
  elif image.filepath.endswith('.tga'):
   image.filepath_raw='//'+Path(image.filepath).relative_to(path.parent).as_posix()
 for material in bpy.data.materials:
  if material.use_nodes:arrange(material.node_tree)
 for screen in bpy.data.screens:
  for area in screen.areas:
   if area.type=='VIEW_3D':
    v=area.spaces.active
    v.overlay.show_overlays=False
    v.region_3d.view_perspective='CAMERA'
    v.region_3d.view_camera_zoom=7
    v.shading.color_type='TEXTURE'
    v.shading.show_cavity=True
    v.shading.cavity_type='WORLD'
 scene.render.filepath='//Output/KAP-02'
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(path),compress=True,relative_remap=False)

"""Portable Cycles contact set. Each scene has its own lens, lights and object transforms.
All cameras look at the same LOD0 mesh datablocks and the same three packed atlases.
"""
import bpy
from Study import arrange

views=[
 ('hero','01 | NOC - graphite'),
 ('line','02 | Full kit'),
 ('rear','03 | Back'),
 ('crown','04 | N-01 - visor'),
 ('optics','05 | Q4 - mounted'),
 ('carrier','06 | N-02 - carrier'),
 ('plate','07 | N-02 - chest'),
 ('wrap','08 | N-02 - shoulder'),
 ('radio','09 | N-03 - radio'),
 ('rig','10 | N-03 - pouches'),
 ('pack','11 | N-04 - zip'),
 ('uniform','12 | Uniform'),
 ('glove','13 | Gloves'),
 ('leg','14 | Knee and thigh'),
 ('boot','15 | Boot'),
]

def save(template,draw,dest):
 assert dest.suffix=='.blend'
 scenes=[];shared=None
 for shot,title in views:
  sc=template.copy()
  sc.name=title
  shared=draw(sc,'shell-'+shot,shared)
  sc['view']=shot
  sc.render.filepath='//Output/'+shot
  sc.use_fake_user=True
  for obj in sc.objects:
   if obj.type=='MESH' and obj.data in shared.values():continue
   obj.hide_select=True
   if obj.type=='LIGHT':obj.show_in_front=False
  arrange(sc.world.node_tree)
  scenes.append(sc)
  print(sc.name,len(sc.objects),flush=True)
 bpy.context.window.scene=scenes[0]
 bpy.data.scenes.remove(template)
 for material in bpy.data.materials:
  if material.use_nodes:arrange(material.node_tree)
 for image in bpy.data.images:
  if image.source=='FILE' and image.users:
   image.pack()
   image.filepath_raw='//Textures/'+image.name
 for screen in bpy.data.screens:
  for area in screen.areas:
   if area.type=='VIEW_3D':
    v=area.spaces.active
    v.overlay.show_overlays=False
    v.region_3d.view_perspective='CAMERA'
    v.region_3d.view_camera_zoom=4
    v.shading.color_type='TEXTURE'
    v.shading.show_cavity=True
    v.shading.cavity_type='WORLD'
    v.shading.show_specular_highlight=True
    v.clip_start=.002
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,relative_remap=False)

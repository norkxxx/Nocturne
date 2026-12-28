"""One independent scene per mesh bank. Full kit in a common pose.
The 12 atlases are external, relative to the project file. No drivers or add-ons.
"""
from pathlib import Path
import bpy,os

def arrange(graph):
 # Assign one column per graph depth and leave adequate space for the UI.
 depth={}
 def walk(n,i):
  if depth.get(n,-1)>=i:return
  depth[n]=i
  for s in n.inputs:
   for link in s.links:walk(link.from_node,i+1)
 for n in graph.nodes:
  if n.type in ('OUTPUT_MATERIAL','OUTPUT_WORLD'):walk(n,0)
 row={}
 for n in graph.nodes:
  x=depth.get(n,0)
  n.location=(-330*x,row.get(x,450))
  row[x]=n.location.y-({'TEX_IMAGE':505,'BSDF_PRINCIPLED':1100,'VALTORGB':450,'TEX_NOISE':610}.get(n.type,355))

def study(original,body,pose,load,assets,dest):
 assert dest.parent==assets.parent and dest.suffix=='.blend'
 original.name='LOD 0 | 0-25 m'
 body.name='00 / Weave'
 camera=original.camera
 def prepare(s,k):
  s.use_fake_user=True
  s.render.filepath='//Output/LOD'+str(k)
  s['triangles']=sum(len(ob.data.polygons) for ob in s.objects if ob.type=='MESH' and ob.name!='Paper')
  s['atlas']=4096>>k
  s['units']='m'
  print(s.name,s['triangles'],s['atlas'],flush=True)
 prepare(original,0)
 for k,span in ((1,'25-60 m'),(2,'60-150 m'),(3,'150 m +')):
  s=original.copy()
  s.name='LOD %d | %s'%(k,span)
  for ob in list(s.collection.objects):
   if ob.type=='MESH' and ob.name!='Paper':s.collection.objects.unlink(ob)
  material=body.copy();material.name='0%d / Weave'%k
  for node in material.node_tree.nodes:
   if node.type!='TEX_IMAGE':continue
   src=node.image
   path=assets/'Distance'/str(k)/Path(src.filepath).name
   image=bpy.data.images.load(str(path),check_existing=True)
   image.alpha_mode=src.alpha_mode
   image.colorspace_settings.name=src.colorspace_settings.name
   node.image=image
  data=load(k,material)
  for key,transform in pose:
   ob=bpy.data.objects.new('L%d / '%k+key,data[key]);s.collection.objects.link(ob)
   ob.matrix_world=transform
  s.camera=camera
  prepare(s,k)
 for image in bpy.data.images:
  if image.source!='FILE':continue
  if image.filepath.endswith('studio.exr'):image.pack()
  elif image.filepath.endswith('.tga'):
   image.filepath_raw='//'+Path(image.filepath).relative_to(dest.parent).as_posix()
 for material in bpy.data.materials:
  if material.use_nodes:arrange(material.node_tree)
 arrange(original.world.node_tree)
 for screen in bpy.data.screens:
  for area in screen.areas:
   if area.type=='VIEW_3D':
    v=area.spaces.active
    v.overlay.show_overlays=False
    v.region_3d.view_perspective='CAMERA'
    v.region_3d.view_camera_zoom=5
    v.shading.color_type='TEXTURE'
    v.shading.show_cavity=True
    v.shading.cavity_type='WORLD'
    v.shading.show_specular_highlight=True
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(dest),compress=True,relative_remap=False)

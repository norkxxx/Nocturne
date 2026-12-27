"""Pack a portable modelling scene. The displayed copies reference the same shared data blocks."""
for name,loc in (('albedo',(-990,390)),('normal',(-990,30)),('finish',(-990,-340))):
 t=next(n for n in nodes if n.type=='TEX_IMAGE' and name in n.image.name)
 t.location=loc
 if name=='albedo': nodes.active=t
nm.location=(-405,20);separate.location=(-595,-345);invert.location=(-380,-530)
bs.location=(0,340);nodes.get('Material Output').location=(430,340)
for t in nodes:t.select=False
for t in sn:t.select=False
pos.location=(-1180,120);dst.location=(-970,80);fade.location=(-765,80);ramp.location=(-546,80)
light.location=(-177,60);sn['Material Output'].location=(133,20)
sn.remove(sn['Principled BSDF'])
def group(key,parent=None):
 g=bpy.data.collections.new(key)
 (parent or scene.collection).children.link(g)
 return g
def put(o,g):
 for old in list(o.users_collection):old.objects.unlink(o)
 g.objects.link(o)
stage=group('03   /   Studio')
archive=group('04   /   Inserts + wear marks')
for j,label in enumerate(('hard','soft','scuff','impact')):
 o=bpy.data.objects.new(label,data[label])
 archive.objects.link(o);o.location=(.35*(j-1.5),-.45,.25);o.hide_render=True;o.hide_set(True)
for j,side in enumerate(('Front','Back')):
 sign=1 if j else -1
 outfitGroup=group('0%d   /   %s'%(j+1,side))
 parts={k:group(side+'   /   '+k,outfitGroup) for k in ('N-01 + Q4','N-02','N-03 + N-04','Uniform','Gloves + boots')}
 obj=bpy.data.objects.new('NOCTURNE   /   '+side,None)
 outfitGroup.objects.link(obj)
 obj.empty_display_type='CIRCLE';obj.empty_display_size=.11
 obj.location=((.512 if j else -.582),-.455,0)
 bpy.context.view_layer.update()
 for o in list(scene.objects):
  if o.type!='MESH' or o.data not in data.values() or archive in o.users_collection:continue
  if o.parent or o.location.x*sign<=0:continue
  label=next(k for k,v in data.items() if v==o.data)
  key=('N-01 + Q4' if label in ('helmet','quad') else 'N-03 + N-04' if label in ('rig','pack') else 'Gloves + boots' if label in ('boot','glove','proximal','middle','tip','thumbbase','thumbmid','thumbtip') else 'Uniform' if label in ('jacket','waist','thigh','shin','sleeve','cuff') else 'N-02')
  pos=o.location.copy()
  o.parent=obj;o.location=pos-obj.location
  o.name=side+'   /   '+label+('' if label in ('helmet','quad') else '   L' if pos.x<obj.location.x-.05 else '   R' if pos.x>obj.location.x+.05 else '')
  put(o,parts[key])
  if label=='quad':o.hide_set(True);o.hide_render=True
for o in list(scene.objects):
 if o.type in ('LIGHT','CAMERA') or o.type=='MESH' and o.data not in data.values(): put(o,stage)
for g in list(bpy.data.collections):
 if len(g.objects)==0 and len(g.children)==0:bpy.data.collections.remove(g)
for o in scene.objects:o.select_set(False)
bpy.context.view_layer.objects.active=None
for screen in bpy.data.screens:
 for area in screen.areas:
  if area.type=='VIEW_3D':
   space=area.spaces.active
   space.region_3d.view_perspective='CAMERA'
   space.region_3d.view_camera_zoom=1
   space.shading.color_type='TEXTURE'
   space.shading.light='STUDIO'
   space.overlay.show_overlays=False
scene.render.filepath='//nocturne.png'
bpy.context.view_layer.update()
for label,m in data.items():
 # Clean up Blender's auto suffixes when the buffer was baked in this process.
 if bpy.data.meshes.get(label) and bpy.data.meshes.get(label)!=m:bpy.data.meshes.get(label).name='build scratch'
 m.name=label
for img in bpy.data.images:
 if img.source=='FILE' and img.packed_file:img.filepath=('//Art/Reference/' if img==guide else '//Assets/')+img.name

import mathutils
"""Optional orthographic product study made from the exported client buffers."""
for o in list(bpy.data.objects):bpy.data.objects.remove(o,do_unlink=True)
scene=bpy.context.scene
mat=bpy.data.materials.new('NOCTURNE / PBR')
mat.use_nodes=True
nodes,links=mat.node_tree.nodes,mat.node_tree.links
bs=nodes.get('Principled BSDF')
def sample(name):
 im=bpy.data.images.load(str(out/('noc-'+name+'.tga')))
 im.alpha_mode='CHANNEL_PACKED'
 if name!='albedo':im.colorspace_settings.name='Non-Color'
 t=nodes.new('ShaderNodeTexImage');t.image=im
 return t
a,n,g=map(sample,['albedo','normal','finish'])
nm=nodes.new('ShaderNodeNormalMap')
separate=nodes.new('ShaderNodeSeparateColor')
invert=nodes.new('ShaderNodeMath');invert.operation='SUBTRACT';invert.inputs[0].default_value=1
for source,socket in [(a.outputs['Color'],bs.inputs['Base Color']),(n.outputs['Color'],nm.inputs['Color']),(nm.outputs[0],bs.inputs['Normal']),(g.outputs[0],separate.inputs[0]),(separate.outputs[0],bs.inputs['Metallic']),(g.outputs[1],invert.inputs[1]),(invert.outputs[0],bs.inputs['Roughness'])]:links.new(source,socket)
sys.path.insert(0,str(art))
from ContactData import contact_fields,attach_contact
shade=contact_fields(out,0)
occ=nodes.new('ShaderNodeAttribute');occ.attribute_name='NOC_Cavity'
depth=nodes.new('ShaderNodeMath');depth.operation='MULTIPLY_ADD'
depth.inputs[1].default_value=-.48;depth.inputs[2].default_value=1
links.new(occ.outputs['Fac'],depth.inputs[0])
colour=a.outputs['Color']
for ch,strength in ((depth.outputs[0],1),(separate.outputs[1],.62)):
 mix=nodes.new('ShaderNodeMixRGB');mix.blend_type='MULTIPLY';mix.inputs[0].default_value=strength
 links.new(colour,mix.inputs[1]);links.new(ch,mix.inputs[2])
 colour=mix.outputs[0]
links.new(colour,bs.inputs['Base Color'])
sheen=nodes.new('ShaderNodeMath');sheen.operation='MULTIPLY';sheen.inputs[1].default_value=.07
links.new(separate.outputs[2],sheen.inputs[0]);links.new(sheen.outputs[0],bs.inputs['Sheen Weight'])
# Keep all nodes accessible in the packed scene.
for group in range(10):
 for nd in nodes:
  nd.location.x=min([0]+[l.to_node.location.x-315 for l in links if l.from_node==nd])
columns={}
for nd in nodes:
 x=nd.location.x
 nd.location.y=columns.get(x,450)
 columns[x]=nd.location.y-(475 if nd.type=='TEX_IMAGE' else 340)
baked={}
for source in (out/'nocturne.geo',):
 f=source.open('rb')
 def read(fmt):return struct.unpack('<'+fmt,f.read(struct.calcsize('<'+fmt)))
 magic,N=read('II')
 for i in range(N):
  key,n,m=read('12sII')
  baked[key.decode().rstrip(chr(0))]=list(struct.iter_unpack('<8f',f.read(n*32))),read(str(m)+'I')
 f.close()
data={}
for label,(flat,tris) in baked.items():
 m=bpy.data.meshes.new(label)
 if '--stage' in sys.argv and '--sheet' not in sys.argv:
  data[label]=m
  continue
 m.from_pydata([q[:3] for q in flat],[],[tris[k:k+3] for k in range(0,len(tris),3)])
 m.update()
 m.uv_layers.new()
 from array import array
 m.polygons.foreach_set('use_smooth',array('b',[1])*len(m.polygons))
 m.uv_layers.active.data.foreach_set('uv',array('f',(x for k in tris for x in flat[k][6:8])))
 m.normals_split_custom_set_from_vertices([q[3:6] for q in flat])
 attach_contact(m,shade[label])
 m.materials.append(mat);data[label]=m
def objectAt(label,base,angle,pos,scale=(1,1,1),tilt=0,roll=0,pitch=0):
 if label not in data:return None
 o=bpy.data.objects.new(label,data[label]);bpy.context.collection.objects.link(o)
 rot=mathutils.Matrix.Rotation(angle*pi/180,3,'Y')
 o.location=(V(base)+rot@V(pos))*.001;o.scale=scale
 o.rotation_euler=(rot@mathutils.Matrix.Rotation(roll*pi/180,3,'Z')@mathutils.Matrix.Rotation(tilt*pi/180,3,'Y')@mathutils.Matrix.Rotation(pitch*pi/180,3,'X')).to_euler()
 return o
load('Poses.py')
clothes='--clothes' in sys.argv
def outfit(base,angle,quad=False):
 def mount(tag,*a):
  if clothes and tag not in ('jacket','waist','sleeve','cuff','thigh','shin','boot'):return
  return objectAt(tag,base,angle,*a)
 for label in ('jacket','rig','chest'):mount(label,((0 if angle<0 else -27),0,0))
 lean=0 if angle<0 or patrol or bust else -16
 mount('waist',(lean,-326,0));mount('hip',(lean,-310,0));mount('pack',(-16 if angle>0 else 0,-31,-192),(1,1,1),180)
 # Separate pose of the neck. The receiver follows the helmet even when the head turns.
 headTurn=(-6 if angle<0 else -17) if not bust else -5
 headRot=ry(headTurn)@rx(1)
 seat=V(((-11 if angle<0 else -22) if not bust else 0,320,6))
 mount('helmet',seat,(1,1,1),headTurn,0,1)
 attach=seat+headRot@V((0,40,133))
 if quad:mount('quad',attach,(1,1,1),headTurn,0,1)
 elif '--blend' in sys.argv:
  q=mount('quad',attach,(1,1,1),headTurn,0,1);q.hide_set(True);q.hide_render=True
 for side in (-1,1):
  # Independent rotation of each arm. The shell follows the upper arm and
  # the dorsal plate follows the roll of the forearm, as on separate rig bones.
  ix=(0 if angle<0 else 2)+(side==1)
  def pair(cloth,plate,row,under=17):
   x,y,z,twist,ang,pitch=row
   # Around a single longitudinal axis, both layers share the joint.
   for label in (cloth,plate):
    if clothes and label==plate:continue
    twist0=side*(twist if label==plate else under)
    tag='plaincap' if label=='pauldron' and side<0 else label
    basis=ry(angle)@rz(ang*side)@ry(twist*side)@rx(pitch)@ry(twist0-side*twist)
    place(tag,V(base)+ry(angle)@V((x,y,z)),basis,(side,1,1))
  pair('sleeve','pauldron',[
    (-187,-24,-9,106,13.4,.8),(238,-7,7,73,14.2,-1.6),
    (-187,-3,-8,112,12.2,.3),(209,-13,0,91,13.5,-2.6)][ix])
  pair('cuff','brace',[
    (-270,-290,18,57,15,-9),(309,-278,35,27,-4,-15),
    (-288,-285,-9,129,19,4),(269,-287,-9,132,5,7)][ix])
  pair('thigh','tasset',[
    (-110,-537,0,29,10,-2),(128,-537,0,30,10,-2),
    (-119,-555,0,41,9,-2),(113,-555,0,41,10,-2)][ix])
  pair('shin','greave',[
    (-167,-926,-4,12,8,2),(191,-926,-4,13,8,2),
    (-160,-925,-4,14,6.8,2),(180,-925,-4,14,10.3,2)][ix])
  x,y,z,turn,roll,bend,curl=[
   (-309,-385,53,43.4,7,-20.4,1.23),(308,-379,78,49.2,-10.1,-16.3,1.14),
   (-324,-395,27,38,5.5,-16.7,1.18),(280,-395,34,54.6,-7.7,-18.8,1.17)][ix]
  hand(V(base)+ry(angle)@V((x,y,z)),ry(angle)@rz(roll)@ry(side*turn)@rx(bend),side,curl)
  mount('boot',([-206,224,-183,237][ix],-1193,-2),(side,1,1),side*[23,28,24,11.3][ix])
patrol='--patrol' in sys.argv
bust='--detail' in sys.argv
macro='--hands' in sys.argv
sheet='--sheet' in sys.argv
if macro or sheet:load('Layout.py')
elif patrol:
 outfit((-462,0,0),-27,True);outfit((444,0,0),146,True)
elif bust:
 outfit((-188,0,0),-19,False);outfit((188,0,0),-21,True)
else:
 if clothes:
  outfit((-452,0,0),-18);outfit((452,0,0),157)
 else:
  outfit((-584,0,0),-12);outfit((506,0,0),166)
def aim(o,p):
 f=(V(p)-o.location).normalized();r=f.cross(V((0,1,0))).normalized();u=r.cross(f);o.rotation_euler=mathutils.Matrix((r,u,-f)).transposed().to_euler()
cy=0 if macro or sheet else .235 if bust else -.57 if clothes else -.455
bpy.ops.object.camera_add(location=(0,cy+(0 if sheet or macro else .16),6))
cam=bpy.context.object;cam.data.clip_end=30;cam.data.type='ORTHO';cam.data.ortho_scale=width if macro or sheet else .723 if bust else 1.99 if clothes else 2.20 if patrol else 2.751
aim(cam,(0,cy,0));scene.camera=cam
scene.world.use_nodes=True
scene.world.node_tree.nodes['Background'].inputs[0].default_value=(.164,.15,.145,1)
scene.world.node_tree.nodes['Background'].inputs[1].default_value=.07
bpy.ops.mesh.primitive_plane_add(size=10,location=(0,-.55,-.89));back=bpy.context.object
slate=bpy.data.materials.new('warm grey');slate.diffuse_color=(.047,.043,.048,1);slate.roughness=1;back.data.materials.append(slate)
slate.use_nodes=True
sn=slate.node_tree.nodes
sl=slate.node_tree.links
pos=sn.new('ShaderNodeNewGeometry')
dst=sn.new('ShaderNodeVectorMath');dst.operation='DISTANCE';dst.inputs[1].default_value=(0,cy,-.89)
sl.new(pos.outputs['Position'],dst.inputs[0])
fade=sn.new('ShaderNodeMapRange');fade.inputs['From Max'].default_value=.65 if bust else 1.92
sl.new(dst.outputs['Value'],fade.inputs[0])
ramp=sn.new('ShaderNodeValToRGB')
ramp.color_ramp.elements[0].color=(.266,.246,.246,1)
ramp.color_ramp.elements[1].color=(.064,.061,.063,1)
sl.new(fade.outputs[0],ramp.inputs[0])
light=sn.new('ShaderNodeEmission')
sl.new(ramp.outputs[0],light.inputs[0])
sl.new(light.outputs[0],sn['Material Output'].inputs[0])
slate.cycles.emission_sampling="NONE"
back.visible_diffuse=False;back.visible_glossy=False
if not (bust or macro or sheet):
 slate=bpy.data.materials.new('Floor');slate.diffuse_color=(.21,.18,.17,1);slate.roughness=1
 bpy.ops.mesh.primitive_plane_add(size=12,location=(0,-1.347,0),rotation=(pi/2,0,0));bpy.context.object.data.materials.append(slate)
 # Seamless sweep. Blend the ground shader into a cyclorama beyond the feet.
 slate.use_nodes=True
 fnode=slate.node_tree.nodes; fl=slate.node_tree.links
 geo=fnode.new('ShaderNodeNewGeometry')
 axis=fnode.new('ShaderNodeSeparateXYZ')
 fl.new(geo.outputs['Position'],axis.inputs[0])
 grad=fnode.new('ShaderNodeMapRange');grad.inputs['From Min'].default_value=-.79;grad.inputs['From Max'].default_value=.31
 fl.new(axis.outputs['Z'],grad.inputs[0])
 fl.new(grad.outputs[0],fnode['Principled BSDF'].inputs['Alpha'])
 fnode['Principled BSDF'].inputs['Base Color'].default_value=(.24,.223,.219,1)
if not (bust or macro or sheet):
 for o in list(scene.objects):
  if o.type=='CAMERA':o.location.z=4.0;o.location.y=cy+.211;aim(o,(0,cy,0))
for xyz,power,rgb,size in [((-1.28,1.28,1.56),32,(1,.92,.85),1.36),((1.58,1.04,.74),25,(.97,.94,.91),1.05),((-1.5,.84,-.58),40,(1,.90,.85),1.24),((1.74,.34,-.53),37,(1,.91,.86),1.17),((-.95,-1.22,1.05),14,(.96,.94,1),1.03),((.40,.53,2.25),78,(1,.94,.91),2.40)]:
 bpy.ops.object.light_add(type='AREA',location=xyz);o=bpy.context.object;o.data.energy=power;o.data.shape='DISK';o.data.size=size;o.data.color=rgb;o.visible_glossy=True;aim(o,(0,-.14,0))
if not patrol:
 for sgn1 in [-1,1]:
  bpy.ops.object.light_add(type='AREA',location=(1.87*sgn1,-.38,-.05))
  tall=bpy.context.object;tall.data.energy=19;tall.data.shape='RECTANGLE';tall.data.size=.14;tall.data.size_y=2.61;tall.data.color=(.90,.92,1)
  aim(tall,(sgn1*.45,-.48,0))
if patrol:
 for o in [o for o in scene.objects if o.type=='LIGHT']:
  o.data.energy*=.49 if o.location.z>0 else 1.14
 ramp.color_ramp.elements[0].color=(.124,.126,.135,1)
 ramp.color_ramp.elements[1].color=(.016,.02,.025,1)
 for xyz,target,power,d,w,color in [
   ((.08,1.04,.68),(-.49,.12,0),29,.28,1.1,(1.,.79,.55)),
   ((-1.11,.04,.48),(-.47,-.05,0),16,.22,1.25,(.81,.9,1.)),
   ((1.24,.1,.54),(.45,-.03,.15),18,.15,1.46,(1.,.83,.69))]:
  bpy.ops.object.light_add(type='AREA',location=xyz)
  o=bpy.context.object;o.data.energy=power;o.data.shape='RECTANGLE';o.data.size=d;o.data.size_y=w;o.data.color=color
  aim(o,target)
scene.render.engine='CYCLES' ;scene.cycles.use_denoising=False;scene.cycles.samples=10 if '--draft' in sys.argv else (int(sys.argv[sys.argv.index('--samples')+1]) if '--samples' in sys.argv else 48)
scene.cycles.sample_clamp_direct=1.72
scene.cycles.max_bounces=0
scene.cycles.diffuse_bounces=0
scene.cycles.glossy_bounces=0
scene.cycles.adaptive_threshold=.035
scene.view_settings.exposure=.18 if clothes or macro or sheet else .10
scene.view_settings.look="AgX - High Contrast" 
scene.render.resolution_x=1152 if '--draft' in sys.argv else (2368 if sheet else 1800 if patrol or bust or clothes else 1728 if macro else 2160)
scene.render.resolution_y=int(scene.render.resolution_x*(1.25 if sheet else .665 if macro else .658 if bust else .875 if clothes or patrol else 2/3))
scene.render.resolution_percentage=100
if '--pixels' in sys.argv:
 full=int(sys.argv[sys.argv.index('--pixels')+1]);scene.render.resolution_y=round(full*scene.render.resolution_y/scene.render.resolution_x);scene.render.resolution_x=full
tag=('patrol' if patrol else 'sheet' if sheet else 'hands' if macro else 'clothes' if clothes else 'detail' if bust else 'suit')+('-draft' if '--draft' in sys.argv else '')
scene.render.filepath=str(out.parent/(tag+'.png'))
scene.render.use_file_extension=True;scene.render.use_overwrite=True
if '--stage' in sys.argv:load('Proof.py')
elif '--blend' in sys.argv:
 # Reference stays in the camera overlay. Never mix it into rendered frames.
 guide=bpy.data.images.load(str(art/'Reference'/'NOCTURNE.png'))
 cam.data.show_background_images=True
 layer=cam.data.background_images.new()
 layer.image=guide
 layer.display_depth='FRONT'
 layer.frame_method='FIT'
 layer.alpha=.5
 layer.show_background_image=False
 guide.pack()
 for m in data.values():m.use_fake_user=True
 for img in bpy.data.images:
  if img.source=='FILE' and img.filepath:img.pack()
 load('Arrange.py')
 bpy.context.preferences.filepaths.save_version=0
 bpy.ops.wm.save_as_mainfile(filepath=str(out.parent/'NOC-Model.blend'),compress=True)
else:bpy.ops.render.render(write_still=True)

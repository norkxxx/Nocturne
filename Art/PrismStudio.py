"""SPT Nocturne | studio lighting study using the actual .geo and material maps.
blender -b -t 8 --python-exit-code 1 --python Art/PrismStudio.py -- portrait 2560 24 output.png
"""
import sys,math,struct,bpy,numpy as np
from pathlib import Path
from mathutils import Vector as V, Matrix as M
from math import pi,radians as d
here=Path(__file__).resolve().parent
assets=here.parent/'Assets'
view,size,samples,picture=sys.argv[sys.argv.index('--')+1:][:4]
level=int(sys.argv[sys.argv.index('--level')+1]) if '--level' in sys.argv else 0
maps=assets/'Distance'/str(level) if level else assets
bpy.ops.wm.read_factory_settings(use_empty=True)
sc=bpy.context.scene
sc.render.engine='CYCLES'
sc.cycles.samples=int(samples)
sc.cycles.use_denoising=False
sc.cycles.use_adaptive_sampling=True
sc.cycles.adaptive_threshold=.062
sc.cycles.tile_size=1024 if view not in ('full','suit') else 4096
if view not in ('full','suit'):sc.cycles.denoising_input_passes='RGB_ALBEDO'
sc.cycles.adaptive_min_samples=4
sc.cycles.max_bounces=3
sc.cycles.diffuse_bounces=1
sc.cycles.glossy_bounces=2
sc.cycles.sample_clamp_indirect=1.8
sc.cycles.blur_glossy=.4
sc.render.image_settings.file_format='PNG'
sc.render.image_settings.color_mode='RGB'
sc.render.filepath=str(Path(picture).resolve())
sc.view_settings.view_transform='AgX'
sc.view_settings.look='AgX - Medium High Contrast'
sc.render.resolution_percentage=100
def graph(m):
 global nodes,links
 m.use_nodes=True
 nodes=m.node_tree.nodes
 links=m.node_tree.links
def node(k):return nodes.new('ShaderNode'+k)
def inp(sock,v):
 if isinstance(v,bpy.types.NodeSocket):links.new(v,sock)
 else:sock.default_value=v
def calc(op,a,b=0):
 n=node('Math');n.operation=op
 inp(n.inputs[0],a);inp(n.inputs[1],b)
 return n.outputs[0]
def mix(a,b,x,op='MIX'):
 m=node('MixRGB');m.blend_type=op;inp(m.inputs[0],x);inp(m.inputs[1],a);inp(m.inputs[2],b);return m.outputs[0]
def paint(name):
 m=bpy.data.materials.new(name);graph(m)
 return m,nodes.get('Principled BSDF').inputs
def sample(name):
 im=bpy.data.images.load(str(maps/('noc-'+name+'.tga')),check_existing=True)
 im.alpha_mode='CHANNEL_PACKED'
 if name!='albedo':im.colorspace_settings.name='Non-Color'
 t=node('TexImage');t.image=im
 return t.outputs
body,b=paint('NOC • armour / nylon / steel')
a,n,g=map(sample,['albedo','normal','finish'])
nm=node('NormalMap');inp(nm.inputs['Color'],n[0]);inp(nm.inputs[0],.78)
s=node('SeparateColor');inp(s.inputs[0],g[0])
inp(b['Metallic'],s.outputs[0])
inp(b['Roughness'],calc('MAXIMUM',.188,calc('SUBTRACT',.912,g[1])))
# Fine bead-blast and fibres under the strip boxes. Object-space, follows the kit.
grain=node('TexNoise');inp(grain.inputs['Scale'],2280);inp(grain.inputs['Detail'],1.2)
inp(grain.inputs[0],node('TexCoord').outputs['Object'])
bump=node('Bump');inp(bump.inputs['Distance'],.000039);inp(bump.inputs['Strength'],.31)
inp(bump.inputs['Normal'],nm.outputs[0]);inp(bump.inputs['Height'],grain.outputs[0]);inp(b['Normal'],bump.outputs[0])
ink=mix(a[0],(.865,.951,1.04,1),.85,'MULTIPLY')
occ=node('Attribute');occ.attribute_name='NOC_Cavity'
contact=calc('SUBTRACT',1,calc('MULTIPLY',.48,occ.outputs['Fac']))
ink=mix(ink,contact,1,'MULTIPLY')
ink=mix(ink,s.outputs[1],.62,'MULTIPLY')
inp(b['Sheen Weight'],calc('MULTIPLY',.153,s.outputs[2]))
inp(b['Base Color'],mix(ink,grain.outputs[0],.27,'OVERLAY'))
def optics(visor):
 m,b=paint('N-01 • amber reticle' if visor else 'Q4 • multicoated objective')
 v=node('SeparateXYZ');inp(v.inputs[0],node('TexCoord').outputs['UV'])
 def sub(a,b):return calc('SUBTRACT',a,b)
 def mul(a,b):return calc('MULTIPLY',a,b)
 def add(a,b):return calc('ADD',a,b)
 def sq(x):return mul(x,x)
 def gauss(x,c,w):return calc('POWER',2.71828,mul(-1,sq(mul(sub(x,c),1/w))))
 x=mul(sub(v.outputs[0],.125 if visor else .375),444 if visor else 168)
 y=mul(sub(v.outputs[1],.625),352 if visor else 168)
 if visor:x=mul(sub(x,3.6),1.13);y=sub(y,1.8)
 r=calc('SQRT',add(sq(x),sq(y)))
 ang=calc('ARCTAN2',y,x)
 blades=add(.5,mul(.5,calc('COSINE',add(mul(ang,19 if visor else 12),mul(r,.53)),0)))
 mask=mul(gauss(r,7.23 if visor else 11.6,2.4),add(.55,mul(.45,blades)))
 ink=mix((.005,.009,.014,1),(.38,.09,.015,1) if visor else (.009,.124,.127,1),mask)
 for radius in ([4.6,5.45,8.0,9.73,10.38,11.19] if visor else [6.25,8.61,11.86,14.01,15.72]):
  ink=mix(ink,(.39,.212,.064,1) if visor else (.32,.14,.133,1),mul(.71,gauss(r,radius,.16)))
 # Include the authored coating colour and subtle film variation.
 film=sample('albedo')[0]
 inp(b['Base Color'],mix(ink,film,.29 if visor else .53))
 inp(b['Metallic'],.38 if visor else .54)
 inp(b['Roughness'],.165 if visor else .114)
 inp(b['Coat Weight'],.21 if visor else .63);inp(b['Coat Roughness'],.153 if visor else .068)
 inp(b['Coat Tint'],(.57,.74,.91,1))
 if visor:
  ticks=calc('GREATER_THAN',calc('COSINE',mul(ang,48),0),.62)
  halo=add(gauss(r,8.97,2.11),mul(.41,gauss(r,9.1,5.4)))
  ring=add(mul(1.76,gauss(r,9.4,.46)),mul(.92,gauss(r,5.5,.18)))
  # Each emitter sits in a ten-segment carrier. Keep the centre transparent to the dark pupil.
  slot=calc('GREATER_THAN',calc('COSINE',mul(10,ang),0),-.84)
  depth=add(.24,mul(.76,slot))
  ring=mul(ring,depth)
  glint=mul(gauss(add(x,mul(.17,y)),-2.61,.91),gauss(y,2.4,1.31))
  pupil=mul(gauss(r,5.9,1.31),mul(.47,blades))
  emit=add(add(add(mul(.146,halo),ring),mul(mul(gauss(r,7.85,.73),ticks),1.72)),add(pupil,mul(1.46,glint)))
  inp(b['Emission Color'],(1,.213,.023,1));inp(b['Emission Strength'],emit)
 else:
  inp(b['Emission Color'],(.066,.636,.81,1));inp(b['Emission Strength'],mul(.056,mask))
 return m
eye=optics(True);lens=optics(False)
def rot(axis,angle):return M.Rotation(d(angle),4,axis)
def tr(v):return M.Translation(V(v))
def pose(fname):
 lines=(here/'Release'/(fname+'.stage')).read_text().splitlines()[2:]
 for q in lines:
  k,*values=q.split()
  yield k,M(np.array(list(map(float,values))).reshape(3,4).tolist()+[[0,0,0,1]])
sys.path.insert(0,str(here))
book=view=='exterior-set'

def compose(sc,view,shared=None):
 def addobj(name,data,mat):
  ob=bpy.data.objects.new(name,data);sc.collection.objects.link(ob);ob.matrix_world=mat;return ob
 P=list(pose('q4'))[:58]
 def fit(k):return next(p for key,p in P if key==k)
 Q=fit('helmet').inverted()@fit('quad')
 Qdown=list(pose('q4'))[64][1].inverted()@list(pose('q4'))[65][1]
 # Studio camera bank. Each angle uses the same source as the equipped model.
 outside=view.startswith('shell-')
 inside=view in ('lining','interior','inner','straps')
 w,h=5,4
 yaw=0;pitch=0;base=(0,0,0);dist=1.31;field=.545;focus=.13
 if view in ('gallery','portrait','full','close','raised','front','back','suit','wear','shoulder','armour','glove','rig'):
  P=[(k,tr((.188,0,0))@p) for k,p in P]
  if view not in ('raised','suit','front','full','wear','back'):P=[i for i in P if i[0]!='quad']
  if view=='front':P=[(k,fit('helmet')@Qdown if k=='quad' else p) for k,p in P]
  if view=='gallery':
   # Low camera, broad softbox and a dark-side flag. Keep the eye on the focal plane.
   w,h=4,5;base=(-.010,.149,.063);yaw=10;pitch=-4;field=.682;dist=1.48;focus=.089
  if view=='portrait':w,h=4,5;base=(-.008,.126,.055);yaw=7;field=.748;dist=1.74
  if view=='close':w,h=3,2;base=(-.029,.302,.073);yaw=3;field=.445;dist=1.04;focus=.053
  if view=='raised':w,h=4,5;base=(0,.137,.072);yaw=-14;field=.73;dist=1.78
  if view=='front':w,h=3,2;base=(-.052,.325,.105);yaw=-11;field=.442;dist=1.25;focus=.084
  if view=='back':w,h=4,5;base=(0,.035,0);yaw=160;field=.81;dist=1.96
  if view=='suit' or view=='full':
   w,h=2,3;base=(0,-.453,0);yaw=-10;field=2.122;dist=4.26;focus=.14
  if view=='armour':w,h=1,1;base=(0,-.084,.055);yaw=4;field=.975;dist=1.46;pitch=12
  if view=='glove':w,h=3,2;base=(.317,-.507,.026);yaw=65;field=.46;dist=1.17
  if view=='wear':
   P=[p for p in P if p[0] not in 'chest rig pack helmet quad hip pauldron plaincap tasset greave brace'.split()]
   w,h=4,5;field=1.02;dist=2;base=(0,-.216,0);yaw=-11
  if view=='shoulder':w,h=3,2;base=(.168,.092,.084);yaw=66;pitch=6;field=.365;dist=.86;focus=.084
  if view=='rig':w,h=3,2;base=(-.033,-.092,.147);yaw=2;pitch=5;field=.50;dist=1.26;focus=.05
 else:
  if view=='lining':P=[('helmet',M.Identity(4))];pitch=-99;yaw=-12;field=.465;dist=.89;focus=.028;base=(0,0,0)
  if view=='inner':P=[('chest',M.Identity(4))];pitch=73;yaw=24;field=.586;dist=1.08;focus=.086;base=(0,.048,0)
  if view=='straps':P=[('rig',M.Identity(4))];pitch=-56;yaw=161;field=.732;dist=1.38;focus=.07;base=(0,-.065,0)
  if view=='spacers':
   w,h=2,1
   P=[('pauldron',tr((-.164,0,0))@rot('Y',43)@rot('X',-20)),('plaincap',tr((.163,0,0))@rot('Y',-111)@rot('X',16))]
   dist=1.36;field=.685;focus=.052
  if view=='interior':
   P=[('helmet',tr((-.386,0,0))@rot('X',-101)@rot('Y',17)),('chest',tr((-.025,0,0))@rot('X',72)@rot('Y',-21)),('rig',tr((.445,.012,0))@rot('X',-67)@rot('Y',161))]
   w,h=5,2;dist=2.74;field=1.784;base=(.088,-.005,0)
  if view=='gear':
   P=[('chest',rot('Y',-28)),('pauldron',rot('Y',-28)@fit('jacket').inverted()@fit('pauldron')),('plaincap',rot('Y',-28)@fit('jacket').inverted()@fit('plaincap')),('hip',tr((0,-.31,0))@rot('Y',-28))]
   field=.735;dist=1.75;base=(0,-.139,0);w,h=4,5;pitch=9
  if view=='optic':
   P=[('quad',rot('Y',-26))];field=.324;pitch=13;dist=.738;w,h=2,1
 if view.startswith('kap'):
  # Isolate or separate original ranges for inspection, never rescale the pads.
  assert level==0
  import json
  slices=json.loads((here/'Materials'/'kap.json').read_text())
  P=[('chest',M.Identity(4))]
  if view=='kap':
   w,h=1,1;yaw=-17;pitch=12;base=(0,-.054,-.082);field=.397;dist=.874;focus=.018
  elif view=='kap-macro':
   w,h=3,2;yaw=19;pitch=-21;base=(.005,.047,-.104);field=.196;dist=.525;focus=.005
  elif view=='kap-below':
   w,h=5,4;pitch=-64;yaw=172;field=.512;dist=.87;focus=.08;base=(0,-.11,0);inside=True
  elif view=='kap-open':
   w,h=5,4;yaw=-13;pitch=7;field=.505;dist=1.03;base=(0,-.055,-.042);focus=.003
  elif view=='kap-set':
   w,h=21,9;field=1.122;dist=2.41;pitch=16;base=(0,-.04,-.083);focus=.012
  elif view=='kap-detail':
   w,h=3,2;yaw=38;pitch=21;field=.131;dist=.349;base=(.093,.01,-.084);focus=-.001
  elif view=='kap-layers':
   w,h=3,2;yaw=-44;pitch=20;field=.608;dist=1.22;base=(0,-.056,-.005);focus=.03
  else:raise ValueError(view)
 if outside:
  # real kit, one point of view per frame. Fields use the longer film edge.
  P=[(k,tr((.188,0,0))@p) for k,p in P]
  shot=view[6:]
  w,h,yaw,pitch,base,field,dist,focus,stop={
  'hero':(4,5,8,2,(-.002,.097,.067),.796,1.79,.084,17),
  'rear':(4,5,142,8,(.039,-.012,-.097),.828,1.86,.128,22),
  'wrap':(3,2,52,5,(.126,.077,.102),.452,.96,.06,18),
  'radio':(3,2,4,0,(-.047,.062,.141),.389,1.04,.046,24),
  'rig':(3,2,-9,8,(-.061,-.133,.182),.415,1.09,.025,23),
  'crown':(3,2,-64,8,(-.041,.329,.053),.425,1.04,.058,21),
  'optics':(3,2,-7,4,(-.068,.339,.133),.388,1.03,.099,28),
  'pack':(3,2,161,9,(.074,.042,-.201),.357,1.08,.054,29),
  'leg':(4,5,14,9,(.158,-.727,.078),.818,1.62,.056,24),
  'glove':(4,5,53,4,(.277,-.347,.151),.502,1.06,.044,26),
  'uniform':(4,5,13,5,(.0,-.214,0),1.01,2.38,.096,27),
  'boot':(3,2,18,6,(.200,-1.226,.112),.597,1.01,.082,28),
  'line':(2,3,-4,-1,(0,-.444,.003),2.032,4.76,.11,27),
  'carrier':(4,5,-2,7,(0,-.100,.025),.894,1.71,.12,24),
  'plate':(3,2,8,4,(-.045,.082,.132),.263,.72,.035,26),
  }[shot]
  if shot not in ('optics','line','rear'):P=[i for i in P if i[0]!='quad']
  if shot=='optics':P=[(k,fit('helmet')@Qdown if k=='quad' else p) for k,p in P]
  if shot in ('wrap','hero','crown','radio','rig','optics','plate','pack'):
   P=[i for i in P if i[0] not in 'boot thigh greave shin tasset proximal middle tip thumbtip thumbmid thumbbase glove'.split()]
  if shot=='rear':P=[i for i in P if i[0] not in ('shin','greave','boot')]
  if shot in ('leg','glove','boot'):P=[i for i in P if i[0] not in 'quad helmet chest pack pauldron plaincap'.split()]
  if shot=='boot':P=[i for i in P if i[0] in ('boot','greave','shin')]
  if shot=='pack':P=[i for i in P if i[0] in ('pack','chest','rig','jacket','hip','plaincap','pauldron','helmet','sleeve')]
  if shot=='uniform':P=[i for i in P if i[0] not in 'quad helmet chest rig pack hip pauldron plaincap tasset greave brace'.split()]
  if shot=='carrier':P=[i for i in P if i[0] in ('chest','hip','plaincap','pauldron')]
  if shot=='crown':P=[i for i in P if i[0] in ('helmet','jacket','rig','chest','pauldron','plaincap')]
 # Exclude only the off-frame extremities in tabletop and upper-body studies.
 if view in ('gallery','portrait','shoulder','rig','front','close','raised'):
  skip={'shin','greave','thigh','tasset','boot','glove','proximal','middle','tip','thumbbase','thumbmid','thumbtip'}
  P=[(k,t) for k,t in P if k not in skip]
 from ContactData import contact_fields,attach_contact
 def load_bank(level,body):
  source=assets/('nocturne.geo','nocturne.mid','nocturne.lod','nocturne.horizon')[level]
  shade=contact_fields(assets,level)
  geo={}
  with source.open('rb') as f:
   magic,n=struct.unpack('<II',f.read(8))
   assert magic==0x34434f4e
   for i in range(n):
    name,nv,ni=struct.unpack('<12sII',f.read(20));name=name.decode().rstrip(chr(0))
    if not book and not any(k==name for k,_ in P):
     f.seek(nv*32+ni*4,1);continue
    vertices=np.fromfile(f,'<f4',count=nv*8).reshape((-1,8))
    idx=np.fromfile(f,'<i4',count=ni)
    if view in ('kap','kap-open','kap-macro','kap-detail','kap-set','kap-layers'):
     assert name=='chest'
     whole=idx.reshape(-1,3)
     # Back half of the carrier cut along the coronal plane in the section view.
     if view=='kap-open':
      wall=whole[:min(q[0] for q in slices.values())]
      clip=vertices[wall,2].max(1)<-.025
      idx=np.concatenate([wall[clip]]+[whole[i:j] for key,(i,j) in slices.items() if key.startswith("Back/")]).ravel()
     else:
      idx=np.concatenate([whole[i:j] for key,(i,j) in slices.items() if view=='kap-set' or key.startswith('Back/')]).ravel()
     transforms={}
     if view=='kap-set':
      for part,x,deg in (('Back',-.171,5),('Front',.171,175),('Right',-.435,101),('Left',.435,-101)):
       transforms[part]=tr((x,0,0))@rot('Y',deg)
     for part,(i,j) in slices.items():
      move=transforms.get(part.split('/')[0])
      if view=='kap-layers':
       shift={'Welt':.192,'Spacer':.121,'Skirt':.063}.get(part.split('/')[-1],0)
       move=tr((0,0,shift))
      if move is None:continue
      ids=np.unique(whole[i:j])
      vertices[ids,:3]=vertices[ids,:3]@np.array(move.to_3x3()).T+np.array(move.translation)
      vertices[ids,3:6]=vertices[ids,3:6]@np.array(move.to_3x3()).T
     ni=len(idx)
    mesh=geo[name]=bpy.data.meshes.new(name)
    mesh.vertices.add(nv);mesh.vertices.foreach_set('co',vertices[:,:3].copy().ravel())
    mesh.loops.add(ni);mesh.loops.foreach_set('vertex_index',idx)
    mesh.polygons.add(ni//3);mesh.polygons.foreach_set('loop_start',np.arange(0,ni,3,dtype=np.int32))
    mesh.update();mesh.uv_layers.new()
    mesh.polygons.foreach_set('use_smooth',np.ones(ni//3,dtype=bool))
    mesh.uv_layers.active.data.foreach_set('uv',vertices[idx,6:].ravel())
    mesh.normals_split_custom_set_from_vertices(vertices[:,3:6].tolist())
    attach_contact(mesh,shade[name])
    mesh.materials.append(body)
    if name in ('helmet','quad'):
     mesh.materials.append(eye if name=='helmet' else lens)
     uv=(vertices[idx[::3],6:]*4).astype('int32')
     glass=(uv[:,0]+uv[:,1]*4==(8 if name=='helmet' else 9))
     mesh.polygons.foreach_set('material_index',glass.astype('int32'))
  return geo
 geo=shared if shared is not None else load_bank(level,body)
 for key,transform in P:addobj(key,geo[key],transform)
 if view=='full':dist=4.26
 cm=tr(base)@rot('Y',yaw)@rot('X',-pitch)
 cam=sc.camera=addobj('90 mm',bpy.data.cameras.new('Prism'),cm@tr((0,0,dist)))
 cam.data.lens=dist*36/field
 cam.data.dof.use_dof=True
 cam.data.dof.focus_distance=dist-focus
 cam.data.dof.aperture_fstop=19 if view in ('front','close','optic') else 24
 cam.data.dof.aperture_blades=9
 if view.startswith('kap'):cam.data.dof.aperture_fstop=40 if view in ('kap-detail','kap-macro') else 57
 sc.render.resolution_x=round(int(size)*w/max(w,h))
 sc.render.resolution_y=round(int(size)*h/max(w,h))
 sc.world=bpy.data.worlds.new('Studio');graph(sc.world)
 bg=nodes.get('Background')
 env=node('TexEnvironment')
 env.image=bpy.data.images.load(bpy.utils.system_resource('DATAFILES',path='studiolights/world/studio.exr') or '/usr/share/blender/datafiles/studiolights/world/studio.exr',check_existing=True)
 inp(env.inputs[0],node('TexCoord').outputs['Generated'])
 inp(bg.inputs[0],env.outputs[0]);inp(bg.inputs[1],.098)
 lamps={}
 def light(name,xyz,strength,c,sw,sh):
  data=bpy.data.lights.new(name,'AREA');data.energy=strength;data.color=c
  data.shape='RECTANGLE';data.size=sw;data.size_y=sh
  lamps[name]=addobj(name,data,cm@tr(xyz)@V(xyz).to_track_quat('Z','Y').to_matrix().to_4x4())
 light('Key',(-1.42,1.79,1.18),102,(1,.86,.75),1.25,1.68)
 light('Narrow return',(1.48,.71,-.62),152,(.47,.74,1),.23,1.85)
 light('Flag',(-.81,.94,-.92),123,(1,.68,.39),.72,.45)
 light('Top',(.22,1.81,-.2),69,(.9,.94,1),1.41,.7)
 light('Fill',(.86,-.39,1.55),31,(.58,.78,1),1.15,1.1)
 light('Strip',(-.74,-.29,.87),10,(.58,.82,1),.069,1.02)
 if inside:light('Return through aperture',(-.10,.10,1.31),94,(1,.91,.76),.91,.73)
 if view.startswith('kap'):
  light('Seam / rake',(.692,.243,.169),13,(.89,.944,1),.115,.765)
  light('Front / bounce',(-.41,.2,1.08),8,(1,.916,.835),.98,.8)
 if view=='gallery':
  for key,f in [('Key',.82),('Top',.41),('Narrow return',.60),('Flag',.46),('Strip',.73),('Fill',.54)]:
   lamps[key].data.energy*=f
  lamps['Key'].data.color=(1,.93,.84)
  lamps['Narrow return'].data.color=(.73,.85,1)
  lamps['Key'].data.size=1.06
  light('Edge strip',(-1.21,.39,-.44),42,(1,.82,.59),.095,1.52)
  light('Soft card',(.53,.43,1.47),19,(.78,.86,1),.55,.93)
  cam.data.dof.aperture_fstop=13
 if outside:
  # Neutral overhead silk, warm edge strip and cool metal return. A shallow
  # rectangular catchlight runs above the visor, clear of the two reticles.
  for key,f in [('Key',.78),('Top',.41),('Narrow return',.59),('Flag',.62),('Strip',.42),('Fill',.60)]:
   lamps[key].data.energy*=f
  lamps['Key'].data.color=(1,.904,.824)
  lamps['Narrow return'].data.color=(.592,.788,1)
  lamps['Key'].data.size=.975
  lamps['Key'].data.size_y=1.453
  lamps['Flag'].data.color=(1,.648,.382)
  light('Cool edge',(-.95,.42,-.28),23,(.68,.862,1),.115,1.76)
  light('Mid card',(.66,.27,1.39),15,(.84,.93,1),.53,.85)
  light('Amber bounce',(-.844,-.33,1.1),9,(1,.766,.538),.62,.68)
  if shot in ('pack','rig','uniform','boot','line','leg','glove'):
   light('Woven return',(-.79,.47,1.04),29,(1,.883,.739),.65,.91)
  if shot in ('hero','crown'):
   lamps['Key'].data.energy*=.76
   lamps['Fill'].data.energy*=.74
   light('Blade',(-.14,.86,.22),8,(.77,.86,1),1.42,.09)
  if shot in ('wrap','carrier','plate'):
   light('Rim card',(.84,.24,.29),7,(.74,.827,.91),.089,1.28)
  cam.data.dof.aperture_fstop=stop
  sc.cycles.adaptive_threshold=.035
  sc.cycles.adaptive_min_samples=min(int(samples),8)
 # A self-lit sweep with a graduated pool behind the shoulder, invisible to glossy rays.
 m,b=paint('Backdrop');o=nodes.get('Material Output')
 grad=node('VectorMath');grad.operation='DISTANCE'
 inp(grad.inputs[0],node('TexCoord').outputs['Window']);inp(grad.inputs[1],(.27,.75,0))
 ramp=node('ValToRGB');ra=ramp.color_ramp
 ra.elements[0].color=(.080,.109,.115,1);ra.elements[1].color=(.002,.003,.006,1)
 ra.elements.new(.56).color=(.017,.026,.034,1)
 if outside:
  inp(grad.inputs[1],(.68 if shot in ('hero','rear') else .24,.68,0))
  ra.elements[0].color=(.156,.168,.17,1)
  ra.elements[1].color=(.033,.043,.05,1)
  ra.elements[2].color=(.004,.006,.009,1)
 inp(ramp.inputs[0],grad.outputs['Value'])
 em=node('Emission');inp(em.inputs[0],ramp.outputs[0]);inp(o.inputs[0],em.outputs[0])
 p=bpy.data.meshes.new('Paper');p.from_pydata([(-12,-12,0),(12,-12,0),(12,12,0),(-12,12,0)],[],[(0,1,2,3)])
 p.materials.append(m);obj=addobj('Paper',p,cm@tr((0,0,-1.7)))
 obj.visible_shadow=obj.visible_diffuse=obj.visible_glossy=False
 if outside and shot in ('boot','line'):
  # Matte studio sweep at the lowest tread point. Drop off to the backing card
  # continuously beyond the feet, without changing the boot mesh or base pose.
  mesh=geo['boot']
  support=min((p@V(c)).y for name,p in P if name=='boot' for c in
              [tuple(v.co) for v in mesh.vertices if v.co.y<-.145])
  m,b=paint('Graphite sweep')
  b['Base Color'].default_value=(.028,.034,.041,1)
  b['Roughness'].default_value=.79
  b['Specular IOR Level'].default_value=.16
  pos=node('NewGeometry').outputs['Position']
  distance=node('VectorMath');distance.operation='DISTANCE'
  inp(distance.inputs[0],pos);inp(distance.inputs[1],(0,support,0))
  drop=node('MapRange')
  inp(drop.inputs['Value'],distance.outputs['Value'])
  drop.interpolation_type='SMOOTHERSTEP';drop.clamp=True
  inp(drop.inputs[1],.54);inp(drop.inputs[2],1.39)
  mx=node('MixShader')
  inp(mx.inputs[0],drop.outputs[0])
  inp(mx.inputs[1],nodes.get('Principled BSDF').outputs[0])
  inp(mx.inputs[2],node('BsdfTransparent').outputs[0])
  inp(nodes.get('Material Output').inputs[0],mx.outputs[0])
  ground=bpy.data.meshes.new('StudioFloor')
  ground.from_pydata([(-1.5,support,-1.5),(-1.5,support,1.5),(1.5,support,1.5),(1.5,support,-1.5)],[],[(0,1,2,3)])
  ground.materials.append(m)
  floor=addobj('Studio floor',ground,M.Identity(4))
  floor.visible_shadow=False
 if '--oidn' in sys.argv:sc.cycles.use_denoising=True
 if book:return geo
 if '--pads' in sys.argv:
  from KapStudy import save_pads
  assert view=='kap-set' and level==0
  save_pads(sc,sc.objects['chest'],slices,Path(picture).resolve(),assets)
 elif '--study' in sys.argv:
  from Study import study
  assert view=='full' and level==0
  study(sc,body,P,load_bank,assets,Path(picture).resolve())
 else:
  bpy.ops.render.render(write_still=True)

if book:
 from Portfolio import save
 assert level==0
 save(sc,compose,Path(picture).resolve())
else:
 compose(sc,view)

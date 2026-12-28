"""Reopen the portable studio away from the exported textures. Inspect the active kit and all cameras."""
import bpy,numpy as np,sys
from pathlib import Path
from collections import Counter
here=Path(__file__).resolve().parent
sys.path[:0]=[str(here),str(here.parent/'Art')]
from prism import read,a,counts,poses,totals
from ContactData import contact_fields
from Portfolio import views
from hashlib import sha256
shots={sc['view']:sc for sc in bpy.data.scenes}
assert len(shots)==len(bpy.data.scenes)==len(views)==15
assert not bpy.data.libraries and not bpy.data.texts
assert bpy.context.scene==shots['hero']
files={im.name:im for im in bpy.data.images if im.source=='FILE'}
assert len(files)==4 and all(im.packed_file for im in files.values()),list(files)
for k in ('albedo','finish','normal'):
 name='noc-'+k+'.tga'
 assert sha256(files[name].packed_file.data).digest()==sha256((a/name).read_bytes()).digest()
assert 'studio.exr' in files
meshes={}
for shot,title in views:
 sc=shots[shot]
 assert sc.name==title and sc.camera and sc.objects.get(sc.camera.name)==sc.camera
 assert sc.render.engine=='CYCLES' and sc.render.filepath=='//Output/'+shot
 assert sc.camera.data.dof.use_dof and sc.camera.data.dof.focus_distance>0
 assert sum(o.type=='LIGHT' for o in sc.objects)>=9
 assert max(sc.render.resolution_x,sc.render.resolution_y)==2048
 sc.view_layers[0].update()
 parts=[]
 for ob in sc.objects:
  if ob.type!='MESH' or ob.data.name.startswith(('Paper','StudioFloor')):continue
  name=ob.data.name
  parts.append(name)
  assert meshes.setdefault(name,ob.data)==ob.data
  assert np.isfinite(np.array(ob.matrix_world)).all()
 assert len(parts)>0
 if shot in ('line','boot'):
  floor=next(ob for ob in sc.objects if ob.type=='MESH' and ob.data.name.startswith('StudioFloor'))
  floor_y=floor.data.vertices[0].co.y
  for ob in sc.objects:
   if ob.type=='MESH' and ob.data.name=='boot':
    assert abs(min((ob.matrix_world@v.co).y for v in ob.data.vertices)-floor_y)<1e-5
 if shot=='rear':assert Counter(parts)['glove']==2 and 'tasset' in parts
 if shot=='line':
  assert Counter(parts)==counts
 if shot=='uniform':
  assert {'jacket','thigh','boot','sleeve'}<=set(parts) and not set(parts)&{'chest','rig','hip'}
 if shot=='carrier':assert set(parts)=={'chest','hip','plaincap','pauldron'}
 assert ('quad' in parts)==(shot in ('line','rear','optics'))
 print(title,len(parts),'instances',flush=True)
assert set(meshes)==set(counts)
bank=read(0)
fields=contact_fields(a,0)
for k,m in meshes.items():
 v,t=bank[k]
 pos=np.empty(len(m.vertices)*3,'f');m.vertices.foreach_get('co',pos)
 idx=np.empty(len(m.loops),'i');m.loops.foreach_get('vertex_index',idx)
 tex=np.empty(len(idx)*2,'f');m.uv_layers.active.data.foreach_get('uv',tex)
 c=np.empty(len(m.vertices),'f');m.attributes['NOC_Cavity'].data.foreach_get('value',c)
 assert np.array_equal(pos.reshape(-1,3),v[:,:3]),k
 assert np.array_equal(idx,t.ravel()),k
 assert np.array_equal(tex.reshape(-1,2),v[idx,6:]),k
 assert np.array_equal(np.rint(c*255),np.frombuffer(fields[k],'u1')),k
print('15 independent cameras and lighting setups, 25 mesh datablocks shared. Packed LOD0 maps, geometry, UV and contact match export.')

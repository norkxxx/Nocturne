"""Generate three closed, balanced LODs from the actual high mesh. Run after BuildModels.py -- --parts DIR.
No independent decimation of UV islands: reconnect positions *within a solid only*, carry the original
corner normals and the atlas through an error-quadric collapse, then split corners at seams again."""
import bpy,numpy as np,sys,struct
from pathlib import Path
art=Path(__file__).resolve().parent
sys.path.insert(0,str(art/'Materials'))
from Plates import refit
assets=art.parent/'Assets'
args=sys.argv[sys.argv.index('--')+1:]
meta=Path(args[0]);level=int(args[1]);out=Path(args[2])
out.mkdir(exist_ok=True,parents=True)
order='helmet quad jacket chest rig pack waist hip sleeve pauldron cuff brace thigh tasset shin greave boot plaincap glove proximal middle tip thumbbase thumbmid thumbtip'.split()
assert level in (1,2,3)
def read():
 with (assets/'nocturne.geo').open('rb') as f:
  for i in range(struct.unpack('II',f.read(8))[1]):
   key,n,k=struct.unpack('<12sII',f.read(20));name=key.decode().rstrip(chr(0))
   v=np.fromfile(f,'<f4',count=8*n).reshape(n,8)
   t=np.fromfile(f,'<i4',count=k).reshape(-1,3)
   if name in order:yield name,v,t
def uni(arr):
 return np.unique(arr.view('V'+str(arr.strides[0])).ravel(),return_index=True,return_inverse=True)[1:]
def dec(name,v,t,want):
 span=np.loadtxt(meta/(name+'.parts'),dtype=np.int32,ndmin=2)
 label=np.repeat(np.arange(len(span),dtype=np.int32),np.diff(np.r_[span[:,0],len(t)]))
 pos=v[t.ravel(),:3]
 key=np.column_stack((pos,np.repeat(label,3).astype('f')))
 take,index=uni(np.ascontiguousarray(key))
 ix=index.astype('i').reshape(-1,3)
 m=bpy.data.meshes.new(name)
 # Millimetres avoid Blender's distance epsilon at small bevels.
 m.from_pydata((pos[take]*1000).tolist(),[],ix.tolist());m.update()
 m.uv_layers.new()
 m.uv_layers.active.data.foreach_set('uv',v[t.ravel(),6:].ravel())
 normal=m.attributes.new('source_n','FLOAT_VECTOR','CORNER')
 normal.data.foreach_set('vector',v[t.ravel(),3:6].ravel())
 ob=bpy.data.objects.new(name,m);bpy.context.scene.collection.objects.link(ob)
 md=ob.modifiers.new('Reduction','DECIMATE');md.use_collapse_triangulate=True
 dg=bpy.context.evaluated_depsgraph_get()
 def evaluate(n):
  md.ratio=min(1.,(n+.42)/len(t))
  dg.update()
  return ob.evaluated_get(dg).data
 result=evaluate(want)
 if abs(len(result.polygons)-want)>1:
  result=evaluate(want+(want-len(result.polygons)))
 assert len(result.polygons)*3==len(result.loops)
 npv=len(result.vertices);npl=len(result.loops)
 def grab(seq,field,n,ty='f'):
  buf=np.empty((len(seq),n),ty);seq.foreach_get(field,buf.ravel());return buf
 co=grab(result.vertices,'co',3)/1000
 vi=grab(result.loops,'vertex_index',1,'i').ravel()
 uv=grab(result.uv_layers.active.data,'uv',2)
 norm=grab(result.attributes['source_n'].data,'vector',3)
 xyz=co[vi]
 orig=xyz.astype('d').reshape(-1,3,3)
 cross=np.cross(orig[:,1]-orig[:,0],orig[:,2]-orig[:,0])
 area=np.linalg.norm(cross,axis=1)
 face=np.repeat(cross/np.maximum(area,1e-14)[:,None],3,axis=0)
 length=np.linalg.norm(norm,axis=1)
 norm/=np.maximum(length,1e-6)[:,None]
 missing=(length<.5)|((norm*face).sum(1)<.20)
 norm[missing]=face[missing]
 uvtri=uv.reshape(-1,3,2)
 def det():
  x,y=(uvtri[:,1]-uvtri[:,0]).astype('d').T;q,r=(uvtri[:,2]-uvtri[:,0]).astype('d').T
  return abs(x*r-y*q)
 bad=det()<1.1e-15
 if bad.any():
  # A UV island can collapse against its seam. Preserve the fabric and give
  # tiny resulting faces a well-defined tangent, without losing the triangle.
  center=uvtri[bad].mean(1)
  uvtri[bad]=center[:,None,:]+np.array([[-.00008,-.00008],[.00008,-.00008],[0,.00008]])[None,:,:]
 tiles=(uv*4).astype('i')@[1,4]
 assert (tiles.reshape(-1,3)==tiles[::3,None]).all(),name
 assert (area>1e-12).all(),(name,area.min(),sum(area<=1e-12))
 assert (det()>=1.e-15).all()
 # Preserve sharp normals and atlas seams while coalescing drift on curved sheets.
 def mean(vals):
  total=np.maximum(np.bincount(vi,minlength=npv),1)
  avg=np.stack([np.bincount(vi,weights=dim,minlength=npv)/total for dim in vals.T],axis=1)
  return avg[vi]
 av=mean(norm)
 ok=(av*av).sum(1)>.992
 norm[ok]=av[ok]/np.linalg.norm(av[ok],axis=1)[:,None]
 blended=mean(uv)
 spread=np.zeros(npv)
 np.maximum.at(spread,vi,np.abs(blended-uv).max(1))
 origuv=uv.copy()
 uv[spread[vi]<.0011]=blended[spread[vi]<.0011]
 def oriented(uv):
  a,b,c=uv.astype('d').reshape(-1,3,2).transpose(1,0,2)
  return (b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(c[:,0]-a[:,0])*(b[:,1]-a[:,1])
 before=oriented(origuv)
 invalid=oriented(uv)*np.sign(before)<np.maximum(1e-15,abs(before)*.25)
 recover=np.repeat(invalid,3)
 uv[recover]=origuv[recover]
 if name=='quad':
  # Decimation changes the vertex positions of the curved objectives.
  # Recover each lens' affine projection from its authored full-resolution UVs.
  hi=(v[:,6:]*4).astype('i')@[1,4]==9
  low=tiles==9
  assigned=np.zeros(len(tiles),bool)
  for sign in (-1,1):
   for outer in (False,True):
    def group(x):return (x*sign>0)&((abs(x)>.076)==outer)
    a=hi&group(v[:,0]);b=low&group(xyz[:,0])
    projection=np.linalg.lstsq(np.c_[v[a,:3].astype('d'),np.ones(a.sum())],v[a,6:],rcond=None)[0]
    uv[b]=np.c_[xyz[b],np.ones(b.sum())]@projection
    assigned|=b
  assert np.array_equal(assigned,low) and np.min(abs(oriented(uv)))>=1e-15
  assert np.max(abs(uv[low]-[.375,.625])) < .110
 if name=='helmet':
  # Both independent inserts have the exact same boundary and tessellation.
  iseye=(tiles==8).reshape(-1,3).all(1)
  keep=np.repeat(~iseye,3)
  left=np.repeat(iseye&(xyz[::3,0]<0),3)
  flip=lambda q:q[left].reshape(-1,3,q.shape[1])[:,::-1,:].reshape(-1,q.shape[1])
  xyz=np.vstack([xyz[keep],xyz[left],flip(xyz)*np.array([-1,1,1],dtype='f')])
  norm=np.vstack([norm[keep],norm[left],flip(norm)*np.array([-1,1,1],dtype='f')])
  uv=np.vstack([uv[keep],uv[left],flip(uv)])
 data=np.column_stack([xyz,norm.round(6),uv]).astype('<f4')
 take,back=uni(np.ascontiguousarray(data))
 verts=data[take];idx=back.astype('<i4').reshape(-1,3)
 refit(name,verts,idx)
 print(name,want,len(idx),len(verts),'baduv',sum(bad),'normal',sum(missing),'min',round(area.min()*1e12,2),flush=True)
 assert len(verts)<=(305000 if name=="chest" else 115000) and len(verts)<len(v)
 bpy.data.objects.remove(ob,do_unlink=True);bpy.data.meshes.remove(m)
 return verts,idx
from collections import Counter
uses=Counter(s.split()[0] for s in (art/'Release/q4.stage').read_text().splitlines()[2:60])
assert set(uses)==set(order) and uses['jacket']==1
def targets():
 jacket=None;total=0
 for name,v,t in read():
  total+=uses[name]*len(t)
  if name=='jacket':jacket=(name,v,t)
  else:yield name,v,t,round(len(t)/2**(level+1))*2
 if len(args)>3 and 'jacket' not in args[3:]:return
 left=round(total/2**(level+1))*2
 for tag in order:
  if tag=='jacket':continue
  with (out/(tag+'.bin')).open('rb') as f:
   q,nv,ni=struct.unpack('<12sII',f.read(20))
   assert q.rstrip(b'\0').decode()==tag and not ni%3
   left-=uses[tag]*(ni//3)
 assert abs(left-len(jacket[2])/2**level)<50
 yield (*jacket,left)
for name,v,t,target in targets():
 if len(args)>3 and name not in args[3:]:continue
 dest=out/(name+'.bin')
 if dest.is_file():continue
 x,y=dec(name,v,t,target)
 with dest.open('wb') as f:
  f.write(struct.pack('<12sII',name.encode(),len(x),y.size));x.tofile(f);y.tofile(f)
if len(args)==3:
 bank=assets/('nocturne.geo','nocturne.mid','nocturne.lod','nocturne.horizon')[level]
 tmp=bank.with_suffix(bank.suffix+'.tmp')
 with tmp.open('wb') as f:
  f.write(struct.pack('<II',0x34434f4e,len(order)))
  for name in order:
   f.write((out/(name+'.bin')).read_bytes())
 tmp.replace(bank)

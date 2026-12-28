"""NOCTURNE 1.0.0 Weave • replacement kit. Blender 4.3.2, Y up, face +Z, all dimensions in mm.
blender -b -t 6 --python-exit-code 1 --python Art/BuildModels.py -- --preview
All pieces are built as solids. Studio reads exactly the exported normals, UVs and indices.
"""
import bpy,bmesh,math,sys,struct,random
from math import sin,cos,pi,sqrt,exp,radians as rad,atan2
from mathutils import Vector as V,Matrix as M
from pathlib import Path
from contextlib import contextmanager
art=Path(__file__).resolve().parent
out=art.parent/'Assets'
dataDir=out
horizon='--horizon' in sys.argv
distant=horizon or '--distant' in sys.argv
middle='--middle' in sys.argv
assert not (middle and distant)
if middle or distant:
 raise ValueError('Legacy procedural levels are retired. Use bash Art/Weave.sh for all four fitted meshes.')
grips='glove proximal middle tip thumbbase thumbmid thumbtip'.split()
models={}; model=None
clothUV={}
capUV={}
linerUV={}
# UVs in tile space for draped lining, label tape and shaped foam.
kapMaps={}
kapLayout={}
finishedFrame=False
X=M.Identity(4)
S=sin;C=cos
def name(label):
 global model
 model=label
 models.setdefault(label,[])
def rot(deg,axis='Y'):return M.Rotation(rad(deg),4,axis)
@contextmanager
def frame(x=0,y=0,z=0,yaw=0,roll=0,pitch=0,mirror=1,scale=1):
 global X
 prev=X
 X=X@M.Translation((x,y,z))@rot(yaw)@rot(roll,'Z')@rot(pitch,'X')@M.Diagonal((scale*mirror,scale,scale,1))
 try:yield
 finally:X=prev
def load(file):exec(compile((art/file).read_text(),file,'exec'),globals())
def mesh(v,faces,c=0,b=0,smooth=False,seg=1):
 # Orient before triangulation and split normals on hard joins. Small metal rims need crisp facets.
 bm=bmesh.new()
 vv=[bm.verts.new(V(p) if finishedFrame else after(model,X@V(p))) for p in v]
 for f in faces:bm.faces.new([vv[k] for k in f])
 bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces))
 bm.normal_update()
 if b and not (distant or middle):
  if seg==1 and b>=.71 and model in ('chest','greave','tasset','brace','rig','hip','pack','boot','quad','helmet','glove'):
   seg=2
  # Only spend the extra highlights on visible hard-surface radii.
  if b>=.64 and model in ('chest','greave','tasset','brace','pack','hip','helmet'):
   seg=max(seg,3)
  edges=[e for e in bm.edges if e.is_manifold and e.calc_face_angle(0)>.45]
  if edges:bmesh.ops.bevel(bm,geom=edges,offset=b,segments=seg,affect='EDGES',clamp_overlap=True)
  bm.normal_update()
 for f in bm.faces:f.smooth=bool(smooth)
 if smooth:
  for e in bm.edges:e.smooth=e.calc_face_angle(0)<(.85 if smooth==1 else 1.24)
 m=bpy.data.meshes.new(model)
 bm.to_mesh(m);bm.free();m.update()
 models[model].append((m,c))
def bridges(n,l):
 return [(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(l-1) for i in range(n)]
def skin(v,n,c,b=0,smooth=False,seg=1):
 mesh(v,bridges(n,len(v)//n)+[list(range(n-1,-1,-1)),list(range(len(v)-n,len(v)))],c,b,smooth,seg)
def slab(coords,z,d,c=0,b=.6):
 skin([(x,y,z+k*d/2) for k in (-1,1) for x,y in coords],len(coords),c,b)
def slice3(pts,thick,c=0,b=0,axis=(0,0,-1)):
 skin(pts+[tuple(V(p)+V(axis)*thick) for p in pts],len(pts),c,b)
def box(x,y,z,w,h,d,c=0,b=.55,angle=0):
 # One-pixel seam bars on the harness use a sharp profile. Keep the
 # bevels on focal parts and reserve the vertex budget for sewn details.
 if model=='rig' and min(w,h,d)<2.13:b=0
 t=rad(angle)
 slab([(x+a*C(t)-p*S(t),y+a*S(t)+p*C(t)) for a,p in ((-w/2,-h/2),(w/2,-h/2),(w/2,h/2),(-w/2,h/2))],z,d,c,b)
def plate(x,y,z,w,h,d,c=1,b=2,k=.2):
 slab([(x+a*w,y+q*h) for a,q in [(-.5,-.35),(-.39,-.5),(.39,-.5),(.5,-.35),(.5,.31),(.5-k,.5),(k-.5,.5),(-.5,.31)]],z,d,c,b)
def disk(x,y,z,r,d,c=0,n=12,b=.35):
 if distant or middle:n=min(n,8 if horizon else 14)
 elif n>=10 and model in ('quad','helmet','chest','pack','hip','brace','greave','tasset','boot'):
  n+=n//2 if r>5 else n//3
 skin([(x+r*C(i*2*pi/n),y+r*S(i*2*pi/n),z+k*d/2) for k in (-1,1) for i in range(n)],n,c,b,1)
def bolt(x,y,z,r=3):
 disk(x,y,z,r,1.3,6,10,.23);disk(x,y,z+.72,r*.56,.4,14,6,0)
def slash(x,y,z,s=1):
 for u in (-1,1):box(x+u*5*s,y,z,4.7*s,21*s,1.3,7,.25,-23)
def sgn(v,p):return math.copysign(abs(v)**p,v)
def hull(rows,c=4,n=32,sq=1,b=0,smooth=1):
 if horizon:n=min(16,n)
 skin([(x+rx*sgn(C(i*2*pi/n),sq),y,z+rz*sgn(S(i*2*pi/n),sq)) for y,rx,rz,x,z in rows for i in range(n)],n,c,b,smooth)
def cord(pts,r,c=2,n=6,loop=False):
 if middle:
  if r<(1.69 if model in grips else 1.16):return
  n=4
  if len(pts)>24 and not loop:pts=pts[:-1:2]+[pts[-1]]
 elif distant:
  if r<(4 if horizon else 2.1):return
  n=4
  if len(pts)>24 and not loop:pts=pts[:-1:3]+[pts[-1]]
 elif model in ('chest','greave','tasset','brace','pack','hip','helmet','quad','boot','waist','shin','pauldron','sleeve','cuff','thigh'):
  n+=3 if r>=1 else 2
 elif model in ('jacket','rig','glove') and r>=.7:n+=2
 pts=[V(p) for p in pts];v=[];end=len(pts)-1
 up=None
 for i,p in enumerate(pts):
  f=(pts[(i+1)%len(pts) if loop else min(i+1,end)]-pts[i-1 if loop else max(i-1,0)]).normalized()
  if up is None or abs(f.dot(up))>.97:up=f.orthogonal().normalized()
  a=f.cross(up).normalized();up=a.cross(f).normalized()
  v.extend([p+r*(a*C(j*2*pi/n)+up*S(j*2*pi/n)) for j in range(n)])
 faces=bridges(n,len(pts))
 if loop:faces.extend([(i,(i+1)%n,end*n+(i+1)%n,end*n+i) for i in range(n)])
 else:faces.extend([list(range(n)),list(range(end*n,end*n+n))])
 mesh(v,faces,c,0,1)
def rounded(w,h,r,N=4):
 r=min(r,w*.495,h*.495)
 return [(a*(w*.5-r)+r*C((i+j/N)*pi/2),b*(h*.5-r)+r*S((i+j/N)*pi/2)) for i,(a,b) in enumerate([(1,1),(-1,1),(-1,-1),(1,-1)]) for j in range(N+1)]
def pillow(x,y,z,w,h,d,c=4,r=8,edge=3,pipe=True):
 edge=min(edge,d*.44,w*.17,h*.17)
 v=[]
 for f,l in [(-1,1),(-.78,.23),(-.29,0),(.62,0),(.91,.42),(1,1)]:
  pts=rounded(w-2*l*edge,h-2*l*edge,r-l*edge*.48,1 if distant or middle else (7 if model in ("rig","jacket","glove") else 9))
  v.extend((x+a,y+q,z+f*d*.5) for a,q in pts)
 skin(v,len(pts),c,0,2)
 if pipe:cord([(x+a,y+q,z+d*.5-.25) for a,q in pts],.82,13,5,True)
def clothband(x,y,z,w,h,d,c=5):
 box(x,y,z,w,h,d,c,0 if model=='rig' and h<=13 else min(d*.32,1))
 for s in (-1,1):box(x,y+s*(h*.5-1.6),z+d*.5,w*.94,.55,.44,13,0)
def edgegrid(grid,depth,col=0,b=.5,sm=False,axis=(0,0,-1)):
 # Open wrap or shaped patch, with an inset surface and closed perimeter.
 n=len(grid[0]);L=len(grid)
 pts=[V(p) for row in grid for p in row];f=[]
 for j in range(L-1):
  for i in range(n-1):
   k=j*n+i;f.append([k,k+1,k+n+1,k+n])
 k=len(pts)
 f+=[[k+i for i in p[::-1]] for p in f]
 loop=list(range(n))+[i*n+n-1 for i in range(1,L)]+list(range(k-2,k-n-1,-1))+[n*i for i in range(L-2,0,-1)]
 f.extend([[i,j,j+k,i+k] for i,j in zip(loop,loop[1:]+loop[:1])])
 more=[p+(V(axis(p)) if callable(axis) else V(axis))*depth for p in pts]
 mesh(pts+more,f,col,b,sm)
def band(y,w,h,r,c=5,b=1,x=0,z=0):
 hull([(y-h/2,w,r,x,z),(y+h/2,w,r,x,z)],c,28,.84,b)
def line(a,b,t):return V(a).lerp(V(b),t)
def buckle(x,y,z,scale=1):
 with frame(x,y,z,scale=scale):
  for u in (-1,1):
   box(0,20*u,0,36,5,5,3,1)
   for i in (-1,1):box(16*i,u*12,0,4,16,5,3,.8)
  slab([(-17,-10),(17,-10),(17,-6),(13,-4),(13,5),(17,8),(17,11),(-17,11),(-17,8),(-13,5),(-13,-4),(-17,-6)],2,7,0,1)
  box(0,0,6,14,11,2,2,.8)
  for s in (-1,1):box(0,s*18,2,27,9,7,5,1.5)
def emit(dest=out/"nocturne.geo"):
 tmp=dest.with_suffix(dest.suffix+'.tmp')
 with tmp.open('wb') as f:
  def write(fmt,*args):f.write(struct.pack('<'+fmt,*args))
  write('II',0x34434f4e,len(models))
  for label,objects in models.items():
   flat=[];triangles=[];lookup={}
   segments=[]
   for m,col in objects:
    m.calc_loop_triangles()
    vs=[tuple(round(v*.001,6) for v in q.co) for q in m.vertices]
    lo,hi=[V(tuple(op(v[k] for v in vs) for k in range(3))) for op in (min,max)]
    if middle and col not in (7,8,9):
     short,wide,long=sorted(hi-lo)
     factor=.52 if label=='quad' else .74 if label in grips else 1
     if long<.010*factor or wide<.0036*factor or short<.0007*factor:continue
    if distant and label in distanceParts and col not in (7,8,9):
     # Discard only sub-pixel fittings. Keep glazing, insignia and shell profiles.
     e=sorted(hi-lo)
     factor=(.52 if label=='quad' else .32 if label in grips else 1)*(1.56 if horizon else 1)
     if e[2]<.026*factor or e[1]<.010*factor or e[0]<.0015*factor:continue
    if horizon and m not in capUV and m not in clothUV and col not in (7,8,9):
     # Keep closed shells intact. Dissolve shallow creases only on rigid
     # parts carrying local projections. Never collapse wrap UV seams.
     if label=='glove' and m != objects[0][0] and max(hi-lo)<.078:continue
     if len(m.polygons)>32:
      bm=bmesh.new();bm.from_mesh(m);bm.normal_update()
      bmesh.ops.dissolve_limit(bm,angle_limit=.235,verts=list(bm.verts),edges=list(bm.edges),use_dissolve_boundaries=False)
      bm.normal_update();bm.to_mesh(m);bm.free();m.update();m.calc_loop_triangles()
      vs=[tuple(round(v*.001,6) for v in q.co) for q in m.vertices]
    segments.append((len(triangles)//3,col))
    center=(lo+hi)*.5
    density=.79/max(.087,max(hi-lo))
    # Individually orient cut cloth and hard inserts. Stretch is uniform and
    # identical on the two mirrored shoulder tools. Optical and unwrapped UVs bypass it.
    key=sum((k+1)*int(round(center[k]*10000)) for k in range(3))
    # Derive the seed from dimensions / position so that optional badges do not affect it.
    key+=int(sum(hi-lo)*11000)
    vary=(col in (0,1,2,3,4,5,13,15) and max(hi-lo)<.252 and
          not (label=='chest' and len(segments)>kapStart))
    su,sv=1,1
    du0=dv0=0.
    if vary:
     su=-1 if key%2 else 1
     sv=-1 if key%7<3 else 1
     margin=(.39-.5*density*max(hi-lo))
     du0=max(0,margin)*S(key*.913)
     dv0=max(0,margin)*C(key*.761)
    corners=list(m.corner_normals);loops=m.loops
    for tri in m.loop_triangles:
     j0,j1,j2=tri.loops
     vertices=[vs[loops[j].vertex_index] for j in (j0,j1,j2)]
     a,b,c=map(V,vertices);face=(b-a).cross(c-a)
     if face.length_squared<1e-21:continue
     axis=max(range(3),key=lambda d:abs(face[d]))
     iX,iY=[(2,1),(0,2),(0,1)][axis]
     # Normalized unrolled garment coordinates. Duplicate the seam at
     # 0/1 when a triangle straddles the wrap. Caps keep regular end grain.
     layer=clothUV.get(m)
     isoline=None
     if layer:
      nrow,ncol,tileIndex=layer
      indices=[loops[j].vertex_index for j in (j0,j1,j2)]
      if len(set(j//ncol for j in indices))>1:
       cols=[j%ncol for j in indices]
       shift=max(cols)-min(cols)>ncol//2
       isoline={j:((ncol if shift and j%ncol==0 else j%ncol)/ncol,1-(j//ncol)/(nrow-1)) for j in indices}
     pad=linerUV.get(m)
     if pad:
      height,width=pad
      ids=[loops[j].vertex_index for j in (j0,j1,j2)]
      if max(ids)<height*width:
       tileIndex=4
       isoline={j:((j%width)/(width-1),1-(j//width)/(height-1)) for j in ids}
     shape=capUV.get(m)
     if shape:
      us,fs=shape
      ids=[loops[j].vertex_index for j in (j0,j1,j2)]
      if max(ids)<len(us)*len(fs):
       tileIndex=12
       isoline={j:((us[j//len(fs)]+6)/12,1-fs[j%len(fs)]) for j in ids}
     kap=kapMaps.get(m)
     if kap:
      coords,tileIndex=kap
      ids=[loops[j].vertex_index for j in (j0,j1,j2)]
      if max(ids)<len(coords):
       isoline={j:coords[j] for j in ids}
     plate_uv=printed.get(m)
     if plate_uv:
      ids=[loops[j].vertex_index for j in (j0,j1,j2)]
      if max(ids)<len(plate_uv):
       tileIndex=14
       isoline={j:plate_uv[j] for j in ids}
     keys=[]
     # Reserve atlas 4 for spacer mesh. Match visible liners to their own unrolled coordinates.
     surface=13 if col==4 and not pad else col
     for j,p in zip((j0,j1,j2),vertices):
      n=corners[j].vector
      unit=(n if n.length_squared>1e-6 else face).normalized()
      u=(surface%4+.5+du0+su*(p[iX]-center[iX])*density)*.25
      v=(surface//4+.5+dv0+sv*(p[iY]-center[iY])*density)*.25
      if surface==14:v=(3+.29+.431*(p[iY]-center[iY])*density)*.25
      # Stable visor coordinates in both eyes, independent of triangle projection.
      if label=='helmet' and col==8:
       u=(.5+(abs(p[0])-.038)/.111)*.25
       v=(2.5+(p[1]-.005)/.088)*.25
      if isoline:
       du,dv=isoline[loops[j].vertex_index]
       u=(tileIndex%4+(du if plate_uv else .11+.78*du))*.25
       v=(tileIndex//4+(dv if plate_uv else .11+.78*dv))*.25
      # KAP contrast thread, regular thread and bar tacks get their own
      # three dyed yarn lanes below the webbing tile, away from metal UVs.
      if label=='chest' and len(segments)>kapStart and col in (1,3,7):
       assert not isoline
       shift={1:.176,3:.5,7:.824}[col]
       u=(1+shift+.317*(p[iX]-center[iX])*density)*.25
       v=(1+.049+.077*(p[iY]-center[iY])*density)*.25
      if label=='quad' and col==9:
       # Invert the small toe-out on the four objective covers.
       yaw=rad(7*min((-3,-1,1,3),key=lambda d:abs(center.x-q4_axis(d)*.001- (.034*S(rad(7*d))))))
       u=(1.5+((p[0]-center.x)*C(yaw)-(p[2]-center.z)*S(yaw))/.042)*.25
       v=(2.5+(p[1]-center.y)/.042)*.25
      uv=struct.unpack('<2f',struct.pack('<2f',u,v))
      keys.append(tuple(p)+tuple(round(x,6) for x in unit)+uv)
     (u,v),(x,y),(z,w)=[q[-2:] for q in keys]
     if abs((x-u)*(w-v)-(z-u)*(y-v))<1e-15:continue
     for key in keys:
      if key not in lookup:lookup[key]=len(flat);flat.append(key)
      triangles.append(lookup[key])
   if label=='chest' and kapLayout:
    import json
    offsets=[a for a,_ in segments]+[len(triangles)//3]
    table={key:[offsets[start],offsets[end]] for key,(start,end) in kapLayout.items()}
    (art/'Materials'/'kap.json').write_text(json.dumps(table,indent=1)+'\n')
   if '--parts' in sys.argv:
    directory=Path(sys.argv[sys.argv.index('--parts')+1]);directory.mkdir(parents=True,exist_ok=True)
    (directory/(label+'.parts')).write_text(''.join(f'{a} {b}\n' for a,b in segments))
   print(label,len(flat),len(triangles)//3,flush=True)
   assert len(flat)<=(305000 if label=='chest' else 115000) and 0<len(triangles)<=(1125000 if label=='chest' else 450000)
   write("12sII",label.encode(),len(flat),len(triangles))
   for data in flat:write("8f",*data)
   write(str(len(triangles))+'I',*triangles)
 tmp.replace(dest)
if '--render-only' not in sys.argv:
 for file in ('Contour.py','Forge.py','Exterior.py','Prism.py','Helmet.py','Carrier.py','Limbs.py','Loose.py','Extremities.py'):load(file)
 # The negative-X arm has identical attachment geometry but no unit marks.
 models['plaincap']=[(m,c) for m,c in models['pauldron'] if c!=7]
 assert len(models['plaincap'])==len(models['pauldron'])-2
 emit()
if '--preview' in sys.argv:
 load('Studio.py')

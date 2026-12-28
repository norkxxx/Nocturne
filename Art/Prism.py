"""Close-up detailing in the component's own bind frame (mm). All features
are geometry in the exported meshes. Levels.py also uses these parts for LOD 1-3."""
def annulus(r1,r2,z,depth,ink,n=48):
 # Turn a thin stepped ring without placing a cap in front of the glass.
 profile=[(r1,z-depth),(r2,z-depth),(r2,z-.18),(r2-.18,z),(r1+.18,z),(r1,z-.18)]
 points=[(r*C(j*2*pi/n),r*S(j*2*pi/n),h) for r,h in profile for j in range(n)]
 mesh(points,bridges(n,len(profile))+[(n*5+j,n*5+(j+1)%n,(j+1)%n,j) for j in range(n)],ink,0,1)
def socket(r):
 disk(0,0,.13,r*1.23,.86,14,16,.12)
 annulus(r*.76,r*1.12,1.03,.86,3,18)
 disk(0,0,.79,r*.72,.6,6,12,.1)
 disk(0,0,1.12,r*.43,.24,14,6,0)
def index_arc(r,z,a,b,count,ink,long=1.6):
 for i in range(count):
  t=a+(b-a)*i/max(1,count-1)
  with frame(roll=t):
   box(0,r,z,.47 if i%4 else .86,long*(1 if i%4 else 1.6),.32,ink,0)
def prismLens(i):
 # Amber registration mark on the rotating diopter, fine cuts and an
 # interrupted metal retaining ring. Each objective keeps its full aperture.
 annulus(19.2,20.44,33.38,1.8,3,64)
 annulus(15.85,16.43,33.82,.74,7,64)
 index_arc(17.94,33.84,-20,20,9,6,.83)
 index_arc(17.94,33.84,160,200,9,3,.83)
 for t in (0,90,180,270):
  with frame(roll=t):
   box(0,20.93,31.7,3.8,2.1,1.6,14,.18)
   box(0,20.92,32.58,2.13,.81,.24,7 if t==0 else 3,0)
 for t in range(0,360,15):
  with frame(roll=t+7.5):
   box(0,25.13,11.9,.65,.82,8.35,3,0)
 for t in [0,180]:
  with frame(roll=t):
   for j in range(-4,5):
    with frame(roll=4.5*j):
     box(0,22.17,-2,.54 if j%2 else .81,2.69,3 if j%2 else 4.65,7 if j==0 else 6,0)
 gasket(0,0,5.63,23.7,.58,7,48)
 for z in (-29,-26,-22):gasket(0,0,z,22.59,.53,14,52)
def prismBridge():
 for s in (-1,1):
  with frame(mirror=s):
   with frame(18.9,q4_y+32,38,yaw=90):
    socket(4.5)
   with frame(18.5,0,13,yaw=90):socket(4.2)
   # A pair of clipped leads follows the top of the folding yoke.
   drawcord([(8,-4.2,43),(19,-.2,44),(42,-.2,44),(67,-2.2,45),(84,-5.2,46),(93.8,-7.2,47)],1.74,2)
   for x in (26,46,66):
    box(x,-2.2,44,3.9,8,7.3,1,.65)
    box(x,-2.2,47.7,2.45,3.34,.73,3,.17)
   with frame(76.8,-5.2,56):socket(2.48)
def prismShield():
 # Folded metal over the chin intake with protected vent slots.
 with frame(0,-68,154.6,pitch=4.65):
  plate(0,0,.02,28.5,52,3.1,2,.77)
  plate(0,0,1.72,24.3,46,1.7,0,.48)
  plate(0,2,2.67,19.5,31,1.12,14,.43)
  for s in (-1,1):
   for j in range(5):
    with frame(s*4.4,11-j*5.4,3.55,roll=s*19):
     box(0,0,0,9.43,2.23,1.53,1,.42)
     box(0,.66,.72,8.65,.42,.34,3,.08)
   with frame(s*6.92,-18,2.37):socket(1.47)
  box(0,19.1,2.75,9.1,1.32,.89,7,.2)
 for sign in (-1,1):
  with frame(mirror=sign):
   # Replace the empty moulded side panel with a recessed audio puck.
   with frame(103.8,-4,30,yaw=72,roll=5):
    plate(0,0,.2,27,41,5,2,.94)
    disk(0,1,2.7,13.7,4.23,0,36,.61)
    with frame(0,1,0):
     annulus(10.21,12.85,5.49,1.8,3)
     disk(0,0,5.28,9.81,1.18,14,30,.2)
     for y in range(-6,7,3):
      box(0,y,5.95,2*sqrt(8.7**2-y*y),1.18,1.1,1,.28)
     index_arc(11.51,5.54,107,225,9,6,.94)
    with frame(0,-15,2.53):socket(2.1)
   # Crown rib and narrow engraved break, directly on the curved dome.
   for n in (0,1):
    def ridge(f,u,h):
     return cap((22+20*n)+f*(8+13*n)+u*(2.9+f),.084+.63*f,h)
    patch=[[ridge(f/28,u,h*sin((.04+.92*f/28)*pi)) for u,h in ((-1,.21),(-.76,1.76),(-.41,2.03),(.44,2.02),(.78,1.67),(1,.15))] for f in range(29)]
    edgegrid(patch,2.34,0,0,1,lambda p:V((-p.x,5-p.y,-p.z)).normalized())
    cord([a[0] for a in patch],.6,14,6)
    cord([a[4] for a in patch],.36,3,6)
   # Short ribbed return at the upper edge of the visor.
   for t in range(21,43,3):
    cord([cap(t+k*.26,.036+k*.008,1.31) for k in range(5)],.53,3,6)
def prismFilter(grid):
 for lo in (.135,.385,.635):
  def pt(x,v):
   a,b=grid(lo+v*.137)[2:4]
   return line(a,b,x)+V((-.35,0,-.55))
  # Recessed slanted fins, backed by the existing black vent.
  for q in range(12):
   t=.022+q*.079
   cord([pt(t+.039*f,f) for f in (0,.5,1)],.59,3,6)
  cord([pt(f/12,.23) for f in range(13)],.41,0,6)
 for t in (.081,.9):
  with frame(*line(grid(t)[1],grid(t)[2],.36),yaw=40):socket(1.94)
def prismShoulder(j,shell,inward):
 # The decoration stays clear of the paired rank insignia.
 for side in (-1,1):
  def platePoint(u,v,h):
   return shell(side*u,v,h)
  path=[(.21,.57),(1.24,.54),(2.57,.51),(3.36,.52),(4.5,.59),(5.16,.71),(5.6,.89)]
  if j==0:
   path=[(.12,.17),(.65,.17),(1.68,.19),(2.6,.19),(3.69,.22),(4.7,.24),(5.45,.29)]
  rows=[]
  for k in range(49):
   i=min(5,k//8)
   u,v=line(path[i],path[i+1],k/8-i)
   rows.append([platePoint(u,v+f,h) for f,h in ((0,.22),(.014,1.7),(.031,2.28),(.084,2.25),(.097,1.74),(.111,.16))])
  edgegrid(rows,3,0,0,1,inward)
  cord([r[2] for r in rows],.45,3,6)
  cord([r[4] for r in rows],.61,14,7)
  # Captive ceramic fasteners and flex slots behind the edge.
  for u in (4.39,5.24):
   f=.79 if j==0 else .87
   p=platePoint(u,f,.9)
   n=(platePoint(u+.01,f,0)-platePoint(u-.01,f,0)).cross(platePoint(u,f+.01,0)-platePoint(u,f-.01,0)).normalized()
   if n.dot(p)<0:n=-n
   with frame(*p,yaw=math.degrees(atan2(n.x,n.z)),pitch=-math.degrees(math.asin(n.y))):socket(2.54)
  if j==0:
   for u in (4,4.27,4.54):
    cord([platePoint(u+.22*k/8,.54+.126*k/8,1) for k in range(9)],.81,14)
  for k in range(7):
   cord([platePoint(.26+k*.32+.115*t,.912+.018*t,.5) for t in (0,.5,1)],.50,3)
def prismChest(profile):
 # Pick up the facet profile including the changing slope of both Vs.
 def p(u,v,h):
  u=.656+.344*u
  return line(line(*profile[0][:2],u),line(*profile[1][:2],u),v)+V((0,0,h))
 patch=[[p(.06+.88*i/16,v,h) for v,h in ((.21,1.5),(.245,3),(.28,3.41),(.68,3.73),(.73,3.42),(.78,1.41))] for i in range(17)]
 edgegrid(patch,2.6,0,0,1)
 for l in (1,4):cord([q[l] for q in patch],.63,3)
 for i in range(4):
  cord([p(.64+.067*i+.086*t,.345+.263*t,3.81) for t in (0,.5,1)],.88,14)
 for i in range(2):
  cord([p(.131+.091*i+.087*t,.35+.28*t,3.88) for t in (0,.5,1)],1.26,7)
 for v in (.125,.88):
  for u in (.34,.88):
   with frame(*p(u,v,1.9),yaw=7,pitch=7):socket(1.71)
def prismCell(number):
 # Individual woven serials instead of separate raised metallic digits.
 with frame(0,16,31.76):
  box(0,0,-.5,26,14.7,2.3,2,.54)
  flat_stamp(number,22.64,12.71,1.04)
 for x in (-11,11):
  lockstitch([(x,4,31.3),(x,-6,31.6),(x,-24,31.21)],.51,4.1)
  for y in (28,34):
   box(x,y,30.85,7.2,1.06,1.87,5,0,14 if x>0 else -14)
def prismWeb(angle,y,span,h,w,bias):
 # Topstitched reinforced stretch facing. Follow the actual corrugated
 # garment instead of attaching flat plaques to its bounding cylinder.
 def pt(u,v,d=0):
  a=angle+u*span
  return surface(a,y-v*h+bias*u,1.37+3.68*S(pi*v)*max(0,1-u*u)+d)
 count=5 if middle else 12
 rows=[[pt(k/count,j/(2*count)) for k in range(-count,count+1)] for j in range(2*count+1)]
 edgegrid(rows,2.6,5,0,1,lambda p:V((-p.x,0,-p.z)).normalized())
 for s in (-1,1):
  cord([pt(.981*s,j/32,.45) for j in range(33)],.85,2)
  lockstitch([pt(.85*s,j/32,.77) for j in range(33)],.48,4.6)
 for j in range(w):
  path=[pt(i/16,.15+(.59*j/max(1,w-1))+.113*abs(i/16),.56) for i in range(-12,13)]
  cord(path,1.1,4,7)
  lockstitch([p+V((S(angle),0,C(angle)))*1.01 for p in path],.43,4.85)
def cushion(grid,depth,col,b,sm,axis):
 # Keep each pad's rounded perimeter in the original fabric. Use the full
 # breathable liner cell on the face even when the patch curves under the lip.
 edgegrid(grid,depth,col,b,sm,axis)
 linerUV[models[model][-1][0]]=(len(grid),len(grid[0]))

def linerDome():
 # A hollow crown, concentric with the ceramic exterior. Only the two
 # small discs at the zenith are capped, the bottom is open.
 n=len(theta)
 v=[cap(t,k/rings) for k in range(rings) for t in theta]
 v += [cap(t,k/14,-6) for k in range(14) for t in theta]
 L=len(v)
 faces=bridges(n,rings)+[tuple(k+n*rings for k in q) for q in bridges(n,14)]
 faces+=[(k,(k+1)%n,n*rings+(k+1)%n,n*rings+k) for k in range(n)]
 faces.extend((list(range(n*(rings-1),n*rings)),list(range(L-n,L))))
 mesh(v,faces,0,0,1)
 # Eight suspended padded sectors with an open central vent, contrasting
 # welts and raised foam. Keep a gap between adjacent insert bindings.
 for j in range(8):
  def pt(u,f,h):
   a=45*j+u*19
   return V(cap(a-360 if a>180 else a,.08+.74*f,-6.8-h))
  p=[[pt(u/3,v/9,2.4+4.4*S(pi*v/9)*(1-(u/3)**4)) for u in range(-3,4)] for v in range(10)]
  cushion(p,5.1,4,0,1,lambda q:(q-V((0,5,-5))).normalized())
  cord([pt(-.89,k/9,3.8) for k in range(10)],.86,13,4)
  cord([pt(.89,k/9,3.8) for k in range(10)],.86,13,4)
  cord([pt(k/4,.95,3.9) for k in range(-4,5)],.78,5,4)
  # Double recessed ribs on the removable cheek pads.
  for u in (-.17,.17):
   a=pi*j/4+u
   cord([(r*C(a),y-drop*max(0,S(a))**2,z+rz*S(a)) for r,y,rz,z,drop in
    [(73,-81,88,-5,13),(69,-77,83,-5,12),(68,-64,81,-5,7),(75,-36,88,-4,2)]],1.28,13,4)
 with frame(0,115,-5,pitch=90):
  disk(0,0,0,26,12,2,24,0)
  annulus(19,22,6.83,1.66,3,28)
  for j in range(-3,4):box(0,j*4,6.13,30-abs(j)*3,2,1.42,14,0)

def innerVest(rows):
 # Turn the carrier into a proper shell: rolled borders at both openings.
 n=64
 profile=rows+[(138,102,97,0,0),(134,101,96,0,0),(108,149,108,0,-3),
  (60,176,124,0,-4),(-20,172,128,0,-4),(-122,165,129,0,-4),
  (-196,155,124,0,-4),(-222,141,115,0,-4),(-225,144,118,0,-4)]
 def curve(t,y,rx,rz,x,z,h=0):
  return V((x+(rx-h)*sgn(C(t),.78),y,z+(rz-h)*sgn(S(t),.78)))
 pts=[curve(k*2*pi/n,*q) for q in profile for k in range(n)]
 mesh(pts,[tuple(i%len(pts) for i in q) for q in bridges(n,len(profile)+1)],5,0,1)
 for row in (profile[-1],profile[-2],profile[7],profile[8]):
  cord([curve(k*2*pi/n,*row) for k in range(n)],1.9,13,6,True)
 # The spacer cassettes are registered to the finished inside wall in KAP.py.
 global prismLinerCount
 prismLinerCount=len(models["chest"])

def neckPads():
 for j in range(6):
  def at(u,v,h):
   t=.21+.486*j+u*.212
   k=1-max(0,1-t/.83)**1.42
   top=143+64*k+13*(1-C(t))
   return V(((100+2*v-h)*S(t),top-6-v*(top-142),(95+2*v-h)*C(t)+3))
  p=[[at(u/6,v/6,2.2+3.46*S(pi*v/6)*(1-(u/6)**4)) for u in range(-6,7)] for v in range(7)]
  cushion(p,6,5,0,1,lambda q:V((q.x,0,q.z)).normalized())
  cord([at(u/6,0,2.8) for u in range(-6,7)],1.35,2,6)
  for u in (-.94,.94):
   cord([at(u,v/6,3.85) for v in range(7)],.82,13,5)
  for off in (-.36,0,.36):
   cord([at(off,v/6,3.1+3.4*S(pi*v/6)) for v in range(1,6)],1.38,4,5)

def carrierCushion(path,sling):
 # Each shoulder has its own inner pressure pads. A recessed join
 # between them lets the yoke bend without spanning the opening.
 for start,end in ((8,14),(15,21),(22,28),(29,33)):
  def patch(u,j,h):
   f=(j-start)/(end-start)
   return V(sling(path[j],u*25,-20-7*S(pi*f)*(1-u**4)-h))
  p=[[patch(i/4,k,0) for i in range(-4,5)] for k in range(start,end+1)]
  grid=[V(sling(path[k],0,0))-V(sling(path[k],0,-1)) for k in range(start,end+1)]
  cushion(p,9,10,0,1,lambda q:grid[min(range(len(p)),key=lambda i:(p[i][4]-q).length_squared)])
  for u in [-.92,0,.92]:
   cord([patch(u,k,.95) for k in range(start,end+1)],1.12,13 if abs(u)>.5 else 4,6)
  for k in [start,end]:
   cord([patch(i/4,k,1) for i in range(-4,5)],1.18,5,6)
def interiorBand(y,w,rx,rz):
 for mid in (.37,1.17,1.97,2.77):
  def pad(u,v,h):
   a=mid+.356*u
   k=11.4+h+2.3*(1-u**4)*(1-v**4)
   return V(((rx-k)*sgn(S(a),.8),y+v*(w*.5-5),(rz-k)*sgn(C(a),.8)))
  cushion([[pad(u/3,v/2,1) for u in range(-3,4)] for v in range(-2,3)],4,4,0,1,lambda p:V((p.x,0,p.z)).normalized())
  for v in (-.91,.91):cord([pad(u/3,v,1.92) for u in range(-3,4)],.79,13,4)

def prismSpacing(j,shell,inward):
 # The shoulder is made of three nested plates. Each contact channel
 # carries a separate compressible rail, fitted back from the lower lip.
 def p(u,v,h):
  q=shell(u,v,0)
  return q+inward(q)*h
 for k in (-4.65,-2.83,-.96,.96,2.83,4.65):
  pad=[[p(k+du*.66,.14+.647*t,7.3+2.38*(1-du**4)*S(pi*t))
       for du in (-1,-.89,-.58,0,.58,.89,1)] for t in (0,.05,.16,.34,.5,.66,.84,.95,1)]
  cushion(pad,4,4,0,1,lambda q:-inward(q))
  for i in (0,-1):cord([q[i] for q in pad],.89,2,5)
  for t in (.19,.48,.77):
   cord([p(k+.49*du,.14+.647*t,7.51+2.62*(1-(du*.76)**4)*S(pi*t)) for du in (-1,-.63,-.3,0,.3,.63,1)],.65,5,4)
 # Double-sided retaining clips pin the overlaps. Burnished outer rim and
 # a fibre washer underneath. The centre of the clip follows the bend.
 for sign in (-1,1):
  u=5.1*sign
  for dv in (0,.032):
   cord([shell(u+.64*sign*i/10,.783+dv,1.14) for i in range(-6,7)],.63,3,5)
  for r in (.64,.71):
   cord([p(u+i/16,r,7.63) for i in range(-7,8)],1.74,2,6)

def yokeFace():
 # Box-X stitching through the panel behind the front pouches, with
 # the inside return and the two short tabs clear of the service opening.
 for sign in (-1,1):
  with frame(mirror=sign):
   for j in range(3):
    with frame(42,-102-j*44,121):
     box(0,0,.72,66,35,3.8,5,0)
     for y in (-14,14):
      cord([(-30,y,-1),(0,y,-1),(30,y,-1)],.92,13,5)
      cord([(-29,y,-1.16),(29,-y,-1.16)],.81,4,5)
   for x in (11,71):
    box(x,-30,139,15,68,4,5,0)
    for dx in (-5,5):cord([(x+dx,-57,136.9),(x+dx,-3,136.9)],.67,13,5)

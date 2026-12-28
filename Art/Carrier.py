# Cut and sewn layers beneath the carrier. Perturb the actual rings at each seam.
load('Weave.py')
name('jacket')
cloth([(164,79,80,0,0,.2),(152,135,90,0,-1,.3),(130,176,107,0,-5,.5),(95,197,119,0,-7,.6),(58,193,120,0,-5,.4),(30,176,122,0,-4,1),(15,181,125,0,-2,.4),(-45,174,119,0,-8,.6),(-70,180,118,0,-8,1.1),(-90,174,115,0,-7,.6),(-145,164,108,0,-7,1),(-189,148,108,0,-4,1.7),(-201,152,110,0,-2,1.7),(-216,154,112,0,-4,.8),(-248,159,113,0,0,1.2),(-258,161,116,0,-3,.9),(-273,164,116,0,1,.6),(-302,162,112,0,1,.5),(-331,157,113,0,0,.8),(-350,153,109,0,0,.1)],4,42,.86)
load('Tailoring.py')
jacketPattern()
if not distant:prismWeb(pi,-226,.40,86,5,0)
name('chest')
# Curved lower side plates and low-profile chest shell. The front V remains visible above the rig.
if distant:hull([(-225,147,121,0,-4),(-196,161,130,0,-4),(-122,171,135,0,-4),(-20,178,134,0,-4),(63,182,130,0,-4),(110,155,113,0,-3),(140,110,103,0,0)],5,36,.78,2)
else:innerVest([(-225,147,121,0,-4),(-196,161,130,0,-4),(-122,171,135,0,-4),(-20,178,134,0,-4),(63,182,130,0,-4),(110,155,113,0,-3),(140,110,103,0,0)])
for i in [-1,1]:
 with frame(yaw=0 if i>0 else 180):
  faced([(103,84,132,11,-3),(79,132,150,26,-18),(13,149,154,32,-14),(-54,145,151,27,2),(-183,133,141,25,14),(-211,118,137,19,16)],0,19,1,1)
  # Bonded central pocket. Two convex tapered fields follow the strike
  # plate rather than crossing it as a flat rectangle.
  def carrierface(u,t,h):
   y=7-198*t-10*(1-abs(u))*(1-t)**3+9*u*u*t**4
   z=(154-11*t-5*t*t)-20*u*u
   return V((u*(142-20*t),y,z+h))
  frontPanel(carrierface,[0,.03,.063,.17,.27,.39,.5,.61,.72,.83,.94,.98,1],
     lambda t:.76+.051*S(t*pi)-.11*t**7,lambda t:6.25+2.55*S(t*pi),0)
  for side in (-1,1):
   for j in range(3):
    q=[]
    for v,l in [(0,6),(.07,10),(.18,11.4),(.77,11.3),(.91,10.2),(1,6)]:
     q.append([carrierface(side*(.045+.61*u),.134+.197*j+v*.146-.091*u,l)
       for u in (0,.12,.24,.4,.6,.81,1)])
    edgegrid(q,7,1,0,1)
    cord(q[-2],.63,3,7)
   seam([carrierface(side*.695,k/19,8.35) for k in range(2,18)],.96,2)
   for t in (.067,.869):
    with frame(*carrierface(side*.672,t,8.8),yaw=side*12):
     disk(0,0,0,5.6,2.1,2,18)
     bolt(0,0,1.1,3.7)
   for j in range(3):
    path=[carrierface(side*(.25+j*.135),t,8.2) for t in (.72,.766,.8,.844,.88)]
    cord(path,1.05,3,8)
  badge(0,-158,150,.86)
  # Two overlapping angular chevrons. The lower plane remains under the straps.
  for side in (-1,1):
   with frame(mirror=side):
    for k in (1,0):
     z=173-k*7
     y=79-36*k
     profile=[[(0,y+23.50+5.25*k,z-5),(59,y+40,z-10),(88,y+43,z-33)],
              [(0,y-24,z+1),(60,y+6,z-8),(90,y+20,z-32)],
              [(0,y-26,z-3),(60,y+3,z-11),(89,y+15,z-36)]]
     edgegrid(profile,14,1 if k==0 else 0,.72,False)
     for b in (0,1):cord(profile[b],1.14,6 if k==0 else 1)
     # Narrow stepped bevel along the strike face and shoulder hinge.
     bevel=[[tuple(line(v,w,t)+V((0,0,r))) for v,w in zip(profile[0],profile[1])] for t,r in [(0,.25),(.09,1.88),(.85,1.69),(.987,.25)]]
     edgegrid(bevel,3,3 if not k else 0,.26,False)
     cord([row[0] for row in bevel],.72,6)
     if not k:
      if not distant:prismChest(profile)
      if i>0 and side>0:chest_id(profile)
      else:witness(profile)
      seam([(0,90,170),(55,109,162),(61,111,160),(69,113,151)],.73,3)
      seam([(0,119,155),(52,123,150),(58,120,147),(72,108,144)],1.26,1)
      with frame(53,99,166,yaw=13,roll=21):bolt(0,0,0,1.6)
     else:
      seam([(1,18,161),(61,45,158),(61,59,157)],1.02,3)
      seam([(3,20,164),(48,41,159),(61,45,155)],.85,14)
     cord([row[0] for row in profile],.58,3)
     if not k:
      cord(profile[2],.71,3)
      cord([profile[0][0],profile[1][0]],.5,6)
      edgegrid([[(0,128,156),(48,128,154),(77,113,143)],[(0,94,164),(48,106,158),(77,110,148)]],9,0,.3)
      seam([(0,128,157),(49,128,155),(73,115,147)],1.2,3)
    seam([(16,6,162),(56,21,158),(68,27,154)],.93,2)
  for side in (-1,1):
   with frame(mirror=side):
    slice3([(82,72,148),(88,114,133),(134,99,113),(148,68,110),(113,57,138)],11,1,1)
    bolt(100,91,142,4)
    cord([(121,78,134),(149,42,121),(157,-19,101),(159,-106,92),(147,-190,86)],2,2)
for side in (-1,1):
 with frame(yaw=90*side):
  for j in range(3):
   y=-158+j*41
   faced([(y+16,86,178,19,-2),(y-18,86,178,19,-2)],5,12,.8,1,False)
   for x in [-48,0,48]:
    with frame(x,y,178-.002*x*x,yaw=x*.29):
     box(0,0,0,8,33,6,2,.6)
     for v in (-1,1):lockstitch([(2.3*v,-14,3.25),(2.3*v,14,3.25)],.49,4.4)
   for k in (-1,1):
    for yy in (-1,1):cord([(k*x,y+yy*13,179-.002*x*x) for x in (4,12,24,34,43)],.76,13,6)
# High collar: an open horseshoe with a zip in the notch and two sewn velcro panels.
for sign in [-1,1]:
 with frame(mirror=sign):
  if not distant and not middle:neckPads()
  ring=[]
  for j in range(26):
   t=j*pi/25
   q=1-max(0,1-t/.83)**1.42
   ring.append([((r+4)*S(t)+max(0,1-t/.35)*gap,yy+q*lift+13*(1-C(t)),(r-2)*C(t)+3) for r,yy,lift,gap in [(121,99,4,1),(120,125,9,2),(116,143,25,4),(109,143,64,7)]])
  edgegrid(ring,12,4,.9,1,lambda p:(-p.x/120,0,-p.z/120))
  cord([row[3] for row in ring],2.35,5,6)
  cord([row[2] for row in ring],.84,13,5)
  cord(ring[0],1.6,2)
  lockstitch([line(u[2],u[3],.86)+V((u[3][0]*.009,0,u[3][2]*.009)) for u in ring],.76,6.6)
  for k in range(10,25):
   cord([line(ring[k][2],ring[k][3],v) for v in (.08,.23,.44,.61,.75)],1.9,5,8)
  patch=[]
  for j in range(10):
   t=.20+j*.089
   patch.append([(119*S(t),146+q+min(1,t/.81)*35,119*C(t)+3) for q in (-11,11)])
  edgegrid(patch,4,5,.62,1,lambda p:(-p.x/120,0,-p.z/120))
  for k in (0,1):cord([row[k] for row in patch],.6,13,4)
box(0,136,121,8,33,6,2,1)
for j in range(9):box(0,126+j*4,124,4,1.7,1,3,.1)
box(0,141,126,5,11,3,3,.7);box(0,141,128,3,7,1,2,0)
# Load-bearing yoke and pouches, with the upper plate visible between straps.
for s in (-1,1):
 with frame(mirror=s):
  seam([(6,155,119),(9,164,119),(33,180,114),(78,195,90),(102,204,53),(116,210,6)],2.3,2)
  seam([(6,150,119),(27,164,116),(69,180,100),(102,191,55),(116,199,13)],1.2,13)
  seam([(76,120,146),(87,109,144),(95,104,144),(128,80,138)],1.26,3)
  with frame(51,78,152,yaw=14,roll=21):bolt(0,0,0,3.8)
for i in (-1,1):
 with frame(mirror=i):

  # Piped collar and two rows of reinforced binding on the upper edge.
  for z0,h,c0 in [(0,0,13),(-.8,-5,2),(0,-41,5)]:
   row=[]
   for n in range(34):
    t=n*pi/33
    rise=(1-max(0,1-t/.83)**1.42)
    row.append(((114+z0-h*.149)*S(t)+max(0,1-t/.35)*7,142+rise*64+13*(1-C(t))+h,(109+z0-h*.149)*C(t)+3))
   cord(row,1.31 if h==0 else .93,c0,6)
  # Panel seam between the collar and its rear flap.
  seam([(105,162,63),(118,154,18),(114,148,-38),(91,146,-78),(51,148,-108),(0,149,-118)],1.07,5)
  seam([(110,161,-26),(103,185,-51),(88,203,-69)],1.11,5)
load('KAP.py')
load('Ease.py')
name('rig')
if not distant and not middle:yokeFace()
# Open crescent bands, a front support panel, and webbing sewn into the yoke.
for sign in (-1,1):
 with frame(mirror=sign):
  for y,w,rx0,rz0 in [(-66,42,183,161),(-128,62,179,148),(-196,56,169,141)]:
   if not distant and not middle:interiorBand(y,w,rx0,rz0)
   rail=[]
   for j in range(25):
    a=pi*j/24
    rail.append([(rx0*sgn(S(a),.8),y+dy,rz0*sgn(C(a),.8)) for dy in (-w*.5,w*.5)])
   edgegrid(rail,11,5,.9,1,lambda p:(-p.x/rx0,0,-p.z/rz0))
   for b in (0,-1):cord([q[b] for q in rail],1.1,13,5)
  with frame(84,-27,156,roll=-15):pillow(0,0,0,51,117,17,5,8,2)
  with frame(83,-85,-145,yaw=180,roll=5):pillow(0,0,0,44,174,11,5,8,2)
  with frame(165,-120,71,yaw=62):pillow(0,0,0,86,158,17,5,14,4)
pillow(0,-29,148,174,83,17,4,13,4)
pillow(0,-148,131,204,154,15,4,14,3)

for side in (-1,1):
 with frame(mirror=side):
  # Sweep the binding, cushion and two welts over the very same arc.
  # Rounded cross-sections avoid the long flat cut planes under the harness.
  keys=[(75,-68,158,0),(97,14,161,4),(115,79,144,16),(135,126,114,39),(142,151,76,66),(140,160,29,85),(138,161,-26,94),(136,152,-72,117),(125,113,-124,149),(106,76,-142,166),(83,-36,-149,180)]
  def arc(k,t):
   a,b,c,d=[keys[min(len(keys)-1,max(0,k+i))] for i in (-1,0,1,2)]
   return tuple(B+.5*t*((C-A)+t*((2*A-5*B+4*C-D)+t*(3*(B-C)+D-A))) for A,B,C,D in zip(a,b,c,d))
  path=[arc(k,j/4) for k in range(len(keys)-1) for j in range(4)]+[keys[-1]]
  def sling(p,u,v):
   x,y,z,i=p
   return (x+u,y+v*S(rad(i)),z+v*C(rad(i)))
  if not distant and not middle:carrierCushion(path,sling)
  for w,h,r,off,colour,start,end in [(62,12,4,0,2,0,40),(51,6,2,5,5,0,40),(60,20,8,-13,4,8,33)]:
   vertices=[]
   for j in range(start,end+1):
    f=min(1.,(min(j-start,end-j)+.32)/3) if colour==4 else 1.
    section=rounded(w*(.82+.18*f),h*f,r*f,2)
    vertices.extend(sling(path[j],q,v+(off if colour!=4 else -4-9*f)) for q,v in section)
   skin(vertices,len(section),colour,0,2)
  for q in (-1,1):
   cord([sling(p,q*21,8.2) for p in path],.86,13)
   cord([sling(p,q*29,3.8) for p in path],1.22,5)
  # Rear ladder is tangent to the shoulder strap as it turns towards the pack.
  for j,(xx,yy,zz,tilt) in enumerate([(137,165,-51,65),(134,158,-70,53),(132,148,-89,48),(129,136,-106,42),(125,121,-123,39),(118,105,-139,30),(112,90,-147,18)]):
   with frame(xx,yy,zz,yaw=174,roll=14,pitch=-tilt):
    clothband(0,0,4,43,12,6)
    box(0,-5,7,42,1.9,1.5,3,.3)
  for j in range(7):
   with frame(*[(109,40,167),(114,56,163),(119,72,158),(125,88,150),(130,103,140),(134,117,130),(138,130,116)][j],roll=-17,pitch=16+j*4):
    clothband(0,0,0,43,11,5)
    box(0,-5,2,43,1.52,2,3,.32)
    for t in (-14,-9,9,14):box(t,3.8,2.4,3.1,.83,.94,13,0)
    for r in (-1,1):box(20*r,0,3,2,13,3,13,.4)
  with frame(103,19,179,yaw=13,roll=-19,scale=1.15):
   # Recessed dual-gate chest buckle. Webbing captured between transverse rods.
   pillow(0,2,2,31,58,8,5,4,2,False)
   for e in (-1,1):
    box(0,22*e,6,36,4,6,6,.72)
    box(0,19*e,8,26,6,6,2,.82)
    box(0,20*e,11,26,1,1,13,.1)
    for k in (-1,1):box(k*17,e*17,6,3.8,13,5.3,3,.6)
    box(0,13*e,8,34,4,5,6,.57)
    box(e*14,0,7,5,18,6,14,.82)
   slab([(-17,11),(17,11),(16,7),(12,4),(12,-4),(16,-7),(17,-11),(-17,-11),(-16,-7),(-12,-4),(-12,4),(-16,7)],10,6,3,.77)
   for e in (-1,1):box(16*e,0,11,2.7,12,4,6,.66)
   box(0,0,13,19,14,1.05,3,.4)
   for i in (-1,1):cord([(i*13,-11,13.2),(i*10,-6,13.38),(i*10,5,13.38),(i*14,10,13.2)],.71,6,6)
   # Split tongue and exposed latch shoulders.
   for r in (-1,1):
    box(9*r,0,13.66,1.3,13,1.3,1,0)
    box(13*r,0,12.41,1.7,8,1.5,2,0)
    box(0,9*r,13.17,26,1,1,1,0)
    for k in (-1,1): box(12*r,18*k,10.43,1,6,1,13,0)
  # Curved secondary stays between the front harness and the waist strap.
  for u in (0,1):
   seam([(94+u*12,-6,161),(106+u*12,-29,153),(124+u*12,-58,134),(148+u*12,-83,116),(151+u*12,-109,104)],1.36,13)
  edgegrid([[(x,y,z),(x+11,y+4,z-3)] for x,y,z in [(94,-6,161),(106,-29,153),(124,-58,134),(148,-83,116),(151,-109,104)]],5,5,.79,1)
  # Side pockets, zip tracks, layered webbing.
  with frame(184,-206,108,yaw=46,roll=-5,scale=.904):
   pillow(0,0,0,93,135,76,4,23,9)
   for z in [19,26]:
    arc=rounded(90,134,21,5)
    cord([(x,y,z) for x,y in arc],1.4,2,6,True)
   pillow(0,0,37,77,122,26,5,18,4)
   for j in range(3):
    clothband(0,-32+30*j,51,69,22,4,4)
    box(0,-32+30*j,54,4,20,2,2,.3)
   # Vertical zipper track and a single long stamped pull.
   # Folded corner reinforcement on the pocket, with short bartacks.
   for v in (-1,1):
    cord([(v*25,53,49),(v*31,45,50),(v*33,-39,50),(v*28,-49,48)],1.1,1,6)
    for yy in (-31,-2,28):
     for b in (-1,1):box(16*v,yy+b*8,53.42,19.5,.9,1,13,0)
   with frame(-30,20,54):
    box(0,-6,0,6,67,4,2,.77)
    box(0,15,3,8,13,5,3,.72)
    seam([(-2,17,6),(-4,-9,8),(3,-9,8),(3,17,6)],1.26,6)
   for j in [-1,1]:
    box(j*10,66,34,5,7,14,3,.72)
    cord([(j*10,68,39),(j*12,68,54),(j*17,54,57),(j*15,49,57)],1.35,2)
  # Curved tightening strap from side plate to rear adjuster.
  strap=[]
  for j,(xx,zz) in enumerate([(163,96),(183,79),(202,62),(210,46),(213,20),(214,-12),(211,-36),(203,-55),(175,-76),(160,-83)]):
   strap.append([(xx,-92+dy+3*C(j*.61),zz) for dy in (-19,-16,16,19)])
  edgegrid(strap,15,2,.77,1,(-1,0,0))
  for j in (0,-1):cord([q[j] for q in strap],1.3,5)
  for j in (1,2):cord([q[j] for q in strap],.7,13)
  with frame(203,-94,59,yaw=48,roll=90):
   clothband(0,0,1.1,38,46,8,5)
   buckle(0,0,4.8,1.12)
  with frame(199,-122,37,yaw=67,pitch=-6):
   pillow(0,0,-6,67,61,23,2,10,3.8,False)
   pillow(0,0,3,44,55,7,5,7,2,False)
   for x in (-17,17):cord([(x,21,6.65),(x,-22,6.65)],.83,13,5)
# Radio, push key, channel wheel, strain relief and curled lead.
with frame(135,104,181,yaw=14,roll=-21,pitch=15,scale=1.219):
 with frame(-12,41,0,pitch=-90):
  disk(0,0,0,7,7,2,28)
  gasket(0,0,2.2,6.7,.67,3,22)
  for i in range(14):
   a=i*pi/7
   box(7*C(a),7*S(a),-.2,1.93,1.23,5,0,.21,i*180/7)
  box(0,1,3.43,1.55,8,.95,6,.22)
 for v in (-1,1):disk(9*v,22,18.33,1.45,1.18,7 if v==1 else 14,12,.28)
 for j in range(5):box(-27.9,2+3*j,0,2,1.2,7.6,3,.19)
 pillow(0,0,0,47,63,29,2,6,3)
 pillow(0,1,15,41,52,6,0,4,.98,False)
 for v in [-1,1]:box(v*19,0,18,2,44,2,3,.35)
 for i in range(7):
  box(0,17-i*5.45,18,32,2.88,3,1,.67)
  box(0,17.92-i*5.45,19.36,30,.53,.45,3,0)
 for k in (-1,1):
  for j in (-1,1):disk(16*k,22*j,18,1.46,1.5,3,8,0)
 box(-26.6,8,0,3,17,9,2,.61)
 for q in [-1,1]:
  with frame(q*12,36,0,pitch=-90):disk(0,0,0,6,13,3,10)
 with frame(13,73,-1,pitch=-90):disk(0,0,0,3.7,76,2,12);disk(0,0,38,3.55,4,3,10)
 box(-24,10,1,5,21,12,3,1)
for s in (-1,1):
 with frame(s*42.1+2.7,-28.3,174,yaw=s*6,roll=-s*1.95,scale=1.075):
  # Inflated clamshell pockets, a radiused flap front and a return underneath.
  pillow(0,1.1,4,72.9,68,41,4,14,5,True)
  pillow(0,14.4,20.2,70,34,10,4,10,3,False)
  flap=[(-32,25,26),(-25,32,26),(24,32,26),(33,26,26),(32,7,28),(27,3,28),
        (16,2,29),(-18,1,29),(-28,3,28),(-33,8,27)]
  leather_patch(flap,8,5,13,6.1)
  cord([(-30,9,29),(-24,6.5,30.1),(0,5.5,31.0),(24,7,30.1),(30,10,29)],1.26,1,6)
  pillow(0,-14,24,61,23,5,5,5,1.8,False)
  for y in (-23,-6):
   cord([(-28,y,25),(-20,y,26.8),(1,y-.51,27.1),(20,y,26.8),(29,y,25)],.58,13,5)
  cord([(-32,13,26.8),(-31.5,23,27.3),(-27.6,29.2,27.4),(-21,30.7,27.2),(21,30.7,27.2),(27.6,29.2,27.4),(31.5,23,27.3),(32,13,26.8)],1.15,3,7)
  cord([(-27,10,29.96),(-16,9,30.47),(0,8.5,31),(16,9.7,30.46),(28,11,29.96)],.76,3,6)
  for uu in (-1,1):
   cord([(uu*32,7,27),(uu*33,-1,25),(uu*33,-21,23.4),(uu*29,-27,23.9)],.81,1,6)
   for kk in range(7):
    box(uu*(5+3.1*kk),27,28.46,1.94,.96,1.52,13,0)
  # Recessed narrow buckle with two open rectangular loops and a downturned tab.
  box(0,-5,30,11.8,40,5,2,1.17)
  for y in (-16.4,6.2):
   cord([(-5.4,y-4.1,33.2),(-5.4,y+4.4,33.2),(-4.3,y+5.6,33.2),(4.1,y+5.6,33.2),(5.4,y+4.4,33.2),(5.4,y-4.1,33.2)],1.34,3,7,True)
  box(0,-5.7,34,8.1,17,3.8,0,1)
  box(0,-3.3,36,6.9,5.2,1.2,1,.22)
  box(0,-17.1,34,5.7,9,2.1,2,.4)
  for u in (-1,1):
   for j in range(4):box(u*(26-j*.29),11+4.5*j,29.3,1.04,2.8,1.2,13,0)
   box(21*u,-14,26.7,1.1,15,.8,4,0)
  for k in (-1,1):box(0,5.22*k-5,35.8,8,.95,1.26,3,0)
  if s>0:
   disk(1,-10,36,4.1,4.7,2,12,.24)
   disk(1,-10,38.2,3,1.43,3,10,.23)
# Five fanned magazine cells. Curved round the chest in both planes.
load('ChestRig.py')
# Spiral handset lead and the retaining loops on the sternum.
cord([(147,76,184),(137,42,187),(133,-7,185),(128,-19,192),(128,-24,198)]+[(128-69*(i/112)**1.52+3.24*S(i*1.17)*C(i*.023),-26-31.4*S(2.62*i/112)+3.25*S(i*1.17)*S(i*.023),199+12*S(i*.013)+3.81*C(i*1.17)) for i in range(113)]+[(52,-40,214),(46,-39,216)],1.60,2,7)
with frame(48,-38,214,yaw=83,roll=17):
 for j in range(3):disk(0,0,3.1*j,4.26-.26*j,2.9,2 if j else 3,9,0)
for s in [-1,1]:
 with frame(172*s,-92,115,yaw=40*s,roll=90):
  clothband(0,0,0,32,82,12,5);buckle(0,0,9,1.01)
 for t in (0,1):seam([(77*s+3*t,12,177),(99*s+3*t,66,156),(119*s+3*t,115,128),(136*s+3*t,145,98)],.86,13)
cord([(146,-182,139),(137,-182,151)]+[(136-20*t+2.55*C(t*71),-182-71*t+2.22*S(t*71),155+12*t+2.77*S(t*71)) for t in (j/49 for j in range(50))]+[(108,-260,160)],1.76,2,6)
name('pack')
pillow(0,0,-12,225,329,120,5,57,16)
pillow(0,0,24,216,330,95,4,58,15)
for z in [36,47,51]:
 cord([(x,y,z) for x,y in rounded(219,334,57,6)],2.3 if z==47 else 1.4,2 if z!=51 else 13,6,True)
pillow(0,-5,72,191,298,55,4,46,12)
for z in [75,80]:
 cord([(x,y,z) for x,y in rounded(193,293,39,6)],1.8,2,6,True)
for y in (-79,-39,1,41):
 clothband(0,y,101,154,29,5,5)
 for x in (-31,27):
  box(x,y,104,4,30,3,4,.65)
  box(x,y,105,.72,28,.78,13,.1)
  for k in range(-2,3):
   for r in [-1,1]:box(x+r*1.65,y+5*k,105.55,.97,2.6,.89,1,0,10*r)
 for side in (-1,1):
  cord([(x,y+side*12.42,103.75) for x in range(-75,76,15)],.54,13,6)
  box(side*73,y,104,4,28,2,4,.55)
  box(side*73,y,105,1.0,23,1.0,13,0)
# Curved lower gusset and double welt on the front access compartment.
for y in (-113,-108):
 cord([(-78,y+9,97),(-65,y+3,99),(-35,y,100),(0,y,101),(35,y,100),(65,y+3,99),(78,y+9,97)],.97,2,6)
for dx in (-43,36):
 cord([(dx,59,100),(dx,96,100),(dx,124,99)],.78,13,6)
for j in (-1,1):
 cord([(j*51,172,13),(j*49,190,13),(j*40,195,13),(0,195,13)],6,5)
 for z,y in [(85,141),(53,169)]:
  with frame(j*9-12,y,z,roll=-4+3*j):
   box(0,-12,7,9,16,19,3,1)
   box(0,-30,18,8,35,3,3,1.0)
   box(0,-32,20,4,21,1.3,14,.5)
   disk(0,-18,20,2.3,1.7,6,10,.26)
   disk(0,-18,21,1.35,1.1,14,10,.1)
   for yy in (-40,-33,-26):box(0,yy,21,3.3,1.2,.9,1,0)
   cord([(0,-8,15),(j*5,-17,18),(j*5,-46,17),(0,-51,18),(-j*4,-45,19),(-j*3,-19,18)],1.1,3,5)
 for y in (-78,65):
  with frame(j*109,y,42,yaw=j*60):
   clothband(0,0,0,112,30,9,5)
   with frame(-22*j,0,8,roll=90):
    buckle(0,0,0,1.06)
   for q in (-1,1):box(q*13,0,13,4,33,5,3,.6)
 for y in (-85,52):
  with frame(j*96,y,-20,yaw=j*89):
   pillow(0,0,0,90,120,51,5,15,7)
for j in (-1,1):
 with frame(mirror=j):
  seam([(0,134,100),(53,134,100),(75,127,99),(87,108,97),(88,-107,97),(77,-127,98),(54,-139,98),(0,-139,99)],1.18,13)
  seam([(0,130,100),(52,130,100),(72,124,99),(84,104,98),(84,-107,98),(75,-125,98),(54,-136,98),(0,-136,99)],.84,2)
  seam([(0,141,96),(55,141,92),(82,134,88),(95,119,79),(99,82,72),(99,-104,73),(84,-131,72),(65,-144,76),(0,-146,79)],1.4,2)
  for z in (77,87):
   for j1 in range(20):
    y=103-j1*10
    box(95,y,z,4,3.7,2.6,3,0,9)
for j in (-1,1):
 with frame(mirror=j):
  for y in (46,-76):
   with frame(134,y,11,yaw=77):clothband(0,0,0,120,31,9)
   with frame(105,y,-57,yaw=159):clothband(0,0,0,87,31,12)
   with frame(112,y,79,yaw=30,roll=90):
    clothband(0,0,0,36,91,9,5);buckle(0,0,4,.93)
    for k in (-1,1):box(k*16,0,9,3,33,3,6,.45)
  for y in (-104,75):
   with frame(97,y,-18,yaw=84):clothband(0,0,30,87,31,9,5)
  seam([(0,153,95),(53,149,93),(83,137,90),(95,108,89),(96,-99,88),(91,-125,87),(68,-145,86),(0,-151,87)],2.12,1)
# External shock cord crosses three webbing courses. Individual channels
# cross at different depths and turn into keeper loops at the ends.
for s in (-1,1):
 for y in (41,1,-39,-79):
  with frame(s*68,y,106):
   pillow(0,0,0,12,23,6,2,2,1,False)
   disk(0,0,3.3,4.1,2,3,20)
   gasket(0,0,4.1,2.75,.8,14,20)
 for j in range(3):
  y=41-j*40
  drawcord([(68*s,y,109),(60*s,y-4,112),(0,y-20,114+s*2.64),(-60*s,y-36,112),(-68*s,y-40,109)],2.3,2,5)
 drawcord([(68*s,41,110),(62*s,56,109),(8*s,74,108),(4*s,65,112),(5*s,52,115)],2,2,5)
 for y in (-83,45):
  with frame(s*87,y,88,yaw=s*41):lockstitch([(0,-28,3),(0,28,3)],.81,6)
for x in (-5,5):disk(x,73,109,5.65,11,0,20)
box(0,73,109,10,11,11,2,1.35)
for y in (70,73,76):box(0,y,114.4,13,1.24,2,3,.25)
badge(0,-124,99,1.03)
pack_cover()
name('waist')
cloth([(78,149,106,0,-2,.25),(36,158,113,0,-2,.3),(0,164,119,0,-1,.4),
 (-45,175,124,0,-1,.65),(-73,173,118,0,-2,.72),(-106,146,101,0,-1,.43),
 (-134,86,75,0,-2,.25),(-155,48,53,0,-2,.12)],4,34,.86)
waistPattern()
name('hip')
# Hollow waist belt. Closed annular section, no disc across the opening.
for width,radius,height,thickness,c in [(184,142,63,13,5),(187,146,39,5,2)]:
 section=rounded(thickness,height,2,3)
 n=24 if horizon else 64 if distant else 96
 v=[((width+q-thickness/2)*sgn(C(t*2*pi/n),.84),h,(radius+q-thickness/2)*sgn(S(t*2*pi/n),.84)) for t in range(n) for q,h in section]
 m=len(section)
 mesh(v,[tuple(i%(n*m) for i in face) for face in bridges(m,n+1)],c,0,2)
# Front and back suspension webbing runs into the carrier hem.
for sign in (-1,1):
 for direction in (-1,1):
  with frame(mirror=sign,yaw=0 if direction>0 else 180):
   web=[[(x+t,y,z-t*.34) for t in (-18,0,18)] for x,y,z in [(88,0,126),(87,26,129),(81,66,125),(74,102,120),(68,135,111)]]
   edgegrid(web,10,5,1.6,1)
   for k in (0,2):cord([q[k] for q in web],1.22,13)
   with frame(84,45,128,yaw=18,roll=8):
    for side in (-1,1):
     box(side*20,0,0,4,24,7,3,.8)
     box(0,side*11,0,42,4,7,3,.8)
    clothband(0,0,2,36,13,6)
for s in [-1,1]:
 with frame(mirror=s):
  with frame(137,-1,110,yaw=45,roll=90):
   buckle(0,0,3,1.17)
  for y in (-17,16):cord([(98,y,136),(141,y,108),(169,y,75),(188,y,19),(185,y,-24)],1.3,5)
  with frame(121,1,125,yaw=29,roll=90):
   clothband(0,0,0,38,61,13,5)
   buckle(0,0,9,1.27)
   for e in [-1,1]:box(e*19,3,14,5,33,5,3,.8)
# Suspended groin protector. Separate short hangers, broad lower panel with
# rounded corners, and an inset curved strike face. No non-planar n-gons.
for side in (-1,1):
 with frame(mirror=side):
  tab=[[(x+t,y,z-t*.20) for t in (-15,0,15)] for x,y,z in [(57,27,145),(57,-17,150),(54,-48,159),(51,-91,162)]]
  edgegrid(tab,10,5,1.3,1)
  with frame(57,-3,151,yaw=12):
   for j in (-1,1):
    box(j*16,0,0,4,34,8,3,1)
    box(0,j*15,0,34,4,8,3,1)
   clothband(0,0,3,30,17,6)
   bolt(0,0,8,3.6)
def apron(u,t,inset=0,lift=0):
 # The upper edge is below the belt. The bottom clears the inseam.
 y=-53-inset-t*(182-2*inset)
 w=87-27*(t*t*(3-2*t))-inset*.84
 y+=(16*t**5-8*(1-t)**5)*abs(u)**3
 x=u*w
 z=175+7*S(pi*t)-13*t*t-17*u*u*(1-.46*t)+lift
 return V((x,y,z))
for inset,lift,depth,c in [(0,0,21,5),(6,2,7,2),(12,5,6,0)]:
 nx,ny=(6,9) if horizon else (10,16) if distant else (18,32)
 g=[[apron(j/nx,i/ny,inset,lift) for j in range(-nx,nx+1)] for i in range(ny+1)]
 edgegrid(g,depth,c,1.35,1)
 outline=[*g[0],*[r[-1] for r in g[1:]],*g[-1][-2::-1],*[r[0] for r in g[-2:0:-1]]]
 cord(outline,1.7 if not inset else 1.1,2 if not inset else 13,6,True)
for sign in (-1,1):
 cord([apron(sign*.78,j/20,12,5.5) for j in range(2,19)],1.26,3)
 x,y,z=apron(sign*.68,.105,12,5.)
 with frame(x,y,z,yaw=sign*14):bolt(0,0,0,3.6)
for t in (.23,.265):
 cord([apron(j/14,t+.053*(1-abs(j/11)),12,5.7) for j in range(-11,12)],1.45,3)
# Three transverse shells beneath the upper fasteners. Exterior panels
# share the curvature of the suspending fabric and end short of the thigh.
for j in range(3):
 def lappet(u,v,h):
  return apron(u,.338+j*.192+.16*v-.043*abs(u),12,5.1+h)
 top=frontPanel(lappet,[0,.09,.19,.68,.85,.96,1],lambda v:.701-.095*v**4,
   lambda v:1.75+2.8*S(v*pi),1)
 cord(top[-2],.7,3,8)
 if not distant:
  for side in (-1,1):
   for t in (.24,.65):
    cord([lappet(side*(.12+.41*u/10),t-.14*u/10,4.63) for u in range(11)],.75,3,6)
   with frame(*lappet(.55*side,.52,4.41),yaw=side*16):socket(1.83)
for s in (-1,1):
 lockstitch([apron(.935*s,j/38,6,2.55) for j in range(2,37)],.8,7.2)
 lockstitch([apron(s*u,.07,12,6) for u in (.09,.24,.38,.52)],.73,5)
# Rear ballistic apron. One broad wrap with a split centre, two independently quilted pads.
for i in [-1,1]:
 with frame(mirror=i):
  def rear(u,y,raiseBy=0):
   r=min(1.,abs(y+92)/102)
   trim=28*r**2.3
   x=7+(153-trim)*u
   z=-197+51*(x/156)**2+15*r*r-raiseBy
   return V((x,y+max(0,-y-111)*.39*abs(2*u-1)**3,z))
  shell=[]
  for y in (-10,-18,-26,-38,-55,-74,-90,-103,-115,-126,-136,-144,-155,-165,-171,-176):
   shell.append([rear(u/18,y) for u in range(19)])
  edgegrid(shell,26,2,1.7,1,(0,0,1))
  seam([*shell[0],*[q[-1] for q in shell[1:]],*shell[-1][-2::-1],*[q[0] for q in shell[-2:0:-1]]],2.65,5,True)
  for n in range(3):
   y=-39-43*n
   g=[]
   for dy,offset in [(18,1),(15,6),(10,7),(-10,7),(-15,6),(-18,1)]:
    g.append([rear(.041+.914*j/16,y+dy,offset) for j in range(17)])
   edgegrid(g,5,4,0,1,(0,0,1))
   cord(g[1],1.12,13,5);cord(g[-2],1.06,5,5)
   for u in (.34,.69):
    cord([rear(u,y+j,8) for j in (-15,0,15)],1.26,5,5)
   for dy in (-12,12):
    lockstitch([rear(.075+.85*k/16,y+dy,7.17) for k in range(17)],.69,6.5)
  with frame(93,20,-158,yaw=152,roll=4):
   clothband(0,-33,0,35,83,19,5)
   buckle(0,-6,9,1.05)
   for j in [-1,1]:box(17*j,-6,15,3.8,29,2.1,3,.54)

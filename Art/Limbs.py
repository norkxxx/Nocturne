# The 4 rigid pieces and 4 underlying cloth sections have their own fitted frames.
name('sleeve')
cloth([(181,6,9,-28,1,.05),(180,17,19,-27,1,.1),(176,34,36,-24,1,.12),
 (168,50,53,-19,0,.24),(157,62,64,-13,0,.32),(141,70,72,-8,0,.43),
 (124,74,75,-4,0,.51),(103,77,76,0,0,.6),(48,74,75,0,0,.4),(24,77,76,0,0,.5),(-15,69,67,0,0,1.1),(-28,71,68,0,0,1.4),(-62,59,64,0,0,1.2),(-74,71,75,0,0,2),(-82,71,77,0,0,1.82),(-91,58,59,0,0,1.6),(-98,56,57,0,0,1.45),(-111,62,62,0,0,1),(-126,55,55,0,0,.9),(-160,53,56,0,0,.25),(-187,40,44,0,0,0)],4,32,.95,6,.86)
armPattern()
if not distant:prismWeb(-.48,44,.51,98,5,-12)
load('Mantle.py')
name('cuff')
cloth([(175,42,45,0,0,.1),(151,51,53,0,0,.5),(136,54,51,0,0,1.1),(122,50,53,0,0,.95),(104,57,56,0,0,.9),(85,56,60,0,0,1.6),(72,62,62,0,0,1.2),(57,55,54,0,0,1.4),(42,58,57,0,0,.8),(4,55,54,0,0,1.35),(-27,52,54,0,0,1.15),(-52,50,49,0,0,.9),(-84,46,46,0,0,1.05),(-99,50,44,0,0,.85),(-111,42,40,0,0,.4),(-146,42,39,0,0,.1),(-162,36,35,0,0,.1)],4,28,.91,2,.75)
if not distant:prismWeb(-1.04,81,.57,97,5,-13)
band(-130,44,34,41,5,1.5)
with frame(yaw=43):pillow(0,-129,42,52,21,6,2,6,2)
name('brace')
# Elbow cup separate from the long double bevel on the forearm.
band(13,59,31,58,5);band(-80,51,23,50,5)
# Dorsal forearm armour. Flat facets, tapered medial channel, raised return.
# All of the raised planes are part of the renderable cuff in both views.
faced([(88,26,63,12,-16),(47,50,73,25,-7),(0,45,68,16,0),
       (-70,39,62,20,-4),(-97,17,56,8,2)],2,17,0,1,False)
for side in [-1,1]:
 with frame(mirror=side):
  ribs=[[(0,82,71),(12,80,74),(21,74,73),(34,64,65),(38,55,53)],
        [(0,49,82),(11,50,91),(22,49,87),(38,58,77),(47,46,54)],
        [(0,33,83),(11,35,90),(22,34,87),(40,38,77),(46,35,52)],
        [(0,-63,72),(8,-65,78),(17,-64,75),(32,-70,67),(37,-68,47)],
        [(0,-74,70),(8,-75,74),(17,-75,72),(31,-79,63),(35,-74,46)],
        [(0,-89,62),(7,-89,65),(16,-88,63),(23,-88,56),(27,-84,44)]]
  edgegrid(ribs,15,1,.91,False)
  relief(ribs,2,3,2,3)
  edgegrid([[row[0],tuple(line(row[0],row[1],.73)+V((0,0,.4)))] for row in ribs],3,0,.22)
  for k in (1,2,3,4):
   cord([row[k] for row in ribs],.80,6 if k in (1,3) else 3,6)
  for k in (0,1,-1):cord(ribs[k],.76,3,6)
  with frame(32,38,82,yaw=31):
   disk(0,0,0,4.4,2,2,12);bolt(0,0,1,3.2)
  with frame(26,-65,71,yaw=33):bolt(0,0,1,2.4)
  with frame(53,12,23,yaw=68,roll=90):buckle(0,0,4,.72)
# Webbing and locking cuff at the wrist.
band(-115,50,31,50,5,1.1)
faced([(-97,31,56,10,-4),(-111,37,58,14,1),(-133,29,51,7,3)],1,6,.86)
for i in [-1,1]:
 with frame(23*i,-113,54,yaw=15*i):bolt(0,0,0,2.05)
 with frame(39*i,-76,39,yaw=i*56,roll=90):buckle(0,0,0,.55)
with frame(0,-113,58,pitch=8):
 box(0,0,0,34,11,2,0,.8)
 wrist_seal()
for u in [-1,1]:
 with frame(mirror=u):
  seam([(24,76,62),(42,45,54),(41,-11,49),(31,-71,45),(21,-87,52)],1.13,3)
  with frame(49,-51,20,yaw=76,roll=90):clothband(0,0,0,29,60,8,2);buckle(0,0,6,.68)
load('Elbow.py')
name('thigh')
cloth([(240,79,98,0,0,.2),(211,93,110,0,-1,.3),(162,103,116,0,-1,.65),(106,99,110,0,0,.7),(41,92,101,0,0,.8),(20,95,98,0,0,.4),(0,92,102,0,0,.8),(-34,88,92,0,0,1.1),(-57,82,89,0,0,.91),(-99,78,83,0,0,.9),(-120,74,79,0,0,.8),(-133,85,87,0,0,2.1),(-140,83,86,0,0,1.75),(-147,70,69,0,0,1.6),(-158,79,79,0,0,1.7),(-166,79,80,0,0,1.6),(-178,66,70,0,0,1.5),(-188,74,76,0,0,1.72),(-196,73,71,0,0,1.45),(-206,65,68,0,0,.7),(-232,58,57,0,0,.1)],4,36,.94,5,.85)
legPattern()
if not distant:prismWeb(-.37,98,.39,126,6,18)
name('tasset')
# The leading edge has a pronounced diagonal chamfer toward the hip.
# Wrap a flared thigh panel across the quadriceps. Keep a single machined
# plane at the medial edge. Each station is (height, inner cut, crown, return).
load('Tasset.py')
for y,r in [(40,107),(-65,97)]:
 # Asymmetric band compresses the inside of the trouser leg.
 wt=94 if y>0 else 88
 hull([(y+dy,wt+dw,r-3,6,1) for dy,dw in [(-18,-1),(-16,1),(16,1),(18,-1)]],5,36,.94,.52)
 for dy in (-15,15):
  cord([(6+(wt+1)*sgn(C(t),.94),y+dy,1+(r-2)*sgn(S(t),.94)) for t in (j*pi/18 for j in range(36))],.84,13,5,True)
 # Raised webbing against the backs of the trousers. Each free end overlaps
 # the side return, with two stitched seams and a single off-centre fastener.
 tab=[]
 for t in range(25):
  a=rad(104+147*t/24)
  tab.append([(4+(wt+3)*sgn(S(a),.92),y+dy,(r+5)*sgn(C(a),.92)) for dy in (-17.5,17.5)])
 edgegrid(tab,10,5,0,1,lambda p:(-p.x/95,0,-p.z/102))
 for q in (0,1):cord([row[q] for row in tab],1.15,13)
 # Place the release on the outside return and lay the webbing on
 # the same arc as the strap. No rectangular end hanging off the leg.
 with frame(wt*.795+4,y,-(r+6)*.661,yaw=131,roll=90):
  clothband(0,0,1,35,49,9,5);buckle(0,0,6,1.09)
  for end in (-1,1):
   for offset in (-1,1):
    for k in range(5):box(offset*(2+3*k),end*28,9,1.75,1.1,1.7,13,0)
   box(0,32*end,6,34,7,7,0,1.1)
  for j in [-1,1]:box(0,j*26,6,37,5,6,3,.74)
 # Wrapped webbing follows the plate and returns to the rear strap.
 g=[]
 for n,(x,z) in enumerate([(-46,127),(-16,135),(2,135),(18,133),(31,129),(46,123),(63,119),(74,111),(82,102),(88,89),(96,70),(101,51),(103,26),(101,0),(97,-20),(90,-37),(80,-60)]):
  g.append([(x,y+dy+max(-3,4-n*.64),z) for dy in (-17,17)])
 edgegrid(g,8,5,0,1,(-.57,0,-.8))
 for b in (0,-1):cord([q[b] for q in g],1.2,13)
 with frame(32,y+1,133,yaw=17,roll=90):
  buckle(0,0,0,1.06)
  for dy in (-19,19):
   box(0,dy,7,34,4.2,4.6,3,.65)
   box(0,dy,9,19,3.4,2,5,.42)
  for k in (-1,1):box(16*k,0,9,2,29,3,6,.45)
  for u in (-1,1):box(u*17,0,5,4,32,3,3,.51)
 with frame(-43,y+4,129,yaw=-12):box(0,0,0,7,37,8,2,1.1)
 with frame(96,y,-15,yaw=101,roll=90):clothband(0,0,2,33,34,4,5)

name('shin')
cloth([(235,54,62,0,0,0),(211,63,69,0,0,.45),(170,69,75,0,0,.87),(144,66,67,0,0,1.2),(129,72,73,0,0,1.4),(111,64,63,0,0,1.4),(102,71,66,0,-2,1.25),(82,64,67,0,-3,.82),(61,75,73,0,-4,1.1),(37,72,75,0,-5,1.54),(10,67,72,0,-4,.8),(-24,72,76,0,-7,.6),(-74,64,68,0,-4,.78),(-112,60,62,0,-2,1),(-143,52,58,0,-1,1.45),(-165,59,57,0,-3,.8),(-184,56,56,0,-3,1.3),(-207,49,50,0,0,.5),(-235,50,51,0,0,.3)],4,30,.97,2,.79)
if not distant:prismWeb(2.94,130,.63,131,7,7)
band(-209,55,30,55,5)
# Sewn knee panel, independent of the ceramic knee cup.
with frame(yaw=8):
 faced([(205,25,72,6,-3),(182,53,81,20,7),(129,49,76,17,4),(92,27,71,11,2)],2,17,.5,1,True,.68)
 for j,y in enumerate((119,136,153,170)):
  cord([(-42,y,65+j),(-23,y+2,74+j),(0,y+1,77+j),(23,y+2,74+j),(42,y,65+j)],1.48,5,6)
band(-171,61,15,61,5,1.1)
# Low rolled hem blouses over the top of the boot.
cloth([(-166,53,53,0,-2,.55),(-174,58,58,0,-1,.57),(-182,60,57,0,-1,.83),
       (-191,54,55,0,-2,.98),(-200,55,55,0,-2,.84),(-207,52,54,0,-1,.63),
       (-213,50,53,0,-1,.51)],4,34,.92,3,.68)
band(-203,59,8,60,5,1)
band(-209,58,5,58,2,.75)
name('greave')
band(157,74,36,81,5)
# Separate return over the flexor side, held between two raised welt seams.
rearband=[]
for k in range(33):
 a=-1.52+k*3.04/32
 rearband.append([(82*S(a),151+dy+8*C(1.63*a),-94*C(a)) for dy in (-16,-13,0,13,16)])
edgegrid(rearband,10,5,0,1,lambda p:V((-p.x,0,-p.z)).normalized())
for q in (0,-1,1,-2):
 cord([v[q] for v in rearband],1.27 if q in (0,-1) else .68,2 if q in (0,-1) else 13,6)
# Paired keepers pressed around the return of the knee strap.
for i in [-1,1]:
 with frame(48*i,156,-76,yaw=180-i*34,roll=8*i):
  pillow(0,0,2,14,37,8,2,3,1.2,False)
  box(0,0,7,9,34,4,5,.9)
  for k in [-1,1]:box(k*4,0,9,1,33,1,13,0)
# Octagonal patella with a broad flat top facet, narrowing towards the shin.
# No overlapping domes. The cup and its dark backing are independent solids.
knee=[(-29,215,90),(27,215,90),(58,187,78),(60,157,72),(34,103,82),(22,97,85),
      (-21,97,85),(-34,103,82),(-60,157,72),(-58,187,78)]
flat=[(-28,185,118),(28,185,118),(32,176,117),(33,151,115),(23,117,111),(15,113,110),
      (-15,113,110),(-23,117,111),(-33,151,115),(-32,176,117)]
skin([(x*1.08,156+1.12*(y-156),z+k) for k in (-19,-.2) for x,y,z in knee],len(knee),2,2.1,1)
skin([(x,y,z-15) for x,y,z in knee]+knee+flat,len(knee),1,.89,False)
cord(flat,.79,6,6,True)
# Articulated knee strike tile with inset channels and return under the rim.
with frame(0,152,115,pitch=-6):
 pillow(0,0,0,48,53,6,0,10,2,False)
 knee_screws()
 for y in (-13,-4,5,14):
  drawcord([(-19,y+1,3),(-7,y-3,3.56),(0,y-3.5,3.72),(7,y-3,3.56),(19,y+1,3)],1.45,3)
cord(knee,.9,3,5,True)
for j in (0,1,2,4,7,9):cord([knee[j],flat[j]],.81,6)
for s in [-1,1]:
 with frame(mirror=s):
  with frame(46,156,96,yaw=55):
   disk(0,0,0,6,2,2,10);bolt(0,0,1.3,3.5)
  with frame(79,158,13,yaw=75,roll=90):buckle(0,0,1,.76)
# Leading greave. The V at the crown clears the separate knee cup.
for s in [-1,1]:
 with frame(mirror=s):
  g=[[(0,80,91),(10,80,95),(25,80,93),(56,108,74),(66,137,56),(73,119,37)],
     [(0,62,99),(11,62,106),(26,62,101),(57,89,81),(73,111,58),(82,96,29)],
     [(0,-9,96),(10,-9,103),(24,-9,98),(61,-3,75),(76,17,50),(82,8,28)],
     [(0,-143,83),(8,-143,91),(19,-143,86),(44,-146,61),(53,-145,47),(59,-137,25)],
     [(0,-178,76),(7,-178,82),(17,-178,78),(36,-171,61),(46,-168,44),(51,-160,25)],
     [(0,-184,72),(7,-184,78),(16,-184,75),(32,-181,60),(39,-174,47),(45,-169,27)]]
  edgegrid(g,12,1,1,False)
  for k in range(1,len(g)-2):relief(g,k,k+1,1,2)
  # Recess down centre and stepped flanges.
  edgegrid([[row[0],(row[1][0]-2,row[1][1],row[1][2]-2)] for row in g],4,0,.2)
  for k in (1,2,4):cord([row[k] for row in g],.84,6 if k==2 else 3,5)
  for k in (0,1,-1):cord(g[k],.82,6 if k!=0 else 3,5)
  # Rolled narrow flange, hem rivets and recoil slots on the long shin shell.
  for k in (0,1):
   cord([V(row[2])+V((1.38*k,0,1.03)) for row in g],.78,3 if k else 6)
  seam([(61,76,76),(72,91,58),(72,83,58),(63,69,75)],1.72,14,True)
  with frame(52,-31,79,yaw=31,roll=-6):
   pillow(0,0,0,5,21,3,0,2,1,False)
   pillow(0,0,1.76,3.3,18,1,14,1.35,.41,False)
  # Cushion conforms to the inner chamfer beneath the exposed top edge.
  edgegrid([[(x,y+3,z-5) for x,y,z in g[0]],[(x,y-8,z-4) for x,y,z in g[1]]],19,2,.61,True)
  with frame(57,57,79,yaw=40):bolt(0,0,0,3.2)
  with frame(37,-150,67,yaw=36):bolt(0,0,0,2.8)
# Rear shell has one long facet tapering from calf to tendon.
with frame(yaw=180):
 for s in (-1,1):
  with frame(mirror=s):
   g=[[(0,104,92),(24,104,89),(43,90,83),(57,70,62)],
      [(0,65,112),(28,65,108),(53,65,88),(69,53,56)],
      [(0,36,110),(29,36,106),(56,36,82),(76,25,48)],
      [(0,-143,86),(21,-142,85),(39,-137,68),(51,-130,43)],
      [(0,-159,79),(19,-159,78),(35,-157,64),(46,-147,42)]]
   edgegrid(g,15,1,1,False)
   for k in (0,1,-1):cord(g[k],.85,3 if k!=1 else 6)
   for k in (1,2,-1):cord([row[k] for row in g],.94,6 if k==1 else 3,5)
   with frame(45,34,93,yaw=41):bolt(0,0,0,3.1)
for y,r in [(1,78),(-128,62)]:
 band(y,r,29,r+1,5,1.15)
 for s in (-1,1):
  with frame(mirror=s):
   for j in (1,-1):
    with frame(.93*r,y,j*.48*r,yaw=90-j*30,roll=90):
     clothband(0,0,0,30,62,14,5);buckle(0,0,7,.64)

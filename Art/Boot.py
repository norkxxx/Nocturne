# Last. Closed rear, instep, toe spring and heel flare are continuous cross-sections along Z.
name('boot')
stations=[(-88,7,-126,-48),(-82,34,-131,-30),(-73,48,-135,-21),(-58,56,-136,-12),(-33,58,-136,13),(-4,56,-134,26),(19,53,-127,21),(34,52,-121,11),(50,53,-118,-3),(65,56,-120,-12),(85,60,-129,-27),(106,62,-134,-40),(129,63,-136,-51),(152,63,-135,-55),(171,61,-134,-58),(186,56,-133,-62),(199,48,-131,-66),(209,37,-129,-73),(215,24,-127,-81),(218,8,-126,-94)]
def outsole(coords,c,trim=0):
 pts=[]
 for z,w,y,roof in stations:
  for x,h in coords:pts.append(((w-trim)*x,y+h,z))
 skin(pts,len(coords),c,0,1)
outsole([(-.95,0),(-1,4),(-1,13),(-.98,18),(-.89,20),(.89,20),(.98,18),(1,13),(1,4),(.95,0)],2)
outsole([(-.96,8),(-1.025,10),(-1.029,17),(-.999,20),(.999,20),(1.029,17),(1.025,10),(.96,8)],2)
# Curved padded leather over the shoe last.
points=[]
profile=[(-.83,0),(-.96,.07),(-.99,.23),(-.95,.49),(-.82,.74),(-.67,.88),(-.44,.95),(-.22,.993),(0,1),(.22,.993),(.44,.95),(.67,.88),(.82,.74),(.95,.49),(.99,.23),(.96,.07),(.83,0)]
for z,w,y,roof in stations:
 for x,t in profile:
  points.append((x*(w-1.6),y+11+t*(roof-y-11),z))
skin(points,len(profile),15,0,1)
for sign in [-1,1]:
 with frame(mirror=sign):
  # Continuous rubber bridge, punctuated by grooves between tread blocks.
  for k in (3,4,5,11,12,13,14,15,16):
   z,w,y,_=stations[k]
   with frame(w*.474,y-4.1,z,yaw=7):
    box(0,0,0,w*.95,12,19,2,1.85)
  # Independent heel teeth, no tread behind the hollow of the foot.
  for j in (2,3,4,5,10,11,12,13,14,15,16,17):
   z,w,y,h=stations[j]
   length=min(20,(stations[j+1][0]-stations[j-1][0])*.48)
   drop=min(y+152,16)
   with frame(w*.716,y+1,z,yaw=8*(-1 if z>68 else 1),pitch=-min(9,max(0,(z-135)/6))):
    hull([(-drop-2,w*.23,length*.43,0,0),(-drop,w*.29,length*.48,0,0),(6,w*.33,length*.48,0,0)],2,12,.46,.74)
    box(0,-drop-.8,0,w*.45,3,length*.38,14,.32)
    if j in (2,4,10,12,14,16):box(-w*.54,-drop*.42,0,.4*w,drop+6,length*.74,2,.75,-4)
  for dy,c,r in [(19,13,1.65),(15,3,.82),(10,14,1.24)]:
   cord([(w*1.022,y+dy,z) for z,w,y,_ in stations],r,c,5)
  # Long curved welt flares into a turned-up scuff guard at the toe.
  g=[]
  for z,w,y,top in stations:
   h=22+21*exp(-((z+49)/43)**2)+12*exp(-((z-91)/37)**2)+11*exp(-((z-174)/36)**2)
   h=min(h,top-y-4,25+max(0,130-z)*.88)
   g.append([(w*.955,y+16,z),(.997*w,y+21,z),(.97*w,y+h,z-1)])
  edgegrid(g,4,0,0,1,(-1,0,0))
  cord([q[-1] for q in g],1.3,5,5)
# Independent shaft. The ankle narrows into the upper instead of running into a tube.
cloth([(-81,55,77,0,-1,.3),(-46,57,73,0,-5,.45),(-17,55,68,0,-4,.64),(7,51,59,0,-8,.61),(27,50,59,0,-7,.92),(40,53,60,0,-6,.43),(54,51,57,0,-6,.76),(72,54,60,0,-7,.61),(99,56,60,0,-6,.42),(108,53,58,0,-5,.31)],15,36,.94,6,.81)
for i in [-1,1]:
 with frame(mirror=i):
  leather_patch([(47,-89,-48),(43,-46,-43),(44,9,-37),(46,51,-21),(51,71,11),(48,38,38),(46,7,53),(51,-28,61),(57,-60,110),(59,-86,111),(54,-88,75),(54,-64,20)],8,15,13,11,(-1,0,0))
  leather_patch([(49,-84,-50),(48,-36,-43),(47,-19,-36),(54,-26,-21),(55,-49,3),(58,-73,17),(58,-87,-22)],8,15,5,9,(-1,0,0))
  for j in (0,-3):seam([(53,-55+j,-4),(52,-8+j,-10),(52,8+j,19),(53,-29+j,39),(56,-52+j,70),(60,-77+j,96)],.83,13)
# Tongue and lace stays run around the instep.
path=[(80,60),(62,61),(42,61),(23,60),(4,67),(-13,82),(-26,103),(-36,118),(-48,137)]
edgegrid([[(u,y,z-(u/41)**2*13) for u in (-42,-31,-17,0,17,31,42)] for y,z in path],15,4,0,1)
# Turn the tongue down into the vamp beneath the lowermost eyelet.
edgegrid([[(u,y-(u/41)**2*12,z) for u in (-42,-31,-17,0,17,31,42)] for y,z in [(-31,104),(-38,115),(-44,127),(-49,138),(-53,147)]],14,15,0,1,(0,-1,0))
for i in [-1,1]:
 with frame(mirror=i):
  g=[]
  for j,(y,z) in enumerate(path):
   x=28+1.6*C(j*.7)
   g.append([(x-7,y,z-1),(x,y,z+1),(x+8,y,z-1),(x+17,y,z-13),(x+20,y-3,z-24)])
  edgegrid(g,9,15,0,1)
  for k in (0,3):cord([q[k] for q in g],1.12,13)
  for j,(y,z) in enumerate(path):
   x=g[j][1][0];slope=0 if j<4 else -49
   with frame(x,y,z+2,yaw=14,pitch=slope):
    if j<3:
     cord([(7,4,0),(4,3,5),(-3,4,6),(-6,2,4),(-5,-2,0)],1.8,3)
    else:
     disk(0,0,0,5.53,4,3,12)
     disk(0,0,2,3.1,1,14,18)
     gasket(0,0,2.42,4.24,.63,0,20)
   if j+1<len(path):
    up,depth=path[j+1]
    drawcord([(x,y,z+4),(x*.6,y-2,z+9),(0,(y+up)/2,(z+depth)/2+11+2*i),(-17,up+3,depth+7),(-g[j+1][1][0],up,depth+4)],2.29,13,4)
  seam([(0,79,67),(14,76,78),(15,61,72),(2,72,68),(12,82,75),(28,93,59),(41,86,56),(31,66,74),(7,75,71),(2,78,67),(27,56,79),(37,23,56)],2.1,5)
band(93,56,24,64,5,1.6,0,-6)
band(103,57,8,66,0,.95,0,-7)
with frame(0,61,-67):pillow(0,0,0,19,67,10,5,6,2)
for i in [-1,1]:
 with frame(mirror=i):
  seam([(19,91,-63),(22,49,-59),(20,13,-63),(27,-31,-69),(40,-78,-71),(38,-97,-78)],1.43,5)
  seam([(9,90,-67),(11,50,-62),(10,22,-68),(14,-40,-77),(21,-79,-82),(22,-98,-83)],.97,13)
  leather_patch([(0,-95,-85),(34,-95,-77),(47,-79,-65),(38,-56,-70),(21,-42,-78),(0,-39,-82)],6,15,13,5,(0,0,1))
# Form the toe reinforcement and vamp flex lines over the same last.
def upper(z,w,y,roof,t,x):
 top=y+11+t*(roof-y-11)
 # The slanted seam curves forward at the centre, away from the instep.
 return V((x*(w+1.6),top+2.55,z-9*x*x))
def station(j):
 return tuple((1-(j%1))*a+(j%1)*b for a,b in zip(stations[int(j)],stations[int(j)+1]))
rails=[]
for j in (12.50,12.58,12.83,13.3,14,15,16,17,18,18.79,18.95):
 z,w,y,roof=station(j)
 row=[]
 for x,t in profile[2:-2]:
  # Leather rolls over the seam and back down at the tip, leaving a hard edge above the welt.
  p=upper(z,w,y,roof,t,x)
  p.y+=t*min(1,(j-12.5)*5)*min(1,(19-j)*3)*1.95
  p.z+=max(0,j-14)*.46
  row.append(p)
 rails.append(row)
edgegrid(rails,6,15,0,1,(0,-1,0))
for i in [0,2]:
 cord(rails[i],1.47 if i==0 else .88,0 if i==0 else 3,6)
for a,b in zip(rails[2][1:-1],rails[2][2:]):
 for j in range(2):
  cord([a.lerp(b,k)+V((0,.63,0)) for k in (.5*j+.07,.5*j+.37)],.44,3,5)
# Two short raised folds across the vamp fade out into the flanks.
for j in (11.26,11.98):
 g=[]
 for delta,height in [(-.29,0),(-.09,2.1),(0,2.55),(.19,.44),(.29,.2)]:
  row=[]
  for x,t in profile[2:-2]:
   z,w,y,roof=station(j+delta+.14*S(5*x+j))
   p=upper(z,w,y,roof,t,x)
   p.y+=height*t-.97
   row.append(p)
  g.append(row)
 edgegrid(g,6,15,0,1,(0,-1,0))
# One turned heel cup with a bell-shaped top seam.
g=[]
for k in range(21):
 a=1.27*(k-10)/10
 row=[]
 for h in (0,.18,.52,.86,.96,1):
  x=(57-h*2)*S(a)
  y=-112+h*(80-19*a*a)
  z=-43-(49-5*h)*C(a)
  row.append((x,y,z))
 g.append(row)
edgegrid(g,9,15,0,1,lambda p:(-p.x/55,0,(-p.z-43)/47))
for k in (0,4,5):cord([q[k] for q in g],1.12 if k==5 else .77,5 if k!=4 else 13,6)
for sign in [-1,1]:
 with frame(mirror=sign):
  # Sloped side piece and second row of stitching, carried around the arch.
  for u in (-2,2):
   seam([(39,65,-46),(43,32,-45),(48,-18,-41),(53,-41,-35),(56,-63,-19),(58,-79+u,17),(56,-84+u,53),(59,-78+u,91),(63,-96+u,122)],.84,13)
   seam([(57,-78+u,-35),(54,-53+u,-19),(54,-52+u,4),(56,-62+u,19),(56,-91+u,33)],1.05,5)
  seam([(0,71,-67),(0,38,-68),(0,17,-68),(0,-5,-73),(0,-22,-76),(0,-34,-85)],1.36,5)
  for j in (0,1):
   seam([(6+3*j,68,-68),(6+3*j,38,-68),(6+3*j,15,-69),(6+3*j,-7,-75),(6+3*j,-29,-81)],.76,13)
  # Thin front welt seam kicks up round the end of the last.
  for h,col in [(12,13),(18,3)]:
   cord([(w*1.021,y+h,z+1) for z,w,y,roof in stations[13:]]+[(0,-126+h,221)],1.41,col,6)

# Smooth infill turns the tread into the centre of the heel and tip.
for a,b in [(1,6),(10,19)]:
 g=[]
 for z,w,y,_ in stations[a:b+1]:
  g.append([(x*w,y+h,z) for x,h in [(-.98,2),(-.98,-3),(-.92,-7),(-.8,-8),(.8,-8),(.92,-7),(.98,-3),(.98,2)]])
 skin([p for q in g for p in q],len(g[0]),2,0,1)
# A dark rolled toe return, with the welt binding running into the heel.
for j in (-1,1):
 with frame(mirror=j):
  seam([(0,-105,221),(23,-106,216),(39,-107,209),(50,-109,198),(58,-111,184),(63,-112,169),(64,-114,131)],1.59,2)
  seam([(0,-104,221),(23,-105,216),(39,-106,209),(50,-108,198),(58,-110,184),(63,-111,169),(64,-113,131)],.7,13)
# Moulded skid rails on each toe cheek and interrupted stitching at the welt.
for s in (-1,1):
 with frame(mirror=s):
  for j in (0,1,2):
   drawcord([(50,-77-j*6,186),(44,-78-j*6,197),(33,-80-j*6,209),(22,-81-j*6,215)],1.74,2)
  lockstitch([(w*1.029,y+15,z) for z,w,y,roof in stations[2:18]],.71,6.35)
  for j in range(5):
   z,w,y,roof=station(11.4+j*1.23)
   with frame(w*.975,y+7,z,yaw=90,roll=24):
    pillow(0,0,0,9,16,5.8,2,2,.77,False)
    box(0,0,2.86,2,12,1.25,5,0)

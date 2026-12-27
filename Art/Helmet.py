# N-01. The lower outline of the dome is cut along the two ridges above the visor.
name('helmet')
def brow(t):
 a=abs(t)
 return (-1+30*a/46 if a<=46 else 29-(a-46)*.84 if a<=60 else 17-(a-60)*.33 if a<90 else 7-(a-90)*.18)
def cap(t,f,r=0):
 q=brow(t);p=rad(t)
 s=math.asin((q-5)/126)
 alpha=s+f*(pi/2-s)
 return ((104+r)*S(p)*C(alpha),5+(126+r)*S(alpha),-5+(125+r+6*max(0,C(p)))*C(p)*C(alpha))
theta=list(range(-180,180,4))
theta=sorted(set(theta+[-46,46,-59,59]))
skin([cap(t,k/22) for k in range(22) for t in theta],len(theta),0,0,1)
hull([(127,27,30,0,-5),(130,14,16,0,-5),(131.4,1,1,0,-5)],0,48,1)
# The dome is closed above with a shallow ridge that continues down the nape.
# Recessed sagittal spine. Its short lower return is visible above the collar.
spine=[]
for i in range(34):
 a=rad(28+i*154/33)
 d=.32+3.35*min(1,max(0,(i-15)/12))
 spine.append([(x,5+(126+h*d)*S(a),-5+(125+6*max(0,C(a))+h*d)*C(a)) for x,h in [(-18,-.38),(-16,.49),(-13,.78),(0,1),(13,.78),(16,.49),(18,-.38)]])
edgegrid(spine,5,0,0,1,lambda p:(0,-(p.y-5)/134,-(p.z+5)/134))
for k in (1,5):cord([q[k] for q in spine],.43,2,6)
# Machined termination of the rear rail and black rubber return under the free rim.
for sign in (-1,1):
 with frame(mirror=sign):
  g=[]
  for t in range(78,181,3):
   a=rad(t)
   g.append([(S(a)*(105+k),brow(t)+h,-5+(125+k)*C(a)) for h,k in [(5,-1.2),(1,1),(-1,.8),(-2,-.9),(-6,-1.7),(-8,-3)]])
  edgegrid(g,4,0,0,1,lambda p:(-p.x/105,0,-p.z/125))
  cord([q[1] for q in g],.59,0,6)
  cord([q[4] for q in g],2.08,14,7)

  for x,y,z,phi in [(21,-41,-131,169),(59,-38,-109,144)]:
   with frame(x,y,z,yaw=phi):disk(0,0,-3,2,6,0,8,.13);bolt(0,0,0,1.97)
# Lower occipital flap, enclosed neck seam, and two angled temple flanges.
for s in (-1,1):
 with frame(mirror=s):
  g=[[(0,-9,-133),(49,-4,-123),(73,2,-101),(87,12,-82),(100,7,-53)],
     [(0,-16,-136),(49,-11,-126),(73,-6,-105),(87,5,-85),(101,1,-57)],
     [(0,-52,-127),(45,-52,-119),(67,-50,-102),(82,-46,-80),(94,-34,-58)],
     [(0,-57,-122),(44,-58,-115),(64,-57,-98),(80,-52,-79),(93,-40,-55)]]
  edgegrid(g,13,0,.68,1,(0,0,1))
  cord(g[0],2.42,14,7)
  cord(g[1],.67,0,6)
  cord(g[-2],.74,2,6)
  with frame(41,-46,-122,yaw=160):disk(0,0,-3,2.2,6,0,9,.14);bolt(0,0,0,2.1)
  framecut=[(82,8,-91),(90,13,-82),(111,6,-29),(112,-13,-5),(101,-47,-21),(90,-63,-52),(79,-46,-87)]
  slice3(framecut,10,1,1.35,(-1,0,0))
  seam(framecut,1,3,True)
  slice3([(91,1,-79),(107,-6,-42),(111,-14,-23),(99,-38,-30),(90,-55,-52),(85,-44,-74)],5,0,.6,(-1,0,0))
  with frame(97,-13,-68,yaw=115):disk(0,0,-1,3.2,6,2);bolt(0,0,2,2.7)
  with frame(91,-49,-58,yaw=114):disk(0,0,-1,3.3,5,2);bolt(0,0,1.6,2.5)
with frame(0,-8,-132,yaw=180,pitch=-6):
 plate(0,3,2,38,19,6,2,1.2)
 box(0,2,5.1,29,4,2,0,.6)
hull([(-108,45,54,0,21),(-96,65,84,0,17),(-74,82,94,0,6),(-47,98,109,0,0),(-10,104,121,0,-2),(37,94,105,0,-4)],2,42,.88,0)
hull([(-94,56,61,0,-21),(-78,72,92,0,-20),(-48,97,108,0,-14),(-6,102,121,0,-9),(6,102,122,0,-8)],0,40,.87,.7)
hull([(-68,88,102,0,-15),(-63,92,105,0,-15)],2,40,.89,.45)
# Central black gasket and uninterrupted smoke lens.
for side in [-1,1]:
 with frame(mirror=side):
  g=[]
  for t in (0,10,20,30,39,46,53,60,68,76,84,92,104):
   a=rad(t);q=brow(t)
   g.append([(S(a)*(105+k),q+y,-5+(124+8*max(0,C(a))+k)*C(a)) for y,k in [(10,-3),(6,-.12),(2,2.1),(-3,2.6),(-5,1.6)]])
  edgegrid(g,4,0,.62,1,lambda p:(-p.x/105,0,-p.z/125))
  cord([row[2] for row in g],.42,3,5)
  # Two warm, recessed optical inserts. The entire perimeter sits behind a bevelled seal.
  outer=[(1,1,132),(15,5,131),(34,13,127),(54,21,118),(72,28,102),(88,20,79),
         (87,-6,79),(71,-18,99),(54,-28,117),(34,-41,128),(14,-30,131),(1,-30,132)]
  inner=[(6,-7,132),(16,-4,131),(34,4,127),(54,12,119),(72,20,103),(80,16,92),
         (80,-4,92),(71,-10,103),(54,-20,119),(34,-29,127),(16,-23,131),(6,-21,132)]
  # Rubber-lined recess.
  slice3([(x,y,z-4.1) for x,y,z in outer],15,14,.62)
  def gasket(t,h):
   return [tuple(line(a,b,t)+V((0,0,h))) for a,b in zip(outer,inner)]
  def closed(row):return row+[row[0]]
  edgegrid([closed(gasket(t,h)) for t,h in [(0,-.8),(.21,1.3),(.72,1.4),(1,.6),(1,-1.7)]],3.7,2,0,False)
  cord(gasket(.9,1.6),.77,14,7,True)
  cord(gasket(.48,2),.49,0,6,True)
  # One convex optical surface. Sample each edge separately and keep the
  # butt ends inside the seal. A common UV field covers the entire shield.
  def lensline(row,j,u):
   a,b,c,d=[V(row[max(0,min(i,5))]) for i in (j-1,j,j+1,j+2)]
   return b.lerp(c,u)+.5*u*(1-u)*((1-u)*(2*b-a-c)+u*(2*c-b-d))
  glass=[]
  for it in range(13):
   t=it/12
   row=[]
   for ix in range(31):
    j=min(4,ix//6)
    u=ix/6-j
    top=lensline(inner[:6],j,u)
    bottom=lensline(inner[::-1][:6],j,u)
    p=top.lerp(bottom,t)
    # Cylindrical face under a shallow transverse crown.
    crown=4*t*(1-t)*S(ix*pi/30)
    p.z+=-.81+1.65*crown
    row.append(tuple(p))
   glass.append(row)
  edgegrid(glass,4,8,0,1)
  for rim in (glass[0],glass[-1]):
   cord([V(p)+V((0,0,.24)) for p in rim],.67,14,6)
  # Thin ceramic break at the end of the clear aperture.
  cord([row[-1] for row in glass],1.21,0,6)
  # Thick brow underside beneath the shell.
  cord([(0,-5,135),(16,0,134),(34,8,130),(55,16,121),(73,24,105),(85,18,89)],1.41,14,6)
  # A single front bevel, without a second exposed layer at the temple.
  browline=[(0,-1,134),(15,4,133),(34,12,129),(54,20,120),(72,28,104),(80,24,93),(86,20,82)]
  edgegrid([[V(pt)+V((0,h,off)) for pt in browline] for h,off in [(6,-5),(1,1.1),(0,1.2),(-2,.17)]],6,0,0,1)
  cord(browline,.68,3,6)
  # Subtle vertical break from the brow point to the temple bevel.
  cord([cap(45.75,.011*j,.15) for j in range(45)],.52,0,6)
  # One flush rail extends into the side panel above the ear.
  seam([(84,14,81),(88,14,73),(96,26,54),(102,24,41),(106,20,26),(109,7,13)],.68,0)
  seam([(102,-42,38),(111,-13,14),(109,9,7),(103,19,-29)],1.20,2)
  # Side seal, machined temple covers and fasteners.
  sidePanel=[(84,19,83),(98,29,55),(110,23,17),(111,-13,10),(108,-47,27),(97,-51,49),(85,-12,81)]
  slice3(sidePanel,13,0,1.9,(-1,0,0))
  slice3([(100,25,53),(111,18,20),(112,-11,15),(108,-28,27),(101,-18,53)],6,0,.7,(-1,0,0))
  with frame(105.4,-2,42,yaw=65):
   disk(0,0,-5,2.53,8,2,12,.16);bolt(0,0,-1,2.5)
  with frame(102,-41,41,yaw=72):disk(0,0,-3.3,4.34,10.6,2,12,.2);bolt(0,0,2,3.8)
  # Filter grille. Each slot is an actual recess between ribs.
  ribs=[(21,-32,132),(35,-40,126),(82,-16,88),(88,-10,66)]
  bottom=[(23,-103,116),(39,-96,109),(79,-76,75),(90,-63,48)]
  def cheek(t,inset=0):
   return [tuple(line(a,b,t)+V((-inset*.65,0,-inset*.8))) for a,b in zip(ribs,bottom)]
  top=[(13,-22,131),(33,-32,128),(80,-7,91),(87,-4,70)]
  edgegrid([top,cheek(0),cheek(1)],10,1,.74)
  # Machined outer layer with continuous rails at the edges of all three vents.
  def grid(t):
   a,b,c,d=map(V,cheek(t))
   return [tuple(p+V((2.3,.15,3.8))) for p in (a,b,b.lerp(c,.19),b.lerp(c,.78),c,d)]
  # Carry both rails down the entire cheek. The louvres end inside
  # them, without the seven transverse construction cuts of a stacked vent.
  for sl in (slice(0,3),slice(3,6)):
   edgegrid([grid(t)[sl] for t in (0,.29,.63,1)],6,1,.45,1)
  for lo,hi in [(0,.135),(.272,.385),(.522,.635),(.772,1)]:
   edgegrid([grid(lo)[2:4],grid(hi)[2:4]],6,1,.62)
   for e in [lo,hi]:cord([grid(e)[2],grid(e)[3]],.49,3,5)
  for lo,hi in [(.135,.272),(.385,.522),(.635,.772)]:
   edgegrid([[tuple(V(p)+V((.47,0,.95))) for p in cheek(t)[1:3]] for t in (lo,hi)],2,14,.12)
  cord([ribs[0],bottom[0]],.5,6)
  # Trim the two chamfers at the top and the far side of the vent block.
  for k in (1,4):
   cord([grid(f)[k] for f in (0,.5,1)],.83,3)
  cord([grid(0)[i] for i in [0,1,4]],.91,3)
  seam([(83,-8,91),(88,-8,70),(94,-28,57),(90,-60,47)],1.18,14)
  # Framed edge of the cheek follows the lower jaw into the nape.
  seam([(23,-102,117),(42,-98,107),(73,-77,74),(86,-64,51),(93,-40,32),(98,-28,12),(101,-19,-11)],1.36,3)
  seam([(85,16,73),(101,21,50),(105,10,26),(106,-10,14),(101,-41,-13),(98,-52,-28),(94,-48,-48)],.91,3)
  seam([(0,-52,-121),(43,-52,-112),(69,-54,-86),(87,-50,-58),(94,-20,-42)],1.7,2)
  seam([(0,2,-131),(47,5,-118),(81,6,-88),(101,6,-44),(104,7,-4)],1.9,14)
  # Upper rim wraps around the nape, the band below picks up the dome ridge.
  seam([(0,-43,-127),(45,-43,-116),(68,-44,-99),(87,-39,-78)],1.13,14)
  seam([(0,-7,-132),(48,-6,-120),(76,1,-96),(83,8,-83)],.97,3)
  
  slice3([(82,2,-86),(106,7,-44),(106,-15,-24),(94,-54,-40),(73,-60,-82)],12,0,1.3,(-1,0,0))
  seam([(83,2,-85),(94,-16,-69),(93,-41,-57),(87,-57,-60)],1.5,2)

  seam([(0,-69,-113),(40,-66,-101),(69,-61,-78),(84,-56,-46)],.92,2)
  # Pair of flush gold inlays on the temple.
  for t in (58,64):
   edgegrid([[cap(t+j+10.3*h,.191+.134*h,.48) for j in (-1.64,1.64)] for h in (0,.25,.5,.75,1)],1.2,7,.13,1,lambda p:(-.74,-.36,-.5))
# Folded respirator shield, intentionally free of moulded grille or screws.
# Chin has two broad planar flanks and a narrow respirator bridge.
jaw=[(-13,-16,135),(13,-16,135),(33,-41,130),(38,-80,123),(26,-104,122),
      (14,-111,126),(-14,-111,126),(-26,-104,122),(-38,-80,123),(-33,-41,130)]
face=[(-12,-38,156),(12,-38,156),(15,-47,156),(22,-84,153),(14,-96,151),
      (10,-103,150),(-10,-103,150),(-14,-96,151),(-22,-84,153),(-15,-47,156)]
skin([(x,y,z-14) for x,y,z in jaw]+jaw+face,len(jaw),0,.65,False)
cord(face, .64,3,5,True)
for j in (0,1,3,5,6,8):cord([jaw[j],face[j]],.7,3)
for j in (-1,1):
 with frame(mirror=j):
  seam([(14,-17,135),(34,-40,131),(39,-79,124),(26,-104,122)],1.25,2)
  seam([(12,-17,136),(11,-38,157),(14,-46,157)],.52,6)
with frame(0,5,-126,yaw=180):
 box(0,-30,3,29,48,6,0,1.6)
 box(0,-26,5,22,28,3,0,1)
# Four-screw flush receiver, same latch datum as the separate Q4.
with frame(0,41,119.7,pitch=-16,scale=.81):
 pillow(0,0,-2,51,50,12,0,6,2,False)
 pillow(0,0,4,45,44,5,0,4,2,False)
 pillow(0,0,6.45,32,31,1.5,0,3,1,False)
 for sign in (-1,1):
  box(0,sign*14,7.4,29,2.0,2.2,2,.35)
  for j in (-1,1):disk(sign*18,17*j,6.4,2.15,.65,0,8,.12)
name('quad')
# Origin on the mounting surface, +Y towards raised latch.
plate(0,0,4,32,29,11,0,1.6)
for y,z in [(0,13),(-25,38)]:
 with frame(0,y,z,yaw=90):
  disk(0,0,0,7,36,0,16)
  for sign in (-1,1):
   disk(0,0,sign*14,8,5,3,16)
   disk(0,0,sign*18,5,3,2,12)
with frame(0,-12,26,pitch=43):
 box(0,0,0,24,10,36,0,1.3)
 box(0,4,0,12,4,24,3,.55)
box(0,-32,45,138,10,25,0,1.7)
for i in (-3,-1,1,3):
 with frame(i*27,-57,61 if abs(i)==1 else 51,yaw=i*7):
  box(0,23,0,31,9,35,1,1)
  bolt(-8,24,18,2.2);bolt(8,24,18,2.2)
  for z,r,d,c in [(-19,22,32,0),(-28,23,6,2),(-9,24,9,3),(5,23,21,1),(12,25,13,2),(21,24,5,3),(27,22,9,0),(31,20,3,6),(32,19,2,14)]:
   disk(0,0,z,r,d,c,24,.35)
  for j in range(16):
   u=2*pi*j/16
   box(25*C(u),25*S(u),12,2.6,3.5,12,0,.28,j*22.5)
  # Separate coated objective under the front locking ring. A single UV
  # island for all four lenses leaves two dedicated tiles for the garments.
  disk(0,0,32.43,17.1,.94,0,32,.16)
  disk(0,0,32.98,15.92,.62,14,32,.12)
  glass=[]
  for r in (16.15,15.35,14.4,13.6,12.7,11,9,7,5,3,1):
   for j in range(32):
    a=2*pi*j/32
    glass.append((r*C(a),r*S(a),33.28+1.93*(1-(r/16.15)**2)))
  n=32
  glass.append((0,0,35.21))
  mesh(glass,bridges(n,11)+[(320+i,320+(i+1)%32,352) for i in range(32)]+[tuple(range(31,-1,-1))],9,0,1)
  cord([(16.63*C(i*pi/16),16.63*S(i*pi/16),33.4) for i in range(32)],.54,3,6,True)

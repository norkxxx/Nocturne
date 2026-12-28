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
theta=list(range(-180,180,2))
if middle:theta=list(range(-180,180,5))
if distant:theta=list(range(-180,180,18 if horizon else 10))
theta=sorted(set(theta+[-46,46,-59,59]))
rings=24 if middle else 13 if horizon else 32 if distant else 44
if distant or middle:skin([cap(t,k/rings) for k in range(rings) for t in theta],len(theta),0,0,1)
else:linerDome()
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
# N-01. A continuous rolled rim returns inside the helmet. Unlike a solid
# loft it has no floor across the neck. Each profile is a closed tube section.
def neck_loop(y,rx,rz,z0,front=0,n=56):
 out=[]
 for j in range(n):
  t=j*2*pi/n
  sn=S(t)
  out.append((rx*sgn(C(t),.92),y-front*max(sn,0)**2,z0+rz*sgn(sn,.91)))
 return out
def padded_ring(profile,col):
 rings=[neck_loop(*a) for a in profile]
 n=len(rings[0]); total=n*len(rings)
 mesh(sum(rings,[]),[tuple(k%total for k in q) for q in bridges(n,len(rings)+1)],col,0,1)
padded_ring([(37,94,105,-4),(-10,104,121,-2),(-48,103,116,-3,3),
 (-68,100,111,-3,9),(-80,95,108,-3,15),(-87,90,104,-3,20),
 (-89,86,101,-3,19),(-89,79,93,-4,18),(-86,76,89,-4,18),
 (-79,76,90,-4,15),(-58,83,98,-3,8),(-17,93,110,-3,1),(29,85,96,-4)],2)
# Segmented seal and retaining lip inside the aperture.
padded_ring([(-74,95,108,-3,13),(-81,95,108,-3,16),(-86,93,106,-3,19),
 (-88,90,103,-3,20),(-88,88,102,-3,20),(-82,91,105,-3,17)],0)
padded_ring([(-64,84,98,-5,9),(-84,83,97,-5,18),(-90,80,94,-5,18),
 (-92,74,89,-5,17),(-90,71,86,-5,16),(-83,70,85,-5,14),(-64,75,90,-5,8)],14)
for row,thickness,col in [((-80,95.3,108.7,-3,16),1.25,3),((-88,87,102,-3,19),1.65,14),
                           ((-92,74,89,-5,17),1.25,5)]:
 cord(neck_loop(*row),thickness,col,6,True)
for section in range(8):
 t=pi*section/4
 # Replace the old moulded plug with eight separate comfort pads.
 rows=[]
 for y,rx,rz,z0,drop in [(-83,76,92,-5,14),(-77,70,84,-5,12),
                           (-64,69,82,-5,7),(-36,76,89,-4,2),(-27,85,100,-4,0)]:
  row=[]
  for j in range(9):
   phi=t+(j-4)*.088
   row.append((rx*C(phi),y-drop*max(0,S(phi))**2,z0+rz*S(phi)))
  rows.append(row)
 edgegrid(rows,7,5,.65,1,lambda p:(p.x/85,0,p.z/105))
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
  def visorSeal(t,h):
   return [tuple(line(a,b,t)+V((0,0,h))) for a,b in zip(outer,inner)]
  def closed(row):return row+[row[0]]
  edgegrid([closed(visorSeal(t,h)) for t,h in [(0,-.8),(.21,1.3),(.72,1.4),(1,.6),(1,-1.7)]],3.7,2,0,False)
  cord(visorSeal(.9,1.6),.77,14,7,True)
  cord(visorSeal(.48,2),.49,0,6,True)
  # One convex optical surface. Sample each edge separately and keep the
  # butt ends inside the seal. A common UV field covers the entire shield.
  def lensline(row,j,u):
   a,b,c,d=[V(row[max(0,min(i,5))]) for i in (j-1,j,j+1,j+2)]
   return b.lerp(c,u)+.5*u*(1-u)*((1-u)*(2*b-a-c)+u*(2*c-b-d))
  glass=[]
  samples=4 if horizon else 10 if distant or middle else 13
  for it in range(2*samples+1):
   t=it/(2*samples)
   row=[]
   for ix in range(5*samples+1):
    j=min(4,ix//samples)
    u=ix/samples-j
    top=lensline(inner[:6],j,u)
    bottom=lensline(inner[::-1][:6],j,u)
    p=top.lerp(bottom,t)
    # Cylindrical face under a shallow transverse crown.
    crown=4*t*(1-t)*S(ix*pi/(5*samples))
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
  # Machined temple clamp and a thin secondary seal following the glazing.
  for q in (1,-2):
   cord([V(p)+V((.15,0,.37)) for p in glass[q][7:-2]],.38,3,7)
  for row in ((2,7) if horizon else (4,16)):
   v=V(glass[row][-1])
   with frame(*v,yaw=54):
    disk(0,0,.6,2.55,1.9,0,18)
    bolt(0,0,1.52,1.82)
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
  if not distant:prismFilter(grid)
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
# Crown appliqués taper into the occipital rail. Rear covers incorporate
# opposed vents with dark bottoms, padded returns and separate edge strips.
for s in (-1,1):
 with frame(mirror=s):
  def crown(u,v,d=0):
   t=79+v*60+8*S(v*pi)
   f=.072+(.46+.09*S(pi*v))*(.5+.5*u)
   f=f*(.86+.14*S(v*pi))+.08*(1-v)
   return V(cap(t,f,d))
  for u0,u1 in [(-1,-.28),(-.21,1)]:
   patch=[]
   for k in range(25):
    v=k/24
    row=[]
    for t,h in [(0,.28),(.06,1.34),(.18,2.34),(.48,2.75),(.85,2.44),(.96,1.34),(1,.25)]:
     row.append(crown(u0+t*(u1-u0),v,h*min(1,12*v,12*(1-v))))
    patch.append(row)
   edgegrid(patch,3,0,0,1,lambda p:V((-p.x,5-p.y,-p.z)).normalized())
   cord([r[1] for r in patch],.63,3,7)
   cord([r[-2] for r in patch],.51,2,7)
  for j in range(5):
   path=[crown(-.87+.42*i/10,.33+j*.094+.048*i/10,2.95) for i in range(11)]
   cord(path,1.83,14,9)
   cord([crown(-.87+.42*i/10,.35+j*.094+.048*i/10,2.4) for i in range(11)],.75,3,7)
  for v in (.11,.85):
   pt=crown(.22,v,2.3)
   with frame(*pt,yaw=79+v*60+8*S(v*pi),pitch=-39):
    disk(0,0,.1,4.2,1.6,2,20)
    bolt(0,0,1,2.76)
if not distant:prismShield()
seal_dome()
# Maintain the helmet's original pivot (0,40,133) and both hinge stops.
# The eye inserts are centred at (+/-41.6,6.8). Set the folded bridge
# height from the deployed optical axis. Keep the rear cups on that axis.
def q4_axis(i):return i*27+(18.8 if i>0 else -18.8)
q4_y=6.8-40
name('quad')
if not distant:prismBridge()
# Origin on the mounting surface, +Y towards raised latch.
plate(0,0,4,32,29,11,0,1.6)
for y,z in [(0,13),(q4_y+32,38)]:
 with frame(0,y,z,yaw=90):
  disk(0,0,0,7,36,0,16)
  for sign in (-1,1):
   disk(0,0,sign*14,8,5,3,16)
   disk(0,0,sign*18,5,3,2,12)
with frame(0,(q4_y+32)/2,25.5,pitch=2.75):
 box(0,0,0,24,10,26,0,1.3)
 box(0,4,0,12,4,24,3,.55)
box(0,q4_y+25,45,175.6,10,25,0,1.7)
with frame(0,q4_y+25,57.5):
 plate(0,0,.26,32,8.5,2.1,2,.48)
 flat_stamp('optic',22,6.52,1.52)
 for s in (-1,1):
  with frame(s*13.16,0,1):socket(1.31)
  for t in (58,63,68,73,78,83):
   box(s*t,1 if t==68 else 0,.21,1.3,4.38 if t==68 else 2.62,.8,7 if t==68 else 3,.15)
for i in (-3,-1,1,3):
 with frame(q4_axis(i),q4_y,61 if abs(i)==1 else 51,yaw=i*7):
  box(0,23,0,31,9,35,1,1)
  bolt(-8,24,18,2.2);bolt(8,24,18,2.2)
  for z,r,d,c in [(-19,22,32,0),(-28,23,6,2),(-9,24,9,3),(5,23,21,1),(12,25,13,2),(21,24,5,3),(27,22,9,0),(31,20,3,6),(32,19,2,14)]:
   disk(0,0,z,r,d,c,44,.35)
  # Rubber cup, retaining springs and two different rolled collars.
  for z,r,w,c0 in [(-35,21.5,1.6,2),(-33,21.6,1,3),(-17,22.2,.69,3),(3.8,23.1,.68,2),(22.5,24,.62,6),(29,22,.95,2)]:
   gasket(0,0,z,r,w,c0,44)
  for j in range(24):
   u=2*pi*j/24
   box(25*C(u),25*S(u),12,2.6,2.98,12,0,.28,j*15)
  if not distant:prismLens(i)
  # Separate coated objective under the front locking ring. A single UV
  # island for all four lenses leaves two dedicated tiles for the garments.
  disk(0,0,32.43,17.1,.94,0,32,.16)
  disk(0,0,32.98,15.92,.62,14,32,.12)
  glass=[]
  opticN=12 if horizon else 20 if distant else 36 if middle else 92
  for r in (16.15,15.35,14.4,13.6,12.7,11,9,7,5,3,1):
   for j in range(opticN):
    a=2*pi*j/opticN
    glass.append((r*C(a),r*S(a),33.28+1.93*(1-(r/16.15)**2)))
  n=opticN
  glass.append((0,0,35.21))
  mesh(glass,bridges(n,11)+[(10*n+i,10*n+(i+1)%n,11*n) for i in range(n)]+[tuple(range(n-1,-1,-1))],9,0,1)
  gasket(0,0,33.42,16.63,.54,3,56)
  gasket(0,0,33.17,18.75,.41,0,56)
  for j in range(6):
   a=rad(j*60+30)
   box(17.91*C(a),17.91*S(a),33.48,1.68,1.9,.77,3,0,j*60+30)
   disk(17.91*C(a),17.91*S(a),33.91,.54,.27,14,8,0)
  for j in range(-2,3):
   a=rad(90+j*6.2)
   box(21.9*C(a),21.9*S(a),26.4,.78,1.1,4.55 if j==0 else 2.67,6,0,j*6.2)

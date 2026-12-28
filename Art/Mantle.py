"""Three overlapping compound curves. The outer ridge trails the peak of the deltoid.
Each course is swept through five profiles, sampled symmetrically at the back."""
name('pauldron')
# Tangential x, axial y, radial z. Order from the top of the arm to the breast.
# The two upper returns feed into the harness. The lower return ends short
# of the anterior axillary line, leaving a crescent of sleeve visible.
courses=[
 ([(0,192,-27),(30,189,-23),(54,184,-21),(71,171,-19),(81,156,-18),(90,134,-19),(96,115,-26)],
  [(0,132,74),(32,133,72),(61,132,61),(77,126,53),(89,121,37),(96,112,12),(98,106,-14)],
  [(0,49,107),(29,47,105),(61,39,95),(82,29,79),(94,50,59),(101,76,29),(104,94,0)]),
 ([(0,94,81),(26,94,79),(49,92,70),(70,89,55),(78,80,40),(82,69,20),(85,58,8)],
  [(0,40,98),(30,39,96),(55,37,85),(74,33,69),(83,34,53),(90,39,36),(92,44,21)],
  [(0,-16,104),(30,-19,101),(54,-25,93),(78,-37,74),(88,-21,56),(94,-6,39),(96,8,24)]),
 ([(0,29,87),(19,30,85),(38,30,79),(55,28,69),(68,24,57),(75,21,45),(77,19,32)],
  [(0,-30,94),(20,-31,91),(40,-32,83),(56,-33,75),(68,-25,64),(77,-19,51),(81,-9,36)],
  [(0,-84,99),(20,-85,98),(36,-81,93),(51,-78,86),(64,-66,78),(75,-50,64),(83,-36,48)])]
def smoothstrip(pts,x):
 x=max(0,min(len(pts)-1,x));i=min(len(pts)-2,int(x));t=x-i
 a,b,c,d=[V(pts[max(0,min(len(pts)-1,j))]) for j in (i-1,i,i+1,i+2)]
 return b+(c-a)*(.5*t)+(2*a-5*b+4*c-d)*(.5*t*t)+(3*(b-c)+d-a)*(.5*t**3)
def shellpt(j,u,f,lift=0):
 top,mid,hem=[smoothstrip(p,abs(u)) for p in courses[j]]
 # Keep the V crease on the lower edge instead of rounding off its apex.
 h=courses[j][2];a=min(5,int(abs(u)))
 hem.y=line(h[a],h[a+1],abs(u)-a).y
 p=top*(1-f)**2+(1.65*mid-(top+hem)*.325)*(2*f*(1-f))+hem*f*f
 if u<0:p.x=-p.x
 if u>0:p.y-=1.4*min(u,1)
 if j<2 and u<0:p.z-=8.8*f*f*exp(-((u+3.46)/1.28)**2)
 # Deltoid crown and pressed-in line on the medial return. Move all the
 # hardware with this surface, including the anchors below the rim.
 if not j:
  p.y+=3.4*S(pi*f)*(1-min(1,abs(u)/6))
  q0=abs(u)-5.20-.06*f
  p.z+=min(0,q0)*.44-1.2*exp(-(q0/.45)**2)
 else:
  p.y-=2.2*f*max(0,1-abs(u)/2)
  p.z+=2.6*f*f*max(0,1-abs(u)/3)
  # Give the lower plates an inset top edge, sheltered by the lip above.
  p.z-=6.9*exp(-((f-.32)/.23)**2)
  p.x*=1-.037*exp(-((f-.28)/.28)**2)

 # A pressed crease rolls over the flank of each lamella. Its summit
 # has a small radius and a wide, shallow fall toward the strike face.
 t=abs(u)
 bend=1.2-.15*f
 bevel=exp(-((u-bend)/.52)**2)
 if j==0:
  p.y+=6.2*exp(-((f-.37)/.19)**2)*exp(-((t-1.42)/1.47)**2)
  p.y+=2.85*f*f
  p.z-=1.9*f+3.3*(1-min(1,t/4))*S(pi*f)
  p.z+=2.2*bevel+.91*max(0,f-.38)+2.6*S(pi*f)*exp(-((t-1.6)/1.8)**2)
  p.y+=2.15*bevel*(1-f)
  p.y+=1.85*S(pi*f)*exp(-((t-.8)/1.57)**2)
 elif j==1:
  p.z+=2.35*bevel-2.75*f-2.2*(1-f)-3.4*exp(-((f-.52)/.29)**2)*exp(-((u-1.17)/1.67)**2)
  p.y+=.86*f
 else:
  p.z+=2.5*bevel-2.65*f+2.35
  p.y+=2.35*f+2.3*f*max(0,1-t/2)
 # Pressing allowance for the fore and aft overlaps, plus a subtle turned-down lip.
 q=V((p.x*.009,.02+(1-f)*(.90 if not j else .28),max(-.23,p.z*.01))).normalized()
 return p+q*lift
for j in range(3):
 # Smooth radii and a distinct, double-bevelled lower cut.
 us=[k/11 for k in range(-66,67)]
 fs=[0,.04,.11,.18,.24,.29,.34,.395,.45,.51,.57,.63,.70,.77,.84,.91,.95,.966,.985,1]
 fs=sorted(fs+[(a+b)/2 for a,b in zip(fs,fs[1:]) if b-a>.04])
 if middle:
  us=[k/4 for k in range(-24,25)]
  fs=[0,.07,.17,.27,.39,.51,.63,.74,.85,.94,.98,1]
 if distant:
  us=[k/2 for k in range(-12,13)]
  fs=[0,.12,.33,.51,.73,.85,.96,1]
 if horizon:
  us=list(range(-6,7));fs=[0,.27,.54,.79,1]
 def shell(u,f,v=0):return shellpt(j,u,f,v)
 g=[[shell(u,f, -1.32 if f==1 else -.25 if f==.985 else 0) for f in fs] for u in us]
 def inward(p):return V((-p.x,-max(0,p.y-(60,24,-15)[j])*.61,-p.z)).normalized()
 edgegrid(g,6.1,1,0,1,inward)
 capUV[models[model][-1][0]]=(us,fs)
 lip=[]
 for u in us:
  p=shell(u,1,-1.3);v=inward(p)
  lip.append([p+v*1.6,p+v*2+V((0,-3.1,0)),p+v*13+V((0,-3.3,0)),shell(u,.835,-11)])
 edgegrid(lip,2.1,2,0,1,(0,1,0))
 cord([shell(u,.99,.1) for u in us],.68,6,6)
 cord([shell(u,.967,.01) for u in us],.51,3,5)
 for s in [-1,1]:
  cord([shell(6*s,f,.12) for f in fs],.86,3,6)
  # Turned armour hems, narrow fluted recess and independent inner lips.
  if j>0:
   inset=[[shell(s*(.31+u*2.24),f+.036*u,h) for u in (0,.18,.45,.75,1)]
          for f,h in ((.61,.14),(.65,1.48),(.80,1.77),(.86,.43))]
   edgegrid(inset,3,0,0,1,inward)
   cord(inset[2],.64,3,6)
  for t in (.65,.707,.764):
   cord([shell(s*(3.28+.67*i/8),t+.061*i/8,1) for i in range(9)],.94,14,6)
  # Narrow pressed return at the shoulder seam and two countersunk fasteners per side.
  if j==0:
   # Cloth-facing strip turns from the cap into the inner fixing.
   binding=[]
   path=[(0,.419,0),(.68,.421,0),(1.45,.443,0),(2.21,.451,0),
         (3.02,.446,0),(3.86,.461,0),(4.59,.522,0),(5.11,.652,0),
         (5.35,.76,0),(5.43,.95,0)]
   for r in range(37):
    u,f,_=smoothstrip(path,r/4)
    t=max(0,min(1,(r-20)/12))
    binding.append([shell(s*(u+d*t*.54),f-.089*d*(1-t),.67) for d in (0,.17,.81,1)])
   edgegrid(binding,2,0,0,1,inward)
   cord([r[0] for r in binding],.98,6,6)
   cord([r[-1] for r in binding],.68,3,6)
  for u in ((3.0,5.56) if j==0 else (3.,5.46) if j==1 else (3.,)):
   f=.896 if u<4 else .844
   p=shell(u*s,f,.32)
   n=(shell(u*s+.02,f)-shell(u*s-.02,f)).cross(shell(u*s,f+.01)-shell(u*s,f-.01)).normalized()
   if n.dot(p)<0:n=-n
   with frame(*p,yaw=math.degrees(atan2(n.x,n.z)),pitch=-math.degrees(math.asin(n.y))):
    disk(0,0,.4,4.1,1.3,2,12,.2)
    bolt(0,0,1.23,3.03)
 cap_return(j,shell,inward)
 if not distant:prismShoulder(j,shell,inward)
 if not distant and not middle:prismSpacing(j,shell,inward)
# Painted slash pair on the forward quarter of the crown.
# Orthogonal projection into the work plane tangent to the pauldron. Inverse mapping by
# two coordinates keeps both bars parallel even as the ceramic curves under the paint.
def project_brand(u,f):
 pt=V(after('pauldron',shellpt(0,u,f,1.25)))
 return V((.583*pt.x-.284*pt.y+.760*pt.z,.17*pt.x+.957*pt.y+.222*pt.z))
center=project_brand(-2.06,.711)
for s in [-1,1]:
 def pigment(a,b):
  target=center+V((s*6.37+b-13.68*a,-26.3*a))
  u,f=-2.045,.727
  for i in range(7):
   v=project_brand(u,f)
   J=M(((project_brand(u+.005,f)-v)/.005,(project_brand(u,f+.003)-v)/.003)).transposed()
   du,df=J.inverted()@(target-v)
   u+=du;f+=df
  assert -4<u<0 and .17<f<.91,(u,f)
  return shellpt(0,u,f,1.35)
 edgegrid([[pigment(k/7-.5,t) for t in (-3.46,0,3.46)] for k in range(8)],2.8,7,0,1,(.61,-.3,-.74))
# Dark flexible suspension under the floating lamellae. The crown rests on the padded yoke.
hull([(86,78,66,0,-12),(111,75,63,0,-9),(143,62,54,0,-18),(157,43,38,0,-22),(168,21,24,0,-27)],2,32,.92)
for side in [-1,1]:
 with frame(mirror=side):
  cord([(96,93,-10),(86,53,-3),(80,24,17),(72,-16,34),(68,-44,37)],2.3,2,6)

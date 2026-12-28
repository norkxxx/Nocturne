"""Pattern pieces fitted to the last cloth section. Coordinates are azimuth in radians
and height in millimetres. Each placket or pocket shares the deformation of the blank."""
def stitch(path,r=.88,ink=5):
 cord(path,r,ink,5)
def facing(angle,cut,material=4,pad=3.1,puff=1.6,n=12,welt=1,step=9):
 # Left/right distances, run and bias at each station. Thin edges sink into the weave.
 stations=[]
 for a,b in zip(cut,cut[1:]):
  steps=max(1,math.ceil(max(abs(b[0]-a[0]),132*abs(a[1]-b[1]),132*abs(a[2]-b[2]))/step))
  for i in range(steps):stations.append([a[j]+(b[j]-a[j])*i/steps for j in range(4)])
 stations.append(cut[-1])
 panel=[]
 for i,(y,l,r,bias) in enumerate(stations):
  val=min(1.,i*.5,(len(stations)-1-i)*.5)
  panel.append([surface(angle+l+(r-l)*t/n,y+bias*(2*t/n-1),pad+val*puff*(max(0,S(pi*t/n))**.75)) for t in range(n+1)])
 edgegrid(panel,pad+2.6,material,0,1,lambda p:V((-p.x,0,-p.z)).normalized())
 if welt:
  rim=[*panel[0],*[q[-1] for q in panel[1:]],*panel[-1][-2::-1],*[q[0] for q in panel[-2:0:-1]]]
  cord(rim,.96,5,5,True)
  if welt>=2:
   for j in [1,-2]:stitch([q[j] for q in panel],.48,13)
   for q in (panel[1],panel[-2]):stitch(q,.48,13)
 return panel

def jacketPattern():
 # Double standing collar with a lower opening under the chin.
 hull([(124,89,85,0,0),(156,84,82,0,-2),(179,77,79,0,-3),(185,73,71,0,-5)],2,42,.95)
 rim=[]
 for j in range(73):
  a=.038+(2*pi-.076)*j/72
  v=exp(-((a+pi)%(2*pi)-pi)**2/.25)
  row=[]
  for y,w,z in [(137,99,94),(152,93,91),(166,91,88),(184,89,87),(196,87,84),(201,84,82)]:
   t=(y-137)/64
   row.append(V(((w+1.6*S(4*a+t))*S(a),y+t*(7-20*v-5*C(a)),z*C(a)-3+t*2*S(6*a))))
  rim.append(row)
 edgegrid(rim,15,4,0,1,lambda p:V((-p.x,0,-p.z)).normalized())
 for j in (-1,-2,1):stitch([q[j] for q in rim],1.28 if j==-1 else .76,5 if j!=-2 else 13)
 for j in (-2,2):
  lockstitch([q[j]+V((q[j].x*.01,0,q[j].z*.01)) for q in rim],.6)
 for k in range(3,70,2):
  cord([p+V((p.x*.009,0,p.z*.009)) for p in rim[k][2:5]],.86,5)
 for q in [rim[0],rim[-1]]:stitch(q,1.3,2)
 # Flexible storm placket, narrow zipper tape and staggered teeth.
 zipcloth=facing(0,[(150,-.062,.062,0),(134,-.047,.047,0),(84,-.042,.042,0),
      (-35,-.042,.042,0),(-153,-.046,.046,0),(-241,-.048,.048,0),(-302,-.039,.039,0)],2,4.2,1.6,6,1,5)
 for j in (2,4):stitch([q[j] for q in zipcloth],.9,5)
 stitch([q[3] for q in zipcloth],1.08,3)
 for i in range(76):
  v=surface(.003*(-1)**i,143-5.8*i,6.6)
  box(*v,4.2,2.4,1.5,5,0)
 p=surface(0,121,7)
 with frame(*p):
  box(0,0,1,9,13,3,3,.6)
  box(0,-14,4,6,23,3,2,.75,-7)
  box(-1,-19,5.3,4,2,1,6,.22)
 for i in (-1,1):
  # Raglan shoulder yoke, diagonal chest entry and rib insert.
  def side(base,rows,*a):
   return facing(base,[(y,i*l,i*r,i0) for y,l,r,i0 in rows],*a)
  side(0,[(140,.42,1.30,1),(125,.24,1.46,6),(90,.077,1.37,14),
         (74,.079,1.14,15),(49,.14,.83,19),(45,.33,.62,8)],5,2.8,2,14,2)
  # Rolled transition between the back and front yoke, in double-stitched twill.
  side(0,[(160,.94,2.18,-.8),(156,.76,2.38,-1.2),(152,.72,2.45,-1.2),
       (145,.76,2.41,0),(139,.86,2.32,1),(129,1.05,2.21,2),(118,1.20,2.01,2),
       (112,1.38,1.79,1)],4,1.14,1.3,18,2,5.1)
  patch=side(0,[(23,.17,.76,23),(14,.12,.87,22),(-46,.12,.83,13),(-82,.14,.73,5),
         (-103,.27,.68,5),(-111,.38,.54,3)],4,3.8,3.4,13,2,7)
  tape=side(0,[(24,.14,.84,21),(11,.14,.84,21)],2,8,1,15,1,6)
  stitch(tape[len(tape)//2],.91,3)
  # Bellows and a diagonal access zipper follow the same fold field.
  for u in (2,-3):
   lockstitch([row[u]+V((i*.35,0,.55)) for row in patch],.65,5.3)
  for k in (3,6,9):
   stitch([q[k]+V((.28*i,0,1)) for q in patch[5:-2]],.84,5)
  for a,b in zip(tape[1][1:-1],tape[1][2:]):
   cord([line(a,b,.12)+V((0,-2,.7)),line(a,b,.26)+V((0,2,.7))],.74,3,6)
  p=tape[-1][-3]
  with frame(*p,yaw=i*32,roll=i*-13):
   box(0,0,2,7,9,3,3,.4);box(0,-10,3.8,5.6,18,3,2,.6)
  side(0,[(65,.99,1.36,8),(21,.9,1.51,7),(-64,.85,1.49,4),(-126,.64,1.54,10),
        (-172,.58,1.5,14),(-204,.76,1.4,10),(-221,.93,1.15,8)],2,2.6,2.2,8,1)
  side(0,[(-133,.25,.72,29),(-143,.25,.72,29)],5,4,1.8,12,1,5)
  # Articulated back yoke, elastic side rails and three floating chevrons.
  side(pi,[(141,.18,1.11,4),(118,.033,1.39,7),(95,.033,1.24,8),(69,.11,.88,13),
            (53,.2,.66,9)],5,3.2,2.5,12,1)
  side(pi,[(65,.73,1.23,9),(31,.68,1.39,9),(-66,.63,1.39,6),(-147,.54,1.43,7),
           (-175,.47,1.13,13),(-194,.58,.84,9)],2,3.3,2.4,8,1)
  for y,w in [(28,.64),(-40,.59),(-109,.53)]:
   side(pi,[(y,.065,w-.08,13),(y-9,.044,w,14),(y-36,.044,w-.02,14),
    (y-47,.086,w-.10,13)],4,3.3,3.8,8,1,9)
 # Sewn tab at the centre of the back.
 tab=facing(pi,[(124,-.18,.18,0),(119,-.21,.21,0),(94,-.21,.21,0),(90,-.18,.18,0)],2,8,1,8,1)
 p=surface(pi,107,10.8)
 with frame(*p,yaw=180):slash(0,0,0,.79)
 for y in (-263,-271,-279):
  stitch([surface(.061+(2*pi-.122)*i/93,y,1.4) for i in range(94)],1.04,5)

def waistPattern():
 # Belt follows the slanted top of the seat. The lower return of the fly
 # and the junction at the back are curved welts instead of free boxes.
 for side in (-1,1):
  s=side
  facing(0,[(40,.034*s,1.64*s,0),(-2,.034*s,1.64*s,0)],5,10,1.6,27,2)
  facing(pi,[(40,0,1.55*s,0),(-2,0,1.55*s,0)],5,10,1.6,26,2)
  for a in (.37,1.14,1.99,2.81):
   facing(a*s,[(50,-.068,.068,1),(44,-.072,.072,0),(-3,-.069,.069,0),(-10,-.06,.06,0)],4,14,2.3,4,1)
  facing(pi, [(-15,.072*s,1.18*s,10),(-21,.041*s,1.31*s,10),
       (-54,.039*s,1.24*s,8),(-86,.10*s,.89*s,12),(-101,.29*s,.71*s,9)],4,3.5,3.6,12,1,6)
  facing(pi,[(-23,.23*s,.98*s,7),(-33,.23*s,.98*s,7)],2,8,1.8,12,1)
  facing(0,[(-31,.37*s,1.28*s,-24),(-41,.37*s,1.28*s,-24)],5,4,1.4,11,1)
  stitch([surface(pi+s*.044,-2-3*j,2.2) for j in range(46)],1.22,5)
 facing(0,[(4,-.115,.11,0),(-73,-.112,.105,0),(-114,-.069,.088,1),(-130,-.003,.064,-4)],4,4,1.5,7,1,5)
 p=surface(0,20,14)
 with frame(*p,roll=90):buckle(0,0,0,.91)

def armPattern():
 pocket=facing(.91,[(111,-.31,.27,4),(102,-.42,.39,3),(58,-.45,.42,0),
       (16,-.41,.4,1),(6,-.26,.29,-2)],4,3.9,4.8,9,2,6)
 facing(.91,[(103,-.42,.39,3),(82,-.41,.4,1),(76,-.22,.25,0)],5,10,1.3,10,1)
 for a in (-.06,.88):
  stitch([surface(a-.20+.0057*i+.071*C(i*.131),-5-3*i,1.58) for i in range(46)],1.1,13)

def legPattern():
 # Bellowed cargo pocket held down by two bands. Stays under the outer tasset.
 facing(1.31,[(126,-.39,.38,4),(111,-.56,.5,2),(75,-.56,.53,2),(-28,-.48,.5,-2),
     (-40,-.42,.4,-1)],4,4.4,6.9,14,2,7)
 facing(1.31,[(119,-.56,.56,4),(86,-.56,.56,3),(73,-.39,.39,3)],5,11.3,2.3,14,2)
 for offset in (-.29,.29):
  facing(1.31+offset,[(109,-.086,.086,1),(70,-.09,.09,0),(46,-.08,.08,0)],2,14.4,1.8,5,1)
 for a in (2.38,3.92):
  for k in (0,.047):
   stitch([surface(a+.105*S(i*.071)+k,132-3.75*i,1.3) for i in range(65)],1 if k==0 else .59,5 if k==0 else 13)

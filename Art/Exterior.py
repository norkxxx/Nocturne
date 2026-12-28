"""Outside finish of the NOC graphite kit. All functions use the parent pattern in mm."""
sys.path.insert(0,str(art/'Materials'))
from Plates import bounds as press_rect
printed={}
def stamp(key,point,into=(0,0,-1),nx=4,ny=2,thickness=.85):
 # A closed insert. The front follows the panel UVs, the return is solid dark TPU.
 x,y,a,b=press_rect(key)
 uv=[];grid=[]
 for j in range(ny+1):
  row=[]
  for i in range(nx+1):
   s=i/nx;t=j/ny
   row.append(point(s,t))
   uv.append(((x+s*(a-x))/1024,(y+t*(b-y))/1024))
  grid.append(row)
 edgegrid(grid,thickness,14,0,1,into)
 printed[models[model][-1][0]]=uv
def flat_stamp(key,w,h,z):
 stamp(key,lambda u,v:((u-.5)*w,(v-.5)*h,z),nx=2,ny=1,thickness=.82)
def seal_dome():
 # The serial is flush on the port side. Increasing azimuth points right
 # when the part is viewed normal to the shell, so the text is never mirrored.
 def uv(s,t,lift):
  return V(cap(-116+23*s,.241+.070*t,lift))
 inward=lambda p:V((-p.x,5-p.y,-p.z)).normalized()
 stamp('dome',lambda s,t:uv(s,t,3.54),inward,8,2,2.4)
def chest_id(profile):
 # Follow the upper folded wing, including its non-constant pitch.
 def p(s,t,h):
  u=.077+s*.522
  return line(line(*profile[0][:2],u),line(*profile[1][:2],u),.62-.253*t)+V((0,0,h))
 rim=[[p(s,t,h) for t,h in ((-.16,.72),(-.08,2.61),(.04,2.94),(.94,2.94),(1.08,2.58),(1.16,.72))] for s in (-.06,.02,.5,.98,1.06)]
 edgegrid(rim,2.2,0,0,1)
 stamp('chest',lambda s,t:p(s,t,3.16),nx=5,ny=2)
def witness(profile):
 # Three stepped cuts opposite the data insert, no reversed lettering.
 def at(u,v,h):
  return line(line(*profile[0][:2],u),line(*profile[1][:2],u),v)+V((0,0,h))
 for j in range(3):
  u=.15+j*.136
  g=[[at(u+i+.137*t,.60-.22*t,h) for i,h in [(0,1.1),(.012,2.55),(.072,2.5),(.086,1.13)]] for t in (0,.5,1)]
  edgegrid(g,2,14,0,1)
  cord([a[1] for a in g],.42,3,5)
def pack_cover():
 # A bowed Cordura shell, tucked at the vertical zipper seams, compressed under
 # the four straps. The gusset and bindings close back into the existing rim.
 def field(x,y):
  fold=.76*S(.108*x+.045*y)+.72*C(.135*y+.048*x)+.44*S(.205*y-.084*x)
  pressure=1-.88*min(1,sum(exp(-((y-t)/14)**2) for t in (-79,-39,1,41)))
  edge=max(0,1-(x/93)**6)*max(0,1-((y+5)/146)**10)
  dent=exp(-((abs(x)-58)/15)**2)*C(.14*y-.068*abs(x))
  return 98.7+edge*(1.55+(.96*fold+dent+.66)*pressure)-6.8*(abs(x)/93)**11-6.2*((y+5)/146)**16
 def co(x,y,d=0):return V((x,y,field(x,y)+d))
 grid=[]
 for j in range(77):
  y=-146+282*j/76
  width=89-29*(abs(y+5)/141)**11
  grid.append([co(width*k/24,y) for k in range(-24,25)])
 edgegrid(grid,9,13,0,1)
 for sign in (-1,1):
  side=[row[0 if sign<0 else -1] for row in grid]
  cord(side,1.66,2)
  lockstitch([co(p.x*.968,p.y,.39) for p in side],.61,4.7)
  # Individual teeth follow the radius of the front compartment, two strands.
  path=[(sign*x,y,81) for x,y in [(0,146),(39,146),(61,145),(78,138),(91,124),(96,106),(96,57),(96,-18),(96,-63),(96,-106),(91,-125),(78,-139),(56,-146)]]
  steps=92
  path=[roundSample(path,i*(len(path)-1)/steps) for i in range(steps+1)]
  lens=[0.]
  for p,q in zip(path,path[1:]):lens.append(lens[-1]+(p-q).length)
  # A continuous backing tape inside the chain, including the radius.
  cord(path,2.25,14,6)
  for off in (-1,1):
   for j in range(112):
    length=(j+.5+off*.18)*lens[-1]/112
    k=next(n for n,v in enumerate(lens) if v>length)
    t=(length-lens[k-1])/(lens[k]-lens[k-1])
    p=path[k-1].lerp(path[k],t)
    axis=path[k]-path[k-1]
    normal=V((-axis.y,axis.x,0)).normalized()*sign
    p+=1.02*normal
    with frame(*p,roll=math.degrees(atan2(normal.y,normal.x))):
     box(.52,0,off*1.17,2.71,1.92,2.47,1 if off==1 else 0,0)
 # Woven ID tape above the lower welt, side clips sewn to the shell.
 def banner(u,v,h=0):
  return co(51.5+62*(u-.5),96+19.5*(v-.5),h)
 edgegrid([[banner(s,t,d) for t,d in [(-.20,-.65),(-.10,1.58),(.53,1.95),(1.11,1.58),(1.2,-.53)]] for s in [i/16-.055 for i in range(19)]],4,5,0,1)
 stamp('pack',lambda u,v:banner(u,v,2.91),nx=18,ny=6,thickness=3.45)
 for v in (-.076,1.076):
  lockstitch([banner(k/24,v,2.47) for k in range(25)],.58,4.43)
 # Raised retaining tab with a bent end and an inset pull tongue.
 with frame(-47,98,100,roll=3):
  for i in (-1,1):
   drawcord([(i*18,-21,-1),(i*19,-15,2),(i*15,-4,8),(i*8,6,9),(i*6,20,2),(i*6,24,-3)],1.86,2)
  pillow(0,5,7,30,17,5,2,3,1,False)
  for x in range(-10,11,4):box(x,5,9.24,2,12,1.65,1,.46)
 # Reinforced stop at the two bottom corners.
 for s in (-1,1):
  with frame(s*53,-126,97,yaw=s*7,roll=12*s):
   disk(0,0,.6,6.3,4.8,2,24,.4)
   annulus(2.94,5.3,3.74,1.84,3,32)
   disk(0,0,3.01,2.99,1.21,14,24,.1)
def cap_return(j,shell,inward):
 # The black spring retainers follow each lamella rather than floating off its apex.
 for side in (-1,1):
  def pt(u,f,h):return shell(side*u,f,h)
  if j==0:
   a=[(.27,.57),(.49,.57),(.72,.58),(.90,.605),(1.07,.675),(1.07,.745),(.91,.814),(.62,.85),(.3,.85)]
   path=[roundSample(a,i/4) for i in range((len(a)-1)*4+1)]
   for off,r,c in [(0,.75,14),(.025,.43,3)]:
    cord([pt(u,t+off,1.01) for u,t in path],r,c,5)
   for k in range(5):
    u=.355+k*.107
    cord([pt(u+.078*t,.65+t*.093,1.13) for t in (0,.5,1)],.84,0,5)
  else:
   # Row of three pressed vents on the cheek, with a folded rim.
   for i in range(3):
    u0=1.1+.30*i
    g=[[pt(u0+u+.155*t,.708+.093*t,h) for u,h in ((0,1.2),(.031,2.53),(.162,2.55),(.195,1.16))] for t in (0,.5,1)]
    edgegrid(g,2.24,14,0,1,inward)
    cord([a[1] for a in g],.42,3,5)
def wrist_seal():
 # Raised elastomer pull, ribbed separately from the metallic sleeve.
 for i in range(7):
  box((i-3)*3.76,0,1.22,1.84,7.2,1.3,2,.48,12)
 for x in (-14.4,14.4):
  disk(x,0,1.1,1.27,.67,3,12,.12)
def knee_screws():
 for x in (-16,16):
  for y in (-20,20):
   with frame(x,y,2.76):socket(1.41)
 for i in (-1,1):
  drawcord([(i*21,-14,2),(i*22,-4,2.66),(i*22,9,2.66),(i*21,14,2)],.59,14)
def thigh_batten(g):
 for j in [1,2]:
  # The outboard diamond is held by two steel inserts.
  def at(u,v,d):
   p=line(line(*g[j][3:5],u),line(*g[j+1][3:5],u),v)
   return p+V((.65*d,0,.74*d))
  grid=[[at(u,f,h) for u,h in ((.09,-.5),(.18,1.48),(.34,2),(.72,2),(.8,1.38),(.91,-.6))] for f in (.09,.13,.32,.5,.7,.87,.91)]
  edgegrid(grid,5,0,0,1,(-.65,0,-.74))
  for t in (.155,.83):
   with frame(*at(.49,t,1.79),yaw=40):socket(1.95)

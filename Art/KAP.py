"""N-02 compressed air-spacer cassette set. Millimetres in the final, fitted chest frame.
Generate separate, closed, sewn solids. Keep one rigid chest attachment in the client.
The stage can isolate the same triangles using Materials/kap.json, no display proxies.
"""
from mathutils.bvhtree import BVHTree
def fitKAP():
 global finishedFrame
 body=models['chest']
 shell=body[0][0]
 lining=BVHTree.FromPolygons([v.co.copy() for v in shell.vertices],[p.vertices[:] for p in shell.polygons])
 def radial(a,y):
  unit=V((S(a),0,C(a)))
  length=lining.ray_cast((0,y,0),unit)[3]
  if length is None:raise ValueError((a,y))
  return unit,length
 # The bottom return of the mirrored hard plate used to cut into the rear fabric.
 # Set an inner stop *before* attaching the support tapes. Retain the outer profile.
 for part,col in body[prismLinerCount:]:
  changed=False
  for v in part.vertices:
   x,y,z=v.co
   if -222<y<134:
    unit,r=radial(atan2(x,z),y)
    radius=math.hypot(x,z)
    # Long rear facets bridge the lumbar taper. Offset their underside too.
    lumbar=max(0,min(1,-z/82))*max(0,min(1,(15-y)/65))
    gap=r+2.55+2.18*lumbar-radius
    if gap>-1.2:
     v.co+=unit*(.5*(gap+sqrt(gap*gap+.32)))
     changed=True
  if changed:part.update()
 finishedFrame=True
 @contextmanager
 def record(key):
  start=len(body)
  yield
  assert start<len(body) and key not in kapLayout
  kapLayout[key]=(start,len(body))
 def interval(n):return [2*j/n-1 for j in range(n+1)]
 # Closely spaced stations keep the rounded boxing intact around the pad lips.
 rim=[-1,-.988,-.954,-.909,-.856,-.782,-.652,-.485,-.318,-.159]
 steps=rim+[0]+[-q for q in rim[::-1]]
 def patch(fn,us,vs,mat,depth,tile=None,coord=None):
  grid=[[fn(u,v) for u in us] for v in vs]
  edgegrid(grid,depth,mat,0,2,lambda p:V((p.x,0,p.z)).normalized())
  if tile is not None:
   kapMaps[body[-1][0]]=([coord(u,v) if coord else ((u+1)*.5,(v+1)*.5) for v in vs for u in us],tile)
 def perimeter(fn,arr):
  return [fn(u,-1) for u in arr[:-1]]+[fn(1,v) for v in arr[:-1]]+[fn(-u,1) for u in arr[:-1]]+[fn(-1,-v) for v in arr[:-1]]
 def corner(u,v,k=.24):
  # Map a square into a filleted rectangle, including the inner rows of the fillet.
  a=max(0,abs(u)-1+k);b=max(0,abs(v)-1+k)
  ratio=1-(max(a,b)/max(.000001,math.hypot(a,b)))
  return u-math.copysign(ratio*a,u),v-math.copysign(ratio*b,v)
 # A formed stitch runs into the tape at each end. Four points around the thread
 # cross section preserve a narrow highlight, even at grazing incidence.
 def sew(path,pitch=5.1,r=.39,material=3,loop=True):
  pts=path+[path[0]] if loop else path
  lengths=[0.]
  for p,q in zip(pts,pts[1:]):lengths.append(lengths[-1]+(p-q).length)
  n=max(1,round(lengths[-1]/pitch))
  vs=[];faces=[]
  for i in range(n):
   start=len(vs)
   def sample(t):
    step=(i+t)*lengths[-1]/n
    j=next(j for j in range(len(pts)-1) if lengths[j+1]>=step)
    return pts[j].lerp(pts[j+1],(step-lengths[j])/(lengths[j+1]-lengths[j]))
   a,b=sample(.044),sample(.94)
   xaxis=(b-a).normalized()
   up=V((-a.x,0,-a.z)).normalized()
   side=xaxis.cross(up).normalized()
   up=side.cross(xaxis)
   vs.append(a-.46*up)
   for t in (.20,.78):
    p=sample(t)+.12*up+.093*(t-.5)*side
    vs.extend([p+up*r,p+side*r,p-up*r,p-side*r])
   vs.append(b-.46*up)
   for j in range(4):
    a=start+j+1;b=start+(j+1)%4+1
    faces.extend([(start,b,a),(a,b,b+4,a+4),(a+4,b+4,start+9)])
  mesh(vs,faces,material,0,2)
 def tape(u,v):
  return (.5+.078*u,.5+.043*v)
 for name,center,isSide in [('Back',pi,False),('Front',0,False),('Right',pi/2,True),('Left',-pi/2,True)]:
  def wall(u,y,rise):
   a=center-u*((.534-.035*(1-u*u)) if isSide else (.958+.112*(1-u*u)))
   norm,r=radial(a,y)
   return V((0,y,0))+norm*(r-rise)
  half=121 if isSide else 155
  cy=-72 if isSide else -53
  def base(u,v,z):
   s,t=corner(u,v,.138)
   return wall(s,cy+half*t,z)
  with record(name+'/Backing'):
   patch(lambda u,v:base(u,v,2.95),interval(40),interval(42),5,3.8,5)
   for shrink,depth,radius,mat in [(1,3.1,1.66,2),(.972,3.24,.69,13)]:
    cord(perimeter(lambda u,v:base(u*shrink,v*shrink,depth),interval(22)),radius,mat,5,True)
   sew(perimeter(lambda u,v:base(u*.939,v*.94,3.04),interval(40)),4.9,.376,1)
   # Narrow central channels with ladder-shaped anchors. One continuous woven rail.
   for sign in (-1,1):
    a=sign*(.905 if isSide else .076)
    patch(lambda u,v:base(a+.027*u,.87*v-.034,3.91),[-1,0,1],interval(34),2,1.54)
    cord([base(a,.87*v-.034,3.99) for v in interval(29)],.58,5,4)
   if not isSide:
    for y in range(-175,74,22):
     patch(lambda u,v:wall(.086*u,y+3.45*v,4.52+.81*(1-u*u)),interval(6),[-1,0,1],13,1.81,5,tape)
     for sign in (-1,1):
      sew([wall(.076*u,y+sign*1.98,4.65+.74*(1-u*u)) for u in interval(7)],3.7,.26,1,False)
  # Curved transverse pads. The two halves of the main panel leave the spine clear.
  for row in range(3):
   for s in ([0] if isSide else [-1,1]):
    prefix=name+'/Cell %02d'%(row+1 if isSide else 2*row+int(s>0)+1)
    # Unique tension for each pad. Do not disturb the outer seam registration or backing.
    phase0={'Back':.071,'Front':1.79,'Left':3.63,'Right':5.12}[name]+row*2.196+1.692*s
    def cell(u,v,h):
     ax,ay=corner(u,v,.285)
     if isSide:
      a=.817*ax
      y=3-74*row+30.5*ay-4*ax
     else:
      a=.523*s+.407*ax
      y=31-91*row+38.5*ay+8.4*ax*s-3.5*ax**2
      # More room around the neck. Each pad turns toward the adjoining air passage.
      if row==0:y-=6*max(0,s*ax)**2*max(0,ay)
      if row==2:y+=4*max(0,s*ax)**2*max(0,-ay)
     return wall(a,y,h)
    def top(u,v,extra=0):
     d=(1-max(abs(u),abs(v)))
     slope=1-math.exp(-max(0,d)*14.4)
     pillow=(1-u*u)*(1-v*v)
     depth=8.32+4.75*slope+(2.2 if isSide else 3.75 if name=='Back' else 3.05)*pillow
     # The seam pulls the foam towards the tape. A broad central depression
     # and short staggered folds at each edge avoid a perfectly inflated block.
     relief=(1-u**6)*(1-v**6)
     stress=v-.088*s*u-.052*S(3.21*u+phase0)
     depth-=.66*exp(-(stress/.103)**2)*(1-u**4)
     depth+=relief*(.19*S(6.6*u+phase0)*C(5.1*v-phase0)+.16*S(4*v+3*u+phase0))
     for flank,along,ph in [(u,v,phase0),(v,u,phase0+1.369)]:
      f=exp(-((abs(flank)-.76)/.125)**2)
      depth+=f*(.245*S(16.6*along+ph+flank*3.1)+.114*C(9*along-2.6*flank+ph))*(1-along**6)
     # Pinch directly beside the pull tab, not along the entire edge.
     depth-=.53*exp(-((u*(s or (1 if name=='Left' else -1))-.754)/.108)**2-((v+.49)/.19)**2)
     return cell(u,v,depth+extra)
    with record(prefix+'/Skirt'):
     patch(lambda u,v:cell(1.025*u,1.034*v,7.66+.56*(1-u*u)),interval(16),interval(12),13,5.67,13)
     cord(perimeter(lambda u,v:cell(1.017*u,1.021*v,7.14),interval(12)),1.02,5,5,True)
    with record(prefix+'/Spacer'):
     # Consistent knit pitch independent of the stretched width of each pad.
     # Stretch the knit along the longer axis and gather it under the seam.
     # Stay clear of the separate badge UVs at the top of tile 4.
     def knit_uv(u,v):
      m=(1-u*u)*(1-v*v)
      du=m*(.0081*S(4.3*v+phase0)+.0065*S(7.5*u-2.2*v+phase0))
      dv=m*(.013*C(5.7*u+phase0)+.006*C(8.7*v+phase0))
      return (.5+.5*u+du,.5+.5*v+dv)
     patch(top,steps,steps,4,7.78,4,knit_uv)
    with record(prefix+'/Welt'):
     cord(perimeter(lambda u,v:top(.938*u,.938*v,.16),interval(15)),1.14,2,5,True)
     cord(perimeter(lambda u,v:top(.866*u,.866*v,.24),interval(14)),.53,13,4,True)
     sew(perimeter(lambda u,v:top(.902*u,.902*v,.12),interval(21)),4.35,.405,3)
     # Stitched pull tab at the outside corner. Four amber bar tacks at the ends.
     sign=s or (1 if name=='Left' else -1)
     def tab(u,v,h):
      return top(sign*(.845+.135*u),-.49+.163*v,h+1.12*(1-u*u))
     patch(lambda u,v:tab(u,v,1.5),interval(6),interval(4),5,1.6,5,tape)
     for offset in (-.72,.72):
      sew([tab(u,offset,1.57) for u in interval(7)],3.86,.24,1,False)
     for x in (-.68,.64):
      for off in (-.11,.11):
       cord([tab(x+off,v*.73,1.71) for v in (-1,-.5,0,.5,1)],.317,7 if row==0 else 1,3)
  if not isSide:
   with record(name+'/Badge'):
    def strip(u,v,h):
     a,b=corner(u,v,.13)
     return wall(.311*a,85.6+10.3*b,h)
    patch(lambda u,v:strip(u,v,5.14),interval(20),interval(6),2,2.85,2)
    # A dedicated inset UV strip in the unused head of the liner tile.
    patch(lambda u,v:strip(u*.948,v*.864,5.68),interval(22),interval(6),5,1,4,
          lambda u,v:((.5+.160*u-.11)/.78,(.951+.034*v-.11)/.78))
    cord(perimeter(lambda u,v:strip(u,v,5.22),interval(10)),.66,13,4,True)
    for s in (-1,1):
     patch(lambda u,v:wall(s*.44+.058*u,85+8.1*v,4.38+2.8*(1-u*u)),interval(6),[-1,0,1],5,1.68,5,tape)
     for diag in (-1,1):
      sew([wall(s*.44+.044*u,85+diag*5.9*u,4.51+2.80*(1-(.76*u)**2)) for u in interval(10)],3.1,.29,1,False)
     for a in (-1,1):
      cord([wall(s*.44+.045*a,85+6*v,5.92) for v in interval(4)],.6,1,4)
 finishedFrame=False
kapStart=len(models['chest'])
fitKAP()

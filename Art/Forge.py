"""Small-scale machined and sewn details, in original pattern coordinates.
Use the same panel and section functions as the parent garment. No decals.
"""
def roundSample(path,t):
 i=min(int(t),len(path)-2)
 f=t-i
 a,b,c,d=[V(path[min(len(path)-1,max(0,i+j))]) for j in (-1,0,1,2)]
 return b.lerp(c,f)+.5*f*(1-f)*((1-f)*(2*b-a-c)+f*(2*c-b-d))
def drawcord(path,r=1.6,c=2,steps=4):
 pts=[roundSample(path,i/steps) for i in range(steps*(len(path)-1)+1)]
 cord(pts,r,c,8)
def lockstitch(path,r=.48,interval=5.6,c=13):
 # Sample the path by arc length. Leave an open space at either end of a seam.
 path=list(map(V,path))
 length=[0.]
 for a,b in zip(path,path[1:]):length.append(length[-1]+(b-a).length)
 n=max(1,int(length[-1]/interval))
 i=0
 def point(t):
  nonlocal i
  d=t*length[-1]/n
  while i+2<len(path) and length[i+1]<d:i+=1
  return path[i].lerp(path[i+1],(d-length[i])/max(.001,length[i+1]-length[i]))
 for j in range(n):
  cord([point(j+t) for t in (.16,.5,.84)],r,c,5)
def gasket(x,y,z,r,thick,c=3,n=32):
 cord([(x+r*C(2*pi*k/n),y+r*S(2*pi*k/n),z) for k in range(n)],thick,c,8,True)
def badge(x,y,z,scale=1):
 with frame(x,y,z,scale=scale):
  pillow(0,0,0,56,22,3.8,2,4,1.3,False)
  pillow(0,0,2,51,17,1.7,14,2,.75,False)
  for s in (-1,1):
   box(15*s,0,3.1,14,1.25,1.1,3,0)
   box(3*s,0,3,2.7,9,1,7,.13,-25)
def frontPanel(mapper,rows,width,height,ink=1):
 # Skin a raised, tapering insert against a parent panel.
 g=[]
 us=[-1,-.93,-.79,-.42,0,.42,.79,.93,1]
 if not distant:
  def refine(nodes):return sorted([*nodes,*[(a+b)*.5 for a,b in zip(nodes,nodes[1:])]])
  us=refine(refine(us))
  rows=refine(rows)
 for v in rows:
  g.append([mapper(u*width(v),v,height(v)*(1-.18*u*u)) for u in us])
 edgegrid(g,4,ink,0,1)
 for e in (0,-1):cord([q[e] for q in g],.81,3,6)
 for e in (0,-1):cord(g[e],.8,2,6)
 return g
def relief(g,start,stop,s0,s1,ink=0):
 # Sample contiguous facets between two existing rows, e.g. a shin return.
 def p(u,v,h):
  a,b=g[start],g[stop]
  return line(line(a[s0],a[s1],u),line(b[s0],b[s1],u),v)+V((0,0,h))
 patch=[[p(u,v,h*(1-1.6*(u-.5)**2)) for u in (.1,.14,.33,.67,.86,.9)] for v,h in [(.06,.6),(.12,2.8),(.2,3.1),(.8,2.9),(.91,2.56),(.95,.65)]]
 edgegrid(patch,5,ink,0,1)
 for i in (0,-1):cord([q[i] for q in patch],.63,3)
 for v in (.23,.34,.45):
  cord([p(t,v+.047*t,3.1-2.6*(t-.5)**2) for t in (.22,.32,.5,.7,.78)],1.1,14,7)

"""Between the yoke and cummerbund, tailor the undersuit to the actual inner
carrier. Compute one continuous ease field for the cloth AND its sewn features.
Evaluated once in Blender. No collider queries or CPU work at runtime."""
from mathutils.bvhtree import BVHTree
def fitGarment():
 def cast(group):
  v=[]; f=[]
  for obj,col in group:
   offset=len(v)
   v.extend(point.co.copy() for point in obj.vertices)
   f.extend([i+offset for i in poly.vertices] for poly in obj.polygons)
  return BVHTree.FromPolygons(v,f)
 inner=cast(models['chest'][:prismLinerCount]+models['chest'][kapStart:])
 garment=cast(models['jacket'])
 # Sample outermost cloth, including the zipper, darts, patch pockets and welt.
 # Use a broad, smooth local upper envelope to avoid pressing each seam flat.
 import numpy as np
 N=180
 runs=range(-222,118,3)
 gaps=[]
 for y in runs:
  change=[]
  for j in range(N):
   a=2*pi*j/N
   r=V((S(a),0,C(a)))
   origin=V((0,y+.031,0))+r*300
   shell=inner.ray_cast(origin,-r)[3] if distant else 300-inner.ray_cast(V((0,y+.031,0)),r)[3]
   fabric=garment.ray_cast(origin,-r)[3]
   assert shell is not None and fabric is not None
   g=shell-fabric+(3.3 if distant else 5.2)
   change.append(.5*(g+sqrt(g*g+8)))
  gaps.append(change)
 field=np.array(gaps)
 for i in range(3):
  up=np.vstack((field[1:],field[-1:]))
  dn=np.vstack((field[:1],field[:-1]))
  field=np.maximum.reduce([field,up-1.11,dn-1.11,np.roll(field,1,1)-1.4,np.roll(field,-1,1)-1.4])
 for i in range(5):
  up=np.vstack((field[1:],field[-1:]))
  dn=np.vstack((field[:1],field[:-1]))
  field=(4*field+up+dn+np.roll(field,1,1)+np.roll(field,-1,1))*.125
 def ease01(u):
  u=max(0,min(1,u))
  return u*u*(3-2*u)
 for obj,col in models['jacket']:
  for pt in obj.vertices:
   x,y,z=pt.co
   if y>160 or y<-250:continue
   n=sqrt(x*x+z*z)
   if n<40:continue
   angle=(atan2(x,z)*N/(2*pi))%N
   k=int(angle)
   if k==N:k=0;angle=0.
   h=max(0.,min(len(runs)-1.00001,(y-runs[0])/3))
   ix=int(h)
   def sample(j):return field[j,k]*(1-(angle-k))+field[j,(k+1)%N]*(angle-k)
   r=sample(ix)*(1-(h-ix))+sample(ix+1)*(h-ix)
   # Leave room underneath both armholes for the raised seam next to the front return.
   r+=2.6*exp(-((y-68)/26)**2-((z-24)/28)**2)*ease01((abs(x)-130)/38)
   shrink=(r+3.9*exp(-((y-112)/19)**2-((x)/34)**2)*max(0,-z/125))*ease01((160-y)/38)*ease01((y+250)/30)
   pt.co.x-=x*shrink/n;pt.co.z-=z*shrink/n
  obj.update()
fitGarment()

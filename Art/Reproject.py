"""Reproject local wear decals after changing shells. Reads the exact final triangles.
Run from the root of the source tree. No Blender, NumPy or EFT installation required.
Without --write this is an inspection only.
"""
import math,re,struct,sys
from pathlib import Path
art=Path(__file__).resolve().parent
script=art.parent/'Client'/'Condition.cs'
with (art.parent/'Assets'/'nocturne.geo').open('rb') as f:
 magic,n=struct.unpack('<II',f.read(8))
 assert magic==0x34434f4e and n==29
 tape={}
 for i in range(n):
  key,nv,m=struct.unpack('<12sII',f.read(20))
  points=[tuple(x*1000 for x in v) for v in struct.iter_unpack('<3f20x',f.read(32*nv))]
  tape[key.rstrip(b'\0').decode()]=points,list(struct.iter_unpack('<3I',f.read(4*m)))
def project(k,loc,n):
 verts,indices=tape[k]
 d=max(range(3),key=lambda j:abs(n[j]))
 sign=1 if n[d]>0 else -1
 i,j=(d+1)%3,(d+2)%3
 a,b=loc[i],loc[j]
 hit=-math.inf
 for ids in indices:
  A,B,C=(verts[z] for z in ids)
  if not min(A[i],B[i],C[i])<=a<=max(A[i],B[i],C[i]) or not min(A[j],B[j],C[j])<=b<=max(A[j],B[j],C[j]):continue
  u=[B[z]-A[z] for z in range(3)];v=[C[z]-A[z] for z in range(3)]
  m=u[i]*v[j]-u[j]*v[i]
  if abs(m)<1e-8:continue
  t=((a-A[i])*v[j]-(b-A[j])*v[i])/m
  r=((b-A[j])*u[i]-(a-A[i])*u[j])/m
  if t< -1e-6 or r< -1e-6 or t+r>1.000001:continue
  score=sign*(A[d]+u[d]*t+v[d]*r)
  if score<=hit:continue
  hit=score
  norm=[u[(z+1)%3]*v[(z+2)%3]-v[(z+1)%3]*u[(z+2)%3] for z in range(3)]
  L=math.sqrt(sum(q*q for q in norm))*(1 if norm[d]*sign>0 else -1)
  surf=[q/L for q in norm]
 assert math.isfinite(hit),(k,loc)
 loc[d]=hit*sign
 # Keep the projection axis on large folds and fall back to the supplied normal at a trim edge.
 if abs(surf[d])>=.719:n=surf
 return loc,n
def number(x):
 f=round(x,4)
 return str(int(f)) if f==int(f) else str(f)+'f'
keys=['helmet']*5+['chest']*5+['hip']*2+['pauldron','brace','tasset','greave','hard','soft']
def update(m):
 key=keys.pop(0)
 q=[e.strip() for e in m.group(1).split(',')]
 vals=[float(s.rstrip('f')) for s in q[1:]]
 loc,n=project(key,vals[:3],vals[3:6] or [0.,0.,1.])
 print(key,' '.join(number(t) for t in loc+n))
 values=[q[0]]+[number(t) for t in loc+n]+q[7:]
 return 'Pin('+', '.join(values)+');'
head,body=script.read_text().split('switch (label)',1)
body=re.sub(r'\bPin\(([^;]+)\);',update,body)
assert not keys
if '--write' in sys.argv:script.write_text(head+'switch (label)'+body)

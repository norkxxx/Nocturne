"""blender -b --python-exit-code 1 --python Tests/clearance.py
Test overlap against the continuous carrier substrate across the torso.
All triangles from the jacket and first solid of chest that touch the
-210 .. 100 mm inspection band are kept, including those straddling a limit.
"""
import numpy as np
from mathutils.bvhtree import BVHTree
from pathlib import Path
import sys
sys.path.insert(0,str(Path(__file__).parent))
from contour import readfiles, GUIDE
data,_,_=readfiles(GUIDE/'suit.stage')
def band(name):
 xyz,t,uv=data[name]
 if name=='chest':
  tiles=((4*uv).astype(int)@[1,4])[t]
  t=t[:np.flatnonzero((tiles!=5).any(1))[0]]
 h=xyz[t,1]
 f=t[(h.min(1)<=100)&(h.max(1)>=-210)]
 print(name,len(f),'triangles')
 return BVHTree.FromPolygons(xyz.tolist(),f.tolist(),all_triangles=True)
a,b=band('jacket'),band('chest')
overlaps=a.overlap(b)
print('Carrier band [-210,100] mm. Triangle pair intersections:',len(overlaps),flush=True)
if '--prior' not in sys.argv:assert not overlaps

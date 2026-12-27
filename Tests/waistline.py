"""Static pant-leg clearance in the dressed and wardrobe stages. Requires NumPy.
Generate wardrobe reference via Art/Proof.sh or Blender --clothes --stage."""
import sys
from pathlib import Path
import numpy as np
from contour import readfiles, GUIDE, ROOT
def check(stage,prior=False):
 d,models,_=readfiles(stage)
 legs=d['thigh'][0].T
 y=[]
 for name,m in models:
  if name=='waist':
   hip=m
  if name=='thigh':
   r=hip[:,:3].T@m[:,:3]
   shift=hip[:,:3].T@(m[:,3]-hip[:,3])
   vertical=r[1]@legs+shift[1]
   y.append(vertical.max())
 assert len(y)==4
 print(Path(stage).name,'topmost pant-leg points relative to waist origin (mm):',np.round(y,2))
 # The strap blank extends to Y=-2 mm. The lower tips of the loops are cut at Y=-10.
 if not prior:assert max(y)<-10
if __name__=='__main__':
 check(GUIDE/'suit.stage')
 if (ROOT/'clothes.stage').exists():check(ROOT/'clothes.stage')

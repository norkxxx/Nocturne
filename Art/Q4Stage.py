"""Reproduce the two actual Q4 hinge stops from Client/Optics.cs."""
from math import sin,cos,radians
from pathlib import Path
art=Path(__file__).parent
rows=(art/'Release/detail.stage').read_text().splitlines()
rows[0]='2160 1420 0.815 detail'
rows[1]=rows[1].replace('0.39500001072883606','0.439')
out=rows[:2]
added=False
for row in rows[2:]:
 out.append(row)
 if row.startswith('helmet ') and not added:
  added=True
  m=list(map(float,row.split()[1:]))
  t=radians(-86)
  hot=[]
  for i in [0,4,8]:
   x,y,z,d=m[i:i+4]
   hot.extend((x,cos(t)*y+sin(t)*z,cos(t)*z-sin(t)*y,d+.04*y+.133*z))
  out.append('quad '+' '.join(str(v) for v in hot))
(art/'Release/q4.stage').write_text('\n'.join(out)+'\n')

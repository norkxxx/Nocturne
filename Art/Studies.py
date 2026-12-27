"""Orthographic detail studies. The centre and width come from the full-size overlay, in sketch pixels."""
from pathlib import Path
src=Path('suit.stage').read_text().splitlines()
for name,x,y,w in [('elbow',602,336,165),('hinge',903,337,163),('bend',1166,322,181),('lace',330,943,190),('mask',432,80,170),('tab',431,290,302),('bone',516,534,212),('knee',961,650,193),('heel',1172,940,191),('sleeve',555,262,229),('glass',420,78,115),('yoke',418,252,179)]:
 a=[float(x) for x in src[1].split()]
 for j in [0,4,8]:a[j+3]+=2.751/1536*((x-768)*a[j]+(512-y)*a[j+1])
 Path(name+'.stage').write_text('1000 1000 '+str(w*2.751/1536)+' suit\n'+' '.join(map(str,a))+'\n'+'\n'.join(src[2:])+'\n')
# The studio shot without armour has its own wider camera for the two mannequins.
src=Path('clothes.stage').read_text().splitlines()
W,H,scale=map(float,src[0].split()[:3])
for name,x,y,w in [('collar',400,251,433),('spine',1132,250,449),('trouser',412,610,478),('seat',1123,623,469)]:
 a=[float(x) for x in src[1].split()]
 for j in [0,4,8]:a[j+3]+=scale/W*((x-W/2)*a[j]+(H/2-y)*a[j+1])
 Path(name+'.stage').write_text('1000 1000 '+str(w*scale/W)+' clothes\n'+' '.join(map(str,a))+'\n'+'\n'.join(src[2:])+'\n')

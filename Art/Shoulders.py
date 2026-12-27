"""Both sides at the same projection as the uniform catalog spread."""
from pathlib import Path
src=Path('clothes.stage').read_text().splitlines()
W,H,scale=map(float,src[0].split()[:3])
a=[float(x) for x in src[1].split()]
for j in [0,4,8]:a[j+3]+=scale/W*((W*.5-W/2)*a[j]+(H/2-246)*a[j+1])
Path('shoulders.stage').write_text('2080 728 '+str(scale*.911)+' clothes\n'+' '.join(map(str,a))+'\n'+'\n'.join(src[2:])+'\n')

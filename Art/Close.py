"""One front study from the Blender pose at a shorter orthographic scale. Camera units in m."""
from pathlib import Path
src=Path('suit.stage').read_text().splitlines()
a=[float(x) for x in src[1].split()]
a[3]=-.584
a[7]=.257
Path('close.stage').write_text('1400 1220 0.936 close\n'+' '.join(map(str,a))+'\n'+'\n'.join(src[2:])+'\n')

"""Distance fields of the actual die cuts used on the NOC exterior.
No font, image inputs or image library. UV coordinates measured on the low-left plane.
"""
import numpy as np
from Plates import bounds
# Simplex paths in a 4 x 7 grid. Laser cuts have a round end mill.
strokes={
 'U':'070110304147','E':'47070040 0434',
 '0':'011030414637170601 0146','1':'162720 1040','2':'061737464534010040',
 '3':'073746453443413000 1434','4':'270343 3730','5':'470704344341301001',
 '6':'37170601103041433404','7':'07471410','8':'143443413010010314061737464534','9':'4046371706051444',
 'N':'00074047','O':'011030414637170601','C':'4637170601103041','Q':'011030414637170601 2240',
 'A':'000617374640 0343','R':'00073746453404 2440','V':'072047',
 'S':'4637170605344341301001','L':'070040','P':'00073746453404',
 'T':'0747 2720','-':'0343','/':'0047','X':'0740 0047','I':'0747 2720 0040'
}
def press(x,y):
 ink=np.zeros_like(x);accent=np.zeros_like(x);lining=np.zeros_like(x);tape=np.zeros_like(x)
 for key in ('chest','optic','dome','pack',1,2,3,4,5):
  x0,y0,x1,y1=bounds(key)
  box=np.s_[y0-9:y1+9,x0-9:x1+9]
  X=x[box]-x0;Y=y[box]-y0
  W=x1-x0;H=y1-y0
  tape[box]=1 if key=='pack' or type(key)==int else .23
  def trace(dst,a,b,c,d,r):
   u=X-a;v=Y-b;dx=c-a;dy=d-b
   t=np.clip((u*dx+v*dy)/(dx**2+dy**2),0,1)
   dst[box]=np.maximum(dst[box],np.clip(r+.5-np.hypot(u-dx*t,v-dy*t),0,1))
  def letters(txt,x,y,q,wt=.46,dst=ink):
   for c in txt:
    if c!=' ':
     for line in strokes[c].split():
      pts=[(x+q*int(i),y+q*int(j)) for i,j in zip(line[::2],line[1::2])]
      for (a,b),(e,f) in zip(pts,pts[1:]):trace(dst,a,b,e,f,q*wt)
    x+=q*6.37
  if type(key)==int:
   letters('0'+str(key),32,18,6.6,.59)
   for yy in (9,73):trace(lining,15,yy,119,yy,1)
   trace(accent,115,24,115,60,2.4)
   for yy in (21,36,51):trace(lining,14,yy,14,yy+7,2)
  else:
   if key=='pack':
    for yy in (5,111):
     for i in range(8,360,14):trace(lining,i,yy,i+9,yy,1.3)
    letters('N-04',21,38,5.9,.53)
    letters('120 L',213,57,4.5,.55)
    letters('LOT 17-62',212,29,2.19,.47)
    for i in (0,15):trace(accent,169+i,37,181+i,76,4.05)
   elif key=='optic':
    letters('Q4',20,30,7.77,.63)
    letters('NOCTURNE',143,56,4.19,.57)
    letters('IR / 04',144,24,2.47,.52)
    trace(accent,121,22,121,92,2.04)
    for i in range(10):trace(lining,272+8*i,24,272+8*i,35+10*(i%3==0),1.53)
   else:
    letters('N-02' if key=='chest' else 'N-01',23,46,6.43,.57)
    letters('NOCTURNE',24,18,2.86,.52)
    trace(lining,188,18,188,94,1.47)
    for i in range(33):
     w=1.84 if (i*37+3)%13<6 else .82
     trace(ink,212+i*4.12,53,212+i*4.12,93,w)
    letters('SN 0726' if key=='chest' else 'SN 0219',214,22,2.95,.51)
    trace(accent,352,53,352,92,1.75)
 return ink,accent,lining,tape

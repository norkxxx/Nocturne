"""Vector strokes for the NOC / KAP-02 label. Pixel-space signed-distance masks."""
import numpy as np
def mark(x,y):
 h,w=x.shape
 ink=np.zeros_like(x);gold=ink.copy()
 # offset-scaled bounding box allocated to the badge, two colour screen.
 X=x[-96:,:]-512;Y=y[-96:,:]-1024*.951
 def stroke(dest,x0,y0,x1,y1,r):
  u=X-x0;v=Y-y0;dx=x1-x0;dy=y1-y0
  t=np.clip((u*dx+v*dy)/(dx**2+dy**2),0,1)
  dest[-96:]=np.maximum(dest[-96:],np.clip(r+.5-np.hypot(u-dx*t,v-dy*t),0,1))
 def glyph(at,base,s,text):
  forms={'N':'0006 0620 2026','O':'0105 0516 1626 2635 3531 3120 2010 1001',
   'C':'3626 2616 1605 0501 0110 1030','K':'0006 0236 1330','A':'0005 0516 1626 2635 3530 0232',
   'P':'0006 0626 2635 3534 3423 2303','-':'0333','0':'0105 0516 1626 2635 3531 3120 2010 1001 0135',
   '2':'0516 1626 2635 3534 3401 0100 0030'}
  for c in text:
   for q in forms[c].split():
    a,b,p,j=map(int,q)
    stroke(ink,at+s*a,base+s*b,at+s*p,base+s*j,s*.412)
   at+=s*4.86
 for i in (-135,-119):stroke(gold,i,-13,i+10,13,4)
 glyph(-84,-10,3.54,'NOC')
 stroke(ink,-18,-17,-18,17,.89)
 glyph(2,-13,4.32,'KAP-02')
 for i in range(-146,149,10):
  for j in (-28,28):stroke(ink,i,j,i+5,j,.54)
 return gold,ink

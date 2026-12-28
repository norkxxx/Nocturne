load("Boot.py")
# Glove backplate, separate knuckles and palm. Mirrored once at the wrist.
name('glove')
hull([(21,35,28,0,0),(13,42,30,0,0),(-8,43,32,0,-2),(-26,46,30,-1,-2),(-46,49,27,-1,0),(-64,51,25,0,0),(-77,49,21,0,0),(-87,45,17,-2,-1),(-94,33,12,-5,-3)],4,20 if distant else 32,.78,1)
band(6,43,21,32,5,2)
for y in (-7,-12,-16):
 cord([(42*S(a),y+3*S(2*a+y*.2),31*C(a)-2) for a in (k*pi/18 for k in range(36))],1.19,2,6,True)
pillow(0,4,32,70,21,8,2,5,2)
clothband(-5,5,37,48,13,3,5)
with frame(23,5,37,roll=90):buckle(0,0,0,.4)
# Dorsal pad with offset leather darts and moulded knuckle cups.
leather_patch([(-22,-9,28),(19,-9,28),(36,-23,24),(41,-44,23),(42,-60,16),(22,-68,22),(-24,-69,23),(-41,-58,17),(-42,-33,22)],14,2,13,9)
for i in (-1,1):
 with frame(mirror=i):
  for f in (0,2.1):
   seam([(36,-15,21+f),(42,-37,18+f),(43,-56,16+f),(39,-75,18+f),(32,-89,17+f)],.88,5)
  with frame(24,-43,-21,yaw=165,roll=17):
   leather_patch([(1,23,6),(15,11,3),(10,-24,5),(-3,-25,7),(-14,-16,4),(-8,18,5)],7,2,13,6)
  seam([(i*4,-12,30),(14,-16,30),(25,-20,26),(35,-38,24)],.68,13)
# One continuous, low-profile plate above the metacarpals.
# Arch the shield over the knuckles. The trapezium is relieved at the
# thumb saddle. The lower edge drops towards the little finger.
contour=[(-41,-38,24),(-37,-31,26),(-27,-27,31),(23,-31,32),(36,-34,27),(42,-44,23),
         (43,-62,19),(37,-70,20),(29,-73,22),(-23,-70,24),(-33,-62,26),(-42,-58,22)]
def panel(t,height):
 return [V((x*(1-t),y*(1-t)-50*t,z+height+t*(33-z))) for x,y,z in contour]
g=[panel(-.03,-9),panel(-.03,0),panel(.035,1),panel(.16,5.2),panel(.5,5.3),panel(.84,4.7)]
skin(sum(g,[]),len(contour),1,.47,0)
cord(g[1],1.28,3,6,True);cord(g[3],.65,6,5,True)
# Flexible ribbed patch integrated with the bowed knuckle plate.
for j in range(3):
 y=-44-5.3*j
 drawcord([(-18,y,35.6),(-9,y-1.6,37.7),(0,y-1.3,38.39),(12,y-.2,37.8),(21,y+2,35.7)],1.32,2)
for i in range(-4,5):
 box(-5+i*4.28,5,38.76,1.5,8,1.3,2,.27,14)
for edge in (2,7,9,10):cord([g[2][edge],g[3][edge]],.61,6,5)
with frame(-30,-55,31,yaw=-28):
 disk(0,0,0,5.1,4,0,12,.3);bolt(0,0,2.4,3.55)
for i in range(4):
 x=22.36*(i-1.5)
 with frame(x,[-79,-82,-80,-75][i],18.4-(i in (0,3))*3,yaw=(i-1.5)*10,roll=(1.5-i)*4):
  hull([(13,6,5,0,0),(7,10,7,0,0),(-4,10.7,7,0,0),(-9,9,5,0,0),(-13,6,3,0,0)],2,18,.79)
  leather_patch([(-8,7,5),(0,9,6),(8,6,5),(9,-5,4),(5,-9,4),(-6,-9,4),(-9,-5,4)],5,2,5,3)
  cord([(-7,-6,5.1),(0,-7,7.4),(7,-6,5.1)],.65,13)
  for j in (0,1):drawcord([(-6,3-4*j,6.7),(0,5-4*j,8.35),(6,3-4*j,6.7)],.75,3)
# Compliant ridges across the metacarpal shield.
for j in range(-1,2):
 y=-48+j*5.45
 drawcord([(-18,y-1,35.6),(-12,y+.8,37.4),(0,y+1.6,38),(11,y,37.5),(19,y-2,35.7)],1.41,2)
lockstitch([(-22,5,39.12),(-8,5,39.17),(9,5,39.12)],.56,4.4)
# Gather the leather around the thenar pad in curved, radiating tucks.
for j in range(4):
 seam([(-35,-16-j*4,-18),(-21,-18-j*5,-28),(-10,-23-j*5,-30),(2,-30-j*4,-29),(18,-39-j*3,-26)],1.02,2)
for sg in (-1,1):
 with frame(mirror=sg):
  leather_patch([(30,-17,24),(36,-24,23),(42,-48,19),(43,-65,15),(49,-64,4),(49,-40,5),(42,-18,10)],5,2,5,5,(-1,0,0))
with frame(0,-60,-22,yaw=180):
 leather_patch([(-40,-9,-6),(-39,12,-4),(-26,22,3),(8,21,5),(37,14,-3),(42,-8,-7),(29,-21,-1),(-27,-22,-1)],9,2,13,10)
 for j in (-1,1):
  seam([(j*36,9,-2),(j*22,2,4),(j*5,-1,6)],.84,5)
# Web of the thumb and stitched palm heel.
with frame(-30,-31,-12,roll=-27):
 hull([(17,12,11,0,0),(-8,23,20,0,-1),(-26,20,16,-3,-3),(-41,13,10,1,-7)],2,22,.95)
 seam([(-11,6,-11),(-18,-12,-12),(-14,-25,-14),(-6,-31,-14)],.78,13)
load('Fingers.py')

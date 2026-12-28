# Open laminated magazine sleeves. Magazine crowns remain visible. Different heights
# reflect the straps carrying the lower belt around the waist.
for i in range(-2,3):
 with frame(i*49.5+7-2*(i==0)+(1.52,1.12,-1.03,2.01,-.74)[i+2],-194+abs(i)*4.0+(-.9,-2.27,-.13,.27,2.62)[i+2],164-abs(i)**2*5.7,yaw=i*10.4,roll=-i*5.12,pitch=-3):
  with frame(0,0,1,roll=(1.15,-.76,1.4,-.8,-1.45)[i+2]):
   pillow(0,22,0,40,151,35,0,5,3,False)
   pillow(0,92,0,42.5,13,37,0,4,2,False)
   for dx in [-17,-7,7,17]:
    box(dx,75,18.05,2.1,30,1.89,1,.54)
   for y in (86,96.5):box(0,y,18.41,40,.98,1.13,3,.27)
   cord([(-19,86,17.4),(-19,94,17.7),(-16,98,17.6),(14,98,17.6),(19,96,17.65),(19,85.9,17.56)],1.3,3,6)
   for t in [-1,1]:
    box(15.3*t,92,18.68,.78,9,.7,1,0)
    box(18*t,74,18.5,.9,28,1.2,3,0)
   for s in (-1,1):
    box(s*20,72,8,2.1,31,16,2,.63)
  # Retaining bungee loops over the magazine, with a folded fabric pull.
  for side in (-1,1):
   drawcord([(side*16,44,30),(side*15,60,25),(side*12,94,22),(side*8,101,16),
             (side*7,101,-8),(side*10,93,-19),(side*14,42,-20)],1.65,2)
   disk(16*side,46,30.7,3.86,1.65,3,16)
   gasket(16*side,46,31.61,2.21,.6,14,14)
  with frame(0,100,11,pitch=-90):
   clothband(0,0,1,23,17,5,2)
   for u in (-8,-4,0,4,8):box(u,0,4,1.2,11,1.45,3,0)
  # Retention envelope with a broad uninterrupted face and relieved corners.
  pillow(0,-5,0,46.6,124,51,4,8,5,False)
  # Round thinned lip and lock stitches along the wrapped face.
  for u in (-1,1):
   cord([(u*18,53,29.3),(u*18,35,30.1),(u*18,-41,30.6),(u*15,-53,30)],.62,13,5)
  seam([(-20,54,30),(0,52,31.7),(19,54,30)],1.07,3)
  tab=[(-21,53,28),(-6,52,30),(19,54,28),(22,49,27),(21,-49,27),(17,-57,28),(-15,-58,28),(-21,-52,27)]
  leather_patch(tab,6,5,3,3.8)
  for s in (-1,1):
   seam([(s*20,53,28),(s*19,31,30),(s*20,-47,30),(s*17,-55,29)],.82,2)
  for y in (-30,):
   box(0,y,30.54,39,1.37,1.4,2,.34)
   box(0,y+1.5,30.74,37,.69,1.02,13,0)
  # Raised bartacks on the split wrap and a curved retaining welt.
  for u in (-1,1):
   cord([(u*15.0,52,29.52),(u*16.5,34,30.23),(u*16.2,-21,30.87),(u*14.9,-47,30.75)],.48,13,5)
   for y in (37,-24,-36):
    box(15.8*u,y,30.83,1.19,3.8,1.13,13,0,6*u)
  cord([(-21,51.25,28.5),(-15,50.9,30.19),(-3,50.1,30.76),(11,51.17,30.42),(19,51.4,29)],.94,1,6)
  if not distant:prismCell(i+3)
  # Bottom drainage eyelet, recessed inside a rolled rim.
  disk(0,-44,31,5.24,2.4,3,14,.32)
  disk(0,-44,32.4,3.82,.63,6,12,.14)
  disk(0,-44,32.8,3.12,.55,14,12,.08)
  with frame(0,48,31):
   box(0,0,0,30,9,2,5,.9)
   box(0,4.2,1,32,1,1,3,0)

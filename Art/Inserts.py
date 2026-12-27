# Standalone BR6 and BR4 inserts. The frontal strike surface is flat under the wear marks.
# Hem bevels turn smoothly behind the same 250 x 310 outline. The soft envelope can flex.
for label in ('hard','soft'):
 name(label)
 hard=label=='hard'
 border=[(-71,155),(71,155),(115,113),(125,88),(125,-119),(109,-150),
         (91,-155),(-91,-155),(-109,-150),(-125,-119),(-125,88),(-115,113)]
 outline=round_path([(x,y,0) for x,y in border],11 if hard else 18,3,True)
 def step(scale,depth):
  return [(p.x*scale,p.y*scale,depth) for p in outline]
 loops=[(.91,-14),(.975,-11),(1,-5),(1,8),(.985,11),(.96,12),(.938,12),(.912,18),(.882,20)]
 skin([p for f,h in loops[:6] for p in step(f,h)],len(outline),0 if hard else 5,0,1)
 skin([p for f,h in loops[5:] for p in step(f,h)],len(outline),1 if hard else 4,0,1)
 cord(step(.982,11.4),.84,2,6,True)
 cord(step(.928,15.2),.84,3 if hard else 13,6,True)
 cord(step(.882,20),.77,3 if hard else 2,6,True)
 slash(55,78,20.65,1.35)
 if hard:
  for side in (-1,1):
   with frame(mirror=side):
    seam([(101,69,20.12),(101,-93,20.12),(85,-120,20.12),(67,-127,20.12)],.82,0)
    seam([(94,69,20.15),(94,83,20.15),(62,116,20.15)],.77,6)
    with frame(86,-103,20):bolt(0,0,0,2.52)
  # Keyed upper returns and a short recessed identification plate.
  for sign in (-1,1):
   with frame(75*sign,89,20.6,roll=-43*sign):
    pillow(0,0,0,37,8,1.9,0,3,.68,False)
    pillow(0,.35,1.16,32,5,.88,14,1.5,.4,False)
    box(0,-2.61,1.6,29,.68,.39,3,0)
   with frame(72*sign,-102,20.4):bolt(0,0,0,2.5)
   seam([(103*sign,58,20.31),(103*sign,-92,20.31),(86*sign,-118,20.31)],.59,6)
  pillow(0,-108,20.65,79,14,1.65,0,2,.61,False)
  for j in range(19):
   box(-31+j*3.4,-108,21.64,(1.9,1,.6,1.25)[j%4],6.9 if j%5 else 9,.48,3,0)
  box(0,-118,20.25,85,1.4,1.05,3,.19)
 else:
  # Narrow horizontal stitch lines and woven pull-tab at the top corner.
  for y in range(-95,100,34):
   seam([(-102,y-13,20.02),(-22,y-4,20.02),(24,y+4,20.02),(101,y+12,20.02)],.53,5)
  for k in (0,1):
   loop=step(.867-.025*k,20.32)
   for a,b in zip(loop,loop[1:]+loop[:1]):
    n=max(1,int((V(b)-V(a)).length/6))
    for j in range(n):
     cord([line(a,b,(j+t)/n) for t in (0,.67)],.49,13,4)
  with frame(-53,139,14):
   pillow(0,3,-4,45,33,12,2,5,3,False)
   clothband(0,-2,5,38,19,6,5)
   for e in (-1,1):box(16*e,0,8.35,1.4,15,1,13,.28)

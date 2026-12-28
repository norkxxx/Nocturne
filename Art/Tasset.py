# The thigh shell flares towards the hip, with a returned panel at the outside seam.
# Each projection follows one fold from the front chamfer into the belt.
g=[
 [(-43,109,119),(-14,117,127),(32,133,117),(56,138,109),(68,134,103),(84,122,89)],
 [(-89,67,96),(-23,97,128),(34,117,122),(54,121,113),(73,119,99),(93,108,76)],
 [(-109,-4,80),(-30,1,128),(36,2,121),(54,3,113),(75,3,96),(105,2,62)],
 [(-88,-110,83),(-38,-107,117),(34,-103,111),(54,-101,101),(72,-98,88),(96,-98,61)],
 [(-77,-121,85),(-39,-120,113),(34,-118,109),(51,-115,100),(69,-114,90),(84,-114,75)]]
edgegrid(g,13,1,1.25,False)
thigh_batten(g)
for j in (1,2):relief(g,j,j+1,1,2)
for k in (0,-1):cord(g[k],1.29,3)
for k in (0,2,3,-1):cord([row[k] for row in g],1 if k!=2 else .81,6 if k==2 else 3)
# Narrow upper bevel, seam joining the long inner facet to the cut corner, and a slot.
g2=[[tuple(V(p)+V((0,0,1.5))) for p in row] for row in g[:2]]
edgegrid(g2,5,1,.46,False)
cord(g2[1][:4],.77,6,6)
cord([g2[0][2],g2[1][2],g[2][2]],.94,6,6)
cord([g[1][0],g[2][0],g[3][0]],1.21,3,6)
for x,y,z,ang in [(64,-92,96,39)]:
 with frame(x,y,z,yaw=ang):bolt(0,0,0,3.8)
with frame(-46,-73,114,yaw=-33,roll=3):
 pillow(0,0,0,6,16,3,14,2,1,False)
# Two drainage cuts on the return. The upper one is clear of the webbing.
with frame(49,86,119.7,yaw=24,roll=16):
 pillow(0,0,0,42,14.4,6,0,2.8,1,False)
 pillow(0,0,2.75,38,8.8,2.3,14,2.8,.7,False)
 seam([(-19,-3.6,3.7),(17,-3.6,3.7),(19,-1,3.7)],.69,3)
with frame(-63,-66,104,yaw=-33,roll=0):
 pillow(0,0,0,7,16,3,14,2,1,False)
for side in (0,-1):
 seam([g[1][side],g[2][side],g[3][side],g[4][side]],1.77,0)
# Polished return at the crown, hairline break down the two front panels.
cord([V(row[2])+V((0,0,1.52)) for row in g],1.16,6)
cord([V(row[3])+V((0,0,1.15)) for row in g],.81,0)
for i in [0,-1]:cord([V(q)+V((0,0,1.18)) for q in g[i]],.83,6,6)
for x,y,z,phi in [(-90,-2,95,-34),(-67,-102,102,-35),(51,-101,108,34)]:
 with frame(x,y,z,yaw=phi):
  disk(0,0,0,5.3,1.9,0,12,.34);bolt(0,0,1.1,3.33)

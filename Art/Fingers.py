# Finger segments are independent. Axial placement and length remain controlled by the live EFT rig.
# A glove seam hides inside the overlapping joint radius even when flexed.
def phalanx(length,width,depth,tip=False):
 l=length;w=width;d=depth
 thumb=model.startswith('thumb')
 rows=[(.59*w,.53,.52,0),(.38*w,.79,.78,.024),(.22*w,.91,.92,.035),
       (0,1,1,.04),(-.13*l,1.005,.98,.014),(-.30*l,.954,.943,.0),(-.54*l,.969,.961,-.028),
       (-.70*l,.952,.94,-.06)]
 if tip:rows+=[(-.83*l,.889,.893,-.097),(-.92*l,.695,.702,-.151),(-.98*l,.562,.55,-.19),(-1.045*l,.24,.25,-.202)]
 else:rows+=[(-.86*l,.95,.931,-.043),(-l,.885,.915,-.028),(-l-.31*w,.764,.786,-.012),(-l-.53*w,.46,.49,0)]
 if distant:rows=[rows[j] for j in ((0,3,7,10,11) if horizon else (0,1,3,5,7,9,10,11))]
 hull([(y,w*wx,d*dz,0,d*r) for y,wx,dz,r in rows],2,6 if horizon else 9 if distant else 14 if middle else 35,.84,0,2)
 if distant:return
 # Three low, biased folds at the flexion joint. Lateral seams flow into the fingertip.
 for j in range(3):
  z=d*(.99+.019*C(j*1.55))
  cord([((w+.1)*S(t),-l*(.03+.067*j)-.67*C(t*2+.66*j),z*C(t)) for t in (k*.28 for k in range(-5,6))],.58 if j else .71,5,5)
 for s in (-1,1):
  cord([(s*x*w,-l*q,d*z) for q,x,z in [(0,.975,.20),(.16,.967,.24),(.48,.905,.18),(.74,.894,.08),(.90,.73 if tip else .92,-.13)]],.48,13,5)
 # Curved dorsal panels: the rubber lip follows the phalanx toward the nail.
 gp=[]
 for y,m,h in [(.163,.56,.67),(.215,.71,1.66),(.293,.94,2.29),(.56,.94,2.52),(.703,.863,1.85),(.805,.66,.85)]:
  if tip and y>.52:h-=1.12*(y-.52)*4
  gp.append([((w+.16)*S(t*m),-l*y+.88*C(2*t),(.943*d+h)*C(t*m)) for t in (k*.245 for k in range(-4,5))])
 edgegrid(gp,3.8,2 if tip else 1,0,1)
 for t in (.28,.4,.52):
  cord([line(a,b,t)+V((0,0,.38)) for a,b in zip(gp[2][1:-1],gp[3][1:-1])],.52,5,5)
 # Lateral rolled leather, panel seams, grip at the pad.
 for sg in (-1,1):
  cord([((w+.2)*S(sg*.66),-l*t,(d+1.9)*C(sg*.66)) for t in (.26,.34,.54,.67)],.5,6 if not tip else 13,5)
 if tip:
  for t in (.6,.69,.78):
   cord([(w*.89*S(a),-l*t+.6*C(a),-d*(1.17-.076*t)*C(a)) for a in (-.87,-.57,-.3,0,.3,.57,.87)],.53,5,5)
 for e in (0,-1):
  cord(gp[e],.52,13,5)
  cord([r[e] for r in gp],.49,3 if not tip else 5,4)
 # Thin bellows at the junction, no cylindrical rings around the finger.
 for v in range(3 if not tip else 2):
  cord([((w-.3)*S(t),-l*(.715+.072*v)+1.2*C(t*1.4),-(d*.972+.12)*C(t)) for t in (-1.1,-.68,-.34,0,.34,.68,1.1)],.65,5,5)
 with frame(0,-l*.459,-d*.872,yaw=180):
  leather_patch([(-.76*w,.14*l,-2),(-.46*w,.22*l,0),(.56*w,.21*l,0),(.75*w,.14*l,-2),(.70*w,-.19*l,-2),(0,-.224*l,.29),(-.71*w,-.14*l,-2)],2.2,2,None,2.35)
for label,l,w,d in [('proximal',39,11.94,12.58),('middle',25,11.34,11.48),('tip',23,10.69,10.89),('thumbbase',36,16.9,17.4),('thumbmid',31,13.6,13.7),('thumbtip',28,12.37,12.65)]:
 name(label);phalanx(l,w,d,label.endswith('tip'))

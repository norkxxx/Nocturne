"""Tailored sleeves and pant legs. Elliptical sections, lengthwise grain and local tension folds."""
def cloth(rows,c=4,n=36,sq=.89,seed=1,rough=1):
 # Each crease has a load point, a fall line, a radius of influence and a signed depth.
 # Direction around the arm is measured from the front towards the outer seam.
 ridges={
  'boot':[(24,1.3,1.9,-16,11,3.8),(9,-.35,1.8,16,10,3.5),(-12,2.52,1.7,-13,9,3.1)],
  # Tangential bias is measured between the crest and the arm seam. Short
  # secondary darts run back into (and stop before) the main compression fold.
  'sleeve':[(92,1,1.3,36,19,3.8),(46,-1.7,1.7,-47,16,5.1),(8,.18,1.5,-39,14,5.5),
    (-17,.08,1.35,-61,18,5.1),(-32,2.9,1.35,57,15,7.1),(-38,.68,1.36,-45,11,6.1),
    (-65,3.11,1.8,58,14,7.1),(-64,-.26,1.46,33,13,7.6),(-70,1.56,1.04,-31,10,5.3),
    (-87,.77,1.39,46,16,8.9),(-94,3.03,1.5,50,12,7.3),(-116,1.1,1.23,31,9,6.1),
    (-108,-1.16,1.15,-29,12,6.6),(-130,2.51,1.64,28,12,6.9),(-137,.17,1.25,-14,10,5.1)],
  'cuff':[(143,1,1.8,-19,10,5),(132,-.46,1.7,26,13,7.7),(114,3.1,1.58,-24,11,7.3),
    (109,.3,1.66,35,13,6.8),(76,2.8,1.5,27,10,5.8),(67,.4,1.8,-27,11,6.9),
    (23,2.2,1.15,32,14,5.0),(-22,.35,1.8,-35,12,4),(-55,2.6,1.7,24,9,5),(-81,-.6,1.5,13,12,4.6),(-106,1.2,1.5,-15,8,4)],
  'thigh':[(145,-.31,1.45,-53,18,4.4),(108,-.55,1.2,63,15,6),(90,2.6,1.9,48,18,5.6),(43,-.69,1.55,48,16,5.2),
    (18,3.0,1.7,-46,16,4.1),(-23,-.26,1.4,52,16,5.1),(-33,2.8,1.6,39,13,5.7),(-81,1.5,1.7,-39,13,5),
    (-105,3.27,1.88,18,13,6),(-112,-.63,1.55,-36,12,5.8),(-135,-.15,1.56,28,13,8.4),(-132,3.55,1.64,-11,11,7.9),
    (-151,1.93,1.22,28,14,6.2),(-157,3.22,1.38,1,11,8.3),(-165,-.3,2,22,12,7.8),(-181,2.90,1.47,-12,12,7.4),
    (-198,-.34,1.41,-18,11,6),(-202,3.88,1.22,-12,9,5.6)],
  'shin':[(185,2.8,1.9,-16,10,5.9),(140,2.4,1.6,-24,13,5.3),(115,-.69,1.5,-24,12,5.1),(79,2.2,1.55,18,14,4.4),
    (-15,.29,1.8,42,18,4),(-55,3.1,1.36,-37,17,5),(-117,.24,1.63,-31,13,5.1),(-146,2.5,1.66,18,11,4.6),
    (-161,-.1,1.6,18,8,4),(-182,2,1.8,-15,10,5),(-190,-.9,1.7,18,11,4)],
  'jacket':[(99,1,1,-57,16,6.1),(105,-1,1,66,21,6),(37,-2.8,1.5,-63,19,6.7),(-10,1.46,1.5,96,23,6.6),
    (-65,-1.7,1.3,-91,18,7.8),(-100,2.8,1.45,69,26,6.4),(-130,.68,1.16,-98,21,7),(-172,-1,1.45,68,22,6),
    (-196,2.15,1.3,-73,20,7.4),(-226,-2.74,1.39,55,14,6.3),(-237,.89,1.65,-65,20,7.2),(-287,-1,1.2,39,17,4.2),(-315,1.87,1.3,37,18,4.6)],
  'waist':[(-50,-.9,1.2,46,16,6),(-48,.8,1.3,-42,17,6),(-71,2.9,1.4,-23,15,4.5),(-114,-.34,1.4,46,14,4.8)]}
 if rows[0][0]<rows[-1][0]:rows=rows[::-1]
 # The wrinkles converge on seam ends instead of encircling the whole limb.
 extra={
 'boot':[(58,2.7,.87,13,6.6,4.7),(27,3.37,1.3,-13,7.8,5.6),(10,2.92,1.18,11,7.6,5.2),
  (-3,1.81,1.16,-21,7.4,4.3),(29,-1.7,.96,-16,8.2,5.3),(-17,3.46,1.01,12,7,5.2)],
 'jacket':[(62,-.52,1.25,85,12,4.3),(-4,.85,.82,-57,16,6.7),(-145,1.21,.87,-49,12,8.2),(-175,1.32,.93,-40,9,5.4),(-203,-1.18,.88,40,13,5.9),(-258,.53,.78,35,11,6.6),(-262,3.37,1.31,-40,12,7.2)],
 'sleeve':[(62,.44,.74,-43,12,4.5),(19,.68,1.1,-62,12,6.5),(-36,-.35,.93,48,13,6.4),(-46,2.58,1.06,52,13,6.1),(-95,3.87,.95,30,10,5.8),(-105,.30,.86,37,8.8,6.1)],
 'cuff':[(113,-.60,1,-29,9,5.4),(100,2.39,1.09,-36,10,7.3),(77,-.32,.88,17,9,5.3),(48,1.96,.81,26,11,4.7)],
 'thigh':[(95,-.63,.93,-58,11,6.9),(60,.04,.9,55,14,5.9),(11,3.7,.82,-36,13,5.3),(-19,-.9,.87,-38,12,5.6),(-78,-.44,.72,45,11,7.9),(-124,.25,1.04,-23,10,6.9)],
 'shin':[(123,-.67,1.1,34,11,6.9),(113,3.63,.94,-29,9,5.8),(91,3.13,1.06,23,11,4.9),(-148,2.34,.9,34,9,5.6),(-172,-.55,1.24,-18,8,4.7),(-198,2.67,1.41,12,9,5.5)]
 }
 ridges[model].extend(extra.get(model,[]))
 n={'sleeve':110,'thigh':108,'jacket':104,'cuff':99,'waist':82,'boot':80,'shin':84}.get(model,72)
 # Sample the original section splines and crease fields at a finer
 # physical spacing. Keep the low-detail garment pattern unchanged.
 if distant:n=16 if horizon else 30
 elif middle:n=54
 else:n={'sleeve':144,'thigh':138,'jacket':128,'cuff':132,'waist':116,'boot':98,'shin':116}.get(model,n)
 def ease(x):return x*x*(3-2*x)
 # Cubic interpolation through the section centres. Blend the pinched profiles with a
 # broader rest envelope at the elbow and the knee so that the creases don't form rings.
 def section(j,t):
  a,b,d,e=[rows[max(0,min(i,len(rows)-1))] for i in (j-1,j,j+1,j+2)]
  span=b[0]-d[0]
  def interp(k):
   return b[k]+(d[k]-b[k])*ease(t)+span*t*(1-t)*((1-t)*(d[k]-a[k])/(a[0]-d[0])-t*(e[k]-b[k])/(b[0]-e[0]))
  return [b[0]-span*t]+[interp(k) for k in range(1,6)]
 sections=[]
 for j in range(len(rows)-1):
  step=1.88 if model in ('sleeve','thigh','cuff','boot') else 3.1 if model!='jacket' else 3.95
  if distant:step=21 if horizon else 10
  elif middle:step=5.6
  else:step*=.86 if model in ("thigh","jacket","boot") else .79
  m=max(1,math.ceil((rows[j][0]-rows[j+1][0])/step))
  for k in range(m):sections.append(section(j,k/m))
 sections.append(rows[-1])
 vs=[]
 radii=[]
 for y,w,baseH,x0,z0,wr in sections:
  for i in range(n):
   h=baseH  # Section depth for this ray.
   a=2*pi*i/n
   taper=min(1.,(rows[0][0]-y)/20,(y-rows[-1][0])/21)
   v=(.9+.66*wr)*(1.08*S(3*a+.018*y+seed)+.76*S(5*a-.021*y)+.35*C(11*a+.013*y+seed))
   fold=(1.07*wr)*(S(2*a+.021*y+seed)+.64*S(4*a-.009*y))
   # Biased compression marks roll over the sides. Their troughs are sharper than the crowns.
   for j,(cy,az,span,rise,sz,d) in enumerate(ridges[model]):
    if abs(y-cy)>abs(rise)+4*sz:continue
    q=((a-az+pi)%(2*pi)-pi)/span
    if abs(q)>1.24:continue
    bias=cy+rise*q+(-11 if j%2 else 13)*q*q+2.7*S(3*a+1.3*j)
    dy=(y-bias)/(sz*(1-.35*q*q))
    if abs(dy)>4:continue
    # Local cloth roll. Cap the depth where two load directions meet.
    gain=d*(1-(q/1.24)**2)**1.65
    v+=gain*(exp(-dy*dy)-1.19*exp(-((dy-.99)/.55)**2)+.37*exp(-((dy-1.81)/.84)**2))
    fold-=gain*.21*exp(-((dy-.41)/.91)**2)
    # Short compression wrinkles branch off the inside of a roll and
    # taper out at both ends, with a broader convex side facing the load.
    if j%3!=1:
     side=(q-.28*(-1 if j%2 else 1))
     v-=.35*gain*exp(-((dy+1.32+side*.86)/.48)**2-3.9*side*side)
   # Very short gathering folds around the load-bearing seams.
   for sy,ang,slope in {'sleeve':[(-103,.3,34),(53,1.56,-22)],'thigh':[(112,.8,-26),(-107,-.5,18)],
      'cuff':[(113,-1.07,21),(-82,1.,-14)],'jacket':[(-173,.97,-31),(-179,-.98,33),(73,2.33,-18)],
      'waist':[(-54,2.5,-19),(-56,-2.62,17)],'shin':[(-145,.6,32),(103,2.,-17)],'boot':[(35,2.4,11)]}.get(model,[]):
    t=(a-ang+pi)%(2*pi)-pi
    if abs(t)<.95:
     # Distance to this wrinkle is independent of the section depth h.
     crease=(y-sy-slope*t-6*C(t*4))/7
     v+=2.2*exp(-4*t*t)*(exp(-crease*crease)-.88*exp(-1.6*(crease-1.05)**2))
   v=16*math.tanh(v/16)
   if model=='jacket':
    # Ease the tails into the waistband. Keep the centre line under the zip flat.
    v*=.42+.47*abs(S(a))
    v+=3.8*exp(-((y-39)/87)**2)*C(2*a)
    v+=2.6*C(10*a+.007*y)*exp(-((y+238)/62)**2)
    v-=4*exp(-((y+249+39*C(4*a))/14)**2)
    # Pinch the side seams below the armpits, allowing a little fullness at the back.
    v-=5.8*S(a)**6*exp(-((y+109)/90)**2)
    fold+=7.8*C(3*a)*exp(-((y+204)/99)**2)
    # Oblique darts beneath the lower carrier lip, flattened below the belt.
    flank=abs(S(a))
    yoke=exp(-((y+20)/104)**4)
    v-=yoke*(2.4+3.1*flank**3)
    v-=3.8*exp(-((y+86)/48)**2)*flank**5
    v+=4*exp(-((y+158)/65)**2)*C(a)**4
    for level,span,depth,tilt in [(-217,11,4.8,29),(-240,9,5.4,-12),(-258,7,3.8,7)]:
     u=(y-level+tilt*C(2*a)+4*S(6*a+.018*y))/span
     v+=(.5+.5*flank)*depth*(exp(-u*u)-.8*exp(-((u-.92)/.55)**2))
    t=ease(max(0,min(1,(-y-248)/37)))
    v=v*(1-t)-t*(7.3+1.5*C(2*a))
    fold*=1-.76*t
   if model=='waist':
    v*=.7
    # Seat back and waistband meet the undercut shirt on a shallow bias.
    v-=3.7*exp(-((y-27)/24)**2)
    v+=3.8*exp(-((y+22+12*C(a*2))/10)**2)*abs(S(a))**4
    fold*=.54
    # Seat seam, paired haunches, centre gusset and sloping rear waist.
    r=(a-pi+pi)%(2*pi)-pi
    seat=exp(-((y+67)/74)**2)
    h+=seat*(6.4*exp(-((abs(r)-.52)/.38)**2)-12.5*exp(-(r/.16)**2))
    h-=11*exp(-(((a+pi)%(2*pi)-pi)/.36)**2-((y+115)/44)**2)
    v-=7.1*exp(-((y+88+17*C(a*3))/10)**2)
    fold+=10*max(0,-C(a))**2-4*C(2*a)
   if model=='boot':
    v+=max(0,-C(a))*(1.3*C(.13*y-6*a)+1.2*S(.24*y+3*a))
    fold+=2.87*S(2*a+.036*y)
   if model=='thigh':
    v+=3.8*C(2*a+.24)*max(0,1-abs(y-27)/190)
    k=exp(-((y+158)/49)**4)
    v+=k*(.83*(78+(y+158)*.066-w)+1.08*S((y+13*C(a+.56)+4*S(2*a))*.205))
    # Gather on the back of the knee, pulled upward over the kneecap.
    fold+=k*(7.2*C(a*2+1.12)+3.3*S(a*3.4+.040*y)*S(a/2)**2)
    v+=4.2*k*max(0,-C(a))
    fold+=k*(10*C(a+.2)+4.8*S(2*a-.05*y))
    # The return of the fabric behind the joint is bunched between the
    # last webbing strap and the knee band. The two shorter ridges die
    # inside the side seams. The underlayer tucks back under the band.
    inward=(a-2.94+pi)%(2*pi)-pi
    influence=ease(max(0,min(1,(1.93-abs(inward))/.87)))*ease(max(0,min(1,(-y-71)/33)))
    if influence:
     r0=79+.045*(y+145)
     pleats=0.
     for level,span,curvature,fall,radius,depth in [
      (-99,.94,16,-31,10,3.8),(-125,1.48,24,8,13.4,7.3),
      (-153,1.59,28,2,10.3,9.7),(-166,1.51,25,2,7.5,8.9),(-178,1.27,19,-6,7.4,6.9)]:
      q=inward/span
      influence0=max(0,1-q*q)**.67
      dy=(y-level+curvature*q*q-fall*q-1.1*S(inward*3+level)-2.4*S(inward*1.72-.04*y))/radius
      pleats+=depth*influence0*(exp(-dy*dy)-.89*exp(-((dy-.90)/.53)**2))
     # The two creases break against an oblique return from the side seam.
     for level,angle,run,height,width,depth in [(-111,-.41,.7,24,8.3,5.1),(-109,.67,.89,-24,10,8.1),(-133,.9,.71,-22,8,7.1),(-137,-.77,.65,18,6.3,4.6),(-131,-.09,.61,10,7,4.7),(-153,.68,.5,-19,6,2.2)]:
      q=(inward-angle)/run
      if abs(q)>1.:continue
      dy=(y-level-q*height-5*q*q)/width
      pleats+=depth*(1-q*q)**2*(exp(-dy*dy)-1.12*exp(-((dy-.99)/.60)**2))
     pleats+=.81*C(.235*y+1.2*S(6*inward))*exp(-((y+125)/44)**2)
     # Break the long rolls where fabric dives under the outside strap.
     pleats+=.94*exp(-((y+135)/25)**2)*C(8*inward+.07*y)
     pleats*=1-.19*exp(-((inward-.04)/.28)**2-((y+121)/23)**2)
     m=ease(max(0,min(1,(-y-177)/24)))
     v=v*(1-influence)+influence*((r0-w)/rough+pleats-16*m+1.1*S(4*a+y*.027))
     h=h*(1-influence)+(w+7.5-8*m)*influence
     fold=fold*(1-influence)+influence*(2.5*C(2*inward)-1.4*S(3*a+.031*y)+(1.7+2.9*math.tanh((y+142)/12))*exp(-((inward-.09)/.34)**2))
     fold+=influence*2.0*exp(-((inward+.36)/.39)**2-((y+121)/20)**2)
   if model=='sleeve':
    # Tension lines from the two ends of the yoke meet at the inside dart.
    if y>0:
     v*=.64
     v+=2.3*C(6*a-.016*y)*exp(-((y-26)/58)**2)
    if y>92:
     k=min(1,(y-92)/69)
     fold-=13*k
     v-=6*k
    k=exp(-((y+83)/46)**4)
    v+=k*(.93*(68+(y+83)*.073-w)+.87*S((y-14*S(a))*.188))
    fold+=k*(8*S(a)-5*C(2*a))
    # Load travels in two directions from the outside shoulder. On the
    # compressed side the arm creases roll over the lower folds at a Y junction.
    th=(a-.49+pi)%(2*pi)-pi
    pressure=exp(-((y+77)/67)**4)*ease(min(1,max(0,(1.98-abs(th))/.77)))
    if pressure>.001:
     clothrelief=0.
     for cy,mid,reach,rise,bend,size,depth in [
      (14,-.38,.74,-63,-4,13,7.2),(-28,-.43,1.18,-62,21,14,6.1),
      (-45,.46,.88,35,-12,10.4,7.4),(-84,.06,1.39,29,-17,13.6,13),
      (-89,.56,.94,17,-25,9,8.4),(-110,-.07,1.36,26,-11,11,10.7),
      (-135,.21,1.33,37,-9,8.8,7.4),(-57,-.72,.69,-39,3,11.2,8.6),(-68,.48,.48,-26,2,7,4.4)]:
      q=(th-mid)/reach
      if abs(q)>1:continue
      fall=cy+q*(rise+q*bend)+1.4*S(4*th+.16*cy)
      zeta=(y-fall)/(size*(1-.45*q*q))
      crest=(1-q*q)**1.17
      clothrelief+=depth*crest*(exp(-(.93*zeta)**2)-1.05*exp(-((zeta+.98)/.55)**2))
     target=(65+.06*(y+83)-w)/rough+clothrelief+1.8*C(4*a-.012*y)+.84*C(9*a+.054*y)
     v+=pressure*(target-v)
     fold+=pressure*(4.7*S(2*a+.023*y)-fold*.72)
    r=(a-3.10+pi)%(2*pi)-pi
    pressure=exp(-((y+64)/84)**4)*ease(max(0,min(1,(1.59-abs(r))/.51)))
    if pressure>.001:
     depth=0
     for mid,lvl,half,rise,bend,size,amount in [
        (-.29,11,.83,41,-21,15,4.8),(.24,-20,1.22,-43,13,12.8,4.4),
        (-.39,-44,.84,-23,-5,13,6.2),(.07,-58,1.32,-27,-4,11.4,8.8),
        (.35,-93,.77,-17,-14,9,6.4),(-.28,-100,1.07,-34,11,10.3,8.9),
        (.65,-66,.53,-24,8,7,5.2),(-.56,-91,.72,-26,7,7,4.8)]:
      q=(r-mid)/half
      if abs(q)>1:continue
      h0=(y-lvl-rise*q-bend*q*q-1.6*S(4*a+y*.07))/(size*(1-.38*q*q))
      depth+=amount*(1-q*q)**1.27*(exp(-h0*h0)-.91*exp(-((h0-.99)/.61)**2))
     v+=pressure*((65+.056*(y+72)-w)/rough+depth+1.7*C(7*r+.013*y)-v)
     fold+=pressure*(3.3*S(3*a+.031*y)-.83*fold)
    # A short dart carries the load away from the triceps, the long
    # diagonal is taken up into the edge of the sling.
    front=(a+.05+pi)%(2*pi)-pi
    inc=exp(-((y+77)/63)**4-(front/1.01)**4)*.79
    ridges0=0.
    for y0,c0,extent,rise,bend,size,vol in [
     (-31,-.34,.85,46,-7,14,6.1),(-54,.37,1.12,11,-29,13.6,6.8),
     (-85,.15,1.41,18,-34,14.6,14.5),(-106,.23,1.24,15,-28,11.1,10.7),
     (-102,-.54,.72,43,-12,9.3,6.5),(-57,-.47,.66,36,-8,8.8,6.2),
     (-126,.24,.93,19,-23,10,5.6),(-39,-.06,.53,-23,11,8.1,4.6)]:
     t0=(front-c0)/extent
     if abs(t0)>=1:continue
     dh=(y-y0-t0*(rise+t0*bend)-1.9*S(4*front+.017*y))/(size*(1-.38*t0*t0))
     ridges0+=vol*(1-t0*t0)**1.17*(exp(-dh*dh)-1.02*exp(-((dh+.99)/.57)**2))
    v+=inc*((66+.036*(y+62)-w)/rough+ridges0+1.51*C(6*a+.004*y)-v)
    fold+=inc*(2.2*S(3*a+.015*y)-fold*.75)
    # Bunch the underside of the sleeve into the crook of the arm. Leave
    # room at the elbow cup for an overlapping articulated forearm.
    v+=1.2*exp(-((y+82)/37)**2-(((a+1.15+pi)%(2*pi)-pi)/.79)**2)
    v+=10.1*exp(-((y+84)/52)**2-((a-1.6)/.78)**2)
    v+=3.1*exp(-((y+46)/38)**2-(((a+1.25+pi)%(2*pi)-pi)/.72)**2)
    v-=5.9*exp(-((y+148)/17)**2)
   if model=='cuff':
    v+=6.6*exp(-((y-94+11*C(a))/10)**2)
    v+=3.9*exp(-((y-91)/20)**2)
    v-=2.6*exp(-((y-118+12*S(a))/13)**2)
    v-=4*exp(-((y-132)/26)**2)
    v+=exp(-((y-102)/38)**2)*(2.22*C(.27*y+4*a)+1.7*S(5*a-.14*y))
   if model=='shin':
    v+=max(0,1-abs(y-42)/137)*(.3+3.1*S(a+2.7))
    if y>148:v-=10.1*min(1,(y-148)/60)*max(0,-C(a))
    fold+=exp(-((y+168)/49)**2)*6.8*S(a-.068*y)
    if y<-153:
     fold+=min(1,(-y-153)/39)*(5.7*C(a+.58)+4.8*S(2*a-.52))
   if model=='thigh':
    # Fabric above the kneecap rolls down from the bottom corners of the tasset.
    t=(a+.06+pi)%(2*pi)-pi
    pr=ease(max(0,min(1,(1.32-abs(t))/.54)))*exp(-((y+151)/48)**4)
    if pr>.001:
     relief=0
     for level,angle,run,rise,sag,height,d in [(-110,.58,.95,21,-12,11,6.7),(-129,-.15,1.47,6,-18,14,10.3),(-146,.02,1.59,15,-26,9.4,9.3),(-155,-.49,1.17,16,2,8,5.3),(-171,.65,.76,-27,9,7,4.1)]:
      q=(t-angle)/run
      if abs(q)>1:continue
      h0=(y-level-q*(rise+q*sag)-1.9*C(4*a+.04*y))/height
      relief+=d*(1-q*q)**.85*(exp(-h0*h0)-1.04*exp(-((h0+.97)/.51)**2))
     v+=pr*((77-w)/rough+relief-v)
     fold+=pr*(4.4*C(3*a-.009*y)-.81*fold)
    # Ease the outer knee seam into the two webbing bands. Changes the
    # cut of the blank, not the valley-depth measurement for the cloth map.
    wLocal=10.4*exp(-((y+134)/54)**4-((a-1.76)/.73)**2)
    wLocal+=5.5*exp(-((y+147)/41)**2-((a-4.42)/.73)**2)
    wLocal-=2.2*exp(-((y+151)/36)**2-((a-3.68)/.84)**2)
   # Double-stitched longitudinal seam pressed into cloth.
   if model not in ('waist','jacket'):
    q=(a-1.61-.066*S(.019*y)+pi)%(2*pi)-pi
    v+=1.34*exp(-(q/.078)**2)-.73*exp(-((q-.106)/.058)**2)
   v*=taper*rough
   radii.append(v)
   vs.append((x0+(w+(wLocal if model=="thigh" else 0)+v)*sgn(S(a),sq),y+taper*fold,z0+(h+v)*sgn(C(a),sq)))
 skin(vs,n,c,0,2)
 if model in ('sleeve','thigh'):
  # Bake local valley depth relative to the neighbouring cloth (in mm)
  # in cylinder space. This is pose-independent and has no light direction.
  m0=models[model][-1][0]
  assert len(m0.vertices)==len(radii)
  count=len(sections)
  clothUV[m0]=(count,n,10 if model=='sleeve' else 11)
  def radial(j,i):return radii[n*max(0,min(j,count-1))+(i%n)]
  values=[]
  for j in range(count):
   for i in range(n):
    v0=radial(j,i)
    avg=sum(radial(j+d,i)*.34+radial(j,i+int(d*.56))*.16 for d in (-6,6))
    delta=.75*(v0-avg)+.25*v0
    values.append(min(1.,max(-1.,delta/6.7)))
  if not distant and not middle:
   with (art/'Materials'/(model+'.relief')).open('wb') as dat:
    dat.write(struct.pack('<II',n,count))
    dat.write(struct.pack('<%df'%len(values),*values))
 # Sewn-in laminate beneath removable ceramic plates. Plot each patch on the actual
 # curved cloth surface. Topstitching follows the panel and moves with the same bone.
 def clothAt(a,y,h):
  idx=min(len(sections)-2,next((i for i in range(len(sections)-1) if sections[i+1][0]<=y),len(sections)-2))
  u=(a%(2*pi))*n/(2*pi)
  j=int(u)
  def row(k):return line(vs[n*k+j%n],vs[n*k+(j+1)%n],u-j)
  t=(sections[idx][0]-y)/(sections[idx][0]-sections[idx+1][0])
  p=row(idx).lerp(row(idx+1),t)
  return p+V((S(a)*h,0,C(a)*h))
 global surface
 surface=clothAt
 def laminated(angle,sections2,ink=2,high=5):
  gp=[]
  samples=[]
  for a,b in zip(sections2,sections2[1:]):
   steps=max(1,math.ceil(abs(a[0]-b[0])/11))
   samples.extend([p+(q-p)*j/steps for p,q in zip(a,b)] for j in range(steps))
  samples.append(sections2[-1])
  for j,row in enumerate(samples):
   y,w,shift,slope=row
   gp.append([clothAt(angle+rad(shift+w*k/8),y+slope*k/8,high+(.32 if j==0 or j==len(samples)-1 else 2.21*(1-(k/8)**2))) for k in range(-8,9)])
  edgegrid(gp,high+4,ink,0,1,lambda p:V((-p.x,0,-p.z)).normalized())
  outline=[*gp[0],*[q[-1] for q in gp[1:]],*gp[-1][-2::-1],*[q[0] for q in gp[-2:0:-1]]]
  cord(outline,1.14,5,5,True)
  for k in (1,-2):cord([q[k] for q in gp],.64,13,5)
  for q in [gp[1],gp[-2]]:cord(q,.63,13,5)
 if model=='shin' and rows[0][0]>20 or model=='sleeve':
  for a in ((-1.91,1.63) if model=='shin' else (-.99,.44)):
   for offset,r,c2 in [(0,1.54,5),(-.038,.61,13)]:
    path=[]
    for j in range(len(sections)):
     u=(a+offset)*n/(2*pi)
     w=int(math.floor(u))
     ptr=line(vs[n*j+w%n],vs[n*j+(w+1)%n],u-w)
     path.append(ptr+V((S(a),0,C(a)))*.72)
    if model=='sleeve':
     # Terminate the welt on a bias rather than cross the crown.
     path=path[next(i for i,p in enumerate(path) if p.y<166):]
    cord(path,r,c2,5)
 if model=='thigh':
  # Twin curved pleats below the cargo pocket.
  for s in (-1,1):
   for j in range(3):
    cord([clothAt(s*(.55+.72*k/18),-102-9*j+16*S(.16*k),2.1) for k in range(19)],1.9,5,7)
  laminated(-.12,[(120,14,7,10),(112,18,6,14),(83,27,1,19),(38,31,0,17),(-21,29,-2,7),(-70,24,-2,-3),(-82,22,-1,-3),(-89,15,0,-3)],2,6)
  laminated(3.12,[(71,31,1,2),(64,35,0,3),(20,38,0,6),(-25,38,0,9),(-63,32,1,8),(-70,25,1,8)],4,3.36)
 elif model=='cuff':
  for s in (-1,1):lockstitch([clothAt(.35+s*.89,89-k*4,1.1) for k in range(47)],.6,6)
  laminated(.35,[(82,21,0,5),(75,30,0,4),(43,38,0,1),(8,36,0,-4),(-26,35,-1,-6),(-69,31,0,-6),(-91,23,1,-2),(-96,16,2,-1)],2,4.7)
 elif model=='sleeve':
  for j in range(4):
   cord([clothAt(1.81+.36*S(a),42+j*11+2*C(a*2),6.2) for a in (k*.1 for k in range(-12,13))],1.66,5,7)
  laminated(1.81,[(120,16,3,1),(111,21,2,-3),(79,24,1,1),(41,24,0,5),(12,17,-2,5),(5,11,-4,4)],2,5.6)
 elif model=='shin' and rows[0][0]>20:
  for s in (-1,1):
   lockstitch([clothAt(.07+s*.87,63-k*4,1) for k in range(45)],.59,6)
  laminated(.07,[(66,21,-4,9),(59,26,-4,8),(32,30,-3,6),(-15,28,-1,4),(-57,23,0,2),(-103,22,-1,-3),(-126,16,1,-1),(-130,12,1,0)],2,5)

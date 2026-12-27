"""Surface modelling helpers. Units are mm. All changes here are baked into the game buffers."""
def round_path(path,rad=4,steps=3,loop=False):
 p=[V(v) for v in path];q=[]
 for i,b in enumerate(p):
  if not loop and i in (0,len(p)-1):q.append(b);continue
  a=p[(i-1)%len(p)]-b;c=p[(i+1)%len(p)]-b
  left=b+a.normalized()*min(rad,a.length*.40)
  right=b+c.normalized()*min(rad,c.length*.40)
  q.extend(left*(1-t)**2+b*(2*t*(1-t))+right*t*t for t in (k/steps for k in range(steps+1)))
 return q
def seam(pts,r=.75,c=6,loop=False):
 cord(round_path(pts,4.0,2,loop),r,c,5,loop)
def faced(rows,c=1,d=6,bevel=.8,sm=0,rim=True,flat=.62):
 # Curved transverse section with a tighter radius around the two longitudinal stiffening ribs.
 points=[]
 for row in rows:
  y,w,z,dz,dy=row[:5];a=row[5] if len(row)>5 else flat
  mid=row[6] if len(row)>6 else dz*.19
  linepts=[]
  for t in (-1,-.82,-.68,-.54,-.46,-.30,-.15,0,.15,.30,.46,.54,.68,.82,1):
   f=abs(t);r1=min(1,f*2);r2=max(0,2*f-1)
   u=math.copysign(a*r1+(1-a)*r2,t)
   dist=mid*(.32*r1+.68*r1**2)+(dz-mid)*(.74*r2+.26*r2**2)
   linepts.append(V((w*u,y+dy*(abs(u)*.6+.4*u*u),z-dist)))
  points.append(linepts)
 # Corner fillets in the longitudinal direction.
 g=list(zip(*(round_path(q,5.75 if w>30 else 3.2,2) for q in zip(*points))))
 g=[list(q) for q in g]
 # Leave a machined lip under a smoothly convex shell. Edges remain sharp at the back.
 edgegrid(g,d,c,0,1)
 if rim:
  for edge in [g[0],g[-1]]:
   cord([p-V((0,0,.16)) for p in edge],.60 if w>19 else .36,6,5)
  for sign in (-1,0):
   cord([row[sign]-V((0,0,.42)) for row in g],.81 if w>19 else .51,3,5)
  if c in (0,1) and max(a[1] for a in rows)>21:
   for j in (3,-4):cord([row[j]+V((0,0,.31)) for row in g],.61,6,5)
def leather_patch(contour,depth,c=2,trim=13,fillet=5,axis=(0,0,-1)):
 b=round_path(contour,fillet,3,True)
 centre=sum(b,V((0,0,0)))/len(b)
 inward=V(axis).normalized()
 pts=[q+inward*depth for q in b]+[q+inward*1.35 for q in b]+[q.lerp(centre,.06) for q in b]+[q.lerp(centre,.4)-inward*1.6 for q in b]+[q.lerp(centre,.83)-inward*2.35 for q in b]
 skin(pts,len(b),c,0,1)
 if trim!=None:cord([q.lerp(centre,.10)-inward*.4 for q in b],.69,trim,5,True)
def after(label,p):
 # Taper the panel group as a whole; attached rivets, edging, and lining follow the same deformation.
 x,y,z=p
 if label=='helmet':
  if y<0:
   x*=1-.09*min(1,-y/99)
  if z<0 and y<-20:y+=(-20-y)*.06
  # Gradually taper the lower shell and nape towards the collar.
  if z < -12:
   a=min(1.,(-z-12)/65.)
   y+=37*a*exp(-((y-1)/62)**2)
   z+=a*min(1,(-z-12)/110.)*7
  if y>61:y=61+(y-61)*.947
  # The optical cuts climb towards the temples. No crease under the centred Q4 seat.
  if z>27:
   weight=max(0,min(1,(z-27)/44,(y+75)/46,(54-y)/21))
   y+=weight*(12.5+5*min(1,abs(x)/55)-4*max(0,(y+13)/48))
  if y>20:
   cap0=max(0,min(1,(y-20)/67))
   x*=1+.044*cap0
  z-=max(0,min(1,(z-130)/24))*max(0,min(1,(-y-20)/45))*5
  # Flatten the rear arc under the ridge.
  if z < -15:z+=7*min(1,(-z-15)/90)
  # Flatten the side lugs as they merge into the circular rear rim.
  x*=.921-.044*max(0,min(1,(21-z)/63))+.025*max(0,min(1,(z+22)/75))*min(1,max(0,(y+31)/50))
  if z<0:
   a=max(0,min(1,-z/71))
   y+=a*min(1,max(0,(109-y)/52))*7
   z*=1-.049*a
  if z < -30 and y<-65:y+=max(0.,(-y-65)*.11)
  if y<-30:y=-30+(y+30)*.899
  if z<0 and y<-20:x*=1-.045*min(1,-(y+20)/62)
  if z>0 and y<-40:x*=1-.015*min(1,-(y+40)/62)
 elif label=='jacket':
  # Continue the collar slope to the top of the armscye, stopping above the vest.
  w=max(0,min(1,(y-103)/42))
  w=w*w*(3-2*w)*min(1,abs(x)/142)**2
  x*=1+.033*w
  y-=(1.2+max(0,abs(x)-125)*.14)*w
 elif label=='sleeve':
  # Compress the inside crook without moving either bone or cuff. The
  # cloth and both runs of top-stitching are cut on the same pattern.
  tuck=exp(-((y+103)/34)**4)
  edge=max(0,min(1,(17-x)/84))
  x+=tuck*edge*(10.1+8.1*edge)
  x+=2.7*exp(-((y+106)/20)**2)*edge**2
  x+=1.1*exp(-((y+106)/18)**2)*edge
  x-=9.5*exp(-((y-67)/54)**2)*edge**2
  y+=8.4*exp(-((y+97)/42)**2)*exp(-((x-3)/47)**2)*max(0,min(1,(z-6)/43))
  x*=.93;z*=.94
  # Crown of a set-in sleeve. Lean into the neckline, allow the upper
  # arm to turn under the yoke, then roll off towards the patch pocket.
  t=max(0,min(1,(y-54)/118))
  t=t*t*(3-2*t)
  x-=t*(15+.077*x)
  y-=t*(20.8+.034*x)
  z*=1-.041*t
  y+=7.3*exp(-((y-122)/30)**2-((x-25)/38)**2)
  # Hide the stiff central edge of the disk in the armhole seam.
  y-=max(0,min(1,(y-108)/43))*(.185*x+.00172*x*x+z*z*.00018)
 elif label=='cuff':
  f=.85+.07*max(0,min(1,(y+133)/266))
  x*=f;z*=f
 elif label=='thigh':
  t=max(0,min(1,(y+124)/286))
  x*=.909+.053*t;z*=.921+.068*t
  x+=min(x,0)*(.21*exp(-((y-53)/166)**2))
  z+=min(z,0)*.05
  if y<-100:y-=3
  if z<-6:z*=.949
  if x<-34:x*=1.067
  # Return the top of each pant leg beneath the continuous seat. Preserve
  # the cargo pocket on the lower portion and blend across the upper seam.
  inset=min(1.,max(0.,(y-129.)/111.))
  ease=inset*inset*(3.-2.*inset)
  x*=1.-.24*ease
  z*=1.-.23*ease
  y-=49.*ease
 elif label=='shin':
  f=.84+.10*max(0,min(1,(y+135)/282))
  x*=f*1.11;z*=f*1.06;y*=1.067
  bunch=exp(-((y+204)/33)**2)
  x*=1+.108*bunch;z*=1+.133*bunch
  # The bound cuff follows the ankle at the bottom of the trouser leg.
  hem=max(0,min(1,(-y-141)/79))
  x+=7*hem
  y+=hem*(6*S(x/39)+5*S(z/43+.52))
 elif label=='tasset':
  t=max(0,min(1,(y+127)/268))
  x*=.899+.056*t;z*=.944
  if x<0 and z<10:x*=1.108
  if x < -29:x+=min(7.,(-29-x)*.12)
  # Short return above the sewn knee panel. The rear bands keep their height.
  y+=12.6*max(0,min(1,(-y-32)/72))*max(0,min(1,(z-28)/48))
  if z>72:y+=3
  if z>55 and y>65:y+=7*min(1,(y-65)/60)
  if z<0 and x>50:x-=min(8.,(x-50)*.29)
  if z<0 and y<-29 and x<-35:x+=min(7.,(-x-35)*.20)
  y+=x*.127*(t**3)+(7*C(x/84*2)-4)*(1-t)**3
 elif label=='pauldron':
  # Pull in the outer tip and carry the front point a little higher.
  q=max(0,min(1,(y+75)/241))
  x*=.919+.071*q
  z*=.899+.030*q
  y+=4+7.6*(1-q)
  y+=4*max(0,min(1,(abs(x)-80)/22))
  # Continuous easing across the crown prevents a step in the specular return.
  h=max(0,min(1,(y-105)/64));g=max(0,min(1,(72-z)/55))
  z-=9*h*h*(3-2*h)*g*g*(3-2*g)
 elif label=='pack':
  x*=1.09-.10*(min(abs(y)/167,1)**2)
  if z>58:
   a=min(1,(z-58)/35.)
   z+=a*(2.5*C(.033*y+.6*C(x*.04))*C(.024*x)+1.2*S(.09*x+.032*y))
  z+=6*C(x/85)*C(y/160)-3
  y=y*1.042+19
  x*=.922
  z=z*.824-7
  x*=.954
 elif label=='chest':
  if z>102 and y>-29:
   # Sternum and two stepped wings roll around the torso.
   a=min(1,(z-102)/46,(y+29)/50,max(0,(154-y)/37))
   x-=13*a
   if x<23 and y<44:
    x-=3.04*max(0,min(1,(44-y)/18))*max(0,min(1,(23-abs(x))/9))*a
  if y>124:
   t=min((y-124)/62,1)
   y+=t*(5-13*max(0,z/122)+4*min(0,z/100))
   x*=1-.103*t
  y+=min(1,max(0,(y+160)/240))*23
  if y>132 and z>0:y-=min(1,(y-132)/57)*4
  y+=min(1,max(0,(y-120)/95))*min(1,max(0,(-z+45)/100))*19
 elif label=='hip':
  if z<0 and y<-25:
   x*=1.093-.052*min(1,abs(x)/130)
   y*=1.04
  if z>30 and y<-31:x*=1+.147*min(1,-(y+30)/110)
  y+=29
 elif label=='brace':
  x*=.867+.076*max(0,min(1,(y+114)/200));z*=.89
  # Taper at the metacarpal crease. Leave more of the glove cuff visible.
  y=y*.917-4
  t=max(0,min(1,(-y-26)/73))
  x*=.995-.085*t;z*=1-.069*t
  # The hinge fans into the elbow, under the small arm guard.
  flare=max(0,min(1,(y-49)/49))
  x*=1-.07*flare;y+=5*flare;z+=2.9*flare
 elif label=='greave':
  x*=.972-.122*max(0,min(1,-y/168))-.060*max(0,min(1,(y-88)/51));z*=.94; y*=1.072
  # The rear strip arches over the boot. Ease across Z so that the
  # side retaining bands stay continuous, including around their bevels.
  u=max(0,min(1,(-z+15)/44))
  y+=8*max(0,min(1,(-y-25)/140))*u*u*(3-2*u)
  if z>=0 and y<5:y+=38*max(0,min(1,(-y-8)/192))*min(1,z/25.)
  if z<0 and y>0:y+=29*min(1,y/104)*max(0,min(1,(155-y)/39))*min(1,-z/49)
 elif label=='boot':
  # Dorsal break behind the toes with a flatter heel counter.
  z+=max(0,min(1,(-z-26)/58))*6.3*min(1,max(0,(-y+69)/104))
  if y>-118:
   x*=1-.047*min(1,(y+118)/31)*min(1,max(0,(52-y)/52))
  y-=min(1,max(0,(y+120)/48))*min(1,max(0,(z-50)/72))*(10.3+6*exp(-((z-153)/47)**2))
  z-=3.9*max(0,min(1,(z-33)/96))
  # Lower arch, gently squared end, slimmer shaft.
  t=max(0,min(1,(z-72)/110))
  x*=1-.051*exp(-((y+33)/69)**2)+.030*t
  y-=8*exp(-((z-98)/71)**2)*min(1,max(0,(y+114)/63))
  # Narrow ankle and create a toe spring through the outsole.
  x*=.941-.095*max(0,min(1,(y+103)/146));z*=.927
  y-=15*min(1,max(0,(y+20)/100))
  y+=2.9*max(0,min(1,(z-118)/88))**2
  # The tread is inset beneath the welt.
  sole=max(0,min(1,(-y-122)/24))
  x*=1+.015*sole
  z-=2.2*sole*min(1,max(0,(z-60)/106))
  # Raise the forward end of the leather cap without shifting the welt, heel or cuff.
  y+=7*max(0,min(1,(y+126)/40))*max(0,min(1,(z-98)/48))**1.85
 elif label=='glove':
  z*=.935;x*=.99
 elif label=='rig':
  # The two shoulder ladders turn down over the top of the pack.
  if z<0 and y>80:y-=min(1,(y-80)/55)*min(1,-z/53)*11
  # Pull in the outer pockets, make the fan more pronounced.
  x-=math.copysign(max(0,abs(x)-142)*.19,x)
  if z>77 and y<-72:y+=5*(abs(x)/164)**1.4
  y+=14+min(1,max(0,(y+120)/220))*12
  # Shift the forward layers as a unit, including antenna, handset and catches.
  x-=min(1,max(0,(z-44)/88))*max(0,min(1,(y+247)/128))*10
  x*=1.012
  if y>76 and z<-40:y+=7*min(1,(y-76)/72)
  # The lower external packs sit just behind the elbow.
  if abs(x)>147 and y<-103:
   z-=min(1,(abs(x)-147)/30)*min(1,(-y-103)/36)*39
 return x,y,z

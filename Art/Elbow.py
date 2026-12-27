"""One articulated elbow unit. Local Y points to the humerus.
The rolled strap, return, cheeks and liner stay on the forearm in both camera views."""
def elbowSling(y,r,h,lean,tab):
 def arc(t,across,bump):
  rr=r+2.7*abs(S(t))+2.6*C(t+.1)+1.2*across+2.1*C(t*2+.56)
  return V(((rr+bump)*S(t)-1.4,y+lean*C(t+.13)+h*across+5.9*S(2*t)+2.8*S(t),(rr+bump)*C(t)))
 row=[]
 for z,d in [(-.5,-12),(-.5,-1),(-.46,0),(.46,0),(.5,-1),(.5,-12)]:
  row.append([arc(2*pi*j/64,z,d) for j in range(64)])
 v=sum(row,[])
 mesh(v,bridges(64,6)+[(320+i,320+(i+1)%64,(i+1)%64,i) for i in range(64)],5,0,1)
 for z in (-.43,.43):
  cord([arc(2*pi*j/64,z,.28) for j in range(64)],1,2,6,True)
  cord([arc(2*pi*j/64,z*.78,.29) for j in range(64)],.46,13,5,True)
 if y<80:return
 with frame(*arc(tab,0,-.8),yaw=tab*180/pi,roll=14):
  box(0,0,0,18,h+2,5,2,2)
  for z in (-1,1):
   box(z*7,0,3,2,h+3,4,0,.92)
   box(0,z*h*.5,3,16,2,3,0,.78)
  box(1,0,3,12,h-2,4,5,1.15)
  for side in (-1,1):box(7*side,0,5,1.7,h-1,2,3,.44)
elbowSling(122,69,35,10,-.44)
elbowSling(54,64,33,8,-.35)
# Swept fabric return, leaving room for flexion at the inside of the arm.
with frame(-1.5,1,2.4,yaw=29,roll=3):
 facingPad=[(203,13,51,4,-2),(187,35,57,14,-3),(161,54,63,26,-4),
            (134,56,66,31,2),(99,57,69,26,2),(69,38,61,13,-2),(60,14,55,5,0)]
 faced(facingPad,2,19,1.6,1,False)
 faced([(199,14,55,4,-1),(186,35,61,11,-4),(159,51,69,22,-4),(135,54,74,25,1),
        (96,51,74,26,4),(72,29,63,12,2)],5,11,1.4,1,False)
 # Chamfered strike face, longer outer wing and inset lower point.
 out=[(-46,151,67),(-20,174,69),(21,173,66),(51,154,60),(50,102,59),
      (27,65,66),(-18,73,68),(-46,104,68)]
 inside=[(-24,143,96),(-10,157,98),(15,155,96),(31,139,92),(28,103,92),
         (13,79,96),(-10,86,97),(-24,108,97)]
 seat=[(x*1.07,129+(y-129)*1.09,z-4) for x,y,z in out]
 skin([(x,y,z-15) for x,y,z in seat]+seat,8,2,1.75,1,2)
 shoulder=[tuple(line(p,q,.07)+V((0,0,.8))) for p,q in zip(out,inside)]
 skin([(x,y,z-10) for x,y,z in out]+out+shoulder+inside,8,0,.84,0,2)
 seam(shoulder,1.1,3,True);seam(inside,.71,6,True)
 skin([(x,y,z-4) for x,y,z in inside]+[(x*.98,123+.98*(y-123),z+.61) for x,y,z in inside],8,1,.37)
 for k in (0,1,6,7):
  l=(k+1)%8
  quad=[V(shoulder[k]),V(shoulder[l]),V(inside[l]),V(inside[k])]
  pivot=sum(quad,V((0,0,0)))*.25
  plane=[line(v,pivot,.05)+V((-.48,.16,.56)) for v in quad]
  slice3(plane,2.4,1,.31)
 for j in (0,1,2,4,5,6,7):cord([shoulder[j],inside[j]],.6,6)
 for i in (-1,1):
  with frame(i*36,124 if i<0 else 121,83 if i<0 else 82,yaw=i*52):
   disk(0,0,-1.95,6.1,7,2,16,.48)
   disk(0,0,1.6,4.36,1.8,3,12,.32)
   bolt(0,0,2.1,3.54)
# Independent short wing bridges distal sling to the forearm blade.
for side in (-1,1):
 with frame(0,-2 if side<0 else -8,1,mirror=side,yaw=side*(27 if side<0 else 58)):
  wing=[(-23,83),(-3,101),(24,86),(25,56),(5,39),(-23,50)]
  slab(wing,65,21,2,1.9);slab([(x*.92,69+(y-69)*.92) for x,y in wing],76,7,1,1.4)
  seam([(x*.92,69+(y-69)*.92,79.18) for x,y in wing],.77,3,True)
  bolt(6,72,80,3.8)
with frame(yaw=107):
 faced([(72,13,65,6,-10),(40,32,72,17,5),(-34,28,68,16,2),(-81,19,58,8,2)],2,10,.88,1,False)
 faced([(57,11,71,3,-4),(39,22,76,9,3),(-65,16,64,7,0),(-77,12,60,6,1)],1,8,.64,0,True,.54)

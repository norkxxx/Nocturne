# Orthographic inspection frames. Geometry and texture data come exclusively from the game binary.
if macro:
 width=.624
 for side in (-1,1):
  # Both arms seen from the wearer, knuckle plates towards the camera.
  pose=rz(180+side*17)@ry(-side*24)@rx(7)
  wrist=V((side*136,8,0))
  for label in ('cuff','brace'):
   place(label,wrist+pose@V((0,144,0)),pose,(-side,1,1))
  hand(wrist,pose,-side,.46 if side==1 else 1.16)
else:
 width=2.50
 def tile(i,parts=None):
  centre=V((500*(i%4-1.5),500*(2-i//4),0))
  old=set(scene.objects)
  if i==12 or i==13:
   upper=i==12
   place('jacket' if upper else 'waist',(0,0,0),ry(-21))
   for side in [-1,1]:
    for tag,x,y,angle in ([('sleeve',225,-12,12),('cuff',296,-259,10)] if upper else [('thigh',113,-219,8),('shin',173,-605,7)]):
     place(tag,ry(-21)@V((side*x,y,0)),ry(-21)@rz(side*angle)@ry(side*17),(side,1,1))
    if upper:hand(ry(-21)@V((319*side,-389,46)),ry(-21)@ry(side*47),side)
    else:place('boot',ry(-21)@V((203*side,-867,0)),ry(-21+side*15))
  elif i==14:
   hand(V((-58,37,0)),ry(-19)@rz(-8),1,.7)
   hand(V((60,15,0)),ry(168)@rz(-8),-1,1.16)
  else:
   for label,offset,angle,tilt in parts:place(label,ry(angle)@rx(tilt)@V(offset),ry(angle)@rx(tilt))
  bpy.context.view_layer.update()
  objects=[o for o in scene.objects if o not in old]
  world=[o.matrix_world@v.co for o in objects for v in o.data.vertices]
  lo,hi=[V(tuple(op(co[k] for co in world) for k in range(3))) for op in (min,max)]
  factor=.423/max((hi-lo).x,(hi-lo).y)
  for o in objects:
   o.location=centre*.001+(o.location-(hi+lo)*.5)*factor
   o.scale*=factor
 items=['helmet','helmet','quad','chest','rig','pack','pauldron','brace','tasset','greave','hip','hip','jacket','waist','glove','boot','hard','soft','hard','hard']
 for i,label in enumerate(items):
  angle=[-23,-26,-29,-24,-23,27,-24,-24,-28,-26,-21,156,0,0,0,-38,-26,24,-15,-15][i]
  tilt=[7,5,16,10,8,7,9,7,11,7,8,7,0,0,0,11,5,5,5,5][i]
  pieces=[(label,(0,0,0),angle,tilt)]
  if i==1:pieces.append(('quad',(0,40,133),angle,tilt))
  if i>=18:
   kind='scuff' if i==18 else 'impact'
   for x,y in [(-47,71),(28,15),(-20,-47)]:pieces.append((kind,(x,y,20.38),angle,tilt))
  tile(i,pieces)

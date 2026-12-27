# The studio and the game articulate the same palm and phalanx mesh buffers.
def rz(v):return rot(v,'Z').to_3x3()
def rx(v):return rot(v,'X').to_3x3()
def ry(v):return rot(v).to_3x3()
def place(label,at,basis,scale=(1,1,1)):
 o=bpy.data.objects.new(label,data[label]);bpy.context.collection.objects.link(o)
 o.location=V(at)*.001
 flip=(-1 if basis.determinant()<0 else 1)
 o.rotation_euler=(basis@M.Diagonal((flip,1.,1.))).to_euler()
 o.scale=(flip*scale[0],scale[1],scale[2])
 return o
def hand(at,basis,side=1,curl=1):
 mirror=basis@M.Diagonal((side,1.,1.))
 place('glove',at,mirror)
 for i,(tag,lengths,start,spread) in enumerate([
     (('proximal','middle','tip'),(38,25,23),(-34,-86,0),-5),
     (('proximal','middle','tip'),(43,28,25),(-11.5,-90,0),-1.3),
     (('proximal','middle','tip'),(40,26,23),(11.5,-87,-1),2.6),
     (('proximal','middle','tip'),(33,22,20),(34,-81,-3),7.8),
     (('thumbbase','thumbmid','thumbtip'),(36,31,28),(-33,-28,-5),-45)
    ]):
  anchor=V(at)+mirror@V(start)
  orient=mirror@rz(spread)
  if i==4:orient=orient@ry(-19)
  for j,label in enumerate(tag):
   if i==4:
    orient=orient@rz((0,18,13)[j])@rx((12,9,5)[j]*curl)
   else:
    # Each joint closes independently along the natural sweep of a relaxed hand.
    flex=[(2,27,19),(6,31,21),(11,32,23),(16,36,23)][i]
    orient=orient@rx(flex[j]*curl)@rz(([0,.8,2.1] if i<2 else [0,-1.7,-2.5])[j])
   width=[1,1,.96,.89,1][i]
   place(label,anchor,orient,(width,lengths[j]/((36,31,28) if i==4 else (39,25,23))[j],width))
   anchor+=orient@V((0,-lengths[j],0))

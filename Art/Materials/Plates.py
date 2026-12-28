"""One small part of the existing carbon insert tile, in 4K source texels.
Read by the geometry exporter, LOD test and surface generator. Bottom-left origin.
The unused border protects the printed face even in the 512 atlas."""
def bounds(key):
 if type(key)==int:
  assert 1<=key<=5
  return (128+key*158-158,512,128+key*158-22,594)
 i=('chest','optic','dome','pack').index(key)
 x=122+(i%2)*410
 y=633+142*(i//2)
 return x,y,x+370,y+116

def refit(name,vertices,triangles):
 """Restore the perimeter of each print after LOD edge collapse.
 Match by local position to ignore normal splits. Do not move any physical points.
 """
 import numpy as np
 labels={'helmet':('dome',),'pack':('pack',),'quad':('optic',),
         'chest':('chest',),'rig':(1,2,3,4,5)}
 if name not in labels:return
 uv=vertices[:,6:]
 printed=(uv[:,0]>=.5)&(uv[:,0]<.75)&(uv[:,1]>3.48/4)
 faces=triangles[printed[triangles].all(1)]
 for key in labels[name]:
  rect=(np.array(bounds(key)).reshape(2,2)+[2048,3072])/4096.
  xy=uv[faces[:,0]]
  selected=((xy>=rect[0]-.0005)&(xy<=rect[1]+.0005)).all(1)
  corners=faces[selected].ravel()
  assert len(corners)>0,(name,key)
  p=np.unique(vertices[corners,:3],axis=0,return_inverse=True)[1].reshape(-1,3)
  edges=np.sort(p[:,[0,1,1,2,2,0]].reshape(-1,2),axis=1)
  e,n=np.unique(edges,axis=0,return_counts=True)
  boundary=np.unique(corners[np.isin(p.ravel(),e[n==1])])
  size=rect[1]-rect[0]
  q=(uv[boundary]-rect[0])/size
  # Restore corners first. The other boundary coordinates project to the
  # closest side while keeping their longitudinal spacing.
  near=np.minimum(q,1-q)
  border=(near<=near.min(1,keepdims=True))|(near<.008)
  uv[boundary]=rect[0]+size*np.where(border,np.rint(q),q)
  a,b,c=uv[corners].astype('d').reshape(-1,3,2).transpose(1,0,2)
  det=(b[:,0]-a[:,0])*(c[:,1]-a[:,1])-(c[:,0]-a[:,0])*(b[:,1]-a[:,1])
  assert det.min()>0 and abs(det.sum()/(2*size.prod())-1)<1.e-4,(key,det.min(),det.sum()/(2*size.prod()))

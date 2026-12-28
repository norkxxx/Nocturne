"""Lustre mesh, UV, pressure and atlas tests. Run from source with Python 3 and NumPy."""
from pathlib import Path
import numpy as np
from contour import readfiles, GUIDE, ROOT
d,o,p=readfiles(GUIDE/'suit.stage')
maps=[np.fromfile(ROOT/'Assets'/f'noc-{key}.tga',dtype='uint8',offset=18).reshape(4096,4096,4) for key in ('albedo','normal','finish')]
def tile(buf,k):
 y,x=divmod(k,4)
 return buf[y*1024:y*1024+1024,x*1024:x*1024+1024,:]
def get(name,k):
 pts,f,uv=d[name]
 masks=(uv*4).astype(int)@[1,4]
 pick=masks==k
 assert pick.any()
 return pts[pick],f[pick[f].all(1)],(uv[pick]*4)%1
glass,_,uv=get('helmet',8)
assert len(glass)>1200
assert np.max(abs((uv-.5)*[111,88]+[38,5]-np.c_[abs(glass[:,0]),glass[:,1]]))<.001
assert (glass[:,0]>0).sum()==(glass[:,0]<0).sum()
print('Visor UV continuity and left/right optical surface counts verified.')
lens,t,uv=get('quad',9)
for i in [-3,-1,1,3]:
 yaw=i*np.pi/180*7
 mask=abs(lens[:,0]-(27*i+np.sign(i)*18.8+34*np.sin(yaw)))<18
 assert np.sum(mask)>=353
 q=uv[mask]
 assert np.all(np.ptp(q,axis=0)>.74)
 z=lens[mask]@[np.sin(yaw),0,np.cos(yaw)]
 assert 1.91<np.ptp(z)<1.95
print('Four Q4 lens crowns, depth 1.93 mm. All four cover the optical tile.')
for label,k in [('sleeve',10),('thigh',11)]:
 bb=(ROOT/'Art'/'Materials'/(label+'.relief')).read_bytes()
 n,m=np.frombuffer(bb,'<u4',2)
 field=np.frombuffer(bb,'<f4',offset=8).reshape(m,n)
 assert np.isfinite(field).all() and -1<=field.min()<-.5 and .5<field.max()<=1
 s,faces,uv=get(label,k)
 assert len(faces)==2*n*(m-1)
 idx=(uv-.11)/.78*[n,m-1]
 assert abs(idx-np.rint(idx)).max()<.001
 # Check every sampled pole in the client against the expected texture response.
 u=np.rint((.11+.78*np.arange(n)/n)*1024-.5).astype(int)
 v=np.rint((.89-.78*np.arange(m)/(m-1))*1024-.5).astype(int)
 for array,channel in ((maps[0],2),(maps[2],3)):
  values=tile(array,k)[v[:,None],u,channel]
  high=values[field>.55].mean()
  low=values[field<-.55].mean()
  assert high-low>6,(label,channel,low,high)
  print(f'{label} relief part {n} x {m}, {"red" if channel==2 else "smoothness"} average trough {low:.2f} / crest {high:.2f}')
for k in (0,1,3,6,8,9):
 alpha=tile(maps[2],k)[:,:,3]
 assert alpha.min()>0 and alpha.max()>=95
print('Shell, hardware and lens finish channels present.')

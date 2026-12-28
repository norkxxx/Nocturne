"""Surface continuity and coating tests for NOCTURNE 0.4.0 Bias."""
from lustre import get,d,tile,maps,np
def cap(label):
 p,t,uv=get(label,12)
 assert len(t)==3*132*33*2
 grid=np.round(uv,5)
 _,counts=np.unique(grid,axis=0,return_counts=True)
 assert len(counts)==133*34 and min(counts)>=3
 tri=d[label][2][t]
 a,b,c=np.moveaxis(tri,1,0)
 det=(b-a)[:,0]*(c-a)[:,1]-(b-a)[:,1]*(c-a)[:,0]
 assert np.all(abs(det)>1e-8)
 return p,uv
p,u=cap('pauldron')
q,v=cap('plaincap')
assert np.array_equal(p,q) and np.array_equal(u,v)
finish=tile(maps[2],12)
size=finish.shape[0]
y,x=np.indices((size,size))
turn=((x+.5)/size-.5)*12/.78
f=(.89-(y+.5)/size)/.78
domain=(f>.16)&(f<.87)&(abs(turn)<5)
rim=domain&(finish[:,:,2]>145)
field=domain&(finish[:,:,2]<64)
assert 0.01<rim.sum()/domain.sum()<.1
for i in [2,3]:
 a=finish[:,:,i][rim].mean()
 b=finish[:,:,i][field].mean()
 assert a-b>50,(a,b)
 print(f'Pauldron {"metallic" if i==2 else "smoothness"}, mean along ridge {a:.1f}, field {b:.1f}')
print('Three cap UV grids per shoulder, no degenerate UVs. Opposite arms use the same coating.')

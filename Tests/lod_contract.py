"""Static offline checks of the exported LOD files and projected silhouette.
No Unity or .NET compilation. Distance arithmetic is an independent simulation."""
import re
from xml.etree import ElementTree as ET
import numpy as np
from prism import root,read,poses,totals

client=root/'Client'
src=(client/'Geometry.cs').read_text()
plugin=(client/'Plugin.cs').read_text()
assert '"Extended range", false' in plugin and '"Scope zoom", true' in plugin
assert 'squared/(zoom*zoom)' in src and 'zoom=app.ThroughOptic(target);' in plugin
assert 'new Mesh[4]' in (client/'HandMesh.cs').read_text()
for csproj in [client/'Nocturne.csproj',root/'OutfitTests/OutfitTests.csproj']:
 files={x.attrib['LogicalName']:(csproj.parent/x.attrib['Include']).resolve() for x in ET.parse(csproj).iter('EmbeddedResource') if x.attrib['LogicalName'].startswith('Nocturne.L')}
 assert len(files)==16
 for i in range(4):
  f=files[f'Nocturne.L{i}.contact']
  assert f.is_file() and f==root/'Assets'/'Distance'/f'contact{i}.nca'
 for i in [1,2,3]:
  for key in ['mesh','albedo','finish','normal']:
   f=files[f'Nocturne.L{i}.{key}']
   expected='nocturne.'+['geo','mid','lod','horizon'][i] if key=='mesh' else f'Distance/{i}/noc-{key}.tga'
   assert f.is_file() and f==root/'Assets'/expected
print('32 resource bindings verified')
thresholds=[]
for name,condition in [('near','>=1'),('mid','>=2'),('far','==3')]:
 field=re.search(r'int '+name+r' = extended .+?;',src)[0]
 assert field.count('current'+condition)==2
 thresholds.append([int(x) for x in re.findall(r'[?:] (\d+)',field)])
assert thresholds==[[24,30,20,25],[66,78,50,60],[156,180,130,150]]
checks=0
for extended,start,back in [(False,[25,60,150],[20,50,130]),(True,[30,78,180],[24,66,156])]:
 def step(k,d,z):
  return max([0]+[i+1 for i,t in enumerate(thresholds) if d*d/(z*z)>=t[(0 if extended else 2)+(k<=i)]**2])
 for z in [1,1.5,2,3,4,6,8,12,16,24,40]:
  for k in range(4):
   for j in range(3001):
    d=j*z/10
    expected=sum(j>=(back[i] if k>i else start[i])*10 for i in range(3))
    assert step(k,d,z)==expected
    checks+=1
  for i,s in enumerate(start):
   state=i
   seq=([s-.1,s+.1]*10+[back[i]+.1,back[i]-.1])
   states=[]
   for d in seq:
    state=step(state,d*z,z)
    states.append(state)
   assert states==[i]+[i+1]*20+[i]
 assert step(0,80,4)==0
print(checks,'simulated distance decisions match both profiles')
labels=re.search(r'string\[\] labels = \{ (.*?) \}',src)[1].replace('"','').split(', ')
bodies=re.search(r'string\[\] bodies="(.*?)"',src)[1].split()
axes=np.arange(0,2*np.pi,np.pi/12)
directions=np.vstack((np.cos(axes),np.zeros(len(axes)),np.sin(axes))).T
def boundary(m):
 # Convex support in 24 azimuths and at both poles for each individual attachment.
 rays=np.vstack([directions,[0,1,0],[0,-1,0]]).astype('f')
 stats=[]
 for name in bodies:
  v,tri=m[name]
  xyz=v[np.unique(tri),:3]
  stats.append((xyz@rays.T).max(0))
 return np.array(stats)*1000
for k in range(4):
 m=read(k)
 assert list(m)==(labels if k==0 else bodies)
 assert all(np.allclose(np.sum(v[:,3:6]**2,axis=1),1,atol=.048) for v,_ in m.values())
 hand=sum(len(m[key][0])*(4 if key in ['proximal','middle','tip'] else 1) for key in bodies[-7:])
 assert hand<65535 and len(poses)==58
 v,t=totals(m)
 assert (v,t)==[(2189874,2485852),(1432467,1242926),(950206,621464),(636742,310732)][k]
 print(f'LOD{k} / one glove {hand:,}v / four actors {t*4:,}t')
 b=boundary(m)
 if k==0:baseline=b
 else:
  delta=np.abs(b-baseline)
  print(f'Component silhouette vs L0 in mm, P95 {np.percentile(delta,95):.2f}, max {delta.max():.2f} on {bodies[np.argmax(delta.max(1))]}')
  assert delta.max()<[0,5,15,20][k]

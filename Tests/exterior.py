"""Validate printed surfaces on the actual exported meshes at every distance."""
from pathlib import Path
import numpy as np
import sys
from prism import a, read
sys.path.insert(0,str(Path(__file__).resolve().parents[1]/'Art'/'Materials'))
from Plates import bounds

expected={'helmet':['dome'],'quad':['optic'],'rig':list(range(1,6)),
          'chest':['chest'],'pack':['pack']}
for k in range(4):
    n=4096>>k
    folder=a/'Distance'/str(k) if k else a
    color,finish=[np.memmap(folder/('noc-'+name+'.tga'),'u1','r',offset=18,shape=(n,n,4)) for name in ('albedo','finish')]
    ids=set()
    deviation=0.
    covered_area=[]
    min_range=255
    for part,(v,t) in read(k).items():
        xy=v[:,6:]*4.
        mask=(xy[:,0]>=2)&(xy[:,0]<3)&(xy[:,1]>3.48)
        if not mask.any():continue
        assert part in expected,(part,k)
        marked=t[mask[t].any(1)]
        assert mask[marked].all(),(part,k,'mixed materials')
        uv=(xy%1)*1024.
        covered=np.zeros(len(marked),dtype=bool)
        for key in expected[part]:
            box=np.array(bounds(key)).reshape(2,2)
            inside=((uv>=box[0]-1.2)&(uv<=box[1]+1.2)).all(1)
            use=inside[marked].all(1)
            assert use.any() and not np.any(covered & use),(key,k)
            covered |= use
            q=uv[marked[use]]
            lo=q.min((0,1));hi=q.max((0,1))
            delta=np.max(abs(np.stack([lo,hi])-box))
            u,w=q[:,1]-q[:,0],q[:,2]-q[:,0]
            orient=u[:,0]*w[:,1]-u[:,1]*w[:,0]
            (x0,y0),(x1,y1)=((box+[2048,3072])>>k)
            sl=np.s_[y0+1:y1-1,x0+1:x1-1,2]
            contrast=np.ptp(color[sl]);metal=finish[sl].max()
            assert delta<=.01 and orient.min()>0,(k,key,'folds or UV shift')
            area=float(orient.sum())/(2*np.prod(box[1]-box[0]))
            assert abs(1-area)<1e-4,(k,key,'print clipped',area)
            assert contrast>90 and metal==0,(k,key,contrast,metal)
            deviation=max(delta,deviation)
            covered_area.append(area)
            min_range=min(min_range,int(contrast))
            ids.add(key)
        assert covered.all(),(part,k,'unmapped print')
    assert len(ids)==9
    print(f'LOD{k} / {len(ids)} non-metallic labels, consistent UV orientation, max shift {deviation:.3f} source px, min area {min(covered_area):.2%}, min red range {min_range}/255')

"""Lay out actual client geometry, not an inventory screenshot.
Run with: python3 Art/InventoryStage.py sheet.stage patrol.stage inventory.stage
"""
import sys
from pathlib import Path
from math import sin,cos,radians
import struct
def load(path):
    for line in Path(path).read_text().splitlines()[2:]:
        key,*xf=line.split()
        yield key,list(map(float,xf))
def buffers():
    result={}
    with open('Assets/nocturne.geo','rb') as src:
        magic,n=struct.unpack('<II',src.read(8))
        for _ in range(n):
            key,v,t=struct.unpack('<12sII',src.read(20))
            result[key.rstrip(b'\0').decode()]=[a[:3] for a in struct.iter_unpack('<8f',src.read(v*32))]
            src.seek(4*t,1)
    return result
geo=buffers()
groups=[[] for i in range(20)]
for key,xf in load(sys.argv[1]):
    index=int((xf[3]+1)*2)+4*int((1.25-xf[7])*2)
    if index==12 and key not in ('jacket','sleeve','cuff'):continue
    groups[index].append((key,xf))
groups[3]=[]
for index,(key,xf) in enumerate(load(sys.argv[2])):
    if index>=58:break
    if key in ('chest','pauldron','plaincap','hip'):
        if key=='hip':xf[7]+=.052
        groups[3].append((key,xf))
with open(sys.argv[3],'w') as dst:
    print('1536 1152 2 atlas\n1 0 0 0 0 1 0 0 0 0 1 4',file=dst)
    for i,group in enumerate([0,3,4,5,2,12,13,16,17,1,18,19]):
        objects=groups[group]
        points=[(a[0]*x+a[1]*y+a[2]*z+a[3],a[4]*x+a[5]*y+a[6]*z+a[7]) for key,a in objects for x,y,z in geo[key]]
        xx,yy=zip(*points)
        cx=(max(xx)+min(xx))*.5
        cy=(max(yy)+min(yy))*.5
        scale=.452/max(max(xx)-min(xx),max(yy)-min(yy))
        for label,m in objects:
            a=[v*scale for v in m]
            a[3]+=(i%4-1.5)*.5-cx*scale
            a[7]+=(1-i//4)*.5-cy*scale
            print(label,*a,file=dst)

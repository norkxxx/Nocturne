"""Verify the model source against the client buffers, without executing embedded scripts."""
from pathlib import Path
import bpy,struct,hashlib
from array import array
root=Path(__file__).resolve().parent.parent
import sys
sys.path.insert(0,str(root/'Art'))
from ContactData import contact_fields
shade=contact_fields(root/'Assets',0)
scene=bpy.context.scene
assert scene.camera is not None
file=(root/'Assets'/'nocturne.geo').open('rb')
magic,n=struct.unpack('<II',file.read(8))
assert n==29
total=triangles=0
for _ in range(n):
    raw,nv,ni=struct.unpack('<12sII',file.read(20))
    key=raw.rstrip(b'\0').decode()
    m=bpy.data.meshes.get(key)
    assert m is not None,(key,list(bpy.data.meshes.keys())[:30])
    assert len(m.vertices)==nv and len(m.loops)==ni and len(m.polygons)*3==ni,key
    cavity=array('f',[0])*nv
    m.attributes['NOC_Cavity'].data.foreach_get('value',cavity)
    assert bytes(round(v*255) for v in cavity)==shade[key].tobytes(),key
    coords=array('f',[0])*(nv*3)
    m.vertices.foreach_get("co",coords)
    block=file.read(32*nv)
    for i,point in enumerate(struct.iter_unpack('<8f',block)):
        assert all(coords[i*3+k]==point[k] for k in range(3)),(key,i)
    ix=array('i',[0])*ni
    m.loops.foreach_get('vertex_index',ix)
    assert ix.tobytes()==file.read(4*ni),key
    total+=nv;triangles+=ni//3
for key in ('noc-normal.tga','noc-albedo.tga','noc-finish.tga'):
    img=next(i for i in bpy.data.images if key in i.name)
    assert img.packed_file and img.packed_file.data==(root/'Assets'/key).read_bytes(),key
assert not file.read()
print('Blender source /',n,'meshes,',total,'vertex positions and contacts,',triangles,'indexed triangles and all 3 packed material maps match the shipped client assets.')


"""Write the camera and exact instance transforms for the standalone studio renderer.
The renderer consumes the same vertex buffer and materials as the game.
"""
bpy.context.view_layer.update()
path=out.parent/(tag+'.stage')
with path.open('w') as stream:
 def write(*v):print(*v,file=stream)
 def xf(o):return [n for row in o.matrix_world for n in row][:12]
 write(scene.render.resolution_x,scene.render.resolution_y,cam.data.ortho_scale,tag)
 write(*xf(cam))
 for o in scene.objects:
  if o.type=='MESH' and not o.hide_render:
   k=next((k for k,m in data.items() if m==o.data),None)
   if k:write(k,*xf(o))
print('Camera and transforms:',path)

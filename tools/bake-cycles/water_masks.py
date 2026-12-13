"""Generate water-only coverage from the two keyed meshes, including foreground occluders."""
import bpy as b
import os
from pathlib import Path
root=Path(os.environ["MECH_OUT"])
for i in [10,11]:
    b.ops.wm.open_mainfile(filepath=str(next(root.glob(f"{i} *.blend"))))
    scene=b.context.scene
    scene.render.resolution_x=scene.render.resolution_y=320
    scene.cycles.samples=4
    scene.cycles.use_denoising=False
    scene.cycles.max_bounces=0
    scene.view_settings.view_transform='Standard'
    scene.view_settings.look='None'
    scene.render.film_transparent=True
    scene.render.image_settings.color_mode='RGBA'
    scene.render.filepath=str(root/'masks'/f'{i}_')
    for obj in scene.objects:
        if obj.type=='LIGHT':obj.hide_render=True
        if obj.type!='MESH':continue
        if obj.active_material.name=='Borosilicate':
            obj.hide_render=True
        elif obj.active_material.name!='Aquamarine':
            obj.is_holdout=True
        else:
            nodes=obj.active_material.node_tree
            em=nodes.nodes.new('ShaderNodeEmission')
            nodes.links.new(em.outputs[0],nodes.nodes['Material Output'].inputs['Surface'])
    b.ops.render.render(animation=True)

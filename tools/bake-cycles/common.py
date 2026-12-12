import os
# Shared Blender (Cycles) setup for the Sentinel real-3D drafts: the sidebar camera, studio HDRI, key light,
# a shadow catcher on the panel and physically based materials. Three.js coordinates (y up) are converted to
# Blender (z up) with T(x, y, z) -> (x, -z, y).
import bpy, math, bmesh
from mathutils import Vector, Matrix

P = 0.24
def T(x, y, z): return Vector((x, -z, y))

def reset(samples=96, res=(760, 2160)):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    sc = bpy.context.scene
    sc.render.engine = 'CYCLES'; sc.cycles.device = 'CPU'; sc.cycles.samples = samples
    sc.cycles.use_denoising = True
    try: sc.cycles.denoiser = 'OPENIMAGEDENOISE'
    except Exception: pass
    sc.render.resolution_x, sc.render.resolution_y = res; sc.render.resolution_percentage = 100
    sc.render.pixel_aspect_x = 1.0295; sc.render.pixel_aspect_y = 1.0
    sc.render.film_transparent = True
    sc.view_settings.view_transform = 'Khronos PBR Neutral'
    sc.cycles.max_bounces = 8; sc.cycles.glossy_bounces = 6; sc.cycles.transmission_bounces = 8; sc.cycles.caustics_reflective = True; sc.cycles.caustics_refractive = True
    # camera exactly as the sidebar's orthographic camera
    cam = bpy.data.objects.new('cam', bpy.data.cameras.new('cam')); sc.collection.objects.link(cam); sc.camera = cam
    cam.data.type = 'ORTHO'; cam.data.sensor_fit = 'VERTICAL'; cam.data.ortho_scale = 10.8 * math.cos(P)
    cam.location = T(0, 20 * math.sin(P), 20 * math.cos(P)); cam.rotation_euler = (math.pi / 2 - P, 0, 0)
    cam.data.clip_start = .1; cam.data.clip_end = 60
    # world: a photographed studio
    w = bpy.data.worlds.new('w'); sc.world = w; w.use_nodes = True; nt = w.node_tree; nt.nodes.clear()
    env = nt.nodes.new('ShaderNodeTexEnvironment'); env.image = bpy.data.images.load(os.environ.get('HDRI', os.path.join(os.path.dirname(os.path.abspath(__file__)), 'hdri', 'studio.exr')))
    mp = nt.nodes.new('ShaderNodeMapping'); tc = nt.nodes.new('ShaderNodeTexCoord'); mp.inputs['Rotation'].default_value = (0, 0, math.radians(200))
    bg = nt.nodes.new('ShaderNodeBackground'); bg.inputs['Strength'].default_value = .75; out = nt.nodes.new('ShaderNodeOutputWorld')
    nt.links.new(tc.outputs['Generated'], mp.inputs['Vector']); nt.links.new(mp.outputs['Vector'], env.inputs['Vector']); nt.links.new(env.outputs['Color'], bg.inputs['Color']); nt.links.new(bg.outputs['Background'], out.inputs['Surface'])
    # key light like the sidebar's (soft area light from the upper left front)
    kl = bpy.data.lights.new('key', 'AREA'); kl.energy = 900; kl.size = 3.5; ko = bpy.data.objects.new('key', kl); sc.collection.objects.link(ko)
    ko.visible_glossy = False; ko.visible_transmission = False; kl.energy = 650; ko.location = T(-2.2, 5, 11) * .6; ko.rotation_euler = (T(0, 2, 0) - ko.location).to_track_quat('-Z', 'Y').to_euler()
    rl = bpy.data.lights.new('rim', 'AREA'); rl.energy = 260; rl.size = 2; ro = bpy.data.objects.new('rim', rl); sc.collection.objects.link(ro)
    ro.visible_glossy = False; ro.location = T(1.5, 5, -5); ro.rotation_euler = (T(0, 2, 0) - ro.location).to_track_quat('-Z', 'Y').to_euler()
    # the panel as a shadow catcher (the real panel comes from the sidebar picture)
    bpy.ops.mesh.primitive_plane_add(size=1); pl = bpy.context.object; pl.scale = (4, 12, 1); pl.rotation_euler = (math.pi / 2, 0, 0); pl.location = T(0, 0, .06); pl.is_shadow_catcher = True
    return sc

def mat(name, col, metal=0.0, rough=0.3, **kw):
    m = bpy.data.materials.new(name); m.use_nodes = True; b = m.node_tree.nodes['Principled BSDF']
    b.inputs['Base Color'].default_value = (*col, 1); b.inputs['Metallic'].default_value = metal; b.inputs['Roughness'].default_value = rough
    for k, v in kw.items():
        if k in b.inputs: b.inputs[k].default_value = v
    return m
def scratched(m, amount=.08, scale=60):
    nt = m.node_tree; b = nt.nodes['Principled BSDF']; n = nt.nodes.new('ShaderNodeTexNoise'); n.inputs['Scale'].default_value = scale; n.inputs['Detail'].default_value = 12
    mr = nt.nodes.new('ShaderNodeMapRange'); r0 = b.inputs['Roughness'].default_value; mr.inputs['To Min'].default_value = max(0, r0 - amount); mr.inputs['To Max'].default_value = r0 + amount
    nt.links.new(n.outputs['Fac'], mr.inputs['Value']); nt.links.new(mr.outputs['Result'], b.inputs['Roughness']); return m
def glass(name='glass', ior=1.5, rough=0.0):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear()
    g = nt.nodes.new('ShaderNodeBsdfGlass'); g.inputs['IOR'].default_value = ior; g.inputs['Roughness'].default_value = rough; o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(g.outputs['BSDF'], o.inputs['Surface']); return m
def emis(name, col, k):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; nt.nodes.clear(); e = nt.nodes.new('ShaderNodeEmission'); e.inputs['Color'].default_value = (*col, 1); e.inputs['Strength'].default_value = k; o = nt.nodes.new('ShaderNodeOutputMaterial'); nt.links.new(e.outputs['Emission'], o.inputs['Surface']); return m
def imgmat(name, path, rough=.5, alpha=False):
    m = bpy.data.materials.new(name); m.use_nodes = True; nt = m.node_tree; b = nt.nodes['Principled BSDF']; t = nt.nodes.new('ShaderNodeTexImage'); t.image = bpy.data.images.load(path)
    nt.links.new(t.outputs['Color'], b.inputs['Base Color']); b.inputs['Roughness'].default_value = rough
    if alpha: nt.links.new(t.outputs['Alpha'], b.inputs['Alpha'])
    return m

def put(o, m=None, smooth=True):
    if m: o.data.materials.clear(); o.data.materials.append(m)
    if smooth and o.type == 'MESH':
        for p in o.data.polygons: p.use_smooth = True
    return o
def cyl(r, h, m, loc, rot=(0, 0, 0), verts=96, parent=None):
    bpy.ops.mesh.primitive_cylinder_add(radius=r, depth=h, vertices=verts, location=(0, 0, 0)); o = bpy.context.object; o.rotation_euler = rot; o.location = loc; put(o, m)
    bev = o.modifiers.new('b', 'BEVEL'); bev.width = min(r, h) * .12; bev.segments = 3; bev.limit_method = 'ANGLE'
    if parent: o.parent = parent
    return o
def torus(R, r, m, loc, rot=(0, 0, 0), parent=None, arc=None):
    bpy.ops.mesh.primitive_torus_add(major_radius=R, minor_radius=r, major_segments=160, minor_segments=24, location=(0, 0, 0)); o = bpy.context.object; o.rotation_euler = rot; o.location = loc; put(o, m)
    if parent: o.parent = parent
    return o
def cube(sx, sy, sz, m, loc, rot=(0, 0, 0), bevel=.01, parent=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0)); o = bpy.context.object; o.scale = (sx, sy, sz); o.rotation_euler = rot; o.location = loc; put(o, m, smooth=False)
    if bevel: b = o.modifiers.new('b', 'BEVEL'); b.width = bevel; b.segments = 3
    if parent: o.parent = parent
    return o
def empty(loc, rot=(0, 0, 0), parent=None):
    o = bpy.data.objects.new('e', None); bpy.context.scene.collection.objects.link(o); o.location = loc; o.rotation_euler = rot
    if parent: o.parent = parent
    return o
def render(path, border=(12 / 380, 368 / 380, 1 - 352 / 1080, 1 - 52 / 1080)):
    sc = bpy.context.scene; sc.render.use_border = True; sc.render.use_crop_to_border = False
    sc.render.border_min_x, sc.render.border_max_x, sc.render.border_min_y, sc.render.border_max_y = border
    sc.render.filepath = path; sc.render.image_settings.file_format = 'PNG'; sc.render.image_settings.color_mode = 'RGBA'
    bpy.ops.render.render(write_still=True)

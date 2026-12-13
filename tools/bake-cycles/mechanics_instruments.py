import bpy as b
import os
from math import *
from mathutils import Vector as V
from pathlib import Path

root = Path(os.environ['MECH_OUT']).resolve()
out = root
source = Path.cwd() / 'tools' / 'bake-cycles' / 'mechanics.py'
g = {'__file__': str(source)}
os.environ['MECH_OUT'] = str(root)
os.environ.setdefault('SIZE', '256')
os.environ.setdefault('SPP', '10')
exec(compile(source.read_text(encoding='utf-8').rsplit('main()', 1)[0], str(source), 'exec'), g)
data = []
def tube(points, radius, material, name):
    curve=b.data.curves.new(name,'CURVE')
    curve.dimensions='3D';curve.resolution_u=16;curve.bevel_depth=radius;curve.bevel_resolution=4
    spline=curve.splines.new('BEZIER');spline.bezier_points.add(len(points)-1)
    for p,co in zip(spline.bezier_points,points):
        p.co=co;p.handle_left_type='AUTO';p.handle_right_type='AUTO'
    ob=b.data.objects.new(name,curve);sc.collection.objects.link(ob);curve.materials.append(material)
    return ob
def label(s,loc,size,m):
    b.ops.object.text_add(location=loc,rotation=(pi/2,0,0))
    ob=b.context.object;ob.data.body=s;ob.data.size=size;ob.data.align_x='CENTER';ob.data.extrude=.001
    return finish(m,None)
def fluid(name):
    m=mat(name,(.035,.22,.65),.08,.16)
    p=m.node_tree.nodes.get('Principled BSDF')
    p.inputs['Coat Weight'].default_value=.55;p.inputs['IOR'].default_value=1.333
    return m
def progress():
    for f,(load,phase) in enumerate(data):
        yield f,load,phase
def pump():
    view(5.78,1.8,2.1,-.16)
    base(-1.71,4.3,1.57,black)
    box((0,.24,-.1),(3.52,.83,2.45),blue,bev=.24)
    box((0,-.24,-.1),(3.4,.16,2.30),black,bev=.22)
    oil=fluid('Hydraulic fluid')
    glass=crystal()
    nt=glass.node_tree
    mix=next(n for n in nt.nodes if n.type=='MIX_SHADER')
    nt.links.remove(mix.inputs[0].links[0]);mix.inputs[0].default_value=.13
    for x in [-2.04,2.04]:
        direction=copysign(1,x)
        cyl((x,.06,-.08),.338,.74,gold,axis='x',n=12)
        cyl((x+.37*direction,.06,-.08),.21,.15,steel,axis='x')
        tube([(x+.4*direction,.06,-.08),(x+.53*direction,.02,-.1),(x+.57*direction,-.12,-.37),(x+.57*direction,-.22,-1.4)],.115,glass,'Sight line')
        tube([(x+.4*direction,.06,-.08),(x+.53*direction,.02,-.1),(x+.57*direction,-.12,-.37),(x+.57*direction,-.22,-1.4)],.089,oil,'Moving coolant')
        cyl((x+.57*direction,-.22,-1.41),.17,.21,iron,axis='z',n=12)
    for x in [-.735,.735]:
        side=copysign(1,x)
        rotor=group('Drive gear' if side<0 else 'Follower gear',(x,-.51,-.1))
        gear(rotor,.735,12,steel if side>0 else gold)
        cyl((0,0,0),.628,.316,iron if side>0 else gold,rotor)
        for f,k,a in progress():
            rotor.rotation_euler.y = side*a + (pi/12 if side>0 else 0)
            key(rotor,f)
        for j in range(6):
            marker=ball((0,0,0),.029,oil,n=16)
            for f,k,a in progress():
                t=side*a+j*tau/6+.17
                marker.location=(x+.875*cos(t),-.737,-.1+.875*sin(t));key(marker,f,'location')
    cover=mat('Polished polycarbonate',(.9,.98,1),0,.045)
    p=cover.node_tree.nodes.get('Principled BSDF')
    p.inputs['Transmission Weight'].default_value=1
    p.inputs['IOR'].default_value=1.49
    obj=box((0,-.792,-.1),(3.32,.05,2.15),cover,bev=.021)
    obj.name='Transparent machined inspection window'
    for x in [-1.53,1.53]:
        for z in [-.99,.79]:
            cyl((x,-.858,z),.091,.095,steel,n=8)
    box((0,-.81,1.18),(1.88,.075,.245),black)
    label('GEAR PUMP',(0,-.854,1.11),.13,ivory)
def governor():
    view(4.92,2.65,2.38,.18)
    base(-1.73,3.4,1.65,green)
    cyl((0,0,-1.33),.52,.65,black,axis='z')
    cyl((0,0,-1.01),.46,.12,gold,axis='z')
    cyl((0,0,.15),.105,2.6,steel,axis='z')
    rotor=group('Rotating spindle',(0,0,0))
    cyl((0,0,1.35),.24,.15,gold,rotor,'z')
    cyl((0,0,1.51),.12,.24,steel,rotor,'z')
    collar=group('Sliding collar',(0,0,0),rotor)
    cyl((0,0,0),.287,.31,iron,collar,'z')
    for z in [-.15,.15]:ring((0,0,z),.269,.033,gold,collar,'z')
    links=[]
    for side in [-1,1]:
        joint=group('Pivot',(side*.16,0,1.26),rotor)
        rod((0,0,0),(0,0,-1.36),.071,gold,joint)
        ball((0,0,-1.36),.326,steel,joint,n=48)
        lower=group('Link to sliding collar',(0,0,0),rotor)
        rod((0,0,0),(0,0,1),.059,steel,lower)
        links.append((side,joint,lower))
    for f,k,a in progress():
        angle=radians(20+43*k)
        spread=.16+1.36*sin(angle); z=1.26-1.36*cos(angle)
        collar_z=z-sqrt(max(.01,1.36**2-(spread-.22)**2))
        collar.location.z=collar_z;key(collar,f,'location')
        rotor.rotation_euler.z=a;key(rotor,f)
        for side,joint,link in links:
            joint.rotation_euler.y=-side*angle;key(joint,f)
            v=V((side*(spread-.22),0,z-collar_z))
            link.location=(side*.22,0,collar_z);link.rotation_euler=v.to_track_quat('Z','Y').to_euler();link.scale.z=v.length
            for prop in ('location','rotation_euler','scale'):key(link,f,prop)
    box((0,-.695,-1.515),(1.65,.08,.255),iron)
    label('CENTRIFUGAL',(0,-.741,-1.557),.116,ivory)
def shell(pos,profile,material,name):
    n=96
    verts=[(r*cos(tau*i/n),r*sin(tau*i/n),z) for r,z in profile for i in range(n)]
    faces=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(profile)-1) for i in range(n)]
    mesh=b.data.meshes.new(name);mesh.from_pydata(verts,[],faces);mesh.update()
    obj=b.data.objects.new(name,mesh);sc.collection.objects.link(obj);obj.location=pos;mesh.materials.append(material)
    for face in mesh.polygons:face.use_smooth=True
    return obj
def evaporator():
    view(5.9,2.8,3.3,.05)
    base(-2.0,4.15,1.7,black)
    glass=crystal(); liquid=fluid('Water inside the evaporating flask')
    nt=glass.node_tree
    mix=next(n for n in nt.nodes if n.type=='MIX_SHADER')
    strength=nt.nodes.new('ShaderNodeMath');strength.operation='MULTIPLY';strength.inputs[1].default_value=.33
    source=mix.inputs[0].links[0].from_socket
    nt.links.new(source,strength.inputs[0]);nt.links.new(strength.outputs[0],mix.inputs[0])
    coolant=mat('Fixed condenser coolant',(.019,.23,.29),.25,.16)
    # Lift stand, drive and vertical condenser.
    rod((-1.35,.25,-1.82),(-1.35,.25,1.57),.13,steel)
    box((-1.34,.25,.66),(.77,.72,.84),blue,bev=.09)
    box((-1.34,-.126,.69),(.46,.062,.25),black)
    label('rpm',(-1.34,-.16,.65),.14,ivory)
    a=V((.63,-.33,-.69)).normalized(); motor=V((-.9,-.19,.83))
    middle=motor+a*1.93
    rod(motor,motor+a*.38,.27,iron)
    rod(motor+a*.12,middle-a*.70,.21,glass)
    rod(motor+a*.36,motor+a*.57,.281,gold)
    sphere=ball(middle,.91,glass,n=72)
    stem=group('Rotating evaporation flask',middle);stem.rotation_euler=a.to_track_quat('Z','Y').to_euler()
    chuck=group('Rotation about flask axis',(0,0,0),stem)
    for z in [-1.09,-1.23]:
        ring((0,0,z),.22,.021,steel,chuck,'z')
    for j in range(3):
        q=tau*j/3
        box((.216*cos(q),.216*sin(q),-1.09),(.041,.041,.115),black,chuck,.009)
    tube([(-1.23,.04,1.12),(-1.48,.1,1.42),(-1.87,.12,1.63),(-1.87,.12,2.08)],.13,glass,'Vapour path')
    cyl((-1.87,.12,1.67),.36,1.53,glass,axis='z')
    for z in [.91,2.43]:
        ring((-1.87,.12,z),.316,.058,steel,axis='z')
    for j in range(31):
        q=j*tau/5
        if j==0:points=[]
        points.append((-1.87+.22*cos(q),.12+.22*sin(q),1.02+j*.043))
    tube(points,.035,coolant,'Condenser coil')
    ball((-1.87,.11,-.12),.53,glass)
    rod((-1.87,.11,.33),(-1.87,.11,.92),.13,glass)
    # Open heating bath with a window rim.
    center=(middle.x,middle.y+.11,-1.62)
    shell(center,[(.01,-.25),(1.17,-.25),(1.22,-.13),(1.22,.19),(1.13,.19),(1.12,-.12),(.01,-.12)],blue,'Bath housing')
    ring((center[0],center[1],-1.43),1.178,.046,steel,axis='z')
    # The water surface stays roughly horizontal while the glass rotates.
    level=-.15; radius=.875; n=64
    q=acos(-level/radius)
    prof=[(radius*sin(t),-radius*cos(t)) for t in [.003+(q-.003)*i/22 for i in range(23)]]
    prof += [(prof[-1][0]*(1-i/15),level) for i in range(1,16)]
    fill=shell(middle,prof,liquid,'Water and free surface')
    mesh=fill.data
    default=[v.co.copy() for v in mesh.vertices]
    fill.shape_key_add(name='Horizontal surface')
    for f,k,ang in progress():
        chuck.rotation_euler.z=ang;key(chuck,f)
        shape=fill.shape_key_add(name=f'Wave {f+1:02}')
        for i in range(17*n,len(default)):
            x,y,z=default[i];r=hypot(x,y);weight=min(1,max(0,(i//n-17)/5))
            shape.data[i].co.z=z+weight*(.028+.077*k)*sin(3.6*x+4.4*y-ang*2)*max(.07,1-(r/.88)**2)
        for fr,v in [(f,0),(f+1,1),(f+2,0)]:
            shape.value=v;shape.keyframe_insert('value',frame=fr)
models=[('Zahnradpumpe',pump),('Fliehkraftregler',governor),('Rotationsverdampfer',evaporator)]
(root/'frames').mkdir(exist_ok=True)
for idx in map(int,os.environ.get('MODELS','012')):
    g['setup'](15)
    for name in ('sc','steel','black','gold','iron','blue','ivory','green','view','group','finish','box','cyl','ring','rod','key','base','gear','ball','crystal','mat'):
        globals()[name]=g[name]
    name,model=models[idx]
    count = 32 if idx == 1 else 48
    levels = 7 if idx == 1 else 1
    turn = 1/6 if idx == 0 else 1
    data = [(level/max(1,levels-1),tau*turn*f/count) for level in range(levels) for f in range(count)]
    model()
    sc.frame_end=len(data);sc.render.threads_mode='FIXED';sc.render.threads=int(os.getenv('RENDER_THREADS','6'))
    sc.frame_set(1)
    b.context.preferences.filepaths.save_version=0
    sc.render.filepath='//'+name+'_'
    b.ops.wm.save_as_mainfile(filepath=str(out/(name+'.blend')),compress=True)
    sc.render.filepath=str(root/'frames'/f'instrument{idx}_')
    b.ops.render.render(animation=True)




    if idx == 1:
        continue
    # White coverage of the moving liquid, with solid hardware acting as occlusion.
    sc.cycles.samples=5
    sc.cycles.use_denoising=False
    sc.cycles.max_bounces=0
    sc.view_settings.view_transform='Standard'
    sc.view_settings.look='None'
    sc.render.filepath=str(root/'masks'/f'instrument{idx}_')
    names={'Hydraulic fluid','Water inside the evaporating flask'}
    hidden={'Borosilicate','Polished polycarbonate'}
    for obj in sc.objects:
        if obj.type=='LIGHT':
            obj.hide_render=True
        elif obj.type in ('MESH','CURVE','FONT'):
            material=obj.active_material
            if material is None or material.name in hidden:
                obj.hide_render=True
            elif material.name in names:
                nt=material.node_tree
                nt.links.new(nt.nodes.new('ShaderNodeEmission').outputs[0],nt.nodes['Material Output'].inputs[0])
            else:
                obj.is_holdout=True
    b.ops.render.render(animation=True)

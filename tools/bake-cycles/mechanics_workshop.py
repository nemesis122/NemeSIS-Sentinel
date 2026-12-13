"""Bake looping Mechanics frames from Blender at the load levels used in Sentinel."""
import bpy as b
import os
from math import *
from mathutils import Vector as V
from pathlib import Path
from random import Random

root = Path(os.environ['MECH_OUT']).resolve()
out = root
(root / 'frames').mkdir(parents=True, exist_ok=True)
legacy = Path(__file__).resolve().parent / 'mechanics.py'
g = {'__file__': str(legacy)}
exec(compile(legacy.read_text(encoding='utf-8').rsplit('\nmain()', 1)[0], str(legacy), 'exec'), g)
os.environ.setdefault('SIZE', '288')
os.environ.setdefault('SPP', '9')

def mesh(name,verts,faces,material,parent=None,smooth=True):
    d=b.data.meshes.new(name)
    d.from_pydata(verts,[],faces);d.update()
    obj=b.data.objects.new(name,d);sc.collection.objects.link(obj)
    obj.parent=parent;obj.data.materials.append(material)
    for p in d.polygons:p.use_smooth=smooth
    return obj

def revolved(name,profile,material,origin=(0,0,0),parent=None):
    n=80
    vs=[(r*cos(tau*i/n),r*sin(tau*i/n),z) for r,z in profile for i in range(n)]
    fs=[(j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i) for j in range(len(profile)-1) for i in range(n)]
    o=mesh(name,vs,fs,material,parent)
    o.location=origin
    return o

def clear(name,rough=.055,ior=1.46):
    m=mat(name,(.95,.977,1),0,rough)
    p=m.node_tree.nodes['Principled BSDF']
    p.inputs['Transmission Weight'].default_value=1
    p.inputs['IOR'].default_value=ior
    return m

def animate_shape(obj,vertices,frames,fn):
    obj.shape_key_add(name='Reference')
    for f,k,p in frames:
        s=obj.shape_key_add(name=f'Shape {f+1:02}')
        for i,xyz in enumerate(vertices):s.data[i].co=fn(i,xyz,k,p)
        for frame,value in ((f,0),(f+1,1),(f+2,0)):
            s.value=value;s.keyframe_insert('value',frame=frame)

def finish_texture(material, roughness, distance, scale):
    nt=material.node_tree;p=nt.nodes.get('Principled BSDF')
    tex=nt.nodes.new('ShaderNodeTexNoise');tex.inputs['Scale'].default_value=scale
    tex.inputs['Detail'].default_value=2
    coord=nt.nodes.new('ShaderNodeTexCoord')
    nt.links.new(coord.outputs['Object'],tex.inputs['Vector'])
    rr=nt.nodes.new('ShaderNodeMapRange')
    rr.inputs['To Min'].default_value=roughness*.72
    rr.inputs['To Max'].default_value=roughness*1.25
    nt.links.new(tex.outputs[0],rr.inputs[0]);nt.links.new(rr.outputs[0],p.inputs['Roughness'])
    bump=nt.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value=.28;bump.inputs['Distance'].default_value=distance
    nt.links.new(tex.outputs[0],bump.inputs['Height']);nt.links.new(bump.outputs[0],p.inputs['Normal'])
    return material

def fixture(w,d,z=-1.63):
    box((0,.02,z),(w,d,.20),teal,bev=.069)
    box((0,.02,z-.13),(w*.97,d*.96,.074),teal,bev=.023)
    for x in [-w*.418,w*.418]:
        for y in [-d*.37,d*.37]:
            cyl((x,y,z-.156),.153,.077,brass,axis='z')
            cyl((x,y,z-.213),.151,.05,black,axis='z')
            cyl((x,y,z+.112),.074,.06,steel,axis='z',n=8)

def pipe(name,points,radius,material,parent=None):
    d=b.data.curves.new(name,'CURVE')
    d.dimensions='3D';d.bevel_depth=radius;d.bevel_resolution=5;d.resolution_u=18
    s=d.splines.new('BEZIER');s.bezier_points.add(len(points)-1)
    for p,x in zip(s.bezier_points,points):
        p.co=x;p.handle_left_type=p.handle_right_type='AUTO'
    o=b.data.objects.new(name,d);sc.collection.objects.link(o)
    d.materials.append(material);o.parent=parent
    return o

def front_bolt(x,y,z,r=.067,material=None):
    cyl((x,y,z),r,.05,material or steel,n=8,bev=.01)
    box((x,y-.027,z),(r*1.35,.013,r*.21),black,bev=.004)

def ring_segment(name,x,z,outer,inner,front,back,start,end,material):
    vv=[];ff=[];n=80
    for j in range(n+1):
        a=start+(end-start)*j/n
        for r,y in ((inner,front),(outer,front),(outer,back),(inner,back)):
            vv.append((x+r*cos(a),y,z+r*sin(a)))
    for j in range(n):
        for k in range(4):ff.append((4*j+k,4*(j+1)+k,4*(j+1)+(k+1)%4,4*j+(k+1)%4))
    ff.extend([(0,1,2,3),tuple(4*n+i for i in (3,2,1,0))])
    o=mesh(name,vv,ff,material)
    bevel=o.modifiers.new('Cast and machined edges','BEVEL');bevel.width=.035;bevel.segments=3
    return o

def beam(name,a,bp,width,depth,material,par=None):
    v=V(bp)-V(a)
    o=box((V(a)+V(bp))/2,(width,depth,v.length),material,par,min(.047,width*.22))
    o.name=name;o.rotation_euler=v.to_track_quat('Z','Y').to_euler()
    return o

def labglass(name,mix_strength=.20):
    m=clear(name,.071)
    nt=m.node_tree;p=nt.nodes['Principled BSDF']
    out=nt.nodes['Material Output']
    mix=nt.nodes.new('ShaderNodeMixShader')
    mix.inputs[0].default_value=mix_strength
    nt.links.new(nt.nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1])
    nt.links.new(p.outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],out.inputs[0])
    return m

def bevel_gear(name,r,thickness,teeth,m,par):
    # Bevel ring with individual teeth and an exposed tapered web.
    vs=[];faces=[]
    for j in range(teeth):
        for f,h in [(-.5,0),(-.29,0),(-.20,.106),(.20,.106),(.29,0)]:
            a=tau*(j+f)/teeth
            for rr,z in [(r+h,-thickness*.5),(.78*(r+h),thickness*.5),(r*.47,thickness*.5),(r*.41,-thickness*.5)]:
                vs.append((rr*cos(a),rr*sin(a),z))
    for j in range(len(vs)//4):
        for i in range(4):
            a=j*4;b0=(a+4)%len(vs)
            faces.append((a+i,b0+i,b0+(i+1)%4,a+(i+1)%4))
    ob=mesh(name,vs,faces,m,par,False)
    bevel=ob.modifiers.new('Gear chamfers','BEVEL');bevel.width=.015;bevel.segments=3
    cyl((0,0,0),r*.47,thickness*.96,brass,par,'z')

def dial_label(body,pos,size,m,par=None):
    b.ops.object.text_add(location=pos,rotation=(pi/2,0,0))
    o=b.context.object;o.data.body=body;o.data.size=size;o.data.align_x='CENTER';o.data.align_y='CENTER'
    o.data.extrude=.002;o.data.materials.append(m);o.parent=par
    return o

def flanged(pos,r,axis,material= None):
    ax={'x':V((1,0,0)),'y':V((0,1,0)),'z':V((0,0,1))}[axis]
    a,b0= (V((0,1,0)),V((0,0,1))) if axis=='x' else ((V((1,0,0)),V((0,0,1))) if axis=='y' else (V((1,0,0)),V((0,1,0))))
    cyl(pos,r,.19,material or teal,axis=axis,n=80)
    for i in range(8):
        th=i*tau/8
        pt=V(pos)+a*cos(th)*r*.81+b0*sin(th)*r*.81
        for side in [-1,1]:
            cyl(pt+ax*(.114*side),r*.107,.083,brass,axis=axis,n=6,bev=.01)

def liquid_material(name,col):
    m=mat(name,col,.09,.139)
    p=m.node_tree.nodes['Principled BSDF'];p.inputs['Coat Weight'].default_value=.57;p.inputs['IOR'].default_value=1.333
    return m

def differential():
    view(6.00,2.75,2.64,.04)
    fixture(4.74,1.64,-1.78)
    x,z=.12,.04
    box((.10,.18,-1.08),(2.23,1.24,1.12),teal,bev=.28)
    ring_segment('Open differential carrier',x,z,1.53,1.28,-.25,.53,-.48,3.77,cast)
    ring((x,-.295,z),1.43,.058,nickel)
    for j in range(54):
        a=tau*j/54
        tooth=box((x+1.48*sin(a),-.217,z+1.48*cos(a)),(.073,.33,.144),nickel,bev=.014)
        tooth.rotation_euler.y=a+.17
    cyl((x,.59,z),1.30,.13,iron)
    for sign in (-1,1):
        side=sign*1.58
        cyl((x+side,.07,z),.32,.97,teal,axis='x')
        flanged((x+side+sign*.30,.07,z),.401,'x')
        rod((x+sign*.33,.07,z),(x+sign*2.35,.07,z),.12,nickel)
        cyl((x+sign*2.27,.07,z),.199,.23,brass,axis='x',n=12)
    left=group('Left axle',(x-.48,.01,z));right=group('Right axle',(x+.48,.01,z))
    # The axle-axis rotation is separate from the bevel gear tilt.
    for side,spin in [(-1,left),(1,right)]:
        tooth=group('Axle bevel gear',(0,0,0),spin);tooth.rotation_euler.y=side*pi/2
        bevel_gear('Tapered axle gear',.60,.34,18,brass if side==1 else nickel,tooth)
    cage=group('Rotating differential spider',(x,-.05,z))
    beam('Cross pin',(0,-.35,-.84),(0,-.35,.84),.115,.137,brass,cage)
    sat=[]
    for sign in (-1,1):
        sp=group('Planet gear',(0,-.05,sign*.66),cage)
        if sign>0:sp.rotation_euler.y=pi
        bevel_gear('Planet gear',.39,.27,12,nickel,sp)
        sat.append(sp)
    for j in range(10):
        a=tau*j/10
        front_bolt(x+1.37*cos(a),-.346,z+1.37*sin(a),.061)
    for f,k,p in frame_poses:
        left.rotation_euler.x= .75*p;right.rotation_euler.x= 1.25*p;cage.rotation_euler.x=p
        for side,obj in zip((-1,1),sat):obj.rotation_euler.z=-side*.50*p;key(obj,f)
        for obj in [left,right,cage]:key(obj,f)

def scotch():
    view(5.73,2.55,2.45,.02)
    fixture(4.47,1.76,-1.69)
    box((-1.12,.22,-.05),(1.77,.93,2.80),teal,bev=.085)
    for z in [-1.10,1.02]:
        rod((-1.66,-.37,z),(1.31,-.37,z),.079,nickel)
        for x in [-1.62,1.28]:
            cyl((x,-.37,z),.139,.218,brass,axis='x',n=12)
    cyl((-.91,-.43,-.02),.79,.22,cast)
    disk=group('Rotating crank disk',(-.91,-.594,-.02))
    wheel(disk,.693,brass,4)
    ring((0,-.022,0),.634,.036,nickel,disk)
    cylinder=group('Transparent piston cylinder',(1.27,-.39,-.01));cylinder.rotation_euler.y=pi/2
    revolved('Sight glass',[(.53,-.81),(.53,.83),(.49,.83),(.49,-.81),(.53,-.81)],labglass('Cylinder glass',.18),parent=cylinder)
    for x in [.56,2.04]:
        cyl((x,-.39,-.01),.563,.22,brass,axis='x')
        ring((x+(.12 if x>1 else -.12),-.39,-.01),.514,.046,nickel,axis='x')
        for i in range(6):
            a=tau*i/6
            cyl((x,-.39+.55*cos(a),-.01+.55*sin(a)),.072,.25,brass,axis='x',n=6)
    yoke=group('Linear scotch yoke',(-.91,0,0))
    for z in [-.66,.66]:
        box((0,-.777,z),(.562,.22,.205),nickel,yoke,.032)
    for x in [-.211,.211]:
        box((x,-.777,0),(.136,.22,1.32),nickel,yoke,.029)
    pipe('Copper discharge',[(1.94,-.10,.27),(2.13,-.10,.59),(2.11,.32,.92),(1.82,.55,.94)],.092,copper)
    pin=group('Crank roller in the slot',(0,-.788,0),disk)
    cyl((0,.612,.446),.147,.17,steel,pin)
    rod((.25,-.414,0),(2.27,-.414,0),.092,nickel,yoke)
    cyl((2.10,-.39,0),.448,.25,iron,yoke,axis='x')
    for f,k,p in frame_poses:
        disk.rotation_euler.y=p;key(disk,f)
        yoke.location.x=-.91+.446*sin(p);key(yoke,f,'location')

def vortex():
    view(4.98,2.62,5.55,-.02)
    fixture(3.32,2.38,-1.56)
    cyl((0,0,-1.368),1.34,.20,teal,axis='z')
    cyl((0,0,-1.227),1.19,.13,nickel,axis='z')
    # Thick open borosilicate beaker and a closeable sample support.
    glass=labglass('Borosilicate beaker',.24)
    revolved('Beaker wall',[(.005,-1.13),(.975,-1.13),(1.04,-1.04),(1.04,1.02),
             (.978,1.02),(.973,-.96),(.005,-.96)],glass)
    ring((0,0,1.004),1.006,.034,glass,axis='z')
    for j in range(8):
        z=-.77+j*.218;rod((-.53,-.85,z),(-.53+(.18 if j%2==0 else .108),-.90,z),.013,ivory)
    for x in [-1.21,1.21]:
        box((x,-.24,-1.233),(.191,.55,.18),teal,bev=.029)
    rod((1.21,.53,-1.41),(1.21,.53,1.56),.091,nickel)
    beam('Sample probe bracket',(1.21,.53,1.40),(.13,.48,1.40),.123,.147,iron)
    rod((.14,.48,1.39),(.14,.48,.58),.064,brass)
    stir=group('PTFE stir bar',(0,0,-.936))
    box((0,0,0),(.71,.178,.132),ivory,stir,.06)
    n,radial=80,32
    vs=[(.964*j/radial*cos(tau*i/n),.964*j/radial*sin(tau*i/n),.43) for j in range(radial+1) for i in range(n)]
    faces=[(j*n+i,(j+1)*n+i,(j+1)*n+(i+1)%n,j*n+(i+1)%n) for j in range(radial) for i in range(n)]
    pigment=liquid_material('Laboratory solution',(.023,.261,.384))
    pigment.node_tree.nodes['Principled BSDF'].inputs['Transmission Weight'].default_value=.23
    shell=revolved('Solution volume',[(.003,-.96),(.951,-.96),(.964,.45)],pigment)
    top=mesh('Deforming vortex surface',vs,faces,pigment)
    def spin_surface(i,pos,k,p):
        x,y,z=pos;r=hypot(x,y);a=atan2(y,x)
        depth=(.15+.66*k)*exp(-r*r*(5.2-1.5*k))
        z-=depth
        z+=.031*sin(4*a+9*r-3*p)*r*(1-r)
        return x,y,z
    animate_shape(top,vs,frame_poses,spin_surface)
    for f,k,p in frame_poses:
        stir.rotation_euler.z=p;key(stir,f)
    box((.43,-1.26,-1.425),(.57,.27,.165),iron,bev=.041)
    cyl((.43,-1.418,-1.43),.120,.12,brass,n=24)

def butterfly():
    view(6.18,2.8,2.31,.03)
    fixture(4.6,1.71,-1.71)
    for x in [-1.25,1.25]:
        box((x,.15,-1.10),(.44,.81,1.0),teal,bev=.09)
    # Open inspection section with visible valve shaft and bronze disc.
    c=group('Transparent pipe section',(0,0,-.18));c.rotation_euler.y=pi/2
    revolved('Valve sight tube',[(.83,-1.53),(.83,1.53),(.763,1.53),(.763,-1.53),(.83,-1.53)],
             labglass('Sight tube',.15),parent=c)
    for x in [-1.63,1.63]:
        flanged((x,0,-.18),.985,'x')
        cyl((x*1.225,0,-.18),.68,.53,cast,axis='x')
        ring((x*1.31,0,-.18),.601,.06,nickel,axis='x')
    ring((-.18,0,-.18),.849,.086,nickel,axis='x')
    ring((.19,0,-.18),.849,.088,nickel,axis='x')
    spindle=group('Quarter-turn stem',(0,0,-.18))
    cyl((0,0,0),.692,.109,brass,spindle,'x',n=88)
    ring((-.058,0,0),.670,.035,nickel,spindle,'x')
    rod((0,0,-.71),(0,0,1.26),.092,nickel,spindle)
    for z in [-.42,.35]:cyl((-.107,0,z),.075,.11,iron,spindle,'x',n=8)
    for z,r,d in [(.66,.25,.12),(.85,.22,.28),(1.02,.31,.14)]:
        cyl((0,0,z),r,d,teal,axis='z')
    beam('Manual quarter-turn handle',(0,0,1.26),(.983,0,1.26),.142,.123,brass,spindle)
    box((1.05,0,1.26),(.45,.22,.15),teal,spindle,.058)
    rng=Random(14)
    tint=liquid_material('Flow tracer',(.13,.64,.74))
    for j in range(44):
        seed=rng.random();r=.62*sqrt(rng.random());a=rng.random()*tau
        o=ball((0,0,0),rng.uniform(.016,.033),tint,n=12)
        for f,k,p in frame_poses:
            u=(seed+p/tau)%1;x=-1.56+3.12*u
            o.location=(x,r*cos(a)*(.86+.13*k),-.18+r*sin(a))
            o.scale=(.3+.92*k,.75,.75);key(o,f,'location');key(o,f,'scale')
    for f,k,p in frame_poses:
        spindle.rotation_euler.z=radians(22+65*k);key(spindle,f)

def bourdon():
    view(5.28,2.17,2.39,.03)
    fixture(3.11,1.55,-1.72)
    z=.20
    cyl((0,.25,z),1.61,.51,cast)
    ring((0,-.05,z),1.60,.092,nickel)
    cyl((0,-.036,z),1.377,.14,black)
    # Partial dial and visible copper C-shaped Bourdon element.
    ring_segment('Partial engraved dial',0,z,1.40,.88,-.202,-.108,radians(-14),radians(192),brass)
    for j in range(35):
        a=radians(-12+6*j);rr=1.287
        tick=box((rr*cos(a),-.239,z+rr*sin(a)),(.125 if j%5 else .199,.023,.023 if j%5 else .032),ivory,bev=.004)
        tick.rotation_euler.y=-a
    for j,t in enumerate(['0','2','4','6','8','10']):
        a=radians(182-j*36)
        dial_label(t,(1.12*cos(a),-.267,z+1.12*sin(a)),.125,black)
    dial_label('PRESSURE',(0,-.205,.538),.201,nickel)
    cyl((0,0,-1.43),.208,.53,brass,axis='z',n=8)
    needle=group('Pointer and transmission gear',(0,-.319,z))
    beam('Counterbalanced pointer',(0,0,-.19),(0,0,1.13),.069,.040,copper,needle)
    hub(0,-.05,0,.144,needle)
    gearwheel=group('Pointer pinion',(0,-.076,z))
    gear(gearwheel,.242,12,nickel)
    for f,k,p in frame_poses:
        needle.rotation_euler.y=radians(-79+176*k);key(needle,f)
        gearwheel.rotation_euler.y=needle.rotation_euler.y;key(gearwheel,f)
    # Widen the free end of the tube and move the connecting linkage.
    vs=[];ff=[];arc=64;n=16
    for j in range(arc):
        a=radians(-95+290*j/(arc-1))
        for i in range(n):
            b0=tau*i/n;rr=.651+.09*cos(b0)
            vs.append((rr*cos(a),-.073+.073*sin(b0),z+rr*sin(a)))
            if j:
                idx=j*n+i;nx=j*n+(i+1)%n
                ff.append((idx-n,nx-n,nx,idx))
    coil=mesh('Flexing copper pressure tube',vs,ff,copper)
    def tube(i,co,k,p):
        x,y,zz=co;t=(i//n)/(arc-1)
        target=1+.29*k*t**3
        return x*target,y-.032*k*t,z+(zz-z)*target
    animate_shape(coil,vs,frame_poses,tube)
    con=group('Tube-to-pinion link',(0,0,0))
    rod((0,0,0),(0,0,1),.043,nickel,con)
    for f,k,p in frame_poses:
        x,y,zz=tube((arc-1)*n,vs[(arc-1)*n],k,p)
        d=V((.14-x,-.16-y,z-.19-zz))
        con.location=(x,y,zz);con.rotation_euler=d.to_track_quat('Z','Y').to_euler();con.scale.z=d.length
        for attr in ['location','rotation_euler','scale']:key(con,f,attr)

def hydrometer():
    view(5.13,2.8,2.42,.06)
    fixture(3.12,1.86,-1.85)
    cyl((0,0,-1.58),.88,.34,nickel,axis='z')
    ring((0,0,-1.398),.766,.052,brass,axis='z')
    m=labglass('Borosilicate measuring cylinder',.24)
    revolved('Graduated jar',[(.001,-1.396),(.68,-1.396),(.758,-1.31),(.758,1.76),(.698,1.76),(.698,-1.292),(.001,-1.292)],m)
    ring((0,0,1.74),.726,.026,m,axis='z')
    for j in range(17):
        z=-1.12+j*.151;rod((-.43,-.635,z),(-.43+(.20 if j%4==0 else .098),-.661,z),.011,ivory)
    water=liquid_material('Blue density calibration bath',(.023,.249,.395))
    cyl((0,0,-.493),.697,1.584,water,axis='z',n=88,bev=.017)
    ring((0,0,.297),.673,.032,water,axis='z')
    hyd=group('Free-floating glass hydrometer',(0,0,0))
    revolved('Sealed weighted bulb',[(.005,-.86),(.162,-.81),(.271,-.60),(.271,-.39),(.207,-.17),
             (.101,-.034),(.081,.098),(.079,.97),(.005,.98)],m,parent=hyd)
    ball((0,0,-.65),.169,brass,hyd,n=44)
    cyl((0,0,.517),.064,.867,ivory,hyd,'z')
    for j in range(13):
        z=.14+j*.057;rod((-.048,-.05,z),(.029 if j%3==0 else .005,-.064,z),.006,iron,hyd)
    ring((0,0,.866),.074,.017,copper,hyd,axis='z')
    rod((.96,.45,-1.70),(.96,.45,1.56),.08,nickel)
    beam('Fixed support',(.93,.43,1.39),(.72,.13,1.39),.122,.125,teal)
    for f,k,p in frame_poses:
        hyd.location.z=.51-.38*k+.023*sin(p*2)
        hyd.rotation_euler.y=.045*sin(p)*(1+.45*k)
        key(hyd,f,'location');key(hyd,f)

def eddy():
    view(5.59,2.46,2.71,.04)
    fixture(4.23,1.62,-1.70)
    for x in [-1.39,1.34]:
        box((x,.19,-1.19),(.48,.86,.86),teal,bev=.073)
    cyl((-1.49,.23,-.39),.44,.83,iron)
    for j in range(15):
        a=tau*j/15
        fin=box((-1.49+.424*cos(a),.23,-.39+.424*sin(a)),(.163,.70,.064),steel,bev=.014)
        fin.rotation_euler.y=-a
    x,z=.30,.11
    # The rotor shares an axle with the rear belt pulley and a visible bearing.
    beam('Rotor bearing pillar',(x,.43,-1.55),(x,.43,z),.35,.42,teal)
    cyl((x,.31,z),.231,.57,nickel)
    rod((x,-.47,z),(x,.60,z),.116,brass)
    cyl((-1.49,-.27,-.39),.26,.15,brass)
    cyl((x,-.075,z),.414,.15,iron)
    pipe('Motor belt',[(-1.72,-.168,-.23),(-1.48,-.168,-.125),(.29,-.168,.51),(.66,-.168,.32),
                        (.57,-.168,-.18),(.25,-.168,-.292),(-1.47,-.168,-.644),(-1.70,-.168,-.52),
                        (-1.72,-.168,-.23)],.051,black)
    rotor=group('Rotating copper brake disc',(x,-.267,z))
    cyl((0,0,0),1.19,.155,copper,rotor,n=128)
    ring((0,-.084,0),1.135,.026,brass,rotor)
    for j in range(12):
        a=tau*j/12
        for rad in [.68,.90]:cyl((rad*cos(a),-.084,rad*sin(a)),.067,.012,iron,rotor,n=24)
    hub(0,-.11,0,.28,rotor)
    caliper=group('Sliding electromagnet',(1.21,-.11,.36))
    beam('Magnetic yoke bar',(.37,-.52,.50),(.37,.61,.50),.25,.255,cast,caliper)
    for y in [-.49,.51]:
        box((.24,y,.16),(.48,.21,.79),cast,caliper,.067)
        cyl((.08,y,.02),.234,.173,iron,caliper,axis='x')
        for j in range(13):
            ring((.051+j*.024,y,.02),.208,.025,copper,caliper,'x')
    rod((1.81,.23,-1.46),(1.81,.23,.79),.090,nickel)
    front_bolt(1.64,-.39,-.704,.093)
    for f,k,p in frame_poses:
        rotor.rotation_euler.y=p;key(rotor,f)
        caliper.location.x=1.30-.22*k;key(caliper,f,'location')

def reaction():
    view(5.54,3.58,3.0,.04)
    # Open spacecraft reaction-wheel housing, horizontal spin axis.
    fixture(3.82,1.7,-1.62)
    carrier=group('Reaction wheel enclosure',(0,.08,.06))
    carrier.rotation_euler.y=.105
    cyl((0,.28,0),1.44,.56,cast,carrier,n=8)
    cyl((0,-.039,0),1.23,.11,iron,carrier,n=96)
    rotor=group('Balanced reaction wheel',(0,-.244,0),carrier)
    wheel(rotor,1.15,nickel,6)
    ring((0,-.046,0),1.064,.075,brass,rotor)
    ring((0,.044,0),1.065,.072,nickel,rotor)
    for j in range(10):
        a=tau*j/10
        rod((.84*sin(a),-.052,.84*cos(a)),(.93*sin(a),-.063,.93*cos(a)),.019,brass,rotor)
    hub(0,-.229,0,.305,rotor)
    ring_segment('Cutaway wheel enclosure',0,.06,1.498,1.285,-.652,.41,-.88,.88,nickel)
    ring_segment('Opposed mounting rail',0,.06,1.498,1.292,-.59,.373,2.23,4.20,nickel)
    for sign in [-1,1]:
        x=sign*1.33
        for z in [-.81,.86]:
            box((x,.26,z),(.43,.72,.29),nickel,bev=.075)
            front_bolt(x,-.132,z,.098)
    for x in [-1.28,1.30]:
        box((x,.25,-1.21),(.36,.81,.61),iron,bev=.081)
    box((-.63,.35,1.29),(.66,.69,.41),teal,bev=.057)
    for j in range(10):
        box((-.90+.059*j,.333,1.526),(.025,.51,.084),nickel,bev=.007)
    pipe('Shielded flight connector cable',[(-.82,.076,1.38),(-1.10,-.105,1.25),(-1.28,-.10,1.07),(-1.35,-.02,.85)],.046,black)
    for f,k,p in frame_poses:
        rotor.rotation_euler.y=p;key(rotor,f)

# Each bank repeats the exact pose sequence at a constant load.
# The real sensor and standard sweep select a bank in the sidebar.

models = [
    ('Differential', differential, 48, 1, 2),
    ('Scotch Yoke Compressor', scotch, 48, 1, 1),
    ('Magnetic Stirrer', vortex, 32, 7, 1),
    ('Butterfly Valve', butterfly, 32, 7, 1),
    ('Bourdon Gauge', bourdon, 1, 25, 1),
    ('Glass Hydrometer', hydrometer, 28, 7, 1),
    ('Eddy Current Brake', eddy, 32, 7, 1),
    ('Satellite Reaction Wheel', reaction, 48, 1, 1),
]

for i in map(int, os.getenv('MODELS', '01234567')):
    g['setup'](15)
    for name in ('sc','cam','steel','black','iron','gold','copper','blue','ivory','view','group','box','cyl','ring','rod','hub','ball','wheel','gear','key','base','mat'):
        globals()[name] = g[name]
    sc.world.node_tree.nodes.get('Background').inputs[1].default_value = .55
    teal = finish_texture(mat('Dark green machine enamel',(.019,.113,.112),.38,.24),.25,.006,18)
    brass = finish_texture(mat('Machined brass',(.70,.376,.10),.86,.25),.26,.003,52)
    nickel = finish_texture(mat('Machined nickel steel',(.49,.56,.63),.88,.22),.22,.004,48)
    cast = finish_texture(mat('Charcoal cast iron',(.056,.062,.064),.59,.39),.39,.022,27)
    name, model, phases, levels, turns = models[i]
    frame_poses = [(level*phases+f, level/max(1, levels-1), tau*turns*f/phases)
                   for level in range(levels) for f in range(phases)]
    model()
    sc.frame_end = len(frame_poses)
    sc.cycles.max_bounces = 7
    sc.render.threads_mode = 'FIXED'
    sc.render.threads = int(os.getenv('MECH_THREADS', '4'))
    sc.frame_set(1)
    b.context.preferences.filepaths.save_version = 0
    sc.render.filepath = '//frames/' + str(i) + '_'
    b.ops.wm.save_as_mainfile(filepath=str(out / (name + '.blend')), compress=True)
    sc.render.filepath = str(root / 'frames' / f'{i}_')
    b.ops.render.render(animation=True)

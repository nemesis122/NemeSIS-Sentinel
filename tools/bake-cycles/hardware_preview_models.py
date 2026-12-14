"""Blender Cycles prototypes for a local NemeSIS Sentinel preview."""
from math import cos, pi, sin, tau
from pathlib import Path
import os

import bpy
from mathutils import Vector


SOURCE = Path(__file__).resolve().with_name('mechanics.py')
OUT = Path(os.environ['MECH_OUT'])
legacy = {'__file__': str(SOURCE)}
exec(compile(SOURCE.read_text(encoding='utf-8-sig').rsplit('\nmain()', 1)[0], str(SOURCE), 'exec'), legacy)
box, cyl, ring, rod, group, mat = (legacy[name] for name in ('box', 'cyl', 'ring', 'rod', 'group', 'mat'))

FPS = 24
FRAMES = 96


def blend(a, b, k):
    return a + (b - a) * k


def shader(material):
    return material.node_tree.nodes['Principled BSDF']


def brush(name, colour, metal=.87, rough=.30, direction=(1.2, 5, 24)):
    material = mat(name, colour, metal, rough)
    tree = material.node_tree
    tex = tree.nodes.new('ShaderNodeTexNoise')
    tex.inputs['Scale'].default_value = 69
    tex.inputs['Detail'].default_value = 2.5
    coordinates = tree.nodes.new('ShaderNodeTexCoord')
    stretch = tree.nodes.new('ShaderNodeVectorMath')
    stretch.operation = 'MULTIPLY'
    stretch.inputs[1].default_value = direction
    tree.links.new(coordinates.outputs['Object'], stretch.inputs[0])
    tree.links.new(stretch.outputs[0], tex.inputs[0])
    bump = tree.nodes.new('ShaderNodeBump')
    bump.inputs['Strength'].default_value = .13
    bump.inputs['Distance'].default_value = .006
    tree.links.new(tex.outputs['Fac'], bump.inputs['Height'])
    tree.links.new(bump.outputs['Normal'], shader(material).inputs['Normal'])
    variation = tree.nodes.new('ShaderNodeMapRange')
    variation.inputs['To Min'].default_value = rough - .045
    variation.inputs['To Max'].default_value = rough + .045
    tree.links.new(tex.outputs['Fac'], variation.inputs['Value'])
    tree.links.new(variation.outputs['Result'], shader(material).inputs['Roughness'])
    return material


def light_mat(name, colour, amount):
    m = mat(name, tuple(c * .29 for c in colour), .08, .3)
    shader(m).inputs['Emission Color'].default_value = (*colour, 1)
    shader(m).inputs['Emission Strength'].default_value = amount
    return m


def glow(material, amount):
    shader(material).inputs['Emission Strength'].default_value = amount


def curve(name, points, thickness, material):
    data = bpy.data.curves.new(name, 'CURVE')
    data.dimensions = '3D'
    data.bevel_depth = thickness
    data.bevel_resolution = 3
    data.resolution_u = 14
    path = data.splines.new('BEZIER')
    path.bezier_points.add(len(points) - 1)
    for knot, coordinate in zip(path.bezier_points, points):
        knot.co = coordinate
        knot.handle_left_type = knot.handle_right_type = 'AUTO'
    data.materials.append(material)
    obj = bpy.data.objects.new(name, data)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def mesh(name, points, faces, material, parent=None):
    data = bpy.data.meshes.new(name)
    data.from_pydata(points, [], faces)
    data.update()
    data.materials.append(material)
    obj = bpy.data.objects.new(name, data)
    obj.parent = parent
    bpy.context.scene.collection.objects.link(obj)
    for face in data.polygons:
        face.use_smooth = True
    return obj


def label(body, x, y, z, size, material):
    data = bpy.data.curves.new(body, 'FONT')
    data.body = body
    data.align_x = 'CENTER'
    data.align_y = 'CENTER'
    data.size = size
    data.materials.append(material)
    obj = bpy.data.objects.new(body, data)
    bpy.context.scene.collection.objects.link(obj)
    obj.location = (x, y, z)
    obj.rotation_euler = (pi / 2, 0, 0)
    return obj


class Studio:
    def __init__(self, model):
        legacy['setup'](0)
        self.scene = bpy.context.scene
        self.scene.render.resolution_x = int(os.getenv('EDITION_WIDTH', '724'))
        self.scene.render.resolution_y = round(self.scene.render.resolution_x * .575)
        self.scene.render.fps = FPS
        self.scene.frame_end = FRAMES
        self.scene.render.threads_mode = 'FIXED'
        self.scene.render.threads = 5
        self.scene.render.image_settings.compression = 16
        self.scene.cycles.samples = int(os.getenv('EDITION_SAMPLES', '28'))
        self.scene.cycles.max_bounces = 8
        self.scene.cycles.use_adaptive_sampling = True
        self.scene.cycles.adaptive_threshold = .04
        self.scene.cycles.film_transparent_glass = False
        self.scene.world.node_tree.nodes['Background'].inputs[1].default_value = .38
        self.scene.view_settings.look = 'AgX - Medium High Contrast'
        self.camera_pose = {
            'rack': (7.06, 1, 1.20, -.10), 'heatpipe': (7.04, -1, 1.29, .02), 'switch': (6.96, 1, 1.07, -.12),
        }[model]
        self.move_camera(0)
        for light in (o for o in self.scene.objects if o.type == 'LIGHT'):
            light.data.energy *= .84 if light.location.y > 0 else 1.03
            light.data.color = tuple(blend(channel, 1, .57) for channel in light.data.color)
        self.shell = brush('Anodised graphite aluminium', (.046,.055,.066), .71,.43)
        self.steel = brush('Machined nickel steel', (.31,.37,.43), .91,.28)
        self.edge = brush('Bright machined edges', (.44,.47,.51), .92,.23)
        self.black = mat('Rubber and light absorbing vents',(.013,.015,.018),.08,.61)
        self.copper = brush('Satin drawn copper tubing',(.53,.23,.098),.86,.37,(18,7,1.2))
        self.gold = brush('Connector brass',(.60,.37,.131),.83,.27)
        self.mark = mat('Laser-etched ceramic lettering',(.44,.52,.51),.05,.52)
        self.blue = (.095,.57,.91)
        self.warm = (.94,.482,.13)
        self.green = (.17,.70,.53)

    def move_camera(self, seconds):
        width, side, height, center = self.camera_pose
        fraction = seconds * FPS / (FRAMES - 1)
        turn = fraction * fraction * (3 - 2 * fraction)
        target = Vector((0, -.14, center))
        cam = self.scene.camera
        cam.location = (side * blend(.63, 1.23, turn), -14.4, height)
        direction = target - cam.location
        cam.rotation_euler = direction.to_track_quat('-Z', 'Y').to_euler()
        cam.data.type = 'PERSP'
        cam.data.lens = direction.length * cam.data.sensor_width / width

    def base(self, width=6.54, z=-1.5):
        box((0,.20,z),(width,1.58,.17),self.shell,bev=.064)
        box((0,-.567,z+.014),(width-.28,.068,.064),self.steel,bev=.016)
        for x in (-width*.415,width*.415):
            for y in (-.38,.70):
                cyl((x,y,z-.121),.105,.081,self.black,axis='z',n=24)

    def screw(self, x, y, z, radius=.066):
        cyl((x,y,z),radius,.044,self.steel,n=24,bev=.009)
        for angle in (pi / 6, 2 * pi / 3):
            cut = box((x,y-.026,z),(radius * 1.08,.007,radius * .16),self.black,bev=.001)
            cut.rotation_euler.y = angle

    def rack(self):
        self.base(6.50,-1.44)
        box((0,.48,-.10),(6.16,1.73,2.52),self.shell,bev=.058)
        box((0,.53,1.183),(5.92,1.48,.057),self.steel,bev=.019)
        for surface in (-3.085, 3.085):
            box((surface,.51,-.32),(.021,1.32,1.27),self.black,bev=.023)
            for row in range(9):
                box((surface,.51,-.836+row*.124),(.048,1.29,.071),self.shell,bev=.014)
        for top_y in (-.05,1.13):
            for top_x in (-2.75,2.75):
                cyl((top_x,top_y,1.224),.067,.022,self.edge,axis='z',n=24,bev=.008)
        for x in (-3.05,3.05):
            box((x,-.385,-.10),(.19,.14,2.45),self.steel,bev=.026)
            for z in (-1.05,-.28,.50,.96):
                self.screw(x,-.483,z,.069)
        for z in (-1.28,.68,1.12):
            box((0,-.392,z),(5.94,.12,.073),self.steel,bev=.014)
        plastic=mat('Frosted polycarbonate diffusers',(.12,.15,.17),.02,.43)
        seal=mat('Fan motor elastomer gasket',(.028,.034,.042),.0,.61)
        levels, fans = [], []
        for side in (-1,1):
            x=1.50*side
            box((x,-.456,-.29),(2.81,.13,1.71),self.shell,bev=.082)
            box((x,-.535,-.24),(2.61,.065,1.46),self.black,bev=.059)
            for y in (-.02,.20,.42,.64):
                box((x,y,1.174),(2.34,.045,.029),self.steel,bev=.008)
            fan_x = x + side * .69
            fan = group('Seven-blade server fan',(fan_x,-.619,-.21))
            box((fan_x,-.599,-.21),(1.27,.123,1.27),self.shell,bev=.068)
            cyl((fan_x,-.673,-.21),.586,.105,self.black,n=64,bev=.020)
            for dx in (-.51,.51):
                for dz in (-.51,.51):
                    self.screw(fan_x+dx,-.674,-.21+dz,.043)
            cyl((fan_x,-.663,-.21),.507,.040,self.black,n=50)
            motion = mat('Graphite nylon impeller',(.066,.075,.087),.05,.44)
            for j in range(7):
                a=tau*j/7
                def point(r, angle, depth):
                    return (r*cos(a+angle),depth,r*sin(a+angle))
                blade=mesh('Curved fan blade',[point(.12,0,-.073),point(.34,-.17,-.068),point(.481,-.40,-.065),
                    point(.465,-.67,-.10),point(.32,-.79,-.116),point(.14,-.37,-.11)],[(0,1,2,3,4,5)],motion,fan)
                blade.modifiers.new('Blade thickness','SOLIDIFY').thickness=.026
                edge=blade.modifiers.new('Soft moulded edge','BEVEL');edge.width=.021;edge.segments=3
            cyl((0,-.090,0),.156,.080,self.steel,fan,n=40)
            ring((0,-.128,0),.137,.010,seal,fan)
            cyl((0,-.134,0),.112,.009,self.black,fan,n=36,bev=.005)
            cyl((0,-.145,0),.044,.022,self.edge,fan,n=20,bev=.004)
            ring((fan_x,-.737,-.21),.553,.020,self.edge)
            for radius in (.466,.384,.300):
                ring((fan_x,-.76,-.21),radius,.010,self.steel)
            for a in range(4):
                angle=a*pi/2+pi/4
                rod((fan_x+.155*cos(angle),-.756,-.21+.155*sin(angle)),(fan_x+.54*cos(angle),-.756,-.21+.54*sin(angle)),.012,self.steel)
            fans.append(fan)
            colour = self.warm if side < 0 else self.blue
            cells=[]
            center=x-side*.57
            label('CPU' if side<0 else 'GPU', center,-.587,.26,.227,self.mark)
            for row in range(2):
                z=-.14-row*.29
                box((center,-.584,z),(1.29,.047,.235),self.shell,bev=.03)
                box((center,-.614,z),(1.229,.022,.155),self.black,bev=.018)
                for i in range(7):
                    bulb=light_mat('Load meter segment',colour,.05)
                    xx=center+(i-3)*.164
                    box((xx,-.626,z),(.129,.024,.099),plastic,bev=.015)
                    box((xx,-.640,z),(.105,.023,.078),bulb,bev=.013)
                    box((xx,-.645,z-.059),(.068,.006,.015),self.steel,bev=.002)
                    cells.append(bulb)
            levels.append(cells)
        for x in (-1.79,1.79):
            box((x,-.431,.924),(1.80,.073,.263),self.black,bev=.021)
            for slot in range(12):
                xx=x+(slot-5.5)*.143
                box((xx,-.484,.924),(.048,.068,.211),self.steel,bev=.009)
                box((xx,-.541,.980),(.026,.023,.084),self.edge,bev=.007)
        for x in (-.35,.35):
            box((x,-.444,.923),(.23,.085,.219),self.black,bev=.043)
            for z in (.848,1.00):
                box((x,-.524,z),(.18,.15,.045),self.shell,bev=.011)
            rod((x,-.585,.859),(x,-.585,.987),.040,self.edge)

        def pose(phase, k):
            for index,(idle,fan,cells) in enumerate(zip((.34,.27),fans,levels)):
                fan.rotation_euler.y = phase*tau*(1 if index==0 else -1)
                load = blend(.08, .99, k)
                for cell, bulb in enumerate(cells):
                    level = max(0,min(1,load*len(cells)-cell))
                    glow(bulb,.025+level*2.12)
        return pose

    def heatpipe(self):
        self.base(6.5,-1.43)
        box((0,.25,-1.18),(6.00,1.32,.28),self.black,bev=.037)
        box((0,.28,-1.025),(5.82,1.22,.048),self.shell,bev=.014)
        braze=brush('Silver brazed copper fillet',(.36,.28,.21),.86,.33,(16,2,2))
        fin_material=brush('Dark anodised cooling fins',(.16,.19,.23),.89,.39)

        def fillet(x,y,z,radius):
            points=[]
            for sample in range(24):
                angle=tau*sample/24
                r=radius+.004*sin(5*angle)+.003*cos(9*angle)
                points.append((x+r*cos(angle),y+r*sin(angle),z+.004*cos(6*angle)))
            bead=curve('Brazed mounting seam',points,.012,braze)
            bead.data.splines[0].use_cyclic_u=True

        for side in (-1,1):
            x=2.16*side
            box((x,.005,-1.017),(1.47,1.10,.096),self.shell,bev=.018)
            box((x,.005,-.94),(1.38,1.05,.27),self.copper,bev=.054)
            box((x,-.52,-.941),(1.15,.036,.135),self.steel,bev=.018)
            label('CPU' if side<0 else 'GPU',x,-.541,-.94,.103,self.black)
            for dx in (-.52,.52):
                for y in (-.37,.39):
                    cyl((x+dx,y,-.807),.106,.014,self.black,axis='z',n=32)
                    cyl((x+dx,y,-.784),.075,.065,self.steel,axis='z',n=8)
            for y in (-.325,.00,.325):
                box((x+side*.578,y,-.958),(.127,.14,.090),self.edge,bev=.011)
        for i in range(24):
            zz=-.67+i*.083
            half=1.015+.066*sin(pi*i/23)
            outline=[(-half,.95),(-half,-.46),(-half+.22,-.53),(-.23,-.53),(-.142,-.46),
                     (.142,-.46),(.23,-.53),(half-.22,-.53),(half,-.46),(half,.95)]
            fin=mesh('Stamped cooling fin',[(x,y,zz) for x,y in outline],[tuple(range(len(outline)))],fin_material)
            fin.data.materials.append(self.steel)
            fin.modifiers.new('Sheet thickness','SOLIDIFY').thickness=.028
            edge=fin.modifiers.new('Deburred edges','BEVEL');edge.width=.008;edge.segments=2;edge.material=1
            fin.modifiers.new('Flat sheet normals','WEIGHTED_NORMAL')
        for xx in (-.74,.0,.74):
            for yy in (-.14,.70):
                rod((xx,yy,-.74),(xx,yy,1.32),.065,self.copper)
                cyl((xx,yy,1.291),.093,.024,self.edge,axis='z',n=32,bev=.006)
                cyl((xx,yy,1.330),.076,.084,self.copper,axis='z',n=32,bev=.019)
        for xx in (-.98,.98):
            box((xx,.69,.28),(.075,.10,1.97),self.shell,bev=.011)
            box((xx,.67,-.86),(.16,.27,.32),self.shell,bev=.016)
            box((xx,.68,-1.000),(.28,.43,.043),self.steel,bev=.011)
        indicators=[]
        for side in (-1,1):
            for index in (1,2):
                y=-.65+.24*index
                step=.28*index
                curve('Bent sealed copper heatpipe',[(side*2.30,y,-.82), (side*2.30,y,-.56+step),
                    (side*2.11,y,-.26+step),(side*1.40,y,-.19+step),(side*.92,y,.09+step)],.099,self.copper)
                fillet(side*2.30,y,-.792,.116)
                ring((side*2.30,y,-.753),.106,.007,self.gold,axis='z')
            left,right=sorted((side*2.09,side*1.15))
            z=-.192
            y=-.665
            curve('Evaporator elbow',[(side*2.30,-.38,-.827),(side*2.30,-.56,-.65),
                (side*2.29,y,-.37),(side*2.22,y,z-.018),(side*2.09,y,z)],.113,self.copper)
            curve('Condenser elbow',[(side*1.15,y,z),(side*1.06,y,z+.004),(side*.94,-.55,z+.067),
                (side*.82,-.34,z+.122)],.113,self.copper)
            fillet(side*2.30,-.38,-.791,.138)
            # The remaining half of the tube exposes the copper wick between the two sealed elbows.
            points=[]
            for xx in (left,right):
                for j in range(19):
                    angle=pi*j/18
                    points.append((xx,y+.123*sin(angle),z+.123*cos(angle)))
            shell=mesh('Heatpipe cutaway shell',points,[(j,j+19,j+20,j+1) for j in range(18)],self.copper)
            shell.modifiers.new('Copper wall thickness','SOLIDIFY').thickness=.024
            for xx in (left,right):
                ring((xx,y,z),.125,.014,braze,axis='x')
            for level in range(3):
                zz=z-.087+.017*level
                curve('Sintered wick texture',[(blend(left+.025,right-.025,i/24),y-.004,zz+.008*sin(tau*i/4+level*pi))
                    for i in range(25)],.007,self.gold)
            for zz in (z-.123,z+.123):
                rod((left,y-.01,zz),(right,y-.01,zz),.010,self.edge)
            for thread in range(4):
                wire=light_mat('Illustrated heat flow',(.26,.64,.80),.74)
                glint=box((0,y-.011,z-.050+thread*.028),(.117,.014,.019),wire,bev=.008)
                indicators.append((side,thread,left,right,glint,wire))

        def pose(cycle, k):
            for side,offset,left,right,glint,material in indicators:
                phase = (cycle+offset*.25)%1
                x = blend(left+.12,right-.12,phase if side<0 else 1-phase)
                glint.location.x = x
                # Each point along the cutaway reaches the warm colour after the source end.
                temp=blend(.12 if side<0 else .04,1,k)
                shader(material).inputs['Emission Color'].default_value = (*[blend(a,b,temp) for a,b in zip(self.blue,self.warm)],1)
                glow(material,(.73+1.38*temp)*sin(pi*phase)**.65)
        return pose

    def switch(self):
        box((0,.40,-.90),(5.98,1.82,.92),self.shell,bev=.045)
        lid=brush('Anthracite powder-coated lid',(.017,.023,.031),.0,.70,(6,6,6))
        shader(lid).inputs['Specular IOR Level'].default_value=.038
        box((0,.43,-.417),(5.82,1.65,.054),lid,bev=.019)
        for x in (-2.57,2.57):
            for y in (-.194,1.056):
                cyl((x,y,-.386),.061,.018,self.steel,axis='z',n=24,bev=.006)
        box((0,-.550,-.88),(6.10,.10,.86),self.steel,bev=.030)
        box((0,-.611,-.91),(5.72,.025,.658),self.shell,bev=.021)
        for x in (-2.59,2.59):
            for y in (-.34,.99):
                cyl((x,y,-1.391),.144,.086,self.black,axis='z',n=32)
        for side in (-1,1):
            x=side*2.994
            box((x,.48,-.88),(.027,1.32,.57),self.black,bev=.023)
            for slot in range(12):
                box((x,.48+(slot-5.5)*.109,-.88),(.044,.056,.54),self.shell,bev=.012)
        for x in (-3.0,3.0):
            box((x,-.608,-.86),(.23,.11,.86),self.steel,bev=.023)
            for z in (-1.13,-.57):
                self.screw(x,-.694,z)
        label('SFP+',0,-.628,-.691,.104,self.mark)
        port_positions = (-2.52,-2.20,-1.88,-1.56,1.56,1.88,2.20,2.52)
        for number,x in enumerate(port_positions, start=1):
            box((x,-.636,-1.024),(.249,.035,.237),self.black,bev=.009)
            for side in (-1,1):
                box((x+side*.121,-.665,-1.024),(.027,.092,.246),self.edge,bev=.006)
                box((x,-.665,-1.024+side*.109),(.234,.092,.027),self.edge,bev=.006)
            box((x,-.661,-1.107),(.082,.066,.052),self.black,bev=.008)
            for j in range(8):
                xx=x+(j-3.5)*.021
                rod((xx,-.679,-.962),(xx,-.637,-.928),.005,self.gold)
            label(str(number),x,-.626,-1.211,.062,self.mark)

        lights=[]
        for index,x in enumerate(port_positions):
            for j in range(2):
                bulb=light_mat('Port status',self.green,.2)
                box((x+(j-.5)*.12,-.634,-.813),(.045,.012,.033),bulb,bev=.006)
                lights.append((index,j,bulb))

        loops=[]
        for index,(colour, rise, start, end, depth) in enumerate((
            (self.blue,1.83,-1.15,.65,.44), (self.warm,1.36,-.64,1.14,.71))):
            offset=.004 if index==1 else .0
            def path(q, h=rise, x0=start, x1=end, y=depth, z=offset):
                t=q*q*(3-2*q)
                bend=sin(pi*q)
                return (blend(x0,x1,t)+.11*sin(tau*q)*bend, -.935-y*bend**.70, -.87+h*bend**1.24+z)
            jacket=mat('Coloured connector boot',tuple(c*.40 for c in colour),.0,.35)
            optical_core=mat('Clear tinted jacket',tuple(blend(c,1,.17) for c in colour),.0,.23)
            window=shader(optical_core)
            window.inputs['Transmission Weight'].default_value=.77
            window.inputs['IOR'].default_value=1.46
            tree=optical_core.node_tree
            transparent=tree.nodes.new('ShaderNodeBsdfTransparent')
            mix=tree.nodes.new('ShaderNodeMixShader')
            mix.inputs[0].default_value=.59
            tree.links.new(window.outputs['BSDF'],mix.inputs[1])
            tree.links.new(transparent.outputs['BSDF'],mix.inputs[2])
            tree.links.new(mix.outputs[0],tree.nodes['Material Output'].inputs['Surface'])
            clear_start,clear_end=.045,.955
            curve('Clear patch lead jacket',[path(j/60) for j in range(61)],.032,optical_core)
            fibre=light_mat('Fibre core',colour,.19)
            curve('Fibre core',[path(j/60) for j in range(61)],.015,fibre)
            for port in (start,end):
                z=-.87+offset
                box((port,-.656,z),(.254,.16,.190),self.edge,bev=.021)
                box((port,-.77,z),(.191,.181,.153),self.steel,bev=.017)
                box((port,-.81,z+.091),(.128,.161,.037),jacket,bev=.011)
                for side in (-1,1):
                    box((port+side*.094,-.791,z),(.028,.111,.099),self.gold,bev=.009)
                cyl((port,-.881,z),.073,.109,self.black,n=32,bev=.016)
                for j in range(3):
                    ring((port,-.852-j*.025,z),.064-j*.006,.011,jacket)
            for phase,threshold in ((0,0),(.5,0),(1/3,.16),(2/3,.16),(1/6,.53),(5/6,.53)):
                material=light_mat('Data pulse',colour,3.7)
                pulse=curve('Moving data pulse',[path(.1+j*.02) for j in range(5)],.030,material)
                loops.append((index,phase,threshold,path,pulse,material,clear_start,clear_end))

        def pose(cycle, k):
            for index,phase,threshold,path,pulse,material,lo,hi in loops:
                travel=(cycle+phase)%1
                if index==1:
                    travel=1-travel
                visibility=1 if threshold==0 else max(0,min(1,(k-threshold)/.22))
                pulse.hide_render=visibility==0 or travel < lo-.035 or travel > hi+.035
                for j,knot in enumerate(pulse.data.splines[0].bezier_points):
                    q=travel+(j-2)*(.013+.005*k)*max(.15,visibility)
                    knot.co=path(max(lo,min(hi,q)))
                    knot.radius=(.24+.76*sin(pi*j/4))*max(.14,visibility)**.5 if lo<q<hi else .005
                fade=max(0,min(1,(travel-lo+.035)*19,(hi+.035-travel)*19))
                glow(material,fade*visibility*(3.45+1.35*k))
            clock=cycle*tau*2
            for port,index,bulb in lights:
                activity=(1+sin(clock+index*1.73+port))/2
                glow(bulb,.11+activity*(.25+.62*k))
        return pose


def configure_device(scene):
    device_type = os.getenv('EDITION_DEVICE', 'CPU')
    if device_type == 'CPU':
        return
    options = bpy.context.preferences.addons['cycles'].preferences
    options.compute_device_type = device_type
    options.refresh_devices()
    selected = False
    for device in options.devices:
        device.use = device.type == device_type and 'rx' in device.name.lower()
        selected |= device.use
        if device.use:
            print(f'EDIT Device {device.name}',flush=True)
    if not selected:
        raise RuntimeError('No matching discrete Cycles device')
    scene.cycles.device = 'GPU'

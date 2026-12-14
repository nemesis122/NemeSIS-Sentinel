"""Physical hardware geometry for the ten numbered concepts."""
from math import cos, pi, sin, tau

from mathutils import Vector

from hardware_preview_models import Studio, blend, box, brush, curve, cyl, glow, group, label, light_mat, mat, mesh, ring, rod, shader


class HardwareConcept(Studio):
    def __init__(self, concept):
        super().__init__('rack')
        width, elevation, center = {
            'server-psu':(7.05,4.15,-.19), 'hot-swap-ssd':(7.02,2.32,-.03),
            'hard-drive':(6.66,5.95,-.20), 'radial-blower':(6.43,1.68,-.03),
            'vapor-chamber':(7.03,2.87,-.36), 'fiber-patch':(7.03,2.23,-.19),
            'gpu-vrm':(7.00,3.48,-.09), 'ram-bank':(7.11,2.85,-.04),
            'server-coolant':(7.27,1.53,-.11), 'wafer-prober':(7.12,3.88,-.06)
        }[concept]
        camera=self.scene.camera
        camera.location=(.73,-12.80,elevation)
        direction=Vector((0,-.07,center))-camera.location
        camera.rotation_euler=direction.to_track_quat('-Z','Y').to_euler()
        camera.data.lens=direction.length*camera.data.sensor_width/width
        self.pcb=brush('Black solder-mask PCB',(.021,.040,.037),.26,.48,(9,9,15))
        self.polymer=brush('Graphite moulded PBT',(.032,.038,.045),.02,.40,(8,8,8))
        self.cover=brush('Charcoal powder coat',(.042,.048,.058),.39,.49,(7,7,7))

    def top_bolt(self,x,y,z,r=.069):
        cyl((x,y,z),r,.040,self.steel,axis='z',n=24,bev=.008)
        for angle in (pi/6,2*pi/3):
            groove=box((x,y,z+.022),(r*1.1,.012,.005),self.black,bev=.001)
            groove.rotation_euler.z=angle

    def top_board(self,w,d,z):
        box((0,0,z),(w,d,.081),self.pcb,bev=.041)
        for x in (-w/2+.17,w/2-.17):
            for y in (-d/2+.16,d/2-.16):
                ring((x,y,z+.041),.085,.011,self.gold,axis='z')
                self.top_bolt(x,y,z+.051,.057)

    def case(self,w,d,z,wall):
        box((0,.12,z),(w,d,.16),self.cover,bev=.062)
        for x in (-w/2+.10,w/2-.10):
            box((x,.12,z+wall*.5),(.18,d,wall),self.cover,bev=.035)
            box((x,.12,z+wall),(.21,d-.05,.057),self.steel,bev=.017)
            for y in (-d/2+.25,d/2-.03):
                self.top_bolt(x,y,z+wall+.043,.057)
        box((0,.05+d*.5,z+wall*.5),(w-.28,.14,wall),self.cover,bev=.028)

    def fan(self,x,y,z,r,blades=7):
        root=group('Impeller',(x,y,z))
        ring((x,y+.008,z),r,.045*r,self.edge)
        cyl((0,-.028,0),r*.24,.13,self.steel,root,n=40,bev=.018)
        cyl((0,-.10,0),r*.136,.04,self.cover,root,n=24,bev=.008)
        for j in range(blades):
            a=tau*j/blades
            def p(rad, angle, depth):
                return (r*rad*cos(a+angle),depth,r*rad*sin(a+angle))
            points=[p(.21,.05,-.042),p(.47,-.13,-.035),p(.74,-.34,-.021),p(.94,-.52,-.012),
                    p(.96,-.73,-.071),p(.70,-.68,-.103),p(.42,-.47,-.128),p(.22,-.18,-.123)]
            obj=mesh('Twisted impeller vane',points,[tuple(range(len(points)))],self.steel,root)
            obj.modifiers.new('Vane thickness','SOLIDIFY').thickness=.026*r
            bevel=obj.modifiers.new('Rounded vane edge','BEVEL'); bevel.width=.015*r;bevel.segments=2
        return root

    def status(self,pos,colour,dim=(.079,.023,.039)):
        source=light_mat('Activity LED',colour,.15)
        box(pos,dim,source,bev=.011)
        return source

    def voltage_bars(self,pos,count,colour):
        x,y,z=pos
        box((x+(.145*count-.145)/2,y+.034,z),(.145*count+.11,.07,.17),self.black,bev=.024)
        return [self.status((x+.145*i,y,z),colour,(.100,.028,.062)) for i in range(count)]

    @staticmethod
    def levels(segments,load):
        for i,light in enumerate(segments):
            glow(light,.10+1.70*max(0,min(1,load*len(segments)-i)))

    def server_psu(self):
        self.case(6.2,3.14,-1.18,.92)
        box((0,-1.50,-.67),(6.13,.16,1.04),self.cover,bev=.050)
        self.top_board(5.61,2.52,-1.01)
        box((-2.07,-1.598,-.64),(1.07,.048,.72),self.steel,bev=.046)
        box((-2.07,-1.632,-.62),(.88,.035,.57),self.black,bev=.053)
        for x,z in ((-2.30,-.64),(-1.82,-.64),(-2.06,-.48)):
            box((x,-1.657,z),(.075,.059,.14),self.steel,bev=.011)
        for row in range(5):
            for j in range(13):
                x=-1.19+j*.164+(row%2)*.082
                cyl((x,-1.587,-.97+row*.151),.060,.033,self.black,n=6,bev=.005)
        rotor=self.fan(1.91,-1.61,-.66,.428)
        for rad in (.15,.26,.36):
            ring((1.91,-1.747,-.66),rad,.014,self.cover)
        for x in (-2.88,2.87):
            for z in (-1.05,-.32): self.screw(x,-1.601,z,.059)
        for x in (-2.0,-1.39):
            cyl((x,.25,-.62),.247,.69,self.polymer,axis='z',n=48,bev=.042)
            cyl((x,.25,-.262),.236,.061,self.steel,axis='z',n=48,bev=.012)
            groove=box((x,.25,-.229),(.188,.019,.004),self.black,bev=.001)
            groove.rotation_euler.z=pi/4
        core=(-.27,.38,-.42)
        ring(core,.535,.169,self.polymer,axis='z')
        for i in range(21):
            angle=tau*i/21
            pts=[(core[0]+(.535+.183*cos(tau*j/12))*cos(angle),
                  core[1]+(.535+.183*cos(tau*j/12))*sin(angle),core[2]+.183*sin(tau*j/12)) for j in range(12)]
            wire=curve('Enamelled copper winding',pts,.037,self.copper)
            wire.data.splines[0].use_cyclic_u=True
        box((1.54,.25,-.86),(1.08,1.45,.14),self.steel,bev=.025)
        for i in range(9):
            box((1.54,.25+(i-4)*.158,-.63),(1.08,.057,.54),self.steel,bev=.014)
        for x in (-1.9,1.65):
            for wire in range(3):
                curve('Insulated supply wire',[(x,-.8,-.96),(x+wire*.11,-.40,-.78),(x+.42+wire*.09,.87,-.94)],.023,self.gold if wire==0 else self.polymer)
        lights=self.voltage_bars((-.78,-1.612,-.126),11,self.warm)

        def pose(cycle,k):
            rotor.rotation_euler.y=cycle*tau
            self.levels(lights,k)
        return pose

    def hot_swap_ssd(self):
        self.case(6.22,2.16,-1.12,2.11)
        box((0,.30,1.03),(6.23,1.81,.14),self.cover,bev=.07)
        lights=[]
        for i,z in enumerate((.39,-.58)):
            box((0,-.91,z),(5.86,.19,.83),self.black,bev=.080)
            front=-1.11-.55*i
            box((0,front+.23,z),(5.53,.84,.72),self.steel,bev=.045)
            box((0,front-.221,z),(5.29,.20,.61),self.polymer,bev=.055)
            for side in (-1,1):
                box((side*2.6,front+.11,z),(.08,.78,.56),self.edge,bev=.012)
                self.screw(side*2.77,-1.063,z-.25,.047)
            for j in range(7):
                vent=box((-2.12+j*.240,front-.33,z),(.095,.012,.28),self.black,bev=.020)
                vent.rotation_euler.y=-.37
            box((1.69,front-.34,z),(.95,.043,.33),self.black,bev=.042)
            latch=box((1.55,front-.38,z),(.60,.07,.30),self.steel,bev=.040)
            latch.rotation_euler.y=.15
            lights.append(self.status((2.24,front-.36,z),self.green if i==0 else self.warm,(.112,.030,.067)))
        bars=self.voltage_bars((-.43,-1.13,-1.06),7,self.blue)

        def pose(cycle,k):
            self.levels(bars,k)
            for i,light in enumerate(lights):
                activity=(1+sin(tau*(cycle*(i+2)+.14*i)))/2
                glow(light,.14+(.24+1.58*k)*activity**3)
        return pose

    def hard_drive(self):
        self.case(5.68,3.53,-.97,.52)
        box((0,-1.65,-.695),(5.62,.161,.54),self.cover,bev=.041)
        self.top_board(5.12,3.13,-.83)
        x,y=.68,.14
        platters=group('Spindle and disk pack',(x,y,0))
        disc=brush('Polished magnetic platter',(.43,.47,.51),.96,.22,(4,4,1))
        for z in (-.63,-.545,-.464):
            cyl((0,0,z),1.36,.054,disc,platters,axis='z',n=112,bev=.015)
            ring((0,0,z+.022),1.31,.009,self.edge,platters,axis='z')
        cyl((0,0,-.386),.33,.18,self.steel,platters,axis='z',n=56,bev=.033)
        cyl((0,0,-.275),.17,.058,self.edge,platters,axis='z',n=48,bev=.014)
        for n in range(6):
            a=tau*n/6
            cyl((.242*cos(a),.242*sin(a),-.288),.034,.025,self.black,platters,axis='z',n=14,bev=.005)
        pivot=(-1.75,-.73,-.36)
        actuator=group('Head carriage',pivot)
        cyl(pivot,.288,.23,self.shell,axis='z',n=52,bev=.019)
        cyl((0,0,.135),.217,.080,self.steel,actuator,axis='z',n=36,bev=.011)
        arm=[(-.16,-.12,0),(.33,-.16,0),(1.24,-.073,0),(1.73,-.031,0),(1.72,.056,0),(.53,.14,0),(-.18,.16,0)]
        head=mesh('Machined read-write actuator arm',arm,[tuple(range(len(arm)))],self.edge,actuator)
        head.modifiers.new('Arm thickness','SOLIDIFY').thickness=.073
        edge=head.modifiers.new('Arm radius','BEVEL');edge.width=.028;edge.segments=3
        box((1.65,0,-.059),(.23,.091,.035),self.gold,actuator,bev=.010)
        box((-2.23,.46,-.62),(.66,1.34,.34),self.shell,bev=.094)
        for i in range(5):
            curve('Flexible actuator ribbon',[( -2.44+i*.038,-.59,-.60),(-2.49+i*.038,.04,-.43),(-2.27+i*.038,.38,-.38)],.010,self.gold)
        lights=self.voltage_bars((-.41,-1.75,-.72),6,self.warm)

        def pose(cycle,k):
            platters.rotation_euler.z=tau*cycle
            actuator.rotation_euler.z=.24+(.10+.24*k)*(.64*sin(2*tau*cycle)+.36*cos(3*tau*cycle))
            self.levels(lights,k)
        return pose

    def radial_blower(self):
        x=-.46
        self.base(5.66,-1.38)
        volute=[]
        for j in range(69):
            t=j/69
            a=tau*t-.38
            radius=1.18+.28*t
            volute.append((x+radius*cos(a),radius*sin(a)))
        outline=[(x+1.08,-.87),(x+2.50,-.42),(x+2.50,.91),(x+1.00,1.25),*volute[17:61]]
        case=mesh('Spiral blower body',[(xx,.58,zz) for xx,zz in outline],[tuple(range(len(outline)))],self.cover)
        case.modifiers.new('Cast housing depth','SOLIDIFY').thickness=.70
        bevel=case.modifiers.new('Cast edges','BEVEL');bevel.width=.057;bevel.segments=3
        cyl((x,.17,-.03),1.27,.272,self.black,n=86,bev=.054)
        ring((x,.018,-.03),1.235,.105,self.cover)
        ring((x,-.042,-.03),1.141,.029,self.steel)
        rotor=self.fan(x,-.07,-.03,1.08,9)
        for j in range(8):
            angle=tau*j/8
            self.screw(x+1.24*cos(angle),-.079,-.03+1.24*sin(angle),.073)
        box((1.96,-.05,.32),(.57,.29,1.28),self.steel,bev=.053)
        box((1.96,-.213,.35),(.43,.047,1.04),self.black,bev=.036)
        ribbons=[]
        for j in range(4):
            source=light_mat('Airflow trace',(.42,.66,.82),.2)
            thread=curve('Exit air trace',[(2.01,j*.04,.09),(2.09,j*.04,.33),(2.01,j*.04,.53)],.010,source)
            ribbons.append((thread,source))

        def pose(cycle,k):
            rotor.rotation_euler.y=cycle*tau
            for i,(thread,source) in enumerate(ribbons):
                thread.location.z=-.17+.41*((cycle+i/4)%1)
                thread.location.y=-.247
                glow(source,.05+k*(1+.35*sin(tau*(cycle+i/4))))
        return pose

    def vapor_chamber(self):
        self.base(6.55,-1.02)
        box((0,0,-.712),(1.88,1.24,.46),self.steel,bev=.043)
        box((0,.11,-.38),(6.04,2.03,.22),self.copper,bev=.085)
        box((0,.13,.293),(6.04,2.03,.198),self.copper,bev=.082)
        box((0,.98,-.062),(6.02,.25,.56),self.copper,bev=.058)
        for x in (-2.82,2.82):
            box((x,.03,-.062),(.36,1.89,.56),self.steel,bev=.047)
            for y in (-.65,.63): self.top_bolt(x,y,.412,.077)
        wick=brush('Sintered copper wick',(.48,.228,.103),.59,.64,(8,8,8))
        for z in (-.228,.139):
            box((0,-.103,z),(5.30,1.46,.108),wick,bev=.040)
        for j in range(16):
            box((-.74+.097*j,-.637,-.178),(.042,.087,.045),self.gold,bev=.010)
        pulses=[]
        for side in (-1,1):
            for lane in range(4):
                m=light_mat('Heat spreading across the wick',self.blue,.5)
                line=box((0,-.857,-.14+lane*.035),(.27,.014,.017),m,bev=.008)
                pulses.append((side,lane,line,m))

        def pose(cycle,k):
            for side,lane,line,source in pulses:
                p=(cycle+lane/4)%1
                line.location.x=side*(.08+2.24*p)
                heat=max(0,min(1,k-.22*p))
                shader(source).inputs['Emission Color'].default_value=(*[blend(a,b,heat) for a,b in zip(self.blue,self.warm)],1)
                glow(source,(.22+1.75*k)*sin(pi*p))
        return pose

    def fiber_patch(self):
        self.case(6.44,1.57,-.90,1.12)
        box((0,.20,.24),(6.34,1.53,.12),self.cover,bev=.045)
        box((0,-.693,-.33),(6.33,.16,.96),self.cover,bev=.059)
        plug=brush('Blue LC optical adapter',(.025,.159,.283),.23,.31)
        for x in (-3.00,3.00):
            box((x,-.788,-.34),(.26,.095,.90),self.steel,bev=.038)
            for z in (-.60,-.10): self.screw(x,-.838,z,.061)
        for j in range(11):
            for z in (-.565,-.139):
                x=(j-5)*.466
                box((x,-.791,z),(.355,.084,.296),self.black,bev=.022)
                box((x,-.838,z),(.324,.070,.223),plug,bev=.024)
                for xx in (x-.072,x+.072):
                    box((xx,-.881,z),(.103,.030,.116),self.black,bev=.014)
                    box((xx,-.902,z+.073),(.107,.036,.032),self.steel,bev=.006)
        tracks=[]
        for i,colour in enumerate((self.blue,self.warm)):
            x=-.52+.52*i
            def path(t, xx=x, row=i): return (xx+.87*t, -.91-.39*sin(pi*t), -.14-(.820-.12*row)*sin(pi*t))
            cable=light_mat('Tinted fibre jacket',colour,.25)
            curve('LC fibre jumper',[path(j/30) for j in range(31)],.028,cable)
            for end in (0,1):
                xx,yy,zz=path(end)
                box((xx,yy-.032,zz),(.122,.159,.142),plug,bev=.024)
                for ridge in range(4): ring((xx,yy-.079-.029*ridge,zz),.048,.008,self.polymer)
            for lane in range(4):
                light=light_mat('Optical packet',colour,2.8)
                obj=curve('Packet light',[path(.35+j*.02) for j in range(5)],.025,light)
                tracks.append((i,lane,path,obj,light))

        def pose(cycle,k):
            for i,lane,path,obj,m in tracks:
                t=(cycle+lane*.25)%1
                if i: t=1-t
                for j,knot in enumerate(obj.data.splines[0].bezier_points):
                    knot.co=path(max(.008,min(.992,t+(j-2)*.018)))
                    knot.radius=.21+.79*sin(pi*j/4)
                glow(m,(1.6+2*k)*sin(pi*t)*(1 if lane%2==0 else .10+.90*k))
        return pose

    def gpu_vrm(self):
        # Upright module: the actual circuit, packages and terminals lie behind the fin stack.
        box((0,.20,-.08),(6.05,.17,2.63),self.pcb,bev=.096)
        for x in (-2.82,2.82):
            for z in (-1.25,1.09):
                ring((x,.101,z),.098,.018,self.gold)
                self.screw(x,.060,z,.072)
        box((0,.04,.65),(5.30,.27,1.04),self.shell,bev=.041)
        for i in range(7):
            box((0,-.12,.25+i*.136),(5.32,.29,.052),self.steel,bev=.012)
        pads=[]
        for i in range(6):
            x=(i-2.5)*.782
            box((x,.026,-.289),(.64,.269,.525),self.cover,bev=.063)
            box((x,-.118,-.293),(.49,.054,.407),self.polymer,bev=.040)
            box((x,-.017,-.856),(.42,.122,.343),self.black,bev=.027)
            for dx in (-.13,0,.13):
                box((x+dx,-.038,-1.078),(.050,.068,.117),self.gold,bev=.008)
            for j in range(3):
                curve('Copper PCB routing',[(x+.045*j,.104,-1.124),(x-.187+.045*j,.104,-1.283),(x-.36+.045*j,.104,-1.283)],.009,self.copper)
            pads.append(self.status((x,-.271,.204),self.warm,(.234,.041,.031)))

        def pose(cycle,k):
            for i,led in enumerate(pads):
                pulse=(1+sin(tau*cycle+i*.78))/2
                shader(led).inputs['Emission Color'].default_value=(*[blend(a,b,k) for a,b in zip(self.blue,self.warm)],1)
                glow(led,.09+1.68*k*pulse)
        return pose

    def ram_bank(self):
        self.base(6.36,-1.00)
        self.top_board(5.96,2.38,-.86)
        for i in range(4):
            y=.62-i*.44
            z=.27+.095*(3-i)
            box((0,y,-.74),(5.45,.22,.145),self.black,bev=.022)
            box((0,y,z-.34),(5.28,.098,1.14),self.pcb,bev=.038)
            box((0,y-.073,z-.205),(5.15,.144,.78),self.cover,bev=.051)
            box((0,y-.057,z+.235),(4.96,.209,.081),self.steel,bev=.022)
            for x in (-2.39,2.39):
                for j in range(4):
                    fin=box((x-cos(pi if x<0 else 0)*j*.126,y-.160,z-.105),(.057,.070,.37),self.shell,bev=.010)
                    fin.rotation_euler.y=.48 if x<0 else -.48
                box((x*1.119,y,-.66),(.129,.24,.30),self.steel,bev=.026)
            for j in range(32):
                box(((j-15.5)*.149,y-.062,z-.88),(.067,.016,.089),self.gold,bev=.004)
        segments=self.voltage_bars((1.17,-1.052,-.894),10,self.blue)

        def pose(cycle,k):
            self.levels(segments,k)
            for i,light in enumerate(segments):
                flicker=max(0,sin(tau*cycle-i*.68))**3
                glow(light,.09+max(0,min(1,k*len(segments)-i))*(1.2+.70*flicker))
        return pose

    def server_coolant(self):
        box((.78,.20,-.10),(3.93,.75,2.49),self.cover,bev=.152)
        box((.80,-.212,-.11),(3.66,.156,2.22),self.copper,bev=.143)
        box((.80,-.307,-.11),(3.47,.109,2.08),self.shell,bev=.153)
        for x in (-.68,2.31):
            for z in (-.93,.70): self.screw(x,-.391,z,.10)
        pipe=mat('Transparent polymer inspection hose',(.052,.39,.59),0,.19)
        shader(pipe).inputs['Transmission Weight'].default_value=.36
        passes=[]
        for j,z in enumerate((-.53,.35)):
            for x,radius,d in ((-1.37,.23,.19),(-1.60,.19,.27),(-1.86,.177,.26)):
                cyl((x,-.02,z),radius,d,self.steel,axis='x',n=48,bev=.026)
            for x in (-1.49,-1.76,-1.96):ring((x,-.02,z),.179,.021,self.edge,axis='x')
            def path(t,zz=z,idx=j): return (-1.97-1.39*t,-.02-.11*t,zz-(.66-.15*idx)*t*t)
            curve('Coolant feed hose',[path(i/24) for i in range(25)],.139,pipe)
            for lane in range(5):
                m=light_mat('Coolant motion in transparent section',self.blue,.65)
                point=cyl(path(.16),.029,.036,m,axis='x',n=16,bev=.015)
                passes.append((j,lane,path,point,m))

        def pose(cycle,k):
            for row,lane,path,obj,m in passes:
                t=(cycle+lane*.20)%1
                if row: t=1-t
                obj.location=path(t)
                shader(m).inputs['Emission Color'].default_value=(*[blend(a,b,k*.76 if row else 0) for a,b in zip(self.blue,self.warm)],1)
                glow(m,(.18+2.1*k)*sin(pi*t))
        return pose

    def wafer_prober(self):
        self.base(6.54,-1.36)
        cyl((0,-.29,-.96),2.17,.48,self.cover,axis='z',n=112,bev=.075)
        ring((0,-.29,-.714),2.05,.055,self.steel,axis='z')
        wafer=mat('Diffractive silicon',(.14,.25,.26),.83,.24)
        shader(wafer).inputs['Thin Film Thickness'].default_value=330
        cyl((0,-.29,-.667),1.94,.074,wafer,axis='z',n=112,bev=.023)
        dies=[]
        for col in range(-8,9):
            for row in range(-8,9):
                if col*col+row*row>63:continue
                m=light_mat('Lithography die',(.08,.24,.31),0)
                base=shader(m)
                base.inputs['Metallic'].default_value=.66
                base.inputs['Thin Film Thickness'].default_value=255+(col+row+16)*8
                box((col*.223,-.29+row*.223,-.622),(.204,.202,.011),m,bev=.003)
                dies.append((col,row,m))
        for x in (-2.68,2.68):
            box((x,.92,-.161),(.38,.50,2.23),self.cover,bev=.038)
            box((x,.91,-1.17),(.66,.77,.175),self.steel,bev=.032)
            for z in (-.89,.63):self.screw(x,.653,z,.066)
        for z in (.68,.88):rod((-2.66,.69,z),(2.66,.69,z),.063,self.steel)
        box((0,.81,.80),(5.24,.28,.34),self.cover,bev=.022)
        carriage=group('Wafer probe carriage',(0,.68,.80))
        box((0,-.18,-.015),(.69,.46,.53),self.steel,carriage,bev=.052)
        box((0,-.495,-.14),(.45,.42,.48),self.shell,carriage,bev=.041)
        cyl((0,-.672,-.394),.185,.153,self.steel,carriage,axis='z',n=46,bev=.021)
        for j in (-1,0,1):
            rod((.09*j,-.674,-.465),(.066*j,-.688,-.644),.012,self.gold,carriage)

        def pose(cycle,k):
            x=(.61+.77*k)*sin(tau*cycle)
            carriage.location.x=x
            carriage.location.z=.73+.05*cos(2*tau*cycle)
            for col,row,m in dies:
                distance=abs(col*.223-x)+abs(row*.223-.28)
                glow(m,max(0,1-distance*4.5)*(.7+1.2*k))
        return pose

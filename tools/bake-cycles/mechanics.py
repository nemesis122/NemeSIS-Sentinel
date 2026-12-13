import bpy as b, os,sys
from math import *
from mathutils import Vector as V
from pathlib import Path
out=Path(os.environ['MECH_OUT'])
N=48
T=tau
names=['Piston Compressor','Spur Gearbox','Pumpjack','Reel to Reel','Belt Drive','Desk Fan','Steam Engine','V Twin','Marine Propeller','Metronome']
def mat(name,color,metal=.85,rough=.24):
 m=b.data.materials.new(name); m.diffuse_color=(*color,1);m.use_nodes=True
 p=m.node_tree.nodes.get('Principled BSDF')
 for k,v in [('Base Color',(*color,1)),('Metallic',metal),('Roughness',rough)]:p.inputs[k].default_value=v
 return m
def setup(i):
 global sc,steel,black,gold,iron,red,blue,ivory,rubber,copper,wood,green,cam
 b.ops.wm.read_factory_settings(use_empty=True)
 sc=b.context.scene;sc.render.engine='CYCLES';sc.cycles.samples=int(os.getenv('SPP','16' if i in (10,11) else '8'));sc.cycles.max_bounces=6 if i>=10 else 4;sc.cycles.use_denoising=True;sc.cycles.use_animated_seed=False
 sc.render.use_persistent_data=True;sc.render.resolution_x=sc.render.resolution_y=int(os.getenv('SIZE','432'));sc.render.resolution_percentage=100
 sc.render.fps=24;sc.frame_end=N;sc.render.film_transparent=True;sc.render.image_settings.file_format='PNG';sc.render.image_settings.color_mode='RGBA';sc.render.image_settings.compression=12
 sc.view_settings.view_transform='AgX';sc.view_settings.look='AgX - Medium High Contrast'
 world=b.data.worlds.new('Studio');sc.world=world;world.use_nodes=True
 nt=world.node_tree;env=nt.nodes.new('ShaderNodeTexEnvironment');env.image=b.data.images.load(str(Path(__file__).parent/'hdri'/'studio.exr'));env.image.pack()
 bg=nt.nodes['Background'];nt.links.new(env.outputs[0],bg.inputs[0]);bg.inputs[1].default_value=.65
 steel=mat('Nickel',(.59,.65,.71),.94,.21);black=mat('Blued steel',(.045,.055,.069),.8,.29);iron=mat('Machined steel',(.21,.25,.3),.92,.31)
 gold=mat('Brass',(.82,.46,.135),.87,.25);copper=mat('Copper',(.72,.21,.076),.9,.22)
 red=mat('Oxide red',(.39,.03,.011),.38,.27);blue=mat('Petrol enamel',(.016,.105,.15),.43,.25)
 green=mat('Jade enamel',(.022,.215,.158),.32,.24);ivory=mat('Ivory',(.81,.76,.58),.16,.29)
 rubber=mat('Rubber',(.012,.014,.016),0,.46);wood=mat('Mahogany',(.25,.052,.014),.17,.26)
 b.ops.object.camera_add();cam=b.context.object;sc.camera=cam;cam.data.type='ORTHO'
 view()
 for pos,power,size,color in [((-4,-5,6),620,4,(1,.89,.75)),((4,-3,2),360,3,(.69,.84,1)),((-1,3,4),720,3,(.93,.97,1))]:
  b.ops.object.light_add(type='AREA',location=pos);o=b.context.object;o.data.energy=power;o.data.shape='RECTANGLE';o.data.size=size;o.data.size_y=size*.52;o.data.color=color;o.rotation_euler=(-V(pos)).to_track_quat('-Z','Y').to_euler()
def view(size=4.9,x=3,z=2,center=0):
 cam.location=(x,-11,z);cam.rotation_euler=(V((0,0,center))-cam.location).to_track_quat('-Z','Y').to_euler();cam.data.ortho_scale=size
def group(name,pos,parent=None):
 o=b.data.objects.new(name,None);sc.collection.objects.link(o);o.parent=parent;o.location=pos;o.empty_display_size=.12;return o
def finish(m,parent,bev=0):
 o=b.context.object;o.parent=parent;o.data.materials.append(m)
 if bev:
  mod=o.modifiers.new('Edge radius','BEVEL');mod.width=bev;mod.segments=3;mod.harden_normals=True
  o.modifiers.new('Normals','WEIGHTED_NORMAL')
 return o
def box(pos,dim,m,par=None,bev=.035):
 b.ops.mesh.primitive_cube_add(size=1,location=pos);o=b.context.object
 for v in o.data.vertices:v.co.x*=dim[0];v.co.y*=dim[1];v.co.z*=dim[2]
 return finish(m,par,bev)
def cyl(pos,r,d,m,par=None,axis='y',n=64,bev=.015):
 b.ops.mesh.primitive_cylinder_add(vertices=n,radius=r,depth=d,location=pos,rotation={'x':(0,pi/2,0),'y':(pi/2,0,0),'z':(0,0,0)}[axis])
 for p in b.context.object.data.polygons:p.use_smooth=len(p.vertices)==4 and n>10
 return finish(m,par,bev)
def ring(pos,r,w,m,par=None,axis='y'):
 b.ops.mesh.primitive_torus_add(major_radius=r,minor_radius=w,major_segments=80,minor_segments=12,location=pos,rotation={'x':(0,pi/2,0),'y':(pi/2,0,0),'z':(0,0,0)}[axis])
 for p in b.context.object.data.polygons:p.use_smooth=True
 return finish(m,par)
def rod(a,bp,r,m,par=None):
 v=V(bp)-V(a);o=cyl((V(a)+V(bp))/2,r,v.length,m,par,'z',24,.008);o.rotation_euler=v.to_track_quat('Z','Y').to_euler();return o
def key(o,j,attr='rotation_euler'):
 o.keyframe_insert(data_path=attr,frame=j+1)
def spin(o,turns=1,offset=0):
 for j in (0,N):
  o.rotation_euler.y=offset+turns*T*j/N;key(o,j)
def hub(x,y,z,r,par=None):
 cyl((x,y,z),r,.1,iron,par);cyl((x,y-.065,z),r*.68,.06,steel,par,n=6);cyl((x,y-.1,z),r*.31,.025,black,par)
def wheel(par,r,m,spokes=6):
 ring((0,0,0),r*.91,.09*r,m,par);ring((0,-.04*r,0),.97*r,.032*r,steel,par)
 for k in range(spokes):
  a=T*k/spokes;rod((0,0,0),(.91*r*sin(a),0,.91*r*cos(a)),.053*r,m,par)
 cyl((0,0,0),.22*r,.23*r,m,par);hub(0,-.13*r,0,.15*r,par)
def base(z,w,d,m):
 box((0,0,z),(w,d,.22),m,bev=.065);box((0,0,z-.13),(w*.98,d*.95,.07),iron)
 for x in [-w*.41,w*.41]:
  for y in [-d*.36,d*.36]:
   cyl((x,y,z+.13),.08,.06,steel,axis='z',n=6);cyl((x,y,z-.215),.13,.11,rubber,axis='z')
def motor(v=False):
 view(5.25 if v else 5.05,3.8,2.8,.05)
 base(-1.87,3.3 if v else 2.55,1.8,black if v else blue)
 center=-.87
 cyl((0,.28,center),.96,.86,iron);cyl((0,-.17,center),.87,.11,black)
 crank=group('Crankshaft',(0,-.31,center));spin(crank)
 wheel(crank,.83,steel if v else red,5)
 cyl((0,-.21,.425),.083,.45,iron,crank)
 for n,angle in enumerate([-.66,.66] if v else [0]):
  frame=group('Cylinder axis',(0,0,center));frame.rotation_euler.y=angle
  box((0,.4,1.67),(.89,.13,1.93),black,frame)
  for x in [-.46,.46]:
   box((x,.04,1.84),(.12,.87,1.56),iron,frame)
   for j in range(10):box((x*1.13,.04,1.24+j*.144),(.24,1,.052),steel,frame,.012)
   rod((x,-.46,1.15),(x,-.46,2.7),.032,gold,frame)
  box((0,.04,2.7),(1.22,1.03,.22),black if v else blue,frame,.06)
  for x in [-.4,.4]:cyl((x,-.22,2.85),.1,.1,steel,frame,'z',6)
  cyl((0,.02,2.9),.15,.2,gold,frame,'z',8)
  piston=group('Piston',(0,0,0),frame);cyl((0,0,0),.39,.54,steel,piston,'z')
  for h in [.04,.12,.2]:ring((0,0,h),.388,.017,black,piston,'z')
  cyl((0,-.42,-.1),.075,.57,iron,piston)
  hub(0,-.38,-.1,.102,piston)
  link=group('Connecting rod',(0,0,0),frame)
  box((0,0,.77),(.18,.13,1.54),gold if not v else steel,link)
  box((0,-.065,.77),(.074,.014,1.04),iron,link)
  hub(0,-.07,0,.175,link);hub(0,-.07,1.54,.13,link)
  for j in range(N+1):
   f=j*T/N-angle;x=.425*sin(f);z=.425*cos(f);h=sqrt(1.54**2-x*x)
   piston.location.z=z+h+.1;link.location=(x,-.52-.16*n,z);link.rotation_euler.y=atan2(-x,h)
   for o in [piston,link]:key(o,j,'location')
   key(link,j)
def save(i):
 for action in b.data.actions:
  for fc in action.fcurves:
   for k in fc.keyframe_points:k.interpolation='LINEAR'
 sc.frame_set(1);sc.render.filepath='//frames/'+str(i)+'_'
 b.ops.wm.save_as_mainfile(filepath=str(out/(str(i)+' '+names[i]+'.blend')),compress=True)
def render(i,start=1,end=N):
 sc.render.filepath=str(out/'frames'/f'{i}_')
 sc.frame_start=start;sc.frame_end=end
 b.ops.render.render(animation=True)

def main():
 for num in os.environ['MECH_IDS']:
  i=int(num,16);setup(i)
  if i in [0,7]:motor(i==7)
  else:models[i]()
  save(i);render(i,1,int(os.getenv('RENDER_END','48')))


def gear(par,r,n,m):
 # The pitch is shared by both wheels. Teeth narrow towards the tip.
 verts=[];faces=[]
 for j in range(n):
  for f,h in [(-.5,-.096),(-.32,-.096),(-.18,.085),(.18,.085),(.32,-.096)]:
   a=T*(j+f)/n
   for rr,y in [(r+h,-.165),(r+h,.165),(r-.24,.165),(r-.24,-.165)]:
    verts.append((rr*sin(a),y,rr*cos(a)))
 for j in range(len(verts)//4):
  for k in range(4):
   x=j*4;y=(x+4)%len(verts);l=(k+1)%4;faces.append((x+k,y+k,y+l,x+l))
 mesh=b.data.meshes.new('Toothed rim');mesh.from_pydata(verts,[],faces);mesh.update()
 o=b.data.objects.new('Gear '+str(n),mesh);sc.collection.objects.link(o);o.parent=par;mesh.materials.append(m)
 mod=o.modifiers.new('Chamfer','BEVEL');mod.width=.012;mod.segments=2
 for k in range(6):
  a=k*T/6;rod((0,0,0),((r-.19)*sin(a),0,(r-.19)*cos(a)),.091,m,par)
 ring((0,-.159,0),r-.175,.019,steel,par);cyl((0,0,0),.27,.41,m,par)
 hub(0,-.24,0,.2,par)
def gears():
 view(5.15,3.9,3.4,-.1);base(-1.69,4.1,1.65,green)
 for x,z,r,n,m,rate,phase in [(-.78,-.12,1.26,28,gold,1,0),(1.11,-.12,.63,14,steel,-2,0)]:
  box((x,.41,(z-1.64)/2),(.53,.45,1.7+z),green)
  cyl((x,.36,z),.4,.54,green);cyl((x,0,z),.15,.66,iron)
  g=group('Spindle',(x,-.33,z));gear(g,r,n,m);spin(g,rate,phase)
  cyl((x,-.7,z),.098,.19,black)
def reels():
 view(4.95,2.3,1.65)
 box((0,0,0),(3.96,1.03,3.4),wood,bev=.125);box((0,-.53,0),(3.76,.12,3.27),iron,bev=.08)
 box((0,-.61,.46),(3.62,.08,2.16),black)
 box((0,-.62,-1.05),(3.62,.07,.89),steel)
 for x in [-.91,.91]:
  reel=group('Tape reel',(x,-.80,.61));spin(reel,1,0 if x<0 else .5)
  cyl((0,0,0),.822,.18,rubber,reel)
  ring((0,-.115,0),.82,.036,steel,reel)
  ring((0,-.105,0),.725,.055,iron,reel)
  for j in range(3):
   f=T*j/3;arm=box((.42*sin(f),-.118,.42*cos(f)),(.31,.055,.69),steel,reel,.025);arm.rotation_euler.y=f
   cyl((.24*sin(f),-.16,.24*cos(f)),.042,.04,black,reel)
  cyl((0,-.13,0),.29,.09,steel,reel);hub(0,-.21,0,.16,reel)
  s=1 if x>0 else -1
  rod((s*1.714,-.8,.46),(s*1.48,-.8,-.41),.023,copper)
  cyl((s*1.39,-.79,-.36),.13,.29,steel);hub(s*1.39,-.96,-.36,.063)
  cyl((s*1.37,-.77,-1.09),.285,.23,black);cyl((s*1.37,-.91,-1.09),.237,.08,steel)
  box((s*1.37,-.961,-.96),(.021,.015,.14),black)
  box((s*.47,-.69,-1.06),(.82,.13,.49),black);box((s*.47,-.766,-1.06),(.72,.028,.39),ivory)
  for j in range(11):
   f=(j-5)*.118;rod((s*.47+.38*sin(f),-.794,-1.38+.38*cos(f)),(s*.47+.45*sin(f),-.794,-1.38+.45*cos(f)),.009,black if j<8 else red)
  needle=group('VU meter',(s*.47,-.808,-1.24));box((0,0,.159),(.016,.02,.318),red,needle)
  for j in range(N+1):needle.rotation_euler.y=.59*sin(T*j/N*3+s)+.22*sin(7*T*j/N);key(needle,j)
 rod((-1.41,-.8,-.479),(1.41,-.8,-.479),.021,copper)
 box((0,-.8,-.38),(1.53,.39,.35),iron)
 for j in range(7):box(((j-3)*.182,-1,-.376),(.137,.09,.177),red if j==1 else black)
def belt():
 view(5.35,3.25,3.4,-.16);base(-1.58,4.36,1.97,blue)
 for x,r,speed in [(-1.12,1,1),(1.12,.5,2)]:
  box((x,.38,-.8),(.56,.55,1.54),blue);cyl((x,.35,0),.42,.62,blue)
  cyl((x,.12,0),.18,1,steel)
  g=group('Pulley',(x,-.36,0));spin(g,speed)
  wheel(g,r,gold if x<0 else steel)
  for y in [-.13,.13]:ring((0,y,0),r-.035,.041,iron,g)
  hub(x,-.62,0,.145)
  for j in range(5):box((x,.37,-.53-.164*j),(.69,.68,.042),steel)
 a=asin(.5/2.24)
 for y in [-.41,-.31]:
  for k in [-1,1]:
   rod((-1.12+sin(a),y,k*cos(a)),(1.12+.5*sin(a),y,k*.5*cos(a)),.056,rubber)
  for x,r,f1,f2 in [(-1.12,1,pi-a,T+a),(1.12,.5,a,pi-a)]:
   for j in range(32):
    def pt(i):f=f1+(f2-f1)*i/32;return(x+r*sin(f),y,r*cos(f))
    rod(pt(j),pt(j+1),.056,rubber)
def metronome():
 view(5.58,3.1,2.5,-.08)
 base(-1.97,2.95,1.75,wood)
 for x in [-1,1]:
  o=box((x*.915,0,0),(.19,1.28,4.05),wood,bev=.055);o.rotation_euler.y=-x*.29
  rod((x*1.49,-.65,-1.89),(x*.35,-.65,1.95),.025,gold)
 for z,w in [(-1.58,2.78),(1.95,.83)]:box((0,0,z),(w,1.32,.31 if z>0 else .69),wood)
 box((0,.48,0),(.79,.19,3.87),wood)
 box((0,-.25,.38),(.52,.13,2.99),ivory)
 for j in range(33):
  z=-.94+j*.084;box((0,-.329,z),(.43 if j%4==0 else .25,.013,.017),black)
 for i in range(5):
  z=-1.79+.094*i;box((0,-.677,z),(1.1,.03,.025),gold)
 arm=group('Pendulum',(0,-.71,-1.21));box((0,0,1.47),(.068,.062,3.05),steel,arm)
 box((0,0,1.86),(.43,.21,.46),gold,arm,.045);box((0,-.123,1.86),(.29,.03,.065),black,arm)
 hub(0,-.79,-1.21,.223);cyl((1.56,0,-1.6),.09,.51,gold,axis='x');ring((1.83,0,-1.6),.16,.038,gold)
 for j in range(N+1):arm.rotation_euler.y=.52*sin(j*T/N);key(arm,j)
models={1:gears,3:reels,4:belt,9:metronome}


def rotor(marine):
 view(5.6 if marine else 5.15,5.1 if marine else 3.6,2.38,-.2 if marine else -.11)
 if marine:
  base(-2.32,3.5,2.15,black)
  box((0,.78,-1.13),(.51,.39,2.26),iron)
  cyl((0,.78,0),.52,.82,blue);cyl((0,.31,0),.46,.22,steel)
  cyl((0,0,0),.21,1.19,iron)
 else:
  base(-2,2.4,1.66,green)
  cyl((0,.4,-1.05),.185,1.74,green,axis='z')
  cyl((0,.4,-1.76),.33,.28,gold,axis='z')
  cyl((0,.4,.26),.57,1.13,green)
  for j in range(5):ring((0,.5+j*.078,.26),.567,.023,black)
  cyl((0,-.17,.26),.25,.42,iron)
  for y,r in [(-.3,1.72),(-.58,1.69),(-.76,1.46),(-.85,1.08),(-.89,.65)]:ring((0,y,.26),r,.025,steel)
  for j in range(16):
   a=T*j/16
   def pt(y,r):return (r*sin(a),y,.26+r*cos(a))
   rod(pt(-.11,.51),pt(-.31,1.72),.013,iron)
   rod(pt(-.31,1.72),pt(-.58,1.69),.021,steel)
   rod(pt(-.58,1.69),pt(-.84,1.17),.016,steel)
   rod(pt(-.84,1.17),pt(-.92,.23),.014,steel)
  cyl((0,-.932,.26),.294,.067,green);ring((0,-.976,.26),.258,.021,gold)
 shaft=group('Propeller shaft',(0,-.486,0 if marine else .26));spin(shaft)
 for k in range(3 if marine else 4):
  verts=[];faces=[]
  for j in range(25):
   u=j/24;rad=.24+u*(1.74 if marine else 1.34)
   w=(.74 if marine else .64)*sqrt(max(.003,1-((u-.60)/.401)**2)) if u>.6 else .13+(.61 if marine else .51)*sin(u/.60*pi/2)
   pitch=(.99-.61*u) if marine else .19
   for l in range(11):
    v=l/5-1;verts.append((v*w*cos(pitch)+.36*u*u,w*v*sin(pitch)+.06*(1-v*v),rad))
    if j*l>0:
     a=j*11+l;faces.append((a-12,a-11,a,a-1))
  mesh=b.data.meshes.new('Twisted blade');mesh.from_pydata(verts,[],faces);mesh.update()
  for f in mesh.polygons:f.use_smooth=True
  o=b.data.objects.new('Blade',mesh);sc.collection.objects.link(o);o.parent=shaft;o.rotation_euler.y=T*k/(3 if marine else 4)
  mesh.materials.append(gold if marine else ivory)
  o.modifiers.new('Blade thickness','SOLIDIFY').thickness=.06 if marine else .022
  mod=o.modifiers.new('Rounded edge','BEVEL');mod.width=.016;mod.segments=3
 cyl((0,0,0),.385,.83 if marine else .34,gold if marine else black,shaft)
 hub(0,-.46 if marine else -.2,0,.26,shaft)
def pump():
 view(5.85,3.7,2.65,-.12)
 base(-1.9,5.15,1.84,black)
 for y in [-.35,.35]:
  for x in [-.89,.89]:rod((x,y,-1.8),(0,y,1.03),.098,blue)
  rod((-.56,y,-.7),(.56,y,-.7),.079,blue)
 cyl((0,0,1.03),.23,1.07,steel)
 beam=group('Walking beam',(0,0,1.03))
 for z in [-.13,.13]:box((-.12,0,z),(3.84,.55,.061),red,beam)
 box((-.12,0,0),(3.82,.197,.23),red,beam)
 box((-1.98,0,-.15),(.45,.7,1.18),red,beam,.105)
 for y in [-.32,.32]:
  for k in range(3):cyl((-1.97,y,-.52+k*.37),.05,.09,steel,beam,n=6)
 hub(0,-.55,1.03,.16)
 cyl((1.51,-.44,0),.078,.96,iron,beam)
 box((1.51,0,-1.36),(1.24,.87,.81),blue)
 cyl((1.51,0,-.95),.38,1.05,iron)
 crank=group('Counterbalance',(1.51,-.6,-.95));spin(crank)
 box((0,0,0),(.24,.21,1.27),red,crank)
 box((0,0,-.46),(.9,.29,.48),red,crank,.1);hub(0,-.167,0,.134,crank)
 link=group('Pitman',(0,0,0));box((0,0,.99),(.098,.097,1.98),steel,link)
 for z in [0,1.98]:hub(0,-.07,z,.102,link)
 cyl((-2.04,0,-1.43),.17,.77,blue,axis='z')
 cyl((-2.04,0,-1.04),.23,.12,steel,axis='z')
 plunger=group('Polished rod',(0,0,0))
 cyl((0,0,-.99),.044,2.03,steel,plunger,'z')
 for j in range(N+1):
  f=T*j/N;x=1.51+.52*sin(f);z=-.95+.52*cos(f);d=hypot(x,z-1.03)
  a=atan2(z-1.03,x)+acos((1.51**2+d*d-1.98**2)/(2*1.51*d))
  beam.rotation_euler.y=-a;key(beam,j)
  link.location=(x,-.78,z);link.rotation_euler.y=atan2(1.51*cos(a)-x,1.03+1.51*sin(a)-z)
  key(link,j,'location');key(link,j)
  plunger.location=(-2.04,0,.92-2.04*sin(a));plunger.scale.z=(plunger.location.z+1.29)/2;key(plunger,j,'location');key(plunger,j,'scale')
def steam():
 view(5.85,3.55,3.8,-.29);base(-1.7,5,2.03,green)
 for x in [-1.93,-1.16,.95]:
  box((x,.04,-1.11),(.34,.63,1.07),green)
 cyl((.95,.31,-.25),.38,.89,green);cyl((.95,-.19,-.25),.16,1.26,steel)
 g=group('Flywheel',(.95,-.52,-.25));spin(g);wheel(g,1.31,red,8)
 ring((0,0,0),1.255,.073,steel,g)
 cyl((-1.59,-.32,-.25),.49,1.18,gold,axis='x')
 for x in [-2.17,-1.02]:
  cyl((x,-.32,-.25),.557,.14,iron,axis='x')
  for j in range(8):
   a=T*j/8;cyl((x,-.32+.47*cos(a),-.25+.47*sin(a)),.043,.19,steel,axis='x',n=6)
 box((-1.56,-.32,.26),(.69,.62,.26),green)
 rod((-1.56,-.32,.38),(-1.56,-.32,.93),.095,copper)
 rod((-1.56,-.32,.93),(-1.56,.68,.93),.095,copper)
 rod((-1.56,.68,.93),(-1.56,.68,-1.6),.095,copper)
 for z in [-.61,.11]:rod((-1.05,-.53,z),(.12,-.53,z),.047,iron)
 pist=group('Crosshead',(0,0,0));box((0,0,0),(.27,.43,.38),iron,pist)
 cyl((-.49,.117,0),.086,1.02,steel,pist,'x')
 link=group('Conrod',(0,0,0));box((0,0,.72),(.134,.102,1.44),gold,link)
 for z in [0,1.44]:hub(0,-.07,z,.133,link)
 for j in range(N+1):
  f=T*j/N;x=.95+.4*sin(f);z=.4*cos(f);h=sqrt(1.44**2-z*z)
  pist.location=(x-h,-.437,-.25);key(pist,j,'location')
  link.location=(x-h,-.759,-.25);link.rotation_euler.y=atan2(h,z);key(link,j,'location');key(link,j)
models.update({2:pump,5:lambda:rotor(False),6:steam,8:lambda:rotor(True)})


names.extend(['Vortex Column','Tidal Globe','Chrome Pendulum','Regatta Chronograph','Cardan Gyroscope'])
def crystal():
 m=mat('Borosilicate',(.83,.94,1),.28,.085)
 nt=m.node_tree;mix=nt.nodes.new('ShaderNodeMixShader');fr=nt.nodes.new('ShaderNodeLayerWeight')
 fr.inputs['Blend'].default_value=.28
 nt.links.new(fr.outputs['Facing'],mix.inputs[0]);nt.links.new(nt.nodes.new('ShaderNodeBsdfTransparent').outputs[0],mix.inputs[1])
 nt.links.new(nt.nodes.get('Principled BSDF').outputs[0],mix.inputs[2]);nt.links.new(mix.outputs[0],nt.nodes['Material Output'].inputs[0])
 return m
def ball(pos,r,m,par=None,n=40):
 b.ops.mesh.primitive_uv_sphere_add(segments=n,ring_count=n//2,radius=r,location=pos)
 for p in b.context.object.data.polygons:p.use_smooth=True
 return finish(m,par)
def foot(z,r):
 for h,d,k,m in [(0,.14,1,black),(.1,.09,.99,steel),(.19,.11,.92,iron),(.267,.04,.88,gold),(.34,.12,.84,black),(.42,.06,.8,steel)]:
  cyl((0,0,z+h),k*r,d,m,axis='z',n=96)
def water(globe):
 view(5.22,3,2.65,-.04)
 glass=crystal();liquid=mat('Aquamarine',(.005,.235 if globe else .31,.46 if globe else .34),.14,.115)
 p=liquid.node_tree.nodes['Principled BSDF'];p.inputs['Transmission Weight'].default_value=.47;p.inputs['IOR'].default_value=1.333
 p.inputs['Coat Weight'].default_value=.48
 if globe:
  foot(-1.98,1.46)
  ball((0,0,.02),1.77,glass,n=96)
  ring((0,0,.02),1.94,.082,steel)
  for x in [-1,1]:cyl((x*1.826,0,.02),.155,.36,gold,axis='x')
  cyl((0,0,1.84),.143,.21,gold,axis='z')
  ring((0,0,-1.423),.998,.065,steel,axis='z')
  for j in range(19):
   a=(j-9)*pi/22;rod((1.91*sin(a),-.074,.02+1.91*cos(a)),(1.97*sin(a),-.074,.02+1.97*cos(a)),.016,black)
 else:
  foot(-2.12,1.49)
  cyl((0,0,.02),1.125,3.44,glass,axis='z',n=96)
  for z,r,d,m in [(1.78,1.26,.19,steel),(1.92,1.18,.11,black),(2,1.09,.064,gold),(2.069,1.03,.085,iron)]:
   cyl((0,0,z),r,d,m,axis='z',n=96)
  for j in range(4):
   a=T*j/4;x=1.22*cos(a);y=1.22*sin(a)
   rod((x,y,-1.93),(x,y,1.82),.056,steel)
   cyl((x,y,1.91),.098,.11,gold,axis='z',n=6)
  for k in range(13):
   z=k*.227-1.36;rod((-.64,-.94,z),(-.64+(.23 if k%3==0 else .12),-1.06,z),.016,ivory)
 # Closed mesh with a travelling free surface and a small meniscus.
 g=group('Fluid',(0,0,.02))
 verts=[];faces=[];n=96
 for j in range(43):
  for k in range(n):
   a=T*k/n
   if j<=22:
    if globe:
     q=.035+(pi/2-.035)*j/22;r=1.73*sin(q);z=-1.73*cos(q)
    else:r=1.086;z=-1.685+2.14*j/22
   else:
    r=(1.73 if globe else 1.086)*(43-j)/21;z=0 if globe else .455
   if j>=20:
    f=(j-20)/2 if j<22 else 1
    z+=f*((.064*cos(3*a+4*r)*r if globe else -.79*exp(-3*r*r)+.1*r*sin(3*a-4*r))+.055*exp(-abs(j-22)*2))
   verts.append((r*cos(a),r*sin(a),z))
   if j:
    t=j*n+k;u=j*n+(k+1)%n;faces.append((t-n,u-n,u,t))
 faces.append(tuple(reversed(range(n))));faces.append(tuple(range(42*n,43*n)))
 mesh=b.data.meshes.new('Water surface');mesh.from_pydata(verts,[],faces);mesh.update()
 for q in mesh.polygons:q.use_smooth=True
 o=b.data.objects.new('Liquid',mesh);sc.collection.objects.link(o);o.parent=g;mesh.materials.append(liquid)
 for j in range(N+1):
  a=T*j/N;g.rotation_euler=(.055*cos(a) if globe else 0,.19*sin(a) if globe else 0,a);key(g,j)
 for j in range(19):
  q=ball((0,0,0),.025+.046*(j%6)/5,glass,n=16)
  for k in range(N+1):
   f=(k/N+j*.618)%1;a=T*f+j*21;r=(.6+.9*f if globe else .87)
   q.location=(r*cos(a),r*sin(a),-1.43+(1.05 if globe else 1.65)*f)
   q.scale=(sin(pi*f),)*3;key(q,k,'location');key(q,k,'scale')
 if not globe:
  g=group('Impeller',(0,0,-1.42));cyl((0,0,0),.21,.29,steel,g,'z')
  for j in range(6):
   a=j*T/6;blade=box((.56*cos(a),.56*sin(a),0),(.74,.096,.26),gold,g);blade.rotation_euler=(.5,0,a)
  for j in [0,N]:g.rotation_euler.z=j*T/N;key(g,j)
models.update({10:lambda:water(False),11:lambda:water(True)})


def pendulum():
 view(5.29,2.6,2.5,-.08)
 foot(-2.15,1.65)
 for x in [-1.28,1.28]:
  cyl((x,.12,-.03),.102,3.4,steel,axis='z')
  for z in [-1.61,1.52]:
   cyl((x,.12,z),.175,.23,black,axis='z')
   ring((x,.12,z),.173,.021,gold,axis='z')
 box((0,.12,1.72),(3.14,.53,.25),iron,bev=.09)
 box((0,.12,1.88),(2.84,.37,.082),gold)
 pivot=group('Pendulum spindle',(0,-.42,1.62))
 cyl((0,-.15,1.62),.294,.68,steel);hub(0,-.52,1.62,.185)
 for x in [-.074,.074]:rod((x,0,0),(x,0,-2.38),.036,gold,pivot)
 ball((0,0,-2.47),.57,steel,pivot,n=64)
 for z in [-1.88,-3.05]:cyl((0,0,z),.125,.106,gold,pivot,'z')
 ring((0,0,-2.47),.57,.021,gold,pivot,'z')
 for j in range(28):
  def arc(k):
   a=(k-14)*.028;return (3.10*sin(a),-.015,1.62-3.10*cos(a))
  rod(arc(j),arc(j+1),.074,iron)
 for x in [-.87,.87]:
  rod((x,0,-1.74),(x,0,-1.36),.052,gold)
 for j in range(29):
  a=(j-14)*.028;r=3.14
  rod((r*sin(a),-.085,1.62-r*cos(a)),((r-.13)*sin(a),-.085,1.62-(r-.13)*cos(a)),.015,gold if j%7==0 else steel)
 for j in range(N+1):pivot.rotation_euler.y=.366*sin(T*j/N);key(pivot,j)
def chrono():
 view(5,2.3,1.88)
 navy=mat('Midnight blue',(.014,.037,.076),.36,.38)
 cyl((0,0,0),2.12,.63,steel);cyl((0,-.31,0),2.02,.15,black)
 ring((0,-.334,0),2.025,.079,steel)
 cyl((0,-.397,0),1.87,.08,navy);ring((0,-.438,0),1.865,.034,gold)
 for j in range(60):
  a=j*T/60
  tick=box((1.688*sin(a),-.463,1.688*cos(a)),(.091 if j%5==0 else .025,.05,.246 if j%5==0 else .104),gold if j%5==0 else ivory,bev=.009);tick.rotation_euler.y=a
 for x,z,n in [(-.83,0,1),(.83,0,2),(0,-.91,3)]:
  cyl((x,-.458,z),.475,.056,black);ring((x,-.499,z),.466,.021,steel)
  for k in range(12):
   a=k*T/12;rod((x+.32*sin(a),-.511,z+.32*cos(a)),(x+.405*sin(a),-.511,z+.405*cos(a)),.013,ivory)
  g=group('Register',(x,-.542,z));spin(g,n,1.06*n)
  box((0,0,.132),(.032,.029,.361),gold,g,.008);cyl((0,-.02,0),.061,.066,steel,g)
 for j,txt in enumerate(['12','60']):
  b.ops.object.text_add(location=(0,-.48,1.19-j*.46),rotation=(pi/2,0,0))
  ob=b.context.object;ob.data.body=txt;ob.data.align_x='CENTER';ob.data.align_y='CENTER';ob.data.size=.43-j*.14;ob.data.extrude=.008;finish(ivory,None)
 for idx,(length,a) in enumerate([(1.12,-1.03),(1.49,1.03),(1.71,2.2)]):
  g=group('Hand',(0,-.59-.056*idx,0));g.rotation_euler.y=a
  if idx==2:spin(g,1,a)
  box((0,0,(length-.23)/2),(.12 if idx<2 else .037,.036,length+.23),gold if idx<2 else red,g,.013)
  if idx<2:box((0,-.026,length*.63),(.05,.019,length*.58),ivory,g,.006)
  else:ring((0,0,-.28),.081,.023,red,g)
 hub(0,-.776,0,.151)
 for z in [-.86,0,.86]:
  x=sqrt(2.1**2-z*z)
  cyl((x+.135,0,z),.136,.34,steel,axis='x')
  cyl((x+.277,0,z),.195,.115,gold if z==0 else iron,axis='x')
def gyro():
 view(5.25,3.8,2.68,-.06)
 foot(-2.18,1.68)
 ring((0,0,.14),1.94,.092,iron)
 outer=group('Cardan outer',(0,0,.14))
 ring((0,0,0),1.68,.083,steel,outer)
 inner=group('Cardan inner',(0,0,0),outer)
 ring((0,0,0),1.406,.08,gold,inner)
 for k in [-1,1]:
  cyl((k*1.817,0,.14),.15,.467,steel,axis='x')
  cyl((0,0,k*1.546),.128,.38,iron,outer,'z')
  cyl((k*1.234,0,0),.1,.47,steel,inner,'x')
 cyl((0,0,0),.103,2.65,steel,inner,'x')
 rotor=group('Flywheel',(0,0,0),inner)
 for x in [-.143,.143]:ring((x,0,0),1,.094,steel,rotor,'x')
 ring((0,0,0),1,.105,copper,rotor,'x')
 for k in range(6):
  a=T*k/6;rod((0,0,0),(0,.98*sin(a),.98*cos(a)),.072,blue,rotor)
 cyl((0,0,0),.268,.54,gold,rotor,'x')
 for j in range(N+1):
  f=T*j/N;outer.rotation_euler.x=.72*sin(f);inner.rotation_euler.z=.86*cos(f);rotor.rotation_euler.x=f*2
  for ob in [outer,inner,rotor]:key(ob,j)
models.update({12:pendulum,13:chrono,14:gyro})
main()

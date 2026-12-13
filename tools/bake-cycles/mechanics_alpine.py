import bpy as b, random, os
from mathutils import Vector as V, noise
from math import *
from pathlib import Path
root=Path(os.environ['MECH_OUT']).resolve()
out=root
source=Path.cwd()/'tools'/'bake-cycles'/'mechanics.py'
os.environ['MECH_OUT']=str(root)
g={'__file__':str(source)}
exec(compile(source.read_text(encoding='utf-8').rsplit('main()',1)[0],str(source),'exec'),g)
g['setup'](15)
sc=g['sc'];mat=g['mat'];cam=g['cam']
def aimed(target):
 cam.rotation_euler=(V(target)-cam.location).to_track_quat('-Z','Y').to_euler()
cam.location=(5.9,-9.5,6.0);aimed((0,.25,1.06));cam.data.ortho_scale=10.55
sc.render.resolution_x=320;sc.render.resolution_y=256;sc.cycles.samples=9
sc.cycles.max_bounces=9
sc.render.threads_mode='FIXED';sc.render.threads=int(os.getenv('RENDER_THREADS','6'))
sc.render.use_persistent_data=True
data=[(level/6,0,0,0) for level in range(7) for frame in range(32)]
phases=[tau*frame/32 for level in range(7) for frame in range(32)]
sc.frame_end=len(data)
sc.view_settings.look='AgX - Medium High Contrast'
rng=random.Random(88)
def material(name,colors,scale,rough=.8,bumps=.13):
 m=mat(name,colors[0],0,rough);nt=m.node_tree
 p=nt.nodes['Principled BSDF']
 n=nt.nodes.new('ShaderNodeTexNoise');n.inputs['Scale'].default_value=scale;n.inputs['Detail'].default_value=5;n.inputs['Roughness'].default_value=.72
 coord=nt.nodes.new('ShaderNodeTexCoord');nt.links.new(coord.outputs['Object'],n.inputs['Vector'])
 ramp=nt.nodes.new('ShaderNodeValToRGB');cr=ramp.color_ramp
 cr.elements[0].position=.19;cr.elements[0].color=(*colors[0],1)
 cr.elements[1].position=.77;cr.elements[1].color=(*colors[-1],1)
 if len(colors)>2:cr.elements.new(.53).color=(*colors[1],1)
 nt.links.new(n.outputs['Fac'],ramp.inputs[0]);nt.links.new(ramp.outputs[0],p.inputs['Base Color'])
 bump=nt.nodes.new('ShaderNodeBump');bump.inputs['Strength'].default_value=.5;bump.inputs['Distance'].default_value=bumps
 nt.links.new(n.outputs['Fac'],bump.inputs['Height']);nt.links.new(bump.outputs[0],p.inputs['Normal'])
 return m
stone=material('Alpine gneiss',[(.027,.037,.043),(.097,.129,.131),(.195,.198,.179)],5.6)
grass=material('Alpine grass and moss',[(.033,.047,.021),(.08,.133,.045),(.22,.26,.086)],5.8)
shore=material('Wet pebble beach',[(.05,.065,.06),(.18,.188,.15),(.35,.31,.24)],18)
lake=material('Clear glacial lake',[(.004,.027,.029),(.009,.106,.121),(.024,.186,.165)],4.2,.105,.022)
p=lake.node_tree.nodes['Principled BSDF'];p.inputs['IOR'].default_value=1.333;p.inputs['Coat Weight'].default_value=.42
white=material(' aerated cold water',[(.027,.10,.12),(.24,.46,.53),(.81,.90,.93)],12,.19,.014)
spray=mat('Foam',(.62,.77,.77),0,.3)
pine=material('Mountain spruce',[(.015,.035,.021),(.03,.072,.038),(.085,.135,.062)],15)
trunk=mat('Pine bark',(.11,.075,.044),0,.9)
def mesh(name,verts,faces,mats):
 d=b.data.meshes.new(name);d.from_pydata(verts,[],faces);d.update()
 ob=b.data.objects.new(name,d);sc.collection.objects.link(ob)
 for m in mats:d.materials.append(m)
 return ob
def land(x,y):
 # The central basin is below the shore. Steep bedrock rises at its upper end.
 r=hypot(x/3.39,(y+.65)/2.02)
 edge=min(1,max(0,(r-.78)/.21))
 back=(1+tanh((y-1.5)*3.8))/2
 back*=2.15+.53*sin(x*1.76+.5)+.24*cos(x*3.02)
 bed=-.43+edge*.68+max(0,r-.97)*.14
 n=noise.fractal(V((x*.82,y*.83,.71)),1.05,2.25,5)
 return bed+back+(.13+edge*.44+n*.18)*n
def island_boundary(t):
 return 1+.025*cos(t*9)+.025*sin(4*t)+.04*sin(t*3+.7)
vs=[];fs=[];N=161
for j in range(N):
 t=tau*j/N
 for i in range(65):
  r=i/64*island_boundary(t)
  x=4.13*r*cos(t);y=3.45*r*sin(t)+.15
  vs.append((x,y,land(x,y)+.46*max(0,(i/64-.82)/.18)**2))
for j in range(N):
 for i in range(64):
  a=j*65+i;c=((j+1)%N)*65+i
  fs.append((a,a+1,c+1,c))
hill=mesh('Alpine basin and waterfall cliff',vs,fs,[stone,grass,shore])
for p in hill.data.polygons:
 pts=[V(vs[v]) for v in p.vertices];c=sum(pts,V((0,0,0)))/4
 slope=abs(p.normal.z)
 p.material_index=2 if c.z<.34 else (1 if slope>.69 and noise.noise(c*1.45)>.01 and abs(c.x)>.52 else 0)
 if c.z>2.25 and slope>.72:p.use_smooth=True
# A subdivided water mesh allows the ripples to intersect the surrounding shore.
nw=112; nr=36
wv=[(3.42*j/nr*cos(tau*i/nw),-.59+2.09*j/nr*sin(tau*i/nw),.18) for j in range(nr+1) for i in range(nw)]
wf=[(j*nw+i,(j+1)*nw+i,(j+1)*nw+(i+1)%nw,j*nw+(i+1)%nw) for j in range(nr) for i in range(nw)]
surface=mesh('Lake surface and impact waves',wv,wf,[lake])
for p in surface.data.polygons:p.use_smooth=True
def wave_shape(ob, points, fn):
 ob.shape_key_add(name='Rest mesh')
 for f,((k,*_),phase) in enumerate(zip(data,phases),1):
  shape=ob.shape_key_add(name=f'Surface {f:02d}')
  for i,p in enumerate(points):
   shape.data[i].co=fn(i,p,k,phase)
  for frame,value in [(f-1,0),(f,1),(f+1,0)]:
   shape.value=value
   shape.keyframe_insert('value',frame=frame)
def ripple(i,p,k,phase):
 x,y,z=p
 d=hypot(x+.50,y-.80)
 edge=min(1,(nr-i//nw)/5)
 z+=edge*(.013+.027*k)*sin(15*d-2*phase)*exp(-d*.98)*min(1,d*12)
 z+=edge*.005*sin(6*x+8*y-phase)
 return x,y,z
wave_shape(surface,wv,ripple)
vs=[];faces=[]
for j in range(58):
 u=j/57
 if u<.22:
  q=u/.22;y=2.48-.88*q;z=land(-.37,y)+.072
 else:
  q=(u-.22)/.78;y=1.6-.82*q;z=(land(-.37,1.6)+.08)*(1-q**1.15)+.2*q**1.15
 x=-.37+.14*sin(u*5);width=.21+.11*u+.18*u**5
 for i in range(17):
  v=(i-8)/8
  vs.append((x+width*v,y,z))
  if i and j:
   a=j*17+i;faces.append((a,a-1,a-18,a-17))
fall=mesh('Waterfall over rock ledge',vs,faces,[white])
for p in fall.data.polygons:p.use_smooth=True
def current(i,p,k,phase):
 x,y,z=p;u=(i//17)/57;v=(i%17-8)/8
 taper=sin(pi*u)**.55 if 0<u<1 else 0
 x+=v*k*(.13+.39*u**.7)
 y+=taper*(.023+.05*k)*sin(50*u+9*v-4*phase)
 z+=taper*.021*sin(35*u+12*v-3*phase)
 return x,y,z
wave_shape(fall,vs,current)
# Advect the fine vertical foam streaks downhill independently of the broad flow.
nt=white.node_tree
noise_node=next(node for node in nt.nodes if node.type=='TEX_NOISE')
coord=noise_node.inputs['Vector'].links[0].from_socket
stretch=nt.nodes.new('ShaderNodeVectorMath');stretch.operation='MULTIPLY'
stretch.inputs[1].default_value=(2.7,1.25,.34)
nt.links.new(coord,stretch.inputs[0])
advection=nt.nodes.new('ShaderNodeVectorMath');advection.operation='ADD'
nt.links.new(stretch.outputs['Vector'],advection.inputs[0])
nt.links.new(advection.outputs['Vector'],noise_node.inputs['Vector'])
for f,phase in enumerate(phases,1):
 advection.inputs[1].default_value=(.01*sin(phase*3),.05*sin(phase),.16*cos(phase))
 advection.inputs[1].keyframe_insert('default_value',frame=f)
for i in range(72):
 direction=pi+rng.uniform(.08,pi-.08)
 speed=rng.uniform(.40,1.33)
 offset=rng.random()
 radius=rng.uniform(.008,.027)
 b.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=radius)
 o=b.context.object
 o.name='Waterfall spray'
 o.data.materials.append(spray)
 for f,((k,*_),phase) in enumerate(zip(data,phases),1):
  u=(phase/tau+offset)%1
  distance=u*speed*(.62+.76*k)
  o.location=(-.51+distance*cos(direction),.79+distance*sin(direction),.186+sin(pi*u)*speed*(.12+.32*k))
  visible=max(.04, sin(pi*u)**.75)
  o.scale=(visible*1.26,visible,visible*.60)
  key=g['key']
  key(o,f-1,'location');key(o,f-1,'scale')

for i in range(94):
 x=rng.uniform(-3.8,3.8);y=rng.uniform(-2.7,3.2)
 z=land(x,y)
 if (x/4.0)**2+((y-.15)/3.30)**2>.96 or z<.37 or (abs(x+.35)<.70 and y>.5):continue
 h=rng.uniform(.29,.79)*(1 if y<1 else .88)
 b.ops.mesh.primitive_cone_add(vertices=8,radius1=.037*h,radius2=.027*h,depth=h,location=(x,y,z+h*.45))
 b.context.object.data.materials.append(trunk)
 for k in range(4):
  rr=h*(.24-.034*k);z1=z+h*(.26+.17*k)
  b.ops.mesh.primitive_cone_add(vertices=9,radius1=rr,radius2=.009,depth=h*(.53-.052*k),location=(x,y,z1+h*.235))
  ob=b.context.object;ob.rotation_euler.z=rng.random()*tau
  for v in ob.data.vertices:
   v.co.x*=rng.uniform(.82,1.13);v.co.y*=rng.uniform(.81,1.14);v.co.z+=rng.uniform(-.03,.03)*h
  ob.data.materials.append(pine)
sc.frame_set(1)
b.context.preferences.filepaths.save_version=0
sc.render.filepath='//frames/Bergsee_'
b.ops.wm.save_as_mainfile(filepath=str(out/'Bergsee-Wasserfall.blend'),compress=True)
sc.render.filepath=str(root/'frames'/'alpine_')
b.ops.render.render(animation=True)

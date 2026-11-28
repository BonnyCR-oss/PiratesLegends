"""Handcrafted tropical geometry. Run in Blender. Exported units are metres."""
import bpy, math, random, os, json
from mathutils import Vector
ROOT='/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends'
OUT=ROOT+'/Assets/_PirateLegends/Art/Environment/IslandNature/Models'
os.makedirs(OUT,exist_ok=True)
scene=bpy.data.scenes.new('Bahia_Alba_Nature_Studio');bpy.context.window.scene=scene
previewmat=bpy.data.materials.new('Nature_VertexPalette');previewmat.use_nodes=True
bsdf=next(n for n in previewmat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
attr=previewmat.node_tree.nodes.new('ShaderNodeVertexColor');attr.layer_name='Color'
previewmat.node_tree.links.new(attr.outputs['Color'],bsdf.inputs['Base Color']);bsdf.inputs['Roughness'].default_value=.86
exports=[]
class MeshBuilder:
 def __init__(self):self.v=[];self.f=[];self.c=[]
 def face(self,vs,color):
  idx=len(self.v);self.v.extend([tuple(v) for v in vs]);self.f.append(tuple(range(idx,idx+len(vs))));self.c.extend([color]*len(vs))
 def tube(self,points,radii,colors,sides=7):
  rings=[]
  for j,p in enumerate(points):
   p=Vector(p);d=Vector(points[min(j+1,len(points)-1)])-Vector(points[max(0,j-1)])
   d.normalize();u=d.cross(Vector((0,1,0))).normalized();v=d.cross(u).normalized()
   rings.append([p+(u*math.cos(i*math.tau/sides)+v*math.sin(i*math.tau/sides))*radii[j] for i in range(sides)])
  for j in range(len(rings)-1):
   for i in range(sides):
    color=colors[j] if isinstance(colors,list) else colors
    self.face([rings[j][i],rings[j][(i+1)%sides],rings[j+1][(i+1)%sides],rings[j+1][i]],color)
  self.face(rings[-1],colors[-1] if isinstance(colors,list) else colors)
 def leaf(self,base,direction,length,width,rise,droop,color,steps=4,wind=.9):
  base=Vector(base);d=Vector(direction).normalized();side=Vector((-d.y,d.x,0)).normalized()
  if steps==1:
   mid=base+d*(length*.5)+Vector((0,0,rise*math.sin(math.pi*.375)-droop*.25))
   tip=base+d*length+Vector((0,0,rise*math.sin(math.pi*.75)-droop))
   col=tuple(c*.96 for c in color)+(wind*.7,)
   self.face([base,mid-side*width,tip],col);self.face([base,tip,mid+side*width],col)
   return
  rows=[]
  for i in range(steps+1):
   t=i/steps;c=base+d*(length*t)+Vector((0,0,rise*math.sin(t*math.pi*.75)-droop*t*t))
   w=width*math.sin(math.pi*t)**.65
   rows.append([c-side*w,c+Vector((0,0,w*.20)),c+side*w])
  for i in range(steps):
   t=(i+.5)/steps;col=tuple(min(1,c*(.78+.30*t)) for c in color)+(wind*(.25+.75*t),)
   self.face([rows[i][0],rows[i+1][0],rows[i+1][1],rows[i][1]],col)
   self.face([rows[i][1],rows[i+1][1],rows[i+1][2],rows[i][2]],tuple(c*.94 for c in col[:3])+(col[3],))
 def export(self,name):
  node_name=name.replace('_LOD0','_Near').replace('_LOD1','_Far')
  m=bpy.data.meshes.new(node_name);m.from_pydata(self.v,[],self.f);m.update()
  colors=m.color_attributes.new(name='Color',type='FLOAT_COLOR',domain='CORNER')
  for p in m.polygons:
   for loop in p.loop_indices:colors.data[loop].color=self.c[m.loops[loop].vertex_index]
  o=bpy.data.objects.new(node_name,m);scene.collection.objects.link(o);m.materials.append(previewmat)
  bpy.ops.object.select_all(action='DESELECT');o.select_set(True);bpy.context.view_layer.objects.active=o
  bpy.ops.export_scene.fbx(filepath=OUT+'/'+name+'.fbx',use_selection=True,object_types={'MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',colors_type='LINEAR')
  exports.append({'name':name,'triangles':sum(len(p.vertices)-2 for p in m.polygons)})
  return o

def palm(variant,lod):
 rng=random.Random(91+variant);b=MeshBuilder();height=[7.6,8.5,6.4][variant];lean=[1.4,2.2,-1.0][variant]
 rings=17 if lod==0 else 9;points=[];radii=[];colors=[]
 for i in range(rings):
  t=i/(rings-1);points.append((lean*t*t,.30*math.sin(t*2.7),height*t))
  radii.append((.24*(1-t)+.105*t)*(1.12 if i%2==0 else .96))
  shade=.82 if i%2 else 1.13;colors.append((.29*shade,.185*shade,.095*shade,0))
 b.tube(points,radii,colors,8 if lod==0 else 6)
 crown=Vector(points[-1]);count=11 if lod==0 else 8
 for j in range(count):
  a=j*math.tau/count+rng.uniform(-.12,.12);d=Vector((math.cos(a),math.sin(a),0));side=Vector((-d.y,d.x,0))
  length=rng.uniform(3.1,4.3);rise=rng.uniform(.6,1.6);droop=rng.uniform(1.7,2.7)
  def center(t):return crown+d*(length*t)+Vector((0,0,rise*math.sin(t*math.pi*.85)-droop*t*t))
  stemsteps=8 if lod==0 else 5
  b.tube([center(i/stemsteps) for i in range(stemsteps+1)],[.045*(1-i/stemsteps)+.009 for i in range(stemsteps+1)],(.25,.32,.065,.65),4 if lod==0 else 3)
  pairs=13 if lod==0 else 7
  color=[(.115,.27,.045),(.17,.32,.055),(.21,.31,.05)][j%3]
  for i in range(pairs):
   t=.10+i/(pairs-1)*.85;span=.92*math.sin(t*math.pi)**.55
   for sign in (-1,1):
    direction=(side*sign*.85+d*.52).normalized()
    b.leaf(center(t),direction,span,.105 if lod==0 else .16,.10,.28,color,2 if lod==0 else 1,.45+.5*t)
 # Compact crown and coconuts, integrated geometry and materials.
 b.tube([crown-Vector((0,0,.22)),crown+Vector((0,0,.40))],[.24,.12],(.21,.28,.06,.25),7)
 if lod==0:
  for j in range(3):
   a=j*2.1;pos=crown+Vector((math.cos(a)*.23,math.sin(a)*.23,-.28))
   b.tube([pos-Vector((0,0,.16)),pos,pos+Vector((0,0,.15))],[.06,.17,.06],(.25,.18,.065,.1),6)
 return b.export(f'Palm_{variant}_LOD{lod}')

for variant in range(3):
 for lod in range(2):palm(variant,lod)

def rock(variant,lod):
 rng=random.Random(751+variant);b=MeshBuilder()
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3 if lod==0 else 2,radius=1)
 temp=bpy.context.object;mesh=temp.data
 # Stratified fractured shapes: asymmetrical sides, clipped sloping crowns,
 # broad geological planes, and a wider buried base instead of smooth spheres.
 ratios=[(1.25,.92,1.15),(1.55,.85,.62),(.86,.95,1.55),(1.40,1.08,.86)][variant]
 for v in mesh.vertices:
  x,y,z=v.co;warp=1+.10*math.sin(x*7.3+y*4.8+variant)+.07*math.cos(z*9.1-x*3.7)
  x=x*warp+.13*z;y=y*warp+.09*math.sin(z*5+variant)
  z=min(z,.61+.19*x-.09*y);z=max(z,-.72+.12*x)
  # Angular fault line and layered ledges.
  x+=.12 if z>.05 else -.04
  z=(z+.75)*ratios[2];v.co=(x*ratios[0],y*ratios[1],z)
 for p in mesh.polygons:
  vs=[mesh.vertices[i].co.copy() for i in p.vertices];height=sum(v.z for v in vs)/len(vs)
  shade=.88+rng.random()*.19;layer=.92+.08*math.sin(height*13+variant)
  base=(.31,.335,.31) if variant!=1 else (.38,.365,.31)
  dirt=max(0,1-height/.55)
  col=tuple(base[i]*shade*layer*(1-dirt*.22) for i in range(3))+(0,)
  b.face(vs,col)
 bpy.data.objects.remove(temp,do_unlink=True)
 return b.export(f'Rock_{variant}_LOD{lod}')
for variant in range(4):
 for lod in range(2):rock(variant,lod)

def plant(kind,lod):
 rng=random.Random(672+kind);b=MeshBuilder()
 if kind==0: # Arching tropical fern with distinct paired pinnae.
  for j in range(7 if lod==0 else 5):
   a=j*math.tau/7+.15;d=Vector((math.cos(a),math.sin(a),0));side=Vector((-d.y,d.x,0));length=rng.uniform(.8,1.3)
   for k in range(7 if lod==0 else 4):
    t=.1+k/(6 if lod==0 else 3)*.8;c=d*length*t+Vector((0,0,.15+.75*math.sin(t*2.0)))
    for sign in (-1,1):b.leaf(c,(side*sign*.8+d*.45),.30*math.sin(t*math.pi)**.5,.06,.03,.08,(.11,.255,.05),1,.4+.6*t)
 elif kind==1: # Broad glossy understory rosette, ridge and curved leaf tips.
  for j in range(8 if lod==0 else 5):
   a=j*2.4;d=Vector((math.cos(a),math.sin(a),0))
   b.leaf((0,0,.02),d,rng.uniform(.7,1.35),rng.uniform(.19,.30),rng.uniform(.7,1.2),.22,(.09,.235,.065),5 if lod==0 else 2)
 elif kind==2: # Wind-swept grass: real tapered blades, no alpha cards.
  for j in range(20 if lod==0 else 9):
   a=rng.random()*math.tau;d=Vector((math.cos(a),math.sin(a),0));base=(rng.uniform(-.28,.28),rng.uniform(-.28,.28),0)
   b.leaf(base,d,rng.uniform(.25,.65),.025,rng.uniform(.35,.65),.13,(.22,.31,.065),2 if lod==0 else 1)
 else: # Low coastal fan leaves, warm tips.
  for j in range(9 if lod==0 else 5):
   a=j*2.4;d=Vector((math.cos(a),math.sin(a),0));b.leaf((0,0,.02),d,.65,.10,.48,.25,(.26,.34,.085),3 if lod==0 else 1)
 return b.export(f'Plant_{kind}_LOD{lod}')
for kind in range(4):
 for lod in range(2):plant(kind,lod)

# Small shoreline pebble group: one draw, one shared rock material.
rng=random.Random(7);b=MeshBuilder()
for i in range(7):
 x,y=rng.uniform(-.7,.7),rng.uniform(-.5,.5);r=rng.uniform(.08,.21)
 b.tube([(x,y,0),(x+r*.12,y,r*.5),(x,y,r*.9)],[r*.8,r,r*.45],(.35,.34,.28,0),6)
b.export('PebbleCluster_LOD0')

for i,o in enumerate(scene.objects):o.location=((i%6)*12,(i//6)*13,0)
scene.world=bpy.data.worlds.new('Nature_Preview_World');scene.world.color=(.3,.3,.3)
bpy.ops.wm.save_as_mainfile(filepath=ROOT+'/ArtSource/IslandNature/Bahia_Alba_Nature.blend')
print(json.dumps({'models':exports,'total_unique_triangles':sum(x['triangles'] for x in exports)}))

"""Run in Blender. Handmade low-poly starter-island kit, metres, shared palette."""
import bpy, math, random, os, json
from mathutils import Vector
random.seed(27)
ROOT='/home/bonnycr/Proyectos/ProyectoGame/PiratesLegends'
OUT=ROOT+'/Assets/_PirateLegends/Art/Environment/StarterIsland/Models'
os.makedirs(OUT,exist_ok=True)
scene=bpy.data.scenes.new('Bahia_del_Alba_Kit')
bpy.context.window.scene=scene
palette={
 'WoodHoney':(.39,.23,.105,1),'WoodSunlit':(.57,.37,.18,1),
 'WoodDark':(.19,.105,.047,1),'RoofTeal':(.075,.245,.23,1),
 'Iron':(.09,.13,.13,1),'Canvas':(.77,.66,.42,1),
 'Stone':(.29,.33,.28,1),'Ember':(.95,.40,.065,1),
 'Leaf':(.14,.29,.075,1)}
mats={}
for name,col in palette.items():
 m=bpy.data.materials.new('SI_'+name);m.diffuse_color=col;m.use_nodes=True
 node=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 node.inputs['Base Color'].default_value=col;node.inputs['Roughness'].default_value=.84
 mats[name]=m
parts=[]
def finish_part(o,name,mat):
 o.name=name;o.data.materials.append(mats[mat]);parts.append(o);return o
def box(name,p,s,mat='WoodHoney',rot=None,bevel=0):
 bpy.ops.mesh.primitive_cube_add(size=1,location=p);o=bpy.context.object;o.scale=s
 bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
 if rot:o.rotation_euler=rot
 if bevel:
  mod=o.modifiers.new('Edge highlights','BEVEL');mod.width=bevel;mod.segments=1
  bpy.ops.object.modifier_apply(modifier=mod.name)
 return finish_part(o,name,mat)
def cyl(name,p,r,d,mat='WoodDark',vertices=10):
 bpy.ops.mesh.primitive_cylinder_add(vertices=vertices,radius=r,depth=d,location=p)
 return finish_part(bpy.context.object,name,mat)
def beam(name,a,b,r=.06,mat='WoodDark',vertices=8):
 a,b=Vector(a),Vector(b);o=cyl(name,(a+b)/2,r,(b-a).length,mat,vertices)
 o.rotation_euler=(b-a).to_track_quat('Z','Y').to_euler();return o
def mesh(name,v,f,mat):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update();o=bpy.data.objects.new(name,m);scene.collection.objects.link(o);return finish_part(o,name,mat)
def torus(name,p,major,minor,mat='Iron'):
 bpy.ops.mesh.primitive_torus_add(major_radius=major,minor_radius=minor,major_segments=12,minor_segments=4,location=p)
 return finish_part(bpy.context.object,name,mat)
assets=[]
def export(name):
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();o=bpy.context.object;o.name=name
 scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR')
 bpy.ops.object.transform_apply(location=False,rotation=True,scale=True)
 # Collapse duplicate material slots to a shared palette per model.
 old=list(o.data.materials);uniq=[];remap={}
 for i,m in enumerate(old):
  if m not in uniq:uniq.append(m)
  remap[i]=uniq.index(m)
 ids=[remap[p.material_index] for p in o.data.polygons]
 o.data.materials.clear()
 for m in uniq:o.data.materials.append(m)
 for p,idx in zip(o.data.polygons,ids):p.material_index=idx
 bpy.ops.export_scene.fbx(filepath=OUT+'/'+name+'.fbx',use_selection=True,object_types={'MESH'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',apply_unit_scale=True,use_mesh_modifiers=True)
 tris=sum(len(p.vertices)-2 for p in o.data.polygons)
 assets.append((o,name,tris));parts.clear();return o

# Open-front refuge: doorway, side windows, raised porch, individually cut boards.
for i in range(22):
 x=-3.85+i*.365
 box('Deck plank',(x,-.8,.65),(.35,8.2,.18),'WoodSunlit' if i%4 else 'WoodHoney',bevel=.018)
for x in (-3.65,3.65):
 for y in (-4.4,-1.0,2.6):cyl('Foundation pile',(x,y,.30),.16,1.5)
for y in (-3.9,-.6,2.5):box('Underfloor joist',(0,y,.42),(8.1,.18,.28),'WoodDark')
for x in (-3.85,3.85):
 for y in (-2.4,2.9):box('Corner timber',(x,y,2.35),(.24,.24,3.5),'WoodDark',bevel=.02)
for x in (-3.9,3.9):
 for i in range(16):
  y=-2.22+i*.32
  if -.65<y<.65:
   box('Below window',(x,y,1.25),(.13,.30,1.02),'WoodHoney')
   box('Above window',(x,y,3.45),(.13,.30,.80),'WoodSunlit')
  else:box('Wall board',(x,y,2.35),(.13,.30,3.15),'WoodHoney' if i%3 else 'WoodSunlit')
 for y in (-.82,.82):box('Window frame',(x*1.015,y,2.60),(.19,.11,1.65),'WoodDark')
 for z in (1.8,3.4):box('Window sill',(x*1.015,0,z),(.35,1.85,.14),'WoodSunlit')
 box('Window divider',(x*1.015,0,2.6),(.17,.08,1.5),'WoodDark')
for i in range(25):
 x=-3.72+i*.31
 box('Rear wall',(x,2.9,2.3),(.29,.13,3.1),'WoodHoney' if i%4 else 'WoodSunlit')
 if abs(x)>1.0:box('Front wall',(x,-2.4,2.3),(.29,.13,3.1),'WoodSunlit' if i%3 else 'WoodHoney')
for x in (-1.05,1.05):box('Door jamb',(x,-2.46,2.18),(.20,.24,2.9),'WoodDark')
box('Door lintel',(0,-2.46,3.58),(2.3,.25,.20),'WoodDark')
for x in (-3.9,3.9):
 box('Top plate',(x,.3,3.95),(.24,5.8,.22),'WoodDark')
for y in (-2.6,3.1):
 beam('Gable rafter',(-4.5,y,3.9),(0,y,5.65),.12)
 beam('Gable rafter',(0,y,5.65),(4.5,y,3.9),.12)
 box('Gable tie',(0,y,3.9),(8.6,.18,.18),'WoodDark')
 for x in (-2,-1,0,1,2):beam('Gable slat',(x,y,4.0),(x,y,5.6-abs(x)*.39),.075,'WoodSunlit')
# Layered teal shingles, warm cut edges and ridge cap.
for side in (-1,1):
 for row in range(5):
  x=side*(.48+row*.92);z=5.65-abs(x)*.39
  for j in range(9):
   y=-2.85+j*.77
   box('Roof shingle',(x,y,z),(1.12,.79,.095),'RoofTeal',rot=(0,side*.371,0),bevel=.025)
box('Roof ridge',(0,.25,5.73),(.24,7.35,.18),'WoodDark',bevel=.03)
for x in (-3.65,3.65):
 box('Porch post',(x,-4.35,2.12),(.18,.18,3.0),'WoodDark')
 box('Porch railing',(x,-3.45,1.65),(.12,1.85,.13),'WoodSunlit')
 for y in (-4.2,-3.5,-2.7):box('Rail spindle',(x,y,1.2),(.08,.08,.95),'WoodDark')
box('Awning beam',(0,-4.35,3.6),(7.7,.18,.18),'WoodDark')
mesh('Canvas awning',[(-4,-4.7,3.55),(4,-4.7,3.55),(4,-2.6,4.0),(-4,-2.6,4.0),(-4,-4.7,3.48),(4,-4.7,3.48),(4,-2.6,3.93),(-4,-2.6,3.93)],[(0,1,2,3),(7,6,5,4),(0,4,5,1),(1,5,6,2),(2,6,7,3),(3,7,4,0)],'Canvas')
for i in range(3):box('Entry step',(0,-5.55+i*.38,.12+i*.19),(2.4,.43,.20),'WoodSunlit',bevel=.025)
# Interior map table, bunk, rolled bedding.
box('Chart table',(2.25,1.6,1.65),(2.1,1.1,.15),'WoodSunlit',bevel=.025)
for x in (1.4,3.1):
 for y in (1.25,1.95):box('Table leg',(x,y,1.16),(.13,.13,.95),'WoodDark')
box('Chart parchment',(2.25,1.6,1.74),(1.3,.75,.015),'Canvas')
for i in range(4):box('Map markings',(1.85+i*.21,1.6+math.sin(i*2)*.15,1.752),(.12,.04,.005),'RoofTeal')
box('Bunk frame',(-2.4,1.6,1.05),(1.65,2.2,.35),'WoodDark')
box('Bunk mattress',(-2.4,1.6,1.30),(1.52,2.05,.22),'Canvas',bevel=.08)
box('Folded blanket',(-2.4,1.0,1.45),(1.55,.85,.08),'RoofTeal')
box('Pillow',(-2.4,2.25,1.48),(1.1,.5,.18),'Canvas',bevel=.08)
export('SI_CaptainsRefuge')

# A banded, tapered barrel with actual low-poly staves, closed lid and bung.
N=12
for i in range(N):
 a=i*math.tau/N+.008;b=(i+1)*math.tau/N-.008
 vs=[]
 for z,r in [(0,.38),(.16,.43),(.60,.49),(1.02,.43),(1.18,.38)]:
  for ang in (a,b):vs.append((r*math.cos(ang),r*math.sin(ang),z))
 mesh('Barrel stave',vs,[(j,j+1,j+3,j+2) for j in range(0,8,2)],'WoodSunlit' if i%3 else 'WoodHoney')
for z,r in [(.14,.432),(.35,.478),(.9,.467),(1.05,.422)]:
 bpy.ops.mesh.primitive_cylinder_add(vertices=12,radius=r,depth=.065,location=(0,0,z));finish_part(bpy.context.object,'Iron hoop','Iron')
cyl('Lid',(0,0,1.17),.375,.045,'WoodHoney',12)
for y in (-.19,0,.19):box('Lid seam',(0,y,1.195),(.6,.012,.004),'WoodDark')
cyl('Bung',(.15,.05,1.205),.055,.02,'WoodDark',8)
export('SI_Barrel')

box('Crate core',(0,0,.5),(1,1,1),'WoodHoney',bevel=.025)
for x in (-.52,.52):
 for z in (.1,.9):box('Side batten',(x,0,z),(.08,1.1,.12),'WoodSunlit')
 for y in (-.46,.46):box('Corner',(x,y,.5),(.09,.12,1),'WoodDark')
for y in (-.52,.52):
 for x in (-.43,.43):box('Upright',(x,y,.5),(.12,.08,1.1),'WoodSunlit')
 for z in (.08,.92):box('Cross rail',(0,y,z),(1.05,.08,.12),'WoodSunlit')
 beam('Diagonal',(-.37,y,.15),(.37,y,.85),.055,'WoodSunlit',4)
for x in (-.3,0,.3):box('Lid slat',(x,0,1.02),(.27,1,.045),'WoodSunlit')
export('SI_Crate')

# Small treasure chest with faceted domed lid and iron straps.
box('Chest body',(0,0,.34),(1.25,.78,.68),'WoodHoney',bevel=.035)
for i in range(8):
 a=i*math.pi/8;b=(i+1)*math.pi/8
 mesh('Domed lid',[(-.63,math.cos(a)*.4,.67+math.sin(a)*.4),(.63,math.cos(a)*.4,.67+math.sin(a)*.4),(.63,math.cos(b)*.4,.67+math.sin(b)*.4),(-.63,math.cos(b)*.4,.67+math.sin(b)*.4)],[(0,1,2,3)],'WoodSunlit' if i%2 else 'WoodHoney')
for x in (-.47,.47):
 box('Chest band',(x,0,.32),(.09,.81,.65),'Iron')
 for i in range(8):
  a=i*math.pi/8;b=(i+1)*math.pi/8
  mesh('Lid strap',[(x-.045,math.cos(a)*.41,.67+math.sin(a)*.41),(x+.045,math.cos(a)*.41,.67+math.sin(a)*.41),(x+.045,math.cos(b)*.41,.67+math.sin(b)*.41),(x-.045,math.cos(b)*.41,.67+math.sin(b)*.41)],[(0,1,2,3)],'Iron')
box('Latch',(0,-.42,.66),(.16,.06,.30),'Iron',bevel=.015)
box('Lock',(0,-.46,.49),(.20,.08,.18),'Canvas',bevel=.02)
export('SI_Chest')

# Lantern: emissive core is optional in Unity, no realtime point light required.
box('Lantern foot',(0,0,.06),(.34,.34,.12),'Iron',bevel=.025)
box('Warm glass',(0,0,.29),(.23,.23,.34),'Ember',bevel=.015)
for x in (-.14,.14):
 for y in (-.14,.14):beam('Lantern frame',(x,y,.1),(x,y,.48),.018,'Iron',6)
box('Lantern cap',(0,0,.49),(.39,.39,.09),'Iron',bevel=.03)
bpy.ops.mesh.primitive_cone_add(vertices=4,radius1=.27,radius2=.08,depth=.16,location=(0,0,.6));finish_part(bpy.context.object,'Rain cap','Iron')
o=torus('Handle',(0,0,.78),.095,.018);o.rotation_euler.x=math.pi/2
export('SI_Lantern')

# Rope coil, low radial count; reused around port bollards.
for i in range(4):torus('Coiled rope',(0,0,.055+i*.048),.36-i*.018,.026,'Canvas')
beam('Loose rope',(.36,0,.03),(.7,.28,.03),.027,'Canvas',6)
export('SI_RopeCoil')

# Unlit camp with stone ring, charred logs, seating and cooking rack.
for i in range(11):
 a=i*math.tau/11
 bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=1,radius=1,location=(math.cos(a)*1.1,math.sin(a)*1.1,.17))
 o=bpy.context.object;o.scale=(.32,.28,.23);finish_part(o,'Hearth stone','Stone')
for i in range(5):
 a=i*2.3;beam('Charred log',(-math.cos(a)*.75,-math.sin(a)*.75,.20),(math.cos(a)*.7,math.sin(a)*.7,.28),.13,'WoodDark')
for x in (-1.1,1.1):beam('Cooking support',(x,0,0),(x,0,1.8),.055,'WoodDark')
beam('Cooking crossbar',(-1.2,0,1.8),(1.2,0,1.8),.055,'Iron')
beam('Pot chain',(0,0,1.8),(0,0,1.05),.018,'Iron',6)
cyl('Cooking pot',(0,0,.95),.30,.30,'Iron',10)
for y in (-2.3,2.3):
 beam('Log seat',(-1.3,y,.36),(1.3,y,.36),.29,'WoodHoney',10)
 for x in (-.9,.9):cyl('Seat support',(x,y,.15),.14,.35,'WoodDark')
export('SI_Camp')

# Reusable broad-leaf clump with thick, double-faced leaves.
for i in range(7):
 a=i*math.tau/7;r=random.uniform(.65,1.1);h=random.uniform(.45,.95)
 d=Vector((math.cos(a),math.sin(a),0));w=Vector((-math.sin(a),math.cos(a),0))*.20
 base=Vector((0,0,.05));mid=d*r*.5+Vector((0,0,h));tip=d*r+Vector((0,0,h*.45))
 vs=[base,mid+w,tip,mid-w,mid+Vector((0,0,.06))]
 mesh('Leaf',vs,[(0,1,4),(1,2,4),(2,3,4),(3,0,4),(4,1,0),(4,2,1),(4,3,2),(4,0,3)],'Leaf')
export('SI_Broadleaf')

# Nautical wayfinding sign, deliberately geometric: arrow silhouettes, no texture.
box('Signpost',(0,0,1.3),(.17,.17,2.6),'WoodDark',bevel=.025)
for z,flip in [(2.2,1),(1.75,-1)]:
 vs=[(-.7*flip,-.12,z-.16),(.55*flip,-.12,z-.16),(.85*flip,-.12,z),(.55*flip,-.12,z+.16),(-.7*flip,-.12,z+.16)]
 mesh('Arrow board',vs,[(0,1,2,3,4),(4,3,2,1,0)],'WoodSunlit')
export('SI_Signpost')

report=[]
for i,(o,name,tris) in enumerate(assets):
 o.location=(i%4*12,(i//4)*12,0);report.append({'name':name,'triangles':tris})
scene.world=bpy.data.worlds.new('Kit_World');scene.world.color=(.25,.25,.25)
bpy.ops.wm.save_as_mainfile(filepath=ROOT+'/ArtSource/StarterIsland/Bahia_del_Alba_Kit.blend')
print(json.dumps({'exported':report,'total_unique_triangles':sum(x['triangles'] for x in report)}))

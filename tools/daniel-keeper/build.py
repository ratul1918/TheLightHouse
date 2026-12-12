"""Run from the project root with Blender 4.5 bpy. Never save into the input folder."""
import bpy, math, os, shutil
from pathlib import Path
from collections import Counter
from mathutils import Vector
root = Path("Assets/_Project/Art/Characters")
source = next((root/"Daniel_hale_unityrigged").glob("tripo*.fbx"))
out = root/"DanielKeeper"
out.mkdir(exist_ok=True)
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(source.resolve()))
body = next(o for o in bpy.context.scene.objects if o.type == 'MESH')
rig = body.parent
assert len(body.data.vertices)==13412 and len(rig.data.bones)==67
body.name = "Daniel"
rig.name = "KeeperRig"
base=body.data.materials[0]
atlas=next(n.image for n in base.node_tree.nodes if n.type=='TEX_IMAGE')
assert atlas.size[0]==4096
shutil.copyfile(next(source.with_suffix(".fbm").glob("*.jpg")),out/"DanielAtlas.jpg")
atlas.pack()
base.name="Skin"
for region in ["Jacket","Sweater","Trousers","Boots"]:
    mat=base.copy()
    mat.name=region
    body.data.materials.append(mat)

def region(point):
    x,y,z=point
    x=abs(x)
    if z<.117: return 4
    if z<.47: return 3
    if x>.319 or z>.882 or (z>.842 and x<.037): return 0
    if y<-.013:
        if z<.608 and x<.043+.085*(.608-z):
            return 0 if z>.578 else 3
        if .608<=z<.85 and x < .030 + .046*max(0,.733-z) + .16*max(0,z-.772):
            return 0 if z>.773+1.95*x else 2
    return 1
for face in body.data.polygons:
    face.material_index=region(face.center)
    face.use_smooth=True
print("Regions:",Counter(f.material_index for f in body.data.polygons))
# Refine joint transitions on the connected surface. Leave the source finger and facial weights intact.
adj=[set() for v in body.data.vertices]
for e in body.data.edges:
    a,b=e.vertices
    adj[a].add(b);adj[b].add(a)
weights=[{g.group:g.weight for g in v.groups} for v in body.data.vertices]
def normalize(d):
    values=sorted(d.items(),key=lambda kv:-kv[1])[:4]
    total=sum(v for k,v in values)
    return {k:v/total for k,v in values if v>0}
edited=set()
for step in range(3):
    new=weights.copy()
    for v in body.data.vertices:
        i=v.index
        x,y,z=v.co
        x=abs(x)
        if x>.30 or z>.855 or not adj[i]:continue
        shoulder=.70<z<.85 and x>.065
        knee=.235<z<.37
        hip=.44<z<.575
        if not (shoulder or knee or hip): continue
        d=Counter({k:.70*w for k,w in weights[i].items()})
        for j in adj[i]:
            for k,w in weights[j].items(): d[k]+=.30*w/len(adj[i])
        if d:
            new[i]=normalize(d)
            edited.add(i)
    weights=new
for v in body.data.vertices:
    w=weights[v.index]
    if not w: w={body.vertex_groups["Hips"].index:1}
    for g in list(v.groups):body.vertex_groups[g.group].remove([v.index])
    for k,val in normalize(w).items():body.vertex_groups[k].add([v.index],val,'REPLACE')
assert all(0<len(v.groups)<=4 and abs(sum(g.weight for g in v.groups)-1)<.001 for v in body.data.vertices)
print("Repainted",len(edited),"joint vertices")
# Match the standard humanoid names.
for b in rig.data.bones:
    b.name=b.name.replace('_','').replace('Pinky','Little')
rig.scale=(1.82,)*3
bpy.context.view_layer.objects.active=rig
bpy.ops.object.select_all(action='DESELECT')
rig.select_set(True)
bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
body.select_set(True)
body.data.calc_loop_triangles()
print("Triangles",len(body.data.loop_triangles),"world height",max((body.matrix_world@v.co).z for v in body.data.vertices))
bpy.ops.wm.save_as_mainfile(filepath=str(Path('tools/daniel-keeper/Daniel.blend').resolve()))
bpy.ops.export_scene.fbx(filepath=str((out/'DanielKeeper.fbx').resolve()),use_selection=True,add_leaf_bones=False,
    object_types={'MESH','ARMATURE'},bake_anim=False,axis_forward='-Z',axis_up='Y',path_mode='STRIP',use_armature_deform_only=True)

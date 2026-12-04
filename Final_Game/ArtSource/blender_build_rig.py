import bpy, json, math
from mathutils import Vector, Matrix
bpy.ops.wm.open_mainfile(filepath="/tmp/bl/game.blend")
src_mats={m.name:m for m in bpy.data.materials}
# clear old objects (keep camera & light)
for o in list(bpy.data.objects):
    if o.type=='MESH': bpy.data.objects.remove(o)
col=bpy.context.scene.collection
def outline_mat(name,rgb):
    m=bpy.data.materials.new(name); m.use_nodes=True; m.use_backface_culling=True
    b=m.node_tree.nodes['Principled BSDF']; b.inputs['Base Color'].default_value=(*rgb,1)
    b.inputs['Emission Color'].default_value=(*rgb,1); b.inputs['Emission Strength'].default_value=2.0
    return m
PARTS_BONES=['Hips','Chest','Head','Eyes','Brows','Topper','Pack','Arm_L','Hand_L','Arm_R','Hand_R','Leg_L','Foot_L','Leg_R','Foot_R']
def build(kid, x0):
    d=json.load(open(f'/tmp/bl/out/Kid_{kid}.json'))
    arm=bpy.data.armatures.new(f'{kid}_Rig'); ao=bpy.data.objects.new(f'{kid}_Rig',arm); col.objects.link(ao)
    ao.location=(x0,0,0); ao.show_in_front=True
    bpy.context.view_layer.objects.active=ao; bpy.ops.object.mode_set(mode='EDIT')
    piv={p['name']:Vector(p['pivot']) for p in d['parts']}
    root=arm.edit_bones.new('Root'); root.head=(0,0,0); root.tail=(0,0.0,0.12)
    eb={}
    for p in d['parts']:
        b=arm.edit_bones.new(p['name']); h=piv[p['name']]
        down=p['name'].startswith(('Arm','Hand','Leg','Foot'))
        b.head=h; b.tail=h+Vector((0,0,-0.08 if down else 0.08)); b.roll=0
        eb[p['name']]=b
    for p in d['parts']:
        eb[p['name']].parent= eb[p['parent']] if p['parent'] else root
    bpy.ops.object.mode_set(mode='OBJECT')
    oc=d['outline']; omats=[outline_mat(f'{kid}_Outline_{i}',oc[i*3:i*3+3]) for i in range(3)]
    for p in d['parts']:
        me=bpy.data.meshes.new(f"{kid}_{p['name']}")
        v=p['verts']; vs=[(v[i],v[i+1],v[i+2]) for i in range(0,len(v),3)]
        faces=[];fm=[];mats=[]
        for s in p['subs']:
            if s['mat'] not in mats: mats.append(s['mat'])
            for t in range(0,len(s['idx']),3): faces.append(tuple(s['idx'][t:t+3])); fm.append(mats.index(s['mat']))
        me.from_pydata(vs,[],faces); me.update()
        me.validate(); bpy.ops.object.select_all(action='DESELECT')
        for m in mats: me.materials.append(src_mats[m])
        for i,poly in enumerate(me.polygons): poly.material_index=fm[i]
        ob=bpy.data.objects.new(f"{kid}_{p['name']}",me); col.objects.link(ob)
        # merge duplicate verts so the blocks are closed boxes, then the inverted-hull outline (as in the original file)
        bpy.context.view_layer.objects.active=ob; ob.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=0.0001); bpy.ops.object.mode_set(mode='OBJECT')
        if p['hull']:
            me.materials.append(omats[1])
            sol=ob.modifiers.new('Outline','SOLIDIFY'); sol.thickness=0.011; sol.offset=1; sol.use_flip_normals=True; sol.material_offset=len(me.materials)-1; sol.use_rim=False
        ob.parent=ao; ob.parent_type='BONE'; ob.parent_bone=p['name']
        # bone parenting puts the child at the bone tail: compensate so the part sits at its pivot
        bpy.context.view_layer.update()
        ob.matrix_world=Matrix.Translation(Vector((x0,0,0))+piv[p['name']])
    return ao
soar=build('Soar',-0.6); sink=build('Sink',0.6)

def key_action(ao, name, frames, pose_fn, loop=True):
    act=bpy.data.actions.new(f"{ao.name}_{name}")
    ao.animation_data_create(); ao.animation_data.action=act
    pb=ao.pose.bones
    for b in pb: b.rotation_mode='XYZ'
    for f in frames:
        pose=pose_fn(f)
        for bn,(rx,ry,rz,loc) in pose.items():
            b=pb[bn]; b.rotation_euler=(math.radians(rx),math.radians(ry),math.radians(rz)); b.location=loc
            b.keyframe_insert('rotation_euler',frame=f); b.keyframe_insert('location',frame=f)
    act.use_fake_user=True
    tr=ao.animation_data.nla_tracks.new(); tr.name=name; s=tr.strips.new(name,frames[0],act); s.mute=True
    ao.animation_data.action=None
    return act
Z=(0,0,0)
def snap(x,p=0.45): return math.copysign(abs(x)**p,x)
def walk(f):
    a=(f-1)/24*2*math.pi; sw=snap(math.cos(a)); pop=abs(math.sin(a))**0.65
    down=lambda d: d   # leg/arm bones point down, their X axis is world X
    return {'Leg_L':(35*sw,0,0,Z),'Leg_R':(-35*sw,0,0,Z),
            'Foot_L':((-14*sw if sw<0 else 26*sw)*-1,0,0,Z),'Foot_R':((-14*-sw if sw>0 else 26*-sw)*-1,0,0,Z),
            'Arm_L':(-45*snap(math.cos(a-0.3)),0,0,Z),'Arm_R':(45*snap(math.cos(a-0.3)),0,0,Z),
            'Hand_L':(12,0,0,Z),'Hand_R':(12,0,0,Z),
            'Hips':(0,0,8*sw,(0,0,0.05*pop-0.02)),'Chest':(-8,0,-10*sw,Z),'Head':(4,0,9*sw,Z),
            'Pack':(6*math.sin(a*2),0,0,Z),'Topper':(-4*math.sin(a*2+0.6),0,0,Z)}
def idle(f):
    a=(f-1)/48*2*math.pi; b=math.sin(a)
    return {'Chest':(1.5*b,0,0,Z),'Head':(-1.5*b,0,3*math.sin(a*0.5),Z),'Arm_L':(2*b,0,4+2*b,Z),'Arm_R':(-2*b,0,-4-2*b,Z),'Hips':(0,0,0,(0,0,-0.005*b))}
def jump(f):
    # 1 crouch, 5 stretch take-off, 12 rise, 20 apex/fall flail, 28 land squash, 34 settle
    P={1:dict(Arm_L=(-25,0,0),Arm_R=(-25,0,0),Leg_L=(0,0,0),Leg_R=(0,0,0),Chest=(14,0,0),Hips=(0,0,0)),
       5:dict(Arm_L=(150,0,25),Arm_R=(150,0,-25),Leg_L=(10,0,0),Leg_R=(10,0,0),Chest=(-8,0,0),Hips=(0,0,0)),
       12:dict(Arm_L=(140,0,30),Arm_R=(140,0,-30),Leg_L=(-48,0,0),Leg_R=(22,0,0),Chest=(-6,0,0),Hips=(0,0,0)),
       20:dict(Arm_L=(40,0,62),Arm_R=(30,0,-62),Leg_L=(18,0,0),Leg_R=(-18,0,0),Chest=(4,0,0),Hips=(0,0,0)),
       28:dict(Arm_L=(-25,0,10),Arm_R=(-25,0,-10),Leg_L=(0,0,0),Leg_R=(0,0,0),Chest=(16,0,0),Hips=(0,0,0)),
       34:dict(Arm_L=(0,0,0),Arm_R=(0,0,0),Leg_L=(0,0,0),Leg_R=(0,0,0),Chest=(0,0,0),Hips=(0,0,0))}
    hz={1:-0.04,5:0.05,12:0.6,20:0.75,28:-0.06,34:0}
    p=P[f]; out={k:(*v,Z) for k,v in p.items()}; out['Hips']=(0,0,0,(0,0,hz[f])); return out
for ao in (soar,sink):
    key_action(ao,'Idle',list(range(1,50,8)),idle)
    key_action(ao,'Walk',list(range(1,26,3)),walk)
    key_action(ao,'Jump',[1,5,12,20,28,34],jump,False)
    ao.animation_data.action=bpy.data.actions[f"{ao.name}_Walk"]
bpy.context.scene.frame_start=1; bpy.context.scene.frame_end=24
bpy.ops.wm.save_as_mainfile(filepath='/tmp/bl/out/SinkSoar_Rigged.blend')
print("saved")

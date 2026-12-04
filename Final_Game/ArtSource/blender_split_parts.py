import bpy, bmesh, json, math
from mathutils import Vector, Matrix
bpy.ops.wm.open_mainfile(filepath="/tmp/bl/game.blend")

def components(bm):
    seen=set(); comps=[]
    for v in bm.verts:
        if v.index in seen: continue
        stack=[v]; idx=[]; seen.add(v.index)
        while stack:
            x=stack.pop(); idx.append(x.index)
            for e in x.link_edges:
                y=e.other_vert(x)
                if y.index not in seen: seen.add(y.index); stack.append(y)
        comps.append(set(idx))
    return comps

def build(objname, kid):
    o=bpy.data.objects[objname]; me=o.data
    bm=bmesh.new(); bm.from_mesh(me); bm.verts.ensure_lookup_table(); bm.faces.ensure_lookup_table()
    comps=components(bm)
    info=[]
    for c in comps:
        cs=[bm.verts[i].co.copy() for i in c]
        mn=Vector([min(p[k] for p in cs) for k in range(3)]); mx=Vector([max(p[k] for p in cs) for k in range(3)])
        faces=[f for f in bm.faces if f.verts[0].index in c]
        mats={me.materials[f.material_index].name for f in faces}
        info.append(dict(verts=c,mn=mn,mx=mx,c=(mn+mx)/2,faces=faces,mats=mats))
    # torso = shirt block: white, 0.45..0.66
    shirt=[i for i in info if ('SinkWhite' in i['mats'] or 'SoarWhite' in i['mats']) and abs(i['mn'].z-0.45)<0.02 and abs(i['mx'].z-0.66)<0.02][0]
    cx=shirt['c'].x; half=(shirt['mx'].x-shirt['mn'].x)/2
    parts={}
    def add(p,i): parts.setdefault(p,[]).append(i)
    arms={1:[],-1:[]}
    for i in info:
        dx=i['c'].x-cx; cz=i['c'].z
        side=1 if dx>0 else -1
        if cz<0.31:
            add(('Foot' if cz<0.055 else 'Leg')+('_L' if side>0 else '_R'),i)
        elif cz<0.45 and i['mn'].z>=0.30:
            add('Hips',i)
        elif cz<0.70 and abs(dx)>half+0.01 and i['mn'].z<0.67:
            arms[side].append(i)
        elif cz<0.70:
            if any('Pack' in m for m in i['mats']) or i['mn'].y>0.15: add('Pack',i)
            else: add('Chest',i)
        else:
            top = cz>0.84 and (i['mats'] <= {'SinkWhite','Black'} if kid=='Sink' else i['mats']<={'Black'})
            if top: add('Topper',i)
            elif i['mats']=={'Eye'}: add('Eyes' if cz<0.87 else 'Brows',i)
            else: add('Head',i)
    # arms: each block is a (tilted) box along the arm; turn it to hang straight down and restack
    rest={}
    def box_axes(b):
        vs=[bm.verts[i] for i in b['verts']]
        v0=vs[0]; nb=[e.other_vert(v0).co-v0.co for e in v0.link_edges]
        return v0, nb
    for side,blocks in arms.items():
        blocks.sort(key=lambda b: abs(b['c'].x-cx))
        sfx='_L' if side>0 else '_R'
        # arm direction from the first block to the last
        axis=(blocks[-1]['c']-blocks[0]['c']); axis.y=0; axis.normalize()
        info2=[]
        for b in blocks:
            v0,nb=box_axes(b)
            lv=max(nb,key=lambda e: abs(e.dot(axis)))
            length=abs(lv.dot(axis)) if len(nb)==3 else (b['mx'].x-b['mn'].x)
            info2.append(length)
        ang=math.atan2(axis.z,axis.x)            # angle of the arm in the XZ plane
        target=-math.pi/2                        # straight down
        R=Matrix.Rotation(-(target-ang),3,'Y')   # Blender Y-rotation is clockwise in XZ seen from -Y
        # check direction: R @ axis should point down
        if (R@Vector((axis.x,0,axis.z))).z>-0.9: R=Matrix.Rotation((target-ang),3,'Y')
        top=shirt['mx'].z+0.005
        centres=[b['c'].copy() for b in blocks]
        along=[(c-centres[0]).dot(axis) for c in centres]
        # place block 0 so its top sits at the shoulder, the others follow their spacing along the arm
        w0=None
        for k,b in enumerate(blocks):
            for vi in b['verts']:
                v=bm.verts[vi]; v.co=R@(v.co-b['c'])
            mn=Vector([min(bm.verts[vi].co[a] for vi in b['verts']) for a in range(3)])
            mx=Vector([max(bm.verts[vi].co[a] for vi in b['verts']) for a in range(3)])
            if k==0: w0=mx.x-mn.x; xc=cx+side*(half+w0/2+0.004); z0=top-mx.z
            newc=Vector((xc,b['c'].y,z0-along[k]))
            for vi in b['verts']: bm.verts[vi].co+=newc
            b['mn']=mn+newc; b['mx']=mx+newc; b['c']=(b['mn']+b['mx'])/2
            add(('Hand' if k==len(blocks)-1 else 'Arm')+sfx,b)
        a0=blocks[0]; h=blocks[-1]
        rest['Arm'+sfx]=Vector((a0['c'].x,0,a0['mx'].z-w0/2))
        rest['Hand'+sfx]=Vector((h['c'].x,0,h['mx'].z))
    for sfx,s in (('_L',1),('_R',-1)):
        lg=[i for i in parts['Leg'+sfx] if 'Skin' in i['mats']][0]
        rest['Leg'+sfx]=Vector((lg['c'].x,0,0.31))
        rest['Foot'+sfx]=Vector((lg['c'].x,0,0.075))
    rest['Hips']=Vector((cx,0,0.40)); rest['Chest']=Vector((cx,0,0.45)); rest['Head']=Vector((cx,0,0.66))
    rest['Pack']=Vector((cx,0.09,0.66))
    rest['Eyes']=Vector((cx,-0.175,0.83)); rest['Brows']=Vector((cx,-0.175,0.89))
    tops=parts.get('Topper',[])
    rest['Topper']=Vector((cx,0, min(t['mn'].z for t in tops) if tops else 0.95))
    parent={'Hips':None,'Chest':'Hips','Head':'Chest','Topper':'Head','Pack':'Chest','Arm_L':'Chest','Arm_R':'Chest','Hand_L':'Arm_L','Hand_R':'Arm_R','Leg_L':'Hips','Leg_R':'Hips','Foot_L':'Leg_L','Foot_R':'Leg_R','Eyes':'Head','Brows':'Head'}
    out={'kid':kid,'parts':[],'materials':[]}
    order=['Hips','Chest','Head','Eyes','Brows','Topper','Pack','Arm_L','Hand_L','Arm_R','Hand_R','Leg_L','Foot_L','Leg_R','Foot_R']
    for name in order:
        if name not in parts: continue
        blocks=parts[name]; piv=rest[name]
        verts=[];subs={};hull=[]
        vols=[max(1e-9,(bb['mx']-bb['mn']).x*(bb['mx']-bb['mn']).y*(bb['mx']-bb['mn']).z) for bb in blocks]
        big=max(vols)
        for b,vol in zip(blocks,vols):
            skip=any(m in ('Eye','Mouth') or 'Patch' in m or 'Strap' in m for m in b['mats']) or vol<0.2*big
            if name=='Topper' and kid=='Soar': skip=False
            for f in b['faces']:
                mname=me.materials[f.material_index].name
                pts=[(v.co-piv) for v in f.verts]
                for t in range(1,len(pts)-1):
                    base=len(verts)//3
                    for p in (pts[0],pts[t],pts[t+1]): verts+= [round(p.x,5),round(p.y,5),round(p.z,5)]
                    subs.setdefault(mname,[]).extend([base,base+1,base+2])
                    if not skip: hull.extend([base,base+1,base+2])
        pp=piv-Vector((cx,0,0))
        out['parts'].append({'name':name,'parent':parent[name] or '','pivot':[round(x,5) for x in pp],'verts':verts,'hull':hull,'subs':[{'mat':k,'idx':v} for k,v in subs.items()]})
    def bsdf(m): return [n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED'][0]
    for m in me.materials:
        if not m: continue
        b=bsdf(m)
        out['materials'].append({'name':m.name,'color':list(b.inputs['Base Color'].default_value)[:3],'emission':list(b.inputs['Emission Color'].default_value)[:3],'strength':b.inputs['Emission Strength'].default_value})
    out['outline']=[]
    for v in (['Sink_Light','Sink_Med','Sink_Heavy'] if kid=='Sink' else ['Soar_Tiny','Soar_Med','Soar_Huge']):
        out['outline']+=list(bsdf(bpy.data.materials[v+'_Outline_Mat']).inputs['Base Color'].default_value)[:3]
    out['patch']=[]
    if kid=='Sink':
        for v in ('Light','Med','Heavy'):
            out['patch']+=list(bsdf(bpy.data.materials['Patch_Sink_'+v]).inputs['Base Color'].default_value)[:3]
    json.dump(out,open(f'/tmp/bl/out/Kid_{kid}.json','w'))
    print(kid, {k:len(v) for k,v in parts.items()})
    for k in sorted(rest): print(' ',k, tuple(round(x,3) for x in rest[k]-Vector((cx,0,0))))
    bm.to_mesh(me); bm.free()

build('Sink_Med','Sink'); build('Soar_Med','Soar')
bpy.ops.wm.save_as_mainfile(filepath='/tmp/bl/out/arms_down.blend')

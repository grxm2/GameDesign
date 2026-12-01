import argparse
import json

from maya.api import OpenMaya as om

from build_layout_v2 import ROOT, cmds, fresh, maya, mel, mesh_fn, mesh_nodes


def close(actual, expected, label, tolerance=.003):
    if len(actual)!=len(expected) or any(abs(a-b)>tolerance for a,b in zip(actual,expected)):
        raise ValueError(f'{label}: got {actual}, expected {expected}')


def imported_root(file, expected):
    fresh()
    nodes=cmds.file(str(ROOT/file),i=True,type='FBX',ignoreVersion=True,returnNewNodes=True)
    roots=[node for node in cmds.ls(nodes,type='transform',long=True) if node.count('|')==1]
    if roots!=['|'+expected]:
        raise ValueError(f'{file}: unexpected imported roots {roots}')
    return roots[0]


def check_asset(item):
    path=item['file']
    root=imported_root(path,path.rsplit('/',1)[-1].removesuffix('.fbx'))
    close(cmds.exactWorldBoundingBox(root),sum(item['bounds_m'],[]),path+' world bounds')
    nodes={shape.split('|')[-2]:shape for shape in mesh_nodes(root)}
    if nodes.keys()!=item['meshes'].keys():
        raise ValueError(f'{path}: mesh hierarchy differs: {list(nodes)}')
    for name,shape in nodes.items():
        data=item['meshes'][name]
        node=shape.rsplit('|',1)[0]
        if node.split('|')[-2]!=data['parent']:
            raise ValueError(f'{path} {name}: parent changed on export')
        close(cmds.xform(node,q=True,ws=True,rp=True),data['pivot_m'],path+' '+name+' pivot')
        fn=mesh_fn(shape)
        shader_list,assignments=fn.getConnectedShaders(0)
        if not fn.numNormals or not fn.getUVSetNames() or not fn.getColorSetNames() or not len(shader_list):
            raise ValueError(f'{path} {name}: normals, UVs, vertex colors or shader missing on import')
    if item['list_row'] in (1,2,3):
        terrain=mesh_fn(nodes['Terrain'])
        width,depth={1:(26,20),2:(20,15),3:(12,9)}[item['list_row']]
        points=terrain.getPoints(4)
        top=[point for point in points if abs(point.y)<.001]
        extents=[max(point.x for point in top)-min(point.x for point in top),max(point.z for point in top)-min(point.z for point in top)]
        close([value/100 for value in extents],[width,depth],path+' level plateau')
        close([max(point.y for point in points)/100],[0],path+' local walk plane')


def check_layout(stage,item):
    root=imported_root(item['file'],stage+'_Layout_V2')
    close(cmds.exactWorldBoundingBox(root),item['bounds_m'],stage+' layout bounds',.015)
    if len(mesh_nodes(root))!=item['mesh_count']:
        raise ValueError(f'{stage}: imported mesh count differs')
    for zone in item['zones'].values():
        node=root+'|Zones|'+zone['title'].replace(' ','_').replace('-','_')
        close(cmds.xform(node,q=True,ws=True,translation=True),zone['origin'],zone['title'])
    if not all(6<=crossing['length_m']<=8 for crossing in item['crossings']):
        raise ValueError(f'{stage}: crossing outside target span')
    frames=[node for node in cmds.ls('Tiny_Ember_HoleFrame',type='transform',long=True) if node.startswith(root+'|')]
    if len(frames)!=1:
        raise ValueError(f'{stage}: expected a Tiny Ember clearance frame')
    frame=frames[0]
    origin=cmds.xform(frame,q=True,ws=True,translation=True)
    shapes=[mesh_fn(shape) for shape in mesh_nodes(frame)]
    if not shapes:
        raise ValueError(f'{stage}: clearance frame has no geometry')
    for x in (-.499,-.25,0,.25,.499):
        for y in (.003,.28,.55,.83,1.099):
            point=om.MFloatPoint((origin[0]+x)*100,(origin[1]+y)*100,(origin[2]-.51)*100)
            if any(mesh.closestIntersection(point,om.MFloatVector(0,0,1),om.MSpace.kWorld,103,False) for mesh in shapes):
                raise ValueError(f'{stage}: frame obstructs the 1.0 x 1.1 m opening')
    for zone in item['zones'].values():
        if 'Islet' not in zone['title']:
            continue
        node=root+'|Zones|'+zone['title'].replace(' ','_')
        if not any('Terrain_Islet' in shape and shape.split('|')[-2].split('__',1)[0].rstrip('0123456789')=='Terrain'
                   for shape in mesh_nodes(node)):
            raise ValueError(f"{zone['title']}: terrain mesh missing")
    names=[shape.split('|')[-2] for shape in mesh_nodes(root)]
    if len(names)!=len(set(names)):
        raise ValueError(f'{stage}: combined layout has duplicate Unity mesh names')
    if stage=='Sanctuary':
        lamps=cmds.listRelatives(root,allDescendents=True,type='pointLight') or []
        markers=cmds.ls('Fireflies_Anchor_*',type='transform') or []
        if len(lamps)!=4 or len(markers)!=7:
            raise ValueError(f'Night lights/anchors: {len(lamps)} lights, {len(markers)} anchors')
        observatory=root+'|Zones|Night_Observatory'
        plateau=next(mesh_fn(shape) for shape in mesh_nodes(observatory)
                     if shape.split('|')[-2].split('__',1)[0]=='Terrain')
        for dock_x in (-9.3,9.3):
            for offset in (-1.04,0,1.04):
                probe=om.MFloatPoint((dock_x+offset)*100,15,950)
                if not plateau.closestIntersection(probe,om.MFloatVector(0,-1,0),om.MSpace.kWorld,20,False):
                    raise ValueError(f'Night Observatory: unsupported causeway landing at X={dock_x+offset:.2f}')


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--layouts-only',action='store_true',help='Recheck combined exports after individual FBX files have passed.')
    args=parser.parse_args()
    cmds.loadPlugin('fbxmaya',quiet=True)
    mel.eval('FBXResetImport')
    mel.eval('FBXImportMode -v add')
    file=ROOT/'manifest.json'
    manifest=json.loads(file.read_text(encoding='utf-8'))
    covered={asset['list_row'] for asset in manifest['assets']}
    if covered!=set(range(1,38)):
        raise ValueError(f'Model list coverage differs: {sorted(covered)}')
    if args.layouts_only and manifest.get('verification',{}).get('round_trip_fbx_assets')!=len(manifest['assets']):
        raise ValueError('Run full verification before a layout-only recheck')
    errors=[]
    for item in ([] if args.layouts_only else manifest['assets']):
        try:
            check_asset(item)
            print('PASS',item['file'],flush=True)
        except (RuntimeError,ValueError) as error:
            errors.append(str(error))
            print('FAIL',error,flush=True)
    for stage,item in manifest['layouts'].items():
        try:
            check_layout(stage,item)
            print('PASS',item['file'],flush=True)
        except (RuntimeError,ValueError) as error:
            errors.append(str(error))
            print('FAIL',error,flush=True)
    if errors:
        raise SystemExit(f'{len(errors)} verification failures')
    result={'maya_version':cmds.about(version=True),'round_trip_fbx_assets':len(manifest['assets']),
            'round_trip_fbx_layouts':len(manifest['layouts']),'model_list_rows':len(covered),'result':'pass'}
    manifest['verification']=result
    file.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    print(result,flush=True)


if __name__=='__main__':
    try:
        main()
    finally:
        maya.standalone.uninitialize()

import argparse
from collections import Counter
import json
import os
from pathlib import Path

import maya.standalone

maya.standalone.initialize()
from maya import cmds, mel
from maya.api import OpenMaya as om

from layouts import BUILDERS, Layout, References
from models import catalog


PACKAGE=Path(__file__).resolve().parents[2]
ROOT=Path(os.environ.get('WAYGATE_LAYOUT_OUTPUT',PACKAGE)).resolve()
ARCHIVE=PACKAGE.parent/'Read'/'GramG-20261130T170600Z-1-001.zip'
MOVING={
    'TeamArch_Seal':('rotate','Z'),'Top':('translate','Y'),'Deck_01':('translate','Z'),
    'Deck_02':('translate','Z'),'Deck_03':('translate','Z'),'Handle':('rotate','X'),
    'Sails':('rotate','Z'),'Head':('rotate','Y'),'Beam':('rotate','Z'),
    'Tray_L':('rotate','Z'),'Tray_R':('rotate','Z'),'Hatch':('rotate','X'),
    'Mirror':('rotate','Y'),'Ring':('rotate','Y'),
}


def rounded(values):
    return [round(value,5) for value in values]


def fresh():
    cmds.file(new=True,force=True)
    cmds.currentUnit(linear='m',angle='deg')
    cmds.upAxis(axis='y')


def export(node,location):
    location.parent.mkdir(parents=True,exist_ok=True)
    mel.eval('FBXResetExport')
    for setting in ('FBXExportUpAxis y','FBXExportScaleFactor 1.0','FBXExportSmoothingGroups -v true',
                    'FBXExportSmoothMesh -v false','FBXExportInputConnections -v false','FBXExportCameras -v false',
                    'FBXExportLights -v true','FBXExportInAscii -v false'):
        mel.eval(setting)
    cmds.select(node,replace=True)
    mel.eval(f'FBXExport -f "{location.as_posix()}" -s')
    if not location.is_file() or not location.stat().st_size:
        raise RuntimeError(f'Missing FBX export at {location}')


def mesh_nodes(root=None):
    if root is None:
        return cmds.ls(type='mesh',long=True,noIntermediate=True) or []
    return cmds.listRelatives(root,allDescendents=True,type='mesh',fullPath=True) or []


def mesh_fn(shape):
    return om.MFnMesh(om.MSelectionList().add(shape).getDagPath(0))


def export_layout(root,stage):
    # Unity identifies mesh subassets by name even when the DAG paths differ.
    transforms={shape.rsplit('|',1)[0] for shape in mesh_nodes(root)}
    counts=Counter(node.rsplit('|',1)[-1] for node in transforms)
    reserved=set(counts)
    for node in sorted(transforms,key=lambda path:(-path.count('|'),path)):
        group_names=node.split('|')[3:-1]
        name=node.rsplit('|',1)[-1]
        if counts[name]==1:
            continue
        scope='_'.join(group for group in group_names if group not in ('Props','Paths'))
        unique=name+'__'+scope
        serial=2
        while unique in reserved:
            unique=f'{name}__{scope}_{serial}'
            serial+=1
        cmds.rename(node,unique)
        reserved.add(unique)
    export(root,ROOT/'Layouts_FBX'/f'{stage}_Layout_V2.fbx')


def describe(row,priority,asset,root):
    file=f'{asset.stage}/{asset.name}.fbx'
    box=rounded(cmds.exactWorldBoundingBox(root))
    parts={}
    motion={}
    triangles=0
    for shape in mesh_nodes(root):
        node=shape.rsplit('|',1)[0]
        name=node.rsplit('|',1)[-1]
        fn=mesh_fn(shape)
        triangles+=sum(fn.getTriangles()[0])
        parts[name]={'pivot_m':rounded(cmds.xform(node,q=True,worldSpace=True,rotatePivot=True)),
                     'parent':node.rsplit('|',2)[-2],'faces':fn.numPolygons}
        moving=MOVING.get(name)
        if asset.name=='Drawbridge' and name=='Deck':
            moving=('rotate','X')
        if moving:
            motion[name]={'motion':moving[0],'axis':moving[1],'pivot_m':parts[name]['pivot_m']}
    return {'file':file,'list_row':row,'priority':priority,'bounds_m':[box[:3],box[3:]],
            'size_m':rounded(box[axis+3]-box[axis] for axis in range(3)),'triangles':triangles,
            'meshes':parts,'moving_parts':motion,'root_pivot_m':[0,0,0]}


def build_assets(items,stages=('Shared','Forest','Ruins','Sanctuary')):
    manifest=[]
    for stage in stages:
        fresh()
        sheet=cmds.group(empty=True,name=stage+'_Asset_Masters')
        row_index=0
        for row,priority,asset in items:
            if asset.stage!=stage:
                continue
            root=asset.build()
            info=describe(row,priority,asset,root)
            export(root,ROOT/info['file'])
            manifest.append(info)
            root=cmds.parent(root,sheet)[0]
            pitch=32 if asset.name.startswith('Isle_') and 'Cluster' not in asset.name else 8
            if pitch==32:
                layout_pos=(row_index*32,0,0)
            else:
                layout_pos=(row_index%7*8,0,-25-(row_index//7)*9)
            cmds.setAttr(root+'.translate',*layout_pos,type='double3')
            row_index+=1
            print(f"Asset {info['file']} · {info['triangles']} triangles",flush=True)
        cmds.file(rename=str(ROOT/'Maya'/f'{stage}_Asset_Masters.ma'))
        cmds.file(save=True,type='mayaAscii',force=True)
    return manifest


def camera(root):
    box=cmds.exactWorldBoundingBox(root)
    center=[(a+b)/2 for a,b in zip(box[:3],box[3:])]
    width=max(b-a for a,b in zip(box[:3],box[3:]))
    node,shape=cmds.camera(name='Layout_Overview_Camera',orthographic=True)
    cmds.setAttr(node+'.translate',center[0]+width,center[1]+width*.95,center[2]+width*1.35,type='double3')
    target=cmds.createNode('transform',name='Camera_Target')
    cmds.setAttr(target+'.translate',*center,type='double3')
    cmds.delete(cmds.aimConstraint(target,node,aimVector=(0,0,-1),upVector=(0,1,0),worldUpType='scene'))
    cmds.delete(target)
    cmds.setAttr(shape+'.orthographicWidth',width*1.22)
    cmds.setAttr(shape+'.farClipPlane',100000)


def build_layouts(items,archive,scratch,stages=BUILDERS):
    layouts={}
    index={(asset.stage,asset.name):asset for _,_,asset in items}
    for stage in stages:
        layout_fn=BUILDERS[stage]
        fresh()
        refs=References(archive,scratch)
        layout=Layout(stage,index,refs)
        layout_fn(layout)
        layout.finish_paths()
        cmds.delete(refs.root)
        if stage=='Sanctuary':
            group=cmds.createNode('transform',name='Lighting',parent=layout.root)
            for name,color,pos in (
                ('Observatory_Glow',(.29,.59,1),(0,2.4,.6)),('Sun_Garden_Glow',(.44,.53,1),(81.5,2.25,-3.2)),
                ('Altar_Glow',(.57,.34,1),(0,2.28,-43.7)),('Crystal_West_Glow',(.30,.72,1),(-21.8,1.65,-.4)),
            ):
                point=cmds.pointLight(name=name,intensity=1.16,decayRate=2)
                cmds.setAttr(point+'.color',*color,type='double3')
                light=cmds.listRelatives(point,parent=True,fullPath=True)[0]
                light=cmds.parent(light,group)[0]
                cmds.setAttr(light+'.translate',*pos,type='double3')
        camera(layout.root)
        meta=layout.metadata()
        cmds.select(clear=True)
        cmds.file(rename=str(ROOT/'Maya'/f'{stage}_Layout_V2.ma'))
        cmds.file(save=True,type='mayaAscii',force=True)
        export_layout(layout.root,stage)
        meta['bounds_m']=rounded(cmds.exactWorldBoundingBox(layout.root))
        meta['mesh_count']=len(mesh_nodes(layout.root))
        layouts[stage]=meta
        print(f"Layout {stage} · {len(layout.zones)} zones · {len(layout.links)} crossings",flush=True)
    return layouts


def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('--archive',type=Path,default=ARCHIVE)
    parser.add_argument('--scratch',type=Path,default=PACKAGE.parent/'Read'/'.layout-v2-reference'/'imported')
    parser.add_argument('--only',choices=('assets','layouts','layout-fbx','both'),default='both')
    parser.add_argument('--stage',choices=('Shared',*BUILDERS))
    args=parser.parse_args()
    cmds.loadPlugin('fbxmaya',quiet=True)
    (ROOT/'Maya').mkdir(parents=True,exist_ok=True)
    file=ROOT/'manifest.json'
    if args.only=='layout-fbx':
        for stage in ((args.stage,) if args.stage in BUILDERS else BUILDERS):
            cmds.file(str(ROOT/'Maya'/f'{stage}_Layout_V2.ma'),open=True,force=True)
            export_layout('|'+stage+'_Layout_V2',stage)
        return
    manifest=json.loads(file.read_text(encoding='utf-8')) if file.exists() and (args.only!='both' or args.stage) else {}
    manifest.update({'project':'Waygate Isles · Layout V2','art_direction':'GramG Biomes reference pass','authoring':'Maya 2027',
                     'units':'meter','up':'+Y','front':'+Z','terrain_walk_plane_y_m':0})
    items=catalog()
    if args.only!='layouts':
        if args.stage:
            updated={asset['file']:asset for asset in build_assets(items,(args.stage,))}
            by_name={asset['file']:asset for asset in manifest.get('assets',[])}
            by_name.update(updated)
            manifest['assets']=list(by_name.values())
        else:
            manifest['assets']=build_assets(items)
        manifest.pop('verification',None)
        file.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')
    if args.only!='assets' and args.stage!='Shared':
        stages=(args.stage,) if args.stage else BUILDERS
        manifest.setdefault('layouts',{}).update(build_layouts(items,args.archive.resolve(),args.scratch.resolve(),stages))
        file.write_text(json.dumps(manifest,ensure_ascii=False,indent=2)+'\n',encoding='utf-8')


if __name__=='__main__':
    try:
        main()
    finally:
        maya.standalone.uninitialize()

"""Build and verify the Ancient Ruins sunrail assets with Maya's mayapy."""

import json
import sys
from math import cos, pi, sin
from pathlib import Path

import maya.standalone

maya.standalone.initialize()
from maya import cmds, mel
from maya.api import OpenMaya as om


SOURCE = Path(__file__).resolve().parent
PROJECT = SOURCE.parents[1]
sys.path.insert(0, str(PROJECT / 'Waygate_Isles_Layout_V2' / 'Maya' / 'Source'))
import meshwork

ART = PROJECT / 'Final_Game' / 'Assets' / 'Game' / 'Art' / 'Biomes' / 'Ruins'
STONE, SAND, SAND_LIGHT, SHADOW = 'A0867E', 'C5A08A', 'D8B69A', '795640'
BRASS, BRONZE, GOLD = 'A87540', '664432', 'E8BC69'
FIRE, HOT, AMBER = 'DE8841', 'FFCF79_emit', 'FFAE50'


def rgb(_stage, key):
    return tuple(int(key[i:i + 2], 16) / 255 for i in (0, 2, 4))


def shader(stage, key):
    name = f'M_{key}'
    group = name + 'SG'
    if not cmds.objExists(group):
        material = cmds.shadingNode('lambert', asShader=True, name=name)
        color = rgb(stage, key)
        cmds.setAttr(material + '.color', *color, type='double3')
        if key.endswith('_emit'):
            cmds.setAttr(material + '.incandescence', *(c * .55 for c in color), type='double3')
        group = cmds.sets(name=group, empty=True, renderable=True, noSurfaceShader=True)
        cmds.connectAttr(material + '.outColor', group + '.surfaceShader', force=True)
    return group


# Reuse the project's flat normals, vertex colors, projected UVs, and pivot conventions.
meshwork.rgb = rgb
meshwork.material = shader


def new_scene():
    cmds.file(new=True, force=True)
    cmds.currentUnit(linear='m')
    cmds.upAxis(axis='y')


def rail_channel():
    asset = meshwork.Asset('Ruins', 'Sunrail_Channel')
    stone = asset.part('Sandstone_Channel')
    stone.block((0, .028, 0), (1.08, .056, 1.2), SHADOW, .03)
    stone.block((0, .07, 0), (1.04, .11, 1.18), SAND, .035)
    stone.block((0, .122, 0), (.61, .045, 1.16), STONE, .012)
    for side in (-1, 1):
        x = side * .42
        stone.block((x, .16, -.27 * side), (.23, .13, .59), SAND_LIGHT, .045)
        stone.block((x, .154, .31 * side), (.23, .11, .53), SAND, .027)
        stone.block((side * .31, .154, 0), (.039, .05, 1.14), BRASS, .012)
        for z in (-.39, .34):
            stone.cylinder((x, .219, z), .11, .052, BRASS, sides=8)
    stone.glyph((0, .148, -.04), .32, 'arrow', GOLD, axis='y')
    return asset


def turning_rail():
    asset = meshwork.Asset('Ruins', 'Sunrail_Turntable')
    base = asset.part('Sandstone_Base')
    base.profile((0, 0, 0), [(0, 1.84, 1.84), (.06, 2.02, 2.02), (.17, 1.90, 1.90),
                              (.22, 1.78, 1.78)], [SHADOW, STONE, SAND_LIGHT], sides=10)
    base.loop((0, .225, 0), 1.68, 1.52, .07, BRONZE, sides=14)
    for i in range(8):
        angle = i * pi / 4
        x, z = .86 * sin(angle), .86 * cos(angle)
        base.block((x, .22, z), (.18, .15, .13), SAND if i % 2 else SAND_LIGHT, .027, angle)
        base.cylinder((x, .306, z), .076, .035, BRASS, sides=7)
    guide = asset.part('Guide', (0, .225, 0))
    guide.cylinder((0, .282, 0), 1.35, .13, BRASS, sides=12)
    guide.cylinder((0, .354, 0), .82, .064, BRONZE, sides=12)
    guide.loop((0, .39, 0), .88, .76, .055, GOLD, sides=12)
    for side in (-1, 1):
        guide.bar((side * .30, .39, .21), (side * .45, .35, .84), .13, BRASS, tip=.08)
        guide.bar((side * .30, .455, .21), (side * .45, .415, .84), .035, GOLD, tip=.026)
    guide.glyph((0, .398, .03), .49, 'sun', HOT, axis='y')
    guide.glyph((0, .39, .64), .28, 'arrow', AMBER, axis='y')
    return asset


def sun_seed():
    asset = meshwork.Asset('Ruins', 'Sunrail_Seed')
    seed = asset.part('Seed')
    radius, sides = .43, 12
    levels = [(r * radius, 2 * radius * (1 - r*r)**.5, 2 * radius * (1 - r*r)**.5)
              for r in (-.98, -.82, -.50, -.12, .26, .62, .86, .98)]
    colors = [[(FIRE, 'F4B956', 'D49A4A')[(face + row) % 3] for face in range(sides)] for row in range(7)]
    seed.profile((0, 0, 0), levels, colors, sides=sides, caps=(BRASS, GOLD))
    seed.loop((0, 0, 0), .887, .823, .052, BRASS, sides=12, axis='z')
    seed.loop((0, 0, 0), .887, .823, .064, BRASS, sides=12)
    for side in (-1, 1):
        seed.cylinder((0, .424 * side, 0), .29, .043, BRONZE, sides=10)
        seed.cylinder((0, .452 * side, 0), .18, .028, HOT, sides=8)
    for angle in (pi / 6, pi * 5 / 6, pi * 3 / 2):
        seed.cylinder((sin(angle) * .434, 0, cos(angle) * .434), .079, .12, GOLD, sides=6)
    return asset


def inspect(root):
    shapes = cmds.listRelatives(root, allDescendents=True, type='mesh', fullPath=True)
    parts, triangles = {}, 0
    for shape in shapes:
        node = cmds.listRelatives(shape, parent=True, fullPath=True)[0]
        mesh = om.MFnMesh(om.MSelectionList().add(shape).getDagPath(0))
        if not mesh.numUVs() or not mesh.getColorSetNames():
            raise RuntimeError(f'Missing UVs or vertex colors: {node}')
        triangles += sum(mesh.getTriangles()[0])
        parts[node.rsplit('|', 1)[1]] = [round(v, 4) for v in cmds.xform(node, q=True, ws=True, rp=True)]
    bounds = [round(v, 4) for v in cmds.exactWorldBoundingBox(root)]
    return {'triangles': triangles, 'bounds_m': [bounds[:3], bounds[3:]], 'mesh_pivots_m': parts}


def export(asset):
    new_scene()
    root = asset.build()
    record = inspect(root)
    cmds.file(rename=str(SOURCE / f'{asset.name}.ma'))
    cmds.file(save=True, type='mayaAscii', force=True)
    path = ART / f'{asset.name}.fbx'
    mel.eval('FBXResetExport')
    mel.eval('FBXExportUpAxis y')
    mel.eval('FBXExportSmoothingGroups -v true')
    mel.eval('FBXExportHardEdges -v true')
    cmds.select(root, replace=True)
    mel.eval(f'FBXExport -f "{path.as_posix()}" -s')

    new_scene()
    cmds.file(str(path), i=True, type='FBX', options='fbx')
    imported = inspect(asset.name)
    if imported != record:
        raise RuntimeError(f'{asset.name} changed on FBX round trip: {record} -> {imported}')
    print(asset.name, record, flush=True)
    return {'file': f'Ruins/{path.name}', **record}


cmds.loadPlugin('fbxmaya', quiet=True)
records = [export(create()) for create in (rail_channel, turning_rail, sun_seed)]
(SOURCE.parent / 'manifest_sunrail.json').write_text(json.dumps(records, indent=2) + '\n', encoding='utf-8')
maya.standalone.uninitialize()

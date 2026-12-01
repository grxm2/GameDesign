from collections import defaultdict
from math import cos, pi, sin, sqrt

from maya import cmds
from maya.api import OpenMaya as om


PALETTES = {
    'Forest': ('b7d47b', '89ad62', '657f50', '817475', '61575d', '788889', '9caaa3', 'c8ccad', '91674c', 'bc8b60', 'a6e8cb', '73974d'),
    'Ruins': ('edc195', 'c99669', 'af7c57', '855e49', '5f463a', 'a0867e', 'b99d90', 'ddbb8c', '8e6149', 'b78862', 'ffe5ae', '898c5d'),
    'Sanctuary': ('79aec1', '538696', '3c677c', '56597c', '3e435f', '616b92', '858bae', 'a7a6ce', '66617d', '9b8ba1', 'c2adf9', '54929c'),
    'Shared': ('929cb0', '63708a', '435470', '525873', '353d55', '525c73', '8490a7', 'b3bfd0', '695650', 'a88062', 'a9e5fa', '6d977c'),
}
SLOTS = ('top', 'rim', 'edge', 'rock', 'deep', 'stone', 'facet', 'cap', 'wood', 'plank', 'rune', 'leaf')
BIOME_COLORS = {
    'Forest': {'earth_low':'6d6063','earth_mid':'796c70','earth_high':'887a7d','earth_band':'72686d',
               'lip_dark':'78954f','lip_low':'8eb35a','lip_mid':'9fc16a','lip_high':'abc972',
               'trail_a':'819293','trail_b':'99aaa8','trail_c':'a6b3aa','trail_d':'728684','scree':'788b94'},
    'Ruins': {'earth_low':'654936','earth_mid':'795640','earth_high':'95694d','earth_band':'714b39',
              'lip_dark':'a97a52','lip_low':'c09264','lip_mid':'d2a475','lip_high':'e2b68a',
              'trail_a':'ae8e76','trail_b':'c09c81','trail_c':'d0a98a','trail_d':'a28272','scree':'9b7c68'},
    'Sanctuary': {'earth_low':'404362','earth_mid':'4e5274','earth_high':'5a5e81','earth_band':'474a69',
                  'lip_dark':'406d7e','lip_low':'4e8294','lip_mid':'5b94a7','lip_high':'6fa3b8',
                  'trail_a':'747c9b','trail_b':'8a91ab','trail_c':'9fa4bc','trail_d':'646d87','scree':'767da1'},
}
SPECIAL = {
    'gold': 'e8bc69', 'brass': 'a87540', 'shade_brass': '664432', 'light_brass': 'f4d38c',
    'ember': 'ffae50', 'tide': '70d8f0', 'pink': 'e698a9', 'blue': '829feb',
    'linen': 'f5deb1', 'moss': '78954d', 'fruit': 'cc6265', 'cyan': '8de8f7',
    'violet': '9f7fe8', 'glass': 'badde8', 'dark_glass': '638fae', 'ink': '323b52',
    'sand': 'dfac7c', 'flax': 'ca9d6e', 'spark': 'e6fbd2', 'stone_brown':'9a785f',
    'rose':'d48faa', 'primrose':'e1c178', 'petal_cream':'f5d6bb', 'lavender':'be9ee7',
    'crystal_blue':'719fc7', 'crystal_violet':'8474bc', 'linen_shadow':'ceb291',
}
EMISSION = {'gold': .12, 'ember': .32, 'tide': .34, 'rune': .50, 'cyan': .42, 'violet': .36, 'spark': .65}
TONES={'top_shade':('top',.965),'top_light':('top',1.042),'top_light_soft':('top',1.019),'top_soft':('top',.985)}


def rgb(stage, key):
    if key in TONES:
        base,amount=TONES[key]
        return tuple(min(1,c*amount) for c in rgb(stage,base))
    if key in SLOTS:
        color=PALETTES[stage][SLOTS.index(key)]
    else:
        color=BIOME_COLORS.get(stage,{}).get(key) or SPECIAL[key]
    return tuple(int(color[i:i+2], 16) / 255 for i in (0, 2, 4))


def material(stage, key):
    name = f'{stage}_{key}' if key in SLOTS or key in TONES or key in BIOME_COLORS.get(stage,{}) else f'V2_{key}'
    sg = name + '_SG'
    if not cmds.objExists(sg):
        shader = cmds.shadingNode('lambert', asShader=True, name=name)
        cmds.setAttr(shader + '.color', *rgb(stage, key), type='double3')
        strength = EMISSION.get(key, 0)
        if strength:
            cmds.setAttr(shader + '.incandescence', *(c * strength for c in rgb(stage, key)), type='double3')
        sg = cmds.sets(name=sg, empty=True, renderable=True, noSurfaceShader=True)
        cmds.connectAttr(shader + '.outColor', sg + '.surfaceShader', force=True)
    return sg


def add(left, right):
    return tuple(a + b for a, b in zip(left, right))


def sub(left, right):
    return tuple(a - b for a, b in zip(left, right))


def scale(vector, amount):
    return tuple(value * amount for value in vector)


def dot(left, right):
    return sum(a * b for a, b in zip(left, right))


def cross(a, b):
    return (a[1]*b[2] - a[2]*b[1], a[2]*b[0] - a[0]*b[2], a[0]*b[1] - a[1]*b[0])


def unit(v):
    return scale(v, 1 / sqrt(dot(v, v)))


class Mesh:
    def __init__(self):
        self.vertices = []
        self.faces = []
        self.colors = []

    def append(self, vertices, faces, colors):
        offset = len(self.vertices)
        self.vertices.extend(vertices)
        self.faces.extend([offset + i for i in face] for face in faces)
        self.colors.extend([colors] * len(faces) if isinstance(colors, str) else colors)

    def transformed(self, source, transform):
        self.append([transform(point) for point in source.vertices], source.faces, source.colors)

    def rings(self, rings, colors, bottom, top, split=False):
        count = len(rings[0])
        faces = [list(reversed(range(count)))] if bottom else []
        paints = [bottom] if bottom else []
        for row, color in enumerate(colors):
            for i in range(count):
                n = (i + 1) % count
                a, b, c, d = row*count+i, row*count+n, (row+1)*count+n, (row+1)*count+i
                ink = color[i] if not isinstance(color, str) else color
                if split:
                    faces.extend(([a, b, c], [a, c, d]))
                    paints.extend((ink, ink))
                else:
                    faces.append([a, b, c, d])
                    paints.append(ink)
        if top:
            faces.append(list(range((len(rings)-1)*count, len(rings)*count)))
            paints.append(top)
        self.append([p for ring in rings for p in ring], faces, paints)

    def profile(self, center, levels, color, *, sides=10, axis='y', phase=None, caps=None):
        phase = pi / sides if phase is None else phase
        rings = []
        for height, width, depth in levels:
            ring = []
            for i in range(sides):
                angle = (2 * pi * i / sides) + phase
                x, z = sin(angle) * width / 2, cos(angle) * depth / 2
                p = {'y': (x, height, z), 'z': (x, -z, height), 'x': (height, -x, z)}[axis]
                ring.append(add(center, p))
            rings.append(ring)
        sides_colors = [color] * (len(levels)-1) if isinstance(color, str) else color
        self.rings(rings, sides_colors, *(caps or (sides_colors[0], sides_colors[-1])))

    def block(self, center, sizes, color, bevel=.04, yaw=0):
        w, h, d = sizes
        b = min(bevel, w*.22, h*.25, d*.22)
        profile = [(-h/2, b), (-h/2+b, 0), (h/2-b, 0), (h/2, b)] if b else [(-h/2, 0), (h/2, 0)]
        rings = []
        for y, inset in profile:
            x, z = w/2-inset, d/2-inset
            corner = min(b * .72, x*.25, z*.25)
            outline = [(-x+corner,z),(x-corner,z),(x,z-corner),(x,-z+corner),(x-corner,-z),(-x+corner,-z),(-x,-z+corner),(-x,z-corner)] if b else [(-x,z),(x,z),(x,-z),(-x,-z)]
            rings.append([add(center, (x*cos(yaw)+z*sin(yaw), y, -x*sin(yaw)+z*cos(yaw))) for x,z in outline])
        self.rings(rings, [color]*(len(rings)-1), color, color)

    def cylinder(self, center, diameter, height, color, *, sides=12, axis='y', bevel=.02):
        edge = min(bevel, height*.25, diameter*.12)
        profile = [(-height/2,diameter-2*edge),(-height/2+edge,diameter),(height/2-edge,diameter),(height/2,diameter-2*edge)] if edge else [(-height/2,diameter),(height/2,diameter)]
        self.profile(center, [(level[0], level[1], level[1]) for level in profile], color, sides=sides, axis=axis)

    def bar(self, start, end, width, color, *, tip=None, sides=7):
        direction = unit(sub(end, start))
        reference = (0, 1, 0) if abs(direction[1]) < .9 else (0, 0, 1)
        x = unit(cross(direction, reference))
        z = cross(x, direction)
        rings = []
        for point, diameter in ((start, width), (end, width if tip is None else tip)):
            rings.append([add(point, add(scale(x, sin(i*2*pi/sides)*diameter/2), scale(z, cos(i*2*pi/sides)*diameter/2))) for i in range(sides)])
        self.rings(rings, [color], color, color)

    def outline(self, outline, low, high, color, axis='y'):
        # The input list travels from left to right along its positive second axis.
        rings = [[(x, h, z) if axis == 'y' else (x, -z, h) for x, z in outline] for h in (low, high)]
        self.rings(rings, [color], color, color)

    def lozenge(self, center, sizes, colors, sides=7, phase=0):
        x, y, z = sizes
        self.profile(center, [(-y/2,x*.12,z*.12),(-y*.29,x*.72,z*.72),(-y*.07,x,z),(y*.28,x*.88,z*.88),(y/2,x*.28,z*.28)], colors, sides=sides, phase=phase, caps=(colors[0],colors[-1]))

    def gem(self, start, end, diameter, color, highlight='cap', sides=6):
        path = sub(end, start)
        direction = unit(path)
        x = unit(cross(direction, (0, 1, 0) if abs(direction[1]) < .9 else (0, 0, 1)))
        z = cross(x, direction)
        rings = []
        for at, size in ((0,.14),(.29,1),(.72,.84),(1,.035)):
            center = add(start, scale(path, at))
            rings.append([add(center, add(scale(x, sin(i*2*pi/sides)*diameter*size/2), scale(z, cos(i*2*pi/sides)*diameter*size/2))) for i in range(sides)])
        accents = [highlight if i in (0, sides-2) else color for i in range(sides)]
        self.rings(rings, [color, accents, accents], color, highlight)

    def loop(self, center, outer, inner, depth, color, *, sides=14, axis='y'):
        vertices = []
        for y, diameter in ((-depth/2,outer),(depth/2,outer),(depth/2,inner),(-depth/2,inner)):
            for i in range(sides):
                angle = (2*i + 1) * pi / sides
                x, z = sin(angle)*diameter/2, cos(angle)*diameter/2
                vertices.append(add(center, (x, y, z) if axis == 'y' else (x,-z,y)))
        faces = []
        for row in range(4):
            n = (row + 1) % 4
            for i in range(sides):
                j = (i + 1) % sides
                faces.append([row*sides+i,row*sides+j,n*sides+j,n*sides+i])
        self.append(vertices, faces, color)

    def glyph(self, center, size, kind, color, axis='z', angle=0):
        shapes = {
            'diamond': [[(0,.48),(.34,0),(0,-.48),(-.34,0),(0,.48)]],
            'crescent': [[(.25,.44),(-.14,.35),(-.36,.02),(-.20,-.32),(.20,-.44),(.37,-.22),(.03,-.19),(-.10,.08),(.25,.44)]],
            'star': [[((.49 if i%2 == 0 else .22)*sin(i*pi/5),(.49 if i%2 == 0 else .22)*cos(i*pi/5)) for i in range(11)]],
            'sun': [[(.26*sin(i*pi/4), .26*cos(i*pi/4)) for i in range(9)]] + [[(.33*sin(i*pi/4),.33*cos(i*pi/4)),(.48*sin(i*pi/4),.48*cos(i*pi/4))] for i in range(8)],
            'wave': [[(-.48,-.15),(-.26,.12),(-.06,.16),(.13,-.08),(.28,-.12),(.48,.14)]],
            'ember': [[(0,.49),(.29,.08),(.24,-.23),(0,-.44),(-.25,-.22),(-.29,.03),(0,.49)],[(0,-.24),(.08,-.06),(0,.15),(-.09,-.04),(0,-.24)]],
            'arrow': [[(-.34,-.10),(0,.36),(.34,-.10)],[(0,.32),(0,-.40)]],
            'A': [[(-.33,-.45),(0,.45),(.33,-.45)],[(-.21,-.13),(.21,-.13)]],
            'B': [[(-.27,-.44),(-.27,.44),(.13,.44),(.28,.31),(.28,.14),(.10,0),(-.27,0)],[(.10,0),(.30,-.15),(.30,-.33),(.13,-.44),(-.27,-.44)]],
            'C': [[(.30,.32),(.16,.44),(-.14,.44),(-.30,.26),(-.30,-.26),(-.14,-.44),(.16,-.44),(.30,-.32)]],
        }
        for line in shapes[kind]:
            points = []
            for x,y in line:
                u,v = x*cos(angle)-y*sin(angle),x*sin(angle)+y*cos(angle)
                points.append(add(center, (u*size,v*size,0) if axis == 'z' else (u*size,0,v*size)))
            for a,b in zip(points, points[1:]):
                self.bar(a,b,size*.055,color,sides=5)


def make_mesh(parent, name, mesh, pivot, stage):
    transform = cmds.createNode('transform', name=name, parent=parent)
    selection = om.MSelectionList().add(transform)
    node = selection.getDependNode(0)
    vertices = [om.MPoint(*(100*(a-b) for a,b in zip(point,pivot))) for point in mesh.vertices]
    counts = [len(face) for face in mesh.faces]
    flat_faces = [i for face in mesh.faces for i in face]
    fn = om.MFnMesh()
    obj = fn.create(vertices, counts, flat_faces, parent=node)
    om.MFnDagNode(obj).setName(name+'Shape')
    path = fn.getPath().fullPathName()
    fn.setEdgeSmoothings(list(range(fn.numEdges)), [False] * fn.numEdges)
    fn.cleanupEdgeSmoothing()
    fn.updateSurface()
    uv_u, uv_v = [], []
    for face_index, face in enumerate(mesh.faces):
        normal = fn.getPolygonNormal(face_index)
        axes = [0,1,2]
        axes.remove(max(axes, key=lambda axis: abs(normal[axis])))
        uv_u.extend(mesh.vertices[i][axes[0]] for i in face)
        uv_v.extend(mesh.vertices[i][axes[1]] for i in face)
    fn.setUVs(uv_u, uv_v)
    fn.assignUVs(counts, list(range(len(flat_faces))))
    color_lists = defaultdict(list)
    for i, key in enumerate(mesh.colors):
        color_lists[key].append(i)
    if len(color_lists) == 1:
        cmds.sets(path, edit=True, forceElement=material(stage, mesh.colors[0]))
    else:
        for key, faces in color_lists.items():
            cmds.sets([f'{path}.f[{i}]' for i in faces], edit=True, forceElement=material(stage, key))
    cmds.polyColorSet(path, create=True, colorSet='BiomeColors', representation='RGBA')
    cmds.polyColorSet(path, currentColorSet=True, colorSet='BiomeColors')
    vertex_colors = [om.MColor((*rgb(stage, key), 1)) for key, count in zip(mesh.colors, counts) for _ in range(count)]
    fn.setFaceVertexColors(vertex_colors, [i for i,n in enumerate(counts) for _ in range(n)], flat_faces)
    cmds.setAttr(transform+'.translate', *pivot, type='double3')
    return cmds.ls(transform, long=True)[0]


class Asset:
    def __init__(self, stage, name):
        self.stage = stage
        self.name = name
        self.parts = {}

    def part(self, name=None, pivot=(0,0,0), parent=None):
        name = name or self.name+'_Mesh'
        mesh = Mesh()
        self.parts[name] = (mesh, pivot, parent)
        return mesh

    def build(self, parent=None, name=None):
        root = cmds.createNode('transform', name=name or self.name, **({'parent': parent} if parent else {}))
        root = cmds.ls(root, long=True)[0]
        nodes = {None: (root, (0,0,0))}
        for name,(mesh,pivot,ancestor) in self.parts.items():
            group, parent_pivot = nodes[ancestor]
            node = make_mesh(group, name, mesh, pivot, self.stage)
            cmds.setAttr(node+'.translate', *sub(pivot, parent_pivot), type='double3')
            nodes[name] = node, pivot
        return root

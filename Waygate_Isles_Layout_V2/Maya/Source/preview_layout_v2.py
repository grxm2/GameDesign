from pathlib import Path
import argparse
import os

os.environ.setdefault('QT_QPA_PLATFORM','offscreen')
from PySide6.QtCore import QPointF, QRectF, Qt
from PySide6.QtGui import QColor, QFont, QGuiApplication, QImage, QPainter
import numpy as np

from build_layout_v2 import ROOT, cmds, mesh_fn, mesh_nodes, maya
from models import STAGES


BACKGROUNDS={'Forest':((142,190,213),(159,207,232)), 'Ruins':((200,154,160),(212,169,174)), 'Sanctuary':((71,88,143),(92,111,164))}
TITLES={'Forest':'Floating Forest','Ruins':'Ancient Ruins','Sanctuary':'Crystal Sanctuary'}
DETAIL={'Forest':('Seed_Court',32),'Ruins':('Weigh_House',32),'Sanctuary':('Night_Observatory',33)}
TINTS={'Forest':((.95,.984,1.06),(1.075,1.025,.93)), 'Ruins':((.995,.954,.995),(1.11,1.00,.88)),
       'Sanctuary':((.786,.904,1.159),(.88,.99,1.15))}


def normalized(vector):
    return vector / np.linalg.norm(vector)


def basis(direction):
    facing=normalized(np.array(direction))
    horizontal=normalized(np.cross((0,1,0),facing))
    vertical=np.cross(facing,horizontal)
    return np.column_stack((horizontal,vertical,facing))


def load_geometry(root):
    vertices,polygons,colors,emissions=[],[],[],[]
    palette={}
    for shape in mesh_nodes(root):
        fn=mesh_fn(shape)
        if not fn.numPolygons or cmds.getAttr(shape+'.intermediateObject'):
            continue
        points=np.array([(p.x*.01,p.y*.01,p.z*.01) for p in fn.getPoints(4)])
        counts,corners=fn.getTriangles()
        shaders,assignments=fn.getConnectedShaders(0)
        paint=[]
        for group in shaders:
            from maya.api import OpenMaya as om
            name=om.MFnDependencyNode(group).name()
            if name not in palette:
                shader=(cmds.listConnections(name+'.surfaceShader',source=True,destination=False) or ['lambert1'])[0]
                def channel(key, default):
                    return cmds.getAttr(shader+'.'+key)[0] if cmds.attributeQuery(key,node=shader,exists=True) else default
                palette[name]=(channel('color',(.52,.58,.63)),channel('incandescence',(0,0,0)))
            paint.append(palette[name])
        for index,count in enumerate(counts):
            material=assignments[index] if len(assignments) else -1
            color,emit=paint[material] if material>=0 else ((.51,.57,.62),(0,0,0))
            colors.extend([color]*count)
            emissions.extend([emit]*count)
        polygons.append(np.array(corners).reshape(-1,3)+len(vertices))
        vertices.extend(points)
    return tuple(np.asarray(v) if not isinstance(v,list) else np.array(v) for v in (vertices,np.concatenate(polygons),colors,emissions))


def viewport(projected, width,height,padding, focus=None, world_width=None):
    if focus is None:
        bottom=projected[:,:2].min(axis=0)
        top=projected[:,:2].max(axis=0)
        focus=(bottom+top)/2
        pixels_per_m=min((width-2*padding)/(top[0]-bottom[0]),(height-2*padding)/(top[1]-bottom[1]))
    else:
        pixels_per_m=width/world_width
    pixel=projected.copy()
    pixel[:,0]=(projected[:,0]-focus[0])*pixels_per_m+width/2
    pixel[:,1]=(focus[1]-projected[:,1])*pixels_per_m+height/2
    return pixel


def raster(screen,triangles,active,width,height, *, identifiers=False):
    depth=np.full((height,width),-np.inf,dtype=np.float32)
    ids=np.full((height,width),-1,dtype=np.int32) if identifiers else None
    for index in active:
        (ax,ay,ad),(bx,by,bd),(cx,cy,cd)=screen[triangles[index]]
        x0=max(0,int(np.floor(min(ax,bx,cx))))
        x1=min(width,int(np.ceil(max(ax,bx,cx))))
        y0=max(0,int(np.floor(min(ay,by,cy))))
        y1=min(height,int(np.ceil(max(ay,by,cy))))
        denominator=(by-cy)*(ax-cx)+(cx-bx)*(ay-cy)
        if x1<=x0 or y1<=y0 or abs(denominator)<1e-10:
            continue
        xx=np.arange(x0,x1)[None,:]+.5-cx
        yy=np.arange(y0,y1)[:,None]+.5-cy
        u=((by-cy)*xx+(cx-bx)*yy)/denominator
        v=((cy-ay)*xx+(ax-cx)*yy)/denominator
        w=1-u-v
        zz=u*ad+v*bd+w*cd
        tile=depth[y0:y1,x0:x1]
        swap=(u>=-1e-7)&(v>=-1e-7)&(w>=-1e-7)&(zz>tile)
        tile[swap]=zz[swap]
        if identifiers:
            ids[y0:y1,x0:x1][swap]=index
    return depth,ids


def contact_shade(depth, ids, normals, pixel_size):
    visible=ids>=0
    finite=np.where(visible,depth,0)
    normal=normals[ids[visible]]
    shade=np.zeros(len(normal),dtype=np.float32)
    for radius in (.18,.42):
        offset=max(1,round(radius/pixel_size))
        for dx,dy in ((offset,0),(-offset,0),(0,offset),(0,-offset)):
            neighbor=np.roll(finite,(-dy,-dx),(0,1))[visible]
            exists=np.roll(visible,(-dy,-dx),(0,1))[visible]
            dz=neighbor-depth[visible]
            distance=np.sqrt((offset*pixel_size)**2+dz*dz)
            approach=(normal[:,0]*dx*pixel_size-normal[:,1]*dy*pixel_size+normal[:,2]*dz)/distance
            shade+=np.where(exists,np.clip((approach-.17)*1.75,0,1)*np.clip(1.10-distance/(radius*2.4),0,1),0)
    return np.clip(shade*.108,0,.38)


def picture(geometry, stage, width, height, direction, focus=None, span=None, shadows=True, lamps=()):
    vertices,triangles,colors,emissions=geometry
    if focus is not None:
        tri_points=vertices[triangles]
        center=np.array(focus)
        keep=(np.linalg.norm(tri_points.mean(axis=1)-center,axis=1)<span*1.12)
        triangles,colors,emissions=triangles[keep],colors[keep],emissions[keep]
    frame=basis(direction)
    screen=viewport(vertices@frame,width,height,29, None if focus is None else (np.array(focus)@frame)[:2],span)
    a,b,c=np.moveaxis(vertices[triangles],1,0)
    normals=np.cross(b-a,c-a)
    normals/=np.maximum(np.linalg.norm(normals,axis=1)[:,None],1e-12)
    view=normals@frame[:,2]
    depth,ids=raster(screen,triangles,np.flatnonzero(view>1e-8),width,height,identifiers=True)
    on=ids>=0
    light=normalized(np.array((-.52,1,-.49)))
    diffuse=np.clip(normals@light,0,1)
    shadow=1
    occlusion=0
    world_points=None
    if shadows:
        light_frame=basis(light)
        light_space=vertices@light_frame
        shadow_pixels=viewport(light_space,1360,1360,5)
        shadow_depth,_=raster(shadow_pixels,triangles,np.flatnonzero(diffuse>0),1360,1360)
        # Recover world position from the screen depth and project into the light buffer.
        px,py=np.meshgrid(np.arange(width)+.5,np.arange(height)+.5)
        denominator=screen[:,0].max()-screen[:,0].min()
        scale=np.ptp(vertices@frame[:,0])/denominator
        origin=screen[0,:2]
        uv0=(vertices[0]@frame)[:2]
        camera_coords=np.column_stack(((px[on]-origin[0])*scale+uv0[0],(origin[1]-py[on])*scale+uv0[1],depth[on]))
        world_points=camera_coords@frame.T
        light_coords=world_points@light_frame
        light_scale=(shadow_pixels[:,0].max()-shadow_pixels[:,0].min())/np.ptp(light_space[:,0])
        sx=np.floor((light_coords[:,0]-light_space[0,0])*light_scale+shadow_pixels[0,0]).astype(int)
        sy=np.floor((light_space[0,1]-light_coords[:,1])*light_scale+shadow_pixels[0,1]).astype(int)
        exposed=np.zeros(len(sx))
        samples=((0,0),(-2,0),(2,0),(0,-2),(0,2),(-1,-1),(-1,1),(1,-1),(1,1))
        for dx,dy in samples:
            hit=shadow_depth[np.clip(sy+dy,0,1359),np.clip(sx+dx,0,1359)]
            exposed+=(light_coords[:,2]+.105>=hit)/len(samples)
        shadow=.19+.81*exposed
        occlusion=contact_shade(depth,ids,normals@frame,scale)
    visible=ids[on]
    n=normals[visible]
    ambient=.615+.215*np.maximum(0,n[:,1])+.038*np.maximum(0,n[:,2])
    sky,key=TINTS[stage]
    sunlight=.24*diffuse[visible]*shadow
    paint=colors[visible]*(ambient[:,None]*np.array(sky)+sunlight[:,None]*np.array(key))
    paint+=emissions[visible]*.28+np.array([.028,.033,.046])
    if shadows:
        paint*=1-occlusion[:,None]*np.array([.91,.83,.70])
    if lamps and world_points is not None:
        for origin,tone,radius in lamps:
            delta=np.asarray(origin)-world_points
            distance=np.linalg.norm(delta,axis=1).clip(.01)
            incidence=np.maximum(0,np.einsum('ij,ij->i',n,delta)/distance)
            flood=np.clip(1-distance/radius,0,1)**1.8*incidence
            paint+=flood[:,None]*np.array(tone)*.55
    paint=np.clip(paint,0,1)
    top,bottom=[np.array(c) for c in BACKGROUNDS[stage]]
    blend=np.linspace(0,1,height)[:,None,None]
    pixels=np.broadcast_to((1-blend)*top+blend*bottom,(height,width,3)).copy().astype(np.uint8)
    pixels[on]=(paint*255).astype(np.uint8)
    return QImage(pixels.data,width,height,width*3,QImage.Format.Format_RGB888).copy()


def caption(canvas,stage,subtitle):
    painter=QPainter(canvas)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    painter.setPen(QColor('#f7f1e6') if stage=='Sanctuary' else QColor('#203441'))
    painter.setFont(QFont('Segoe UI',19,QFont.Weight.DemiBold))
    painter.drawText(QPointF(34,43),TITLES[stage])
    painter.setFont(QFont('Segoe UI',10,QFont.Weight.Medium))
    painter.drawText(QPointF(36,66),subtitle)
    painter.end()


def make_layout_previews(stage,directory):
    cmds.file(str(ROOT/'Maya'/f'{stage}_Layout_V2.ma'),open=True,force=True)
    root=f'|{stage}_Layout_V2'
    geometry=load_geometry(root)
    lamps=[]
    for shape in cmds.listRelatives(root,allDescendents=True,type='pointLight',fullPath=True) or ():
        origin=cmds.xform(shape.rsplit('|',1)[0],query=True,worldSpace=True,translation=True)
        lamps.append((origin,cmds.getAttr(shape+'.color')[0],5.8))
    overview=picture(geometry,stage,1770,1130,(.73,1.01,1.25),lamps=lamps)
    overview=overview.scaled(1536,980,Qt.AspectRatioMode.IgnoreAspectRatio,Qt.TransformationMode.SmoothTransformation)
    caption(overview,stage,'LAYOUT V2   /   OVERVIEW')
    assert overview.save(str(directory/f'{stage}_Overview.png'))
    zone,span=DETAIL[stage]
    focus=cmds.xform(root+'|Zones|'+zone,q=True,worldSpace=True,translation=True)
    focus[1]-=1.7
    detail=picture(geometry,stage,1843,1200,(.98,.85,1.22),focus=focus,span=span,lamps=lamps)
    detail=detail.scaled(1536,1000,Qt.AspectRatioMode.IgnoreAspectRatio,Qt.TransformationMode.SmoothTransformation)
    assert detail.save(str(directory/f'{stage}_Detail.png'))


def make_asset_sheet(stage,directory):
    cmds.file(str(ROOT/'Maya'/f'{stage}_Asset_Masters.ma'),open=True,force=True)
    roots=cmds.listRelatives(f'|{stage}_Asset_Masters',children=True,fullPath=True)
    columns=5 if stage!='Shared' else 3
    cw,ch=253,174
    rows=(len(roots)+columns-1)//columns
    canvas=QImage(columns*cw+30,rows*ch+95,QImage.Format.Format_RGB32)
    canvas.fill(QColor('#e9e5dc'))
    painter=QPainter(canvas)
    painter.setRenderHint(QPainter.RenderHint.Antialiasing)
    painter.setPen(QColor('#253842'))
    painter.setFont(QFont('Segoe UI',19,QFont.Weight.DemiBold))
    painter.drawText(QPointF(22,40),(TITLES.get(stage) or 'Shared')+'   /   Models')
    for i,root in enumerate(roots):
        x,y=15+(i%columns)*cw,64+(i//columns)*ch
        asset=picture(load_geometry(root),stage if stage!='Shared' else 'Forest',244,143,(.70,.67,1.2),shadows=False)
        painter.drawImage(QPointF(x,y),asset)
        painter.setFont(QFont('Segoe UI',9,QFont.Weight.Medium))
        painter.drawText(QRectF(x,y+144,244,24),Qt.AlignmentFlag.AlignCenter,root.split('|')[-1])
    painter.end()
    assert canvas.save(str(directory/f'{stage}_Models.png'))


if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--stage',choices=STAGES)
    parser.add_argument('--layouts-only',action='store_true')
    args=parser.parse_args()
    app=QGuiApplication([])
    directory=Path(ROOT/'Previews')
    directory.mkdir(exist_ok=True)
    try:
        stages=(args.stage,) if args.stage else STAGES
        for stage in stages:
            make_layout_previews(stage,directory)
            print(f'Layout previews · {stage}',flush=True)
        if not args.layouts_only:
            for stage in stages if args.stage else (*STAGES,'Shared'):
                make_asset_sheet(stage,directory)
                print(f'Model sheet · {stage}',flush=True)
    finally:
        maya.standalone.uninitialize()

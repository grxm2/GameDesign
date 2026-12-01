from math import atan2, cos, cosh, degrees, hypot, pi, sin
from random import Random
import re
from zipfile import ZipFile

from maya import cmds, mel

from meshwork import Asset
from biome_style import tube
from models import ISLAND_SIZES, bridge_deck, path, tuft


class References:
    def __init__(self, archive, scratch):
        self.archive=archive
        self.scratch=scratch
        self.cache={}
        self.root=cmds.group(empty=True,name='Reference_Asset_Library')
        mel.eval('FBXResetImport')
        mel.eval('FBXImportMode -v add')

    def place(self,file,parent,name):
        if file not in self.cache:
            path=self.scratch / file
            path.parent.mkdir(parents=True,exist_ok=True)
            with ZipFile(self.archive) as archive:
                path.write_bytes(archive.read('GramG/Waygate_Isles_Biomes/'+file))
            namespace='GramG_'+path.stem
            if cmds.namespace(exists=namespace):
                namespace+='_'+path.parent.name
            nodes=cmds.file(str(path),i=True,type='FBX',namespace=namespace,returnNewNodes=True,ignoreVersion=True)
            for shader in cmds.ls(namespace+':*',materials=True) or ():
                swatch=re.search(r':M_([0-9A-Fa-f]{6})(_emit|_veil|_wind)?(?:\d+)?$',shader)
                if not swatch or not cmds.attributeQuery('color',node=shader,exists=True):
                    continue
                # FBX imports these named GramG swatches as linear values. Restore
                # the source palette values before mixing the props with new meshes.
                code,finish=swatch.groups()
                color=tuple(int(code[i:i+2],16)/255 for i in (0,2,4))
                cmds.setAttr(shader+'.color',*color,type='double3')
                if finish=='_emit' and cmds.attributeQuery('incandescence',node=shader,exists=True):
                    cmds.setAttr(shader+'.incandescence',*(channel*.22 for channel in color),type='double3')
            transforms=cmds.ls(nodes,type='transform',long=True) or []
            roots=[node for node in transforms if node.count('|')==1]
            if not roots:
                raise RuntimeError(f'No mesh hierarchy in {file}')
            group=cmds.group(roots,parent=self.root,name='Imported_'+path.stem)
            self.cache[file]=cmds.ls(group,long=True)[0]
        duplicate=cmds.duplicate(self.cache[file],returnRootsOnly=True,name=name)[0]
        duplicate=cmds.parent(duplicate,parent)[0]
        full=cmds.ls(duplicate,long=True)[0]
        if full.rsplit('|',1)[-1]!=name:
            actual=cmds.rename(full,name)
            full=parent+'|'+actual.rsplit('|',1)[-1]
        for node in sorted(cmds.listRelatives(full,allDescendents=True,fullPath=True) or (),key=lambda node: -node.count('|')):
            short=node.rsplit('|',1)[-1]
            if ':' in short:
                cmds.rename(node,short.rsplit(':',1)[-1])
        return full


def transform(node,x,y,z,yaw=0,sc=1):
    cmds.setAttr(node+'.translate',x,y,z,type='double3')
    cmds.setAttr(node+'.rotateY',yaw)
    if sc!=1:
        cmds.setAttr(node+'.scale',sc,sc,sc,type='double3')
    return node


def label(node,value):
    cmds.addAttr(node,longName='unityZoneName',dataType='string')
    cmds.setAttr(node+'.unityZoneName',value,type='string')


class Layout:
    def __init__(self,stage,catalog,references):
        self.stage=stage
        self.catalog=catalog
        self.ref=references
        self.root=cmds.createNode('transform',name=stage+'_Layout_V2')
        self.zones_group='|'+self.root+'|'+cmds.createNode('transform',name='Zones',parent=self.root)
        self.crossings='|'+self.root+'|'+cmds.createNode('transform',name='Crossings',parent=self.root)
        self.zones={}
        self.links=[]
        self.routes={}

    def add_zone(self,key,title,variant,x,z,islet=None):
        name=title.replace(' ','_').replace('-','_')
        root=cmds.createNode('transform',name=name,parent=self.zones_group)
        root=cmds.ls(root,long=True)[0]
        label(root,title)
        cmds.createNode('transform',name='Paths',parent=root)
        cmds.createNode('transform',name='Props',parent=root)
        paths=root+'|Paths'
        props=root+'|Props'
        if islet:
            self.ref.place(islet,root,'Terrain_Islet')
            sizes=(4,1.83,3)
        else:
            self.catalog[self.stage,'Isle_'+variant].build(parent=root)
            sizes=ISLAND_SIZES[variant]
        transform(root,x,0,z)
        self.zones[key]={'title':title,'origin':[x,0,z],'size':list(sizes),'root':root,'paths':paths,'props':props}
        self.routes[key]=[]

    def prop(self,key,name,x,z,y=0,yaw=0,sc=1,stage=None,instance=None):
        asset=self.catalog[stage or self.stage,name]
        root=asset.build(parent=self.zones[key]['props'],name=instance or name)
        return transform(root,x,y,z,yaw,sc)

    def old(self,key,name,x,z,y=0,yaw=0,sc=1,stage=None,instance=None):
        root=self.ref.place(f'{stage or self.stage}/{name}.fbx',self.zones[key]['props'],instance or name)
        return transform(root,x,y,z,yaw,sc)

    def road(self,key,start,end,width=3):
        dx,dz=end[0]-start[0],end[1]-start[1]
        along_x=abs(dx)>abs(dz)
        cx,cz=(start[0]+end[0])/2,(start[1]+end[1])/2
        x_radius,z_radius=(abs(dx)/2,width/2) if along_x else (width/2,abs(dz)/2)
        self.routes[key].append(((cx-x_radius,cz-z_radius,cx+x_radius,cz+z_radius),along_x))

    def finish_paths(self):
        def subtract(rect,occupied):
            ax,az,bx,bz=rect
            x0,z0=max(ax,occupied[0]),max(az,occupied[1])
            x1,z1=min(bx,occupied[2]),min(bz,occupied[3])
            if x1<=x0 or z1<=z0:
                return [rect]
            borders=((ax,az,x0,bz),(x1,az,bx,bz),(x0,az,x1,z0),(x0,z1,x1,bz))
            return [(a,b,c,d) for a,b,c,d in borders if c-a>.001 and d-b>.001]
        for key,routes in self.routes.items():
            if not routes:
                continue
            network=Asset(self.stage,'Paving')
            output=network.part('Flagstones')
            occupied=[]
            for rectangle,along_x in routes:
                fragments=[rectangle]
                for earlier in occupied:
                    fragments=[piece for fragment in fragments for piece in subtract(fragment,earlier)]
                for x0,z0,x1,z1 in fragments:
                    cx,cz=(x0+x1)/2,(z0+z1)/2
                    length,width=(x1-x0,z1-z0) if along_x else (z1-z0,x1-x0)
                    part=next(iter(path(self.stage,'Straight_2m',length,width,seed=f'{key}/{x0:.2f}/{z0:.2f}').parts.values()))[0]
                    if along_x:
                        output.transformed(part,lambda p: (cx+p[2],p[1]-.089,cz-p[0]))
                    else:
                        output.transformed(part,lambda p: (cx+p[0],p[1]-.089,cz+p[2]))
                occupied.append(rectangle)
            network.build(parent=self.zones[key]['paths'])

    def tiny_frame(self,key,x,z):
        frame=self.old(key,'HoleFrame',x,z,stage='Shared' if self.stage=='Forest' else self.stage,instance='Tiny_Ember_HoleFrame')
        cmds.addAttr(frame,longName='clearWidthM',attributeType='double',defaultValue=1)
        cmds.addAttr(frame,longName='clearHeightM',attributeType='double',defaultValue=1.1)

    def ground_details(self,key,points):
        dressing=Asset(self.stage,'Edge_Details')
        mesh=dressing.part()
        rand=Random(self.stage+' '+key)
        for cx,cz in points:
            if self.stage=='Ruins':
                mesh.lozenge((cx,.015,cz),(1.36,.155,.82),('lip_low','sand','top','lip_high'),sides=8,phase=rand.uniform(0,pi))
            for i in range(17):
                x,z=cx+rand.uniform(-.72,.72),cz+rand.uniform(-.50,.50)
                s=rand.uniform(.085,.30)
                if i%5==0:
                    mesh.lozenge((x,s*.36,z),(s*1.8,s*.88,s*1.42),('earth_mid','rock','scree','facet'),sides=7,phase=rand.uniform(0,pi))
                elif self.stage=='Ruins' or i%3==1:
                    color='flax' if self.stage=='Ruins' else rand.choice(('leaf','lip_low','moss'))
                    tuft(mesh,x,z,rand.uniform(.15,.32),color)
                else:
                    h=rand.uniform(.14,.34)
                    stem=rand.uniform(-.052,.056)
                    head=(x+stem,h,z+.038)
                    mesh.bar((x,.008,z),head,.023,'leaf',tip=.013,sides=5)
                    mesh.bar((x+stem*.5,h*.41,z+.02),(x-stem*1.34-.042,h*.61,z+.042),.035,'lip_mid',tip=.008,sides=4)
                    if self.stage=='Sanctuary':
                        cap=rand.choice(('lavender','crystal_violet','crystal_blue'))
                        mesh.lozenge(head,(s*.62,.075,s*.57),('leaf','crystal_violet',cap,'rune'),sides=7,phase=i)
                        if i%4==0:
                            mesh.gem((x,h+.22,z),(x+.028,h+.26,z-.01),.035,'spark','cyan',sides=4)
                    else:
                        petal=rand.choice(('rose','primrose','petal_cream','lavender'))
                        for j in range(5):
                            theta=j*2*pi/5
                            mesh.lozenge((head[0]+.051*sin(theta),h,head[2]+.051*cos(theta)),(.064,.029,.060),('leaf',petal,petal,petal),sides=5,phase=theta)
                        mesh.cylinder((head[0],h+.009,head[2]),.055,.025,'gold',sides=7,bevel=.005)
        dressing.build(parent=self.zones[key]['props'])

    def heavy_sign(self,side,x,z):
        asset=Asset('Ruins','HeavyLabel_'+side+'_Mount')
        mesh=asset.part()
        mesh.block((x,.071,z-.056),(.45,.142,.35),'stone',bevel=.035)
        mesh.bar((x,.124,z-.065),(x,.91,z-.065),.12,'wood',tip=.105,sides=5)
        asset.build(parent=self.zones['B']['props'])
        self.prop('B','HeavyLabel_'+side,x,z,.67)

    def crossing(self,a,b,start,end,kind='fixed'):
        dx,dz=end[0]-start[0],end[1]-start[1]
        length=hypot(dx,dz)
        heading=degrees(atan2(dx,dz))
        title=self.zones[a]['title']+' crossing to '+self.zones[b]['title']
        root=cmds.createNode('transform',name=title.replace(' ','_'),parent=self.crossings)
        label(root,title)
        transform(root,start[0],0,start[1],heading)
        if kind in ('extend','drawbridge'):
            item='ExtendBridge' if kind=='extend' else 'Drawbridge'
            bridge=self.catalog[self.stage,item].build(parent=root)
            landing=(length-6)/2
            transform(bridge,0,0,landing)
            adapter=Asset(self.stage,'Bridge_Thresholds')
            mesh=adapter.part()
            for z in (landing/2,length-landing/2):
                mesh.block((0,-.10,z),(2.08,.2,landing+.045),'stone',bevel=.025)
                mesh.block((0,-.024,z),(1.99,.048,landing),'facet',bevel=.014)
            adapter.build(parent=root)
        else:
            self.fixed_bridge(root,length,kind)
        self.links.append({'from':a,'to':b,'start':[start[0],0,start[1]],'end':[end[0],0,end[1]],'length_m':round(length,3),'type':kind})

    def fixed_bridge(self,root,length,kind):
        style='WindCauseway' if kind=='wind' else 'RopeBridge' if self.stage=='Forest' else 'StoneBridge'
        width=2.16 if kind=='wind' else 3
        asset=Asset(self.stage,style)
        mesh=asset.part('Deck')
        if style=='RopeBridge':
            rails=asset.part('Ropes_and_Posts')
            rand=Random(f'{self.stage}/{root}')
            divisions=round(length/.34)
            step=length/divisions
            def sag(z):
                arch=(cosh(1.47*(2*z/length-1))-1)/(cosh(1.47)-1)
                return -.30*(1-arch)
            for i in range(divisions):
                z=(i+.5)*step
                plank=width-rand.uniform(.01,.14)
                shift=rand.uniform(-.04,.04)
                y=sag(z)+rand.uniform(-.010,.011)
                mesh.block((shift,y-.072,z),(plank,.144,step-rand.uniform(.014,.042)),rand.choice(('plank','wood','plank')),bevel=.030,yaw=rand.uniform(-.019,.019))
                for x in (-plank*.386,plank*.386):
                    mesh.cylinder((shift+x,y+.006,z),.055,.022,'stone_brown',sides=6,bevel=.006)
            for x in (-1.50,1.50):
                for z in (.105,length-.105):
                    rails.profile((x,0,z),[(-.18,.20,.20),(-.07,.24,.23),(.71,.207,.208),(.91,.213,.216),(.96,.18,.181)],('wood','wood','plank','wood'),sides=9)
                    coil=[(x+.118*cos(j*pi/3),.745+j*.009,z+.118*sin(j*pi/3)) for j in range(13)]
                    tube(rails,coil,[.034]*len(coil),'flax')
                samples=[.104+(length-.208)*i/(divisions-1) for i in range(divisions)]
                for y,color,diameter in ((.83,'flax',.051),(.16,'flax',.042),(-.149,'wood',.11)):
                    tube(rails,[(x,y+sag(z),z) for z in samples],[diameter]*len(samples),color)
                for i in range(1,9):
                    z=(i+.15*sin(i))*length/9.5
                    s=sag(z)
                    tube(rails,[(x,.16+s,z),(x*.994,.48+s,z+.044),(x,.82+s,z)],[.031,.024,.026],'flax')
        else:
            bridge_deck(mesh,length,width,self.stage,0)
            for side in (-1,1):
                x=side*(width/2-.075)
                mesh.block((x,-.174,length/2),(.19,.30,length),'deep',bevel=.028)
                mesh.block((x,-.027,length/2),(.085,.066,length),'gold' if kind=='wind' else 'facet',bevel=.009)
            if kind=='wind':
                for i in range(round(length/.62)):
                    mesh.glyph((0,.016,(i+.55)*.62),.31,'arrow','cyan',axis='y')
        asset.build(parent=root)

    def wall(self,key,name,x,z,length,yaw=0):
        asset=Asset(self.stage,name)
        mesh=asset.part()
        rand=Random(name)
        row_count=7 if self.stage=='Forest' else 6
        nominal=length/round(length/.82)
        for row in range(row_count):
            breaks=[-length/2]+[-length/2+(i+(row%2)*.45)*nominal for i in range(1,round(length/nominal))]+[length/2]
            omit=rand.randrange(len(breaks)-1) if row==row_count-1 else -1
            for i,(a,b) in enumerate(zip(breaks,breaks[1:])):
                if i==omit and self.stage=='Ruins':
                    continue
                height=.37 if row!=row_count-1 else rand.uniform(.26,.36)
                chip=.065 if rand.random()<.2 else .031
                angle=rand.uniform(-.05,.05) if row==row_count-1 else 0
                mesh.block(((a+b)/2,row*.386+height/2,0),(b-a-.023,height,.56+rand.uniform(-.056,.078)),rand.choice(('stone','stone','facet','trail_a','trail_d')),bevel=chip,yaw=angle)
                if row==row_count-1 and i!=omit:
                    mesh.block(((a+b)/2,row*.386+height+.067,0),(b-a-.054,.134,.67),'cap',bevel=.038,yaw=angle)
        root=asset.build(parent=self.zones[key]['props'])
        transform(root,x,0,z,yaw)

    def metadata(self):
        return {'file':f'Layouts_FBX/{self.stage}_Layout_V2.fbx','zones':{key:{k:v for k,v in item.items() if k in ('title','origin','size')} for key,item in self.zones.items()},'crossings':self.links,'reused_gramg_fbx':sorted(self.ref.cache)}


def forest(l):
    for args in (
        ('A','Arrival Meadow','Court_M_A',0,24.5),('B','Seed Court','Hub_L',0,0),('C','Wildrose Orchard','Court_M_A',30,0),
        ('D','Bluebell Garden','Court_M_B',0,-24.5),('E','Crown Arch','Terrace_S_A',-26,0),('F','Summit','Court_M_B',-49,0),
        ('Ember','Canopy Relay Ember Terrace','Terrace_S_B',-26,-16),('Tide','Canopy Relay Tide Terrace','Terrace_S_A',-26,-32),
        ('Far','Canopy Relay Far Console','Terrace_S_B',-45,-32),('Islet','Forest Islet',None,17.5,17,'Forest/ForestIslet_01.fbx'),
    ):
        l.add_zone(*args)
    for args in (
        ('A','B',(0,17),(0,10)),('B','C',(13,0),(20,0)),('B','D',(0,-10),(0,-17)),('B','E',(-13,0),(-20,0)),
        ('E','F',(-32,0),(-39,0)),('E','Ember',(-26,-4.5),(-26,-11.5)),('Ember','Tide',(-26,-20.5),(-26,-27.5),'extend'),
        ('Tide','Far',(-32,-32),(-39,-32),'extend'),
    ):
        l.crossing(*args)
    for key,start,end in (
        ('A',(0,-7.5),(0,1.75)),('B',(-13,0),(13,0)),('B',(0,3.8),(0,10)),('B',(0,3.8),(7.15,3.8)),('B',(7.15,1.5),(7.15,3.8)),('B',(0,-10),(0,-1.5)),
        ('C',(-10,0),(-2.7,0)),('D',(0,7.5),(0,2.7)),('E',(-6,0),(6,0)),('E',(0,-4.5),(0,-1.5)),
        ('F',(10,0),(-4.6,0)),('Ember',(0,-4.5),(0,4.5)),('Tide',(0,4.5),(0,0)),('Tide',(-6,0),(0,0)),('Far',(6,0),(1.5,0)),
    ):
        l.road(key,start,end)
    l.prop('A','Waystone',2.48,.3)
    l.prop('A','RuneBall',-2.81,-1.0)
    l.old('A','Signpost',3.67,-3.6,yaw=21)
    l.old('A','Fence_Broken',-5.9,-4.9,yaw=-11)
    l.old('A','Tree_Pine',-6.85,4.66,sc=.87)
    l.old('A','Tree_Pine_Variation',5.74,4.6,sc=.81)
    l.prop('A','Isle_EdgeCluster_A',-4.9,4.75)
    l.old('A','MeadowFlowers',6.75,-3.55,sc=.83)
    l.old('A','Rock_Boulder',-7.57,.96,sc=.64)
    l.prop('B','Windmill_Tower',-3.25,-3.77,yaw=13)
    l.prop('B','RuneSocket',-7.75,-3.4)
    l.prop('B','UnitPedestal',4.2,-3.5)
    l.prop('B','RuneAxis_mm',4.2,-3.558,1.2)
    l.old('B','Tree_Broadleaf',-9.1,5.51,sc=1.07)
    l.old('B','Tree_Round',9.6,5.2,sc=1.05)
    l.old('B','CrystalCluster_Green',-10.19,4.08,sc=.76,yaw=12)
    l.old('B','MeadowFlowers',9.25,-5.90,sc=1.02)
    l.old('B','Rock_Boulder',-9.11,-5.76,sc=.83,yaw=29)
    l.old('B','Fence_Broken',8.17,-6.18,sc=.92,yaw=-16)
    l.prop('B','Plaque_Stone',7,-4.65)
    for key,name,yaw in (('C','Wildrose',-25),('D','Bluebell',25)):
        l.prop(key,'Windwheel_'+name,0,0,yaw=yaw)
        l.old(key,'SwitchButton',-4.25,-3.26,stage='Shared')
        l.prop(key,'Arrow_Engraved',2.65,2.7,yaw=yaw)
    for x,z,yaw in ((-6.2,-4.98,13),(.4,-5.3,78),(6.6,-4.03,131)):
        l.prop('C','Orchard_Tree',x,z,yaw=yaw)
    l.old('C','Fence_Broken',4.7,5.6,yaw=13)
    l.old('C','MeadowFlowers',5.57,-4.73,sc=.91)
    l.prop('D','Bluebell_Patch',-6.1,-4.1)
    l.prop('D','Bluebell_Patch',5.9,-3.6,yaw=38)
    l.old('D','Woodland_Mushrooms',4.95,4.7)
    l.old('D','Hedge',-6.21,-4.86,sc=.82,yaw=17)
    l.old('D','Hedge',-4.50,-5.38,sc=.93,yaw=18)
    l.old('D','Rock_Boulder',6.82,-2.84,sc=.66,yaw=-17)
    l.prop('E','TeamArch',-1.7,0,yaw=90)
    l.prop('E','Waystone',2.9,-1.96,instance='Team_Checkpoint')
    l.old('E','Bush_A',-3.7,-2.1,sc=.74)
    l.old('E','Bush_A',-3.3,2.38,sc=.80)
    l.prop('Ember','CoopPlate_Ember',2.11,-.70,stage='Shared')
    l.tiny_frame('Ember',2.34,1.76)
    l.prop('Tide','Latch_Lever',.1,-2.32,instance='First_Latch')
    l.prop('Tide','CoopPlate_Tide',2.6,-2.7,stage='Shared')
    l.prop('Far','CoopPlate_Tide',-1.89,2,stage='Shared',instance='Far_Tide_Plate')
    l.prop('Far','CoopPlate_Ember',-1.89,-2,stage='Shared',instance='Far_Ember_Plate')
    l.prop('Far','Waystone',-3.55,0)
    l.wall('F','MeadowWall',.85,-4.72,6)
    l.old('F','Gate',.80,0,yaw=90,stage='Shared')
    l.old('F','Portal_Green',-4.82,0,yaw=90)
    l.old('F','Tree_Pine',-5.3,-4.7,sc=.74)
    l.old('F','Tree_Pine_Variation',5.98,-4.72,sc=.75)
    l.old('F','Rock_Boulder',6.67,4.83,sc=.70)
    for key,points in (
        ('A',((-7.4,2.3),(-5.1,-4.8),(5.5,4.4),(6.7,-4.4))),('B',((-9.05,6.55),(-8.4,-6.85),(9.3,5.55),(8.6,-7.0))),
        ('C',((-5.52,-4.60),(5.1,4.64),(7.05,-4.1))),('D',((-7.1,3.4),(-5.0,-5.35),(6.55,3.3))),
        ('E',((-4.4,-2.05),(3.85,2.14))),('F',((-6.25,-4.7),(5.5,-4.7),(6.1,4.9))),
    ):
        l.ground_details(key,points)


def ruins(l):
    for args in (
        ('A','Arrival','Terrace_S_A',0,21.5),('B','Weigh House','Hub_L',0,0),('C','Brass Quarry','Court_M_A',30,-2.5),
        ('D','Iron Foundry','Court_M_B',3,-24.5),('E','Copper Court','Court_M_A',30,-24.5),('F','Balance Arch','Terrace_S_B',3,-43.5),
        ('G','Sanctum','Court_M_B',3,-62.5),('Near','Counterweight Court Near','Terrace_S_A',22,-43.5),
        ('Far','Counterweight Court Far Plate','Terrace_S_B',41,-48.5),('Release','Counterweight Court Release','Terrace_S_A',41,-38.5),
        ('Islet','Ruins Islet',None,-14,-17,'Ruins/RuinsIslet_01.fbx'),
    ):
        l.add_zone(*args)
    for args in (
        ('A','B',(0,17),(0,10)),('B','C',(13,-1.25),(20,-1.25)),('B','D',(1.5,-10),(1.5,-17)),('C','E',(30,-10),(30,-17)),
        ('D','E',(13,-24.5),(20,-24.5),'drawbridge'),('D','F',(3,-32),(3,-39)),('F','G',(3,-48),(3,-55)),('F','Near',(9,-43.5),(16,-43.5)),
        ('Near','Far',(28,-46.3),(35,-46.3),'extend'),('Near','Release',(28,-40.7),(35,-40.7),'extend'),
    ):
        l.crossing(*args)
    for key,start,end in (
        ('A',(0,-4.5),(0,1.8)),('B',(0,10),(0,3.85)),('B',(0,3.8),(8.15,3.8)),('B',(8.15,3.8),(8.15,-1.25)),
        ('B',(8.15,-1.25),(13,-1.25)),('B',(8.15,-1.25),(8.15,-6.75)),('B',(8.15,-6.75),(1.5,-6.75)),('B',(1.5,-6.75),(1.5,-10)),
        ('C',(-10,1.25),(0,1.25)),('C',(0,1.25),(0,-7.5)),('D',(-1.5,7.5),(-1.5,.6)),('D',(-1.5,.6),(0,.6)),('D',(0,.6),(0,-7.5)),
        ('D',(0,0),(10,0)),('E',(-10,0),(0,0)),('E',(0,0),(0,7.5)),('F',(0,-4.5),(0,4.5)),('F',(1.5,0),(6,0)),
        ('G',(0,7.5),(0,-2.6)),('Near',(-6,0),(2.8,0)),('Near',(2.8,0),(2.8,-2.8)),('Near',(2.8,-2.8),(6,-2.8)),
        ('Near',(2.8,0),(2.8,2.8)),('Near',(2.8,2.8),(6,2.8)),('Far',(-6,2.2),(0,2.2)),('Release',(-6,-2.2),(0,-2.2)),
    ):
        l.road(key,start,end)
    l.prop('A','Waystone',2.25,.25)
    l.prop('A','Isle_EdgeCluster_B',-3.89,2.04)
    layout_scale=l.prop('B','BalanceScale',0,-.65)
    for dirn in (-1,1):
        tray='L' if dirn<0 else 'R'
        parent=cmds.ls(layout_scale+'|Beam|Tray_'+tray,long=True)[0]
        for index,letter in enumerate('ABC'):
            socket=l.catalog['Ruins','Socket_'+letter].build(parent=parent)
            transform(socket,dirn*(-.52+index*.52),-1.064,-.10)
    l.heavy_sign('Left',-2.83,.72)
    l.heavy_sign('Right',2.83,.72)
    l.old('B','Pillar_Broken_Warm',-8.75,-6.35,yaw=14)
    l.old('B','Pillar_Broken_Warm',-9.42,-3.5,yaw=73,sc=.75)
    l.old('B','FallenColumn',-7.5,5.99,yaw=-37)
    l.old('B','Sand_Buried_Tiles',-6.67,-3.30,sc=1.50,yaw=19)
    l.old('B','Sand_Drift',-8.54,-5.15,sc=.85)
    l.old('B','Rock_Boulder_Warm',-9.24,3.98,sc=.91)
    l.prop('C','WeightRack',4.68,-3.58,yaw=-18)
    for i,mass in enumerate((1,2,4)):
        x=2+i*2
        l.prop('C','BrassWeight_'+str(mass)+'kg',x,-1.85,.21)
        l.prop('C','Socket_'+'ABC'[i],x,-1.84,.115)
    l.prop('C','Isle_EdgeCluster_A',6.2,4.8)
    l.old('C','Sand_Drift',-5.4,-4.8,sc=.7)
    l.old('C','CrystalCluster_Gold',5.76,4.58,sc=.79)
    l.prop('D','CrateDispenser',-5.7,-2.8,yaw=45)
    l.old('D','PressurePlate',2.81,-3.72)
    l.old('D','Barrel',-6.9,3.5,stage='Forest')
    l.old('D','Crate_Decor',-4.38,-4.9,stage='Forest',yaw=21)
    l.old('D','Sand_Buried_Tiles',-6.84,2.07,sc=1.27,yaw=-14)
    l.prop('D','Latch_Lever',6.3,-2.48,yaw=45)
    l.prop('E','UnitPedestal',3.72,-2.72)
    l.prop('E','Counterweight_kg',3.72,-2.778,1.2)
    l.old('E','Tree_Broadleaf_Olive',5.91,4.36,sc=.86)
    l.old('E','Tree_Broadleaf_Olive',-6.6,-4.16,yaw=97,sc=.83)
    l.prop('F','TeamArch',0,.59,yaw=0)
    l.prop('Near','CoopPlate_Tide',-1.8,2.46,stage='Shared')
    l.prop('Far','Latch_Lever',-1.1,-.7,instance='First_Latch')
    l.prop('Far','CoopPlate_Ember',2.21,1.31,stage='Shared')
    l.prop('Release','Latch_Lever',2.4,-.9,instance='Release_Lever')
    l.tiny_frame('Release',2.30,1.62)
    l.wall('G','VaultWall',4.57,-4.59,6,yaw=0)
    l.old('G','Barrier_Gold',0,1.54)
    l.old('G','Portal_Gold',0,-3.71)
    l.old('G','BrokenArch',-5.9,-4.97,yaw=-5,sc=.83)
    l.old('G','Sand_Drift',5.71,-2.79,sc=.72)
    l.old('G','Sand_Buried_Tiles',-6.75,2.86,sc=1.32,yaw=10)
    for key,points in (
        ('A',((-3.90,-2.13),(3.50,2.10))),('B',((-8.8,-4.7),(-6.9,7.75),(8.4,6.75),(-7.65,-6.45))),
        ('C',((-7.25,3.62),(-5.3,-5.75),(7.15,4.2))),('D',((-6.6,4.8),(-4.5,-5.25),(5.7,-5.2))),
        ('E',((-6.72,-4.9),(6.2,-4.58),(5.89,4.79))),('G',((-5.43,-5.15),(6.1,-4.2),(-6.1,4.2))),
    ):
        l.ground_details(key,points)


def sanctuary(l):
    for args in (
        ('A','Start','Terrace_S_A',0,21.5),('B','Night Observatory','Hub_L',0,0),('C','Crescent Terrace','Court_M_A',30,0),
        ('D','Star Gallery','Court_M_B',57,0),('E','Sun Garden','Court_M_A',84,0),('F','Zenith Arch','Terrace_S_B',0,-21.5),
        ('G','Altar','Court_M_B',0,-40.5),('Signal','Signal Observatory Signal Plate','Terrace_S_A',19,-21.5),
        ('Dial','Signal Observatory Ember Glyph Dial','Terrace_S_B',38,-21.5),
        ('Crystal1','Crystal Islet 1',None,-21.73,0,'Sanctuary/SanctuaryIslet_01.fbx'),
        ('Crystal2','Crystal Islet 2',None,-9.3,18.4,'Sanctuary/SanctuaryIslet_02.fbx'),
        ('Crystal3','Crystal Islet 3',None,9.3,18.4,'Sanctuary/SanctuaryIslet_03.fbx'),
    ):
        l.add_zone(*args)
    for args in (
        ('A','B',(0,17),(0,10)),('B','C',(13,0),(20,0)),('C','D',(40,0),(47,0)),('D','E',(67,0),(74,0)),
        ('B','F',(0,-10),(0,-17)),('F','G',(0,-26),(0,-33)),('F','Signal',(6,-21.5),(13,-21.5),'extend'),
        ('Signal','Dial',(25,-21.5),(32,-21.5),'extend'),('B','Crystal1',(-13,0),(-20,0),'wind'),
        ('B','Crystal2',(-9.3,9.5),(-9.3,17.05),'wind'),('B','Crystal3',(9.3,9.5),(9.3,17.05),'wind'),
    ):
        l.crossing(*args)
    for key,start,end in (
        ('A',(0,-4.5),(0,1.7)),('B',(-13,0),(-2.25,0)),('B',(2.25,0),(13,0)),('B',(0,10),(0,2.1)),
        ('B',(0,-2.35),(0,-10)),('B',(-9.3,0),(-9.3,9.5)),('B',(9.3,0),(9.3,9.5)),('B',(-2.25,0),(-2.25,-2.35)),
        ('B',(-2.25,-2.35),(0,-2.35)),('B',(0,-2.35),(2.25,-2.35)),('B',(2.25,-2.35),(2.25,0)),('B',(0,2.1),(2.25,2.1)),('B',(2.25,2.1),(2.25,0)),
        ('C',(-10,0),(10,0)),('D',(-10,0),(10,0)),('E',(-10,0),(3.25,0)),('F',(0,-4.5),(0,4.5)),('F',(1.5,0),(6,0)),
        ('G',(0,7.5),(0,-3.5)),('Signal',(-6,0),(6,0)),('Dial',(-6,0),(-1.3,0)),
    ):
        l.road(key,start,end,width=2.2 if key=='B' and start[0] in (-2.25,2.25) else 3)
    l.prop('A','Waystone',2.82,1.0)
    l.prop('A','StarLantern',-2.50,1.47)
    l.prop('B','StarlightEmitter',0,0,yaw=90)
    l.wall('B','SanctumWall',-6.45,-5.85,8)
    l.old('B','Tree_Broadleaf_Teal',-6.22,6.14,sc=.91,yaw=-18)
    l.old('B','Tree_Violet_Fruit',9.86,-5.43,sc=.88,yaw=25)
    l.old('B','CrystalCluster_Blue',-7.95,-4.1,sc=.73)
    l.old('B','GlowingMushrooms',8.24,-4.26,sc=1.13)
    l.old('B','GlowingMushrooms',-6.13,5.63,sc=.98,yaw=31)
    for i,x in enumerate((-9.04,-6.57,-4.10)):
        l.old('B','RuneSeal',x,-5.55,.83,instance=f'RuneSeal_{i+1:02}')
    for i,key in enumerate(('Crystal1','Crystal2','Crystal3')):
        z=(-.57,-.45,-.52)[i]
        l.prop(key,'CrystalPedestal',-.13,z,.03)
        l.old(key,'RuneCrystal_'+('Blue' if i%2==0 else 'Purple'),-.13,z,.83,sc=.82)
    for key,kind,yaw in (('C','Crescent',-36),('D','Star',15),('E','Sun',-38)):
        l.prop(key,'Mirror_'+kind,-2.2,-3.45,yaw=yaw)
    l.old('C','Tree_Violet_Fruit',-6.68,-5.05,sc=.90)
    l.prop('C','Isle_EdgeCluster_A',5.9,-5.35)
    l.prop('D','Waystone',6.09,-5.44,sc=.86,instance='Rune_Pillar_East')
    l.prop('D','Waystone',-6.23,-5.17,sc=.76,instance='Rune_Pillar_West')
    l.old('D','CrystalCluster_Purple',-6.27,-3.94,sc=.71)
    l.prop('E','BeamReceiver',-6.28,-3.68,yaw=17)
    l.prop('E','UnitPedestal',3.9,3.55,yaw=0)
    l.prop('E','CausewayModel_cm',3.9,3.23,1.2)
    l.old('E','GlowingMushrooms',6.4,4.1)
    l.prop('E','StarLantern',4.48,-4.72)
    l.prop('F','TeamArch',0,.52)
    l.prop('Signal','SignalPlate',1.2,-2.7,yaw=60)
    l.prop('Signal','CoopPlate_Tide',-2.8,2.7,stage='Shared')
    l.prop('Dial','GlyphDial',.18,0)
    l.prop('Dial','CoopPlate_Ember',-3,-2.52,stage='Shared')
    l.tiny_frame('Dial',-2.87,2.60)
    l.old('G','AltarWall_West',-4.55,-4.7,yaw=5)
    l.old('G','AltarWall_East',4.55,-4.7,yaw=-5)
    l.old('G','GiantBell',4.33,-1.9)
    l.old('G','Portal_Purple',0,-4.18)
    l.old('G','Tree_Twisted',-6.48,-2.50,sc=.80)
    l.old('G','Tree_Twisted_Variation',7,4.25,sc=.75)
    l.old('G','GlowingMushrooms',6.01,3.19,sc=1.12)
    fireflies=cmds.createNode('transform',name='Firefly_Anchors',parent=l.root)
    points=[(-6.5,-5.1),(-8.25,4.9),(22.8,-4.3),(61.11,-5.3),(90.41,4.2),(88.5,-4.6),(-5.9,-43.4)]
    for i,(x,z) in enumerate(points,1):
        item=cmds.createNode('transform',name=f'Fireflies_Anchor_{i:02}',parent=fireflies)
        transform(item,x,.6,z)
    for key,points in (
        ('A',((-3.9,1.86),(3.88,-1.9))),('B',((-7.4,-7.2),(-6.05,6.05),(10.4,-4.65),(6.65,6.7))),
        ('C',((-6.5,-5.35),(6.53,-5.22),(-6.4,4.89))),('D',((-6.25,-5.1),(6.6,-5.27),(-5.89,5.22))),
        ('E',((6.1,4.5),(6.74,-4.0),(-6.8,4.85))),('G',((-6.15,-4.8),(5.9,-4.55),(6.9,4.8))),
    ):
        l.ground_details(key,points)


BUILDERS={'Forest':forest,'Ruins':ruins,'Sanctuary':sanctuary}

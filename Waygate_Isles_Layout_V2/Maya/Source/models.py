from math import cos, pi, sin
from random import Random

from meshwork import Asset, add
from biome_style import ISLAND_SIZES, island, path


STAGES = ('Forest', 'Ruins', 'Sanctuary')


def tuft(mesh,x,z,height,color='leaf',y=0):
    for i,(dx,dz) in enumerate(((-.10,.01),(.13,.06),(.05,-.12),(0,.02))):
        mesh.bar((x+dx*.35,y,z+dz*.35),(x+dx,y+height*(.64+.11*i),z+dz),height*.13,color,tip=.012,sides=4)


def flowers(mesh, stage, seed, *, radius=.68, blue=False):
    rand=Random(seed)
    for i in range(16):
        angle=rand.uniform(0,2*pi)
        r=rand.uniform(.13,radius)
        x,z=cos(angle)*r,sin(angle)*r
        height=rand.uniform(.13,.35)
        mesh.bar((x,0,z),(x+.035,height,z),.035,'leaf',tip=.026,sides=5)
        color='blue' if blue else ('rune' if stage=='Sanctuary' else 'pink' if i%3 else 'linen')
        mesh.profile((x+.035,height,z),[(0,.064,.064),(.045,.14,.14),(.067,.085,.085)], [color,color],sides=5)


def edge_cluster(stage, variant):
    asset=Asset(stage,'Isle_EdgeCluster_'+variant)
    mesh=asset.part()
    rand=Random(stage+variant)
    for i,(x,z) in enumerate(((-.93,.45),(-.30,-.26),(.47,.18),(1.11,-.41),(.09,.58))):
        s=rand.uniform(.30,.68)
        mesh.lozenge((x,s*.31,z),(s*1.50,s*.63,s),['deep','rock','stone','facet'],sides=6,phase=i)
        tuft(mesh,x+.23,z-.25,.31)
    if stage=='Sanctuary':
        for i in range(5):
            x=rand.uniform(-.71,.72)
            mesh.gem((x,.04,-.28),(x*1.28,rand.uniform(.6,1.4),rand.uniform(-.64,.13)),rand.uniform(.24,.43),'violet' if i%2 else 'cyan','rune')
    elif stage=='Forest':
        mesh.lozenge((-.34,.49,-.12),(1.12,.94,.87),['edge','leaf','moss','rim'],phase=.1)
        flowers(mesh,stage,variant)
    else:
        mesh.lozenge((.22,.15,-.12),(2.1,.33,1.42),['edge','sand','top','cap'],phase=.18)
        for x in (-.9,0,.63):
            tuft(mesh,x,.43,.41,'flax')
    return asset


def base(mesh, width, depth=None, height=.30):
    depth=width if depth is None else depth
    mesh.block((0,height*.29,0),(width,height*.58,depth),'deep',bevel=.075)
    mesh.block((0,height*.71,0),(width*.93,height*.58,depth*.93),'stone',bevel=.065)
    mesh.block((0,height*.91,0),(width*.84,height*.18,depth*.84),'facet',bevel=.022)


def arch_stones(mesh, *, radius=1.31, spring=1.93, depth=.82, count=9, color='stone'):
    for side in (-1,1):
        x=side*(radius+.26)
        mesh.block((x,.16,0),(.99,.32,depth*1.21),'deep',bevel=.07)
        for i in range(5):
            mesh.block((x+(i%2)*.028,.322+(i+.5)*(spring-.322)/5,0),(.76-(i%3)*.057,(spring-.322)/5-.027,depth*(1.02-(i%2)*.055)),(color,'facet',color)[i%3],bevel=.047)
    for i in range(count):
        a=(i+.04)*pi/count
        b=(i+.96)*pi/count
        outer=radius+(.55 if i!=count//2 else .66)
        bounds=[(radius,a),(outer,a),(outer,b),(radius,b)]
        vertices=[(cos(angle)*r,spring+sin(angle)*r,z) for z in (-depth/2,depth/2) for r,angle in bounds]
        mesh.append(vertices,[(3,2,1,0),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)],'cap' if i==count//2 else ('facet' if i%3==1 else color))


def team_arch(stage):
    asset=Asset(stage,'TeamArch')
    frame=asset.part('TeamArch_Frame')
    arch_stones(frame,radius=1.54,depth=.64)
    for side,color,name,glyph in ((-1,'ember','Seat_Ember','ember'),(1,'tide','Seat_Tide','wave')):
        x=side*1.93
        frame.block((side*1.80,1.54,.34),(.25,1.70,.065),'rim',bevel=.026)
        frame.glyph((side*1.80,1.91,.385),.34,'diamond',color)
        seat=asset.part(name,(x,.12,.84))
        seat.cylinder((x,.09,.84),.99,.18,'deep',sides=10)
        seat.cylinder((x,.192,.84),.90,.052,'gold',sides=10)
        seat.cylinder((x,.225,.84),.78,.035,'stone',sides=10)
        seat.glyph((x,.251,.84),.53,glyph,color,axis='y')
    seal=asset.part('TeamArch_Seal',(0,3.38,.51))
    seal.cylinder((0,3.38,.51),.70,.13,'deep',axis='z',sides=8)
    seal.loop((0,3.38,.59),.72,.61,.062,'gold',axis='z',sides=8)
    seal.glyph((0,3.38,.628),.46,'diamond','rune')
    frame.gem((0,3.62,0),(0,4,0),.23,'gold','linen',sides=4)
    return asset


def unit_pedestal(stage):
    asset=Asset(stage,'UnitPedestal')
    mesh=asset.part('Base')
    base(mesh,1.6,height=.29)
    mesh.profile((0,0,-.058),[(.26,1.27,1.18),(.39,1.15,1.10),(.87,.96,1.04),(1.00,1.36,1.29),(1.13,1.35,1.29)],['stone','rim','stone','facet'],sides=8)
    for x in (-.37,.37):
        mesh.bar((x,.36,.42),(x,.89,.42),.086,'gold',sides=4)
    slot=asset.part('Display_Slot',(0,1.2,-.058))
    slot.cylinder((0,1.135,-.058),1.23,.048,'gold',sides=12)
    slot.cylinder((0,1.174,-.058),1.08,.052,'deep',sides=12)
    slot.loop((0,1.194,-.058),.89,.83,.012,'rune')
    plaque=asset.part('Plaque',(0,.69,.642))
    plaque.block((0,.69,.642),(1.19,.48,.16),'deep',bevel=.053)
    plaque.block((0,.69,.725),(1.08,.40,.054),'gold',bevel=.03)
    plaque.block((0,.69,.763),(.96,.29,.034),'cap',bevel=.017)
    return asset


def coop_plate(role):
    asset=Asset('Shared','CoopPlate_'+role)
    mesh=asset.part('Base')
    mesh.cylinder((0,.066,0),1.6,.132,'deep',sides=16)
    mesh.cylinder((0,.139,0),1.48,.048,'facet',sides=16)
    top=asset.part('Top',(0,.12,0))
    top.cylinder((0,.183,0),1.39,.068,'gold',sides=16)
    top.cylinder((0,.224,0),1.24,.036,'stone',sides=16)
    color,glyph=('ember','ember') if role=='Ember' else ('tide','wave')
    top.glyph((0,.242,0),.49,glyph,color,axis='y')
    for i in range(12):
        a=i*pi/6
        top.block((.50*sin(a),.242,.50*cos(a)),(.045,.014,.082),color,bevel=.004,yaw=a)
    return asset


def bridge_deck(mesh, length, width, stage, start, height=0, segments=None):
    n=segments or round(length/.42)
    pitch=length/n
    for i in range(n):
        z=start+(i+.5)*pitch
        material=('plank','wood','plank')[i%3] if stage=='Forest' else ('facet','stone','cap')[i%3]
        mesh.block((0,height-.075,z),(width,.15,pitch-.025),material,bevel=.027)
        for side in (-1,1):
            mesh.block((side*(width/2-.10),height-.008,z),(.075,.027,.079),'gold' if i%3==0 else 'ink',bevel=.006)


def extend_bridge(stage):
    asset=Asset(stage,'ExtendBridge')
    mesh=asset.part('Frame')
    mesh.block((0,-.24,.48),(2,.31,.96),'deep',bevel=.052)
    mesh.block((0,-.085,.47),(1.86,.17,.94),'facet',bevel=.037)
    for x in (-.85,.85):
        mesh.block((x,-.085,.52),(.16,.17,1.04),'stone',bevel=.027)
    for i in range(3):
        start=i*2
        mesh=asset.part(f'Deck_{i+1:02}',(0,-.12,start))
        bridge_deck(mesh,2,1.83-i*.12,stage,start,segments=5)
        for x in (-.74+i*.045,.74-i*.045):
            mesh.block((x,-.184,start+1),(.10,.13,1.96),'wood' if stage=='Forest' else 'deep',bevel=.019)
        mesh.glyph((0,.016,start+1.16),.29,'arrow','gold',axis='y')
    return asset


def curb():
    asset=Asset('Shared','Bridge_Railing_Curb')
    mesh=asset.part()
    mesh.block((0,.09,0),(.30,.18,2),'deep',bevel=.035)
    mesh.block((0,.244,0),(.24,.15,1.99),'facet',bevel=.03)
    for z in (-.78,0,.78):
        mesh.block((0,.317,z),(.28,.165,.17),'stone',bevel=.022)
        mesh.block((0,.384,z),(.22,.032,.117),'gold',bevel=.006)
    return asset


def latch(stage):
    asset=Asset(stage,'Latch_Lever')
    mesh=asset.part('Base')
    base(mesh,.8,.6,.17)
    for x in (-.25,.25):
        mesh.block((x,.31,0),(.17,.41,.48),'stone',bevel=.035)
    mesh.cylinder((0,.38,0),.24,.62,'gold',axis='x',sides=8)
    lever=asset.part('Handle',(0,.38,0))
    lever.bar((0,.38,0),(0,1.046,.14),.14,'wood' if stage=='Forest' else 'brass',tip=.105)
    lever.cylinder((0,1.09,.14),.23,.46,'gold',axis='x',sides=8)
    lever.cylinder((0,1.09,.14),.20,.35,'wood' if stage=='Forest' else 'stone',axis='x',sides=8)
    return asset


def plaque(stage):
    asset=Asset(stage,'Plaque_Stone')
    mesh=asset.part()
    mesh.block((0,.12,0),(1.18,.24,.25),'deep',bevel=.035)
    mesh.block((0,.58,-.025),(1.11,.84,.19),'stone',bevel=.08)
    mesh.block((0,.58,.076),(1.01,.71,.055),'gold',bevel=.035)
    mesh.block((0,.58,.109),(.89,.59,.032),'cap',bevel=.026)
    return asset


def waystone(stage):
    asset=Asset(stage,'Waystone')
    mesh=asset.part('Stone')
    base(mesh,.80,height=.23)
    mesh.profile((0,0,0),[(.2,.68,.62),(.48,.74,.64),(1.39,.57,.53),(1.72,.36,.36),(1.8,.055,.078)],['deep','stone','facet','cap'],sides=6)
    rune=asset.part('Rune_Glow',(0,1.06,.279))
    rune.glyph((0,1.06,.289),.54,'diamond','rune')
    rune.glyph((0,.68,.297),.18,'wave','gold')
    return asset


def windmill():
    asset=Asset('Forest','Windmill_Tower')
    tower=asset.part('Tower')
    base(tower,2.93,height=.31)
    tower.profile((0,0,0),[(.28,2.68,2.68),(.63,2.55,2.55),(2.23,2.34,2.34),(2.35,2.34,2.34),(3.92,1.84,1.84),(4.70,1.62,1.62)],['deep','stone','cap','plank','plank'],sides=10)
    for row in range(5):
        radius=1.255-.026*row
        for col in range(15):
            a=(col+.49*(row%2))*2*pi/15
            if col in (0,1,14) and row<3:
                continue
            tint=('stone','trail_a','trail_d','facet','trail_a')[(2*col+row)%5]
            tower.block((radius*sin(a),.49+.339*row,radius*cos(a)),(.445,.32,.253),tint,bevel=.043,yaw=a+.032*sin(col+row))
    for i in range(10):
        a=(i+.5)*2*pi/10
        tower.bar((sin(a)*1.10,2.22,cos(a)*1.10),(sin(a)*.82,4.69,cos(a)*.82),.118,'wood',tip=.095,sides=4)
    for y,diam in ((1.51,2.49),(2.27,2.43),(3.53,2.04),(4.62,1.83)):
        tower.loop((0,y,0),diam,diam-.18,.10,'wood',sides=10)
    tower.profile((0,0,0),[(4.61,1.70,1.70),(4.75,2.21,2.21),(4.91,2.32,2.32),(5.04,2.13,2.13),
                  (5.17,2.02,2.02),(5.29,1.95,1.95),(5.45,1.68,1.68),(5.60,1.51,1.51),
                  (5.73,1.39,1.39),(5.90,1.01,1.01),(6.12,.62,.62),(6.30,.12,.12)],
                 ['wood','edge','leaf','lip_low','edge','leaf','rim','edge','leaf','lip_low','rim'],sides=12)
    tower.block((0,.82,1.18),(.62,1.05,.16),'wood',bevel=.069)
    for x in (-.34,.34):
        for j in range(3):
            tower.block((x,.39+.24*j,1.24),(.153,.22,.185),'trail_b' if j%2 else 'stone',bevel=.032)
    tower.loop((0,1.022,1.318),.71,.55,.049,'facet',axis='z',sides=12)
    tower.bar((.20,.43,1.29),(.20,1.22,1.29),.061,'gold',sides=4)
    tower.cylinder((0,4.39,.93),.46,.41,'wood',sides=10,axis='z')
    sails=asset.part('Sails',(0,4.39,1.16))
    sails.cylinder((0,4.39,1.16),.49,.23,'brass',sides=10,axis='z')
    sails.cylinder((0,4.39,1.29),.27,.15,'gold',sides=8,axis='z')
    for i in range(4):
        angle=.38+i*pi/2
        dx,dy=sin(angle),cos(angle)
        def blade(reach, span, z=1.18):
            return dx*reach+dy*span,4.39+dy*reach-dx*span,z
        sails.bar(blade(.14,0),blade(2.72,0),.124,'wood',tip=.065,sides=4)
        sails.bar(blade(.69,-.17),blade(2.52,-.86),.076,'wood',tip=.062,sides=4)
        for j in range(6):
            start=.83+j*.267
            end=start+.253
            outer=.24+j*.101
            a,b,c,d=blade(start,-.055,1.217),blade(start,-outer,1.18),blade(end,-outer-.088,1.18),blade(end,-.055,1.217)
            sails.append([a,b,c,d,*[(x,y,z-.041) for x,y,z in (a,b,c,d)]],[(3,2,1,0),(4,5,6,7),(1,5,4,0),(2,6,5,1),(3,7,6,2),(0,4,7,3)],'linen' if j%3 else 'linen_shadow')
            sails.bar(blade(end,0,1.23),blade(end,-outer-.088,1.20),.031,'plank',sides=4)
    return asset


def windwheel(kind):
    asset=Asset('Forest','Windwheel_'+kind)
    color='pink' if kind=='Wildrose' else 'blue'
    post=asset.part('Post')
    base(post,1.23,height=.25)
    post.profile((0,0,0),[(.23,.65,.65),(.62,.47,.47),(1.62,.35,.35),(1.91,.54,.54),(2.04,.45,.45)],['stone','wood','wood','brass'],sides=8)
    post.block((0,.75,.265),(.24,.67,.063),'stone',bevel=.026)
    post.glyph((0,.79,.31),.26,'diamond',color)
    head=asset.part('Head',(0,1.99,0))
    head.block((0,2.06,0),(.50,.25,1.35),'wood',bevel=.075)
    hub=(0,2.53,.55)
    head.bar((0,2.05,.38),hub,.154,'brass',tip=.104)
    head.cylinder(hub,.33,.22,'gold',sides=10,axis='z')
    for i in range(5):
        angle=i*2*pi/5+.12
        dx,dy=sin(angle),cos(angle)
        head.bar(add(hub,(dx*.14,dy*.14,.11)),add(hub,(dx*.83,dy*.83,.11)),.083,'plank',tip=.044,sides=4)
        points=[]
        for reach,span in ((.28,0),(.55,-.17),(.88,-.16),(.98,.02),(.86,.24),(.64,.23)):
            points.append((hub[0]+dx*reach+dy*span,hub[1]+dy*reach-dx*span,hub[2]+.11+span*.26))
        head.append(points+[(x,y,z-.045) for x,y,z in points],[(5,4,3,2,1,0),(6,7,8,9,10,11)]+[(i,(i+1)%6,(i+1)%6+6,i+6) for i in range(6)],color)
    vane=asset.part('Vane_Arrow',(0,2.16,-.37),'Head')
    vane.bar((0,2.17,.17),(0,2.17,-.89),.061,'brass',sides=5)
    vane.outline([(-.12,-.53),(.12,-.53),(.11,-.88),(.22,-.88),(0,-1),(-.22,-.88),(-.11,-.88)],2.16,2.22,color)
    return asset


def engraved_arrow():
    asset=Asset('Forest','Arrow_Engraved')
    mesh=asset.part()
    mesh.block((0,.045,0),(1.2,.09,1.2),'stone',bevel=.026,yaw=0)
    mesh.glyph((0,.091,0),.83,'arrow','gold',axis='y')
    for x in (-.45,.45):
        mesh.block((x,.092,0),(.052,.015,.67),'facet',bevel=.005)
    return asset


def rune_ball():
    asset=Asset('Forest','RuneBall')
    shell=asset.part()
    shell.profile((0,0,0),[(0,.036,.036),(.068,.46,.46),(.187,.744,.744),(.32,.86,.86),(.45,.90,.90),(.58,.86,.86),(.713,.744,.744),(.832,.46,.46),(.90,.036,.036)],['deep','stone','facet','stone','stone','facet','stone','deep'],sides=12,phase=0)
    shell.loop((0,.45,0),.907,.847,.048,'gold',sides=12)
    for side in (-1,1):
        shell.cylinder((0,.526,side*.412),.22,.039,'deep',sides=6,axis='z')
        shell.glyph((0,.526,side*.438),.18,'diamond','rune')
    return asset


def rune_socket():
    asset=Asset('Forest','RuneSocket')
    mesh=asset.part('Base')
    mesh.cylinder((0,.062,0),1.6,.124,'deep',sides=12)
    mesh.loop((0,.175,0),1.53,.79,.15,'stone',sides=12)
    mesh.cylinder((0,.136,0),.76,.024,'ink',sides=10)
    ring=asset.part('Socket_Ring',(0,.254,0))
    ring.loop((0,.27,0),1.34,1.24,.058,'gold',sides=12)
    for i in range(8):
        a=i*pi/4
        ring.block((.524*sin(a),.265,.524*cos(a)),(.081,.04,.146),'rune',bevel=.014,yaw=a)
    return asset


def rune_axis(suffix, length):
    asset=Asset('Forest','RuneAxis_'+suffix)
    mesh=asset.part()
    width={'mm':.16,'cm':.23,'m':.34}[suffix]
    mesh.profile((0,0,0),[(0,width*.86,width*.86),(length*.09,width,width),(length*.21,width*.65,width*.65),(length*.79,width*.65,width*.65),(length*.91,width,width),(length,width*.70,width*.70)],['brass','gold','stone','gold','brass'],sides=8)
    for i in range(1,6):
        mesh.loop((0,length*(.26+i*.075),0),width*.692,width*.59,length*.014,'rune' if i%2 else 'gold',sides=8)
    return asset


def orchard_tree():
    asset=Asset('Forest','Orchard_Tree')
    mesh=asset.part()
    trunk=[(0,.02,0),(-.12,.62,.02),(-.20,1.31,-.12),(.07,2.44,-.04)]
    for i,(a,b) in enumerate(zip(trunk,trunk[1:])):
        mesh.bar(a,b,.46-i*.101,'wood',tip=.37-i*.104)
    for i in range(5):
        a=i*2*pi/5
        mesh.bar((-.025,.19,.04),(.49*sin(a),.024,.51*cos(a)),.14,'plank',tip=.044)
    for i,(x,y,z,w) in enumerate(((-.63,2.41,.34,1.20),(.62,2.41,.15,1.26),(.20,2.96,-.09,1.49),(-.31,2.39,-.55,1.31),(.34,2.25,.59,.96))):
        mesh.bar(trunk[2],(x,y-.23,z),.20,'wood',tip=.078,sides=6)
        mesh.lozenge((x,y,z),(w,1.08,w*.92),['edge','leaf','moss','rim'],sides=8,phase=i*.4)
        for dx,dz in ((.18,.25),(-.2,.05),(.12,-.19)):
            mesh.lozenge((x+dx,y-.40,z+dz),(.23,.23,.22),['fruit','fruit','pink','fruit'],sides=6)
    return asset


def bluebell_patch():
    asset=Asset('Forest','Bluebell_Patch')
    mesh=asset.part()
    flowers(mesh,'Forest','bluebell',blue=True)
    for x,z in ((-.45,-.20),(.38,.30),(.04,.25),(.28,-.23)):
        tuft(mesh,x,z,.23)
    return asset


def balance_scale():
    asset=Asset('Ruins','BalanceScale')
    footing=asset.part('Base')
    base(footing,1.45,1.48,.29)
    footing.profile((0,0,0),[(.26,.99,.92),(.41,.84,.81),(1.84,.61,.63),(2.05,.75,.72),(2.17,.68,.68)],['stone','facet','stone','cap'],sides=8)
    footing.block((0,1.19,.351),(.26,1.53,.07),'gold',bevel=.018)
    footing.block((0,2.45,-.22),(1.06,.84,.31),'stone',bevel=.093)
    footing.cylinder((0,2.38,0),.62,.46,'brass',axis='z',sides=12)
    footing.cylinder((0,2.38,.24),.43,.095,'gold',axis='z',sides=12)
    for i in range(7):
        a=(-3+i)*.20
        footing.bar((.41*sin(a),2.39+.45*cos(a),.010),(.45*sin(a),2.39+.51*cos(a),.010),.041,'gold',sides=4)
    beam=asset.part('Beam',(0,2.38,.09))
    beam.block((0,2.34,.10),(4.28,.21,.45),'brass',bevel=.041)
    beam.block((0,2.46,.10),(4.17,.056,.33),'light_brass',bevel=.019)
    for x in (-1.95,-1.65,1.65,1.95):
        beam.block((x,2.35,.345),(.064,.132,.04),'gold',bevel=.009)
    for x,side in ((-1.62,'L'),(1.62,'R')):
        tray=asset.part('Tray_'+side,(x,2.34,.11),'Beam')
        tray.cylinder((x,2.30,.10),.25,.19,'dark_glass',axis='z',sides=8)
        for dx in (-.69,.69):
            for z in (-.54,.54):
                tray.bar((x,2.25,.10),(x+dx,1.17,z),.057,'gold',tip=.032,sides=5)
        tray.block((x,1.12,0),(1.75,.16,1.25),'stone',bevel=.069)
        tray.block((x,1.223,0),(1.69,.085,1.16),'brass',bevel=.03)
        tray.block((x,1.264,0),(1.57,.024,1.06),'deep',bevel=.010)
    pointer=asset.part('Pointer',(0,2.38,.39),'Beam')
    pointer.cylinder((0,2.38,.421),.19,.104,'deep',axis='z',sides=8)
    pointer.bar((0,2.38,.458),(0,2.965,.458),.13,'gold',tip=.021,sides=5)
    return asset


def socket(letter):
    asset=Asset('Ruins','Socket_'+letter)
    mesh=asset.part()
    mesh.cylinder((0,.029,0),.60,.058,'deep',sides=10)
    mesh.loop((0,.075,0),.59,.46,.050,'gold',sides=10)
    mesh.cylinder((0,.061,0),.45,.029,'stone',sides=10)
    mesh.glyph((0,.081,0),.36,letter,'light_brass',axis='y')
    return asset


def weight(name, height, width, calibration=False):
    asset=Asset('Ruins', name)
    mesh=asset.part()
    mesh.profile((0,0,0),[(0,width*.86,width*.75),(height*.10,width,width*.88),(height*.19,width*.94,width*.80),(height*.64,width*.72,width*.62),(height*.70,width*.58,width*.49)],['shade_brass','gold','brass','light_brass'],sides=10)
    mesh.loop((0,height*.812,0),height*.376,height*.238,width*.17,'brass',sides=10,axis='z')
    mesh.loop((0,height*.812,width*.084),height*.365,height*.248,width*.037,'light_brass',sides=10,axis='z')
    if calibration:
        mesh.glyph((0,height*.395,width*.389),width*.44,'diamond','gold')
    else:
        ticks={'BrassWeight_1kg':1,'BrassWeight_2kg':2,'BrassWeight_4kg':4}[name]
        for i in range(ticks):
            x = (i-(ticks-1)/2)*width*.125
            mesh.bar((x,height*.32,width*.377),(x,height*.49,width*.365),width*.035,'light_brass',sides=4)
    return asset


def rack():
    asset=Asset('Ruins','WeightRack')
    mesh=asset.part()
    for x in (-1.43,1.43):
        mesh.block((x,.59,0),(.14,1.18,.74),'wood',bevel=.032)
        mesh.block((x,.20,.357),(.15,.18,.081),'brass',bevel=.016)
    for y in (.27,.78):
        mesh.block((0,y,0),(2.95,.16,.8),'plank',bevel=.031)
        mesh.block((0,y-.030,.41),(2.85,.07,.047),'brass',bevel=.01)
    mesh.block((0,.69,-.35),(2.71,.66,.12),'wood',bevel=.034)
    for x in (-1,0,1):
        mesh.cylinder((x,.899,.017),.56,.079,'stone',sides=10)
        mesh.loop((x,.934,.017),.54,.42,.025,'gold',sides=10)
    return asset


def crate_dispenser():
    asset=Asset('Ruins','CrateDispenser')
    mesh=asset.part('Base')
    base(mesh,2,1.98,.24)
    mesh.block((0,1.17,-.62),(1.82,1.86,.55),'stone',bevel=.083)
    for x in (-.735,.735):
        mesh.block((x,1.10,.08),(.40,1.83,1.54),'wood',bevel=.055)
        mesh.block((x,1.14,.881),(.22,1.72,.084),'brass',bevel=.018)
        for y in (.46,.87,1.23,1.63):
            mesh.cylinder((x,y,.938),.102,.04,'gold',sides=6,axis='z')
    mesh.block((0,2.15,0),(1.88,.43,1.83),'stone',bevel=.082)
    mesh.block((0,2.422,0),(1.72,.16,1.71),'cap',bevel=.045)
    mesh.glyph((0,2.15,.927),.40,'diamond','gold')
    hatch=asset.part('Hatch',(0,1.57,.81))
    hatch.block((0,1.07,.80),(1.025,1.00,.14),'plank',bevel=.04)
    for i in range(4):
        hatch.block((i*.238-.357,1.067,.881),(.219,.937,.06),'wood',bevel=.023)
    for y in (.78,1.35):
        hatch.block((0,y,.927),(.99,.097,.059),'brass',bevel=.01)
    hatch.cylinder((0,1.57,.825),.12,1.09,'gold',axis='x',sides=8)
    return asset


def drawbridge():
    asset=Asset('Ruins','Drawbridge')
    frame=asset.part('Frame')
    for x in (-.82,.82):
        frame.block((x,-.20,.185),(.35,.40,.37),'stone',bevel=.041)
        frame.cylinder((x,-.10,.15),.25,.20,'brass',axis='x',sides=10)
    deck=asset.part('Deck',(0,-.10,.15))
    bridge_deck(deck,6,1.92,'Ruins',0,segments=14)
    for x in (-.82,.82):
        deck.block((x,-.186,3),(.23,.17,6),'wood',bevel=.030)
        deck.block((x,-.304,3),(.12,.14,5.96),'brass',bevel=.018)
    return asset


LETTER_LINES = {
    'A': [(0,0),(0,3),(1,4),(2,3),(2,0),None,(0,2),(2,2)],
    'E': [(2,4),(0,4),(0,0),(2,0),None,(0,2),(1.6,2)],
    'F': [(2,4),(0,4),(0,0),None,(0,2),(1.6,2)],
    'G': [(2,4),(0,4),(0,0),(2,0),(2,2),(1.3,2)],
    'H': [(0,0),(0,4),None,(0,2),(2,2),None,(2,0),(2,4)],
    'I': [(1,0),(1,4),None,(0,0),(2,0),None,(0,4),(2,4)],
    'L': [(0,4),(0,0),(2,0)],
    'R': [(0,0),(0,4),(1.7,4),(2,3.3),(1.7,2.35),(0,2.35),None,(1,2.35),(2,0)],
    'T': [(0,4),(2,4),None,(1,4),(1,0)],
    'V': [(0,4),(1,0),(2,4)],
    'Y': [(0,4),(1,2),(2,4),None,(1,2),(1,0)],
}


def inscription(mesh, word, y, z):
    for index,letter in enumerate(word):
        offset=(index-(len(word)-1)/2)*.148-.052
        points=[None if point is None else (offset+point[0]*.052,y+point[1]*.036,z) for point in LETTER_LINES[letter]]
        for a,b in zip(points,points[1:]):
            if a is not None and b is not None:
                mesh.bar(a,b,.012,'light_brass',sides=4)


def heavy_label(side):
    asset=Asset('Ruins','HeavyLabel_'+side)
    mesh=asset.part()
    mesh.block((0,.25,-.021),(1,.50,.058),'stone',bevel=.034)
    mesh.block((0,.25,.014),(.965,.465,.034),'gold',bevel=.026)
    mesh.block((0,.25,.032),(.895,.395,.022),'shade_brass',bevel=.014)
    inscription(mesh,side.upper(),.268,.048)
    inscription(mesh,'HEAVY',.08,.048)
    return asset


def mirror(kind):
    asset=Asset('Sanctuary','Mirror_'+kind)
    stand=asset.part('Stand')
    base(stand,1.5,height=.26)
    stand.profile((0,0,0),[(.25,.78,.74),(.40,.61,.58),(.91,.41,.40),(1.04,.62,.61)],['stone','facet','gold'],sides=8)
    stand.glyph((0,.60,.31),.34,'diamond','rune')
    head=asset.part('Mirror',(0,1.51,0))
    head.cylinder((0,1.51,0),1.305,.18,'deep',axis='z',sides=12)
    for z in (-.10,.10):
        head.loop((0,1.51,z),1.34,1.10,.102,'stone',axis='z',sides=12)
        head.loop((0,1.51,z*1.55),1.24,1.17,.041,'gold',axis='z',sides=12)
        head.cylinder((0,1.51,z),1.103,.046,'glass' if z>0 else 'dark_glass',axis='z',sides=12)
    for side in (-1,1):
        head.gem((side*.55,1.51,.01),(side*.72,1.52,.01),.17,'violet','rune',sides=5)
    head.gem((0,1.995,.13),(0,2.204,.13),.25,'cyan','rune',sides=5)
    if kind=='Sun':
        for side,name,symbol in ((1,'Cover_A','sun'),(-1,'Cover_B','star')):
            cover=asset.part(name,(0,1.51,.177*side),'Mirror')
            cover.cylinder((0,1.51,.157*side),1.095,.067,'dark_glass',axis='z',sides=10)
            cover.glyph((0,1.51,.200*side),.79,symbol,'gold' if side>0 else 'cyan')
    else:
        head.glyph((0,1.51,.136),.86,kind.lower(),'gold' if kind=='Crescent' else 'cyan')
    return asset


def starlight_emitter():
    asset=Asset('Sanctuary','StarlightEmitter')
    mesh=asset.part('Stand')
    base(mesh,1.50,height=.30)
    mesh.profile((0,0,0),[(.29,1.04,.94),(.48,.86,.80),(1.28,.52,.50),(1.49,.72,.68)],['stone','facet','stone'],sides=8)
    for x in (-.54,.54):
        mesh.bar((x*.66,1.21,.0),(x,1.86,.093),.24,'facet',tip=.12,sides=5)
        mesh.gem((x,1.68,.04),(x*.84,2.26,-.045),.22,'violet','rune',sides=5)
    mesh.loop((0,1.83,.27),1.17,.84,.25,'stone',axis='z',sides=10)
    mesh.loop((0,1.83,.405),1.18,1.06,.062,'gold',axis='z',sides=10)
    lens=asset.part('Lens',(0,1.83,.425))
    lens.cylinder((0,1.83,.34),.93,.125,'dark_glass',axis='z',sides=10)
    lens.gem((0,1.83,.31),(0,1.83,.62),.83,'cyan','spark',sides=8)
    mesh.gem((0,2.287,.082),(0,2.50,.082),.24,'gold','linen',sides=4)
    return asset


def beam_receiver():
    asset=Asset('Sanctuary','BeamReceiver')
    mesh=asset.part('Stand')
    base(mesh,1.8,height=.28)
    mesh.profile((0,0,0),[(.24,1.40,1.34),(.40,1.23,1.24),(.84,.88,.89),(1.04,1.25,1.19)],['stone','facet','stone'],sides=8)
    mesh.loop((0,1.062,0),1.29,1.005,.096,'gold',sides=10)
    for i in range(4):
        a=i*pi/2+.69
        mesh.bar((.57*sin(a),.85,.57*cos(a)),(.73*sin(a),1.47,.73*cos(a)),.28,'stone',tip=.12,sides=5)
        mesh.gem((.71*sin(a),1.34,.71*cos(a)),(.78*sin(a),1.69,.78*cos(a)),.19,'violet','rune',sides=5)
    core=asset.part('Core',(0,1.12,0))
    core.gem((0,1.06,0),(0,2,0),.65,'cyan','spark')
    core.loop((0,1.25,0),.95,.86,.115,'gold',sides=10)
    return asset


def light_beam():
    asset=Asset('Sanctuary','LightBeam')
    mesh=asset.part()
    mesh.profile((0,0,0),[(0,.20,.20),(.08,.20,.20),(.95,.13,.13),(1,.09,.09)],['gold','gold','linen'],sides=8,axis='z',phase=0)
    return asset


def causeway(suffix,length):
    asset=Asset('Sanctuary','CausewayModel_'+suffix)
    mesh=asset.part()
    w=.38 if suffix=='cm' else .48 if suffix=='m' else .62
    for x in (-w*.34,w*.34):
        mesh.block((x,.052,length/2),(.087,.105,length),'deep',bevel=.017)
    n=round(length/.21)
    pitch=length/n
    for i in range(n):
        z=pitch*(i+.5)
        mesh.block((0,.121,z),(w,.107,pitch-.02),('facet','stone','cap')[i%3],bevel=.018)
        if i%2==0:
            mesh.glyph((0,.175,z),.135,'arrow','cyan',axis='y')
        if i in (0,n-1):
            for x in (-w*.405,w*.405):
                mesh.gem((x,.154,z),(x,.270,z),.079,'gold','linen',sides=4)
    return asset


GLYPHS=('crescent','star','sun','wave')


def glyph_dial():
    asset=Asset('Sanctuary','GlyphDial')
    base_mesh=asset.part('Base')
    base_mesh.cylinder((0,.121,0),2,.242,'deep',sides=12)
    base_mesh.profile((0,0,0),[(.22,1.88,1.88),(.40,1.76,1.76),(.82,1.50,1.50),(.91,1.73,1.73)],['stone','facet','stone'],sides=12)
    base_mesh.block((0,.74,.822),(.29,.22,.26),'stone',bevel=.035)
    base_mesh.glyph((0,.754,.97),.18,'arrow','ember')
    ring=asset.part('Ring',(0,.95,0))
    ring.cylinder((0,1.008,0),1.69,.205,'stone',sides=16)
    ring.loop((0,1.128,0),1.74,1.61,.081,'gold',sides=16)
    ring.cylinder((0,1.14,0),.47,.094,'deep',sides=10)
    ring.glyph((0,1.194,0),.27,'ember','ember',axis='y')
    for i,symbol in enumerate(GLYPHS):
        a=i*pi/2
        x,z=.57*sin(a),.57*cos(a)
        glyph=asset.part(f'Glyph_{i+1:02}',(x,1.12,z),'Ring')
        glyph.glyph((x,1.123,z),.30,symbol,'rune',axis='y',angle=-a)
    return asset


def signal_plate():
    asset=Asset('Sanctuary','SignalPlate')
    mesh=asset.part('Plate')
    base(mesh,2,.60,.22)
    mesh.block((0,.73,-.063),(1.76,1.13,.337),'stone',bevel=.08)
    mesh.block((0,.92,.114),(1.76,.76,.12),'gold',bevel=.047)
    mesh.block((0,.92,.19),(1.65,.67,.068),'deep',bevel=.03)
    mesh.gem((0,1.237,-.035),(0,1.50,-.035),.24,'cyan','rune',sides=4)
    display=asset.part('Glyph_Display',(0,.92,.228))
    for i,symbol in enumerate(GLYPHS):
        x=-.588+i*.392
        display.block((x,.915,.230),(.35,.433,.051),'stone',bevel=.024)
        display.glyph((x,.922,.263),.29,symbol,'cyan' if i%2==0 else 'rune')
        display.block((x,.657,.237),(.17,.038,.043),'tide',bevel=.008)
    return asset


def crystal_pedestal():
    asset=Asset('Sanctuary','CrystalPedestal')
    mesh=asset.part()
    base(mesh,1,height=.22)
    mesh.profile((0,0,0),[(.20,.77,.77),(.31,.67,.67),(.55,.62,.62),(.70,.88,.88)],['stone','facet','deep'],sides=8)
    mesh.loop((0,.745,0),.93,.70,.105,'gold',sides=8)
    for i in range(4):
        a=i*pi/2
        mesh.glyph((.403*sin(a),.77,.403*cos(a)),.13,'diamond','rune',axis='y',angle=-a)
    return asset


def star_lantern():
    asset=Asset('Sanctuary','StarLantern')
    mesh=asset.part()
    base(mesh,.5,height=.16)
    mesh.profile((0,0,0),[(.14,.28,.28),(.25,.24,.24),(.83,.136,.136),(.97,.33,.33)],['stone','facet','gold'],sides=6)
    for x,z in ((-.17,-.17),(.17,-.17),(-.17,.17),(.17,.17)):
        mesh.bar((x,.91,z),(x,1.36,z),.048,'brass',sides=4)
    mesh.profile((0,0,0),[(1.33,.44,.44),(1.42,.47,.47),(1.54,.23,.23),(1.60,.073,.073)],['stone','facet','gold'],sides=8)
    mesh.gem((0,.90,0),(0,1.38,0),.31,'cyan','spark',sides=6)
    return asset


def catalog():
    assets=[]
    def record(row, priority, *items):
        assets.extend((row,priority,asset) for asset in items)
    for stage in STAGES:
        record(1,'P1',island(stage,'Hub_L'))
        record(2,'P1',*(island(stage,'Court_M_'+v) for v in 'AB'))
        record(3,'P1',*(island(stage,'Terrace_S_'+v) for v in 'AB'))
        record(4,'P1',*(path(stage,v) for v in ('Straight_2m','Corner','T','End','Landing')))
        record(5,'P2',*(edge_cluster(stage,v) for v in 'ABC'))
        record(7,'P1',team_arch(stage))
        record(8,'P1',unit_pedestal(stage))
        record(10,'P1',extend_bridge(stage))
        record(11,'P1',latch(stage))
        record(12,'P2',plaque(stage))
        record(13,'P2',waystone(stage))
    record(6,'P2',curb())
    record(9,'P1',coop_plate('Ember'),coop_plate('Tide'))
    record(14,'P1',windmill())
    record(15,'P1',*(windwheel(v) for v in ('Wildrose','Bluebell')))
    record(16,'P1',engraved_arrow())
    record(17,'P1',rune_ball(),rune_socket())
    record(18,'P1',*(rune_axis(v,length) for v,length in (('mm',.3),('cm',1.2),('m',3))))
    record(19,'P3',orchard_tree())
    record(20,'P3',bluebell_patch())
    record(21,'P1',balance_scale())
    record(22,'P1',*(socket(v) for v in 'ABC'))
    record(23,'P1',*(weight(f'BrassWeight_{mass}kg',height,width) for mass,height,width in ((1,.4,.4),(2,.5,.48),(4,.65,.58))))
    record(24,'P1',*(weight('Counterweight_'+v,height,width,True) for v,height,width in (('g',.3,.29),('kg',.8,.61),('t',1.8,1.15))))
    record(25,'P2',rack())
    record(26,'P2',crate_dispenser())
    record(27,'P2',drawbridge())
    record(28,'P3',*(heavy_label(v) for v in ('Left','Right')))
    record(29,'P1',*(mirror(v) for v in ('Crescent','Star','Sun')))
    record(30,'P1',starlight_emitter())
    record(31,'P1',beam_receiver())
    record(32,'P2',light_beam())
    record(33,'P1',*(causeway(v,length) for v,length in (('cm',.6),('m',1.5),('km',3))))
    record(34,'P1',glyph_dial())
    record(35,'P1',signal_plate())
    record(36,'P2',crystal_pedestal())
    record(37,'P3',star_lantern())
    return assets

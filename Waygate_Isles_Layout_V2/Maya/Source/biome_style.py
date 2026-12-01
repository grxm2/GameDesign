from math import copysign, cos, pi, sin
from random import Random

from meshwork import Asset, add, cross, scale, sub, unit


ISLAND_SIZES = {'Hub_L': (26,9,20), 'Court_M_A': (20,8,15), 'Court_M_B': (20,8,15), 'Terrace_S_A': (12,6,9), 'Terrace_S_B': (12,6,9)}
ROCK_PROFILE = (
    (-1,.12,'earth_low'),(-.955,.27,'earth_low'),(-.854,.44,'earth_band'),
    (-.775,.57,'earth_mid'),(-.680,.675,'earth_low'),(-.639,.731,'earth_mid'),
    (-.542,.803,'earth_band'),(-.493,.846,'earth_high'),(-.430,.884,'earth_mid'),
    (-.354,.922,'earth_band'),(-.302,.948,'earth_mid'),(-.260,.967,'earth_high'),
    (-.205,.978,'earth_band'),(-.154,.993,'earth_mid'),(-.118,1.005,'earth_high'),
    (-.086,1.006,'lip_dark'),(-.060,1.010,'lip_low'),(-.037,1.008,'lip_mid'),
    (-.018,1.004,'lip_high'),(-.006,1.001,'top'),(0,1,'top'),
)
PLATEAU_COLORS=('top_shade','top_soft','top','top_light_soft','top_light')
TRAIL_COLORS=('trail_a','trail_b','trail_c','trail_d')


def perimeter(w,d,phase,rand):
    points=[]
    count=48
    for i in range(count):
        theta=i*2*pi/count
        x,z=sin(theta),cos(theta)
        shoulder=1+.102*sin(5*theta+phase)+.054*cos(9*theta-.72*phase)+rand.uniform(-.020,.020)
        px=copysign(abs(x)**.89,x)*shoulder
        pz=copysign(abs(z)**.89,z)*shoulder
        cardinal=round(i/12)*12
        offset=i-cardinal
        if abs(offset)<=1:
            axis=cardinal%48
            if axis in (0,24):
                px=offset*min(3.24/w,.43)*(1 if axis==0 else -1)
                pz=1 if axis==0 else -1
            else:
                px=1 if axis==12 else -1
                pz=-offset*min(3.24/d,.43)*(1 if axis==12 else -1)
        else:
            px=max(-.991,min(.991,px))
            pz=max(-.991,min(.991,pz))
        points.append((px*w/2,pz*d/2))
    return points


def tube(mesh,path,diameters,material):
    rings=[]
    for i,(point,diameter) in enumerate(zip(path,diameters)):
        tangent=unit(sub(path[min(i+1,len(path)-1)],path[max(0,i-1)]))
        right=unit(cross(tangent,(0,1,0) if abs(tangent[1])<.92 else (0,0,1)))
        front=cross(right,tangent)
        rings.append([add(point,add(scale(right,diameter*.5*sin(j*pi/3)),scale(front,diameter*.5*cos(j*pi/3)))) for j in range(6)])
    mesh.rings(rings,[material]*(len(rings)-1),material,material)


def cliff_dressing(asset,rings,w,h,d,rand):
    rocks=asset.part('Bedrock_Clusters')
    label={'Forest':'Exposed_Roots_And_Moss','Ruins':'Falling_Sand','Sanctuary':'Hanging_Crystals'}[asset.stage]
    detail=asset.part(label)
    for order,i in enumerate((3,10,16,23,29,36,43)):
        theta=i*pi/24
        radial=(sin(theta),0,cos(theta))
        along=(cos(theta),0,-sin(theta))
        for j in range(2+(order%3)):
            row=(9,12,13)[j%3]
            at=rings[row][(i+j//2)%48]
            anchor=add(at,add(scale(radial,rand.uniform(-.13,.24)),scale(along,rand.uniform(-.62,.62))))
            size=rand.uniform(.46,1.07)*min(1,w/18)
            rocks.lozenge(anchor,(size,size*rand.uniform(.73,1.44),size*rand.uniform(.71,1.05)),['earth_low','rock','scree','earth_high'],phase=rand.uniform(0,pi))
        if asset.stage=='Forest':
            anchor=rings[16][i]
            length=h*rand.uniform(.29,.53)
            span=rand.uniform(.35,.78)
            curl=(-1)**i*rand.uniform(.46,1.05)
            points=[add(anchor,add(scale(radial,out),add(scale(along,curl*side),(0,-length*down,0))))
                    for out,side,down in ((-.14,0,0),(.09,.11,.12),(.24,.40,.32),(.06,.80,.63),(-.28,1,.89),(-.63,.85,1))]
            tube(detail,points,[span,span*.90,span*.73,span*.52,span*.30,.055],'wood')
            tube(detail,[points[2],add(points[2],add(scale(along,-curl*.51),(0,-.51,0))),add(points[2],add(scale(along,-curl*.69),(0,-1.05,0)))],[span*.52,span*.32,.045],'plank')
            for j in range(6):
                at=add(points[1],add(scale(along,rand.uniform(-.66,.66)),add(scale(radial,rand.uniform(-.16,.27)),(0,-rand.uniform(.06,.55),0))))
                s=rand.uniform(.27,.69)
                detail.lozenge(at,(s,s*.48,s*.84),['edge','leaf','moss','lip_low'],sides=7,phase=j)
        elif asset.stage=='Ruins' and order not in (1,5):
            anchor=rings[14][i]
            for stream in range(2):
                source=add(anchor,add(scale(along,stream*.21),scale(radial,.14+stream*.06)))
                fall=h*rand.uniform(.39,.66)
                for j in range(12):
                    a,b=j/12,(j+1.04)/12
                    center_a=add(source,add(scale(along,.19*a*a),(0,-fall*a,0)))
                    center_b=add(source,add(scale(along,.19*b*b),(0,-fall*b,0)))
                    stripe=.065*(1-.83*a)*(.83+.24*sin(j+stream))
                    points=[add(center_a,scale(along,-stripe)),add(center_a,scale(along,stripe)),
                            add(center_b,scale(along,stripe*.83)),add(center_b,scale(along,-stripe*.83))]
                    detail.append(points,[(0,1,2,3),(3,2,1,0)],'sand' if (j+stream)%4<2 else 'lip_low')
                for j in range(14):
                    progress=rand.uniform(.07,1.10)
                    p=add(source,add(scale(along,rand.uniform(-.21,.37)),(0,-fall*progress,rand.uniform(-.12,.12))))
                    size=rand.uniform(.037,.11)
                    detail.gem(p,add(p,(.023,-size*1.71,.014)),size,'sand','flax',sides=4)
        elif asset.stage=='Sanctuary':
            for j in range(3+order%3):
                at=rings[(9,11,13)[j%3]][(i+(j-1)//2)%48]
                source=add(at,add(scale(radial,.13),scale(along,rand.uniform(-.53,.53))))
                tip=add(source,add(scale(radial,rand.uniform(.25,.92)),add(scale(along,rand.uniform(-.27,.63)),(0,-rand.uniform(.61,1.68),0))))
                cool=(j+order)%3!=0
                detail.gem(source,tip,rand.uniform(.24,.69),'crystal_blue' if cool else 'crystal_violet','cyan' if cool else 'rune')


def island(stage,variant):
    w,h,d=ISLAND_SIZES[variant]
    asset=Asset(stage,'Isle_'+variant)
    mesh=asset.part('Terrain')
    rand=Random(f'{stage}/GramG/{variant}')
    phase=rand.uniform(-pi,pi)
    edge=perimeter(w,d,phase,rand)
    if stage=='Sanctuary' and variant=='Hub_L':
        # Keep solid shoulders under both crystal-islet causeways.
        for index,x,z in ((3,5.95,9.23),(4,7.38,9.43),(5,8.14,9.56),(6,10.48,9.56),(7,11.51,8.64)):
            edge[index]=(x,z)
            edge[-index]=(-x,z)
    rings=[]
    colors=[]
    n=len(edge)
    for row,(level,radius,color) in enumerate(ROCK_PROFILE):
        ring=[]
        for i,(x,z) in enumerate(edge):
            theta=i*2*pi/n
            flare=(1-radius)*(.20*sin(theta*4+.47*row+phase)+.08*cos(theta*9-.64*row))
            shift=(1-radius)*w*.045
            px=x*(radius+flare)+shift
            pz=z*(radius+flare)-shift*.77
            wave=.18*sin(3*theta+phase)+.084*cos(8*theta+phase+row*.46)
            yy=level*h+wave*min((1+level)*7,-level*5,1)
            ring.append((px,yy,pz))
        rings.append(ring)
        if row<len(ROCK_PROFILE)-1:
            colors.append([('earth_high' if i%11==3 else 'earth_band') if row in (7,9,11) and (i+row)%7==0 else color for i in range(n)])
    mesh.rings(rings,colors,'earth_low',None)
    outer=len(mesh.vertices)-n
    for inset in (.86,.72,.57,.43,.29,.16,.075):
        mesh.vertices.extend((x*inset,0,z*inset) for x,z in edge)
    cap=len(mesh.vertices)
    mesh.vertices.append((0,0,0))
    for band in range(8):
        ring=outer+band*n
        for i in range(n):
            next_i=(i+1)%n
            tone=sin(i*.55+phase+band*.86)+.72*cos(i*.93-band*.82+phase)
            color=PLATEAU_COLORS[max(0,min(4,round(2+tone)))] if stage!='Ruins' else PLATEAU_COLORS[max(1,min(4,round(2+tone*.69)))]
            if band==7:
                mesh.faces.append([ring+i,ring+next_i,cap])
                mesh.colors.append(color)
            else:
                a,b,c,e=ring+i,ring+next_i,ring+next_i+n,ring+i+n
                mesh.faces.extend(([a,b,e],[b,c,e]) if (i+band)%2 else ([a,b,c],[a,c,e]))
                mesh.colors.extend((color,PLATEAU_COLORS[max(0,min(4,round(2+tone+.15*sin(i))))]))
    cliff_dressing(asset,rings,w,h,d,rand)
    return asset


def chipped_paver(mesh,x,z,width,length,height,yaw,color,rand,base=0):
    # Each stone has its own bevel and chipped corners, with a level top.
    ax,az=width/2,length/2
    chip=rand.uniform(.11,.23)
    edge=[(-ax+ax*chip,az),(ax-ax*chip*.7,az),(ax,az-az*chip),
          (ax,-az+az*chip*1.75),(ax-ax*chip*1.3,-az),(-ax+ax*chip,-az),
          (-ax,-az+az*chip*.86),(-ax,az-az*chip*1.56)]
    rings=[]
    for y,s in ((base,.80),(base+height*.25,1),(base+height*.83,.973),(base+height,.855)):
        rings.append([(x+s*(u*cos(yaw)+v*sin(yaw)),y,z+s*(-u*sin(yaw)+v*cos(yaw))) for u,v in edge])
    mesh.rings(rings,['trail_d',color,'trail_b' if color=='trail_a' else color],'trail_d',color)


def trail_strip(mesh,stage,length,width,rand,dx=0,dz=0,turn=False,landing=False):
    if length<.13 or width<.27:
        return
    local_width=width*(.91 if landing else .78 if stage=='Forest' else .83)
    count=max(1,round(length/(.64 if stage=='Forest' else .58 if stage=='Sanctuary' else .57)))
    step=length/count
    for row in range(count):
        cz=(row+.5)*step-length/2
        n=max(1,round(local_width/(.96 if stage=='Forest' else .72)))
        if stage=='Forest' and n==2 and row%4==2:
            n=3
        pitch=local_width/n
        weave=sin(row*.85)*min(.23,width*.076)
        for column in range(n):
            if not landing and n>2 and column in (0,n-1) and rand.random()<(.22 if stage!='Sanctuary' else .09):
                continue
            x=(column+.5)*pitch-local_width/2+weave+rand.uniform(-pitch*.14,pitch*.14)
            z=cz+rand.uniform(-step*.19,step*.19)
            stone_width=pitch*rand.uniform(.59,.91)
            depth=step*rand.uniform(.49,.92)
            y=rand.uniform(.094,.149)
            tint=TRAIL_COLORS[(column+row+rand.randrange(3))%4]
            yaw=rand.uniform(-.36,.36) if stage!='Sanctuary' else rand.uniform(-.18,.18)
            cx,cz2=(dx+z,dz-x) if turn else (dx+x,dz+z)
            chipped_paver(mesh,cx,cz2,stone_width,depth,y,yaw+(pi/2 if turn else 0),tint,rand)
            if stage=='Sanctuary' and column==n//2 and row%3==1 and pitch>.36:
                mesh.glyph((cx,y+.007,cz2),.22,'diamond','rune',axis='y')
            if stage=='Ruins' and column==n-1 and pitch>.42 and row%2==1:
                for vx,vz in ((.14,.14),(.26,.13),(.25,.24)):
                    if turn:
                        vx,vz=vz,-vx
                    mesh.block((cx+vx,y*.75,cz2+vz),(.089,.052,.082),'cap',bevel=.014,yaw=yaw-.13)


def path(stage,kind,length=2,width=3,seed=None):
    asset=Asset(stage,'Path_'+kind)
    mesh=asset.part()
    rand=Random(seed or f'{stage}/{kind}')
    if kind in ('Corner','T'):
        trail_strip(mesh,stage,3 if kind=='T' else 2.5,width,rand,dz=.05 if kind=='T' else .30)
        trail_strip(mesh,stage,.69,width*.87,rand,dx=width/2+.22,dz=-.05,turn=True)
    else:
        trail_strip(mesh,stage,length,width,rand,landing=kind=='Landing')
    if kind in ('End','Landing'):
        mesh.glyph((0,.153,0),.45,'arrow','gold',axis='y')
    return asset

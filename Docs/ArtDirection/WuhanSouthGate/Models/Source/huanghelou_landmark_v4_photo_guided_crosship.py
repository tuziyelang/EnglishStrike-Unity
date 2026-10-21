"""Yellow Crane Tower V4 photo-guided massing study; must run inside existing V3 Blender project.
Aims to replace pancake-cone tiers with four cardinal outward hip-wing eaves and deep curved
surfaces. This remains an original approximation, not a photo-accurate replica.
Public building evidence: CSADI rebuilt 1985; five outer tier roofs; '四望如一 层层飞檐 下隆上锐'.
"""
import bpy,math
from mathutils import Vector
S=bpy.context.scene
def M(n):
    m=bpy.data.materials.get(n)
    if m is None:raise RuntimeError('Missing prereq mat '+n)
    return m
gold=M('Roof_Gold_Glazed_Ceramic')
ridge=M('Ridge_GoldAged')
rib=M('Roof_Glaze_Reflective_Highlights')
timber=M('Roof_UnderEave_WarmBrown')
bracket=M('Bracket_TurquoiseTraditional')
red=M('Wood_RedVermilion')
lacquer=M('Window_LatticeDarkWood')
for ob in list(bpy.data.objects):
    if ob.type=='MESH' and ob.name.startswith(('ROOF_V3_','TILES_V3_','EAVES_V3_','GABLE_V3_')):
        bpy.data.objects.remove(ob,do_unlink=True)
def geometry(name,verts,polys,material):
    mesh=bpy.data.meshes.new(name+'_geo')
    mesh.from_pydata([tuple(v) for v in verts],[],polys);mesh.update()
    ob=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(ob)
    mesh.materials.append(material)
    return ob
def rods_batch(name,paths,rad,material,N=6):
    vv=[];ff=[]
    for path in paths:
        path=[Vector(v) for v in path]
        if len(path)<2:continue
        start=len(vv)
        for i,p in enumerate(path):
            tang=(path[min(i+1,len(path)-1)]-path[max(i-1,0)]).normalized()
            aa=tang.cross(Vector((0,0,1)))
            if aa.length<.05:aa=tang.cross(Vector((0,1,0)))
            aa.normalize();bb=tang.cross(aa).normalized()
            for k in range(N):
                theta=2*math.pi*k/N
                vv.append(p+rad*(aa*math.cos(theta)+bb*math.sin(theta)))
        for i in range(len(path)-1):
            for k in range(N):
                a=start+i*N+k
                b=start+i*N+(k+1)%N
                ff.append((a,b,b+N,a+N))
    return geometry(name,vv,ff,material) if vv else None
def cube(name,location,dimensions,material,bevel=0):
    bpy.ops.mesh.primitive_cube_add(size=1,location=location)
    o=bpy.context.object
    o.name=name;o.dimensions=dimensions
    bpy.ops.object.transform_apply(location=False,rotation=False,scale=True)
    o.data.materials.append(material)
    if bevel:
        modifier=o.modifiers.new('CarvedEdge','BEVEL')
        modifier.width=bevel;modifier.segments=2
    return o
def wrap(a):
    return (a+math.pi)%(2*math.pi)-math.pi
def bump(a,phi,width):
    x=abs(wrap(a-phi))/width
    return max(0.,1-x*x)**3 if x<1 else 0.
N=96
ring_t=[0,.08,.19,.34,.48,.65,.82,1.]
tops=[30,27,24,21,18]
z_eave=[9.65,17.07,24.49,31.91,39.34]
roof_objects=[]
for tier in range(5):
    level=tier+1
    eave=z_eave[tier]
    half=tops[tier]/2+2.4
    maxrise=3.45 if tier<4 else 6.8
    def profile(angle,t):
        # Square-corner footprint, not a circle: wing corners raised and cardinal roof bays thrust forward.
        ca=math.cos(angle);sa=math.sin(angle)
        sqrt_sq=max(abs(ca),abs(sa))
        # four cardinal projections and broad winged side eaves
        wing=sum(bump(angle,q*math.pi/2,.48) for q in range(4))
        # lifted dragon-wing corners along the square diagonals
        corner=sum(bump(angle,(q+.5)*math.pi/2,.41) for q in range(4))
        R=half/sqrt_sq*(1+.115*wing)
        # concave upturned eaves: low edge midspan, raised curved corners
        height=eave+maxrise*(t**1.40)+1.52*corner*((1-t)**2.3)+.38*wing*((1-t)**2)
        radius=R*(1-.87*t)
        return (radius*ca,radius*sa,height)
    rings=[[profile(2*math.pi*k/N,t) for k in range(N)] for t in ring_t]
    vertices=[p for ring in rings for p in ring]
    polys=[]
    for ring in range(len(ring_t)-1):
        for k in range(N):
            kn=(k+1)%N
            a=ring*N+k;b=ring*N+kn
            polys.append((a,b,b+N,a+N))
    polys.append(tuple((len(ring_t)-1)*N+k for k in range(N)))
    root=geometry(f'ROOF_V4_TrueSquareCrossWing_L{level}',vertices,polys,gold)
    roof_objects.append(root.name)
    # Every 4th golden roof seam only, reducing excessive tiling geometry and draw calls.
    paths=[]
    for k in range(0,N,4):
        paths.append([(p[0],p[1],p[2]+.025) for p in (ring[k] for ring in rings)])
    rods_batch(f'ROOF_V4_TileSeams_L{level}',paths,.057,rib,5)
    # Edges and curled gold ridge at diagonals.
    fringe=[rings[0][k] for k in range(N)]+[rings[0][0]]
    rods_batch(f'ROOF_V4_CurlingEaves_L{level}',[fringe],.20,ridge,7)
    ridgepaths=[]
    for q in range(4):
        angle=(q+.5)*math.pi/2
        ridgepaths.append([Vector(profile(angle,t))+Vector((0,0,.03)) for t in [0,.08,.19,.34,.48,.65,.82]])
    rods_batch(f'ROOF_V4_DiagonalWingRidge_L{level}',ridgepaths,.15,ridge,8)
    fascia=[]
    for k in range(0,N,4):
        p=Vector(rings[0][k]);q=Vector(rings[1][k])
        fascia.append([p-Vector((0,0,.17)),q-Vector((0,0,.17))])
    rods_batch(f'ROOF_V4_UnderwingCrossbraces_L{level}',fascia,.09,bracket,6)
    # Four realistic-looking raised crosship portico roofs in cardinal directions.
    # These are artist reconstruction; no claim of original CAD accuracy.
    for q in range(4):
        th=q*math.pi/2
        outward=Vector((math.sin(th),-math.cos(th),0))
        along=Vector((math.cos(th),math.sin(th),0))
        roof_length=tops[tier]*.37
        halfspan=tops[tier]*.20
        center=outward*(tops[tier]*.49)
        # 3D surface with roof fold and slightly upturned upwing corners on the gable.
        rows=10
        points=[];faces=[]
        for side in (-1,1):
            for j in range(rows+1):
                u=j/rows
                rr=center+outward*(u*roof_length*.74)
                z=eave+2.65*(1-u)+.38*u*u
                offset=halfspan*(.93+.18*u)
                side_pos=rr+along*(offset*side)
                side_pos.z=z-.70+.95*u*u
                points.append(tuple(side_pos))
        for j in range(rows):
            faces.append((j,j+1,rows+2+j,rows+1+j))
        # Rise into a recognizable curved gable ridge, not a flat triangle.
        geometry(f'GABLE_V4_FlyingHipRoof_L{level}_D{q}',points,faces,gold)
        central=[tuple(center+outward*(j/rows*roof_length*.74)+Vector((0,0,eave+2.65*(1-j/rows)+.38*(j/rows)**2))) for j in range(rows+1)]
        side_A=[points[j] for j in range(rows+1)]
        side_B=[points[rows+1+j] for j in range(rows+1)]
        rods_batch(f'GABLE_V4_RoofRidges_L{level}_D{q}',[central,side_A,side_B],.13,ridge,7)
        # Deep timber gable, carved balcony treatment; gaps remain clear between tiers.
        gatepos=center+outward*(roof_length*.72)
        cube(f'GABLE_V4_WoodFascia_L{level}_D{q}',gatepos+Vector((0,0,eave+.15)),
             (1.1,1.1,.32),timber,.06)
    # Subroof eave brackets for red/green rhythm; intentionally not monolithic yellow.
    for q in range(4):
        theta=q*math.pi/2
        n=Vector((math.cos(theta),math.sin(theta),0))
        t=Vector((-n.y,n.x,0))
        for j in range(-3,4):
            p=n*(tops[tier]*.51)+t*j*tops[tier]/9
            cube(f'BRACKET_V4_CyanTip_L{level}_D{q}_{j:02d}',(p.x,p.y,eave-.3),(.5,.6,.35),bracket,.03)
# Outer roof shingling logic survives as editable batch geometry. Never claim PBR texture bakes.
S['lookdev_revision']='V4 cross-hip cardinal roof wings replacing V3 repeated flattened dishes'
S['photo_massing_status']='unverified; 1985 building silhouette needs 2+ same angle photo match'
S['source_architect']='CSADI Yellow Crane Tower restored 1985'
S['quality_criteria']='Must not call game-ready unless photomatch, UV/PBR, mobile LOD, URP render pass'
result={'new_primary_roof_meshes':roof_objects,'all_meshe_count':sum(o.type=='MESH' for o in bpy.data.objects),'removed_old_roofs':True,'photo_verified':False}

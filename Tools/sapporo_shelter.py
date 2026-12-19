"""Rebuild the cedar shelter with Blender 4.5 in background mode."""
from pathlib import Path
import bpy
from mathutils import Vector, Matrix
from math import cos, sin, tau

bpy.ops.wm.read_factory_settings(use_empty=True)
parts = {}

def beam(label, start, end, width, height=None, sides=4):
    vertices, faces, coords = parts.setdefault(label, ([], [], []))
    a, b = Vector(start), Vector(end)
    d = (b-a).normalized()
    x = d.cross(Vector((0,0,1)) if abs(d.z)<.99 else Vector((0,1,0))).normalized()
    y = d.cross(x)
    if sides==4:
        rim = [(1,1),(-1,1),(-1,-1),(1,-1)]
    else:
        rim = [(cos(tau*i/sides),sin(tau*i/sides)) for i in range(sides)]
    n = len(vertices)
    for p in [a,b]:
        for u,v in rim:
            vertices.append(p+x*u*width/2+y*v*(height or width)/2)
    faces.extend([tuple(reversed(range(n,n+sides))),tuple(range(n+sides,n+2*sides))])
    offset = (n*.0713)%1
    for cap in range(2):
        for u,v in (rim if cap else reversed(rim)):
            coords.append((u*width*.27+offset,v*width*.27))
    for i in range(sides):
        j = (i+1)%sides
        faces.append((n+i,n+j,n+j+sides,n+i+sides))
        w = (vertices[n+i]-vertices[n+j]).length
        for u,v in [(0,0),(0,w),((b-a).length,w),((b-a).length,0)]:
            coords.append((u*.44+offset,v*.49+offset))

for k in range(4):
    def p(x,y,z):
        return Matrix.Rotation(k*tau/4,3,'Z') @ Vector((x,y,z))
    a,b = (1.70,1.95) if k%2==0 else (1.95,1.70)
    beam("Plinth",p(a,b,0),p(a,b,.30),.405)
    beam("Steel",p(a,b,.29),p(a,b,.49),.30)
    beam("Cedar",p(a,b,.46),p(a,b,2.47),.271)
    beam("Cap",p(a,b,2.26),p(a,b,2.38),.36)
    beam("Cedar",p(-a-.28,b,2.435),p(a+.28,b,2.435),.24,.215)
    for s in [-1,1]:
        beam("Cedar",p(s*a,b,1.68),p(s*(a-.71),b,2.37),.135,.15)
        beam("Cap",p(s*a,b,1.82),p(s*a,b,1.91),.303)
        for h in [.37,1.76,2.13,2.41]:
            beam("Bolt",p(s*a,b+.106,h),p(s*a,b+.165,h),.052,sides=6)
        beam("Steel",p(s*a,b+.146,2.04),p(s*a,b+.146,2.47),.084,.026)
    w = 2.265 if k%2==0 else 2.30
    v = 2.30 if k%2==0 else 2.265
    beam("Cap",p(-w,v,2.51),p(w,v,2.51),.105,.195)
    beam("Trim",p(-w,v+.058,2.45),p(w,v+.058,2.45),.036,.048)
    beam("Roof",p(w,v,2.58),p(0,0,3.51),.115,.10,10)
    for j in range(24):
        t = (j+.5)/24
        beam("Roof",p(-w*(1-t)-.05,v*(1-t),2.585+t*.925),
             p(w*(1-t)+.05,v*(1-t),2.585+t*.925),.128,.051)
    for j in range(-8,9):
        u = j/9
        beam("Rib",p(w*u,v,2.616),p(w*u,v*abs(u),3.54-.925*abs(u)),.027,.035)
    for j in range(-5,6):
        beam("Cedar",p(.36*j,v,2.41),p(.36*j,v-.45,2.53),.085,.102)
    beam("Steel",p(a,b,.24),p(a,b,.34),.33)
beam("Rib",(0,0,3.47),(0,0,3.58),.38,sides=8)
for j in range(-3,4):
    beam("Oak",(.115*j,-1.07,.77),(.115*j,1.07,.77),.109,.08)
for s in [-1,1]:
    for j in range(-1,2):
        beam("Oak",(s*.82+j*.128,-1.07,.46),(s*.82+j*.128,1.07,.46),.121,.075)
    beam("Cedar",(-1.03,s*.76,.36),(1.03,s*.76,.36),.11,.12)
    beam("Cedar",(-.42,s*.76,.67),(.42,s*.76,.67),.11,.12)
    for side in [-1,1]:
        beam("Cedar",(side*.64,s*.76,.02),(side*.21,s*.76,.72),.12,.12)
        beam("Steel",(side*.62,s*.76,.012),(side*.62,s*.76,.08),.18)
        for h,x in [(.37,.47),(.67,.25)]:
            beam("Bolt",(side*x,s*.79,h),(side*x,s*.85,h),.045,sides=6)
beam("Cedar",(0,-.81,.32),(0,.81,.32),.12)
for name,(verts,faces,uvs) in parts.items():
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts,[],faces)
    uv = mesh.uv_layers.new()
    for loop, value in zip(uv.data,uvs,strict=True):
        loop.uv = value
    obj = bpy.data.objects.new(name,mesh)
    bpy.context.collection.objects.link(obj)
    bevel = obj.modifiers.new('Edge radius','BEVEL')
    bevel.width = .004 if name in ['Steel','Bolt','Rib','Roof'] else .009
    bevel.segments = 3
    obj.modifiers.new('Face normals','WEIGHTED_NORMAL')
dest = Path(__file__).resolve().parents[1]/"Assets/Resources/SapporoStudy/Shelter.fbx"
bpy.ops.export_scene.fbx(filepath=str(dest), object_types={'MESH'}, apply_scale_options='FBX_SCALE_ALL',
                         axis_forward='-Z',axis_up='Y', bake_space_transform=True, bake_anim=False)

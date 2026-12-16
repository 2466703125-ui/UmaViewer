"""Classify distant vegetation against the course's triangle footprint for aerial views."""
from collections import Counter
import numpy as np
from UnityPy.helpers.MeshHelper import MeshHandler


def outside_foliage(main, trees):
    # Main terrain is authored in course coordinates. Use the projected triangles,
    # not the rectangular bounds of the track (many venues are irregular).
    triangles = []
    for obj in main:
        if obj.type.name != 'Mesh':
            continue
        mesh = obj.read()
        if not mesh.m_Name.startswith(('base', 'turf_lm', 'dirt_lm')) or 'far' in mesh.m_Name:
            continue
        data = MeshHandler(mesh)
        data.process()
        vertices = np.array(data.m_Vertices)[:,[0,2]]
        for group in data.get_triangles():
            if group:
                triangles.append(vertices[np.array(group)])
    if not triangles:
        return []
    tri = np.concatenate(triangles)
    lo, hi = tri.min(axis=1), tri.max(axis=1)
    samples = []
    for obj in trees:
        if obj.type.name != 'Transform':
            continue
        t = obj.read()
        if t.m_Children:
            continue
        name = t.m_GameObject.read().m_Name
        if not any(x in name.lower() for x in ['tree', 'bush', 'palm', 'flower', 'sotetsu']):
            continue
        # Skip packed meshes and any hierarchy whose parent changes coordinates.
        pos = t.m_LocalPosition
        if abs(pos.x)+abs(pos.z)<1:
            continue
        while t.m_Father.m_PathID:
            t = t.m_Father.read()
            p,s = t.m_LocalPosition,t.m_LocalScale
            if (abs(p.x)+abs(p.z)>0.001 or abs(t.m_LocalRotation.w)<0.99999
                    or abs(s.x-1)+abs(s.z-1)>0.001):
                break
        else:
            samples.append((name, pos.x, pos.z))
    counts = Counter(name for name,_,_ in samples)
    far = []
    for name,x,z in samples:
        if counts[name] != 1:
            continue
        # Retain an 8 m margin at the edge so crowns and narrow verges are preserved.
        candidates = tri[(lo[:,0]<=x+8)&(lo[:,1]<=z+8)&(hi[:,0]>=x-8)&(hi[:,1]>=z-8)]
        if len(candidates):
            sides = np.roll(candidates,-1,axis=1)-candidates
            offsets = np.array([x,z])-candidates
            cross = sides[:,:,0]*offsets[:,:,1]-sides[:,:,1]*offsets[:,:,0]
            margin = np.linalg.norm(sides,axis=2)*8
            if np.any(np.all(cross>=-margin,axis=1)|np.all(cross<=margin,axis=1)):
                continue
        far.append(name)
    return sorted(far)

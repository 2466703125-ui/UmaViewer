"""Resolve the distinct race routes available for each finish option."""
import math
from functools import lru_cache

import UnityPy
import numpy as np
from UnityPy.helpers.MeshHelper import MeshHandler


class Starts:
    def __init__(self, master, local):
        self.local = local
        self.options = {}
        for track,ground,goal,distance,loop,turn,gate,count in master.execute("""
            select distinct race_track_id,ground,goal_gate,distance,inout,turn,start_gate,entry_num
            from race join race_course_set on race.course_set=race_course_set.id"""):
            self.options.setdefault((track,ground,goal),set()).add((distance,loop,turn,gate,count))

    def resolve(self, track, ground, goal):
        rows = self.options[track,ground,goal]
        routes = []
        for distance,loop,turn in sorted({r[:3] for r in rows}):
            # Collapse duplicate race records, retaining the largest field for each route.
            count,gate = max((n,-g) for d,i,t,g,n in rows if (d,i,t)==(distance,loop,turn))
            route = self.route(track,ground,distance,loop,turn,-gate,count)
            route.update(distance=distance, loop=loop, turn=turn)
            routes.append(route)
        return dict(routes=routes)

    def route(self,track,ground,distance,loop,turn,gate,count):
        # 000 opens toward local +Z, 001 toward -Z. Stalls extend along +X.
        half = count<=9 and gate in (0,105,201)
        variant = (10 if half else 0) + (1 if turn == 1 else 0)
        version = 2 if gate in (103,104) else 0
        prefix = f'race{gate:05}'
        path = f'3d/env/race/{prefix}/{prefix}_gate000/pfb_env_{prefix}_gate{variant:03}_{version:03}'
        pos = f'race/course/{track}/pos/an_pos_race{track}_00_{distance}_{ground-1:02}_{loop-1}_0'
        return dict(startPath=path, reverse=turn==1, **self.placement(track,pos,path,turn))

    @lru_cache(maxsize=1)
    def terrain(self, track):
        path = f'3d/env/race/race{track}/race{track}_0000/pfb_env_race{track}_0000_002'
        objects = UnityPy.load(self.local(path)).objects
        transforms = {}
        for obj in objects:
            if obj.type.name == 'Transform':
                t = obj.read()
                transforms[t.m_GameObject.read().m_Name] = t
        triangles = []
        for obj in objects:
            if obj.type.name != 'Mesh':
                continue
            mesh = obj.read()
            if not mesh.m_Name.startswith(('turf_lm','dirt_lm')):
                continue
            handler = MeshHandler(mesh)
            handler.process()
            t = transforms[mesh.m_Name]
            p = t.m_LocalPosition
            assert abs(t.m_LocalRotation.w) > .9999
            v = np.array(handler.m_Vertices) + [p.x,p.y,p.z]
            triangles.extend(v[np.asarray(f)] for f in handler.get_triangles() if f)
        return np.concatenate(triangles)

    @lru_cache(maxsize=None)
    def span(self,path):
        objects = UnityPy.load(self.local(path)).objects
        doors = [o.read() for o in objects if o.type.name=='Transform'
                 and o.read().m_GameObject.read().m_Name.startswith('startgate_door_')]
        return max(t.m_LocalPosition.x for t in doors)

    @lru_cache(maxsize=None)
    def placement(self,track,pos,path,turn):
        objects = UnityPy.load(self.local(pos)).objects
        key = next(o.read_typetree()['key'] for o in objects if o.type.name=='MonoBehaviour')
        p,second = np.array([key['value'+k][:2] for k in 'XYZ']).T
        forward = (second-p)[[0,2]]
        forward /= np.linalg.norm(forward)
        sign = -1 if turn==1 else 1
        outside = np.array([forward[1],-forward[0]])*sign
        # The first sample is near the inner rail, not the middle of the gate.
        # Move the front doors to the start line and fit the feet to the road.
        origin = p[[0,2]] - .64*forward + .45*outside
        tri = self.terrain(track)
        height = tri[:,:,1]
        # Kyoto 1800 starts at the very end of the grass. Sample just inside
        # the surface there, preserving the original start line.
        probe = origin + forward*1.5 if track==10008 and '_1800_' in pos else origin
        relative = tri[:,:,[0,2]] - probe
        x,z = relative @ outside, relative @ forward
        a,b,c = x.T
        d,e,f = z.T
        det = (b-a)*(f-d)-(c-a)*(e-d)
        det[abs(det)<1e-9] = np.nan
        samples = []
        for offset in np.linspace(0,self.span(path),9):
            u = ((offset-a)*(f-d)+d*(c-a))/det
            v = (-d*(b-a)-(offset-a)*(e-d))/det
            inside = (u>=-1e-6)&(v>=-1e-6)&(u+v<=1.000001)
            y = height[:,0]*(1-u-v)+height[:,1]*u+height[:,2]*v
            if inside.any():
                samples.append((offset,min(y[inside],key=lambda h:abs(h-p[1]))))
        if len(samples)<2:
            raise ValueError(f'No road under {pos}')
        slope,y = np.polyfit(*zip(*samples),1)
        if len(samples)<9 or abs(y-p[1])>.12 or abs(slope)>.02:
            print(pos,len(samples),round(y-p[1],3),round(slope,4))
        return dict(startPoint=dict(x=origin[0],y=y+.012,z=origin[1]),
                    startYaw=math.degrees(math.atan2(sign*forward[0],sign*forward[1])),
                    startRoll=math.degrees(math.atan(slope)))

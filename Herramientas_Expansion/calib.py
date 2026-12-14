import sys; sys.path.insert(0,'/home/claude/tools')
from posekit import *; from reach import *
import copy
def scale_pose(p,s,guard_bias):
    q=dict(p)
    for k in ('hL','hR','fL','fR'):
        if q.get(k) is not None:
            g=guard_bias[k]; v=np.array(q[k],float)
            # escala solo el avance (z) respecto a la guardia
            v[2]=g[2]+(v[2]-g[2])*s
            q[k]=tuple(v)
    if 'pelvis' in q:
        v=list(q['pelvis']); v[2]*=s; v[3]*=s; q['pelvis']=tuple(v)
    if 'spine' in q:
        v=list(q['spine']); v[0]*=s; q['spine']=tuple(v)
    return q
def scaled_keys(keys,s,b):
    gb={'hL':b.gP['Mano.L'],'hR':b.gP['Mano.R'],'fL':b.gP['Pie.L'],'fR':b.gP['Pie.R']}
    return [(t,scale_pose(p,s,gb) if 0<i<len(keys)-1 else p,e) for i,(t,p,e) in enumerate(keys)]
def move_offset(m,c,b):
    off=np.array(m.get('offset',(0,0,0)),float)
    if m.get('hit_point') is not None:
        ti=int(round((m['anticipacion']+m['activo']/2)*60)); lr,lp=c.frames[ti]; P_,W_=b.sk.fk(lr,lp)
        off=qrot(qconj(W_[m['hueso']]),np.array(m['hit_point'])-P_[m['hueso']])
    return off
def measure(bd,b,m,keys,name):
    c=bd.bake(name,keys); mvp=dict(m); mvp['offset']=move_offset(m,c,b)
    kick=m['hueso'].startswith('Pie')
    return c,mvp,reach(c,b,mvp,'Vertice',kick),reach(c,b,mvp,'Remache',kick)
def calibrate(bd,b,m,keys,target,name,lo=0.2,hi=1.3,it=7):
    best=None
    for _ in range(it):
        s=(lo+hi)/2; c,mvp,rv,rr=measure(bd,b,m,scaled_keys(keys,s,b),name)
        if rv>target: hi=s
        else: lo=s
        best=(s,c,mvp,rv,rr)
    s=lo; c,mvp,rv,rr=measure(bd,b,m,scaled_keys(keys,s,b),name)
    return s,c,mvp,rv,rr

import sys, struct, subprocess, os; sys.path.insert(0,'/home/claude/tools')
import numpy as np, cv2
from unityio import Skeleton, Clip, qrot, qmul, qconj
from meshkit import *
import models3d
A='/home/claude/proj/wiwiwiw/ExportedProject/Assets/'
COL={'titan':[(0.86,0.42,0.16,0.35),(0.2,0.19,0.18,0.8),(0.75,0.74,0.72,1),(0.05,0.05,0.05,0),(1,0.55,0.15,0),(1,0.6,0.2,0)],
 'volt':[(0.12,0.4,0.95,0.4),(0.16,0.17,0.2,0.8),(0.8,0.82,0.86,1),(0.05,0.05,0.06,0),(0.35,0.75,1,0),(0.4,0.8,1,0)],
 'pyrax':[(0.7,0.12,0.06,0.35),(0.12,0.1,0.1,0.8),(0.6,0.55,0.5,1),(0.05,0.04,0.04,0),(1,0.42,0.08,0),(1,0.5,0.1,0)],
 'frost':[(0.88,0.92,0.96,0.3),(0.3,0.38,0.48,0.9),(0.82,0.86,0.9,1),(0.08,0.09,0.1,0),(0.55,0.9,1,0),(0.6,0.9,1,0)],
 'spectre':[(0.17,0.17,0.2,0.5),(0.06,0.06,0.07,0.8),(0.4,0.4,0.45,1),(0.03,0.03,0.04,0),(0.7,0.35,1,0),(0.7,0.35,1,0)],
 'gravitas':[(0.1,0.1,0.12,0.6),(0.2,0.18,0.24,0.85),(0.6,0.58,0.65,1),(0.04,0.04,0.05,0),(0.62,0.3,1,0),(0.62,0.3,1,0)]}
def posed(rid, pose='Guardia', t=0.0):
    base=models3d.BASE[rid]; sk=Skeleton(A+f'GameObject/{base}.prefab')
    P0,W0=sk.fk()
    lr=dict(sk.lrot); lp=dict(sk.lpos)
    if pose:
        c=Clip.load(A+f'AnimationClip/{base}_{pose}.anim'); R,Pp,F=c.sample(t)
        for p,q in R.items(): lr[sk.bypath[p]]=np.array(q)
        for p,v in Pp.items(): lp[sk.bypath[p]]=np.array(v)
    P1,W1=sk.fk(lr,lp)
    parts=models3d.BUILDERS[rid]()
    out=Mesh(); stats={}
    for key,m in parts.items():
        bone=key.split('#')[0]
        loc=np.array([qrot(qconj(W0[bone]),v-P0[bone]) for v in m.V]) if len(m.V)<0 else None
        # vectorizado: rotaciones por cuaternión -> matriz
        def qm(q):
            x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
        R0=qm(W0[bone]); R1=qm(W1[bone])
        V=(m.V-P0[bone])@R0 @ R1.T + P1[bone]
        N=m.N@R0@R1.T
        out.add(Mesh(V,N,m.F.copy(),m.M.copy()))
        stats[bone]=len(m.F)
    return out,stats
def render(rid, fn, views=((2.4,1.45,3.1),(-2.6,1.6,-2.4)), pose='Guardia', W=600,H=760):
    m,stats=posed(rid,pose)
    cols=np.array(COL[rid])
    C=np.zeros((len(m.V),4)); E=np.zeros(len(m.V))
    for k in range(6):
        idx=np.unique(m.F[m.M==k]); C[idx]=cols[k]
        if k>=4: E[idx]=1.2
    imgs=[]
    h=m.V[:,1].max()
    for eye in views:
        tgt=(0,h*0.5,0.1)
        buf=struct.pack('4i',len(m.V),len(m.F),W,H)+struct.pack('7f',*eye,*tgt,32.0)
        buf+=m.V.astype(np.float32).tobytes()+m.N.astype(np.float32).tobytes()+C.astype(np.float32).tobytes()+E.astype(np.float32).tobytes()+m.F.astype(np.int32).tobytes()
        open('/tmp/r.bin','wb').write(buf)
        subprocess.run(['/home/claude/tools/r/rast','/tmp/r.bin','/tmp/r.ppm'],check=True)
        imgs.append(cv2.imread('/tmp/r.ppm'))
    cv2.imwrite(fn,np.hstack(imgs))
    return sum(stats.values()), stats
if __name__=='__main__':
    for rid in sys.argv[1:]:
        n,st=render(rid,f'/home/claude/tools/prev_{rid}.png'); print(rid,'tris',n)

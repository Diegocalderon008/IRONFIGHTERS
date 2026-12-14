import sys,struct,subprocess; sys.path.insert(0,'/home/claude/tools')
import numpy as np, cv2
from unityio import Skeleton, Clip
from meshkit import Mesh
import models3d, preview3d, robots
from gen_unity3d import box_uv, qm
A=preview3d.A
def posed_uv(rid,pose,t):
    base=models3d.BASE[rid]; sk=Skeleton(A+f'GameObject/{base}.prefab'); P0,W0=sk.fk()
    lr=dict(sk.lrot); lp=dict(sk.lpos)
    c=Clip.load(f'/home/claude/build/anims/{robots_by[rid]["prefix"]}_{pose}.anim') if pose else None
    if c:
        R,Pp,F=c.sample(t)
        for p,q in R.items(): lr[sk.bypath[p]]=np.array(q)
        for p,v in Pp.items(): lp[sk.bypath[p]]=np.array(v)
    P1,W1=sk.fk(lr,lp)
    out=Mesh(); UV=[]
    for key,m in models3d.BUILDERS[rid]().items():
        bone=key.split('#')[0]; R0=qm(W0[bone]); R1=qm(W1[bone])
        uv,_=box_uv(m.V,m.N,m.V)
        out.add(Mesh((m.V-P0[bone])@R0@R1.T+P1[bone], m.N@R0@R1.T, m.F.copy(), m.M.copy())); UV.append(uv)
    return out,np.vstack(UV)
robots_by={R['id']:R for R in robots.ROBOTS}
def render(rid,pose,t,eyes,W=520,H=720):
    m,uv=posed_uv(rid,pose,t)
    cols=np.array(preview3d.COL[rid]); C=np.zeros((len(m.V),4)); E=np.zeros(len(m.V)); TX=np.zeros(len(m.V))
    for k in range(6):
        idx=np.unique(m.F[m.M==k]); C[idx]=cols[k]; E[idx]=1.3 if k>=4 else 0
    TX[np.unique(m.F[m.M==0])]=1
    tex=cv2.imread(f'/home/claude/build/tex/{rid.capitalize()}_Pintura_Color.png')[...,::-1].astype(np.float32)/255.
    tex=cv2.resize(tex,(1024,1024),interpolation=cv2.INTER_AREA)**2.2*1.15
    h=m.V[:,1].max(); imgs=[]
    for eye in eyes:
        buf=struct.pack('4i',len(m.V),len(m.F),W,H)+struct.pack('7f',*eye,0,h*0.48,0.05,30.0)
        buf+=m.V.astype(np.float32).tobytes()+m.N.astype(np.float32).tobytes()+C.astype(np.float32).tobytes()+E.astype(np.float32).tobytes()+m.F.astype(np.int32).tobytes()
        buf+=uv.astype(np.float32).tobytes()+TX.astype(np.float32).tobytes()+struct.pack('2i',1024,1024)+tex.astype(np.float32).tobytes()
        open('/tmp/f.bin','wb').write(buf); subprocess.run(['/home/claude/tools/r/rast','/tmp/f.bin','/tmp/f.ppm'],check=True)
        imgs.append(cv2.imread('/tmp/f.ppm'))
    return imgs
if __name__=='__main__':
    import os; os.makedirs('/home/claude/out/renders',exist_ok=True)
    for R in robots.ROBOTS:
        rid=R['id']
        a,b=render(rid,'Guardia',0,[(2.7,1.55,3.7),(-3.1,1.8,-2.9)])
        c,=render(rid,'Victoria',1.0,[(0.6,1.5,5.4)])
        img=np.hstack([a,b,c])
        cv2.putText(img,R['nombre'].upper(),(24,52),cv2.FONT_HERSHEY_DUPLEX,1.5,(235,235,235),2,cv2.LINE_AA)
        cv2.imwrite(f'/home/claude/out/renders/{R["nombre"]}.png',img); print(rid)

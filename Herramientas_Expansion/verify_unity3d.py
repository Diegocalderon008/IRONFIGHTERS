import sys,re,glob,struct,subprocess; sys.path.insert(0,'/home/claude/tools')
import numpy as np, cv2
from unityio import Skeleton, Clip
from meshkit import Mesh
A='/home/claude/proj/wiwiwiw/ExportedProject/Assets/'
metas={}
for m in glob.glob(A+'Expansion/**/*.meta',recursive=True):
    metas[re.search(r'guid: (\w+)',open(m).read()).group(1)]=m[:-5]
def qm(q):
    x,y,z,w=q; return np.array([[1-2*(y*y+z*z),2*(x*y-z*w),2*(x*z+y*w)],[2*(x*y+z*w),1-2*(x*x+z*z),2*(y*z-x*w)],[2*(x*z-y*w),2*(y*z+x*w),1-2*(x*x+y*y)]])
def load_mesh(p):
    t=open(p).read()
    vd=np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)',t).group(1)),np.float32).reshape(-1,16)
    fmt=int(re.search(r'm_IndexFormat: (\d)',t).group(1))
    ib=np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)',t).group(1)),np.uint16 if fmt==0 else np.uint32).astype(int)
    subs=[(int(a),int(b)) for a,b in re.findall(r'firstByte: (\d+)\n    indexCount: (\d+)',t)]
    F=[];M=[]
    for k,(fb,ic) in enumerate(subs):
        s=fb//(2 if fmt==0 else 4); F.append(ib[s:s+ic].reshape(-1,3)); M.append(np.full(ic//3,k))
    return vd[:,0:3].astype(float),vd[:,3:6].astype(float),np.vstack(F),np.concatenate(M)
def mats_of(body):
    return [metas[g].split('/')[-1] for g in re.findall(r'  - \{fileID: 2100000, guid: (\w+), type: 2\}',body)]
def build(prefab,base):
    txt=open(prefab).read()
    parts=re.split(r'^(--- !u!\d+ &-?\d+\n)',txt,flags=re.M)
    docs={re.search(r'&(-?\d+)',parts[i]).group(1):(parts[i],parts[i+1]) for i in range(1,len(parts),2)}
    name={f:re.search(r'm_Name: (.*)',b).group(1) for f,(h,b) in docs.items() if h.startswith('--- !u!1 ')}
    sk=Skeleton(A+f'GameObject/{base}.prefab')
    c=Clip.load(A+f'AnimationClip/{base}_Guardia.anim'); R,Pp,F=c.sample(0)
    lr=dict(sk.lrot); lp=dict(sk.lpos)
    for p,q in R.items(): lr[sk.bypath[p]]=np.array(q)
    for p,v in Pp.items(): lp[sk.bypath[p]]=np.array(v)
    P1,W1=sk.fk(lr,lp)
    out=Mesh(); colors=[]
    enabled_orig=0
    for f,(h,b) in docs.items():
        if h.startswith('--- !u!23 ') and 'm_Enabled: 1' in b:
            go=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',b).group(1)
            if not name[go].startswith('Modelo3D_'): enabled_orig+=1
    for f,(h,b) in docs.items():
        if not h.startswith('--- !u!1 ') or not name[f].startswith('Modelo3D_'): continue
        comps=re.findall(r'component: \{fileID: (-?\d+)\}',b)
        tr=[docs[c] for c in comps if docs[c][0].startswith('--- !u!4 ')][0][1]
        mf=[docs[c] for c in comps if docs[c][0].startswith('--- !u!33 ')][0][1]
        mr=[docs[c] for c in comps if docs[c][0].startswith('--- !u!23 ')][0][1]
        father=re.search(r'm_Father: \{fileID: (-?\d+)\}',tr).group(1)
        fgo=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',docs[father][1]).group(1); bone=name[fgo]
        lpos=np.array([float(x) for x in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',tr).groups()])
        mg=re.search(r'm_Mesh: \{fileID: 4300000, guid: (\w+)',mf).group(1)
        V,N,Fm,Mm=load_mesh(metas[mg]+'' if metas[mg].endswith('.asset') else metas[mg])
        ml=mats_of(mr); assert len(ml)==Mm.max()+1,(name[f],ml)
        Rb=qm(W1[bone]); Vw=(V+lpos)@Rb.T+P1[bone]; Nw=N@Rb.T
        out.add(Mesh(Vw,Nw,Fm,np.array([['Pintura3D','Estructura','Cromo','Goma','Luz','Nucleo'].index(re.search(r'M_[A-Za-z]+_(\w+)\.mat',ml[k]).group(1)) for k in Mm])))
    return out,enabled_orig
if __name__=='__main__':
    import preview3d, robots
    imgs=[]
    for R in robots.ROBOTS:
        m,eo=build(A+f'Expansion/Prefabs/{R["nombre"]}.prefab',R['base'])
        cols=np.array(preview3d.COL[R['id']]); C=np.zeros((len(m.V),4)); E=np.zeros(len(m.V))
        for k in range(6):
            idx=np.unique(m.F[m.M==k]); C[idx]=cols[k]; E[idx]=1.2 if k>=4 else 0
        h=m.V[:,1].max()
        row=[]
        for eye in ((2.6,1.5,3.6),(-3.0,1.7,-2.8)):
            buf=struct.pack('4i',len(m.V),len(m.F),360,520)+struct.pack('7f',*eye,0,h*0.5,0.1,32.0)
            buf+=m.V.astype(np.float32).tobytes()+m.N.astype(np.float32).tobytes()+C.astype(np.float32).tobytes()+E.astype(np.float32).tobytes()+m.F.astype(np.int32).tobytes()
            open('/tmp/v.bin','wb').write(buf); subprocess.run(['/home/claude/tools/r/rast','/tmp/v.bin','/tmp/v.ppm'],check=True)
            row.append(cv2.imread('/tmp/v.ppm'))
        imgs.append(np.hstack(row)); print(R['id'],'tris',len(m.F),'originales visibles',eo)
    cv2.imwrite('/home/claude/tools/verify_a.png',np.vstack([np.hstack(imgs[0:2]),np.hstack(imgs[2:4])]))
    cv2.imwrite('/home/claude/tools/verify_b.png',np.hstack(imgs[4:6]))

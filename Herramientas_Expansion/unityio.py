"""Lectura/escritura de prefabs y AnimationClips de Unity (YAML) + cinemática."""
import re, zlib, numpy as np

# ---------- cuaterniones (x,y,z,w) ----------
def qmul(a,b):
    ax,ay,az,aw=a; bx,by,bz,bw=b
    return np.array([aw*bx+ax*bw+ay*bz-az*by, aw*by-ax*bz+ay*bw+az*bx,
                     aw*bz+ax*by-ay*bx+az*bw, aw*bw-ax*bx-ay*by-az*bz])
def qconj(q): return np.array([-q[0],-q[1],-q[2],q[3]])
def qrot(q,v):
    p=np.array([v[0],v[1],v[2],0.0]); r=qmul(qmul(q,p),qconj(q)); return r[:3]
def qaxis(axis,deg):
    a=np.asarray(axis,float); a=a/np.linalg.norm(a); h=np.radians(deg)/2
    return np.array([*(a*np.sin(h)),np.cos(h)])
def qeuler(x=0,y=0,z=0):  # orden Unity ZXY: q = qy*qx*qz
    return qmul(qmul(qaxis([0,1,0],y),qaxis([1,0,0],x)),qaxis([0,0,1],z))
def qnorm(q): return q/np.linalg.norm(q)
def qslerp(a,b,t):
    a=np.asarray(a);b=np.asarray(b);d=np.dot(a,b)
    if d<0: b=-b; d=-d
    if d>0.9995: return qnorm(a+(b-a)*t)
    th=np.arccos(d); return (np.sin((1-t)*th)*a+np.sin(t*th)*b)/np.sin(th)
def qfromto(u,v):
    u=np.asarray(u,float);v=np.asarray(v,float)
    u=u/np.linalg.norm(u); v=v/np.linalg.norm(v); d=np.dot(u,v)
    if d>0.999999: return np.array([0,0,0,1.0])
    if d<-0.999999:
        ax=np.cross(u,[1,0,0]);
        if np.linalg.norm(ax)<1e-6: ax=np.cross(u,[0,1,0])
        return qaxis(ax,180)
    ax=np.cross(u,v); q=np.array([*ax,1+d]); return qnorm(q)

# ---------- prefab ----------
def split_docs(txt):
    parts=re.split(r'^--- !u!(\d+) &(-?\d+)(?: stripped)?\n',txt,flags=re.M)
    head=parts[0]; docs=[]
    for i in range(1,len(parts),3): docs.append((int(parts[i]),parts[i+1],parts[i+2]))
    return head,docs

class Skeleton:
    def __init__(self,prefab_path):
        txt=open(prefab_path,encoding='utf-8').read()
        _,docs=split_docs(txt)
        go={};tr={}
        for cls,fid,body in docs:
            if cls==1: go[fid]=re.search(r'm_Name: (.*)',body).group(1).strip()
            if cls==4:
                g=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',body).group(1)
                f=re.search(r'm_Father: \{fileID: (-?\d+)\}',body).group(1)
                p=[float(x) for x in re.search(r'm_LocalPosition: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',body).groups()]
                r=[float(x) for x in re.search(r'm_LocalRotation: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',body).groups()]
                tr[fid]=(g,f,np.array(p),np.array(r))
        self.name={}; self.parent={}; self.lpos={}; self.lrot={}; self.path={}
        byfid={}
        for fid,(g,f,p,r) in tr.items(): byfid[fid]=go[g]
        root=[fid for fid,(g,f,p,r) in tr.items() if f=='0'][0]
        self.root=byfid[root]
        for fid,(g,f,p,r) in tr.items():
            n=byfid[fid]; self.lpos[n]=p; self.lrot[n]=r
            self.parent[n]=byfid[f] if f!='0' else None
        def path(n):
            if self.parent[n] is None: return ''
            pp=path(self.parent[n]); return (pp+'/'+n) if pp else n
        for n in self.lpos: self.path[n]=path(n)
        self.bypath={v:k for k,v in self.path.items()}
        self.order=sorted(self.lpos,key=lambda n:self.path[n].count('/') if n!=self.root else -1)
    def fk(self,lrot=None,lpos=None):
        lrot=lrot or {}; lpos=lpos or {}
        W={};P={}
        for n in self.order:
            r=lrot.get(n,self.lrot[n]); p=lpos.get(n,self.lpos[n]); par=self.parent[n]
            if par is None: W[n]=r.copy(); P[n]=p.copy()
            else:
                W[n]=qmul(W[par],r); P[n]=P[par]+qrot(W[par],p)
        return P,W

# ---------- anim ----------
FLOAT_ATTRS=['apoyoL','apoyoR','articulaciones','estela','ojos','piston','presion','seguros']
class Clip:
    def __init__(self,name=None):
        self.name=name; self.rot={}; self.pos={}; self.flt={}; self.length=0; self.loop=False
        self.script_guid='b1a2569bb9bf2a647d9ca1fdb8457439'
    @staticmethod
    def load(path):
        txt=open(path,encoding='utf-8').read(); c=Clip(re.search(r'm_Name: (.*)',txt).group(1).strip())
        def section(name,nxt):
            a=txt.index('  %s:'%name); b=txt.index('  %s:'%nxt,a); return txt[a:b]
        def curves(sec,vec):
            out={}
            for blk in re.split(r'\n  - (?=curve:|serializedVersion: 2\n    curve:)',sec)[1:]:
                path=re.search(r'\n    path: ?(.*)',blk).group(1).strip()
                attr=re.search(r'\n    attribute: (.*)',blk); attr=attr.group(1).strip() if attr else None
                times=[float(x) for x in re.findall(r'\n        time: (\S+)',blk)]
                if vec==4: vals=[[float(v) for v in m] for m in re.findall(r'\n        value: \{x: ([^,]+), y: ([^,]+), z: ([^,]+), w: ([^}]+)\}',blk)]
                elif vec==3: vals=[[float(v) for v in m] for m in re.findall(r'\n        value: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',blk)]
                else: vals=[float(v) for v in re.findall(r'\n        value: (\S+)',blk)]
                out[attr if vec==1 else path]=(np.array(times),np.array(vals))
            return out
        c.rot=curves(section('m_RotationCurves','m_CompressedRotationCurves'),4)
        c.pos=curves(section('m_PositionCurves','m_ScaleCurves'),3)
        c.flt=curves(section('m_FloatCurves','m_PPtrCurves'),1)
        c.length=float(re.search(r'm_StopTime: (\S+)',txt).group(1))
        c.loop=re.search(r'm_LoopTime: (\d)',txt).group(1)=='1'
        return c
    def sample(self,t):
        """devuelve (rot por path, pos por path, floats)"""
        def at(tv,t):
            times,vals=tv
            if len(times)==1 or t<=times[0]: return vals[0]
            if t>=times[-1]: return vals[-1]
            i=np.searchsorted(times,t); a=(t-times[i-1])/(times[i]-times[i-1])
            return vals[i-1],vals[i],a
        R={};Pp={};F={}
        for p,tv in self.rot.items():
            v=at(tv,t); R[p]=qslerp(*v) if isinstance(v,tuple) else v
        for p,tv in self.pos.items():
            v=at(tv,t); Pp[p]=(v[0]*(1-v[2])+v[1]*v[2]) if isinstance(v,tuple) else v
        for p,tv in self.flt.items():
            v=at(tv,t); F[p]=(v[0]*(1-v[2])+v[1]*v[2]) if isinstance(v,tuple) else v
        return R,Pp,F

def fmt(v):
    if isinstance(v,float) or isinstance(v,np.floating):
        v=float(v)
        if v==0: return '0'
        s=repr(round(v,7))
        if 'e' in s: s=('%.7E'%v).replace('E-0','E-').replace('E+0','E+')
        return s
    return str(v)

def write_clip(c,path):
    """Escribe clip muestreado (listas por path de tiempos/valores). Tangentes lineales."""
    L=[]
    w=L.append
    w('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!74 &7400000\nAnimationClip:\n  serializedVersion: 7\n')
    w('  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n')
    w('  m_Name: %s\n  m_Legacy: 0\n  m_Compressed: 0\n  m_UseHighQualityCurve: 1\n'%c.name)
    def keys(times,vals,kind):
        out=[]
        n=len(times)
        for i in range(n):
            if n==1: ins=outs=np.zeros_like(np.asarray(vals[0],float))
            else:
                j0=max(i-1,0); j1=min(i+1,n-1)
                ins=(np.asarray(vals[i],float)-np.asarray(vals[j0],float))/max(times[i]-times[j0],1e-6) if i>0 else np.zeros_like(np.asarray(vals[i],float))
                outs=(np.asarray(vals[j1],float)-np.asarray(vals[i],float))/max(times[j1]-times[i],1e-6) if i<n-1 else np.zeros_like(np.asarray(vals[i],float))
            if kind==4:
                V=lambda a:'{x: %s, y: %s, z: %s, w: %s}'%tuple(fmt(x) for x in a)
                W='{x: 0.33333334, y: 0.33333334, z: 0.33333334, w: 0.33333334}'
            elif kind==3:
                V=lambda a:'{x: %s, y: %s, z: %s}'%tuple(fmt(x) for x in a)
                W='{x: 0.33333334, y: 0.33333334, z: 0.33333334}'
            else:
                V=lambda a:fmt(float(a)); W='0.33333334'
            out.append('      - serializedVersion: 3\n        time: %s\n        value: %s\n        inSlope: %s\n        outSlope: %s\n        tangentMode: 0\n        weightedMode: 0\n        inWeight: %s\n        outWeight: %s\n'%(fmt(times[i]),V(vals[i]),V(ins),V(outs),W,W))
        return ''.join(out)
    w('  m_RotationCurves:\n' if c.rot else '  m_RotationCurves: []\n')
    for p,(t,v) in c.rot.items():
        w('  - curve:\n      serializedVersion: 2\n      m_Curve:\n'+keys(t,v,4)+'      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n    path: %s\n'%p)
    w('  m_CompressedRotationCurves: []\n  m_EulerCurves: []\n')
    w('  m_PositionCurves:\n' if c.pos else '  m_PositionCurves: []\n')
    for p,(t,v) in c.pos.items():
        w('  - curve:\n      serializedVersion: 2\n      m_Curve:\n'+keys(t,v,3)+'      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n    path: %s\n'%p)
    w('  m_ScaleCurves: []\n')
    w('  m_FloatCurves:\n' if c.flt else '  m_FloatCurves: []\n')
    for a,(t,v) in c.flt.items():
        w('  - serializedVersion: 2\n    curve:\n      serializedVersion: 2\n      m_Curve:\n'+keys(t,v,1).replace('\n      ','\n      ')+'      m_PreInfinity: 2\n      m_PostInfinity: 2\n      m_RotationOrder: 4\n    attribute: %s\n    path: \n    classID: 114\n    script: {fileID: 11500000, guid: %s, type: 3}\n    flags: 0\n'%(a,c.script_guid))
    w('  m_PPtrCurves: []\n  m_SampleRate: 60\n  m_WrapMode: 0\n  m_Bounds:\n    m_Center: {x: 0, y: 0, z: 0}\n    m_Extent: {x: 0, y: 0, z: 0}\n')
    w('  m_ClipBindingConstant:\n    genericBindings:\n')
    def B(path,attr,typ,script='{fileID: 0}'):
        return '    - serializedVersion: 2\n      path: %d\n      attribute: %d\n      script: %s\n      typeID: %d\n      customType: 0\n      isPPtrCurve: 0\n      isIntCurve: 0\n      isSerializeReferenceCurve: 0\n'%(path,attr,script,typ)
    for p in c.pos: w(B(zlib.crc32(p.encode()),1,4))
    for p in c.rot: w(B(zlib.crc32(p.encode()),2,4))
    for a in c.flt: w(B(0,zlib.crc32(a.encode()),114,'{fileID: 11500000, guid: %s, type: 3}'%c.script_guid))
    w('    pptrCurveMapping: []\n')
    w('  m_AnimationClipSettings:\n    serializedVersion: 2\n    m_AdditiveReferencePoseClip: {fileID: 0}\n    m_AdditiveReferencePoseTime: 0\n    m_StartTime: 0\n    m_StopTime: %s\n    m_OrientationOffsetY: 0\n    m_Level: 0\n    m_CycleOffset: 0\n    m_HasAdditiveReferencePose: 0\n    m_LoopTime: %d\n    m_LoopBlend: 0\n    m_LoopBlendOrientation: 0\n    m_LoopBlendPositionY: 0\n    m_LoopBlendPositionXZ: 0\n    m_KeepOriginalOrientation: 0\n    m_KeepOriginalPositionY: 1\n    m_KeepOriginalPositionXZ: 0\n    m_HeightFromFeet: 0\n    m_Mirror: 0\n'%(fmt(c.length),1 if c.loop else 0))
    w('  m_EditorCurves: []\n  m_EulerEditorCurves: []\n  m_HasGenericRootTransform: 0\n  m_HasMotionFloatCurves: 0\n  m_Events: []\n')
    open(path,'w',encoding='utf-8',newline='\n').write(''.join(L))

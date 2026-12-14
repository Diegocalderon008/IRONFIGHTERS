import sys,re; sys.path.insert(0,'/home/claude/tools')
from posekit import *
def zonas(robot):
    txt=open(A+f'MonoBehaviour/{robot}.asset').read()
    sec=txt[txt.index('  zonas:'):txt.index('  prefijoSonido')]
    out=[]
    for blk in sec.split('  - hueso: ')[1:]:
        h=blk.split('\n')[0].strip()
        v=lambda k: np.array([float(x) for x in re.search(k+r': \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}',blk).groups()])
        out.append(dict(hueso=h,desde=v('desde'),hasta=v('hasta'),radio=float(re.search(r'radio: (\S+)',blk).group(1)),rol=int(re.search(r'rol: (\d)',blk).group(1)),pieza=re.search(r'pieza: (.*)',blk).group(1)))
    return out
ZON={r:zonas(r) for r in ['Remache','Vertice']}
BASES={}
def base(r):
    if r not in BASES: BASES[r]=Base(r)
    return BASES[r]
def defender_capsules(robot,dist):
    b=base(robot); P,W=b.gP,b.gW
    caps=[]
    for z in ZON[robot]:
        # defensor en (0,0,dist) mirando a -Z (yaw 180)
        q180=qaxis([0,1,0],180)
        a=P[z['hueso']]+qrot(W[z['hueso']],z['desde']); c=P[z['hueso']]+qrot(W[z['hueso']],z['hasta'])
        a=qrot(q180,a)+[0,0,dist]; c=qrot(q180,c)+[0,0,dist]
        caps.append((a,c,z['radio'],z['rol'],z['pieza']))
    return caps
def segdist(p,a,c):
    ac=c-a; t=0 if np.dot(ac,ac)<1e-9 else np.clip(np.dot(p-a,ac)/np.dot(ac,ac),0,1)
    return np.linalg.norm(p-(a+ac*t))
def hit_points(clip,bdef,move):
    """puntos del hitbox (espacio raíz) durante el activo, con avance de raíz"""
    sk=bdef.sk; out=[]
    ant,act=move['anticipacion'],move['activo']
    for i,t in enumerate(clip.times):
        if t< ant-1e-6 or t> ant+act+1e-6: continue
        lrot,lpos=clip.frames[i]; P,W=sk.fk(lrot,lpos)
        hp=P[move['hueso']]+qrot(W[move['hueso']],move['offset'])
        x=np.clip(t/(ant+act),0,1)
        if move.get('tipo',0)==2:
            s0=ant*0.75; adv=move['avance']*np.clip((t-s0)/max(ant+act-s0,0.01),0,1)
        else: adv=move['avance']*(x*x*(3-2*x))
        out.append(hp+np.array([0,0,adv]))
    return out
def reach(clip,bdef,move,rival,kick=False):
    pts=hit_points(clip,bdef,move); best=0
    for d in np.arange(0.9,4.5,0.01):
        ok=False
        for (a,c,r,rol,pz) in defender_capsules(rival,d):
            if rol==1: continue
            if rol==2 and not kick: continue
            if any(segdist(p,a,c)<=r+move['radio'] for p in pts): ok=True;break
        if ok: best=d
    return round(best,2)

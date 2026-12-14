"""Motor de poses para IRON FIGHTERS: poses clave -> IK -> clip de 60 Hz.

Espacio raíz: +Z hacia el rival, +Y arriba, +X derecha del robot.
Una pose se describe como desviaciones sobre la guardia del robot base:
  pelvis: (dx,dy,dz, yaw,pitch,roll)    desplazamiento y giro de cadera (grados, ejes del mundo)
  spine:  (yaw,pitch,roll)              torsión/inclinación repartida cintura 40% / torso 60%
  head:   (yaw,pitch,roll)              cabeza (además compensa por defecto el giro del tronco)
  hL/hR:  (x,y,z) objetivo de la mano en espacio raíz, o None = guardia (sigue al tronco)
  eL/eR:  dirección del codo (polo), opcional
  fL/fR:  (x,y,z) objetivo del pie (tobillo), o None = plantado en su sitio de guardia
  kL/kR:  dirección de la rodilla (polo), opcional
  ftL/ftR:(yaw,pitch,roll) giro del pie respecto a plano
  shL/shR:(yaw,pitch,roll) hombro
  sig:    dict de señales PoseSignals (apoyoL, apoyoR, articulaciones, estela, ojos)
"""
import sys
sys.path.insert(0, '/home/claude/tools')
import numpy as np
from unityio import *

A = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/'

ARM = {'L': ('Brazo.L', 'Antebrazo.L', 'Mano.L'), 'R': ('Brazo.R', 'Antebrazo.R', 'Mano.R')}
LEG = {'L': ('Muslo.L', 'Pierna.L', 'Pie.L'), 'R': ('Muslo.R', 'Pierna.R', 'Pie.R')}
SIGNALS = ['apoyoL', 'apoyoR', 'articulaciones', 'estela', 'ojos', 'seguros']


def ease(kind, a):
    a = float(np.clip(a, 0, 1))
    if kind == 'lin':
        return a
    if kind == 'in':      # acelera: golpes
        return a * a * a
    if kind == 'in2':
        return a * a
    if kind == 'out':     # frena: recuperación
        return 1 - (1 - a) ** 3
    if kind == 'out2':
        return 1 - (1 - a) ** 2
    if kind == 'hold':
        return 0.0
    if kind == 'snap':
        return 1.0 if a > 0 else 0.0
    return a * a * (3 - 2 * a)   # 'io'


class Base:
    """Esqueleto y guardia del robot base (Remache o Vertice)."""

    def __init__(self, robot):
        self.robot = robot
        self.sk = Skeleton(A + f'GameObject/{robot}.prefab')
        self.guard_clip = Clip.load(A + f'AnimationClip/{robot}_Guardia.anim')
        R, Pp, F = self.guard_clip.sample(0)
        self.g_lrot = {n: self.sk.lrot[n] for n in self.sk.lrot}
        self.g_lpos = {n: self.sk.lpos[n] for n in self.sk.lpos}
        for p, q in R.items():
            if p in self.sk.bypath:
                self.g_lrot[self.sk.bypath[p]] = qnorm(np.array(q))
        for p, v in Pp.items():
            if p in self.sk.bypath:
                self.g_lpos[self.sk.bypath[p]] = np.array(v)
        self.anim_paths = list(R.keys())
        self.pos_paths = list(Pp.keys())
        self.gP, self.gW = self.sk.fk(self.g_lrot, self.g_lpos)
        self.guard_sig = {k: float(v) for k, v in F.items()}
        # longitud de cadena del brazo y pierna
        self.reach_arm = {}
        for s, (a, b, c) in ARM.items():
            self.reach_arm[s] = np.linalg.norm(self.gP[b] - self.gP[a]) + np.linalg.norm(self.gP[c] - self.gP[b])

    def clip(self, name):
        return Clip.load(A + f'AnimationClip/{self.robot}_{name}.anim')


def world_delta(q_world_bone, delta):
    return qmul(delta, q_world_bone)


def solve_two_bone(sk, lrot, lpos, a, b, c, target, pole=None, eps=1e-4):
    P, W = sk.fk(lrot, lpos)
    pa, pb, pc = P[a], P[b], P[c]
    t = np.asarray(target, float)
    lab = np.linalg.norm(pb - pa)
    lcb = np.linalg.norm(pc - pb)
    lat = np.clip(np.linalg.norm(t - pa), eps, lab + lcb - eps)

    def ang(u, v):
        u = u / max(np.linalg.norm(u), 1e-9)
        v = v / max(np.linalg.norm(v), 1e-9)
        return np.arccos(np.clip(np.dot(u, v), -1, 1))
    ac_ab_0 = ang(pc - pa, pb - pa)
    ba_bc_0 = ang(pa - pb, pc - pb)
    ac_at_0 = ang(pc - pa, t - pa)
    ac_ab_1 = np.arccos(np.clip((lcb * lcb - lab * lab - lat * lat) / (-2 * lab * lat), -1, 1))
    ba_bc_1 = np.arccos(np.clip((lat * lat - lab * lab - lcb * lcb) / (-2 * lab * lcb), -1, 1))
    axis0 = np.cross(pc - pa, pb - pa)
    if np.linalg.norm(axis0) < 1e-6:
        axis0 = np.cross(pc - pa, [1, 0, 0])
    axis0 /= np.linalg.norm(axis0)
    a_gr = W[a]
    b_gr = W[b]
    r0 = qaxis(qrot(qconj(a_gr), axis0), np.degrees(ac_ab_1 - ac_ab_0))
    r1 = qaxis(qrot(qconj(b_gr), axis0), np.degrees(ba_bc_1 - ba_bc_0))
    lrot[a] = qnorm(qmul(lrot[a], r0))
    lrot[b] = qnorm(qmul(lrot[b], r1))
    # gira la cadena entera desde 'a' para llevar el efector al objetivo
    P2, W2 = sk.fk(lrot, lpos)
    qw = qfromto(P2[c] - P2[a], t - P2[a])
    par = sk.parent[a]
    lrot[a] = qnorm(qmul(qconj(W2[par]), qmul(qw, W2[a])))
    if pole is not None:
        P3, W3 = sk.fk(lrot, lpos)
        axis = t - P3[a]
        axis /= np.linalg.norm(axis)
        vb = P3[b] - P3[a]
        vb -= axis * np.dot(vb, axis)
        vp = np.asarray(pole, float)
        vp = vp - axis * np.dot(vp, axis)
        if np.linalg.norm(vb) > 1e-5 and np.linalg.norm(vp) > 1e-5:
            vb /= np.linalg.norm(vb)
            vp /= np.linalg.norm(vp)
            angle = np.degrees(np.arctan2(np.dot(np.cross(vb, vp), axis), np.dot(vb, vp)))
            qw = qaxis(axis, angle)
            par = sk.parent[a]
            lrot[a] = qnorm(qmul(qconj(W3[par]), qmul(qw, W3[a])))
    return lrot


def apply_world_rot(sk, lrot, lpos, bone, eul):
    if eul is None or not any(abs(x) > 1e-6 for x in eul):
        return
    P, W = sk.fk(lrot, lpos)
    q = qmul(qmul(qaxis([0, 1, 0], eul[0]), qaxis([1, 0, 0], eul[1])), qaxis([0, 0, 1], eul[2]))
    par = sk.parent[bone]
    lrot[bone] = qnorm(qmul(qconj(W[par]), qmul(q, W[bone])))


def set_world_rot(sk, lrot, lpos, bone, qw):
    P, W = sk.fk(lrot, lpos)
    par = sk.parent[bone]
    lrot[bone] = qnorm(qmul(qconj(W[par]), qw))


DEFAULT = dict(pelvis=(0, 0, 0, 0, 0, 0), spine=(0, 0, 0), head=None, hL=None, hR=None, eL=None, eR=None,
               fL=None, fR=None, kL=None, kR=None, ftL=(0, 0, 0), ftR=(0, 0, 0), shL=(0, 0, 0), shR=(0, 0, 0),
               sig={}, dhL=(0, 0, 0), dhR=(0, 0, 0), handL=(0, 0, 0), handR=(0, 0, 0), extra={})


def full(p):
    d = dict(DEFAULT)
    d.update(p or {})
    return d


def lerp_pose(p0, p1, a):
    out = {}
    for k in DEFAULT:
        v0, v1 = p0[k], p1[k]
        if k in ('sig', 'extra'):
            keys = set(v0) | set(v1)
            out[k] = {}
            for s in keys:
                x0 = v0.get(s)
                x1 = v1.get(s)
                if x0 is None:
                    x0 = x1
                if x1 is None:
                    x1 = x0
                if isinstance(x0, tuple):
                    out[k][s] = tuple(np.array(x0) * (1 - a) + np.array(x1) * a)
                else:
                    out[k][s] = x0 * (1 - a) + x1 * a
            continue
        if v0 is None and v1 is None:
            out[k] = None
            continue
        out[k] = ('mix', v0, v1, a) if (v0 is None or v1 is None) else tuple(np.array(v0, float) * (1 - a) + np.array(v1, float) * a)
    return out


class Builder:
    """Construye un clip a partir de poses clave."""

    def __init__(self, base, style=None):
        self.b = base
        self.style = style or {}

    def guard_targets(self, lrot, lpos):
        """posiciones de manos de guardia arrastradas por el tronco actual"""
        P, W = self.b.sk.fk(lrot, lpos)
        out = {}
        for s in 'LR':
            a, bb, c = ARM[s]
            # mano de guardia expresada en el marco del torso
            gT = self.b.gW['Torso']
            loc = qrot(qconj(gT), self.b.gP[c] - self.b.gP['Torso'])
            out[s] = P['Torso'] + qrot(W['Torso'], loc)
        return out

    def solve(self, pose):
        sk = self.b.sk
        lrot = dict(self.b.g_lrot)
        lpos = dict(self.b.g_lpos)
        # estilo de robot: desviación constante de postura
        st = self.style
        pz = np.array(pose['pelvis'], float) + np.array(st.get('pelvis', (0, 0, 0, 0, 0, 0)), float)
        lpos['Pelvis'] = self.b.g_lpos['Pelvis'] + pz[:3]
        apply_world_rot(sk, lrot, lpos, 'Pelvis', pz[3:])
        sp = np.array(pose['spine'], float) + np.array(st.get('spine', (0, 0, 0)), float)
        apply_world_rot(sk, lrot, lpos, 'Cintura', sp * 0.4)
        apply_world_rot(sk, lrot, lpos, 'Torso', sp * 0.6)
        for s in 'LR':
            sh = np.array(pose['sh' + s], float) + np.array(st.get('sh' + s, (0, 0, 0)), float)
            apply_world_rot(sk, lrot, lpos, 'Hombro.' + s, sh)
        # manos
        gt = self.guard_targets(lrot, lpos)
        for s in 'LR':
            h = pose['h' + s]
            gtarget = gt[s] + np.array(st.get('h' + s, (0, 0, 0)), float)
            if h is None:
                tgt = gtarget
            elif isinstance(h, tuple) and len(h) == 4 and h[0] == 'mix':
                _, v0, v1, a = h
                t0 = gtarget if v0 is None else np.array(v0, float)
                t1 = gtarget if v1 is None else np.array(v1, float)
                tgt = t0 * (1 - a) + t1 * a
            else:
                tgt = np.array(h, float)
            tgt = tgt + np.array(pose['dh' + s], float)
            e = pose['e' + s]
            if isinstance(e, tuple) and len(e) == 4 and e[0] == 'mix':
                e = e[2] if e[1] is None else e[1]
            a, bb, c = ARM[s]
            solve_two_bone(sk, lrot, lpos, a, bb, c, tgt, pole=e)
            apply_world_rot(sk, lrot, lpos, c, pose['hand' + s])
        # piernas: pies plantados salvo objetivo
        for s in 'LR':
            a, bb, c = LEG[s]
            f = pose['f' + s]
            gfoot = self.b.gP[c] + np.array(st.get('f' + s, (0, 0, 0)), float)
            if f is None:
                tgt = gfoot
            elif isinstance(f, tuple) and len(f) == 4 and f[0] == 'mix':
                _, v0, v1, al = f
                t0 = gfoot if v0 is None else np.array(v0, float)
                t1 = gfoot if v1 is None else np.array(v1, float)
                tgt = t0 * (1 - al) + t1 * al
            else:
                tgt = np.array(f, float)
            k = pose['k' + s]
            if isinstance(k, tuple) and len(k) == 4 and k[0] == 'mix':
                k = k[2] if k[1] is None else k[1]
            if k is None:
                # rodilla hacia delante y algo hacia fuera, como en guardia
                k = self.b.gP[bb] - (self.b.gP[a] + self.b.gP[c]) / 2
            solve_two_bone(sk, lrot, lpos, a, bb, c, tgt, pole=k)
            # pie plano como en guardia + giro opcional
            qf = self.b.gW[c]
            ft = pose['ft' + s]
            qf = qmul(qmul(qmul(qaxis([0, 1, 0], ft[0]), qaxis([1, 0, 0], ft[1])), qaxis([0, 0, 1], ft[2])), qf)
            set_world_rot(sk, lrot, lpos, c, qf)
        # cabeza: compensa el giro del tronco para mirar al rival
        hd = pose['head']
        P, W = sk.fk(lrot, lpos)
        if hd is None or (isinstance(hd, tuple) and len(hd) == 4 and hd[0] == 'mix'):
            hd = (0, 0, 0)
        hd = np.array(hd, float) + np.array(st.get('head', (0, 0, 0)), float)
        # recupera la orientación de guardia de la cabeza y aplica desviación
        qh = qmul(qmul(qmul(qaxis([0, 1, 0], hd[0]), qaxis([1, 0, 0], hd[1])), qaxis([0, 0, 1], hd[2])), self.b.gW['Cabeza'])
        # mezcla: 70% mirada fija al rival, 30% arrastre del tronco
        qtrunk = qmul(W['Cuello'], self.b.g_lrot['Cabeza'])
        set_world_rot(sk, lrot, lpos, 'Cabeza', qslerp(qh, qtrunk, 0.3))
        return lrot, lpos

    def bake(self, name, keys, loop=False, fps=60, extra_pos=None):
        """keys: lista de (t, pose_dict, ease_hacia_esta_clave)"""
        keys = [(t, full(p), e) for (t, p, e) in keys]
        T = keys[-1][0]
        n = int(round(T * fps)) + 1
        times = np.linspace(0, T, n)
        sk = self.b.sk
        rot = {p: [] for p in self.b.anim_paths}
        pos = {p: [] for p in self.b.pos_paths}
        sig = {s: [] for s in SIGNALS}
        frames = []
        for t in times:
            i = 1
            while i < len(keys) - 1 and keys[i][0] < t - 1e-9:
                i += 1
            t0, p0, _ = keys[i - 1]
            t1, p1, e = keys[i]
            a = 0 if t1 <= t0 else (t - t0) / (t1 - t0)
            pose = lerp_pose(p0, p1, ease(e, a))
            lrot, lpos = self.solve(pose)
            frames.append((lrot, lpos))
            for p in rot:
                rot[p].append(lrot[sk.bypath[p]])
            for p in pos:
                pos[p].append(lpos[sk.bypath[p]])
            for s in SIGNALS:
                d = self.b.guard_sig.get(s, 1.0 if s in ('apoyoL', 'apoyoR', 'ojos') else 0.0)
                sig[s].append(pose['sig'].get(s, d))
        # continuidad de signo de cuaterniones
        for p in rot:
            arr = rot[p]
            for j in range(1, len(arr)):
                if np.dot(arr[j], arr[j - 1]) < 0:
                    arr[j] = -arr[j]
        c = Clip(f'{self.style.get("prefix", "X")}_{name}')
        c.rot = {p: (times, np.array(v)) for p, v in rot.items()}
        c.pos = {p: (times, np.array(v)) for p, v in pos.items()}
        c.flt = {s: (times, np.array(v)) for s, v in sig.items()}
        if extra_pos:
            for p, (tt, vv) in extra_pos.items():
                c.pos[p] = (tt, vv)
        c.length = float(T)
        c.loop = loop
        c.frames = frames
        c.times = times
        return c


def restyle_clip(base, src_name, prefix, style, speed=1.0):
    """Copia un clip base aplicando la postura del robot (torsión, inclinación, hombros) y velocidad."""
    sk = base.sk
    src = base.clip(src_name)
    T = src.length / speed
    n = max(2, int(round(T * 60)) + 1)
    times = np.linspace(0, T, n)
    rot = {p: [] for p in src.rot}
    pos = {p: [] for p in src.pos}
    flt = {a: [] for a in src.flt}
    for t in times:
        R, Pp, F = src.sample(t * speed)
        lrot = dict(base.g_lrot)
        lpos = dict(base.g_lpos)
        for p, q in R.items():
            lrot[sk.bypath[p]] = qnorm(np.array(q))
        for p, v in Pp.items():
            lpos[sk.bypath[p]] = np.array(v)
        if style:
            pz = np.array(style.get('pelvis', (0, 0, 0, 0, 0, 0)), float)
            lpos['Pelvis'] = lpos['Pelvis'] + pz[:3] * style.get('loco_k', 1.0)
            sp = np.array(style.get('spine', (0, 0, 0)), float)
            apply_world_rot(sk, lrot, lpos, 'Cintura', sp * 0.4)
            apply_world_rot(sk, lrot, lpos, 'Torso', sp * 0.6)
            for s in 'LR':
                apply_world_rot(sk, lrot, lpos, 'Hombro.' + s, style.get('sh' + s, (0, 0, 0)))
            if any(abs(x) > 0 for x in pz[:3]):
                # vuelve a plantar los pies donde estaban en el clip original
                P0, W0 = sk.fk({sk.bypath[p]: qnorm(np.array(q)) for p, q in R.items()} | {k: v for k, v in base.g_lrot.items() if k not in [sk.bypath[p] for p in R]},
                               {sk.bypath[p]: np.array(v) for p, v in Pp.items()} | {k: v for k, v in base.g_lpos.items() if k not in [sk.bypath[p] for p in Pp]})
                for s in 'LR':
                    a, b, c = LEG[s]
                    qf = W0[c]
                    solve_two_bone(sk, lrot, lpos, a, b, c, P0[c], pole=P0[b] - (P0[a] + P0[c]) / 2)
                    set_world_rot(sk, lrot, lpos, c, qf)
        for p in rot:
            rot[p].append(lrot[sk.bypath[p]])
        for p in pos:
            pos[p].append(lpos[sk.bypath[p]])
        for a in flt:
            flt[a].append(F[a])
    for p in rot:
        arr = rot[p]
        for j in range(1, len(arr)):
            if np.dot(arr[j], arr[j - 1]) < 0:
                arr[j] = -arr[j]
    c = Clip(f'{prefix}_{src_name}')
    c.rot = {p: (times, np.array(v)) for p, v in rot.items()}
    c.pos = {p: (times, np.array(v)) for p, v in pos.items()}
    c.flt = {a: (times, np.array(v)) for a, v in flt.items()}
    c.length = float(T)
    c.loop = src.loop
    return c

"""Genera todos los clips de animación de la expansión."""
import sys
import os
import pickle
sys.path.insert(0, '/home/claude/tools')
from posekit import *
from calib import calibrate, measure, move_offset, scaled_keys
from reach import base, reach
import robots
import moves
import supers
from robots import whiff_keys

OUT = '/home/claude/build/anims'
os.makedirs(OUT, exist_ok=True)

KEEP = ['Arranque', 'Avance', 'AvanceDer', 'AvanceIzq', 'Bloqueo', 'BloqueoImpacto', 'Derribo', 'Esquiva', 'EsquivaAtras',
        'EsquivaIzq', 'Frenado', 'GiroDer', 'GiroIzq', 'Guardia', 'ImpactoAlto', 'ImpactoAltoDer', 'ImpactoAltoIzq',
        'ImpactoCuerpo', 'ImpactoFuerte', 'ImpactoPierna', 'Intro', 'KO', 'LateralDer', 'LateralIzq', 'Levantada',
        'LevantadaEspalda', 'Retroceso', 'RetrocesoDer', 'RetrocesoIzq', 'Rotura', 'Recibe_Fundicion', 'Recibe_Vectorial']


def rot_y(yaw, v):
    return qrot(qaxis([0, 1, 0], yaw), v)


def sample_track(keys, t):
    if t <= keys[0]['t']:
        return np.array(keys[0]['pos'], float), keys[0]['yaw']
    for i in range(1, len(keys)):
        if t <= keys[i]['t']:
            a, b = keys[i - 1], keys[i]
            u = (t - a['t']) / max(b['t'] - a['t'], 1e-6)
            if b['suave']:
                u = u * u * (3 - 2 * u)
            pa = np.array(a['pos'], float) * (1 - u) + np.array(b['pos'], float) * u
            d = ((b['yaw'] - a['yaw'] + 180) % 360) - 180
            return pa, a['yaw'] + d * u
    return np.array(keys[-1]['pos'], float), keys[-1]['yaw']


def resolve_vt(S, keys):
    out = []
    for (t, p, e) in keys:
        q = dict(p)
        pa, ya = sample_track(S['pistaAtacante'], t)
        pv, yv = sample_track(S['pistaVictima'], t)
        for k in ('hL', 'hR', 'fL', 'fR'):
            v = q.get(k)
            if isinstance(v, tuple) and v and v[0] == 'vt':
                h, sep = v[1], v[2]
                lat = v[3] if len(v) > 3 else 0.0
                d = pa - pv
                d[1] = 0
                d /= max(np.linalg.norm(d), 1e-6)
                w = pv + d * sep + np.array([0, h, 0])
                loc = rot_y(-ya, w - pa)
                loc[0] += lat
                q[k] = tuple(loc)
        out.append((t, q, e))
    return out


def blend_frames_to(c, base_obj, target_clip, t0):
    """Lleva los últimos fotogramas del clip hacia el primer fotograma de target_clip."""
    R, Pp, F = target_clip.sample(0)

    def slerp_fixed(qa, qb, u):
        # sin cambio de hemisferio por clave: el signo de qb se fija una vez al iniciar la mezcla (corrección QA BUG-06)
        d = float(np.clip(np.dot(qa, qb), -1.0, 1.0))
        if abs(d) > 0.9995:
            return qnorm(qa + (qb - qa) * u)
        th = np.arccos(d)
        return (np.sin((1 - u) * th) * qa + np.sin(u * th) * qb) / np.sin(th)
    for p, (times, vals) in list(c.rot.items()):
        tq = np.array(R.get(p, vals[-1]))
        i0 = int(np.searchsorted(times, t0))
        if i0 < len(vals) and np.dot(vals[i0], tq) < 0:
            tq = -tq
        nv = vals.copy()
        for i, t in enumerate(times):
            if t >= t0:
                a = min(1.0, (t - t0) / max(times[-1] - t0, 1e-6))
                a = a * a * (3 - 2 * a)
                q = slerp_fixed(vals[i], tq, a)
                nv[i] = q
        for j in range(1, len(nv)):
            if np.dot(nv[j], nv[j - 1]) < 0:
                nv[j] = -nv[j]
        c.rot[p] = (times, nv)
    for p, (times, vals) in list(c.pos.items()):
        tp = np.array(Pp.get(p, vals[-1]))
        nv = vals.copy()
        for i, t in enumerate(times):
            if t >= t0:
                a = min(1.0, (t - t0) / max(times[-1] - t0, 1e-6))
                a = a * a * (3 - 2 * a)
                nv[i] = vals[i] * (1 - a) + tp * a
        c.pos[p] = (times, nv)
    for s, (times, vals) in list(c.flt.items()):
        tv = float(F.get(s, vals[-1]))
        nv = vals.copy()
        for i, t in enumerate(times):
            if t >= t0:
                a = min(1.0, (t - t0) / max(times[-1] - t0, 1e-6))
                nv[i] = vals[i] * (1 - a) + tv * a
        c.flt[s] = (times, nv)


def victim_keys(S, kind):
    """Reacción de la víctima a partir de los impactos y su pista."""
    from robots import P
    imps = S['impactos']
    dur = S['duracion']
    keys = []

    def flinch(i, s=1.0):
        im = imps[i]
        pv, yv = sample_track(S['pistaVictima'], im['t'])
        d = np.array(im['direccion'], float)
        dl = rot_y(-yv, d)
        sp = (dl[0] * 18 * s, 22 * s * dl[2] - 10 * s * dl[1], -14 * s * dl[0])
        hd = (dl[0] * 22 * s, 26 * s * dl[2] - 18 * s * dl[1], 0)
        return P(spine=sp, head=hd, pelvis=(dl[0] * 0.06 * s, -0.05 * s, dl[2] * 0.08 * s, 0, 0, 0),
                 dhL=(-0.12 * s, -0.22 * s, -0.12 * s), dhR=(0.12 * s, -0.22 * s, -0.12 * s), sig=dict(ojos=0.6))
    rem = [i for i, im in enumerate(imps) if im['remate']]
    ri = rem[0] if rem else len(imps) - 1
    tr = imps[ri]['t']
    # instante de aterrizaje: primera clave de la pista con y=0 tras el remate y tras subir
    land = dur
    up = False
    for k in S['pistaVictima']:
        if k['t'] > tr and k['pos'][1] > 0.05:
            up = True
        if up and k['t'] > tr and k['pos'][1] <= 1e-6:
            land = k['t']
            break
    if kind == 'levitate':
        dangle = P(spine=(0, 14, 0), head=(0, 24, 0), pelvis=(0, 0.0, 0, 0, 10, 0),
                   dhL=(-0.05, -0.45, -0.3), dhR=(0.05, -0.45, -0.3), ftL=(0, 40, 0), ftR=(0, 40, 0), sig=dict(ojos=0.4, apoyoL=0.0, apoyoR=0.0))
        curl = P(spine=(0, 30, 0), head=(0, 30, 0), pelvis=(0, 0.04, 0, 0, 16, 0),
                 dhL=(0.05, -0.3, 0.05), dhR=(-0.05, -0.3, 0.05), ftL=(0, 50, 0), ftR=(0, 50, 0), sig=dict(ojos=0.2, apoyoL=0.0, apoyoR=0.0))
        keys = [(0.0, flinch(0), 'io'), (0.08, flinch(0, 1.2), 'out2'), (0.45, dangle, 'io')]
        for i, im in enumerate(imps[1:], start=1):
            if i == ri:
                break
            keys += [(im['t'] - 0.03, dangle, 'io'), (im['t'] + 0.05, curl, 'out2'), (im['t'] + 0.22, dangle, 'io')]
        keys += [(tr - 0.04, dangle, 'io')]
    elif kind == 'frozen':
        stiff = flinch(0, 1.1)
        stiff = dict(stiff)
        stiff['sig'] = dict(ojos=0.0)
        keys = [(0.0, flinch(0), 'io'), (0.12, stiff, 'out2')]
        for i, im in enumerate(imps[1:], start=1):
            if i == ri:
                break
            sh = dict(stiff)
            sh['pelvis'] = tuple(np.array(stiff['pelvis']) + np.array([0.02, 0, 0, 0, 0, 0]))
            keys += [(im['t'] - 0.01, stiff, 'lin'), (im['t'] + 0.03, sh, 'out2'), (im['t'] + 0.08, stiff, 'io')]
        keys += [(tr - 0.02, stiff, 'lin')]
    else:
        keys = [(0.0, flinch(0), 'io'), (0.07, flinch(0, 1.25), 'out2')]
        for i, im in enumerate(imps[1:], start=1):
            if i == ri:
                break
            keys += [(im['t'] - 0.02, flinch(i - 1, 0.35), 'io'), (im['t'] + 0.06, flinch(i, 1.2), 'out2')]
        keys += [(tr - 0.03, flinch(ri - 1, 0.4), 'io')]
    keys += [(tr + 0.05, flinch(ri, 1.5), 'out2'),
             (tr + 0.2, P(spine=(0, -38, 0), head=(0, -30, 0), pelvis=(0, 0.0, -0.08, 0, -22, 0), dhL=(-0.35, 0.15, -0.35), dhR=(0.35, 0.15, -0.35),
                          ftL=(0, 30, 0), ftR=(0, 30, 0), sig=dict(ojos=0.3, apoyoL=0.0, apoyoR=0.0)), 'out2'),
             (max(tr + 0.25, land - 0.05), P(spine=(0, -30, 0), head=(0, -20, 0), pelvis=(0, 0.0, -0.1, 0, -40, 0), dhL=(-0.3, 0.2, -0.3), dhR=(0.3, 0.2, -0.3),
                                         sig=dict(ojos=0.2, apoyoL=0.0, apoyoR=0.0)), 'io'),
             (dur, P(spine=(0, -30, 0), pelvis=(0, 0.0, -0.1, 0, -40, 0), sig=dict(ojos=0.2, apoyoL=0.0, apoyoR=0.0)), 'io')]
    return keys, land


def build_victim(base_obj, prefix, S, kind):
    bd = Builder(base_obj, dict(prefix=prefix))
    keys, land = victim_keys(S, kind)
    keys = sorted(keys, key=lambda k: k[0])
    # elimina claves con tiempos repetidos
    clean = []
    for k in keys:
        if clean and abs(k[0] - clean[-1][0]) < 1e-4:
            clean[-1] = k
        else:
            clean.append(k)
    c = bd.bake('Recibe_' + S['clipbase'], clean)
    lev = base_obj.clip('LevantadaEspalda')
    blend_frames_to(c, base_obj, lev, max(land - 0.18, clean[-1][0] - 0.45))
    return c


def main():
    report = {}
    for R in robots.ROBOTS:
        rid = R['id']
        b = base(R['base'])
        style = dict(R['style'], prefix=R['prefix'])
        bd = Builder(b, style)
        clips = {}
        # 1) clips base con la postura del robot
        for name in KEEP:
            c = restyle_clip(b, name, R['prefix'], R['style'])
            clips[name] = c
        # 2) golpes calibrados
        M = getattr(moves, rid)()
        info = {}
        for slot in ['ligero', 'ligero2', 'pesado', 'patada', 'tecnica']:
            m = M[slot]
            keys, over = M[m['clip']]
            if slot in moves.REACH[rid]:
                s, c, mvp, rv, rr = calibrate(bd, b, m, keys, moves.REACH[rid][slot], m['clip'])
                keys = scaled_keys(keys, s, b)
            else:
                s = 1.0
                c, mvp, rv, rr = measure(bd, b, m, keys, m['clip'])
            clips[m['clip']] = c
            m['offset_final'] = tuple(float(x) for x in mvp['offset'])
            m['alcance_v'] = rv
            m['alcance_r'] = rr
            # alcance frente a cada robot nuevo (mismo esqueleto que su base)
            if over:
                wk = whiff_keys(keys, over)
                cf = bd.bake(m['clipFallo'], wk)
                clips[m['clipFallo']] = cf
            info[slot] = (m['clip'], round(s, 2), rv, rr)
        # 3) superataque
        S = supers.SUPERS[rid]()
        g = S['golpe']
        ci = bd.bake(g['clip'], S['inicio'])
        clips[g['clip']] = ci
        cf = bd.bake(g['clipFallo'], S['fallo'])
        clips[g['clipFallo']] = cf
        mvp = dict(g)
        mvp['offset'] = move_offset(g, ci, b)
        g['offset_final'] = tuple(float(x) for x in mvp['offset'])
        kick = g['hueso'].startswith('Pie')
        # alcance del arranque del súper (incluye desplazamiento de la carrera)
        rv = reach(ci, b, dict(mvp, avance=g['avance'] + g['desplazamiento'][1]), 'Vertice', kick)
        rr = reach(ci, b, dict(mvp, avance=g['avance'] + g['desplazamiento'][1]), 'Remache', kick)
        g['alcance_v'] = rv
        g['alcance_r'] = rr
        info['super'] = (g['clip'], rv, rr)
        seqk = resolve_vt(S, S['seq'])
        cs = bd.bake(S['clipbase'] + '_Secuencia', seqk)
        clips[S['clipbase'] + '_Secuencia'] = cs
        # 4) victoria
        cv = bd.bake('Victoria', supers.victory(rid))
        clips['Victoria'] = cv
        R['_moves'] = M
        R['_super'] = S
        for name, c in clips.items():
            c.name = R['prefix'] + '_' + name
            write_clip(c, f'{OUT}/{c.name}.anim')
        report[rid] = (info, sorted(clips))
        print(rid, info, len(clips), flush=True)
    # 5) clips de víctima de los 6 súper nuevos para los 8 robots
    allr = [('Remache', 'Remache'), ('Vertice', 'Vertice')] + [(R['base'], R['prefix']) for R in robots.ROBOTS]
    for R in robots.ROBOTS:
        S = R['_super']
        for bname, prefix in allr:
            c = build_victim(base(bname), prefix, S, S['victima'])
            c.name = f'{prefix}_Recibe_{S["clipbase"]}'
            write_clip(c, f'{OUT}/{c.name}.anim')
    pickle.dump({R['id']: (R['_moves'], R['_super']) for R in robots.ROBOTS}, open('/home/claude/build/design.pkl', 'wb'))
    print('ok')


if __name__ == '__main__':
    main()

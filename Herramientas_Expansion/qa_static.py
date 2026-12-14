"""Auditoría QA estática de la expansión: modelos, animaciones, combate, súper, audio y coste de render."""
import sys
import os
import re
import glob
import json
import pickle
sys.path.insert(0, '/home/claude/tools')
import numpy as np
from scipy.spatial import cKDTree
from scipy.io import wavfile
from unityio import Skeleton, Clip, qmul, qconj
import models3d
import robots
from gen_unity3d import qm
from gen_anims import sample_track

A = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/'
R = {}


def model_checks():
    out = {}
    for Rb in robots.ROBOTS:
        rid = Rb['id']
        parts = models3d.BUILDERS[rid]()
        tris = verts = degen = nonfinite = badn = inverted = dup = 0
        comps = []
        for key, m in parts.items():
            V, N, F = m.V, m.N, m.F
            tris += len(F)
            verts += len(V)
            nonfinite += int((~np.isfinite(V)).any(1).sum() + (~np.isfinite(N)).any(1).sum())
            a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
            fn = np.cross(b - a, c - a)
            area = np.linalg.norm(fn, axis=1) / 2
            degen += int((area < 1e-10).sum())
            nl = np.linalg.norm(N, axis=1)
            badn += int((np.abs(nl - 1) > 0.02).sum())
            vn = N[F[:, 0]] + N[F[:, 1]] + N[F[:, 2]]
            ok = area > 1e-9
            inverted += int((np.einsum('ij,ij->i', fn[ok], vn[ok]) < 0).sum())
            key_s = np.sort(F, 1)
            dup += len(key_s) - len(np.unique(key_s, axis=0))
            comps.append((key, V))
        # piezas flotantes: distancia de cada pieza (por hueso) al resto del robot
        floating = []
        for i, (key, V) in enumerate(comps):
            others = np.vstack([v[::3] for j, (_, v) in enumerate(comps) if j != i])
            d, _ = cKDTree(others).query(V[::max(1, len(V) // 600)])
            md = float(d.min())
            if md > 0.06:
                floating.append((key, round(md, 3)))
        hgt = max(v[:, 1].max() for _, v in comps)
        out[rid] = dict(tris=tris, verts=verts, piezas=len(parts), degeneradas=degen, no_finitos=nonfinite,
                        normales_no_unitarias=badn, caras_invertidas=inverted, triangulos_duplicados=dup,
                        piezas_separadas=floating, altura=round(float(hgt), 2))
    return out


def posed_points(sk, P0, W0, parts_local, clip, t):
    Rr, Pp, F = clip.sample(t)
    lr = dict(sk.lrot)
    lp = dict(sk.lpos)
    for p, q in Rr.items():
        lr[sk.bypath[p]] = np.array(q)
    for p, v in Pp.items():
        lp[sk.bypath[p]] = np.array(v)
    P1, W1 = sk.fk(lr, lp)
    out = {}
    for bone, loc in parts_local.items():
        out[bone] = loc @ qm(W1[bone]).T + P1[bone]
    return out, P1, W1


def anim_checks():
    res = {}
    for Rb in robots.ROBOTS:
        rid = Rb['id']
        sk = Skeleton(A + f'GameObject/{Rb["base"]}.prefab')
        P0, W0 = sk.fk()
        parts = models3d.BUILDERS[rid]()
        local = {}
        for key, m in parts.items():
            bone = key.split('#')[0]
            loc = (m.V - P0[bone]) @ qm(W0[bone])
            local.setdefault(bone, []).append(loc[::6])
        local = {b: np.vstack(v) for b, v in local.items()}
        # volumen aproximado del torso en espacio local (núcleo del pecho)
        tl = local['Torso']
        lo, hi = np.percentile(tl, 8, axis=0), np.percentile(tl, 92, axis=0)
        core_lo = lo + (hi - lo) * 0.25
        core_hi = hi - (hi - lo) * 0.25
        clips = sorted(glob.glob(f'/home/claude/build/anims/{Rb["prefix"]}_*.anim'))
        floor_issues = []
        arm_issues = []
        jumps = []
        worst_floor = 0.0
        for cp in clips:
            name = os.path.basename(cp)[len(Rb['prefix']) + 1:-5]
            c = Clip.load(cp)
            n = int(c.length * 60) + 1
            prev = None
            minf = 9.0
            arm_frames = 0
            maxjump = 0.0
            lying = any(k in name for k in ('Derribo', 'KO', 'Levantada', 'Recibe_', 'Rotura'))
            for i in range(0, n, 2):
                t = min(c.length, i / 60)
                pts, P1, W1 = posed_points(sk, P0, W0, local, c, t)
                ys = np.concatenate([v[:, 1] for v in pts.values()])
                minf = min(minf, float(ys.min()))
                # manos dentro del núcleo del torso
                Rt = qm(W1['Torso'])
                for hb in ('Mano.L', 'Mano.R'):
                    if hb in pts:
                        hl = (pts[hb] - P1['Torso']) @ Rt
                        inside = np.all((hl > core_lo) & (hl < core_hi), axis=1).mean()
                        if inside > 0.3:
                            arm_frames += 1
                q = {b: W1[b] for b in ('Torso', 'Cabeza', 'Antebrazo.L', 'Antebrazo.R', 'Pierna.L', 'Pierna.R', 'Pelvis')}
                if prev is not None:
                    for b in q:
                        d = abs(float(np.dot(q[b], prev[b])))
                        ang = np.degrees(2 * np.arccos(min(1.0, d))) / 2.0   # por fotograma (muestreo cada 2)
                        maxjump = max(maxjump, ang)
                prev = q
            if not lying:
                worst_floor = min(worst_floor, minf)
                if minf < -0.04:
                    floor_issues.append((name, round(minf, 3)))
            if arm_frames > 2:
                arm_issues.append((name, arm_frames))
            if maxjump > 30:
                jumps.append((name, round(maxjump, 1)))
        res[rid] = dict(clips=len(clips), peor_suelo_cm=round(worst_floor * 100, 1), bajo_suelo=floor_issues,
                        manos_en_torso=arm_issues, saltos_bruscos=jumps)
        print(rid, res[rid], flush=True)
    return res


def super_contact():
    D = pickle.load(open('/home/claude/build/design.pkl', 'rb'))
    out = {}
    for Rb in robots.ROBOTS:
        rid = Rb['id']
        M, S = D[rid]
        ska = Skeleton(A + f'GameObject/{Rb["base"]}.prefab')
        ca = Clip.load(f'/home/claude/build/anims/{Rb["prefix"]}_{S["clipbase"]}_Secuencia.anim')
        res = []
        for vic in ('Remache', 'Vertice'):
            skv = Skeleton(A + f'GameObject/{vic}.prefab')
            cv = Clip.load(f'/home/claude/build/anims/{vic}_Recibe_{S["clipbase"]}.anim')
            for k, im in enumerate(S['impactos']):
                t = im['t']

                def world(sk, c, track, bone):
                    Rr, Pp, F = c.sample(t)
                    lr = dict(sk.lrot)
                    lp = dict(sk.lpos)
                    for p, q in Rr.items():
                        lr[sk.bypath[p]] = np.array(q)
                    for p, v in Pp.items():
                        lp[sk.bypath[p]] = np.array(v)
                    P1, W1 = sk.fk(lr, lp)
                    pos, yaw = sample_track(track, t)
                    yr = np.radians(yaw)
                    Ry = np.array([[np.cos(yr), 0, np.sin(yr)], [0, 1, 0], [-np.sin(yr), 0, np.cos(yr)]])
                    return Ry @ P1[bone] + pos
                pa = world(ska, ca, S['pistaAtacante'], im['huesoAtacante'])
                pv = world(skv, cv, S['pistaVictima'], im['huesoVictima'])
                res.append(dict(victima=vic, impacto=k, t=t, distancia=round(float(np.linalg.norm(pa - pv)), 2), remate=im['remate']))
        # cámara: separación de cada plano respecto a los dos robots al inicio del plano
        cams = []
        for sh in S['planos']:
            pa, _ = sample_track(S['pistaAtacante'], sh['t'])
            pv, _ = sample_track(S['pistaVictima'], sh['t'])
            cp = np.array(sh['posicion'])
            dmin = min(np.linalg.norm((cp - pa)[[0, 2]]), np.linalg.norm((cp - pv)[[0, 2]]))
            cams.append(dict(t=sh['t'], dist_min=round(float(dmin), 2), altura=sh['posicion'][1]))
        out[rid] = dict(impactos=res, camaras=cams, danio_total=sum(i['danio'] for i in S['impactos']))
    return out


def reach_matrix():
    D = pickle.load(open('/home/claude/build/design.pkl', 'rb'))
    out = {}
    for Rb in robots.ROBOTS:
        M, S = D[Rb['id']]
        row = {}
        for slot in ('ligero', 'ligero2', 'pesado', 'patada', 'tecnica'):
            m = M[slot]
            row[m['nombre']] = dict(vs_remache=m.get('alcance_r'), vs_vertice=m.get('alcance_v'), danio=m['danio'],
                                    total=round(m['anticipacion'] + m['activo'] + m['recuperacion'], 2), energia=m['costeEnergia'])
        g = S['golpe']
        row['SÚPER ' + S['nombre']] = dict(vs_remache=g.get('alcance_r'), vs_vertice=g.get('alcance_v'), danio=sum(i['danio'] for i in S['impactos']),
                                           total=round(g['anticipacion'] + g['activo'] + g['recuperacion'], 2), energia=0)
        out[Rb['id']] = row
    return out


def audio_checks():
    AUD = A + 'Resources/audio/'

    def stats(f):
        sr, x = wavfile.read(f)
        x = x.astype(np.float32) / 32768
        pk = float(np.abs(x).max())
        rms = float(np.sqrt((x ** 2).mean()))
        clip = float((np.abs(x) > 0.995).mean())
        return pk, rms, clip, len(x) / sr
    new = [f for f in glob.glob(AUD + '*.wav') if re.match(r'.*/(Titan|Volt|Pyrax|Frost|Spectre|Gravitas|Super_Explosion_(Titan|Volt|Pyrax|Frost|Spectre|Gravitas)|UI_Robot_(Titan|Volt|Pyrax|Frost|Spectre|Gravitas))', f)]
    orig = [f for f in glob.glob(AUD + '*.wav') if f not in new]
    sn = np.array([stats(f) for f in new])
    so = np.array([stats(f) for f in orig])

    def db(x):
        return 20 * np.log10(max(x, 1e-6))
    loud = [os.path.basename(f) for f, s in zip(new, sn) if db(s[1]) > db(np.percentile(so[:, 1], 95)) + 3]
    silent = [os.path.basename(f) for f, s in zip(new, sn) if s[0] < 0.02]
    clipped = [os.path.basename(f) for f, s in zip(new, sn) if s[2] > 0.001]
    return dict(nuevos=len(new), originales=len(orig), pico_max_nuevos=round(float(sn[:, 0].max()), 3),
                rms_mediana_nuevos_db=round(db(np.median(sn[:, 1])), 1), rms_mediana_originales_db=round(db(np.median(so[:, 1])), 1),
                mas_fuertes_que_originales=loud, silenciosos=silent, saturados=clipped)


def render_cost():
    out = {}
    for name in ('Remache', 'Vertice'):
        t = open(A + f'GameObject/{name}.prefab').read()
        rends = len(re.findall(r'^--- !u!23 ', t, flags=re.M))
        meshes = re.findall(r'm_Mesh: \{fileID: 4300000, guid: (\w+)', t)
        tris = 0
        for g in meshes:
            mp = glob.glob(A + 'Mesh/*.meta')
        out[name] = dict(renderers=rends)
    metas = {}
    for m in glob.glob(A + 'Mesh/*.meta'):
        metas[re.search(r'guid: (\w+)', open(m).read()).group(1)] = m[:-5]
    for name in ('Remache', 'Vertice'):
        t = open(A + f'GameObject/{name}.prefab').read()
        tris = 0
        for g in re.findall(r'm_Mesh: \{fileID: 4300000, guid: (\w+)', t):
            if g in metas:
                txt = open(metas[g]).read()
                tris += sum(int(x) for x in re.findall(r'indexCount: (\d+)', txt)) // 3
        out[name]['triangulos'] = tris
        out[name]['draw_calls_aprox'] = out[name]['renderers']
    for Rb in robots.ROBOTS:
        t = open(A + f'Expansion/Prefabs/{Rb["nombre"]}.prefab').read()
        docs = re.split(r'^--- !u!', t, flags=re.M)
        active = [d for d in docs if d.startswith('23 ') and 'm_Enabled: 1' in d]
        draws = sum(len(re.findall(r'  - \{fileID: 2100000', d)) for d in active)
        mats = set(g for d in active for g in re.findall(r'guid: (\w+), type: 2\}', d))
        tris = 0
        for p in glob.glob(A + f'Expansion/Modelos/{Rb["prefix"]}_*.asset'):
            tris += sum(int(x) for x in re.findall(r'indexCount: (\d+)', open(p).read())) // 3
        out[Rb['nombre']] = dict(renderers=len(active), draw_calls_aprox=draws, materiales=len(mats), triangulos=tris)
    tex = sum(os.path.getsize(p) for p in glob.glob(A + 'Expansion/Texturas/*.png'))
    out['texturas_expansion_png_MB'] = round(tex / 1e6, 1)
    out['texturas_expansion_vram_estimada_MB'] = round(19 * 2048 * 2048 * 1.33 / 1e6 * 1.0, 1)
    return out


if __name__ == '__main__':
    R['modelos'] = model_checks()
    print('modelos ok', flush=True)
    R['combate'] = reach_matrix()
    R['super'] = super_contact()
    R['audio'] = audio_checks()
    R['render'] = render_cost()
    print(json.dumps({k: R[k] for k in ('modelos', 'audio', 'render')}, ensure_ascii=False, indent=1))
    R['animaciones'] = anim_checks()
    json.dump(R, open('/home/claude/qa/qa_static.json', 'w'), ensure_ascii=False, indent=1)

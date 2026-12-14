"""Detecta 'chasquidos' visibles: desplazamiento por fotograma de codos, manos, rodillas y pies (relativo a la pelvis)."""
import glob, os, sys, json, numpy as np
from unityio import Skeleton, Clip
A = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/'
J = ('Antebrazo.L', 'Antebrazo.R', 'Mano.L', 'Mano.R', 'Pierna.L', 'Pierna.R', 'Pie.L', 'Pie.R', 'Cabeza')
def scan(sk, c):
    n = int(round(c.length * 60)) + 1
    prev = None; best = (0, 0, '')
    for i in range(n):
        Rr, Pp, F = c.sample(min(c.length, i / 60)); lr = dict(sk.lrot); lp = dict(sk.lpos)
        for p, q in Rr.items():
            if p in sk.bypath: lr[sk.bypath[p]] = np.array(q)
        for p, v in Pp.items():
            if p in sk.bypath: lp[sk.bypath[p]] = np.array(v)
        P, W = sk.fk(lr, lp)
        cur = {b: P[b] - P['Pelvis'] for b in J}
        if prev is not None:
            for b in J:
                d = float(np.linalg.norm(cur[b] - prev[b]))
                if d > best[0]: best = (d, i / 60, b)
        prev = cur
    return best
def run(files, base_of):
    out = {}
    for p in files:
        name = os.path.basename(p)[:-5]
        sk = SK[base_of(name)]
        d, t, b = scan(sk, Clip.load(p))
        out[name] = (round(d, 3), round(t, 3), b)
    return out
if __name__ == '__main__':
    import robots
    SK = {}
    for r in ('Remache', 'Vertice'): SK[r] = Skeleton(A + f'GameObject/{r}.prefab')
    pref = {R['prefix']: R['base'] for R in robots.ROBOTS}
    pref.update({'Remache': 'Remache', 'Vertice': 'Vertice'})
    which = sys.argv[1]
    if which == 'orig':
        files = sorted(glob.glob(A + 'AnimationClip/Remache_*.anim')) + sorted(glob.glob(A + 'AnimationClip/Vertice_*.anim'))
    else:
        files = sorted(glob.glob('/home/claude/build/anims/*.anim'))
    res = run(files, lambda n: pref[n.split('_')[0]])
    json.dump(res, open(f'/home/claude/qa/snap_{which}.json', 'w'), indent=0)
    v = sorted(res.items(), key=lambda kv: -kv[1][0])
    print(which, len(res), 'peores:', v[:15])

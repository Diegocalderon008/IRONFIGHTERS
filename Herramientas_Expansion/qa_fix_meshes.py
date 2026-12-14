"""Corrección QA (BUG-03/BUG-04): reescribe las mallas .asset sin triángulos degenerados y con normales unitarias.
Mismos nombres, GUID, pivotes y orden de submallas: los prefabs no cambian."""
import sys
import re
import numpy as np
sys.path.insert(0, '/home/claude/tools')
import gen_unity3d as G
import models3d
import robots
from unityio import Skeleton


def clean(V, N, F, M):
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
    area = np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2
    keep = area > 1e-10
    n = np.linalg.norm(N, axis=1, keepdims=True)
    N = np.where(n > 1e-8, N / np.maximum(n, 1e-8), np.array([0.0, 1.0, 0.0]))
    return N, F[keep], M[keep], int((~keep).sum())


def main():
    total_rm = 0
    for R in robots.ROBOTS:
        rid = R['id']
        sk = Skeleton(G.A + f'GameObject/{R["base"]}.prefab')
        P0, W0 = sk.fk()
        parts = models3d.BUILDERS[rid]()
        rm_robot = 0
        for key, m in parts.items():
            bone = key.split('#')[0]
            Rm = G.qm(W0[bone])
            loc = (m.V - P0[bone]) @ Rm
            pivot = np.zeros(3)
            if '#' in key:
                lo, hi = loc.min(0), loc.max(0)
                pivot = (lo + hi) / 2
                loc = loc - pivot
            name = f'{R["prefix"]}_{key.replace("#", "_")}'
            _, used_old = G.mesh_asset(name, loc, m.N @ Rm, np.zeros((len(loc), 4)), np.zeros((len(loc), 2)), m.F, m.M, G.MAT_ORDER)
            Nn, F2, M2, rm = clean(m.V, m.N, m.F, m.M)
            nl = Nn @ Rm
            uv, tan = G.box_uv(loc, Nn, m.V)
            tan[:, :3] = tan[:, :3] @ Rm
            txt, used = G.mesh_asset(name, loc, nl, tan, uv, F2, M2, G.MAT_ORDER)
            if used != used_old:
                raise SystemExit(f'{name}: cambiaría el orden de submallas {used_old} -> {used}')
            path = G.MESHDIR + name + '.asset'
            old = open(path, encoding='utf-8').read()
            assert re.search(r'm_Name: (.*)', old).group(1).strip() == name
            G.write(path, txt)
            rm_robot += rm
        total_rm += rm_robot
        print(rid, 'triángulos degenerados eliminados:', rm_robot, flush=True)
    print('total', total_rm)


if __name__ == '__main__':
    main()

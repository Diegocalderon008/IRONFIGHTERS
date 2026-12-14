"""Modelos 3D de los seis robots, construidos por piezas sobre los huesos del juego (pose de reposo, metros)."""
import sys
sys.path.insert(0, '/home/claude/tools')
import numpy as np
from meshkit import *

# ------------------------------------------------------------------ componentes comunes


def shell(y0, y1, cx, cz, w0, d0, w1, d1, n=3.2, mat=PAINT, mid=None, k=28):
    """carcasa de extremidad vertical (de y0 a y1) con sección superelíptica"""
    secs = [(y0, w0 * 0.86, d0 * 0.86, n, cx, cz), (y0 + 0.012, w0, d0, n, cx, cz)]
    if mid is not None:
        ym, wm, dm = mid
        secs.append((ym, wm, dm, n, cx, cz))
    secs += [(y1 - 0.012, w1, d1, n, cx, cz), (y1, w1 * 0.86, d1 * 0.86, n, cx, cz)]
    return loft(secs, k, mat)


def hinge(p, r, w, mat=FRAME, cap=CHROME, axis='x'):
    """articulación de bisagra con tapas y tornillos"""
    p = np.asarray(p, float)
    hub = lathe([(0, -w / 2), (r * 0.8, -w / 2), (r, -w / 2 + 0.01), (r, w / 2 - 0.01), (r * 0.8, w / 2), (0, w / 2)], 20, mat)
    caps = merge(lathe([(0, 0), (r * 0.55, 0), (r * 0.5, 0.012), (0, 0.016)], 14, cap).at(0, w / 2, 0),
                 lathe([(0, 0), (r * 0.55, 0), (r * 0.5, -0.012), (0, -0.016)], 14, cap).at(0, -w / 2, 0))
    m = merge(hub, caps)
    if axis == 'x':
        m.rot(z=90)
    return m.at(*p)


def ball(p, r, mat=RUBBER):
    return sphere(r, 16, 10, mat).at(*p)


def fist(wrist, s=1.0, side=1, plate=PAINT, frame=FRAME, joint=CHROME, knuckle_spikes=False, palm_glow=False):
    """puño mecánico colgando (eje -Y), dedos curvados hacia la palma (+Z)"""
    w = np.asarray(wrist, float)
    m = Mesh()
    m.add(hinge(w + [0, -0.01 * s, 0], 0.03 * s, 0.07 * s, FRAME, CHROME))
    palm = rbox(0.045 * s, 0.055 * s, 0.035 * s, r=0.012 * s, mat=frame).at(*(w + [0, -0.07 * s, 0]))
    back = extrude([(-0.05, -0.06), (0.05, -0.06), (0.055, 0.04), (0.0, 0.065), (-0.055, 0.04)], 0.018, 0.005, plate)
    back.xf(s=s).rot(y=0).at(*(w + [0, -0.07 * s, -0.04 * s]))
    m.add(palm).add(back)
    for i in range(4):
        x = (-0.033 + i * 0.022) * s
        fl = (0.07 - abs(i - 1.5) * 0.008) * s
        f = finger(fl, 0.0105 * s, curl=(70, 85, 70), mat=frame, joint_mat=joint)
        m.add(f.at(*(w + [x, -0.125 * s, -0.005 * s])))
        if knuckle_spikes:
            m.add(lathe([(0, 0), (0.008 * s, 0), (0, 0.03 * s)], 8, CHROME).rot(x=-60).at(*(w + [x, -0.125 * s, 0.035 * s])))
    th = finger(0.06 * s, 0.012 * s, curl=(40, 60, 40), mat=frame, joint_mat=joint)
    th.rot(y=-90 * side, z=-30 * side)
    m.add(th.at(*(w + [-0.05 * s * side, -0.07 * s, 0.01 * s])))
    m.add(rbox(0.05 * s, 0.012 * s, 0.03 * s, r=0.006 * s, mat=plate).at(*(w + [0, -0.125 * s, 0.03 * s])))
    if palm_glow:
        m.add(sphere(0.018 * s, 12, 8, GLOW).xf(s=(1, 1, 0.4)).at(*(w + [0, -0.075 * s, 0.036 * s])))
    return m


def boot(ankle, toe, w, h, length, plate=PAINT, frame=FRAME, heavy=False):
    """pie: tobillo + empeine blindado (hueso Pie) y puntera (hueso Punta)"""
    a = np.asarray(ankle, float)
    t = np.asarray(toe, float)
    foot = Mesh()
    foot.add(hinge(a, 0.045 * (1.3 if heavy else 1), w * 1.6, FRAME, CHROME))
    heel = rbox(w, h * 0.5, length * 0.32, r=0.02, mat=frame).at(a[0], h * 0.5, a[2] - length * 0.12)
    instep = extrude([(-length * 0.32, 0), (length * 0.28, 0), (length * 0.2, h * 1.05), (-length * 0.05, h * 1.5), (-length * 0.32, h * 1.3)], w * 2.1, 0.012, plate)
    instep.rot(y=90).at(a[0], 0.0, a[2])
    sole = rbox(w * 1.08, 0.016, length * 0.42, r=0.008, mat=RUBBER).at(a[0], 0.016, a[2] + length * 0.0)
    foot.add(heel).add(instep).add(sole)
    toe_m = Mesh()
    toe_m.add(rbox(w * 1.02, h * 0.42, length * 0.16, r=0.018, mat=plate).at(t[0], h * 0.42, t[2] + length * 0.05))
    toe_m.add(rbox(w * 1.08, 0.014, length * 0.17, r=0.006, mat=RUBBER).at(t[0], 0.014, t[2] + length * 0.05))
    toe_m.add(hinge(t + [0, 0.02 - t[1] + h * 0.2, -length * 0.08], 0.018, w * 1.8, FRAME, CHROME))
    if heavy:
        toe_m.add(slats(3, w * 1.6, 0.01, 0.012, 0.03, 'y', CHROME).rot(x=40).at(t[0], h * 0.5, t[2] + length * 0.2))
    return foot, toe_m


def visor_head(c, w, h, d, plate, visor_mat=GLOW, crest=None, style='round'):
    c = np.asarray(c, float)
    m = Mesh()
    if style == 'round':
        dome = loft([(c[1] - h * 0.5, w * 0.8, d * 0.8, 3.0, c[0], c[2]), (c[1] - h * 0.2, w, d, 3.0, c[0], c[2]),
                     (c[1] + h * 0.3, w * 0.95, d * 0.95, 3.0, c[0], c[2]), (c[1] + h * 0.5, w * 0.55, d * 0.6, 2.6, c[0], c[2])], 28, plate)
    else:
        dome = loft([(c[1] - h * 0.5, w * 0.7, d * 0.8, 6.0, c[0], c[2]), (c[1] - h * 0.1, w, d, 6.0, c[0], c[2]),
                     (c[1] + h * 0.35, w * 0.9, d * 0.95, 6.0, c[0], c[2] - d * 0.05), (c[1] + h * 0.5, w * 0.6, d * 0.7, 5.0, c[0], c[2] - d * 0.1)], 28, plate)
    m.add(dome)
    vis = loft([(c[1] - h * 0.08, w * 0.82, d * 0.3, 3.0, c[0], c[2] + d * 0.72), (c[1] + h * 0.1, w * 0.8, d * 0.3, 3.0, c[0], c[2] + d * 0.72)], 24, visor_mat)
    m.add(vis)
    m.add(rbox(w * 0.6, h * 0.12, d * 0.25, r=0.01, mat=FRAME).at(c[0], c[1] - h * 0.38, c[2] + d * 0.75))
    for sx in (-1, 1):
        m.add(cyl(0.028, 0.03, 14, 0.006, FRAME).rot(z=90).at(c[0] + sx * w * 1.0, c[1], c[2]))
    return m


def neck(a, b, r):
    m = Mesh()
    a = np.asarray(a, float)
    b = np.asarray(b, float)
    for i, t in enumerate(np.linspace(0.1, 0.9, 4)):
        p = a + (b - a) * t
        m.add(cyl(r * (1.0 - 0.08 * (i % 2)), 0.03, 16, 0.006, RUBBER if i % 2 else FRAME).at(*p))
    m.add(sweep([a + [r * 0.8, 0, 0.0], a + [r * 1.3, (b[1] - a[1]) * 0.5, -0.02], b + [r * 0.9, 0, -0.02]], 0.01, 8, RUBBER))
    m.add(sweep([a + [-r * 0.8, 0, 0.0], a + [-r * 1.3, (b[1] - a[1]) * 0.5, -0.02], b + [-r * 0.9, 0, -0.02]], 0.01, 8, RUBBER))
    return m


def waist(p, r, h):
    m = Mesh()
    m.add(lathe([(r * 0.9, -h / 2), (r, -h / 2 + 0.01), (r, h / 2 - 0.01), (r * 0.9, h / 2)], 24, FRAME).at(*p))
    for k in range(3):
        m.add(torus(r * 1.02, 0.008, 28, 8, CHROME).at(p[0], p[1] - h * 0.3 + k * h * 0.3, p[2]))
    return m


def core(p, r, ring=FRAME, glow=GLOW, cage=True):
    p = np.asarray(p, float)
    m = Mesh()
    m.add(sphere(r, 22, 14, glow).xf(s=(1, 1, 0.55)).at(*p))
    m.add(torus(r * 1.05, r * 0.16, 32, 10, ring).rot(x=90).at(*(p + [0, 0, 0.0])))
    if cage:
        for a in range(0, 180, 45):
            bar = rbox(r * 1.0, 0.006, 0.006, r=0.003, nb=1, mat=ring).rot(z=a).at(*(p + [0, 0, r * 0.5]))
            m.add(bar)
    return m


def cables(points_list, r=0.011, mat=RUBBER):
    return merge([sweep(p, r, 8, mat) for p in points_list])


def bone_parts():
    return {}


def put(parts, bone, m):
    parts.setdefault(bone, Mesh())
    parts[bone].add(m)


def sym(parts, bone_l, m_left):
    """añade la pieza izquierda y su espejo en el hueso derecho"""
    put(parts, bone_l, m_left)
    put(parts, bone_l.replace('.L', '.R'), m_left.mirror())


# ------------------------------------------------------------------ TITAN (esqueleto Remache)
def titan():
    P = {}
    # pelvis y cintura
    put(P, 'Pelvis', loft([(0.86, 0.22, 0.17, 3.5, 0, 0), (0.94, 0.27, 0.2, 3.5, 0, 0), (1.06, 0.25, 0.19, 3.5, 0, 0), (1.1, 0.2, 0.16, 3.5, 0, 0)], 32, FRAME))
    put(P, 'Pelvis', extrude([(-0.2, 0), (0.2, 0), (0.15, -0.16), (-0.15, -0.16)], 0.05, 0.01, PAINT).at(0, 1.03, 0.19))
    for sx in (-1, 1):
        put(P, 'Pelvis', extrude([(0, 0.08), (0.12, 0.06), (0.14, -0.12), (0.02, -0.16), (-0.02, 0)], 0.05, 0.01, PAINT).rot(y=90 * sx).at(sx * 0.29, 0.98, 0))
    put(P, 'Cintura', waist((0, 1.17, 0), 0.17, 0.12))
    # torso: pecho blindado en capas, núcleo, espalda con escapes
    t = Mesh()
    t.add(loft([(1.24, 0.27, 0.2, 3.2, 0, 0), (1.36, 0.36, 0.25, 3.4, 0, 0.01), (1.56, 0.44, 0.28, 3.6, 0, 0.02), (1.72, 0.42, 0.26, 3.6, 0, 0.0), (1.8, 0.3, 0.2, 3.2, 0, -0.01)], 36, FRAME))
    chest = extrude([(-0.4, 0.2), (-0.16, 0.26), (0.16, 0.26), (0.4, 0.2), (0.36, -0.06), (0.14, -0.2), (-0.14, -0.2), (-0.36, -0.06)], 0.07, 0.016, PAINT)
    t.add(chest.rot(x=-8).at(0, 1.55, 0.24))
    for sx in (-1, 1):
        t.add(extrude([(0, 0.12), (0.16, 0.08), (0.18, -0.1), (0.04, -0.14)], 0.05, 0.012, PAINT).rot(y=25 * sx).at(sx * 0.2, 1.38, 0.24))
    t.add(core((0, 1.52, 0.31), 0.075, FRAME, GLOW))
    t.add(loft([(1.3, 0.26, 0.07, 4, 0, -0.26), (1.36, 0.33, 0.09, 4, 0, -0.27), (1.66, 0.36, 0.1, 4, 0, -0.28), (1.74, 0.3, 0.08, 4, 0, -0.27)], 30, PAINT))
    t.add(slats(5, 0.26, 0.012, 0.02, 0.04, 'y', FRAME).at(0, 1.5, -0.375))
    t.add(bolts([(x, y, -0.37) for x in (-0.3, 0.3) for y in (1.38, 1.66)], 0.014, 0.01, (0, 0, -1)))
    for sx in (-1, 1):
        t.add(lathe([(0.0, 0), (0.06, 0), (0.06, 0.26), (0.07, 0.27), (0.07, 0.3), (0.05, 0.3), (0.05, 0.02), (0, 0.02)], 18, FRAME).at(sx * 0.18, 1.5, -0.33))
        t.add(lathe([(0.05, 0.29), (0.0, 0.29)], 18, GLOW).at(sx * 0.18, 1.5, -0.33))
    t.add(slats(4, 0.22, 0.015, 0.03, 0.035, 'y', CHROME).at(0, 1.3, 0.2))
    t.add(bolts([(x, y, 0.3) for x in (-0.3, 0.3) for y in (1.62, 1.45)], 0.014, 0.01, (0, 0, 1)))
    t.add(cables([[(0.12, 1.35, -0.2), (0.22, 1.25, -0.24), (0.24, 1.1, -0.18)], [(-0.12, 1.35, -0.2), (-0.22, 1.25, -0.24), (-0.24, 1.1, -0.18)]], 0.016))
    put(P, 'Torso', t)
    # cuello y cabeza: casco de demolición con rejilla
    put(P, 'Cuello', neck((0, 1.76, 0.04), (0, 1.88, 0.07), 0.08))
    h = Mesh()
    h.add(loft([(1.84, 0.13, 0.13, 5, 0, 0.09), (1.9, 0.16, 0.15, 5, 0, 0.1), (2.02, 0.15, 0.15, 5, 0, 0.08), (2.07, 0.1, 0.11, 4, 0, 0.06)], 28, PAINT))
    h.add(rbox(0.11, 0.02, 0.04, r=0.008, mat=GLOW).at(0, 1.96, 0.23))
    h.add(slats(4, 0.16, 0.008, 0.018, 0.024, 'y', CHROME).at(0, 1.89, 0.24))
    h.add(extrude([(-0.03, 0), (0.03, 0), (0.02, 0.12), (-0.02, 0.12)], 0.2, 0.01, FRAME).rot(y=90).at(0, 2.02, 0.06))
    put(P, 'Cabeza', h)
    # hombros: placas superpuestas enormes
    for layer, (dy, sc) in enumerate([(0.0, 1.0), (0.08, 0.86), (0.15, 0.7)]):
        sh = loft([(1.6 + dy, 0.2 * sc, 0.24 * sc, 3, -0.66, 0), (1.72 + dy, 0.22 * sc, 0.26 * sc, 3, -0.68, 0), (1.8 + dy, 0.17 * sc, 0.2 * sc, 3, -0.67, 0)], 28, PAINT if layer != 1 else FRAME)
        sym(P, 'Hombro.L', sh)
    sym(P, 'Hombro.L', bolts([(-0.66 + dx, 1.86, dz) for dx in (-0.08, 0.08) for dz in (-0.1, 0.1)], 0.013, 0.01, (0, 1, 0)))
    sym(P, 'Hombro.L', hinge((-0.55, 1.68, 0), 0.08, 0.1, FRAME, CHROME))
    # brazo superior
    sym(P, 'Brazo.L', shell(1.36, 1.64, -0.64, 0, 0.1, 0.11, 0.12, 0.12, 3, FRAME))
    sym(P, 'Brazo.L', shell(1.42, 1.6, -0.69, 0, 0.06, 0.1, 0.07, 0.11, 3, PAINT))
    sym(P, 'Brazo.L', piston((-0.58, 1.62, 0.1), (-0.6, 1.36, 0.12), 0.022))
    sym(P, 'Brazo.L', hinge((-0.64, 1.32, 0), 0.075, 0.2))
    # antebrazo hidráulico gigante (izquierdo); el derecho va sobre el pistón del ariete
    fa = Mesh()
    fa.add(loft([(0.94, 0.15, 0.15, 4, -0.64, 0), (1.02, 0.18, 0.17, 4, -0.64, 0), (1.2, 0.17, 0.16, 4, -0.64, 0), (1.29, 0.12, 0.12, 4, -0.64, 0)], 32, PAINT))
    fa.add(rbox(0.12, 0.08, 0.02, r=0.008, mat=FRAME).at(-0.64, 1.1, 0.17))
    fa.add(rbox(0.08, 0.012, 0.012, r=0.004, mat=GLOW).at(-0.64, 1.1, 0.19))
    for dz in (-0.12, 0.12):
        fa.add(piston((-0.8, 1.26, dz), (-0.8, 0.98, dz), 0.026))
    fa.add(bolts([(-0.79, y, 0.0) for y in (1.0, 1.12, 1.24)], 0.014, 0.01, (-1, 0, 0)))
    put(P, 'Antebrazo.L', fa)
    fr = fa.mirror()
    put(P, 'Antebrazo.R', fr)
    put(P, 'Mano.L', fist((-0.64, 0.92, 0), 1.45, -1, PAINT, FRAME, CHROME, knuckle_spikes=True))
    put(P, 'Mano.R', fist((0.64, 0.92, 0), 1.45, 1, PAINT, FRAME, CHROME, knuckle_spikes=True).mirror().mirror())
    # piernas robustas con pistones
    sym(P, 'Muslo.L', shell(0.56, 0.9, -0.25, 0, 0.12, 0.13, 0.15, 0.15, 3.2, FRAME))
    sym(P, 'Muslo.L', extrude([(-0.13, 0.16), (0.13, 0.16), (0.11, -0.14), (-0.09, -0.16)], 0.05, 0.012, PAINT).at(-0.25, 0.74, 0.15))
    sym(P, 'Muslo.L', extrude([(-0.05, 0.15), (0.05, 0.15), (0.05, -0.15), (-0.05, -0.15)], 0.05, 0.012, PAINT).rot(y=90).at(-0.39, 0.74, 0))
    sym(P, 'Muslo.L', piston((-0.36, 0.86, -0.1), (-0.34, 0.56, -0.08), 0.024))
    sym(P, 'Pierna.L', hinge((-0.25, 0.52, 0.02), 0.07, 0.24))
    sym(P, 'Pierna.L', extrude([(-0.1, 0.07), (0.1, 0.07), (0.07, -0.08), (-0.07, -0.08)], 0.06, 0.012, PAINT).at(-0.25, 0.52, 0.12))
    sym(P, 'Pierna.L', shell(0.18, 0.48, -0.25, 0.0, 0.14, 0.15, 0.12, 0.13, 3.4, PAINT))
    sym(P, 'Pierna.L', piston((-0.25, 0.46, -0.17), (-0.25, 0.2, -0.15), 0.026))
    sym(P, 'Pierna.L', slats(3, 0.16, 0.01, 0.014, 0.04, 'y', CHROME).at(-0.25, 0.32, 0.16))
    f, tt = boot((-0.25, 0.15, 0), (-0.25, 0.06, 0.2), 0.1, 0.1, 0.42, PAINT, FRAME, heavy=True)
    sym(P, 'Pie.L', f)
    sym(P, 'Punta.L', tt)
    return P


# ------------------------------------------------------------------ VOLT (esqueleto Vértice)
def volt():
    P = {}
    put(P, 'Pelvis', loft([(1.12, 0.13, 0.1, 3, 0, 0), (1.2, 0.17, 0.12, 3, 0, 0), (1.3, 0.15, 0.11, 3, 0, 0)], 28, FRAME))
    put(P, 'Pelvis', extrude([(-0.11, 0.04), (0.11, 0.04), (0.0, -0.16)], 0.03, 0.008, PAINT).at(0, 1.2, 0.12))
    for sx in (-1, 1):
        put(P, 'Pelvis', extrude([(0, 0.05), (0.1, 0.02), (0.06, -0.14), (-0.02, -0.04)], 0.025, 0.007, PAINT).rot(y=90 * sx, z=-10 * sx).at(sx * 0.18, 1.2, 0))
    put(P, 'Cintura', waist((0, 1.4, 0), 0.1, 0.1))
    t = Mesh()
    t.add(loft([(1.46, 0.16, 0.12, 3, 0, 0), (1.62, 0.22, 0.15, 3.3, 0, 0.01), (1.84, 0.27, 0.17, 3.6, 0, 0.02), (1.96, 0.23, 0.15, 3.3, 0, 0), (2.02, 0.15, 0.11, 3, 0, 0)], 32, FRAME))
    chest = extrude([(-0.26, 0.14), (0.26, 0.14), (0.2, -0.04), (0.06, -0.24), (-0.06, -0.24), (-0.2, -0.04)], 0.04, 0.012, PAINT)
    t.add(chest.rot(x=-10).at(0, 1.84, 0.16))
    t.add(core((0, 1.82, 0.2), 0.045, CHROME, GLOW))
    for sx in (-1, 1):
        t.add(rbox(0.004, 0.1, 0.006, r=0.002, nb=1, mat=GLOW).rot(z=25 * sx).at(sx * 0.12, 1.66, 0.165))
        t.add(extrude([(0, 0), (0.12, 0.04), (0.14, -0.1), (0.04, -0.14)], 0.025, 0.007, PAINT).rot(y=30 * sx).at(sx * 0.12, 1.62, 0.13))
    # bobinas en la espalda
    for sx in (-1, 1):
        t.add(cyl(0.045, 0.24, 16, 0.008, FRAME).at(sx * 0.1, 1.8, -0.2))
        for k in range(5):
            t.add(torus(0.05, 0.008, 22, 8, GLOW if k % 2 == 0 else CHROME).at(sx * 0.1, 1.71 + k * 0.045, -0.2))
        t.add(lathe([(0, 0), (0.02, 0), (0.006, 0.07), (0, 0.075)], 10, CHROME).at(sx * 0.1, 1.92, -0.2))
    t.add(extrude([(-0.2, 0.2), (0.2, 0.2), (0.14, -0.2), (-0.14, -0.2)], 0.03, 0.01, PAINT).at(0, 1.76, -0.15))
    put(P, 'Torso', t)
    put(P, 'Cuello', neck((0, 1.99, 0.02), (0, 2.1, 0.04), 0.05))
    h = Mesh()
    h.add(loft([(2.08, 0.08, 0.1, 4, 0, 0.05), (2.14, 0.1, 0.13, 4, 0, 0.06), (2.24, 0.09, 0.13, 4, 0, 0.03), (2.29, 0.05, 0.1, 3.5, 0, 0.0)], 28, PAINT))
    h.add(loft([(2.16, 0.08, 0.02, 3, 0, 0.185), (2.2, 0.078, 0.02, 3, 0, 0.18)], 20, GLOW))
    h.add(extrude([(0.0, 0.0), (0.2, 0.06), (0.18, 0.1), (0.0, 0.08)], 0.012, 0.004, PAINT).rot(y=-90).at(0, 2.24, 0.12))
    for sx in (-1, 1):
        h.add(extrude([(0, 0), (0.12, 0.02), (0.1, 0.05)], 0.01, 0.003, CHROME).rot(y=180 if sx < 0 else 0, z=-20 * sx).at(sx * 0.1, 2.2, -0.02))
    put(P, 'Cabeza', h)
    for sx in [1]:
        sh = Mesh()
        sh.add(loft([(1.84, 0.08, 0.1, 3, -0.36, 0), (1.92, 0.1, 0.11, 3, -0.37, 0), (1.98, 0.07, 0.08, 3, -0.36, 0)], 24, PAINT))
        sh.add(extrude([(0, 0), (0.34, 0.06), (0.3, 0.1), (0.04, 0.08)], 0.016, 0.005, PAINT).rot(y=90, x=-15).at(-0.42, 1.96, 0.12))
        sh.add(extrude([(0, 0), (0.22, 0.04), (0.2, 0.07), (0.03, 0.06)], 0.012, 0.004, GLOW).rot(y=90, x=-15).at(-0.43, 1.93, 0.06))
        sym(P, 'Hombro.L', sh)
    sym(P, 'Hombro.L', hinge((-0.3, 1.9, 0), 0.05, 0.06))
    sym(P, 'Brazo.L', shell(1.58, 1.86, -0.34, 0, 0.06, 0.065, 0.075, 0.075, 3, FRAME))
    sym(P, 'Brazo.L', extrude([(-0.04, 0.12), (0.04, 0.12), (0.03, -0.1), (-0.03, -0.12)], 0.03, 0.008, PAINT).rot(y=90).at(-0.405, 1.74, 0))
    sym(P, 'Brazo.L', hinge((-0.34, 1.56, 0), 0.045, 0.12))
    fa = Mesh()
    fa.add(loft([(1.26, 0.06, 0.065, 3.5, -0.34, 0), (1.34, 0.075, 0.08, 3.5, -0.34, 0), (1.48, 0.07, 0.075, 3.5, -0.34, 0), (1.53, 0.055, 0.06, 3.5, -0.34, 0)], 26, PAINT))
    fa.add(extrude([(0, 0), (0.26, 0.0), (0.22, 0.06), (0.02, 0.04)], 0.012, 0.004, PAINT).rot(z=90, y=90).at(-0.41, 1.27, 0))
    fa.add(rbox(0.004, 0.11, 0.012, r=0.002, nb=1, mat=GLOW).at(-0.415, 1.4, 0))
    for k in range(3):
        fa.add(torus(0.07, 0.006, 22, 6, GLOW if k == 1 else CHROME).at(-0.34, 1.3 + k * 0.025, 0))
    sym(P, 'Antebrazo.L', fa)
    put(P, 'Mano.L', fist((-0.34, 1.22, 0), 0.95, -1, PAINT, FRAME, CHROME, palm_glow=True))
    put(P, 'Mano.R', fist((0.34, 1.22, 0), 0.95, 1, PAINT, FRAME, CHROME, palm_glow=True))
    sym(P, 'Muslo.L', shell(0.72, 1.16, -0.14, 0, 0.07, 0.08, 0.09, 0.1, 3, FRAME))
    sym(P, 'Muslo.L', extrude([(-0.07, 0.2), (0.07, 0.2), (0.05, -0.18), (-0.05, -0.2)], 0.03, 0.008, PAINT).at(-0.14, 0.94, 0.1))
    sym(P, 'Muslo.L', rbox(0.003, 0.16, 0.006, r=0.002, nb=1, mat=GLOW).at(-0.14, 0.94, 0.118))
    sym(P, 'Pierna.L', hinge((-0.14, 0.68, 0.02), 0.05, 0.14))
    sym(P, 'Pierna.L', shell(0.17, 0.64, -0.14, 0.0, 0.07, 0.08, 0.065, 0.075, 3.5, PAINT, mid=(0.5, 0.08, 0.09)))
    sym(P, 'Pierna.L', extrude([(0, 0), (0.36, 0.02), (0.34, 0.06), (0.02, 0.1)], 0.012, 0.004, PAINT).rot(z=90, y=0).at(-0.14, 0.24, -0.1).rot())
    sym(P, 'Pierna.L', rbox(0.003, 0.18, 0.004, r=0.0015, nb=1, mat=GLOW).at(-0.14, 0.42, 0.09))
    f, tt = boot((-0.14, 0.13, 0), (-0.14, 0.04, 0.17), 0.06, 0.075, 0.34, PAINT, FRAME)
    sym(P, 'Pie.L', f)
    sym(P, 'Punta.L', tt)
    return P


# ------------------------------------------------------------------ PYRAX (esqueleto Remache)
def pyrax():
    P = {}
    put(P, 'Pelvis', loft([(0.86, 0.2, 0.15, 3.5, 0, 0), (0.95, 0.25, 0.18, 3.5, 0, 0), (1.08, 0.22, 0.17, 3.5, 0, 0)], 32, FRAME))
    put(P, 'Pelvis', extrude([(-0.18, 0.02), (0.18, 0.02), (0.08, -0.18), (0, -0.22), (-0.08, -0.18)], 0.05, 0.01, PAINT).at(0, 1.02, 0.17))
    for sx in (-1, 1):
        put(P, 'Pelvis', extrude([(0, 0.06), (0.14, 0.02), (0.1, -0.16), (-0.02, -0.06)], 0.04, 0.01, PAINT).rot(y=90 * sx).at(sx * 0.27, 0.98, 0))
    put(P, 'Cintura', waist((0, 1.17, 0), 0.15, 0.12))
    t = Mesh()
    t.add(loft([(1.24, 0.24, 0.18, 3, 0, 0), (1.4, 0.32, 0.22, 3.2, 0, 0.01), (1.6, 0.4, 0.25, 3.4, 0, 0.02), (1.74, 0.36, 0.23, 3.2, 0, 0), (1.8, 0.26, 0.18, 3, 0, 0)], 34, FRAME))
    for sx in (-1, 1):
        t.add(extrude([(0, 0.22), (0.3, 0.12), (0.36, -0.04), (0.2, -0.16), (0.04, -0.12)], 0.06, 0.014, PAINT).rot(x=-8, y=-14 * sx).xf(s=(sx, 1, 1)).at(sx * 0.02, 1.5, 0.21))
    t.add(core((0, 1.5, 0.27), 0.09, FRAME, GLOW))
    for k in range(-2, 3):
        t.add(rbox(0.09, 0.006, 0.008, r=0.003, nb=1, mat=FRAME).at(0, 1.5 + k * 0.03, 0.33))
    t.add(slats(5, 0.03, 0.012, 0.03, 0.03, 'y', FRAME).rot(y=90).at(-0.33, 1.42, 0.05))
    t.add(slats(5, 0.03, 0.012, 0.03, 0.03, 'y', FRAME).rot(y=90).at(0.33, 1.42, 0.05))
    for sx in (-1, 1):
        t.add(lathe([(0.0, 0), (0.07, 0), (0.07, 0.04), (0.06, 0.05), (0.06, 0.34), (0.075, 0.36), (0.075, 0.4), (0.055, 0.4), (0.055, 0.06), (0, 0.06)], 18, FRAME).rot(x=-12).at(sx * 0.2, 1.48, -0.28))
        t.add(lathe([(0.055, 0.39), (0.0, 0.37)], 18, GLOW).rot(x=-12).at(sx * 0.2, 1.48, -0.28))
        for k in range(3):
            t.add(torus(0.072, 0.008, 22, 6, CHROME).rot(x=-12).at(sx * 0.2, 1.56 + k * 0.08, -0.29 - k * 0.017))
    t.add(extrude([(-0.3, 0.2), (0.3, 0.2), (0.34, -0.2), (-0.34, -0.2)], 0.05, 0.012, PAINT).at(0, 1.52, -0.22))
    t.add(cables([[(0.1, 1.3, 0.22), (0.2, 1.24, 0.2), (0.28, 1.3, 0.12)], [(-0.1, 1.3, 0.22), (-0.2, 1.24, 0.2), (-0.28, 1.3, 0.12)]], 0.014, GLOW))
    put(P, 'Torso', t)
    put(P, 'Cuello', neck((0, 1.76, 0.04), (0, 1.88, 0.07), 0.07))
    h = Mesh()
    h.add(loft([(1.84, 0.12, 0.13, 6, 0, 0.09), (1.92, 0.15, 0.15, 6, 0, 0.1), (2.0, 0.13, 0.14, 6, 0, 0.07), (2.04, 0.08, 0.1, 5, 0, 0.04)], 28, PAINT))
    for sx in (-1, 1):
        h.add(extrude([(0, 0), (0.08, 0.02), (0.02, -0.02)], 0.02, 0.005, GLOW).xf(s=(sx, 1, 1)).at(sx * 0.03, 1.94, 0.25))
        h.add(extrude([(0, 0), (0.16, 0.06), (0.12, 0.1)], 0.03, 0.008, FRAME).xf(s=(sx, 1, 1)).rot(y=-20 * sx).at(sx * 0.1, 2.0, 0.0))
    h.add(slats(3, 0.12, 0.008, 0.016, 0.022, 'y', FRAME).at(0, 1.87, 0.245))
    put(P, 'Cabeza', h)
    for layer, (dy, sc) in enumerate([(0.0, 1.0), (0.07, 0.78), (0.13, 0.55)]):
        sh = loft([(1.6 + dy, 0.17 * sc, 0.22 * sc, 7, -0.66, 0), (1.7 + dy, 0.2 * sc, 0.24 * sc, 7, -0.69, 0), (1.77 + dy, 0.12 * sc, 0.17 * sc, 6, -0.67, 0)], 28, PAINT if layer != 1 else FRAME)
        sym(P, 'Hombro.L', sh)
    sym(P, 'Hombro.L', extrude([(0, 0), (0.06, 0.0), (0.02, 0.12)], 0.03, 0.006, FRAME).rot(z=25).at(-0.72, 1.86, 0.0))
    sym(P, 'Hombro.L', hinge((-0.55, 1.68, 0), 0.07, 0.1))
    sym(P, 'Brazo.L', shell(1.36, 1.64, -0.64, 0, 0.09, 0.1, 0.1, 0.11, 3, FRAME))
    sym(P, 'Brazo.L', extrude([(-0.08, 0.13), (0.08, 0.13), (0.07, -0.12), (-0.07, -0.12)], 0.04, 0.01, PAINT).rot(y=90).at(-0.73, 1.5, 0))
    sym(P, 'Brazo.L', hinge((-0.64, 1.32, 0), 0.065, 0.18))
    fa = Mesh()
    fa.add(loft([(0.96, 0.12, 0.12, 3.5, -0.64, 0), (1.04, 0.14, 0.14, 3.5, -0.64, 0), (1.22, 0.13, 0.13, 3.5, -0.64, 0), (1.28, 0.1, 0.1, 3.5, -0.64, 0)], 30, PAINT))
    fa.add(slats(4, 0.08, 0.01, 0.02, 0.035, 'y', FRAME).at(-0.64, 1.12, 0.14))
    fa.add(rbox(0.06, 0.07, 0.006, r=0.003, mat=GLOW).at(-0.64, 1.12, 0.13))
    fa.add(cyl(0.05, 0.12, 16, 0.008, FRAME).at(-0.78, 1.1, 0))
    fa.add(lathe([(0.0, 0), (0.035, 0), (0.035, 0.02), (0, 0.02)], 14, GLOW).at(-0.78, 1.03, 0))
    sym(P, 'Antebrazo.L', fa)
    put(P, 'Mano.L', fist((-0.64, 0.92, 0), 1.25, -1, PAINT, FRAME, CHROME, palm_glow=True))
    put(P, 'Mano.R', fist((0.64, 0.92, 0), 1.25, 1, PAINT, FRAME, CHROME, palm_glow=True))
    sym(P, 'Muslo.L', shell(0.56, 0.9, -0.25, 0, 0.11, 0.12, 0.14, 0.14, 3.2, FRAME))
    sym(P, 'Muslo.L', extrude([(-0.12, 0.16), (0.12, 0.16), (0.06, -0.16), (-0.06, -0.16)], 0.045, 0.012, PAINT).at(-0.25, 0.74, 0.14))
    sym(P, 'Muslo.L', rbox(0.05, 0.004, 0.006, r=0.002, nb=1, mat=GLOW).at(-0.25, 0.78, 0.165))
    sym(P, 'Pierna.L', hinge((-0.25, 0.52, 0.02), 0.06, 0.22))
    sym(P, 'Pierna.L', ball((-0.25, 0.52, 0.09), 0.035, GLOW))
    sym(P, 'Pierna.L', shell(0.18, 0.48, -0.25, 0.0, 0.12, 0.13, 0.11, 0.12, 3.3, PAINT))
    sym(P, 'Pierna.L', extrude([(-0.08, 0.15), (0.08, 0.15), (0.05, -0.14), (-0.05, -0.14)], 0.04, 0.01, PAINT).rot(x=-6).at(-0.25, 0.33, 0.14))
    sym(P, 'Pierna.L', slats(3, 0.03, 0.01, 0.04, 0.03, 'y', FRAME).at(-0.37, 0.33, 0))
    f, tt = boot((-0.25, 0.15, 0), (-0.25, 0.06, 0.2), 0.09, 0.09, 0.4, PAINT, FRAME)
    sym(P, 'Pie.L', f)
    sym(P, 'Punta.L', tt)
    return P


# ------------------------------------------------------------------ FROST (esqueleto Vértice)
def crystal(p, length, r, rot=(0, 0, 0), mat=GLASS):
    c = lathe([(0, 0), (r, length * 0.15), (r * 0.9, length * 0.75), (0, length)], 6, mat, smooth=False)
    return c.rot(*rot).at(*p)


def frost():
    P = {}
    put(P, 'Pelvis', loft([(1.12, 0.13, 0.1, 3, 0, 0), (1.2, 0.17, 0.12, 3, 0, 0), (1.3, 0.15, 0.11, 3, 0, 0)], 28, FRAME))
    put(P, 'Pelvis', extrude([(-0.12, 0.04), (0.12, 0.04), (0.08, -0.12), (-0.08, -0.12)], 0.03, 0.008, PAINT).at(0, 1.2, 0.12))
    for sx in (-1, 1):
        put(P, 'Pelvis', extrude([(0, 0.05), (0.12, 0.03), (0.1, -0.16), (-0.02, -0.08)], 0.025, 0.007, PAINT).rot(y=90 * sx).at(sx * 0.18, 1.2, 0))
    put(P, 'Cintura', waist((0, 1.4, 0), 0.105, 0.1))
    t = Mesh()
    t.add(loft([(1.46, 0.17, 0.12, 3, 0, 0), (1.62, 0.23, 0.15, 3.4, 0, 0.01), (1.84, 0.28, 0.17, 3.8, 0, 0.02), (1.96, 0.24, 0.15, 3.4, 0, 0), (2.02, 0.16, 0.11, 3, 0, 0)], 32, FRAME))
    t.add(extrude([(-0.27, 0.12), (0.27, 0.12), (0.24, -0.06), (0.1, -0.22), (-0.1, -0.22), (-0.24, -0.06)], 0.045, 0.014, PAINT).rot(x=-8).at(0, 1.84, 0.16))
    t.add(crystal((0, 1.78, 0.2), 0.14, 0.03, (90, 0, 0)))
    t.add(torus(0.05, 0.01, 6, 6, CHROME).rot(x=90).at(0, 1.82, 0.2))
    for sx in (-1, 1):
        t.add(crystal((sx * 0.14, 1.88, 0.18), 0.09, 0.018, (60, 0, -40 * sx)))
        t.add(extrude([(0, 0), (0.12, 0.05), (0.13, -0.1), (0.03, -0.13)], 0.025, 0.008, PAINT).rot(y=30 * sx).at(sx * 0.12, 1.62, 0.13))
    t.add(extrude([(-0.2, 0.2), (0.2, 0.2), (0.15, -0.2), (-0.15, -0.2)], 0.035, 0.01, PAINT).at(0, 1.76, -0.15))
    t.add(cyl(0.05, 0.22, 6, 0.01, FRAME).at(0, 1.78, -0.2))
    t.add(crystal((0, 1.66, -0.2), 0.26, 0.035, (0, 0, 0)))
    put(P, 'Torso', t)
    put(P, 'Cuello', neck((0, 1.99, 0.02), (0, 2.1, 0.04), 0.05))
    h = Mesh()
    h.add(loft([(2.08, 0.08, 0.1, 5, 0, 0.05), (2.15, 0.1, 0.12, 5, 0, 0.05), (2.25, 0.085, 0.11, 5, 0, 0.03), (2.3, 0.05, 0.08, 4, 0, 0.01)], 28, PAINT))
    h.add(extrude([(-0.08, 0.0), (0.08, 0.0), (0.06, 0.025), (-0.06, 0.025)], 0.01, 0.003, GLOW).at(0, 2.17, 0.17))
    h.add(crystal((0, 2.28, 0.04), 0.14, 0.022, (-20, 0, 0)))
    for sx in (-1, 1):
        h.add(crystal((sx * 0.08, 2.24, 0.0), 0.09, 0.016, (-25, 0, -35 * sx)))
    put(P, 'Cabeza', h)
    sh = Mesh()
    sh.add(loft([(1.84, 0.09, 0.11, 3.5, -0.36, 0), (1.93, 0.11, 0.12, 3.5, -0.37, 0), (1.99, 0.08, 0.09, 3.5, -0.36, 0)], 24, PAINT))
    for k, (dx, dz, ang, L) in enumerate([(-0.02, -0.04, 15, 0.22), (-0.06, 0.03, 30, 0.17), (0.02, 0.06, 5, 0.13)]):
        sh.add(crystal((-0.38 + dx, 1.96, dz), L, 0.026, (ang * 0.3, 0, 28 + ang)))
    sym(P, 'Hombro.L', sh)
    sym(P, 'Hombro.L', hinge((-0.3, 1.9, 0), 0.05, 0.06))
    sym(P, 'Brazo.L', shell(1.58, 1.86, -0.34, 0, 0.065, 0.07, 0.078, 0.08, 3.2, FRAME))
    sym(P, 'Brazo.L', extrude([(-0.05, 0.12), (0.05, 0.12), (0.04, -0.1), (-0.04, -0.12)], 0.03, 0.008, PAINT).rot(y=90).at(-0.41, 1.74, 0))
    sym(P, 'Brazo.L', hinge((-0.34, 1.56, 0), 0.047, 0.13))
    fa = Mesh()
    fa.add(loft([(1.26, 0.065, 0.07, 4, -0.34, 0), (1.34, 0.08, 0.085, 4, -0.34, 0), (1.48, 0.075, 0.08, 4, -0.34, 0), (1.53, 0.06, 0.065, 4, -0.34, 0)], 26, PAINT))
    fa.add(cyl(0.035, 0.14, 8, 0.006, CHROME).at(-0.34, 1.4, 0.085))
    fa.add(lathe([(0, 0), (0.028, 0), (0.028, 0.01), (0, 0.012)], 12, GLOW).rot(x=90).at(-0.34, 1.36, 0.115))
    fa.add(crystal((-0.42, 1.44, 0), 0.12, 0.018, (0, 0, 20)))
    sym(P, 'Antebrazo.L', fa)
    put(P, 'Mano.L', fist((-0.34, 1.22, 0), 1.0, -1, PAINT, FRAME, CHROME, palm_glow=True))
    put(P, 'Mano.R', fist((0.34, 1.22, 0), 1.0, 1, PAINT, FRAME, CHROME, palm_glow=True))
    sym(P, 'Muslo.L', shell(0.72, 1.16, -0.14, 0, 0.075, 0.085, 0.095, 0.1, 3.2, FRAME))
    sym(P, 'Muslo.L', extrude([(-0.08, 0.2), (0.08, 0.2), (0.06, -0.18), (-0.06, -0.2)], 0.035, 0.01, PAINT).at(-0.14, 0.94, 0.1))
    sym(P, 'Pierna.L', hinge((-0.14, 0.68, 0.02), 0.05, 0.15))
    sym(P, 'Pierna.L', shell(0.17, 0.64, -0.14, 0.0, 0.075, 0.085, 0.07, 0.08, 4, PAINT, mid=(0.5, 0.085, 0.095)))
    sym(P, 'Pierna.L', crystal((-0.2, 0.5, 0.04), 0.1, 0.015, (0, 0, 15)))
    sym(P, 'Pierna.L', extrude([(-0.06, 0.06), (0.06, 0.06), (0.04, -0.06), (-0.04, -0.06)], 0.04, 0.01, PAINT).at(-0.14, 0.66, 0.08))
    f, tt = boot((-0.14, 0.13, 0), (-0.14, 0.04, 0.17), 0.065, 0.08, 0.34, PAINT, FRAME)
    sym(P, 'Pie.L', f)
    sym(P, 'Punta.L', tt)
    return P


# ------------------------------------------------------------------ SPECTRE (esqueleto Vértice)
def spectre():
    P = {}
    put(P, 'Pelvis', loft([(1.12, 0.12, 0.09, 4, 0, 0), (1.2, 0.15, 0.11, 4, 0, 0), (1.3, 0.13, 0.1, 4, 0, 0)], 28, FRAME))
    for sx in (-1, 1):
        tail = extrude([(-0.07, 0.0), (0.07, 0.0), (0.04, -0.5), (0.0, -0.58), (-0.04, -0.5)], 0.014, 0.004, PAINT)
        put(P, 'Pelvis', tail.rot(x=-12, z=6 * sx).at(sx * 0.1, 1.2, -0.13))
        put(P, 'Pelvis', rbox(0.004, 0.22, 0.003, r=0.0015, nb=1, mat=GLOW).rot(x=-12, z=6 * sx).at(sx * 0.1, 0.98, -0.142))
        put(P, 'Pelvis', extrude([(-0.06, 0.0), (0.06, 0.0), (0.03, -0.24), (-0.02, -0.26)], 0.012, 0.004, PAINT).rot(y=90 * sx, z=-8 * sx).at(sx * 0.16, 1.2, 0.0))
    put(P, 'Cintura', waist((0, 1.4, 0), 0.09, 0.1))
    t = Mesh()
    t.add(loft([(1.46, 0.15, 0.11, 4, 0, 0), (1.62, 0.2, 0.14, 4.5, 0, 0.01), (1.84, 0.25, 0.16, 5, 0, 0.02), (1.96, 0.21, 0.14, 4.5, 0, 0), (2.02, 0.14, 0.1, 4, 0, 0)], 32, FRAME))
    for sx in (-1, 1):
        t.add(extrude([(0, 0.14), (0.24, 0.1), (0.2, -0.06), (0.03, -0.24)], 0.03, 0.01, PAINT).xf(s=(sx, 1, 1)).rot(x=-6).at(sx * 0.01, 1.82, 0.15))
        t.add(rbox(0.003, 0.12, 0.004, r=0.0015, nb=1, mat=GLOW).rot(z=-30 * sx).at(sx * 0.1, 1.78, 0.18))
    t.add(extrude([(-0.03, 0.06), (0.03, 0.06), (0.0, -0.06)], 0.02, 0.005, GLOW).at(0, 1.86, 0.18))
    t.add(extrude([(-0.18, 0.22), (0.18, 0.22), (0.1, -0.22), (-0.1, -0.22)], 0.03, 0.01, PAINT).at(0, 1.76, -0.14))
    for sx in (-1, 1):
        t.add(lathe([(0, 0), (0.025, 0.0), (0.02, 0.12), (0, 0.14)], 6, FRAME).rot(x=-60).at(sx * 0.08, 1.9, -0.16))
        t.add(sphere(0.012, 8, 6, GLOW).at(sx * 0.08, 1.97, -0.28))
    put(P, 'Torso', t)
    put(P, 'Cuello', neck((0, 1.99, 0.02), (0, 2.1, 0.04), 0.045))
    h = Mesh()
    h.add(loft([(2.07, 0.07, 0.09, 6, 0, 0.05), (2.14, 0.085, 0.12, 6, 0, 0.06), (2.24, 0.075, 0.12, 6, 0, 0.03), (2.3, 0.03, 0.08, 5, 0, -0.02)], 28, PAINT))
    h.add(extrude([(-0.075, 0.0), (0.075, 0.0), (0.05, 0.018), (-0.05, 0.018)], 0.01, 0.003, GLOW).at(0, 2.16, 0.18))
    for sx in (-1, 1):
        h.add(extrude([(0, 0), (0.02, 0.0), (0.004, 0.2)], 0.01, 0.003, PAINT).rot(x=-30, z=-12 * sx).at(sx * 0.06, 2.24, -0.04))
        h.add(sphere(0.009, 8, 6, GLOW).at(sx * 0.1, 2.42, -0.14))
    put(P, 'Cabeza', h)
    sh = Mesh()
    sh.add(loft([(1.85, 0.07, 0.09, 4, -0.35, 0), (1.92, 0.085, 0.1, 4, -0.36, 0), (1.97, 0.06, 0.07, 4, -0.35, 0)], 24, PAINT))
    sh.add(extrude([(0, 0.0), (0.42, -0.02), (0.36, 0.04), (0.02, 0.06)], 0.014, 0.004, PAINT).rot(y=90, x=-20, z=12).at(-0.42, 1.95, 0.12))
    sh.add(rbox(0.003, 0.004, 0.16, r=0.0015, nb=1, mat=GLOW).rot(x=-20).at(-0.43, 1.97, -0.02))
    sym(P, 'Hombro.L', sh)
    sym(P, 'Hombro.L', hinge((-0.3, 1.9, 0), 0.045, 0.05))
    sym(P, 'Brazo.L', shell(1.58, 1.86, -0.34, 0, 0.055, 0.06, 0.065, 0.068, 4, FRAME))
    sym(P, 'Brazo.L', extrude([(-0.03, 0.13), (0.03, 0.13), (0.02, -0.12), (-0.02, -0.12)], 0.02, 0.006, PAINT).rot(y=90).at(-0.395, 1.73, 0))
    sym(P, 'Brazo.L', hinge((-0.34, 1.56, 0), 0.04, 0.11))
    fa = Mesh()
    fa.add(loft([(1.26, 0.055, 0.06, 5, -0.34, 0), (1.34, 0.068, 0.075, 5, -0.34, 0), (1.5, 0.06, 0.068, 5, -0.34, 0), (1.53, 0.05, 0.055, 5, -0.34, 0)], 26, PAINT))
    fa.add(extrude([(0, 0), (0.3, 0.02), (0.28, 0.05)], 0.01, 0.003, PAINT).rot(z=95, y=90).at(-0.4, 1.24, -0.02))
    fa.add(rbox(0.003, 0.1, 0.003, r=0.0015, nb=1, mat=GLOW).at(-0.4, 1.4, 0.05))
    fa.add(lathe([(0, 0), (0.02, 0), (0.016, 0.02), (0, 0.022)], 10, GLOW).rot(x=90).at(-0.34, 1.3, 0.07))
    sym(P, 'Antebrazo.L', fa)
    put(P, 'Mano.L', fist((-0.34, 1.22, 0), 0.9, -1, PAINT, FRAME, CHROME))
    put(P, 'Mano.R', fist((0.34, 1.22, 0), 0.9, 1, PAINT, FRAME, CHROME))
    sym(P, 'Muslo.L', shell(0.72, 1.16, -0.14, 0, 0.065, 0.075, 0.085, 0.09, 4, FRAME))
    sym(P, 'Muslo.L', extrude([(-0.06, 0.2), (0.07, 0.2), (0.04, -0.2), (-0.04, -0.18)], 0.025, 0.007, PAINT).at(-0.14, 0.94, 0.09))
    sym(P, 'Pierna.L', hinge((-0.14, 0.68, 0.02), 0.042, 0.13))
    sym(P, 'Pierna.L', shell(0.17, 0.64, -0.14, 0.0, 0.06, 0.07, 0.058, 0.065, 5, PAINT, mid=(0.5, 0.07, 0.08)))
    sym(P, 'Pierna.L', extrude([(0, 0), (0.04, 0.0), (0.0, -0.3)], 0.012, 0.004, PAINT).rot(x=-8).at(-0.14, 0.62, -0.07))
    sym(P, 'Pierna.L', rbox(0.003, 0.14, 0.003, r=0.0015, nb=1, mat=GLOW).at(-0.14, 0.4, 0.08))
    f, tt = boot((-0.14, 0.13, 0), (-0.14, 0.04, 0.17), 0.055, 0.07, 0.34, PAINT, FRAME)
    sym(P, 'Pie.L', f)
    sym(P, 'Punta.L', tt)
    return P


# ------------------------------------------------------------------ GRAVITAS (esqueleto Remache)
def gravitas():
    P = {}
    put(P, 'Pelvis', loft([(0.86, 0.21, 0.16, 4, 0, 0), (0.95, 0.26, 0.19, 4, 0, 0), (1.08, 0.23, 0.18, 4, 0, 0)], 32, FRAME))
    for sx in (-1, 1):
        put(P, 'Pelvis', extrude([(0, 0.06), (0.16, 0.04), (0.14, -0.18), (0.0, -0.12)], 0.05, 0.012, PAINT).rot(y=90 * sx).at(sx * 0.28, 0.97, 0))
    put(P, 'Pelvis', extrude([(-0.16, 0.03), (0.16, 0.03), (0.12, -0.12), (-0.12, -0.12)], 0.05, 0.012, PAINT).at(0, 1.0, 0.18))
    put(P, 'Cintura', waist((0, 1.17, 0), 0.16, 0.12))
    t = Mesh()
    t.add(loft([(1.24, 0.25, 0.19, 3.5, 0, 0), (1.4, 0.34, 0.23, 3.8, 0, 0.01), (1.6, 0.42, 0.26, 4, 0, 0.02), (1.74, 0.38, 0.24, 3.8, 0, 0), (1.8, 0.27, 0.19, 3.5, 0, 0)], 34, FRAME))
    for k, (y, w) in enumerate([(1.62, 0.4), (1.5, 0.37), (1.38, 0.32)]):
        t.add(extrude([(-w, 0.06), (w, 0.06), (w - 0.04, -0.06), (-w + 0.04, -0.06)], 0.04, 0.012, PAINT).rot(x=-6).at(0, y, 0.23 + 0.01 * k))
    t.add(core((0, 1.52, 0.29), 0.085, CHROME, GLOW))
    t.add(extrude([(-0.32, 0.22), (0.32, 0.22), (0.36, -0.2), (-0.36, -0.2)], 0.05, 0.012, PAINT).at(0, 1.52, -0.23))
    # anillo gravitacional con soportes
    ring = Mesh()
    ring.add(torus(0.52, 0.035, 48, 12, FRAME).rot(x=90).at(0, 1.62, -0.46))
    ring.add(torus(0.52, 0.012, 48, 8, GLOW).rot(x=90).at(0, 1.62, -0.42))
    for a in range(0, 360, 45):
        r = np.radians(a)
        p = np.array([0.52 * np.cos(r), 1.62 + 0.52 * np.sin(r), -0.46])
        ring.add(rbox(0.045, 0.03, 0.05, r=0.01, mat=PAINT).rot(z=a).at(*p))
        if a % 90 == 45:
            ring.add(sphere(0.022, 10, 8, GLOW).at(*(p + [0, 0, 0.05])))
    put(P, 'Torso#Anillo', ring)
    for sx in (-1, 1):
        t.add(piston((sx * 0.2, 1.58, -0.26), (sx * 0.42, 1.8, -0.44), 0.024))
        t.add(piston((sx * 0.2, 1.42, -0.26), (sx * 0.4, 1.3, -0.44), 0.02))
    put(P, 'Torso', t)
    put(P, 'Cuello', neck((0, 1.76, 0.04), (0, 1.88, 0.07), 0.075))
    h = Mesh()
    h.add(loft([(1.84, 0.12, 0.12, 4.5, 0, 0.08), (1.92, 0.15, 0.14, 4.5, 0, 0.09), (2.02, 0.14, 0.14, 4.5, 0, 0.07), (2.08, 0.1, 0.1, 4, 0, 0.05)], 28, PAINT))
    h.add(torus(0.05, 0.01, 24, 8, GLOW).at(0, 1.94, 0.23).rot())
    h.add(loft([(1.92, 0.11, 0.02, 3, 0, 0.225), (1.97, 0.11, 0.02, 3, 0, 0.225)], 20, GLOW))
    h.add(torus(0.16, 0.012, 32, 8, CHROME).rot(x=90, z=0).at(0, 1.97, 0.05))
    put(P, 'Cabeza', h)
    sh = loft([(1.6, 0.18, 0.22, 4, -0.66, 0), (1.72, 0.2, 0.24, 4, -0.68, 0), (1.8, 0.14, 0.18, 4, -0.67, 0)], 28, PAINT)
    sym(P, 'Hombro.L', sh)
    sym(P, 'Hombro.L', loft([(1.79, 0.13, 0.17, 5, -0.67, 0), (1.83, 0.11, 0.14, 5, -0.67, 0)], 24, FRAME))
    sym(P, 'Hombro.L#Orbe', merge(sphere(0.075, 18, 12, GLOW).at(-0.7, 2.02, 0), torus(0.1, 0.01, 28, 6, CHROME).rot(x=70).at(-0.7, 2.02, 0)))
    sym(P, 'Hombro.L', cyl(0.015, 0.12, 8, 0.004, FRAME).at(-0.69, 1.87, 0))
    sym(P, 'Hombro.L', hinge((-0.55, 1.68, 0), 0.075, 0.1))
    sym(P, 'Brazo.L', shell(1.36, 1.64, -0.64, 0, 0.1, 0.105, 0.11, 0.115, 3.5, FRAME))
    sym(P, 'Brazo.L', extrude([(-0.09, 0.13), (0.09, 0.13), (0.08, -0.12), (-0.08, -0.12)], 0.045, 0.012, PAINT).rot(y=90).at(-0.735, 1.5, 0))
    sym(P, 'Brazo.L', hinge((-0.64, 1.32, 0), 0.07, 0.19))
    fa = Mesh()
    fa.add(loft([(0.96, 0.12, 0.12, 4, -0.64, 0), (1.04, 0.14, 0.14, 4, -0.64, 0), (1.22, 0.135, 0.135, 4, -0.64, 0), (1.28, 0.1, 0.1, 4, -0.64, 0)], 30, PAINT))
    for k in range(3):
        fa.add(torus(0.15, 0.012, 32, 8, GLOW if k == 1 else CHROME).at(-0.64, 1.02 + k * 0.05, 0))
    fa.add(core((-0.64, 1.18, 0.15), 0.035, CHROME, GLOW, cage=False))
    sym(P, 'Antebrazo.L', fa)
    put(P, 'Mano.L', fist((-0.64, 0.92, 0), 1.3, -1, PAINT, FRAME, CHROME, palm_glow=True))
    put(P, 'Mano.R', fist((0.64, 0.92, 0), 1.3, 1, PAINT, FRAME, CHROME, palm_glow=True))
    sym(P, 'Muslo.L', shell(0.56, 0.9, -0.25, 0, 0.115, 0.125, 0.14, 0.14, 3.5, FRAME))
    sym(P, 'Muslo.L', extrude([(-0.12, 0.16), (0.12, 0.16), (0.1, -0.16), (-0.1, -0.16)], 0.045, 0.012, PAINT).at(-0.25, 0.74, 0.14))
    sym(P, 'Muslo.L', extrude([(-0.1, 0.05), (0.1, 0.05), (0.1, -0.05), (-0.1, -0.05)], 0.045, 0.012, FRAME).at(-0.25, 0.86, 0.15))
    sym(P, 'Pierna.L', hinge((-0.25, 0.52, 0.02), 0.065, 0.23))
    sym(P, 'Pierna.L', shell(0.18, 0.48, -0.25, 0.0, 0.125, 0.135, 0.115, 0.125, 3.6, PAINT))
    sym(P, 'Pierna.L', torus(0.135, 0.01, 30, 6, GLOW).at(-0.25, 0.3, 0.0))
    sym(P, 'Pierna.L', piston((-0.36, 0.48, -0.08), (-0.34, 0.22, -0.07), 0.02))
    f, tt = boot((-0.25, 0.15, 0), (-0.25, 0.06, 0.2), 0.095, 0.095, 0.4, PAINT, FRAME, heavy=True)
    sym(P, 'Pie.L', f)
    sym(P, 'Punta.L', tt)
    return P


BUILDERS = dict(titan=titan, volt=volt, pyrax=pyrax, frost=frost, spectre=spectre, gravitas=gravitas)
BASE = dict(titan='Remache', volt='Vertice', pyrax='Remache', frost='Vertice', spectre='Vertice', gravitas='Remache')

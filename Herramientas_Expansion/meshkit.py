"""Mini motor de modelado hard-surface en numpy (metros, Y arriba, Z adelante, X derecha)."""
import numpy as np

PAINT, FRAME, CHROME, RUBBER, GLOW, GLASS = 0, 1, 2, 3, 4, 5


class Mesh:
    def __init__(self, V=None, N=None, F=None, M=None):
        self.V = np.zeros((0, 3)) if V is None else np.asarray(V, float)
        self.N = np.zeros((0, 3)) if N is None else np.asarray(N, float)
        self.F = np.zeros((0, 3), int) if F is None else np.asarray(F, int)
        self.M = np.zeros(len(self.F), int) if M is None else np.asarray(M, int)

    def copy(self):
        return Mesh(self.V.copy(), self.N.copy(), self.F.copy(), self.M.copy())

    def mat(self, m):
        self.M = np.full(len(self.F), m, int)
        return self

    def add(self, o):
        if o is None or len(o.F) == 0:
            return self
        off = len(self.V)
        self.V = np.vstack([self.V, o.V])
        self.N = np.vstack([self.N, o.N])
        self.F = np.vstack([self.F, o.F + off])
        self.M = np.concatenate([self.M, o.M])
        return self

    def xf(self, R=None, t=(0, 0, 0), s=None):
        V, N = self.V, self.N
        if s is not None:
            s = np.asarray(s, float) * np.ones(3)
            V = V * s
            N = N / s
            N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
            if np.prod(s) < 0:
                self.F = self.F[:, ::-1]
        if R is not None:
            V = V @ R.T
            N = N @ R.T
        self.V = V + np.asarray(t, float)
        self.N = N
        return self

    def rot(self, x=0, y=0, z=0, t=(0, 0, 0)):
        return self.xf(R=euler(x, y, z), t=t)

    def at(self, x, y, z):
        return self.xf(t=(x, y, z))

    def mirror(self):
        m = self.copy()
        m.V[:, 0] *= -1
        m.N[:, 0] *= -1
        m.F = m.F[:, ::-1].copy()
        return m

    def bend_taper(self, tx=0.0, tz=0.0, axis_lo=None, axis_hi=None):
        """estrecha en X/Z según la altura (1+t en la parte alta)"""
        y = self.V[:, 1]
        lo = y.min() if axis_lo is None else axis_lo
        hi = y.max() if axis_hi is None else axis_hi
        u = (y - lo) / max(hi - lo, 1e-6) * 2 - 1
        c = self.V.mean(0)
        self.V[:, 0] = c[0] + (self.V[:, 0] - c[0]) * (1 + tx * u)
        self.V[:, 2] = c[2] + (self.V[:, 2] - c[2]) * (1 + tz * u)
        return self


def euler(x=0, y=0, z=0):
    x, y, z = np.radians([x, y, z])
    Rx = np.array([[1, 0, 0], [0, np.cos(x), -np.sin(x)], [0, np.sin(x), np.cos(x)]])
    Ry = np.array([[np.cos(y), 0, np.sin(y)], [0, 1, 0], [-np.sin(y), 0, np.cos(y)]])
    Rz = np.array([[np.cos(z), -np.sin(z), 0], [np.sin(z), np.cos(z), 0], [0, 0, 1]])
    return Ry @ Rx @ Rz


def merge(*ms):
    out = Mesh()
    for m in ms:
        if isinstance(m, (list, tuple)):
            for k in m:
                out.add(k)
        else:
            out.add(m)
    return out


def recompute_normals(m, flat=False):
    a, b, c = m.V[m.F[:, 0]], m.V[m.F[:, 1]], m.V[m.F[:, 2]]
    fn = np.cross(b - a, c - a)
    if flat:
        V = m.V[m.F.reshape(-1)]
        N = np.repeat(fn / (np.linalg.norm(fn, axis=1, keepdims=True) + 1e-12), 3, axis=0)
        return Mesh(V, N, np.arange(len(V)).reshape(-1, 3), m.M.copy())
    N = np.zeros_like(m.V)
    for k in range(3):
        np.add.at(N, m.F[:, k], fn)
    N /= np.linalg.norm(N, axis=1, keepdims=True) + 1e-12
    m.N = N
    return m


# ------------------------------------------------------------------ primitivas
def rbox(hx, hy, hz, r=0.015, nb=2, mat=PAINT):
    """caja con bordes biselados redondeados (semiejes)"""
    r = min(r, hx * 0.95, hy * 0.95, hz * 0.95)
    h = np.array([hx, hy, hz])

    def ax(hh):
        if nb <= 0:
            return np.array([-hh, hh])
        a = np.linspace(-hh, -hh + r, nb + 1)
        return np.concatenate([a, -a[::-1]])
    Vs, Ns, Fs = [], [], []
    off = 0
    for axis in range(3):
        for sgn in (-1, 1):
            u_ax, v_ax = [(1, 2), (2, 0), (0, 1)][axis]
            us, vs = ax(h[u_ax]), ax(h[v_ax])
            U, Vv = np.meshgrid(us, vs, indexing='ij')
            P = np.zeros(U.shape + (3,))
            P[..., axis] = sgn * h[axis]
            P[..., u_ax] = U
            P[..., v_ax] = Vv
            P = P.reshape(-1, 3)
            inner = np.clip(P, -(h - r), h - r)
            d = P - inner
            dn = d / (np.linalg.norm(d, axis=1, keepdims=True) + 1e-12)
            out = inner + dn * r
            nu, nv = len(us), len(vs)
            idx = np.arange(nu * nv).reshape(nu, nv) + off
            q = []
            for i in range(nu - 1):
                for j in range(nv - 1):
                    a, b, c, dd = idx[i, j], idx[i + 1, j], idx[i + 1, j + 1], idx[i, j + 1]
                    if sgn > 0:
                        q += [(a, b, c), (a, c, dd)]
                    else:
                        q += [(a, c, b), (a, dd, c)]
            Vs.append(out)
            Ns.append(dn)
            Fs.append(np.array(q))
            off += len(out)
    m = Mesh(np.vstack(Vs), np.vstack(Ns), np.vstack(Fs))
    return fix_winding(m).mat(mat)


def fix_winding(m):
    """orienta cada triángulo con su normal de vértice (CCW visto desde fuera, convención de la herramienta)"""
    a, b, c = m.V[m.F[:, 0]], m.V[m.F[:, 1]], m.V[m.F[:, 2]]
    fn = np.cross(b - a, c - a)
    nn = m.N[m.F[:, 0]] + m.N[m.F[:, 1]] + m.N[m.F[:, 2]]
    flip = np.einsum('ij,ij->i', fn, nn) < 0
    m.F[flip] = m.F[flip][:, ::-1]
    return m


def lathe(profile, seg=24, mat=CHROME, a0=0.0, a1=360.0, smooth=True, caps=True):
    """sólido de revolución alrededor de Y; profile = [(radio, y), ...] de abajo arriba"""
    prof = np.asarray(profile, float)
    full = abs(a1 - a0) >= 359.9
    n = seg if full else seg + 1
    ang = np.radians(np.linspace(a0, a1, seg + 1)[:n])
    V, N = [], []
    # normales del perfil
    tang = np.gradient(prof, axis=0)
    pn = np.stack([tang[:, 1], -tang[:, 0]], 1)
    pn /= np.linalg.norm(pn, axis=1, keepdims=True) + 1e-12
    for (rr, yy), (nr, ny) in zip(prof, pn):
        for a in ang:
            V.append((rr * np.sin(a), yy, rr * np.cos(a)))
            N.append((nr * np.sin(a), ny, nr * np.cos(a)))
    V = np.array(V)
    N = np.array(N)
    F = []
    L = len(prof)
    for i in range(L - 1):
        for j in range(seg):
            j1 = (j + 1) % n if full else j + 1
            a, b, c, d = i * n + j, i * n + j1, (i + 1) * n + j1, (i + 1) * n + j
            F += [(a, b, c), (a, c, d)]
    m = Mesh(V, N, np.array(F))
    # tapas planas si el perfil no cierra en el eje
    for k, sgn in ((0, -1), (L - 1, 1)):
        if caps and prof[k][0] > 1e-4:
            ring = np.arange(n) + k * n
            cv = len(m.V)
            m.V = np.vstack([m.V, [[0, prof[k][1], 0]], m.V[ring]])
            m.N = np.vstack([m.N, np.tile([[0, sgn, 0]], (n + 1, 1))])
            fc = [(cv, cv + 1 + j, cv + 1 + ((j + 1) % n if full else j + 1)) for j in range(seg)]
            m.F = np.vstack([m.F, np.array(fc)])
    m.M = np.zeros(len(m.F), int)
    m = fix_winding(m)
    if not smooth:
        m = recompute_normals(m, flat=True)
    return m.mat(mat)


def cyl(r, h, seg=20, bevel=0.006, mat=CHROME):
    b = min(bevel, r * 0.4, h * 0.3)
    p = [(0, -h / 2), (r - b, -h / 2), (r, -h / 2 + b), (r, h / 2 - b), (r - b, h / 2), (0, h / 2)]
    return lathe(p, seg, mat)


def tube(r_in, r_out, h, seg=24, mat=FRAME):
    p = [(r_in, -h / 2), (r_out, -h / 2), (r_out, h / 2), (r_in, h / 2), (r_in, -h / 2)]
    return lathe(p, seg, mat, caps=False)


def sphere(r, seg=20, rings=12, mat=GLOW):
    t = np.linspace(-np.pi / 2, np.pi / 2, rings + 1)
    return lathe([(r * np.cos(a), r * np.sin(a)) for a in t], seg, mat)


def torus(R, r, seg=36, sides=12, mat=FRAME):
    a = np.linspace(0, 2 * np.pi, sides + 1)
    return lathe([(R + r * np.cos(x), r * np.sin(x)) for x in a], seg, mat, caps=False)


def superellipse(a, b, n, k=24):
    t = np.linspace(0, 2 * np.pi, k, endpoint=False)
    c, s = np.cos(t), np.sin(t)
    x = a * np.sign(s) * np.abs(s) ** (2 / n)
    z = b * np.sign(c) * np.abs(c) ** (2 / n)
    return np.stack([x, z], 1)


def loft(sections, k=28, mat=PAINT, caps=True):
    """sections: [(y, a, b, n, cx, cz)] de abajo arriba; sección superelíptica en XZ"""
    rings = []
    for (y, a, b, n, cx, cz) in sections:
        p = superellipse(a, b, n, k)
        rings.append(np.stack([p[:, 0] + cx, np.full(k, y), p[:, 1] + cz], 1))
    V = np.vstack(rings)
    F = []
    for i in range(len(rings) - 1):
        for j in range(k):
            a_, b_ = i * k + j, i * k + (j + 1) % k
            c_, d_ = (i + 1) * k + (j + 1) % k, (i + 1) * k + j
            F += [(a_, c_, b_), (a_, d_, c_)]
    m = Mesh(V, np.zeros_like(V), np.array(F))
    if caps:
        for i, sgn in ((0, -1), (len(rings) - 1, 1)):
            cv = len(m.V)
            ctr = rings[i].mean(0)
            m.V = np.vstack([m.V, [ctr]])
            fc = [(cv, i * k + j, i * k + (j + 1) % k) if sgn < 0 else (cv, i * k + (j + 1) % k, i * k + j) for j in range(k)]
            m.F = np.vstack([m.F, np.array(fc)])
    m.M = np.zeros(len(m.F), int)
    m = recompute_normals(m)
    # orienta hacia fuera respecto al eje del loft
    ctr = m.V.mean(0)
    a, b, c = m.V[m.F[:, 0]], m.V[m.F[:, 1]], m.V[m.F[:, 2]]
    fn = np.cross(b - a, c - a)
    out = (a + b + c) / 3 - ctr
    out[:, 1] *= 0.15
    if np.mean(np.einsum('ij,ij->i', fn, out) < 0) > 0.5:
        m.F = m.F[:, ::-1]
        m = recompute_normals(m)
    return m.mat(mat)


def _tri_concave(poly):
    """ear clipping (poly CCW en 2D)"""
    idx = list(range(len(poly)))
    tris = []

    def area(a, b, c):
        return (b[0] - a[0]) * (c[1] - a[1]) - (c[0] - a[0]) * (b[1] - a[1])

    def inside(p, a, b, c):
        return area(a, b, p) >= 0 and area(b, c, p) >= 0 and area(c, a, p) >= 0
    guard = 0
    while len(idx) > 3 and guard < 5000:
        guard += 1
        ok = False
        for i in range(len(idx)):
            ia, ib, ic = idx[i - 1], idx[i], idx[(i + 1) % len(idx)]
            a, b, c = poly[ia], poly[ib], poly[ic]
            if area(a, b, c) <= 1e-12:
                continue
            if any(inside(poly[j], a, b, c) for j in idx if j not in (ia, ib, ic)):
                continue
            tris.append((ia, ib, ic))
            idx.pop(i)
            ok = True
            break
        if not ok:
            break
    if len(idx) == 3:
        tris.append(tuple(idx))
    return tris


def _offset(poly, d):
    n = len(poly)
    out = []
    for i in range(n):
        p0, p1, p2 = poly[i - 1], poly[i], poly[(i + 1) % n]
        e1 = p1 - p0
        e2 = p2 - p1
        n1 = np.array([e1[1], -e1[0]]) / (np.linalg.norm(e1) + 1e-12)
        n2 = np.array([e2[1], -e2[0]]) / (np.linalg.norm(e2) + 1e-12)
        bis = n1 + n2
        bis /= np.linalg.norm(bis) + 1e-12
        cosv = max(np.dot(bis, n1), 0.35)
        out.append(p1 - bis * d / cosv)
    return np.array(out)


def extrude(poly, depth, chamfer=0.008, mat=PAINT):
    """placa: polígono 2D (XY, CCW) con grosor en Z y aristas achaflanadas; sombreado plano"""
    poly = np.asarray(poly, float)
    s = 0.5 * np.sum(poly[:, 0] * np.roll(poly[:, 1], -1) - np.roll(poly[:, 0], -1) * poly[:, 1])
    if s < 0:
        poly = poly[::-1]
    c = min(chamfer, depth * 0.45)
    inner = _offset(poly, c)
    z0, z1 = depth / 2, depth / 2 - c
    tris = _tri_concave(inner)
    n = len(poly)
    V = []
    F = []

    def quad(a, b, cc, d):
        k = len(V)
        V.extend([a, b, cc, d])
        F.extend([(k, k + 1, k + 2), (k, k + 2, k + 3)])
    # caras delantera y trasera
    for sgn in (1, -1):
        k = len(V)
        for p in inner:
            V.append((p[0], p[1], sgn * z0))
        for (a, b, cc) in tris:
            F.append((k + a, k + b, k + cc) if sgn > 0 else (k + a, k + cc, k + b))
    for i in range(n):
        j = (i + 1) % n
        o0, o1 = poly[i], poly[j]
        i0, i1 = inner[i], inner[j]
        quad((o0[0], o0[1], -z1), (o1[0], o1[1], -z1), (o1[0], o1[1], z1), (o0[0], o0[1], z1))
        quad((o0[0], o0[1], z1), (o1[0], o1[1], z1), (i1[0], i1[1], z0), (i0[0], i0[1], z0))
        quad((i0[0], i0[1], -z0), (i1[0], i1[1], -z0), (o1[0], o1[1], -z1), (o0[0], o0[1], -z1))
    m = Mesh(np.array(V), np.zeros((len(V), 3)), np.array(F))
    m = recompute_normals(m, flat=True)
    # orienta hacia fuera
    ctr = m.V.mean(0)
    a, b, cc = m.V[m.F[:, 0]], m.V[m.F[:, 1]], m.V[m.F[:, 2]]
    fn = np.cross(b - a, cc - a)
    flip = np.einsum('ij,ij->i', fn, (a + b + cc) / 3 - ctr) < 0
    m.F[flip] = m.F[flip][:, ::-1]
    m = recompute_normals(m, flat=True)
    return m.mat(mat)


def sweep(points, r, seg=10, mat=RUBBER, samples=None):
    """tubo (cable) a lo largo de una curva Catmull-Rom"""
    P = np.asarray(points, float)
    if samples is None:
        samples = max(8, 6 * len(P))
    pts = []
    Pp = np.vstack([P[0], P, P[-1]])
    for i in range(1, len(Pp) - 2):
        for t in np.linspace(0, 1, max(2, samples // (len(P) - 1)), endpoint=False):
            p0, p1, p2, p3 = Pp[i - 1], Pp[i], Pp[i + 1], Pp[i + 2]
            pts.append(0.5 * ((2 * p1) + (-p0 + p2) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t * t + (-p0 + 3 * p1 - 3 * p2 + p3) * t ** 3))
    pts.append(P[-1])
    pts = np.array(pts)
    T = np.gradient(pts, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True) + 1e-12
    ref = np.array([0, 0, 1.0]) if abs(T[0][2]) < 0.9 else np.array([1.0, 0, 0])
    V, N = [], []
    nprev = np.cross(T[0], ref)
    nprev /= np.linalg.norm(nprev)
    for p, t in zip(pts, T):
        nrm = nprev - t * np.dot(nprev, t)
        nrm /= np.linalg.norm(nrm) + 1e-12
        bn = np.cross(t, nrm)
        nprev = nrm
        for a in np.linspace(0, 2 * np.pi, seg, endpoint=False):
            d = nrm * np.cos(a) + bn * np.sin(a)
            V.append(p + d * r)
            N.append(d)
    F = []
    L = len(pts)
    for i in range(L - 1):
        for j in range(seg):
            a, b = i * seg + j, i * seg + (j + 1) % seg
            c, d = (i + 1) * seg + (j + 1) % seg, (i + 1) * seg + j
            F += [(a, b, c), (a, c, d)]
    return fix_winding(Mesh(np.array(V), np.array(N), np.array(F))).mat(mat)


def bolts(points, r=0.012, h=0.008, normal=(0, 0, 1), mat=CHROME):
    out = Mesh()
    nz = np.asarray(normal, float)
    nz /= np.linalg.norm(nz)
    R = rot_from_y(nz)
    for p in points:
        b = lathe([(0, 0), (r, 0), (r, h * 0.5), (r * 0.7, h), (0, h)], 8, mat)
        out.add(b.xf(R=R, t=p))
    return out


def rot_from_y(d):
    d = np.asarray(d, float)
    d /= np.linalg.norm(d)
    y = np.array([0, 1.0, 0])
    v = np.cross(y, d)
    s = np.linalg.norm(v)
    c = np.dot(y, d)
    if s < 1e-8:
        return np.eye(3) if c > 0 else np.diag([1, -1, -1.0])
    vx = np.array([[0, -v[2], v[1]], [v[2], 0, -v[0]], [-v[1], v[0], 0]])
    return np.eye(3) + vx + vx @ vx * ((1 - c) / s ** 2)


def between(m_along_y, a, b):
    """coloca una pieza modelada a lo largo de +Y (centrada) entre los puntos a y b"""
    a = np.asarray(a, float)
    b = np.asarray(b, float)
    d = b - a
    L = np.linalg.norm(d)
    return m_along_y.xf(R=rot_from_y(d), t=(a + b) / 2), L


def piston(a, b, r=0.035, mat_body=FRAME, mat_rod=CHROME):
    a = np.asarray(a, float)
    b = np.asarray(b, float)
    L = np.linalg.norm(b - a)
    body = lathe([(0, 0), (r * 1.15, 0), (r * 1.15, 0.025), (r, 0.03), (r, L * 0.55), (r * 1.1, L * 0.56), (r * 1.1, L * 0.6), (r * 0.5, L * 0.61), (0, L * 0.61)], 16, mat_body)
    rod = lathe([(0, L * 0.58), (r * 0.45, L * 0.58), (r * 0.45, L - 0.03), (r * 0.9, L - 0.03), (r * 0.9, L), (0, L)], 12, mat_rod)
    eye_a = tube(r * 0.4, r * 1.0, r * 1.2, 12, mat_rod).rot(z=90)
    eye_b = eye_a.copy().at(0, L, 0)
    m = merge(body, rod, eye_a, eye_b)
    return m.xf(R=rot_from_y(b - a), t=a)


def slats(n, w, h, d, gap, axis='y', mat=FRAME):
    out = Mesh()
    for i in range(n):
        off = (i - (n - 1) / 2) * gap
        s = rbox(w / 2, h / 2, d / 2, r=min(h, d) * 0.3, nb=1, mat=mat)
        out.add(s.at(0, off, 0) if axis == 'y' else s.at(off, 0, 0))
    return out


def finger(length, r, curl=(30, 60, 50), mat=FRAME, joint_mat=CHROME):
    """dedo mecánico de 3 falanges a lo largo de -Y, curvado hacia +Z (palma)"""
    seg = [length * 0.42, length * 0.33, length * 0.25]
    out = Mesh()
    p = np.zeros(3)
    ang = 0.0
    for i, L in enumerate(seg):
        ang += curl[i]
        d = np.array([0, -np.cos(np.radians(ang)), np.sin(np.radians(ang))])
        ph = rbox(r, L / 2, r * 0.95, r=r * 0.45, nb=1, mat=mat)
        ph.xf(R=rot_from_y(-d))
        out.add(ph.at(*(p + d * L / 2)))
        out.add(sphere(r * 0.9, 8, 6, joint_mat).at(*p))
        p = p + d * L
    return out

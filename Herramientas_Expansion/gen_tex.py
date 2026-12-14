"""Texturas PBR tileables (2048) para la pintura de cada robot + goma; formato HDRP (máscara: R metal, G AO, B detalle, A suavidad)."""
import os
import numpy as np
import cv2

OUT = '/home/claude/build/tex'
os.makedirs(OUT, exist_ok=True)
S = 2048


def pnoise(rng, size, scale, octaves=4):
    """ruido periódico (tileable) por filtrado en frecuencia"""
    out = np.zeros((size, size), np.float32)
    amp = 1.0
    fx = np.fft.fftfreq(size)[:, None]
    fy = np.fft.fftfreq(size)[None, :]
    f = np.sqrt(fx * fx + fy * fy) * size
    for o in range(octaves):
        w = rng.standard_normal((size, size)).astype(np.float32)
        sc = scale * (2 ** o)
        filt = np.exp(-(f / sc) ** 2)
        n = np.real(np.fft.ifft2(np.fft.fft2(w) * filt)).astype(np.float32)
        n /= n.std() + 1e-6
        out += n * amp
        amp *= 0.5
    out /= out.std() + 1e-6
    return out


def panels(rng, size, n_cols=4):
    """juntas de paneles y remaches en una rejilla irregular tileable"""
    seam = np.zeros((size, size), np.float32)
    rivet = np.zeros((size, size), np.float32)
    cell = size // n_cols
    for i in range(n_cols):
        y0 = i * cell
        cv2.line(seam, (0, y0), (size, y0), 1.0, 5)
        xs = sorted(rng.choice(np.arange(1, 8), size=rng.integers(1, 3), replace=False) * (size // 8))
        for x in [0] + list(xs):
            cv2.line(seam, (int(x), y0), (int(x), y0 + cell), 1.0, 5)
            for k in range(1, 4):
                yy = y0 + k * cell // 4
                for dx in (-16, 16):
                    cv2.circle(rivet, (int(x + dx) % size, int(yy)), 7, 1.0, -1)
        # tapa de inspección
        if rng.random() < 0.7:
            cx, cy = int(rng.integers(cell // 3, size - cell // 3)), y0 + cell // 2
            w, h = int(rng.integers(90, 220)), int(rng.integers(60, 140))
            cv2.rectangle(seam, (cx - w, cy - h), (cx + w, cy + h), 0.7, 4)
            for (px, py) in [(cx - w + 14, cy - h + 14), (cx + w - 14, cy - h + 14), (cx - w + 14, cy + h - 14), (cx + w - 14, cy + h - 14)]:
                cv2.circle(rivet, (px % size, py % size), 6, 1.0, -1)
    seam = cv2.GaussianBlur(seam, (0, 0), 2.0)
    rivet = cv2.GaussianBlur(rivet, (0, 0), 2.5)
    return seam, rivet


def scratches(rng, size, n, length=(30, 260), width=(1, 3)):
    m = np.zeros((size, size), np.float32)
    for _ in range(n):
        x, y = rng.integers(0, size, 2)
        a = rng.uniform(0, np.pi)
        L = rng.uniform(*length)
        x2, y2 = int(x + np.cos(a) * L), int(y + np.sin(a) * L)
        cv2.line(m, (int(x), int(y)), (x2, y2), float(rng.uniform(0.5, 1.0)), int(rng.integers(*width)))
    # repliegue para tileado
    m = np.maximum(m, np.roll(m, size // 2, 0) * 0)
    return cv2.GaussianBlur(m, (0, 0), 0.8)


def normal_from_height(h, strength):
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) * 0.5 * strength
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) * 0.5 * strength
    n = np.stack([-gx, -gy, np.ones_like(h)], -1)
    n /= np.linalg.norm(n, axis=-1, keepdims=True)
    return n


STYLE = {
    'titan': dict(color=(0.86, 0.42, 0.16), wear=0.9, grime=0.55, smooth=0.48, scr=900, hazard=False, soot=0.0, frost=0.0, metal=0.25),
    'volt': dict(color=(0.14, 0.42, 0.95), wear=0.25, grime=0.15, smooth=0.72, scr=180, hazard=False, soot=0.0, frost=0.0, metal=0.35),
    'pyrax': dict(color=(0.72, 0.12, 0.06), wear=0.6, grime=0.3, smooth=0.5, scr=500, hazard=False, soot=0.75, frost=0.0, metal=0.3),
    'frost': dict(color=(0.9, 0.93, 0.97), wear=0.2, grime=0.05, smooth=0.78, scr=140, hazard=False, soot=0.0, frost=0.7, metal=0.2),
    'spectre': dict(color=(0.16, 0.16, 0.19), wear=0.3, grime=0.2, smooth=0.3, scr=260, hazard=False, soot=0.0, frost=0.0, metal=0.15),
    'gravitas': dict(color=(0.11, 0.1, 0.13), wear=0.4, grime=0.25, smooth=0.6, scr=320, hazard=False, soot=0.0, frost=0.0, metal=0.55),
}


def make_paint(rid, seed):
    st = STYLE[rid]
    rng = np.random.default_rng(seed)
    base = np.array(st['color'], np.float32)
    low = pnoise(rng, S, 6, 3)
    mid = pnoise(rng, S, 40, 3)
    seam, rivet = panels(rng, S, 4)
    scr = scratches(rng, S, st['scr'])
    chips = np.clip((pnoise(rng, S, 60, 3) - (2.3 - st['wear'])) * 2.0, 0, 1)
    worn = np.clip(scr * st['wear'] + chips, 0, 1)
    col = base[None, None, :] * (1 + 0.06 * low[..., None] + 0.025 * mid[..., None])
    grime = np.clip(pnoise(rng, S, 10, 4) * 0.5 + 0.2, 0, 1) * st['grime']
    col *= (1 - 0.35 * grime[..., None])
    col *= (1 - 0.45 * seam[..., None])
    if st['hazard']:
        # franjas de peligro en una banda del tile
        yy, xx = np.mgrid[0:S, 0:S]
        band = (yy > S * 0.78) & (yy < S * 0.84)
        stripe = ((xx + yy) // 48) % 2 == 0
        hz = np.where(stripe, 1.0, 0.0)
        col[band] = np.where(hz[band][:, None] > 0, np.array([0.9, 0.7, 0.08]), np.array([0.05, 0.05, 0.05]))
    if st['soot'] > 0:
        soot = np.clip(pnoise(rng, S, 5, 4) * 0.6 + 0.1, 0, 1) * st['soot']
        col = col * (1 - 0.6 * soot[..., None]) + np.array([0.03, 0.02, 0.02]) * 0.6 * soot[..., None]
    if st['frost'] > 0:
        fr = np.clip(pnoise(rng, S, 120, 2) * 0.6 + pnoise(rng, S, 12, 3) * 0.4 - 0.4, 0, 1) * st['frost']
        col = col * (1 - 0.5 * fr[..., None]) + np.array([0.85, 0.95, 1.0]) * 0.5 * fr[..., None]
    bare = np.array([0.55, 0.55, 0.56], np.float32)
    col = col * (1 - worn[..., None]) + bare * worn[..., None]
    col = np.clip(col, 0, 1)
    # relieve -> normal
    h = -seam * 1.0 + rivet * 0.9 - scr * 0.25 - chips * 0.35 + mid * 0.02 + pnoise(rng, S, 400, 1) * 0.015
    n = normal_from_height(h.astype(np.float32), 3.0)
    # máscara HDRP
    metal = st['metal'] * (1 - worn) + 0.95 * worn
    ao = np.clip(1 - seam * 0.5 - grime * 0.2, 0, 1)
    smooth = np.clip(st['smooth'] + 0.06 * mid - 0.25 * grime + 0.15 * worn - 0.1 * (seam > 0.3), 0.05, 0.95)
    return col, n, np.stack([metal, ao, np.zeros_like(ao), smooth], -1)


def save_rgb(name, rgb, srgb=True):
    x = np.clip(rgb, 0, 1)
    if srgb:
        x = x ** (1 / 2.2)
    cv2.imwrite(f'{OUT}/{name}.png', (x[..., ::-1] * 255 + 0.5).astype(np.uint8))


def save_normal(name, n):
    x = n * 0.5 + 0.5
    cv2.imwrite(f'{OUT}/{name}.png', (x[..., ::-1] * 255 + 0.5).astype(np.uint8))


def save_mask(name, m):
    x = np.clip(m, 0, 1)
    rgba = (x * 255 + 0.5).astype(np.uint8)
    cv2.imwrite(f'{OUT}/{name}.png', rgba[..., [2, 1, 0, 3]])


def make_rubber():
    rng = np.random.default_rng(99)
    s = 1024
    n1 = pnoise(rng, s, 200, 2)
    ridges = (np.sin(np.arange(s) / s * 2 * np.pi * 48)[:, None] * np.ones((1, s))).astype(np.float32)
    col = np.full((s, s, 3), 0.045, np.float32) * (1 + 0.15 * n1[..., None])
    nrm = normal_from_height(ridges * 0.6 + n1 * 0.05, 2.0)
    mask = np.stack([np.zeros((s, s)), np.ones((s, s)), np.zeros((s, s)), 0.25 + 0.05 * n1], -1)
    save_rgb('Goma_Exp_Color', col, srgb=False)
    save_normal('Goma_Exp_Normal', nrm)
    save_mask('Goma_Exp_Mascara', mask)


if __name__ == '__main__':
    for i, rid in enumerate(STYLE):
        c, n, m = make_paint(rid, 1000 + i)
        P = rid.capitalize()
        save_rgb(f'{P}_Pintura_Color', c, srgb=False)
        save_normal(f'{P}_Pintura_Normal', n)
        save_mask(f'{P}_Pintura_Mascara', m)
        print(rid, flush=True)
    make_rubber()

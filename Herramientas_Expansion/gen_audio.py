"""Sonidos de los 6 robots nuevos: mecánica derivada de los originales con timbre propio + efectos sintetizados."""
import os
import re
import glob
import hashlib
import numpy as np
from scipy.io import wavfile
from scipy import signal

A = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/'
AUD = A + 'Resources/audio/'
SR = 44100
rng = np.random.default_rng(7)
META = open(AUD + 'Remache_Paso_1.wav.meta').read()


def guid(name):
    return hashlib.md5(('ironfighters-expansion:audio:' + name).encode()).hexdigest()


def load(path):
    sr, x = wavfile.read(path)
    x = x.astype(np.float32) / 32768.0
    if x.ndim == 1:
        x = np.stack([x, x], 1)
    if sr != SR:
        n = int(len(x) * SR / sr)
        x = signal.resample(x, n, axis=0)
    return x


def save(name, x):
    x = np.asarray(x, np.float32)
    if x.ndim == 1:
        x = np.stack([x, x], 1)
    peak = np.max(np.abs(x)) + 1e-9
    if peak > 0.97:
        x = x * (0.97 / peak)
    # rampa corta para evitar clics
    r = min(64, len(x) // 4)
    if r > 0:
        x[:r] *= np.linspace(0, 1, r)[:, None]
        x[-r:] *= np.linspace(1, 0, r)[:, None]
    wavfile.write(AUD + name + '.wav', SR, (x * 32767).astype(np.int16))
    m = re.sub(r'guid: \w+', 'guid: ' + guid(name), META)
    open(AUD + name + '.wav.meta', 'w').write(m)


def group(name):
    fs = sorted(glob.glob(AUD + name + '_*.wav'), key=lambda f: int(re.search(r'_(\d+)\.wav$', f).group(1)) if re.search(r'_(\d+)\.wav$', f) else 0)
    fs = [f for f in fs if re.fullmatch(re.escape(name) + r'_\d+\.wav', os.path.basename(f))]
    if not fs and os.path.exists(AUD + name + '.wav'):
        fs = [AUD + name + '.wav']
    return fs


def lp(x, f, o=2):
    b, a = signal.butter(o, min(f / (SR / 2), 0.99), 'low')
    return signal.lfilter(b, a, x, axis=0)


def hp(x, f, o=2):
    b, a = signal.butter(o, min(f / (SR / 2), 0.99), 'high')
    return signal.lfilter(b, a, x, axis=0)


def bp(x, lo, hi, o=2):
    b, a = signal.butter(o, [lo / (SR / 2), min(hi / (SR / 2), 0.99)], 'band')
    return signal.lfilter(b, a, x, axis=0)


def pitch(x, k):
    n = max(8, int(len(x) / k))
    return signal.resample(x, n, axis=0)


def env(n, a=0.005, d=0.3, shape=3.0):
    t = np.arange(n) / SR
    att = np.clip(t / max(a, 1e-4), 0, 1)
    dec = np.exp(-np.maximum(t - a, 0) / max(d, 1e-4) * shape / 3)
    return att * dec


def noise(n):
    return rng.standard_normal(n).astype(np.float32)


def T(d):
    return np.arange(int(d * SR)) / SR


def st(x, w=0.15):
    """estéreo con leve retardo"""
    d = int(0.006 * SR)
    L = x
    R = np.concatenate([np.zeros(d), x[:-d]]) * (1 - w) + x * w
    return np.stack([L, R], 1)


def mix(*parts):
    n = max(len(p) for p in parts)
    out = np.zeros((n, 2), np.float32)
    for p in parts:
        if p.ndim == 1:
            p = np.stack([p, p], 1)
        out[:len(p)] += p
    return out


# ----------------------------------------------------------- timbres por robot
def color(x, robot):
    if robot == 'Titan':
        y = pitch(x, 0.8)
        y = y + 0.35 * lp(y, 180)
        return np.tanh(y * 1.4) * 0.8
    if robot == 'Pyrax':
        y = pitch(x, 0.93)
        c = noise(len(y)) * (rng.random(len(y)) > 0.995) * 0.6
        return y + st(lp(c, 3000))[:len(y)] * 0.25
    if robot == 'Gravitas':
        y = pitch(x, 0.86)
        d = int(0.004 * SR)
        mod = 0.5 + 0.5 * np.sin(2 * np.pi * 0.7 * np.arange(len(y)) / SR)
        sh = np.concatenate([np.zeros((d, 2)), y[:-d]])
        return (y + sh * mod[:, None] * 0.7) * 0.7
    if robot == 'Volt':
        y = pitch(x, 1.14)
        t = np.arange(len(y)) / SR
        buzz = signal.sawtooth(2 * np.pi * 120 * t) * 0.04 * np.abs(y[:, 0]).max()
        return y + st(hp(buzz, 400))[:len(y)]
    if robot == 'Frost':
        y = pitch(x, 1.06)
        sh = hp(noise(len(y)), 6000) * 0.04 * env(len(y), 0.001, 0.4)
        return y + st(sh)[:len(y)]
    if robot == 'Spectre':
        y = pitch(x, 1.09)
        y = lp(y, 5000)
        d = int(0.09 * SR)
        echo = np.concatenate([np.zeros((d, 2)), y[:-d]]) * 0.35
        return y + echo
    return x


BASE = {'Titan': 'Remache', 'Pyrax': 'Remache', 'Gravitas': 'Remache', 'Volt': 'Vertice', 'Frost': 'Vertice', 'Spectre': 'Vertice'}
MECH = ['Alarma', 'AlarmaCritica', 'Arranque', 'Aterriza', 'Aturdido', 'Brazo', 'Contrapeso', 'Desequilibrio', 'Esquiva', 'Estabiliza',
        'Frenado', 'Giro', 'Guardia', 'Levantada', 'Motor', 'Paso', 'ServoBucle', 'ServoCorto', 'SuperEjecucion', 'SuperEnergia',
        'SuperFin', 'SuperLista', 'Victoria', 'Hidraulica']


# ----------------------------------------------------------- síntesis temática
def s_zap(d=0.35, k=1.0):
    n = int(d * SR)
    t = T(d)
    x = np.zeros(n)
    for _ in range(int(14 * k)):
        p = rng.integers(0, max(1, n - 800))
        L = rng.integers(80, 700)
        x[p:p + L] += noise(L)[:len(x[p:p + L])] * rng.uniform(0.4, 1.0)
    chirp = signal.chirp(t, 2400, d, 300) * 0.4
    y = hp(x, 1500) * 0.7 + chirp * env(n, 0.001, d * 0.4)
    return st(np.tanh(y * 1.6) * env(n, 0.001, d * 0.6))


def s_boom(d=1.2, f0=90, f1=32, k=1.0):
    n = int(d * SR)
    t = T(d)
    ph = 2 * np.pi * np.cumsum(np.linspace(f0, f1, n)) / SR
    body = np.sin(ph) * env(n, 0.002, d * 0.35)
    crack = lp(noise(n), 2500) * env(n, 0.001, 0.12) * 0.8
    rumble = lp(noise(n), 160) * env(n, 0.02, d * 0.5) * 1.5
    return st(np.tanh((body * 1.3 + crack + rumble) * k))


def s_fire(d=0.9, k=1.0):
    n = int(d * SR)
    roar = bp(noise(n), 120, 1600) * (0.6 + 0.4 * lp(np.abs(noise(n)), 8))
    crackle = hp(noise(n) * (rng.random(n) > 0.997), 2000) * 2.5
    return st((roar * 0.8 + crackle) * env(n, 0.03, d * 0.5) * k)


def s_ice(d=0.6, k=1.0):
    n = int(d * SR)
    x = np.zeros(n)
    for _ in range(int(18 * k)):
        p = rng.integers(0, max(1, n - 3000))
        f = rng.uniform(2500, 7500)
        L = rng.integers(600, 3000)
        tt = np.arange(L) / SR
        x[p:p + L] += np.sin(2 * np.pi * f * tt) * np.exp(-tt * rng.uniform(25, 60)) * rng.uniform(0.2, 0.6)
    crack = hp(noise(n), 3000) * env(n, 0.001, 0.05) * 0.9
    return st(x + crack)


def s_phase(d=0.6, up=True):
    n = int(d * SR)
    t = T(d)
    f = np.linspace(300, 2200, n) if up else np.linspace(2200, 300, n)
    ph = 2 * np.pi * np.cumsum(f) / SR
    tone = (np.sin(ph) + 0.6 * np.sin(ph * 1.503)) * 0.3
    swish = bp(noise(n), 800, 6000) * 0.4
    e = np.sin(np.pi * np.clip(t / d, 0, 1)) ** 1.5
    y = (tone + swish) * e
    dd = int(0.07 * SR)
    y = y + np.concatenate([np.zeros(dd), y[:-dd]]) * 0.4
    return st(y, 0.4)


def s_grav(d=1.5, k=1.0, rise=True):
    n = int(d * SR)
    t = T(d)
    hum = np.sin(2 * np.pi * 48 * t) * (0.6 + 0.4 * np.sin(2 * np.pi * 7 * t))
    f = np.linspace(180, 620, n) if rise else np.linspace(620, 160, n)
    whine = np.sin(2 * np.pi * np.cumsum(f) / SR) * 0.18
    air = lp(noise(n), 400) * 0.4
    return st((hum * 0.8 + whine + air) * env(n, 0.08, d * 0.7) * k)


def s_hiss(d=0.6):
    n = int(d * SR)
    return st(bp(noise(n), 1500, 9000) * env(n, 0.01, d * 0.5) * 0.7)


def s_charge(d, f0, f1, tex):
    n = int(d * SR)
    ph = 2 * np.pi * np.cumsum(np.linspace(f0, f1, n)) / SR
    tone = np.sin(ph) * 0.35 + np.sin(ph * 2.01) * 0.12
    e = np.linspace(0.2, 1, n) ** 1.5
    return mix(st(tone * e), tex[:n] * 0.6 if len(tex) >= n else tex * 0.6)


def layered(sample_group, idx, *extra, gain=1.0):
    fs = group(sample_group)
    base = load(fs[idx % len(fs)]) if fs else np.zeros((100, 2))
    return mix(base * gain, *extra)


def main():
    made = []

    def out(name, x):
        save(name, x)
        made.append(name)
    # 1) mecánica derivada
    for R, B in BASE.items():
        for suf in MECH:
            src = group(f'{B}_{suf}') or group(f'Remache_{suf}') or group(f'Vertice_{suf}')
            if not src:
                continue
            for i, f in enumerate(src, 1):
                out(f'{R}_{suf}_{i}', color(load(f), R))
        ui = group(f'UI_Robot_{B}')
        if ui:
            out(f'UI_Robot_{R}_1', color(load(ui[0]), R))
    # 2) activación del súper: base + capa temática
    themed = {
        'Titan': lambda: mix(s_hiss(0.8), s_boom(0.8, 70, 40, 0.6)),
        'Volt': lambda: s_zap(0.7, 1.4),
        'Pyrax': lambda: s_fire(0.9),
        'Frost': lambda: s_ice(0.8, 1.4),
        'Spectre': lambda: s_phase(0.8, True),
        'Gravitas': lambda: s_grav(0.9, 0.8, True),
    }
    for R, B in BASE.items():
        for i in (1, 2):
            out(f'{R}_SuperActiva_{i}', layered(f'{B}_SuperActiva', i - 1, themed[R](), gain=0.7))
            out(f'{R}_SuperFallo_{i}', mix(color(load(group('Remache_SuperFallo')[(i - 1) % 2]), R) * 0.8, themed[R]()[: int(0.4 * SR)] * 0.5))
        out(f'{R}_Carga_1', mix(s_charge(0.45, 120 if B == 'Remache' else 240, 420 if B == 'Remache' else 900, themed[R]()), np.zeros((10, 2))))
        out(f'{R}_Carga_2', mix(s_charge(0.38, 140 if B == 'Remache' else 260, 460 if B == 'Remache' else 980, themed[R]()), np.zeros((10, 2))))
        out(f'{R}_SuperCarga_1', s_charge(0.6, 90 if B == 'Remache' else 200, 520 if B == 'Remache' else 1300, themed[R]()))
        out(f'{R}_SuperCarga_2', s_charge(0.5, 100 if B == 'Remache' else 220, 600 if B == 'Remache' else 1400, themed[R]()))
        expl = group(f'Super_Explosion_{B}')
        for i in (1, 2):
            base = load(expl[(i - 1) % len(expl)])
            out(f'Super_Explosion_{R}_{i}', mix(color(base, R) * 0.8, themed[R]() * 0.9, s_boom(1.4, 80, 30, 0.7) * 0.6))
    # 3) efectos exclusivos
    for i in (1, 2, 3):
        out(f'Titan_SuperGolpe_{i}', mix(load(group('Golpe_Metal_Pesado')[i]) * 0.9, s_hiss(0.35) * 0.6))
        out(f'Titan_SuperSismo_{i}', mix(s_boom(1.6, 70, 26, 1.2), load(group('Cascotes')[i]) * 0.8, load(group('Golpe_Prensa')[i]) * 0.6))
        out(f'Volt_SuperParpadeo_{i}', s_zap(0.28, 1.0))
        out(f'Volt_SuperZap_{i}', mix(s_zap(0.4, 1.3), load(group('Golpe_Corte')[i]) * 0.6))
        out(f'Volt_SuperDescarga_{i}', mix(s_zap(1.0, 2.5), s_boom(1.0, 110, 40, 0.7) * 0.7))
        out(f'Pyrax_SuperExplosion_{i}', mix(s_fire(0.7, 1.2), load(group('Golpe_Metal_Pesado')[i]) * 0.7, s_boom(0.7, 120, 50, 0.6) * 0.6))
        out(f'Frost_SuperCristal_{i}', mix(s_ice(0.5, 1.6), load(group('Golpe_Ceramica')[i]) * 0.7))
        out(f'Frost_SuperHielo_{i}', mix(s_ice(0.7, 1.2), load(group('Golpe_Metal_Ligero')[i]) * 0.6))
        out(f'Spectre_SuperFase_{i}', s_phase(0.35, i % 2 == 0))
        out(f'Spectre_SuperCorte_{i}', mix(s_phase(0.25, False) * 0.6, load(group('Golpe_Corte')[i]) * 0.8))
        out(f'Gravitas_SuperPulso_{i}', mix(s_grav(0.5, 1.0, False), load(group('Golpe_Metal_Pesado')[i]) * 0.6))
        out(f'Spectre_Fase_{i}', s_phase(0.3, True))
    out('Pyrax_SuperNucleo_1', mix(s_fire(1.2, 0.8), s_charge(1.2, 80, 300, s_fire(1.2))))
    out('Pyrax_SuperNucleo_2', mix(s_fire(1.0, 0.8), s_charge(1.0, 90, 330, s_fire(1.0))))
    out('Frost_SuperCongelar_1', mix(s_ice(1.4, 2.5), s_hiss(1.2) * 0.5))
    out('Spectre_SuperConvergencia_1', mix(s_phase(0.6, False), s_phase(0.6, True) * 0.6))
    out('Gravitas_SuperEsfera_1', s_grav(2.0, 1.0, True))
    print(len(made), 'sonidos')


if __name__ == '__main__':
    main()

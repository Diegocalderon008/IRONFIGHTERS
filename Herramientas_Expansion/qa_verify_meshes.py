"""Re-verificación de las mallas escritas (lee el .asset tal como lo leerá Unity)."""
import glob, re, numpy as np, json
D = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/Expansion/Modelos/'
tot = dict(mallas=0, tris=0, degeneradas=0, normales_mal=0, indices_fuera=0, submallas_vacias=0, nan=0, aabb_mal=0)
for p in sorted(glob.glob(D + '*.asset')):
    t = open(p).read()
    n = int(re.search(r'm_VertexCount: (\d+)', t).group(1))
    vd = np.frombuffer(bytes.fromhex(re.search(r'_typelessdata: (\w+)', t).group(1)), np.float32).reshape(n, 16)
    f16 = re.search(r'm_IndexFormat: (\d)', t).group(1) == '0'
    ib = np.frombuffer(bytes.fromhex(re.search(r'm_IndexBuffer: (\w+)', t).group(1)), np.uint16 if f16 else np.uint32).astype(int)
    cnts = [int(x) for x in re.findall(r'indexCount: (\d+)', t)]
    V, N = vd[:, :3], vd[:, 3:6]
    F = ib.reshape(-1, 3)
    tot['mallas'] += 1; tot['tris'] += len(F)
    tot['indices_fuera'] += int((F >= n).sum())
    tot['submallas_vacias'] += sum(c == 0 for c in cnts)
    tot['nan'] += int((~np.isfinite(vd)).sum())
    a, b, c = V[F[:, 0]], V[F[:, 1]], V[F[:, 2]]
    tot['degeneradas'] += int((np.linalg.norm(np.cross(b - a, c - a), axis=1) / 2 <= 1e-10).sum())
    tot['normales_mal'] += int((np.abs(np.linalg.norm(N, axis=1) - 1) > 1e-3).sum())
    cc = [float(x) for x in re.search(r'm_LocalAABB:\n    m_Center: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', t).groups()]
    ee = [float(x) for x in re.search(r'm_LocalAABB:\n    m_Center: .*\n    m_Extent: \{x: ([^,]+), y: ([^,]+), z: ([^}]+)\}', t).groups()]
    if (V.min(0) < np.array(cc) - np.array(ee) - 1e-4).any() or (V.max(0) > np.array(cc) + np.array(ee) + 1e-4).any():
        tot['aabb_mal'] += 1
print(json.dumps(tot))

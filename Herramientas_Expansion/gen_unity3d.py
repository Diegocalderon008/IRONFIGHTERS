"""Exporta los modelos 3D de los seis robots a Unity: mallas (.asset), texturas PBR, materiales y prefabs."""
import sys
import os
import re
import shutil
import hashlib
sys.path.insert(0, '/home/claude/tools')
import numpy as np
from unityio import Skeleton
from meshkit import Mesh, PAINT, FRAME, CHROME, RUBBER, GLOW, GLASS
import models3d
from gen_assets import guid, meta_native, write, ensure_folder, A, col

MESHDIR = A + 'Expansion/Modelos/'
TEXDIR = A + 'Expansion/Texturas/'
MATDIR = A + 'Expansion/Materiales/'
UV_SCALE = 1.6   # repeticiones de textura por metro


def qm(q):
    x, y, z, w = q
    return np.array([[1 - 2 * (y * y + z * z), 2 * (x * y - z * w), 2 * (x * z + y * w)],
                     [2 * (x * y + z * w), 1 - 2 * (x * x + z * z), 2 * (y * z - x * w)],
                     [2 * (x * z - y * w), 2 * (y * z + x * w), 1 - 2 * (x * x + y * y)]])


def box_uv(V, N, world_V):
    """proyección en caja usando posiciones de reposo (mundo) para que la textura no se deforme entre huesos"""
    a = np.abs(N)
    ax = np.argmax(a, 1)
    uv = np.zeros((len(V), 2))
    tan = np.zeros((len(V), 4))
    for k, (u, v) in enumerate([(2, 1), (0, 2), (0, 1)]):
        m = ax == k
        sgn = np.sign(N[m, k])
        sgn[sgn == 0] = 1
        uv[m, 0] = world_V[m, u] * UV_SCALE * (sgn if k != 1 else 1)
        uv[m, 1] = world_V[m, v] * UV_SCALE
        t = np.zeros((m.sum(), 3))
        t[:, u] = sgn if k != 1 else 1
        tan[m, :3] = t
    # ortogonaliza la tangente con la normal
    t3 = tan[:, :3] - N * np.einsum('ij,ij->i', tan[:, :3], N)[:, None]
    t3 /= np.linalg.norm(t3, axis=1, keepdims=True) + 1e-9
    tan[:, :3] = t3
    tan[:, 3] = -1.0
    return uv, tan


def mesh_asset(name, V, N, T, UV, F, M, mats_order):
    """MeshFilter con una submalla por material (orden mats_order)"""
    order = []
    for mid in mats_order:
        sel = F[M == mid]
        if len(sel):
            order.append((mid, sel))
    idx = np.concatenate([s for _, s in order]).reshape(-1)
    fmt16 = len(V) < 65000
    ib = idx.astype(np.uint16 if fmt16 else np.uint32).tobytes().hex()
    vd = np.zeros((len(V), 16), np.float32)
    vd[:, 0:3] = V
    vd[:, 3:6] = N
    vd[:, 6:10] = T
    vd[:, 10:13] = 0.0   # color de vértice = máscara de capas de LayeredLit: (0,0,0) = solo capa 0 (corrección QA BUG-09)
    vd[:, 13] = 1.0
    vd[:, 14:16] = UV
    lo, hi = V.min(0), V.max(0)
    c, e = (lo + hi) / 2, (hi - lo) / 2

    def v3(v):
        return '{x: %s, y: %s, z: %s}' % tuple(repr(round(float(x), 6)) for x in v)
    subs = ''
    first = 0
    for mid, sel in order:
        vs = np.unique(sel)
        sl, sh = V[vs].min(0), V[vs].max(0)
        subs += (f'  - serializedVersion: 2\n    firstByte: {first * (2 if fmt16 else 4)}\n    indexCount: {sel.size}\n    topology: 0\n'
                 f'    baseVertex: 0\n    firstVertex: {int(vs.min())}\n    vertexCount: {int(vs.max() - vs.min() + 1)}\n'
                 f'    localAABB:\n      m_Center: {v3((sl + sh) / 2)}\n      m_Extent: {v3((sh - sl) / 2)}\n')
        first += sel.size
    ch = ''
    for off, dim in [(0, 3), (12, 3), (24, 4), (40, 4), (56, 2)] + [(0, 0)] * 9:
        ch += f'    - stream: 0\n      offset: {off}\n      format: 0\n      dimension: {dim}\n'
    comp = ''.join(f'    {k}:\n      m_NumItems: 0\n      m_Range: 0\n      m_Start: 0\n      m_Data:\n      m_BitSize: 0\n' for k in ['m_Vertices', 'm_UV', 'm_Normals', 'm_Tangents'])
    comp += ''.join(f'    {k}:\n      m_NumItems: 0\n      m_Data:\n      m_BitSize: 0\n' for k in ['m_Weights', 'm_NormalSigns', 'm_TangentSigns'])
    comp += '    m_FloatColors:\n      m_NumItems: 0\n      m_Range: 0\n      m_Start: 0\n      m_Data:\n      m_BitSize: 0\n'
    comp += ''.join(f'    {k}:\n      m_NumItems: 0\n      m_Data:\n      m_BitSize: 0\n' for k in ['m_BoneIndices', 'm_Triangles'])
    txt = ('%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n--- !u!43 &4300000\nMesh:\n  serializedVersion: 11\n  m_ObjectHideFlags: 0\n'
           '  m_CorrespondingSourceObject: {fileID: 0}\n  m_PrefabInstance: {fileID: 0}\n  m_PrefabAsset: {fileID: 0}\n'
           f'  m_Name: {name}\n  m_SubMeshes:\n{subs}  m_Shapes:\n    vertices: []\n    shapes: []\n    channels: []\n    fullWeights: []\n'
           '  m_BindPose: []\n  m_BoneNameHashes:\n  m_RootBoneNameHash: 0\n  m_BonesAABB: []\n  m_VariableBoneCountWeights:\n    m_Data:\n'
           f'  m_MeshCompression: 0\n  m_IsReadable: 1\n  m_KeepVertices: 1\n  m_KeepIndices: 1\n  m_IndexFormat: {0 if fmt16 else 1}\n'
           f'  m_IndexBuffer: {ib}\n  m_VertexData:\n    serializedVersion: 3\n    m_VertexCount: {len(V)}\n    m_Channels:\n{ch}'
           f'    m_DataSize: {vd.nbytes}\n    _typelessdata: {vd.tobytes().hex()}\n  m_CompressedMesh:\n{comp}    m_UVInfo: 0\n'
           f'  m_LocalAABB:\n    m_Center: {v3(c)}\n    m_Extent: {v3(e)}\n  m_MeshUsageFlags: 0\n  m_CookingOptions: 30\n'
           '  m_BakedConvexCollisionMesh:\n  m_BakedTriangleCollisionMesh:\n  m_MeshMetrics[0]: 1\n  m_MeshMetrics[1]: 1\n'
           '  m_MeshOptimizationFlags: -1\n  m_StreamData:\n    serializedVersion: 2\n    offset: 0\n    size: 0\n    path:\n')
    return txt, [mid for mid, _ in order]


def tex_meta(kind, g):
    src = {'color': 'Acero_Desnudo_Color', 'mask': 'Acero_Desnudo_Mascara', 'normal': 'Acero_Desnudo_Normal'}[kind]
    t = open(A + f'Texture2D/{src}.png.meta').read()
    return re.sub(r'guid: \w+', f'guid: {g}', t, count=1)


def texture_guids():
    """copia las texturas generadas al proyecto"""
    ensure_folder(TEXDIR)
    out = {}
    for fn in sorted(os.listdir('/home/claude/build/tex')):
        name = fn[:-4]
        kind = 'normal' if name.endswith('_Normal') else ('mask' if name.endswith('_Mascara') else 'color')
        g = guid('tex:' + name)
        shutil.copy('/home/claude/build/tex/' + fn, TEXDIR + fn)
        write(TEXDIR + fn + '.meta', tex_meta(kind, g))
        out[name] = g
    return out


def existing_tex(name):
    return re.search(r'guid: (\w+)', open(A + f'Texture2D/{name}.png.meta').read()).group(1)


def layered_material(name, src_mat, color_g, mask_g, normal_g, tint=(1, 1, 1)):
    t = open(src_mat, encoding='utf-8').read()
    t = re.sub(r'm_Name: .*', f'm_Name: {name}', t, count=1)

    def slot(t, prop, g):
        return re.sub(r'(\n      %s:\n        m_Texture: )\{[^}]*\}' % prop, r'\g<1>{fileID: 2800000, guid: %s, type: 3}' % g, t, count=1)
    t = slot(t, '_BaseColorMap0', color_g)
    t = slot(t, '_MaskMap0', mask_g)
    t = slot(t, '_NormalMap0', normal_g)
    t = re.sub(r'(\n      _BaseColor0: )\{[^}]*\}', r'\g<1>' + col(tint), t, count=1)
    return t


def build_materials(R, tex):
    P = R['prefix']
    acero = A + 'Material/M_Remache_Acero.mat'
    mats = {}
    specs = {
        'Pintura3D': (tex[f'{P}_Pintura_Color'], tex[f'{P}_Pintura_Mascara'], tex[f'{P}_Pintura_Normal'], (1, 1, 1)),
        'Cromo': (existing_tex('Acero_Pulido_Color'), existing_tex('Acero_Pulido_Mascara'), existing_tex('Acero_Pulido_Normal'), (1, 1, 1)),
        'Goma': (tex['Goma_Exp_Color'], tex['Goma_Exp_Mascara'], tex['Goma_Exp_Normal'], (1, 1, 1)),
    }
    for k, (cg, mg, ng, tint) in specs.items():
        name = f'M_{P}_{k}'
        g = guid('mat:' + name)
        write(MATDIR + name + '.mat', layered_material(name, acero, cg, mg, ng, tint))
        write(MATDIR + name + '.mat.meta', meta_native(g, 2100000))
        mats[k] = g
    mats['Estructura'] = guid(f'mat:M_{P}_Estructura')
    mats['Luz'] = guid(f'mat:M_{P}_Luz')
    mats['Nucleo'] = guid(f'mat:M_{P}_Nucleo')
    return {PAINT: mats['Pintura3D'], FRAME: mats['Estructura'], CHROME: mats['Cromo'], RUBBER: mats['Goma'], GLOW: mats['Luz'], GLASS: mats['Nucleo']}


MAT_ORDER = [PAINT, FRAME, CHROME, RUBBER, GLOW, GLASS]


def fid(seed):
    return str(int(hashlib.md5(seed.encode()).hexdigest()[:15], 16))


def add_models_to_prefab(R, meshes, matg):
    path = A + f'Expansion/Prefabs/{R["nombre"]}.prefab'
    txt = open(path, encoding='utf-8').read()
    # quita modelos de una ejecución anterior
    if 'Modelo3D_' in txt:
        raise SystemExit('el prefab ya contiene modelos; regenera prefabs con gen_assets.py primero')
    parts = re.split(r'^(--- !u!\d+ &-?\d+(?: stripped)?\n)', txt, flags=re.M)
    head = parts[0]
    docs = [[parts[i], parts[i + 1]] for i in range(1, len(parts), 2)]
    go_name = {}
    tr_of_go = {}
    for h, b in docs:
        f = re.search(r'&(-?\d+)', h).group(1)
        if h.startswith('--- !u!1 '):
            go_name[f] = re.search(r'm_Name: (.*)', b).group(1).strip()
        if h.startswith('--- !u!4 '):
            g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', b).group(1)
            tr_of_go[g] = f
    tr_by_name = {go_name[g]: t for g, t in tr_of_go.items() if g in go_name}
    layer = re.search(r'm_Layer: (\d+)', docs[0][1] if docs[0][0].startswith('--- !u!1 ') else txt).group(1)
    # oculta las piezas originales del robot base
    for d in docs:
        if d[0].startswith('--- !u!23 '):
            d[1] = d[1].replace('  m_Enabled: 1\n', '  m_Enabled: 0\n', 1)
    new_docs = []
    children_add = {}
    for key, (mesh_guid, mats_used, local_pos) in meshes.items():
        bone = key.split('#')[0]
        name = 'Modelo3D_' + key.replace('#', '_')
        g_go, g_tr, g_mf, g_mr = (fid(R['id'] + name + s) for s in ('go', 'tr', 'mf', 'mr'))
        parent_tr = tr_by_name[bone]
        children_add.setdefault(parent_tr, []).append(g_tr)
        new_docs.append([f'--- !u!1 &{g_go}\n', f'GameObject:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  serializedVersion: 6\n  m_Component:\n  - component: {{fileID: {g_tr}}}\n  - component: {{fileID: {g_mf}}}\n  - component: {{fileID: {g_mr}}}\n  m_Layer: {layer}\n  m_Name: {name}\n  m_TagString: Untagged\n  m_Icon: {{fileID: 0}}\n  m_NavMeshLayer: 0\n  m_StaticEditorFlags: 0\n  m_IsActive: 1\n'])
        new_docs.append([f'--- !u!4 &{g_tr}\n', f'Transform:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {g_go}}}\n  serializedVersion: 2\n  m_LocalRotation: {{x: 0, y: 0, z: 0, w: 1}}\n  m_LocalPosition: {{x: {local_pos[0]:.6f}, y: {local_pos[1]:.6f}, z: {local_pos[2]:.6f}}}\n  m_LocalScale: {{x: 1, y: 1, z: 1}}\n  m_ConstrainProportionsScale: 0\n  m_Children: []\n  m_Father: {{fileID: {parent_tr}}}\n  m_LocalEulerAnglesHint: {{x: 0, y: 0, z: 0}}\n'])
        new_docs.append([f'--- !u!33 &{g_mf}\n', f'MeshFilter:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {g_go}}}\n  m_Mesh: {{fileID: 4300000, guid: {mesh_guid}, type: 2}}\n'])
        ml = ''.join(f'  - {{fileID: 2100000, guid: {matg[m]}, type: 2}}\n' for m in mats_used)
        new_docs.append([f'--- !u!23 &{g_mr}\n', f'MeshRenderer:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {g_go}}}\n  m_Enabled: 1\n  m_CastShadows: 1\n  m_ReceiveShadows: 1\n  m_DynamicOccludee: 1\n  m_StaticShadowCaster: 0\n  m_MotionVectors: 1\n  m_LightProbeUsage: 1\n  m_ReflectionProbeUsage: 1\n  m_RayTracingMode: 2\n  m_RayTraceProcedural: 0\n  m_RayTracingAccelStructBuildFlagsOverride: 0\n  m_RayTracingAccelStructBuildFlags: 1\n  m_SmallMeshCulling: 1\n  m_RenderingLayerMask: 1\n  m_RendererPriority: 0\n  m_Materials:\n{ml}  m_StaticBatchInfo:\n    firstSubMesh: 0\n    subMeshCount: 0\n  m_StaticBatchRoot: {{fileID: 0}}\n  m_ProbeAnchor: {{fileID: 0}}\n  m_LightProbeVolumeOverride: {{fileID: 0}}\n  m_ScaleInLightmap: 1\n  m_ReceiveGI: 1\n  m_PreserveUVs: 0\n  m_IgnoreNormalsForChartDetection: 0\n  m_ImportantGI: 0\n  m_StitchLightmapSeams: 0\n  m_SelectedEditorRenderState: 3\n  m_MinimumChartSize: 4\n  m_AutoUVMaxDistance: 0.5\n  m_AutoUVMaxAngle: 89\n  m_LightmapParameters: {{fileID: 0}}\n  m_SortingLayerID: 0\n  m_SortingLayer: 0\n  m_SortingOrder: 0\n  m_AdditionalVertexStreams: {{fileID: 0}}\n'])
    for d in docs:
        if d[0].startswith('--- !u!4 '):
            f = re.search(r'&(-?\d+)', d[0]).group(1)
            if f in children_add:
                add = ''.join(f'  - {{fileID: {c}}}\n' for c in children_add[f])
                if '  m_Children: []\n' in d[1]:
                    d[1] = d[1].replace('  m_Children: []\n', '  m_Children:\n' + add, 1)
                else:
                    d[1] = d[1].replace('  m_Father:', add + '  m_Father:', 1)
    out = head + ''.join(h + b for h, b in docs + new_docs)
    write(path, out)


def main():
    import robots
    ensure_folder(MESHDIR)
    tex = texture_guids()
    report = {}
    for R in robots.ROBOTS:
        rid = R['id']
        sk = Skeleton(A + f'GameObject/{R["base"]}.prefab')
        P0, W0 = sk.fk()
        parts = models3d.BUILDERS[rid]()
        matg = build_materials(R, tex)
        meshes = {}
        tris = 0
        for key, m in parts.items():
            bone = key.split('#')[0]
            Rm = qm(W0[bone])
            Vw = m.V
            loc = (Vw - P0[bone]) @ Rm
            nl = m.N @ Rm
            pivot = np.zeros(3)
            if '#' in key:
                lo, hi = loc.min(0), loc.max(0)
                pivot = (lo + hi) / 2
                loc = loc - pivot
            uv, tan = box_uv(loc, m.N, Vw)
            tan[:, :3] = tan[:, :3] @ Rm
            name = f'{R["prefix"]}_{key.replace("#", "_")}'
            txt, used = mesh_asset(name, loc, nl, tan, uv, m.F, m.M, MAT_ORDER)
            g = guid('mesh:' + name)
            write(MESHDIR + name + '.asset', txt)
            write(MESHDIR + name + '.asset.meta', meta_native(g, 4300000))
            meshes[key] = (g, used, pivot)
            tris += len(m.F)
        add_models_to_prefab(R, meshes, matg)
        report[rid] = (len(meshes), tris)
        print(rid, len(meshes), 'piezas', tris, 'triángulos', flush=True)
    return report


if __name__ == '__main__':
    main()

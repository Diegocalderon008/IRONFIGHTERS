"""Genera los assets de Unity de la expansión: materiales, prefabs, movimientos, súper, robots y catálogo."""
import sys
import os
import re
import glob
import shutil
import hashlib
import pickle
sys.path.insert(0, '/home/claude/tools')
import numpy as np
import robots

PROJ = '/home/claude/proj/wiwiwiw/ExportedProject/'
A = PROJ + 'Assets/'
EXP = 'Expansion'          # subcarpeta para los assets nuevos
TS = 1797300000

SCRIPT = dict(move='03fe2323046f4247117b58251fb217fd', super='923a2c3907bfd5f4cf6fc2ab316bf8aa',
              robot='0d51a50627a2939cccea9567cd864b82', catalog='1c7cde5e7b833ec14d114ad85d941800')


def guid(name):
    return hashlib.md5(('ironfighters-expansion:' + name).encode()).hexdigest()


def meta_native(g, main):
    return f'fileFormatVersion: 2\nguid: {g}\ntimeCreated: {TS}\nlicenseType: Free\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: {main}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'


def meta_prefab(g):
    return f'fileFormatVersion: 2\nguid: {g}\ntimeCreated: {TS}\nlicenseType: Free\nPrefabImporter:\n  externalObjects: {{}}\n  addedObjectFileIDs:\n  isPrefabVariant: 0\n  variantParentGUID: 00000000000000000000000000000000\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'


def meta_script(g):
    return f'fileFormatVersion: 2\nguid: {g}\ntimeCreated: {TS}\nlicenseType: Free\nMonoImporter:\n  serializedVersion: 2\n  externalObjects: {{}}\n  defaultReferences: []\n  executionOrder: 0\n  icon: {{fileID: 0}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'


def meta_folder(g):
    return f'fileFormatVersion: 2\nguid: {g}\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {{}}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n'


def write(path, text):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    open(path, 'w', encoding='utf-8', newline='\n').write(text)


def ensure_folder(path):
    if not os.path.isdir(path):
        os.makedirs(path, exist_ok=True)
    m = path.rstrip('/') + '.meta'
    if not os.path.exists(m):
        write(m, meta_folder(guid('folder:' + os.path.relpath(path, A))))


def q(s):
    s = '' if s is None else str(s)
    if s == '':
        return ''
    if re.search(r"[:#'\"{}\[\],&*?|<>=!%@`]|^\s|\s$|^[-]", s):
        return "'" + s.replace("'", "''") + "'"
    return s


def f(v):
    v = float(v)
    if v == int(v) and abs(v) < 1e6:
        return str(int(v))
    return repr(round(v, 6))


def col(c, a=1.0, k=1.0):
    return '{r: %s, g: %s, b: %s, a: %s}' % (f(c[0] * k), f(c[1] * k), f(c[2] * k), f(a))


def v3(v):
    return '{x: %s, y: %s, z: %s}' % tuple(f(x) for x in v)


def ref(g, fid=11400000, t=2):
    return '{fileID: %d, guid: %s, type: %d}' % (fid, g, t)


HEAD = '%YAML 1.1\n%TAG !u! tag:unity3d.com,2011:\n'


def mono(script, name, body, fid=11400000):
    return (HEAD + f'--- !u!114 &{fid}\nMonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n'
            f'  m_PrefabInstance: {{fileID: 0}}\n  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: 0}}\n  m_Enabled: 1\n'
            f'  m_EditorHideFlags: 0\n  m_Script: {{fileID: 11500000, guid: {script}, type: 3}}\n  m_Name: {name}\n  m_EditorClassIdentifier:\n' + body)


# ------------------------------------------------------------------ materiales
def make_materials(R):
    out = {}
    mdir = A + f'{EXP}/Materiales/'
    ensure_folder(A + EXP)
    ensure_folder(mdir)
    acero = open(A + 'Material/M_Remache_Acero.mat', encoding='utf-8').read()
    luz = open(A + 'Material/M_Luz_Remache.mat', encoding='utf-8').read()
    artic = open(A + 'Material/M_Vertice_Articulacion.mat', encoding='utf-8').read()
    c1, c2, gl = np.array(R['color']), np.array(R['color2']), np.array(R['glow'])

    def layered(name, tint, smooth_k=1.0):
        t = acero.replace('m_Name: M_Remache_Acero', f'm_Name: {name}')
        t = re.sub(r'(\n      _BaseColor0: )\{[^}]*\}', r'\g<1>' + col(np.clip(tint, 0, 1)), t)
        return t

    def lit(src, srcname, name, base, emis):
        t = src.replace(f'm_Name: {srcname}', f'm_Name: {name}')
        t = re.sub(r'(\n      _BaseColor: )\{[^}]*\}', r'\g<1>' + col(base), t)
        t = re.sub(r'(\n      _EmissiveColor: )\{[^}]*\}', r'\g<1>' + col(emis, a=max(emis)), t)
        t = re.sub(r'(\n      _EmissiveColorLDR: )\{[^}]*\}', r'\g<1>' + col(np.clip(emis / max(max(emis), 1e-3), 0, 1)), t)
        return t
    P = R['prefix']
    mats = {
        'Pintura': layered(f'M_{P}_Pintura', c1 * 1.35),
        'Estructura': layered(f'M_{P}_Estructura', c2 * 1.1 + 0.06),
        'Luz': lit(luz, 'M_Luz_Remache', f'M_{P}_Luz', gl * 0.4, gl * 75),
        'Nucleo': lit(luz, 'M_Luz_Remache', f'M_{P}_Nucleo', gl * 0.35, gl * 45),
        'Articulacion': lit(artic, 'M_Vertice_Articulacion', f'M_{P}_Articulacion', c2 * 0.6 + 0.03, gl * 0.0),
    }
    for k, text in mats.items():
        name = f'M_{P}_{k}'
        g = guid('mat:' + name)
        write(mdir + name + '.mat', text)
        write(mdir + name + '.mat.meta', meta_native(g, 2100000))
        out[k] = g
    return out


def material_guids():
    g2n = {}
    for m in glob.glob(A + 'Material/*.mat.meta'):
        g = re.search(r'guid: (\w+)', open(m).read()).group(1)
        g2n[os.path.basename(m)[:-9]] = g
    return g2n


# Qué material nuevo sustituye a cada material del robot base
MATMAP = {
    'M_Remache_Pintura': 'Pintura', 'M_Remache_Acero': 'Estructura', 'M_Luz_Remache': 'Luz',
    'M_Remache_Nucleo_Prensa': 'Nucleo', 'M_Franjas': 'Pintura',
    'M_Vertice_Ceramica': 'Pintura', 'M_Vertice_Marco': 'Estructura', 'M_Luz_Vertice': 'Luz',
    'M_Vertice_Articulacion': 'Articulacion',
}

# Escalas de piezas para cambiar la silueta (nombre del objeto -> escala local)
SCALES = {
    'titan': {'Puno.L': (1.5, 1.4, 1.5), 'Ariete': (1.5, 1.5, 1.4), 'Camisa_Prensa': (1.25, 1.1, 1.25), 'Hombrera': (1.35, 1.3, 1.35),
              'Hombro_Derecho': (1.3, 1.3, 1.3), 'Cuerpo': (1.12, 1.06, 1.12), 'Codera.L': (1.3, 1.3, 1.3), 'Biceps.L': (1.2, 1.1, 1.2),
              'Biceps.R': (1.2, 1.1, 1.2), 'Muslo_Estructura.L': (1.15, 1.0, 1.15), 'Muslo_Estructura.R': (1.15, 1.0, 1.15)},
    'volt': {'Caperuza.L': (0.7, 1.2, 1.4), 'Caperuza.R': (0.7, 1.2, 1.4), 'Pectoral': (0.9, 0.95, 1.15), 'Espaldar': (0.85, 1.0, 1.25),
             'Antebrazo_Placa.L': (0.8, 1.15, 1.3), 'Antebrazo_Placa.R': (0.8, 1.15, 1.3), 'Muslo_Placa.L': (0.85, 1.0, 1.0),
             'Muslo_Placa.R': (0.85, 1.0, 1.0), 'Casco': (0.9, 0.95, 1.2)},
    'pyrax': {'Hombrera': (1.1, 0.9, 1.15), 'Cuerpo': (1.04, 1.08, 1.08), 'Motor': (1.25, 1.25, 1.25), 'Puno.L': (1.15, 1.15, 1.15),
              'Ariete': (1.1, 1.1, 1.25), 'Cabina': (0.92, 0.9, 0.95)},
    'frost': {'Caperuza.L': (1.15, 1.35, 1.1), 'Caperuza.R': (1.15, 1.35, 1.1), 'Pectoral': (1.05, 1.08, 1.0), 'Casco': (1.0, 1.1, 1.05),
              'Espinillera.L': (1.1, 1.15, 1.2), 'Espinillera.R': (1.1, 1.15, 1.2)},
    'spectre': {'Caperuza.L': (0.85, 0.9, 1.6), 'Caperuza.R': (0.85, 0.9, 1.6), 'Pectoral': (0.85, 1.0, 0.9), 'Espaldar': (0.8, 1.1, 1.0),
                'Brazo_Placa.L': (0.75, 1.0, 1.0), 'Brazo_Placa.R': (0.75, 1.0, 1.0), 'Muslo_Placa.L': (0.8, 1.05, 0.9),
                'Muslo_Placa.R': (0.8, 1.05, 0.9), 'Casco': (0.88, 1.05, 1.15), 'Pelvis_Ceramica': (0.8, 1.0, 1.0)},
    'gravitas': {'Hombrera': (1.2, 0.85, 1.2), 'Hombro_Derecho': (1.2, 0.85, 1.2), 'Contrapeso_Franjas': (0.7, 0.7, 0.7), 'Cuerpo': (1.06, 1.04, 1.04),
                 'Vientre': (1.1, 1.0, 1.1)},
}


def split(txt):
    parts = re.split(r'^(--- !u!\d+ &-?\d+(?: stripped)?\n)', txt, flags=re.M)
    head = parts[0]
    docs = []
    for i in range(1, len(parts), 2):
        docs.append([parts[i], parts[i + 1]])
    return head, docs


def make_prefab(R, mats, armor_guid):
    src = open(A + f'GameObject/{R["base"]}.prefab', encoding='utf-8').read()
    g2n = material_guids()
    n2g = {}
    for name, g in g2n.items():
        if name in MATMAP:
            n2g[g] = mats[MATMAP[name]]
    for old, new in n2g.items():
        src = src.replace(f'guid: {old}, type: 2', f'guid: {new}, type: 2')
    head, docs = split(src)
    go_name = {}
    root_go = None
    for hdr, body in docs:
        fid = re.search(r'&(-?\d+)', hdr).group(1)
        if hdr.startswith('--- !u!1 '):
            go_name[fid] = re.search(r'm_Name: (.*)', body).group(1).strip()
    for d in docs:
        hdr, body = d
        if hdr.startswith('--- !u!1 ') and f'm_Name: {R["base"]}\n' in body:
            root_go = re.search(r'&(-?\d+)', hdr).group(1)
            d[1] = body.replace(f'm_Name: {R["base"]}\n', f'm_Name: {R["nombre"]}\n')
        if hdr.startswith('--- !u!4 '):
            g = re.search(r'm_GameObject: \{fileID: (-?\d+)\}', body).group(1)
            nm = go_name.get(g)
            sc = SCALES.get(R['id'], {}).get(nm)
            if sc:
                d[1] = re.sub(r'm_LocalScale: \{[^}]*\}', 'm_LocalScale: ' + v3(sc), body)
        if hdr.startswith('--- !u!114 ') and 'emisionArticulacion' in body:
            gl = np.array(R['glow'])
            d[1] = re.sub(r'emisionArticulacion: \{[^}]*\}', 'emisionArticulacion: ' + col(gl * 110, a=110), d[1])
        if hdr.startswith('--- !u!96 '):
            gl = np.array(R['glow'])
            light = np.clip(gl * 0.5 + 0.5, 0, 1)
            b = d[1]
            b = re.sub(r'key0: \{r: [^,]*, g: [^,]*, b: [^,]*,', 'key0: {r: %s, g: %s, b: %s,' % tuple(f(x) for x in light), b, count=1)
            b = re.sub(r'key1: \{r: [^,]*, g: [^,]*, b: [^,]*,', 'key1: {r: %s, g: %s, b: %s,' % tuple(f(x) for x in gl), b, count=1)
            b = re.sub(r'key2: \{r: [^,]*, g: [^,]*, b: [^,]*,', 'key2: {r: %s, g: %s, b: %s,' % tuple(f(x) for x in gl * 0.6), b, count=1)
            d[1] = b
    # componente de armadura de la expansión en la raíz
    fid = '114' + str(int(hashlib.md5(R['id'].encode()).hexdigest()[:12], 16))[:15]
    for d in docs:
        if d[0].startswith('--- !u!1 ') and re.search(r'&(-?\d+)', d[0]).group(1) == root_go:
            d[1] = d[1].replace('  m_Layer:', f'  - component: {{fileID: {fid}}}\n  m_Layer:', 1)
    c1, c2, gl = R['color'], R['color2'], R['glow']
    body = (f'MonoBehaviour:\n  m_ObjectHideFlags: 0\n  m_CorrespondingSourceObject: {{fileID: 0}}\n  m_PrefabInstance: {{fileID: 0}}\n'
            f'  m_PrefabAsset: {{fileID: 0}}\n  m_GameObject: {{fileID: {root_go}}}\n  m_Enabled: 1\n  m_EditorHideFlags: 0\n'
            f'  m_Script: {{fileID: 11500000, guid: {armor_guid}, type: 3}}\n  m_Name:\n  m_EditorClassIdentifier:\n'
            f'  robotId: {R["id"]}\n  colorPrincipal: {col(c1)}\n  colorSecundario: {col(c2)}\n  colorBrillo: {col(gl)}\n')
    docs.append([f'--- !u!114 &{fid}\n', body])
    out = head + ''.join(h + b for h, b in docs)
    pdir = A + f'{EXP}/Prefabs/'
    ensure_folder(pdir)
    g = guid('prefab:' + R['id'])
    write(pdir + R['nombre'] + '.prefab', out)
    write(pdir + R['nombre'] + '.prefab.meta', meta_prefab(g))
    return g, root_go


# ------------------------------------------------------------------ MoveData
def move_yaml(m, g_by_slot, name, rival_reach):
    links = ''
    for (slot, entrada, desde, hasta, solo) in m.get('link', []):
        links += (f'  - entrada: {entrada}\n    destino: {ref(g_by_slot[slot])}\n    desde: {f(desde)}\n    hasta: {f(hasta)}\n'
                  f'    soloSiToca: {solo}\n    funcion: {q(m["nombre"] + " → " + g_by_slot["_names"][slot] + ".")}\n')
    alc = ''.join(f'  - rival: {r}\n    alcance: {f(a)}\n' for r, a in rival_reach)
    off = m.get('offset_final', m.get('offset', (0, 0, 0)))
    body = (f'  id: {m["id"]}\n  nombre: {q(m["nombre"])}\n  funcion: {q(m.get("funcion", ""))}\n  entrada: {m["entrada"]}\n  tipo: {m["tipo"]}\n'
            f'  altura: {m["altura"]}\n  clip: {m["clip"]}\n  clipFallo: {m.get("clipFallo", "")}\n  clipBloqueado: {m.get("clipBloqueado", "")}\n'
            f'  mezclaEntrada: {f(m["mezclaEntrada"])}\n  inicioEnlace: {f(m["inicioEnlace"])}\n  anticipacion: {f(m["anticipacion"])}\n'
            f'  activo: {f(m["activo"])}\n  recuperacion: {f(m["recuperacion"])}\n  recuperacionExtraFallo: {f(m["recuperacionExtraFallo"])}\n'
            f'  recuperacionExtraBloqueo: {f(m["recuperacionExtraBloqueo"])}\n  hueso: {m["hueso"]}\n  offsetHueso: {v3(off)}\n'
            f'  radio: {f(m["radio"])}\n  alcance: {f(m.get("alcance_v", 1.4))}\n' + ('  alcances:\n' + alc if alc else '  alcances: []\n') +
            f'  avance: {f(m["avance"])}\n  avanceFallo: {f(m["avanceFallo"])}\n  seguimiento: {f(m["seguimiento"])}\n'
            f'  seguimientoHasta: {f(m["seguimientoHasta"])}\n  danio: {m["danio"]}\n  danioBloqueo: {m["danioBloqueo"]}\n'
            f'  aturdimiento: {f(m["aturdimiento"])}\n  aturdimientoBloqueo: {f(m["aturdimientoBloqueo"])}\n  empuje: {f(m["empuje"])}\n'
            f'  empujeBloqueo: {f(m["empujeBloqueo"])}\n  costeEnergia: {f(m["costeEnergia"])}\n  desgasteGuardia: {f(m["desgasteGuardia"])}\n'
            f'  pesado: {int(m["pesado"])}\n  derriba: {int(m["derriba"])}\n  derribaEnContra: {int(m["derribaEnContra"])}\n'
            f'  imparable: {int(m["imparable"])}\n  armadura: {int(m["armadura"])}\n  barridoLateral: {f(m["barridoLateral"])}\n'
            f'  desplazamiento: {{x: {f(m["desplazamiento"][0])}, y: {f(m["desplazamiento"][1])}}}\n  rodear: {int(m["rodear"])}\n'
            f'  invulnerableDesde: {f(m["invulnerableDesde"])}\n  invulnerableHasta: {f(m["invulnerableHasta"])}\n' +
            ('  enlaces:\n' + links if links else '  enlaces: []\n') +
            f'  cancelEsquivaDesde: {f(m["cancelEsquivaDesde"])}\n  sonidoCarga: {m.get("sonidoCarga", "")}\n  sonidoBarrido: {m.get("sonidoBarrido", "")}\n'
            f'  clipAnticipacion: {f(m["anticipacion"])}\n  clipActivo: {f(m["activo"])}\n')
    return mono(SCRIPT['move'], name, body)


def custom_dodges(R):
    """Esquivas propias de los robots evasivos (Volt y Spectre): más largas y con más invulnerabilidad."""
    base = R['base']
    out = {}
    cfg = {'volt': dict(lat=1.35, back=-1.15, act=0.18, inv=(0.04, 0.24), invb=(0.04, 0.17)),
           'spectre': dict(lat=1.3, back=-1.2, act=0.2, inv=(0.03, 0.3), invb=(0.03, 0.22))}.get(R['id'])
    if not cfg:
        return None
    for kind, srcname in [('lado', f'{base}_Esquiva'), ('atras', f'{base}_EsquivaAtras')]:
        t = open(A + f'MonoBehaviour/{srcname}.asset', encoding='utf-8').read()
        name = f'{R["prefix"]}_Esquiva' + ('' if kind == 'lado' else 'Atras')
        t = re.sub(r'm_Name: .*', f'm_Name: {name}', t, count=1)
        t = re.sub(r'\n  id: .*', f'\n  id: {R["id"]}_{"esquiva" if kind == "lado" else "atras"}', t, count=1)
        if kind == 'lado':
            t = re.sub(r'\n  desplazamiento: \{[^}]*\}', f'\n  desplazamiento: {{x: {f(cfg["lat"])}, y: 0}}', t)
            inv = cfg['inv']
        else:
            t = re.sub(r'\n  desplazamiento: \{[^}]*\}', f'\n  desplazamiento: {{x: 0, y: {f(cfg["back"])}}}', t)
            inv = cfg['invb']
        t = re.sub(r'\n  activo: \S+', f'\n  activo: {f(cfg["act"])}', t)
        t = re.sub(r'\n  invulnerableDesde: \S+', f'\n  invulnerableDesde: {f(inv[0])}', t)
        t = re.sub(r'\n  invulnerableHasta: \S+', f'\n  invulnerableHasta: {f(inv[1])}', t)
        g = guid('move:' + name)
        d = A + f'{EXP}/Datos/{R["prefix"]}/'
        ensure_folder(A + f'{EXP}/Datos')
        ensure_folder(d)
        write(d + name + '.asset', t)
        write(d + name + '.asset.meta', meta_native(g, 11400000))
        out[kind] = g
    return out


def asset_guid(path):
    return re.search(r'guid: (\w+)', open(path + '.meta').read()).group(1)


def cues(lst):
    if not lst:
        return ' []\n'
    s = '\n'
    for c in lst:
        s += (f'  - t: {f(c["t"])}\n    nombre: {c["nombre"]}\n    quien: {c["quien"]}\n    hueso: {c["hueso"]}\n'
              f'    duracion: {f(c["duracion"])}\n    intensidad: {f(c["intensidad"])}\n')
    return s


def super_yaml(S, golpe_guid, name):
    imps = ''
    for im in S['impactos']:
        d = np.array(im['direccion'], float)
        d = d / max(np.linalg.norm(d), 1e-6)
        imps += (f'  - t: {f(im["t"])}\n    danio: {im["danio"]}\n    huesoAtacante: {im["huesoAtacante"]}\n    huesoVictima: {im["huesoVictima"]}\n'
                 f'    direccion: {v3(d)}\n    pausa: {im["pausa"]}\n    remate: {im["remate"]}\n    sonido: {im["sonido"]}\n    sacudida: {f(im["sacudida"])}\n')

    def track(keys):
        return ''.join(f'  - t: {f(k["t"])}\n    pos: {v3(k["pos"])}\n    yaw: {f(k["yaw"])}\n    suave: {k["suave"]}\n' for k in keys)
    shots = ''.join(f'  - t: {f(s["t"])}\n    posicion: {v3(s["posicion"])}\n    mira: {v3(s["mira"])}\n    fov: {f(s["fov"])}\n'
                    f'    corte: {s["corte"]}\n    mezcla: {f(s["mezcla"])}\n    deriva: {v3(s["deriva"])}\n' for s in S['planos'])
    body = (f'  id: {S["id"]}\n  nombre: {q(S["nombre"])}\n  descripcion: {q(S["descripcion"])}\n  resumen: {q(S["resumen"])}\n'
            f'  golpe: {ref(golpe_guid)}\n  sonidosArranque:{cues(S["sonidosArranque"])}  efectosArranque:{cues(S["efectosArranque"])}'
            f'  sonidosFallo:{cues(S["sonidosFallo"])}  efectosFallo:{cues(S["efectosFallo"])}  sonidosBloqueo: []\n'
            f'  duracion: {f(S["duracion"])}\n  distanciaInicial: {f(S["distancia"])}\n  clipAtacante: {S["clipbase"]}_Secuencia\n'
            f'  clipVictima: Recibe_{S["clipbase"]}\n  clipRecuperacion:\n  impactos:\n{imps}  pistaAtacante:\n{track(S["pistaAtacante"])}'
            f'  pistaVictima:\n{track(S["pistaVictima"])}  planos:\n{shots}  sonidos:{cues(S["sonidos"])}  efectos:{cues(S["efectos"])}'
            f'  victimaDerribada: 1\n  vueltaCamara: 0.35\n')
    return mono(SCRIPT['super'], name, body)


def robot_yaml(R, prefab_g, prefab_root, moves_g, dodge_g, super_g, clip_guids):
    src = open(A + f'MonoBehaviour/{R["base"]}.asset', encoding='utf-8').read()
    t = src
    t = re.sub(r'm_Name: .*', f'm_Name: {R["prefix"]}', t, count=1)

    def set_(k, v):
        nonlocal t
        t2 = re.sub(rf'\n  {k}: [^\n]*', f'\n  {k}: {v}', t, count=1)
        assert t2 != t or f'\n  {k}: {v}' in t, k
        t = t2
    set_('id', R['id'])
    set_('nombre', q(R['nombre']))
    set_('origen', q(R['origen']))
    set_('descripcion', q(R['descripcion']))
    set_('estilo', q(R['estilo']))
    set_('colorAcento', col(R['color']))
    set_('prefab', f'{{fileID: {prefab_root}, guid: {prefab_g}, type: 3}}')
    for k in ('potencia', 'velocidad', 'alcanceUI', 'resistencia'):
        set_(k, R['stats'][k])
    for k, v in R['body'].items():
        set_(k, f(v))
    for slot in ('ligero', 'pesado', 'patada', 'tecnica'):
        set_(slot, ref(moves_g[slot]))
    if dodge_g:
        set_('esquivaIzq', ref(dodge_g['lado']))
        set_('esquivaDer', ref(dodge_g['lado']))
        set_('esquivaAtras', ref(dodge_g['atras']))
    set_('super', ref(super_g))
    set_('prefijoSonido', R['sound'])
    cl = ''.join(f'  - {{fileID: 7400000, guid: {g}, type: 2}}\n' for g in clip_guids)
    t = re.sub(r'\n  clips:\n(?:  - \{[^}]*\}\n)+', '\n  clips:\n' + cl, t, count=1)
    return t


def main():
    D = pickle.load(open('/home/claude/build/design.pkl', 'rb'))
    ensure_folder(A + EXP)
    # --- scripts (GUIDs fijos; los .cs los escribimos aparte)
    armor_guid = guid('script:ExpansionArmor')
    # --- clips
    adir = A + f'{EXP}/Animaciones/'
    ensure_folder(adir)
    clip_g = {}
    for p in sorted(glob.glob('/home/claude/build/anims/*.anim')):
        name = os.path.basename(p)[:-5]
        g = guid('anim:' + name)
        shutil.copy(p, adir + name + '.anim')
        write(adir + name + '.anim.meta', meta_native(g, 7400000))
        clip_g[name] = g
    print('clips', len(clip_g))
    ensure_folder(A + f'{EXP}/Datos')
    new_robot_g = []
    for R in robots.ROBOTS:
        M, S = D[R['id']]
        mats = make_materials(R)
        prefab_g, root = make_prefab(R, mats, armor_guid)
        d = A + f'{EXP}/Datos/{R["prefix"]}/'
        ensure_folder(d)
        # movimientos
        names = {s: M[s]['nombre'] for s in ('ligero', 'ligero2', 'pesado', 'patada', 'tecnica')}
        g_by_slot = {s: guid('move:' + M[s]['id']) for s in names}
        g_by_slot['_names'] = names
        for s in names:
            m = M[s]
            m['clip'] = m['clip']
            av, ar = m.get('alcance_v', 1.4), m.get('alcance_r', 1.4)
            rr = [('remache', ar), ('vertice', av)] + [(o['id'], ar if o['base'] == 'Remache' else av) for o in robots.ROBOTS]
            fname = f'{R["prefix"]}_{m["clip"]}'
            write(d + fname + '.asset', move_yaml(m, g_by_slot, fname, rr))
            write(d + fname + '.asset.meta', meta_native(g_by_slot[s], 11400000))
        g = S['golpe']
        gg = guid('move:' + g['id'])
        av, ar = g['alcance_v'], g['alcance_r']
        rr = [('remache', ar), ('vertice', av)] + [(o['id'], ar if o['base'] == 'Remache' else av) for o in robots.ROBOTS]
        fname = f'{R["prefix"]}_{S["clipbase"]}'
        write(d + fname + '.asset', move_yaml(g, {'_names': {}}, fname, rr))
        write(d + fname + '.asset.meta', meta_native(gg, 11400000))
        sg = guid('super:' + S['id'])
        sname = f'Super_{S["clipbase"]}'
        write(d + sname + '.asset', super_yaml(S, gg, sname))
        write(d + sname + '.asset.meta', meta_native(sg, 11400000))
        dodge_g = custom_dodges(R)
        mine = sorted(g2 for n, g2 in clip_g.items() if n.startswith(R['prefix'] + '_'))
        rg = guid('robot:' + R['id'])
        txt = robot_yaml(R, prefab_g, root, g_by_slot, dodge_g, sg, mine)
        write(d + R['prefix'] + '.asset', txt)
        write(d + R['prefix'] + '.asset.meta', meta_native(rg, 11400000))
        new_robot_g.append(rg)
        print(R['id'], 'clips', len(mine))
    # --- catálogo: añade los 6 robots detrás de los originales
    cat = open(A + 'Resources/Catalogo.asset', encoding='utf-8').read()
    if guid('robot:titan') not in cat:
        add = ''.join(f'  - {{fileID: 11400000, guid: {g}, type: 2}}\n' for g in new_robot_g)
        cat = cat.replace('  arenas:\n', add + '  arenas:\n', 1)
        write(A + 'Resources/Catalogo.asset', cat)
    # --- originales: solo se añaden las reacciones a los súper nuevos
    for orig in ('Remache', 'Vertice'):
        p = A + f'MonoBehaviour/{orig}.asset'
        t = open(p, encoding='utf-8').read()
        extra = [clip_g[n] for n in sorted(clip_g) if n.startswith(orig + '_Recibe_')]
        add = ''.join(f'  - {{fileID: 7400000, guid: {g}, type: 2}}\n' for g in extra if g not in t)
        if add:
            t = t.replace('  mezclaDefecto:', add + '  mezclaDefecto:', 1)
            write(p, t)
        print(orig, '+', len(extra), 'reacciones')


if __name__ == '__main__':
    main()

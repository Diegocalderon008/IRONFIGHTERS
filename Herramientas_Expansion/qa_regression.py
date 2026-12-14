"""Regresión estática completa tras las correcciones QA.
1) referencias GUID  2) YAML  3) clips de cada robot  4) archivos originales intactos  5) cambios frente a la copia previa al QA."""
import os
import re
import sys
import glob
import json
import hashlib
import yaml

ROOT = '/home/claude/proj/wiwiwiw/ExportedProject/'
A = ROOT + 'Assets/'
ORIG = '/home/claude/backup_original/'
PREQA = '/home/claude/qa/backup_pre_QA/'
OUT = {}


def strip_unity(t):
    t = re.sub(r'^%.*\n', '', t, flags=re.M)
    return [d for d in re.split(r'^--- !u!\d+ &-?\d+.*\n', t, flags=re.M) if d.strip()]


def guids_defined():
    g = {}
    for m in glob.glob(A + '**/*.meta', recursive=True):
        mm = re.search(r'^guid: (\w+)', open(m, encoding='utf-8', errors='ignore').read(), flags=re.M)
        if mm:
            g[mm.group(1)] = m[:-5]
    return g


def check_refs(G):
    files = [p for p in glob.glob(A + 'Expansion/**/*', recursive=True) if p.endswith(('.asset', '.prefab', '.mat', '.anim'))]
    files += [A + 'Resources/Catalogo.asset', A + 'MonoBehaviour/Remache.asset', A + 'MonoBehaviour/Vertice.asset']
    builtin = {'0000000000000000e000000000000000', '0000000000000000f000000000000000', '0000000000000000d000000000000000'}
    total = 0
    bad = []
    for p in files:
        for g in re.findall(r'guid: (\w{32})', open(p, encoding='utf-8').read()):
            total += 1
            if g not in G and g not in builtin:
                bad.append((os.path.relpath(p, A), g))
    return dict(archivos=len(files), referencias=total, rotas=len(bad), ejemplos=bad[:10])


def check_yaml():
    files = [p for p in glob.glob(A + 'Expansion/**/*', recursive=True) if p.endswith(('.asset', '.prefab', '.mat')) and '/Modelos/' not in p]
    files += [A + 'Resources/Catalogo.asset', A + 'MonoBehaviour/Remache.asset', A + 'MonoBehaviour/Vertice.asset']
    files += sorted(glob.glob(A + 'Expansion/Modelos/*.asset'))[:12]
    files += sorted(glob.glob(A + 'Expansion/Animaciones/**/*.anim', recursive=True))[::10]
    bad = []
    for p in files:
        try:
            for d in strip_unity(open(p, encoding='utf-8').read()):
                yaml.load(d, Loader=yaml.CSafeLoader)
        except Exception as e:
            bad.append((os.path.relpath(p, A), str(e)[:80]))
    return dict(archivos=len(files), errores=len(bad), ejemplos=bad[:5])


def load_mb(p):
    return yaml.load(strip_unity(open(p, encoding='utf-8').read())[0], Loader=yaml.CSafeLoader)['MonoBehaviour']


def check_clips(G):
    cat = load_mb(A + 'Resources/Catalogo.asset')
    robots = [G[r['guid']] for r in cat['robots']]
    supers = []
    res = {}
    datas = {}
    for rp in robots:
        d = load_mb(rp)
        datas[d['id']] = (rp, d)
        if d.get('super') and d['super'].get('guid'):
            supers.append(load_mb(G[d['super']['guid']]))
    for rid, (rp, d) in datas.items():
        names = set()
        for c in d['clips']:
            p = G.get(c.get('guid'))
            if p is None:
                names.add('<ROTO>')
                continue
            n = re.search(r'm_Name: (.*)', open(p, encoding='utf-8').read()).group(1).strip()
            names.add(n.split('_', 1)[1] if '_' in n else n)
        need = set()
        pend = [d[k] for k in ('ligero', 'pesado', 'patada', 'tecnica', 'esquivaIzq', 'esquivaAtras') if d.get(k) and d[k].get('guid')]
        seen = set()
        while pend:
            ref = pend.pop()
            if ref['guid'] in seen:
                continue
            seen.add(ref['guid'])
            m = load_mb(G[ref['guid']])
            for k in ('clip', 'clipFallo', 'clipBloqueado'):
                if m.get(k):
                    need.add(m[k])
            for l in m.get('enlaces') or []:
                if l.get('destino') and l['destino'].get('guid'):
                    pend.append(l['destino'])
        s = load_mb(G[d['super']['guid']])
        g = load_mb(G[s['golpe']['guid']])
        need |= {g['clip'], g.get('clipFallo') or g['clip'], s['clipAtacante']}
        need |= {x['clipVictima'] for x in supers}
        miss = sorted(n for n in need if n not in names)
        res[rid] = dict(clips=len(d['clips']), necesarios=len(need), faltan=miss, rotos='<ROTO>' in names)
    return res


def h(p):
    return hashlib.md5(open(p, 'rb').read()).hexdigest()


def tree_diff(base, label):
    """Compara Assets + ProjectSettings + Packages con una copia."""
    cur = {}
    for sub in ('Assets', 'ProjectSettings', 'Packages'):
        for p in glob.glob(ROOT + sub + '/**/*', recursive=True):
            if os.path.isfile(p):
                cur[os.path.relpath(p, ROOT)] = p
    old = {}
    for sub in ('Assets', 'ProjectSettings', 'Packages'):
        for p in glob.glob(base + sub + '/**/*', recursive=True):
            if os.path.isfile(p):
                old[os.path.relpath(p, base)] = p
    added = sorted(set(cur) - set(old))
    removed = sorted(set(old) - set(cur))
    changed = sorted(k for k in set(cur) & set(old) if os.path.getsize(cur[k]) != os.path.getsize(old[k]) or h(cur[k]) != h(old[k]))
    return dict(base=label, nuevos=len(added), eliminados=removed, modificados=changed)


if __name__ == '__main__':
    G = guids_defined()
    OUT['referencias'] = check_refs(G)
    print('refs', OUT['referencias'], flush=True)
    OUT['yaml'] = check_yaml()
    print('yaml', OUT['yaml'], flush=True)
    OUT['clips'] = check_clips(G)
    print('clips', OUT['clips'], flush=True)
    base_orig = ORIG if os.path.isdir(ORIG + 'Assets') else (glob.glob(ORIG + '**/ExportedProject/', recursive=True) or [ORIG])[0]
    OUT['vs_original'] = tree_diff(base_orig, 'export original')
    m = OUT['vs_original']
    print('vs original: nuevos', m['nuevos'], 'eliminados', len(m['eliminados']), 'modificados', len(m['modificados']))
    print('  modificados no-Expansion:', [x for x in m['modificados'] if '/Expansion/' not in x])
    base_pre = PREQA if os.path.isdir(PREQA + 'Assets') else (glob.glob(PREQA + '**/ExportedProject/', recursive=True) or [PREQA])[0]
    OUT['vs_preQA'] = tree_diff(base_pre, 'copia previa al QA')
    m = OUT['vs_preQA']
    print('vs pre-QA: nuevos', m['nuevos'], 'eliminados', len(m['eliminados']), 'modificados', len(m['modificados']))
    json.dump(OUT, open('/home/claude/qa/qa_regresion.json', 'w'), ensure_ascii=False, indent=1)

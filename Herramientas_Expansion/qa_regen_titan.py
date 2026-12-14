"""BUG-07: rehace Titan_Sismo y Titan_Cataclismo_Secuencia con menos descenso de pelvis (rodilla bajo el suelo)."""
import sys, glob, shutil, pickle, numpy as np
sys.path.insert(0, '/home/claude/tools')
import gen_anims as G, moves, supers, robots
from posekit import Builder
from calib import measure
from unityio import write_clip
R = [r for r in robots.ROBOTS if r['id'] == 'titan'][0]
b = G.base(R['base'])
bd = Builder(b, dict(R['style'], prefix=R['prefix']))
M = moves.titan()
m = M['tecnica']
keys, over = M[m['clip']]
c, mvp, rv, rr = measure(bd, b, m, keys, m['clip'])
D = pickle.load(open('/home/claude/build/design.pkl', 'rb'))
old = D['titan'][0]['tecnica']
print('offset antes', np.round(old['offset_final'], 3), 'después', np.round(mvp['offset'], 3), 'alcance', old['alcance_v'], old['alcance_r'], '->', rv, rr)
S = supers.titan()
cs = bd.bake(S['clipbase'] + '_Secuencia', G.resolve_vt(S, S['seq']))
DST = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/Expansion/Animaciones/'
for clip, name in ((c, 'Sismo'), (cs, 'Cataclismo_Secuencia')):
    clip.name = 'Titan_' + name
    write_clip(clip, f'{G.OUT}/{clip.name}.anim')
    dst = glob.glob(DST + '**/' + clip.name + '.anim', recursive=True)
    assert len(dst) == 1
    shutil.copyfile(f'{G.OUT}/{clip.name}.anim', dst[0])
old['offset_final'] = tuple(float(x) for x in mvp['offset']); old['alcance_v'] = rv; old['alcance_r'] = rr
pickle.dump(D, open('/home/claude/build/design.pkl', 'wb'))

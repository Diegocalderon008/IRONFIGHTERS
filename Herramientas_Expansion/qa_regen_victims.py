"""Regenera solo los 60 clips de reacción a los súper nuevos (BUG-06). Mismos nombres -> mismos GUID (los .meta no se tocan)."""
import sys, glob, pickle, shutil
sys.path.insert(0, '/home/claude/tools')
import gen_anims as G
from unityio import write_clip
import robots
D = pickle.load(open('/home/claude/build/design.pkl', 'rb'))
DST = '/home/claude/proj/wiwiwiw/ExportedProject/Assets/Expansion/Animaciones/'
allr = [('Remache', 'Remache'), ('Vertice', 'Vertice')] + [(R['base'], R['prefix']) for R in robots.ROBOTS]
n = 0
for R in robots.ROBOTS:
    M, S = D[R['id']]
    for bname, prefix in allr:
        c = G.build_victim(G.base(bname), prefix, S, S['victima'])
        c.name = f'{prefix}_Recibe_{S["clipbase"]}'
        write_clip(c, f'{G.OUT}/{c.name}.anim')
        dst = glob.glob(DST + '**/' + c.name + '.anim', recursive=True)
        assert len(dst) == 1, c.name
        shutil.copyfile(f'{G.OUT}/{c.name}.anim', dst[0])
        n += 1
print('clips regenerados', n)

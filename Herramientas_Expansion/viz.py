import sys; sys.path.insert(0,'/home/claude/tools')
import matplotlib; matplotlib.use('Agg'); import matplotlib.pyplot as plt
from unityio import *
BONES_LINKS=None
def links(sk):
    out=[]
    for n,p in sk.parent.items():
        if p and p!=sk.root and n in BONESET and p in BONESET: out.append((p,n))
    return out
BONESET=set('Pelvis Cintura Torso Cuello Cabeza Hombro.L Brazo.L Antebrazo.L Mano.L Hombro.R Brazo.R Antebrazo.R Mano.R GuiaPiston Piston Muslo.L Pierna.L Pie.L Punta.L Muslo.R Pierna.R Pie.R Punta.R'.split())
def draw(ax,P,lk,view,color='k',off=(0,0,0)):
    i,j={'side':(2,1),'front':(0,1),'top':(0,2)}[view]
    for a,b in lk:
        if a in P and b in P:
            pa=P[a]+off; pb=P[b]+off
            c='r' if b.endswith('.R') else ('b' if b.endswith('.L') else color)
            ax.plot([pa[i],pb[i]],[pa[j],pb[j]],c,lw=2)
def sheet(frames,fn,titles=None,views=('side','front','top')):
    n=len(frames); fig,axs=plt.subplots(len(views),n,figsize=(2.2*n,2.4*len(views)))
    import numpy as np
    axs=np.atleast_2d(axs).reshape(len(views),n)
    for k,fr in enumerate(frames):
        for v,view in enumerate(views):
            ax=axs[v,k]
            for (P,lk,col,off) in fr: draw(ax,P,lk,view,col,np.array(off))
            ax.set_aspect('equal'); ax.set_xlim(-1.2,2.8 if view!='front' else 1.2); ax.set_ylim(-0.1,2.6) if view!='top' else ax.set_ylim(-1,1.2)
            ax.tick_params(labelsize=5)
            if titles and v==0: ax.set_title(titles[k],fontsize=7)
    plt.tight_layout(); plt.savefig(fn,dpi=70); plt.close()

"""Superataques exclusivos de los 6 robots nuevos.

En las claves del atacante, una mano o pie puede apuntar a ('vt', altura, separacion, lateral):
un punto sobre la línea víctima->atacante, a 'separacion' metros del centro de la víctima.
"""
from robots import P
from moves import mv


def imp(t, d, ha, hv, dirv, pausa=3, remate=0, sonido='Golpe_Metal_Pesado', sac=0.4):
    return dict(t=t, danio=d, huesoAtacante=ha, huesoVictima=hv, direccion=dirv, pausa=pausa, remate=remate, sonido=sonido, sacudida=sac)


def cue(t, nombre, quien='atacante', hueso='Torso', dur=0.0, k=0.0):
    return dict(t=t, nombre=nombre, quien=quien, hueso=hueso, duracion=dur, intensidad=k)


def shot(t, pos, mira, fov=40, corte=1, mezcla=0.0, deriva=(0, 0, 0)):
    return dict(t=t, posicion=pos, mira=mira, fov=fov, corte=corte, mezcla=mezcla, deriva=deriva)


def rk(t, x, y, z, yaw, suave=0):
    return dict(t=t, pos=(x, y, z), yaw=yaw, suave=suave)


ON = dict(articulaciones=1.0)
ONE = dict(articulaciones=1.0, estela=1.0)


# ======================================================================= TITAN
def titan():
    hitp = P(spine=(0, 16, 0), pelvis=(0, -0.08, 0.12, 0, 0, 0), hL=(-0.06, 1.42, 1.12), hR=(0.14, 1.42, 1.12), eL=(-1, -0.3, 0), eR=(1, -0.3, 0), sig=ONE)
    inicio = [(0, P(), 'io'),
              (0.22, P(spine=(0, -6, 0), pelvis=(0, -0.1, -0.06, 0, 0, 0), hL=(-0.5, 1.2, -0.05), hR=(0.55, 1.2, -0.05), eL=(-1, -0.2, -0.4), eR=(1, -0.2, -0.4), sig=ON), 'out2'),
              (0.45, P(spine=(0, -10, 0), pelvis=(0, -0.14, -0.08, 0, 0, 0), hL=(-0.55, 1.15, -0.1), hR=(0.6, 1.15, -0.1), eL=(-1, -0.2, -0.4), eR=(1, -0.2, -0.4), sig=ON), 'io'),
              (0.55, hitp, 'in'), (0.67, hitp, 'lin'),
              (0.85, P(spine=(0, 10, 0), pelvis=(0, -0.05, 0.06, 0, 0, 0), hL=(-0.15, 1.5, 0.8), hR=(0.25, 1.5, 0.8)), 'out2'),
              (1.07, P(), 'io')]
    fallo = [k if i != 5 else (k[0], P(spine=(0, 30, 0), pelvis=(0, -0.16, 0.22, 0, 0, 0), hL=(-0.05, 1.2, 1.2), hR=(0.15, 1.2, 1.2)), 'out2') for i, k in enumerate(inicio)]
    golpe = mv(id='titan_cataclismo', nombre='Cataclismo hidráulico', entrada=5, tipo=3, altura=1, clip='Cataclismo_Inicio',
               clipFallo='Cataclismo_Fallo', clipBloqueado='Cataclismo_Fallo', anticipacion=0.55, activo=0.12, recuperacion=0.4,
               recuperacionExtraFallo=0.18, hueso='Mano.R', offset=(0, -0.1, 0), radio=0.24, avance=0.6, seguimiento=150,
               danio=4, aturdimiento=0.6, empuje=0.5, armadura=1, funcion='Arranque del súper: embestida con los dos puños.')
    seq = [(0.0, hitp, 'io'),
           (0.16, P(spine=(-26, 6, 0), pelvis=(0, -0.08, 0.02, -10, 0, 0), hL=(-0.7, 1.3, 0.35), eL=(-1, 0, -0.3), hR=(0.3, 1.6, 0.5), sig=ON), 'out2'),
           (0.32, P(spine=(32, 14, 0), pelvis=(0, -0.08, 0.06, 16, 0, 0), hL=('vt', 1.22, 0.3), eL=(-1, -0.5, 0), hR=(0.3, 1.6, 0.4), sig=ONE), 'in'),
           (0.5, P(spine=(26, 6, 0), pelvis=(0, -0.06, 0.02, 12, 0, 0), hR=(0.72, 1.3, 0.25), eR=(1, 0, -0.3), hL=(-0.3, 1.55, 0.5), sig=ON), 'out2'),
           (0.66, P(spine=(-34, 14, 0), pelvis=(0, -0.08, 0.06, -16, 0, 0), hR=('vt', 1.22, 0.3), eR=(1, -0.5, 0), hL=(-0.3, 1.55, 0.5), sig=ONE), 'in'),
           (0.84, P(spine=(-10, 4, 0), pelvis=(0, -0.03, 0.02, 0, 0, 0), sig=ON), 'out2'),
           (1.05, P(spine=(0, -16, 0), pelvis=(0, 0.04, -0.06, 0, 0, 0), hL=(-0.12, 2.35, 0.05), hR=(0.2, 2.35, 0.05), eL=(-1, 0.3, -0.3), eR=(1, 0.3, -0.3), sig=ON), 'out2'),
           (1.2, P(spine=(0, -18, 0), pelvis=(0, 0.06, -0.08, 0, 0, 0), hL=(-0.12, 2.4, 0.0), hR=(0.2, 2.4, 0.0), eL=(-1, 0.3, -0.3), eR=(1, 0.3, -0.3), sig=ON), 'io'),
           (1.28, P(spine=(0, 64, 0), pelvis=(0, -0.28, 0.12, 0, 0, 0), hL=(-0.08, 0.14, 0.72), hR=(0.2, 0.14, 0.72), eL=(-1, 0.5, 0), eR=(1, 0.5, 0), sig=ONE), 'in'),
           (1.42, P(spine=(16, 32, 0), pelvis=(0, -0.2, 0.06, 14, 0, 0), hR=(0.5, 0.9, 0.0), eR=(1, -0.3, -0.3), hL=(-0.35, 1.2, 0.6), sig=ON), 'out2'),
           (1.55, P(spine=(-36, -14, 0), pelvis=(0, 0.06, 0.14, -22, 0, 0), hR=('vt', 1.85, 0.22), eR=(1, -0.6, 0.3), hL=(-0.3, 1.5, 0.4), sig=ONE), 'in'),
           (1.85, P(spine=(-30, -20, 0), pelvis=(0, 0.06, 0.1, -18, 0, 0), hR=(0.2, 2.45, 0.6), eR=(1, 0, 0.3), hL=(-0.3, 1.5, 0.4), sig=ON), 'out2'),
           (2.3, P(), 'io')]
    return dict(
        id='titan_cataclismo', nombre='Cataclismo hidráulico', clipbase='Cataclismo',
        descripcion='Abre los compresores y embiste con los dos puños. Si entra, castiga el costado con dos ganchos, levanta los puños sobre la cabeza y los clava en el suelo: la onda sísmica levanta al rival y un uppercut con toda la presión acumulada lo lanza por los aires (36 de daño).',
        resumen='Dos ganchos al cuerpo, puñetazo sísmico al suelo y un uppercut que estalla.',
        golpe=golpe, inicio=inicio, fallo=fallo, seq=seq, duracion=2.3, distancia=1.35, victima='normal',
        pistaAtacante=[rk(0, 0, 0, 0, 0), rk(1.38, 0, 0, 0, 0), rk(1.52, 0, 0, 0.22, 0, 1), rk(2.3, 0, 0, 0.22, 0)],
        pistaVictima=[rk(0, 0, 0, 1.35, 180), rk(0.32, 0.06, 0, 1.42, 168, 1), rk(0.5, 0.06, 0, 1.42, 168), rk(0.66, -0.06, 0, 1.47, 194, 1),
                      rk(1.0, 0, 0, 1.5, 180, 1), rk(1.28, 0, 0, 1.5, 180), rk(1.36, 0, 0.42, 1.55, 180, 1), rk(1.55, 0, 0.55, 1.62, 180, 1),
                      rk(1.78, 0, 1.25, 2.55, 180, 1), rk(2.02, 0, 0, 3.3, 180), rk(2.3, 0, 0, 3.42, 180, 1)],
        impactos=[imp(0, 4, 'Mano.R', 'Torso', (0, 0, 1), 3, 0, 'Golpe_Metal_Pesado', 0.45),
                  imp(0.32, 6, 'Mano.L', 'Torso', (0.5, 0, 0.866), 3, 0, 'Golpe_Gancho', 0.4),
                  imp(0.66, 6, 'Mano.R', 'Torso', (-0.5, 0, 0.866), 3, 0, 'Golpe_Gancho', 0.45),
                  imp(1.28, 6, 'Mano.R', 'Pelvis', (0, 1, 0), 4, 0, 'Titan_SuperSismo', 0.8),
                  imp(1.55, 14, 'Mano.R', 'Cabeza', (0, 0.8, 0.6), 7, 1, 'Golpe_Remate', 1.0)],
        planos=[shot(0, (3.7, 0.9, 0.45), (0, 1.25, 0.9)),
                shot(0.3, (-1.3, 1.85, 3.5), (0, 1.15, 0.55)),
                shot(0.98, (2.7, 0.45, -1.5), (0, 1.35, 1.0)),
                shot(1.46, (4.9, 1.3, 1.3), (0, 1.5, 1.9), deriva=(0, 0, 0.35))],
        sonidos=[cue(0.3, 'Titan_SuperGolpe', 'atacante', 'Mano.L'), cue(0.64, 'Titan_SuperGolpe', 'atacante', 'Mano.R'),
                 cue(1.0, 'Titan_SuperCarga', 'atacante', 'Torso', 0.25), cue(1.55, 'Super_Explosion_Titan', 'victima', 'Cabeza'),
                 cue(2.02, 'Caida_Super', 'victima', 'Pelvis')],
        efectos=[cue(0, 'OndaImpacto', 'victima', 'Torso'), cue(0.32, 'TitanGolpe', 'victima', 'Torso'), cue(0.66, 'TitanGolpe', 'victima', 'Torso'),
                 cue(1.0, 'TitanCarga', 'atacante', 'Torso', 0.3), cue(1.28, 'TitanSismo', 'atacante', 'Mano.R', 0, 1.3),
                 cue(1.55, 'TitanExplosion', 'victima', 'Cabeza'), cue(2.02, 'PolvoCaida', 'victima', 'Pelvis')],
        sonidosArranque=[cue(0, 'Titan_SuperActiva', 'atacante', 'Torso'), cue(0.22, 'Titan_SuperCarga', 'atacante', 'Torso', 0.3)],
        efectosArranque=[cue(0.08, 'TitanCarga', 'atacante', 'Torso', 0.45), cue(0.5, 'PolvoArranque', 'atacante', 'Pie.R')],
        sonidosFallo=[cue(0, 'Titan_SuperFallo', 'atacante', 'Torso')],
        efectosFallo=[cue(0, 'PolvoPie', 'atacante', 'Pie.L')],
    )


# ======================================================================= VOLT
def volt():
    hitp = P(spine=(-36, 14, 0), pelvis=(0, -0.06, 0.12, -16, 0, 0), hR=(0.06, 1.66, 1.12), eR=(1, -0.3, 0), hL=(0.1, 1.75, 0.35), sig=ONE)
    inicio = [(0, P(), 'io'),
              (0.12, P(spine=(22, 10, 0), pelvis=(0, -0.12, -0.05, 12, 0, 0), hR=(0.45, 1.5, 0.0), hL=(0.1, 1.6, 0.4), sig=ON), 'out2'),
              (0.22, hitp, 'in'), (0.42, hitp, 'lin'),
              (0.56, P(spine=(-14, 6, 0), hR=(0.3, 1.75, 0.6), sig=ON), 'out2'),
              (0.72, P(), 'io')]
    fallo = [k if i != 4 else (k[0], P(spine=(-44, 22, 0), pelvis=(0, -0.12, 0.2, -22, 0, 0), hR=(0.0, 1.5, 1.2)), 'out2') for i, k in enumerate(inicio)]
    golpe = mv(id='volt_tormenta', nombre='Tormenta relámpago', entrada=5, tipo=3, altura=1, clip='Tormenta_Inicio',
               clipFallo='Tormenta_Fallo', clipBloqueado='Tormenta_Fallo', anticipacion=0.22, activo=0.2, recuperacion=0.3,
               recuperacionExtraFallo=0.14, hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.16, avance=0.0, seguimiento=240,
               desplazamiento=(0.5, 2.4), invulnerableDesde=0.2, invulnerableHasta=0.34,
               danio=4, aturdimiento=0.5, empuje=0.4, funcion='Arranque del súper: carrera relámpago.')
    crouch = P(pelvis=(0, -0.1, 0, 0, 0, 0), spine=(0, 14, 0), hL=(0.05, 1.55, 0.35), hR=(0.3, 1.55, 0.2), sig=dict(articulaciones=1.0, ojos=0.4))
    seq = [(0.0, hitp, 'io'),
           (0.1, crouch, 'out2'), (0.12, crouch, 'snap'),
           (0.25, P(spine=(28, 8, 0), pelvis=(0, -0.04, 0.08, 12, 0, 0), hL=('vt', 1.5, 0.3), eL=(-1, -0.3, 0), sig=ONE), 'in'),
           (0.4, crouch, 'out2'), (0.42, crouch, 'snap'),
           (0.48, P(pelvis=(0, -0.02, -0.03, 40, 0, 0), spine=(30, -4, 0), ftL=(40, 0, 0), fR=(0.3, 0.45, -0.2), kR=(0.6, 0.4, 0.6), sig=dict(apoyoR=0.0, articulaciones=1.0)), 'out2'),
           (0.55, P(pelvis=(0, 0.02, 0.02, 80, -8, 0), spine=(8, -16, -10), ftL=(80, 0, 0), fR=('vt', 1.2, 0.28), kR=(0.6, 1, 0.3), sig=dict(apoyoR=0.0, estela=1.0, articulaciones=1.0)), 'in'),
           (0.7, crouch, 'out2'), (0.72, crouch, 'snap'),
           (0.85, P(spine=(-34, 10, 0), pelvis=(0, -0.04, 0.1, -16, 0, 0), hR=('vt', 1.5, 0.3), eR=(1, -0.3, 0), handR=(0, -50, 0), sig=ONE), 'in'),
           (1.0, crouch, 'out2'), (1.02, crouch, 'snap'),
           (1.22, P(pelvis=(0, -0.12, -0.06, 0, 0, 0), spine=(0, -6, 0), hL=(-0.25, 1.25, 0.05), hR=(0.45, 1.25, 0.05), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), sig=dict(articulaciones=1.0, ojos=1.0)), 'out2'),
           (1.35, P(pelvis=(0, -0.08, 0.12, 0, 0, 0), spine=(0, 14, 0), hL=('vt', 1.45, 0.42, -0.08), hR=('vt', 1.45, 0.42, 0.12), eL=(-1, -0.5, 0), eR=(1, -0.5, 0), sig=ONE), 'in'),
           (1.62, P(pelvis=(0, -0.06, 0.1, 0, 0, 0), spine=(0, 12, 0), hL=(0.0, 1.5, 1.0), hR=(0.18, 1.5, 1.0), sig=ON), 'lin'),
           (2.0, P(), 'io')]
    return dict(
        id='volt_tormenta', nombre='Tormenta relámpago', clipbase='Tormenta',
        descripcion='Sale disparado en línea recta atravesando los golpes. Si el primer impacto entra, desaparece y reaparece en tres puntos alrededor del rival, golpeando desde cada uno con un chispazo, y vuelve al frente para soltar una descarga a dos manos que lo lanza (30 de daño).',
        resumen='Tres apariciones instantáneas alrededor del rival y una descarga final a dos manos.',
        golpe=golpe, inicio=inicio, fallo=fallo, seq=seq, duracion=2.0, distancia=1.2, victima='normal',
        pistaAtacante=[rk(0, 0, 0, 0, 0), rk(0.1, 0, 0, 0, 0), rk(0.12, -1.05, 0, 1.25, 90), rk(0.4, -1.05, 0, 1.25, 90),
                       rk(0.42, 0.0, 0, 2.42, 180), rk(0.7, 0.0, 0, 2.42, 180), rk(0.72, 1.05, 0, 1.2, -90), rk(1.0, 1.05, 0, 1.2, -90),
                       rk(1.02, 0, 0, 0.12, 0), rk(1.35, 0, 0, 0.22, 0, 1), rk(2.0, 0, 0, 0.22, 0)],
        pistaVictima=[rk(0, 0, 0, 1.2, 180), rk(0.25, 0, 0, 1.2, 180), rk(0.32, 0.08, 0, 1.22, 166, 1), rk(0.55, 0.08, 0, 1.22, 166),
                      rk(0.62, 0.06, 0, 1.12, 180, 1), rk(0.85, 0.06, 0, 1.12, 180), rk(0.92, -0.02, 0, 1.16, 195, 1), rk(1.35, 0, 0, 1.2, 180, 1),
                      rk(1.6, 0, 0.95, 2.5, 180, 1), rk(1.84, 0, 0, 3.3, 180), rk(2.0, 0, 0, 3.4, 180, 1)],
        impactos=[imp(0, 4, 'Mano.R', 'Torso', (0, 0, 1), 3, 0, 'Golpe_Corte', 0.35),
                  imp(0.25, 4, 'Mano.L', 'Torso', (1, 0, 0), 3, 0, 'Volt_SuperZap', 0.35),
                  imp(0.55, 4, 'Pie.R', 'Torso', (0, 0, -1), 3, 0, 'Golpe_Patada', 0.4),
                  imp(0.85, 4, 'Mano.R', 'Hombro.R', (-1, 0, 0), 3, 0, 'Volt_SuperZap', 0.4),
                  imp(1.35, 14, 'Mano.R', 'Torso', (0, 0.4, 0.917), 6, 1, 'Volt_SuperDescarga', 0.9)],
        planos=[shot(0, (4.0, 1.0, 0.6), (0, 1.3, 1.15)),
                shot(0.1, (0.3, 4.4, -1.9), (0, 1.0, 1.25)),
                shot(0.98, (0.9, 1.1, 3.9), (0, 1.45, 0.5)),
                shot(1.42, (4.8, 1.2, 1.5), (0, 1.4, 2.2), deriva=(0, 0, 0.45))],
        sonidos=[cue(0.1, 'Volt_SuperParpadeo', 'atacante', 'Pelvis'), cue(0.4, 'Volt_SuperParpadeo', 'atacante', 'Pelvis'),
                 cue(0.7, 'Volt_SuperParpadeo', 'atacante', 'Pelvis'), cue(1.0, 'Volt_SuperParpadeo', 'atacante', 'Pelvis'),
                 cue(1.06, 'Volt_SuperCarga', 'atacante', 'Torso', 0.25), cue(1.35, 'Super_Explosion_Volt', 'victima', 'Torso'),
                 cue(1.84, 'Caida_Super', 'victima', 'Pelvis')],
        efectos=[cue(0, 'OndaImpacto', 'victima', 'Torso'), cue(0.1, 'VoltParpadeo', 'atacante', 'Pelvis'), cue(0.4, 'VoltParpadeo', 'atacante', 'Pelvis'),
                 cue(0.7, 'VoltParpadeo', 'atacante', 'Pelvis'), cue(1.0, 'VoltParpadeo', 'atacante', 'Pelvis'),
                 cue(0.25, 'VoltChispazo', 'victima', 'Torso'), cue(0.55, 'VoltChispazo', 'victima', 'Torso'), cue(0.85, 'VoltChispazo', 'victima', 'Torso'),
                 cue(1.05, 'VoltCarga', 'atacante', 'Torso', 0.3), cue(1.35, 'VoltDescargaFinal', 'victima', 'Torso', 0, 1.2),
                 cue(1.84, 'PolvoCaida', 'victima', 'Pelvis')],
        sonidosArranque=[cue(0, 'Volt_SuperActiva', 'atacante', 'Torso'), cue(0.2, 'Volt_SuperParpadeo', 'atacante', 'Pelvis')],
        efectosArranque=[cue(0.06, 'VoltCarga', 'atacante', 'Torso', 0.16), cue(0.22, 'PolvoArranque', 'atacante', 'Pie.R')],
        sonidosFallo=[cue(0, 'Volt_SuperFallo', 'atacante', 'Pie.L')],
        efectosFallo=[cue(0, 'PolvoDerrape', 'atacante', 'Pie.L', 0.3)],
    )


# ======================================================================= PYRAX
def pyrax():
    hitp = P(spine=(-28, 12, 0), pelvis=(0, -0.06, 0.12, -14, 0, 0), hR=(0.12, 1.5, 1.2), eR=(1, -0.4, 0), handR=(0, -55, 0), hL=(-0.25, 1.55, 0.45), sig=ONE)
    inicio = [(0, P(), 'io'),
              (0.2, P(spine=(0, -14, 0), pelvis=(0, 0.02, -0.04, 0, 0, 0), hL=(-0.85, 1.65, -0.1), hR=(0.9, 1.65, -0.1), eL=(-1, 0, -0.3), eR=(1, 0, -0.3), sig=ON), 'out2'),
              (0.38, P(spine=(10, -6, 0), pelvis=(0, -0.04, -0.06, 6, 0, 0), hL=(-0.7, 1.55, 0.0), hR=(0.55, 1.35, -0.1), sig=ON), 'io'),
              (0.48, hitp, 'in'), (0.6, hitp, 'lin'),
              (0.78, P(spine=(-10, 6, 0), hR=(0.35, 1.6, 0.75), sig=ON), 'out2'),
              (0.96, P(), 'io')]
    fallo = [k if i != 5 else (k[0], P(spine=(-40, 24, 0), pelvis=(0, -0.12, 0.2, -22, 0, 0), hR=(0.0, 1.3, 1.35)), 'out2') for i, k in enumerate(inicio)]
    golpe = mv(id='pyrax_supernova', nombre='Supernova', entrada=5, tipo=3, altura=1, clip='Supernova_Inicio',
               clipFallo='Supernova_Fallo', clipBloqueado='Supernova_Fallo', anticipacion=0.48, activo=0.12, recuperacion=0.36,
               recuperacionExtraFallo=0.16, hueso='Mano.R', offset=(0, -0.1, 0), radio=0.2, avance=0.45, seguimiento=170,
               danio=4, aturdimiento=0.55, empuje=0.45, armadura=1, funcion='Arranque del súper: palma incandescente.')
    seq = [(0.0, hitp, 'io'),
           (0.15, P(spine=(-22, 4, 0), hL=(-0.7, 1.4, 0.3), eL=(-1, 0, -0.3), hR=(0.3, 1.6, 0.45), sig=ON), 'out2'),
           (0.3, P(spine=(30, 12, 0), pelvis=(0, -0.07, 0.06, 14, 0, 0), hL=('vt', 1.35, 0.3), eL=(-1, -0.4, 0), hR=(0.3, 1.6, 0.4), sig=ONE), 'in'),
           (0.47, P(spine=(24, 4, 0), hR=(0.72, 1.25, 0.2), eR=(1, -0.2, -0.3), hL=(-0.3, 1.55, 0.5), sig=ON), 'out2'),
           (0.62, P(spine=(-32, 6, 0), pelvis=(0, -0.05, 0.06, -15, 0, 0), hR=('vt', 1.5, 0.3), eR=(1, -0.6, 0), hL=(-0.3, 1.55, 0.5), sig=ONE), 'in'),
           (0.8, P(spine=(-6, 4, 0), sig=ON), 'out2'),
           (0.98, P(pelvis=(0, -0.1, 0, 0, 0, 0), spine=(0, 12, 0), hL=(0.12, 1.45, 0.45), hR=(-0.05, 1.45, 0.45), eL=(-1, -0.3, 0), eR=(1, -0.3, 0), sig=ON), 'out2'),
           (1.2, P(pelvis=(0, 0.04, -0.04, 0, 0, 0), spine=(0, -20, 0), head=(0, -18, 0), hL=(-0.85, 1.75, -0.15), hR=(0.9, 1.75, -0.15), eL=(-1, 0.3, -0.2), eR=(1, 0.3, -0.2), sig=ON), 'out2'),
           (1.38, P(pelvis=(0, -0.06, -0.06, 0, 0, 0), spine=(0, -6, 0), hL=(-0.3, 1.5, 0.25), hR=(0.35, 1.5, 0.25), eL=(-1, -0.2, -0.3), eR=(1, -0.2, -0.3), sig=ON), 'io'),
           (1.45, P(pelvis=(0, -0.1, 0.14, 0, 0, 0), spine=(0, 16, 0), hL=(-0.08, 1.45, 1.25), hR=(0.2, 1.45, 1.25), eL=(-1, -0.4, 0), eR=(1, -0.4, 0), handL=(0, -55, 0), handR=(0, -55, 0), sig=ONE), 'in'),
           (1.85, P(pelvis=(0, -0.08, 0.1, 0, 0, 0), spine=(0, 12, 0), hL=(-0.1, 1.45, 1.1), hR=(0.22, 1.45, 1.1), sig=ON), 'lin'),
           (2.3, P(), 'io')]
    return dict(
        id='pyrax_supernova', nombre='Supernova', clipbase='Supernova',
        descripcion='Abre los brazos y deja que el núcleo se ponga al rojo. Si la palma entra, encadena dos ganchos que estallan en llamas, se separa, absorbe todo el calor del núcleo y libera una enorme onda de fuego que barre al rival (32 de daño).',
        resumen='Dos ganchos ardientes, carga del núcleo y una onda de fuego gigante.',
        golpe=golpe, inicio=inicio, fallo=fallo, seq=seq, duracion=2.3, distancia=1.4, victima='normal',
        pistaAtacante=[rk(0, 0, 0, 0, 0), rk(0.8, 0, 0, 0, 0), rk(1.0, 0, 0, -0.5, 0, 1), rk(1.4, 0, 0, -0.5, 0), rk(1.47, 0, 0, -0.35, 0, 1), rk(2.3, 0, 0, -0.35, 0)],
        pistaVictima=[rk(0, 0, 0, 1.4, 180), rk(0.3, 0, 0, 1.4, 180), rk(0.38, -0.05, 0, 1.47, 194, 1), rk(0.62, -0.05, 0, 1.47, 194),
                      rk(0.7, 0.05, 0, 1.55, 170, 1), rk(1.0, 0, 0, 1.58, 180, 1), rk(1.45, 0, 0, 1.58, 180),
                      rk(1.7, 0, 1.0, 2.8, 180, 1), rk(1.96, 0, 0, 3.6, 180), rk(2.3, 0, 0, 3.75, 180, 1)],
        impactos=[imp(0, 4, 'Mano.R', 'Torso', (0, 0, 1), 3, 0, 'Golpe_Metal_Pesado', 0.45),
                  imp(0.3, 5, 'Mano.L', 'Torso', (0.6, 0, 0.8), 3, 0, 'Pyrax_SuperExplosion', 0.45),
                  imp(0.62, 5, 'Mano.R', 'Torso', (-0.6, 0, 0.8), 3, 0, 'Pyrax_SuperExplosion', 0.5),
                  imp(1.45, 18, 'Mano.R', 'Torso', (0, 0.35, 0.937), 7, 1, 'Super_Explosion_Pyrax', 1.0)],
        planos=[shot(0, (3.8, 0.9, 0.5), (0, 1.25, 1.0)),
                shot(0.92, (1.1, 1.0, 1.7), (0, 1.5, -0.5)),
                shot(1.4, (4.7, 1.0, 1.3), (0, 1.3, 1.6), deriva=(0, 0, 0.4))],
        sonidos=[cue(0.98, 'Pyrax_SuperNucleo', 'atacante', 'Torso', 0.45), cue(1.45, 'Super_Explosion_Pyrax', 'atacante', 'Torso'),
                 cue(1.96, 'Caida_Super', 'victima', 'Pelvis')],
        efectos=[cue(0, 'OndaImpacto', 'victima', 'Torso'), cue(0.3, 'PyraxExplosionGolpe', 'victima', 'Torso'), cue(0.62, 'PyraxExplosionGolpe', 'victima', 'Torso'),
                 cue(0.98, 'PyraxNucleo', 'atacante', 'Torso', 0.47), cue(1.45, 'PyraxOndaFuego', 'atacante', 'Torso', 0.5, 1.2),
                 cue(1.96, 'PolvoCaida', 'victima', 'Pelvis')],
        sonidosArranque=[cue(0, 'Pyrax_SuperActiva', 'atacante', 'Torso'), cue(0.18, 'Pyrax_SuperNucleo', 'atacante', 'Torso', 0.3)],
        efectosArranque=[cue(0.1, 'PyraxNucleo', 'atacante', 'Torso', 0.38), cue(0.45, 'PolvoArranque', 'atacante', 'Pie.R')],
        sonidosFallo=[cue(0, 'Pyrax_SuperFallo', 'atacante', 'Torso')],
        efectosFallo=[cue(0, 'PolvoPie', 'atacante', 'Pie.L')],
    )


# ======================================================================= FROST
def frost():
    hitp = P(spine=(-30, 10, 0), pelvis=(0, -0.04, 0.1, -14, 0, 0), hR=(0.08, 1.62, 1.12), eR=(1, -0.3, 0), handR=(0, -55, 0), hL=(0.1, 1.72, 0.35), sig=ONE)
    inicio = [(0, P(), 'io'),
              (0.14, P(pelvis=(0, -0.08, -0.03, 0, 0, 0), spine=(0, 6, 0), hL=(-0.05, 1.45, 0.3), hR=(0.25, 1.45, 0.3), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), sig=ON), 'out2'),
              (0.26, P(spine=(18, 0, 0), pelvis=(0, -0.06, -0.04, 10, 0, 0), hR=(0.45, 1.45, -0.05), hL=(0.05, 1.6, 0.45), sig=ON), 'io'),
              (0.32, hitp, 'in'), (0.44, hitp, 'lin'),
              (0.6, P(spine=(-10, 4, 0), hR=(0.3, 1.75, 0.6), sig=ON), 'out2'),
              (0.76, P(), 'io')]
    fallo = [k if i != 5 else (k[0], P(spine=(-40, 20, 0), pelvis=(0, -0.1, 0.18, -20, 0, 0), hR=(0.0, 1.5, 1.2)), 'out2') for i, k in enumerate(inicio)]
    golpe = mv(id='frost_cero', nombre='Cero absoluto', entrada=5, tipo=3, altura=1, clip='CeroAbsoluto_Inicio',
               clipFallo='CeroAbsoluto_Fallo', clipBloqueado='CeroAbsoluto_Fallo', anticipacion=0.32, activo=0.12, recuperacion=0.32,
               recuperacionExtraFallo=0.14, hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.17, avance=0.35, seguimiento=220,
               danio=4, aturdimiento=0.6, empuje=0.3, funcion='Arranque del súper: palma criogénica.')
    stance = P(pelvis=(0, -0.04, 0, 0, 0, 0), spine=(0, 4, 0), sig=ON)
    seq = [(0.0, hitp, 'io'),
           (0.22, P(pelvis=(0, -0.06, 0, 0, 0, 0), spine=(0, 4, 0), hL=(-0.1, 1.5, 0.45), hR=(0.3, 1.5, 0.45), sig=ON), 'out2'),
           (0.4, stance, 'io'),
           (0.55, P(spine=(26, 6, 0), pelvis=(0, -0.03, 0.08, 10, 0, 0), hL=('vt', 1.5, 0.3), eL=(-1, -0.3, 0), handL=(0, -55, 0), sig=ONE), 'in'),
           (0.72, stance, 'out2'),
           (0.95, P(spine=(-30, 6, 0), pelvis=(0, -0.03, 0.08, -12, 0, 0), hR=('vt', 1.45, 0.3), eR=(1, -0.3, 0), handR=(0, -55, 0), sig=ONE), 'in'),
           (1.12, stance, 'out2'),
           (1.3, P(pelvis=(0, -0.1, -0.05, 0, 0, 0), spine=(0, -4, 0), hL=(-0.3, 1.3, 0.0), hR=(0.55, 1.3, 0.0), eL=(-1, -0.5, -0.2), eR=(1, -0.5, -0.2), sig=ON), 'out2'),
           (1.48, P(pelvis=(0, -0.1, -0.07, 0, 0, 0), spine=(0, -6, 0), hL=(-0.32, 1.28, -0.04), hR=(0.58, 1.28, -0.04), eL=(-1, -0.5, -0.2), eR=(1, -0.5, -0.2), sig=ON), 'io'),
           (1.55, P(pelvis=(0, -0.08, 0.12, 0, 0, 0), spine=(0, 14, 0), hL=('vt', 1.45, 0.34, -0.1), hR=('vt', 1.45, 0.34, 0.12), eL=(-1, -0.4, 0), eR=(1, -0.4, 0), handL=(0, -55, 0), handR=(0, -55, 0), sig=ONE), 'in'),
           (1.85, P(pelvis=(0, -0.06, 0.1, 0, 0, 0), spine=(0, 10, 0), hL=(-0.02, 1.5, 1.0), hR=(0.2, 1.5, 1.0), sig=ON), 'lin'),
           (2.2, P(), 'io')]
    return dict(
        id='frost_cero', nombre='Cero absoluto', clipbase='CeroAbsoluto',
        descripcion='Golpe de palma con el núcleo a temperatura criogénica. Si entra, el rival queda congelado dentro de un bloque de escarcha; Frost lo rodea, golpea dos veces por los costados agrietando el hielo y lo revienta con una doble palma que lo lanza entre esquirlas (32 de daño).',
        resumen='Congela al rival, lo agrieta por los dos costados y revienta el hielo con una doble palma.',
        golpe=golpe, inicio=inicio, fallo=fallo, seq=seq, duracion=2.2, distancia=1.3, victima='frozen',
        pistaAtacante=[rk(0, 0, 0, 0, 0), rk(0.3, 0, 0, 0, 0), rk(0.45, -0.95, 0, 1.25, 90, 1), rk(0.72, -0.95, 0, 1.25, 90),
                       rk(0.8, -0.5, 0, 0.45, 40, 1), rk(0.88, 0.95, 0, 1.3, -90, 1), rk(1.12, 0.95, 0, 1.3, -90),
                       rk(1.26, 0, 0, 0.25, 0, 1), rk(1.55, 0, 0, 0.3, 0), rk(2.2, 0, 0, 0.3, 0)],
        pistaVictima=[rk(0, 0, 0, 1.3, 180), rk(0.1, 0, 0, 1.34, 180, 1), rk(1.55, 0, 0, 1.34, 180),
                      rk(1.8, 0, 0.75, 2.4, 180, 1), rk(2.02, 0, 0, 3.1, 180), rk(2.2, 0, 0, 3.2, 180, 1)],
        impactos=[imp(0, 4, 'Mano.R', 'Torso', (0, 0, 1), 3, 0, 'Frost_SuperHielo', 0.4),
                  imp(0.55, 5, 'Mano.L', 'Torso', (1, 0, 0), 3, 0, 'Frost_SuperCristal', 0.35),
                  imp(0.95, 5, 'Mano.R', 'Torso', (-1, 0, 0), 3, 0, 'Frost_SuperCristal', 0.4),
                  imp(1.55, 18, 'Mano.R', 'Torso', (0, 0.2, 0.98), 8, 1, 'Super_Explosion_Frost', 1.0)],
        planos=[shot(0, (4.0, 1.0, 0.5), (0, 1.3, 1.1)),
                shot(0.38, (2.5, 2.5, 3.7), (0, 1.25, 1.3), deriva=(-0.7, 0, 0)),
                shot(1.2, (-0.9, 0.9, 3.4), (0, 1.4, 0.4)),
                shot(1.6, (4.6, 1.2, 1.4), (0, 1.3, 1.9), deriva=(0, 0, 0.35))],
        sonidos=[cue(0.04, 'Frost_SuperCongelar', 'victima', 'Torso'), cue(1.28, 'Frost_SuperCarga', 'atacante', 'Torso', 0.25),
                 cue(1.55, 'Super_Explosion_Frost', 'victima', 'Torso'), cue(2.02, 'Caida_Super', 'victima', 'Pelvis')],
        efectos=[cue(0, 'FrostCongelar', 'victima', 'Torso', 1.55), cue(0.55, 'FrostGrieta', 'victima', 'Torso'), cue(0.95, 'FrostGrieta', 'victima', 'Torso'),
                 cue(1.28, 'FrostCarga', 'atacante', 'Torso', 0.27), cue(1.55, 'FrostEstallido', 'victima', 'Torso', 0, 1.2),
                 cue(2.02, 'PolvoCaida', 'victima', 'Pelvis')],
        sonidosArranque=[cue(0, 'Frost_SuperActiva', 'atacante', 'Torso'), cue(0.12, 'Frost_SuperCarga', 'atacante', 'Torso', 0.2)],
        efectosArranque=[cue(0.05, 'FrostCarga', 'atacante', 'Torso', 0.27)],
        sonidosFallo=[cue(0, 'Frost_SuperFallo', 'atacante', 'Torso')],
        efectosFallo=[cue(0, 'PolvoPie', 'atacante', 'Pie.L')],
    )


# ======================================================================= SPECTRE
def spectre():
    hitp = P(spine=(-36, 14, 0), pelvis=(0, -0.08, 0.12, -16, 0, 0), hR=(0.06, 1.6, 1.12), eR=(1, -0.3, 0), hL=(0.1, 1.62, 0.35), sig=ONE)
    inicio = [(0, P(), 'io'),
              (0.15, P(pelvis=(0, -0.16, -0.05, 0, 0, 0), spine=(0, 22, 0), hL=(-0.05, 1.3, 0.35), hR=(0.3, 1.3, 0.2), sig=dict(articulaciones=1.0, ojos=0.3)), 'out2'),
              (0.25, hitp, 'in'), (0.43, hitp, 'lin'),
              (0.58, P(spine=(-14, 6, 0), hR=(0.3, 1.65, 0.6), sig=ON), 'out2'),
              (0.73, P(), 'io')]
    fallo = [k if i != 4 else (k[0], P(spine=(-44, 22, 0), pelvis=(0, -0.14, 0.2, -22, 0, 0), hR=(0.0, 1.45, 1.2)), 'out2') for i, k in enumerate(inicio)]
    golpe = mv(id='spectre_legion', nombre='Legión espectral', entrada=5, tipo=3, altura=1, clip='Legion_Inicio',
               clipFallo='Legion_Fallo', clipBloqueado='Legion_Fallo', anticipacion=0.25, activo=0.18, recuperacion=0.3,
               recuperacionExtraFallo=0.14, hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.16, avance=0.0, seguimiento=260,
               desplazamiento=(0.6, 2.2), invulnerableDesde=0.2, invulnerableHasta=0.36,
               danio=4, aturdimiento=0.5, empuje=0.4, funcion='Arranque del súper: corte fantasma.')
    low = P(pelvis=(0, -0.16, 0, 0, 0, 0), spine=(0, 20, 0), hL=(0.0, 1.35, 0.35), hR=(0.3, 1.35, 0.25), sig=dict(articulaciones=1.0, ojos=0.6))
    seq = [(0.0, hitp, 'io'),
           (0.14, low, 'out2'), (0.16, low, 'snap'),
           (0.35, P(spine=(30, 10, 0), pelvis=(0, -0.06, 0.08, 12, 0, 0), hL=('vt', 1.45, 0.3), eL=(-1, -0.2, 0.3), sig=ONE), 'in'),
           (0.44, low, 'out2'), (0.46, low, 'snap'),
           (0.65, P(spine=(-40, 10, 0), pelvis=(0, -0.06, 0.08, -18, 0, 0), hR=('vt', 1.45, 0.3), eR=(1, 0.2, 0.3), sig=ONE), 'in'),
           (0.74, low, 'out2'), (0.76, low, 'snap'),
           (0.84, P(pelvis=(0, -0.02, -0.03, 40, 0, 0), spine=(28, -4, 0), ftL=(40, 0, 0), fR=(0.3, 0.45, -0.2), kR=(0.6, 0.4, 0.6), sig=dict(apoyoR=0.0, articulaciones=1.0)), 'out2'),
           (0.95, P(pelvis=(0, 0.02, 0.02, 80, -8, 0), spine=(8, -16, -10), ftL=(80, 0, 0), fR=('vt', 1.15, 0.26), kR=(0.6, 1, 0.3), sig=dict(apoyoR=0.0, estela=1.0, articulaciones=1.0)), 'in'),
           (1.05, low, 'out2'), (1.07, low, 'snap'),
           (1.3, P(pelvis=(0, -0.24, -0.04, 0, 0, 0), spine=(0, 28, 0), hL=(-0.1, 1.15, 0.3), hR=(0.35, 1.1, 0.15), sig=dict(articulaciones=1.0, ojos=1.0)), 'out2'),
           (1.45, P(pelvis=(0, 0.06, 0.12, -14, 0, 0), spine=(-26, -12, 0), hR=('vt', 1.85, 0.24), eR=(1, -0.6, 0.3), hL=(0.0, 1.6, 0.4), sig=ONE), 'in'),
           (1.8, P(pelvis=(0, 0.04, 0.1, -10, 0, 0), spine=(-20, -14, 0), hR=(0.15, 2.35, 0.55), hL=(0.0, 1.6, 0.4), sig=ON), 'out2'),
           (2.3, P(), 'io')]
    return dict(
        id='spectre_legion', nombre='Legión espectral', clipbase='Legion',
        descripcion='Se lanza en un corte fantasma que atraviesa los golpes. Si entra, se desdobla: aparece en tres puntos alrededor del rival y deja una copia holográfica en cada uno; las copias convergen sobre el rival y Spectre remata con un golpe ascendente (32 de daño).',
        resumen='Tres copias holográficas rodean al rival, convergen y Spectre remata desde abajo.',
        golpe=golpe, inicio=inicio, fallo=fallo, seq=seq, duracion=2.3, distancia=1.25, victima='normal',
        pistaAtacante=[rk(0, 0, 0, 0, 0), rk(0.14, 0, 0, 0, 0), rk(0.16, -1.0, 0, 1.15, 85), rk(0.44, -1.0, 0, 1.15, 85),
                       rk(0.46, 1.0, 0, 1.35, -85), rk(0.74, 1.0, 0, 1.35, -85), rk(0.76, 0.0, 0, 2.45, 180), rk(1.05, 0.0, 0, 2.45, 180),
                       rk(1.07, 0, 0, 0.1, 0), rk(1.45, 0, 0, 0.25, 0, 1), rk(2.3, 0, 0, 0.25, 0)],
        pistaVictima=[rk(0, 0, 0, 1.25, 180), rk(0.35, 0, 0, 1.25, 180), rk(0.42, 0.1, 0, 1.25, 165, 1), rk(0.65, 0.1, 0, 1.25, 165),
                      rk(0.72, -0.1, 0, 1.3, 195, 1), rk(0.95, -0.1, 0, 1.3, 195), rk(1.02, 0, 0, 1.18, 180, 1), rk(1.45, 0, 0, 1.2, 180, 1),
                      rk(1.7, 0, 0.9, 2.5, 180, 1), rk(1.95, 0, 0, 3.3, 180), rk(2.3, 0, 0, 3.4, 180, 1)],
        impactos=[imp(0, 4, 'Mano.R', 'Torso', (0, 0, 1), 3, 0, 'Golpe_Corte', 0.35),
                  imp(0.35, 5, 'Mano.L', 'Torso', (1, 0, 0), 3, 0, 'Spectre_SuperCorte', 0.35),
                  imp(0.65, 5, 'Mano.R', 'Torso', (-1, 0, 0), 3, 0, 'Spectre_SuperCorte', 0.35),
                  imp(0.95, 5, 'Pie.R', 'Torso', (0, 0, -1), 3, 0, 'Golpe_Patada', 0.4),
                  imp(1.45, 13, 'Mano.R', 'Cabeza', (0, 0.6, 0.8), 7, 1, 'Super_Explosion_Spectre', 1.0)],
        planos=[shot(0, (4.0, 1.0, 0.6), (0, 1.3, 1.1)),
                shot(0.15, (0.2, 4.6, -1.5), (0, 1.0, 1.3)),
                shot(1.22, (1.1, 1.0, -1.4), (0, 1.5, 1.3)),
                shot(1.52, (4.8, 1.3, 1.6), (0, 1.4, 2.2), deriva=(0, 0, 0.4))],
        sonidos=[cue(0.14, 'Spectre_SuperFase', 'atacante', 'Pelvis'), cue(0.44, 'Spectre_SuperFase', 'atacante', 'Pelvis'),
                 cue(0.74, 'Spectre_SuperFase', 'atacante', 'Pelvis'), cue(1.04, 'Spectre_SuperFase', 'atacante', 'Pelvis'),
                 cue(1.28, 'Spectre_SuperConvergencia', 'victima', 'Torso'), cue(1.45, 'Super_Explosion_Spectre', 'victima', 'Cabeza'),
                 cue(1.95, 'Caida_Super', 'victima', 'Pelvis')],
        efectos=[cue(0, 'OndaImpacto', 'victima', 'Torso'),
                 cue(0.15, 'SpectreEco', 'atacante', 'Pelvis', 1.3), cue(0.45, 'SpectreEco', 'atacante', 'Pelvis', 1.0),
                 cue(0.75, 'SpectreEco', 'atacante', 'Pelvis', 0.7), cue(1.05, 'SpectreEco', 'atacante', 'Pelvis', 0.4),
                 cue(0.35, 'SpectreCorte', 'victima', 'Torso'), cue(0.65, 'SpectreCorte', 'victima', 'Torso'), cue(0.95, 'SpectreCorte', 'victima', 'Torso'),
                 cue(1.3, 'SpectreConvergencia', 'victima', 'Torso'), cue(1.45, 'SpectreFinal', 'victima', 'Cabeza', 0, 1.2),
                 cue(1.95, 'PolvoCaida', 'victima', 'Pelvis')],
        sonidosArranque=[cue(0, 'Spectre_SuperActiva', 'atacante', 'Torso'), cue(0.18, 'Spectre_SuperFase', 'atacante', 'Pelvis')],
        efectosArranque=[cue(0.12, 'SpectreEco', 'atacante', 'Pelvis', 0.5), cue(0.25, 'PolvoArranque', 'atacante', 'Pie.R')],
        sonidosFallo=[cue(0, 'Spectre_SuperFallo', 'atacante', 'Pie.L')],
        efectosFallo=[cue(0, 'PolvoDerrape', 'atacante', 'Pie.L', 0.3)],
    )


# ======================================================================= GRAVITAS
def gravitas():
    hitp = P(spine=(0, 12, 0), pelvis=(0, -0.06, 0.08, 0, 0, 0), hL=(-0.08, 1.45, 1.1), hR=(0.14, 1.45, 1.1), eL=(-1, -0.4, 0), eR=(1, -0.4, 0), handL=(0, -55, 0), handR=(0, -55, 0), sig=ONE)
    cup = P(spine=(0, -4, 0), pelvis=(0, -0.04, -0.03, 0, 0, 0), hL=(-0.1, 1.5, 0.55), hR=(0.16, 1.5, 0.55), eL=(-1, -0.5, 0), eR=(1, -0.5, 0), sig=ON)
    inicio = [(0, P(), 'io'), (0.22, cup, 'out2'),
              (0.38, P(spine=(0, -8, 0), pelvis=(0, -0.06, -0.06, 0, 0, 0), hL=(-0.1, 1.55, 0.4), hR=(0.16, 1.55, 0.4), eL=(-1, -0.5, 0), eR=(1, -0.5, 0), sig=ON), 'io'),
              (0.45, hitp, 'in'), (0.59, hitp, 'lin'),
              (0.78, P(spine=(0, 4, 0), hL=(-0.2, 1.55, 0.8), hR=(0.26, 1.55, 0.8), sig=ON), 'out2'),
              (0.95, P(), 'io')]
    fallo = [k if i != 5 else (k[0], P(spine=(0, 22, 0), pelvis=(0, -0.1, 0.16, 0, 0, 0), hL=(-0.05, 1.3, 1.15), hR=(0.12, 1.3, 1.15)), 'out2') for i, k in enumerate(inicio)]
    golpe = mv(id='gravitas_singularidad', nombre='Singularidad', entrada=5, tipo=3, altura=1, clip='Singularidad_Inicio',
               clipFallo='Singularidad_Fallo', clipBloqueado='Singularidad_Fallo', anticipacion=0.45, activo=0.14, recuperacion=0.36,
               recuperacionExtraFallo=0.16, hueso='Mano.R', radio=0.5, hit_point=(0.0, 1.3, 1.95), avance=0.05, seguimiento=200,
               danio=4, aturdimiento=0.55, empuje=0.0, funcion='Arranque del súper: esfera gravitatoria lanzada.')
    def squeeze(t, k):
        return (t, P(spine=(0, 4, 0), pelvis=(0, -0.05, 0.02, 0, 0, 0), hL=(-0.12 + 0.0 * k, 1.78, 0.75), hR=(0.18, 1.78, 0.75), eL=(-1, -0.3, 0), eR=(1, -0.3, 0), sig=ONE), 'in')
    def opened(t):
        return (t, P(spine=(0, -6, 0), pelvis=(0, -0.03, -0.02, 0, 0, 0), hL=(-0.4, 1.82, 0.6), hR=(0.46, 1.82, 0.6), eL=(-1, -0.2, 0), eR=(1, -0.2, 0), sig=ON), 'out2')
    seq = [(0.0, hitp, 'io'),
           (0.25, P(spine=(0, -14, 0), pelvis=(0, -0.02, -0.06, 0, 0, 0), hL=(-0.25, 1.5, 0.35), hR=(0.3, 1.5, 0.35), eL=(-1, -0.4, -0.2), eR=(1, -0.4, -0.2), sig=ON), 'out2'),
           opened(0.55), opened(0.68), squeeze(0.8, 0), opened(0.95), squeeze(1.1, 0), opened(1.25), squeeze(1.4, 0),
           (1.6, P(spine=(0, -14, 0), pelvis=(0, -0.06, -0.06, 0, 0, 0), hL=(-0.7, 1.4, -0.05), hR=(0.75, 1.4, -0.05), eL=(-1, -0.3, -0.3), eR=(1, -0.3, -0.3), sig=ON), 'out2'),
           (1.78, P(spine=(0, -16, 0), pelvis=(0, -0.08, -0.08, 0, 0, 0), hL=(-0.72, 1.38, -0.1), hR=(0.78, 1.38, -0.1), eL=(-1, -0.3, -0.3), eR=(1, -0.3, -0.3), sig=ON), 'io'),
           (1.85, P(spine=(0, 16, 0), pelvis=(0, -0.08, 0.14, 0, 0, 0), hL=('vt', 1.45, 0.45, -0.1), hR=('vt', 1.45, 0.45, 0.14), eL=(-1, -0.4, 0), eR=(1, -0.4, 0), handL=(0, -55, 0), handR=(0, -55, 0), sig=ONE), 'in'),
           (2.15, P(spine=(0, 12, 0), pelvis=(0, -0.06, 0.1, 0, 0, 0), hL=(-0.08, 1.45, 1.05), hR=(0.14, 1.45, 1.05), sig=ON), 'lin'),
           (2.5, P(), 'io')]
    return dict(
        id='gravitas_singularidad', nombre='Singularidad', clipbase='Singularidad',
        descripcion='Junta las manos, crea una esfera de masa concentrada y la lanza. Si atrapa al rival, lo arrastra hasta él y lo mantiene flotando y girando dentro de la esfera mientras la comprime tres veces; después abre los brazos y libera toda la energía de golpe (32 de daño).',
        resumen='Atrapa al rival en una esfera, lo comprime tres veces y libera la energía de golpe.',
        golpe=golpe, inicio=inicio, fallo=fallo, seq=seq, duracion=2.5, distancia=2.1, victima='levitate',
        pistaAtacante=[rk(0, 0, 0, 0, 0), rk(1.8, 0, 0, 0, 0), rk(1.88, 0, 0, 0.12, 0, 1), rk(2.5, 0, 0, 0.12, 0)],
        pistaVictima=[rk(0, 0, 0, 2.1, 180), rk(0.5, 0, 0.5, 1.5, 180, 1), rk(0.8, 0, 0.58, 1.48, 250, 1), rk(1.05, 0, 0.62, 1.48, 320, 1),
                      rk(1.3, 0, 0.6, 1.48, 30, 1), rk(1.55, 0, 0.62, 1.48, 100, 1), rk(1.78, 0, 0.6, 1.46, 180, 1), rk(1.85, 0, 0.6, 1.46, 180),
                      rk(2.1, 0, 1.0, 2.9, 180, 1), rk(2.34, 0, 0, 3.75, 180), rk(2.5, 0, 0, 3.85, 180, 1)],
        impactos=[imp(0, 4, 'Mano.R', 'Torso', (0, 0, 1), 3, 0, 'Gravitas_SuperPulso', 0.4),
                  imp(0.8, 4, 'Mano.L', 'Torso', (0, 1, 0), 2, 0, 'Gravitas_SuperPulso', 0.3),
                  imp(1.1, 4, 'Mano.R', 'Torso', (0, 1, 0), 2, 0, 'Gravitas_SuperPulso', 0.3),
                  imp(1.4, 4, 'Mano.L', 'Torso', (0, 1, 0), 2, 0, 'Gravitas_SuperPulso', 0.35),
                  imp(1.85, 16, 'Mano.R', 'Torso', (0, 0.3, 0.954), 8, 1, 'Super_Explosion_Gravitas', 1.0)],
        planos=[shot(0, (4.3, 1.0, 0.9), (0, 1.4, 1.4)),
                shot(0.45, (0.9, 0.8, -2.2), (0, 1.8, 1.5)),
                shot(1.2, (2.6, 1.6, 3.6), (0, 1.75, 1.4), deriva=(-0.8, 0, 0)),
                shot(1.8, (5.0, 1.3, 1.8), (0, 1.5, 2.4), deriva=(0, 0, 0.35))],
        sonidos=[cue(0, 'Gravitas_SuperEsfera', 'victima', 'Torso', 1.8), cue(1.6, 'Gravitas_SuperCarga', 'atacante', 'Torso', 0.25),
                 cue(1.85, 'Super_Explosion_Gravitas', 'victima', 'Torso'), cue(2.34, 'Caida_Super', 'victima', 'Pelvis')],
        efectos=[cue(0, 'GravitasEsfera', 'victima', 'Torso', 1.85), cue(0.8, 'GravitasPulso', 'victima', 'Torso'), cue(1.1, 'GravitasPulso', 'victima', 'Torso'),
                 cue(1.4, 'GravitasPulso', 'victima', 'Torso'), cue(1.6, 'GravitasCarga', 'atacante', 'Torso', 0.25),
                 cue(1.85, 'GravitasLiberacion', 'victima', 'Torso', 0, 1.2), cue(2.34, 'PolvoCaida', 'victima', 'Pelvis')],
        sonidosArranque=[cue(0, 'Gravitas_SuperActiva', 'atacante', 'Torso'), cue(0.2, 'Gravitas_SuperCarga', 'atacante', 'Torso', 0.25)],
        efectosArranque=[cue(0.15, 'GravitasCarga', 'atacante', 'Torso', 0.3), cue(0.45, 'GravitasProyectil', 'atacante', 'Mano.R', 0.14)],
        sonidosFallo=[cue(0, 'Gravitas_SuperFallo', 'atacante', 'Torso')],
        efectosFallo=[cue(0, 'GravitasPulso', 'atacante', 'Mano.R')],
    )


SUPERS = dict(titan=titan, volt=volt, pyrax=pyrax, frost=frost, spectre=spectre, gravitas=gravitas)


def victory(rid):
    """Animación de victoria propia de cada robot."""
    if rid == 'titan':
        return [(0, P(), 'io'),
                (0.35, P(spine=(0, -10, 0), pelvis=(0, 0.02, 0, 0, 0, 0), hL=(-0.75, 1.95, 0.05), hR=(0.8, 1.95, 0.05), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), sig=ON), 'out2'),
                (0.7, P(spine=(0, -14, 0), pelvis=(0, 0.03, 0, 0, 0, 0), hL=(-0.7, 2.05, 0.1), hR=(0.75, 2.05, 0.1), eL=(-1, -0.7, 0), eR=(1, -0.7, 0), head=(0, -10, 0), sig=ON), 'io'),
                (0.95, P(spine=(0, 14, 0), pelvis=(0, -0.08, 0.04, 0, 0, 0), hL=(-0.05, 1.45, 0.6), hR=(0.12, 1.45, 0.6), eL=(-1, 0, 0), eR=(1, 0, 0), sig=ON), 'in'),
                (1.4, P(spine=(0, 10, 0), pelvis=(0, -0.06, 0.03, 0, 0, 0), hL=(-0.05, 1.47, 0.62), hR=(0.12, 1.47, 0.62)), 'lin'),
                (2.0, P(spine=(0, -8, 0), hL=(-0.7, 1.95, 0.1), hR=(0.75, 1.95, 0.1), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), head=(0, -8, 0)), 'io'),
                (2.6, P(spine=(0, -8, 0), hL=(-0.7, 1.95, 0.1), hR=(0.75, 1.95, 0.1), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), head=(0, -8, 0)), 'lin')]
    if rid == 'volt':
        return [(0, P(), 'io'),
                (0.25, P(pelvis=(0, -0.08, 0, -40, 0, 0), spine=(-30, 6, 0), ftL=(-40, 0, 0), ftR=(-40, 0, 0), sig=ON), 'out2'),
                (0.55, P(pelvis=(0, 0.0, 0, 30, 0, 0), spine=(20, -6, 0), ftL=(30, 0, 0), ftR=(30, 0, 0), hR=(0.35, 2.45, 0.2), eR=(1, 0, 0.2), sig=ONE), 'out2'),
                (1.1, P(pelvis=(0, 0.0, 0, 25, 0, 0), spine=(18, -8, 0), ftL=(25, 0, 0), ftR=(25, 0, 0), hR=(0.3, 2.5, 0.25), eR=(1, 0, 0.2), head=(0, -12, 0)), 'lin'),
                (1.5, P(pelvis=(0, -0.03, 0.04, -10, 0, 0), spine=(-20, 4, 0), hR=(0.15, 1.75, 1.0), eR=(1, 0, 0), hL=(0.05, 1.55, 0.3)), 'out2'),
                (2.4, P(pelvis=(0, -0.03, 0.04, -10, 0, 0), spine=(-20, 4, 0), hR=(0.15, 1.76, 1.02), eR=(1, 0, 0), hL=(0.05, 1.55, 0.3)), 'lin')]
    if rid == 'pyrax':
        return [(0, P(), 'io'),
                (0.4, P(spine=(0, 10, 0), pelvis=(0, -0.08, 0, 0, 0, 0), hL=(0.0, 1.35, 0.45), hR=(0.12, 1.35, 0.45), sig=ON), 'out2'),
                (0.8, P(spine=(0, -22, 0), pelvis=(0, 0.03, -0.03, 0, 0, 0), head=(0, -22, 0), hL=(-0.9, 2.1, 0.0), hR=(0.95, 2.1, 0.0), eL=(-1, 0, -0.3), eR=(1, 0, -0.3), sig=ONE), 'out'),
                (1.8, P(spine=(0, -24, 0), pelvis=(0, 0.03, -0.03, 0, 0, 0), head=(0, -24, 0), hL=(-0.92, 2.15, 0.0), hR=(0.97, 2.15, 0.0), eL=(-1, 0, -0.3), eR=(1, 0, -0.3), sig=ON), 'lin'),
                (2.5, P(spine=(0, -6, 0), hL=(-0.55, 1.2, 0.2), hR=(0.6, 1.2, 0.2)), 'io')]
    if rid == 'frost':
        return [(0, P(), 'io'),
                (0.5, P(spine=(0, 0, 0), pelvis=(0, 0.03, 0, 0, 0, 0), hL=(-0.3, 1.15, 0.05), hR=(0.12, 1.6, 0.35), eR=(1, -0.5, 0), sig=ON), 'out2'),
                (1.0, P(spine=(0, 18, 0), pelvis=(0, 0.0, -0.02, 0, 0, 0), head=(0, 10, 0), hL=(-0.3, 1.1, 0.05), hR=(0.1, 1.5, 0.35), eR=(1, -0.5, 0)), 'io'),
                (1.6, P(spine=(0, 0, 0), pelvis=(0, 0.03, 0, 0, 0, 0), hL=(-0.3, 1.15, 0.05), hR=(0.12, 1.6, 0.35), eR=(1, -0.5, 0)), 'io'),
                (2.4, P(spine=(0, 0, 0), pelvis=(0, 0.03, 0, 0, 0, 0), hL=(-0.3, 1.15, 0.05), hR=(0.12, 1.6, 0.36), eR=(1, -0.5, 0)), 'lin')]
    if rid == 'spectre':
        return [(0, P(), 'io'),
                (0.35, P(pelvis=(0, -0.2, 0, 20, 0, 0), spine=(10, 26, 0), sig=dict(ojos=0.3, articulaciones=1.0)), 'out2'),
                (0.8, P(pelvis=(0, 0.04, 0, -20, 0, 0), spine=(-10, -4, 0), head=(18, 8, 0), hL=(0.3, 1.65, 0.35), hR=(-0.15, 1.7, 0.35), eL=(-1, -0.4, 0.2), eR=(1, -0.4, 0.2), sig=dict(ojos=1.0, articulaciones=1.0)), 'out'),
                (2.4, P(pelvis=(0, 0.04, 0, -20, 0, 0), spine=(-10, -4, 0), head=(18, 8, 0), hL=(0.3, 1.66, 0.36), hR=(-0.15, 1.71, 0.36), eL=(-1, -0.4, 0.2), eR=(1, -0.4, 0.2)), 'lin')]
    if rid == 'gravitas':
        return [(0, P(), 'io'),
                (0.5, P(spine=(0, -6, 0), pelvis=(0, 0.02, 0, 0, 0, 0), hL=(-0.25, 1.4, 0.55), hR=(0.3, 1.4, 0.55), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), handL=(0, 40, 0), handR=(0, 40, 0), sig=ON), 'out2'),
                (1.2, P(spine=(0, -10, 0), pelvis=(0, 0.03, 0, 0, 0, 0), head=(0, 10, 0), hL=(-0.28, 1.6, 0.6), hR=(0.33, 1.6, 0.6), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), handL=(0, 40, 0), handR=(0, 40, 0), sig=ONE), 'io'),
                (2.6, P(spine=(0, -10, 0), pelvis=(0, 0.03, 0, 0, 0, 0), head=(0, 10, 0), hL=(-0.28, 1.62, 0.6), hR=(0.33, 1.62, 0.6), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), handL=(0, 40, 0), handR=(0, 40, 0), sig=ON), 'lin')]

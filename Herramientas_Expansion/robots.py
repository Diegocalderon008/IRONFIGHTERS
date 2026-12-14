"""Diseño de los 6 robots de la expansión: atributos, poses clave y superataques."""
import numpy as np


def P(**kw):
    return kw


def strike(ant, act, rec, wind, hit, follow=None, wind_at=0.62, hit2=None, over=None):
    """Claves estándar de un golpe: guardia -> carga -> impacto (sostenido en el activo) -> recuperación."""
    T = ant + act + rec
    k = [(0.0, P(), 'io'),
         (ant * wind_at, wind, 'out2'),
         (ant, hit, 'in'),
         (ant + act, hit2 if hit2 is not None else hit, 'lin')]
    k.append((ant + act + rec * 0.42, follow if follow is not None else hit, 'out2'))
    k.append((T, P(), 'io'))
    return k


def whiff_keys(keys, over):
    """Variante de fallo: se pasa de largo y recupera con desequilibrio."""
    out = []
    n = len(keys)
    for i, (t, p, e) in enumerate(keys):
        if i == n - 2:
            q = dict(p)
            q.update(over)
            out.append((t, q, e))
        else:
            out.append((t, p, e))
    return out


SIG_ON = dict(estela=1.0)

# ------------------------------------------------------------------ TITAN
TITAN = dict(
    id='titan', nombre='Titan', titulo='El Destructor', base='Remache', prefix='Titan',
    origen='Martinete de demolición · serie T-9, 1977',
    descripcion='Grúa de demolición blindada hasta los dientes. Placas de acero de tres dedos, puños hidráulicos del tamaño de un barril y un compresor que ruge al cargar.',
    estilo='Fuerza bruta y aguante. Pega lento, pero cada golpe aplasta la guardia; su mazo absorbe golpes ligeros mientras carga. Si lo esquivas queda expuesto mucho tiempo.',
    especialidad='Fuerza bruta y resistencia',
    color=(0.86, 0.42, 0.16), color2=(0.22, 0.2, 0.19), glow=(1.0, 0.55, 0.15),
    stats=dict(potencia=5, velocidad=1, alcanceUI=3, resistencia=5, defensa=5, recuperacion=2),
    body=dict(vida=130, energiaMax=100, regeneracionEnergia=9, radioCuerpo=0.58, altura=2.05, empujeRecibido=0.6,
              velocidadAvance=1.7, velocidadRetroceso=1.3, velocidadLateral=1.4, aceleracion=14, frenado=22,
              giroGradosSeg=420, costeEsquiva=12, zancadaCiclo=0.8),
    style=dict(pelvis=(0, -0.03, 0, 0, 0, 0), spine=(0, 5, 0), shL=(0, 0, -4), shR=(0, 0, 4)),
    loco_speed=0.92,
    sound='Titan',
)

# ------------------------------------------------------------------ VOLT
VOLT = dict(
    id='volt', nombre='Volt', titulo='El Relámpago', base='Vertice', prefix='Volt',
    origen='Prototipo de pruebas de catenaria · serie V-1, 1989',
    descripcion='Robot de pruebas de alta tensión, ligero y aerodinámico. Carenado afilado, bobinas en la espalda y líneas azules que chisporrotean cuando acelera.',
    estilo='Velocidad pura. Golpes cortos que encadena sin pausa, patada giratoria y un desplazamiento lateral larguísimo. Aguanta poco: si lo atrapas, sufre.',
    especialidad='Velocidad y electricidad',
    color=(0.25, 0.62, 1.0), color2=(0.85, 0.88, 0.92), glow=(0.35, 0.75, 1.0),
    stats=dict(potencia=2, velocidad=5, alcanceUI=3, resistencia=2, defensa=2, recuperacion=5),
    body=dict(vida=90, energiaMax=110, regeneracionEnergia=15, radioCuerpo=0.47, altura=2.25, empujeRecibido=1.2,
              velocidadAvance=2.7, velocidadRetroceso=2.1, velocidadLateral=2.4, aceleracion=12, frenado=16,
              giroGradosSeg=380, costeEsquiva=8, zancadaCiclo=1.4),
    style=dict(pelvis=(0, -0.04, 0.01, 0, 0, 0), spine=(0, 7, 0)),
    loco_speed=1.15,
    sound='Volt',
)

# ------------------------------------------------------------------ PYRAX
PYRAX = dict(
    id='pyrax', nombre='Pyrax', titulo='El Infernal', base='Remache', prefix='Pyrax',
    origen='Horno móvil de colada · serie P-5, 1984',
    descripcion='Horno de colada con piernas. Blindaje rojo y negro, rejillas que dejan ver un núcleo incandescente y una tobera de fuego en el antebrazo derecho.',
    estilo='Fuego a media distancia. Puños que estallan, una patada que detona al tocar y un proyectil térmico para castigar desde lejos. Correcto en todo, sin brillar en defensa.',
    especialidad='Fuego y media distancia',
    color=(0.78, 0.16, 0.08), color2=(0.12, 0.1, 0.1), glow=(1.0, 0.42, 0.08),
    stats=dict(potencia=4, velocidad=3, alcanceUI=4, resistencia=3, defensa=3, recuperacion=3),
    body=dict(vida=108, energiaMax=100, regeneracionEnergia=11, radioCuerpo=0.53, altura=1.98, empujeRecibido=0.85,
              velocidadAvance=2.0, velocidadRetroceso=1.6, velocidadLateral=1.8, aceleracion=15, frenado=22,
              giroGradosSeg=460, costeEsquiva=10, zancadaCiclo=0.8),
    style=dict(pelvis=(0, -0.01, 0, 0, 0, 0), spine=(-4, 2, 0)),
    loco_speed=1.0,
    sound='Pyrax',
)

# ------------------------------------------------------------------ FROST
FROST = dict(
    id='frost', nombre='Frost', titulo='El Criogénico', base='Vertice', prefix='Frost',
    origen='Unidad de cámara frigorífica · serie F-2, 1992',
    descripcion='Robot de almacén criogénico. Armadura blanca y plateada, aristas de cristal en hombros y antebrazos, y una luz fría que le recorre las juntas.',
    estilo='Control y precisión. Golpes exactos y medidos, una patada lateral larguísima y un proyectil que congela y deja al rival clavado. Equilibrado en todo.',
    especialidad='Control y precisión',
    color=(0.6, 0.86, 1.0), color2=(0.9, 0.93, 0.96), glow=(0.55, 0.9, 1.0),
    stats=dict(potencia=3, velocidad=4, alcanceUI=4, resistencia=3, defensa=4, recuperacion=4),
    body=dict(vida=100, energiaMax=105, regeneracionEnergia=12, radioCuerpo=0.5, altura=2.25, empujeRecibido=1.0,
              velocidadAvance=2.3, velocidadRetroceso=1.9, velocidadLateral=2.0, aceleracion=11, frenado=16,
              giroGradosSeg=320, costeEsquiva=10, zancadaCiclo=1.4),
    style=dict(pelvis=(0, -0.01, 0, 0, 0, 0), spine=(0, 0, 0)),
    loco_speed=1.0,
    sound='Frost',
)

# ------------------------------------------------------------------ SPECTRE
SPECTRE = dict(
    id='spectre', nombre='Spectre', titulo='El Fantasma', base='Vertice', prefix='Spectre',
    origen='Dron de vigilancia nocturna · serie S-0, 1995',
    descripcion='Dron de vigilancia convertido en luchador. Armadura negra mate, placas estilizadas y emisores violeta que proyectan copias holográficas de sí mismo.',
    estilo='Evasión y contraataque. Movimientos imprevisibles, esquivas larguísimas y contras que pegan mucho más fuerte. Poco alcance y poca resistencia: vive de no recibir.',
    especialidad='Evasión y contraataque',
    color=(0.62, 0.28, 1.0), color2=(0.08, 0.08, 0.11), glow=(0.7, 0.35, 1.0),
    stats=dict(potencia=3, velocidad=5, alcanceUI=2, resistencia=2, defensa=2, recuperacion=5),
    body=dict(vida=94, energiaMax=110, regeneracionEnergia=13, radioCuerpo=0.47, altura=2.2, empujeRecibido=1.15,
              velocidadAvance=2.6, velocidadRetroceso=2.2, velocidadLateral=2.5, aceleracion=12, frenado=15,
              giroGradosSeg=420, costeEsquiva=8, zancadaCiclo=1.4, ventanaContra=0.8, multiplicadorContra=1.45),
    style=dict(pelvis=(0, -0.08, -0.02, 0, 0, 0), spine=(4, 11, 0)),
    loco_speed=1.1,
    sound='Spectre',
)

# ------------------------------------------------------------------ GRAVITAS
GRAVITAS = dict(
    id='gravitas', nombre='Gravitas', titulo='El Dominador', base='Remache', prefix='Gravitas',
    origen='Estabilizador de carga pesada · serie G-7, 1986',
    descripcion='Estabilizador de grúas convertido en luchador. Armadura negra con filos morados, un núcleo gravitacional en el pecho y un anillo de masa que le orbita la espalda.',
    estilo='Control del rival. Empujones con las palmas, un barrido bajo y un pozo gravitatorio que arrastra al rival hacia él. Fuerza media, defensa alta y lento al moverse.',
    especialidad='Gravedad y control',
    color=(0.55, 0.22, 0.9), color2=(0.07, 0.07, 0.09), glow=(0.62, 0.3, 1.0),
    stats=dict(potencia=4, velocidad=2, alcanceUI=4, resistencia=4, defensa=4, recuperacion=3),
    body=dict(vida=112, energiaMax=100, regeneracionEnergia=11, radioCuerpo=0.55, altura=2.0, empujeRecibido=0.75,
              velocidadAvance=1.9, velocidadRetroceso=1.5, velocidadLateral=1.7, aceleracion=14, frenado=22,
              giroGradosSeg=440, costeEsquiva=11, zancadaCiclo=0.8),
    style=dict(pelvis=(0, 0.0, 0, 0, 0, 0), spine=(0, -3, 0), shL=(0, -4, 0), shR=(0, -4, 0)),
    loco_speed=0.95,
    sound='Gravitas',
)

ROBOTS = [TITAN, VOLT, PYRAX, FROST, SPECTRE, GRAVITAS]

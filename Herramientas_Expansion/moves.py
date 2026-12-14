"""Repertorio de movimientos de cada robot (poses clave + parámetros de MoveData)."""
from robots import P, strike, whiff_keys

E = dict(estela=1.0)


def mv(**kw):
    d = dict(entrada=1, tipo=0, altura=1, mezclaEntrada=0.05, inicioEnlace=0.0, recuperacionExtraFallo=0.08,
             recuperacionExtraBloqueo=0.0, radio=0.12, avance=0.1, avanceFallo=0.0, seguimiento=220, seguimientoHasta=0.65,
             danioBloqueo=1, aturdimientoBloqueo=0.14, empujeBloqueo=0.1, costeEnergia=0, desgasteGuardia=5,
             pesado=0, derriba=0, derribaEnContra=0, imparable=0, armadura=0, barridoLateral=0.0, desplazamiento=(0, 0),
             rodear=0, invulnerableDesde=0.0, invulnerableHasta=0.0, cancelEsquivaDesde=-1.0, sonidoCarga='', sonidoBarrido='',
             enlaces=[], clipFallo='', clipBloqueado='', fx=None, hit_point=None)
    d.update(kw)
    return d


# =============================================================== REMACHE (esqueleto ancho)
# guardia: mano L (-0.16,1.75,0.72)  mano R (0.50,1.71,0.33)  hombros y=1.58
def titan():
    M = {}
    k = strike(0.13, 0.06, 0.24,
               P(spine=(-6, 0, 0), hL=(-0.2, 1.7, 0.6), pelvis=(0, 0, -0.03, -4, 0, 0)),
               P(spine=(22, 7, 0), pelvis=(0, -0.03, 0.1, 10, 0, 0), hL=(-0.12, 1.6, 1.4), eL=(-1, -0.4, 0), sig=E),
               follow=P(spine=(10, 4, 0), pelvis=(0, -0.02, 0.05, 5, 0, 0), hL=(-0.16, 1.68, 0.9)))
    M['Ligero'] = (k, dict(pelvis=(0, -0.05, 0.16, 14, 0, 0), spine=(30, 12, 0), hL=(-0.05, 1.55, 1.45)))
    M['ligero'] = mv(id='titan_martinete', nombre='Martinete', funcion='Directo de izquierda pesado. Frena al que entra y encadena con el contramartinete.',
                     entrada=1, altura=0, clip='Ligero', clipFallo='LigeroFallo', anticipacion=0.13, activo=0.06, recuperacion=0.24,
                     hueso='Mano.L', offset=(0, -0.1, 0.02), radio=0.15, avance=0.12, danio=7, aturdimiento=0.34, empuje=0.12,
                     desgasteGuardia=5, cancelEsquivaDesde=0.08, link=[('ligero2', 1, 0.13, 0.34, 0), ('pesado', 2, 0.13, 0.36, 1)])
    k = strike(0.15, 0.06, 0.27,
               P(spine=(12, 0, 0), hR=(0.55, 1.65, 0.2), pelvis=(0, 0, -0.04, 6, 0, 0)),
               P(spine=(-34, 9, 0), pelvis=(0, -0.05, 0.14, -18, 0, 0), hR=(0.08, 1.58, 1.4), eR=(1, -0.4, 0), hL=(-0.25, 1.68, 0.45), sig=E),
               follow=P(spine=(-15, 5, 0), pelvis=(0, -0.03, 0.06, -8, 0, 0), hR=(0.3, 1.66, 0.8)))
    M['Ligero2'] = (k, dict(pelvis=(0, -0.08, 0.2, -24, 0, 0), spine=(-42, 14, 0), hR=(0.0, 1.5, 1.5)))
    M['ligero2'] = mv(id='titan_contramartinete', nombre='Contramartinete', funcion='Recto de derecha que remata la cadena corta. Si toca, enlaza con el mazo.',
                      entrada=1, altura=0, clip='Ligero2', clipFallo='Ligero2Fallo', anticipacion=0.15, activo=0.06, recuperacion=0.27,
                      hueso='Mano.R', offset=(0, -0.1, 0), radio=0.16, avance=0.3, danio=9, aturdimiento=0.38, empuje=0.25,
                      cancelEsquivaDesde=0.1, link=[('pesado', 2, 0.15, 0.38, 1)])
    k = strike(0.42, 0.08, 0.42,
               P(spine=(0, -14, 0), pelvis=(0, 0.04, -0.06, 0, 0, 0), hL=(-0.12, 2.3, 0.1), hR=(0.18, 2.3, 0.1), eL=(-1, 0.2, -0.3), eR=(1, 0.2, -0.3), sig=dict(articulaciones=1.0)),
               P(spine=(0, 34, 0), pelvis=(0, -0.16, 0.14, 0, 0, 0), hL=(-0.06, 1.25, 1.18), hR=(0.14, 1.25, 1.18), eL=(-1, 0.3, 0), eR=(1, 0.3, 0), sig=dict(articulaciones=1.0, estela=1.0)),
               follow=P(spine=(0, 24, 0), pelvis=(0, -0.12, 0.1, 0, 0, 0), hL=(-0.1, 1.15, 1.0), hR=(0.18, 1.15, 1.0)), wind_at=0.7)
    M['Mazo'] = (k, dict(spine=(0, 44, 0), pelvis=(0, -0.22, 0.2, 0, 0, 0), hL=(-0.06, 0.9, 1.2), hR=(0.14, 0.9, 1.2)))
    M['pesado'] = mv(id='titan_mazo', nombre='Mazo hidráulico', funcion='Junta los dos puños por encima de la cabeza y los descarga. Absorbe golpes ligeros mientras carga y destroza la guardia.',
                     entrada=2, altura=0, clip='Mazo', clipFallo='MazoFallo', anticipacion=0.42, activo=0.08, recuperacion=0.42,
                     hueso='Mano.R', offset=(0, -0.1, 0), radio=0.22, avance=0.28, danio=18, aturdimiento=0.55, empuje=0.5,
                     empujeBloqueo=0.3, desgasteGuardia=14, pesado=1, armadura=1, recuperacionExtraFallo=0.16, sonidoCarga='Titan_Carga', fx='TitanMazo')
    k = strike(0.2, 0.07, 0.33,
               P(pelvis=(0, 0.02, -0.06, 0, 0, 0), spine=(0, -8, 0), fL=(-0.26, 0.62, 0.42), kL=(0, 0.3, 1), ftL=(0, -20, 0), sig=dict(apoyoL=0.0)),
               P(pelvis=(0, 0.0, 0.06, 6, 0, 0), spine=(0, -14, 0), fL=(-0.2, 0.78, 1.15), kL=(0, 1, 0.3), ftL=(0, -75, 0), sig=dict(apoyoL=0.0, estela=1.0)),
               follow=P(pelvis=(0, 0.0, 0.0, 0, 0, 0), spine=(0, -6, 0), fL=(-0.26, 0.45, 0.5), kL=(0, 0.4, 1), sig=dict(apoyoL=0.0)))
    M['Pisoton'] = (k, dict(pelvis=(0, -0.04, 0.16, 8, 0, 0), spine=(0, 6, 0), fL=(-0.2, 0.55, 1.15)))
    M['patada'] = mv(id='titan_pisoton', nombre='Pisotón frontal', funcion='Empuja con la planta del pie al vientre. Aparta al rival y abre hueco para el mazo.',
                     entrada=3, altura=1, clip='Pisoton', clipFallo='PisotonFallo', anticipacion=0.2, activo=0.07, recuperacion=0.33,
                     hueso='Pie.L', offset=(0, -0.08, 0.1), radio=0.18, avance=0.12, danio=11, aturdimiento=0.4, empuje=0.6, desgasteGuardia=8)
    k = [(0, P(), 'io'),
         (0.18, P(spine=(18, -6, 0), pelvis=(0, 0.04, -0.06, 10, 0, 0), hR=(0.6, 2.15, -0.15), eR=(1, 0.3, -0.5), hL=(-0.35, 1.6, 0.6), sig=dict(articulaciones=1.0)), 'out2'),
         (0.36, P(spine=(10, -10, 0), pelvis=(0, 0.06, -0.08, 12, 0, 0), hR=(0.55, 2.35, -0.25), eR=(1, 0.4, -0.5), hL=(-0.4, 1.55, 0.55), sig=dict(articulaciones=1.0)), 'io'),
         (0.45, P(spine=(-30, 56, 0), pelvis=(0, -0.25, 0.18, -12, 0, 0), hR=(0.12, 0.16, 1.0), eR=(1, 0.6, 0), hL=(-0.45, 0.9, 0.55), sig=dict(articulaciones=1.0, estela=1.0)), 'in'),
         (0.53, P(spine=(-30, 58, 0), pelvis=(0, -0.27, 0.18, -12, 0, 0), hR=(0.12, 0.13, 1.02), eR=(1, 0.6, 0), hL=(-0.45, 0.88, 0.55), sig=dict(articulaciones=1.0)), 'lin'),
         (0.75, P(spine=(-18, 36, 0), pelvis=(0, -0.18, 0.12, -8, 0, 0), hR=(0.2, 0.5, 0.9), hL=(-0.35, 1.2, 0.55)), 'out2'),
         (0.98, P(), 'io')]
    M['Sismo'] = (k, None)
    M['tecnica'] = mv(id='titan_sismo', nombre='Puñetazo sísmico', funcion='Clava el puño en el suelo: la onda expansiva alcanza al rival a media distancia y lo derriba. Cuesta energía.',
                      entrada=4, altura=1, clip='Sismo', anticipacion=0.45, activo=0.08, recuperacion=0.45,
                      hueso='Mano.R', radio=0.5, hit_point=(0.0, 0.75, 1.85), avance=0.15, danio=17, aturdimiento=0.6, empuje=0.55,
                      costeEnergia=30, pesado=1, derriba=1, armadura=1, desgasteGuardia=12, recuperacionExtraFallo=0.12, seguimiento=160, fx='TitanSismo', sonidoCarga='Titan_Carga')
    return M


# =============================================================== VERTICE (esqueleto esbelto)
# guardia: mano L (0.20,1.80,0.56)  mano R (0.36,1.79,0.22)  hombros y=1.76
def volt():
    M = {}
    k = strike(0.08, 0.05, 0.16,
               P(spine=(-4, 0, 0), hL=(0.16, 1.78, 0.45)),
               P(spine=(24, 6, 0), pelvis=(0, -0.02, 0.08, 10, 0, 0), hL=(0.08, 1.74, 1.2), eL=(-1, -0.3, 0), sig=E),
               follow=P(spine=(10, 3, 0), hL=(0.16, 1.78, 0.75)))
    M['Ligero'] = (k, dict(spine=(34, 12, 0), pelvis=(0, -0.05, 0.14, 14, 0, 0), hL=(0.12, 1.7, 1.25)))
    M['ligero'] = mv(id='volt_chispa', nombre='Chispa', funcion='Directo relámpago de izquierda. Sale casi sin carga y encadena con la doble chispa.',
                     entrada=1, altura=0, clip='Ligero', clipFallo='LigeroFallo', anticipacion=0.08, activo=0.05, recuperacion=0.16,
                     hueso='Mano.L', offset=(0, -0.08, 0.01), radio=0.1, avance=0.08, danio=4, aturdimiento=0.28, empuje=0.06,
                     desgasteGuardia=3, mezclaEntrada=0.03, cancelEsquivaDesde=0.04, fx='VoltChispa',
                     link=[('ligero2', 1, 0.08, 0.26, 0), ('patada', 3, 0.08, 0.28, 1)])
    k = strike(0.09, 0.05, 0.19,
               P(spine=(10, 0, 0), hR=(0.4, 1.78, 0.12)),
               P(spine=(-38, 8, 0), pelvis=(0, -0.03, 0.12, -16, 0, 0), hR=(0.12, 1.72, 1.2), eR=(1, -0.3, 0), hL=(0.12, 1.78, 0.4), sig=E),
               follow=P(spine=(-14, 3, 0), hR=(0.3, 1.78, 0.6)))
    M['Ligero2'] = (k, dict(spine=(-46, 14, 0), pelvis=(0, -0.06, 0.18, -22, 0, 0), hR=(0.05, 1.66, 1.25)))
    M['ligero2'] = mv(id='volt_doblechispa', nombre='Doble chispa', funcion='Recto de derecha tras la chispa. Si toca o lo bloquean, enlaza con la patada giratoria o el arco voltaico.',
                      entrada=1, altura=0, clip='Ligero2', clipFallo='Ligero2Fallo', anticipacion=0.09, activo=0.05, recuperacion=0.19,
                      hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.1, avance=0.26, danio=6, aturdimiento=0.3, empuje=0.15,
                      mezclaEntrada=0.03, cancelEsquivaDesde=0.05, fx='VoltChispa',
                      link=[('patada', 3, 0.09, 0.3, 1), ('pesado', 2, 0.09, 0.3, 1)])
    k = strike(0.24, 0.07, 0.3,
               P(spine=(40, 0, 0), pelvis=(0, -0.04, -0.04, 30, 0, 0), hR=(0.55, 1.7, -0.1), eR=(1, 0, -0.4), ftL=(30, 0, 0), ftR=(30, 0, 0)),
               P(spine=(-46, 8, 0), pelvis=(0, -0.05, 0.1, -36, 0, 0), hR=(0.02, 1.72, 1.0), eR=(0.4, 0.6, 0.6), hL=(0.0, 1.75, 0.35), ftL=(-30, 0, 0), ftR=(-30, 0, 0), sig=dict(estela=1.0, articulaciones=1.0)),
               follow=P(spine=(-50, 4, 0), pelvis=(0, -0.03, 0.04, -40, 0, 0), hR=(-0.3, 1.7, 0.65), ftL=(-30, 0, 0), ftR=(-30, 0, 0)))
    M['Arco'] = (k, dict(spine=(-70, 10, 0), pelvis=(0, -0.08, 0.14, -55, 0, 0), hR=(-0.7, 1.6, 0.7)))
    M['pesado'] = mv(id='volt_arco', nombre='Arco voltaico', funcion='Gancho largo que barre de derecha a izquierda dejando un arco eléctrico. Abre la guardia del rival.',
                     entrada=2, altura=0, clip='Arco', clipFallo='ArcoFallo', anticipacion=0.24, activo=0.07, recuperacion=0.3,
                     hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.13, avance=0.3, danio=12, aturdimiento=0.46, empuje=0.4,
                     pesado=1, barridoLateral=-1.0, desgasteGuardia=10, fx='VoltArco')
    k = [(0, P(), 'io'),
         (0.1, P(spine=(30, -4, 0), pelvis=(0, -0.02, -0.03, 40, 0, 0), ftL=(40, 0, 0), fR=(0.25, 0.4, -0.25), kR=(0.6, 0.4, 0.6), sig=dict(apoyoR=0.0)), 'out2'),
         (0.2, P(spine=(10, -16, -10), pelvis=(0, 0.02, 0.0, 85, -8, 0), ftL=(85, 0, 0), fR=(0.5, 1.2, 0.85), kR=(0.6, 1, 0.3), hL=(0.15, 1.75, 0.3), sig=dict(apoyoR=0.0, estela=1.0)), 'in'),
         (0.27, P(spine=(0, -18, -12), pelvis=(0, 0.02, 0.02, 75, -10, 0), ftL=(80, 0, 0), fR=(0.05, 1.35, 1.15), kR=(0.4, 1, 0.3), hL=(0.15, 1.75, 0.3), sig=dict(apoyoR=0.0, estela=1.0)), 'lin'),
         (0.42, P(spine=(-10, -6, 0), pelvis=(0, -0.02, 0.0, 30, 0, 0), ftL=(40, 0, 0), fR=(-0.1, 0.5, 0.3), kR=(0, 0.5, 1), sig=dict(apoyoR=0.0)), 'out2'),
         (0.55, P(), 'io')]
    M['Giro'] = (k, dict(spine=(-10, -22, -14), pelvis=(0, 0.0, 0.08, 60, -14, 0), fR=(-0.3, 1.3, 1.2)))
    M['patada'] = mv(id='volt_giratoria', nombre='Patada giratoria', funcion='Gira sobre el pie de apoyo y descarga la pierna derecha a la altura del pecho. Llega lejos y castiga esquivas cortas.',
                     entrada=3, altura=0, clip='Giro', clipFallo='GiroFallo', anticipacion=0.2, activo=0.07, recuperacion=0.28,
                     hueso='Pie.R', offset=(0, -0.08, 0.02), radio=0.13, avance=0.12, danio=10, aturdimiento=0.4, empuje=0.38,
                     barridoLateral=-0.7, desgasteGuardia=8, fx='VoltArco')
    k = [(0, P(), 'io'),
         (0.12, P(spine=(0, -6, 0), pelvis=(0, -0.06, -0.06, 0, 0, 0), hL=(0.0, 1.5, 0.3), hR=(0.18, 1.5, 0.3), eL=(-1, -0.6, 0), eR=(1, -0.6, 0), sig=dict(articulaciones=1.0)), 'out2'),
         (0.22, P(spine=(0, 12, 0), pelvis=(0, -0.08, 0.1, 0, 0, 0), hL=(-0.02, 1.58, 1.05), hR=(0.18, 1.58, 1.05), eL=(-1, -0.5, 0), eR=(1, -0.5, 0), sig=dict(articulaciones=1.0, estela=1.0)), 'in'),
         (0.3, P(spine=(0, 13, 0), pelvis=(0, -0.08, 0.11, 0, 0, 0), hL=(-0.02, 1.58, 1.08), hR=(0.18, 1.58, 1.08), eL=(-1, -0.5, 0), eR=(1, -0.5, 0), sig=dict(articulaciones=1.0)), 'lin'),
         (0.45, P(spine=(0, 6, 0), pelvis=(0, -0.04, 0.04, 0, 0, 0), hL=(0.05, 1.65, 0.7), hR=(0.22, 1.65, 0.6)), 'out2'),
         (0.6, P(), 'io')]
    M['Descarga'] = (k, None)
    M['tecnica'] = mv(id='volt_descarga', nombre='Descarga', funcion='Junta las palmas y suelta un rayo que alcanza al rival a media distancia. Lo deja electrocutado un instante. Cuesta energía.',
                      entrada=4, altura=1, clip='Descarga', anticipacion=0.22, activo=0.08, recuperacion=0.3,
                      hueso='Mano.R', radio=0.42, hit_point=(0.0, 1.45, 2.0), avance=0.08, danio=12, aturdimiento=0.62, empuje=0.3,
                      costeEnergia=25, desgasteGuardia=8, seguimiento=260, fx='VoltDescarga', sonidoCarga='Volt_Carga')
    return M


def pyrax():
    M = {}
    k = strike(0.12, 0.06, 0.22,
               P(spine=(-6, 0, 0), hL=(-0.2, 1.72, 0.6)),
               P(spine=(20, 6, 0), pelvis=(0, -0.03, 0.08, 9, 0, 0), hL=(-0.1, 1.62, 1.35), eL=(-1, -0.4, 0), handL=(0, 0, 20), sig=E),
               follow=P(spine=(8, 3, 0), hL=(-0.16, 1.68, 0.9)))
    M['Ligero'] = (k, dict(pelvis=(0, -0.05, 0.15, 14, 0, 0), spine=(28, 12, 0), hL=(-0.05, 1.55, 1.45)))
    M['ligero'] = mv(id='pyrax_brasa', nombre='Brasa', funcion='Directo de izquierda con el puño al rojo. Rápido para su tamaño; encadena con la llamarada.',
                     entrada=1, altura=0, clip='Ligero', clipFallo='LigeroFallo', anticipacion=0.12, activo=0.06, recuperacion=0.22,
                     hueso='Mano.L', offset=(0, -0.1, 0.02), radio=0.14, avance=0.12, danio=6, aturdimiento=0.32, empuje=0.1,
                     cancelEsquivaDesde=0.07, fx='PyraxBrasa', link=[('ligero2', 1, 0.12, 0.32, 0), ('patada', 3, 0.12, 0.34, 1)])
    k = strike(0.14, 0.06, 0.25,
               P(spine=(12, 0, 0), hR=(0.55, 1.65, 0.2)),
               P(spine=(-32, 9, 0), pelvis=(0, -0.05, 0.13, -17, 0, 0), hR=(0.08, 1.58, 1.4), eR=(1, -0.4, 0), hL=(-0.25, 1.68, 0.45), sig=E),
               follow=P(spine=(-14, 5, 0), hR=(0.3, 1.66, 0.8)))
    M['Ligero2'] = (k, dict(pelvis=(0, -0.08, 0.2, -24, 0, 0), spine=(-42, 14, 0), hR=(0.0, 1.5, 1.5)))
    M['ligero2'] = mv(id='pyrax_llamarada', nombre='Llamarada', funcion='Recto de derecha que estalla en llamas al tocar. Si toca, enlaza con el puño ígneo.',
                      entrada=1, altura=0, clip='Ligero2', clipFallo='Ligero2Fallo', anticipacion=0.14, activo=0.06, recuperacion=0.25,
                      hueso='Mano.R', offset=(0, -0.1, 0), radio=0.15, avance=0.28, danio=8, aturdimiento=0.36, empuje=0.22,
                      cancelEsquivaDesde=0.09, fx='PyraxBrasa', link=[('pesado', 2, 0.14, 0.36, 1)])
    k = strike(0.34, 0.08, 0.38,
               P(spine=(24, -10, 0), pelvis=(0, 0.02, -0.05, 14, 0, 0), hR=(0.62, 2.15, -0.15), eR=(1, 0.5, -0.4), hL=(-0.3, 1.65, 0.55), sig=dict(articulaciones=1.0)),
               P(spine=(-36, 26, 0), pelvis=(0, -0.12, 0.14, -20, 0, 0), hR=(0.05, 1.42, 1.3), eR=(1, 0.6, 0.2), hL=(-0.3, 1.55, 0.4), sig=dict(articulaciones=1.0, estela=1.0)),
               follow=P(spine=(-30, 20, 0), pelvis=(0, -0.1, 0.1, -16, 0, 0), hR=(-0.05, 1.2, 1.0)), wind_at=0.7)
    M['Igneo'] = (k, dict(spine=(-46, 36, 0), pelvis=(0, -0.18, 0.2, -26, 0, 0), hR=(-0.1, 1.05, 1.2)))
    M['pesado'] = mv(id='pyrax_igneo', nombre='Puño ígneo', funcion='Cruzado descendente que detona contra el rival. Lento de cargar, castiga muy fuerte.',
                     entrada=2, altura=0, clip='Igneo', clipFallo='IgneoFallo', anticipacion=0.34, activo=0.08, recuperacion=0.38,
                     hueso='Mano.R', offset=(0, -0.1, 0), radio=0.18, avance=0.26, danio=15, aturdimiento=0.5, empuje=0.45,
                     pesado=1, desgasteGuardia=12, recuperacionExtraFallo=0.14, fx='PyraxExplosion')
    k = strike(0.2, 0.07, 0.3,
               P(pelvis=(0, 0.0, -0.04, -15, 0, 0), spine=(-10, -6, 0), fL=(-0.4, 0.65, 0.25), kL=(-1, 0.6, 0.4), ftR=(-15, 0, 0), sig=dict(apoyoL=0.0)),
               P(pelvis=(0, 0.02, 0.05, 50, -6, 0), spine=(-20, -12, 12), fL=(0.08, 1.0, 1.05), kL=(-0.3, 1, 0.3), ftR=(50, 0, 0), ftL=(0, -50, 0), hL=(-0.3, 1.6, 0.4), sig=dict(apoyoL=0.0, estela=1.0)),
               follow=P(pelvis=(0, 0.0, 0.02, 30, 0, 0), spine=(-10, -6, 6), fL=(-0.1, 0.55, 0.6), kL=(-0.5, 0.5, 0.6), ftR=(30, 0, 0), sig=dict(apoyoL=0.0)))
    M['Detonante'] = (k, dict(pelvis=(0, 0.0, 0.14, 70, -10, 0), spine=(-28, -6, 16), fL=(0.3, 0.9, 1.0)))
    M['patada'] = mv(id='pyrax_detonante', nombre='Patada detonante', funcion='Patada circular al costado que hace estallar una pequeña carga al tocar.',
                     entrada=3, altura=1, clip='Detonante', clipFallo='DetonanteFallo', anticipacion=0.2, activo=0.07, recuperacion=0.3,
                     hueso='Pie.L', offset=(0, -0.08, 0.08), radio=0.16, avance=0.1, danio=11, aturdimiento=0.42, empuje=0.4,
                     barridoLateral=1.0, desgasteGuardia=8, fx='PyraxExplosion')
    k = [(0, P(), 'io'),
         (0.15, P(spine=(20, -4, 0), pelvis=(0, -0.02, -0.04, 10, 0, 0), hR=(0.5, 1.3, -0.05), eR=(1, -0.3, -0.5), hL=(-0.25, 1.6, 0.5), sig=dict(articulaciones=1.0)), 'out2'),
         (0.26, P(spine=(-28, 6, 0), pelvis=(0, -0.05, 0.08, -15, 0, 0), hR=(0.15, 1.58, 1.15), eR=(1, -0.2, 0), hL=(0.0, 1.45, 0.75), sig=dict(articulaciones=1.0, estela=1.0)), 'in'),
         (0.34, P(spine=(-24, -2, 0), pelvis=(0, -0.04, 0.02, -13, 0, 0), hR=(0.15, 1.62, 1.08), eR=(1, -0.2, 0), hL=(0.0, 1.48, 0.7), sig=dict(articulaciones=1.0)), 'lin'),
         (0.5, P(spine=(-10, 2, 0), hR=(0.35, 1.62, 0.7), hL=(-0.15, 1.62, 0.6)), 'out2'),
         (0.68, P(), 'io')]
    M['Termico'] = (k, None)
    M['tecnica'] = mv(id='pyrax_termico', nombre='Proyectil térmico', funcion='Dispara una bola de energía térmica por la tobera del brazo. Castiga desde media distancia. Cuesta energía.',
                      entrada=4, altura=1, clip='Termico', anticipacion=0.26, activo=0.08, recuperacion=0.34,
                      hueso='Mano.R', radio=0.42, hit_point=(0.0, 1.4, 2.2), avance=0.06, danio=12, aturdimiento=0.5, empuje=0.4,
                      costeEnergia=25, desgasteGuardia=8, seguimiento=240, fx='PyraxTermico', sonidoCarga='Pyrax_Carga')
    return M


def frost():
    M = {}
    k = strike(0.1, 0.05, 0.18,
               P(spine=(-4, 0, 0), hL=(0.16, 1.82, 0.45)),
               P(spine=(22, 4, 0), pelvis=(0, -0.01, 0.07, 9, 0, 0), hL=(0.06, 1.76, 1.2), eL=(-1, -0.2, 0), sig=E),
               follow=P(spine=(8, 2, 0), hL=(0.16, 1.8, 0.75)))
    M['Ligero'] = (k, dict(spine=(30, 10, 0), pelvis=(0, -0.04, 0.12, 12, 0, 0), hL=(0.1, 1.72, 1.25)))
    M['ligero'] = mv(id='frost_esquirla', nombre='Esquirla', funcion='Directo de izquierda medido al milímetro. Encadena con el cristal o con la patada polar.',
                     entrada=1, altura=0, clip='Ligero', clipFallo='LigeroFallo', anticipacion=0.1, activo=0.05, recuperacion=0.18,
                     hueso='Mano.L', offset=(0, -0.08, 0.01), radio=0.11, avance=0.08, danio=5, aturdimiento=0.32, empuje=0.08,
                     cancelEsquivaDesde=0.05, fx='FrostEsquirla', link=[('ligero2', 1, 0.1, 0.29, 0), ('patada', 3, 0.1, 0.3, 1)])
    k = strike(0.11, 0.05, 0.21,
               P(spine=(10, 0, 0), hR=(0.4, 1.8, 0.12)),
               P(spine=(-34, 6, 0), pelvis=(0, -0.02, 0.1, -14, 0, 0), hR=(0.1, 1.74, 1.2), eR=(1, -0.2, 0), hL=(0.12, 1.8, 0.4), sig=E),
               follow=P(spine=(-12, 2, 0), hR=(0.3, 1.8, 0.6)))
    M['Ligero2'] = (k, dict(spine=(-44, 12, 0), pelvis=(0, -0.05, 0.16, -20, 0, 0), hR=(0.05, 1.68, 1.25)))
    M['ligero2'] = mv(id='frost_cristal', nombre='Cristal', funcion='Recto de derecha tras la esquirla. Si toca o lo bloquean, enlaza con el témpano.',
                      entrada=1, altura=0, clip='Ligero2', clipFallo='Ligero2Fallo', anticipacion=0.11, activo=0.05, recuperacion=0.21,
                      hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.11, avance=0.26, danio=7, aturdimiento=0.34, empuje=0.18,
                      cancelEsquivaDesde=0.06, fx='FrostEsquirla', link=[('pesado', 2, 0.11, 0.32, 1)])
    k = strike(0.3, 0.08, 0.32,
               P(spine=(-14, 14, 0), pelvis=(0, -0.13, 0.0, -8, 0, 0), hR=(0.3, 1.15, 0.3), eR=(1, -0.6, -0.3), hL=(0.1, 1.75, 0.45), sig=dict(articulaciones=1.0)),
               P(spine=(-30, -10, 0), pelvis=(0, 0.03, 0.1, -16, 0, 0), hR=(0.06, 2.05, 1.0), eR=(1, -0.8, 0.2), hL=(0.12, 1.7, 0.4), handR=(0, -40, 0), sig=dict(articulaciones=1.0, estela=1.0)),
               follow=P(spine=(-20, -6, 0), pelvis=(0, 0.02, 0.06, -10, 0, 0), hR=(0.15, 2.0, 0.75)), wind_at=0.68)
    M['Tempano'] = (k, dict(spine=(-40, -16, 0), pelvis=(0, 0.04, 0.16, -22, 0, 0), hR=(0.0, 2.2, 1.05)))
    M['pesado'] = mv(id='frost_tempano', nombre='Témpano', funcion='Gancho ascendente con la palma helada a la barbilla. Rompe guardias altas y deja al rival aturdido.',
                     entrada=2, altura=0, clip='Tempano', clipFallo='TempanoFallo', anticipacion=0.3, activo=0.08, recuperacion=0.32,
                     hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.14, avance=0.24, danio=14, aturdimiento=0.55, empuje=0.35,
                     pesado=1, desgasteGuardia=11, fx='FrostEsquirla')
    k = strike(0.2, 0.07, 0.28,
               P(pelvis=(0, 0.0, -0.03, 40, 0, 0), spine=(-30, -4, 0), fL=(-0.05, 0.85, 0.25), kL=(0.2, 1, 0.8), ftR=(40, 0, 0), sig=dict(apoyoL=0.0)),
               P(pelvis=(0, 0.02, 0.06, 70, 0, -6), spine=(-55, -14, 6), fL=(0.02, 1.15, 1.25), kL=(0, 1, 0.2), ftR=(70, 0, 0), ftL=(0, -30, 80), hL=(0.1, 1.75, 0.2), sig=dict(apoyoL=0.0, estela=1.0)),
               follow=P(pelvis=(0, 0.0, 0.03, 50, 0, 0), spine=(-40, -6, 0), fL=(-0.05, 0.85, 0.4), kL=(0.2, 1, 0.8), ftR=(50, 0, 0), sig=dict(apoyoL=0.0)))
    M['Polar'] = (k, dict(pelvis=(0, -0.03, 0.14, 75, 0, -8), spine=(-60, -6, 8), fL=(0.05, 1.0, 1.35)))
    M['patada'] = mv(id='frost_polar', nombre='Patada polar', funcion='Patada lateral recta y larguísima. Mantiene al rival lejos y castiga a quien avanza.',
                     entrada=3, altura=1, clip='Polar', clipFallo='PolarFallo', anticipacion=0.2, activo=0.07, recuperacion=0.28,
                     hueso='Pie.L', offset=(0, -0.08, 0.04), radio=0.13, avance=0.1, danio=10, aturdimiento=0.4, empuje=0.45, desgasteGuardia=7)
    k = [(0, P(), 'io'),
         (0.12, P(spine=(26, -6, 0), pelvis=(0, 0.0, -0.04, 12, 0, 0), hR=(0.55, 1.95, -0.25), eR=(1, 0.3, -0.5), hL=(0.0, 1.7, 0.55), sig=dict(articulaciones=1.0)), 'out2'),
         (0.2, P(spine=(-28, 10, 0), pelvis=(0, -0.03, 0.08, -14, 0, 0), hR=(0.08, 1.65, 1.05), eR=(1, -0.2, 0), hL=(0.1, 1.7, 0.3), handR=(0, -30, 0), sig=dict(articulaciones=1.0, estela=1.0)), 'in'),
         (0.28, P(spine=(-30, 11, 0), pelvis=(0, -0.03, 0.09, -15, 0, 0), hR=(0.05, 1.6, 1.1), eR=(1, -0.2, 0), hL=(0.1, 1.7, 0.3), handR=(0, -30, 0), sig=dict(articulaciones=1.0)), 'lin'),
         (0.43, P(spine=(-12, 4, 0), hR=(0.3, 1.75, 0.65)), 'out2'),
         (0.58, P(), 'io')]
    M['Congelante'] = (k, None)
    M['tecnica'] = mv(id='frost_congelante', nombre='Proyectil congelante', funcion='Lanza un fragmento criogénico que deja al rival congelado un instante. Cuesta energía.',
                      entrada=4, altura=1, clip='Congelante', anticipacion=0.2, activo=0.08, recuperacion=0.3,
                      hueso='Mano.R', radio=0.4, hit_point=(0.0, 1.5, 2.15), avance=0.06, danio=9, aturdimiento=0.8, empuje=0.15,
                      costeEnergia=25, desgasteGuardia=6, seguimiento=260, fx='FrostCongelante', sonidoCarga='Frost_Carga')
    return M


def spectre():
    M = {}
    k = strike(0.08, 0.05, 0.17,
               P(spine=(-4, 0, 0), hL=(0.14, 1.62, 0.45)),
               P(spine=(24, 8, 0), pelvis=(0, -0.03, 0.08, 10, 0, 0), hL=(0.05, 1.62, 1.2), eL=(-1, -0.4, 0), sig=E),
               follow=P(spine=(10, 4, 0), hL=(0.14, 1.65, 0.75)))
    M['Ligero'] = (k, dict(spine=(34, 14, 0), pelvis=(0, -0.06, 0.14, 14, 0, 0), hL=(0.1, 1.55, 1.25)))
    M['ligero'] = mv(id='spectre_destello', nombre='Destello', funcion='Directo de izquierda casi invisible. Encadena con el reflejo o con la patada creciente.',
                     entrada=1, altura=0, clip='Ligero', clipFallo='LigeroFallo', anticipacion=0.08, activo=0.05, recuperacion=0.17,
                     hueso='Mano.L', offset=(0, -0.08, 0.01), radio=0.1, avance=0.08, danio=4, aturdimiento=0.28, empuje=0.06,
                     mezclaEntrada=0.03, cancelEsquivaDesde=0.03, fx='SpectreEstela', link=[('ligero2', 1, 0.08, 0.27, 0), ('patada', 3, 0.08, 0.28, 1)])
    k = strike(0.1, 0.05, 0.2,
               P(spine=(16, 0, 0), pelvis=(0, 0, -0.02, 8, 0, 0), hR=(0.6, 1.6, 0.05), eR=(1, 0.2, -0.3)),
               P(spine=(-40, 10, 0), pelvis=(0, -0.04, 0.1, -20, 0, 0), hR=(0.02, 1.64, 1.0), eR=(1, 0.3, 0.3), hL=(0.1, 1.62, 0.35), sig=E),
               follow=P(spine=(-30, 6, 0), hR=(-0.2, 1.62, 0.7)))
    M['Ligero2'] = (k, dict(spine=(-55, 14, 0), pelvis=(0, -0.07, 0.15, -30, 0, 0), hR=(-0.3, 1.58, 0.9)))
    M['ligero2'] = mv(id='spectre_reflejo', nombre='Reflejo', funcion='Gancho corto de derecha que barre hacia dentro. Si toca, enlaza con la guadaña.',
                      entrada=1, altura=0, clip='Ligero2', clipFallo='Ligero2Fallo', anticipacion=0.1, activo=0.05, recuperacion=0.2,
                      hueso='Mano.R', offset=(0, -0.08, 0.01), radio=0.11, avance=0.24, danio=6, aturdimiento=0.32, empuje=0.15,
                      barridoLateral=-0.7, mezclaEntrada=0.03, cancelEsquivaDesde=0.04, fx='SpectreEstela', link=[('pesado', 2, 0.1, 0.3, 1)])
    k = strike(0.28, 0.08, 0.32,
               P(pelvis=(0, 0.16, -0.04, 10, 0, 0), spine=(14, -10, 0), hR=(0.35, 2.05, 0.05), eR=(0.6, 1, 0.3), hL=(0.0, 1.8, 0.4), sig=dict(apoyoL=0.3, apoyoR=0.3, articulaciones=1.0)),
               P(pelvis=(0, -0.14, 0.18, -12, 0, 0), spine=(-24, 34, 0), hR=(0.12, 1.75, 0.55), eR=(-0.1, -0.2, 1), hL=(-0.05, 1.5, 0.45), sig=dict(articulaciones=1.0, estela=1.0)),
               follow=P(pelvis=(0, -0.1, 0.12, -8, 0, 0), spine=(-16, 24, 0), hR=(0.2, 1.6, 0.5)), wind_at=0.6)
    M['Guadana'] = (k, dict(pelvis=(0, -0.2, 0.26, -16, 0, 0), spine=(-30, 44, 0)))
    M['pesado'] = mv(id='spectre_guadana', nombre='Guadaña', funcion='Salta y deja caer el codo sobre la guardia del rival. Recorre mucho espacio y castiga a quien retrocede.',
                     entrada=2, altura=0, clip='Guadana', clipFallo='GuadanaFallo', anticipacion=0.28, activo=0.08, recuperacion=0.32,
                     hueso='Antebrazo.R', offset=(0, 0.02, 0.0), radio=0.15, avance=0.55, danio=13, aturdimiento=0.48, empuje=0.4,
                     pesado=1, desgasteGuardia=10, fx='SpectreEstela')
    k = strike(0.22, 0.08, 0.3,
               P(pelvis=(0, 0.1, -0.03, -20, 0, 0), spine=(-8, -10, 0), fL=(-0.6, 1.55, 0.55), kL=(-1, 0.2, 0.2), ftL=(0, -50, 0), sig=dict(apoyoL=0.0, apoyoR=0.4)),
               P(pelvis=(0, 0.02, 0.06, 10, 0, 0), spine=(0, -16, 0), fL=(0.02, 1.35, 1.15), kL=(0, 0.3, 1), ftL=(0, -70, 0), hL=(-0.25, 1.6, 0.3), sig=dict(apoyoL=0.0, estela=1.0)),
               follow=P(pelvis=(0, -0.04, 0.04, 0, 0, 0), spine=(0, 6, 0), fL=(-0.1, 0.4, 0.85), kL=(0, 0.6, 1), sig=dict(apoyoL=0.0)), wind_at=0.65)
    M['Creciente'] = (k, dict(pelvis=(0, -0.08, 0.14, 12, 0, 0), spine=(0, 14, 0), fL=(0.0, 0.35, 1.25)))
    M['patada'] = mv(id='spectre_creciente', nombre='Patada creciente', funcion='Medio salto y patada en arco que cae sobre el hombro del rival. Difícil de leer.',
                     entrada=3, altura=0, clip='Creciente', clipFallo='CrecienteFallo', anticipacion=0.22, activo=0.08, recuperacion=0.3,
                     hueso='Pie.L', offset=(0, -0.08, 0.04), radio=0.13, avance=0.14, danio=11, aturdimiento=0.42, empuje=0.32,
                     barridoLateral=0.8, desgasteGuardia=8, fx='SpectreEstela')
    k = [(0, P(), 'io'),
         (0.08, P(pelvis=(0, -0.18, -0.04, 0, 0, 0), spine=(0, 22, 0), hL=(-0.05, 1.3, 0.35), hR=(0.3, 1.3, 0.2), sig=dict(ojos=0.2, articulaciones=1.0)), 'out2'),
         (0.16, P(pelvis=(0, -0.12, 0.08, -10, 0, 0), spine=(-10, 26, 0), hL=(-0.05, 1.35, 0.4), hR=(0.3, 1.45, 0.25), sig=dict(ojos=0.0, articulaciones=1.0)), 'io'),
         (0.2, P(pelvis=(0, -0.1, 0.16, -18, 0, 0), spine=(-30, 24, 0), hR=(0.1, 1.72, 0.5), eR=(-0.1, 0, 1), hL=(-0.05, 1.5, 0.4), sig=dict(ojos=1.0, articulaciones=1.0, estela=1.0)), 'in'),
         (0.3, P(pelvis=(0, -0.1, 0.17, -18, 0, 0), spine=(-30, 24, 0), hR=(0.1, 1.72, 0.52), eR=(-0.1, 0, 1), hL=(-0.05, 1.5, 0.4), sig=dict(articulaciones=1.0)), 'lin'),
         (0.45, P(pelvis=(0, -0.05, 0.08, -8, 0, 0), spine=(-12, 12, 0), hR=(0.25, 1.6, 0.4)), 'out2'),
         (0.6, P(), 'io')]
    M['Holograma'] = (k, None)
    M['tecnica'] = mv(id='spectre_holograma', nombre='Salto holográfico', funcion='Se desvanece, reaparece junto al rival y le clava el codo. Atraviesa golpes mientras está oculto. Cuesta energía.',
                      entrada=4, tipo=2, altura=1, clip='Holograma', anticipacion=0.2, activo=0.1, recuperacion=0.3,
                      hueso='Antebrazo.R', offset=(0, 0.02, 0.0), radio=0.2, avance=1.6, danio=10, aturdimiento=0.45, empuje=0.3,
                      costeEnergia=25, invulnerableDesde=0.02, invulnerableHasta=0.2, desgasteGuardia=6, seguimiento=320, seguimientoHasta=0.9,
                      fx='SpectreHolograma', sonidoCarga='Spectre_Fase')
    return M


def gravitas():
    M = {}
    k = strike(0.12, 0.06, 0.22,
               P(spine=(-6, 0, 0), hL=(-0.25, 1.6, 0.5)),
               P(spine=(18, 6, 0), pelvis=(0, -0.03, 0.08, 8, 0, 0), hL=(-0.1, 1.5, 1.35), eL=(-1, -0.5, 0), handL=(0, -55, 0), sig=E),
               follow=P(spine=(8, 3, 0), hL=(-0.2, 1.6, 0.85)))
    M['Ligero'] = (k, dict(pelvis=(0, -0.05, 0.14, 12, 0, 0), spine=(26, 12, 0), hL=(-0.05, 1.45, 1.45)))
    M['ligero'] = mv(id='gravitas_pulso', nombre='Pulso', funcion='Empujón con la palma izquierda cargada de masa. Aparta al rival y encadena con el contrapulso.',
                     entrada=1, altura=1, clip='Ligero', clipFallo='LigeroFallo', anticipacion=0.12, activo=0.06, recuperacion=0.22,
                     hueso='Mano.L', offset=(0, -0.1, 0.02), radio=0.16, avance=0.1, danio=6, aturdimiento=0.32, empuje=0.2,
                     cancelEsquivaDesde=0.07, fx='GravitasPulso', link=[('ligero2', 1, 0.12, 0.32, 0), ('pesado', 2, 0.12, 0.34, 1)])
    k = strike(0.14, 0.06, 0.25,
               P(spine=(12, 0, 0), hR=(0.6, 1.55, 0.15)),
               P(spine=(-30, 8, 0), pelvis=(0, -0.05, 0.12, -16, 0, 0), hR=(0.1, 1.48, 1.35), eR=(1, -0.5, 0), handR=(0, -55, 0), hL=(-0.3, 1.6, 0.45), sig=E),
               follow=P(spine=(-12, 4, 0), hR=(0.35, 1.58, 0.8)))
    M['Ligero2'] = (k, dict(pelvis=(0, -0.08, 0.18, -22, 0, 0), spine=(-40, 14, 0), hR=(0.0, 1.42, 1.45)))
    M['ligero2'] = mv(id='gravitas_contrapulso', nombre='Contrapulso', funcion='Palma derecha que remata la cadena. Si toca, enlaza con la prensa orbital.',
                      entrada=1, altura=1, clip='Ligero2', clipFallo='Ligero2Fallo', anticipacion=0.14, activo=0.06, recuperacion=0.25,
                      hueso='Mano.R', offset=(0, -0.1, 0), radio=0.17, avance=0.26, danio=8, aturdimiento=0.36, empuje=0.32,
                      cancelEsquivaDesde=0.09, fx='GravitasPulso', link=[('pesado', 2, 0.14, 0.36, 1)])
    k = strike(0.34, 0.09, 0.38,
               P(spine=(0, -8, 0), pelvis=(0, -0.04, -0.06, 0, 0, 0), hL=(-0.45, 1.5, 0.2), hR=(0.5, 1.5, 0.2), eL=(-1, -0.3, -0.3), eR=(1, -0.3, -0.3), sig=dict(articulaciones=1.0)),
               P(spine=(0, 14, 0), pelvis=(0, -0.08, 0.14, 0, 0, 0), hL=(-0.14, 1.45, 1.25), hR=(0.18, 1.45, 1.25), eL=(-1, -0.4, 0), eR=(1, -0.4, 0), handL=(0, -55, 0), handR=(0, -55, 0), sig=dict(articulaciones=1.0, estela=1.0)),
               follow=P(spine=(0, 8, 0), pelvis=(0, -0.05, 0.08, 0, 0, 0), hL=(-0.2, 1.5, 0.95), hR=(0.24, 1.5, 0.95)), wind_at=0.7)
    M['Prensa'] = (k, dict(spine=(0, 24, 0), pelvis=(0, -0.12, 0.2, 0, 0, 0), hL=(-0.1, 1.35, 1.35), hR=(0.14, 1.35, 1.35)))
    M['pesado'] = mv(id='gravitas_prensa', nombre='Prensa orbital', funcion='Doble palma que comprime el aire y lanza al rival hacia atrás. Lenta, pero aparta a cualquiera.',
                     entrada=2, altura=1, clip='Prensa', clipFallo='PrensaFallo', anticipacion=0.34, activo=0.09, recuperacion=0.38,
                     hueso='Mano.R', offset=(0, -0.1, 0), radio=0.22, avance=0.24, danio=15, aturdimiento=0.46, empuje=0.75,
                     empujeBloqueo=0.35, pesado=1, desgasteGuardia=12, recuperacionExtraFallo=0.14, fx='GravitasPrensa')
    k = strike(0.22, 0.08, 0.34,
               P(pelvis=(0, -0.16, -0.06, -20, 0, 0), spine=(-20, 18, 0), fR=(0.5, 0.25, -0.45), kR=(1, 0.2, 0.3), ftL=(-20, 0, 0), sig=dict(apoyoR=0.0)),
               P(pelvis=(0, -0.3, 0.04, 45, 0, 0), spine=(30, 34, 0), fR=(-0.05, 0.22, 1.05), kR=(0.4, 0.5, 1), ftL=(45, 0, 0), ftR=(-30, 0, 0), hL=(-0.5, 0.9, 0.4), hR=(0.55, 1.1, -0.1), sig=dict(apoyoR=0.0, estela=1.0)),
               follow=P(pelvis=(0, -0.24, 0.02, 40, 0, 0), spine=(20, 26, 0), fR=(-0.3, 0.2, 0.75), kR=(0.4, 0.5, 1), ftL=(40, 0, 0), sig=dict(apoyoR=0.0)))
    M['Barrido'] = (k, dict(pelvis=(0, -0.34, 0.1, 60, 0, 0), spine=(40, 40, 0), fR=(-0.45, 0.22, 0.95)))
    M['patada'] = mv(id='gravitas_barrido', nombre='Barrido de masa', funcion='Se agacha y barre las piernas del rival. Si lo usas de contra, lo tumba.',
                     entrada=3, altura=1, clip='Barrido', clipFallo='BarridoFallo', anticipacion=0.22, activo=0.08, recuperacion=0.34,
                     hueso='Pie.R', offset=(0, -0.06, 0.06), radio=0.18, avance=0.12, danio=9, aturdimiento=0.42, empuje=0.25,
                     barridoLateral=-1.0, derribaEnContra=1, desgasteGuardia=6)
    k = [(0, P(), 'io'),
         (0.14, P(spine=(10, -4, 0), pelvis=(0, -0.04, -0.03, 6, 0, 0), hL=(-0.35, 1.45, 0.3), hR=(0.2, 1.4, 0.3), eL=(-1, -0.5, 0), sig=dict(articulaciones=1.0)), 'out2'),
         (0.26, P(spine=(22, 8, 0), pelvis=(0, -0.06, 0.08, 12, 0, 0), hL=(-0.12, 1.55, 1.2), eL=(-1, -0.3, 0), handL=(0, -60, 0), hR=(0.3, 1.4, 0.35), sig=dict(articulaciones=1.0, estela=1.0)), 'in'),
         (0.36, P(spine=(18, 2, 0), pelvis=(0, -0.05, 0.03, 10, 0, 0), hL=(-0.15, 1.55, 1.05), eL=(-1, -0.3, 0), handL=(0, -40, 0), hR=(0.3, 1.4, 0.35), sig=dict(articulaciones=1.0)), 'lin'),
         (0.52, P(spine=(6, 2, 0), hL=(-0.25, 1.6, 0.7)), 'out2'),
         (0.7, P(), 'io')]
    M['Pozo'] = (k, None)
    M['tecnica'] = mv(id='gravitas_pozo', nombre='Pozo gravitatorio', funcion='Abre un campo gravitatorio a media distancia que arrastra al rival hacia él. Cuesta energía.',
                      entrada=4, altura=1, clip='Pozo', anticipacion=0.26, activo=0.1, recuperacion=0.34,
                      hueso='Mano.L', radio=0.5, hit_point=(0.0, 1.2, 2.2), avance=0.06, danio=7, aturdimiento=0.55, empuje=0.0,
                      costeEnergia=25, desgasteGuardia=6, seguimiento=240, fx='GravitasPozo', sonidoCarga='Gravitas_Carga')
    return M


REACH = {  # objetivo de alcance frente a Vértice (los originales: 1.34-1.64 normales, 2.21 técnica)
    'titan': dict(ligero=1.42, ligero2=1.55, pesado=1.62, patada=1.3),
    'volt': dict(ligero=1.44, ligero2=1.53, pesado=1.55, patada=1.5),
    'pyrax': dict(ligero=1.42, ligero2=1.56, pesado=1.66, patada=1.42),
    'frost': dict(ligero=1.46, ligero2=1.55, pesado=1.55, patada=1.62),
    'spectre': dict(ligero=1.36, ligero2=1.42, pesado=1.6, patada=1.45),
    'gravitas': dict(ligero=1.48, ligero2=1.58, pesado=1.66, patada=1.45),
}

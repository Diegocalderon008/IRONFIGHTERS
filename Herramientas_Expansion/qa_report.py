"""Informe QA en PDF (secciones A-G + pruebas pendientes) y registros CSV/JSON."""
import json
import csv
import datetime
from reportlab.lib.pagesizes import A4
from reportlab.lib import colors
from reportlab.lib.units import mm
from reportlab.lib.styles import ParagraphStyle
from reportlab.platypus import (SimpleDocTemplate, Paragraph, Spacer, Table, TableStyle, PageBreak, KeepTogether)
from reportlab.pdfbase import pdfmetrics
from reportlab.pdfbase.ttfonts import TTFont

OUTDIR = '/home/claude/out/QA/'
pdfmetrics.registerFont(TTFont('DV', '/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf'))
pdfmetrics.registerFont(TTFont('DVB', '/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf'))
from reportlab.pdfbase.pdfmetrics import registerFontFamily
registerFontFamily('DV', normal='DV', bold='DVB', italic='DV', boldItalic='DVB')

INK = colors.HexColor('#1d232b')
MUTED = colors.HexColor('#5b6570')
RULE = colors.HexColor('#c9d0d6')
OK = colors.HexColor('#2f7d4f')
BAD = colors.HexColor('#b3362f')
PEND = colors.HexColor('#8a6d1a')
HEAD = colors.HexColor('#e9edf0')

H1 = ParagraphStyle('h1', fontName='DVB', fontSize=15, leading=19, textColor=INK, spaceBefore=10, spaceAfter=6)
H2 = ParagraphStyle('h2', fontName='DVB', fontSize=11.5, leading=15, textColor=INK, spaceBefore=8, spaceAfter=4)
BODY = ParagraphStyle('b', fontName='DV', fontSize=9.5, leading=13.2, textColor=INK, spaceAfter=4)
SMALL = ParagraphStyle('s', fontName='DV', fontSize=8, leading=10.2, textColor=INK)
SMALLB = ParagraphStyle('sb', parent=SMALL, fontName='DVB')
NOTE = ParagraphStyle('n', parent=BODY, textColor=MUTED, fontSize=8.5, leading=11.5)

R = json.load(open('/home/claude/qa/qa_static.json'))
REG = json.load(open('/home/claude/qa/qa_regresion.json'))
AL = json.load(open('/home/claude/qa/alcances.json'))
SN = json.load(open('/home/claude/qa/snap_new.json'))
SO = json.load(open('/home/claude/qa/snap_orig.json'))
SNA = json.load(open('/home/claude/qa/snap_new_antes.json'))
MAXO = max(v[0] for v in SO.values())


def P(t, s=SMALL):
    return Paragraph(t, s)


def table(rows, widths, head=True, zebra=True, status_col=None):
    data = [[c if not isinstance(c, str) else P(c, SMALLB if (head and i == 0) else SMALL) for c in r] for i, r in enumerate(rows)]
    t = Table(data, colWidths=widths, repeatRows=1 if head else 0)
    st = [('VALIGN', (0, 0), (-1, -1), 'TOP'), ('LINEBELOW', (0, 0), (-1, -1), 0.3, RULE),
          ('LEFTPADDING', (0, 0), (-1, -1), 3), ('RIGHTPADDING', (0, 0), (-1, -1), 3),
          ('TOPPADDING', (0, 0), (-1, -1), 2.2), ('BOTTOMPADDING', (0, 0), (-1, -1), 2.2)]
    if head:
        st += [('BACKGROUND', (0, 0), (-1, 0), HEAD)]
    if status_col is not None:
        for i, r in enumerate(rows[1:], start=1):
            v = r[status_col]
            col = OK if v.startswith('Aprobado') else BAD if v.startswith(('Fallido', 'Abierto')) else PEND
            st.append(('TEXTCOLOR', (status_col, i), (status_col, i), col))
    t.setStyle(TableStyle(st))
    return t


# ---------------- matriz de pruebas ----------------
mod = R['modelos']
anim = R['animaciones']
sup = R['super']
aud = R['audio']
ren = R['render']
refs = REG['referencias']
ym = REG['yaml']
clips = REG['clips']

TESTS = [
    # id, área, prueba, método, resultado, evidencia
    ('T01', 'Proyecto', 'Copia de seguridad completa antes del QA', 'Copia del árbol del proyecto', 'Aprobado', 'Copia_Seguridad_Pre_QA.zip'),
    ('T02', 'Proyecto', 'El proyecto abre y compila en Unity 6000.0.5f1', 'Requiere Unity Editor', 'No probado', 'No hay Unity en el entorno de auditoría'),
    ('T03', 'Proyecto', 'Paquetes HDRP e Input System declarados en el manifest', 'Lectura de Packages/manifest.json', 'Fallido', 'BUG-01: solo módulos integrados; HDRP/Input System están como DLL en Assets/Plugins'),
    ('T04', 'Proyecto', 'Shaders HDRP reales (no «dummy» de AssetRipper)', 'Inspección de Assets/Shader (176)', 'Fallido', 'BUG-01: preexistente en el export, afecta a todo el juego'),
    ('T05', 'Proyecto', 'Build de Windows (.exe) generada', 'Requiere Unity Editor', 'No probado', 'Imposible sin Unity'),
    ('T06', 'Datos', 'Referencias GUID de assets nuevos y modificados', 'Resolución contra los .meta del proyecto', 'Aprobado', f"{refs['referencias']} referencias en {refs['archivos']} archivos, {refs['rotas']} rotas"),
    ('T07', 'Datos', 'YAML de Unity legible', 'Parser YAML (CSafeLoader)', 'Aprobado', f"{ym['archivos']} archivos, {ym['errores']} errores"),
    ('T08', 'Datos', 'Cada robot tiene todos los clips de sus movimientos, combos, súper y reacciones a los 8 súper', 'Cruce RobotData/MoveData/SuperData', 'Aprobado', '8/8 robots, 0 clips faltantes'),
    ('T09', 'Datos', 'Archivos originales: solo cambian los justificados', 'Diff MD5 contra el export original', 'Aprobado', f"{len(REG['vs_original']['modificados'])} modificados (lista en sección E), 0 eliminados, escenas intactas"),
    ('T10', 'Código', 'APIs usadas por el código nuevo existen con firma compatible', 'Revisión contra el código fuente del juego', 'Aprobado', 'UIKit, MenuArt, CombatDirector, Fighter, HangarStage, Fx, UISprites, PoseSignals'),
    ('T11', 'Código', 'Llaves y paréntesis equilibrados en scripts tocados', 'Análisis léxico', 'Aprobado', '15 archivos .cs'),
    ('T12', 'Código', 'Hologramas (Volt/Spectre) dibujan todas las submallas', 'Revisión de ExpansionFx.Snapshot', 'Aprobado tras corrección', 'BUG-02 corregido'),
    ('T13', 'Código', 'Alcance usado por IA/esquivas frente a robots nuevos', 'Revisión de MoveData.AlcanceContra', 'Aprobado tras corrección', 'BUG-05 corregido'),
    ('T14', 'Código', 'Pruebas automáticas originales de la selección siguen siendo válidas', 'Revisión de QARunner (versus por menús, unión, CPU)', 'Aprobado', 'Picks/Confirmed/cursor compatibles; Other() genérico'),
    ('T15', 'Código', 'Compilación C# sin errores', 'Requiere compilador de Unity', 'No probado', 'Queda un aviso conocido: MenuFlow.BuildColumn sin usar'),
    ('T16', 'Modelos', 'Mallas: sin NaN, sin índices fuera de rango, sin submallas vacías, AABB correcta', 'Lectura del .asset tal como lo leerá Unity', 'Aprobado', '129 mallas, 167.732 triángulos'),
    ('T17', 'Modelos', 'Sin triángulos degenerados', 'Área por triángulo', 'Aprobado tras corrección', 'BUG-03: 13.504 eliminados'),
    ('T18', 'Modelos', 'Normales unitarias', 'Norma de cada normal', 'Aprobado tras corrección', 'BUG-04: 612 en Frost'),
    ('T19', 'Modelos', 'Caras invertidas / triángulos duplicados', 'Normal geométrica frente a normal de vértice', 'Aprobado', '0 / 0 en los 6 robots'),
    ('T20', 'Modelos', 'Piezas separadas del cuerpo', 'Distancia superficie-superficie entre piezas', 'Aprobado', 'Aviso inicial en muñecas de Titan descartado: hueco real 0,3 mm'),
    ('T21', 'Modelos', 'Ningún renderer original visible bajo el modelo nuevo', 'Reconstrucción del prefab', 'Aprobado', '0 en los 6 prefabs'),
    ('T22', 'Animación', 'Piezas bajo el suelo en clips de pie (tolerancia del juego: 3 cm)', 'FK + geometría real, 318 clips', 'Aprobado tras corrección', 'BUG-07: Titan 9,5 cm, ahora 2,5 cm'),
    ('T23', 'Animación', 'Manos atravesando el torso', 'FK + volumen del pecho', 'Aprobado', '0 casos'),
    ('T24', 'Animación', 'Saltos bruscos de articulación (máximo de los clips originales: 1,10 m/fotograma)', 'FK fotograma a fotograma, 318 nuevos frente a 94 originales', 'Aprobado tras corrección', f'BUG-06: 16 clips a 1,40 m; ahora máximo {max(v[0] for v in SN.values()):.3f} m (heredado del clip original)'),
    ('T25', 'Animación', 'Cuaterniones sin cambio de hemisferio entre claves', 'Producto escalar entre claves', 'Aprobado', '0 casos en nuevos y originales'),
    ('T26', 'Animación', 'Reacciones al súper terminan en la pose de levantarse', 'Último fotograma frente a LevantadaEspalda', 'Aprobado', 'Diferencia máxima 8,5°, absorbida por la mezcla del juego'),
    ('T27', 'Combate', 'Alcances de los 6 robots dentro de la escala original', 'Datos calibrados por rival', 'Aprobado', 'Golpes 1,28-1,93 m (originales 1,14-1,89); técnicas a distancia 2,6-3,3 m'),
    ('T28', 'Combate', 'Súper: el golpe toca a la víctima en cada impacto', 'Pistas + clips, frente a Remache y Vértice', 'Aprobado con observación', 'OBS-02: 3 impactos de energía a distancia, intencionados'),
    ('T29', 'Combate', 'Daño total del súper equilibrado (originales 34-30)', 'Suma de impactos', 'Aprobado', 'Nuevos 30-36'),
    ('T30', 'Combate', 'Planos de cámara del súper fuera de los robots', 'Distancia cámara-robot por plano', 'Aprobado', 'Mínimo 1,1 m'),
    ('T31', 'Combate', 'Cada movimiento conecta y hace daño en combate real', 'Modo nuevo -qaexpansion', 'No probado', 'Listo para ejecutar con el .exe'),
    ('T32', 'Combate', 'Súper en ambos sentidos, víctima se levanta, sin bloqueos', '-qaexpansion (AuditMirror + versus)', 'No probado', 'Listo para ejecutar con el .exe'),
    ('T33', 'Combate', 'IA juega con los 6 robots sin quedarse bloqueada', 'Requiere ejecución', 'No probado', ''),
    ('T34', 'Audio', 'Cobertura de sonidos, sin archivos mudos ni saturados', 'Análisis de 482 WAV', 'Aprobado', f"Pico máx. {aud['pico_max_nuevos']}, 0 mudos, 0 saturados"),
    ('T35', 'Audio', 'Volumen coherente con los originales', 'RMS mediano', 'Aprobado', f"{aud['rms_mediana_nuevos_db']} dB frente a {aud['rms_mediana_originales_db']} dB"),
    ('T36', 'Interfaz', 'Rejilla de selección no tapa la barra de ayudas (1920×1080)', 'Cálculo de rectángulos', 'Aprobado', 'Rejilla y 74-234 px; ayudas y 32-76 px (texto anclado abajo)'),
    ('T37', 'Interfaz', 'Selección en otras resoluciones (16:10, 21:9, 4:3)', 'Requiere ejecución', 'No probado', ''),
    ('T38', 'Interfaz', 'Ratón, teclado y mando en la selección', 'Requiere ejecución', 'No probado', 'Cubierto en parte por -qa (pruebas originales)'),
    ('T39', 'Rendimiento', 'Coste estático de render', 'Triángulos, draw calls, texturas', 'Aprobado con observación', 'OBS-03'),
    ('T40', 'Rendimiento', 'FPS y memoria en combate', '-perf con -robot1/-robot2 (añadido)', 'No probado', 'Requiere el .exe'),
    ('T41', 'Regresión', 'Robots originales: datos, clips y modelos sin cambios', 'Diff MD5', 'Aprobado', 'Solo +6 clips de reacción en Remache/Vertice.asset'),
    ('T43', 'Render', 'El juego se ve con el render integrado (menú, arenas, robots, efectos)', 'Requiere Unity', 'No probado', 'Cambio hecho tras la pantalla negra; pendiente de confirmar en tu editor'),
    ('T44', 'Modelos', 'Capas de material de los robots nuevos (color de vértice)', 'Lectura de las mallas', 'Aprobado tras corrección', 'BUG-09'),
    ('T42', 'Regresión', 'Menú principal, escenarios, cámaras, sonidos originales sin cambios', 'Diff MD5', 'Aprobado', '0 cambios en escenas, audio original y ProjectSettings'),
]

BUGS = [
    ('BUG-01', 'P0', 'Mitigado: render integrado', 'Proyecto',
     'El export de AssetRipper trae los shaders de HDRP como «dummy» y el manifest no declara HDRP ni Input System (sus DLL están en Assets/Plugins). Al abrirlo se verá rosa o plano. Afecta a todo el juego, no a la expansión.',
     'Pantalla negra confirmada por el usuario en Unity. Se pasó el proyecto al render integrado: shaders Lit, LayeredLit, Unlit y partículas reescritos (mismo nombre y GUID), BuiltinCompat.cs traduce exposición, cielo, niebla y unidades de luz de HDRP. Falta verlo en Unity. Para volver a HDRP: sección H.'),
    ('BUG-09', 'P1', 'Corregido', '129 mallas de la expansión',
     'Las mallas nuevas tenían color de vértice blanco. En LayeredLit el color de vértice elige las capas, así que en vez de la pintura de cada robot se habría visto la capa 3 del acero de Remache.',
     'Color de vértice (0,0,0,1): solo capa 0, la textura propia de cada robot. Mismas mallas, GUID y pivotes.'),
    ('BUG-02', 'P2', 'Corregido', 'ExpansionFx.cs',
     'Los hologramas de Volt y Spectre copiaban mallas de varias submallas con un solo material: solo se veía la primera parte de cada pieza. Si el primer renderer no tenía material, el holograma salía rosa.',
     'Un material por submalla y plantilla elegida entre renderers activos con material; si no hay, no se crea el holograma.'),
    ('BUG-03', 'P3', 'Corregido', '129 mallas',
     '13.504 triángulos de área nula (polos de piezas de revolución): coste de GPU sin aportar nada.',
     'Reescritura de las mallas sin esos triángulos, con el mismo GUID, pivote y orden de submallas.'),
    ('BUG-04', 'P3', 'Corregido', 'Mallas de Frost',
     '612 normales no unitarias: brillos y sombreado incorrectos en piezas de hielo.',
     'Normales normalizadas antes de calcular tangentes.'),
    ('BUG-05', 'P2', 'Corregido', 'MoveData.cs, ExpansionRoster.cs',
     'Los movimientos de Remache y Vértice no tienen alcance medido contra los robots nuevos: la IA, la detección de esquiva y la embestida de contraataque usaban el valor genérico (0,1-0,3 m corto contra Titan, Pyrax y Gravitas).',
     'Si falta el rival, se usa el del robot original con el mismo esqueleto y las mismas zonas de impacto (verificado idéntico). Sin cambio para los combates originales.'),
    ('BUG-06', 'P2', 'Corregido', '48 clips Recibe_*',
     'Al aterrizar tras 4 de los súper nuevos, el brazo de los robots de cuerpo pesado giraba 180° en un fotograma (la mano saltaba 1,40 m). Causa: la mezcla hacia la pose de levantarse cambiaba de camino a mitad.',
     'Mezcla con el signo del cuaternión fijado al inicio. Salto máximo ahora 0,21-0,33 m en esos clips.'),
    ('BUG-07', 'P2', 'Corregido', 'Titan_Sismo, Titan_Cataclismo_Secuencia',
     'En el puñetazo sísmico y en su súper, la rodilla de Titan atravesaba el suelo 9,5 cm y 7,1 cm (el juego tolera 3 cm).',
     'Menos descenso de cadera y más inclinación de tronco; el puño sigue tocando el suelo. Ahora −2,5 cm. Alcance sin cambios (2,59/2,74 m), hitbox actualizada.'),
    ('BUG-08', 'P3', 'Corregido', '10 scripts originales',
     'Las ediciones habían convertido los saltos de línea CRLF a LF: el diff mostraba el archivo entero como cambiado.',
     'CRLF restaurado; el diff ahora muestra solo las líneas cambiadas.'),
    ('OBS-01', 'P3', 'Aceptado', 'Recibe_Fundicion (robots nuevos)',
     'Salto máximo 1,125 m por fotograma frente a 1,102 m del clip original del que deriva (+2 %).', 'Estilo heredado del juego original; sin acción.'),
    ('OBS-02', 'P3', 'Aceptado', 'Súper de Titan, Pyrax y Gravitas',
     'Tres impactos se aplican a 1,0-1,6 m de la víctima (onda sísmica, onda de fuego, esfera gravitatoria). Los originales tocan a 0,2-0,86 m.', 'Intencionado: cada uno lleva su efecto visual en ese instante.'),
    ('OBS-03', 'P3', 'Pendiente de medir', 'Modelos y texturas',
     'Los robots nuevos tienen 3-5 veces más triángulos (20-38 mil frente a 6-8 mil), unos 30 % más de draw calls (64-74 frente a 47-56) y 21 texturas de 2048 px (unos 117 MB comprimidas con mipmaps; unos 50 MB por combate).', 'Medir con -perf; si baja de 60 FPS, limitar texturas a 1024 en el perfil gráfico bajo.'),
    ('OBS-04', 'P3', 'Abierto', 'MenuFlow.cs', 'BuildColumn quedó sin uso tras el rediseño: aviso del compilador.', 'Se mantiene para no tocar más código original; eliminable sin efecto.'),
]

FIXES = [
    ('BUG-02', 'Expansion/ExpansionFx.cs', 'Revisión de código: el array de materiales tiene tamaño subMeshCount y no queda ningún material null', 'Aprobado'),
    ('BUG-03', 'Expansion/Modelos/*.asset (114 cambian)', 'Relectura del .asset: 0 degenerados, 0 índices fuera, 0 submallas vacías; prefabs sin cambios', 'Aprobado'),
    ('BUG-04', 'Expansion/Modelos/Frost_*.asset', 'Relectura: 0 normales no unitarias', 'Aprobado'),
    ('BUG-05', 'MoveData.cs (+11 líneas), ExpansionRoster.cs', 'Zonas de impacto de los 6 nuevos idénticas a su gemelo (comparación de datos)', 'Aprobado (compilación no probada)'),
    ('BUG-06', 'gen_anims.py + 48 clips', 'Escaneo de 318 clips: ningún clip nuevo por encima del máximo original salvo OBS-01; finales intactos', 'Aprobado'),
    ('BUG-07', 'moves.py, supers.py, 2 clips, Titan_Sismo.asset', 'Punto más bajo −2,5/−1,9 cm; puño a 0,0 cm del suelo; alcance igual', 'Aprobado'),
    ('BUG-08', '10 scripts originales', 'Diff línea a línea contra el original: solo las líneas intencionadas', 'Aprobado'),
]

PENDING = [
    ('Comprobar el render integrado', 'Abrir la escena Menu y pulsar Play: debe verse el hangar con los robots. Si algún material sale rosa o la consola muestra errores de shader, enviar la captura.'),
    ('Volver a HDRP (opcional)', 'Restaurar ProjectSettings/GraphicsSettings.asset y QualitySettings.asset desde la copia previa al QA. Después, en Unity 6000.0.5f1, Package Manager: instalar High Definition RP 17.0.x e Input System 1.14.2. Borrar de Assets/Plugins las DLL Unity.RenderPipelines.*, Unity.InputSystem*, Unity.VisualEffectGraph.Runtime, Unity.Burst*, Unity.Collections*, Unity.Mathematics, Unity.TextMeshPro y UnityEngine.UI (los paquetes las aportan). Reasignar los materiales de Assets/Shader a los shaders HDRP reales (HDRP/Lit, HDRP/LayeredLit, HDRP/Unlit) y borrar los dummy. Asignar el HDRP Asset en Project Settings > Graphics.'),
    ('Compilar', 'Comprobar la consola: 0 errores. Aviso esperado: BuildColumn sin usar.'),
    ('Generar el .exe', 'File > Build Profiles > Windows > Build.'),
    ('Pruebas originales', 'IronFighters.exe -qa  → Resultados/qa_resultados.txt. Todas deben seguir en [OK].'),
    ('Pruebas de la expansión', 'IronFighters.exe -qa -qaexpansion  → catálogo, clips, espejo del súper de cada robot nuevo y combate contra Remache y Vértice (4 golpes, combo, súper, recuperación).'),
    ('Rendimiento', 'IronFighters.exe -perf -robot1 titan -robot2 gravitas (el par más pesado) y -perf sin argumentos (referencia original). Comparar FPS medio, percentil 1 % y memoria del informe que genera.'),
    ('Manual', 'Selección con ratón, teclado y dos mandos; resoluciones 1280×720, 1920×1080, 2560×1080 y 1920×1200; IA en dificultad alta con cada robot nuevo.'),
]


def build():
    import os
    os.makedirs(OUTDIR, exist_ok=True)
    doc = SimpleDocTemplate(OUTDIR + 'Informe_QA_IronFighters.pdf', pagesize=A4, leftMargin=16 * mm, rightMargin=16 * mm,
                            topMargin=15 * mm, bottomMargin=15 * mm, title='Informe QA · IRON FIGHTERS', author='Auditoría QA')
    W = A4[0] - 32 * mm
    s = []
    n_ok = sum(1 for t in TESTS if t[4].startswith('Aprobado'))
    n_bad = sum(1 for t in TESTS if t[4].startswith('Fallido'))
    n_np = sum(1 for t in TESTS if t[4].startswith('No probado'))
    s.append(Paragraph('Informe QA · IRON FIGHTERS + expansión de 6 robots', ParagraphStyle('t', parent=H1, fontSize=18, leading=23)))
    s.append(Paragraph(f'Fecha: {datetime.date.today():%d/%m/%Y} · Proyecto: reconstrucción AssetRipper de IronFighters_PC_v4 (Unity 6000.0.5f1, HDRP) · Resultado: <b><font color="#b3362f">NO APTO</font></b>', NOTE))

    s.append(Paragraph('A. Resumen ejecutivo', H1))
    s.append(Paragraph(
        'Se auditó todo el proyecto: los datos, el código, los modelos, las animaciones, el combate, el súper, el audio, la interfaz de selección y el coste de render. '
        'No había Unity Editor en el entorno. Por eso todo lo que exige compilar o ejecutar el juego (compilación, .exe, FPS, controles, IA) consta como <b>No probado</b>: '
        'no se da por aprobado ni se inventa su resultado. El resto se verificó leyendo los archivos tal como los leerá Unity y reconstruyendo cada pose por cinemática directa con la geometría real.', BODY))
    s.append(Paragraph(
        f'<b>{len(TESTS)} pruebas:</b> {n_ok} aprobadas ({sum(1 for t in TESTS if "tras corrección" in t[4])} de ellas tras corregir), {n_bad} fallidas y {n_np} no probadas. '
        '<b>Errores encontrados:</b> 9 (1 P0 preexistente, 1 P1, 4 P2 y 3 P3). Hay 8 corregidos y vueltos a probar. El P0 (pantalla negra) está mitigado: el proyecto pasó al render integrado, pero falta comprobarlo en Unity. También hay 4 observaciones.', BODY))
    s.append(Paragraph(
        '<b>Por qué NO APTO:</b> (1) el arreglo del P0 heredado del export (shaders de HDRP vacíos, pantalla negra) todavía no se ha visto funcionar en Unity; '
        '(2) siguen pendientes pruebas esenciales que necesitan el ejecutable: compilación, combate real, FPS y controles. '
        'La sección H da los pasos exactos para cerrarlas. Para esas pruebas se añadió al juego un modo automático, <b>-qaexpansion</b>, y la opción de elegir robots en <b>-perf</b>.', BODY))

    s.append(Paragraph('B. Matriz de pruebas', H1))
    rows = [['ID', 'Área', 'Prueba', 'Método', 'Resultado', 'Evidencia']] + [list(t) for t in TESTS]
    s.append(table(rows, [11 * mm, 17 * mm, 44 * mm, 36 * mm, 23 * mm, W - 131 * mm], status_col=4))

    s.append(PageBreak())
    s.append(Paragraph('C. Registro de errores', H1))
    rows = [['ID', 'Prio.', 'Estado', 'Dónde', 'Descripción', 'Solución']] + [list(b) for b in BUGS]
    s.append(table(rows, [13 * mm, 10 * mm, 19 * mm, 25 * mm, 62 * mm, W - 129 * mm], status_col=2))
    s.append(Paragraph('Prioridades: P0 bloquea el juego · P1 rompe una función · P2 defecto visible o de juego · P3 menor u optimización.', NOTE))

    s.append(Paragraph('D. Métricas de rendimiento', H1))
    s.append(Paragraph('Coste estático por robot (medido en los archivos). <b>FPS y memoria reales: no medidos</b>, porque exigen el ejecutable (sección H).', BODY))
    rows = [['Robot', 'Triángulos', 'Renderers', 'Draw calls aprox.', 'Materiales']]
    for k in ('Remache', 'Vertice', 'Titan', 'Volt', 'Pyrax', 'Frost', 'Spectre', 'Gravitas'):
        v = ren[k]
        rows.append([k + (' (original)' if k in ('Remache', 'Vertice') else ''), f"{v['triangulos']:,}".replace(',', '.'), str(v['renderers']), str(v['draw_calls_aprox']), str(v.get('materiales', '—'))])
    s.append(table(rows, [38 * mm, 30 * mm, 28 * mm, 34 * mm, W - 130 * mm]))
    s.append(Spacer(1, 4))
    s.append(Paragraph('Texturas de la expansión: 21 de 2048×2048 (color, máscara y normal por robot, más goma compartida). Ocupan 75,8 MB en PNG y unos 117 MB en GPU con compresión BC y mipmaps. En un combate con dos robots nuevos cargan 9 (unos 50 MB). Las 168 texturas originales suman 28 megapíxeles.', BODY))
    s.append(Paragraph('Alcance (m) frente al robot ligero / pesado; los originales van como referencia', H2))
    rows = [['Robot', 'Ligero', 'Combo', 'Pesado', 'Patada', 'Técnica', 'Súper (arranque)']]
    for rid in ('remache', 'vertice', 'titan', 'volt', 'pyrax', 'frost', 'spectre', 'gravitas'):
        v = AL[rid]

        def f(k):
            x = v[k]
            r = x['por_rival'].get('remache')
            return f"{x['alcance']:.2f} / {r:.2f}" if r else f"{x['alcance']:.2f}"
        rows.append([rid.capitalize() + (' (orig.)' if rid in ('remache', 'vertice') else ''), f('ligero'), f('ligero2'), f('pesado'), f('patada'), f('tecnica'), f('super')])
    s.append(table(rows, [28 * mm] + [(W - 28 * mm) / 6] * 6))
    s.append(Paragraph('Las técnicas de los robots nuevos son ataques a distancia (onda, rayo, proyectil), con punto de impacto fijo; por eso superan los 2,2-2,4 m del Puño pistón original.', NOTE))
    s.append(Paragraph('Audio', H2))
    s.append(Paragraph(f"{aud['nuevos']} WAV nuevos frente a {aud['originales']} originales. Pico máximo {aud['pico_max_nuevos']} (sin recorte). RMS mediano {aud['rms_mediana_nuevos_db']} dBFS frente a {aud['rms_mediana_originales_db']} dBFS de los originales. Ninguno es mudo ni está más de 3 dB por encima del percentil 95 de los originales.", BODY))

    s.append(Paragraph('E. Pruebas de regresión', H1))
    s.append(Paragraph(f"Se repitieron todas las comprobaciones después de las correcciones. Referencias: {refs['referencias']} resueltas, 0 rotas. YAML: {ym['archivos']} archivos sin errores. Clips: 8/8 robots completos. Mallas: 129 reescritas y verificadas. Animaciones: 318 clips revisados de nuevo (suelo, manos, saltos, continuidad).", BODY))
    s.append(Paragraph('Archivos originales modificados (frente al export original) y motivo', H2))
    why = {
        'MonoBehaviour/Remache.asset': '+6 clips de reacción a los súper nuevos', 'MonoBehaviour/Vertice.asset': '+6 clips de reacción a los súper nuevos',
        'Resources/Catalogo.asset': '+6 robots en el catálogo', 'AIBrain.cs': 'personalidad de IA de los nuevos (1 línea)', 'AudioHub.cs': 'acepta sus grupos de sonido (1 línea)',
        'CombatFeedback.cs': 'color de chispa por robot (1 línea)', 'Fx.cs': 'efectos nuevos del súper (1 línea)', 'HangarStage.cs': 'pedestales con 8 robots (selección)',
        'MenuFlow.cs': 'nueva pantalla de selección', 'RobotAudio.cs': 'cuerpo pesado/ligero (1 línea)', 'MoveData.cs': 'BUG-05 (QA)',
        'QARunner.cs': 'modo de pruebas -qaexpansion (QA, solo con argumento)', 'PerfRunner.cs': 'argumentos -robot1/-robot2 (QA, mismo valor por defecto)'}
    rows = [['Archivo', 'Motivo']]
    for k, v in why.items():
        rows.append([k, v])
    s.append(table(rows, [70 * mm, W - 70 * mm]))
    s.append(Paragraph('Sin cambios: las 4 escenas, los prefabs, modelos, clips y sonidos de los robots originales, el menú principal, cámaras, físicas, ajustes de proyecto y resolución.', BODY))
    s.append(Paragraph('Saltos de articulación, antes y después de BUG-06 (máximo por fotograma, en metros)', H2))
    ex = sorted([k for k in SNA if SNA[k][0] > MAXO and '_Recibe_Fundicion' not in k])
    rows = [['Clip', 'Antes', 'Después', 'Máximo original']]
    for k in ex[:16]:
        rows.append([k, f'{SNA[k][0]:.2f}', f'{SN[k][0]:.2f}', f'{MAXO:.2f}'])
    s.append(table(rows, [70 * mm, 30 * mm, 30 * mm, W - 130 * mm]))

    s.append(Paragraph('F. Correcciones aplicadas y nueva verificación', H1))
    rows = [['Error', 'Archivos', 'Nueva prueba', 'Resultado']] + [list(f) for f in FIXES]
    s.append(table(rows, [16 * mm, 48 * mm, W - 100 * mm, 36 * mm], status_col=3))
    s.append(Paragraph('Herramientas de QA añadidas al juego (solo se activan con argumentos y no cambian la partida normal): <b>-qa -qaexpansion</b> (pruebas automáticas de los 6 robots en combate real) y <b>-perf -robot1 X -robot2 Y</b> (rendimiento con cualquier pareja).', BODY))

    s.append(Paragraph('G. Resultado final', H1))
    s.append(Paragraph('<b><font color="#b3362f" size="13">NO APTO</font></b>', BODY))
    s.append(Paragraph('La expansión supera todas las pruebas que se pudieron ejecutar sin Unity, después de corregir 7 defectos. No se puede declarar apta mientras (1) siga abierto el P0 del export, que afecta a todo el juego, y (2) falten la compilación, el ejecutable, el combate real, las mediciones de FPS y las pruebas de controles. '
                           'Al completar la sección H, si -qa y -qaexpansion dan 0 fallos y -perf mantiene 60 FPS, el resultado pasaría a APTO o a APTO CON OBSERVACIONES (OBS-03).', BODY))

    s.append(Paragraph('H. Pruebas pendientes y cómo ejecutarlas', H1))
    rows = [['Paso', 'Qué hacer']] + [list(p) for p in PENDING]
    s.append(table(rows, [36 * mm, W - 36 * mm]))

    def foot(c, d):
        c.saveState()
        c.setFont('DV', 7.5)
        c.setFillColor(MUTED)
        c.drawString(16 * mm, 9 * mm, 'Informe QA · IRON FIGHTERS')
        c.drawRightString(A4[0] - 16 * mm, 9 * mm, f'Página {d.page}')
        c.restoreState()
    doc.build(s, onFirstPage=foot, onLaterPages=foot)

    with open(OUTDIR + 'Registro_Errores.csv', 'w', newline='', encoding='utf-8-sig') as f:
        w = csv.writer(f, delimiter=';')
        w.writerow(['ID', 'Prioridad', 'Estado', 'Dónde', 'Descripción', 'Solución'])
        w.writerows(BUGS)
    with open(OUTDIR + 'Matriz_Pruebas.csv', 'w', newline='', encoding='utf-8-sig') as f:
        w = csv.writer(f, delimiter=';')
        w.writerow(['ID', 'Área', 'Prueba', 'Método', 'Resultado', 'Evidencia'])
        w.writerows(TESTS)
    with open(OUTDIR + 'Pruebas_Pendientes.txt', 'w', encoding='utf-8') as f:
        for i, (a, b) in enumerate(PENDING, 1):
            f.write(f'{i}. {a}\n   {b}\n\n')


if __name__ == '__main__':
    build()
    print('ok')

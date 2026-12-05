# Plano de proceso e instrumentos (estilo P&ID, códigos ISA) de la poscosecha completa: recepción → prelimpieza →
# secadora → noria → silo → despacho, con lo que mide Silo Seguro y lo propuesto. Devuelve el SVG como texto.
import html

def pid_svg():
    S = []
    a = S.append
    def t(x, y, s, size=11, anchor="start", bold=False, color="#000", italic=False):
        a(f'<text x="{x}" y="{y}" font-size="{size}" text-anchor="{anchor}" fill="{color}"'
          f'{" font-weight=\"700\"" if bold else ""}{" font-style=\"italic\"" if italic else ""}>{html.escape(s)}</text>')
    def ln(x1, y1, x2, y2, w=1.5, col="#000", dash=None):
        a(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="{col}" stroke-width="{w}"{f" stroke-dasharray=\"{dash}\"" if dash else ""}/>')
    def flujo(pts):   # flujo de grano: línea gruesa con flecha
        a('<polyline fill="none" stroke="#000" stroke-width="3" marker-end="url(#fg)" points="%s"/>' % " ".join(f"{x},{y}" for x, y in pts))
    def senal(pts, col="#0e7490"):   # señal eléctrica: línea punteada
        a(f'<polyline fill="none" stroke="{col}" stroke-width="1.3" stroke-dasharray="6 3 1 3" points="%s"/>' % " ".join(f"{x},{y}" for x, y in pts))
    def burbuja(x, y, tag, num, estado="hay"):
        col = {"hay": "#047857", "prop": "#b45309", "no": "#64748b"}[estado]
        a(f'<circle cx="{x}" cy="{y}" r="20" fill="#fff" stroke="{col}" stroke-width="1.8"{" stroke-dasharray=\"4 3\"" if estado != "hay" else ""}/>')
        ln(x - 20, y, x + 20, y, 1, col)
        t(x, y - 5, tag, 10.5, "middle", True, col); t(x, y + 13, num, 9.5, "middle", False, col)
    def riesgo(x, y, s):
        a(f'<polygon points="{x},{y-13} {x+12},{y+8} {x-12},{y+8}" fill="#fde047" stroke="#000" stroke-width="1.2"/>')
        t(x, y + 5, "!", 12, "middle", True); t(x + 16, y + 5, s, 10, "start", True, "#b91c1c")
    W, H = 1500, 860
    a(f'<rect x="6" y="6" width="{W-12}" height="{H-12}" fill="none" stroke="#000" stroke-width="2"/>')
    # grilla de referencia
    for i in range(8):
        x = 6 + (W - 12) * i / 8
        if i: ln(x, 6, x, 18, 1); ln(x, H - 18, x, H - 6, 1)
        t(x + (W - 12) / 16, 16, str(i + 1), 9, "middle"); t(x + (W - 12) / 16, H - 9, str(i + 1), 9, "middle")
    for i, L in enumerate("ABCDE"):
        y = 6 + (H - 12) * i / 5
        if i: ln(6, y, 18, y, 1); ln(W - 18, y, W - 6, y, 1)
        t(12, y + (H - 12) / 10, L, 9, "middle"); t(W - 12, y + (H - 12) / 10, L, 9, "middle")

    # ── 1 · Recepción ──
    a('<rect x="40" y="430" width="100" height="44" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    a('<rect x="140" y="446" width="34" height="28" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    for cx in (62, 118, 160): a(f'<circle cx="{cx}" cy="480" r="8" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    t(90, 418, "Camión con soya", 11, "middle", True); t(90, 505, "1 · LLEGADA", 11, "middle", True)
    a('<polygon points="210,440 300,440 270,500 240,500" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    t(255, 432, "Tolva de recepción", 10.5, "middle", True); t(255, 520, "2 · RECEPCIÓN", 11, "middle", True)
    burbuja(255, 380, "MT", "001", "no"); ln(255, 400, 255, 440, 1, "#64748b")
    t(285, 374, "Calado: humedad e", 9.5, italic=True); t(285, 386, "impurezas de entrada", 9.5, italic=True)
    flujo([(178, 460), (215, 460)])

    # ── 3 · Prelimpieza ──
    a('<rect x="330" y="450" width="110" height="50" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    for k in range(5): ln(340 + k * 22, 485, 352 + k * 22, 465, 1)
    t(385, 442, "Prelimpieza (zaranda)", 10.5, "middle", True); t(385, 520, "3 · LIMPIEZA", 11, "middle", True)
    flujo([(255, 500), (255, 540), (310, 540), (310, 475), (330, 475)])
    riesgo(360, 560, "polvo")

    # ── 4 · Secadora ──
    a('<rect x="490" y="170" width="110" height="330" fill="#fff" stroke="#000" stroke-width="1.8"/>')
    for k in range(9): ln(500, 200 + k * 32, 590, 212 + k * 32, 0.8)
    t(545, 160, "Secadora de columna", 10.5, "middle", True); t(545, 520, "4 · SECADO", 11, "middle", True)
    # quemador
    a('<path d="M520 560 q8 -24 0 -36 q20 12 14 36 q10 -8 10 -22 q14 18 0 22 z" fill="#f97316" stroke="#000" stroke-width="1.2"/>')
    t(565, 556, "Quemador", 10, bold=True); t(565, 568, "(gas / leña)", 9.5)
    ln(530, 524, 530, 500, 2); t(470, 590, "Cuesta combustible y tiempo:", 9.5, italic=True, color="#b91c1c"); t(470, 602, "lo que la aireación busca evitar (§8)", 9.5, italic=True, color="#b91c1c")
    burbuja(640, 230, "TT", "010", "no"); ln(620, 230, 600, 230, 1, "#64748b"); t(640, 266, "aire caliente", 9.5, "middle", italic=True)
    burbuja(640, 400, "MT", "011", "no"); ln(620, 400, 600, 400, 1, "#64748b"); t(640, 436, "humedad salida", 9.5, "middle", italic=True)
    riesgo(560, 640, "incendio en secadora")
    flujo([(440, 475), (470, 475), (470, 190), (490, 190)])
    # by-pass (grano que entra seco o casi seco)
    a('<polyline fill="none" stroke="#047857" stroke-width="2.4" stroke-dasharray="10 5" marker-end="url(#fv)" points="440,490 460,490 460,700 700,700 700,520"/>')
    t(470, 718, "BY-PASS: el grano casi seco va directo al silo", 10, bold=True, color="#047857")
    t(470, 731, "y se termina de secar con aireación (§8)", 10, bold=True, color="#047857")

    # ── 5 · Noria ──
    a('<rect x="690" y="110" width="26" height="410" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    for k in range(7): a(f'<path d="M694 {150+k*50} l9 -10 l9 10" fill="none" stroke="#000" stroke-width="1.2"/>')
    t(703, 100, "Noria (elevador)", 10.5, "middle", True); t(703, 540, "5 · ELEVACIÓN", 11, "middle", True)
    flujo([(600, 480), (690, 480)])
    riesgo(735, 74, "polvo: explosión")
    flujo([(716, 120), (900, 120), (900, 168)])

    # ── 6 · Silo ── (alcance Silo Seguro)
    a('<rect x="770" y="60" width="700" height="690" fill="#ecfeff" fill-opacity="0.35" stroke="#0e7490" stroke-width="1.6" stroke-dasharray="10 6"/>')
    t(1460, 78, "ALCANCE SILO SEGURO", 11, "end", True, "#0e7490")
    SX0, SX1, ST, SB = 820, 1010, 210, 600
    a(f'<polygon points="{SX0},{ST} {(SX0+SX1)/2},{ST-40} {SX1},{ST}" fill="#fff" stroke="#000" stroke-width="1.8"/>')
    a(f'<rect x="{SX0}" y="{ST}" width="{SX1-SX0}" height="{SB-ST}" fill="#fff" stroke="#000" stroke-width="1.8"/>')
    # grano
    NIV = 330
    a(f'<rect x="{SX0+2}" y="{NIV}" width="{SX1-SX0-4}" height="{SB-NIV-32}" fill="#fde68a" stroke="none"/>')
    a(f'<polygon points="{SX0+2},{NIV} {(SX0+SX1)/2},{NIV-26} {SX1-2},{NIV}" fill="#fde68a"/>')
    t((SX0 + SX1) / 2, NIV + 40, "SOYA", 12, "middle", True, "#92400e")
    # piso perforado y plenum
    ln(SX0, SB - 32, SX1, SB - 32, 2.2, dash="5 3"); t(SX0 + 6, SB - 12, "piso perforado · plenum", 9.5, italic=True)
    t((SX0 + SX1) / 2, SB + 20, "6 · ALMACENAMIENTO", 11, "middle", True)
    # varilla
    VX = 915
    ln(VX, ST - 30, VX, SB - 40, 2.4)
    for k, (y, est) in enumerate([(560, "hay"), (480, "hay"), (400, "hay"), (285, "prop")]):
        a(f'<circle cx="{VX}" cy="{y}" r="5" fill="#000"/>')
        burbuja(VX - 62 if k % 2 == 0 else VX + 62, y, "TT", f"10{k+1}", "prop")
        ln(VX - 42 if k % 2 == 0 else VX + 42, y, VX, y, 1, "#b45309")
    t(VX + 8, 552, "varilla de termometría", 9.5, italic=True)
    t(SX0 + 6, 236, "TT-104 queda ARRIBA del grano:", 9, bold=True, color="#b91c1c")
    t(SX0 + 6, 248, "mide aire → se descarta (LT-101)", 9, color="#b91c1c")
    # nivel
    burbuja(860, 140, "LT", "101", "prop"); ln(860, 160, 860, ST - 12, 1, "#b45309", "3 2"); t(810, 108, "nivel (radar o ultrasonido)", 9.5, italic=True)
    a(f'<path d="M852 {ST-12} l8 10 l8 -10" fill="none" stroke="#b45309" stroke-width="1.4"/>')
    # gases y compuerta en la boca de salida de aire
    a('<rect x="985" y="150" width="30" height="22" fill="#fff" stroke="#000" stroke-width="1.4"/>'); t(1000, 145, "venteo", 9.5, "middle", italic=True)
    burbuja(1060, 160, "FV", "101", "hay"); ln(1040, 160, 1015, 160, 1, "#047857"); t(1084, 156, "compuerta (servo)", 9.5, italic=True)
    burbuja(1060, 215, "AT", "101", "prop"); ln(1040, 215, 1010, 215, 1, "#b45309"); t(1084, 211, "CO₂ (biológico)", 9.5, italic=True)
    burbuja(1060, 265, "AT", "102", "prop"); ln(1040, 265, 1010, 265, 1, "#b45309"); t(1084, 261, "CO (combustión)", 9.5, italic=True)
    # sensores de capa (los DHT22)
    burbuja(1060, 400, "MT", "103", "hay"); ln(1040, 400, 1010, 400, 1, "#047857"); t(1084, 396, "T y HR arriba (DHT22)", 9.5, italic=True)
    burbuja(1060, 530, "MT", "102", "hay"); ln(1040, 530, 1010, 530, 1, "#047857"); t(1084, 526, "T y HR abajo (DHT22)", 9.5, italic=True)
    # ventilador
    a(f'<circle cx="790" cy="{SB-16}" r="18" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    a(f'<path d="M790 {SB-16} l-10 -10 M790 {SB-16} l12 -6 M790 {SB-16} l-2 14" stroke="#000" stroke-width="1.6"/>')
    ln(808, SB - 16, SX0, SB - 16, 2.4); t(760, SB + 18, "M-101 ventilador", 10, bold=True)
    burbuja(790, SB + 60, "SC", "101", "hay"); ln(790, SB + 40, 790, SB + 2, 1, "#047857"); t(814, SB + 64, "velocidad PWM", 9.5, italic=True)
    # puerta
    a(f'<rect x="{SX1-4}" y="470" width="8" height="40" fill="#fff" stroke="#000" stroke-width="1.4"/>')
    burbuja(1140, 470, "ZS", "101", "hay"); ln(1120, 470, SX1 + 4, 480, 1, "#047857"); t(1164, 466, "puerta (fin de carrera)", 9.5, italic=True)
    riesgo(845, 640, "autocalentamiento")
    # afuera
    burbuja(1300, 120, "MT", "201", "hay"); t(1324, 116, "aire de afuera", 9.5, italic=True); t(1324, 128, "(DHT22 · o pronóstico)", 9.5, italic=True)
    # controlador
    a('<rect x="1200" y="560" width="250" height="110" fill="#fff" stroke="#000" stroke-width="2"/>')
    t(1325, 582, "YIC-100 · ESP32 (U1)", 11.5, "middle", True)
    t(1212, 602, "decide cada 2 s · puerta = corte por cable", 9.5)
    t(1212, 618, "JSON → tablero · Quest · registro", 9.5)
    t(1212, 634, "IA local: solo puede frenar", 9.5)
    t(1212, 650, "sin LT / AT todavía (propuestos)", 9.5, color="#b45309")
    for (x, y) in [(1080, 160), (1080, 215), (1080, 265), (1080, 400), (1080, 530), (1160, 470)]:
        senal([(x, y), (1190, y), (1190, 600), (1200, 600)])
    senal([(1300, 140), (1300, 300), (1430, 300), (1430, 560)])
    senal([(880, 140), (1190, 90), (1190, 160)]) if False else senal([(880, 140), (960, 140), (960, 95), (1190, 95), (1190, 160)], "#b45309")
    senal([(810, SB + 60), (1190, SB + 60), (1190, 620), (1200, 620)])
    # operario
    a('<circle cx="1360" cy="440" r="10" fill="#fff" stroke="#000" stroke-width="1.6"/>')
    ln(1360, 450, 1360, 485, 1.6); ln(1360, 460, 1344, 474, 1.6); ln(1360, 460, 1376, 474, 1.6); ln(1360, 485, 1348, 505, 1.6); ln(1360, 485, 1372, 505, 1.6)
    a('<rect x="1370" y="448" width="16" height="10" rx="2" fill="#0e7490"/>')
    t(1360, 425, "Operario en ronda 24/7", 10, "middle", True)
    t(1360, 522, "celular / Quest: ve el silo", 9.5, "middle", italic=True); t(1360, 534, "por dentro y deja la ronda", 9.5, "middle", italic=True); t(1360, 546, "registrada (§5)", 9.5, "middle", italic=True)
    senal([(1325, 560), (1325, 552)], "#0e7490")

    # ── 7 · Despacho ──
    flujo([(915, SB), (915, 808), (888, 808)])
    a('<rect x="770" y="790" width="114" height="36" fill="#fff" stroke="#000" stroke-width="1.6"/>'); t(827, 813, "7 · DESPACHO", 10.5, "middle", True)

    # ── leyenda ──
    a('<rect x="30" y="760" width="640" height="84" fill="#fff" stroke="#000" stroke-width="1.2"/>')
    t(40, 778, "LEYENDA", 10.5, bold=True)
    ln(40, 795, 80, 795, 3); t(86, 799, "flujo de grano", 9.5)
    senal([(180, 795), (220, 795)]); t(226, 799, "señal eléctrica", 9.5)
    a('<circle cx="330" cy="795" r="8" fill="#fff" stroke="#047857" stroke-width="1.6"/>'); t(344, 799, "instrumento montado", 9.5)
    a('<circle cx="470" cy="795" r="8" fill="#fff" stroke="#b45309" stroke-width="1.6" stroke-dasharray="4 3"/>'); t(484, 799, "propuesto", 9.5)
    a('<circle cx="560" cy="795" r="8" fill="#fff" stroke="#64748b" stroke-width="1.6" stroke-dasharray="4 3"/>'); t(574, 799, "del acopio", 9.5)
    t(40, 820, "TT temperatura · MT humedad (y T) · LT nivel · AT análisis de gas · FV compuerta · ZS posición · SC velocidad · YIC controlador", 9.5)
    t(40, 836, "Códigos según ISA-5.1. Números de referencia: 0xx recepción y secado · 1xx silo · 2xx ambiente.", 9.5, italic=True)
    # rótulo
    a(f'<rect x="{W-430}" y="{H-90}" width="422" height="82" fill="#fff" stroke="#000" stroke-width="1.5"/>')
    t(W - 420, H - 66, "SILO SEGURO · proceso de poscosecha e instrumentos", 12.5, bold=True)
    t(W - 420, H - 48, "SekaiXR Labs · IEEE UPB 4.0 · 05/12/2026 · hoja 2", 10.5)
    t(W - 420, H - 30, "Rev. B (19:55): pedido del mentor de silos de soya", 10, italic=True)
    t(W - 420, H - 15, "Lo punteado no está montado: no hay lecturas de esos puntos", 9.5, italic=True, color="#b45309")
    return (f'<svg viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg" font-family="Arial, Helvetica, sans-serif">'
            '<defs><marker id="fg" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="5" markerHeight="5" orient="auto"><path d="M0 0 L10 5 L0 10 z" fill="#000"/></marker>'
            '<marker id="fv" viewBox="0 0 10 10" refX="8" refY="5" markerWidth="5" markerHeight="5" orient="auto"><path d="M0 0 L10 5 L0 10 z" fill="#047857"/></marker></defs>'
            + "".join(S) + "</svg>")

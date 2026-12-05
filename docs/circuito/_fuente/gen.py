# Genera docs/circuito/esquema-proceso.html: esquema eléctrico al estilo de un plano (líneas negras, etiquetas de
# red, bloques numerados) + diagrama del proceso + análisis dinámico + gases + XR para la ronda.
import sys, html, os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pid import pid_svg
OUT = sys.argv[1]

S = []  # piezas del SVG del esquema
def a(x): S.append(x)
def line(x1, y1, x2, y2, w=1.6): a(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="#000" stroke-width="{w}"/>')
def poly(pts, w=1.6): a('<polyline fill="none" stroke="#000" stroke-width="%s" points="%s"/>' % (w, " ".join(f"{x},{y}" for x, y in pts)))
def txt(x, y, s, size=12, anchor="start", bold=False, color="#000", italic=False):
    a(f'<text x="{x}" y="{y}" font-size="{size}" text-anchor="{anchor}" fill="{color}"'
      f'{" font-weight=\"700\"" if bold else ""}{" font-style=\"italic\"" if italic else ""}>{html.escape(s)}</text>')
def dot(x, y): a(f'<circle cx="{x}" cy="{y}" r="3" fill="#000"/>')
def rect(x, y, w, h, fill="none", dash=False, sw=1.6):
    a(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" fill="{fill}" stroke="#000" stroke-width="{sw}"{" stroke-dasharray=\"6 4\"" if dash else ""}/>')

def net(x, y, name, side="r"):
    """Etiqueta de red con forma de flecha doble (como en el plano de referencia). (x,y) = punto de conexión."""
    w = 9 + 7 * len(name)
    if side == "r":   # la etiqueta queda a la derecha del punto
        pts = [(x, y), (x + 8, y - 8), (x + w, y - 8), (x + w + 8, y), (x + w, y + 8), (x + 8, y + 8)]
        tx = x + 8 + (w - 8) / 2
    else:
        pts = [(x, y), (x - 8, y - 8), (x - w, y - 8), (x - w - 8, y), (x - w, y + 8), (x - 8, y + 8)]
        tx = x - 8 - (w - 8) / 2
    a('<polygon fill="#fff" stroke="#000" stroke-width="1.3" points="%s"/>' % " ".join(f"{px},{py}" for px, py in pts))
    txt(tx, y + 4, name, 10.5, "middle", True)

def gnd(x, y):
    line(x, y, x, y + 8); line(x - 9, y + 8, x + 9, y + 8); line(x - 6, y + 12, x + 6, y + 12); line(x - 3, y + 16, x + 3, y + 16)

def res_h(x, y, lab, val):   # resistencia horizontal de x a x+50
    line(x, y, x + 10, y); rect(x + 10, y - 6, 30, 12); line(x + 40, y, x + 50, y)
    txt(x + 25, y - 10, lab, 10.5, "middle", True); txt(x + 25, y + 20, val, 10, "middle")
def res_v(x, y, lab, val):   # resistencia vertical de y a y+50
    line(x, y, x, y + 10); rect(x - 6, y + 10, 12, 30); line(x, y + 40, x, y + 50)
    txt(x + 10, y + 24, lab, 10.5, "start", True); txt(x + 10, y + 37, val, 10)
def diode_v(x, y, lab, up=True):   # diodo vertical de y a y+40; up=True: cátodo arriba
    line(x, y, x, y + 12); line(x, y + 28, x, y + 40)
    if up: a(f'<polygon points="{x-8},{y+28} {x+8},{y+28} {x},{y+12}" fill="#fff" stroke="#000" stroke-width="1.5"/>'); line(x - 8, y + 12, x + 8, y + 12)
    else: a(f'<polygon points="{x-8},{y+12} {x+8},{y+12} {x},{y+28}" fill="#fff" stroke="#000" stroke-width="1.5"/>'); line(x - 8, y + 28, x + 8, y + 28)
    txt(x + 12, y + 24, lab, 10, "start", True)
def led_h(x, y, lab, col):   # LED horizontal de x a x+40, ánodo a la izquierda
    line(x, y, x + 12, y); line(x + 28, y, x + 40, y)
    a(f'<polygon points="{x+12},{y-8} {x+12},{y+8} {x+28},{y}" fill="{col}" stroke="#000" stroke-width="1.5"/>'); line(x + 28, y - 8, x + 28, y + 8)
    line(x + 18, y - 10, x + 24, y - 16, 1.1); line(x + 24, y - 10, x + 30, y - 16, 1.1)
    txt(x + 20, y + 22, lab, 10, "middle", True)
def block(x, y, w, h, num, title, tag=None, dash=False):
    rect(x, y, w, h, dash=dash, sw=1.2)
    txt(x + 6, y + 15, f"{num} · {title}", 12, "start", True)
    if tag: txt(x + w - 6, y + 15, tag, 10, "end", True, "#b45309")

W, H = 1500, 1080
# ───────── marco y rótulo ─────────
rect(8, 8, W - 16, H - 16, sw=2)
for i in range(8):
    gx = 8 + (W - 16) * i / 8
    if i: line(gx, 8, gx, 20, 1); line(gx, H - 20, gx, H - 8, 1)
    txt(gx + (W - 16) / 16, 18, str(i + 1), 9, "middle"); txt(gx + (W - 16) / 16, H - 11, str(i + 1), 9, "middle")
for i, L in enumerate("ABCDE"):
    gy = 8 + (H - 16) * i / 5
    if i: line(8, gy, 20, gy, 1); line(W - 20, gy, W - 8, gy, 1)
    txt(14, gy + (H - 16) / 10, L, 9, "middle"); txt(W - 14, gy + (H - 16) / 10, L, 9, "middle")
# tabla de revisiones
rect(W - 430, H - 160, 422, 78, sw=1.2)
txt(W - 420, H - 144, "REV.  FECHA      HORA   CAMBIO", 10, bold=True)
txt(W - 420, H - 128, "A     05/12/26   18:45  primera emisión (pines del firmware)", 9.5)
txt(W - 420, H - 113, "B     05/12/26   19:55  varilla, nivel, CO/CO₂ (mentor de silos)", 9.5)
txt(W - 420, H - 98, "Dibujó: Claude · Revisa: Denzel (electrónica)", 9.5, italic=True)
rect(W - 430, H - 78, 422, 70, sw=1.5)
txt(W - 420, H - 55, "SILO SEGURO · esquema eléctrico de la maqueta", 13, bold=True)
txt(W - 420, H - 37, "SekaiXR Labs · IEEE UPB 4.0 · 05/12/2026 · hoja 1", 11)
txt(W - 420, H - 19, "Pines tomados del firmware (silo_seguro.ino), no del dibujo", 10.5, italic=True)

# ───────── U1 · ESP32 en el centro ─────────
EX, EY, EW, EH = 640, 150, 210, 720
rect(EX, EY, EW, EH, sw=2)
txt(EX + EW / 2, EY - 12, "U1 · ESP32 DevKit (38 pines)", 13, "middle", True)
txt(EX + EW / 2, EY + EH / 2, "ESP32-WROOM-32", 13, "middle", True, "#555")
txt(EX + EW / 2, EY + EH / 2 + 18, "WiFi AP + USB (COM7)", 11, "middle", False, "#555")
izq = [("3V3", "3V3"), ("D4", "DHT_AB"), ("D16", "DHT_AR"), ("D17", "DHT_AF"), ("D18", "ONEWIRE"), ("D23", "PUERTA"),
       ("D32", "SDA"), ("D33", "SCL"), ("D34", "PERILLA"), ("GND", "GND")]
der = [("VIN", "+5V_USB"), ("D5", "FAN_PWM"), ("D13", "SERVO"), ("D19", "LED_V"), ("D21", "LED_R"), ("D22", "BUZ"),
       ("D14", "BUZ2"), ("D25", "RGB_R"), ("D26", "RGB_G"), ("D27", "RGB_B"), ("GND", "GND")]
for i, (pin, n) in enumerate(izq):
    y = EY + 40 + i * 68
    line(EX - 40, y, EX, y); txt(EX + 6, y + 4, pin, 11, bold=True); net(EX - 40, y, n, "l")
for i, (pin, n) in enumerate(der):
    y = EY + 40 + i * 62
    line(EX + EW, y, EX + EW + 40, y); txt(EX + EW - 6, y + 4, pin, 11, "end", True); net(EX + EW + 40, y, n, "r")

# ───────── B1 · alimentación (arriba al centro) ─────────
block(560, 22, 380, 100, "B1", "Alimentación · tres fuentes, UNA tierra")
# USB
txt(580, 60, "USB 5 V (laptop)", 10.5, bold=True); line(580, 75, 640, 75); net(640, 75, "+5V_USB")
# 9 V
txt(735, 52, "BAT1 9 V", 10.5, bold=True)
line(760, 60, 760, 68); line(748, 68, 772, 68, 2.4); line(753, 74, 767, 74, 1.4); line(760, 74, 760, 82)
line(760, 60, 800, 60); net(800, 60, "+9V")
gnd(760, 82)
# 6 V
txt(850, 60, "BAT2 6 V → bloque B8", 10, italic=True)
# símbolo pila 6 V abajo a la derecha del bloque (cabe en el rótulo de B1)
txt(580, 112, "Los negativos de BAT1, BAT2 y el GND del ESP32 van al mismo punto.", 10, italic=True)

# Pila 6 V: dibujada en el bloque del servo (B8) para no apretar B1.

# ───────── IZQUIERDA ─────────
# B2 · DHT22 ×3
block(20, 150, 520, 230, "B2", "Sensores DHT22 · grano abajo, grano arriba, aire de afuera")
for k, (nom, red, alt) in enumerate([("S1 abajo", "DHT_AB", "D4"), ("S2 arriba", "DHT_AR", "D16"), ("S3 afuera", "DHT_AF", "D17")]):
    x = 45 + k * 150
    rect(x, 200, 70, 96, sw=1.4); txt(x + 35, 192, nom, 11, "middle", True); txt(x + 35, 312, "DHT22", 10, "middle")
    for j, p in enumerate(["VCC", "DATA", "NC", "GND"]):
        yy = 214 + j * 22; txt(x + 6, yy + 4, p, 9.5)
        line(x + 70, yy, x + 84, yy)
    # VCC
    poly([(x + 84, 214), (x + 100, 214), (x + 100, 176), (x + 120, 176)]); dot(x + 120, 176)
    # DATA con pull-up
    line(x + 84, 236, x + 120, 236); dot(x + 120, 236)
    line(x + 120, 236, x + 120, 340); net(x + 120, 340, red)
    # pull-up 10k (a 3V3) dibujado al costado
    res_v(x + 120, 186, f"R{k+1}", "10k")  # de 186 a 236
    line(x + 120, 186, x + 120, 176); txt(x + 124, 172, "3V3", 9.5, bold=True)
    # NC suelto · GND
    txt(x + 88, 262, "×", 11)
    line(x + 84, 280, x + 96, 280); gnd(x + 96, 280)
txt(30, 372, "Si el DHT22 viene en placa de 3 pines, la resistencia de 10k ya está en la placa: no se agrega.", 10, italic=True)

# B3 · varilla DS18B20
block(20, 395, 520, 175, "B3", "Varilla · DS18B20 ×4 en un solo cable", "FIRMWARE LISTO · SIN ARMAR")
line(60, 440, 500, 440); txt(62, 434, "3V3", 10, bold=True)
line(60, 500, 500, 500); txt(62, 494, "ONEWIRE (D18)", 10, bold=True)
line(60, 545, 500, 545); txt(62, 539, "GND", 10, bold=True)
res_v(90, 440, "R4", "4k7"); dot(90, 440); dot(90, 490)
line(90, 490, 90, 500)
for k in range(4):
    x = 170 + k * 85
    rect(x, 455, 46, 30, sw=1.3); txt(x + 23, 474, f"T{k+1}", 11, "middle", True)
    line(x + 8, 455, x + 8, 440); dot(x + 8, 440)
    line(x + 23, 485, x + 23, 500); dot(x + 23, 500)
    line(x + 38, 485, x + 38, 545); dot(x + 38, 545)
txt(170, 562, "T1 fondo … T4 boca: una varilla vertical en el balde, como en un acopio", 9.5, italic=True)
gnd(500, 545)

# B4 · fin de carrera
block(20, 585, 250, 150, "B4", "Puerta · fin de carrera")
txt(40, 625, "3V3", 10, bold=True); line(40, 632, 80, 632)
# interruptor NA
dot(80, 632); line(80, 632, 112, 616); dot(120, 632); txt(86, 610, "SW1 · C → NA", 9.5, bold=True)
line(120, 632, 170, 632); dot(170, 632); line(170, 632, 200, 632); net(200, 632, "PUERTA", "r")
res_v(170, 632, "R5", "10k"); gnd(170, 682)
txt(34, 726, "Abierta o cable cortado = LOW: frena todo.", 9, italic=True)

# B5 · perilla
block(285, 585, 255, 150, "B5", "Perilla · ventilador manual")
txt(305, 625, "3V3", 10, bold=True); line(305, 632, 345, 632)
rect(345, 624, 60, 16, sw=1.4); txt(375, 618, "RV1 10k", 10, "middle", True)
line(405, 632, 430, 632); gnd(430, 632)
a('<polygon points="375,644 369,656 381,656" fill="#000"/>'); line(375, 656, 375, 690); line(375, 690, 420, 690); net(420, 690, "PERILLA")
txt(296, 726, "D34 (ADC1): lee con el WiFi prendido.", 9, italic=True)

# B6 · bus I2C
block(20, 750, 520, 170, "B6", "Bus I2C · pantalla y gases")
line(60, 795, 500, 795); txt(62, 789, "SDA (D32)", 10, bold=True)
line(60, 825, 500, 825); txt(62, 819, "SCL (D33)", 10, bold=True)
rect(120, 845, 150, 55, sw=1.4); txt(195, 866, "LCD 16×2 + PCF8574", 10.5, "middle", True); txt(195, 882, "dir. 0x27 · VCC = +5V_USB", 9.5, "middle")
line(160, 845, 160, 795); dot(160, 795); line(180, 845, 180, 825); dot(180, 825)
rect(310, 845, 170, 55, dash=True, sw=1.4); txt(395, 866, "SCD40 · CO₂ (NDIR)", 10.5, "middle", True); txt(395, 882, "dir. 0x62 · PROPUESTA", 9.5, "middle", False, "#b45309")
line(350, 845, 350, 795); dot(350, 795); line(370, 845, 370, 825); dot(370, 825)
txt(30, 913, "El CO₂ comparte los dos cables con la pantalla: no gasta pines nuevos.", 9.5, italic=True)

# ───────── DERECHA ─────────
RX = 960
# B7 · ventilador
block(RX, 150, 520, 255, "B7", "Ventilador 12 V · etapa de potencia con TIP31C")
net(RX + 30, 205, "FAN_PWM", "r"); line(RX + 30, 205, RX + 30, 205)
line(RX + 115, 205, RX + 140, 205); res_h(RX + 140, 205, "R6", "220Ω")
line(RX + 190, 205, RX + 250, 205); dot(RX + 220, 205)
res_v(RX + 220, 205, "R7", "10k"); gnd(RX + 220, 255)
# NPN
cx, cy = RX + 280, 205
a(f'<circle cx="{cx}" cy="{cy}" r="24" fill="none" stroke="#000" stroke-width="1.5"/>')
line(RX + 250, cy, cx - 8, cy); line(cx - 8, cy - 14, cx - 8, cy + 14, 2.6)
line(cx - 8, cy - 6, cx + 12, cy - 20); line(cx - 8, cy + 6, cx + 12, cy + 20)
a(f'<polygon points="{cx+12},{cy+20} {cx+2},{cy+18} {cx+7},{cy+11}" fill="#000"/>')
txt(cx - 30, cy - 22, "Q1 TIP31C", 10.5, "end", True); txt(cx - 30, cy - 10, "B · C · E", 9.5, "end")
line(cx + 12, cy + 20, cx + 12, cy + 50); gnd(cx + 12, cy + 50)
# colector → ventilador
line(cx + 12, cy - 20, cx + 12, 335 - 140)  # no-op corto
line(cx + 12, cy - 20, cx + 12, 170)
# motor
mx = RX + 380
line(cx + 12, 170, mx, 170)
a(f'<circle cx="{mx}" cy="230" r="22" fill="none" stroke="#000" stroke-width="1.5"/>'); txt(mx, 235, "M", 14, "middle", True)
line(mx, 170, mx, 208); line(mx, 252, mx, 300)
txt(mx - 8, 296, "M1 ventilador 12 V", 10.5, "end", True)
# diodo en paralelo (cátodo a +)
dx = mx + 50
line(mx, 190, dx - 0, 190)
line(mx, 280, dx, 280)
diode_v(dx, 200, "D1 1N4007", up=True)
line(dx, 190, dx, 200); line(dx, 240, dx, 280)
dot(mx, 190); dot(mx, 280)
line(mx, 300, mx, 330); net(mx, 330, "+9V", "l")
txt(RX + 14, 395, "C del TIP31C al NEGRO del ventilador; ROJO al +9V. Diodo con la raya hacia el +9V.", 9.5, italic=True)
txt(RX + 14, 380, "PWM 25 kHz desde D5. La IA puede bajar este valor, nunca subirlo.", 9.5, italic=True)

# B8 · servo
block(RX, 420, 250, 170, "B8", "Compuerta · servo SG90")
rect(RX + 140, 470, 80, 74, sw=1.4); txt(RX + 180, 462, "M2 SG90", 10.5, "middle", True)
for j, (p, n) in enumerate([("SEÑAL", "SERVO"), ("V+", "+6V"), ("GND", "GND")]):
    yy = 486 + j * 22; txt(RX + 146, yy + 4, p, 9.5); line(RX + 140, yy, RX + 100, yy)
    if n == "GND": gnd(RX + 100, yy)
    else: net(RX + 100, yy, n, "l")
# BAT2 6 V
line(RX + 30, 556, RX + 30, 562); line(RX + 18, 562, RX + 42, 562, 2.4); line(RX + 23, 568, RX + 37, 568, 1.4); line(RX + 30, 568, RX + 30, 572)
gnd(RX + 30, 572); line(RX + 30, 556, RX + 50, 556); net(RX + 50, 556, "+6V", "r")
txt(RX + 14, 545, "BAT2 6 V", 9.5, bold=True)

# B9 · LEDs y buzzers
block(RX + 265, 420, 255, 170, "B9", "Señales · LEDs y buzzers")
for j, (n, col, lab) in enumerate([("LED_V", "#22c55e", "verde"), ("LED_R", "#ef4444", "rojo")]):
    y = 470 + j * 42
    net(RX + 345, y, n, "l"); res_h(RX + 345, y, f"R{8+j}", "220Ω"); led_h(RX + 395, y, lab, col); line(RX + 435, y, RX + 470, y); gnd(RX + 470, y)
net(RX + 345, 556, "BUZ", "l"); line(RX + 345, 556, RX + 380, 556); rect(RX + 380, 546, 34, 20, sw=1.3); txt(RX + 397, 560, "BZ1", 9, "middle", True)
line(RX + 414, 556, RX + 440, 556); gnd(RX + 440, 556); txt(RX + 452, 560, "activo", 9)
net(RX + 345, 580, "BUZ2", "l"); txt(RX + 352, 584, "→ BZ2 pasivo (tonos) → GND", 9)

# B10 · RGB
block(RX, 605, 520, 120, "B10", "Luz RGB del silo (cátodo común)")
for j, (n, col) in enumerate([("RGB_R", "#ef4444"), ("RGB_G", "#22c55e"), ("RGB_B", "#3b82f6")]):
    x = RX + 90 + j * 145
    net(x, 650, n, "l"); res_h(x, 650, f"R{10+j}", "220Ω"); led_h(x + 50, 650, n[-1], col); line(x + 90, 650, x + 90, 690)
line(RX + 180, 690, RX + 470, 690); gnd(RX + 470, 690)
for j in range(3): dot(RX + 180 + j * 145, 690)

# B11 · conexión con el resto
block(RX, 740, 520, 180, "B11", "Datos · lo que sale de la placa")
txt(RX + 16, 772, "JSON cada 2 s por WebSocket:", 11, bold=True)
txt(RX + 16, 792, "abajo{T,HR} · arriba{T,HR} · afuera{T,HR} · ds[4] · duty · puerta · estado · modo", 10.5)
txt(RX + 16, 810, "compuerta · afFuente · persona · abOk · arOk", 10.5)
txt(RX + 16, 836, "USB → puente_usb.py → ws://laptop:8081 → tablero web · Meta Quest 3 · registrar.py", 10.5)
txt(RX + 16, 854, "WiFi del ESP32 «SiloSeguro» → ws://192.168.4.1:81 (sin laptop)", 10.5)
txt(RX + 16, 880, "Órdenes que entran: manual · auto · servo · lcd · rgb · tono · led · fin_prueba · persona", 10.5)
txt(RX + 16, 904, "La puerta abierta gana a cualquier orden: ventilador 0 % y compuerta cerrada.", 10.5, bold=True)

# ───────── nota de tierra ─────────
txt(560, 905, "GND común: ESP32 · BAT1 (−) · BAT2 (−) · emisor de Q1 · sensores.", 11, bold=True)
txt(560, 922, "Sin tierra común el TIP31C no conduce y el servo tiembla.", 10.5, italic=True)

ESQUEMA = f'<svg viewBox="0 0 {W} {H}" xmlns="http://www.w3.org/2000/svg" font-family="Arial, Helvetica, sans-serif">' + "".join(S) + "</svg>"

# ═════════════════════ diagrama del proceso ═════════════════════
P = []
def pb(x, y, w, h, title, lines, fill="#f8fafc", stroke="#0f172a"):
    P.append(f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="8" fill="{fill}" stroke="{stroke}" stroke-width="1.6"/>')
    P.append(f'<text x="{x+w/2}" y="{y+20}" text-anchor="middle" font-size="13" font-weight="700">{html.escape(title)}</text>')
    for i, l in enumerate(lines):
        P.append(f'<text x="{x+10}" y="{y+40+i*16}" font-size="11">{html.escape(l)}</text>')
def arr(x1, y1, x2, y2, lab=None):
    P.append(f'<line x1="{x1}" y1="{y1}" x2="{x2}" y2="{y2}" stroke="#0f172a" stroke-width="1.8" marker-end="url(#fl)"/>')
    if lab: P.append(f'<text x="{(x1+x2)/2+4}" y="{(y1+y2)/2-5}" font-size="10.5" font-style="italic">{html.escape(lab)}</text>')
PW = 1500
pb(20, 30, 250, 150, "1 · MEDIR (cada 2 s)", ["DHT22 abajo: T y HR del grano", "DHT22 arriba: T y HR", "DHT22 afuera: T y HR del aire", "Varilla DS18B20: T1…T4", "Puerta · perilla · cámara"])
pb(310, 30, 250, 150, "2 · VALIDAR", ["¿lectura fresca? (abOk, arOk)", "afuera: sensor → clima → nada", "sonda −127 o 85 °C = falla", "sin abajo: NO ventila sola", "sin afuera: NO ventila sola"])
pb(600, 30, 280, 150, "3 · CALCULAR", ["HA = humedad absoluta (g/m³)", "rocío del aire de afuera (°C)", "ΔT capas = T arriba − T abajo", "sonda más caliente de la varilla", "tendencia °C/h (propuesta, §3)"])
pb(920, 30, 290, 150, "4 · DECIDIR", ["NECESITA: HR abajo > 70 %", "   (sale con 67 %) o ΔT capas > 4 °C", "SIRVE: HA afuera < HA abajo − 1", "   y T abajo > rocío afuera + 2 °C", "ventila = necesita Y sirve"])
pb(1250, 30, 230, 150, "5 · ACTUAR", ["ventilador PWM (D5)", "compuerta servo (D13)", "LED verde / rojo · RGB", "buzzer si una sonda > 40 °C", "LCD con el estado"])
for x1, x2 in [(270, 310), (560, 600), (880, 920), (1210, 1250)]: arr(x1, 105, x2, 105)
# seguridad
pb(920, 230, 290, 110, "SEGURIDAD (le gana a todo)", ["puerta abierta → 0 % y compuerta 0°", "persona en la cámara → frena", "manual dura 2 min y vuelve a auto", "IA: puede frenar, nunca prender"], fill="#fef2f2", stroke="#b91c1c")
arr(1065, 230, 1065, 182, "corta")
# publicar
pb(1250, 230, 230, 110, "6 · PUBLICAR", ["JSON por WebSocket", "puerto 8081 (USB) o", "192.168.4.1:81 (WiFi)"])
arr(1365, 180, 1365, 230)
# consumidores
pb(20, 400, 280, 150, "TABLERO WEB", ["estado de cada sensor y sonda", "gráfico de la noche", "por qué ventila o no", "pestaña Pruebas: órdenes"])
pb(330, 400, 280, 150, "META QUEST 3 (XR)", ["silo con rayos X sobre la maqueta", "capas de color por temperatura", "botones: ventilador y compuerta", "aviso de persona / puerta"])
pb(640, 400, 280, 150, "REGISTRO (registrar.py)", ["serie CSV de toda la noche", "→ ahorro_serie.py: cuánto se", "   ventiló con aire que sí secaba", "→ análisis dinámico (§3)"])
pb(950, 400, 280, 150, "IA LOCAL (Ollama)", ["lee la serie y el pronóstico", "explica en palabras", "puede FRENAR el ventilador", "nunca lo prende"], fill="#fffbeb", stroke="#b45309")
pb(1260, 400, 220, 150, "OPERARIO EN RONDA", ["ve el silo por dentro", "la ronda queda registrada", "sabe qué hizo el sistema", "y por qué (§5)"], fill="#ecfdf5", stroke="#047857")
for x in [160, 470, 780, 1090, 1370]: arr(1365 if x == 1370 else 1365, 340, x, 400) if False else None
P.append('<path d="M1365 340 V370 H160 V400" fill="none" stroke="#0f172a" stroke-width="1.8" marker-end="url(#fl)"/>')
for x in [470, 780, 1090, 1370]: P.append(f'<path d="M{x} 370 V400" fill="none" stroke="#0f172a" stroke-width="1.8" marker-end="url(#fl)"/>')
P.append('<path d="M1000 400 V342" fill="none" stroke="#b45309" stroke-width="1.8" stroke-dasharray="6 4" marker-end="url(#fl)"/>')
P.append('<text x="938" y="392" font-size="10.5" fill="#b45309" font-style="italic" text-anchor="end">IA: «frenar» (solo baja)</text>')
PROCESO = (f'<svg viewBox="0 0 {PW} 610" xmlns="http://www.w3.org/2000/svg" font-family="Arial, Helvetica, sans-serif">'
           '<defs><marker id="fl" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto">'
           '<path d="M0 0 L10 5 L0 10 z" fill="#0f172a"/></marker></defs>' + "".join(P) + "</svg>")

page = open(sys.argv[2], encoding="utf-8").read().replace("{{ESQUEMA}}", ESQUEMA).replace("{{PROCESO}}", PROCESO).replace("{{PID}}", pid_svg())
open(OUT, "w", encoding="utf-8", newline="\n").write(page)
print("ok", len(page))

"""Dibuja el esquemático eléctrico de Silo Seguro (estilo clásico: líneas negras, símbolos, etiquetas de red)
en docs/circuito/esquematico.svg. Los pines salen de firmware/silo_seguro/silo_seguro.ino y de diagrama-completo.html
(06/12). Uso: python -I generar_esquematico.py (desde docs/circuito)."""
from pathlib import Path

W, H = 1400, 940
out = []
def add(s): out.append(s)

def wire(*pts):
    add('<polyline points="%s" class="w"/>' % " ".join("%g,%g" % p for p in pts))

def dot(x, y): add('<circle cx="%g" cy="%g" r="3.5" class="dot"/>' % (x, y))

def txt(x, y, s, cls="t", anchor="start"):
    add('<text x="%g" y="%g" class="%s" text-anchor="%s">%s</text>' % (x, y, cls, anchor, s))

def gnd(x, y):                       # tierra: el cable baja de (x, y)
    wire((x, y), (x, y + 12))
    add('<path d="M%g %gh24M%g %gh14M%g %gh6" class="w"/>' % (x - 12, y + 12, x - 7, y + 17, x - 3, y + 22))

def net(x, y, nombre, arriba=True):  # etiqueta de red (3V3, 5V): el cable sube o baja de (x, y)
    y2 = y - 14 if arriba else y + 14
    wire((x, y), (x, y2))
    add('<path d="M%g %gh16" class="w"/>' % (x - 8, y2))
    txt(x, y2 - 5 if arriba else y2 + 15, nombre, "net", "middle")

def res_h(x1, x2, y, valor, nombre=""):   # resistencia horizontal (rectángulo, como el plano de referencia)
    m = (x1 + x2) / 2
    wire((x1, y), (m - 22, y)); wire((m + 22, y), (x2, y))
    add('<rect x="%g" y="%g" width="44" height="14" class="c"/>' % (m - 22, y - 7))
    txt(m, y - 12, (nombre + " " if nombre else "") + valor, "v", "middle")

def res_v(x, y1, y2, valor, nombre=""):
    m = (y1 + y2) / 2
    wire((x, y1), (x, m - 22)); wire((x, m + 22), (x, y2))
    add('<rect x="%g" y="%g" width="14" height="44" class="c"/>' % (x - 7, m - 22))
    txt(x + 12, m - 2, nombre, "v"); txt(x + 12, m + 12, valor, "v")

def led_h(x1, x2, y, nombre, color):      # LED horizontal: ánodo a la izquierda
    m = (x1 + x2) / 2
    wire((x1, y), (m - 10, y)); wire((m + 10, y), (x2, y))
    add('<path d="M%g %gL%g %gL%g %gZ" class="c" fill="%s"/>' % (m - 10, y - 10, m - 10, y + 10, m + 10, y, color))
    add('<path d="M%g %gv20" class="w"/>' % (m + 10, y - 10))
    add('<path d="M%g %gl10 -10M%g %gl10 -10" class="w"/>' % (m - 2, y - 12, m + 6, y - 12))
    add('<path d="M%g %gl-5 1 4 4z M%g %gl-5 1 4 4z" fill="#111"/>' % (m + 8, y - 22, m + 16, y - 22))
    txt(m, y + 26, nombre, "v", "middle")

def diodo_v(x, y1, y2, nombre):           # diodo vertical: cátodo arriba
    m = (y1 + y2) / 2
    wire((x, y1), (x, m - 10)); wire((x, m + 10), (x, y2))
    add('<path d="M%g %gL%g %gL%g %gZ" class="c"/>' % (x - 10, m + 10, x + 10, m + 10, x, m - 10))
    add('<path d="M%g %gh20" class="w"/>' % (x - 10, m - 10))
    txt(x + 14, m + 4, nombre, "v")

def motor_v(x, y1, y2, nombre):
    m = (y1 + y2) / 2
    wire((x, y1), (x, m - 18)); wire((x, m + 18), (x, y2))
    add('<circle cx="%g" cy="%g" r="18" class="c"/>' % (x, m)); txt(x, m + 6, "M", "big", "middle")
    txt(x - 26, m + 4, nombre, "v", "end")

def bateria_v(x, y_mas, y_menos, nombre):  # fuente DC: + arriba
    m = (y_mas + y_menos) / 2
    wire((x, y_mas), (x, m - 6)); wire((x, m + 6), (x, y_menos))
    add('<path d="M%g %gh36M%g %gh18" class="w2"/>' % (x - 18, m - 6, x - 9, m + 6))
    txt(x + 14, m - 10, "+", "v")
    for i, parte in enumerate(nombre.split(" ", 1)): txt(x + 14, m + 10 + i * 14, parte, "v")

def llave_h(x1, x2, y, nombre):            # contacto normal abierto (fin de carrera)
    wire((x1, y), (x1 + 14, y)); wire((x2 - 14, y), (x2, y))
    add('<circle cx="%g" cy="%g" r="3" class="c"/><circle cx="%g" cy="%g" r="3" class="c"/>' % (x1 + 17, y, x2 - 17, y))
    add('<path d="M%g %gL%g %g" class="w"/>' % (x1 + 19, y - 1, x2 - 19, y - 16))
    txt((x1 + x2) / 2, y + 22, nombre, "v", "middle")

def caja(x, y, w, h, titulo, sub=""):
    add('<rect x="%g" y="%g" width="%g" height="%g" class="box"/>' % (x, y, w, h))
    txt(x + w / 2, y + h / 2 - (4 if sub else -4), titulo, "bt", "middle")
    if sub: txt(x + w / 2, y + h / 2 + 14, sub, "v", "middle")

# ── ESP32 ──
EX1, EX2, EY1, EY2 = 600, 820, 120, 740
add('<rect x="%d" y="%d" width="%d" height="%d" class="esp"/>' % (EX1, EY1, EX2 - EX1, EY2 - EY1))
txt((EX1 + EX2) / 2, 560, "ESP32", "esp1", "middle"); txt((EX1 + EX2) / 2, 582, "DevKit 30 pines", "v", "middle")
izq = [("3V3", 170), ("GND", 210), ("D4", 260), ("RX2 · D16", 380), ("TX2 · D17", 500), ("D13", 600), ("VIN · 5V", 680)]
der = [("D19", 170), ("D21", 250), ("D22", 330), ("D18", 410), ("D32 · SDA", 460), ("D33 · SCL", 500), ("D23", 640), ("GND", 700)]
for n, y in izq: wire((EX1, y), (EX1 - 30, y)); txt(EX1 + 8, y + 4, n, "pin")
for n, y in der: wire((EX2, y), (EX2 + 30, y)); txt(EX2 - 8, y + 4, n, "pin", "end")
net(EX1 - 30, 170, "3V3"); gnd(EX1 - 30, 210)
wire((EX1 - 30, 680), (EX1 - 50, 680)); net(EX1 - 50, 680, "5V", arriba=False)
gnd(EX2 + 30, 700)

# ── 3 DHT22 (izquierda) ──
for nombre, sub, y in [("DHT22 abajo", "el grano", 260), ("DHT22 arriba", "el grano", 380), ("DHT22 afuera", "el aire", 500)]:
    caja(300, y - 30, 130, 60, nombre, sub)
    wire((430, y), (EX1 - 30, y)); txt(440, y - 6, "datos", "v")
    net(340, y - 30, "3V3"); gnd(390, y + 30)

# ── servo de la compuerta ──
caja(300, 570, 130, 60, "Servo SG90", "compuerta")
wire((430, 600), (EX1 - 30, 600)); txt(440, 594, "señal", "v")
net(340, 570, "5V"); gnd(390, 630)

# ── LEDs y buzzer (derecha) ──
X0 = EX2 + 30
for pin_y, nombre, color in [(170, "LED verde", "#5ad08a"), (250, "LED rojo", "#ff6b6b")]:
    res_h(X0, X0 + 110, pin_y, "220 Ω"); led_h(X0 + 110, X0 + 170, pin_y, nombre, color)
    wire((X0 + 170, pin_y), (X0 + 190, pin_y)); gnd(X0 + 190, pin_y)
# buzzer activo
wire((X0, 330), (X0 + 120, 330))
add('<rect x="%d" y="318" width="34" height="24" rx="4" class="c"/>' % (X0 + 120))
add('<path d="M%d 318q8 -12 16 0" class="w"/>' % (X0 + 129))
txt(X0 + 137, 360, "Buzzer activo", "v", "middle")
wire((X0 + 154, 330), (X0 + 190, 330)); gnd(X0 + 190, 330)
# LED de la orden (D18)
res_h(X0, X0 + 110, 410, "220 Ω"); led_h(X0 + 110, X0 + 170, 410, "LED de la orden", "#ffc94d")
wire((X0 + 170, 410), (X0 + 190, 410)); gnd(X0 + 190, 410)

# ── pantalla LCD I2C ──
caja(X0 + 175, 448, 170, 90, "Pantalla LCD 16×2", "I2C")
wire((X0, 460), (X0 + 175, 460)); wire((X0, 500), (X0 + 175, 500))
txt(X0 + 170, 455, "SDA", "v", "end"); txt(X0 + 170, 495, "SCL", "v", "end")
net(X0 + 290, 448, "5V"); gnd(X0 + 315, 538)

# ── puerta: divisor a D23 ──
ND = (X0 + 80, 640)                     # nodo D23
wire((X0, 640), ND); dot(*ND)
res_v(ND[0], 640, 730, "10 kΩ", "R abajo"); gnd(ND[0], 730)
NN = (X0 + 270, 640)                    # nodo «12 V después de la puerta»
res_h(ND[0], NN[0], 640, "33 kΩ"); dot(*NN)
txt(ND[0] + 70, 660, "≈ 2,8 V con la tapa cerrada", "nota")

# ── ventilador de 12 V y fin de carrera (sin transistor) ──
XF, XD, XB = NN[0] + 70, NN[0] + 130, 1330
wire(NN, (XF, 640))
motor_v(XF, 640, 760, "Ventilador 12 V"); gnd(XF, 760)
wire((XF, 640), (XD, 640)); diodo_v(XD, 640, 760, "1N4007"); wire((XD, 760), (XF, 760))
dot(XF, 640); dot(XF, 760)
wire(NN, (NN[0], 580), (NN[0] + 40, 580))
llave_h(NN[0] + 40, NN[0] + 150, 580, "Fin de carrera (C · NO)")
wire((NN[0] + 150, 580), (XB, 580), (XB, 620))
bateria_v(XB, 620, 760, "Fuente 12 V")
gnd(XB, 760)

# ── título y notas ──
add('<rect x="20" y="805" width="1360" height="118" class="nb"/>')
txt(36, 833, "Silo Seguro · esquemático eléctrico · IEEE UPB 4.0 · dom 06/12/2026", "tit")
notas = [
    "GND común: el − de la fuente de 12 V, el GND del ESP32 y todas las tierras son el mismo cable. Los 12 V solo tocan el fin de carrera y el ventilador: a D23 llegan por la 33 kΩ, nunca directo.",
    "Sin TIP31C: la puerta corta el ventilador por cable (tapa abierta = contacto abierto = ventilador parado). La placa lee la puerta en D23: ≈ 2,8 V cerrada, 0 V abierta (cable suelto = «abierta», falla segura).",
    "LED de la orden: D18 en el firmware desde el 06/12 07:15 (antes D5); en la prueba de las 07:21 no prendió. Pull-up de 10 kΩ en los DHT22 solo si es el sensor suelto de 4 patas.",
    "Pines: firmware/silo_seguro/silo_seguro.ino · cable por cable: docs/circuito/diagrama-completo.html · armado: docs/circuito/armado-por-etapas.html (etapas 12, 13, 20 y 21).",
]
for i, n in enumerate(notas): txt(36, 855 + i * 16, n, "nota")

css = """<style>
.w{fill:none;stroke:#111;stroke-width:2;stroke-linejoin:round;stroke-linecap:round}
.w2{fill:none;stroke:#111;stroke-width:3}
.c{fill:#fff;stroke:#111;stroke-width:2}
.dot{fill:#111}
.box{fill:#fff;stroke:#111;stroke-width:2}
.esp{fill:#f4f7fb;stroke:#111;stroke-width:2.5}
.nb{fill:#fafafa;stroke:#999;stroke-width:1}
text{font-family:Arial,Helvetica,sans-serif;fill:#111}
.t{font-size:13px}.v{font-size:12px}.pin{font-size:13px;font-weight:700}.net{font-size:12px;font-weight:700}
.bt{font-size:14px;font-weight:700}.big{font-size:18px;font-weight:700}.esp1{font-size:30px;font-weight:800}
.tit{font-size:16px;font-weight:800}.nota{font-size:11.5px;fill:#333}
</style>"""
svg = ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 %d %d" width="%d" height="%d">' % (W, H, W, H)
       + '<rect width="100%" height="100%" fill="#fff"/>' + css + "".join(out) + "</svg>")
dest = Path(__file__).resolve().parent / "esquematico.svg"
dest.write_text(svg, encoding="utf-8")
print("esquematico.svg listo:", len(svg), "bytes")

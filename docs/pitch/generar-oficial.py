"""Construye el pitch oficial para proyectarlo sin conexión."""
import base64
import re
from pathlib import Path

BASE = Path(__file__).resolve().parent
template = (BASE / "oficial.plantilla.html").read_text(encoding="utf-8")
template = template.replace("@@DESIGN@@", (BASE / "proyeccion.css").read_text(encoding="utf-8"))
model = (BASE / "maqueta-3d.html").read_text(encoding="utf-8")
model = model.replace('<html lang="es">', '<html lang="es" class="deck">', 1)
model = model.replace('if(/[?&]deck=1(&|$)/.test(location.search))','')
if 'document.documentElement.classList.add("deck")' not in model:
    raise ValueError("Falta el modo presentación de la maqueta")
image = base64.b64encode((BASE / "modelo-silo.png").read_bytes()).decode()
html = template.replace("@@IMAGE@@", "data:image/png;base64," + image)
cover = base64.b64encode((BASE / "maqueta-portada.png").read_bytes()).decode()
html = html.replace("@@COVER@@", "data:image/png;base64," + cover)
for key, name in (("@@ACOPIO@@", "foto-acopio-soya.jpg"), ("@@PLACA@@", "foto-placa-puerta.jpg")):
    html = html.replace(key, "data:image/jpeg;base64," + base64.b64encode((BASE / name).read_bytes()).decode())
if "@@" in html.replace("@@MODEL@@", ""):
    raise ValueError("Quedó un marcador @@ sin reemplazar en la plantilla")
html = html.replace("@@MODEL@@", base64.b64encode(model.encode()).decode())
(BASE / "pitch-oficial.html").write_text(html, encoding="utf-8")
parts = re.findall(r'<section data-time="(\d+)" data-label="([^"]+)">.*?<aside hidden>(.*?)</aside></section>', template, re.S)
seconds = 0
script = ["# Silo Seguro · Pitch oficial animado", "Daniel · 3:00"]
def clock(n):
    return f"{n//60}:{n%60:02d}"
for duration, label, speech in parts:
    stop = seconds + int(duration)
    script += [f"## {clock(seconds)}–{clock(stop)} · {label}", speech]
    seconds = stop
if len(parts) != 7 or seconds != 180:
    raise ValueError("Verificá los siete bloques de la guía y los 180 segundos")
script += [
    "## Indicaciones para presentar",
    "Abrí el HTML, activá Pantalla completa y pulsá Iniciar 3:00 cuando Daniel empiece. Cada lámina se arma sola en el segundo en que Daniel nombra cada cosa: no hace falta hacer clic. Para ensayar una lámina suelta, usá las flechas: la lámina se arma igual, con su propio reloj. El botón Guion pausa la reproducción.",
    "Gancho: los rótulos Ventilador, Placa ESP32 y Pantalla aparecen en 0:03, 0:04 y 0:05, cuando Daniel los nombra.",
    "Solución (demo): Medir en 0:46 · Comparar con aire que humedece en 0:57 · aire que seca en 1:08 (el modelo se corta para ver el aire entrar) · puerta abierta en 1:19 · la foto real de la placa aparece en 1:24. La foto acredita lo que mostró la pantalla de la placa (PUERTA, 0 %). La parada física del motor y el corte independiente requieren una prueba aparte: no decirlos.",
    "Al llegar a 3:00 la reproducción se detiene sola en el pedido de piloto, con la frase «La placa decide en el silo. El operario ve por qué.» Queda proyectada durante las preguntas.",
    "## Qué es medido, simulado o propuesta",
    "**Medido:** el sensor de abajo (DHT22 físico) y el registro de la placa con la puerta abierta y la orden al ventilador en cero; la foto de la pantalla de la placa del 05/12 a las 14:41.",
    "**Simulado:** el aire de afuera (lo mandó la laptop en la prueba), el modelo 3D y las barras de agua de la lámina 3, que son ilustrativas y no llevan números.",
    "**Propuesta para el piloto:** gases, nivel, regla de incendio, perfiles por grano y desvío de secado. La comparación entre rondas guardadas sigue pendiente de prueba en el visor.",
    "## Respuestas de apoyo",
    "**¿Cómo comprobarían el ahorro?** Compararíamos las horas de ventilación con un temporizador durante el mismo periodo y seguiríamos la humedad del lote. Para estimar energía usaríamos la potencia del motor de planta.",
    "**¿Cuánto cuesta en un acopio?** El bajo costo es un objetivo de diseño. Faltan cotizar sondas, tablero de potencia e instalación para dar un precio de planta.",
    "**¿Qué papel tiene la IA?** La regla física decide si conviene ventilar. La visión local solo puede pedir freno. Probamos la orden en la placa y falta validar la detección dentro de la maqueta.",
    "**¿El motor se detiene de verdad al abrir la puerta?** Lo que acreditamos es la orden: la placa registró la puerta abierta y la orden al ventilador en cero, y la pantalla lo mostró. La parada física del motor y un corte independiente los vamos a verificar aparte.",
    "**¿Qué demuestran los rayos X?** La vista XR ubica las lecturas por altura en el gemelo. La animación proyectada ilustra esa función. Comparar rondas guardadas sigue pendiente de prueba en el visor.",
    "**¿Qué sigue después del piloto?** Lo que nos pidió el mentor queda como propuesta: gases, sensor de nivel, regla de incendio, perfiles por grano y usar la aireación para evitar parte del secado. Nada de eso está probado todavía.",
    "**¿Qué mide el 85 %?** La participación de Santa Cruz en la capacidad nacional de almacenamiento de granos con datos hasta 2021. El Ministerio de Desarrollo Productivo y Economía Plural lo reporta en la página 4 del Programa de almacenamiento de alimentos."
]
(BASE / "GUION-OFICIAL.md").write_text("\n\n".join(script)+"\n", encoding="utf-8")


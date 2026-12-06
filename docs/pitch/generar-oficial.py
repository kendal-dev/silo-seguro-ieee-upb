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
(BASE / "GUION-OFICIAL.md").write_text("\n\n".join(script)+"\n", encoding="utf-8")


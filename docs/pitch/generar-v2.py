"""Construye el pitch v2 (Silo Inteligente, 06/12) para proyectarlo sin conexión: pitch-v2.html y GUION-V2.md.
Mete adentro la maqueta 3D v3 (docs/maqueta/maqueta-3d-v3.html) y las fotos. Los clips de la lámina 3 NO van
adentro: se leen de video/ al lado del HTML (fuera de Git). Uso: python -I generar-v2.py"""
import base64, re
from pathlib import Path

BASE = Path(__file__).resolve().parent
tpl = (BASE / "v2.plantilla.html").read_text(encoding="utf-8")
modelo = (BASE / "../maqueta/maqueta-3d-v3.html").read_text(encoding="utf-8")
modelo = modelo.replace('<meta name="color-scheme" content="dark">', '', 1)
modelo = modelo.replace('<body>', '<body class="foto" style="background:transparent">', 1)
modelo = modelo.replace('.vp{position:relative;overflow:hidden;background:radial-gradient', '.vp{position:relative;overflow:hidden;background:none;--x:radial-gradient', 1)
modelo = modelo.replace('<div class="leyenda" id="leyenda"></div>', '<div class="leyenda" id="leyenda" style="display:none"></div>', 1)
# 06/12 08:55: en un recuadro de menos de 900 px la maqueta pasaba a «modo celular» (.vp 62vh) y el 3D quedaba cortado abajo
modelo = modelo.replace('</style></head>', 'body.foto .wrap{display:grid!important;height:100vh!important}body.foto .vp{height:100vh!important}</style></head>', 1)
def b64(p): return base64.b64encode((BASE / p).read_bytes()).decode()
portada = "maqueta-v3-portada.png" if (BASE / "maqueta-v3-portada.png").exists() else "maqueta-portada.png"
html = tpl.replace("@@COVER@@", "data:image/png;base64," + b64(portada))
html = html.replace("@@ACOPIO@@", "data:image/jpeg;base64," + b64("foto-acopio-soya.jpg"))
html = html.replace("@@PLACA@@", "data:image/jpeg;base64," + b64("foto-placa-puerta.jpg"))
html = html.replace("@@QR@@", "data:image/svg+xml;base64," + b64("qr-repo.svg"))  # QR al repo (06/12)
html = html.replace("@@CUADERNO@@", "data:image/jpeg;base64," + b64("foto-cuaderno-quest.jpg"))
# fotos del equipo: solo si están en equipo/ (fuera de Git: el repo es público). Si falta una, queda el ícono
for k in ("DENZEL", "JOSE_MIGUEL", "DANIEL", "ORLANDO"):
    f = BASE / "equipo" / (k.lower().replace("_", "-") + ".jpg")
    if f.exists():
        html = html.replace(f"@@FOTO_{k}@@", "data:image/jpeg;base64," + base64.b64encode(f.read_bytes()).decode())
    else:
        html = re.sub(r'<img class="foto" alt="" src="@@FOTO_' + k + r'@@">', "", html)
if "@@" in html.replace("@@MODEL@@", ""):
    raise ValueError("Quedó un marcador @@ sin reemplazar")
html = html.replace("@@MODEL@@", base64.b64encode(modelo.encode()).decode())
(BASE / "pitch-v2.html").write_text(html, encoding="utf-8")

partes = re.findall(r'<section id="s\d" data-time="(\d+)" data-label="([^"]+)"[^>]*>.*?<aside hidden>(.*?)</aside></section>', tpl, re.S)
seg, out = 0, ["# Silo Inteligente · Pitch v2 (dom 06/12)", "Daniel · 3:00 · después, la lámina 8 en bucle durante las preguntas"]
reloj = lambda n: f"{n//60}:{n%60:02d}"
for dur, nom, voz in partes:
    out += [f"## {reloj(seg)}–{reloj(seg+int(dur))} · {nom}", re.sub(r"</?b>", "**", voz)]
    seg += int(dur)
if seg != 180:
    raise ValueError(f"Los bloques suman {seg} s, no 180")
out += ["## Bucle (después de 3:00)", "La maqueta 3D pasa sola por los 3 ejes, 8 s cada caso: no ventila con aire húmedo · ventila con aire seco · la IA predice · puerta · persona. Botón «Bucle» o tecla b.",
        "## Cómo se presenta", "Abrí pitch-v2.html, Pantalla completa, «Iniciar 3:00». Al llegar a 3:00 pasa solo al bucle. Flechas para ensayar una lámina; «Guion» (tecla n) muestra lo que se dice.",
        "Lámina 3: si en video/ están los clips (C4-placa.mp4, C1-tablero.mp4, C8-quest.mp4, C7-ventila.mp4, C2-ia.mp4, C6-puerta.mp4, C9-persona.mp4), se ven los videos; si falta alguno, en su lugar corre la maqueta 3D con la animación y el cartel «gemelo digital 3D». Las duraciones se ajustan en DEMO (v2.plantilla.html).",
        "## Qué es medido, referencia, propuesta o simulado",
        "**Medido:** la placa decide cada 2 s · PUERTA 0 % (foto del 05/12, 14:41) · el freno por persona probado en la placa · Bs 362 de materiales de la maqueta.",
        "**Referencia con fuente:** 85 % y 381 silos (MDPyEP, datos a 2021) · 21 atrapados y 6 muertos (Purdue, EE. UU., 2025) · 20-60 % menos horas de ventilador con control automático (Clemson) · USD 10.000 + 200/año (GSI GrainVue, Farm Progress).",
        "**Estimado:** USD 16.700 de grano en riesgo por campaña en un silo de 5.000 t (supone que Bolivia pierde como Brasil).",
        "**Propuesta:** < USD 3.000 de instalación, USD 25/mes, 38 silos. **Simulado:** la maqueta 3D, los % de las animaciones.",
        "**Anoche (medido, `ahorro_serie.py --anoche`, 06/12 06:35):** 475 de 480 min con dato · la placa: 422 min BLOQUEADO, 1 min ventilando, 49 estable, 3 en MANUAL (a mano). Frase: «Anoche un temporizador a ciegas habría metido 6,08 h de aire más húmedo que el del grano. La regla lo bloqueó.» Los kWh son de un ventilador SUPUESTO: no decirlos. Ojo: desde las 03:58 «afuera» es el sensor de la sala, no el clima. La lámina 4 dice «6 h · de aire húmedo, medidas anoche».", "**Ventilador sin transistor (06:40):** no hay TIP31C: el ventilador lo corta la puerta por cable (etapa 20) y la orden de la placa se ve en un LED en D5 (etapa 21). Decir: «en la maqueta, la puerta corta el ventilador por cable; el control desde la placa lleva un transistor, y es lo próximo».",
        "**Potencia:** 🔧 06/12 06:15 (Daniel): **100 % fijo** al ventilar (`POT_MIN 100` en el firmware): el ventilador no arrancaba con menos. Ya no se dice «a qué potencia» ni «potencia justa». La potencia variable queda en el código (POT_MIN 50) para cuando haya un ventilador que la aguante. 🗄️ Decía: «Potencia 50-100 %: escrita y compilada… Si no anda, se dice «ventila al 80 %, no al 100 %»»."]
(BASE / "GUION-V2.md").write_text("\n\n".join(out) + "\n", encoding="utf-8")
print("pitch-v2.html y GUION-V2.md listos ·", portada)

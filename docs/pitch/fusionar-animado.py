"""Fusiona el motor de escenas original con el pitch breve ya exportado."""
import argparse
import json
import os
import re
import subprocess
from html import escape
from pathlib import Path

BASE = Path(__file__).resolve().parent
VERSION_ORIGINAL = "3e7d596"
parser = argparse.ArgumentParser()
parser.add_argument("--repo", type=Path, default=BASE.parent.parent)
args = parser.parse_args()
original = subprocess.check_output([
    os.environ.get("PITCH_GIT", "git"), "--git-dir=" + str(args.repo / ".git"),
    "show", VERSION_ORIGINAL + ":docs/pitch/index.html"
]).decode("utf-8")
breve = (BASE / "index.html").read_text(encoding="utf-8")
guion = (BASE / "GUION-3MIN.md").read_text(encoding="utf-8")
pages = re.findall(r"<section\b[^>]*>(.*?)</section>", breve, re.S)
speeches = re.findall(r"^## [^\n]+\n\n(.*?)\n\nFuente:", guion, re.M | re.S)
# El índice del motor controla las cámaras, el zoom y los pasos de la maqueta.
# Conservamos sus posiciones y cambiamos el contenido en cada escena.
if len(pages) != 8 or len(speeches) != 8:
    raise ValueError("Se esperaban ocho láminas y ocho tramos en la versión breve")
new_pages = {"e01": 3, "e03": 4, "xr": 5, "7b": 6}
def panel(title, intro, pairs):
    cards = "".join('<article style="--i:'+str(i)+'"><h3>'+escape(a)+'</h3><p>'+escape(b)+'</p></article>' for i,(a,b) in enumerate(pairs))
    return '<p class="kicker">'+escape(intro)+'</p><h2>'+escape(title)+'</h2><div class="test-track nuevos">'+cards+'</div>'

content = {
 "5b": panel("La regla decide cuándo ventilar", "Control local", [
 ("Medir", "Comparar el aire exterior con el aire entre los granos."),
 ("Decidir", "Revisar la humedad y el riesgo de condensación."),
 ("Explicar", "Mostrar la orden y su motivo en el tablero.")]),
 "cam": panel("La cámara puede pedir freno", "Seguridad", [
 ("Visión local", "La laptop analiza la imagen."),
 ("Prueba con la placa", "La placa recibió la orden de freno."),
 ("Pendiente", "Probar la detección con el muñeco dentro de la maqueta.")]),
 "e04": panel("¿Cuánta ventilación hace falta?", "Eficiencia · piloto", [
 ("Referencia", "Horas de ventilación por temporizador."),
 ("Registro", "Horas que pide la placa para el mismo periodo."),
 ("Resultado a medir", "Cambio de humedad del lote y consumo del ventilador.")]),
}
def update_section(match):
    tag, body = match.groups()
    key = re.search(r'data-n="([^"]+)"', tag)[1]
    if key in new_pages or key in content:
        tag = re.sub(r' data-pasos="\d+"', "", tag)
        body = ('<div class="fusion-svg">'+pages[new_pages[key]]+'</div>') if key in new_pages else content[key]
    elif key == "1":
        body = re.sub(r'(<p class="sub in d2">).*?(</p>)',r'\1¿Prenderías el ventilador si el aire de afuera puede humedecer la soya?\2',body)
    elif key == "2":
        body = re.sub(r'<div class="ronda">.*?</div>', '<div class="ronda"><h3>85 %</h3><p>de la capacidad de silos de Bolivia está en Santa Cruz.</p><strong>Fuente: MDPyEP / DGAPIEP</strong></div>',body,flags=re.S)
    elif key in ("3","4","5","6","7"):
        body = re.sub(r'(<p class="kicker[^"]*">)',r'\1Simulación · ',body,count=1)
        body = body.replace("Si la maqueta falla:", "Reproducir simulación:").replace("el ventilador se corta por cable","la orden al ventilador pasa a cero")
        if key == "7":
            body=re.sub(r'<div class="pilot-bar">.*?</div>', '<div class="pilot-bar"><h3>Del modelo a planta</h3><p>El piloto requiere sondas industriales, un tablero de potencia y pruebas con el operario.</p></div>',body,flags=re.S)
    elif key=="8":
        body=body.replace('Hoy vimos responder<br><span class="oro">a la maqueta.</span>', 'Buscamos un acopio<br><span class="oro">para el piloto.</span>').replace('Buscamos un responsable de planta para comparar nuestras decisiones con las de un operador durante cuatro semanas.','¿Quién nos presenta a un jefe de planta en Santa Cruz? Compararemos decisiones, horas de ventilación y humedad.')
    return tag+body+"</section>"

result = re.sub(r'(<section class="lam\b[^>]*>)(.*?)</section>',update_section,original,flags=re.S)
notes = [speeches[0],speeches[1],speeches[2],"Recorrer los estados de la simulación con flecha derecha. R reproduce la secuencia animada.",speeches[3],"Explicar las tres etapas de la regla.","Recorrer las capas del modelo. Los valores son ilustrativos.",speeches[3],speeches[4],"La orden de persona se probó con la placa. La detección en el balde queda pendiente.","El ahorro se medirá contra el temporizador.",speeches[5],"Estos cuatro estados corresponden al simulador.",speeches[6],speeches[7]]
result=re.sub(r'  notas:\{[^\n]*\},',lambda _: '  notas:'+json.dumps(dict(enumerate(notes,1)),ensure_ascii=False)+',',result,count=1)
result=re.sub(r'  tramos:\[[^\n]*\],','  tramos:[["Gancho",[1,2,3],0],["Demo",[4,5,6,7],0],["Control",[8],0],["Seguridad",[9,10],0],["Piloto",[11,12,13,14],0],["Cierre",[15],0]],',result,count=1)
style="""<style>.fusion-svg{position:absolute;inset:0 0 100px}.fusion-svg>svg{width:100%;height:100%}.lam.on .fusion-svg{animation:entrarFusion .45s ease-out both}.lam.on .fusion-svg text{animation:entrarFusion .65s ease-out both}.lam.on .fusion-svg text:nth-last-child(-n+2){animation-delay:.14s}.test-track.nuevos{grid-template-columns:repeat(3,1fr);margin-top:70px}.nuevos article{padding:40px}.nuevos h3{font-size:46px}.nuevos p{font-size:34px}.lam.on .nuevos article{animation:entrarFusion .55s ease-out both;animation-delay:calc(var(--i)*.12s)}@keyframes entrarFusion{from{opacity:0;transform:translateY(14px)}to{opacity:1;transform:translateY(0)}}@media(prefers-reduced-motion:reduce){.lam.on .nuevos article,.lam.on .fusion-svg,.lam.on .fusion-svg text{animation:none}}</style>"""
result=result.replace("</head>", style+"</head>",1)
(BASE / "silo-seguro-animado.html").write_text(result,encoding="utf-8")


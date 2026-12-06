# 06/12 11:38 · Graba los clips C1 y C2 del pitch sin tocar la pantalla: Chrome sin ventana (Playwright),
# una captura tras otra, y después ffmpeg las une (Playwright no traía su propio ffmpeg).
# Necesita el tablero en http://localhost:8795 y la IA en 8082. Uso: python -I herramientas/grabar_tablero.py <carpeta>
# (la carpeta necesita tabla.txt = salida de «python validar_prediccion.py --resumen»). Después, por clip:
# ffmpeg -f concat -safe 0 -i lista_c1.txt -vf fps=30,format=yuv420p -c:v libx264 -crf 20 -an C1-tablero.mp4
import sys, time, html, os
from playwright.sync_api import sync_playwright
S = sys.argv[1]
ZOOM = """(([sel,dur])=>{const r=document.querySelector(sel).getBoundingClientRect();const s=Math.min(1820/r.width,1000/r.height,2.4);
const cx=r.left+r.width/2,cy=r.top+r.height/2;document.documentElement.style.background=getComputedStyle(document.body).backgroundColor||'#0b1620';
const b=document.body;b.style.transformOrigin='0 0';b.style.transition='transform '+dur+'s cubic-bezier(.45,0,.25,1)';
b.style.transform='translate('+(960-cx*s)+'px,'+(540-cy*s)+'px) scale('+s+')';})"""
tabla = open(S + "/tabla.txt", encoding="utf-8").read().strip()
TERM = ("<html><body style='margin:0;background:#0c0c0c;color:#e6e6e6;font:44px Consolas,monospace;padding:0 70px;height:1080px;display:flex;flex-direction:column;justify-content:center;box-sizing:border-box'>"
        "<div style='color:#5fd7ff'>ia&gt; python validar_prediccion.py --resumen</div><pre style='font:inherit;line-height:1.45;margin-top:28px'>"
        + html.escape(tabla) + "</pre></body></html>")
N = {}

def filmar(pg, nombre, segs, acc=None):
    os.makedirs(S + "/f_" + nombre, exist_ok=True)
    lst = N.setdefault(nombre, [])
    if acc:
        acc()
    fin = time.monotonic() + segs
    while time.monotonic() < fin:
        f = S + "/f_%s/%04d.jpg" % (nombre, len(lst))
        pg.screenshot(path=f, type="jpeg", quality=88)
        lst.append((f, time.monotonic()))

def armar(nombre):
    lst = N[nombre]
    with open(S + "/lista_" + nombre + ".txt", "w") as out:
        for i, (f, t) in enumerate(lst):
            d = (lst[i + 1][1] - t) if i + 1 < len(lst) else 0.1
            out.write("file '%s'\nduration %.3f\n" % (f, d))
        out.write("file '%s'\n" % lst[-1][0])
    print(nombre, len(lst), "cuadros", round(lst[-1][1] - lst[0][1], 2), "s")

with sync_playwright() as p:
    b = p.chromium.launch(channel="chrome")
    pg = b.new_page(viewport={"width": 1920, "height": 1080})
    pg.goto("http://localhost:8795/tablero/tablero.html"); pg.wait_for_timeout(9000)
    filmar(pg, "c1", 2.0)
    filmar(pg, "c1", 4.6, lambda: pg.evaluate(ZOOM, ["#dcPq", 1.8]))
    armar("c1")
    pg.reload(); pg.wait_for_timeout(9000)
    pg.evaluate(ZOOM, ["#deci", 0.01]); pg.wait_for_timeout(500)
    filmar(pg, "c2", 3.8)
    pg.set_content(TERM)
    filmar(pg, "c2", 3.4)
    armar("c2")
    b.close()

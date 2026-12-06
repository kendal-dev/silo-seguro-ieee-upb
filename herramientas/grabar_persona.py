# 06/12 12:45 · Graba el clip C9 del pitch: el tablero cuando la cámara ve a una persona y la placa frena.
# La tarjeta «Cámara (IA)» del tablero escucha un servidor aparte (?vision=ws://127.0.0.1:8084) que dice «persona»,
# y a la placa se le manda la MISMA orden que manda vision_persona.py: {"cmd":"persona","on":1}. Solo frena (nunca
# prende); al terminar se suelta con {"cmd":"persona","on":0}. Necesita la placa en 8081, la IA en 8082 y el tablero
# en 8795. Uso: python -I herramientas/grabar_persona.py <carpeta>   → cuadros en <carpeta>/f_c9 y lista_c9.txt
import sys, os, json, time, threading
from playwright.sync_api import sync_playwright
from websockets.sync.server import serve
from websockets.sync.client import connect

S = sys.argv[1]
persona = {"si": False}

def manejar(ws):
    while True:
        ws.send(json.dumps({"persona": persona["si"], "hora": time.strftime("%H:%M:%S"), "modelo": "qwen2.5vl:3b"}))
        time.sleep(0.5)

srv = serve(manejar, "127.0.0.1", 8084)
threading.Thread(target=srv.serve_forever, daemon=True).start()

def placa(on):
    with connect("ws://127.0.0.1:8081", open_timeout=3) as c:
        c.send(json.dumps({"cmd": "persona", "on": 1 if on else 0}))
        time.sleep(0.3)

ZOOM = """(([sel,dur])=>{const r=document.querySelector(sel).getBoundingClientRect();const s=Math.min(1820/r.width,1000/r.height,2.4);
const cx=r.left+r.width/2,cy=r.top+r.height/2;document.documentElement.style.background=getComputedStyle(document.body).backgroundColor||'#0b1620';
const b=document.body;b.style.transformOrigin='0 0';b.style.transition='transform '+dur+'s cubic-bezier(.45,0,.25,1)';
b.style.transform='translate('+(960-cx*s)+'px,'+(540-cy*s)+'px) scale('+s+')';})"""
lst = []
os.makedirs(S + "/f_c9", exist_ok=True)
def filmar(pg, segs):
    fin = time.monotonic() + segs
    while time.monotonic() < fin:
        f = S + "/f_c9/%04d.jpg" % len(lst)
        pg.screenshot(path=f, type="jpeg", quality=88); lst.append((f, time.monotonic()))

try:
    with sync_playwright() as p:
        b = p.chromium.launch(channel="chrome")
        pg = b.new_page(viewport={"width": 1920, "height": 1080})
        pg.goto("http://localhost:8795/tablero/tablero.html?vision=ws://127.0.0.1:8084"); pg.wait_for_timeout(9000)
        filmar(pg, 2.0)
        persona["si"] = True; placa(True)
        filmar(pg, 3.6)
        pg.evaluate(ZOOM, ["#deci", 1.4]); filmar(pg, 3.0)
        print("estado de la tarjeta:", ascii(pg.inner_text("#dcCamVer")))
        b.close()
finally:
    placa(False)   # se suelta siempre, aunque algo falle
    persona["si"] = False
with open(S + "/lista_c9.txt", "w") as out:
    for i, (f, t) in enumerate(lst):
        d = (lst[i + 1][1] - t) if i + 1 < len(lst) else 0.1
        out.write("file '%s'\nduration %.3f\n" % (f, d))
    out.write("file '%s'\n" % lst[-1][0])
print(len(lst), "cuadros", round(lst[-1][1] - lst[0][1], 2), "s · la placa quedó suelta (persona 0)")

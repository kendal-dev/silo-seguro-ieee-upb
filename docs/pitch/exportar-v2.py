"""Exporta pitch-v2.pdf (las 8 láminas + el bucle, 1280 × 720) desde pitch-v2.html, y antes saca la foto de la
maqueta 3D v3 que el PDF usa en lugar del 3D en vivo (maqueta-v3-portada.png).
Requiere Playwright con Chrome. Uso: python -I exportar-v2.py   (arma de nuevo pitch-v2.html con la foto nueva)"""
import subprocess, sys
from pathlib import Path
from playwright.sync_api import sync_playwright

BASE = Path(__file__).resolve().parent
MAQ = (BASE / "../maqueta/maqueta-3d-v3.html").resolve()

with sync_playwright() as p:
    b = p.chromium.launch(channel="chrome", args=["--use-angle=swiftshader", "--enable-unsafe-swiftshader"])
    pg = b.new_page(viewport={"width": 1100, "height": 900})
    pg.goto(MAQ.as_uri() + "?vista=terminada&estado=ventila&foto=1&etiq=0")
    pg.add_style_tag(content="body,.vp{background:transparent!important}.leyenda{display:none!important}")
    pg.evaluate("window.postMessage({silo3:1,grid:false,quest:true,xray:false,cam:{p:[-14,40,88],t:[6,16,4]}},'*')")   # 06/12 13:55: la foto de la maqueta con el Meta Quest 3 al lado
    pg.wait_for_timeout(3500)
    pg.screenshot(path=str(BASE / "maqueta-v3-portada.png"), omit_background=True)
    b.close()
subprocess.run([sys.executable, "-I", str(BASE / "generar-v2.py")], check=True)
with sync_playwright() as p:
    b = p.chromium.launch(channel="chrome")
    pg = b.new_page(viewport={"width": 1280, "height": 720})
    pg.goto((BASE / "pitch-v2.html").as_uri() + "?todo=1")
    pg.wait_for_timeout(1500)
    pg.emulate_media(media="print")
    pg.pdf(path=str(BASE / "pitch-v2.pdf"), width="1280px", height="720px", print_background=True, prefer_css_page_size=True)
    b.close()
print("pitch-v2.pdf listo")

# 06/12 11:45 · Revisa la lámina 3 del pitch: saca una captura por paso y dice si cada paso muestra el video real
# o el gemelo 3D. Necesita el pitch en http://localhost:8794. Uso: python -I herramientas/revisar_lamina3.py <carpeta>
import sys, time
from playwright.sync_api import sync_playwright
S = sys.argv[1]
with sync_playwright() as p:
    b = p.chromium.launch(channel="chrome", args=["--autoplay-policy=no-user-gesture-required"])
    pg = b.new_page(viewport={"width": 1600, "height": 900})
    pg.goto("http://localhost:8794/pitch/pitch-v2.html#3")
    t0 = time.monotonic()
    for i, t in enumerate([0.8, 5, 11.5, 18, 25, 32.5, 38]):
        while time.monotonic() - t0 < t:
            pg.wait_for_timeout(100)
        pg.screenshot(path=S + "/l3_%d.png" % i)
        print(i, pg.inner_text("#kind"), pg.eval_on_selector("#vid", "v=>v.currentSrc.split('/').pop()+' '+v.classList.contains('on')"))
    b.close()

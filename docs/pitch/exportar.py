"""Exporta el deck (index.html) a PDF y PPTX, una imagen por lámina.

Uso (desde esta carpeta):
    python exportar.py
Necesita: playwright (con Chrome o Edge instalados), python-pptx y Pillow.
    pip install playwright python-pptx pillow

Salida, en esta misma carpeta:
    silo-seguro-pitch.pdf   una página por lámina, 16:9
    silo-seguro-pitch.pptx  una imagen por lámina + notas del orador
    _capturas/              las capturas PNG (se pueden borrar)

Agrega una lámina «VIDEO DE LA DEMO (1:00)» justo después de la lámina de la demo
(la 4, «Miren el ventilador»). En el PPTX esa lámina trae un marcador vacío
listo para insertar el video (ver LEEME-exportar.md).
"""
import json
import re
import sys
import time
from pathlib import Path

from PIL import Image
from playwright.sync_api import sync_playwright
from pptx import Presentation
from pptx.util import Emu

AQUI = Path(__file__).resolve().parent
DECK = AQUI / "index.html"
CAPT = AQUI / "_capturas"
PDF = AQUI / "silo-seguro-pitch.pdf"
PPTX = AQUI / "silo-seguro-pitch.pptx"
W, H = 1920, 1080
ESPERA = 4.5          # segundos por lámina: animaciones, contadores y el iframe 3D
VIDEO_DESPUES_DE = 4  # la lámina de la demo
# Recuadro del video, en píxeles de 1920x1080 (16:9)
BX, BY, BW, BH = 400, 250, 1120, 630

VIDEO_HTML = f"""<!doctype html><html><head><meta charset="utf-8"><style>
html,body{{margin:0;width:{W}px;height:{H}px;background:#06141D;color:#e8f1f5;
font-family:Inter,'Segoe UI',system-ui,sans-serif;overflow:hidden}}
h1{{position:absolute;left:0;right:0;top:70px;margin:0;text-align:center;font-size:84px;
font-weight:900;letter-spacing:1px}} h1 span{{color:#FFC94D}}
.box{{position:absolute;left:{BX}px;top:{BY}px;width:{BW - 8}px;height:{BH - 8}px;
border:4px dashed #4DE1FF;border-radius:14px;display:flex;align-items:center;justify-content:center}}
.box small{{font-size:30px;color:#9fb4bf}}
</style></head><body><h1>VIDEO DE LA DEMO <span>(1:00)</span></h1>
<div class="box"><small>acá va el video</small></div></body></html>"""

NOTA_VIDEO = ("VIDEO DE LA DEMO (1:00). Reemplazar el recuadro por el video "
              "(Insertar > Video, o el ícono del marcador). La organización lo pasa desde su compu.")


def leer_deck():
    s = DECK.read_text(encoding="utf-8")
    lams = []
    for tag in re.findall(r'<section class="lam(?: [^"]*)?"[^>]*>', s):
        n = re.search(r'data-n="([^"]+)"', tag).group(1)
        p = re.search(r'data-pasos="(\d+)"', tag)
        lams.append((n, p.group(1) if p else 0))
    m = re.search(r"notas:(\{.*?\}),\n", s)
    notas = json.loads(m.group(1)) if m else {}
    return [(n, int(p or 0)) for n, p in lams], notas


def capturar(lams):
    CAPT.mkdir(exist_ok=True)
    rutas = []
    with sync_playwright() as pw:
        nav = None
        for canal in ("chrome", "msedge"):
            try:
                nav = pw.chromium.launch(channel=canal, args=["--enable-unsafe-swiftshader", "--use-angle=swiftshader", "--ignore-gpu-blocklist"])
                break
            except Exception as e:  # noqa: BLE001
                print("sin", canal, e.__class__.__name__)
        if nav is None:
            nav = pw.chromium.launch()
        ctx = nav.new_context(viewport={"width": W, "height": H}, device_scale_factor=1)
        for i, (n, pasos) in enumerate(lams, start=1):
            pg = ctx.new_page()
            pg.goto(DECK.as_uri() + f"#{i}" + (f"-{pasos}" if pasos else ""))
            pg.wait_for_load_state("load")
            time.sleep(ESPERA)
            ruta = CAPT / f"lamina-{i:02d}.png"
            pg.screenshot(path=str(ruta))
            pg.close()
            print(f"lámina {i} (data-n={n}, paso final {pasos}) -> {ruta.name}")
            rutas.append(ruta)
        pg = ctx.new_page()
        pg.set_content(VIDEO_HTML)
        time.sleep(0.5)
        video = CAPT / "lamina-video.png"
        pg.screenshot(path=str(video))
        nav.close()
    return rutas, video


def armar_pdf(imgs):
    ims = [Image.open(p).convert("RGB") for p in imgs]
    ims[0].save(PDF, save_all=True, append_images=ims[1:], resolution=144, quality=92)


def armar_pptx(orden, notas):
    prs = Presentation()
    prs.slide_width, prs.slide_height = Emu(12192000), Emu(6858000)
    px = 12192000 // W
    for tipo, img, nota in orden:
        if tipo == "video":
            sl = prs.slides.add_slide(prs.slide_layouts[1])  # título + contenido
            sl.shapes._spTree.remove(sl.shapes.title._element)
            ph = sl.placeholders[1]
            ph.left, ph.top, ph.width, ph.height = Emu(BX * px), Emu(BY * px), Emu(BW * px), Emu(BH * px)
            pic = sl.shapes.add_picture(str(img), 0, 0, prs.slide_width, prs.slide_height)
            # la imagen de fondo va atrás del marcador para que el ícono de video quede clicable
            sl.shapes._spTree.remove(pic._element)
            sl.shapes._spTree.insert(2, pic._element)
        else:
            sl = prs.slides.add_slide(prs.slide_layouts[6])  # en blanco
            sl.shapes.add_picture(str(img), 0, 0, prs.slide_width, prs.slide_height)
        if nota:
            sl.notes_slide.notes_text_frame.text = nota
    prs.save(PPTX)


def main():
    sys.stdout.reconfigure(encoding="utf-8")
    lams, notas = leer_deck()
    if not lams:
        sys.exit("No encontré láminas en index.html")
    print(f"{len(lams)} láminas en el deck")
    rutas, video = capturar(lams)
    orden = []
    for i, r in enumerate(rutas, start=1):
        orden.append(("lam", r, notas.get(str(i), "")))
        if i == VIDEO_DESPUES_DE:
            orden.append(("video", video, NOTA_VIDEO))
    armar_pdf([o[1] for o in orden])
    armar_pptx(orden, notas)
    for f in (PDF, PPTX):
        print(f"{f.name}: {f.stat().st_size / 1e6:.2f} MB")


if __name__ == "__main__":
    main()

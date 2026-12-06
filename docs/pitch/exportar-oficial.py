"""Exporta pitch-oficial.pdf (siete láminas de 1280 × 720) desde pitch-oficial.html.

Requiere Playwright para Python con Chrome instalado: pip install playwright.
Corré primero generar-oficial.py. El PDF usa la versión estática de cada lámina:
todo lo que en el HTML aparece con el reloj queda visible.
"""
from pathlib import Path

from playwright.sync_api import sync_playwright

BASE = Path(__file__).resolve().parent


def main():
    with sync_playwright() as p:
        browser = p.chromium.launch(channel="chrome")
        page = browser.new_page(viewport={"width": 1280, "height": 720})
        page.goto((BASE / "pitch-oficial.html").as_uri())
        page.wait_for_timeout(1500)
        page.emulate_media(media="print")
        page.pdf(path=str(BASE / "pitch-oficial.pdf"), width="1280px", height="720px",
                 print_background=True, prefer_css_page_size=True)
        browser.close()


if __name__ == "__main__":
    main()

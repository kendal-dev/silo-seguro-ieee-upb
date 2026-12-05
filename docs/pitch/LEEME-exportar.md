# Exportar el pitch a PDF y PowerPoint

El domingo las láminas las pasa la organización desde su compu. Por eso el deck HTML
(`index.html`) también va como archivo.

## Qué hay

- `silo-seguro-pitch.pdf`: 15 páginas, 16:9. Una por lámina (14 del deck + la del video).
- `silo-seguro-pitch.pptx`: 15 láminas, 16:9. Cada una es una imagen a pantalla completa.
  Las notas del orador están en las notas de PowerPoint.
- La lámina 5 es nueva: **VIDEO DE LA DEMO (1:00)**. Va justo después de «Miren el ventilador».
  Tiene un recuadro vacío que dice «acá va el video».

Cada lámina se capturó en su último paso, a 1920x1080, con las animaciones terminadas.

- 🆕 sáb 05/12 ~13:15: cinco láminas nuevas después de «Por dentro»: **Eje 01 · Control**, **Eje 03 · Seguridad**,
  **Cámara con IA local**, **Eje 04 · Eficiencia** y **XR · ver adentro sin entrar** (deck 7-11, PDF 8-12).
  Cada una tiene a la derecha un recuadro punteado «⬜ FOTO»: se cambia por la foto o captura real.
  En PowerPoint: clic en la lámina, Insertar > Imágenes, y se pone encima del recuadro.
  En el HTML: reemplazar el `<div class="ej-hueco">…</div>` de esa lámina por `<img src="...">`.
  El eje 04 tiene ⬜ [N] h y ⬜ [N] kWh: se completan con el panel «Decisiones + Ahorro».

## Cómo se regeneran

Si cambia `index.html`, se corre de nuevo:

```
cd docs/pitch
pip install playwright python-pptx pillow
python exportar.py
```

Usa el Chrome o el Edge que ya están instalados. Tarda unos 2 minutos.
Las capturas quedan en `_capturas/` (se pueden borrar).

## Cómo meter el video en PowerPoint

1. Abrí `silo-seguro-pitch.pptx` y andá a la lámina 5.
2. Hacé clic en el ícono de video del recuadro (el marcador). Si no aparece:
   clic en el recuadro y **Insertar > Video > Este dispositivo**.
3. Elegí el video de la demo. Queda del tamaño del recuadro.
4. Con el video elegido: **Reproducción > Iniciar: Automáticamente**.
   Así arranca solo cuando la organización pasa a esa lámina.
5. Guardá. El video queda adentro del archivo: mandá solo el `.pptx`.

En el PDF el video no se puede meter. Si la organización usa el PDF, mandá el video aparte.

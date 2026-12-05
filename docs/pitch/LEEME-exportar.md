# Exportar el pitch a PDF y PowerPoint

El domingo las láminas las pasa la organización desde su compu. Por eso el deck HTML
(`index.html`) también va como archivo.

## Qué hay

- `silo-seguro-pitch.pdf`: 10 páginas, 16:9. Una por lámina.
- `silo-seguro-pitch.pptx`: 10 láminas, 16:9. Cada una es una imagen a pantalla completa.
  Las notas del orador están en las notas de PowerPoint.
- La lámina 5 es nueva: **VIDEO DE LA DEMO (1:00)**. Va justo después de «Miren el ventilador».
  Tiene un recuadro vacío que dice «acá va el video».

Cada lámina se capturó en su último paso, a 1920x1080, con las animaciones terminadas.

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

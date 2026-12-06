# Silo Seguro · Presentaciones

Abrí `versiones.html` para elegir. La primera opción es el pitch oficial animado. Los siete bloques duran 18, 28, 49, 28, 22, 17 y 18 segundos. El HTML lleva el modelo 3D incorporado y funciona al copiarlo solo. El PDF contiene las mismas siete láminas en formato estático.

Para modificar el pitch oficial, editá `oficial.plantilla.html` y ejecutá `python generar-oficial.py`. Se actualizan `pitch-oficial.html` y `GUION-OFICIAL.md`. Para regenerar el PDF, abrí el HTML en Chrome e imprimilo en PDF con gráficos de fondo, sin encabezados ni pies de página.

La segunda opción es el recorrido técnico extendido. Conservá juntos `silo-seguro-animado.html` y `maqueta-3d.html`. La siguiente sección documenta el material base para regenerar el recorrido extendido.
El PowerPoint contiene ocho láminas con texto editable y las notas de Daniel. El PDF se proyecta directamente. El HTML funciona sin conexión y avanza con las flechas, un clic o la barra espaciadora.

Para editar las láminas y el guion juntos, actualizá `generar-pitch.mjs` y ejecutá `python exportar.py` desde esta carpeta. Requiere Pillow, Node y `@oai/artifact-tool`. También se puede indicar el ejecutable con `PITCH_NODE` y la ruta absoluta del módulo con `ARTIFACT_TOOL_ENTRY`. Conservá `modelo-silo.png` junto al generador.

La demostración de puerta se apoya en la primera fila de `ia/datos/serie-2026-12-05.csv`. La imagen del silo es un modelo digital del equipo. La presentación funciona sin video. Para anunciar la parada física hace falta verificar el motor girando y el corte independiente. La comparación de rondas y el desvío de secado se presentan como pruebas futuras.


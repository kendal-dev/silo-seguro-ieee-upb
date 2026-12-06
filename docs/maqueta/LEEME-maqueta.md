# Maqueta (sáb 05/12 → dom 06/12)

## 🆕 La guía para armar: `maqueta-3d-v3.html` (dom 06/12)

La maqueta 3D por etapas, igual a la real según `docs/circuito/armado-por-etapas.html` (05/12, 23:59): ESP32, 3 DHT22
(abajo D4, arriba RX2, afuera TX2), ventilador 12 V con TIP31C, diodo y protoboard chica, cargador 12 V por jack DC,
servo = compuerta del aire (D13, 5 V de VIN), pantalla LCD (D32/D33), LED verde (D19), LED rojo (D21), buzzer de
alarma (D22), fin de carrera = la puerta (D23). **Sin perilla, sin LED RGB, sin buzzer pasivo, sin varilla.**
10 etapas con pasos para marcar, vistas «por etapas», «terminada» y «explosión por capas», 5 estados
(estable, se niega, ventila, puerta, persona) y modo lámina. Para las diapositivas:
`maqueta-3d-v3.html?vista=explosion&foto=1&etiq=0`. Fuente: `_fuente/maqueta-3d-v3.src.html`; se arma con
`python -I _fuente/armar.py`. 🗄️ `maqueta-3d-v2.html` se conserva (la v2 tenía perilla, RGB y batería de 9 V).
Las plantillas de abajo ya no se usan (Daniel, 06/12): la maqueta se arma con la v3.

## 🗄️ Plantillas para cortar (sáb 05/12)

Hechas con los materiales que trajo José Miguel: balde transparente 19 × 16 × 21 cm, malla mosquitero
30 × 30 cm, silicona, cúter, soya, muñequito, precintos y cinta doble faz, más cartón de una caja.

- **Todo junto:** `plantillas-maqueta.pdf` (7 hojas A4).
- **Una por hoja:** `hoja-1-instrucciones.pdf` … `hoja-7-soporte-lcd-caja-base.pdf`.
- **Imprimir al 100 %** («tamaño real», sin ajustar). En cada hoja hay una barra que tiene que medir 10 cm.
- La fuente es `plantillas.html`: si cambian las medidas del balde, se cambian arriba del script
  (`BOCA`, `FONDO`, `ALTO`, `PISO`…) y se vuelve a imprimir a PDF.

Medidas: falso fondo a 4 cm, entrada de aire Ø 3 cm con el centro a 2 cm, disco de cartón Ø 15,8 cm,
malla Ø 17,8 cm, tapa con 4 salidas Ø 1 cm. Salen del diseño de `docs/pitch/maqueta-3d.html`, ajustado
(el falso fondo pasó de 3 a 4 cm para que la entrada de aire no toque la esquina del fondo).

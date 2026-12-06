# Clips del video del pitch

Los videos de esta carpeta **no entran a Git** (pesan); este índice sí. Graba y edita Daniel.
Plan completo: [`../PLAN-LAMINAS-2330.md`](../PLAN-LAMINAS-2330.md), etapa 1.

**Nombres exactos (los busca `pitch-v2.html`):** `C1-tablero.mp4` · `C2-ia.mp4` · `C4-placa.mp4` · `C6-puerta.mp4` · `C7-ventila.mp4` · `C8-quest.mp4` · `C9-persona.mp4`. C3 y C5 son para editar aparte. Si un clip falta, el pitch muestra la maqueta 3D en su lugar. Mudos: hablás encima. Anotar abajo la duración real de cada uno:
la lámina 3 se ajusta a lo que duren.

🔴 Hasta las 06:00 no tocar los sensores, la puerta ni la placa (la noche se está midiendo).

| Clip | Qué se ve | Cuándo | Archivo | Dura |
|---|---|---|---|---|
| C1 | Tablero web en vivo con el «¿Por qué?» (grabar pantalla) | Ya | | |
| C2 | La IA por detrás: `servidor_ia.py` y la predicción de 6 h | Ya | | |
| C3 | Daniel poniéndose el Quest, sin cara | Ya | | |
| C4 | Primer plano de la LCD y la ESP32 | Ya | | |
| C5 | Echar la soya al balde y cerrar la tapa | Después de las 06:00 | | |
| C6 | Puerta abierta: servo, «PUERTA 0 %», LED rojo, buzzer, ventilador parado | Después de las 06:00 | | |
| C7 | Puerta cerrada: LED verde, compuerta, ventilador girando | Después de las 06:00 | | |
| C8 | Vista del Quest: rayos X + 3 valores (grabación interna del visor) | Después del Ctrl+Alt+4 | | |
| C9 | Muñequito en el balde, la cámara lo detecta y frena (8083 prendida) | Después de las 06:00 | | |

## 🗄️ Plan de grabación (06/12, 02:00) · reemplazado por el de las 03:50 (abajo)

**Reglas para todos:** celular horizontal, 1080p o 4K a 30 fps, mudo (hablás encima en vivo) · **sin caras** · luz
blanca de frente, sin contraluz de la ventana · fondo ordenado (sacar botellas y cables sueltos del cuadro) · grabar
cada toma **3 veces** y quedarse con la mejor · dejar 1 s quieto al principio y al final para cortar.
**Duración final** de cada clip = la que pide la lámina 3 (columna «Dura»). Si sale distinta, se ajusta `DEMO`.

### Ya (no tocan la placa)

| Clip · archivo | Dura | Encuadre | Acción |
|---|---|---|---|
| **C4** · `C4-placa.mp4` | 6 s | Primer plano de la LCD con la ESP32 detrás, a 25 cm, un poco desde arriba | Quieto: que se vean cambiar los % de «Ab» y «Af». Un paneo lento de la LCD a la ESP32 |
| **C1** · `C1-tablero.mp4` | 6 s | Pantalla de la laptop (Win+Alt+R), tablero a pantalla completa | Mostrar los 3 valores y el «¿Por qué?». Pasar el mouse sobre el motivo |
| **C2** · `C2-ia.mp4` | 7 s | Pantalla: el tablero con la predicción de 6 h; corte de 2 s a la ventana de `servidor_ia.py` corriendo | Que se vea la curva de la predicción y el texto de la IA |
| **C3** · (para editar) | 3 s | Desde atrás o del cuello para abajo: las manos levantando el Quest | Ponérselo. Va pegado antes del C8 |

### Con la maqueta armada, después de las 06:00 y del Ctrl+Alt+4

| Clip · archivo | Dura | Encuadre | Acción |
|---|---|---|---|
| **C8** · `C8-quest.mp4` | 7 s | **Grabación interna del Quest** (botón de Meta → Cámara → Grabar video) | Mirar el silo: rayos X, las capas y los 3 valores. Mover la cabeza despacio alrededor del gemelo |
| **C7** · `C7-ventila.mp4` | 8 s | La maqueta de costado (del lado del ventilador), a 40 cm, que entren el ventilador, el balde y el LED verde | Dar aire seco afuera (o el modo simulado del tablero): se abre la compuerta y gira el ventilador. Si se ve el % de potencia en la LCD, mejor |
| **C6** · `C6-puerta.mp4` | 8 s | De frente: la tapa, la LCD y el LED rojo en el mismo cuadro | Con el ventilador andando, levantar la tapa: «PUERTA 0%», LED rojo, pitido, se para |
| **C9** · `C9-persona.mp4` | 8 s | De arriba hacia el balde abierto, con la cámara de la visión apuntando adentro | Poner el muñequito sobre la soya: «PERSONA», frena. Necesita la cámara (8083) prendida |
| **C5** · (para editar) | 3 s | Plano cerrado de la mano echando soya al balde | Para un video de respaldo; no entra en la lámina 3 |

**Orden recomendado para grabar después de las 06:00** (menos vueltas): C7 → C6 → C9 → C8.
Al terminar, copiar los archivos a esta carpeta con esos nombres exactos y avisar: se ajustan los tiempos y
se rearman el HTML y el PDF.

## 🎬 Plan de grabación v2 (06/12, 03:50) · el que vale

Cambia después de la auditoría y de lo medido esta noche: **el visor ya conecta** (por la WiFi de la placa) y se
maneja **con las manos**; **el QR no prende** en el visor; **con este clima la placa no ventila sola** (toda la noche
«bloqueado»), así que para mostrar el ventilador se usa el **modo manual del tablero, dicho en voz alta**; la
**cámara no está validada** (contesta «persona» siempre): el C9 no se graba, va la animación 3D.

**Qué tiene que quedar demostrado:** (1) la placa mide y decide sola · (2) por qué decide se ve en pantalla ·
(3) el ventilador gira de verdad · (4) **la puerta lo frena** · (5) el visor muestra el silo por dentro · (6) la IA corre.

**Reglas:** horizontal · sin caras · luz de frente · 3 tomas por clip · 1 s quieto al principio y al final · mudos.

| Orden | Clip · archivo | Dura | Cuándo | Encuadre | Lo que hacés (la interacción) | Demuestra |
|---|---|---|---|---|---|---|
| 1 | **C4** · `C4-placa.mp4` | 6 s | Ya | Primer plano de la pantalla LCD con la ESP32 atrás | Nada: dejar que cambien los % de «Ab» y «Af». Paneo lento de la pantalla a la placa | (1) |
| 2 | **C1** · `C1-tablero.mp4` | 6 s | Ya | Grabar pantalla (Win+Alt+R), tablero a pantalla completa | Mostrar «BLOQUEADO» y su «¿Por qué?» (afuera trae más agua). Es **real**: así estuvo toda la noche | (1)(2) |
| 3 | **C2** · `C2-ia.mp4` | 7 s | Ya | Grabar pantalla | 4 s: la predicción de 6 h en el tablero · 3 s: la terminal con `python validar_prediccion.py --resumen` desde `ia\` (🔧 06/12 05:45: tabla de 3 filas, recta · promedio 3 h · persistencia; la versión larga era una pared de «no le gana»). 🔴 Antes de grabar, reiniciar el 8082 (corre desde el 05/12 21:25, sin la predicción nueva) | (6) |
| 4 | **C3** · (editar) | 3 s | Ya | De espaldas o del cuello para abajo | Ponerte el Quest | — |
| 5 | **C8** · `C8-quest.mp4` | 7 s | Ya, con el visor puesto | **Grabación interna del Quest** (botón de Meta → Cámara → Grabar) | Pellizco con las dos manos 1,5 s → índice derecho en la mesa, pegado al balde → pellizco izquierdo: el gemelo queda sobre el balde. Mirar alrededor: capas, valores y consola con los datos de la placa | (5) |
| 6 | **C7** · `C7-ventila.mp4` | 8 s | Desde las 06:00, con el ventilador a 12 V | Maqueta de costado, del lado del ventilador: entran el ventilador, el balde y la pantalla | En el tablero: deslizador al 100 % → botón **Manual**. La pantalla dice «MANUAL 100%» y el ventilador gira. En el pitch se dice «en modo manual» | (3) |
| 7 | **C6** · `C6-puerta.mp4` | 8 s | Enseguida después del C7, con el ventilador girando | **De frente**: la tapa, la pantalla y el LED rojo en el mismo cuadro | Con el ventilador girando, **levantar la tapa**: «PUERTA 0%», LED rojo, pitido y **el ventilador se para**. Bajar la tapa. ⭐ **El clip más importante**: es la prueba que la auditoría dice que falta | (4) |
| — | ~~C9~~ | — | No | — | No se graba: la cámara no está validada. En la lámina 3 va la animación 3D | — |

**Si el ventilador no gira con 12 V:** se graba igual el C6 con el LED y la pantalla (la orden baja a 0 y el pitido),
y en el pitch se dice «la orden al ventilador baja a cero», no «se para».

**Después de grabar:** copiar los archivos acá con esos nombres y avisar. Se ajustan los tiempos de la lámina 3
(`DEMO` en `v2.plantilla.html`) a lo que dure cada uno y se rearman el HTML y el PDF.

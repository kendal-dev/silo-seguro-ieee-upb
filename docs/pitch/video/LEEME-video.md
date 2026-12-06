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

## 🎬 Plan de grabación (06/12, 02:00)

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
Al terminar, copiar los archivos a esta carpeta con esos nombres exactos y avisar: Claude ajusta los tiempos y
rearma el HTML y el PDF.

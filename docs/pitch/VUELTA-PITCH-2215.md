# Vuelta del pitch · sáb 05/12 · 22:15 · IEEE UPB 4.0

Entrada para el chat nuevo que sigue el **pitch oficial de 3:00**. Reemplaza, para `docs/pitch/`, a lo que decía
[`../VUELTA-2100.md`](../VUELTA-2100.md) §5 punto 10 («lo trabajó otro chat, sin revisar»): ya está revisado.

**Plazos:** código congelado el **domingo 06/12 a las 12:00** · Demo Day **domingo 14:00** · pitch 3:00 + 2:00 de preguntas.
Habla solo Daniel. Guía oficial: `C:\Users\kevin\Downloads\Guía de Estructura Elevator Pitch (3 Min) - Hackathon STEM .pdf`
(7 bloques: gancho 15-20 s · problema 25-35 · solución 45-55 · beneficios 25-35 · diferenciación 20-25 · equipo 15-20 · cierre 15-20).

## 1. Lo que quedó hecho a las 22:15 (versión 1 de la fusión)

| Archivo | Qué es |
|---|---|
| `oficial.plantilla.html` | La fuente de las 7 láminas, con el guion en cada `<aside hidden>` |
| `proyeccion.css` | El diseño: azul profundo, cian y dorado. Una sección por lámina |
| `generar-oficial.py` | Arma `pitch-oficial.html` sin internet (incorpora la maqueta 3D y las fotos) y escribe `GUION-OFICIAL.md` |
| `exportar-oficial.py` | 🆕 Exporta `pitch-oficial.pdf` (7 páginas de 1280×720) con Playwright + Chrome |
| `foto-acopio-soya.jpg` | Foto del acopio (Yenia Rivarola, dominio público), sacada del recorrido extendido |
| `foto-placa-puerta.jpg` | Recorte de la foto REAL de la placa, 05/12 14:41: la pantalla dice **PUERTA 0 % · Ab 64 % Af 77 %** |
| `_material/` | 🆕 Capturas para la versión 2 (ver §4). No entran al HTML todavía |

Cómo se regenera: `python generar-oficial.py` y después `python exportar-oficial.py` (desde `docs/pitch/`).

Probado en la v1: sin red no hace pedidos ni da errores · con flechas cada lámina corre con su propio reloj · a los
180 s se detiene en la lámina 7 («Repetir 3:00») · se lee bien a 1920×1080 y 1280×720 · el PDF salió con 7 páginas.
**Nada está commiteado** (los cambios de `docs/pitch/` están en el árbol de trabajo).

Copia de antes de esta tanda: no hay en el repo; los originales de la tarde están en el commit `cf64fb1`.

## 2. 🔴 El pedido de Daniel a las 22:10 (versión 2): lo que hay que hacer

Dicho por Daniel, lámina por lámina:

0. **Menos animaciones de carga.** Al aparecer las cosas de a una, la lámina parece vacía. → Todo visible desde el
   segundo 0; lo que Daniel nombra se **resalta** (borde dorado), no aparece. Solo aparecen de golpe la foto o el
   video real en la lámina 3 (en el segundo en que lo dice).
1. **Imágenes del proyecto real** donde se pueda, o un diseño más sencillo.
2. **Gancho:** hoy solo habla de ventilación. Tiene que nombrar también **IA, XR y la toma de decisiones**.
3. **Problema:** le gusta, y **le encanta el de anotar a mano** (la planilla «Ronda del operario»): se queda.
   - **No decir el año** del 85 %: solo el dato. (El año queda en la nota de la fuente, chiquito: el dato es de 2021.)
   - Englobar **UN** problema que justifique ESP32 + IA + XR + gemelo digital, no diez problemas.
4. **Solución:** presentar ESP32 + IA + XR + **gemelo digital**. Pregunta si se puede poner un **video demo** de la
   maqueta funcionando.
5. **Beneficios:** qué gana el operario **y también el silo** (el grano). Con imágenes que atraigan y representen el proyecto.
6. **Diferenciación:** meter la **IA** (hoy hay ESP32, tablero y XR).
7. **Equipo:** los 4 **igual de largos**; acortar lo de Daniel y Orlando. **Íconos chiquitos de las tecnologías** de cada uno.
8. **Cierre:** **no terminar con «¿Quién nos presenta a un jefe de planta?»** sino con otra frase. El pedido sigue, más chico.
9. **Lámina 8 nueva** (después de los 3:00, para las preguntas): **la maqueta funcionando por partes**.

## 3. El diseño ya pensado para la v2 (falta escribirlo)

**Tiempos nuevos (suman 180, todos dentro de la guía):** 17 · 32 · 48 · 27 · 21 · 17 · 18.

**Lámina 1 · Gancho (17 s).** Pantalla: «Silo Seguro» · «¿Qué le pasa al grano cuando nadie lo mira?» (es la frase de
su propia página, sale en la foto de las 13:57) · una línea: silo inteligente para decidir cuándo ventilar y ver el
grano por dentro · chips: ESP32 · IA · Realidad mixta · Gemelo digital. Maqueta 3D con rótulos (ya está).
Guion (38 palabras): *«¿Qué le pasa al grano cuando nadie lo mira? Silo Seguro es un silo inteligente: el ESP32
decide cuándo ventilar, la IA puede avisar o pedir freno, y con realidad mixta el operario ve el silo por dentro.»*

**Lámina 2 · Problema (32 s).** Título: «El operario decide en rondas, sin ver adentro». Planilla a mano (se queda) +
foto del acopio con el 85 % sin año + tres tarjetas chicas que preparan la solución:
el aire cambia (→ ESP32) · adentro no se ve un punto caliente (→ IA + XR) · entrar a revisar es riesgoso (→ cámara + XR).
Guion (77 palabras): *«Un mentor de silos de soya nos contó cómo trabajan: el operario decide en rondas, y entre ronda
y ronda no ve lo que pasa. El aire de afuera cambia, y ventilar a destiempo puede mojar el grano y gastar energía.
Adentro, un punto caliente puede crecer sin que nadie lo note. Y entrar a revisar es riesgoso. Esto importa: Santa
Cruz concentra el ochenta y cinco por ciento de la capacidad de almacenamiento de granos del país.»*

**Lámina 3 · Solución (48 s).** Izquierda: la demo (maqueta 3D sincronizada, o el video si existe). Derecha: 4 piezas
que se resaltan al nombrarlas: ESP32 decide (mide → compara → actúa) · IA avisa y solo puede frenar · gemelo digital
y tablero con el motivo · Quest 3 con rayos X por capas. Fases del modelo: mide 0 s · aire que moja 6 s · aire que
seca 13 s · puerta 19 s · foto/video real 22 s.
Guion (100 palabras): *«Primero, el ESP32 mide el aire de adentro y el de afuera, y compara cuánta agua trae cada
uno. Si el aire de afuera puede mojar el grano, espera; si ayuda a secarlo, ventila. Y si se abre la puerta, la orden
baja a cero: esta es la pantalla de nuestra placa real. Segundo, la IA vigila la tendencia: avisa si un punto se
calienta antes del límite, y la cámara solo puede pedir freno. Tercero, el gemelo digital muestra en el tablero cada
decisión y su motivo. Y cuarto, con el Quest 3 el operario ve el silo en rayos X, capa por capa.»*

**Lámina 4 · Beneficios (27 s).** Dos columnas: **el operario** (entiende cada decisión → captura del tablero · revisa
por capas sin entrar → modelo XR / foto del Quest) y **el silo** (ventila solo cuando el aire seca · aviso temprano de
punto caliente). Sin números de ahorro: no hay medidos.

**Lámina 5 · Diferenciación (21 s).** Cuatro puntos: decisión local en el ESP32 · IA que solo avisa o pide freno ·
gemelo digital que explica cada decisión · inspección por capas en XR. Guion (48 palabras): *«AGI, OPI y AgroLog ya
ofrecen aireación controlada. Nosotros juntamos cuatro cosas: decisión local en el ESP32, una IA que solo avisa o pide
freno, el gemelo digital que explica cada decisión y la inspección por capas en XR. El costo y el ahorro los medirá el
piloto.»*

**Lámina 6 · Equipo (17 s).** Una línea por persona, igual de larga, con chips de tecnologías:
Daniel: IA, realidad mixta e integración · Unity · Quest 3 · Python · Qwen local ·
Denzel: electrónica y firmware · ESP32 · C++ (Arduino) · DHT22 ·
José Miguel: backend y dashboard · WebSocket · JavaScript · tablero web ·
Orlando: investigación, datos y QA · pruebas · validación · mentor de soya.
Guion: *«Somos cuatro. Yo, Daniel: IA y realidad mixta. Denzel: electrónica y firmware. José Miguel: backend y
dashboard. Orlando: investigación, datos y pruebas. Juntos cubrimos del sensor al visor.»*
⬜ Confirmar con Daniel los chips de José Miguel y Orlando (la tecnología exacta del backend no está confirmada).

**Lámina 7 · Cierre (18 s).** Camino de tres pasos (ya está: Hoy prototipo integrado ✓ → Acopio piloto en Santa Cruz →
en campo medimos placa vs. operario) · el pedido en chico: «¿Quién nos presenta a un jefe de planta?» · y la frase
GRANDE del final: **«La placa decide en el silo. El operario ve por qué.»** (es la que pidió dejar fija en las
preguntas). Alternativa que conecta con el gancho, si la prefiere: *«Con Silo Seguro, el grano nunca queda sin mirar.»*
⬜ Que Daniel elija.

**Lámina 8 · Anexo (fuera de los 3:00).** «La maqueta, pieza por pieza»: la maqueta 3D grande (tiene modo
explosionada y estados por `postMessage`: `{silo:1, estado, corte, explosion, giro}`, estados `estable · ventilando ·
bloqueado · puerta · manual · sonda`) y la lista de piezas que avanza sola cada ~5 s o con clic: tres DHT22 · ESP32 y
pantalla · ventilador 12 V con TIP31C · puerta y compuerta (servo) · tablero, gemelo y Quest. Se llega con → desde la
lámina 7; el reloj de 3:00 no la cuenta (en la plantilla: sección sin `data-time`, y `go()` acepta el índice 7).
`generar-oficial.py` hoy exige exactamente 7 bloques con `data-time` que sumen 180: la 8 no debe llevar `data-time`.

**Video demo (opinión dada a Daniel):** sí conviene, si se graba **antes de las 12:00 del domingo**: 10-15 s, celular
horizontal, que se vean el ventilador girando, la pantalla y la mano abriendo la puerta. Si además se ve **el motor
detenerse al abrir**, eso acredita la parada física, que hoy no se puede decir. Hacer que el generador incorpore
`demo-maqueta.mp4` si existe en `docs/pitch/` (si no, queda la foto real) y usarlo en la lámina 3 (segundo 22) y en
la lámina 8.

## 4. Material real ya guardado en `_material/`

| Archivo | Qué muestra | Ojo |
|---|---|---|
| `tablero-demo-bloqueado.png` | El tablero real: «NO VENTILA · el aire de afuera mojaría el grano», 3 chequeos, sensores, decisiones | Modo `?demo=bloqueado`, dice DEMO. **Recortar sin el panel AHORRO** (7 h, 0,21 kWh son de ejemplo) |
| `tablero-demo-ventilando.png` | El mismo, ventilando | Igual |
| `gemelo-demo.png` | El gemelo digital 3D con lecturas y «La IA recomienda» | Dice «DEMO · simulación, no es la placa» |
| `modelo-digital-xr.png` | Silo con grano en 3D (del recorrido extendido, rotulado «Modelo digital») | Origen exacto no confirmado: rotular «modelo digital», no «captura del visor» |
| `foto-quest-cuaderno-1357.jpg` | Foto real: Quest 3, el cuaderno con el diagrama a mano, la laptop | Original de Descargas |
| `foto-placa-lcd-1441.jpg` | Foto real completa de la placa con la pantalla en PUERTA 0 % | Original de Descargas |

Capturas así se repiten: `tablero/tablero.html?demo=bloqueado|ventilando|puerta` y `tablero/gemelo.html?demo=1&extras=1`
(no se conectan a nada). **No levantar servidores en 8081/8082** para capturas: chocan con el puente de la placa.
En Descargas hay 36 fotos del 05/12; **no hay ninguna de la maqueta física armada** (balde con grano) ni video.

## 5. Precisión: lo que no se puede decir

- **XR:** según `BITACORA.md`, todo lo del Quest está «✅ compila · ⬜ sin ver en el visor». Si a las 12:00 no se vio
  en el visor, rotularlo como prototipo en Unity, no como funcionando.
- **IA:** la regla física decide; la IA solo avisa o pide freno. El punto caliente es real (29 alertas de 15:49 a
  15:54 con la puerta abierta, ya pausado). La detección de personas dentro de la maqueta sigue sin validar.
- **Puerta:** se acredita la orden en cero (registro + pantalla). La parada física del motor y el corte independiente, no.
- **Medido:** sensor de abajo. **Simulado:** aire de afuera (lo mandó la laptop) y el modelo 3D.
- **Propuesta para el piloto:** gases, nivel, regla de incendio, perfiles por grano, desvío de secado.
- **Sin números de ahorro ni de costo:** no hay medidos.

## 6. Pendientes fuera del pitch oficial

1. ⬜ `silo-seguro-animado.html` (recorrido extendido) dice **«Luis Miguel»** en la portada: es José Miguel.
2. ⬜ La lámina de arquitectura del recorrido dice que la puerta **«corta los 12 V del motor»**: no está probado.
   Las dos se arreglan en `fusionar-animado.py`. Daniel todavía no respondió si se corrigen.
3. ⬜ Commit de `docs/pitch/` cuando Daniel lo pida.

## 7. Prompt para el chat nuevo

```
Seguí el pitch oficial de Silo Seguro (IEEE UPB 4.0, Demo Day domingo 14:00, código congelado a las 12:00).
Leé primero C:\Users\kevin\silo-seguro-ieee-upb\docs\pitch\VUELTA-PITCH-2215.md: §2 es lo que pedí lámina por
lámina, §3 es el diseño ya pensado con el guion nuevo, §4 el material real ya guardado y §5 lo que no se puede decir.
Hacé la versión 2 en oficial.plantilla.html y proyeccion.css, regenerá con generar-oficial.py y exportar-oficial.py,
probá sin internet y mostrame las 8 láminas. Escribime en español, directo.
```

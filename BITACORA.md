# Bitácora del evento

Un renglón por paso que funciona o que falla, con la hora real. Se escribe en el momento, no al final.

| Día | Hora | Quién | Qué | Resultado |
|---|---|---|---|---|
| sáb 05/12 | 08:24 | Daniel | Repo creado: README, declaración y bitácora | ✅ |
| sáb 05/12 | 08:27 | Daniel | Subido el ensayo previo en 4 commits `[previo declarado]` | ✅ |
| sáb 05/12 | 08:29 | Daniel | Subidos el deck y las guías del circuito (2 commits `[previo declarado]` más) | ✅ |
| sáb 05/12 | 08:35 | Daniel | Organización: tema libre, eje lo elige el equipo, pitch 3:00 + 2:00, el domingo solo diapositivas (las presentan ellos) | anotado |
| sáb 05/12 | 09:14 | Daniel + Claude | Quest: cartel por sensor a su altura real (°C, %, flecha) | ✅ compila · ⬜ sin ver en el visor |
| sáb 05/12 | 09:20 | Daniel + Claude | IA: serie en CSV, Magnus con test, horas que secan por clima, punto caliente, plan 24 h en el 8082 | ✅ probado con el servidor falso · ⬜ sin sensores reales |
| sáb 05/12 | 09:20 | Daniel + Claude | Pitch: deck a PDF y PowerPoint (10 láminas), guion de 3:00 (328 palabras), tomas del video, preguntas del jurado | ✅ · ⬜ PowerPoint sin abrir en PowerPoint |
| sáb 05/12 | 09:21 | Daniel + Claude | Quest: plan de 24 h en el cielo y punto caliente que late (lee el 8082) | ✅ compila · ⬜ sin ver en el visor |
| sáb 05/12 | 09:22 | Daniel + Claude | Arranque de un clic con la IA incluida | ✅ probado: 8081 + 8082 andando |
| sáb 05/12 | 09:23 | Daniel + Claude | Quest: perilla del ventilador con el joystick derecho | ✅ compila · ⬜ sin ver en el visor |
| sáb 05/12 | 10:43 | Denzel + Daniel + Claude | Placa armada hasta la etapa 13 (sin los 5 V) · firmware cargado en COM7 · DHT22 abajo real: 20,3 °C · 69,7 % | ✅ · arriba y afuera todavía con valores de relleno · LCD sin detectar (le faltan los 5 V) |
| sáb 05/12 | 11:30 | Daniel | XR funcionando con la placa (dicho por Daniel) | ✅ |
| sáb 05/12 | 11:40 | Daniel + Claude | IA de apoyo a decisiones en el 8082 + panel «Decisiones + Ahorro» en el tablero · puente USB que se reconecta solo | ✅ tests OK, probado en el navegador · ⬜ ahorro sin sensor real de afuera (relleno) |
| sáb 05/12 | 12:05 | Daniel + Claude | Un solo DHT22 (abajo): afuera pasa a ser el clima real de Santa Cruz que manda la laptop cada minuto · firmware cargado | ✅ la placa marca afFuente=clima (25,2 °C · 71 %) · sin sensor ni clima ya no ventila sola |
| sáb 05/12 | 11:49 | Denzel | Pantalla LCD andando: muestra el estado y las lecturas | ✅ |
| sáb 05/12 | 12:45 | Daniel + Claude | Visión: cámara + qwen2.5vl:3b local ve si hay una persona dentro del silo y frena el ventilador · firmware cargado | ✅ orden persona probada con la placa real · ~2,9 s por foto · ⬜ sin probar con el balde y el muñequito |
| sáb 05/12 | 12:45 | Daniel + Claude | Quest: panel de decisiones al lado del silo · IA con historial de decisiones | ✅ compila · ⬜ sin ver en el visor |

🔧 Las filas de abajo se pasaron a las 21:05 **desde el historial de commits** (la hora es la del commit), porque la
bitácora no se escribió en el momento durante la tarde. El detalle de cada una está en `git log`.

| Día | Hora | Quién | Qué | Resultado |
|---|---|---|---|---|
| sáb 05/12 | 13:19 | Daniel + Claude | IA: el punto caliente pide una subida real (≥ 0,5 °C) · el validador rechaza explicaciones que confunden abajo con afuera · ahorro con lo medido contra un temporizador de 22 a 06 | ✅ tests OK |
| sáb 05/12 | 13:19 | Daniel + Claude | Pitch: guion de 3:00 con los ejes 01, 03 y 04, la cámara y el XR · 14 láminas | ✅ |
| sáb 05/12 | 13:42 | Daniel + Claude | IA: toda la configuración en `config.json` con recarga en caliente · Quest: estilo visual único | ✅ tests OK · ✅ compila |
| sáb 05/12 | 14:03 | Daniel + Claude | Gemelo digital en el navegador · Quest: palanca, silo calibrado sobre el balde · IA: predicción de la HR del grano contra la persistencia · diagnóstico de 15 s | ✅ · la predicción no le gana a la persistencia (se dice así) |
| sáb 05/12 | 14:47 | Denzel + Claude | Circuito: el ventilador con el TIP31C | ✅ documentado |
| sáb 05/12 | 15:31 | Denzel + Claude | Firmware: cada DHT22 vence a los 30 s sin lectura (`abOk`/`arOk`) · tablero, gemelo y Quest lo muestran «sin dato» | ✅ firmware cargado |
| sáb 05/12 | 16:33 | Daniel + Claude | Tablero: pestañas Silo · Pruebas · Navidad · firmware con la orden `lcd` | ✅ LCD probada |
| sáb 05/12 | 16:51 | Daniel + Claude | Finanzas: materiales, costo en un silo real, cómo lo ofrecemos y ahorros | ✅ · ⬜ faltan precios pagados |
| sáb 05/12 | 17:00 | Denzel + Claude | Firmware: el servo y el ventilador separados | ✅ probado con la placa |
| sáb 05/12 | 17:44 | — | **La placa deja de mandar datos** (última fila de la serie: 17:44:06) | ⬜ sin datos a las 21:05 · lo ve Denzel |
| sáb 05/12 | 18:06 | Daniel + Claude | Quest: un solo panel de mano (ventilador y compuerta) · atajo Ctrl+Alt+4 | ✅ compila |
| sáb 05/12 | 19:06 | Daniel + Claude | Hoja para la charla con el mentor de silos de soya · 19:49 esquema eléctrico, proceso y XR en la ronda (lo que pidió) | ✅ |
| sáb 05/12 | 20:02 | Daniel + Claude | Quest: tarjeta de ronda del operario · 20:10 consola del silo que sigue la vista, con sombra de los dedos | ✅ compila · ⬜ sin ver en el visor |
| sáb 05/12 | 20:23 | Daniel + Claude | Maqueta 3D v2 por etapas (con el ventilador) para José Miguel · mensajes para el mentor de soya (los manda Orlando) | ✅ |
| sáb 05/12 | 20:26 | Daniel + Claude | IA: el punto caliente se pausa con la puerta abierta (las 29 alertas eran manos) · vigila cada sonda y dice dónde · el 8082 manda «anoche» | ✅ tests OK |
| sáb 05/12 | 20:44 | Daniel + Claude | Repetición honesta de la serie medida: todo lo marca REPETICIÓN o SIMULADO y `registrar.py` no lo guarda | ✅ probado en el tablero |
| sáb 05/12 | 20:55 | Daniel + Claude (3 agentes) | La ronda del visor llega a la laptop · panel de la IA con lo medido anoche y dónde está el punto caliente · tablero con la tarjeta «Medido, no estimado» | ✅ tests OK · ✅ compila (0 errores) · ✅ tablero visto en el navegador · ⬜ sin ver en el visor |
| sáb 05/12 | 21:24 | Daniel + Claude | La IA (8082) y `registrar.py` se habían caído a las 21:19; se levantan de nuevo · IA: `ahorro_serie.py --anoche`, el número de la noche entera o nada | ✅ 8 tests OK |
| sáb 05/12 | 21:40 | Daniel + Claude (3 agentes) | Gemelo web marca REPETICIÓN / SIMULADO · tablero a 1280×800 sin cortes · Quest: «en la laptop» recién cuando la laptop confirma la ronda | ✅ visto en el navegador · ✅ compila · 🟡 build 21:47 instalado, sin probar con el visor puesto |
| sáb 05/12 | 21:48 | Daniel + Claude | **La placa vuelve a mandar** (ESP32 en COM7, puente y clima de afuera) · `registrar.py` guarda la noche | ✅ sin cortes hasta las 22:13 |
| sáb 05/12 | 22:10 | Daniel + Claude (3 agentes) | Quest: manos completas con hand tracking · paneles fijos con barra para agarrar · el gemelo ya no aparece 0,8 m sobre los ojos · QR con MRUK preparado sin activar | ✅ compila (0 errores) · ⬜ sin ver en el visor |

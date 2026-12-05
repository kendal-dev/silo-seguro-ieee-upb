# Video de la demo · 1:00 · Silo Seguro

Va dentro de la lámina 4. Lo pasa la organización desde su compu: **el video tiene que entenderse sin audio** y Daniel lo narra en vivo (`GUION-3MIN.md`, lámina 4).

## Cómo se graba

- **Una toma continua, con celular, en horizontal.** Sin cortes: una toma sin cortes prueba que no hay edición.
- El celular en la mano de alguien que no es Daniel (Daniel es la mano del sensor y el que se pone el Quest).
- Encuadre: la maqueta a la izquierda, la pantalla del tablero a la derecha, en el mismo cuadro. Si no entran, se gira el celular entre una y otra (sin cortar).
- Luz de frente, no contra una ventana. Tablero con el brillo al máximo.
- Sin hablar durante la toma (lo narra Daniel en el pitch). El sonido del buzzer de la puerta puede quedar.
- Grabar **tres tomas buenas** y elegir la mejor. Duración final entre 55 s y 65 s; si sobra, se recorta solo el principio y el final.
- Arriba a la izquierda, un papel con la hora escrita a mano (o el reloj de la laptop en cuadro): es la prueba de que se grabó en el evento.

## Toma por toma

| Segundo | Qué se ve en cuadro | Qué tiene que pasar |
|---|---|---|
| 0-3 | Plano general: el balde-silo, la placa, el ventilador y el tablero | El tablero marca el estado de reposo (ventilador apagado) |
| 3-10 | Mano que se cierra sobre el sensor de abajo (el DHT22 del fondo) | La mano lo calienta |
| 10-20 | Giro a la pantalla del tablero | Sube la temperatura de abajo; cambia el número y el estado |
| 20-30 | Giro al ventilador | **El ventilador arranca solo.** Que se vean las aspas moviéndose (o el LED, si sigue siendo LED) |
| 30-45 | Toma de la vista del Quest (transmisión en la laptop o grabación del visor) | Rayos X: las capas del silo con el cartel de cada sensor. Arriba, el plan del cielo con las horas en verde |
| 45-55 | Vuelta a la maqueta: una mano abre la puerta | Pitido. **El ventilador se para.** El tablero marca puerta abierta |
| 55-60 | Plano del tablero con «puerta abierta» | Queda quieto 3 s para que se lea |

Si en el segundo 20-30 el tablero dice «se niega» (porque afuera ese día está más húmedo que abajo), **la toma igual sirve**: Daniel usa la frase de repuesto del guion. No se fuerza nada.

## Qué tiene que andar antes de grabar (lista, en este orden)

1. ⬜ El ESP32 conectado por el puente USB y el tablero recibiendo datos (`herramientas/`, puente en `ws://localhost:8081`).
2. ⬜ Probar **una vez** sin grabar que la mano en el sensor de abajo cambia el estado del tablero, y medir cuántos segundos tarda. Hoy esto no está probado con la mano: el 04/12 se probó con el aliento y tardó unos 25 s en ventilar y volver. Si tarda más de 15 s, la toma 10-20 se alarga y se recorta el plano general.
3. ⬜ El ventilador real de 12 V probado (el 04/12 estaba «sin probar»). Si no anda, se graba el LED del ventilador y Daniel dice «el ventilador» igual: el LED lo representa en la maqueta.
4. ⬜ La puerta: probar abrir y cerrar 3 veces seguidas, las 3 tienen que parar el ventilador. Anotar si corta **por cable** o **por código** (eso cambia una frase del guion).
5. ⬜ El Quest cargado, con la app de rayos X abierta y mostrando los datos de los sensores reales (el 04/12 los rayos X andaban solo con datos falsos).
6. ⬜ El plan en el cielo visible en el visor. Si no está listo, se graba sin él y se corta esa frase del guion.
7. ⬜ La transmisión del Quest a la laptop probada (ver plan B).
8. Celular con batería y espacio. Modo avión (que no entre una llamada a mitad de la toma).

## Plan B si el Quest no transmite a la laptop

1. **Grabar desde el visor:** en el Quest, la grabación de pantalla propia del visor. Se graba la parte de rayos X por separado (15 s) y se pasa a la laptop por cable.
2. Entonces el video deja de ser una sola toma: es **la toma de la maqueta (sin la parte del Quest) + 15 s del visor pegados en el segundo 30**. Se pega con un corte limpio y un texto chico abajo: «vista del visor, grabada hoy». No se esconde el corte.
3. Si tampoco se puede grabar desde el visor: el celular filma a una persona con el Quest puesto moviendo la mano sobre el silo (3-5 s) y el video sigue con la maqueta. Daniel usa la frase de repuesto del guion: «Y esto mismo se ve en el visor, por capas, sin entrar al silo.»
4. Nunca se usa una grabación de los rayos X con datos falsos sin decirlo.

## Entrega del video

- Exportar en MP4 (H.264), 1080p, menos de 50 MB.
- ⬜ Preguntar a la organización el formato del deck: si es PDF, el video no corre adentro; se sube aparte y se les pide que lo pongan en la lámina 4.
- ⬜ Preguntar si arranca solo al llegar a la lámina o lo arrancan ellos.
- Guardar el archivo en `docs/pitch/` del repo solo si pesa poco; si no, en Drive con el enlace en este archivo (los binarios pesados no van a Git).

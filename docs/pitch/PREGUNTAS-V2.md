# Preguntas y respuestas · Pitch v2 (dom 06/12) · Silo Inteligente

Hoja para las preguntas del jurado, ordenada por lámina del pitch final (`pitch-v2.html`). Cada cifra es la misma que
está en la lámina. Cada respuesta se dice en 25 palabras o menos, y después se calla.
Reemplaza a [`PREGUNTAS-JURADO.md`](PREGUNTAS-JURADO.md) (del sábado), que se conserva: algunas cifras de allá cambiaron.

**Comodín:** «No lo medimos; eso es lo que mide el piloto.» Un dato inventado resta más que uno que falta.
Durante las preguntas queda el **bucle** (tecla b) con el **QR al repositorio**.

## Lámina 2 · El problema
| # | Pregunta | Respuesta |
|---|---|---|
| 1 | ¿De dónde salen los USD 16.700? | Es **estimado**: un silo de 5.000 t a USD 545 la tonelada (MDPyEP), con la pérdida poscosecha de Brasil (ESALQ-LOG). Bolivia no publica la suya. |
| 2 | ¿Los 6 muertos y 21 atrapados son de Bolivia? | No: de Estados Unidos, Purdue, 2025. En Bolivia no encontramos una estadística pública. El riesgo físico es el mismo. |
| 3 | ¿El 85 %? | De la capacidad de almacenamiento de Bolivia, según el MDPyEP con datos a 2021: 381 silos y 3,67 millones de toneladas. |

## Lámina 3 · La demo
| # | Pregunta | Respuesta |
|---|---|---|
| 4 | ¿Qué hace la IA de verdad? | Tres cosas, y ninguna prende nada: explica el porqué de cada decisión, predice la humedad del grano y, con la cámara, frena si ve a alguien. |
| 5 | ¿Quién decide ventilar? | La placa, con la fórmula de Magnus: compara el agua del aire de adentro con la de afuera. La IA aconseja; la física controla. |
| 6 | ¿Por qué no un humidistato común? | Mide un solo aire. Nosotros comparamos el agua de afuera con la de adentro: con aire caliente y húmedo, ventilar moja el grano. |
| 7 | ¿Qué tan buena es la predicción? | La probamos contra la noche medida: a 2 horas erra medio punto de humedad. A seis horas todavía no la validamos: eso mide el piloto. |
| 8 | ¿Para qué el Quest, si hay celular? | El día a día va en el tablero. El visor, uno por planta: ver las capas del silo y entrenar sin entrar. |
| 9 | ¿Cuánto tarda la cámara en frenar? | Unos 2,9 segundos por foto, medido en la laptop. El modelo de visión corre local, sin internet. |
| 10 | ¿Y si la cámara no ve a alguien? | Puede pasar. Por eso es la segunda defensa: la primera es la puerta, una regla fija que no depende de ningún modelo. |
| 11 | ¿Y si ve una persona donde no hay? | Frena sin motivo. Es el error barato: se pierde un rato de ventilación, nunca se arriesga a nadie. |
| 12 | ¿Y la privacidad? | La foto no sale de la laptop: el modelo corre ahí, sin internet. Guarda solo la última y la pisa con la siguiente. |

## Lámina 4 · Beneficios
| # | Pregunta | Respuesta |
|---|---|---|
| 13 | ¿Las 6 horas de anoche? | Medido: 475 minutos con dato y la placa bloqueó 422. Un temporizador a ciegas habría metido 6 horas de aire más húmedo que el grano. |
| 14 | ¿Y el 20-60 % de ahorro? | Es de Clemson University, sobre control automático de aireación. El ahorro de nuestra regla se mide en el piloto. |
| 15 | ¿Qué pasa si se abre la puerta? | La placa baja la orden del ventilador a cero: en la pantalla, «PUERTA 0 %». En planta, el interruptor va en serie con el motor, por cable. |
| 16 | ¿Y si falla un sensor? | Si se pierde el sensor de afuera y no hay clima, la regla no ventila: no sabe si el aire seca. Ante la duda, no ventila. |

## Lámina 5 · Costos
| # | Pregunta | Respuesta |
|---|---|---|
| 17 | ¿Cómo llegan a menos de USD 3.000? | Es **propuesto, a validar** con el piloto: sondas industriales, la placa, el corte del motor y la instalación. Lo caro son sondas y cableado. |
| 18 | ¿Cuánto costó la maqueta? | Unos 490 bolivianos, estimado, y todo lo compramos nosotros. Los materiales de la tabla de costos suman 362. |
| 19 | ¿Y el 18 %? | Tres mil dividido dieciséis mil setecientos: salvando el 18 % del grano en riesgo de una campaña, el sistema se paga. |

## Lámina 6 · Competencia
| # | Pregunta | Respuesta |
|---|---|---|
| 20 | ¿Eso ya existe? | Sí: AGI, OPI y GSI ventilan según el aire, a unos diez mil dólares. Eso confirma el problema. Ninguno explica el porqué ni frena por una persona. |
| 21 | ¿Qué tiene de original? | Cuatro cosas juntas: dice por qué decide, funciona sin internet, frena por la puerta o una persona, y deja ver adentro en realidad mixta. |

## Láminas 7 y 8 · Equipo y pedido
| # | Pregunta | Respuesta |
|---|---|---|
| 22 | ¿Qué trajeron hecho y qué hicieron acá? | Trajimos un ensayo, declarado en el repositorio con commits marcados. Lo demás, acá, con hora en la bitácora. |
| 23 | ¿Usaron IA para programar? | Sí, como herramienta, y está declarado. El armado, las mediciones y las decisiones son del equipo. |
| 24 | ¿Un DHT22 aguanta el polvo de un silo? | No. Es el sensor de la maqueta. En planta van sondas industriales selladas; la regla de decisión es la misma. |
| 25 | ¿Cómo escala a un silo real? | La regla no cambia. Cambian las piezas: sondas selladas a varias alturas, electrónica afuera, el corte del motor y la puerta por cable. |
| 26 | ¿Quién lo compraría? | Acopios medianos de soya en Santa Cruz. Todavía no hay cliente confirmado: por eso pedimos un silo real o un banco de pruebas. |
| 27 | ¿Qué necesitan de nosotros? | Acceso a un silo real o a un banco de pruebas, unas semanas, para medir el ahorro de verdad. |

## Notas (no se dicen salvo que pregunten)
- **#7:** la tabla es de `ia/validar_prediccion.py --resumen` (noche 05/12 21:47 → 06/12 03:52, 366 min con dato). Error medio en puntos de humedad, el método «promedio 3 h»: 0,61 a 30 min · 0,80 a 60 min · 0,50 a 120 min. Es el clip C2 de la lámina 3.
- **#13:** sale de `ahorro_serie.py --anoche` (06/12 06:35). Los kWh del tablero son de un ventilador **supuesto** de 7,5 HP: no decirlos. Las «8 h ahorradas hoy» del tablero comparan con un temporizador de 8 h; la lámina dice 6 h de **aire húmedo** evitado: decir la de la lámina.
- **#15:** el ventilador de la maqueta va al 100 % fijo cuando ventila (`POT_MIN 100`). No decir otro porcentaje.
- **#16:** lo dice el firmware (`silo_seguro.ino`, línea 219): «Sin sensor ni clima la regla NO ventila sola».
- **#9:** el modelo es `qwen2.5vl:3b` con Ollama. Nombrarlo solo si lo piden.
- Si preguntan algo con un número que no está en esta hoja: el comodín.

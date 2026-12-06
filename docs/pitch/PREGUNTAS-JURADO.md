# Preguntas del jurado · 2:00 · Silo Seguro

Las 12 más probables, ordenadas de más a menos probable. Cada respuesta tiene 25 palabras o menos: se dice y se calla.
En 2:00 entran 3 o 4 preguntas. Si no se sabe algo: «No lo sabemos todavía; eso mide el piloto.» Un dato inventado resta más que uno que falta.

⬜ = depende de algo que hoy no está verificado. Antes del pitch, confirmar o usar la versión de repuesto.

| # | Pregunta | Respuesta |
|---|---|---|
| 1 | ¿Cuánto cuesta? | La maqueta, unos seiscientos cincuenta bolivianos de presupuesto. ⬜ (total de boletas). Una instalación real se cotiza: lo caro son sensores y cables industriales, no la placa. |
| 2 | ¿Por qué no un humidistato común? | El humidistato mide un solo aire. Nosotros comparamos el agua de afuera con la de adentro: con aire caliente y húmedo, ventilar moja el grano. |
| 3 | ¿Qué hace la IA de verdad? | Dos cosas, ninguna controla. Ayuda a decidir: riesgo, cuándo conviene ventilar, cuánto se ahorra y por qué. Y la cámara frena si ve a alguien adentro. |
| 4 | ¿Y si falla un sensor? | ⬜ Si el sensor de abajo deja de responder, el ESP32 apaga el ventilador. Ante la duda, no ventila. Un silo no debe decidir a ciegas. |
| 5 | ¿Cómo escala a un silo real? | La regla no cambia. Cambian las piezas: sondas selladas en varias alturas, electrónica afuera del silo y un PLC. La puerta, cortando por cable. |
| 6 | ¿Eso ya existe? | Sí, hay sistemas comerciales que comparan el aire, a cotización. Eso confirma el problema. Apuntamos al acopio mediano: hardware abierto y control sin internet. |
| 7 | ¿Qué tiene de original? | Tres cosas juntas: decidir por el agua real del aire, la puerta que manda sobre todo y ver el interior del silo en el visor. |
| 8 | ¿Quién lo compraría en Santa Cruz? | Acopios medianos de soya y otros granos. Todavía no hay cliente confirmado: por eso pedimos un piloto de cuatro semanas con un responsable de planta. |
| 9 | ¿Para qué el Quest, si existe el celular? | El día a día va en el tablero, en el celular. El visor, uno por planta: ver las capas y entrenar sin entrar al silo. |
| 10 | ¿Y si se cuelga el ESP32 con el ventilador prendido? | ⬜ La puerta corta los 12 V del ventilador por cable: no pasa por el código. La placa solo se entera, para avisar. |
| 11 | ¿Un DHT22 aguanta el polvo de un silo? | No. Es el sensor de la maqueta. En planta van sondas industriales selladas; la regla de decisión es la misma. |
| 12 | ¿Qué trajeron hecho y qué hicieron acá? | Trajimos un ensayo, declarado en el repositorio con commits marcados. Lo demás, acá, con hora en la bitácora. La IA nos ayudó a programar. |

## Notas para Daniel

- **#10:** 🔧 dom 06/12 06:45: no hay TIP31C, así que la placa ya no maneja el ventilador: con la **etapa 20** la puerta corta los 12 V por cable y D23 la lee por un divisor 33k/10k. ⬜ **Decir esta respuesta solo si la etapa 20 quedó armada y se vio que la tapa para el ventilador.** Si no, la de repuesto: «En la maqueta, la puerta la lee el código. En planta, el interruptor va en serie con el motor, por cable.» Si preguntan quién prende el ventilador: «en la maqueta, la puerta; la orden de la placa se ve en el LED amarillo; el control desde la placa lleva un transistor, y es lo próximo».
- **#10 (historia):** 🔧 dom 06/12 05:15: vuelve a «en la maqueta lo hace el código; en planta, por cable». El fin de carrera va de 3V3 a D23 y el ventilador lo maneja D5 por el TIP31C: la puerta frena **por código**. 🗄️ Decía (sáb 05/12): «La puerta corta la corriente del motor por cable, sin pasar por el código. Eso no depende de la placa.»
- **#3 y #4:** decir solo lo que corre el domingo. Si la IA de decisiones no corre, en #3: «Dentro del silo, la decisión es una regla física, a propósito.»
- **#1:** no decir precios en dólares ni el precio de un sistema comercial: no están verificados.
- **#6:** no nombrar marcas salvo que el jurado las nombre primero.
- Si preguntan algo con un número que no está acá (precio de la soya, pérdidas, ahorro de energía): «No lo medimos; eso es lo que mide el piloto.»

## Nuevas · sáb 05/12 ~13:15 (visión, clima, IA de decisiones, viabilidad)

Misma regla: 25 palabras o menos, honestas. Datos de `RESPUESTAS-MENTORES.md` y de la bitácora.

| # | Pregunta | Respuesta |
|---|---|---|
| 13 | ¿Y si la cámara se equivoca y no ve a alguien? | Puede pasar. Por eso es la segunda defensa: la primera es la puerta, una regla fija que no depende de ningún modelo. |
| 14 | ¿Y si ve una persona donde no hay? | Frena el ventilador sin motivo. Es el error barato: se pierde un rato de ventilación, nunca se arriesga a nadie. |
| 15 | ¿Cuánto tarda en frenar? | Unos 2,9 segundos por foto, medido hoy, en la laptop. ⬜ No medimos todavía cuántas veces la ve sobre diez. |
| 16 | ¿Y la privacidad? | El modelo corre en la laptop, sin internet. La foto no sale de ahí. Guarda solo la última, y la pisa con la siguiente. |
| 17 | ¿Por qué una cámara y no un sensor de presencia? | Un sensor de movimiento no ve a alguien quieto, hundido en el grano. Igual, en planta se pueden poner los dos. La cámara no reemplaza nada. |
| 18 | ¿El «afuera» es un sensor? | Sí: un DHT22 fuera de la maqueta, el aire de la sala. Si se cae, la laptop le manda el clima real de Santa Cruz. En planta, una sonda afuera. |
| 19 | ¿La IA decide cuándo ventilar? | No. Decide la fórmula de Magnus en la placa. La IA ayuda al operador: muestra riesgo, ahorro y explica el porqué, revisado contra los números. |
| 20 | ¿De dónde sale el ahorro? | Anoche medimos 8 horas: un temporizador a ciegas habría metido 6 horas de aire más húmedo que el grano. La regla lo bloqueó. |
| 21 | ¿Es viable en un acopio real? | La regla sí, ya la usan equipos comerciales. Cambian las piezas: sondas selladas, contactor del motor, cable de puerta. Un comercial ronda 10.000 dólares por silo. |

- **#15 y #16:** si a las 18:30 se midió la prueba del muñequito (`VIDEO-DEMO.md`, lista 5), decir el resultado: «lo vio N de N veces».
- **#21:** «10.000 dólares» es GSI GrainVue (Farm Progress), verificado. No decir precio propio en dólares.
- **#20:** 🔧 06/12 06:35: medido con `ahorro_serie.py --anoche` (475 de 480 min). Los kWh (43,45) son de un ventilador **supuesto** de 7,5 HP: solo si preguntan, y diciendo «supuesto». Desde las 03:58 «afuera» es el sensor de la sala. 🗄️ Decía: «Comparamos contra un temporizador a ciegas de 8 horas cada noche, con un ventilador de planta supuesto de 7,5 HP. ⬜ [N h · N kWh] de anoche.»
- Si preguntan por modelos o marcas de la visión: «un modelo de visión abierto, chico, que corre local». ⬜ Nombre (qwen2.5vl:3b) solo si lo piden.

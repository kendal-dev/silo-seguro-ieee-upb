# Guion del pitch · 3:00 · Silo Seguro

**IEEE UPB Hackathon 4.0 · domingo 06/12 · ejes 01 control · 03 seguridad · 04 eficiencia energética.**
Habla solo Daniel. Las láminas las pasa la organización desde su compu. La demo es el video (~1:00), en la página que sigue a la lámina 4.

- Lo que se dice va en las líneas con `>`. Todo lo demás es indicación, no se dice.
- ⬜ = dato o pieza que hoy no está medida. Si a la hora de subir el deck sigue sin medir, se usa la frase de repuesto.
- La física decide. La palabra «IA» aparece solo en seguridad, y solo para frenar.
- Cifras: todas salen de `RESPUESTAS-MENTORES.md`. Nada que no esté ahí.
- Reescrito el sáb 05/12 ~13:10 con lo de hoy (un DHT22 real, clima real afuera, cámara, panel de decisiones).

## Antes de empezar (no se dice)

- ⬜ Preguntar a la organización: ¿pasan ellos las láminas o hay que pedir «siguiente»? ¿Formato (PDF o PowerPoint)? En PDF el video no corre: subirlo aparte.
- ⬜ ¿El video arranca solo? Daniel narra mirando la pantalla, no el reloj.
- ⬜ Láminas que pasan sin hablar: 4, 5, 6, 12 y 13 del deck. Pedir que las saquen del deck que se sube, o pedir «siguiente» rápido.

## Orden de láminas (14 en el deck, 15 páginas en el PDF)

| PDF | Deck | Lámina | ¿Se habla? |
|---|---|---|---|
| 1 | 1 | Portada | sí |
| 2 | 2 | El problema | sí |
| 3 | 3 | La decisión de secado | sí |
| 4 | 4 | Miren el ventilador | no (puente al video) |
| 5 | — | VIDEO DE LA DEMO | sí |
| 6 | 5 | Arquitectura | no |
| 7 | 6 | Por dentro | no |
| 8 | 7 | Eje 01 · Control | sí |
| 9 | 8 | Eje 03 · Seguridad | sí |
| 10 | 9 | Cámara con IA local | sí |
| 11 | 10 | Eje 04 · Eficiencia | sí |
| 12 | 11 | XR · ver adentro sin entrar | sí |
| 13 | 12 | Viabilidad | no |
| 14 | 13 | Qué hicimos acá | no |
| 15 | 14 | Cierre | sí |

## Tramos

| Tiempo | Lámina | Palabras |
|---|---|---|
| 0:00-0:10 | Portada | 22 |
| 0:10-0:35 | El problema | 57 |
| 0:35-0:52 | La decisión | 39 |
| 0:52-1:45 | Video | 53 |
| 1:45-2:02 | Eje 01 · Control | 34 |
| 2:02-2:25 | Eje 03 + Cámara | 52 |
| 2:25-2:40 | Eje 04 · Eficiencia | 31 |
| 2:40-2:50 | XR | 26 |
| 2:50-3:00 | Cierre | 25 |
| **Total** | | **339** |

## Palabra por palabra

### 0:00-0:10 · Portada

> Somos SekaiXR Labs. Esto es Silo Seguro.
> Un silo de soya que ventila solo cuando el aire de afuera seca el grano.

### 0:10-0:35 · El problema

> Santa Cruz tiene el ochenta y cinco por ciento de la capacidad de silos de Bolivia.
> En 2025 se cosecharon tres millones trescientas mil toneladas de soya.
> En Brasil, más de la mitad de lo que se pierde tras la cosecha se pierde guardado.
> En Estados Unidos, en 2025, veintiún personas quedaron atrapadas en grano. Seis murieron.

*(Fuentes: MDPyEP, ANAPO, ESALQ-LOG, Purdue. «Más de la mitad» = 52 %. No decir pérdidas de Bolivia: no se publican.)*

### 0:35-0:52 · La decisión de secado

> Prender el ventilador es fácil. Lo difícil es saber cuándo.
> Si el aire de afuera trae más agua que el aire del grano, ventilar moja.
> La placa hace esa cuenta, la fórmula de Magnus, cada dos segundos. Sin internet.

### 0:52-1:45 · Video (lo pasa la organización)

Daniel dice cada frase cuando aparece su toma (`VIDEO-DEMO.md`).

| Toma | Daniel dice |
|---|---|
| 1 · placa + LCD | > Esta es la maqueta, grabada ayer acá. |
| 2-3 · aliento + tablero | > Soplo sobre el sensor: el grano se humedece. La placa lo compara con el clima real de Santa Cruz y decide. |
| 4 · puerta | > Abro la puerta: el ventilador se corta. |
| 5 · muñequito | > Pongo un muñeco adentro: la cámara lo ve y frena. |
| 6 · Quest | > Y en el visor, el silo por dentro. |

- ⬜ Si la toma 5 no salió (muñequito sin probar): cortar esa frase y callar 3 s.
- ⬜ Si el Quest no salió: cortar la última frase; se cubre en la lámina XR.

### 1:45-2:02 · Eje 01 · Control

> Eje uno: control.
> Ayer a mediodía el aire de afuera estaba al setenta y uno por ciento de humedad.
> La placa no ventiló. Era lo correcto: ese aire no secaba.
> Ventila solo cuando sirve.

- ⬜ Confirmar en el historial de decisiones (8082) la hora y el motivo. La bitácora de las 12:05 dice afuera 25,2 °C · 71 %. Si el motivo no fue «el aire no seca», decir: «La placa no ventiló: no hacía falta.»

### 2:02-2:25 · Eje 03 · Seguridad + Cámara

> Eje tres: seguridad. Dos defensas.
> Primera: la puerta corta el ventilador por cable. No pasa por el código.
> Segunda: una cámara con un modelo de visión que corre en la laptop, sin internet. Si ve a una persona adentro, frena en unos tres segundos.
> La IA puede frenar el ventilador. Nunca prenderlo.

*(«Unos tres segundos» = 2,9 s por foto, medido. No decir «detecta siempre».)*

### 2:25-2:40 · Eje 04 · Eficiencia

> Eje cuatro: eficiencia.
> Contra un temporizador a ciegas, ocho horas cada noche, nuestra regla ventiló ⬜ [N] horas anoche.
> Son ⬜ [N] kilovatios hora menos, con un ventilador de siete caballos y medio.

- ⬜ [N h · N kWh]: sacarlo del panel «Decisiones + Ahorro» el domingo a la mañana, con la noche del sábado.
- Repuesto si no hay datos de la noche: «Contra un temporizador a ciegas, la regla ventila solo las horas que secan. El tablero lleva la cuenta.» (sin números).
- El ventilador de 7,5 HP (5.500 W) es un supuesto de planta, no el de la maqueta. Si preguntan, decirlo.

### 2:40-2:50 · XR

> Y el operador ve adentro sin entrar: en el visor, el silo con rayos X, cada sensor a su altura y la decisión flotando al lado.

- ⬜ El panel de decisiones flotante no se vio en el visor. Si no anda el domingo: cortar «y la decisión flotando al lado».

### 2:50-3:00 · Cierre

> Aire que seca: ventila. Aire que moja: no. Puerta abierta o persona adentro: se para.
> Buscamos un acopio para un piloto de cuatro semanas. Gracias.

## Conteo

Contado con script sobre las líneas `>` (sin repuestos): ver el total abajo. A 130 por minuto son ~2:30 de voz; quedan ~30 s para pausas y tomas del video.
Si a las 2:25 el reloj va pasado: cortar la lámina XR. El cierre no se corta nunca.

**Total: 339 palabras** (máximo pedido: 340).

## Lo que no se dice

«En vivo» (es un video) · «la IA decide» o «la IA controla» · «tres DHT22» (hay uno real; afuera es el clima de Santa Cruz que manda la laptop; arriba es relleno) · «detecta siempre» · pérdidas de Bolivia · «80 % menos horas» · «nadie lo hace» o «primero en el mundo» · precios en dólares de la maqueta · cifras de ahorro que no salieron del panel.

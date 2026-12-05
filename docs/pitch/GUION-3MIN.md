# Guion del pitch · 3:00 · Silo Seguro

**IEEE UPB Hackathon 4.0 · domingo 06/12 · eje 01: monitoreo y control de procesos.**
Habla solo Daniel. Las láminas las pasa la organización desde su compu. La demo es un video de ~1:00 dentro de la lámina 4.

- Lo que se dice va en las líneas con `>`. Todo lo demás es indicación, no se dice.
- ⬜ = dato o pieza que hoy no está verificada. Si a la hora de subir el deck sigue sin verificar, se dice la frase de repuesto.
- Ritmo: 130 palabras por minuto como máximo. Conteo al final.

## Antes de empezar (no se dice)

- ⬜ Preguntar a la organización: ¿hay control para pasar láminas, o hay que pedir «siguiente»? ¿En qué formato se sube (HTML, PDF, PowerPoint)? En PDF el video no corre: si piden PDF, subir el video aparte y pedir que lo pongan en la lámina 4.
- ⬜ Preguntar si el video arranca solo o lo arrancan ellos. Daniel narra mirando la pantalla, no el reloj.
- La lámina 6 («Por dentro») repite el video: pedir que se saque del deck que se sube. Si queda, pasa sin hablar.

## Tramos

| Tiempo | Lámina | Palabras |
|---|---|---|
| 0:00-0:15 | 1 · Portada | 31 |
| 0:15-0:35 | 2 · El problema | 35 |
| 0:35-0:55 | 3 · La decisión de secado | 35 |
| 0:55-1:55 | 4 · Video de la demo | 88 |
| 1:55-2:22 | 5 · Arquitectura y la IA | 58 |
| 2:22-2:37 | 7 · Viabilidad | 30 |
| 2:37-2:47 | 7b · Qué hicimos acá | 24 |
| 2:47-3:00 | 9 · Cierre | 27 |
| **Total** | | **328** |

## Palabra por palabra

### 0:00-0:15 · Lámina 1 · Portada

> Somos SekaiXR Labs. Esto es Silo Seguro.
> Eje cero uno: monitoreo y control de procesos.
> Un silo de grano que ventila solo cuando el aire de afuera de verdad lo seca.

### 0:15-0:35 · Lámina 2 · El problema

> En un acopio, el operario revisa el silo y se va.
> Mientras tanto, el grano se calienta y afuera cambia la humedad.
> ¿Prendo el ventilador o no?
> Prenderlo es fácil. Lo difícil es saber cuándo.

*(No decir cada cuántas horas es la ronda: el «08:00 · 10:00» de la lámina es un ejemplo.)*

### 0:35-0:55 · Lámina 3 · La decisión de secado

> Un día de diciembre, el aire de afuera puede traer casi cinco gramos más de agua por metro cúbico.
> Ventilar a ojo no seca: [PAUSA] moja.
> Nuestro controlador compara los dos aires antes de prender nada.

*(«Casi cinco»: el cálculo da +4,77 g/m³ en el playbook y +4,9 g en la lámina. Las dos son «casi cinco». No decir el decimal.)*

### 0:55-1:55 · Lámina 4 · El video (lo pasa la organización)

Daniel mira la pantalla y dice cada frase cuando aparece su toma (ver `VIDEO-DEMO.md`).

| Toma en el video | Daniel dice |
|---|---|
| 0-10 s · mano en el sensor de abajo | > Esta es nuestra maqueta, grabada hoy. Pongo la mano en el sensor de abajo: el grano se calienta. |
| 10-20 s · el tablero cambia | > El tablero lo ve en segundos y compara con el aire de afuera. |
| 20-30 s · arranca el ventilador | > Ese aire puede secar. [PAUSA] El ventilador arranca solo. |
| 30-45 s · Quest, rayos X y el plan en el cielo | > En el visor, el silo con rayos X: cada capa con su sensor, a su altura. Arriba, el plan de las próximas horas. En verde, las que secan. El plan propone. No prende nada. |
| 45-60 s · se abre la puerta | > Alguien abre la puerta. [PAUSA] El ventilador se para. Aunque el aire sirva, la puerta gana. |

Frases de repuesto, según lo que haya quedado en el video:
- Si en la toma de 20-30 s el tablero dice «se niega» (afuera más húmedo): «Ese aire mojaría el grano. [PAUSA] Se niega.» (mismo largo).
- ⬜ Si el plan en el cielo no quedó en el video: cortar «Arriba, el plan… No prende nada.» y quedarse callado mirando los rayos X.
- ⬜ Si el Quest no quedó en el video (plan B de `VIDEO-DEMO.md`): «Y esto mismo se ve en el visor, por capas, sin entrar al silo.»

### 1:55-2:22 · Lámina 5 · Arquitectura y la IA

> Tres niveles, como en una planta.
> Abajo, los sensores. En el medio, el ESP32 decide cada dos segundos, sin internet.
> Arriba, tablero y visor: solo miran.
> La IA mira la serie de los sensores y avisa antes: un punto que se calienta, las horas que secan.
> Pero la IA solo puede frenar. [PAUSA] La seguridad la da el cable.

- ⬜ «La seguridad la da el cable» es literal solo si la puerta corta el ventilador **por cable** (salida A del playbook §3.1). Si quedó por código, decir: «Pero la IA solo puede frenar. En la planta real, la seguridad la da el cable.» (+4 palabras).
- ⬜ «Un punto que se calienta» y «las horas que secan»: decirlo solo si esa IA corre el domingo. Si no corre ninguna: «La IA nos ayudó a programar. Dentro del silo no adivina nada.»

### 2:22-2:37 · Lámina 7 · Viabilidad

> Antes de armar, lo probamos en simulación: cuatro casos, cuatro respuestas correctas.
> La maqueta: unos seiscientos cincuenta bolivianos.
> En una planta, sensores industriales y un PLC. La regla no cambia.

- ⬜ «Seiscientos cincuenta bolivianos» es el presupuesto, no el gasto. Si hay boletas, decir el total real; si no, «unos seiscientos cincuenta bolivianos de presupuesto».

### 2:37-2:47 · Lámina 7b · Qué hicimos acá

> Trajimos un ensayo, declarado en el repositorio.
> Acá armamos la maqueta, la IA y el visor con datos reales. Cada paso tiene su hora.

- ⬜ Ajustar la lista a lo que de verdad se hizo en el evento (mirar `BITACORA.md` el domingo a la mañana). Si hubo mentor, cambiar la segunda frase por: «___ nos dijo ___; cambiamos ___.»
- ⬜ La lámina 7b tiene ___ vacíos: llenarlos o borrar las filas 3 y 4 antes de subir el deck.

### 2:47-3:00 · Lámina 9 · Cierre

> Silo Seguro en tres frases.
> Aire que seca: ventila. Aire que moja: no. Puerta abierta: nada arranca.
> Buscamos un acopio para un piloto de cuatro semanas. Gracias.

## Conteo

Contado con un script sobre las líneas `>` de este archivo (solo el texto hablado, sin las frases de repuesto):

- **328 palabras** en 3:00 (máximo pedido: 390). A 130 por minuto son 2:31 de voz. Quedan ~29 s para pausas y para esperar las tomas del video. Ningún tramo pasa de 130 por minuto: el más cargado es la lámina 5 (58 palabras en 27 s).
- El video tiene 88 palabras en 60 s: va holgado a propósito, porque Daniel no controla cuándo arranca.
- Si a las 2:22 el reloj va pasado: cortar la lámina 7b entera (24 palabras). El cierre no se corta nunca.

## Lo que no se dice

«En vivo» (es un video) · «la puerta corta por cable» si no se hizo por cable · «tres DHT22 reales» si arriba y afuera siguen con valores fijos · precios en dólares · el precio de la soya · cifras de la IA que no se midieron (por ejemplo el error de la predicción) · «la IA decide».

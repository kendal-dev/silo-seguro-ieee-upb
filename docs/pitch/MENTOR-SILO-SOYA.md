# Mentor de silos de soya · sáb 05/12 · IEEE UPB 4.0

Nombre del mentor: ______________________ · Hora: ______ · Dónde trabaja / trabajó: ______________________

> Todo lo que diga va con su nombre y la hora. Un número sin fuente no entra al pitch.

## 1. Lo que le mostramos (30 s)

«Un silo de soya que ventila solo cuando el aire de afuera de verdad seca el grano. Tres sensores miden el grano
abajo, arriba y el aire de afuera; el ESP32 decide el ventilador cada 2 s; si se abre la puerta, se frena todo
por cable. La IA solo puede frenar, nunca prender. Y con el Quest se ve el silo por dentro con rayos X.»

Mostrar: la maqueta, el tablero web (pestaña Silo) y el Quest.

## 2. Lo que le preguntamos (en este orden)

| # | Pregunta | Lo que dijo |
|---|---|---|
| 1 | ¿Cómo deciden hoy cuándo prender la aireación? ¿A mano, con reloj, con termómetro? | |
| 2 | ¿A qué humedad entra la soya al silo y a cuánto la quieren guardar? | |
| 3 | ¿Qué temperatura o subida de temperatura les avisa que el grano se está calentando? | |
| 4 | ¿Cuántos puntos miden dentro del silo? ¿Con cables de termometría? ¿Quién los lee y cada cuánto? | |
| 5 | ¿Cuánto se pierde de verdad en un silo por humedad o calentamiento? ¿Lo miden? | |
| 6 | ¿Cuánto gasta en luz un ventilador de aireación? ¿Cuántas horas al día anda? | |
| 7 | ¿Qué pasó la última vez que se les calentó un silo? | |
| 8 | ¿Quién decidiría comprar algo así en un acopio? ¿El jefe de planta, el dueño? | |
| 9 | ¿Cuánto pagaría un acopio mediano por esto, o qué tendría que ahorrar para que valga? | |
| 10 | ¿Qué le falta a nuestro sistema para usarlo en un silo de verdad? | |
| 11 | ¿Nos dejaría hacer un piloto de 4 semanas, o nos presentaría a alguien? | |

Si sobra tiempo: ¿el aire de afuera en Santa Cruz seca o moja la mayoría de las noches? ¿Usan pronóstico?

## 2-bis. Lo que dijo (notas de Daniel, ~18:30) · nombre del mentor: sin anotar

1. **Los silos de acá usan sensores de varilla** (cables con varios termómetros a distintas alturas). Vigilan grano por grano.
2. Hay que ver bien **cómo sincronizar** los datos y **qué datos mostrar**.
3. La maqueta tiene que tener un **esquema de conexiones profesional** (pasó de ejemplo un esquema de 8 entradas
   multiplexadas con MAX4051 + TL084 + 74LS122: así se lee una varilla de muchos puntos).
4. Un **análisis dinámico** de los sensores, más allá de la humedad.
5. Ver si se puede detectar la **degradación biológica con gases**.
6. Con el XR: mostrar **cómo le sirve al operario** y qué gana. **Los operarios hacen rondas 24/7 y ahí toman las medidas.**

Segunda tanda (~19:50):

7. Más detallado y profesional.
8. Ver el tema de **incendios**.
9. Ver **el proceso completo**, con el **secado**.
10. ¿Se puede poner un **sensor de nivel**, y saber si el grano está **por encima** (de cada sensor)?
11. Usar la aireación **para evitar el secado**: el secado también cuesta plata.
12. Que sea **adaptable a otros granos**.

→ Lo que se hizo con esto: `docs/circuito/esquema-proceso.html` (esquema eléctrico, proceso, análisis dinámico,
gases y XR para la ronda).

## 3. Después de la charla (5 min)

- Lo que sirva va a `docs/finanzas/finanzas.html`, al guion (`GUION-3MIN.md`) y a las respuestas al jurado
  (`PREGUNTAS-JURADO.md`), con su nombre.
- Lo que no sepa o no mida se queda como «lo mide el piloto».
- Si dice que sí al piloto o a presentarnos a alguien: nombre, contacto y fecha, acá abajo.

Contacto / próximo paso: ____________________________________________

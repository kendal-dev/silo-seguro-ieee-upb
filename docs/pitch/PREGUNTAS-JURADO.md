# Preguntas del jurado · 2:00 · Silo Seguro

Las 12 más probables, ordenadas de más a menos probable. Cada respuesta tiene 25 palabras o menos: se dice y se calla.
En 2:00 entran 3 o 4 preguntas. Si no se sabe algo: «No lo sabemos todavía; eso mide el piloto.» Un dato inventado resta más que uno que falta.

⬜ = depende de algo que hoy no está verificado. Antes del pitch, confirmar o usar la versión de repuesto.

| # | Pregunta | Respuesta |
|---|---|---|
| 1 | ¿Cuánto cuesta? | La maqueta, unos seiscientos cincuenta bolivianos de presupuesto. ⬜ (total de boletas). Una instalación real se cotiza: lo caro son sensores y cables industriales, no la placa. |
| 2 | ¿Por qué no un humidistato común? | El humidistato mide un solo aire. Nosotros comparamos el agua de afuera con la de adentro: con aire caliente y húmedo, ventilar moja el grano. |
| 3 | ¿Qué hace la IA de verdad? | Mira la serie de los sensores y avisa antes: un calentamiento raro y las horas que secan. Propone. Nunca prende el ventilador: solo puede frenar. ⬜ |
| 4 | ¿Y si falla un sensor? | ⬜ Si el sensor de abajo deja de responder, el ESP32 apaga el ventilador. Ante la duda, no ventila. Un silo no debe decidir a ciegas. |
| 5 | ¿Cómo escala a un silo real? | La regla no cambia. Cambian las piezas: sondas selladas en varias alturas, electrónica afuera del silo y un PLC. La puerta, cortando por cable. |
| 6 | ¿Eso ya existe? | Sí, hay sistemas comerciales que comparan el aire, a cotización. Eso confirma el problema. Apuntamos al acopio mediano: hardware abierto y control sin internet. |
| 7 | ¿Qué tiene de original? | Tres cosas juntas: decidir por el agua real del aire, la puerta que manda sobre todo y ver el interior del silo en el visor. |
| 8 | ¿Quién lo compraría en Santa Cruz? | Acopios medianos de soya y otros granos. Todavía no hay cliente confirmado: por eso pedimos un piloto de cuatro semanas con un responsable de planta. |
| 9 | ¿Para qué el Quest, si existe el celular? | El día a día va en el tablero, en el celular. El visor, uno por planta: ver las capas y entrenar sin entrar al silo. |
| 10 | ¿Y si se cuelga el ESP32 con el ventilador prendido? | ⬜ La puerta corta la corriente por cable, sin pasar por el código. Si no: en la maqueta lo hace el código; en planta, por cable. |
| 11 | ¿Un DHT22 aguanta el polvo de un silo? | No. Es el sensor de la maqueta. En planta van sondas industriales selladas; la regla de decisión es la misma. |
| 12 | ¿Qué trajeron hecho y qué hicieron acá? | Trajimos un ensayo, declarado en el repositorio con commits marcados. Lo demás, acá, con hora en la bitácora. La IA nos ayudó a programar. |

## Notas para Daniel

- **#10:** si el domingo la puerta corta **por cable** de verdad, decir solo la primera frase. Si sigue por código, decir solo la segunda. Nunca las dos.
- **#3 y #4:** decir solo lo que corre el domingo. Si la IA no corre, en #3: «La IA nos ayudó a programar. Dentro del silo, la decisión es una regla física, a propósito.»
- **#1:** no decir precios en dólares ni el precio de un sistema comercial: no están verificados.
- **#6:** no nombrar marcas salvo que el jurado las nombre primero.
- Si preguntan algo con un número que no está acá (precio de la soya, pérdidas, ahorro de energía): «No lo medimos; eso es lo que mide el piloto.»

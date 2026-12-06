# Silo Inteligente · Pitch v2 (dom 06/12)

Daniel · 3:00 · después, la lámina 8 en bucle durante las preguntas

## 0:00–0:15 · Gancho

Buenas tardes. Nosotros somos **SekaiXR Labs** y esto es **Silo Inteligente**: un silo que decide **cuándo ventilar y cuándo no**, te deja **ver adentro sin entrar**, y **frena el ventilador si se abre la puerta o hay una persona adentro**. Elegimos tres ejes: **monitoreo, energía y seguridad**.

## 0:15–0:40 · Problema

Hoy el operario **decide a ciegas**: mide una vez por ronda, y entre rondas el aire de afuera cambia. Si ventila mal, **moja el grano**, y son unos **dieciséis mil dólares** en riesgo por campaña en un silo de cinco mil toneladas. Y entrar con el ventilador andando es peligroso: **veintiún atrapados y seis muertos** en un año en Estados Unidos. Imagínense en **Santa Cruz**, que tiene el **ochenta y cinco por ciento** del almacenamiento de Bolivia.

## 0:40–1:30 · Solución

**Monitoreo:** tres sensores, abajo, arriba y afuera, y el tablero dice **por qué** decide. Con el Meta Quest 3, el operario ve el silo **por dentro, capa por capa, sin entrar**. **Energía:** la placa ventila **solo cuando el aire de afuera seca**, y la IA predice la humedad del grano a **seis horas**. **Seguridad:** si se abre la puerta, el ventilador **baja a cero**, y si la cámara ve a una persona adentro, la IA frena. **La IA puede frenar, nunca prender.**

## 1:30–1:55 · Beneficios

¿Qué gana la planta? Vigila **cada dos segundos**, no una vez por ronda, y cada decisión dice por qué. Ventila solo cuando el aire seca: el control automático reduce **entre veinte y sesenta por ciento** las horas de ventilador, y **anoche, en nuestra maqueta, la regla bloqueó seis horas** de aire más húmedo que el grano. Y con la puerta abierta, el ventilador queda en **cero**: medido en nuestra placa. <i>(Señalá la tarjeta de seguridad.)</i> Y en la puerta está la IA: si ve a una persona adentro, **frena**. **Puede frenar, nunca prender.**

## 1:55–2:15 · Costos

Un sistema comercial ronda los **diez mil dólares** por silo. El nuestro, implementado, cuesta **menos de tres mil**, más veinticinco al mes: **un tercio del precio**. Y **se paga solo**: alcanza con salvar el **dieciocho por ciento** del grano en riesgo de una campaña. Y fíjense: el sistema cuesta **cerca del cero coma uno por ciento** del grano que cuida. La maqueta que ven costó unos **cuatrocientos noventa bolivianos**, y **la compramos toda nosotros**.

## 2:15–2:32 · Competencia

Ventilar según el aire de afuera ya existe: **AGI, OPI y GSI**, a unos diez mil dólares por silo. Ninguno junta lo nuestro: **dice por qué decide**, decide **sin internet**, **frena** si se abre la puerta o hay una persona, y deja **ver el silo por dentro en realidad mixta**. Por menos de un tercio.

## 2:32–2:45 · Equipo

Yo me encargué de la **conexión entre la IA, el hardware y la realidad mixta**. Denzel, la electrónica, el firmware y el negocio. José Miguel, el backend y los dashboards. Orlando, la investigación, el control de procesos y la validación de los datos.

## 2:45–3:00 · Pedido

En **veintiocho horas** tenemos una maqueta funcional: placa, tablero, visor e IA. **Danos un silo real, o un banco de pruebas**, y te mostramos el ahorro. Menos rondas a ciegas, menos energía perdida, **cero personas en riesgo**.

## Bucle (después de 3:00)

La maqueta 3D pasa sola por los 3 ejes, 8 s cada caso: no ventila con aire húmedo · ventila con aire seco · la IA predice · puerta · persona. Botón «Bucle» o tecla b.

## Cómo se presenta

Abrí pitch-v2.html, Pantalla completa, «Iniciar 3:00». Al llegar a 3:00 pasa solo al bucle. Flechas para ensayar una lámina; «Guion» (tecla n) muestra lo que se dice.

Lámina 3: si en video/ están los clips (C4-placa.mp4, C1-tablero.mp4, C8-quest.mp4, C7-ventila.mp4, C2-ia.mp4, C6-puerta.mp4, C9-persona.mp4), se ven los videos; si falta alguno, en su lugar corre la maqueta 3D con la animación y el cartel «simulación 3D». Las duraciones se ajustan en DEMO (v2.plantilla.html).

## Qué es medido, referencia, propuesta o simulado

**Medido:** la placa decide cada 2 s · PUERTA 0 % (foto del 05/12, 14:41) · el freno por persona probado en la placa · Bs 362 de materiales de la maqueta.

**Referencia con fuente:** 85 % y 381 silos (MDPyEP, datos a 2021) · 21 atrapados y 6 muertos (Purdue, EE. UU., 2025) · 20-60 % menos horas de ventilador con control automático (Clemson) · USD 10.000 + 200/año (GSI GrainVue, Farm Progress).

**Estimado:** USD 16.700 de grano en riesgo por campaña en un silo de 5.000 t (supone que Bolivia pierde como Brasil).

**Propuesta:** < USD 3.000 de instalación, USD 25/mes, 38 silos. **Simulado:** la maqueta 3D, los % de las animaciones.

**Anoche (medido, `ahorro_serie.py --anoche`, 06/12 06:35):** 475 de 480 min con dato · la placa: 422 min BLOQUEADO, 1 min ventilando, 49 estable, 3 en MANUAL (a mano). Frase: «Anoche un temporizador a ciegas habría metido 6,08 h de aire más húmedo que el del grano. La regla lo bloqueó.» Los kWh son de un ventilador SUPUESTO: no decirlos. Ojo: desde las 03:58 «afuera» es el sensor de la sala, no el clima. La lámina 4 dice «6 h · de aire húmedo, medidas anoche».

**Ventilador sin transistor (06:40):** no hay TIP31C: el ventilador lo corta la puerta por cable (etapa 20) y la orden de la placa se ve en un LED en D5 (etapa 21). Decir: «en la maqueta, la puerta corta el ventilador por cable; el control desde la placa lleva un transistor, y es lo próximo».

**Potencia:** 🔧 06/12 06:15 (Daniel): **100 % fijo** al ventilar (`POT_MIN 100` en el firmware): el ventilador no arrancaba con menos. Ya no se dice «a qué potencia» ni «potencia justa». La potencia variable queda en el código (POT_MIN 50) para cuando haya un ventilador que la aguante. 🗄️ Decía: «Potencia 50-100 %: escrita y compilada… Si no anda, se dice «ventila al 80 %, no al 100 %»».

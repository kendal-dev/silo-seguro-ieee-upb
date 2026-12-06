# Silo Inteligente · Pitch v2 (dom 06/12)

Daniel · 3:00 · después, la lámina 8 en bucle durante las preguntas

## 0:00–0:15 · Gancho

Buenas tardes, somos **SekaiXR Labs** y esto es **Silo Inteligente**: decide **cuándo ventilar**, te deja **ver adentro sin entrar** y **frena si hay peligro**. Tres ejes: monitoreo, energía y seguridad.

## 0:15–0:40 · Problema

Hoy el operario **decide a ciegas**: mide una vez por ronda. Si ventila mal, **moja el grano**: unos **dieciséis mil dólares** en riesgo por campaña. Y entrar con el ventilador andando es peligroso: **veintiún atrapados y seis muertos** en un año en Estados Unidos. Imagínense en **Santa Cruz**, con el **ochenta y cinco por ciento** del almacenamiento del país.

## 0:40–1:30 · Solución

**Monitoreo:** tres sensores y un tablero que dice **por qué** decide. Con el Meta Quest 3 ves el silo **por dentro, capa por capa**. **Energía:** ventila **solo cuando el aire de afuera seca**, y la IA predice la humedad a **seis horas**. **Seguridad:** si se abre la puerta, el ventilador **se para**; si la cámara ve a una persona, la IA frena. **Puede frenar, nunca prender.**

## 1:30–1:55 · Beneficios

¿Qué gana la planta? Vigila **cada dos segundos** y explica cada decisión. El control automático ahorra **entre veinte y sesenta por ciento** de horas de ventilador, y **anoche nuestra maqueta bloqueó seis horas** de aire húmedo. Con la puerta abierta, **cero**, medido en la placa. Y si hay alguien adentro, la IA **frena**.

## 1:55–2:15 · Costos

Un sistema comercial cuesta **diez mil dólares** por silo; el nuestro, **menos de tres mil** más veinticinco al mes. **Se paga solo** salvando el **dieciocho por ciento** del grano en riesgo. La maqueta costó **cuatrocientos noventa bolivianos**, y la compramos toda nosotros.

## 2:15–2:32 · Competencia

**AGI, OPI y GSI** ya ventilan según el aire, a diez mil dólares. Ninguno **explica por qué**, decide **sin internet**, **frena por la puerta o una persona** y te deja **ver adentro en realidad mixta**.

## 2:32–2:45 · Equipo

Yo conecté la **IA, el hardware y la realidad mixta**. Denzel, electrónica y negocio. José Miguel, backend y dashboards. Orlando, investigación y validación de datos.

## 2:45–3:00 · Pedido

En **veintiocho horas**, una maqueta que funciona. **Danos un silo real o un banco de pruebas** y te mostramos el ahorro. Menos rondas a ciegas, menos energía, **cero personas en riesgo**.

## Bucle (después de 3:00)

La maqueta 3D pasa sola por los 3 ejes, 8 s cada caso: no ventila con aire húmedo · ventila con aire seco · la IA predice · puerta · persona. Botón «Bucle» o tecla b.

## Cómo se presenta

Abrí pitch-v2.html, Pantalla completa, «Iniciar 3:00». Al llegar a 3:00 pasa solo al bucle. Flechas para ensayar una lámina; «Guion» (tecla n) muestra lo que se dice.

Lámina 3: si en video/ están los clips (C4-placa.mp4, C1-tablero.mp4, C8-quest.mp4, C7-ventila.mp4, C2-ia.mp4, C6-puerta.mp4, C9-persona.mp4), se ven los videos; si falta alguno, en su lugar corre la maqueta 3D con la animación y el cartel «gemelo digital 3D». Las duraciones se ajustan en DEMO (v2.plantilla.html).

## Qué es medido, referencia, propuesta o simulado

**Medido:** la placa decide cada 2 s · PUERTA 0 % (foto del 05/12, 14:41) · el freno por persona probado en la placa · Bs 362 de materiales de la maqueta.

**Referencia con fuente:** 85 % y 381 silos (MDPyEP, datos a 2021) · 21 atrapados y 6 muertos (Purdue, EE. UU., 2025) · 20-60 % menos horas de ventilador con control automático (Clemson) · USD 10.000 + 200/año (GSI GrainVue, Farm Progress).

**Estimado:** USD 16.700 de grano en riesgo por campaña en un silo de 5.000 t (supone que Bolivia pierde como Brasil).

**Propuesta:** < USD 3.000 de instalación, USD 25/mes, 38 silos. **Simulado:** la maqueta 3D, los % de las animaciones.

**Anoche (medido, `ahorro_serie.py --anoche`, 06/12 06:35):** 475 de 480 min con dato · la placa: 422 min BLOQUEADO, 1 min ventilando, 49 estable, 3 en MANUAL (a mano). Frase: «Anoche un temporizador a ciegas habría metido 6,08 h de aire más húmedo que el del grano. La regla lo bloqueó.» Los kWh son de un ventilador SUPUESTO: no decirlos. Ojo: desde las 03:58 «afuera» es el sensor de la sala, no el clima. La lámina 4 dice «6 h · de aire húmedo, medidas anoche».

**Ventilador sin transistor (06:40):** no hay TIP31C: el ventilador lo corta la puerta por cable (etapa 20) y la orden de la placa se ve en un LED en D5 (etapa 21). Decir: «en la maqueta, la puerta corta el ventilador por cable; el control desde la placa lleva un transistor, y es lo próximo».

**Potencia:** 🔧 06/12 06:15 (Daniel): **100 % fijo** al ventilar (`POT_MIN 100` en el firmware): el ventilador no arrancaba con menos. Ya no se dice «a qué potencia» ni «potencia justa». La potencia variable queda en el código (POT_MIN 50) para cuando haya un ventilador que la aguante. 🗄️ Decía: «Potencia 50-100 %: escrita y compilada… Si no anda, se dice «ventila al 80 %, no al 100 %»».

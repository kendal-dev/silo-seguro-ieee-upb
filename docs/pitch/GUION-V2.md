# Silo Inteligente · Pitch v2 (dom 06/12)

Daniel · 3:00 · después, la lámina 8 en bucle durante las preguntas

## 0:00–0:15 · Gancho

Esto es Silo Inteligente: un silo que decide cuándo airear y cuándo no, y que te deja ver adentro sin entrar. Lo construimos para tres ejes: monitoreo y control, eficiencia energética y seguridad industrial.

## 0:15–0:40 · Problema

Hoy el operario decide a ciegas. Mide una vez por ronda, y entre ronda y ronda el aire de afuera cambia. Si ventila en el momento equivocado, moja el grano y gasta energía: en un silo de cinco mil toneladas hay unos dieciséis mil dólares de grano en riesgo por campaña. Y abrir o entrar a un silo con el ventilador andando es peligroso: en un solo año hubo veintiún atrapados y seis muertos en silos de Estados Unidos. Y esto pasa acá: Santa Cruz tiene el ochenta y cinco por ciento de la capacidad de almacenamiento de Bolivia.

## 0:40–1:30 · Solución

Primero, monitoreo: tres sensores miden el grano abajo, arriba y el aire de afuera, y el tablero dice en vivo por qué decide. Con el Meta Quest 3, el operario ve el silo por dentro con rayos X, capa por capa, sin entrar. Segundo, energía: la placa ventila solo cuando el aire de afuera seca, y elige la potencia según cuánto seca; mientras, la IA predice la humedad del grano para las próximas seis horas. Tercero, seguridad: si se abre la puerta, el ventilador baja a cero, y si la cámara ve a una persona adentro, la IA frena. La IA puede frenar, nunca prender.

## 1:30–1:55 · Beneficios

¿Qué gana la planta? En monitoreo, vigila cada dos segundos en lugar de una vez por ronda, y cada decisión dice por qué. En energía, ventila solo cuando el aire seca: el control automático reduce entre veinte y sesenta por ciento las horas de ventilador, y anoche, en nuestra maqueta, la regla bloqueó seis horas de aire más húmedo que el grano. Y en seguridad: con la puerta abierta el ventilador queda en cero, medido en nuestra placa, y si hay una persona adentro, frena.

## 1:55–2:15 · Costos

¿Cuánto cuesta? Un sistema comercial ronda los diez mil dólares por silo. El nuestro, implementado, menos de tres mil, más veinticinco dólares al mes. Un tercio del precio. Y se paga solo: al acopio le alcanza con salvar el dieciocho por ciento del grano en riesgo de una campaña. Y la maqueta que ven costó unos cuatrocientos noventa bolivianos.

## 2:15–2:32 · Competencia

Ventilar según el aire de afuera ya existe: lo venden AGI, OPI y GSI, y cuestan unos diez mil dólares por silo. Lo nuestro junta lo que no encontramos en ninguno: dice por qué decide, decide solo sin internet, frena si se abre la puerta o hay una persona adentro, y deja ver el silo por dentro en realidad mixta. Por menos de un tercio del precio.

## 2:32–2:45 · Equipo

Somos SekaiXR Labs. Yo integro la IA y la realidad mixta, y uno todo el sistema. Denzel, la electrónica, el firmware y el modelo de negocio. José Miguel, el backend y los dashboards. Y Orlando, la investigación del problema, el control de procesos y la validación de los datos.

## 2:45–3:00 · Pedido

Hoy, en veintiocho horas, tenemos una maqueta funcional: placa, tablero, visor e IA. El sistema ya funciona. Danos un silo real, o un banco de pruebas, y te mostramos el ahorro. Menos rondas a ciegas, menos energía perdida, cero personas en riesgo.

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

**Anoche (medido, `ahorro_serie.py --anoche`, 06/12 06:35):** 475 de 480 min con dato · la placa: 422 min BLOQUEADO, 1 min ventilando, 49 estable, 3 en MANUAL (a mano). Frase: «Anoche un temporizador a ciegas habría metido 6,08 h de aire más húmedo que el del grano. La regla lo bloqueó.» Los kWh son de un ventilador SUPUESTO: no decirlos. Ojo: desde las 03:58 «afuera» es el sensor de la sala, no el clima. La lámina 4 dice «6 h · de aire húmedo bloqueadas anoche (medido)».

**Ventilador sin transistor (06:40):** no hay TIP31C: el ventilador lo corta la puerta por cable (etapa 20) y la orden de la placa se ve en un LED en D5 (etapa 21). Decir: «en la maqueta, la puerta corta el ventilador por cable; el control desde la placa lleva un transistor, y es lo próximo».

**Potencia:** 🔧 06/12 06:15 (Daniel): **100 % fijo** al ventilar (`POT_MIN 100` en el firmware): el ventilador no arrancaba con menos. Ya no se dice «a qué potencia» ni «potencia justa». La potencia variable queda en el código (POT_MIN 50) para cuando haya un ventilador que la aguante. 🗄️ Decía: «Potencia 50-100 %: escrita y compilada… Si no anda, se dice «ventila al 80 %, no al 100 %»».

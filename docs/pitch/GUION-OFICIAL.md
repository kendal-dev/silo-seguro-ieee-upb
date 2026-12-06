# Silo Seguro · Pitch oficial animado

Daniel · 3:00

## 0:00–0:18 · Gancho

¿Cuándo conviene ventilar la soya? Esta es nuestra maqueta: el ventilador, la placa y la pantalla. Silo Seguro es un silo inteligente que compara el aire de adentro con el de afuera antes de pedir ventilación.

## 0:18–0:46 · Problema

Un mentor de silos de soya nos describió la ronda del operario. La lectura sirve en ese momento. Horas después, el aire puede haber cambiado, y ventilar a destiempo puede humedecer el grano y gastar energía. La escala importa: según el Ministerio de Desarrollo Productivo, Santa Cruz concentraba el ochenta y cinco por ciento de la capacidad nacional de almacenamiento de granos en 2021.

## 0:46–1:35 · Solución

Primero mide: la placa recibe la lectura de adentro y el dato de afuera. En la prueba, el sensor de abajo fue físico y el clima exterior llegó desde la laptop. Después compara: el ESP32 calcula cuánta agua trae cada aire y revisa si podría condensarse. Si el aire de afuera puede mojar el grano, espera. Si el grano necesita aire y el de afuera ayuda a secarlo, actúa y pide ventilación. Y miren la puerta: al abrirla, la orden al ventilador baja a cero. No es solo la simulación: esta es la pantalla de nuestra placa, con la puerta abierta y la orden en cero por ciento.

## 1:35–2:03 · Beneficios

Esto gana el operario en su ronda. Primero, entiende la decisión: el tablero muestra por qué la placa espera o ventila. Segundo, la cámara procesa la imagen en local y la IA solo puede pedir freno; probamos esa orden con la placa y falta validar la detección dentro de la maqueta. Y en realidad mixta, ubica las lecturas por altura sin entrar al silo.

## 2:03–2:25 · Diferenciación

AGI, OPI y AgroLog ya ofrecen aireación controlada. Lo nuestro integra tres cosas: la decisión local en el ESP32, el motivo visible en el tablero y la inspección por capas en realidad mixta. Diseñamos para bajo costo, pero el costo instalado y el ahorro los tiene que medir el piloto.

## 2:25–2:42 · Equipo

En SekaiXR Labs, yo integro la IA, la realidad mixta y la conexión entre electrónica, dashboard y visor. Denzel lleva la electrónica. José Miguel, el backend y el dashboard. Orlando investiga, valida los datos y hace las pruebas.

## 2:42–3:00 · Pedido

Ya tenemos el prototipo integrado. Buscamos un acopio piloto en Santa Cruz para comparar la placa con el operario: horas de ventilación y humedad. ¿Quién nos presenta a un jefe de planta? La placa decide en el silo. El operario ve por qué.

## Indicaciones para presentar

Abrí el HTML, activá Pantalla completa y pulsá Iniciar 3:00 cuando Daniel empiece. Cada lámina se arma sola en el segundo en que Daniel nombra cada cosa: no hace falta hacer clic. Para ensayar una lámina suelta, usá las flechas: la lámina se arma igual, con su propio reloj. El botón Guion pausa la reproducción.

Gancho: los rótulos Ventilador, Placa ESP32 y Pantalla aparecen en 0:03, 0:04 y 0:05, cuando Daniel los nombra.

Solución (demo): Medir en 0:46 · Comparar con aire que humedece en 0:57 · aire que seca en 1:08 (el modelo se corta para ver el aire entrar) · puerta abierta en 1:19 · la foto real de la placa aparece en 1:24. La foto acredita lo que mostró la pantalla de la placa (PUERTA, 0 %). La parada física del motor y el corte independiente requieren una prueba aparte: no decirlos.

Al llegar a 3:00 la reproducción se detiene sola en el pedido de piloto, con la frase «La placa decide en el silo. El operario ve por qué.» Queda proyectada durante las preguntas.

## Qué es medido, simulado o propuesta

**Medido:** el sensor de abajo (DHT22 físico) y el registro de la placa con la puerta abierta y la orden al ventilador en cero; la foto de la pantalla de la placa del 05/12 a las 14:41.

**Simulado:** el aire de afuera (lo mandó la laptop en la prueba), el modelo 3D y las barras de agua de la lámina 3, que son ilustrativas y no llevan números.

**Propuesta para el piloto:** gases, nivel, regla de incendio, perfiles por grano y desvío de secado. La comparación entre rondas guardadas sigue pendiente de prueba en el visor.

## Respuestas de apoyo

**¿Cómo comprobarían el ahorro?** Compararíamos las horas de ventilación con un temporizador durante el mismo periodo y seguiríamos la humedad del lote. Para estimar energía usaríamos la potencia del motor de planta.

**¿Cuánto cuesta en un acopio?** El bajo costo es un objetivo de diseño. Faltan cotizar sondas, tablero de potencia e instalación para dar un precio de planta.

**¿Qué papel tiene la IA?** La regla física decide si conviene ventilar. La visión local solo puede pedir freno. Probamos la orden en la placa y falta validar la detección dentro de la maqueta.

**¿El motor se detiene de verdad al abrir la puerta?** Lo que acreditamos es la orden: la placa registró la puerta abierta y la orden al ventilador en cero, y la pantalla lo mostró. La parada física del motor y un corte independiente los vamos a verificar aparte.

**¿Qué demuestran los rayos X?** La vista XR ubica las lecturas por altura en el gemelo. La animación proyectada ilustra esa función. Comparar rondas guardadas sigue pendiente de prueba en el visor.

**¿Qué sigue después del piloto?** Lo que nos pidió el mentor queda como propuesta: gases, sensor de nivel, regla de incendio, perfiles por grano y usar la aireación para evitar parte del secado. Nada de eso está probado todavía.

**¿Qué mide el 85 %?** La participación de Santa Cruz en la capacidad nacional de almacenamiento de granos con datos hasta 2021. El Ministerio de Desarrollo Productivo y Economía Plural lo reporta en la página 4 del Programa de almacenamiento de alimentos.

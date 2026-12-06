# Silo Seguro · Pitch oficial animado

Daniel · 3:00

## 0:00–0:18 · Gancho

Prender el ventilador es fácil. Imaginen que están frente a un silo de soya. El grano sigue húmedo, pero acaba de cambiar el tiempo. ¿Lo prenderían? Antes de tocar el interruptor, hay que saber qué trae ese aire.

## 0:18–0:46 · Problema

En Santa Cruz está el ochenta y cinco por ciento de la capacidad de silos del país. Un mentor que conoce estos acopios nos describió las rondas del operario. Su anotación dice cómo estaba el silo cuando pasó. Si después entra aire con más agua que el aire entre los granos, el ventilador puede humedecer la soya.

## 0:46–1:35 · Solución

Miren el modelo. Primero, el grano necesita ventilación, pero el aire de afuera puede mojarlo. La placa espera. Ahora llega aire más seco. El ESP32 compara la humedad absoluta adentro y afuera y revisa el punto de rocío. Si hay demanda y el aire sirve, pide ventilar. Por último, abrimos la puerta en la simulación. La orden baja a cero. También tenemos ese estado en el registro de la placa real. Para confirmar la parada física todavía falta probar el motor girando.

## 1:35–2:03 · Beneficios

El operario puede ubicar las lecturas por altura sin entrar al silo. Y con el motivo en pantalla puede revisar por qué la placa pidió aire o esperó. Para medir el beneficio queremos comparar las horas de ventilación con las de un temporizador y seguir la humedad del mismo lote. El ahorro todavía está por medirse.

## 2:03–2:25 · Diferenciación

AGI, OPI y AgroLog ya ofrecen aireación controlada. En nuestra maqueta, el control queda en el ESP32 y el operario ve el motivo en el tablero. En la prueba documentada, la laptop enviaba el clima exterior. Si falta un dato exterior válido, la placa espera.

## 2:25–2:42 · Equipo

Somos SekaiXR Labs. Denzel se encarga de la electrónica y el firmware. José Miguel integra el backend y el tablero. Yo trabajo en el visor y Orlando lleva el contacto para acercarnos a un acopio.

## 2:42–3:00 · Pedido

Buscamos un acopio donde comparar nuestras decisiones con las del operario y medir qué pasa con la humedad del grano. Para un lote casi seco, queremos evaluar con la planta si alcanza la aireación. ¿Quién nos presenta a un jefe de planta en Santa Cruz?

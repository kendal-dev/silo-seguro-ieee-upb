# Silo Seguro · Guion de Daniel

## 1. ¿Prenderías el ventilador ahora? · 0:00–0:15

Prender el ventilador es fácil. Lo difícil es saber cuándo. Imaginen que acaban de revisar la soya y afuera cambia el tiempo. ¿Qué harían antes de prenderlo? Somos SekaiXR Labs.

Fuente: Guion del proyecto, apertura y decisión. Imagen del modelo del equipo.

## 2. El grano cambia entre rondas · 0:15–0:37

Santa Cruz tiene el ochenta y cinco por ciento de la capacidad de silos de Bolivia. El operario hace su ronda y anota cómo está el grano. Entre una visita y la siguiente, el aire puede cambiar. Ventilar en el momento equivocado puede meter más agua al silo.

Fuente: Respuestas a los mentores, §2. MDPyEP/DGAPIEP, Programa de almacenamiento de alimentos. Mentor de soya, primera tanda.

## 3. ¿Cuándo ayuda el aire de afuera? · 0:37–1:09

La primera pregunta es si el grano necesita ventilación. Después, la placa compara cuánta agua lleva el aire exterior con el aire entre los granos. También revisa si al entrar podría condensarse. Si el grano necesita aire y ese aire puede secarlo, pide ventilación. Si el aire puede mojarlo, espera. El tablero muestra el motivo.

Fuente: Esquema de proceso, §§2 y 3. Lógica del firmware.

## 4. La placa decide en el silo · 1:09–1:30

AGI, OPI y AgroLog ya ofrecen control por aire exterior. En nuestra maqueta, el ESP32 toma la decisión localmente y el tablero permite leer el motivo. En la prueba documentada, la laptop enviaba el clima de Santa Cruz. Si falta un dato exterior válido, la regla automática espera.

Fuente: Respuestas a los mentores, §1. Bitácora, 12:05. Esquema, §2.

## 5. La puerta abierta bloqueó la orden · 1:30–1:54

Este registro salió de la placa durante el armado. La puerta figura abierta y la orden al ventilador está en cero. Así comprobamos qué pidió el controlador. La prueba de parada física requiere ver el motor girar y detenerse. La cámara puede pedir freno. La decisión de arrancar queda en la regla local.

Fuente: ia/datos/serie-2026-12-05.csv, primera fila de datos (10:43:41): puerta=1, estado=puerta, duty=0. Bitácora, 10:43 y 12:45. Esquema, §1.

## 6. ¿Qué cambió desde mi ronda? · 1:54–2:14

El operario recorre los silos y toma sus lecturas. El gemelo permite ubicar cada lectura por altura sin entrar. Para el piloto queremos contrastar las rondas y señalar dónde cambió la temperatura. El equipo ya escribió el registro de ronda. Falta probarlo en el visor.

Fuente: Esquema, §§3, 5 y 6. Nota del mentor, actualización de las 20:30. Modelo digital del proyecto.

## 7. ¿Cuándo conviene evitar la secadora? · 2:14–2:36

La soya llega al acopio, pasa por limpieza y, si hace falta, por secado antes de almacenarse. El mentor nos planteó otro camino para lotes casi secos. Queremos probar si alcanza la aireación del silo y medir cómo cambia la humedad antes de decidir cuándo conviene usar esa ruta.

Fuente: Esquema, §§7 y 8. Desvío propuesto para el piloto.

## 8. Buscamos un acopio para el piloto · 2:36–3:00

Somos SekaiXR Labs. Conectamos la placa, el tablero y el gemelo del silo. Queremos trabajar con un operario y un jefe de planta para contrastar cada decisión, comparar horas de ventilación frente al temporizador y seguir la humedad del lote. ¿Quién nos puede presentar a un acopio de Santa Cruz?

Fuente: Guion, cierre. Esquema, §8. Equipo en la portada original. Duración del piloto por acordar.

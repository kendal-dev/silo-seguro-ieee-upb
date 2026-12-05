# Video de la demo · ≤ 1:30 · Silo Seguro

**Se graba HOY, sáb 05/12, a las 19:00.** Va en la página que sigue a la lámina 4 (PDF página 5). Lo pasa la organización: **tiene que entenderse sin audio**. Daniel lo narra en vivo (`GUION-3MIN.md`, tramo «Video»).
Reescrito el sáb 05/12 ~13:15 con lo de hoy: un DHT22 real abajo, afuera = clima real de Santa Cruz, LCD, cámara con visión local, panel de decisiones.

## Reglas de la grabación

- Celular en horizontal, 1080p. Modo avión. Batería > 50 %.
- **Camarógrafo:** Luis Miguel (o Denzel). **Manos:** Daniel. **Quest puesto:** Orlando (o Denzel). ⬜ confirmar quién.
- Pocas tomas, cortes limpios. Nada acelerado ni editado por dentro de una toma: cada toma es continua.
- Reloj de la laptop en cuadro en la toma 1 (prueba de que se grabó en el evento).
- Sin hablar. El pitido de la puerta puede quedar.
- Grabar cada toma **dos veces** y elegir la mejor. Total final: **≤ 90 s**.
- Luz de frente. Tablero con el brillo al máximo.
- 🔴 Nada con datos falsos sin decirlo. Si una toma no sale, se corta del video y del guion; no se simula.

## Toma por toma

| # | Qué se ve | Quién | Duración | Qué tiene que estar corriendo |
|---|---|---|---|---|
| 1 | Plano general: balde-silo, placa, LCD con el estado y la laptop con el reloj | Camarógrafo | 8 s | Placa encendida (5 V), LCD andando, puente USB 8081 |
| 2 | Tablero en la laptop: semáforo, «afuera» con el clima real (afFuente = clima) y el panel «Decisiones + Ahorro» con su «por qué» | Camarógrafo | 12 s | Puente 8081 · `afuera_clima.py` · `servidor_ia.py` 8082 · `tablero/tablero.html` abierto |
| 3 | Daniel sopla sobre el DHT22 de abajo → sube la humedad en el LCD y en el tablero → **el semáforo cambia** | Daniel + camarógrafo (giro LCD → tablero, sin cortar) | 20 s | Lo mismo que 2. ⬜ Medir antes cuántos segundos tarda en cambiar (el 04/12 tardó ~25 s con el aliento) |
| 4 | Con el ventilador girando (o su LED), Daniel abre la puerta → pitido → **el ventilador se corta**. LCD y tablero marcan puerta abierta | Daniel + camarógrafo | 12 s | Lo mismo. Ventilador prendido antes (si el aire no sirve: usar la perilla/modo manual y decirlo en el guion) |
| 5 | Cierra la puerta. Mete el muñequito en el balde frente a la cámara → **PERSONA DENTRO** en el LCD, en el tablero y en el Quest | Daniel + camarógrafo | 15 s | `herramientas/vision_persona.py` con la cámara apuntando al balde + Ollama con `qwen2.5vl:3b`. ⬜ **Sin probar con el balde y el muñequito: probarlo a las 18:30** |
| 6 | Vista del Quest: rayos X del silo, carteles por sensor, plan de 24 h en el cielo, panel de decisiones flotante | Orlando con el Quest · camarógrafo graba la transmisión en la laptop | 15 s | App del Quest abierta y conectada · transmisión del visor a la laptop. ⬜ Panel flotante y aviso PERSONA DENTRO sin ver en el visor |
| | **Total** | | **82 s** | |

Si la toma 3 tarda más de 20 s en cambiar el semáforo: recortar el medio con un corte limpio y un texto chico «+ N s». No se acelera.

## Lista antes de las 19:00 (en este orden)

1. ⬜ 18:15 · Placa + LCD + puente 8081 andando. Tablero recibiendo datos.
2. ⬜ `afuera_clima.py` mandando el clima (en el tablero, afFuente = clima). `servidor_ia.py` en 8082 con el panel lleno.
3. ⬜ Una prueba de aliento sin grabar: anotar segundos hasta que cambia el semáforo.
4. ⬜ Puerta: abrir y cerrar 3 veces, las 3 cortan.
5. ⬜ 18:30 · Cámara + `vision_persona.py`: muñequito en el balde 3 veces. Anotar cuántas lo ve y cuánto tarda. Si no lo ve: probar más luz o acercar la cámara. Si sigue sin verlo, la toma 5 se corta.
6. ⬜ Quest cargado, app abierta, transmisión a la laptop probada.
7. Celular con espacio y en modo avión.

## Plan B

- **Quest no transmite:** grabar con la grabación propia del visor (15 s) y pegarla como toma 6, con un texto chico «vista del visor, grabada hoy».
- **La cámara no ve al muñequito:** se corta la toma 5. Daniel no dice la frase del muñeco. La lámina «Cámara con IA local» queda, con la foto de la prueba con la placa.
- **El ventilador real no anda:** se graba su LED y se dice «el ventilador» igual: en la maqueta lo representa.

## Fotos para los huecos del deck (sacarlas en la misma sesión)

| Lámina (deck) | Foto |
|---|---|
| 7 · Eje 01 | LCD o tablero con afuera húmedo y ventilador apagado (o captura del historial de decisiones) |
| 8 · Eje 03 | Maqueta con la puerta abierta y el ventilador parado |
| 9 · Cámara | Muñequito en el balde + PERSONA DENTRO en el LCD o tablero (🔴 sin caras de personas reales) |
| 10 · Eje 04 | Captura del panel «Decisiones + Ahorro» el domingo a la mañana |
| 11 · XR | Captura del visor: rayos X + panel de decisiones |

## Entrega

- MP4 (H.264), 1080p, < 50 MB.
- ⬜ Preguntar a la organización el formato del deck: en PDF el video no corre; subirlo aparte.
- ⬜ ¿Arranca solo al llegar a la lámina?
- El video no va a Git si pesa: Drive, con el enlace en este archivo.

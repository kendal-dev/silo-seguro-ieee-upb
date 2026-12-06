# Guía de tomas · dom 06/12 · para grabar solo

Escrita a las 07:40 para Daniel, que graba solo. Manda el orden de la **lámina 3** (`DEMO` en `v2.plantilla.html`):
C4 → C1 → C8 → C7 → C2 → C6. Los clips son **mudos**: Daniel habla encima en el pitch.

**Estado normal de la placa (07:35, dicho por Daniel):** «BLOQUEADO 0 % · Ab 76 % · Af 78 %». Está bien: afuera hay más
humedad que en el grano, así que la placa no ventila. Es lo que se quiere mostrar en el C4 y el C1.

## Reglas para todas las tomas
- **Celular HORIZONTAL**, 1080p a 30 cps. La lámina es 16:9 y **recorta los bordes**: lo importante, al centro.
- **Limpiar la lente** con la remera antes de empezar.
- **Bloquear foco y luz:** tocar y mantener el dedo sobre lo importante (la pantalla LCD) hasta que diga «bloqueo AE/AF».
- **Luz de frente o de costado**, nunca una ventana atrás. La LCD refleja: inclinar el celular hasta que no haya brillo.
- **3 s de más al principio y al final**, quieto. Se recortan después.
- **Movimientos lentos**, con los codos pegados al cuerpo o el celular apoyado en algo (una taza, un libro).
- 🔴 **Sin caras** en ningún cuadro (el repo es público). En pantalla: nunca `clave_wifi.h` ni la clave WiFi.
- Si sale mal, se graba de nuevo enseguida: cada toma dura menos de 10 s.

## 1 · C4 · `C4-placa.mp4` · 6 s · celular
- **Qué demuestra:** «Mide adentro y afuera» — 3 sensores, abajo, arriba y afuera.
- **Ángulo:** desde arriba, a unos 45°. A 25 cm de la LCD.
- **Encuadre al empezar:** la LCD ocupa dos tercios del cuadro; atrás, desenfocada, la ESP32.
- **Movimiento:** 3 s quieto sobre la LCD → paneo lento hacia la ESP32 (2-3 s) → quieto.
- **Tiene que leerse:** «BLOQUEADO», «Ab 76 %», «Af 78 %». Si se ve un sensor DHT22 con su cable, mejor.
- **Foco:** bloqueado en la LCD.

## 2 · C1 · `C1-tablero.mp4` · 6 s · grabar pantalla (Win+Alt+R; se guarda en Videos\Capturas)
- **Qué demuestra:** «El tablero dice por qué» — cada decisión con su motivo, en vivo.
- **Antes:** el tablero a pantalla completa (F11). Cerrar las notificaciones. Nada personal en la barra de pestañas.
- **Movimiento:** 2 s quieto → el mouse va despacio al «¿Por qué?» y se queda encima → que se lea el motivo
  (afuera trae más agua) → quieto.
- **Tiene que verse:** los 3 valores, «BLOQUEADO» y el motivo.

## 3 · C8 · `C8-quest.mp4` · 7 s · grabación del propio Quest (necesita el Ctrl+Alt+4)
- **Qué demuestra:** «Rayos X sin entrar al silo» — las capas y los 3 valores en el Quest 3.
- **Antes:** el Quest enchufado por USB (el `adb reverse` ya está hecho). Mucha luz en la mesa para las manos.
- **Grabar:** botón de Meta → Cámara → Grabar video.
- **Calibrar (puede salir en el clip):** pellizco con las dos manos 1,5 s → índice derecho en la mesa, pegado al
  balde → pellizco izquierdo. El gemelo queda sobre el balde.
- **Movimiento de cabeza:** muy lento, como si la cabeza pesara. De frente al silo → medio paso al costado → volver.
  Terminar mirando los 3 valores y la consola con los datos de la placa.
- **Tiene que verse:** los rayos X (las capas) y los valores que llegan de la placa.
- **Para sacarlo:** Daniel avisa y Claude lo baja del visor por `adb`.

## 4 · C7 · `C7-ventila.mp4` · 8 s · celular
- **Qué demuestra:** «Ventila…» — en el pitch se dice **«en modo manual»**.
- **Ángulo:** de costado, del lado del ventilador, a 40 cm, a la altura de la mesa (un poco desde arriba).
- **Encuadre:** el ventilador, el balde y la LCD en el mismo cuadro. Si no entran, el ventilador y la LCD.
- **Acción:** Claude manda Manual 100 % justo cuando Daniel dice «ya» (o el tablero: deslizador al 100 % → Manual).
- **Tiene que verse:** la LCD que dice «MANUAL 100%» y el ventilador girando.
- 🔴 El LED de la orden **no va** (no prendió con D18; queda así, decisión de Daniel 07:23).
- 🔴 Depende de que la puerta (etapa 20) haga girar el ventilador con 12 V. Sin eso, este clip espera.

## 5 · C2 · `C2-ia.mp4` · 7 s · grabar pantalla
- **Qué demuestra:** «La IA predice la humedad» — próximas 6 h, con la serie de la placa.
- **Parte 1 (4 s):** el tablero con la curva de la predicción de 6 h.
- **Parte 2 (3 s):** la terminal en `ia\` con `python validar_prediccion.py --resumen` ya corrido: la tabla de 3 filas.
  Letra grande (Ctrl + rueda del mouse) para que se lea en el proyector.
- Se graba en dos partes y se unen después, o en una sola cambiando de ventana con Alt+Tab.

## 6 · C6 ⭐ · `C6-puerta.mp4` · 8 s · celular · el clip más importante
- **Qué demuestra:** «Puerta abierta: ventilador en 0 %» — es la prueba que la auditoría dice que falta.
- **Ángulo:** de frente a la maqueta, a 40-50 cm, apoyado (Daniel usa las dos manos o una para la tapa).
- **Encuadre:** la tapa, la LCD y el LED rojo en el mismo cuadro. El ventilador, si entra.
- **Acción:** 2 s con el ventilador girando → levantar la tapa despacio → «PUERTA 0%», LED rojo, pitido, el ventilador
  se para → 2 s → bajar la tapa.
- **La mano** entra de costado, sin cruzar delante de la LCD.
- 🔴 Antes hay que probar la puerta: la placa dice «puerta 0» (¿cable de a15?) y la etapa 20 no está armada.

## Al terminar cada uno
Pasarlo a la laptop (cable, Drive o WhatsApp a uno mismo) y decirle a Claude dónde quedó. Claude lo copia a
`docs/pitch/video/` con el nombre exacto, mide cuánto dura y ajusta `DEMO`.

⬜ **Para revisar al armar el pitch:** en `DEMO`, el C7 lleva `pot:80` y el C2 `pot:60`, pero desde las 07:15 la placa
ventila siempre al 100 % (`POT_MIN 100`). Que no aparezca un % que no se midió.

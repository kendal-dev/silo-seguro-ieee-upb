# Tarea de Luis Miguel: el tablero, entendible para un operario

**Archivo:** `tablero/tablero.html` (una sola página: HTML, CSS y JavaScript juntos).
**Repo:** https://github.com/kendal-dev/silo-seguro-ieee-upb (privado: Daniel te invita con tu usuario de GitHub).
**Rama:** trabajá en `luis-miguel-tablero`, no en `main`. Antes de las 19:00 la juntamos, para grabar el video.

## Para quién es

Para **el operario del acopio**: la persona que pasa al lado del silo y tiene 5 segundos para mirar la pantalla.
No sabe qué es la humedad relativa, ni Magnus, ni un WebSocket. Tiene que poder contestar tres preguntas sin
leer nada largo:

1. **¿El grano está bien?**
2. **¿El ventilador está andando, y por qué?**
3. **¿Tengo que hacer algo yo?**

**Prueba de que quedó bien:** mostrásela a alguien que nunca la vio y hacele esas tres preguntas. Si contesta
las tres en 10 segundos, está bien.

## Qué cambiar

1. **Arriba de todo, una frase grande en color** que conteste las tres preguntas. Por ejemplo:
   - 🟢 «Todo bien. El grano está seco. No hace falta hacer nada.»
   - 🟡 «El grano se está humedeciendo. El ventilador espera que el aire de afuera esté más seco.»
   - 🔴 «Puerta abierta: el ventilador está apagado por seguridad. Cerrá la puerta.»
2. **Palabras simples**, nada de siglas:
   - «HR» → «humedad»;
   - «duty 80» → «ventilador al 80 %»;
   - «AH» o «rocío» → solo en Detalles;
   - «bloqueado» → «esperando aire seco».
3. **Pocos números y grandes:** la humedad del grano (abajo), su temperatura, el ventilador (sí o no, y a cuánto)
   y la puerta (abierta o cerrada). Que se lean a 2 metros.
4. **El color nunca va solo:** siempre con ícono y palabra (✔ ⚠ ✖), por quien no distingue colores.
   Verde = bien · amarillo = atento · rojo = actuar. Los mismos colores en toda la página.
5. **Los botones dicen lo que hacen:** «Prender el ventilador a mano (2 min)», «Volver a automático».
   El modo manual avisa: «El ventilador vuelve solo a automático en 2 minutos».
6. **Lo técnico va a un desplegable «Detalles técnicos»**, cerrado: humedad absoluta, punto de rocío, JSON y registro.
7. **En el celular**, una columna, y nada cortado a la derecha (hoy el dibujo del silo se corta).

## Qué NO tocar

- **El panel «Decisiones»** (`<aside id="deci">`, la columna derecha). Se está cambiando en paralelo hoy: si
  dos cambios lo tocan, chocan en Git. Movelo de lugar si hace falta, pero no cambies su contenido.
- **La conexión:** el WebSocket al ESP32 (puerto 8081 por cable, `ws://192.168.4.1:81` por WiFi), el de la IA
  (8082) y los nombres de los campos del JSON. Solo cambia cómo se ve.
- **Ningún número inventado.** Todo lo que muestra sale del JSON de la placa o de la IA.

## Cómo probarlo sin la placa

- **Sin nada corriendo:** abrí `tablero/tablero.html?demo=ventilando` (o `?demo=estable`) en el navegador.
- **Con datos que cambian:** `python herramientas/servidor_falso.py` (levanta el 8081) y abrís `tablero/tablero.html`.
- Probalo en **1280×800** (el proyector), **1920×1080** y en el **celular** (F12 → modo dispositivo, 390×844),
  en tema claro y oscuro.

## Qué llega de la placa (para no adivinar)

```json
{"abajo":{"T":21.2,"HR":69.0},"arriba":{"T":23.0,"HR":70.0},"afuera":{"T":25.2,"HR":71.0},
 "duty":0,"puerta":1,"estado":"puerta","modo":"auto","compuerta":0,"lcd":1,"afFuente":"clima"}
```

- `estado` puede ser:
  - `estable`: todo bien;
  - `ventilando`: el ventilador está andando;
  - `bloqueado`: quiere ventilar, pero el aire de afuera mojaría el grano;
  - `puerta`: puerta abierta, ventilador cortado;
  - `sonda`: alarma de temperatura;
  - `manual`: alguien lo prendió a mano.
- `afFuente`: `clima` quiere decir que «afuera» es el clima de Santa Cruz (no hay sensor). `arriba` todavía no tiene
  sensor: hoy es un valor fijo (23 °C, 70 %), así que mostralo como «sin sensor».

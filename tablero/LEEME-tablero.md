# Tablero web de Silo Seguro

Dos páginas, sin instalar nada: se abren con **doble clic** en el navegador. Leen la placa por WebSocket.

| Página | Para qué | Manda órdenes |
|---|---|---|
| `tablero.html` | El cuaderno del operador: estado, sensores, IA, control manual y pruebas | Sí |
| `gemelo.html` | El silo en 3D con los datos en vivo (se gira con el mouse) | **No**: solo mira |

## Antes de abrirlas

La placa tiene que estar mandando datos. Lo más fácil: `herramientas\arrancar.ps1`, que levanta:

| Puerto | Qué | Quién |
|---|---|---|
| `ws://localhost:8081` | La placa por USB (o el servidor falso si no hay placa) | `herramientas\puente_usb.py COM7 8081` |
| `ws://localhost:8082` | La IA: plan de 24 h, decisiones, aviso temprano | `ia\servidor_ia.py` |
| `ws://localhost:8083` | La cámara: persona dentro del silo | `herramientas\vision_persona.py` |
| `ws://192.168.4.1:81` | La placa por WiFi (red «SiloSeguro», clave en `firmware/silo_seguro/clave_wifi.h`, solo local) | el ESP32 solo |

Si la placa no está conectada, la página dice «sin conexión» y reintenta sola.

## tablero.html · las 3 pestañas

Arriba a la derecha, o con las teclas **1 · 2 · 3**. La última que elegiste queda guardada.

| Pestaña | Qué hay | Cuándo se usa |
|---|---|---|
| **Silo** (1) | La decisión en una frase grande con color e ícono · los 3 sensores en tarjetas (cada una dice si el dato es del sensor, del clima de Santa Cruz o si no hay dato) · el panel de la IA · el control manual (dura 2 min y vuelve solo a automático) · el registro | La demo y el video |
| **Pruebas** (2) | LEDs verde y rojo · RGB · servo (compuerta) · límite de las sondas · pantalla LCD (escribís un texto y lo muestra 6 s) · ventilador 0/60/100 % y automático · melodía · «Probar todo por turnos» | Armar y revisar la electrónica |
| **🎄 Navidad** (3) | Jingle Bells con los LEDs y el buzzer, y el juego de reflejos | Para jugar: no es parte de la demo |

Con la **puerta abierta** el ventilador queda en 0 % y el servo cerrado, pidas lo que pidas. Es a propósito.

## Direcciones útiles

| Dirección | Qué hace |
|---|---|
| `tablero.html?vista=pruebas` | Abre directo en una pestaña (`silo` · `pruebas` · `navidad`) |
| `tablero.html?demo=ventilando` | Datos de mentira, sin placa: `estable` · `ventilando` · `bloqueado` · `puerta` · `manual` · `sonda` · `prueba` · `desconectado` |
| `tablero.html?demo=ventilando&extras=1` | Igual, con la compuerta, la perilla y el DHT11 de mentira |
| `gemelo.html?demo=1` | El gemelo con una simulación de 4 fases (dice «DEMO · simulación») |
| `gemelo.html?esp=ws://192.168.4.1:81` | El gemelo leyendo la placa por WiFi |

Con datos falsos que cambian, sin placa: `python herramientas\servidor_falso.py` (ocupa el 8081) y abrís `tablero.html`.
🆕 05/12 (noche): con `--repetir ia\datos\serie-2026-12-05.csv --desde 15:40` repite lo que midió la placa. En los dos casos
el tablero lo marca: un cartel ámbar debajo de la barra y la conexión dice «Simulado» o «Repetición» (no «En línea»).

## 🆕 La tarjeta «Medido, no estimado» (pestaña Silo, abajo)

Lee la raíz del JSON del 8082, no `decisiones`:

- **`anoche`**: «Medido anoche (05/12 22:00 a 06/12 06:00): la regla ventiló X h contra Y h del temporizador · Z kWh menos».
  Con `null`, una línea tenue que dice cuándo sale (la hora de fin viene de `decisiones.config.temporizador`).
- **`ultima_ronda`**: la última ronda del operario que mandó el visor, con la hora, el estado y abajo. Sin ronda: «Sin rondas del operario hoy».
- Sin IA, la tarjeta queda atenuada. Con `?demo=` no inventa nada.

El panel de la IA dice además dónde está el punto caliente («PUNTO CALIENTE · SONDA 3») y si la alerta está en pausa
porque la puerta está abierta. ⬜ A 1280×800 el panel «Decisiones» se corta y hay que desplazar dentro (pasaba antes).

## Lo que llega de la placa (cada 2 s)

```json
{"abajo":{"T":19.7,"HR":69.5},"arriba":{"T":20.0,"HR":69.8},"afuera":{"T":21.1,"HR":63.5},
 "duty":0,"puerta":0,"estado":"estable","modo":"auto","compuerta":0,"lcd":1,
 "afFuente":"sensor","persona":0,"abOk":1,"arOk":1}
```

- `estado`: `estable` · `ventilando` · `bloqueado` (quiere ventilar pero el aire de afuera mojaría el grano) · `puerta` ·
  `persona` · `sonda` · `manual`.
- `abOk` / `arOk`: 1 = el sensor leyó bien en los últimos 30 s. Con 0 la página dice «sin dato» y la regla no lo usa.
- `afFuente`: `sensor` · `clima` (el clima de Santa Cruz que manda la laptop) · `viejo` · `ninguno`.

## Órdenes que acepta la placa

`{"cmd":"manual","duty":0-100}` · `{"cmd":"auto"}` · `{"cmd":"servo","ang":0-180}` · `{"cmd":"lcd","txt":"HOLA"}` ·
`{"cmd":"rgb","r":0-255,"g":0-255,"b":0-255}` · `{"cmd":"tono","hz":100-4000,"ms":20-2000}` ·
`{"cmd":"led","color":"verde|rojo","on":0|1}` · `{"cmd":"fin_prueba"}` · `{"cmd":"persona","on":0|1}`.
Lo que se manda en modo prueba vuelve solo a la regla a los 30 s.

## Quién la cambia

- **Diseño y backend:** Miguel (`docs/TAREA-MIGUEL-NOCHE.md`, tareas D1-D4 y B1-B4). 🆕 05/12 (noche): B1, B2 y D2
  quedaron hechos (la diferencia de arriba en palabras, el punto caliente sin falsas alarmas y sin las fuentes que daban 404).
- **No cambiar** los puertos ni los nombres de los campos del JSON: los leen también el Quest y la IA.

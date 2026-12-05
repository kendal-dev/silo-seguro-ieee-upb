# Tareas de Miguel · sáb 05/12, tarde y noche

**Repo:** https://github.com/kendal-dev/silo-seguro-ieee-upb · `git pull` antes de empezar.
**Una rama por tarea:** `miguel-b1`, `miguel-d1`, etc. Nada directo a `main`: Daniel las junta.
**Elegí un lado** (backend o diseño) y hacelas **en orden**: la primera de cada lado es la más corta y la que más se ve.

## Qué está nuevo desde la tarea anterior (léelo en 2 min)

- **Tablero con 3 pestañas** (`tablero/tablero.html`): **Silo** (lo que ve el jurado), **Pruebas** (servo,
  pantalla, ventilador, LEDs) y **🎄 Navidad** (Jingle Bells y el juego). Teclas 1, 2 y 3. Ya trae la frase grande,
  los 3 sensores en tarjetas y el aviso de «sin dato». Lo de tu tarea anterior quedó hecho por ese lado.
- **Los 3 DHT22 leen** (abajo D4, arriba D16, afuera D17). La placa manda `abOk` y `arOk` (1 = lectura buena en los
  últimos 30 s) y `afFuente` (`sensor` · `clima` · `viejo` · `ninguno`).
- **Orden nueva:** `{"cmd":"lcd","txt":"HOLA"}` → la pantalla lo muestra 6 s.
- **Diagrama completo:** `docs/circuito/conexion-completa.html`. **Finanzas:** `docs/finanzas/finanzas.html`.

## Reglas (no cambian)

- **No tocar:** `firmware/`, `quest/`, `herramientas/puente_usb.py`, los nombres de los campos del JSON ni los puertos
  (8081 placa · 8082 IA · 8083 cámara).
- **Ningún número inventado.** Todo lo que se muestra sale del JSON de la placa, de la IA o de un CSV medido.
- **La IA puede frenar el ventilador, nunca prenderlo.**
- Probar sin placa: `python herramientas/servidor_falso.py` (8081 falso) o `tablero.html?demo=ventilando`.
- Tests de la IA: desde `ia/`, `python test_xxx.py` (sin `-I`).

---

## Lado BACKEND (Python, carpeta `ia/`)

### B1 · Texto confuso de la IA · ~30 min
- **Qué pasa:** la explicación dice «arriba **-0.9 °C**». Se lee como si arriba hiciera 0,9 grados bajo cero. En
  realidad es la **diferencia con abajo** (arriba está 0,9 °C más fría que abajo).
- **Dónde:** `ia/decisiones.py`, función `por_que`, línea ~174:
  `dif = f", arriba {arT - T:+.1f} °C"`.
- **Hecho cuando:** dice «arriba, 0,9 °C más fría que abajo» (o «más caliente», o «igual que abajo» si la diferencia
  es menor a 0,2), con coma decimal, y hay un test nuevo en `test_decisiones.py` que lo comprueba con los 3 casos.

### B2 · `test_sensores.py` falla · ~45 min
- **Qué pasa:** el aviso temprano marca **29 alertas** en la serie real entre las **15:49 y las 15:54**
  (`ia/datos/serie-2026-12-05.csv`), y el test exige 0.
- **Hipótesis (verificala, no la des por cierta):** a esa hora se conectaron los DHT22 nuevos. Arriba pasó del relleno
  fijo 23,0 °C / 70 % a un valor real, y el de afuera estuvo conectado al revés y se calentó. El detector puede
  estar viendo ese salto como «un punto que se calienta».
- **Hecho cuando:** sabés qué columna dispara las alertas (escribilo en el commit), y el detector ignora los primeros
  minutos después de que un sensor aparece o salta de golpe, **sin** esconder un calentamiento lento de verdad.
  Agregá un caso de prueba con un calentamiento lento que SÍ tiene que avisar. Los 5 tests pasan.

### B3 · `registrar.py` guarda si el sensor es real · ~30 min
- **Qué pasa:** el CSV no guarda `abOk`, `arOk` ni `afFuente`. Por eso la IA tiene que adivinar si «arriba» es real
  mirando si el número varía (`sensores.arriba_real()`).
- **Hecho cuando:** el CSV tiene 3 columnas nuevas **al final** (`abOk,arOk,afFuente`), un CSV viejo sin ellas se
  sigue leyendo igual, y `sensores.arriba_real()` usa `arOk` cuando está. Probalo con `servidor_falso.py`.

### B4 · «Anoche» en la IA · ~1 h (después de B3)
- **Qué:** que el 8082 mande una clave nueva `"anoche"` con lo que calcula `ia/ahorro_serie.py` sobre la serie de la
  noche (22:00-06:00): horas que ventiló la regla, horas del temporizador a ciegas, kWh de cada uno.
- **Ojo:** si la noche no está completa, manda `"anoche": null`. Nunca un número parcial como si fuera la noche entera.
- **Hecho cuando:** `servidor_ia.py` la manda, hay test, y mañana a las 7 sale sola sin correr nada a mano.

---

## Lado DISEÑO (`tablero/`)

### D1 · Proyector y celular · ~30 min
- Abrí las 3 pestañas en **1280×800** (el proyector), **1920×1080** y **celular 390×844** (F12 → modo dispositivo),
  en claro y oscuro.
- **Hecho cuando:** nada se corta a la derecha, nada se encima y las tarjetas de los 3 sensores se leen a 2 metros
  en el proyector. Mandá capturas de antes y después en el PR.

### D2 · Las fuentes que no cargan · ~15 min
- **Qué pasa:** `tablero.html` (líneas 43-46) pide `Inter` desde `../../decks/silo-pitch/fonts/`, una carpeta que no
  está en este repo: 4 errores 404 en la consola cada vez que abre.
- **Hecho cuando:** 0 errores en la consola. O sacás los `@font-face` (queda la letra del sistema), o copiás las
  fuentes Inter a `tablero/fuentes/` (licencia OFL: se puede).

### D3 · El gemelo con la misma cara que el tablero · ~45 min
- `tablero/gemelo.html` tiene otros colores y otra letra. Que use la misma paleta y los mismos colores de estado
  (verde bien · amarillo atento · rojo actuar, siempre con ícono y palabra).
- Un botón en cada página que lleve a la otra.
- **No cambies** cómo lee los datos: el gemelo solo mira, no manda órdenes (hoy: 0 envíos por WebSocket).

### D4 · Panel «Anoche» en la pestaña Silo · ~30 min (cuando esté B4)
- Una tarjeta chica: «Anoche: la regla ventiló N h · el temporizador habría ventilado 8 h · ahorro N kWh».
- Mientras `"anoche"` sea `null`: «Todavía no hay una noche medida». Nunca un número de ejemplo.

---

## Cuando termines una

1. `git push` de tu rama.
2. Avisale a Daniel por el grupo: «Listo B1» (o la que sea) y una captura si es de diseño.
3. Seguí con la siguiente de tu lado.

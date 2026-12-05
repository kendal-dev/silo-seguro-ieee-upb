# ia/ — la IA del silo (solo informa, solo puede frenar)

1. `magnus.py` — la regla del aire copiada del firmware (humedad absoluta, rocío, `aire_sirve`, `necesita_ventilar`). Test: `python test_magnus.py`.
2. `registrar.py` — cliente de `ws://localhost:8081`; guarda cada lectura en `datos/serie-AAAA-MM-DD.csv`. Correr aparte, Ctrl+C para cortar.
3. `clima.py` — pronóstico de Open-Meteo (`datos/clima-*.json`, `--bajar` para uno nuevo): hora por hora, ¿el aire de afuera secaría? `python clima.py [T HR]`.
4. `sensores.py` — rectas sobre los últimos 10 min del CSV: punto caliente (abajo sube > 1 °C/h y afuera no) y cuándo la HR de abajo pasa el 70 %.
5. `plan.py` — junta 3 + 4 en `datos/plan-24h.json` (24 horas: clima_seca, sensores_seca, acuerdo fuerte/punteado/no).
6. `servidor_ia.py` — WebSocket en el 8082: recalcula y manda el plan cada 10 s al Quest y al tablero. No toca el 8081 (solo lo lee como cliente).
6b. 🆕 05/12 `decisiones.py` — la clave `"decisiones"` del JSON del 8082, para AYUDAR A DECIDIR al operador: riesgo (verde/amarillo/rojo), ventanas en que el aire seca, recomendación, energía (5500 W ≈ ventilador de 7,5 HP, configurable), ahorro contra un temporizador a ciegas de 8 h nocturnas (22:00-06:00), punto caliente, `por_que` (desde el `estado` del ESP32) y `explicacion` (Ollama qwen2.5:3b con todos sus números validados contra los datos; si falla, tarda >8 s o inventa una cifra → plantilla; `explicacion_fuente` dice cuál; se cachea hasta que cambien riesgo, estado o ventanas). Lee la última lectura EN VIVO del 8081 (3 s de espera); si no responde, la última fila del CSV. `python decisiones.py` lo imprime; test: `python test_decisiones.py`.
6c. Los CSV con `falso` en el nombre (p. ej. `serie-2026-12-05-falso.csv`, lo del servidor falso hasta las 10:43) no los lee nadie: así no se mezclan con la placa real.
7. Orden: servidor_falso.py o puente_usb.py → registrar.py → servidor_ia.py (o plan.py una vez).
8. sensores_seca = el pronóstico corregido con lo que mide hoy el sensor de afuera.
9. Solo Python estándar + websockets. Sin internet anda todo menos `--bajar`.
10. El plan no prende nada: la regla del ESP32 manda. `decisiones` tampoco: informa y aconseja.

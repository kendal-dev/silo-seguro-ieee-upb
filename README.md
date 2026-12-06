# Silo Inteligente · Silo Seguro

**SekaiXR Labs · IEEE UPB Hackathon 4.0 · 5 y 6 de diciembre de 2026 · Santa Cruz, Bolivia**

Un silo de grano que **decide cuándo ventilar**, te deja **ver adentro sin entrar** y **frena si hay peligro**.
Sensores adentro y afuera, un ESP32 que decide cada 2 s, un tablero web que explica cada decisión, un Meta Quest 3
con rayos X del silo y una IA local que predice la humedad y frena si la cámara ve a alguien.

> La IA solo puede frenar el ventilador, nunca prenderlo.

- **Pitch en línea:** https://kendal-dev.github.io/silo-seguro-ieee-upb/ (versión pública, sin videos)
- **Preguntas y respuestas del pitch:** [`docs/pitch/PREGUNTAS-V2.md`](docs/pitch/PREGUNTAS-V2.md)
- **Estado más reciente:** [`docs/VUELTA-1200.md`](docs/VUELTA-1200.md)

## Los tres ejes

| Eje | Qué hace |
|---|---|
| **Monitoreo y control de procesos** | 3 DHT22 (abajo, arriba y afuera del grano). El ESP32 compara el agua del aire de adentro con la de afuera (fórmula de Magnus) y decide cada 2 s. El tablero dice **por qué** decidió. El Quest 3 muestra las capas del silo y los 3 valores. |
| **Eficiencia energética** | Ventila solo si el aire de afuera seca el grano. La IA predice la humedad del grano con la serie de la placa y calcula cuánto se ahorra contra un temporizador a ciegas. |
| **Seguridad industrial** | Puerta abierta: el ventilador va a 0 %. Si la cámara ve a una persona adentro, la IA frena el ventilador. Nunca lo prende. |

## Lo medido (no estimado)

| Qué | Resultado | De dónde |
|---|---|---|
| Decisión de la placa | cada 2 s | firmware, `firmware/silo_seguro/silo_seguro.ino` |
| Noche del 05/12 al 06/12 | 475 min con dato: la placa bloqueó 422 min; un temporizador a ciegas habría metido 6,08 h de aire más húmedo que el grano | `python ia/ahorro_serie.py --anoche` |
| Predicción de la humedad del grano | error medio de 0,61 / 0,80 / 0,50 puntos de HR a 30 / 60 / 120 min (método «promedio 3 h»). A 6 h todavía no está validada | `python ia/validar_prediccion.py --resumen` |
| Puerta abierta | la pantalla marca «PUERTA 0 %» | foto `docs/pitch/foto-placa-puerta.jpg` (05/12) |
| Cámara de seguridad | ~2,9 s por foto, modelo local sin internet | `herramientas/vision_persona.py` |
| Pruebas de la IA | 8 de 8 pasan (06/12 11:58) | `ia/test_*.py` |
| Series medidas | 05/12 y 06/12 | `ia/datos/serie-2026-12-05.csv`, `ia/datos/serie-2026-12-06.csv` |

## Cómo está armado

```
sensores (DHT22 abajo, arriba y afuera) → ESP32 (decide cada 2 s, mueve el ventilador, lee la puerta)
   → JSON cada 2 s por WebSocket
   → tablero web y Meta Quest 3
   ← órdenes: {"cmd":"manual","duty":N} · {"cmd":"auto"} · servo · lcd · rgb · tono (lista en tablero/LEEME-tablero.md)
```

## Cómo correrlo

| Puerto | Qué | Cómo |
|---|---|---|
| 8081 | La placa (ESP32 por USB → WebSocket) | `python -I herramientas\puente_usb.py COM7 8081` |
| 8082 | La IA (plan, riesgo, ahorro, explicación) | desde `ia\`: `python -u servidor_ia.py` |
| 8083 | La cámara de seguridad | `python -u herramientas\vision_persona.py --camara "DroidCam Video"` |
| 8795 | El tablero | `python -m http.server 8795 --bind 127.0.0.1` desde la raíz → `http://localhost:8795/tablero/tablero.html` |
| 8794 | El pitch | `python -m http.server 8794 --bind 127.0.0.1 --directory docs` → `http://localhost:8794/pitch/pitch-v2.html` |

Levantar todo de una: `herramientas\arrancar.ps1`. Ver qué falta: `python -I herramientas\diagnostico.py`.
Ver si los scripts del Quest compilan sin abrir Unity: `python -I herramientas\compilar_quest.py` (termina en `ERRORES: 0`).

| Carpeta | Qué va |
|---|---|
| `firmware/` | El ESP32 |
| `tablero/` | El tablero web |
| `herramientas/` | Puente USB (el ESP32 por cable en `ws://localhost:8081`) y servidor de datos falso |
| `quest/` | La escena del Meta Quest 3 (Unity) |
| `ia/` | La serie de los sensores, el modelo y el pronóstico del clima |
| `docs/` | Pitch, fotos y videos |

Las carpetas se van creando a medida que se construye cada parte.


## Documentación

| Tema | Dónde |
|---|---|
| Pitch (3:00, se arma con `python -I generar-v2.py`) | [`docs/pitch/`](docs/pitch/): `v2.plantilla.html`, [`GUION-V2.md`](docs/pitch/GUION-V2.md), [`PREGUNTAS-V2.md`](docs/pitch/PREGUNTAS-V2.md), [`video/`](docs/pitch/video/) |
| Circuito | [`docs/circuito/`](docs/circuito/): esquemático, conexión completa, armado por etapas, esquema del proceso |
| Maqueta física | [`docs/maqueta/`](docs/maqueta/): guía 3D y hojas para cortar |
| Finanzas | [`docs/finanzas/finanzas.html`](docs/finanzas/finanzas.html) |
| La IA | [`ia/LEEME.md`](ia/LEEME.md) |
| El tablero | [`tablero/LEEME-tablero.md`](tablero/LEEME-tablero.md) |
| La cámara | [`herramientas/LEEME-vision.md`](herramientas/LEEME-vision.md) |
| Bitácora del evento, con hora | [`BITACORA.md`](BITACORA.md) y los estados `docs/VUELTA-*.md` (el último: [`VUELTA-1200.md`](docs/VUELTA-1200.md)) · tareas por persona: `docs/TAREA-*.md` |

## Si la placa falla en la demo

Se repite la serie que la placa **midió de verdad** (no un guion inventado), y todo la muestra como repetición:

```
python herramientas/servidor_falso.py --repetir ia/datos/serie-2026-12-05.csv --desde 16:38 --velocidad 5
```

- Cerrar antes el puente (`puente_usb.py`): los dos usan el puerto 8081.
- El Quest dice «REPETICIÓN 16:38 (no es en vivo)», la IA empieza con «REPETICIÓN de lo que midió la placa a las…»,
  el tablero muestra un cartel amarillo y el visor no deja registrar rondas. `registrar.py` no guarda esos datos.
- Decirlo en voz alta: «esto es lo que midió la placa hoy a las 15:40».

## Originalidad

Lo que trajimos hecho antes del evento y lo que hicimos acá está en [`DECLARACION.md`](DECLARACION.md).
Cada paso se registra con su hora en [`BITACORA.md`](BITACORA.md) y en el historial de commits.

## Equipo · SekaiXR Labs

| Quién | Se encarga de |
|---|---|
| **Daniel Lozano** | IA, hardware y XR: integra el sistema (`quest/`, `ia/`) |
| **Denzel** | Electrónica, firmware y modelo de negocio (`firmware/`) |
| **José Miguel** | Backend, datos, dashboards, diseño y maqueta (`tablero/`) |
| **Orlando** | Investigación, control de procesos y validación de datos |

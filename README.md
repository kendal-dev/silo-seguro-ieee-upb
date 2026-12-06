# Silo Seguro

**SekaiXR Labs · IEEE UPB Hackathon 4.0 · 5 y 6 de diciembre de 2026 · Eje 01: monitoreo y control de procesos**

Un silo de grano que ventila solo cuando el aire de afuera de verdad lo seca. Los sensores miden el grano y el
aire exterior, el ESP32 decide, y el Meta Quest 3 muestra el interior del silo con rayos X.

> La IA solo puede frenar. La seguridad la da el cable.

## Cómo está armado

```
sensores (DHT22 abajo, arriba y afuera) → ESP32 (decide cada 2 s, mueve el ventilador, lee la puerta)
   → JSON cada 2 s por WebSocket
   → tablero web y Meta Quest 3
   ← órdenes: {"cmd":"manual","duty":N} · {"cmd":"auto"} · servo · lcd · rgb · tono (lista en tablero/LEEME-tablero.md)
```

## Por dónde entrar

| Si sos… | Abrí primero |
|---|---|
| Cualquiera, para saber cómo está todo | [`docs/VUELTA-0430.md`](docs/VUELTA-0430.md): estado medido a las 04:28 del domingo, lo nuevo (pitch v2, firmware, IA validada, visor con manos) y lo que falta con dueño. 🗄️ Antes: [`docs/VUELTA-2200.md`](docs/VUELTA-2200.md) · [`docs/VUELTA-2100.md`](docs/VUELTA-2100.md) (contratos del 8082 y de la ronda) · [`docs/VUELTA-1700.md`](docs/VUELTA-1700.md) |
| **Denzel** (electrónica) | [`docs/TAREA-DENZEL-ELECTRONICA.md`](docs/TAREA-DENZEL-ELECTRONICA.md) y [`docs/circuito/conexion-completa.html`](docs/circuito/conexion-completa.html) |
| **Miguel** (backend y tablero) | [`docs/TAREA-MIGUEL-NOCHE.md`](docs/TAREA-MIGUEL-NOCHE.md) y [`tablero/LEEME-tablero.md`](tablero/LEEME-tablero.md) |
| **Daniel** (XR e IA) | [`docs/VUELTA-0430.md`](docs/VUELTA-0430.md) §2 y §3 (qué cambió y cómo probarlo en el visor) y [`ia/LEEME.md`](ia/LEEME.md) |
| **José Miguel** (maqueta) | [`docs/maqueta/maqueta-3d-v3.html`](docs/maqueta/maqueta-3d-v3.html): la guía 3D por etapas para armar la maqueta real (06/12). 🗄️ Antes: `maqueta-3d-v2.html` |
| **Orlando** (contacto del mentor de soya) | [`docs/pitch/MENTOR-SILO-SOYA.md`](docs/pitch/MENTOR-SILO-SOYA.md) §2-ter |
| La mentora de finanzas | [`docs/finanzas/finanzas.html`](docs/finanzas/finanzas.html) |
| El mentor de silos de soya | [`docs/circuito/esquema-proceso.html`](docs/circuito/esquema-proceso.html) (esquema eléctrico, proceso, análisis dinámico, gases, XR en la ronda) y [`docs/pitch/MENTOR-SILO-SOYA.md`](docs/pitch/MENTOR-SILO-SOYA.md) |
| El pitch y el video | [`docs/pitch/`](docs/pitch/): guion, preguntas del jurado, video de la demo |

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

## Equipo

SekaiXR Labs, desde el sáb 05/12 a la noche:

| Quién | Se encarga de |
|---|---|
| **Daniel Lozano** | El XR (`quest/`) y la IA (`ia/`) |
| **Denzel** | Toda la electrónica: el circuito, la placa y el firmware (`firmware/`) |
| **José Miguel** | Los componentes (llegó con los de su lista el 05/12, 17:00), la maqueta física y el diseño del tablero (`tablero/`) |
| **Orlando** | El contacto con el mentor de silos de soya |

🗄️ Antes decía: «Daniel Lozano (visor y regla de control) · Denzel (firmware) · Luis Miguel (tablero)».
🗄️ A las 17:15 decía: «Daniel: el XR · José Miguel: los componentes, el backend (`ia/`) y el diseño del tablero».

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
   ← órdenes: {"cmd":"manual","duty":N} · {"cmd":"auto"}
```

| Carpeta | Qué va |
|---|---|
| `firmware/` | El ESP32 |
| `tablero/` | El tablero web |
| `herramientas/` | Puente USB (el ESP32 por cable en `ws://localhost:8081`) y servidor de datos falso |
| `quest/` | La escena del Meta Quest 3 (Unity) |
| `ia/` | La serie de los sensores, el modelo y el pronóstico del clima |
| `docs/` | Pitch, fotos y videos |

Las carpetas se van creando a medida que se construye cada parte.

## Originalidad

Lo que trajimos hecho antes del evento y lo que hicimos acá está en [`DECLARACION.md`](DECLARACION.md).
Cada paso se registra con su hora en [`BITACORA.md`](BITACORA.md) y en el historial de commits.

## Equipo

SekaiXR Labs: Daniel Lozano (visor y regla de control) · Denzel (firmware) · Luis Miguel (tablero).

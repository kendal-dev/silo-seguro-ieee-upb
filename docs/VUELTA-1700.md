# Vuelta de las 17:00 · sáb 05/12 · IEEE UPB 4.0

Estado medido con la placa conectada (COM7 → puente 8081), no declarado.

## 0. Quién hace qué desde las 17:15 (decidido por Daniel)

- **Denzel:** toda la electrónica (circuito, placa, firmware). Sus tareas: `docs/TAREA-DENZEL-ELECTRONICA.md`.
- **Daniel:** probar a fondo el XR (Quest).
- **José Miguel:** llegó a las 17:00 con los componentes nuevos (los 2 DHT22, resistencias, diodos, fin de carrera,
  balde, malla). Sigue con backend y diseño del tablero: `docs/TAREA-MIGUEL-NOCHE.md`.
- Manual del tablero web: `tablero/LEEME-tablero.md`.
- 17:10: el servo quedó **separado del ventilador** (firmware cargado y probado: con el ventilador al 100 % el servo
  queda en 0°; con la orden `servo` se mueve solo). Volver atrás: `COMPUERTA_CON_VENTILADOR 1`.

## 1. Qué anda

| | Pieza | Estado real |
|---|---|---|
| ✅ | **3 DHT22** (abajo D4, arriba D16, afuera D17) | Los 3 leen (≈ 19,7 · 20,0 · 21 °C). El de afuera estuvo conectado al revés y se calentó; reconectado, se enfrió solo y sigue leyendo. |
| ✅ | **Puerta** (D23) | Cerrada = 3V3 en D23. Probada con el pulsador. |
| ✅ | **Pantalla LCD** | Orden nueva `{"cmd":"lcd","txt":"..."}`: probada, muestra el texto 6 s. |
| ✅ | **Servo = compuerta** (D13, batería de 6 V) | Desde las 17:10 se mueve **solo con la orden `servo`** (pestaña Pruebas). Con la puerta abierta se cierra. 🗄️ Decía: «se abre a 90° solo cuando el ventilador anda». |
| ✅ | **Señal del ventilador** (D5) | La placa informa duty 30 · 60 · 100 al pedirlo. |
| ⬜ | **Ventilador girando** | No gira todavía. Sospechas: GND común de la batería de 9 V, la 9 V sin fuerza para un ventilador de 12 V. Ver `docs/circuito/conexion-completa.html`. |
| ✅ | **Tablero** | 3 pestañas: Silo · Pruebas · 🎄 Navidad (teclas 1-3). |
| ⬜ | Cámara 8083 | Apagada. |

## 2. Archivos nuevos de la tarde

- `docs/circuito/conexion-completa.html`: todo el circuito con las 3 fuentes (USB, 6 V para el servo, 9 V para el
  ventilador), con lista cable por cable.
- `docs/finanzas/finanzas.html`: materiales con total, costo en un silo real, cómo lo ofrecemos y ahorros.
  Faltan los precios que se pagaron (casillas amarillas).
- `herramientas/probar_ventilador.py` y `herramientas/prueba_por_turnos.py`.
- `docs/TAREA-MIGUEL-NOCHE.md`: tareas de backend y de diseño para Miguel.

## 3. Lo que falla y ya tiene dueño

- `ia/test_sensores.py` falla: 29 alertas entre 15:49 y 15:54 (cuando se conectaron los DHT22). → Miguel, B2.
- La IA escribe «arriba -0.9 °C» (es la diferencia con abajo, no la temperatura). → Miguel, B1.
- 4 errores 404 de fuentes en el tablero. → Miguel, D2.

## 4. Sigue

1. Que gire el ventilador (batería directo al ventilador, después GND común).
2. **19:00:** el video de la demo (`docs/pitch/VIDEO-DEMO.md`).
3. De noche: placa y `registrar.py` andando. Domingo 7:00: `ia/ahorro_serie.py` y el número al guion.

# Denzel · dueño de la electrónica · desde el sáb 05/12, 17:15

**Desde ahora la placa, el circuito y el firmware son tuyos.** Daniel se dedica a probar el XR (Quest) y Miguel al
backend y al tablero (`docs/TAREA-MIGUEL-NOCHE.md`). Si algo de la placa falla, lo decidís vos.

**Repo:** https://github.com/kendal-dev/silo-seguro-ieee-upb · `git pull` antes de empezar.
**El circuito entero:** `docs/circuito/conexion-completa.html` (doble clic). Tiene la lista cable por cable con casillas.
**Estado medido a las 17:00:** `docs/VUELTA-1700.md`.

## Cómo está hoy (medido con la placa)

| | Pieza | Estado |
|---|---|---|
| ✅ | 3 DHT22 (abajo D4 · arriba D16 · afuera D17) | Leen los 3. El de afuera estuvo **al revés y se calentó**; reconectado, lee bien. Revisá que siga frío al tacto |
| ✅ | Pantalla LCD I2C (SDA D32 · SCL D33 · VCC a VIN) | Anda. Prueba: pestaña Pruebas del tablero → «Mostrar en pantalla» |
| ✅ | Servo (señal D13, alimentado con la batería de 6 V) | Anda. **Desde las 17:10 va separado del ventilador:** solo se mueve con la orden `servo` |
| ✅ | Puerta (D23, fin de carrera C → 3V3, NO → D23, 10 kΩ a GND) | Anda: cerrada = 3V3 en D23 |
| ✅ | Señal del ventilador (D5) | La placa saca 30 · 60 · 100 % cuando se pide |
| 🔴 | **El ventilador no gira** | La señal sale, el motor no se mueve. Es la tarea 1 |

José Miguel llegó a las 17:00 con los componentes de su lista (los 2 DHT22, resistencias, diodos, fin de carrera, balde,
malla). La lista está en `docs/TRASPASO-1440.md` y, con precios para completar, en `docs/finanzas/finanzas.html`.

## Tareas, en orden

### 1 · Que gire el ventilador 🔴
1. **Batería de 9 V directo al ventilador** (rojo a +, negro a −), sin el circuito.
   - Si **no gira** o apenas zumba: la 9 V no tiene fuerza para un ventilador de 12 V. Pedí la **fuente regulable del
     laboratorio en 12 V** (o un cargador de 12 V DC de al menos 0,5 A) y usala en lugar de la 9 V.
   - Si **gira**: el problema está en el circuito. Seguí.
2. **GND común:** el − de la batería unido a la línea − del ESP32. Es lo que más falta.
3. **TIP31C de frente** (letras hacia vos): B · C · E. D5 → 220 Ω → B · C → negro del ventilador · E → − de la batería.
4. **Diodo 1N4007** en paralelo al ventilador: raya al + de la batería, la otra pata a C. **Si algo calienta, al revés.**
5. Probar: `python -I herramientas\probar_ventilador.py` (pregunta s/n en cada paso y dice qué medir con el tester).

### 2 · Revisar todo contra el diagrama
- Abrí `docs/circuito/conexion-completa.html` y marcá cada cable. Las 3 reglas de arriba de la página son obligatorias:
  **todos los − juntos · el + de las baterías nunca toca la placa · si algo calienta, desconectar**.

### 3 · Prueba completa por turnos
- `python -I herramientas\prueba_por_turnos.py`: luces y sonido → servo → ventilador. Si dice que la placa «dejó de
  mandar», el ESP32 se reinició por corriente: revisá que el servo vaya a la batería de 6 V y no a VIN.

### 4 · Dejar la placa armada para el video de las 19:00
- Todo pegado al balde con silicona y precintos, sin cables sueltos que se vean en cámara.
- Guion del video: `docs/pitch/VIDEO-DEMO.md`.

### 5 · De noche
- Placa conectada, el puente y `ia\registrar.py` andando toda la noche (guardan la serie para el ahorro del domingo).
- Si el COM7 se cuelga («semaphore timeout»): desenchufar y enchufar el USB, cerrar la ventana del puente y abrirla de nuevo.

## Cómo se trabaja la placa

| Qué | Cómo |
|---|---|
| Levantar todo | `herramientas\arrancar.ps1` (puente 8081, IA 8082, clima de afuera) |
| Ver si todo anda | `python -I herramientas\diagnostico.py` (~7 s) |
| Cargar el firmware | **Primero cerrar la ventana del puente** (ocupa el COM7). Desde `firmware\`: `arduino-cli compile --upload --fqbn esp32:esp32:esp32 -p COM7 silo_seguro`. Después, abrir el puente de nuevo: `python -I herramientas\puente_usb.py COM7 8081` |
| Probar piezas a mano | `tablero\tablero.html` → pestaña **Pruebas** (tecla 2) |
| Servo con el ventilador otra vez | En el `.ino`, `#define COMPUERTA_CON_VENTILADOR 1` y cargar |

## Reglas que siguen
- **Nada de 220 V.**
- **La IA puede frenar el ventilador, nunca prenderlo.**
- Con la puerta abierta, el ventilador queda en 0 % y el servo cerrado: no se toca.
- No tocar `quest/` (es de Daniel) ni los nombres de los campos del JSON (los leen el tablero, el Quest y la IA).
- Commits en tu rama `denzel-electronica` o directo a `main` si Daniel te lo dice, con mensajes en español que digan qué cambió.

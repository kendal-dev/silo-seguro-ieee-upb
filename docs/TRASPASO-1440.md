# Traspaso · sáb 05/12 14:40 · para el chat nuevo

Escrito al cerrar el chat largo del sábado: se terminó el límite. **Un chat nuevo arranca leyendo este archivo.**

## Dónde está todo
- **Repo:** `C:\Users\kevin\silo-seguro-ieee-upb` (GitHub `kendal-dev/silo-seguro-ieee-upb`, privado). Todo está subido.
- **Unity:** `C:\Users\kevin\ieee-entorno\silo-quest` (Unity 6000.4.6f1). La copia del repo está en `quest/Assets/SiloSeguro` y las dos tienen que quedar iguales.
- **Qué hay hecho, en detalle:** `docs/VUELTA-1330.md`, `docs/VUELTA-1430.md` y `BITACORA.md`.
- **Pitch:** `docs/pitch/` (guion de 3:00, deck de 14 láminas, `VIDEO-DEMO.md`, `PREGUNTAS-JURADO.md`).
- **Tareas de Luis Miguel:** `docs/TAREA-LUIS-MIGUEL-TABLERO.md` y `C:\Users\kevin\Downloads\tareas-luis-miguel.md`.

## Estado a las 14:40
- **Placa:** el ESP32 aparece en COM7 (CP210x), pero **el puente del 8081 está caído**. A las 14:03, abrir COM7 daba «semaphore timeout», así que hay que **reenchufar el USB**.
- **Qué corre:** Ollama (11434) y la IA (8082). Visión (8083) y `registrar.py` no corren.
- **Para reiniciar:**
  1. `python -I herramientas\puente_usb.py COM7 8081`
  2. `ia\registrar.py`
  3. `python -I herramientas\diagnostico.py`
  4. Si no, todo junto con `herramientas\arrancar.ps1`.
- 🔴 **pyserial no está instalado para el `python` del PATH.** Probar el puerto con el puente, no con `import serial` suelto.
- **Firmware cargado:** lee el afuera del clima (`afFuente`), acepta la orden `persona` y tiene la regla Magnus. El PWM del ventilador va por D5 a 25 kHz, 8 bits: 80 % en automático, 60 % por defecto en manual.

## Electrónica: decisiones de hoy
- **Ventilador:** 40 mm, 12 V, 2 cables. **Se maneja con el TIP31C que ya tenían.** No hace falta MOSFET.
  - TIP31C de frente: **B** (izquierda) va a D5 por **220 Ω**, con una de **10 kΩ de B a GND**. **C** (medio) va al negro del ventilador. **E** (derecha) va a GND.
  - El rojo del ventilador va a +12 V.
  - El 1N4007 va en paralelo al ventilador, con la raya del lado del +12 V.
  - **El GND del ESP32 y el del cargador, unidos.**
  - 🔴 **No usar 1 kΩ en la base:** el ventilador gira flojo.
- **El L7808CV que encontraron es un regulador de 8 V, no sirve para esto.** Guardado, que no se conecte.
- **12 V:** el cargador de Daniel sirve si es DC, de 12 V y da al menos 0,5 A. **Va en una protoboard aparte**, y entre las dos pasan solo 3 cables:
  1. GND con GND.
  2. D5, por la de 220 Ω, a la base.
  3. La puerta a D23, solo por el divisor de 33k/10k. Si el cargador marca más de 15 V sin carga, cambiar la de 33k por una de 47k.
- **Puerta:** D23 lee «abierta» porque le falta su señal. La puerta necesita 3V3 o el fin de carrera.
- ⬜ **Pendiente de documentar:** las guías del circuito (`docs/circuito/*.html`, `ficha-proyecto.html`, `docs/pitch/index.html`, `maqueta-3d.html`) **todavía dicen MOSFET**. Hay que pasarlas al TIP31C, y lo mismo el comentario de la línea 49 del `.ino`. El código del firmware no cambia.

## Lista de compras de Luis Miguel (versión final, enviada)
1. Balde transparente de unos 19 cm arriba, 16 cm abajo y 21 cm de alto.
2. 2 DHT22.
3. 2 diodos 1N4007.
4. Resistencias: 4 de 10 kΩ, 4 de 220 Ω, 2 de 33 kΩ y 1 de 47 kΩ.
5. Un fin de carrera.
6. Malla mosquitero de 30 × 30 cm.
7. Un cúter.
8. 3 barras de silicona.

**Si sobra plata:** un jack DC hembra de 5,5 mm, un muñequito de 3 a 5 cm y soya.

**Sin MOSFET ni fuente.** Los precintos y la cinta doble faz ya los tenían.

## Lo que falta (en orden)
1. **Placa:** reenchufar el USB, levantar el puente y `registrar.py`, y correr el diagnóstico.
2. **Denzel:** armar el ventilador con el TIP31C en la protoboard de 12 V, y la puerta.
3. **Quest:** Daniel hace Ctrl+S y Silo → 4 (build), y mira en el visor:
   - el panel de decisiones;
   - el aviso de PERSONA DENTRO;
   - la palanca (agarrar con grip: arriba es manual, abajo es automático);
   - la calibración (clic del joystick izquierdo 1 s, gatillo derecho para fijar);
   - el tamaño real ×30 (joystick izquierdo arriba 1 s).

   Nada de esto se vio todavía en el visor.
4. **Visión** con el balde y el muñequito: primero con `--seco`, después sin.
5. Pasar las guías del circuito al TIP31C (ver arriba).
6. **Luis Miguel:** el tablero, los segundos de aviso y las fotos. Ver su archivo.
7. **19:00:** el video de la demo (`docs/pitch/VIDEO-DEMO.md`).
8. **De noche:** dejar la placa y `registrar.py` andando. **Domingo a las 7:** correr `ia/ahorro_serie.py` y poner el número del ahorro en el guion.
9. Invitar a Denzel y a Luis Miguel al repo cuando pasen su usuario de GitHub.

## Reglas que siguen valiendo
- Responder solo en español.
- Commits solo como `kendal-dev` (lozano.daniel.dev@gmail.com), **sin Co-Authored-By ni firmas de IA**, en partes.
- **Máximo 3 agentes a la vez.**
- **Nada de 220 V.**
- **No subir `Assets/Resources/DevAgentSettings.asset`** (tiene un token de Meta).
- **No tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto.** Los componentes nuevos se arrancan solos con `RuntimeInitializeOnLoadMethod` y se registran en ArmarSilo.cs.
- Compilar sin abrir Unity: `dotnet csc` con los `.rsp`.
- Cargar firmware: `arduino-cli compile --upload --fqbn esp32:esp32:esp32 -p COM7`. Con `upload` solo, reusa un build viejo.
- **La IA puede frenar el ventilador, nunca prenderlo.**
- No inventar cifras.
- Lo previo al evento va declarado.
- Fotos sin caras.
- Los instaladores los corre Daniel.

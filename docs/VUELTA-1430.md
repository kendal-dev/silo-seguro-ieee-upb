# Vuelta de las 14:30 · sáb 05/12 · IEEE UPB 4.0

Revisión de los tres trabajos en paralelo (gemelo web, Quest, IA local). Sin commits.

## 1. Qué hay nuevo

| | Pieza | Estado real |
|---|---|---|
| ✅ | **Gemelo web** `tablero/gemelo.html` | Abre, 0 errores JS, **no manda ninguna orden** (medido: 0 envíos por WebSocket). Demo `?demo=1` pasa las 4 fases. Con la placa real se lo vio funcionar durante el desarrollo; en la revisión de las 14:00 la placa **no mandaba datos** (sale «Sin placa»). |
| ✅ | **IA del grano** (`ia/prediccion.py`) en el 8082 | Llega `prediccion_grano`. Hoy confianza **baja**: la recta erró 3,48 puntos y la persistencia 2,47, así que **manda la persistencia** (la HR de ahora). |
| ✅ | **Diagnóstico** `herramientas/diagnostico.py` | Corre en ~7 s y dice qué falta antes de grabar. |
| ✅ | Tests de `ia/` | Los 5 pasan (correrlos **sin** `-I`, desde `ia/`). |
| ✅ | `arrancar.ps1` | Parsea con 0 errores. No se ejecutó entero. |
| ⬜ | **Palanca** (Quest) | Compila 0 errores. **Nunca probada en el visor.** |
| ⬜ | **Gemelo anclado al balde** (Quest) | Compila 0 errores. **Nunca probado en el visor.** |
| ⬜ | Cámara 8083 | Apagada todo el tiempo. |

🔴 **Lo que estaba caído a las 13:58 (diagnóstico):** placa 8081 no conecta · visión 8083 apagada ·
`registrar.py` sin escribir hace 5 min (mirá su ventana). IA 8082 y Ollama, bien. RAM libre 2,5 GB.

## 2. Gemelo web

- Abrir `tablero/gemelo.html` (doble clic o desde el tablero). Lee 8081, 8082 y 8083 solo.
- Sin placa a mano: `gemelo.html?demo=1` (dice «DEMO · simulación, no es la placa»).
- Con la placa por WiFi: `gemelo.html?esp=ws://192.168.4.1:81`.
- Se gira con el mouse o el dedo. Solo mira: no prende nada.

## 3. Quest: botones exactos

| Qué | Visor | Editor |
|---|---|---|
| Agarrar la palanca | **Grip** (costado) con la punta del control a ≤ 8 cm de la bolita · con la mano: **pellizco** cerca | P |
| Palanca arriba | ventilador 100 % manual + compuerta 90° (renueva cada 90 s) | |
| Palanca abajo | automático + compuerta 0° | |
| Calibrar el silo (o cancelar) | **Joystick izquierdo apretado 1 s** | C 1 s |
| Fijar el silo | apoyar la punta del control derecho en la mesa, pegada al balde por delante, apuntando al centro → **apretar y soltar el gatillo derecho** | Enter |
| Tamaño real (×30) ↔ maqueta | **Joystick izquierdo arriba 1 s** | T 1 s |

- Con la **puerta abierta** la palanca baja sola y no arranca nada.
- Mientras calibrás, el gatillo NO prende el ventilador (ControlesPrueba se apaga y vuelve al fijar).
- La pose queda guardada; si recentrás el Quest o cambiás el Guardian, calibrá de nuevo.
- ⚠ La perilla (joystick derecho) y la palanca mandan órdenes por separado: usá una sola a la vez.

## 4. Al jurado, en 2 frases

«Esto es un gemelo digital: la misma maqueta, a escala, alimentada en vivo por los sensores de la placa y por la IA local; lo que ves pasar acá es lo que está pasando en el balde.
Y en el visor el silo virtual se calibra encima del balde real, así que se ve adentro del grano sin abrirlo — y la IA solo aconseja o frena, la física es la que prende el ventilador.»

## 5. Próximos pasos, en orden

1. Levantar la **placa 8081** (cable USB / `arrancar.ps1`) y mirar la ventana de **registrar.py**.
2. Abrir la **visión 8083**: `python -I herramientas\vision_persona.py --seco`.
3. Correr `python herramientas\diagnostico.py` hasta que no diga «FALTA».
4. Unity: dejar que importe `PalancaSilo.cs` y `GemeloBalde.cs`, build al Quest y **probar palanca y calibración** (10 min).
5. Abrir `gemelo.html` con la placa viva y grabar el clip.
6. Si preguntan por la predicción: hoy manda la persistencia; la curva de 6 h es solo la pendiente extendida.

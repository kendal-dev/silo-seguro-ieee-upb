# Vuelta de las 04:30 · dom 06/12 · IEEE UPB 4.0

> 🗄️ **Reemplazada a las 06:40 por [`VUELTA-0640.md`](VUELTA-0640.md)** (no hay TIP31C: cambió el plan del ventilador). Se conserva: su §5-bis cuenta lo de 04:30 a 06:40.

Lo medido o probado, no lo planeado. Reemplaza a [`VUELTA-2200.md`](VUELTA-2200.md) como punto de entrada (aquella se
conserva: cuenta lo que era cierto a las 22:13).

**Plazos:** código congelado **domingo 12:00** · Demo Day **14:00** · pitch 3:00 + preguntas (la lámina 8 en bucle).
**Nombre en el pitch:** «Silo Inteligente» (solo en las láminas; el repo, el tablero y el visor siguen «Silo Seguro»).

## 0. Quién hace qué
| Quién | Se encarga de |
|---|---|
| **Daniel** | XR (Quest) e IA · presenta solo · graba y edita los videos |
| **Denzel** | Placa, circuito y firmware · carga el firmware nuevo después de las 06:00 |
| **José Miguel** | Maqueta física (con la guía 3D), backend y diseño del tablero |
| **Orlando** | Investigación y validación (el contacto con el mentor de silos de soya **no está confirmado**: no citarlo) |

## 1. Estado medido a las 04:28
| | Pieza | Estado real |
|---|---|---|
| ✅ | **Placa (8081)** | ESP32 en COM7, `puente_usb.py` corriendo (proceso aparte). Manda sin cortes salvo 03:52-03:58 (cambio de sensores). |
| ✅ | **Sensores** | Desde las 03:58: arriba (RX2) y afuera (TX2) son **DHT22 nuevos** (módulos negro y rojo; el rojo: GND · VCC · DAT). Los tres andan. **Afuera ahora es el SENSOR de la sala, no el clima de internet** (`afFuente=sensor`). |
| ✅ | **Noche medida** | 385 min con dato desde las 22:00 (hacen falta 432 de 480 a las 06:00). Toda «bloqueado». Hubo **manual 30 % de 01:02:57 a 01:05:35** (alguien lo mandó). |
| ✅ | **IA (8082)** | `servidor_ia.py` corriendo **con el código viejo**: lo nuevo de la IA (§2) entra recién si se reinicia (no se reinició: regla de Daniel). Los 8 tests pasan. |
| ⬜ | **Cámara (8083)** | Apagada. **No prenderla**: contesta «persona» siempre (auditoría). |
| 🟡 | **Firmware** | Escrito y **compilado, sin cargar**: potencia variable 50-100 %, filtro del dato basura (0,0 °C / 0,0 %) y calibración de los 3 DHT22. Lo carga Denzel **después de las 06:00** (cargar corta la noche). |
| 🟡 | **Quest** | El APK nuevo ya está compilado e instalado (Daniel, ~04:20). **Conecta a la placa por la WiFi propia del ESP32** (`ws://192.168.4.1:81`). **El QR NO anda**: el Quest no prende el tracker (`XR_ERROR_RUNTIME_FAILURE`); la configuración del proyecto está bien (Scene Required, Anchor Enabled). Se calibra **con las manos** (§3). Falta verlo con el visor puesto. |
| ✅ | **Pitch v2** | `docs/pitch/pitch-v2.html` y `.pdf` (locales: llevan las fotos del equipo y el repo es público). Se arman con `python -I exportar-v2.py`. Faltan los clips. |
| ✅ | **Maqueta 3D v3** | `docs/maqueta/maqueta-3d-v3.html`: guía por etapas para armar la real, explosión por capas, rayos X, modo lámina. |
| ⬜ | **Maqueta física** | Sin confirmar si está armada. |
| ⬜ | **Videos** | Ninguno grabado. Plan v2 en `docs/pitch/video/LEEME-video.md`. |

## 2. Lo nuevo desde las 22:15 (todo en `main`)
**Pitch y maqueta**
- `docs/pitch/v2.plantilla.html` + `generar-v2.py` + `exportar-v2.py` → pitch-v2 (8 láminas en 3:00 + bucle). Paleta sobria con color por eje (monitoreo celeste, energía amarillo, seguridad coral). `?todo=1` muestra cada lámina entera. Las fotos del equipo van en `docs/pitch/equipo/` (fuera de Git; faltan las de Daniel y Orlando).
- Lámina 3: busca los clips en `docs/pitch/video/`; si falta uno, corre la maqueta 3D con la animación.
- Frase final: «Menos rondas a ciegas, menos energía perdida, cero personas en riesgo.» (en el bucle).
- `docs/PLAN-LAMINAS-2330.md` (en `docs/pitch/`): el plan por etapas y lo que se decidió.
- `docs/maqueta/qr-silo-seguro.pdf`: el QR para imprimir (por ahora no sirve: el visor no lo lee).

**Firmware** (`firmware/silo_seguro/silo_seguro.ino`, compila, sin cargar)
- `POTENCIA_VARIABLE 1`: al ventilar, 50-100 % según cuánto seca el aire (pasos de 10; `POT_MIN 50`). `0` = 80 % fijo.
- `afueraConfiable()` rechaza datos imposibles (auditoría R-V1: la única ventilación del 05/12 fue por 0,0 / 0,0).
- `CAL_AB/AR/AF`: calibración relativa medida 04:18-04:28 (abajo −0,47 °C +4,2 % · arriba +0,17 °C −4,0 % · afuera +0,29 °C −0,1 %). Se recalcula con `ia/calibrar_sensores.py`.

**IA** (`ia/`)
- `validar_prediccion.py`: prueba la predicción con la noche medida. La recta **nunca** le ganó a la persistencia; la **vuelta al promedio de 3 h** sí (a 60 min: 3,2 vs 5,0 puntos; a 120 min: 3,3 vs 5,9). `prediccion.py` ahora prueba recta, promedio y persistencia contra la propia serie y usa la que menos erró.
- `sensores.py`: el punto caliente no alerta si abajo y arriba suben parejo (era la sala): 21 falsas alarmas de la noche → 0.
- `ahorro_serie.py --anoche`: cuenta lo que hizo la placa (bloqueado, manual) y da la frase honesta; los kWh quedan como supuestos.
- `calibrar_sensores.py`: la calibración relativa de los 3 DHT22.

**Quest** (`quest/Assets/SiloSeguro/`, copia de trabajo en `C:\Users\kevin\ieee-entorno\silo-quest\Assets\SiloSeguro`)
- `GemeloBalde.cs`: calibrar **con las manos**.
- `GemeloQR.cs` activo (QR en la base, fijo): compila, pero el tracker del Quest falla.
- `SiloWebSocket.cs`: prueba la IP del build, `ws://localhost:8081` (USB con `adb reverse`) y el ESP32; la IA usa el host que conectó (localhost si es el ESP32).
- `PanelControl.cs`: la consola con pestañas **SILO** (lo importante, sin botones) y **PRUEBAS** (ventilador, compuerta, luces, buzzer, Navidad, fin). Sin «por cable».
- `ControlesPrueba.cs`: el panel A/B/X/Y se esconde sin controles.

## 3. Cómo se usa el visor (sin controles)
1. Quest por USB, visor puesto (si no, se duerme). `adb reverse` de 8081, 8082 y 8083 (herramienta metavr_run).
2. **Calibrar:** pellizco con las dos manos 1,5 s → punta del índice derecho en la mesa, pegada al balde por delante,
   apuntando a su centro → pellizco con la mano izquierda: fijado. Otra vez las dos manos 1,5 s: cancela.
   Se pierde al reiniciar la app o recentrar: calibrar en el escenario, justo antes.
3. **No tocar la palanca** en la demo (puede volver a prender el ventilador al 100 % hasta 90 s después de AUTO).

## 4. La auditoría de Fable (`C:\Users\kevin\Music\auditoria-silo-seguro\auditoria-silo-seguro\`)
Leída y contrastada. Corregido: foto de las 14:41 ya no se presenta como puerta abierta · «381 silos» = Bolivia (85 % de la
capacidad en Santa Cruz) · dato basura en el firmware · «por cable» en el visor · conexión del visor por USB/ESP32.
**Abierto, decisión de Daniel (dejó así):** lámina 4 «frena si ve a una persona» (visión no validada) · lámina 5
«un tercio del precio, y se paga solo» (precio propuesto, no verificado) · lámina 8 «nuestro sistema ya funciona»
(depende de que el ventilador gire). Respuestas preparadas: ver el chat (si preguntan, decir «propuesto» / «lo próximo que validamos»).
**Abierto, sin hacer:** «por cable» en README, `docs/pitch/PREGUNTAS-JURADO.md` (respuestas 10 y 13), tablero
(línea ~1038) y «Medido, no estimado» (línea ~1015) · plan B: repetición `--desde 16:38` (no 15:40) · preguntar a la
organización en qué formato se proyecta (¿HTML en la laptop o PDF?) · clave WiFi de la placa `silo2026` publicada.

## 5. Lo que falta, en orden y con dueño
1. ⬜ **Daniel, ya:** probar la calibración con las manos en el visor; grabar **C1, C2, C4, C3 y C8** (plan v2).
2. ⬜ **Denzel, 06:00:** cargar el firmware (una sola carga: potencia + filtro + calibración) y probar el ventilador con **12 V**. Si no arranca a 50 %, subir `POT_MIN`; si no anda, `POTENCIA_VARIABLE 0` y en la lámina 4 «50-100 %» → «80 %».
3. ⬜ **Daniel, después de las 06:00:** grabar **C7** (ventilador en MANUAL desde el tablero, dicho en voz) y **C6** ⭐ (abrir la tapa con el ventilador girando: «PUERTA 0%», LED rojo, pitido, se para). **No** grabar C9 (cámara sin validar).
4. ⬜ **07:00, desde `ia/`:** `python ahorro_serie.py --anoche`. Si dice ≥ 432 de 480 min, usar **la frase** que imprime (no los kWh). Ojo: desde las 03:58 «afuera» es el sensor de la sala.
5. ⬜ **Reiniciar `servidor_ia.py`** (8082) si Daniel lo autoriza, para que use la IA nueva.
6. ⬜ **Con los clips:** copiarlos a `docs/pitch/video/` con los nombres exactos, ajustar `DEMO` en `v2.plantilla.html` a lo que duren, `python -I exportar-v2.py`, ensayar los 3:00. Cierre **12:00**.
7. ⬜ Commit de `ia/datos/serie-2026-12-05.csv` y `serie-2026-12-06.csv` al final (`.gitignore` hoy solo exceptúa la del 05).

## 5-bis. Lo medido y hecho de 04:30 a 05:20 (Claude, con Daniel)
- 🔧 **El APK del Quest era el de las 03:27**, no uno de ~04:20 (`dumpsys package`: lastUpdateTime 03:27:16). Tiene la
  calibración con manos (03:09), **no** las pestañas de `PanelControl.cs` ni el panel A/B/X/Y escondido (04:15). Falta el Ctrl+Alt+4.
- ✅ **Calibración con las manos probada en el visor (04:45)**: el gemelo queda fijado con datos en vivo de la placa
  (`ws://192.168.4.1:81`). ⬜ Falta confirmar que quede justo sobre el balde (caminar medio paso a cada lado).
- ✅ **Magenta arreglado** (`8a53103`): la palanca y la perilla usaban el material por defecto, que no entra al build
  de URP. Ahora usan `EstiloSilo.Solido` (el material de las placas). Compila con 0 errores; se ve recién con el build.
- ✅ **Firmware: histéresis también estando bloqueado** (compila, sin cargar). Con abajo en 69,9-70,2 % la placa
  saltaba estable ↔ bloqueado cada 2-4 s (serie 04:39-04:55): LED verde/rojo parpadeando en la demo. Ahora sale con < 67 %.
  Lo mismo en `ia/ahorro_serie.py` y `herramientas/servidor_falso.py`. Los 8 tests pasan. Entra en la carga de las 06:00.
- 📏 **La noche, a las 05:04: 420 minutos con dato de 424** (llega a 432 ≈ 05:16). Entre 04:37 y 04:48 la placa
  **ventiló sola 5 veces** (04:37:45, 04:39:39, 04:40:15, 04:41:25 y 04:48:04) (80 %, en automático; abajo subió a 73-77 %, probablemente al manipular la maqueta): la
  noche **ya no es «toda bloqueado»**. La frase de las 07:00 la da `ahorro_serie.py --anoche`: no escribirla a mano.
- ✅ **Puerta de verdad**: etapa 18 en `docs/circuito/armado-por-etapas.html` (`db30cc9`). Fin de carrera: C → 3V3,
  NO → D23 (a33), 10 kΩ de D23 a GND, NC libre. **Sacar el cable de a15 a la línea +** o la puerta nunca frena.
  Las 33 kΩ y la 47 kΩ eran del divisor viejo (12 V por la puerta): no van. Lo conecta Daniel después de las 06:00.
- 🔧 **Auditoría cerrada en texto:** `PREGUNTAS-JURADO.md` #10 y #13 (en la maqueta **la puerta frena por código**;
  en planta va en serie con el motor) y #18 (afuera **es un sensor** desde las 03:58) · tablero: «Puerta abierta:
  ventilador frenado» (decía «cortado por cable») · README: plan B `--desde 16:38`.
- ✅ **Clave WiFi nueva (05:25, Daniel: «decidilo vos»):** la vieja estaba publicada en el repo público y la WiFi acepta
  órdenes. La nueva vive en `firmware/silo_seguro/clave_wifi.h`, **solo en esta laptop** (`.gitignore`); comprobado que
  el firmware la usa. 🔴 **El firmware se carga desde ESTA laptop** (en otra, sin ese archivo, vuelve a la clave vieja).
  🔴 **Después de cargarlo, el Quest pierde la WiFi:** Ajustes → WiFi → SiloSeguro → olvidar → conectar con la clave del
  archivo. El tablero no cambia (va por USB, 8081).
- ✅ **IA (8082) reiniciada a las 05:42** con autorización de Daniel (corría desde el 05/12 21:25, sin la predicción ni el
  punto caliente nuevos). Proceso aparte (WMI), log en `ia/datos/_log-ia-0545.txt`. Comprobado como cliente: manda la
  comparación de los tres métodos y el punto caliente sin alerta. **En vivo, a las 05:43, elige la persistencia** (a 60 min:
  recta 5,77 · promedio 4,67 · persistencia 4,54): la prueba usa las últimas horas, con los saltos de 04:37-04:48 al
  armar la maqueta. Es el diseño (empate o duda → persistencia), no se fuerza. Para el clip C2, la noche entera:
  `python validar_prediccion.py --resumen` (gana el promedio de 3 h en 30, 60 y 120 min).
- 🔴 **Ventilador (06:15):** directo a la batería de 9 V gira; con el TIP31C y la placa, no. Solo hay resistencias, 2 diodos
  1N4007, la 9 V y una **fuente de 12 V**: no hay otro transistor. Decidido por Daniel: **fuente de 12 V** en los mismos
  agujeros (− b9 · + a12) y **100 % fijo** al ventilar (`POT_MIN 100`, compila). Diagnóstico en el chat: prueba 1 = el cable
  de a3 a la línea de 3V3 (si gira, el TIP31C anda); TIP31C con el multímetro en modo diodo (B-E y B-C ≈ 0,6 · C-E abierto).
  Pitch corregido a lo que hace hoy: lámina 4 «100 % · solo cuando el aire de afuera seca», portada «cuándo airear, cuándo
  no», sin «potencia justa» en el texto hablado, sin el caso «potencia baja» en el bucle. Etapa 19 y dibujo del ventilador
  con la fuente de 12 V; maqueta 3D v3 con la batería de 9 V (✅ pasar a 12 V si se confirma que anda).
- ⬜ Sigue abierto: preguntar a la organización el formato de proyección.

## 6. Reglas que siguen valiendo
Responder en español · commits como `kendal-dev` (lozano.daniel.dev@gmail.com), sin firmas de IA, en partes · máximo
3 agentes · nada de 220 V · la IA puede frenar, nunca prender · no inventar cifras · fotos sin caras **en el repo**
(es público: las caras del equipo solo en `docs/pitch/equipo/`, fuera de Git) · no subir `DevAgentSettings.asset` ·
no tocar `Silo.unity`, `.mat`, `.asset`, `.prefab` con Unity abierto · los instaladores los corre Daniel · no
reiniciar los procesos de la laptop salvo que se hayan caído (o Daniel lo pida).

## 7. Para seguir en otro chat
```
Seguimos con Silo Seguro («Silo Inteligente» en el pitch) en el IEEE UPB 4.0. Código congelado el domingo 06/12 a
las 12:00; Demo Day a las 14:00.

Leé primero, en este orden y nada más:
1. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-0430.md (estado medido a las 04:28, lo nuevo, lo que falta con dueño)
2. C:\Users\kevin\silo-seguro-ieee-upb\docs\pitch\video\LEEME-video.md (el plan de grabación v2, al final)

Dónde está cada cosa:
- Repo: C:\Users\kevin\silo-seguro-ieee-upb (GitHub público, rama main).
- Unity 6000.4.6f1: copia de trabajo en C:\Users\kevin\ieee-entorno\silo-quest\Assets\SiloSeguro. Cada .cs que
  cambies ahí se copia a quest\Assets\SiloSeguro del repo. Compilo yo con Ctrl+Alt+4. Sin Unity:
  python -I herramientas\compilar_quest.py (tiene que decir ERRORES: 0).
- Firmware: compila con el arduino-cli del IDE (esp32:esp32:esp32). Lo carga Denzel después de las 06:00.
- Puertos: 8081 la placa (puente_usb.py COM7, corriendo) · 8082 la IA (servidor_ia.py, corriendo con código viejo)
  · 8083 la cámara (apagada, no prenderla). El Quest conecta a la WiFi del ESP32; después de cada build:
  adb reverse de 8081, 8082 y 8083 (metavr_run) y verificar con device_screenshot o el logcat. Visor puesto.
- Pitch: docs\pitch\pitch-v2.html (se arma con python -I exportar-v2.py desde docs\pitch). Clips en docs\pitch\video\.
- Tests de la IA: desde ia\, python test_xxx.py (8, todos pasan).

Lo primero:
1. Ver conmigo la calibración del gemelo con las manos en el visor (el QR no anda en este Quest).
2. A las 06:00: acompañar la carga del firmware (Denzel) y la prueba del ventilador a 12 V; grabar C7 y C6.
3. A las 07:00: python ahorro_serie.py --anoche desde ia\, y la frase al pitch si la noche quedó completa.
4. Poner los clips en la lámina 3, rearmar el pitch y ensayar.

Reglas: respondeme solo en español. Commits solo como kendal-dev (lozano.daniel.dev@gmail.com), sin Co-Authored-By
ni firmas de IA, en partes. Máximo 3 agentes a la vez. Nada de 220 V. La IA puede frenar el ventilador, nunca
prenderlo. No inventar cifras. El repo es público: nada de caras ni datos personales ahí. No subir
Assets\Resources\DevAgentSettings.asset. No tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto.
No reiniciar los procesos de la laptop sin preguntarme. Los instaladores los corro yo.
```

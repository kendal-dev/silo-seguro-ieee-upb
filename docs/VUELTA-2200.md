# Vuelta de las 22:15 · sáb 05/12 · IEEE UPB 4.0

Lo que se midió o se probó, no lo que se planea. Reemplaza a [`VUELTA-2100.md`](VUELTA-2100.md) como punto de entrada
(aquella se conserva: cuenta lo que era cierto a las 21:05, con sus puntos 6-8 ya marcados como hechos).

**Plazos:** código congelado el **domingo 06/12 a las 12:00** · Demo Day **domingo 14:00** · pitch 3:00 + 2:00 de preguntas.

## 0. Quién hace qué

| Quién | Se encarga de |
|---|---|
| **Daniel** | El XR (Quest) y la IA |
| **Denzel** | La placa, el circuito y el firmware |
| **José Miguel** | La maqueta física, backend y diseño del tablero |
| **Orlando** | El contacto con el mentor de silos de soya |

## 1. Estado medido a las 22:13

| | Pieza | Estado real |
|---|---|---|
| ✅ | **Placa (8081)** | Volvió. ESP32 en **COM7** (Silicon Labs CP210x). `puente_usb.py COM7 8081` corriendo; manda desde las **21:48**, sin cortes hasta las 22:13. |
| ✅ | **Afuera = clima** | `afuera_clima.py` manda el aire de afuera de Open-Meteo cada 60 s. |
| ✅ | **registrar.py** | Guardando en `ia/datos/serie-2026-12-05.csv` (pasa solo a `serie-2026-12-06.csv` a medianoche). |
| ✅ | **IA (8082)** | `servidor_ia.py` corriendo desde las 21:24. Los 8 tests pasan. |
| ⬜ | **Cámara (8083)** | Apagada. |
| 🟡 | **Quest** | Los 20 scripts compilan con **0 errores** (`herramientas/compilar_quest.py`). **Falta el Ctrl+Alt+4** con lo de las 22:00 (manos, paneles fijos, gemelo bajo). El APK del visor es el de las 21:47:41. A las 22:13 el Quest estaba desconectado del USB. |
| ⬜ | **`.meta` nuevos** | `AgarrarPanel.cs.meta` y `ManosVisibles.cs.meta` no existen todavía: Unity los crea cuando toma el foco. Hay que copiarlos al repo y hacer commit. |

**Los cuatro procesos de la laptop** (puente, clima, registrar, IA) se lanzaron como procesos aparte (no mueren al
cerrar un chat). Logs en `ia/datos/_log_puente.txt`, `_log_afuera.txt`, `_log_registrar.txt`, `_log_servidor_ia.txt`.
Ver si siguen: `netstat -ano | findstr ":8081 :8082"` y la última fila de la serie. **Si la laptop se reinicia o se
suspende, se caen**: levantarlos con `herramientas\arrancar.ps1` (ventanas visibles). Ojo: `afuera_clima.py` con la
salida redirigida a un archivo se cae por la flecha «→» (consola de Windows en cp1252); en ventana anda. Con
redirección: `python -X utf8 -I afuera_clima.py`.

🔴 **La noche cuenta si tiene dato en 432 de los 480 minutos de 22:00 a 06:00.** Empezó a las 21:48: va bien. No
desenchufar la ESP32, no cerrar la tapa de la laptop, que no se suspenda.

## 2. Lo nuevo desde las 21:05 (todo en `main`)

| Commit | Qué |
|---|---|
| `b26fa6d` | IA: `python ahorro_serie.py --anoche` = el número del guion (la noche 22:00-06:00 entera, coma decimal, o nada). Sin `--anoche`, a las 7:00 se calcula solo el CSV del domingo (00:00-07:00), que no es la noche. |
| `7d52757` | Gemelo web (`tablero/gemelo.html`): cartel ámbar «REPETICIÓN HH:MM (no es en vivo)» / «SIMULADO (no es la placa)». Probar sin pisar la placa: `?esp=ws://localhost:8091` con `servidor_falso.py --puerto 8091`. |
| `c063b5d` | Tablero: a 1280×800 «¿Por qué?» se desplaza adentro y «Decisiones» avisa que hay más abajo. El documento sigue en 800 de alto. |
| `ed73ec1` | Quest: «en el visor y en la laptop» recién cuando el 8082 reenvía la `ultima_ronda` que coincide (mismo número y mismo grano de abajo). Mientras: «enviando a la laptop…» ámbar; a los 5 s sin respuesta: «la laptop no confirmó». |
| `ac98156` | Quest: **manos completas** con hand tracking (`ManosVisibles.cs`): OVRMesh + OVRMeshRenderer en runtime, semitransparentes; con control no se dibujan. La sombra del dedo sigue. ⚠️ Esta mañana se había dejado la mano sin malla a propósito («en passthrough tapa y se desfasa», `Editor/ArmarSilo.cs` ~288): si molesta, bajar el alfa del campo `color` o borrar el script. |
| `05cb05c` | Quest: **paneles fijos** (consola, IA, ronda) con **barra para agarrar** (`AgarrarPanel.cs`): grip o pellizco a < 8 cm de la barra; mientras se arrastra no se aprietan botones; cerca de la bolita de la palanca gana la palanca. Mantener el **botón de Meta** (recentrar) los trae adelante. |
| `7478780` | Quest: **el gemelo ya no aparece 0,8 m por encima de los ojos** (causa: el Ancla está en y = 0,8 y el rig usa origen Eye Level, y = 0 = los ojos). Ahora: 0,5 m debajo de los ojos, 0,65 m adelante. La calibración guarda la altura sobre el piso del Guardian; una pose guardada absurda se descarta. `quest/opcional/GemeloQR.cs` preparado, **NO activado** (ver §4). |

## 3. Cómo se prueba en el visor (después del Ctrl+Alt+4)

1. Enchufar el Quest por USB, aceptar la depuración USB y `adb reverse tcp:8081 tcp:8081` (lo mismo con 8082 y 8083)
   con el adb de Unity (`...\6000.4.6f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe`) o la
   herramienta metavr_run. Verificar con `device_screenshot`. **Con el visor sin puesto, el Quest se duerme y la app
   no se conecta: hay que tenerlo puesto.**
2. **Gemelo sobre el balde:** joystick IZQUIERDO apretado 1 s → el silo sigue la punta del control derecho → apoyarla
   en el centro de la boca del balde → apretar y soltar el gatillo derecho. Queda guardado.
3. **Paneles:** girar la cabeza (no siguen) · agarrar la barra con grip y con pellizco, mover, soltar · los botones y
   REGISTRAR RONDA siguen andando y la ronda pasa a verde · la palanca se sigue agarrando · botón de Meta mantenido =
   los paneles vuelven adelante.
4. **Manos:** soltar los controles → aparecen las dos manos claras, alineadas con las reales; al agarrar un control,
   la de ese lado desaparece.
5. Consola del silo con datos de la placa y la sombra de los dedos.

**Mapa de controles (no chocar):** A/B/X/Y y gatillo derecho = `ControlesPrueba` · joystick derecho =
`PerillaVentilador` · grip/pellizco cerca de la bolita = `PalancaSilo` · joystick izquierdo + gatillo derecho al
calibrar = `GemeloBalde` · grip/pellizco cerca de la barra = `AgarrarPanel` · botón de Meta mantenido = recentrar.

## 4. QR para anclar el gemelo (preparado, decide Daniel)

Verificado en la doc de Meta ([Track QR codes in MRUK](https://developers.meta.com/vr/documentation/unity/unity-mr-utility-kit-qrcode-detection)):
Quest 3 y SDK v83+ (el proyecto tiene v209). `quest/opcional/GemeloQR.cs` lo hace todo por código (agrega MRUK en
runtime, prende solo el tracker de QR, pide el permiso de datos espaciales) y compila. **Sin probar en el visor.**
- Activar: copiarlo a `ieee-entorno\silo-quest\Assets\SiloSeguro\` y Ctrl+Alt+4. Apagar: borrarlo de ahí.
- QR con el texto `SILO-SEGURO`, ~12 cm de lado + margen blanco, papel mate, **plano y centrado sobre la tapa**.
- Riesgos: luz, permiso al primer arranque (si se niega, queda la calibración a mano), sin probar.
- Plan B si el tracker no prende (lo hace Daniel en Unity): objeto vacío «MRUK» en `Silo.unity` con el componente
  MRUK · Scene Settings: destildar Load Scene On Startup · Tracker Configuration: tildar QR Code Tracking Enabled ·
  destildar Enable World Lock.
- Estimado: 30-45 min. **Sugerencia: probar primero la calibración a mano; el QR solo si sobra tiempo.**

## 5. Lo que falta, con dueño

1. ⬜ **Daniel:** Ctrl+Alt+4 y la prueba del §3. Es lo único del XR que no se vio en el visor.
2. ⬜ **Daniel:** con Unity en foco, copiar `AgarrarPanel.cs.meta` y `ManosVisibles.cs.meta` a `quest/Assets/SiloSeguro/`
   del repo y hacer commit.
3. ⬜ **Noche:** placa + `registrar.py` andando hasta las 06:00. **Domingo 7:00:** desde `ia/`,
   `python ahorro_serie.py --anoche` y el número al guion, solo si dice «480 de 480» o al menos 432. Si dice «Sin
   número de anoche», no hay número: no se inventa. Después, commit de `ia/datos/serie-2026-12-05.csv` (y la del 06
   si `.gitignore` la deja entrar: hoy solo exceptúa la del 05).
4. ⬜ **Daniel decide:** el QR (§4) y la regla de incendio en el firmware.
5. ⬜ El nombre del mentor de silos de soya (Orlando). El tamaño del ventilador real para la maqueta 3D.
6. ⬜ El video de la demo (planeado a las 19:00): sin confirmar si se grabó.
7. ⬜ `docs/pitch/`: lo trabaja otro chat (su entrada: `docs/pitch/VUELTA-PITCH-2215.md`). En este no se tocó: sus
   cambios siguen sin commit.

## 6. Reglas que siguen valiendo

- **La IA puede frenar el ventilador, nunca prenderlo.** La ronda del visor es un dato, no una orden.
- **Nada de 220 V.** No inventar cifras. Fotos sin caras.
- **No subir `Assets/Resources/DevAgentSettings.asset`** (token de Meta; está en `.gitignore`).
- **No tocar `Silo.unity`, `.mat`, `.asset` ni `.prefab` con Unity abierto.** Todo lo nuevo arranca solo por script.
- Commits como `kendal-dev`, sin firmas de IA. Máximo 3 agentes a la vez.

## 7. Para seguir en otro chat

Pegar esto en un chat nuevo de Claude Code (carpeta `C:\Users\kevin\Segundo_Cerebro`):

```
Seguimos con Silo Seguro en el IEEE UPB 4.0. Código congelado el domingo 06/12 a las 12:00; Demo Day a las 14:00.

Leé primero, en este orden y nada más:
1. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-2200.md (estado medido a las 22:13, lo nuevo, cómo probar en el visor, lo que falta con dueño)
2. C:\Users\kevin\silo-seguro-ieee-upb\README.md

Dónde está cada cosa:
- Repo: C:\Users\kevin\silo-seguro-ieee-upb (GitHub, rama main).
- Unity 6000.4.6f1: la copia de trabajo es C:\Users\kevin\ieee-entorno\silo-quest\Assets\SiloSeguro. Cada .cs que
  cambies ahí se copia a quest\Assets\SiloSeguro del repo. Compilo yo en Unity con Ctrl+Alt+4.
- Para ver si compila sin Unity: python -I herramientas\compilar_quest.py (tiene que decir ERRORES: 0).
- Puertos: 8081 la placa (puente_usb.py COM7, YA CORRIENDO desde las 21:48) · 8082 la IA (servidor_ia.py, corriendo)
  · 8083 la cámara (apagada). Los procesos corren aparte: no los reinicies salvo que se hayan caído (VUELTA-2200 §1).
  Después de cada build en el Quest: adb reverse de 8081, 8082 y 8083 (herramienta metavr_run) y verificar con
  device_screenshot. El visor tiene que estar puesto: si no, se duerme y la app no conecta.
- Tests de la IA: desde ia\, python test_xxx.py (son 8 y pasaban todos a las 21:30).

Lo primero:
1. Yo compilo con Ctrl+Alt+4. Vos hacés el adb reverse y revisás en el visor lo de VUELTA-2200 §3: gemelo sobre el
   balde (calibración a mano), paneles fijos con barra, manos completas, ronda en verde.
2. Copiar al repo los .meta de AgarrarPanel.cs y ManosVisibles.cs (los crea Unity) y commit.
3. Que la placa siga mandando toda la noche (última fila de ia\datos\serie-*.csv).
4. Domingo 7:00: desde ia\, python ahorro_serie.py --anoche y el número al guion, solo si la noche quedó medida.

Reglas: respondeme solo en español. Commits solo como kendal-dev (lozano.daniel.dev@gmail.com), sin Co-Authored-By
ni firmas de IA, en partes. Máximo 3 agentes a la vez. Nada de 220 V. La IA puede frenar el ventilador, nunca
prenderlo. No inventar cifras. Fotos sin caras. No subir Assets\Resources\DevAgentSettings.asset (token de Meta). No
tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto. docs\pitch\ lo trabaja otro chat: no lo toques
sin preguntarme. Los instaladores los corro yo.
```

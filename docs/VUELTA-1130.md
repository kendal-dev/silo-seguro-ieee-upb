# Vuelta de las 11:30 · dom 06/12 · IEEE UPB 4.0

Lo medido o hecho, no lo planeado. Reemplaza a [`VUELTA-0720.md`](VUELTA-0720.md) como punto de entrada (aquella
se conserva: sus §1-bis y §1-ter cuentan todo lo de 07:20 a 11:25).

**Plazos:** código congelado **12:00** · Demo Day **14:00** · pitch 3:00 + preguntas.
**Daniel está solo** y cansado: pasos cortos, de a uno. Claude hace todo lo que se pueda hacer desde la laptop.

## 1. Qué anda (11:29)
| Puerto / pieza | Estado | Cómo se levanta si se cae |
|---|---|---|
| 8081 placa | ✅ `puente_usb.py COM7 8081` | Pedir permiso a Daniel antes de pararlo |
| 8082 IA | ✅ levantada 11:35 (se había caído al cerrar programas) | desde `ia\`: `python -u servidor_ia.py` (con `-I` NO arranca) |
| 8083 cámara de seguridad | ✅ **modo real** (frena con 2 SÍ, suelta con 2 NO; Daniel 11:22) | `python -u herramientas\vision_persona.py --camara "DroidCam Video"` |
| 8794 pitch · 8795 tablero | ✅ `http.server` (python de `C:\Users\kevin\nth-entorno`) | `-m http.server 8794 --bind 127.0.0.1 --directory docs` y `8795 ... --directory <repo>` |
| `registrar.py` · `afuera_clima.py` | ✅ | — |
| Ollama `qwen2.5vl:3b` | ✅ cargado (la cámara) | — |

- **Cámara de seguridad = el celular (Redmi Note 14) por DroidCam, por USB:** app **DroidCam OBS** en el celular
  (`adb shell monkey -p com.dev47apps.obsdroidcam -c android.intent.category.LAUNCHER 1`) · `adb forward tcp:4747 tcp:4747`
  · cliente DroidCam abierto en la laptop · la cámara de Windows se llama **«DroidCam Video»** (verde = el cliente no
  conectó). A las 11:29 el celular ya **no** aparecía en `adb devices`.
- **Quest:** sin enchufar a las 11:29. 🔴 Después de CADA Ctrl+Alt+4 o reconexión: `adb reverse tcp:8081 tcp:8081` (y 8082,
  8083). Sin eso el visor dice «Buscando la IA».
- **RAM:** se cerraron Notion, ChatGPT, Chrome, Teams, WhatsApp, Unity Hub, Codex, TickTick, ProtonVPN (permiso de Daniel).
  Unity está cerrado: para un build hay que abrirlo.

## 2. Lo hecho desde las 07:20 (todo subido a GitHub salvo las fotos)
- **Visor:** pantalla de inicio con un solo botón «INICIAR GEMELO DIGITAL» (valida placa e IA, después OCULTAR/MOSTRAR)
  · 2 paneles flotantes (la ronda es la pestaña RONDA de la consola) · barras y 3 fichas en vez de texto · palanca invertida
  (bajarla abre) · medidores reubicados · clima animado · la IA llegaba partida en 2 pedazos (arreglado). Compila 0 errores;
  **el último build con todo eso no se vio en el Quest.**
- **Pitch** (`docs/pitch/pitch-v2.html`, se arma con `python -I generar-v2.py` desde `docs\pitch`): notas con N en una barra
  abajo · guion de 341 palabras con las frases de Daniel · portada con los 3 ejes en columna · lámina 5 «todo comprado por el
  equipo» y el dato del 0,1 % · 4 fotos del equipo (en `docs/pitch/equipo/`, **fuera de Git**: el repo es público) · el 3D no se
  corta. **El PDF no se volvió a exportar** (`python -I exportar-v2.py`).
- **Circuito:** esquemático clásico en `docs/circuito/esquematico.svg` y `.png`.
- **Video:** guía animada `docs/pitch/video/guia-animada.html` · guía escrita `GUIA-TOMAS.md` · `grabar-pantalla.bat`
  (ffmpeg, sin Game Bar: cuenta 3-2-1 y graba en `_crudos\`, 16:9 a 1080p).

## 3. Lo que falta, en orden
1. ⬜ **Los 6 clips** con los nombres exactos en `docs/pitch/video/` (fuera de Git): `C4-placa.mp4` · `C1-tablero.mp4` ·
   `C8-quest.mp4` · `C7-ventila.mp4` · `C2-ia.mp4` · `C6-puerta.mp4`. Ninguno grabado a las 11:29.
   - Celular: los videos están en `/sdcard/DCIM/Camera` (`adb pull` del más nuevo).
   - Quest: los videos del visor están en `/sdcard/Oculus/VideoShots/` (`adb pull`).
   - Tablero (C1, C2): se puede grabar solo con ffmpeg (`gdigrab`) o con Playwright (`record_video_dir`) sobre
     `http://localhost:8795/tablero/tablero.html`.
2. ⬜ Ajustar `DEMO` en `docs/pitch/v2.plantilla.html` a lo que dure cada clip. 🔴 Sacar `pot:80` (C7) y `pot:60` (C2):
   desde las 07:15 la placa ventila siempre al 100 % (`POT_MIN 100`). No inventar cifras.
3. ⬜ `python -I generar-v2.py` · `python -I exportar-v2.py` (el PDF) · ensayar 3:00.
4. ⬜ Probar la puerta (etapa 20) antes del C6: la placa marcó «puerta 0» con la tapa puesta.
5. ⬜ Commit de `ia/datos/serie-2026-12-06.csv` al final (`.gitignore` solo exceptúa la del 05).

## 4. Reglas
Responder en español · commits como `kendal-dev` (lozano.daniel.dev@gmail.com), sin firmas de IA, en partes · máximo 3 agentes
· nada de 220 V · la IA puede frenar, nunca prender · no inventar cifras · el repo es público: sin caras, sin datos personales,
sin la clave WiFi · no subir `DevAgentSettings.asset` · no tocar `Silo.unity`, `.mat`, `.asset`, `.prefab` con Unity abierto · los
instaladores los corre Daniel · parar o reiniciar un proceso de la laptop, con permiso de Daniel.

## 5. Para seguir en otro chat
```
Seguimos con Silo Seguro («Silo Inteligente» en el pitch) en el IEEE UPB 4.0. Código congelado a las 12:00; Demo Day a las
14:00. Estoy solo y cansado: pasos cortos, de a uno, y hacé vos todo lo que se pueda desde la laptop.

Leé primero, en este orden y nada más:
1. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-1130.md (estado a las 11:30, qué anda y cómo levantarlo)
2. C:\Users\kevin\silo-seguro-ieee-upb\docs\pitch\video\GUIA-TOMAS.md (los 6 clips: qué muestra cada uno)

Lo que quiero ahora: armar los 6 videos del pitch.
1. Los 2 videos que grabé con el celular: bajalos con adb de /sdcard/DCIM/Camera (los 2 más nuevos de hoy). Si el celular
   no aparece en «adb devices», avisame y lo enchufo.
2. La grabación de hoy del Meta Quest: la más nueva de /sdcard/Oculus/VideoShots/ (enchufo el Quest si no aparece).
3. Las grabaciones del tablero (C1 y C2): hacelas vos solo, automáticamente, sin que yo toque nada (ffmpeg gdigrab o
   Playwright sobre http://localhost:8795/tablero/tablero.html), siguiendo GUIA-TOMAS.md.
4. Para simular la cámara en el tablero, poné de fondo la imagen que te voy a mandar en este chat.
5. Mirá cada video, decime cuál es cuál (C4, C1, C8, C7, C2, C6), recortalos a lo que pide la guía, copialos a
   docs\pitch\video\ con los nombres exactos, ajustá DEMO en v2.plantilla.html (sacá pot:80 y pot:60), rearmá el pitch
   (generar-v2.py y exportar-v2.py) y mostrame la lámina 3.

Reglas: respondeme solo en español. Commits solo como kendal-dev (lozano.daniel.dev@gmail.com), sin Co-Authored-By ni firmas
de IA, en partes. Máximo 3 agentes a la vez. Nada de 220 V. La IA puede frenar el ventilador, nunca prenderlo. No inventar
cifras. El repo es público: nada de caras, datos personales ni la clave WiFi (los videos quedan fuera de Git). No subir
Assets\Resources\DevAgentSettings.asset. No tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto. No reiniciar
ni parar procesos de la laptop sin preguntarme. Los instaladores los corro yo.
```

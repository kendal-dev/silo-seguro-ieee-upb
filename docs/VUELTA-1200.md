# Vuelta de las 12:00 · dom 06/12 · IEEE UPB 4.0

Lo medido o hecho, no lo planeado. Reemplaza a [`VUELTA-1130.md`](VUELTA-1130.md) como punto de entrada (aquella se
conserva). **Código congelado a las 12:00. Demo Day 14:00.** Después de las 12:00 solo se tocó el pitch y la documentación.

## 1. Qué anda (12:00)
| Puerto / pieza | Estado | Cómo se levanta |
|---|---|---|
| 8081 placa | ✅ `puente_usb.py COM7 8081` (no se tocó) | Pedir permiso a Daniel antes de pararlo |
| 8082 IA | ✅ levantada 11:36 (se había caído) | desde `ia\`: `python -u servidor_ia.py` |
| 8083 cámara | ✅ **foto fija** de la maqueta (`herramientas/camara_foto.py`, 11:37) | La cámara real: `python -u herramientas\vision_persona.py --camara "DroidCam Video"` (necesita el celular por USB) |
| 8794 pitch · 8795 tablero | ✅ `http.server` (python de `C:\Users\kevin\nth-entorno`), levantados 11:36 | `-m http.server 8794 --bind 127.0.0.1 --directory docs` · `8795 ... --directory <repo>` |

- El celular y el Quest **no** estaban conectados por adb (11:36-12:00). Daniel decidió no conectar más el celular.
- **Pruebas de la IA (11:58):** las 8 pasan: `test_anoche` · `test_config` · `test_decisiones` · `test_magnus` · `test_prediccion` ·
  `test_rondas` · `test_sensores` · `test_servidor_rondas` (cada una con `python -X utf8 test_X.py` desde `ia\`).
- **Predicción, contra la noche medida** (`python validar_prediccion.py --resumen`, 05/12 21:47 → 06/12 03:52, 366 min con dato):
  error medio en puntos de HR, recta / promedio 3 h / persistencia: 30 min 1,86 / 0,61 / 0,81 · 60 min 4,32 / 0,80 / 1,32 ·
  120 min 10,81 / 0,50 / 2,44. Gana «promedio 3 h» en los tres. **A 6 h no está validada.**

## 2. Los clips de la lámina 3 (en `docs/pitch/video/`, fuera de Git)
| Clip | De dónde | Recorte | Dura |
|---|---|---|---|
| `C4-placa.mp4` | WhatsApp 11.07.28 (2,8-5,6 s: la LCD «BLOQUEADO 0 % · Ab 76 % Af 76 %») + WhatsApp 11.03.24 (7,8-10,65 s: los DHT22) | 1080p, mudo | 5,7 s |
| `C1-tablero.mp4` | grabado en automático: el tablero en vivo y acercamiento al «¿Por qué?» (`herramientas/grabar_tablero.py`) | — | 6,6 s |
| `C8-quest.mp4` | historia `IEEE-historia4-B-sin-y-con-XR.mp4`, 26-33 s (grabación del Quest): las capas y los valores | franja 1080×608 desde y=960 | 7,0 s |
| `C7-ventila.mp4` | misma historia, 29,5-35 s: el visor dice «Manual 100 %» sobre el silo | franja desde y=420 | 5,5 s |
| `C2-ia.mp4` | grabado en automático: el panel de decisiones de la IA + la tabla de `validar_prediccion.py --resumen` | — | 7,5 s |
| `C6-puerta.mp4` | WhatsApp 11.13.49, 0,3-5,5 s: se levanta la tapa | 1080p, mudo | 5,2 s |
| C9 persona | sin clip: corre la maqueta 3D («gemelo digital 3D») | — | — |

- La cámara del tablero en los clips muestra la **foto fija** de la maqueta que pasó Daniel (§1, 8083).
- El tablero **no tiene** una curva de predicción de 6 h: por eso el C2 muestra la tabla medida en lugar de la curva.
- La grabación original del Quest no se bajó (el visor no estaba conectado): C8 y C7 salen de la historia, con menos nitidez.

## 3. El pitch (`docs/pitch/pitch-v2.html`, se arma con `python -I generar-v2.py`; PDF con `python -I exportar-v2.py`)
- `DEMO` con las duraciones medidas: 0 · 6 · 12,5 · 19,5 · 27 · 34,5 · 40 s (total 50 s).
- Fuera `pot:80` y `pot:60` (DEMO) y `pot:80` y `pot:70` (bucle): la placa ventila al 100 % fijo (`POT_MIN 100`).
- Sobre un video real se ocultan los carteles de ejemplo (decían «Afuera 55 %» encima de una LCD con «Af 76 %»).
- El cartel de la maqueta dice «gemelo digital 3D».
- **QR al repositorio** («La documentación está aquí») en la lámina 8 y en el bucle: `qr-repo.svg` / `qr-repo.png` (segno).
- La barra de abajo es invisible hasta pasar el mouse. Las teclas siguen: **n** guion · **b** bucle · espacio · flechas.
- **Hoja de preguntas:** [`pitch/PREGUNTAS-V2.md`](pitch/PREGUNTAS-V2.md) (y su PDF), con las cifras de las láminas finales.

## 4. Dónde está publicado
- **GitHub Pages:** https://kendal-dev.github.io/silo-seguro-ieee-upb/ (rama `gh-pages`, aparte de `main`). Versión **pública**:
  sin las fotos del equipo y sin los videos (en la lámina 3 corre el gemelo 3D). PDF: `silo-inteligente-pitch.pdf` en el mismo sitio.
- **Drive:** no hay acceso desde la laptop. El paquete completo (pitch con fotos y videos, PDF, LEEME) quedó como
  `Silo-Inteligente-pitch.zip` para que Daniel lo arrastre a drive.google.com. Lleva caras: compartir solo con quien corresponda.
- **Para presentar:** el de la laptop, http://localhost:8794/pitch/pitch-v2.html (el único con videos y fotos; anda sin internet).

## 5. Reglas (sin cambios)
Español · commits como `kendal-dev`, sin firmas de IA, en partes · nada de 220 V · la IA puede
frenar, nunca prender · no inventar cifras · repo público: sin caras, sin datos personales, sin la clave WiFi · no subir
`DevAgentSettings.asset` · los instaladores los corre Daniel · parar o reiniciar un proceso, con permiso de Daniel.

## 6. Después de las 12:00 (solo pitch y documentación)
- **Lámina 3 rediseñada:** cada clip en 16:9 dentro de un marco según de dónde sale la toma (laptop = el tablero web ·
  visor = el Meta Quest 3 · celular = la maqueta real), y a la derecha el paso actual y los 7 pasos en columna.
- **Clips con filtros** (estabilizado, sin ruido, enfoque y color): C4 solo con la LCD en «BLOQUEADO · Ab 76 % Af 76 %» y los
  DHT22 · C6 = la tapa + la foto real «PUERTA 0 %» con el LED rojo · C8 en dos partes (la vista completa del visor y el detalle).
- **C9 persona (9 s):** `herramientas/grabar_persona.py`. La tarjeta de la cámara del tablero recibe «persona» y a la placa se le
  manda la misma orden que manda `vision_persona.py` (`{"cmd":"persona","on":1}`): la placa real respondió «PERSONA DENTRO ·
  ventilador cortado». Al terminar se soltó (`on:0`); verificado: «estable», persona 0.
- **Un clic arranca el pitch** (el reloj empieza en 0:10: los 10 s de presentación antes del clic) y a las 3:00 queda en bucle.
- **Repo:** README para quien llega de afuera; notas de trabajo en voz neutra; sin correo personal en los documentos.

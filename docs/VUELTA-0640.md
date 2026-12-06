# Vuelta de las 06:40 · dom 06/12 · IEEE UPB 4.0

> 🗄️ **Reemplazada a las 07:20 por [`VUELTA-0720.md`](VUELTA-0720.md)** (firmware cargado, la orden por D18). Sigue valiendo para el plan sin TIP31C, el pitch y las reglas.

Lo medido o probado, no lo planeado. Reemplaza a [`VUELTA-0430.md`](VUELTA-0430.md) como punto de entrada (aquella se
conserva: su §5-bis cuenta todo lo de 04:30 a 06:40, paso a paso).

**Plazos:** código congelado **domingo 12:00** · Demo Day **14:00** · pitch 3:00 + preguntas (la lámina 8 en bucle).
**Nombre en el pitch:** «Silo Inteligente» (solo en las láminas; el repo, el tablero y el visor siguen «Silo Seguro»).

## 0. Quién hace qué (hoy, de verdad)
| Quién | Se encarga de |
|---|---|
| **Daniel** | Todo lo que está en la mesa desde la madrugada: XR, IA, **la electrónica y la maqueta** (Denzel y Orlando no están) |
| **Denzel · Orlando · José Miguel** | Sin confirmar a qué hora llegan |

## 1. Lo que cambió el plan: no hay TIP31C
**El componente no existe en la mesa.** El traspaso de las 14:40 decía «el TIP31C que ya tenían»; nadie lo verificó y
todo lo dibujado después lo copió. Por eso el ventilador nunca giró con la placa, y sí directo a la batería.
Hay solo: resistencias (10 kΩ, 220 Ω, 33 kΩ, 47 kΩ), 2 diodos 1N4007, la batería de 9 V y **una fuente de 12 V**.
Con eso no se arma un interruptor electrónico.

**Salida elegida (Daniel, 06:40): la puerta corta el ventilador por cable** — el diseño original, para el que se
compraron las 33 kΩ y la 47 kΩ. Armado: **etapa 20** de `docs/circuito/armado-por-etapas.html`.
- Fuente 12 V: + a12 · − b9 de la chica · a9 → línea − de la grande (GND común).
- Fin de carrera: **C → e12 (+12 V)** · NO → e5 · NC libre. 🔴 El cable de C que iba a la línea de 3V3 **se saca**.
- Ventilador: rojo d5 · negro d9 · diodo 1N4007 de c9 a c5 (raya en la 5).
- Divisor: 33 kΩ b5-b7 · cable a7 → a33 de la grande (D23) · la 10 kΩ de d33-d37 se queda. Tapa cerrada ≈ 2,8 V.
- **LED de la orden (etapa 21):** D5 (b8 → b39) · LED e39-e40 · 220 Ω d40-d43 · a43 → −. Prende cuando la placa
  ventilaría (automático o manual). El firmware no cambia.
- 🔴 **Con la tapa cerrada el ventilador gira siempre.** La placa ya no lo prende ni lo apaga. Decir: «en la maqueta,
  la puerta corta el ventilador por cable; el control desde la placa lleva un transistor, y es lo próximo».
- ⬜ **Sin probar todavía** (06:40). La prueba está en la etapa 20: sin USB, tapa cerrada gira / abierta para; a33 ≈ 2,8 V.
- Para pedir cuando llegue la organización: «¿Tendrán un transistor TIP31C, TIP120 o 2N2222, o un módulo de relé de 5 V,
  que nos puedan prestar hasta la tarde?» Con cualquiera, se vuelve a la etapa 19 (la placa maneja el ventilador).

## 2. Estado medido a las 06:40
| | Pieza | Estado real |
|---|---|---|
| ✅ | **Noche medida** | 475 de 480 min (22:00-06:00). La placa: 422 min BLOQUEADO · 1 ventilando · 49 estable · 3 MANUAL (a mano). `ia/datos/ahorro-anoche-2026-12-06.json`. Frase en la lámina 4 y la respuesta 20 |
| ✅ | **IA (8082)** | Reiniciada a las 05:42 con el código nuevo (comprobado como cliente). Elige sola el método que menos erra (en vivo, la persistencia). 8 de 8 tests |
| ✅ | **Placa (8081)** | ESP32 en COM7, `puente_usb.py` corriendo. Los 3 DHT22 andan |
| 🟡 | **Firmware** | Compila, **sin cargar**: histéresis también bloqueado · 100 % fijo al ventilar (`POT_MIN 100`) · clave WiFi local · filtro del dato basura · calibración. **Se carga desde la laptop de Daniel** (tiene `clave_wifi.h`). Después: el Quest se reconecta a SiloSeguro con la clave del archivo |
| 🟡 | **Quest** | Calibración con las manos probada (04:45). El APK es el de las 03:27: **falta Ctrl+Alt+4** (consola con pestañas, sin magenta, sin «Cámara: sin conexión») |
| 🟡 | **Puerta / ventilador** | Etapas 20 y 21 escritas y dibujadas; sin armar ni probar (§1) |
| ✅ | **Pitch v2** | Rearmado (HTML y PDF locales). Lámina 4: «6 h de aire húmedo bloqueadas anoche (medido)». Sin «potencia justa» ni «a qué potencia» |
| ⬜ | **Videos** | Ninguno grabado |
| ⬜ | **Cámara (8083)** | Apagada a propósito (no validada). No va en la demo |

## 3. Lo que falta, en orden y con dueño (Daniel salvo que se diga)
1. ⬜ Armar y probar la **etapa 20** (puerta por cable) y la **21** (LED de la orden). Avisar a Claude: corre
   `python herramientas/mirar_puerta.py` (mira la puerta en vivo, no manda nada).
2. ⬜ **Cargar el firmware** desde esta laptop (cierra el puerto COM7: hay que parar `puente_usb.py` y volver a abrirlo;
   pedirle a Claude que lo haga **con permiso**). Reconectar el Quest a la WiFi con la clave de `firmware/silo_seguro/clave_wifi.h`.
3. ⬜ **Ctrl+Alt+4** → `adb reverse` 8081/8082/8083 → recalibrar con las manos → grabar **C8** (con la ronda registrándose).
4. ⬜ Grabar **C4, C1, C2** (C2: el tablero + `python validar_prediccion.py --resumen` desde `ia\`).
5. ⬜ **C7:** tablero → Manual 100 % → el LED de la orden prende y la pantalla dice «MANUAL 100%» (el ventilador gira por la tapa).
6. ⬜ **C6** ⭐: con el ventilador girando, abrir la tapa → se para por cable, «PUERTA 0%», LED rojo, pitido.
7. ⬜ Clips a `docs/pitch/video/` con los nombres exactos · ajustar `DEMO` en `v2.plantilla.html` · `python -I exportar-v2.py` · ensayar 3:00 tres veces. Cierre **12:00**.
8. ⬜ Commit de `ia/datos/serie-2026-12-06.csv` al final (`.gitignore` hoy solo exceptúa la del 05).
9. ⬜ Preguntar a la organización el formato de proyección (¿HTML en la laptop o PDF?).

## 4. Dónde está lo nuevo de esta mañana
- `docs/circuito/armado-por-etapas.html`: etapas 18 (fin de carrera), 19 (todo junto, con TIP31C: para cuando aparezca), **20** y **21**.
- `docs/circuito/diagrama-completo.html`: el esquema de hoy en una hoja, con la tabla cable por cable.
- `docs/circuito/prueba-compuerta-y-puerta.html`: el servo de la compuerta y la puerta, pruebas y montaje.
- `docs/maqueta/maqueta-3d-v3.html`: la maqueta 3D sin TIP31C, con la fuente de 12 V y el LED de la orden.
- `herramientas/mirar_puerta.py`: mira la puerta en vivo · `ia/validar_prediccion.py --resumen`: la tabla del C2.
- `docs/pitch/PREGUNTAS-JURADO.md`: #10 con dos versiones (por cable si la etapa 20 anda; si no, la de repuesto) · #18 afuera es sensor · #20 la noche medida.

## 5. Reglas que siguen valiendo
Responder en español · commits como `kendal-dev` (lozano.daniel.dev@gmail.com), sin firmas de IA, en partes · máximo
3 agentes · nada de 220 V · la IA puede frenar, nunca prender · no inventar cifras · el repo es público: sin caras,
sin datos personales, **sin la clave WiFi** (`clave_wifi.h` está en `.gitignore`) · no subir `DevAgentSettings.asset` ·
no tocar `Silo.unity`, `.mat`, `.asset`, `.prefab` con Unity abierto · los instaladores los corre Daniel · no reiniciar
los procesos de la laptop sin preguntarle · **no escribir el `.claude/launch.json` del vault con Write** (tiene 15 configuraciones).

## 6. Para seguir en otro chat
```
Seguimos con Silo Seguro («Silo Inteligente» en el pitch) en el IEEE UPB 4.0. Código congelado el domingo 06/12 a
las 12:00; Demo Day a las 14:00.

Leé primero, en este orden y nada más:
1. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-0640.md (estado a las 06:40, lo que falta y con quién)
2. C:\Users\kevin\silo-seguro-ieee-upb\docs\pitch\video\LEEME-video.md (el plan de grabación v2, al final)

Lo más importante: NO HAY TIP31C. El ventilador lo corta la puerta por cable (etapa 20 de
docs\circuito\armado-por-etapas.html) y la orden de la placa se ve en un LED en D5 (etapa 21).

Dónde está cada cosa:
- Repo: C:\Users\kevin\silo-seguro-ieee-upb (GitHub público, rama main).
- Unity 6000.4.6f1: copia de trabajo en C:\Users\kevin\ieee-entorno\silo-quest\Assets\SiloSeguro. Cada .cs que
  cambies ahí se copia a quest\Assets\SiloSeguro del repo. Compilo yo con Ctrl+Alt+4. Sin Unity:
  python -I herramientas\compilar_quest.py (tiene que decir ERRORES: 0).
- Firmware: compila con el arduino-cli del IDE (esp32:esp32:esp32). Se carga desde mi laptop (tiene clave_wifi.h).
- Puertos: 8081 la placa (puente_usb.py COM7) · 8082 la IA (servidor_ia.py, reiniciado 05:42) · 8083 la cámara
  (apagada, no prenderla). Después de cada build del Quest: adb reverse de 8081, 8082 y 8083 (metavr_run).
- Pitch: docs\pitch\pitch-v2.html (se arma con python -I exportar-v2.py desde docs\pitch). Clips en docs\pitch\video\.
- Tests de la IA: desde ia\, python test_xxx.py (8, todos pasan).

Lo primero:
1. Acompañarme a probar la etapa 20 (puerta por cable) y la 21 (LED de la orden): correr
   python herramientas\mirar_puerta.py mientras abro y cierro la tapa.
2. Cargar el firmware (con mi permiso para parar y volver a abrir puente_usb.py) y reconectar el Quest.
3. Ctrl+Alt+4 y grabar los clips (C8, C4, C1, C2, C7, C6), ponerlos en la lámina 3, rearmar el pitch y ensayar.

Reglas: respondeme solo en español. Commits solo como kendal-dev (lozano.daniel.dev@gmail.com), sin Co-Authored-By
ni firmas de IA, en partes. Máximo 3 agentes a la vez. Nada de 220 V. La IA puede frenar el ventilador, nunca
prenderlo. No inventar cifras. El repo es público: nada de caras, datos personales ni la clave WiFi. No subir
Assets\Resources\DevAgentSettings.asset. No tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto.
No reiniciar los procesos de la laptop sin preguntarme. Los instaladores los corro yo.
```

# Vuelta de las 07:20 · dom 06/12 · IEEE UPB 4.0

> 🗄️ **Reemplazada a las 11:30 por [`VUELTA-1130.md`](VUELTA-1130.md)** (qué anda, cómo levantarlo y los 6 clips).

Lo medido o probado, no lo planeado. Reemplaza a [`VUELTA-0640.md`](VUELTA-0640.md) como punto de entrada (aquella
se conserva y sigue valiendo para todo lo que no cambia acá: el plan sin TIP31C, el pitch, las reglas).

**Plazos:** código congelado **domingo 12:00** · Demo Day **14:00** · pitch 3:00 + preguntas.
**Daniel está solo** armando la electrónica, la maqueta, el XR y la IA (Denzel y Orlando no están). Está cansado:
pasos cortos, de a uno, y que Claude mande las órdenes a la placa.

## 1. Lo nuevo de 06:40 a 07:20 (medido)
- ✅ **Firmware CARGADO a las 07:15** (con permiso de Daniel: se paró `puente_usb.py`, se cargó por COM7 y se volvió
  a abrir; nuevo PID, log en `ia/datos/_log-puente-0715.txt`). Trae: histéresis también bloqueado · 100 % fijo al
  ventilar (`POT_MIN 100`) · filtro del dato basura · calibración de los 3 DHT22 · **clave WiFi nueva**
  (`firmware/silo_seguro/clave_wifi.h`, solo local) · 🆕 **el ventilador / LED de la orden sale por D18** (antes D5;
  las DS18B20, que no están, pasaron a D5). Commit `2f7004f`.
- 🔴 **El Quest perdió la WiFi de la placa:** hay que poner la clave nueva (Ajustes → WiFi → SiloSeguro → olvidar →
  conectar con la de `clave_wifi.h`). Mientras tanto el visor no recibe datos.
- ✅ **La placa obedece Manual 100 %** (comprobado 06:46, 07:00, 07:01, 07:11 y 07:15: «estado manual · 100 %»). Claude
  la manda con `herramientas\manual100.py (desde la raíz del repo)` (manda
  `{"cmd":"manual","duty":100}` por ws://localhost:8081 y muestra lo que contesta; vuelve sola a automático a los 2 min).
- ✅ **La compuerta (servo D13) anda:** a las 06:40 fue de 0° a 90° y volvió, varias veces.
- 🟡 **LED de la orden — lo que se sabe:**
  1. En D5 (b8 → b39, LED e39-e40, 220 Ω d40-d43, a43 → −) **no prendió** con Manual 100 %.
  2. Con los cables largos (LED arriba del ventilador, etapa 25) **no prendió**, ni con b39 directo a 3V3 (etapa 26).
  3. El mismo LED **en el lugar del LED verde SÍ prende** → el LED anda; los cables largos / puntas hembra fallaban.
  4. Después: LED directo en e39-e40 con D5 → **no prendió** (07:11). Daniel pidió probar con **D18**.
  5. ⬜ **Sin respuesta todavía:** con el firmware nuevo (D18), cable en **b9** (columna de D18) y LED en e39-e40,
     Manual 100 % mandado a las 07:15:16 — **falta que Daniel diga si prendió.**
  Si no prende con D18 y el LED directo en la placa: la tierra (a43 → línea −) o la 220 Ω de d40-d43 no están donde
  deberían; probar armándolo idéntico al LED verde (que anda) pero en columnas libres de la mitad izquierda.
- ⬜ **La puerta sigue sin probar**: en 15 min de `mirar_puerta.py` (06:37-06:52) siempre «cerrada» (¿sigue el cable de
  a15 a la línea +?).
- ⬜ **Etapas 20 (puerta corta los 12 V) y 22-24 (pruebas antes de los 12 V):** sin armar.

## 1-bis. De 07:20 a 07:30 (medido)
- 🔴 **LED de la orden con D18: NO prendió** (Manual 100 % mandado 07:21:08; la placa contestó 07:21:10 «orden del
  ventilador (D18) 100 % · puerta 0»). **Decisión de Daniel (07:23): el LED queda así; todo a la XR.** Las etapas
  21/22/25/26 y el diagrama no se actualizan. En el C7 no se muestra el LED de la orden: se muestra «MANUAL 100%».
- 🟡 La placa dice **«puerta 0»** (antes siempre «cerrada»): ¿se soltó el cable de a15? Sin revisar.
- ✅ **El Quest no necesita la WiFi si va por cable:** `SiloWebSocket.cs` prueba primero `ws://localhost:8081`, que
  llega por USB. Quest 3 conectado por USB y `adb reverse` 8081/8082/8083 hecho (07:24).
- ✅ Guardado en Git: serie del 05/12, validación de la predicción y la portada de la maqueta.
- ⬜ Ctrl+Alt+4 pedido a Daniel, sin respuesta. Después: grabar clips (orden abajo).
- 🔴→✅ **La IA (8082) estaba caída a las 07:39** (sin proceso, sin rastro en el log). Levantada 07:40 desde `ia\` con
  `python -u servidor_ia.py` (con `-I` no arranca: no encuentra `plan`). Log en `ia/datos/_log-ia-0740.txt`.
  Comprobado como cliente y en el tablero: «IA: conectada», los 3 sensores, «NO VENTILA» y el «¿Por qué?».
- ✅ Para grabar: tablero abierto (`http://localhost:8795/tablero/tablero.html`) y una ventana «IA - prediccion» con
  `validar_prediccion.py --resumen` (promedio 3 h gana a 30, 60 y 120 min).
- `manual100.py` falla en la consola de Windows por la flecha «→»: correrlo con `PYTHONIOENCODING=utf-8`.

## 1-ter. De 07:40 a 09:50 (hecho y subido; el visor, sin probar con el último Ctrl+Alt+4)
- **Visor (Quest):** la IA llegaba partida (mensaje de 9 KB en 2 pedazos → «SIN CONEXIÓN»): ahora se juntan
  (`JuntarJson` en `PlanCielo.cs`) y se busca por el cable si la placa todavía no conectó. Medidores: adentro a la
  izquierda, afuera a la derecha, más chicos y adelante. Palanca invertida (bajarla abre y ventila al 100 %), 10 cm
  debajo de la base y 24 cm adelante. Gemelo al 0,9. Plan del clima animado (ola, sol/luna/gotas según la IA).
  🆕 09:15: la **ronda es la pestaña RONDA de la consola** (2 paneles flotantes: consola + IA); SILO con 3 barras de
  humedad (raya del 70 %) y 3 fichas (¿hace falta? · ¿afuera seca? · ¿sin rocío?); panel de la IA sin el porqué
  largo, sin historial y sin kWh. Todo compila (0 errores); falta verlo en el Quest.
- **Pitch:** notas con N en una barra abajo (navegación normal) · guion más corto con lo importante resaltado y las
  palabras de Daniel (1, 2, 4, 5, 7) · la portada nombra la seguridad («frena si hay peligro»), 3 ejes en columna ·
  lámina 5 «Se paga solo» con moneda y «pusimos todo» (Bs 362 propio + ≈130 prestado = ≈490) · el 3D usa todo el
  alto (antes, en pantallas < 900 px quedaba al 62 %) y no invade las columnas · rayos X con los colores del visor ·
  el muñequito es un operario (casco, barbijo, chaleco reflectivo). El PDF NO se volvió a exportar.
- **La IA (8082) se cayó a las 07:39**; levantada 07:40 (`ia/datos/_log-ia-0740.txt`).
- 🔴 **10:55: «no encuentra la IA» = se borraron los `adb reverse`** (pasa al reinstalar con Ctrl+Alt+4 o al
  reconectar el cable). Arreglo: `adb reverse tcp:8081 tcp:8081` (y 8082, 8083). Hacerlo después de CADA build.
- 🆕 **11:22: cámara de seguridad = el celular por DroidCam (USB).** App DroidCam OBS en el celular · `adb forward tcp:4747 tcp:4747` ·
  cliente DroidCam en la laptop · `vision_persona.py --camara "DroidCam Video"` en **modo real** (frena con 2 SÍ, suelta con 2 NO;
  decisión de Daniel 11:22). Responde en ~3 s. Apuntar desde arriba hacia adentro del balde. Log `ia/datos/_log-vision-1130.txt`.
- 11:20: RAM liberada (1,7 → 3,1 GB) cerrando Notion, ChatGPT, Chrome, Teams, WhatsApp, Unity Hub, Codex (permiso de Daniel).
- ⬜ Clips: ninguno grabado (la soya no llegó). Guía: `docs/pitch/video/GUIA-TOMAS.md`.

## 2. Páginas que se hicieron esta mañana (todas en el repo y copiadas a Descargas)
- `docs/circuito/armado-por-etapas.html`: 18 fin de carrera · 19 todo junto con TIP31C (para cuando aparezca) ·
  **20** sin transistor, la puerta corta los 12 V · **21** LED de la orden · **22-24** las 3 pruebas antes de los 12 V ·
  **25** LED arriba del ventilador · **26** prueba rápida ¿LED o D5?. 🔴 Las etapas 21, 22, 25 y 26 dicen **D5 / b8**:
  desde las 07:15 la orden sale por **D18 = b9**. Actualizarlas si D18 funciona.
- `docs/circuito/diagrama-completo.html` (dice D5: actualizar a D18 si funciona) · `prueba-compuerta-y-puerta.html` ·
  `docs/maqueta/maqueta-3d-v3.html` (sin TIP31C).
- `herramientas/mirar_puerta.py`: mira la puerta, el estado, el % y la compuerta en vivo (solo lee).

## 3. Lo que falta, en orden
1. ⬜ Saber si el LED prende con D18 (§1.5). Si prende: pasarlo arriba del ventilador con dos cables nuevos bien
   apretados, y actualizar las etapas 21/22/25/26 y el diagrama a D18 / b9.
2. ⬜ Reconectar el Quest con la clave nueva · Ctrl+Alt+4 · `adb reverse` 8081/8082/8083 · recalibrar · grabar **C8**.
3. ⬜ Probar la puerta (etapa 23 con 3,3 V, después la 24 con 12 V, después la 20 con el ventilador).
4. ⬜ Grabar **C4, C1, C2** (`python validar_prediccion.py --resumen`), **C7** (Manual 100 %: LED de la orden + «MANUAL
   100%»), **C6** ⭐ (abrir la tapa: se para por cable, «PUERTA 0%», LED rojo, pitido).
5. ⬜ Clips a `docs/pitch/video/` · ajustar `DEMO` en `v2.plantilla.html` · `python -I exportar-v2.py` · ensayar 3:00. **12:00**.
6. ⬜ Commit de `ia/datos/serie-2026-12-06.csv` al final · preguntar el formato de proyección.

## 4. Estado de los procesos (07:20)
`puente_usb.py` (8081, COM7, reabierto 07:15) · `servidor_ia.py` (8082, desde 05:42) · `registrar.py` · `afuera_clima.py`
corriendo. Cámara (8083) apagada a propósito.

## 5. Reglas
Las de `VUELTA-0640.md` §5. Y: **parar o reiniciar un proceso (el puente, la IA) siempre con permiso de Daniel en el
chat**; el sistema lo bloquea si no.

## 6. Para seguir en otro chat
```
Seguimos con Silo Seguro («Silo Inteligente» en el pitch) en el IEEE UPB 4.0. Código congelado el domingo 06/12 a
las 12:00; Demo Day a las 14:00. Estoy solo armando todo y cansado: pasos cortos, de a uno.

Leé primero, en este orden y nada más:
1. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-0720.md (lo último: firmware cargado 07:15, la orden por D18)
2. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-0640.md (el plan sin TIP31C, el pitch y las reglas)

Lo más importante:
- NO HAY TIP31C: el ventilador lo corta la puerta por cable (etapa 20 de docs\circuito\armado-por-etapas.html).
- El firmware nuevo ya está cargado (07:15): la orden del ventilador sale por D18 (columna b9). Estaba probando un
  LED en e39-e40 con Manual 100 %: todavía no te dije si prendió. Mandale Manual 100 % a la placa con
  herramientas\manual100.py (desde la raíz del repo) y preguntame.
- El Quest perdió la WiFi: hay que ponerle la clave de firmware\silo_seguro\clave_wifi.h.

Dónde está cada cosa:
- Repo: C:\Users\kevin\silo-seguro-ieee-upb (GitHub público, rama main).
- Unity 6000.4.6f1: copia de trabajo en C:\Users\kevin\ieee-entorno\silo-quest\Assets\SiloSeguro. Cada .cs que
  cambies ahí se copia a quest\Assets\SiloSeguro del repo. Compilo yo con Ctrl+Alt+4. Sin Unity:
  python -I herramientas\compilar_quest.py (tiene que decir ERRORES: 0).
- Firmware: arduino-cli del IDE (esp32:esp32:esp32), carga por COM7 (hay que parar puente_usb.py: pedime permiso).
- Puertos: 8081 la placa (puente_usb.py) · 8082 la IA (servidor_ia.py) · 8083 la cámara (apagada, no prenderla).
- Mirar la placa en vivo: python herramientas\mirar_puerta.py [segundos].
- Pitch: docs\pitch\pitch-v2.html (python -I exportar-v2.py desde docs\pitch). Clips en docs\pitch\video\.

Lo primero:
1. Ver si el LED de la orden prende con D18 (Manual 100 %). Si prende, pasarlo arriba del ventilador y actualizar las
   etapas 21, 22, 25, 26 y el diagrama de D5 a D18.
2. Reconectar el Quest, Ctrl+Alt+4 y grabar los clips (C8, C4, C1, C2, C7, C6).
3. Probar la puerta (etapas 23, 24, 20), poner los clips en la lámina 3, rearmar el pitch y ensayar.

Reglas: respondeme solo en español. Commits solo como kendal-dev (lozano.daniel.dev@gmail.com), sin Co-Authored-By
ni firmas de IA, en partes. Máximo 3 agentes a la vez. Nada de 220 V. La IA puede frenar el ventilador, nunca
prenderlo. No inventar cifras. El repo es público: nada de caras, datos personales ni la clave WiFi. No subir
Assets\Resources\DevAgentSettings.asset. No tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto.
No reiniciar ni parar procesos de la laptop sin preguntarme. Los instaladores los corro yo.
```

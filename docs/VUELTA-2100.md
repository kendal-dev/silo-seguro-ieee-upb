# Vuelta de las 21:00 · sáb 05/12 · IEEE UPB 4.0

> 🗄️ **Reemplazada a las 22:15 por [`VUELTA-2200.md`](VUELTA-2200.md)**, el punto de entrada vigente. Esta se
> conserva: cuenta lo que era cierto a las 21:05 (con los puntos 6-8 del §5 marcados como hechos a las 21:40).

Lo que se midió o se probó, no lo que se planea. Reemplaza a [`VUELTA-1700.md`](VUELTA-1700.md) como punto de entrada
(aquella se conserva: cuenta lo que era cierto a las 17:00).

**Plazos:** código congelado el **domingo 06/12 a las 12:00** · Demo Day **domingo 14:00** · pitch 3:00 + 2:00 de preguntas.

## 0. Quién hace qué

| Quién | Se encarga de |
|---|---|
| **Daniel** | El XR (Quest) y la IA |
| **Denzel** | La placa, el circuito y el firmware |
| **José Miguel** | La maqueta física (guía 3D v2: [`maqueta/maqueta-3d-v2.html`](maqueta/maqueta-3d-v2.html)), backend y diseño del tablero |
| **Orlando** | El contacto con el mentor de silos de soya (mensajes en [`pitch/MENTOR-SILO-SOYA.md`](pitch/MENTOR-SILO-SOYA.md) §2-ter) |

## 1. Estado medido a las 21:05

| | Pieza | Estado real |
|---|---|---|
| ⬜ | **Placa (8081)** | **No manda datos desde las 17:44:06** (última fila de `ia/datos/serie-2026-12-05.csv`). El puente `puente_usb.py` no está corriendo. Lo ve Denzel. |
| ✅ | **IA (8082)** | `servidor_ia.py` reiniciado a las 21:00 con todo lo nuevo. Los 8 tests pasan. |
| ✅ | **registrar.py** | Corriendo, esperando a la placa (se reconecta solo). |
| ⬜ | **Cámara (8083)** | Apagada. |
| ✅ | **Tablero** | Revisado en el navegador a 1280×800 con la IA real: sin errores de JavaScript, entra en 800 de alto. |
| 🟡 | **Quest** | Los 18 scripts compilan con **0 errores** (`herramientas/compilar_quest.py`). **Falta compilar en Unity (Ctrl+Alt+4) y verlo en el visor.** |
| ✅ | **Plan B de la demo** | `servidor_falso.py --repetir` repite la serie medida y todo lo marca como REPETICIÓN (ver el README). |

🔴 **El número de ahorro de anoche depende de que la placa y `registrar.py` anden de 22:00 a 06:00.** Si la placa
sigue apagada, el domingo a las 7:00 no hay noche medida y `anoche` sale `null` con su motivo: no se inventa.

## 2. Lo nuevo desde las 17:00

### XR (Quest) · `quest/Assets/SiloSeguro/`

- **Consola del silo** (`PanelControl.cs`): sigue la vista. Tiene un gemelo chico, las etapas, los sensores, botones
  al tacto con la sombra del dedo (`DedosSilo.cs`) y un pie con la IA. El pie muestra «IA · NIVEL · recomendación» y
  cada 5 s alterna con «IA · ANOCHE: …». Si hay punto caliente, el pie va en rojo y la capa o la sonda donde lo ve la
  IA titila en el gemelo chico.
- **Ronda del operario** (`RondaOperario.cs`, pedido del mentor de soya): estado, cambio desde la ronda anterior,
  minutos ventilados y varilla. El botón **REGISTRAR RONDA** guarda la ronda en el visor y **la manda a la laptop**
  por el 8082 (es un dato, no una orden). Avisa «en el visor y en la laptop», o «la laptop no respondió» en ámbar.
  No registra con el sensor de abajo sin leer ni con datos de repetición.
- **Panel de la IA** (`PanelDecisiones.cs`): muestra «Medido anoche» si vino, en qué lugar está el punto caliente y
  si la alerta está en pausa por la puerta.
- **Rayos X** (`RayosX.cs`): la capa caliente titila en rojo.
- **REPETICIÓN / SIMULADO** en la consola, la ronda y los rayos X cuando los datos no son de la placa.

### IA · `ia/` (detalle en [`ia/LEEME.md`](../ia/LEEME.md) §12-14)

- El punto caliente **se pausa con la puerta abierta** (las 29 alertas de 15:49 a 15:54 eran manos con la puerta
  abierta). Vigila además cada sonda de la varilla y el sensor de arriba, y dice dónde.
- `rondas.py`: guarda las rondas del visor en `datos/rondas-AAAA-MM-DD.csv`. El 8082 manda `ultima_ronda`.
- `ahorro_serie.anoche`: el 8082 manda `anoche` (lo medido de 22:00 a 06:00) o `null` con `anoche_motivo`.
- Todos los textos para personas, con coma decimal.
- `registrar.py` guarda `abOk`, `arOk` y `afFuente`, y **no guarda** datos simulados ni repetidos.

### Tablero · `tablero/`

- Tarjeta nueva **«Medido, no estimado»**: lo medido anoche y la última ronda del visor.
- El punto caliente dice dónde. La conexión dice «Repetición» o «Simulado» en ámbar.
- Sin las 4 fuentes que daban 404.

### Otros

- Maqueta 3D v2 por etapas, con el ventilador y la compuerta del servo: [`maqueta/maqueta-3d-v2.html`](maqueta/maqueta-3d-v2.html).
- Mentor de silos de soya: mensajes y preguntas para el encargado del silo (los manda Orlando).
- `herramientas/compilar_quest.py`: verifica que los scripts del Quest compilen sin abrir Unity.

## 3. Contratos nuevos (las claves viejas no cambian)

- **8081, solo desde `servidor_falso.py`:** `"origen": "simulado"` (guion) o `"repeticion"` con `"repHora"`. La placa
  real no manda `origen`.
- **8082, raíz:** `anoche` (o `null`), `anoche_motivo`, `ultima_ronda`.
- **8082, `decisiones.punto_caliente`:** `{alerta, pausado_por_puerta, donde, accion}`. `donde` = `abajo` · `arriba` · `sonda N`.
- **Visor → 8082:** `{"tipo":"ronda","ronda":3,"hora":"2026-12-05 22:01:00","estado":"VIGILAR","abT":20.0,"abHR":71,
  "arT":20.4,"arHR":70,"afT":19.8,"afHR":72,"duty":0,"puerta":0,"min_ventilo":12,"min_aire_secaba":30}`. Un dato
  que falta va como `""`. Lo valida `ia/rondas.py`; lo inválido no se guarda.

## 4. Cómo se prueba

- IA: desde `ia/`, `python test_sensores.py`, `test_decisiones.py`, `test_anoche.py`, `test_rondas.py`,
  `test_servidor_rondas.py`, `test_magnus.py`, `test_prediccion.py` y `test_config.py`.
- Quest sin Unity: `python -I herramientas/compilar_quest.py` → `ERRORES: 0`.
- Quest en el visor: Ctrl+Alt+4 en Unity, aceptar la depuración USB y después
  `adb reverse tcp:8081 tcp:8081`, lo mismo con 8082 y 8083.
- Tablero: `http://localhost:8795/tablero/tablero.html` (o doble clic en el archivo).
- Reiniciar la IA: cerrar `servidor_ia.py` y volver a abrirlo desde `ia/`. Los puertos se leen solo al arrancar.

## 5. Lo que falta, con dueño

1. ⬜ **Daniel:** compilar con Ctrl+Alt+4 y ver en el visor la consola, la ronda (que llegue a la laptop) y la sombra
   de los dedos. Es lo único del XR que no se vio.
2. ⬜ **Denzel:** que la placa vuelva a mandar datos (sin datos desde las 17:44) y que gire el ventilador.
3. ⬜ **Noche:** placa + `registrar.py` andando de 22:00 a 06:00. **Domingo 7:00:** desde `ia/`,
   `python ahorro_serie.py --anoche` y el número al guion, solo si la noche quedó cubierta (exige 432 de 480 min con
   dato: la placa tiene que estar mandando antes de las 22:48). 🗄️ Decía `python ia/ahorro_serie.py`: sin `--anoche`
   toma solo `serie-2026-12-06.csv` (00:00-07:00), que no es la noche (corregido 21:30, commit `b26fa6d`).
   🔧 21:20: `servidor_ia.py` y `registrar.py` se cayeron al cerrarse el chat anterior; se levantaron de nuevo como
   procesos aparte (logs en `ia/datos/_log_*.txt`).
4. ⬜ **Daniel decide:** la regla de incendio en el firmware.
5. ⬜ El nombre del mentor de silos de soya. El tamaño del ventilador real para la maqueta 3D.
6. ✅ Tablero (21:35, `c063b5d`): a 1280×800 «¿Por qué?» se desplaza adentro y el borde de «Decisiones» se
   desvanece mientras queda algo abajo. Medido: el documento sigue en 800 de alto. 🗄️ Decía: «el panel
   «Decisiones» ya se cortaba a 1280×800 y sigue igual».
7. ✅ Gemelo (21:35, `7d52757`): cartel ámbar «REPETICIÓN HH:MM (no es en vivo)» o «SIMULADO (no es la placa)».
   Para probarlo sin pisar la placa: `gemelo.html?esp=ws://localhost:8091` con `servidor_falso.py --puerto 8091`.
8. ✅ Ronda (21:40, `ed73ec1`): el visor dice «en el visor y en la laptop» recién cuando el 8082 reenvía la
   `ultima_ronda` que coincide; mientras, «enviando a la laptop…» en ámbar, y a los 5 s sin respuesta «la laptop no
   confirmó». Compila sin Unity (0 errores); **falta verlo en el visor** con el próximo Ctrl+Alt+4.
9. ⬜ El video de la demo (planeado a las 19:00): sin confirmar si se grabó.
10. ⬜ `docs/pitch/`: lo trabajó otro chat. Se subió tal como estaba a las 21:05, sin revisar en este.

## 6. Reglas que siguen valiendo

- **La IA puede frenar el ventilador, nunca prenderlo.** La ronda del visor es un dato, no una orden.
- **Nada de 220 V.** No inventar cifras. Fotos sin caras.
- **No subir `Assets/Resources/DevAgentSettings.asset`** (token de Meta; está en `.gitignore`).
- **No tocar `Silo.unity`, `.mat`, `.asset` ni `.prefab` con Unity abierto.**
- Commits como `kendal-dev`, sin firmas de IA.

## 7. Para seguir en otro chat

Pegar esto en un chat nuevo de Claude Code (carpeta `C:\Users\kevin\Segundo_Cerebro`):

```
Seguimos con Silo Seguro en el IEEE UPB 4.0. Código congelado el domingo 06/12 a las 12:00; Demo Day a las 14:00.

Leé primero, en este orden y nada más:
1. C:\Users\kevin\silo-seguro-ieee-upb\docs\VUELTA-2100.md (estado medido a las 21:05, contratos, lo que falta con dueño)
2. C:\Users\kevin\silo-seguro-ieee-upb\README.md

Dónde está cada cosa:
- Repo: C:\Users\kevin\silo-seguro-ieee-upb (GitHub, rama main).
- Unity 6000.4.6f1: la copia de trabajo es C:\Users\kevin\ieee-entorno\silo-quest\Assets\SiloSeguro. Cada .cs que
  cambies ahí se copia a quest\Assets\SiloSeguro del repo. Compilo yo en Unity con Ctrl+Alt+4.
- Para ver si compila sin Unity: python -I herramientas\compilar_quest.py (tiene que decir ERRORES: 0).
- Puertos: 8081 la placa (puente_usb.py, COM7, de Denzel) · 8082 la IA (ia\servidor_ia.py) · 8083 la cámara (apagada).
  Después de cada build en el Quest: adb reverse de 8081, 8082 y 8083 (herramienta metavr_run) y verificar con
  device_screenshot.
- Tests de la IA: desde ia\, python test_xxx.py (son 8 y pasaban todos a las 21:00).
- Si cambiás la IA, reiniciá servidor_ia.py desde ia\ (python de C:\Users\kevin\AppData\Local\Python\pythoncore-3.14-64).

Lo primero:
1. Yo compilo con Ctrl+Alt+4 y acepto la depuración USB. Vos hacés el adb reverse y revisás en el visor la consola
   del silo, la ronda del operario (que diga «en el visor y en la laptop») y la sombra de los dedos.
2. Ver si la placa volvió a mandar datos (no manda desde las 17:44). La placa la arregla Denzel: yo sigo con XR e IA.
3. Domingo 7:00: desde ia\, python ahorro_serie.py --anoche y el número al guion, solo si la noche de 22:00 a 06:00
   quedó medida.

Reglas: respondeme solo en español. Commits solo como kendal-dev (lozano.daniel.dev@gmail.com), sin Co-Authored-By
ni firmas de IA, en partes. Máximo 3 agentes a la vez. Nada de 220 V. La IA puede frenar el ventilador, nunca
prenderlo. No inventar cifras. Fotos sin caras. No subir Assets\Resources\DevAgentSettings.asset (token de Meta). No
tocar Silo.unity, .mat, .asset ni .prefab mientras Unity está abierto. docs\pitch\ lo trabaja otro chat: no lo toques
sin preguntarme. Los instaladores los corro yo.
```

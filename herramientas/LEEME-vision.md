# Visión · ¿persona dentro del silo?

`vision_persona.py` mira la maqueta (el balde, desde arriba) con la cámara de la laptop
(«USB2.0 FHD UVC WebCam», nunca la IR) y le pregunta a **qwen2.5vl:3b** en Ollama, local, si
hay una persona, una mano, un brazo o un muñequito.

**Regla del producto: la IA puede FRENAR el ventilador, nunca prenderlo.** La puerta por cable
es la primera defensa; la cámara es la segunda.

## Uso

```
python herramientas/vision_persona.py                           # órdenes por el puente USB (ws://localhost:8081)
python herramientas/vision_persona.py --url ws://192.168.4.1:81  # directo al ESP32 por su WiFi
python herramientas/vision_persona.py --seco                    # mira y publica en el 8083, sin mandar órdenes
python herramientas/vision_persona.py --probar foto1.jpg foto2.jpg --prompts 1 2 3   # compara prompts con fotos sueltas
```

Otras opciones: `--camara` (nombre dshow o número de la lista), `--lado 448`, `--cada 2`,
`--prompt 2` (el que se usa por defecto), `--timeout 15`. Lo arranca `arrancar.ps1` en la
ventana «VISION · PERSONA» cuando hay ESP32 por USB.

🔧 **Arranca en `--seco`** (revisión del 05/12): la cámara de la laptop mira a quien está sentado
frente a ella, contesta SÍ siempre y frenaría el silo toda la demo. Cuando la cámara ya apunta
al balde: Ctrl+C en la ventana «VISION · PERSONA» y `python -I herramientas\vision_persona.py`
sin `--seco`.

## Órdenes al silo

| Cuándo | Orden |
|---|---|
| 2 SÍ seguidos, y después en cada SÍ (renueva) | `{"cmd":"persona","on":1}` |
| 2 NO seguidos, si estaba activa | `{"cmd":"persona","on":0}` |
| Ollama falla o tarda más de 15 s | **nada** |

El firmware suelta solo si pasan 8 s sin un `on:1` (se nota entre 8 y 10 s, porque decide
cada 2 s): si Ollama se cuelga o se cierra la laptop, el silo no queda trabado.
En el JSON del ESP32: `"estado":"persona"` y `"persona":1`.

## Contrato del 8083 (tablero y Quest)

`ws://<ip-laptop>:8083`, un mensaje por análisis (≈ cada 3 s: la respuesta tarda ≈ 3 s). Al
conectarse se recibe el último.

```json
{"persona": true, "crudo": "YES", "latencia_ms": 2941, "hora": "12:12:15",
 "foto": "data:image/jpeg;base64,...", "modelo": "qwen2.5vl:3b", "activa": true}
```

- `persona`: lo que vio en ESTE cuadro.
- `activa`: si el script tiene al silo frenado (ya mandó `on:1` y todavía no `on:0`). En `--seco`
  se calcula igual, pero no se manda.
- `foto`: miniatura de 320 px, JPEG calidad 60.
- Si Ollama falla: `"crudo":"ERROR"`, `"latencia_ms":null`, `"foto":null` y un campo `"error"`.

La última foto y el veredicto quedan en `herramientas/_vision/` (`ultima.jpg`, `ultimo.json`;
fuera de Git).

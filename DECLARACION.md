# Qué trajimos hecho y qué hicimos en el evento

**Silo Seguro · SekaiXR Labs · IEEE UPB Hackathon 4.0 (5 y 6 de diciembre de 2026)**

La organización nos confirmó por el grupo del evento (02/12/2026) que se podían traer avances propios
declarándolos. ⬜ *Completar: quién lo confirmó en la acreditación y a qué hora.*

## Antes del evento (29/11 al 04/12)

- La idea, la investigación del problema (secado y almacenamiento de soya, el clima de Santa Cruz) y el plan.
- Un ensayo del firmware del ESP32, del tablero web y de la escena del Meta Quest 3, probados con un servidor
  de datos falso y con un DHT22.
- La compra de las piezas.

Ese ensayo vive en otro repositorio, privado. **No se copia acá como si fuera nuevo:** lo que reusamos entró en
commits marcados `[previo declarado]` y se anota abajo.

### Partes reusadas del ensayo

| Hora | Qué | Commit |
|---|---|---|
| sáb 08:27 | Firmware del ESP32 (`firmware/`) | `1e9e651` |
| sáb 08:27 | Puente USB, servidor falso y chequeo (`herramientas/`) | `7ea561e` |
| sáb 08:27 | Tablero web (`tablero/`) | `8c4e26d` |
| sáb 08:27 | Escena y scripts del Meta Quest 3 (`quest/`) | `fed7b7a` |
| sáb 08:29 | Deck del pitch y maqueta 3D (`docs/pitch/`) | `a4f5666` |
| sáb 08:29 | Guías del circuito y ficha del proyecto (`docs/circuito/`) | `1c3066f` |

Los seis commits llevan `[previo declarado]` en el título. Todo commit sin esa marca es trabajo del evento.

## En el evento (desde el sábado 05/12, 08:00)

Todo lo demás. El detalle, con hora, en [`BITACORA.md`](BITACORA.md).

## Cómo usamos la IA

Usamos IA (Claude y ChatGPT) como apoyo para investigar, escribir y revisar código, revisar el pitch y preparar
materiales, siempre dirigida por el equipo. Cada integrante sabe explicar su parte: Denzel el firmware,
Luis Miguel el tablero, Daniel el visor y la regla de control.

Dentro del producto no corre ningún modelo de lenguaje. La decisión de ventilar es una regla física
(fórmula de Magnus). Encima va un aviso temprano por tendencia (regresión lineal sobre la serie de los sensores),
que solo informa y nunca prende el ventilador.

## Librerías y fuentes

DHT sensor library y Adafruit Unified Sensor (Adafruit) · WebSockets (Markus Sattler) · OneWire ·
DallasTemperature · NativeWebSocket (endel) · Meta XR SDK · Open-Meteo (pronóstico del clima) ·
fórmula de Magnus para la humedad absoluta y el punto de rocío.

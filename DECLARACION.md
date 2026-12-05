# Qué trajimos hecho y qué hicimos en el evento

**Silo Seguro · SekaiXR Labs · IEEE UPB Hackathon 4.0 (5 y 6 de diciembre de 2026)**

La organización nos confirmó por el grupo del evento (02/12/2026) que se podían traer avances propios
declarándolos. ⬜ *Completar: quién lo confirmó en la acreditación y a qué hora.*

## Antes del evento (29/11 al 04/12)

- La idea, la investigación del problema (secado y almacenamiento de soya, el clima de Santa Cruz) y el plan.
- Un ensayo del firmware del ESP32, del tablero web y de la escena del Meta Quest 3, probados con un servidor
  de datos falso y con un DHT22.
- La compra de las piezas.

Ese ensayo vive en otro repositorio, privado. **No se copia acá como si fuera nuevo.** Si reusamos alguna parte,
entra en un solo commit con el título «avance previo declarado» y se anota abajo.

### Partes reusadas del ensayo

| Hora | Qué | Commit |
|---|---|---|
| — | ⬜ ninguna por ahora | — |

## En el evento (desde el sábado 05/12, 08:00)

Todo lo demás. El detalle, con hora, en [`BITACORA.md`](BITACORA.md).

## Cómo usamos la IA

Usamos IA (Claude y ChatGPT) como apoyo para investigar, escribir y revisar código, revisar el pitch y preparar
materiales, siempre dirigida por el equipo. Cada integrante sabe explicar su parte: Denzel el firmware,
Luis Miguel el tablero, Daniel el visor y la regla de control.

Dentro del producto corre una IA local (Ollama, modelo qwen2.5), sin internet.

## Librerías y fuentes

DHT sensor library y Adafruit Unified Sensor (Adafruit) · WebSockets (Markus Sattler) · OneWire ·
DallasTemperature · NativeWebSocket (endel) · Meta XR SDK · Open-Meteo (pronóstico del clima) ·
fórmula de Magnus para la humedad absoluta y el punto de rocío.

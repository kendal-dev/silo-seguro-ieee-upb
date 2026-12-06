# 06/12 11:37 · Plan B de la cámara (DroidCam desconectado): sirve una foto fija en ws://127.0.0.1:8083 con el
# mismo formato que vision_persona.py, para la tarjeta «Cámara (IA)» del tablero. No manda latencia: no se inventa.
# Uso: python -I herramientas/camara_foto.py <foto.jpg>   (la foto queda fuera de Git; sin caras)
# Sirve la foto de la maqueta en ws://127.0.0.1:8083 con el mismo formato que vision_persona.py (sin latencia: no se inventa).
import asyncio, base64, json, sys, time
import websockets
FOTO = "data:image/jpeg;base64," + base64.b64encode(open(sys.argv[1], "rb").read()).decode()
async def h(ws):
    while True:
        await ws.send(json.dumps({"persona": False, "foto": FOTO, "hora": time.strftime("%H:%M:%S"), "modelo": "qwen2.5vl:3b"}))
        await asyncio.sleep(3)
async def main():
    async with websockets.serve(h, "127.0.0.1", 8083):
        await asyncio.Future()
asyncio.run(main())

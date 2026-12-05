# WebSocket de la IA en el puerto 8082: cada 10 s recalcula el plan y lo manda a todos
# (Quest y tablero). No toca el 8081: el silo sigue andando aunque esto se caiga.
# 🆕 05/12: suma la clave "decisiones" (decisiones.py) con la última lectura EN VIVO del 8081
#   (si el 8081 no responde en 3 s, usa la última fila del CSV).
# Uso: python servidor_ia.py        · Ctrl+C para cortar
import asyncio, json, sys
import websockets
from websockets.asyncio.server import serve, broadcast
import plan, decisiones

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

PUERTO = 8082
SILO = "ws://localhost:8081"
clientes = set()
ultimo = "{}"

async def leer_vivo():
    """Una lectura del 8081, o None si no responde en 3 s."""
    try:
        async with websockets.connect(SILO, open_timeout=3) as ws:
            d = json.loads(await asyncio.wait_for(ws.recv(), 3))
            d["_fuente"] = "8081"
            return d
    except Exception:
        return None

def recalcular(vivo=None):
    global ultimo
    try:
        p = plan.construir_plan()
        plan.guardar(p)
        try:
            p["decisiones"] = decisiones.construir(p, vivo or decisiones.vivo_del_csv())
        except Exception as e:                  # decisiones roto no tumba el plan
            p["decisiones"] = {"error": str(e)}
        ultimo = json.dumps(p, ensure_ascii=False)
    except (SystemExit, Exception) as e:        # un pronóstico vencido no tumba el servidor
        ultimo = json.dumps({"error": str(e)}, ensure_ascii=False)
    return ultimo

async def atender(ws):
    clientes.add(ws)
    try:
        await ws.send(ultimo)                   # el que entra recibe el plan al toque
        async for _ in ws:                      # la IA no recibe órdenes: solo informa
            pass
    finally:
        clientes.discard(ws)

async def ciclo():
    while True:
        vivo = await leer_vivo()
        broadcast(clientes, await asyncio.to_thread(recalcular, vivo))   # Ollama tarda: fuera del bucle
        await asyncio.sleep(10)

async def main():
    await asyncio.to_thread(recalcular, await leer_vivo())
    async with serve(atender, "0.0.0.0", PUERTO):
        print(f"IA en ws://0.0.0.0:{PUERTO} (plan cada 10 s)", flush=True)
        await ciclo()

if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass

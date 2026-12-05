# WebSocket de la IA en el puerto 8082: cada 10 s recalcula el plan y lo manda a todos
# (Quest y tablero). No toca el 8081: el silo sigue andando aunque esto se caiga.
# Uso: python servidor_ia.py        · Ctrl+C para cortar
import asyncio, json, sys
from websockets.asyncio.server import serve, broadcast
import plan

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

PUERTO = 8082
clientes = set()
ultimo = "{}"

def recalcular():
    global ultimo
    try:
        p = plan.construir_plan()
        plan.guardar(p)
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
        broadcast(clientes, recalcular())
        await asyncio.sleep(10)

async def main():
    recalcular()
    async with serve(atender, "0.0.0.0", PUERTO):
        print(f"IA en ws://0.0.0.0:{PUERTO} (plan cada 10 s)", flush=True)
        await ciclo()

if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass

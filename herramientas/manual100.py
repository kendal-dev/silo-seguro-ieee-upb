# 🆕 06/12 07:20 · Manda Manual 100 % por el puente (como el botón del tablero) y muestra lo que contesta la placa 12 s.
import asyncio, json, time, websockets

async def main():
    async with websockets.connect("ws://localhost:8081") as ws:
        await ws.send(json.dumps({"cmd": "manual", "duty": 100}))
        print(time.strftime("%H:%M:%S"), "→ mandado: Manual 100 %", flush=True)
        fin = time.time() + 12
        antes = None
        while time.time() < fin:
            try:
                m = json.loads(await asyncio.wait_for(ws.recv(), 5))
            except Exception:
                continue
            k = (m.get("estado"), m.get("modo"), m.get("duty"), m.get("lcd"))
            if k != antes:
                print(time.strftime("%H:%M:%S"), f"estado {m.get('estado')} · modo {m.get('modo')} · orden del ventilador (D18) {m.get('duty')} % · puerta {m.get('puerta')}", flush=True)
                antes = k

asyncio.run(main())

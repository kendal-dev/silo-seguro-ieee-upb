# 🆕 06/12 05:50 · Mira la placa en vivo (por el puente USB, ws://localhost:8081) y escribe una línea cada vez que
# cambia la PUERTA, el estado, el ventilador o la compuerta. Para probar el fin de carrera sin mirar el tablero.
# Solo lee: no manda ninguna orden a la placa.
# Uso: python herramientas/mirar_puerta.py [segundos]   (por defecto 300)
import asyncio, json, sys, time

URL = "ws://localhost:8081"


async def mirar(segundos):
    import websockets
    fin = time.time() + segundos
    antes = None
    print(f"Mirando la placa {segundos} s en {URL}. Abrí y cerrá la tapa.", flush=True)
    async with websockets.connect(URL) as ws:
        while time.time() < fin:
            try:
                m = json.loads(await asyncio.wait_for(ws.recv(), timeout=10))
            except asyncio.TimeoutError:
                print(time.strftime("%H:%M:%S"), "· 10 s sin datos de la placa", flush=True)
                continue
            except ValueError:
                continue
            ahora = (m.get("puerta"), m.get("estado"), m.get("duty"), m.get("compuerta"))
            if ahora != antes:
                p = {1: "ABIERTA", 0: "cerrada"}.get(m.get("puerta"), "?")
                print(f"{time.strftime('%H:%M:%S')} · puerta {p:<7} · estado {m.get('estado')} · "
                      f"ventilador {m.get('duty')} % · compuerta {m.get('compuerta')}°", flush=True)
                antes = ahora
    print("Listo.", flush=True)


if __name__ == "__main__":
    asyncio.run(mirar(int(sys.argv[1]) if len(sys.argv) > 1 else 300))

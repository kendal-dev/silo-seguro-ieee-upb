# Prueba de todo el silo POR TURNOS (05/12, IEEE UPB 4.0): luces y sonido → servo → ventilador.
# Por turnos a propósito: el servo toma corriente del USB y, junto con todo lo demás, puede reiniciar el ESP32.
# En cada turno vigila que la placa siga mandando datos (si se corta → el USB no da abasto: capacitor o 5 V aparte).
# Al final deja todo como estaba: LEDs a la regla, servo a la regla, ventilador en automático.
# Uso:  python -I herramientas\prueba_por_turnos.py      (necesita el puente en ws://localhost:8081)
import asyncio, json, sys, time
import websockets

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

URL = "ws://localhost:8081"
ultimo = {"d": None, "t": 0.0}
huecos = []

async def escuchar(ws):
    async for m in ws:
        try:
            d = json.loads(m)
        except ValueError:
            continue
        if isinstance(d, dict) and "estado" in d:
            ahora = time.monotonic()
            if ultimo["t"] and ahora - ultimo["t"] > 4.5:
                huecos.append(round(ahora - ultimo["t"], 1))
            ultimo["d"], ultimo["t"] = d, ahora

async def orden(ws, **kw):
    await ws.send(json.dumps(kw))

async def esperar(s):
    await asyncio.sleep(s)

def viva():
    return time.monotonic() - ultimo["t"] < 5

async def main():
    try:
        ws = await websockets.connect(URL, open_timeout=5)
    except Exception as e:
        print(f"✖ No conecta a {URL} ({type(e).__name__}). Abrí el puente."); return 1
    oyente = asyncio.create_task(escuchar(ws))
    await esperar(4)
    d = ultimo["d"]
    if not d:
        print("✖ La placa no manda datos: desenchufá y enchufá el USB."); return 1
    print(f"Placa OK · estado={d['estado']} · puerta={'ABIERTA' if d.get('puerta') else 'cerrada'} · "
          f"abajo {d['abajo']['T']} °C {d['abajo']['HR']} % · arriba {'ok' if d.get('arOk', 1) else 'sin dato'} · "
          f"afuera={d.get('afFuente')} · pantalla={'sí' if d.get('lcd') else 'no'}")
    ok = {}
    try:
        # ---------- TURNO 1: luces, pantalla y sonido ----------
        print("\nTURNO 1 · luces, pantalla y sonido (mirá la placa)")
        for nombre, (r, g, b) in [("rojo", (255, 0, 0)), ("verde", (0, 255, 0)), ("azul", (0, 0, 255)), ("blanco", (255, 255, 255))]:
            await orden(ws, cmd="rgb", r=r, g=g, b=b); print(f"  RGB {nombre}"); await esperar(0.8)
        await orden(ws, cmd="led", color="verde", on=1); await esperar(0.6)
        await orden(ws, cmd="led", color="rojo", on=1); await esperar(0.6)
        await orden(ws, cmd="led", color="verde", on=0); await orden(ws, cmd="led", color="rojo", on=0)
        for hz in (523, 659, 784, 1047):                      # do-mi-sol-do: sube = «todo bien»
            await orden(ws, cmd="tono", hz=hz, ms=180); await esperar(0.25)
        await esperar(1)
        ok["turno 1"] = viva(); print("  placa sigue mandando:", "✔" if ok["turno 1"] else "✖")

        # ---------- TURNO 2: servo (compuerta) ----------
        print("\nTURNO 2 · servo = compuerta: abre a 90°, vuelve a 0°")
        await orden(ws, cmd="servo", ang=90); await esperar(2.5)
        c1 = (ultimo["d"] or {}).get("compuerta")
        await orden(ws, cmd="servo", ang=0); await esperar(2.5)
        c2 = (ultimo["d"] or {}).get("compuerta")
        ok["turno 2"] = viva()
        print(f"  la placa informó compuerta {c1}° → {c2}° · sigue mandando:", "✔" if ok["turno 2"] else "✖ (se reinició: el servo tiró del USB)")

        # ---------- TURNO 3: ventilador ----------
        print("\nTURNO 3 · ventilador")
        if (ultimo["d"] or {}).get("puerta"):
            print("  ✖ la placa ve la PUERTA ABIERTA (D23 sin 3V3): el ventilador queda en 0 % a propósito.")
            print("    Cable de la columna de D23 (a15) a la línea + de la grande, y corré esto de nuevo.")
            ok["turno 3"] = None
        else:
            for duty in (60, 100):
                await orden(ws, cmd="manual", duty=duty); await esperar(4)
                print(f"  mandé {duty} % → la placa dice duty={(ultimo['d'] or {}).get('duty')} %, estado={(ultimo['d'] or {}).get('estado')}")
            await orden(ws, cmd="auto")
            ok["turno 3"] = viva(); print("  placa sigue mandando:", "✔" if ok["turno 3"] else "✖")

        # ---------- CIERRE: todo junto, corto ----------
        if all(v for v in ok.values() if v is not None):
            print("\nCIERRE · RGB verde + do agudo")
            await orden(ws, cmd="rgb", r=0, g=255, b=0); await orden(ws, cmd="tono", hz=1319, ms=300); await esperar(1)
    finally:
        await orden(ws, cmd="fin_prueba"); await orden(ws, cmd="auto")
        await esperar(1); oyente.cancel(); await ws.close()
    print("\nResumen:", " · ".join(f"{k} {'✔' if v else ('—' if v is None else '✖')}" for k, v in ok.items()))
    if huecos:
        print(f"⚠ La placa dejó de mandar {len(huecos)} vez/veces ({huecos} s): posible reinicio por corriente del USB.")
    print("(todo vuelve solo a la regla: LEDs, servo en 30 s, ventilador en automático)")
    return 0

if __name__ == "__main__":
    try:
        sys.exit(asyncio.run(main()))
    except KeyboardInterrupt:
        print("\nCortado.")

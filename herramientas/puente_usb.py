# Puente USB: el ESP32 real, enchufado por cable, aparece en ws://localhost:8081 como si fuera el servidor falso.
# Sirve para usar el tablero (y el Quest, si está en la misma red que la laptop) SIN pasar la laptop al WiFi
# «SiloSeguro» (que la deja sin internet).
#   El ESP32 manda su JSON por el cable cada 2 s → el puente lo reparte a todos los clientes WebSocket.
#   Lo que manda un cliente ({"cmd":"led",...}) → el puente lo escribe en el cable (el firmware del 04/12 lo lee).
# Uso:  python -I silo-seguro/tools/puente_usb.py [COM7] [8081]
# Sin librerías nuevas: abre el puerto como archivo de Windows y le pone timeouts con ctypes (no hace falta pyserial).
import asyncio, ctypes, json, msvcrt, socket, subprocess, sys
from ctypes import wintypes
import websockets

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)
except Exception:
    pass

PUERTO = sys.argv[1] if len(sys.argv) > 1 else "COM7"
WS = int(sys.argv[2]) if len(sys.argv) > 2 else 8081
clientes = set()


class COMMTIMEOUTS(ctypes.Structure):
    _fields_ = [(n, wintypes.DWORD) for n in ("RI", "RTM", "RTC", "WTM", "WTC")]


def abrir():
    # 115200 8N1, sin DTR/RTS: así abrir el puerto no reinicia el ESP32
    subprocess.run(["mode", PUERTO, "BAUD=115200", "PARITY=N", "DATA=8", "STOP=1", "DTR=OFF", "RTS=OFF"],
                   shell=True, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    f = open(r"\\.\%s" % PUERTO, "r+b", buffering=0)
    t = COMMTIMEOUTS(0xFFFFFFFF, 0, 0, 0, 500)  # leer: vuelve enseguida con lo que haya
    if not ctypes.windll.kernel32.SetCommTimeouts(msvcrt.get_osfhandle(f.fileno()), ctypes.byref(t)):
        raise OSError("no pude configurar el puerto " + PUERTO)
    return f


def ip_local():
    try:
        s = socket.socket(socket.AF_INET, socket.SOCK_DGRAM); s.connect(("8.8.8.8", 80)); ip = s.getsockname()[0]; s.close()
        return ip
    except OSError:
        return "?"


cable = {"f": None}  # el puerto abierto; None mientras el ESP32 está desenchufado


def cerrar_cable(motivo):
    print("⚠ el cable se cortó (%s) · reintento cada 2 s" % motivo)
    try:
        cable["f"].close()
    except (OSError, AttributeError):
        pass
    cable["f"] = None


async def leer_cable():
    # Si el ESP32 se desenchufa (o se reinicia y Windows le da el COM de nuevo), el puerto viejo queda muerto:
    # se cierra y se reabre solo cuando vuelve. Antes quedaba colgado: aceptaba clientes y no mandaba nada.
    buf, ultimo = b"", asyncio.get_running_loop().time()
    while True:
        ahora = asyncio.get_running_loop().time()
        if cable["f"] is None:
            try:
                cable["f"] = abrir(); buf, ultimo = b"", ahora
                print("✔ cable conectado en", PUERTO)
            except OSError:
                await asyncio.sleep(2); continue
        try:
            nuevo = cable["f"].read(4096) or b""
        except OSError as e:
            cerrar_cable(e); await asyncio.sleep(2); continue
        if nuevo:
            buf += nuevo; ultimo = ahora
        elif ahora - ultimo > 10:  # la placa manda cada 2 s: 10 s mudo = puerto muerto
            cerrar_cable("10 s sin datos"); await asyncio.sleep(2); continue
        while b"\n" in buf:
            linea, buf = buf.split(b"\n", 1)
            texto = linea.decode("utf-8", "replace").strip()
            if texto.startswith("{"):
                if clientes:
                    websockets.broadcast(clientes, texto)
                try:
                    d = json.loads(texto)
                    print("  placa: %s · puerta=%s · duty=%s · prueba=%s" % (d.get("estado"), d.get("puerta"), d.get("duty"), d.get("prueba")))
                except ValueError:
                    pass
            elif texto:
                print("  placa dice:", texto)
        await asyncio.sleep(0.05)


async def atender(ws):
    clientes.add(ws)
    print("+ cliente conectado (%d)" % len(clientes))
    try:
        async for m in ws:
            m = (m if isinstance(m, str) else m.decode()).replace("\n", " ").strip()
            if m and cable["f"] is not None:
                try:
                    cable["f"].write((m + "\n").encode())
                    print("→ orden al cable:", m)
                except OSError as e:
                    print("⚠ no pude mandar la orden:", e)
    finally:
        clientes.discard(ws)
        print("- cliente desconectado (%d)" % len(clientes))


async def main():
    try:
        cable["f"] = abrir()
    except OSError as e:
        print("⚠ %s no está (%s). Espero a que enchufes el ESP32..." % (PUERTO, e))
    print("Puente USB listo: %s ↔ ws://localhost:%d  (y ws://%s:%d para el Quest en la misma red)" % (PUERTO, WS, ip_local(), WS))
    print("Abrí el tablero (silo-seguro/web/tablero.html) y tocá Conectar. Ctrl+C para cortar.")
    async with websockets.serve(atender, "0.0.0.0", WS):
        await leer_cable()


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        print("Puente cerrado.")
    except OSError as e:
        print("No pude abrir %s: %s. ¿Está enchufado el ESP32? ¿Otro programa (Arduino IDE, monitor serie) lo tiene abierto?" % (PUERTO, e))

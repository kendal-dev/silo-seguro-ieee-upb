# Guarda cada lectura del silo en ia/datos/serie-AAAA-MM-DD.csv (una fila por mensaje).
# Se conecta como CLIENTE al 8081 (puente_usb.py o servidor_falso.py): no toca nada de lo que anda.
# Uso: python registrar.py [ws://localhost:8081]     · Ctrl+C para cortar
import asyncio, csv, datetime, json, os, sys
import websockets

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")   # la consola de Windows (cp1252) no imprime la flecha

AQUI = os.path.dirname(os.path.abspath(__file__))
DATOS = os.path.join(AQUI, "datos")
COLUMNAS = ["hora", "abajo_T", "abajo_HR", "arriba_T", "arriba_HR", "afuera_T", "afuera_HR",
            "ds0", "ds1", "ds2", "ds3", "duty", "puerta", "estado", "modo",
            "abOk", "arOk", "afFuente"]     # 🆕 05/12 (B3): si cada sensor es real, al final


def plano(d):
    fila = {"hora": datetime.datetime.now().isoformat(timespec="seconds")}
    for lugar in ("abajo", "arriba", "afuera"):
        x = d.get(lugar) or {}
        fila[f"{lugar}_T"], fila[f"{lugar}_HR"] = x.get("T", ""), x.get("HR", "")
    ds = d.get("ds") or []
    for i in range(4):
        fila[f"ds{i}"] = ds[i] if i < len(ds) and ds[i] is not None else ""
    for k in ("duty", "puerta", "estado", "modo", "abOk", "arOk", "afFuente"):
        fila[k] = d.get(k, "")
    return fila

def archivo_de_hoy():
    return os.path.join(DATOS, f"serie-{datetime.date.today().isoformat()}.csv")

def guardar(fila):
    ruta = archivo_de_hoy()
    nuevo = not os.path.exists(ruta)
    campos = COLUMNAS
    if not nuevo:
        # Un CSV empezado con las columnas viejas sigue con ellas: nunca se mezclan dos formatos en un archivo
        with open(ruta, encoding="utf-8") as f:
            campos = next(csv.reader(f), None) or COLUMNAS
    with open(ruta, "a", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=campos, extrasaction="ignore")
        if nuevo:
            w.writeheader()
        w.writerow(fila)

async def main(url):
    os.makedirs(DATOS, exist_ok=True)
    n = 0
    avisado = False
    while True:
        try:
            async with websockets.connect(url, open_timeout=5) as ws:
                print("Registrando desde", url, "→", archivo_de_hoy(), flush=True)
                while True:
                    # 🆕 05/12 15:05: vigilante. Si el puente se cae «a medias» (USB trabado), la conexión
                    # queda abierta sin datos y antes esperaba para siempre. Sin datos en 15 s → reconecta.
                    msg = await asyncio.wait_for(ws.recv(), 15)
                    try:
                        d = json.loads(msg)
                        if d.get("origen") in ("simulado", "repeticion"):
                            # 🆕 05/12 21:40: lo del servidor falso (guion o repetición) NO es una medición
                            if not avisado:
                                print("Llegan datos", d["origen"], "(servidor falso): no se guardan", flush=True)
                                avisado = True
                            continue
                        avisado = False
                        guardar(plano(d))
                        n += 1
                        if n % 30 == 0:
                            print(f"  {n} filas", flush=True)
                    except (ValueError, AttributeError):
                        pass                      # mensaje que no es una lectura: se ignora
        except asyncio.TimeoutError:
            print("15 s sin datos de la placa: reconecto", flush=True)
            await asyncio.sleep(1)
        except Exception as e:                    # 🆕 cualquier otra falla tampoco lo mata
            print("Sin conexión, reintento en 3 s:", type(e).__name__, e, flush=True)
            await asyncio.sleep(3)

if __name__ == "__main__":
    try:
        asyncio.run(main(sys.argv[1] if len(sys.argv) > 1 else "ws://localhost:8081"))
    except KeyboardInterrupt:
        pass

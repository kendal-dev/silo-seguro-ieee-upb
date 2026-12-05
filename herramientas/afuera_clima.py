# Manda al ESP32 el aire de AFUERA con el clima real de Santa Cruz, cada minuto.
# Para cuando no hay sensor de afuera: sin este dato, la regla no ventila sola (no sabe si el aire seca).
# En un silo real va un sensor en el techo; acá usamos la estación meteorológica (Open-Meteo).
#
#   python herramientas/afuera_clima.py                      -> por el puente USB (ws://localhost:8081)
#   python herramientas/afuera_clima.py ws://192.168.4.1:81  -> directo al ESP32 por su WiFi (sin internet: usa el pronóstico guardado)
#
# Orden que manda: {"cmd":"afuera","T":31.2,"HR":48}. El firmware la toma en silencio y la usa 15 min.
# Si hay sensor de afuera leyendo, el firmware le hace caso al sensor y no a esto.
import asyncio, datetime, json, os, sys, urllib.request
import websockets

URL_WS = sys.argv[1] if len(sys.argv) > 1 else "ws://localhost:8081"
CADA = 60
LAT, LON = -17.78, -63.18
API = ("https://api.open-meteo.com/v1/forecast?latitude=%s&longitude=%s"
       "&current=temperature_2m,relative_humidity_2m&timezone=America%%2FLa_Paz" % (LAT, LON))
DATOS = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ia", "datos")


def clima_ahora():
    """(T, HR, de dónde salió). Primero el dato actual en internet; si no hay, la hora de hoy del pronóstico guardado."""
    try:
        with urllib.request.urlopen(API, timeout=8) as r:
            c = json.load(r)["current"]
        return float(c["temperature_2m"]), float(c["relative_humidity_2m"]), "Open-Meteo, ahora"
    except Exception as e:
        motivo = str(e)[:60]
    hoy = datetime.datetime.now()
    archivo = os.path.join(DATOS, "clima-%s.json" % hoy.strftime("%Y-%m-%d"))
    try:
        h = json.load(open(archivo, encoding="utf-8"))["hourly"]
        clave = hoy.strftime("%Y-%m-%dT%H:00")
        i = h["time"].index(clave)
        return float(h["temperature_2m"][i]), float(h["relative_humidity_2m"][i]), "pronóstico guardado de las %s" % clave[-5:]
    except Exception:
        print("⚠ sin internet (%s) y sin pronóstico guardado de hoy: no mando nada" % motivo)
        return None


async def main():
    print("Afuera = clima de Santa Cruz → %s, cada %d s" % (URL_WS, CADA))
    while True:
        dato = await asyncio.to_thread(clima_ahora)
        if dato:
            T, HR, origen = dato
            orden = json.dumps({"cmd": "afuera", "T": round(T, 1), "HR": round(HR, 1)})
            try:
                async with websockets.connect(URL_WS, open_timeout=5) as ws:
                    await ws.send(orden)
                print("%s  afuera %.1f °C · %.0f %%  (%s)" % (datetime.datetime.now().strftime("%H:%M:%S"), T, HR, origen))
            except Exception as e:
                print("⚠ no llegué a %s (%s): reintento en %d s" % (URL_WS, str(e)[:60], CADA))
        await asyncio.sleep(CADA)


if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass

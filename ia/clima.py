# Pronóstico de Open-Meteo → hora por hora, ¿el aire de afuera secaría el grano?
# Uso: python clima.py                      (grano = último dato del CSV de hoy)
#      python clima.py 24 75                (grano a 24 °C y 75 %)
#      python clima.py --bajar              (baja el pronóstico de nuevo; necesita internet)
import datetime, glob, json, math, os, sys, urllib.parse, urllib.request
import config
from magnus import aire_sirve, rocio

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

AQUI = os.path.dirname(os.path.abspath(__file__))
DATOS = os.path.join(AQUI, "datos")
LAT, LON = config.get("ubicacion.lat"), config.get("ubicacion.lon")   # alias (Santa Cruz de la Sierra); vive en config.json

def url():
    """URL de Open-Meteo con la ubicación de config.json (por defecto, idéntica a la de antes)."""
    return ("https://api.open-meteo.com/v1/forecast?latitude=%s&longitude=%s"
            "&hourly=temperature_2m,relative_humidity_2m,dew_point_2m"
            "&timezone=%s&forecast_days=3"
            % (config.get("ubicacion.lat"), config.get("ubicacion.lon"),
               urllib.parse.quote(config.get("ubicacion.zona"), safe="")))

URL = url()

def bajar():
    with urllib.request.urlopen(url(), timeout=20) as r:
        d = json.loads(r.read().decode("utf-8"))
    hoy = datetime.date.today().isoformat()
    ruta = os.path.join(DATOS, f"clima-{hoy}.json")
    with open(ruta, "w", encoding="utf-8") as f:
        json.dump(d, f, ensure_ascii=False)
    return ruta

def ultimo_pronostico():
    rutas = sorted(glob.glob(os.path.join(DATOS, "clima-*.json")))
    if not rutas:
        raise SystemExit("No hay clima-*.json en ia/datos/. Corré: python clima.py --bajar")
    with open(rutas[-1], encoding="utf-8") as f:
        return json.load(f), os.path.basename(rutas[-1])

def ahora_local(d):
    """Hora local del pronóstico (usa el desfase que trae el propio JSON: Bolivia, GMT-4)."""
    off = datetime.timedelta(seconds=d.get("utc_offset_seconds", -14400))
    return (datetime.datetime.now(datetime.timezone.utc) + off).replace(tzinfo=None)

def elevacion_sol(fecha_local, offset_h):
    """Altura del sol en grados (fórmula aproximada de la NOAA). > 0 = de día."""
    n = fecha_local.timetuple().tm_yday
    h = fecha_local.hour + fecha_local.minute / 60
    g = 2 * math.pi / 365 * (n - 1 + (h - 12) / 24)
    decl = (0.006918 - 0.399912 * math.cos(g) + 0.070257 * math.sin(g) - 0.006758 * math.cos(2 * g)
            + 0.000907 * math.sin(2 * g) - 0.002697 * math.cos(3 * g) + 0.00148 * math.sin(3 * g))
    eq = 229.18 * (0.000075 + 0.001868 * math.cos(g) - 0.032077 * math.sin(g)
                   - 0.014615 * math.cos(2 * g) - 0.040849 * math.sin(2 * g))
    t_solar = h * 60 + eq + 4 * config.get("ubicacion.lon") - 60 * offset_h          # minutos
    ang_h = math.radians(t_solar / 4 - 180)
    lat = math.radians(config.get("ubicacion.lat"))
    sen = math.sin(lat) * math.sin(decl) + math.cos(lat) * math.cos(decl) * math.cos(ang_h)
    return math.degrees(math.asin(max(-1, min(1, sen))))

def proximas_24h(d, grano_T, grano_HR):
    """Lista de 24 horas desde la hora actual: T, HR afuera y si el aire secaría."""
    h = d["hourly"]
    ahora = ahora_local(d).replace(minute=0, second=0, microsecond=0)
    offset_h = d.get("utc_offset_seconds", -14400) / 3600
    horas = [datetime.datetime.fromisoformat(t) for t in h["time"]]
    idx = next((i for i, t in enumerate(horas) if t >= ahora), None)
    if idx is None:
        raise SystemExit("El pronóstico está vencido (no tiene la hora actual). Corré: python clima.py --bajar")
    salida = []
    for i in range(idx, min(idx + 24, len(horas))):
        T, HR = h["temperature_2m"][i], h["relative_humidity_2m"][i]
        salida.append({
            "hora": h["time"][i],
            "sol_o_luna": "sol" if elevacion_sol(horas[i], offset_h) > 0 else "luna",
            "afuera_T": T, "afuera_HR": HR,
            "rocio_afuera": round(rocio(T, HR), 1),
            "clima_seca": aire_sirve(grano_T, grano_HR, T, HR),
        })
    return salida

def grano_del_csv():
    """Último dato de abajo (el grano) del CSV más nuevo que dejó registrar.py."""
    import csv
    rutas = sorted(r for r in glob.glob(os.path.join(DATOS, "serie-*.csv")) if "falso" not in os.path.basename(r))
    if not rutas:
        return None
    with open(rutas[-1], encoding="utf-8") as f:
        filas = [r for r in csv.DictReader(f) if r.get("abajo_T") and r.get("abajo_HR")]
    if not filas:
        return None
    return float(filas[-1]["abajo_T"]), float(filas[-1]["abajo_HR"])

if __name__ == "__main__":
    args = sys.argv[1:]
    if "--bajar" in args:
        print("Pronóstico guardado en", bajar())
        args.remove("--bajar")
    if len(args) >= 2:
        grano = float(args[0]), float(args[1])
    else:
        grano = grano_del_csv() or (22.0, 72.0)
    d, nombre = ultimo_pronostico()
    print(f"Grano {grano[0]} °C · {grano[1]} %  ·  pronóstico {nombre}")
    for x in proximas_24h(d, *grano):
        marca = "SECA " if x["clima_seca"] else "  -  "
        print(f'{x["hora"][5:]}  {x["sol_o_luna"]:4}  {x["afuera_T"]:5.1f} °C {x["afuera_HR"]:3.0f} %  rocío {x["rocio_afuera"]:5.1f}  {marca}')

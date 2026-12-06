# Ahorro REAL (eje 04) con lo que MIDIÓ la placa, minuto a minuto.
# Compara un temporizador a ciegas (22:00-06:00, práctica común sin sensores) contra la regla del
# firmware (la misma de magnus.py) usando la serie guardada por registrar.py.
# Uso: python ahorro_serie.py [ruta.csv] [--potencia 5500]
#      python ahorro_serie.py --anoche     ← 🆕 el número del guion: la noche 22:00-06:00 entera, o nada
# Escribe datos/ahorro-AAAA-MM-DD.json (git lo ignora).
import csv, datetime, glob, json, os, sys
from magnus import humedad_absoluta, necesita_ventilar, aire_sirve
import config

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

AQUI = os.path.dirname(os.path.abspath(__file__))
DATOS = os.path.join(AQUI, "datos")
# 🆕 05/12: alias; los valores viven en config.json (ventilador, temporizador, relleno_arriba)
POTENCIA_W = config.get("ventilador.potencia_w")
HORAS_TIMER = set(config.horas_timer())                # 22:00 a 06:00
RELLENO_ARRIBA = (config.get("relleno_arriba.T"), config.get("relleno_arriba.HR"))   # el firmware lo manda sin sensor
SUPUESTO = ("{v} (supuesto, no medido). "
            "Temporizador a ciegas = {h} h nocturnas ({t}). "
            "Abajo = sensor DHT22 real; afuera = la columna afuera del CSV (clima real de Santa Cruz "
            "o sensor, según afuera_clima.py); arriba se ignora si es el relleno 23,0 / 70,0.")

def csv_de_hoy():
    rutas = sorted(r for r in glob.glob(os.path.join(DATOS, "serie-*.csv")) if "falso" not in os.path.basename(r))
    return rutas[-1] if rutas else None

def por_minuto(ruta):
    """Una lectura por minuto: la última de cada minuto (la placa manda cada ~2 s)."""
    mins = {}
    with open(ruta, encoding="utf-8") as f:
        for r in csv.DictReader(f):
            try:
                t = datetime.datetime.fromisoformat(r["hora"])
                v = {k: float(r[k]) for k in ("abajo_T", "abajo_HR", "arriba_T", "arriba_HR", "afuera_T", "afuera_HR")}
            except (ValueError, KeyError, TypeError):
                continue
            # 🆕 06/12: lo que la placa DECIDIÓ de verdad en ese minuto (medido, no recalculado)
            v["estado"] = (r.get("estado") or "").strip()
            v["modo"] = (r.get("modo") or "").strip()
            mins[t.replace(second=0, microsecond=0)] = v
    return sorted(mins.items())

def calcular(minutos, potencia_w=None):
    potencia_w = config.get("ventilador.potencia_w") if potencia_w is None else potencia_w
    relleno = (config.get("relleno_arriba.T"), config.get("relleno_arriba.HR"))
    horas_timer = set(config.horas_timer())
    arriba_es_relleno = all((v["arriba_T"], v["arriba_HR"]) == relleno for _, v in minutos)
    timer = regla = timer_moja = timer_regla = 0
    placa = {"bloqueado": 0, "ventilando": 0, "manual": 0, "estable": 0, "puerta": 0}   # 🆕 06/12
    ventilaba = False
    noche = 0
    for t, v in minutos:
        arriba_T = v["abajo_T"] if arriba_es_relleno else v["arriba_T"]   # sin sensor: no aporta
        necesita = necesita_ventilar(v["abajo_HR"], v["abajo_T"], arriba_T, ventilaba)
        sirve = aire_sirve(v["abajo_T"], v["abajo_HR"], v["afuera_T"], v["afuera_HR"])
        ventila = necesita and sirve
        ventilaba = necesita   # 🆕 06/12 05:20: como el firmware nuevo, la histéresis 70/67 vale también bloqueado
        regla += ventila
        est = "manual" if v.get("modo") == "manual" or v.get("estado") == "manual" else v.get("estado", "")
        if est in placa:
            placa[est] += 1
        if t.hour in horas_timer:
            noche += 1
            timer += 1
            # «mojaría»: el aire de afuera trae más agua por m³ que el aire del grano (igual que decisiones.py)
            timer_moja += humedad_absoluta(v["afuera_T"], v["afuera_HR"]) > humedad_absoluta(v["abajo_T"], v["abajo_HR"])
            timer_regla += ventila
    h = lambda m: round(m / 60, 2)
    return {
        "desde": minutos[0][0].isoformat(timespec="minutes"), "hasta": minutos[-1][0].isoformat(timespec="minutes"),
        "minutos_con_dato": len(minutos), "minutos_en_horario_timer": noche,
        "arriba_es_relleno": arriba_es_relleno,
        "horas_temporizador": h(timer), "horas_regla": h(regla),
        "horas_temporizador_con_aire_que_moja": h(timer_moja),
        "horas_ahorradas": h(max(0, timer - regla)),
        "kwh_temporizador": round(potencia_w * timer / 60 / 1000, 2),
        "kwh_regla": round(potencia_w * regla / 60 / 1000, 2),
        "kwh_ahorrados": round(potencia_w * max(0, timer - regla) / 60 / 1000, 2),
        "potencia_w": potencia_w, "supuesto": SUPUESTO.format(v=config.texto_ventilador(potencia_w), h=len(horas_timer), t=config.texto_timer()),
        "cubre_la_noche": noche > 0,
        # 🆕 06/12 (auditoría 03 · F3): lo que la placa hizo, minuto a minuto (medido). Si hubo «manual», alguien
        # mandó el ventilador a mano: esos minutos no son la regla.
        "placa_minutos": placa,
    }

# ───────── 🆕 05/12 (B4): «anoche», para el 8082 ─────────
COMPLETA = 0.9      # la noche cuenta si al menos el 90 % de sus minutos tiene dato. Criterio de diseño, no medido

def ventana_noche(ahora=None):
    """(desde, hasta) de la última noche del temporizador YA TERMINADA, o None si todavía no terminó ninguna
    contada desde ayer (p. ej. a las 03:00 la de hoy sigue en curso y la de anteayer ya no sirve)."""
    ahora = ahora or datetime.datetime.now()
    d, h = int(config.get("temporizador.desde")[:2]), int(config.get("temporizador.hasta")[:2])
    hasta = ahora.replace(hour=h, minute=0, second=0, microsecond=0)
    if hasta > ahora:
        return None
    desde = hasta.replace(hour=d)
    if desde >= hasta:
        desde -= datetime.timedelta(days=1)
    return desde, hasta

def anoche(ahora=None, datos=None):
    """Lo de la última noche: horas que ventiló la regla contra el temporizador a ciegas, con kWh.
    Devuelve (resultado, motivo). resultado = None si la noche no terminó o no está completa:
    nunca un número parcial como si fuera la noche entera."""
    datos = datos or DATOS
    v = ventana_noche(ahora)
    if v is None:
        return None, "la noche todavía no terminó"
    desde, hasta = v
    mins = {}
    dia = desde.date()
    while dia <= hasta.date():
        ruta = os.path.join(datos, f"serie-{dia.isoformat()}.csv")
        if os.path.exists(ruta):
            for t, x in por_minuto(ruta):
                if desde <= t < hasta:
                    mins[t] = x
        dia += datetime.timedelta(days=1)
    total = int((hasta - desde).total_seconds() // 60)
    if len(mins) < COMPLETA * total:
        return None, f"noche incompleta: {len(mins)} de {total} min con dato"
    r = calcular(sorted(mins.items()))
    r["noche"] = f"{desde:%d/%m %H:%M} a {hasta:%d/%m %H:%M}"
    r["minutos_noche"] = total
    return r, "ok"

_cache = {"clave": None, "valor": (None, "sin calcular")}
def anoche_cacheado(ahora=None):
    """Se recalcula una vez por hora (la serie de un día pesa decenas de miles de filas)."""
    ahora = ahora or datetime.datetime.now()
    clave = ahora.strftime("%Y-%m-%d %H")
    if _cache["clave"] != clave:
        try:
            _cache["valor"] = anoche(ahora)
        except Exception as e:                       # una serie rota no tumba la IA
            _cache["valor"] = (None, f"error: {e}")
        _cache["clave"] = clave
    return _cache["valor"]

def resumen(r, ruta):
    d, h = config.get("temporizador.desde")[:2], config.get("temporizador.hasta")[:2]
    min_noche = len(config.horas_timer()) * 60
    out = [f"Serie: {os.path.basename(ruta)} · {r['desde'][11:]} a {r['hasta'][11:]} · {r['minutos_con_dato']} min con dato"]
    if r["arriba_es_relleno"]:
        out.append("Arriba: relleno 23,0 / 70,0 (sin sensor) → no se usa.")
    hueco = (datetime.datetime.fromisoformat(r["hasta"]) - datetime.datetime.fromisoformat(r["desde"])).total_seconds() / 60 + 1
    if r["minutos_con_dato"] < hueco:
        out.append(f"Huecos: {r['minutos_con_dato']} de {hueco:.0f} min tienen dato (la placa o registrar.py estuvieron cortados).")
    out.append(f"Regla del firmware: ventilaría {r['horas_regla']} h ({r['kwh_regla']} kWh).")
    if not r["cubre_la_noche"]:
        out.append(f"Temporizador {d}-{h}: todavía no hay datos de {d} a {h} → 0 h en este período.")
        out.append("No hay comparación honesta todavía: correr mañana a las 7 con la serie de la noche.")
    else:
        out.append(f"Temporizador {d}-{h}: {r['horas_temporizador']} h con dato ({r['kwh_temporizador']} kWh), "
                   f"de las que {r['horas_temporizador_con_aire_que_moja']} h el aire de afuera mojaba el grano.")
        out.append(f"Ahorro: {r['horas_ahorradas']} h = {r['kwh_ahorrados']} kWh con {r['potencia_w']} W.")
        if r["minutos_en_horario_timer"] < min_noche:
            out.append(f"Ojo: solo {r['minutos_en_horario_timer']} de {min_noche} min de la noche tienen dato.")
    out.append("Supuesto: " + r["supuesto"])
    return "\n".join(out)

def _coma(x):
    return f"{x:.2f}".rstrip("0").rstrip(".").replace(".", ",")

def texto_anoche(r):
    """🆕 05/12 (21:30): lo de anoche para personas, con coma decimal. Es el número del guion."""
    d, h = config.get("temporizador.desde")[:5], config.get("temporizador.hasta")[:5]
    out = [f"Noche {r['noche']} · {r['minutos_con_dato']} de {r['minutos_noche']} min con dato"]
    if r["arriba_es_relleno"]:
        out.append("Arriba: relleno 23,0 / 70,0 (sin sensor) → no se usa.")
    out.append(f"Temporizador a ciegas {d}-{h}: {_coma(r['horas_temporizador'])} h ({_coma(r['kwh_temporizador'])} kWh), "
               f"de las que {_coma(r['horas_temporizador_con_aire_que_moja'])} h el aire de afuera mojaba el grano.")
    out.append(f"Regla del firmware: {_coma(r['horas_regla'])} h ({_coma(r['kwh_regla'])} kWh).")
    out.append(f"Ahorro: {_coma(r['horas_ahorradas'])} h = {_coma(r['kwh_ahorrados'])} kWh con {_coma(r['potencia_w'])} W.")
    # 🆕 06/12 (auditoría): lo que hizo la placa de verdad y la frase que se puede decir sin exagerar
    pm = r.get("placa_minutos") or {}
    if any(pm.values()):
        out.append(f"Lo que hizo la placa (medido): {pm.get('bloqueado', 0)} min BLOQUEADO · {pm.get('ventilando', 0)} min ventilando · "
                   f"{pm.get('estable', 0)} min estable · {pm.get('puerta', 0)} min con la puerta abierta"
                   + (f" · {pm['manual']} min en MANUAL (alguien lo mandó a mano: no es la regla)" if pm.get("manual") else ""))
    out.append(f"Para decir: «Anoche un temporizador a ciegas habría metido {_coma(r['horas_temporizador_con_aire_que_moja'])} h de aire "
               f"más húmedo que el del grano. La regla lo bloqueó.» Los kWh son de un ventilador SUPUESTO: no decirlos como medidos.")
    out.append("Supuesto: " + r["supuesto"])
    return "\n".join(out)

if __name__ == "__main__":
    a = sys.argv[1:]
    # 🆕 05/12 (21:30): el número del guion es la NOCHE (22:00 del sábado a 06:00 del domingo), que cruza dos
    # archivos. Sin --anoche, a las 7:00 se calcula solo serie-2026-12-06.csv (00:00-07:00): no es la noche.
    if "--anoche" in a:
        r, motivo = anoche()
        if r is None:
            sys.exit(f"Sin número de anoche: {motivo}. No se inventa.")
        print(texto_anoche(r))
        salida = os.path.join(DATOS, f"ahorro-anoche-{datetime.date.today().isoformat()}.json")
        with open(salida, "w", encoding="utf-8") as f:
            json.dump(r, f, ensure_ascii=False, indent=2)
        print("Escrito:", os.path.relpath(salida, AQUI))
        sys.exit(0)
    pot = float(a[a.index("--potencia") + 1]) if "--potencia" in a else config.get("ventilador.potencia_w")
    libres = [x for i, x in enumerate(a) if not x.startswith("--") and (i == 0 or a[i - 1] != "--potencia")]
    ruta = libres[0] if libres else csv_de_hoy()
    if not ruta or not os.path.exists(ruta):
        sys.exit("No hay serie: corré registrar.py o pasá la ruta del CSV.")
    m = por_minuto(ruta)
    if not m:
        sys.exit("La serie no tiene filas válidas.")
    r = calcular(m, pot)
    print(resumen(r, ruta))
    dia = r["desde"][:10]
    salida = os.path.join(DATOS, f"ahorro-{dia}.json")
    with open(salida, "w", encoding="utf-8") as f:
        json.dump(r, f, ensure_ascii=False, indent=2)
    print("Escrito:", os.path.relpath(salida, AQUI))

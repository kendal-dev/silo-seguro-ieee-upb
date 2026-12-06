# IA chica SIN internet: rectas (regresión lineal) sobre los últimos N minutos del CSV.
# (a) punto caliente: abajo se calienta solo y el aire de afuera no lo explica
#     (pendiente > umbral Y subida total >= 0,5 °C en la ventana, para no saltar con el ruido).
# (b) cuándo la HR de abajo pasaría el 70 % si sigue la tendencia.
# Uso: python sensores.py [--minutos 10] [--umbral 1.0]
import csv, datetime, glob, json, os, sys
import config

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

AQUI = os.path.dirname(os.path.abspath(__file__))
DATOS = os.path.join(AQUI, "datos")

# Umbral del punto caliente, en °C por hora.
# Un silo lleno tiene mucha inercia térmica: el grano sano sigue al aire de afuera con retraso,
# así que su temperatura cambia décimas por hora. Si abajo sube 1 °C/h o más y afuera NO sube
# parecido, el calor no viene del clima: viene de adentro (hongos, insectos o grano húmedo).
# Es un criterio de diseño para avisar temprano, no un valor medido en un silo real.
# Para la demo se puede bajar con --umbral.
UMBRAL_CALIENTE = config.get("punto_caliente.umbral_c_h")     # 🆕 alias: el valor vive en config.json
MINUTOS = config.get("punto_caliente.ventana_min")
# 🆕 05/12: además de la pendiente, abajo tiene que haber SUBIDO de verdad en la ventana.
# El DHT22 da pasos de 0,1 °C: con la recta sola, 20,9 → 21,1 °C en 10 min daba ROJO (falso).
# 0,5 °C = cinco pasos del sensor, bastante por encima de su ruido. Una mano o el aliento
# sobre el sensor sube varios °C en 1-2 min y lo pasa enseguida. Criterio de diseño, no medido.
SUBIDA_MIN = config.get("punto_caliente.subida_min_c")
HR_LIMITE = config.get("regla_firmware.hr_prende")   # la misma del firmware: necesita ventilar si HR abajo > 70 %
# 🆕 05/12: los alias de arriba quedan por compatibilidad; las funciones leen config.get() en cada llamada
# (así la recarga en caliente de servidor_ia se aplica sin reiniciar).

def leer_serie():
    # "-falso" = datos del servidor falso apartados a mano: no se mezclan con la placa real
    rutas = sorted(r for r in glob.glob(os.path.join(DATOS, "serie-*.csv")) if "falso" not in os.path.basename(r))
    if not rutas:
        return []
    with open(rutas[-1], encoding="utf-8") as f:
        return list(csv.DictReader(f))

def recta(xs, ys):
    """Mínimos cuadrados: devuelve (pendiente, ordenada). Pendiente 0 si no hay datos."""
    n = len(xs)
    if n < 2:
        return 0.0, (ys[0] if ys else 0.0)
    mx, my = sum(xs) / n, sum(ys) / n
    sxx = sum((x - mx) ** 2 for x in xs)
    if sxx == 0:
        return 0.0, my
    m = sum((x - mx) * (y - my) for x, y in zip(xs, ys)) / sxx
    return m, my - m * mx

def ventana(filas, minutos):
    """Filas de los últimos N minutos (contados desde la última fila), con tiempo en horas."""
    puntos = []
    for r in filas:
        try:
            t = datetime.datetime.fromisoformat(r["hora"])
            p = {k: float(r[k]) for k in ("abajo_T", "abajo_HR", "afuera_T", "afuera_HR")}
            p["puerta"] = str(r.get("puerta") or "0").strip() == "1"     # sin columna = cerrada
            # 🆕 05/12 21:15: las sondas de la varilla y el sensor de arriba, si están (−127 o vacío = no hay)
            opc = {}
            for k in OPCIONALES:
                try:
                    x = float(r.get(k) or "nan")
                except (TypeError, ValueError):
                    continue
                if x == x and x > -100:
                    opc[k] = x
            p["opc"] = opc
            puntos.append((t, p))
        except (ValueError, KeyError, TypeError):
            continue
    if not puntos:
        return []
    fin = puntos[-1][0]
    desde = fin - datetime.timedelta(minutes=minutos)
    return [((t - fin).total_seconds() / 3600, v) for t, v in puntos if t >= desde]

OPCIONALES = ("arriba_T", "ds0", "ds1", "ds2", "ds3")
NOMBRE = {"abajo_T": "abajo", "arriba_T": "arriba", "ds0": "sonda 1", "ds1": "sonda 2", "ds2": "sonda 3", "ds3": "sonda 4"}

def punto_extra(v, k, sube_afuera, d_afuera, umbral, subida_min):
    """🆕 05/12 21:15 (lo que pidió el mentor: vigilar grano por grano). El mismo criterio que abajo,
    para una sonda de la varilla o el sensor de arriba. None si esa columna casi no tiene dato."""
    pts = [(x, p["opc"][k]) for x, p in v if k in p.get("opc", {})]
    if len(pts) < max(3, len(v) // 2):            # la mitad de la ventana como mínimo
        return None
    m, _ = recta([x for x, _ in pts], [y for _, y in pts])
    med = lambda xs: sorted(xs)[len(xs) // 2]
    ys = [y for _, y in pts]
    d = med(ys[-max(1, len(ys) // 10):]) - med(ys[:max(1, len(ys) // 3)])
    alerta = m > umbral and (m - sube_afuera) > umbral and d >= subida_min and (d - d_afuera) >= subida_min
    return {"donde": NOMBRE[k], "sube_c_h": round(m, 2), "subio_c": round(d, 2), "ahora": round(ys[-1], 1), "alerta": alerta}

def subida_total(v, k):
    """Cuánto subió en la ventana (°C): mediana del último décimo (≈ el último minuto)
    menos mediana del primer tercio. Las medianas se comen el ruido de ±0,1 °C del DHT22;
    el último décimo deja ver rápido una subida que recién empieza (la mano de la demo)."""
    med = lambda xs: sorted(xs)[len(xs) // 2]
    prim = [p[k] for _, p in v[:max(1, len(v) // 3)]]
    ult = [p[k] for _, p in v[-max(1, len(v) // 10):]]
    return med(ult) - med(prim)

def analizar(minutos=None, umbral=None, filas=None, subida_min=None):
    minutos = config.get("punto_caliente.ventana_min") if minutos is None else minutos
    umbral = config.get("punto_caliente.umbral_c_h") if umbral is None else umbral
    subida_min = config.get("punto_caliente.subida_min_c") if subida_min is None else subida_min
    hr_limite = config.get("regla_firmware.hr_prende")
    filas = leer_serie() if filas is None else filas
    v = ventana(filas, minutos)
    if len(v) < 3:
        return {"hay_datos": False, "motivo": "menos de 3 lecturas en la ventana: corré registrar.py"}
    xs = [x for x, _ in v]
    pend = {}
    ajuste = {}
    for k in ("abajo_T", "abajo_HR", "afuera_T", "afuera_HR"):
        m, b = recta(xs, [p[k] for _, p in v])
        pend[k], ajuste[k] = m, b          # b = valor de la recta en la última lectura (x = 0)

    sube_abajo = pend["abajo_T"]
    sube_afuera = pend["afuera_T"]
    # Subida TOTAL en la ventana: mediana del último décimo menos mediana del primer tercio.
    # Filtra el ruido del DHT22 (pasos de 0,1 °C): en 10 min una recta sobre 20,9 → 21,1 °C
    # ya da más de 1 °C/h, pero 0,2 °C no es calor que nazca adentro.
    d_abajo = subida_total(v, "abajo_T")
    d_afuera = subida_total(v, "afuera_T")
    # «El aire no lo explica»: abajo sube más que el umbral Y sube al menos el umbral más que afuera,
    # Y en total subió al menos SUBIDA_MIN más que afuera.
    caliente = (sube_abajo > umbral and (sube_abajo - sube_afuera) > umbral
                and d_abajo >= subida_min and (d_abajo - d_afuera) >= subida_min)
    # 🆕 05/12 20:45: con la puerta abierta en la ventana hay alguien adentro tocando los sensores
    # (serie real 15:49-15:54: 29 alertas, todas con puerta=1; a las 15:51 una mano subió abajo 0,7 °C en 30 s).
    # Ese calor no nace en el grano: el aviso se PAUSA y lo dice. Vuelve solo cuando la ventana
    # entera es con la puerta cerrada. Un calentamiento con la puerta cerrada sigue avisando.
    puntos = [{"donde": "abajo", "sube_c_h": round(sube_abajo, 2), "subio_c": round(d_abajo, 2),
               "ahora": round(v[-1][1]["abajo_T"], 1), "alerta": caliente}]
    filas_arriba = filas if "arriba_T" in (filas[-1] if filas else {}) else []
    for k in OPCIONALES:
        if k == "arriba_T" and not (filas_arriba and arriba_real(filas_arriba)):
            continue                              # arriba de relleno: no se juzga
        e = punto_extra(v, k, sube_afuera, d_afuera, umbral, subida_min)
        if e:
            puntos.append(e)
    # 🆕 06/12 (madrugada): un punto caliente es LOCAL. Si abajo y arriba suben PAREJO (los dos en alerta y con
    # subidas parecidas), lo que se calienta es el aire que rodea al silo, no un foco en el grano. La noche del
    # 05 al 06/12 lo mostró: a las 23:50 la sala subió 1,2 °C en 12 min, abajo y arriba juntos, y el detector
    # daba 21 alertas falsas (test_sensores con la serie real). Solo se aplica si el sensor de arriba es real.
    ab = next((e for e in puntos if e["donde"] == "abajo"), None)
    ar = next((e for e in puntos if e["donde"] == "arriba"), None)
    # «Parejo»: abajo en alerta y arriba subiendo a más del umbral y a por lo menos el 60 % de la velocidad de abajo
    parejo = bool(ab and ar and ab["alerta"] and ar["sube_c_h"] > umbral and ar["sube_c_h"] >= 0.6 * ab["sube_c_h"])
    if parejo:
        for e in puntos:
            if e["donde"] in ("abajo", "arriba"):
                e["alerta"] = False
    caliente = any(e["alerta"] for e in puntos)
    alertas = sorted((e for e in puntos if e["alerta"]), key=lambda e: -e["subio_c"])
    donde = alertas[0]["donde"] if alertas else None
    pausado = any(p.get("puerta") for _, p in v)
    if pausado:
        caliente, donde = False, None

    hr_ahora, hr_pend = ajuste["abajo_HR"], pend["abajo_HR"]
    if hr_ahora > hr_limite:
        hr70 = {"estado": "ya pasó", "horas": 0}
    elif hr_pend <= 0.05:              # menos de 0,05 %/h: la tendencia es plana o baja
        hr70 = {"estado": "no sube", "horas": None}
    else:
        horas = (hr_limite - hr_ahora) / hr_pend
        hr70 = {"estado": "sube", "horas": round(horas, 1)}

    medio = lambda k: sum(p[k] for _, p in v) / len(v)
    return {
        "hay_datos": True,
        "ventana_min": minutos, "lecturas": len(v),
        "pendiente_abajo_T_c_h": round(sube_abajo, 2),
        "pendiente_afuera_T_c_h": round(sube_afuera, 2),
        "pendiente_abajo_HR_pct_h": round(hr_pend, 2),
        "punto_caliente": {"alerta": caliente, "umbral_c_h": umbral,
                           "sube_abajo_c_h": round(sube_abajo, 2), "sube_afuera_c_h": round(sube_afuera, 2),
                           "subida_min_c": subida_min,
                           "subio_abajo_c": round(d_abajo, 2), "subio_afuera_c": round(d_afuera, 2),
                           "pausado_por_puerta": pausado, "donde": donde,
                           "sube_parejo": parejo,   # 🆕 06/12: abajo y arriba juntos = el ambiente, no un foco
                           "subio_donde_c": alertas[0]["subio_c"] if alertas and donde else None,
                           "puntos": puntos},
        "hr_70": hr70,
        "grano_ahora": {"T": round(ajuste["abajo_T"], 2), "HR": round(hr_ahora, 2)},
        "afuera_medio": {"T": round(medio("afuera_T"), 2), "HR": round(medio("afuera_HR"), 2)},
    }

def arriba_real(filas=None, minutos=None):
    """True si el sensor de arriba VARIÓ en la última media hora del CSV.
    Sin sensor el firmware manda un relleno fijo (23.0 / 70.0): un valor que no cambia no es una medición."""
    filas = leer_serie() if filas is None else filas
    minutos = config.get("punto_caliente.arriba_real_min") if minutos is None else minutos
    # 🆕 05/12 (B3): si el CSV trae arOk (la placa dice si leyó bien en los últimos 30 s), manda eso
    for r in reversed(filas):
        ok = str(r.get("arOk") or "").strip()
        if ok in ("0", "1"):
            return ok == "1"
        break
    vistos, fin = set(), None
    for r in reversed(filas):
        try:
            t = datetime.datetime.fromisoformat(r["hora"])
            v = (float(r["arriba_T"]), float(r["arriba_HR"]))
        except (ValueError, KeyError, TypeError):
            continue
        fin = fin or t
        if fin - t > datetime.timedelta(minutes=minutos):
            break
        vistos.add(v)
    return len(vistos) > 1

if __name__ == "__main__":
    a = sys.argv[1:]
    minutos = float(a[a.index("--minutos") + 1]) if "--minutos" in a else None
    umbral = float(a[a.index("--umbral") + 1]) if "--umbral" in a else None
    print(json.dumps(analizar(minutos, umbral), ensure_ascii=False, indent=2))

# 🆕 05/12 · La "IA de los sensores" del plan en el cielo (idea #3), versión honesta.
# Sin sensor de afuera (afFuente=clima) esta IA no tiene dato propio de afuera. Lo que SÍ puede hacer
# con lo que mide: predecir la HR del GRANO (abajo) las próximas 6 horas con su propia serie, sin internet.
#   método: pendiente de una recta (mínimos cuadrados) sobre los promedios por minuto de los últimos
#   VENTANA_MIN minutos, anclada en el último minuto medido.
#   línea base: PERSISTENCIA (la HR de dentro de 6 h = la de ahora). Siempre se compara contra ella
#   (IDEAS-PARA-GANAR §2 idea 3): se repite el método en la misma serie, cortándola en varios puntos
#   del pasado, y se mide el error real a HORIZONTE_PRUEBA_MIN contra lo que pasó después.
# 🔴 Solo informa: no prende ni frena nada. Extrapola horas con 1-2 h de datos → la confianza es
#   "baja" salvo que la recta le gane a la persistencia en la prueba (entonces "media"). Nunca "alta".
# Uso: python prediccion.py
import datetime, json, math, sys
import sensores

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

VENTANA_MIN = 90            # cuánto pasado mira la recta
MIN_PUNTOS = 20             # minutos con dato necesarios para opinar
HORAS = 6
HORIZONTE_PRUEBA_MIN = 30   # la prueba contra la persistencia: lo que la serie de hoy permite medir
ORIGENES_PRUEBA = 6         # cuántos cortes del pasado se prueban


def _c(x):
    """Un número para una persona, con coma decimal (2.4 → «2,4»). El valor del JSON no cambia."""
    return str(x).replace(".", ",")

def por_minuto(filas):
    """[(datetime del minuto, HR abajo promedio)] ordenado. Ignora filas rotas."""
    cubos = {}
    for r in filas:
        try:
            t = datetime.datetime.fromisoformat(r["hora"]).replace(second=0, microsecond=0)
            hr = float(r["abajo_HR"])
        except (ValueError, KeyError, TypeError):
            continue
        if 0 < hr <= 100:
            cubos.setdefault(t, []).append(hr)
    return [(t, sum(v) / len(v)) for t, v in sorted(cubos.items())]

def ajustar(puntos, hasta, ventana_min=VENTANA_MIN):
    """Recta sobre los puntos en (hasta - ventana, hasta]. Devuelve (pendiente %/h, valor en 'hasta', sigma, n) o None."""
    desde = hasta - datetime.timedelta(minutes=ventana_min)
    v = [(t, y) for t, y in puntos if desde < t <= hasta]
    if len(v) < MIN_PUNTOS:
        return None
    xs = [(t - hasta).total_seconds() / 3600 for t, _ in v]     # horas, ≤ 0
    ys = [y for _, y in v]
    m, b = sensores.recta(xs, ys)
    res = [y - (m * x + b) for x, y in zip(xs, ys)]
    sigma = math.sqrt(sum(e * e for e in res) / max(1, len(res) - 2))
    return m, b, sigma, len(v)

def _acotar(x):
    return min(100.0, max(0.0, x))

def prueba_contra_persistencia(puntos):
    """Error medio absoluto (puntos de HR) a HORIZONTE_PRUEBA_MIN de la recta y de la persistencia,
    cortando la serie en ORIGENES_PRUEBA momentos del pasado. None si no alcanza la serie."""
    if not puntos:
        return None
    reales = dict(puntos)
    fin = puntos[-1][0] - datetime.timedelta(minutes=HORIZONTE_PRUEBA_MIN)
    e_rec, e_per = [], []
    for i in range(ORIGENES_PRUEBA):
        t0 = fin - datetime.timedelta(minutes=10 * i)
        objetivo = t0 + datetime.timedelta(minutes=HORIZONTE_PRUEBA_MIN)
        a = ajustar(puntos, t0)
        if a is None or objetivo not in reales:
            continue
        m, b, _, _ = a
        ahora = [y for t, y in puntos if t <= t0][-1]
        real = reales[objetivo]
        e_rec.append(abs(_acotar(ahora + m * HORIZONTE_PRUEBA_MIN / 60) - real))   # anclada en el último minuto
        e_per.append(abs(ahora - real))
    if not e_rec:
        return None
    return {"horizonte_min": HORIZONTE_PRUEBA_MIN, "cortes": len(e_rec),
            "error_metodo": round(sum(e_rec) / len(e_rec), 2),
            "error_persistencia": round(sum(e_per) / len(e_per), 2)}

def predecir(filas=None, ahora=None):
    """Devuelve el bloque decisiones.prediccion_grano. filas = filas del CSV (None → la serie de hoy)."""
    filas = sensores.leer_serie() if filas is None else filas
    puntos = por_minuto(filas)
    base = {"metodo": f"pendiente de una recta sobre los últimos {VENTANA_MIN} min de HR abajo (promedio por minuto), sin internet",
            "linea_base": "persistencia", "solo_informa": True}
    if not puntos:
        return {**base, "horas": [], "confianza": "baja", "motivo": "sin serie de hoy"}
    t_fin, hr_ahora = puntos[-1]
    a = ajustar(puntos, t_fin)
    if a is None:
        return {**base, "horas": [], "confianza": "baja", "hr_abajo_ahora": round(hr_ahora, 1),
                "motivo": f"menos de {MIN_PUNTOS} minutos con dato en la ventana"}
    m, b, sigma, n = a
    ahora = ahora or datetime.datetime.now()
    edad_min = round((ahora - t_fin).total_seconds() / 60, 1)
    horas = []
    for k in range(1, HORAS + 1):
        h = k + max(0.0, edad_min) / 60
        centro = hr_ahora + m * h        # anclada en el último minuto medido, con la pendiente de la recta
        # intervalo simple: 2 sigmas del ruido + la incertidumbre de la pendiente, que crece con la distancia
        ancho = 2 * sigma + abs(m) * h * 0.5
        horas.append({"hora": (t_fin + datetime.timedelta(hours=k)).isoformat(timespec="minutes"),
                      "hr_abajo": round(_acotar(centro), 1),
                      "min": round(_acotar(centro - ancho), 1), "max": round(_acotar(centro + ancho), 1)})
    prueba = prueba_contra_persistencia(puntos)
    gana = prueba is not None and prueba["error_metodo"] < prueba["error_persistencia"]
    if prueba is None:
        comparacion = "todavía no hay serie para compararla con la persistencia"
    elif gana:
        comparacion = (f"a {HORIZONTE_PRUEBA_MIN} min la recta erró {_c(prueba['error_metodo'])} puntos y la persistencia "
                       f"{_c(prueba['error_persistencia'])}: le gana")
    else:
        comparacion = (f"a {HORIZONTE_PRUEBA_MIN} min la recta erró {_c(prueba['error_metodo'])} puntos y la persistencia "
                       f"{_c(prueba['error_persistencia'])}: no le gana, usá la persistencia")
    return {**base, "horas": horas, "confianza": "media" if gana else "baja",
            "usar": "metodo" if gana else "persistencia",
            "pendiente_pct_h": round(m, 2), "hr_abajo_ahora": round(hr_ahora, 1), "minutos_usados": n,
            "edad_dato_min": edad_min, "prueba": prueba, "comparacion": comparacion,
            "aviso": f"extrapola {HORAS} h con {n} min de datos; el ventilador y la puerta cambian la tendencia"}

if __name__ == "__main__":
    print(json.dumps(predecir(), ensure_ascii=False, indent=1))

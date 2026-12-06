# 🆕 05/12 · La "IA de los sensores" del plan en el cielo (idea #3), versión honesta.
# Sin sensor de afuera (afFuente=clima) esta IA no tiene dato propio de afuera. Lo que SÍ puede hacer
# con lo que mide: predecir la HR del GRANO (abajo) las próximas 6 horas con su propia serie, sin internet.
#   método: pendiente de una recta (mínimos cuadrados) sobre los promedios por minuto de los últimos
#   VENTANA_MIN minutos, anclada en el último minuto medido.
#   línea base: PERSISTENCIA (la HR de dentro de 6 h = la de ahora). Siempre se compara contra ella
#   (IDEAS-PARA-GANAR §2 idea 3): se repite el método en la misma serie, cortándola en varios puntos
#   del pasado, y se mide el error real a HORIZONTE_PRUEBA_MIN contra lo que pasó después.
# 🆕 06/12 (madrugada): con la primera NOCHE medida (350 min seguidos, validar_prediccion.py) la recta NUNCA le
#   ganó a la persistencia: la HR de abajo va y vuelve (68-85 %) y la recta exagera cada subida. Lo que sí le ganó,
#   con los mismos cortes, fue la VUELTA AL PROMEDIO: «la HR va a acercarse al promedio de las últimas 3 h».
#   A 60 min erró 3,2 puntos contra 5,0 de la persistencia; a 120 min, 3,3 contra 5,9 (47 y 35 cortes).
#   Ahora se prueban los TRES métodos (recta, vuelta al promedio, persistencia) contra la propia serie a 60 min
#   (30 si la serie no alcanza) y se usa el que menos erró. Con una subida pareja sigue ganando la recta.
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
HORIZONTE_PRUEBA_MIN = 60   # 🆕 06/12: 60 (era 30); si la serie no alcanza, se prueba a 30
ORIGENES_PRUEBA = 12        # cuántos cortes del pasado se prueban (cada 10 min)
VENTANA_PROMEDIO_MIN = 180  # 🆕 06/12: el promedio al que vuelve la HR (validado con la noche del 05 al 06/12)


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

def alfa_promedio(horas):
    """Cuánto se acerca al promedio a esa distancia: 0,5 a 1 h, 0,75 a 2 h, todo desde 3 h."""
    return min(1.0, 0.25 + 0.25 * horas)

def promedio_ventana(puntos, hasta, ventana_min=VENTANA_PROMEDIO_MIN):
    """(promedio, desvío, n) de la HR en (hasta - ventana, hasta], o None con menos de MIN_PUNTOS minutos."""
    desde = hasta - datetime.timedelta(minutes=ventana_min)
    v = [y for t, y in puntos if desde < t <= hasta]
    if len(v) < MIN_PUNTOS:
        return None
    m = sum(v) / len(v)
    return m, math.sqrt(sum((y - m) ** 2 for y in v) / len(v)), len(v)

def _prueba(puntos, horizonte):
    reales = dict(puntos)
    fin = puntos[-1][0] - datetime.timedelta(minutes=horizonte)
    e_rec, e_pro, e_per = [], [], []
    for i in range(ORIGENES_PRUEBA):
        t0 = fin - datetime.timedelta(minutes=10 * i)
        objetivo = t0 + datetime.timedelta(minutes=horizonte)
        a = ajustar(puntos, t0)
        pv = promedio_ventana(puntos, t0)
        if a is None or pv is None or objetivo not in reales:
            continue
        antes = [y for t, y in puntos if t <= t0]
        if not antes:
            continue
        ahora, real = antes[-1], reales[objetivo]
        e_rec.append(abs(_acotar(ahora + a[0] * horizonte / 60) - real))   # anclada en el último minuto
        e_pro.append(abs(ahora + alfa_promedio(horizonte / 60) * (pv[0] - ahora) - real))
        e_per.append(abs(ahora - real))
    if not e_rec:
        return None
    media = lambda e: round(sum(e) / len(e), 2)
    return {"horizonte_min": horizonte, "cortes": len(e_rec), "error_recta": media(e_rec),
            "error_promedio": media(e_pro), "error_persistencia": media(e_per)}

def prueba_contra_persistencia(puntos):
    """Error medio absoluto (puntos de HR) de la recta, de la vuelta al promedio y de la persistencia, cortando
    la serie en ORIGENES_PRUEBA momentos del pasado, a HORIZONTE_PRUEBA_MIN (o a 30 si no alcanza). None si no hay
    serie. «error_metodo» = el del método que se va a usar (compatibilidad con el contrato del 8082)."""
    if not puntos:
        return None
    r = _prueba(puntos, HORIZONTE_PRUEBA_MIN) or _prueba(puntos, 30)
    if r is None:
        return None
    errores = {"metodo": r["error_recta"], "promedio": r["error_promedio"], "persistencia": r["error_persistencia"]}
    usar = min(errores, key=lambda k: (errores[k], k != "persistencia"))   # empate: gana la persistencia
    if errores[usar] >= r["error_persistencia"]:
        usar = "persistencia"
    r["usar"] = usar
    r["error_metodo"] = errores[usar] if usar != "persistencia" else min(r["error_recta"], r["error_promedio"])
    return r

def predecir(filas=None, ahora=None):
    """Devuelve el bloque decisiones.prediccion_grano. filas = filas del CSV (None → la serie de hoy)."""
    filas = sensores.leer_serie() if filas is None else filas
    puntos = por_minuto(filas)
    base = {"metodo": f"compara una recta ({VENTANA_MIN} min), la vuelta al promedio ({VENTANA_PROMEDIO_MIN} min) y la persistencia sobre la HR abajo, y usa la que menos erró en la propia serie; sin internet",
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
    prueba = prueba_contra_persistencia(puntos)
    usar = prueba["usar"] if prueba else "persistencia"
    pv = promedio_ventana(puntos, t_fin)
    if usar == "promedio" and pv is None:
        usar = "persistencia"
    horas = []
    for k in range(1, HORAS + 1):
        h = k + max(0.0, edad_min) / 60
        if usar == "metodo":           # la recta, anclada en el último minuto medido
            centro = hr_ahora + m * h
            ancho = 2 * sigma + abs(m) * h * 0.5
        elif usar == "promedio":       # 🆕 06/12: se acerca al promedio de las últimas 3 h
            centro = hr_ahora + alfa_promedio(h) * (pv[0] - hr_ahora)
            ancho = max(2 * sigma, pv[1] * (0.6 + 0.2 * min(h, 3)))
        else:                          # persistencia: la de ahora, con el ruido medido
            centro = hr_ahora
            ancho = max(2 * sigma, (pv[1] if pv else sigma) * (0.6 + 0.2 * min(h, 3)))
        horas.append({"hora": (t_fin + datetime.timedelta(hours=k)).isoformat(timespec="minutes"),
                      "hr_abajo": round(_acotar(centro), 1),
                      "min": round(_acotar(centro - ancho), 1), "max": round(_acotar(centro + ancho), 1)})
    nombres = {"metodo": "la recta", "promedio": "la vuelta al promedio de 3 h", "persistencia": "la persistencia"}
    if prueba is None:
        comparacion = "todavía no hay serie para compararla con la persistencia"
    else:
        hz = prueba["horizonte_min"]
        comparacion = (f"a {hz} min erraron: recta {_c(prueba['error_recta'])}, vuelta al promedio "
                       f"{_c(prueba['error_promedio'])}, persistencia {_c(prueba['error_persistencia'])} puntos · "
                       f"se usa {nombres[usar]}")
    gana = usar != "persistencia"
    return {**base, "horas": horas, "confianza": "media" if gana else "baja", "usar": usar,
            "metodo_usado": nombres[usar],
            "pendiente_pct_h": round(m, 2), "hr_abajo_ahora": round(hr_ahora, 1), "minutos_usados": n,
            "promedio_3h": round(pv[0], 1) if pv else None,
            "edad_dato_min": edad_min, "prueba": prueba, "comparacion": comparacion,
            "aviso": f"extrapola {HORAS} h con {n} min de datos; el ventilador y la puerta cambian la tendencia"}

if __name__ == "__main__":
    print(json.dumps(predecir(), ensure_ascii=False, indent=1))

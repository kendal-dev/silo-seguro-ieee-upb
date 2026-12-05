# Bloque "decisiones" para el tablero: ayuda a DECIDIR al operador.
# 🔴 La física (Magnus, en el firmware) controla el ventilador. Esto solo informa y aconseja.
# Entra: el plan de 24 h (plan.py) + la última lectura del silo (8081 en vivo, o el CSV).
# Sale: riesgo, ventanas, recomendación, energía, ahorro contra un temporizador, punto caliente,
#       por qué el silo hace lo que hace y una explicación corta (Ollama validado, o plantilla).
# Uso: python decisiones.py            (arma el bloque con lo que haya y lo imprime)
import datetime, json, re, sys, urllib.request
from magnus import humedad_absoluta

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

POTENCIA_W = 5500           # un ventilador de aireación de ~7,5 HP (configurable)
HORAS_TIMER = [22, 23, 0, 1, 2, 3, 4, 5]     # temporizador a ciegas: 22:00-06:00, 8 h fijas
OLLAMA_URL = "http://localhost:11434/api/generate"
OLLAMA_MODELO = "qwen2.5:3b"
OLLAMA_TIMEOUT = 8

SUP_ENERGIA = (f"Ventilador de aireación de ~7,5 HP = {POTENCIA_W} W. "
               "Horas útiles = horas de las próximas 24 h en que el aire de afuera seca el grano.")
SUP_AHORRO = ("Contra un temporizador a ciegas que ventila 8 h fijas de noche (22:00-06:00), "
              "práctica común sin sensores. La regla ventila como máximo en las horas en que el aire seca.")

def _hora(e):
    return datetime.datetime.fromisoformat(e["hora"])

def _num(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return None

# ---------- piezas ----------

def ventanas(horas):
    """Horas contiguas donde el aire seca (acuerdo fuerte o punteado), agrupadas."""
    grupos, actual = [], None
    for e in horas:
        if e.get("acuerdo") in ("fuerte", "punteado"):
            t = _hora(e)
            if actual and t - actual["_fin"] == datetime.timedelta(hours=1):
                actual["_fin"] = t
                actual["horas"] += 1
                actual["_todas_fuertes"] &= e["acuerdo"] == "fuerte"
            else:
                actual = {"_ini": t, "_fin": t, "horas": 1, "_todas_fuertes": e["acuerdo"] == "fuerte"}
                grupos.append(actual)
        else:
            actual = None
    return [{"desde": g["_ini"].strftime("%H:%M"),
             "hasta": (g["_fin"] + datetime.timedelta(hours=1)).strftime("%H:%M"),
             "horas": g["horas"],
             "acuerdo": "fuerte" if g["_todas_fuertes"] else "punteado"} for g in grupos]

def horas_hasta_70(hr70):
    if not hr70:
        return None
    if hr70.get("estado") == "ya pasó":
        return 0
    return hr70.get("horas") if hr70.get("estado") == "sube" else None

def riesgo(hr_abajo, h70, caliente):
    if caliente:
        return {"nivel": "rojo", "motivo": "Abajo se calienta solo: posible punto caliente.",
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    if hr_abajo is not None and hr_abajo > 70:
        return {"nivel": "rojo", "motivo": f"La humedad de abajo está en {hr_abajo:.0f} %, arriba del 70 %.",
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    if h70 is not None and h70 < 12:
        m = ("La humedad de abajo está al borde del 70 %." if h70 < 1
             else f"A este ritmo la humedad de abajo pasa el 70 % en {h70:.0f} h.")
        return {"nivel": "amarillo", "motivo": m,
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    if hr_abajo is not None and hr_abajo > 65:
        return {"nivel": "amarillo", "motivo": f"La humedad de abajo está en {hr_abajo:.0f} %, cerca del 70 %.",
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    return {"nivel": "verde", "motivo": "El grano está seco y estable.", "hr_abajo": hr_abajo, "horas_hasta_70": h70}

def energia(horas, potencia_w=POTENCIA_W):
    utiles = sum(1 for e in horas if e.get("acuerdo") in ("fuerte", "punteado"))
    return {"potencia_w": potencia_w, "horas_utiles_24h": utiles,
            "kwh": round(potencia_w * utiles / 1000, 1), "supuesto": SUP_ENERGIA}

def ahorro(horas, grano_T, grano_HR, potencia_w=POTENCIA_W):
    """Regla vs temporizador a ciegas de 8 h nocturnas."""
    regla = sum(1 for e in horas if e.get("acuerdo") in ("fuerte", "punteado"))
    noche = [e for e in horas if _hora(e).hour in HORAS_TIMER]
    ah_grano = humedad_absoluta(grano_T, grano_HR)
    # «mojaría»: el aire de afuera trae más agua por m³ que el aire del grano
    humedas = sum(1 for e in noche
                  if e.get("afuera_T") is not None
                  and humedad_absoluta(e["afuera_T"], e["afuera_HR"]) > ah_grano)
    ahorradas = max(0, len(HORAS_TIMER) - regla)
    return {"horas_temporizador": len(HORAS_TIMER), "horas_regla": regla,
            "horas_ahorradas": ahorradas, "horas_aire_humedo_evitadas": humedas,
            "kwh_ahorrados": round(potencia_w * ahorradas / 1000, 1), "supuesto": SUP_AHORRO}

def punto_caliente(pc):
    alerta = bool((pc or {}).get("alerta"))
    return {"alerta": alerta,
            "accion": "Revisá la capa de abajo en el visor, no entres al silo." if alerta else "Nada que hacer."}

def por_que(vivo):
    """Por qué el silo hace lo que hace ahora, desde el estado del ESP32."""
    if not vivo:
        return "No llega la lectura del silo: no se puede decir qué está haciendo."
    fuente = str(vivo.get("_fuente") or "")
    if fuente.startswith("csv"):
        # Sin el 8081 el dato viene de la última fila del CSV: decirlo, no presentarlo como en vivo
        hora = fuente[4:].split("T")[-1][:5]
        return f"Sin lectura en vivo de la placa. Último dato ({hora}): " + por_que({k: v for k, v in vivo.items() if k != "_fuente"})
    e = vivo.get("estado") or "?"
    ab, af, ar = vivo.get("abajo") or {}, vivo.get("afuera") or {}, vivo.get("arriba") or {}
    T, HR = _num(ab.get("T")), _num(ab.get("HR"))
    aT, aHR = _num(af.get("T")), _num(af.get("HR"))
    duty = vivo.get("duty", 0)
    g = f"abajo {T:.1f} °C y {HR:.0f} %" if T is not None and HR is not None else "abajo sin dato"
    a = f"afuera {aT:.1f} °C y {aHR:.0f} %" if aT is not None and aHR is not None else "afuera sin dato"
    if e == "puerta":
        return f"Ventilador apagado: la puerta está abierta (seguridad). {g}."
    if e == "sonda":
        return f"Ventilador apagado: una sonda pasó el límite de {vivo.get('lim', '?')} °C."
    if e == "manual":
        return f"Modo manual: el operador fijó el ventilador al {duty} %. {g}."
    if e == "ventilando":
        return f"Ventila al {duty} %: el grano está húmedo ({g}) y el aire de afuera lo seca ({a})."
    if e == "bloqueado":
        return f"Quiere ventilar ({g}) pero el aire de afuera mojaría el grano ({a}): se frena."
    if e == "estable":
        arT = _num(ar.get("T"))
        dif = f", arriba {arT - T:+.1f} °C" if arT is not None and T is not None else ""
        return f"No hace falta ventilar: {g}{dif}, todo bajo el límite."
    return f"Estado del ESP32: {e}. {g}."

def recomendacion(r, vs, pc):
    if pc["alerta"]:
        return "Revisá la capa de abajo en el visor antes de cualquier otra cosa; no entres al silo."
    v = next((x for x in vs if x["acuerdo"] == "fuerte"), vs[0] if vs else None)
    if r["nivel"] == "verde":
        return "El grano está bien: no hace falta ventilar hoy, solo mirá el tablero."
    if v:
        return f"Dejá que la regla ventile entre {v['desde']} y {v['hasta']}: es cuando el aire de afuera seca."
    return "Hoy el aire de afuera no seca: no fuerces el ventilador en manual y vigilá la humedad de abajo."

# ---------- explicación: Ollama validado, o plantilla ----------

_cache = {"clave": None, "texto": None, "fuente": None}

def numeros_permitidos(datos):
    nums = set()
    def rec(x):
        if isinstance(x, bool):
            return
        if isinstance(x, (int, float)):
            nums.add(float(x))
        elif isinstance(x, str):
            for m in re.findall(r"\d+(?:[.,]\d+)?", x):
                nums.add(float(m.replace(",", ".")))
        elif isinstance(x, dict):
            for v in x.values():
                rec(v)
        elif isinstance(x, (list, tuple)):
            for v in x:
                rec(v)
    rec(datos)
    nums |= {n / 1000 for n in list(nums) if n >= 1000}      # 5500 W = 5,5 kW
    return nums

def numeros_validos(texto, datos, tol=0.51):
    """True si cada número del texto está en los datos (con tolerancia de redondeo)."""
    permitidos = numeros_permitidos(datos)
    for m in re.findall(r"\d+(?:[.,]\d+)?", texto):
        n = float(m.replace(",", "."))
        if not any(abs(n - p) <= tol for p in permitidos):
            return False
    return True

def plantilla(d):
    r = d["riesgo"]
    return f"Riesgo {r['nivel']}: {r['motivo']} {d['por_que']} {d['recomendacion']}"

def pedir_ollama(datos):
    prompt = ("Sos el asistente de un silo de grano. Escribí 2 o 3 frases cortas en español simple "
              "para el operador, en un solo párrafo, sin introducción, sin listas y sin viñetas. "
              "Empezá por el riesgo y terminá con la recomendación. "
              "Usá SOLO estos datos, no agregues ningún número que no esté acá. "
              "El ventilador lo controla la regla del aparato; vos solo explicás.\n"
              + json.dumps(datos, ensure_ascii=False))
    cuerpo = json.dumps({"model": OLLAMA_MODELO, "prompt": prompt, "stream": False,
                         "options": {"temperature": 0.1, "num_predict": 140}}).encode("utf-8")
    req = urllib.request.Request(OLLAMA_URL, data=cuerpo, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=OLLAMA_TIMEOUT) as resp:
        return limpiar(json.loads(resp.read().decode("utf-8")).get("response", ""))

def limpiar(t):
    """Saca la introducción («Aquí tienes…:») y las viñetas; deja un párrafo."""
    lineas = [l.strip().lstrip("-*•").strip() for l in t.strip().splitlines() if l.strip()]
    if lineas and lineas[0].endswith(":"):
        lineas = lineas[1:]
    return " ".join(lineas)

def explicacion(d, usar_ollama=True):
    # La clave lleva todo lo que la explicación puede citar: si cambia un número, se vuelve a pedir
    clave = (d["riesgo"]["nivel"], d["riesgo"]["motivo"], d["riesgo"]["hr_abajo"], d.get("_estado"),
             json.dumps(d["ventanas"]), d["recomendacion"], d["ahorro"]["horas_ahorradas"],
             d["punto_caliente"]["alerta"])
    if _cache["clave"] == clave:
        return _cache["texto"], _cache["fuente"]
    datos = {"riesgo_en_palabras": {"verde": "bajo", "amarillo": "medio", "rojo": "alto"}[d["riesgo"]["nivel"]],
             "riesgo": d["riesgo"],"ventanas": d["ventanas"], "recomendacion": d["recomendacion"],
             "por_que": d["por_que"], "ahorro_horas": d["ahorro"]["horas_ahorradas"],
             "kwh_ahorrados": d["ahorro"]["kwh_ahorrados"], "punto_caliente": d["punto_caliente"]["alerta"]}
    texto, fuente = None, "plantilla"
    if usar_ollama:
        try:
            r = pedir_ollama(datos)
            if r and numeros_validos(r, datos):
                texto, fuente = r, "ollama"
        except Exception:
            pass                                  # caído, lento o raro: queda la plantilla
    if texto is None:
        texto = plantilla(d)
    if fuente == "ollama":                        # la plantilla no se cachea: si Ollama vuelve, se usa
        _cache.update(clave=clave, texto=texto, fuente=fuente)
    return texto, fuente

# ---------- armado ----------

def construir(plan, vivo=None, potencia_w=POTENCIA_W, usar_ollama=True):
    """plan = salida de plan.construir_plan(); vivo = último JSON del 8081 (o None)."""
    horas = plan.get("horas") or []
    hr_vivo = _num(((vivo or {}).get("abajo") or {}).get("HR"))
    hr_abajo = hr_vivo if hr_vivo is not None else _num((plan.get("grano") or {}).get("HR"))
    grano = plan.get("grano") or {}
    gT, gHR = _num(grano.get("T")) or 22.0, _num(grano.get("HR")) or 70.0
    if vivo and _num((vivo.get("abajo") or {}).get("T")) is not None and hr_vivo is not None:
        gT, gHR = _num(vivo["abajo"]["T"]), hr_vivo
    h70 = horas_hasta_70(plan.get("hr_70"))
    pc = punto_caliente(plan.get("punto_caliente"))
    d = {"riesgo": riesgo(None if hr_abajo is None else round(hr_abajo, 1), h70, pc["alerta"]),
         "ventanas": ventanas(horas)}
    d["recomendacion"] = recomendacion(d["riesgo"], d["ventanas"], pc)
    d["energia"] = energia(horas, potencia_w)
    d["ahorro"] = ahorro(horas, gT, gHR, potencia_w)
    d["punto_caliente"] = pc
    d["por_que"] = por_que(vivo)
    d["_estado"] = (vivo or {}).get("estado")
    d["explicacion"], d["explicacion_fuente"] = explicacion(d, usar_ollama)
    d.pop("_estado")
    d["generado"] = datetime.datetime.now().isoformat(timespec="seconds")
    return d

def vivo_del_csv():
    """Última fila del CSV real convertida a la forma del 8081 (si el 8081 no responde)."""
    import sensores
    filas = sensores.leer_serie()
    if not filas:
        return None
    f = filas[-1]
    return {"abajo": {"T": _num(f.get("abajo_T")), "HR": _num(f.get("abajo_HR"))},
            "arriba": {"T": _num(f.get("arriba_T")), "HR": _num(f.get("arriba_HR"))},
            "afuera": {"T": _num(f.get("afuera_T")), "HR": _num(f.get("afuera_HR"))},
            "duty": f.get("duty"), "puerta": f.get("puerta"), "estado": f.get("estado"),
            "modo": f.get("modo"), "_fuente": "csv " + f.get("hora", "")}

if __name__ == "__main__":
    import plan as _plan
    print(json.dumps(construir(_plan.construir_plan(), vivo_del_csv()), ensure_ascii=False, indent=1))

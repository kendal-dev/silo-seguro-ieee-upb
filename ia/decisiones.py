# Bloque "decisiones" para el tablero: ayuda a DECIDIR al operador.
# 🔴 La física (Magnus, en el firmware) controla el ventilador. Esto solo informa y aconseja.
# Entra: el plan de 24 h (plan.py) + la última lectura del silo (8081 en vivo, o el CSV).
# Sale: riesgo, ventanas, recomendación, energía, ahorro contra un temporizador, punto caliente,
#       por qué el silo hace lo que hace y una explicación corta (Ollama validado, o plantilla).
# Uso: python decisiones.py            (arma el bloque con lo que haya y lo imprime)
import datetime, json, os, re, sys, urllib.request
from magnus import humedad_absoluta
import config      # 🆕 05/12: los parámetros viven en config.json (ver LEEME §11)

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

# Alias de compatibilidad (valor al importar). El código lee config.get() en cada llamada:
# así la recarga en caliente de servidor_ia se aplica sin reiniciar.
POTENCIA_W = config.get("ventilador.potencia_w")       # un ventilador de aireación de ~7,5 HP (supuesto)
HORAS_TIMER = config.horas_timer()                     # temporizador a ciegas: 22:00-06:00, 8 h fijas
OLLAMA_URL = config.get("ollama.url")
OLLAMA_MODELO = config.get("ollama.modelo_texto")
OLLAMA_TIMEOUT = config.get("ollama.timeout_s")

def sup_energia(w):
    return (f"{config.texto_ventilador(w)}. "
            "Horas útiles = horas de las próximas 24 h en que el aire de afuera seca el grano.")

def sup_ahorro():
    return (f"Contra un temporizador a ciegas que ventila {len(config.horas_timer())} h fijas de noche "
            f"({config.texto_timer()}), "
            "práctica común sin sensores. La regla ventila como máximo en las horas en que el aire seca.")

SUP_ENERGIA = sup_energia(POTENCIA_W)
SUP_AHORRO = sup_ahorro()

FUENTES_AFUERA = ("sensor", "clima", "viejo", "ninguno")
SIN_AFUERA = ("viejo", "ninguno")
MOTIVO_SIN_AFUERA = "Sin dato de afuera: la regla no ventila sola."
ETIQ_AFUERA = {"sensor": "afuera", "clima": "afuera (clima de Santa Cruz)"}

def fuente_afuera(vivo):
    """«afFuente» del 8081. Si no viene (firmware viejo, CSV), se asume "sensor" por compatibilidad."""
    f = str((vivo or {}).get("afFuente") or "sensor")
    return f if f in FUENTES_AFUERA else "sensor"

def sensores_reales(af, arriba_vario):
    """Qué sensores miden de verdad: abajo siempre; afuera solo si es sensor; arriba si varió (no es relleno)."""
    return ["abajo"] + (["afuera"] if af == "sensor" else []) + (["arriba"] if arriba_vario else [])

def _hora(e):
    return datetime.datetime.fromisoformat(e["hora"])

def _num(x):
    try:
        return float(x)
    except (TypeError, ValueError):
        return None

# 🆕 05/12: en Bolivia se escribe «19,7 °C». La coma va SOLO en los textos para personas
# (por_que, motivo, recomendación, historial, explicación); los números del JSON siguen siendo números.
def _coma(x, dec=1):
    """Un número con `dec` decimales y coma: 19.7 → «19,7»."""
    return f"{x:.{dec}f}".replace(".", ",")

def _txt(v):
    """Un valor que puede llegar como número o como texto (duty, lim): sin ceros de más y con coma.
    60 → «60», 60.0 → «60», 45.5 → «45,5»; lo que no es número sale tal cual («?»)."""
    n = _num(v)
    return f"{n:g}".replace(".", ",") if n is not None else str(v)

def _coma_texto(t):
    """La explicación de Ollama con coma decimal: «19.7 °C» → «19,7 °C». Solo toca 1 o 2 decimales,
    para no convertir «5.500 W» (punto de miles) en 5,5 W. No cambia ningún valor."""
    return re.sub(r"(?<=\d)\.(?=\d{1,2}(?!\d))", ",", t)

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

def riesgo(hr_abajo, h70, caliente, af="sensor"):
    r = _riesgo(hr_abajo, h70, caliente)
    if af in SIN_AFUERA:
        # sin aire de afuera fresco la regla del firmware no ventila sola: al menos amarillo
        extra = "" if r["nivel"] == "verde" else " " + r["motivo"]
        r["nivel"] = "rojo" if r["nivel"] == "rojo" else "amarillo"
        r["motivo"] = MOTIVO_SIN_AFUERA + extra
    return r

def _riesgo(hr_abajo, h70, caliente):
    if caliente:
        return {"nivel": "rojo", "motivo": "Abajo se calienta solo: posible punto caliente.",
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    lim = config.get("regla_firmware.hr_prende")
    L = _txt(lim)                                    # 70.0 → «70», como antes; 70.5 → «70,5»
    if hr_abajo is not None and hr_abajo > lim:
        return {"nivel": "rojo", "motivo": f"La humedad de abajo está en {_coma(hr_abajo)} %, arriba del {L} %.",
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    if h70 is not None and h70 < config.get("riesgo.horas_aviso_70"):
        m = (f"La humedad de abajo está al borde del {L} %." if h70 < 1
             else f"A este ritmo la humedad de abajo pasa el {L} % en {h70:.0f} h.")
        return {"nivel": "amarillo", "motivo": m,
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    if hr_abajo is not None and hr_abajo > config.get("riesgo.hr_amarillo"):
        return {"nivel": "amarillo", "motivo": f"La humedad de abajo está en {hr_abajo:.0f} %, cerca del {L} %.",
                "hr_abajo": hr_abajo, "horas_hasta_70": h70}
    return {"nivel": "verde", "motivo": "El grano está seco y estable.", "hr_abajo": hr_abajo, "horas_hasta_70": h70}

def energia(horas, potencia_w=None):
    potencia_w = config.get("ventilador.potencia_w") if potencia_w is None else potencia_w
    utiles = sum(1 for e in horas if e.get("acuerdo") in ("fuerte", "punteado"))
    return {"potencia_w": potencia_w, "horas_utiles_24h": utiles,
            "kwh": round(potencia_w * utiles / 1000, 1), "supuesto": sup_energia(potencia_w)}

def ahorro(horas, grano_T, grano_HR, potencia_w=None):
    """Regla vs temporizador a ciegas de 8 h nocturnas."""
    potencia_w = config.get("ventilador.potencia_w") if potencia_w is None else potencia_w
    horas_timer = config.horas_timer()
    regla = sum(1 for e in horas if e.get("acuerdo") in ("fuerte", "punteado"))
    noche = [e for e in horas if _hora(e).hour in horas_timer]
    ah_grano = humedad_absoluta(grano_T, grano_HR)
    # «mojaría»: el aire de afuera trae más agua por m³ que el aire del grano
    humedas = sum(1 for e in noche
                  if e.get("afuera_T") is not None
                  and humedad_absoluta(e["afuera_T"], e["afuera_HR"]) > ah_grano)
    ahorradas = max(0, len(horas_timer) - regla)
    return {"horas_temporizador": len(horas_timer), "horas_regla": regla,
            "horas_ahorradas": ahorradas, "horas_aire_humedo_evitadas": humedas,
            "kwh_ahorrados": round(potencia_w * ahorradas / 1000, 1), "supuesto": sup_ahorro()}

def punto_caliente(pc):
    alerta = bool((pc or {}).get("alerta"))
    pausado = bool((pc or {}).get("pausado_por_puerta"))
    donde = (pc or {}).get("donde") or "abajo"
    lugar = {"abajo": "la capa de abajo", "arriba": "la capa de arriba"}.get(donde, "la " + donde + " de la varilla")
    sub = (pc or {}).get("subio_donde_c")
    cuanto = f" (subió {sub:.1f} °C en la ventana)".replace(".", ",") if isinstance(sub, (int, float)) else ""
    accion = (f"Revisá {lugar} en el visor{cuanto}, no entres al silo." if alerta
              else "Con la puerta abierta no se juzga el calentamiento: vuelve a vigilar al cerrarla." if pausado
              else "Nada que hacer.")
    return {"alerta": alerta, "pausado_por_puerta": pausado, "donde": donde if alerta else None, "accion": accion}

def _dif_arriba(d):
    """🆕 05/12 (B1): la diferencia arriba − abajo dicha en palabras, con coma decimal.
    Antes decía «arriba -0.9 °C» y se leía como 0,9 bajo cero."""
    if abs(d) < 0.2:
        return "arriba igual que abajo"
    n = f"{abs(d):.1f}".replace(".", ",")
    return f"arriba {n} °C más {'caliente' if d > 0 else 'fría'} que abajo"

def por_que(vivo, afs="sensor", reales=("abajo", "afuera", "arriba")):
    """Por qué el silo hace lo que hace ahora, desde el estado del ESP32."""
    if not vivo:
        return "No llega la lectura del silo: no se puede decir qué está haciendo."
    fuente = str(vivo.get("_fuente") or "")
    if fuente.startswith("csv"):
        # Sin el 8081 el dato viene de la última fila del CSV: decirlo, no presentarlo como en vivo
        hora = fuente[4:].split("T")[-1][:5]
        return f"Sin lectura en vivo de la placa. Último dato ({hora}): " + por_que({k: v for k, v in vivo.items() if k != "_fuente"}, afs, reales)
    origen = vivo.get("origen")
    if origen in ("repeticion", "simulado"):
        # 🆕 05/12 21:40: lo del servidor falso se dice como lo que es, nunca como en vivo
        resto = por_que({k: v for k, v in vivo.items() if k != "origen"}, afs, reales)
        if origen == "repeticion":
            return f"REPETICIÓN de lo que midió la placa a las {str(vivo.get('repHora') or '?')[:5]}: " + resto
        return "DATOS SIMULADOS (servidor falso, no es la placa): " + resto
    e = vivo.get("estado") or "?"
    ab, af, ar = vivo.get("abajo") or {}, vivo.get("afuera") or {}, vivo.get("arriba") or {}
    T, HR = _num(ab.get("T")), _num(ab.get("HR"))
    aT, aHR = _num(af.get("T")), _num(af.get("HR"))
    duty = _txt(vivo.get("duty", 0))
    g = f"abajo {_coma(T)} °C y {HR:.0f} %" if T is not None and HR is not None else "abajo sin dato"
    if afs in SIN_AFUERA:
        a = "afuera sin dato reciente"
    else:
        a = f"{ETIQ_AFUERA[afs]} {_coma(aT)} °C y {aHR:.0f} %" if aT is not None and aHR is not None else "afuera sin dato"
    if e == "puerta":
        return f"Ventilador apagado: la puerta está abierta (seguridad). {g}."
    if e == "sonda":
        return f"Ventilador apagado: una sonda pasó el límite de {_txt(vivo.get('lim', '?'))} °C."
    if e == "manual":
        return f"Modo manual: el operador fijó el ventilador al {duty} %. {g}."
    if e == "ventilando":
        return f"Ventila al {duty} %: el grano está húmedo ({g}) y el aire de afuera lo seca ({a})."
    if e == "bloqueado":
        if afs in SIN_AFUERA:
            return f"Quiere ventilar ({g}) pero no hay dato de afuera: la regla no ventila sola."
        return f"Quiere ventilar ({g}) pero el aire de afuera mojaría el grano ({a}): se frena."
    if e == "estable":
        arT = _num(ar.get("T")) if "arriba" in reales else None     # arriba de relleno: no se afirma nada
        dif = ", " + _dif_arriba(arT - T) if arT is not None and T is not None else ""
        return f"No hace falta ventilar: {g}{dif}, todo bajo el límite."
    return f"Estado del ESP32: {e}. {g}."

def recomendacion(r, vs, pc, af="sensor"):
    if pc["alerta"]:
        return "Revisá la capa de abajo en el visor antes de cualquier otra cosa; no entres al silo."
    if af in SIN_AFUERA:
        return "Revisá que siga abierta la ventana AFUERA = CLIMA (afuera_clima.py) o el sensor de afuera: sin ese dato la regla no ventila sola."
    v = next((x for x in vs if x["acuerdo"] == "fuerte"), vs[0] if vs else None)
    if r["nivel"] == "verde":
        return "El grano está bien: no hace falta ventilar hoy, solo mirá el tablero."
    if v:
        return f"Dejá que la regla ventile entre {v['desde']} y {v['hasta']}: es cuando el aire de afuera seca."
    return "Hoy el aire de afuera no seca: no fuerces el ventilador en manual y vigilá la humedad de abajo."

# ---------- historial: cada CAMBIO de estado del ESP32, con su motivo ----------

def motivo_estado(vivo, af="sensor"):
    """Una frase con los números: qué hizo el ESP32 y por qué. Ej.:
    «bloqueó: el grano está húmedo (69 %) pero el aire de afuera (71 %) lo mojaría»."""
    e = vivo.get("estado") or "?"
    HR = _num((vivo.get("abajo") or {}).get("HR"))
    aHR = _num((vivo.get("afuera") or {}).get("HR"))
    g = f"{HR:.0f} %" if HR is not None else "sin dato"
    if af in SIN_AFUERA or aHR is None:
        a = "sin dato"
    else:
        a = f"{aHR:.0f} %" + (", clima" if af == "clima" else "")
    duty = _txt(vivo.get("duty", 0))
    if e == "ventilando":
        return f"ventila al {duty} %: el grano está húmedo ({g}) y el aire de afuera ({a}) lo seca"
    if e == "bloqueado":
        if af in SIN_AFUERA:
            return f"bloqueó: el grano está húmedo ({g}) y no hay dato de afuera"
        return f"bloqueó: el grano está húmedo ({g}) pero el aire de afuera ({a}) lo mojaría"
    if e == "estable":
        return f"quieto: el grano está seco ({g}), no hace falta ventilar"
    if e == "puerta":
        return "cortó: la puerta está abierta (seguridad)"
    if e == "sonda":
        return f"cortó: una sonda pasó el límite de {_txt(vivo.get('lim', '?'))} °C"
    if e == "manual":
        return f"manual: el operador fijó el ventilador al {duty} %"
    return f"estado {e}"

class Historial:
    """Memoria + archivo diario ia/datos/_log-decisiones-AAAA-MM-DD.jsonl (git lo ignora)."""
    def __init__(self, carpeta=None, maximo=None):
        self.carpeta = carpeta or os.path.join(os.path.dirname(os.path.abspath(__file__)), "datos")
        self.maximo, self.items = maximo, []

    def ruta(self, dia=None):
        dia = dia or datetime.date.today()
        return os.path.join(self.carpeta, f"_log-decisiones-{dia.isoformat()}.jsonl")

    def cargar(self, dia=None):
        """Al arrancar: recarga los de hoy. Una línea rota no tumba nada."""
        self.items = []
        try:
            with open(self.ruta(dia), encoding="utf-8") as f:
                for l in f:
                    try:
                        self.items.append(json.loads(l))
                    except ValueError:
                        pass
        except OSError:
            pass
        return self

    def anotar(self, vivo, af="sensor", ahora=None):
        """Si el estado cambió, lo anota y devuelve la entrada; si no, None.
        Solo lecturas en vivo del 8081: una fila vieja del CSV no es una decisión nueva."""
        if not vivo or vivo.get("_fuente") != "8081" or not vivo.get("estado"):
            return None
        if self.items and self.items[-1].get("estado") == vivo["estado"]:
            return None
        ahora = ahora or datetime.datetime.now()
        e = {"hora": ahora.strftime("%H:%M"), "estado": vivo["estado"], "motivo": motivo_estado(vivo, af)}
        self.items.append(e)
        try:
            os.makedirs(self.carpeta, exist_ok=True)
            with open(self.ruta(ahora.date()), "a", encoding="utf-8") as f:
                f.write(json.dumps(e, ensure_ascii=False) + "\n")
        except OSError:
            pass                                   # sin disco sigue en memoria
        return e

    def ultimos(self, n=None):
        return list(reversed(self.items[-(n or self.maximo or config.get("historial.maximo")):]))     # el más nuevo primero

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

LUGAR = {"afuera": r"afuera|exterior", "abajo": r"abajo|grano"}

def lugares_validos(texto, vals, tol=0.51):
    """False si la explicación pega un número de abajo a «afuera» (o al revés).
    vals = {"abajo": {"T":..,"HR":..}, "afuera": {...}}. Para cada «N °C» o «N %» busca la última
    palabra de lugar antes del número, en la misma frase; si el número es del OTRO lugar y no del
    nombrado, rechaza. Sin lugar nombrado o sin valores, no opina."""
    for frase in re.split(r"(?<=[.;!?])\s+", texto):
        for m in re.finditer(r"(\d+(?:[.,]\d+)?)\s*(°\s*C|%)", frase):
            n, k = float(m.group(1).replace(",", ".")), "T" if "C" in m.group(2) else "HR"
            antes = frase[:m.start()].lower()
            pos = {l: max((x.end() for x in re.finditer(p, antes)), default=-1) for l, p in LUGAR.items()}
            nombrado = max(pos, key=pos.get)
            if pos[nombrado] < 0:
                continue
            otro = "abajo" if nombrado == "afuera" else "afuera"
            v_nom, v_otro = (vals.get(nombrado) or {}).get(k), (vals.get(otro) or {}).get(k)
            if v_otro is None or v_nom is None:
                continue
            if abs(n - v_otro) <= tol and abs(n - v_nom) > tol:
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
    o = config.get("ollama")
    pedido = {"model": o["modelo_texto"], "prompt": prompt, "stream": False,
              "options": {"temperature": o["temperatura"], "num_predict": o["num_predict"]}}
    if o["keep_alive"] is not None:
        pedido["keep_alive"] = o["keep_alive"]      # null = no se manda (lo de antes)
    cuerpo = json.dumps(pedido).encode("utf-8")
    req = urllib.request.Request(o["url"], data=cuerpo, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=o["timeout_s"]) as resp:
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
             d["punto_caliente"]["alerta"], d.get("afuera_fuente"))
    if _cache["clave"] == clave:
        return _cache["texto"], _cache["fuente"]
    datos = {"riesgo_en_palabras": {"verde": "bajo", "amarillo": "medio", "rojo": "alto"}[d["riesgo"]["nivel"]],
             "riesgo": d["riesgo"],"ventanas": d["ventanas"], "recomendacion": d["recomendacion"],
             "por_que": d["por_que"], "ahorro_horas": d["ahorro"]["horas_ahorradas"],
             "kwh_ahorrados": d["ahorro"]["kwh_ahorrados"], "punto_caliente": d["punto_caliente"]["alerta"],
             "afuera": {"sensor": "sensor", "clima": "clima de Santa Cruz"}.get(d.get("afuera_fuente"), "sin dato")}
    texto, fuente = None, "plantilla"
    if usar_ollama:
        try:
            r = pedir_ollama(datos)
            if r and numeros_validos(r, datos) and lugares_validos(r, d.get("_lugares") or {}):
                texto, fuente = _coma_texto(r), "ollama"    # 🆕 05/12: validada primero, la coma después
        except Exception:
            pass                                  # caído, lento o raro: queda la plantilla
    if texto is None:
        texto = plantilla(d)
    if fuente == "ollama":                        # la plantilla no se cachea: si Ollama vuelve, se usa
        _cache.update(clave=clave, texto=texto, fuente=fuente)
    return texto, fuente

# ---------- armado ----------

def construir(plan, vivo=None, potencia_w=None, usar_ollama=True, historial=None, arriba_vario=None):
    """plan = salida de plan.construir_plan(); vivo = último JSON del 8081 (o None);
    historial = Historial (o None); arriba_vario = None → se mira en el CSV."""
    af = fuente_afuera(vivo)
    if arriba_vario is None:
        try:
            import sensores
            arriba_vario = sensores.arriba_real()
        except Exception:
            arriba_vario = False
    reales = sensores_reales(af, arriba_vario)
    horas = plan.get("horas") or []
    hr_vivo = _num(((vivo or {}).get("abajo") or {}).get("HR"))
    hr_abajo = hr_vivo if hr_vivo is not None else _num((plan.get("grano") or {}).get("HR"))
    grano = plan.get("grano") or {}
    gT, gHR = _num(grano.get("T")) or 22.0, _num(grano.get("HR")) or 70.0
    if vivo and _num((vivo.get("abajo") or {}).get("T")) is not None and hr_vivo is not None:
        gT, gHR = _num(vivo["abajo"]["T"]), hr_vivo
    h70 = horas_hasta_70(plan.get("hr_70"))
    pc = punto_caliente(plan.get("punto_caliente"))
    d = {"riesgo": riesgo(None if hr_abajo is None else round(hr_abajo, 1), h70, pc["alerta"], af),
         "ventanas": ventanas(horas)}
    d["afuera_fuente"] = af
    d["sensores_reales"] = reales
    d["recomendacion"] = recomendacion(d["riesgo"], d["ventanas"], pc, af)
    d["energia"] = energia(horas, potencia_w)
    d["ahorro"] = ahorro(horas, gT, gHR, potencia_w)
    d["punto_caliente"] = pc
    d["por_que"] = por_que(vivo, af, reales)
    d["_estado"] = (vivo or {}).get("estado")
    d["_lugares"] = {l: {"T": _num(((vivo or {}).get(l) or {}).get("T")), "HR": _num(((vivo or {}).get(l) or {}).get("HR"))}
                     for l in ("abajo", "afuera")}
    d["explicacion"], d["explicacion_fuente"] = explicacion(d, usar_ollama)
    d.pop("_estado")
    d.pop("_lugares")
    d["historial"] = historial.ultimos() if historial else []
    try:                                         # 🆕 05/12: HR del grano en 6 h vs persistencia (prediccion.py)
        import prediccion
        d["prediccion_grano"] = prediccion.predecir()
    except Exception as e:                       # una predicción rota no tumba las decisiones
        d["prediccion_grano"] = {"error": str(e), "horas": [], "confianza": "baja", "linea_base": "persistencia"}
    d["config"] = config.resumen()               # 🆕 con qué supuestos se calculó (agregado, LEEME §11)
    if potencia_w is not None:
        d["config"]["potencia_w"] = potencia_w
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
            # el CSV no guarda afFuente (sus columnas no se tocan): se asume "sensor"

if __name__ == "__main__":
    import plan as _plan
    _v = vivo_del_csv()
    print(json.dumps(construir(_plan.construir_plan(fuente_afuera(_v)), _v, historial=Historial().cargar()),
                     ensure_ascii=False, indent=1))

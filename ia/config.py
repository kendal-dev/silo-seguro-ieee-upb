# Configuración de la IA del silo: un solo lugar para los parámetros ajustables.
# Lee ia/config.json. Los valores POR DEFECTO de acá son los mismos que estaban como constantes
# en cada módulo el 05/12: si falta el archivo o una clave, NADA cambia de comportamiento.
# Un valor inválido (tipo o rango) → aviso en consola y queda el por defecto. Nunca se cae.
# Recarga en caliente: recargar_si_cambio() relee el archivo si cambió su fecha de modificación
# (servidor_ia lo llama en cada ciclo).
# 🔴 La regla del firmware MANDA: "regla_firmware" solo la ESPEJA para informar. Cambiarla acá
#    no cambia lo que hace el ESP32.
# Uso: import config; config.get("ventilador.potencia_w")
#      python config.py        (muestra la configuración efectiva y los avisos)
import copy, json, os, re, sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

AQUI = os.path.dirname(os.path.abspath(__file__))
RUTA = os.path.join(AQUI, "config.json")

DEFAULTS = {
    "ubicacion": {"lat": -17.78, "lon": -63.18, "zona": "America/La_Paz"},
    "ventilador": {"potencia_w": 5500},
    "temporizador": {"desde": "22:00", "hasta": "06:00"},
    "regla_firmware": {"hr_prende": 70.0, "hr_apaga": 67.0, "delta_arriba_c": 4.0,
                       "ah_margen_gm3": 1.0, "rocio_margen_c": 2.0},
    "riesgo": {"hr_amarillo": 65.0, "horas_aviso_70": 12.0},
    "punto_caliente": {"ventana_min": 10, "umbral_c_h": 1.0, "subida_min_c": 0.5,
                       "arriba_real_min": 30},
    "ollama": {"url": "http://localhost:11434/api/generate", "modelo_texto": "qwen2.5:3b",
               "timeout_s": 8, "temperatura": 0.1, "num_predict": 140, "keep_alive": None},
    "vision": {"ollama_url": "http://localhost:11434/api/chat", "modelo": "qwen2.5vl:3b",
               "prompt": 2, "intervalo_s": 2.0, "lado_px": 448, "si_para_frenar": 2,
               "no_para_soltar": 2, "timeout_s": 15.0, "puerto": 8083, "keep_alive": "12h",
               "camara": "USB2.0 FHD UVC WebCam", "firmware_suelta_s": 8.0},
    "servidor": {"puerto_silo": 8081, "puerto_ia": 8082, "intervalo_s": 10.0, "espera_silo_s": 3.0},
    "relleno_arriba": {"T": 23.0, "HR": 70.0},
    "historial": {"maximo": 8},
}

_HORA = re.compile(r"^([01]\d|2[0-3]):00$")

def _num(lo, hi, entero=False):
    def v(x):
        if isinstance(x, bool) or not isinstance(x, (int, float)):
            return False
        if entero and not float(x).is_integer():
            return False
        return lo <= x <= hi
    return v

def _texto(x):
    return isinstance(x, str) and x.strip() != ""

def _texto_o_nulo(x):
    return x is None or _texto(x)

def _url(pref):
    return lambda x: isinstance(x, str) and x.startswith(pref)

# validador y descripción del rango (para el aviso)
REGLAS = {
    "ubicacion.lat": (_num(-90, 90), "número entre -90 y 90"),
    "ubicacion.lon": (_num(-180, 180), "número entre -180 y 180"),
    "ubicacion.zona": (_texto, "texto, p. ej. America/La_Paz"),
    "ventilador.potencia_w": (_num(1, 200000), "número entre 1 y 200000 W"),
    "temporizador.desde": (lambda x: isinstance(x, str) and bool(_HORA.match(x)), "\"HH:00\" (hora entera)"),
    "temporizador.hasta": (lambda x: isinstance(x, str) and bool(_HORA.match(x)), "\"HH:00\" (hora entera)"),
    "regla_firmware.hr_prende": (_num(1, 100), "% entre 1 y 100"),
    "regla_firmware.hr_apaga": (_num(1, 100), "% entre 1 y 100"),
    "regla_firmware.delta_arriba_c": (_num(0, 50), "°C entre 0 y 50"),
    "regla_firmware.ah_margen_gm3": (_num(0, 20), "g/m³ entre 0 y 20"),
    "regla_firmware.rocio_margen_c": (_num(0, 20), "°C entre 0 y 20"),
    "riesgo.hr_amarillo": (_num(1, 100), "% entre 1 y 100"),
    "riesgo.horas_aviso_70": (_num(0, 240), "horas entre 0 y 240"),
    "punto_caliente.ventana_min": (_num(1, 240), "minutos entre 1 y 240"),
    "punto_caliente.umbral_c_h": (_num(0.01, 50), "°C/h entre 0,01 y 50"),
    "punto_caliente.subida_min_c": (_num(0, 20), "°C entre 0 y 20"),
    "punto_caliente.arriba_real_min": (_num(1, 1440), "minutos entre 1 y 1440"),
    "ollama.url": (_url("http"), "URL http(s)"),
    "ollama.modelo_texto": (_texto, "texto (nombre del modelo en Ollama)"),
    "ollama.timeout_s": (_num(0.5, 120), "segundos entre 0,5 y 120"),
    "ollama.temperatura": (_num(0, 2), "número entre 0 y 2"),
    "ollama.num_predict": (_num(10, 2000, True), "entero entre 10 y 2000"),
    "ollama.keep_alive": (_texto_o_nulo, "texto (p. ej. \"12h\") o null"),
    "vision.ollama_url": (_url("http"), "URL http(s)"),
    "vision.modelo": (_texto, "texto (nombre del modelo en Ollama)"),
    "vision.prompt": (lambda x: x in (1, 2, 3) and not isinstance(x, bool), "1, 2 o 3"),
    "vision.intervalo_s": (_num(0.2, 60), "segundos entre 0,2 y 60"),
    "vision.lado_px": (_num(64, 2048, True), "entero entre 64 y 2048"),
    "vision.si_para_frenar": (_num(1, 10, True), "entero entre 1 y 10"),
    "vision.no_para_soltar": (_num(1, 10, True), "entero entre 1 y 10"),
    "vision.timeout_s": (_num(0.5, 120), "segundos entre 0,5 y 120"),
    "vision.puerto": (_num(1024, 65535, True), "entero entre 1024 y 65535"),
    "vision.keep_alive": (_texto_o_nulo, "texto (p. ej. \"12h\") o null"),
    "vision.camara": (_texto, "texto (nombre dshow) o número"),
    "vision.firmware_suelta_s": (_num(1, 120), "segundos entre 1 y 120"),
    "servidor.puerto_silo": (_num(1, 65535, True), "entero entre 1 y 65535"),
    "servidor.puerto_ia": (_num(1024, 65535, True), "entero entre 1024 y 65535"),
    "servidor.intervalo_s": (_num(1, 600), "segundos entre 1 y 600"),
    "servidor.espera_silo_s": (_num(0.5, 30), "segundos entre 0,5 y 30"),
    "relleno_arriba.T": (_num(-50, 100), "°C entre -50 y 100"),
    "relleno_arriba.HR": (_num(0, 100), "% entre 0 y 100"),
    "historial.maximo": (_num(1, 100, True), "entero entre 1 y 100"),
}

_estado = {"cfg": copy.deepcopy(DEFAULTS), "mtime": None, "ruta": RUTA, "avisos": []}

def _aviso(msg, avisos):
    avisos.append(msg)
    print("⚠ config.json: " + msg, flush=True)

def validar(crudo, avisos=None):
    """Mezcla un dict leído del JSON sobre los defaults. Cada valor inválido → aviso y default."""
    avisos = [] if avisos is None else avisos
    cfg = copy.deepcopy(DEFAULTS)
    if not isinstance(crudo, dict):
        _aviso("no es un objeto JSON: uso todo por defecto", avisos)
        return cfg
    for grupo, valores in crudo.items():
        if grupo.startswith("_"):
            continue                                  # "_nota", "_leeme": comentarios
        if grupo not in DEFAULTS:
            _aviso(f"grupo desconocido «{grupo}»: lo ignoro", avisos)
            continue
        if not isinstance(valores, dict):
            _aviso(f"«{grupo}» tiene que ser un objeto: uso sus valores por defecto", avisos)
            continue
        for clave, v in valores.items():
            if clave.startswith("_"):
                continue
            ruta = f"{grupo}.{clave}"
            if ruta not in REGLAS:
                _aviso(f"clave desconocida «{ruta}»: la ignoro", avisos)
                continue
            ok, rango = REGLAS[ruta]
            if ok(v):
                d = DEFAULTS[grupo][clave]
                if isinstance(d, float):
                    v = float(v)
                elif isinstance(d, int) and isinstance(v, float) and v.is_integer():
                    v = int(v)                        # 5500.0 → 5500, como antes
                cfg[grupo][clave] = v
            else:
                _aviso(f"«{ruta}» = {json.dumps(v, ensure_ascii=False)} no vale (tiene que ser {rango}): "
                       f"uso el por defecto {json.dumps(DEFAULTS[grupo][clave], ensure_ascii=False)}", avisos)
    # coherencias entre claves
    rf = cfg["regla_firmware"]
    if rf["hr_apaga"] > rf["hr_prende"]:
        _aviso(f"regla_firmware.hr_apaga ({rf['hr_apaga']}) mayor que hr_prende ({rf['hr_prende']}): "
               "uso 70/67 por defecto", avisos)
        rf["hr_prende"], rf["hr_apaga"] = DEFAULTS["regla_firmware"]["hr_prende"], DEFAULTS["regla_firmware"]["hr_apaga"]
    if cfg["temporizador"]["desde"] == cfg["temporizador"]["hasta"]:
        _aviso("temporizador.desde = hasta (0 h): uso 22:00-06:00 por defecto", avisos)
        cfg["temporizador"] = dict(DEFAULTS["temporizador"])
    distintas = [k for k in rf if rf[k] != DEFAULTS["regla_firmware"][k]]
    if distintas:
        _aviso("regla_firmware distinta de la del firmware de hoy (" + ", ".join(distintas) + "). "
               "El ESP32 NO cambia: el espejo ya no coincide con lo que hace la placa", avisos)
    return cfg

def cargar(ruta=None, avisar_ausente=False):
    """Lee el archivo (o se queda con los defaults si no está). Un JSON roto no reemplaza la config
    vigente: se avisa y se sigue con la anterior. Devuelve la config efectiva."""
    ruta = ruta or _estado["ruta"]
    _estado["ruta"] = ruta
    avisos = []
    try:
        mtime = os.stat(ruta).st_mtime
    except OSError:
        if avisar_ausente or _estado["mtime"] is not None:
            _aviso(f"no está ({ruta}): uso los valores por defecto", avisos)
        _estado.update(cfg=copy.deepcopy(DEFAULTS), mtime=None, avisos=avisos)
        return _estado["cfg"]
    try:
        with open(ruta, encoding="utf-8-sig") as f:
            crudo = json.load(f)
    except (OSError, ValueError) as e:
        _aviso(f"no se pudo leer ({str(e)[:80]}): sigo con la configuración anterior", avisos)
        _estado.update(mtime=mtime, avisos=avisos)     # no reintentar hasta que vuelva a cambiar
        return _estado["cfg"]
    _estado.update(cfg=validar(crudo, avisos), mtime=mtime, avisos=avisos)
    return _estado["cfg"]

def recargar_si_cambio():
    """True si config.json cambió (o apareció/desapareció) desde la última lectura y se releyó."""
    try:
        mtime = os.stat(_estado["ruta"]).st_mtime
    except OSError:
        mtime = None
    if mtime == _estado["mtime"]:
        return False
    cargar()
    return True

def get(ruta=None, defecto=None):
    """get("ventilador.potencia_w") → valor · get("vision") → copia del grupo · get() → copia de todo."""
    cfg = _estado["cfg"]
    if not ruta:
        return copy.deepcopy(cfg)
    x = cfg
    for parte in ruta.split("."):
        if not isinstance(x, dict) or parte not in x:
            return defecto
        x = x[parte]
    return copy.deepcopy(x) if isinstance(x, dict) else x

def horas_timer():
    """Horas enteras del temporizador a ciegas, p. ej. 22:00-06:00 → [22, 23, 0, 1, 2, 3, 4, 5]."""
    d = int(get("temporizador.desde")[:2])
    h = int(get("temporizador.hasta")[:2])
    return [(d + i) % 24 for i in range((h - d) % 24)]

def texto_ventilador(w=None):
    """«Ventilador de aireación de ~7,5 HP = 5500 W» (el supuesto de siempre) o, con otra potencia,
    «Ventilador de aireación de 4000 W» (no se inventa el equivalente en HP)."""
    w = get("ventilador.potencia_w") if w is None else w
    return f"Ventilador de aireación de ~7,5 HP = {w:.0f} W" if w == 5500 else f"Ventilador de aireación de {w:.0f} W"

def texto_timer():
    return f"{get('temporizador.desde')}-{get('temporizador.hasta')}"

def resumen():
    """Lo que el 8082 manda en decisiones.config: con qué supuestos se calculó."""
    return {"potencia_w": get("ventilador.potencia_w"), "temporizador": texto_timer(),
            "modelo_texto": get("ollama.modelo_texto"), "modelo_vision": get("vision.modelo")}

cargar()

if __name__ == "__main__":
    print("Archivo:", _estado["ruta"], "(está)" if _estado["mtime"] else "(no está: valores por defecto)")
    print(json.dumps(get(), ensure_ascii=False, indent=1))
    print("Temporizador:", texto_timer(), horas_timer())

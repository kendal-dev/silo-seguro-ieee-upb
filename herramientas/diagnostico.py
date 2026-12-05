# Semáforo de todas las piezas en ~15 s: una línea por pieza con ✔ / ⚠ / ✖, la causa y qué hacer.
# No manda órdenes a nada: solo escucha (8081, 8082, 8083) y le pregunta a Ollama.
# Al final: «LISTO PARA GRABAR» o la lista de lo que falta.
# Uso: python herramientas/diagnostico.py [--json]
import asyncio, concurrent.futures, csv, ctypes, datetime, json, os, shutil, subprocess, sys, time, urllib.request

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

RAIZ = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
IA = os.path.join(RAIZ, "ia")
DATOS = os.path.join(IA, "datos")

def _config():
    try:
        with open(os.path.join(IA, "config.json"), encoding="utf-8") as f:
            return json.load(f)
    except Exception:
        return {}

CFG = _config()
P_SILO = (CFG.get("servidor") or {}).get("puerto_silo", 8081)
P_IA = (CFG.get("servidor") or {}).get("puerto_ia", 8082)
P_VIS = (CFG.get("vision") or {}).get("puerto", 8083)
M_TEXTO = (CFG.get("ollama") or {}).get("modelo_texto", "qwen2.5:3b")
M_VISION = (CFG.get("vision") or {}).get("modelo", "qwen2.5vl:3b")
OLLAMA = "http://localhost:11434"

OK, OJO, MAL = "✔", "⚠", "✖"

def r(pieza, nivel, texto, hacer="", datos=None):
    return {"pieza": pieza, "nivel": nivel, "texto": texto, "hacer": hacer, "datos": datos or {}}

async def _escuchar(url, segundos, max_msgs=50):
    """Mensajes que llegan en 'segundos' (lista de (t, dict)). Lanza si no conecta."""
    import websockets
    msgs = []
    async with websockets.connect(url, open_timeout=3) as ws:
        fin = time.monotonic() + segundos
        while time.monotonic() < fin and len(msgs) < max_msgs:
            try:
                m = await asyncio.wait_for(ws.recv(), max(0.1, fin - time.monotonic()))
            except asyncio.TimeoutError:
                break
            try:
                msgs.append((time.monotonic(), json.loads(m)))
            except ValueError:
                pass
    return msgs

def escuchar(url, segundos, max_msgs=50):
    return asyncio.run(_escuchar(url, segundos, max_msgs))

# ---------- piezas ----------

def placa():
    try:
        msgs = escuchar(f"ws://localhost:{P_SILO}", 4)
    except Exception as e:
        return r("Placa 8081", MAL, f"no conecta ({type(e).__name__})",
                 "arrancá el puente: herramientas\\arrancar.ps1 (o revisá el cable USB)"), None
    if not msgs:
        return r("Placa 8081", MAL, "conecta pero no llega ningún JSON en 4 s",
                 "el ESP32 no manda: desenchufá y enchufá el USB, y reiniciá la ventana PUENTE USB"), None
    d = msgs[-1][1]
    cada = (msgs[-1][0] - msgs[0][0]) / (len(msgs) - 1) if len(msgs) > 1 else None
    af = d.get("afFuente", "?")
    falso = "perilla" not in d and "afFuente" not in d
    txt = (f"llega JSON cada {cada:.1f} s" if cada else "llegó 1 JSON en 4 s") + \
          f" · afFuente={af} · puerta={d.get('puerta')} · persona={d.get('persona')} · lcd={d.get('lcd')} · estado={d.get('estado')} · modo={d.get('modo')}"
    nivel, hacer = OK, ""
    if falso:
        nivel, hacer = OJO, "parece el SERVIDOR FALSO (sin afFuente): para grabar con la placa real, enchufá el ESP32"
    elif str(d.get("puerta")) == "1":
        nivel, hacer = OJO, "la puerta está abierta: el ventilador no va a andar hasta cerrarla"
    elif str(d.get("persona")) == "1":
        nivel, hacer = OJO, "la placa cree que hay una persona dentro (frena): revisá la cámara"
    elif cada and cada > 5:
        nivel, hacer = OJO, "llega lento: revisá el cable USB o la ventana del puente"
    return r("Placa 8081", nivel, txt, hacer, {"cada_s": cada and round(cada, 2), "ultimo": d}), d

def servidor_ia():
    try:
        msgs = escuchar(f"ws://localhost:{P_IA}", 3, max_msgs=1)
    except Exception as e:
        return r("IA 8082", MAL, f"no conecta ({type(e).__name__})",
                 "abrí la ventana IA · PLAN 8082: cd ia; python servidor_ia.py")
    if not msgs:
        return r("IA 8082", MAL, "conecta pero no manda nada en 3 s", "reiniciá servidor_ia.py")
    p = msgs[0][1]
    if "error" in p:
        return r("IA 8082", MAL, f"el plan trae error: {p['error'][:80]}", "mirá la ventana IA · PLAN 8082 (¿falta clima-AAAA-MM-DD.json? python ia\\clima.py --bajar)")
    d = p.get("decisiones") or {}
    if not d or "error" in d:
        return r("IA 8082", MAL, f"decisiones con error: {str(d.get('error'))[:80]}", "mirá la ventana IA · PLAN 8082")
    edad = None
    try:
        edad = (datetime.datetime.now() - datetime.datetime.fromisoformat(d["generado"])).total_seconds()
    except Exception:
        pass
    fuente = d.get("explicacion_fuente")
    pg = d.get("prediccion_grano") or {}
    txt = (f"decisiones OK · riesgo {(d.get('riesgo') or {}).get('nivel')} · explicación por {fuente}"
           f" · dato de hace {edad:.0f} s" if edad is not None else "") + \
          (f" · predicción del grano: {len(pg.get('horas', []))} h, confianza {pg.get('confianza')}" if pg else " · sin prediccion_grano")
    nivel, hacer = OK, ""
    if edad is not None and edad > 60:
        nivel, hacer = OJO, "el dato tiene más de 1 min: ¿se colgó el ciclo? reiniciá servidor_ia.py"
    elif fuente != "ollama":
        nivel, hacer = OJO, "la explicación sale de la plantilla: Ollama no contestó a tiempo (mirá la línea de Ollama)"
    return r("IA 8082", nivel, txt, hacer, {"edad_s": edad and round(edad), "explicacion_fuente": fuente})

def _vision_seco():
    """True/False si se puede saber por la línea de comando del proceso; None si no."""
    try:
        out = subprocess.run(["powershell", "-NoProfile", "-Command",
                              "Get-CimInstance Win32_Process -Filter \"Name like 'python%'\" | "
                              "Where-Object { $_.CommandLine -match 'vision_persona' } | ForEach-Object { $_.CommandLine }"],
                             capture_output=True, text=True, timeout=6).stdout
        if "vision_persona" not in out:
            return None
        return "--seco" in out
    except Exception:
        return None

def vision():
    seco = _vision_seco()
    try:
        msgs = escuchar(f"ws://localhost:{P_VIS}", 6, max_msgs=1)
    except Exception as e:
        return r("Visión 8083", MAL, f"no conecta ({type(e).__name__})",
                 "abrí la ventana VISION · PERSONA: python -I herramientas\\vision_persona.py --seco")
    modo = {True: "en --seco (avisa, no frena)", False: "SIN --seco (puede frenar el silo)", None: "modo desconocido"}[seco]
    if not msgs:
        return r("Visión 8083", OJO, f"conecta pero no mandó nada en 6 s · {modo}",
                 "el modelo puede estar cargando (~40 s la primera vez); si sigue, mirá la ventana VISION")
    d = msgs[0][1]
    lat = d.get("latencia_ms")
    txt = f"conectado · persona={d.get('persona')} · latencia {lat} ms · {modo}"
    nivel, hacer = OK, ""
    if d.get("crudo") == "ERROR" or lat is None:
        nivel, hacer = OJO, "la última respuesta fue error: ¿cámara ocupada o Ollama caído?"
    elif lat > 8000:
        nivel, hacer = OJO, "lenta: cerrá programas que usen la GPU/RAM"
    return r("Visión 8083", nivel, txt, hacer, {"latencia_ms": lat, "seco": seco, "persona": d.get("persona")})

def _get(path, timeout=2):
    with urllib.request.urlopen(OLLAMA + path, timeout=timeout) as resp:
        return json.loads(resp.read().decode("utf-8"))

def ollama():
    try:
        tags = [m["name"] for m in _get("/api/tags").get("models", [])]
    except Exception as e:
        return r("Ollama", MAL, f"no responde en 11434 ({type(e).__name__})", "abrí Ollama desde el menú Inicio")
    faltan = [m for m in (M_TEXTO, M_VISION) if m not in tags]
    try:
        en_mem = [m["name"] for m in _get("/api/ps").get("models", [])]
    except Exception:
        en_mem = []
    lat, err = None, None
    try:
        cuerpo = json.dumps({"model": M_TEXTO, "prompt": "Respondé solo: ok", "stream": False,
                             "options": {"num_predict": 3}, "keep_alive": "12h"}).encode()
        t = time.monotonic()
        req = urllib.request.Request(OLLAMA + "/api/generate", data=cuerpo, headers={"Content-Type": "application/json"})
        with urllib.request.urlopen(req, timeout=8) as resp:
            resp.read()
        lat = time.monotonic() - t
    except Exception as e:
        err = type(e).__name__
    txt = f"responde · en memoria: {', '.join(en_mem) or 'ninguno'} · " + \
          (f"{M_TEXTO} contestó en {lat:.1f} s" if lat is not None else f"{M_TEXTO} no contestó en 8 s ({err})")
    nivel, hacer = OK, ""
    if faltan:
        nivel, hacer = MAL, "falta bajar: " + " · ".join(f"ollama pull {m}" for m in faltan)
    elif lat is None:
        nivel, hacer = OJO, "está cargando en frío (~2 min la primera vez): esperá y volvé a correr esto"
    elif M_VISION not in en_mem:
        nivel, hacer = OJO, f"{M_VISION} no está en memoria: la visión va a tardar la primera vez (arrancar.ps1 lo precalienta)"
    elif lat > 4:
        nivel, hacer = OJO, "contesta lento: cerrá programas pesados"
    return r("Ollama", nivel, txt, hacer, {"tags": tags, "en_memoria": en_mem, "latencia_s": lat and round(lat, 2), "faltan": faltan})

def clima(d):
    if d is None:
        return r("Afuera = clima", OJO, "no se puede saber (no llega la placa)", "primero la placa 8081")
    af = d.get("afFuente")
    if af == "clima":
        return r("Afuera = clima", OK, "afFuente=clima: el firmware tiene un dato de clima de menos de 15 min",
                 "", {"afFuente": af})
    if af == "sensor":
        return r("Afuera = clima", OK, "afFuente=sensor: hay sensor de afuera leyendo (el clima no hace falta)", "", {"afFuente": af})
    if af == "viejo":
        return r("Afuera = clima", MAL, "afFuente=viejo: el último clima tiene más de 15 min",
                 "abrí la ventana AFUERA = CLIMA: python -I herramientas\\afuera_clima.py", {"afFuente": af})
    return r("Afuera = clima", MAL, f"afFuente={af}: la placa no tiene aire de afuera, la regla no ventila sola",
             "abrí la ventana AFUERA = CLIMA: python -I herramientas\\afuera_clima.py", {"afFuente": af})

def registrar():
    ruta = os.path.join(DATOS, f"serie-{datetime.date.today().isoformat()}.csv")
    if not os.path.exists(ruta):
        return r("Registrar serie", MAL, "no existe el CSV de hoy", "abrí la ventana IA · REGISTRAR SERIE: cd ia; python registrar.py")
    edad = time.time() - os.path.getmtime(ruta)
    try:
        with open(ruta, encoding="utf-8") as f:
            filas = sum(1 for _ in f) - 1
    except Exception:
        filas = None
    txt = f"serie-{datetime.date.today().isoformat()}.csv · {filas} filas · última escritura hace {edad:.0f} s"
    if edad <= 60:
        return r("Registrar serie", OK, txt, "", {"filas": filas, "edad_s": round(edad)})
    return r("Registrar serie", MAL, txt + " (no creció en el último minuto)",
             "mirá la ventana IA · REGISTRAR SERIE (¿dice «Sin conexión»?); si se cerró: cd ia; python registrar.py",
             {"filas": filas, "edad_s": round(edad)})

def maquina():
    libre_gb = shutil.disk_usage(RAIZ).free / 1e9
    ram_gb = tot_gb = None
    try:
        class M(ctypes.Structure):
            _fields_ = [("dwLength", ctypes.c_ulong), ("dwMemoryLoad", ctypes.c_ulong),
                        ("ullTotalPhys", ctypes.c_ulonglong), ("ullAvailPhys", ctypes.c_ulonglong),
                        ("ullTotalPageFile", ctypes.c_ulonglong), ("ullAvailPageFile", ctypes.c_ulonglong),
                        ("ullTotalVirtual", ctypes.c_ulonglong), ("ullAvailVirtual", ctypes.c_ulonglong),
                        ("ullAvailExtendedVirtual", ctypes.c_ulonglong)]
        m = M(); m.dwLength = ctypes.sizeof(M)
        ctypes.windll.kernel32.GlobalMemoryStatusEx(ctypes.byref(m))
        ram_gb, tot_gb = m.ullAvailPhys / 1e9, m.ullTotalPhys / 1e9
    except Exception:
        pass
    txt = f"disco libre {libre_gb:.1f} GB · RAM libre " + (f"{ram_gb:.1f} de {tot_gb:.1f} GB" if ram_gb is not None else "?")
    nivel, hacer = OK, ""
    if libre_gb < 2:
        nivel, hacer = MAL, "menos de 2 GB libres: grabar video puede cortarse; borrá algo o grabá en otro disco"
    elif ram_gb is not None and ram_gb < 1.0:
        nivel, hacer = MAL, "menos de 1 GB de RAM libre: cerrá Unity/Chrome antes de grabar"
    elif libre_gb < 10 or (ram_gb is not None and ram_gb < 2.0):
        nivel, hacer = OJO, "poco margen: cerrá pestañas y programas que no uses"
    return r("Laptop", nivel, txt, hacer, {"disco_libre_gb": round(libre_gb, 1), "ram_libre_gb": ram_gb and round(ram_gb, 1)})

# ---------- armado ----------

def diagnosticar():
    with concurrent.futures.ThreadPoolExecutor(6) as ex:
        f_placa, f_ia, f_vis, f_oll = ex.submit(placa), ex.submit(servidor_ia), ex.submit(vision), ex.submit(ollama)
        def seguro(f, nombre):
            try:
                return f.result(timeout=14)
            except Exception as e:
                return r(nombre, MAL, f"el chequeo falló ({type(e).__name__})", "volvé a correr el diagnóstico")
        try:
            res_placa, vivo = f_placa.result(timeout=14)
        except Exception as e:
            res_placa, vivo = r("Placa 8081", MAL, f"el chequeo falló ({type(e).__name__})", ""), None
        lista = [res_placa, clima(vivo), seguro(f_ia, "IA 8082"), seguro(f_vis, "Visión 8083"),
                 seguro(f_oll, "Ollama"), registrar(), maquina()]
    falta = [f"{x['pieza']}: {x['hacer'] or x['texto']}" for x in lista if x["nivel"] == MAL]
    return {"hora": datetime.datetime.now().isoformat(timespec="seconds"), "piezas": lista,
            "listo": not falta, "falta": falta,
            "avisos": [f"{x['pieza']}: {x['hacer']}" for x in lista if x["nivel"] == OJO]}

if __name__ == "__main__":
    t0 = time.monotonic()
    out = diagnosticar()
    if "--json" in sys.argv:
        print(json.dumps(out, ensure_ascii=False, indent=1, default=str))
        sys.exit(0 if out["listo"] else 1)
    print(f"Diagnóstico Silo Seguro · {out['hora']}")
    for x in out["piezas"]:
        print(f" {x['nivel']} {x['pieza']:<16} {x['texto']}")
        if x["hacer"]:
            print(f"   {'':<16} → {x['hacer']}")
    print()
    if out["listo"]:
        print("LISTO PARA GRABAR" + (f"  (con {len(out['avisos'])} aviso{'s' if len(out['avisos']) != 1 else ''} ⚠ arriba)" if out["avisos"] else ""))
    else:
        print("FALTA ANTES DE GRABAR:")
        for f in out["falta"]:
            print("  ✖", f)
    print(f"(tardó {time.monotonic() - t0:.1f} s)")
    sys.exit(0 if out["listo"] else 1)

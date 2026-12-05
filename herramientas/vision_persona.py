# Visión por computadora: ¿hay una PERSONA dentro del silo? (la maqueta: un balde visto desde arriba)
# La cámara de la laptop mira adentro; cada ~2 s un cuadro va a Ollama (qwen2.5vl:3b, local, sin internet).
# Si ve una persona, una figura humana, un muñequito o una mano ADENTRO → le ordena al silo frenar el ventilador.
#
#   Regla del producto: la IA puede FRENAR el ventilador, nunca prenderlo.
#   La puerta por cable es la primera defensa; la cámara es la segunda.
#
#   python herramientas/vision_persona.py                        -> por el puente USB (ws://localhost:8081)
#   python herramientas/vision_persona.py --url ws://192.168.4.1:81   -> directo al ESP32 por su WiFi
#   python herramientas/vision_persona.py --seco                 -> mira y avisa en el 8083, pero NO manda órdenes
#   python herramientas/vision_persona.py --probar a.jpg b.jpg   -> analiza fotos sueltas y termina (sin cámara)
#   --camara "USB2.0 FHD UVC WebCam" (nombre) o --camara 1 (número en la lista de dshow) · --lado 448 · --cada 2
#
# Órdenes que manda: {"cmd":"persona","on":1} (2 SÍ seguidos, y se renueva en cada SÍ) · {"cmd":"persona","on":0} (2 NO).
# El firmware suelta solo a los 8 s si deja de recibir on:1: si Ollama se cuelga o la laptop se apaga, el silo no queda trabado.
# Estado para el tablero y el Quest: ws://0.0.0.0:8083 (contrato en herramientas/LEEME-vision.md).
# Cámara con ffmpeg (-f dshow), abierta todo el tiempo; fotos chicas con Pillow. Sin opencv.
import argparse, asyncio, atexit, base64, datetime, io, json, os, re, subprocess, sys, threading, time, urllib.request
import websockets
from PIL import Image

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace", line_buffering=True)
except Exception:
    pass

AQUI = os.path.dirname(os.path.abspath(__file__))
CARPETA = os.path.join(AQUI, "_vision")


def _cargar_config():
    """🆕 05/12: el grupo "vision" de ia/config.json, por la ruta de ESTE archivo (anda desde cualquier carpeta).
    Si falta ia/config.py o algo falla, quedan los valores de siempre."""
    defecto = {"ollama_url": "http://localhost:11434/api/chat", "modelo": "qwen2.5vl:3b", "prompt": 2,
               "intervalo_s": 2.0, "lado_px": 448, "si_para_frenar": 2, "no_para_soltar": 2, "timeout_s": 15.0,
               "puerto": 8083, "keep_alive": "12h", "camara": "USB2.0 FHD UVC WebCam", "firmware_suelta_s": 8.0}
    try:
        import importlib.util
        ruta = os.path.join(os.path.dirname(AQUI), "ia", "config.py")
        spec = importlib.util.spec_from_file_location("silo_config", ruta)
        mod = importlib.util.module_from_spec(spec)
        spec.loader.exec_module(mod)
        return {**defecto, **mod.get("vision")}
    except Exception as e:
        print("⚠ no pude leer ia/config.json (%s): uso los valores de siempre" % str(e)[:60])
        return defecto


CFG = _cargar_config()                       # se lee al arrancar; los argumentos de consola ganan
OLLAMA = CFG["ollama_url"]
MODELO = CFG["modelo"]
CAMARA_NORMAL = CFG["camara"]             # la "USB2.0 IR UVC WebCam" es la infrarroja: no sirve
SUELTA_S = CFG["firmware_suelta_s"]       # el firmware suelta solo a los 8 s sin on:1 (lo decide el firmware)

PROMPTS = {
    1: ("Look at this photo. Is there a person, a human figure, a toy figure/doll, or a human hand "
        "INSIDE the container or bin? Answer with exactly one word: YES or NO."),
    2: ("Is there any person, human body part (hand, arm, head), doll or toy figure visible in this image? "
        "Answer with exactly one word: YES or NO."),
    3: ("You are a safety camera looking down into a grain silo. Answer YES if any human, hand, doll or "
        "human-shaped figure is visible, otherwise answer NO. Answer with exactly one word."),
}


# ---------------- cámara: ffmpeg abierto todo el tiempo, nos quedamos con el último cuadro ----------------
def camaras_dshow():
    r = subprocess.run(["ffmpeg", "-hide_banner", "-list_devices", "true", "-f", "dshow", "-i", "dummy"],
                       capture_output=True, text=True, encoding="utf-8", errors="replace")
    return re.findall(r'"([^"]+)" \(video\)', r.stderr)


class Camara:
    def __init__(self, nombre, lado):
        self.nombre, self.lado = nombre, lado
        self.ultimo, self.cuando, self.proc = None, 0.0, None
        atexit.register(self._cerrar)                 # 🔧 una sola vez (antes se registraba en cada reintento)
        threading.Thread(target=self._leer, daemon=True).start()

    def _cerrar(self):
        try:
            if self.proc:
                self.proc.kill()                      # al cerrar la ventana no queda un ffmpeg agarrando la cámara
        except Exception:
            pass

    def _leer(self):
        escala = "scale='if(gt(iw,ih),%d,-2)':'if(gt(iw,ih),-2,%d)'" % (self.lado, self.lado)
        while True:
            cmd = ["ffmpeg", "-hide_banner", "-loglevel", "error", "-f", "dshow", "-i", "video=" + self.nombre,
                   "-vf", "fps=2," + escala, "-f", "image2pipe", "-c:v", "mjpeg", "-q:v", "4", "-"]
            try:
                self.proc = subprocess.Popen(cmd, stdout=subprocess.PIPE, stderr=subprocess.DEVNULL)
            except OSError as e:                      # 🔧 sin ffmpeg el hilo moría callado
                print("⚠ no pude abrir ffmpeg (%s): reintento en 10 s" % e)
                time.sleep(10)
                continue
            buf = b""
            while True:
                trozo = self.proc.stdout.read(65536)
                if not trozo:
                    break
                buf += trozo
                while True:                           # un JPEG = FFD8 … FFD9 (dentro del JPEG, 0xFF va escapado)
                    a = buf.find(b"\xff\xd8")
                    b = buf.find(b"\xff\xd9", a + 2) if a >= 0 else -1
                    if a < 0 or b < 0:
                        break
                    self.ultimo, self.cuando = buf[a:b + 2], time.time()
                    buf = buf[b + 2:]
                if len(buf) > 4_000_000:
                    buf = b""
            print("⚠ la cámara «%s» se cerró: reintento en 3 s" % self.nombre)
            time.sleep(3)

    def cuadro(self):
        """El último JPEG si tiene menos de 3 s; si no, None."""
        return self.ultimo if self.ultimo and time.time() - self.cuando < 3 else None


# ---------------- Ollama ----------------
def preguntar(jpeg, prompt, timeout=15):
    """('YES'/'NO'/texto crudo, latencia_ms). Lanza excepción si Ollama falla o tarda más de timeout."""
    pedido = {
        "model": MODELO, "stream": False, "options": {"temperature": 0, "num_predict": 5},
        "messages": [{"role": "user", "content": prompt, "images": [base64.b64encode(jpeg).decode()]}],
    }
    if CFG.get("keep_alive") is not None:
        pedido["keep_alive"] = CFG["keep_alive"]
    cuerpo = json.dumps(pedido).encode()
    t0 = time.time()
    req = urllib.request.Request(OLLAMA, data=cuerpo, headers={"Content-Type": "application/json"})
    with urllib.request.urlopen(req, timeout=timeout) as r:
        txt = json.load(r)["message"]["content"].strip()
    return txt, int((time.time() - t0) * 1000)


def es_si(crudo):
    """True = sí · False = no · None = no se entiende (cuenta como NO: el silo nunca se traba por una respuesta rara)."""
    p = re.sub(r"[^a-záéíóúñ]", " ", crudo.lower()).split()
    if not p:
        return None
    if p[0] in ("yes", "si", "sí", "y"):
        return True
    if p[0] in ("no", "n"):
        return False
    if "yes" in p or "sí" in p:
        return True
    return None


def achicar(jpeg, lado, calidad):
    im = Image.open(io.BytesIO(jpeg)).convert("RGB")
    im.thumbnail((lado, lado))
    out = io.BytesIO(); im.save(out, "JPEG", quality=calidad)
    return out.getvalue()


# ---------------- estado y órdenes ----------------
clientes = set()
ultimo_estado = None


async def servir(ws):
    clientes.add(ws)
    try:
        if ultimo_estado:
            await ws.send(ultimo_estado)
        async for _ in ws:
            pass
    finally:
        clientes.discard(ws)


async def repartir(msg):
    global ultimo_estado
    ultimo_estado = msg
    for c in list(clientes):
        try:
            await asyncio.wait_for(c.send(msg), 2)   # 🔧 un cliente trabado no frena el análisis
        except Exception:
            clientes.discard(c)


async def ordenar(url, on):
    orden = json.dumps({"cmd": "persona", "on": 1 if on else 0})
    try:
        async with websockets.connect(url, open_timeout=3, close_timeout=1) as ws:
            await ws.send(orden)
        return True
    except Exception as e:
        print("   ⚠ no llegué a %s (%s)" % (url, str(e)[:60]))
        return False


async def main(a):
    os.makedirs(CARPETA, exist_ok=True)
    nombre = a.camara
    if nombre.isdigit():
        lista = camaras_dshow()
        nombre = lista[int(nombre)]
    cam = Camara(nombre, a.lado)
    try:
        await websockets.serve(servir, "0.0.0.0", a.puerto)
    except OSError as e:
        print("⚠ el puerto %d está ocupado (%s): ¿ya hay otra ventana de VISIÓN abierta? La cierro." % (a.puerto, e))
        return
    print("Visión · cámara «%s» · %s cada %.0f s · %d px · prompt %d · frena con %d SÍ, suelta con %d NO · estado en ws://0.0.0.0:%d · órdenes %s"
          % (nombre, MODELO, a.cada, a.lado, a.prompt, a.si, a.no, a.puerto, "NO (modo seco)" if a.seco else "→ " + a.url))
    global si_seg, no_seg, activa, ultimo_on
    si_seg = no_seg = 0
    activa = False
    ultimo_on = 0.0
    while True:
        t0 = time.time()
        if activa and time.time() - ultimo_on > SUELTA_S:     # 🔧 el firmware ya soltó solo (8 s sin on:1): el tablero no debe mostrar "frenado"
            activa = False
        try:
            await un_ciclo(a, cam, t0)
        except Exception as e:                          # 🔧 nada tumba el lazo: una foto rota o un error raro se saltea
            print("%s  ⚠ error en el ciclo (%s): sigo" % (datetime.datetime.now().strftime("%H:%M:%S"), str(e)[:80]))
            await asyncio.sleep(1)


async def un_ciclo(a, cam, t0):
    global si_seg, no_seg, activa, ultimo_on
    jpeg = cam.cuadro()
    if jpeg is None:
        print("%s  (sin cuadro de la cámara todavía)" % datetime.datetime.now().strftime("%H:%M:%S"))
        await asyncio.sleep(1)
        return
    hora = datetime.datetime.now().strftime("%H:%M:%S")
    try:
        crudo, ms = await asyncio.to_thread(preguntar, jpeg, PROMPTS[a.prompt], a.timeout)
    except Exception as e:
        # Ollama falló o tardó: NO se manda nada. El firmware suelta solo a los 8 s.
        print("%s  ⚠ Ollama no respondió (%s): no mando nada" % (hora, str(e)[:60]))
        await repartir(json.dumps({"persona": False, "crudo": "ERROR", "latencia_ms": None, "hora": hora,
                                   "foto": None, "modelo": MODELO, "activa": activa, "error": str(e)[:80]}))
        await asyncio.sleep(max(0.5, a.cada - (time.time() - t0)))
        return
    si = es_si(crudo) is True
    if si:
        si_seg, no_seg = si_seg + 1, 0
    else:
        si_seg, no_seg = 0, no_seg + 1
    mando = ""
    if si and si_seg >= a.si:                      # 2 SÍ seguidos (config: vision.si_para_frenar) → frena; cada SÍ siguiente renueva los 8 s
        if not a.seco:
            await ordenar(a.url, True)
        ultimo_on = time.time()
        mando = " → persona on:1" + (" (seco)" if a.seco else "")
        activa = True
    elif not si and no_seg >= a.no and activa:     # 2 NO seguidos → suelta (config: vision.no_para_soltar)
        if not a.seco:
            await ordenar(a.url, False)
        mando = " → persona on:0" + (" (seco)" if a.seco else "")
        activa = False
    mini = achicar(jpeg, 320, 60)
    print("%s  %s  %5d ms  «%s»%s" % (hora, "SÍ" if si else "NO", ms, crudo[:20], mando))
    estado = {"persona": si, "crudo": crudo[:40], "latencia_ms": ms, "hora": hora,
              "foto": "data:image/jpeg;base64," + base64.b64encode(mini).decode(), "modelo": MODELO, "activa": activa}
    await repartir(json.dumps(estado))
    try:
        with open(os.path.join(CARPETA, "ultima.jpg"), "wb") as f:
            f.write(jpeg)
        with open(os.path.join(CARPETA, "ultimo.json"), "w", encoding="utf-8") as f:
            json.dump({k: v for k, v in estado.items() if k != "foto"}, f, ensure_ascii=False)
    except OSError:
        pass
    await asyncio.sleep(max(0.2, a.cada - (time.time() - t0)))


def probar(a):
    """Analiza fotos sueltas (sin cámara, sin órdenes) con cada prompt pedido."""
    for ruta in a.probar:
        jpeg = achicar(open(ruta, "rb").read(), a.lado, 85)
        for n in (a.prompts or [a.prompt]):
            try:
                crudo, ms = preguntar(jpeg, PROMPTS[n], a.timeout)
                print("%-40s prompt %d  %-3s %5d ms  «%s»" % (os.path.basename(ruta), n, "SÍ" if es_si(crudo) else "NO", ms, crudo[:30]))
            except Exception as e:
                print("%-40s prompt %d  ERROR %s" % (os.path.basename(ruta), n, str(e)[:60]))


if __name__ == "__main__":
    p = argparse.ArgumentParser(description="¿Persona dentro del silo? Cámara + qwen2.5vl:3b")
    p.add_argument("--url", default="ws://localhost:8081", help="a dónde mandar las órdenes (puente USB o ws://192.168.4.1:81)")
    p.add_argument("--camara", default=CAMARA_NORMAL, help="nombre dshow o número en la lista")
    # 🆕 05/12: los valores por defecto salen de ia/config.json (grupo "vision"); lo de la consola gana
    p.add_argument("--puerto", type=int, default=CFG["puerto"])
    p.add_argument("--cada", type=float, default=CFG["intervalo_s"])
    p.add_argument("--lado", type=int, default=CFG["lado_px"])
    p.add_argument("--prompt", type=int, default=CFG["prompt"], choices=sorted(PROMPTS))
    p.add_argument("--timeout", type=float, default=CFG["timeout_s"])
    p.add_argument("--si", type=int, default=CFG["si_para_frenar"], help="SÍ seguidos para frenar")
    p.add_argument("--no", type=int, default=CFG["no_para_soltar"], help="NO seguidos para soltar")
    p.add_argument("--seco", action="store_true", help="no manda órdenes al silo")
    p.add_argument("--probar", nargs="+", help="fotos sueltas para analizar (y termina)")
    p.add_argument("--prompts", nargs="+", type=int, help="con --probar: varios prompts a comparar")
    a = p.parse_args()
    if a.probar:
        probar(a)
    else:
        try:
            asyncio.run(main(a))
        except KeyboardInterrupt:
            pass

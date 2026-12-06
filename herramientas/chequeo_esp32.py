# Chequeo del ESP32 del silo, desde la laptop (04/12).
# Se conecta al WebSocket del ESP32, muestra el primer dato en castellano y revisa que vengan todos los campos.
# Con --salidas prueba los LEDs y el buzzer, paso a paso, y te pregunta si los viste.
#
# Uso (la laptop conectada a la WiFi «SiloSeguro», clave en firmware/silo_seguro/clave_wifi.h):
#   python -I chequeo_esp32.py                 → solo mira el dato
#   python -I chequeo_esp32.py --salidas       → además prueba LED verde, LED rojo y pitido
#   python -I chequeo_esp32.py ws://localhost:8081 --salidas   → contra el servidor falso
# Necesita la librería websockets (ya instalada). No cambia nada en el ESP32 salvo los LEDs por 30 s como mucho.
import argparse, asyncio, json, subprocess, sys, time

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

try:
    import websockets
except ImportError:
    print("Falta la librería websockets. Instalala con:  python -m pip install websockets")
    sys.exit(2)

URL_ESP32 = "ws://192.168.4.1:81"
CAMPOS = ["abajo", "arriba", "afuera", "ds", "duty", "puerta", "estado", "modo", "lim", "sonda", "prueba"]
ESTADOS = {
    "estable": "ESTABLE: el grano está bien, ventilador apagado (LED verde)",
    "ventilando": "VENTILANDO: el aire de afuera sirve, ventilador al 80 % (LED verde)",
    "bloqueado": "BLOQUEADO: hace falta ventilar pero el aire de afuera es húmedo (LED rojo)",
    "puerta": "PUERTA ABIERTA: todo apagado por seguridad (LED rojo)",
    "sonda": "ALARMA DE SONDA: una sonda pasó el límite (LED rojo)",
    "manual": "MANUAL: alguien fijó el ventilador a mano (vuelve solo a los 2 min)",
}


def red_wifi_actual():
    """Nombre de la WiFi a la que está conectada la laptop (Windows). None si no se puede saber."""
    try:
        out = subprocess.run(["netsh", "wlan", "show", "interfaces"], capture_output=True, text=True,
                             timeout=5, errors="replace").stdout
        for linea in out.splitlines():
            l = linea.strip()
            if l.startswith("SSID") and not l.startswith("BSSID"):
                return l.split(":", 1)[1].strip()
    except Exception:
        pass
    return None


def ayuda_sin_conexion(url, error):
    print()
    print("NO CONECTA a " + url)
    print("  Detalle técnico: " + error)
    print()
    if "localhost" in url or "127.0.0.1" in url:
        print("Revisá:")
        print("  [ ] ¿Está corriendo el servidor falso?  python -I servidor_falso.py  (en otra ventana)")
        return
    red = red_wifi_actual()
    print("Revisá, en este orden:")
    if red:
        marca = "OK" if red == "SiloSeguro" else "MAL"
        print(f"  [{marca}] La laptop está en la WiFi «{red}». Tiene que ser «SiloSeguro» (clave en firmware/silo_seguro/clave_wifi.h).")
    else:
        print("  [ ] ¿La laptop está en la WiFi «SiloSeguro» (clave en firmware/silo_seguro/clave_wifi.h)? Mirá el ícono de WiFi.")
    print("  [ ] ¿El ESP32 está prendido? El cable USB enchufado y el LED rojo de la placa encendido.")
    print("  [ ] ¿Aparece la red «SiloSeguro» en la lista de WiFi? Si NO aparece, el ESP32 no arrancó:")
    print("      apretá el botón EN (reset) de la placa y esperá 5 s.")
    print("  [ ] El LED azul de la placa NO indica la WiFi (en muchas placas no prende nunca). No te guíes por él.")
    print("  [ ] ¿Cargaste el firmware silo_seguro? Abrí el Monitor Serie a 115200: tiene que decir")
    print("      «Red propia: SiloSeguro · ws://192.168.4.1:81».")
    print("  [ ] Si la WiFi dice «Sin internet» y Windows se pasa a otra red: desmarcá «Conectar automáticamente»")
    print("      en las otras redes, o usá el anclaje USB del celular para internet.")


def ver(v, nd=1):
    try:
        return f"{float(v):.{nd}f}"
    except Exception:
        return str(v)


def mostrar(d):
    print()
    print("=" * 60)
    est = d.get("estado")
    print("ESTADO: " + ESTADOS.get(est, str(est)))
    print(f"Modo: {d.get('modo', '?')}   ·   Ventilador: {d.get('duty', '?')} %")
    for k, nombre in (("abajo", "Aire abajo "), ("arriba", "Aire arriba"), ("afuera", "Aire afuera")):
        a = d.get(k)
        if isinstance(a, dict):
            print(f"{nombre}: {ver(a.get('T'))} °C   ·   {ver(a.get('HR'))} % de humedad")
        else:
            print(f"{nombre}: (no vino)")
    ds = d.get("ds")
    if isinstance(ds, list):
        if not ds:
            print("Sondas DS18B20: ninguna conectada (está bien si no las usás)")
        else:
            partes = []
            for i, t in enumerate(ds):
                try:
                    t = float(t)
                    partes.append(f"sonda {i + 1}: " + ("DESCONECTADA" if t <= -100 else f"{t:.2f} °C"))
                except Exception:
                    partes.append(f"sonda {i + 1}: {t}")
            print("Sondas DS18B20: " + " · ".join(partes))
    p = d.get("puerta")
    print("Puerta: " + ("ABIERTA (sin tensión en D23)" if p in (1, True) else "cerrada" if p in (0, False) else "(no vino)"))
    if "lim" in d:
        s = d.get("sonda", -1)
        print(f"Límite de sonda: {ver(d.get('lim'))} °C   ·   Alarma: " + ("ninguna" if s in (-1, None) else f"sonda {int(s) + 1}"))
    if "prueba" in d:
        print("Modo prueba de LEDs: " + ("SÍ (los LEDs los manda la prueba)" if d.get("prueba") in (1, True) else "no"))
    print("=" * 60)


def revisar_campos(d):
    faltan = [c for c in CAMPOS if c not in d]
    malos = []
    for k in ("abajo", "arriba", "afuera"):
        a = d.get(k)
        if k in d and not (isinstance(a, dict) and isinstance(a.get("T"), (int, float)) and isinstance(a.get("HR"), (int, float))):
            malos.append(k)
    if "ds" in d and not isinstance(d["ds"], list):
        malos.append("ds")
    return faltan, malos


class Enlace:
    """Lee mensajes en segundo plano y guarda el último."""

    def __init__(self, ws):
        self.ws, self.ultimo, self.n, self.cerrado = ws, None, 0, None
        self.nuevo = asyncio.Event()

    async def leer(self):
        try:
            async for msg in self.ws:
                try:
                    d = json.loads(msg)
                except Exception:
                    print("  (llegó un mensaje que no es JSON: " + str(msg)[:80] + ")")
                    continue
                if isinstance(d, dict):
                    self.ultimo, self.n = d, self.n + 1
                    self.nuevo.set()
        except Exception as e:
            self.cerrado = str(e) or e.__class__.__name__
        else:
            self.cerrado = "el ESP32 cerró la conexión"
        self.nuevo.set()

    async def esperar_dato(self, segundos):
        n0, fin = self.n, time.monotonic() + segundos
        while self.n == n0 and self.cerrado is None:
            falta = fin - time.monotonic()
            if falta <= 0:
                return None
            self.nuevo.clear()
            try:
                await asyncio.wait_for(self.nuevo.wait(), falta)
            except asyncio.TimeoutError:
                return None
        return self.ultimo if self.n != n0 else None

    async def esperar_prueba(self, valor, segundos=5):
        """Espera un dato con prueba == valor. True/False, o None si el dato no trae el campo."""
        fin = time.monotonic() + segundos
        while time.monotonic() < fin:
            d = await self.esperar_dato(fin - time.monotonic())
            if d is None:
                break
            if "prueba" not in d:
                return None
            if int(d.get("prueba") or 0) == valor:
                return True
        return False

    async def mandar(self, orden):
        texto = json.dumps(orden, separators=(",", ":"))
        await self.ws.send(texto)
        print("  -> mandé " + texto)


async def preguntar(texto, sin_preguntar):
    if sin_preguntar:
        print(texto + " (s/n): [sin preguntar]")
        return None
    while True:
        try:
            r = await asyncio.to_thread(input, texto + " (s/n): ")
        except EOFError:
            return None
        r = r.strip().lower()
        if r in ("s", "si", "sí", "y"):
            return True
        if r in ("n", "no"):
            return False
        print("  Contestá s o n.")


async def secuencia_salidas(en, sin_preguntar):
    res = []

    def anotar(nombre, ok, nota=""):
        res.append((nombre, ok, nota))

    async def confirmar_prueba(nombre, valor):
        r = await en.esperar_prueba(valor)
        if r is None:
            anotar(nombre, None, "el dato no trae «prueba»: firmware viejo o servidor falso")
        else:
            anotar(nombre, r, "" if r else f"«prueba» no pasó a {valor} en 5 s")

    print()
    print("PRUEBA DE SALIDAS. Mirá la protoboard. Cada paso tarda unos segundos.")
    print()
    print("Paso 1 · Apago los dos LEDs para empezar de cero.")
    await en.mandar({"cmd": "led", "color": "verde", "on": 0})
    await en.mandar({"cmd": "led", "color": "rojo", "on": 0})
    await confirmar_prueba("El ESP32 entró en modo prueba", 1)
    await asyncio.sleep(1)

    print()
    print("Paso 2 · LED VERDE (pin 19): lo prendo 2 segundos y lo apago.")
    await en.mandar({"cmd": "led", "color": "verde", "on": 1})
    await asyncio.sleep(2)
    await en.mandar({"cmd": "led", "color": "verde", "on": 0})
    anotar("LED verde se prendió y se apagó", await preguntar("¿Lo viste prenderse y apagarse?", sin_preguntar))

    print()
    print("Paso 3 · LED ROJO (pin 21): lo prendo 2 segundos y lo apago.")
    await en.mandar({"cmd": "led", "color": "rojo", "on": 1})
    await asyncio.sleep(2)
    await en.mandar({"cmd": "led", "color": "rojo", "on": 0})
    anotar("LED rojo se prendió y se apagó", await preguntar("¿Lo viste prenderse y apagarse?", sin_preguntar))

    print()
    print("Paso 4 · BUZZER (pin 22): pitido de 300 ms.")
    await en.mandar({"cmd": "pitido", "ms": 300})
    await asyncio.sleep(0.6)
    anotar("Sonó el pitido", await preguntar("¿Lo escuchaste?", sin_preguntar))

    print()
    print("Paso 5 · FIN DE LA PRUEBA: los LEDs vuelven a la regla (verde = bien, rojo = alarma). Tarda hasta 2 s.")
    await en.mandar({"cmd": "fin_prueba"})
    await confirmar_prueba("El ESP32 salió del modo prueba", 0)
    anotar("Los LEDs volvieron a la regla", await preguntar("¿Quedó prendido UN solo LED (verde o rojo)?", sin_preguntar))
    return res


async def principal(url, salidas, sin_preguntar):
    print(f"Conectando a {url} ...")
    try:
        ws = await asyncio.wait_for(websockets.connect(url, open_timeout=6, ping_interval=None), 8)
    except Exception as e:
        ayuda_sin_conexion(url, f"{e.__class__.__name__}: {e}")
        return 1
    print("Conectado. Espero el primer dato (llega cada 2 s)...")
    resumen = []
    async with ws:
        en = Enlace(ws)
        lector = asyncio.create_task(en.leer())
        d = await en.esperar_dato(7)
        if d is None:
            print()
            print("Conectó, pero en 7 s no llegó ningún dato.")
            print("  [ ] Desenchufá y volvé a enchufar el USB del ESP32 (o botón EN) y probá de nuevo.")
            print("  [ ] Cerrá el tablero o el Quest si estaban conectados y reintentá.")
            if en.cerrado:
                print("  Detalle: " + en.cerrado)
            lector.cancel()
            return 1
        mostrar(d)
        faltan, malos = revisar_campos(d)
        if not faltan and not malos:
            resumen.append(("Llegan todos los campos del JSON", True, ""))
        else:
            nota = ""
            if faltan:
                nota += "faltan: " + ", ".join(faltan) + ". "
            if malos:
                nota += "mal formados: " + ", ".join(malos) + ". "
            if faltan == ["prueba"]:
                nota += "Es un firmware de ANTES del 04/12: cargá el nuevo (no tiene las órdenes de LED y pitido)."
            resumen.append(("Llegan todos los campos del JSON", False, nota.strip()))
        if salidas:
            try:
                resumen += await secuencia_salidas(en, sin_preguntar)
            except websockets.ConnectionClosed as e:
                resumen.append(("La conexión aguantó toda la prueba", False, f"se cortó: {e}"))
            if en.cerrado:
                resumen.append(("La conexión aguantó toda la prueba", False, en.cerrado))
        lector.cancel()

    print()
    print("RESUMEN")
    print("-" * 60)
    falla = 0
    for nombre, ok, nota in resumen:
        marca = "PASA " if ok is True else "FALLA" if ok is False else "  ?  "
        falla += ok is False
        print(f"[{marca}] {nombre}" + (f"  ({nota})" if nota else ""))
    print("-" * 60)
    if falla:
        print(f"{falla} cosa(s) fallaron. Buscá la falla en la tabla «Si pasa X» de PRUEBA-ESP32-QUEST.md.")
    elif any(ok is None for _, ok, _ in resumen):
        print("Nada falló, pero hay pasos sin confirmar (?).")
    else:
        print("TODO PASA. El ESP32 está listo para el Quest.")
    return 1 if falla else 0


def main():
    ap = argparse.ArgumentParser(description="Chequeo del ESP32 del silo (WebSocket).")
    ap.add_argument("url", nargs="?", default=URL_ESP32, help="por defecto " + URL_ESP32)
    ap.add_argument("--salidas", action="store_true", help="probar LED verde, LED rojo y pitido")
    ap.add_argument("--sin-preguntar", action="store_true", help="no pregunta (para pruebas automáticas)")
    a = ap.parse_args()
    try:
        sys.exit(asyncio.run(principal(a.url, a.salidas, a.sin_preguntar)))
    except KeyboardInterrupt:
        print("\nCortado. Si los LEDs quedaron raros, vuelven solos a la regla en 30 s.")
        sys.exit(130)


if __name__ == "__main__":
    main()

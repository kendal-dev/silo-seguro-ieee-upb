# WebSocket de la IA en el puerto 8082: cada 10 s recalcula el plan y lo manda a todos
# (Quest y tablero). No toca el 8081: el silo sigue andando aunque esto se caiga.
# 🆕 05/12: suma la clave "decisiones" (decisiones.py) con la última lectura EN VIVO del 8081
#   (si el 8081 no responde en 3 s, usa la última fila del CSV).
# 🆕 05/12 22:00: la IA no recibe órdenes. Lo único que acepta es la RONDA del operario que manda el
#   visor (rondas.py): es un dato, se guarda en datos/rondas-AAAA-MM-DD.csv y sale en la clave
#   "ultima_ronda". Todo lo demás que llegue se ignora en silencio. Nada de lo que llega toca el silo
#   ni el ventilador: este servidor no le manda nada al 8081.
# Uso: python servidor_ia.py        · Ctrl+C para cortar
import asyncio, json, sys, threading
import websockets
from websockets.asyncio.server import serve, broadcast
import plan, decisiones, config, ahorro_serie, rondas

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

# 🆕 05/12: de config.json (servidor). Los puertos se leen al arrancar; intervalo y espera, en caliente.
PUERTO = config.get("servidor.puerto_ia")
SILO = f"ws://localhost:{config.get('servidor.puerto_silo')}"
clientes = set()
ultimo = "{}"
ultima_af = None                                # 🆕 último afFuente visto en vivo (para cuando cae el 8081)
historial = decisiones.Historial().cargar()     # 🆕 los cambios de estado de hoy (ia/datos/_log-decisiones-*.jsonl)
registro_rondas = rondas.Rondas()               # 🆕 05/12: las rondas del visor de hoy (ia/datos/rondas-*.csv)
_candado_rondas = threading.Lock()              # anotar corre en el bucle; resumen, en el hilo de recalcular

def resumen_ronda(registro=None):
    """🆕 05/12: la última ronda de hoy (Rondas.resumen) o None. Nunca tumba el plan."""
    try:
        with _candado_rondas:
            return (registro or registro_rondas).resumen()
    except Exception:
        return None

def manejar_mensaje(texto, registro=None):
    """🆕 05/12: lo que llega al 8082. True si era una ronda válida y quedó guardada.
    Cualquier otra cosa (una orden, basura, JSON roto) devuelve False y no hace nada:
    acá no hay ningún camino al 8081, así que nada de lo que llega cambia el silo ni el ventilador."""
    try:
        if isinstance(texto, (bytes, bytearray)):
            texto = texto.decode("utf-8")
        m = json.loads(texto)
        with _candado_rondas:
            return (registro or registro_rondas).anotar(m) is not None
    except Exception:
        return False

def con_ronda(texto_plan, registro=None):
    """🆕 05/12: el último plan con "ultima_ronda" al día, sin recalcular (ni Ollama ni el 8081)."""
    try:
        p = json.loads(texto_plan)
    except (TypeError, ValueError):
        return texto_plan
    if not isinstance(p, dict):
        return texto_plan
    p["ultima_ronda"] = resumen_ronda(registro)
    return json.dumps(p, ensure_ascii=False)

async def leer_vivo():
    """Una lectura del 8081, o None si no responde en 3 s."""
    try:
        espera = config.get("servidor.espera_silo_s")
        async with websockets.connect(SILO, open_timeout=espera) as ws:
            d = json.loads(await asyncio.wait_for(ws.recv(), espera))
            d["_fuente"] = "8081"
            return d
    except Exception:
        return None

def recalcular(vivo=None):
    global ultimo
    try:
        global ultima_af
        if vivo and vivo.get("afFuente"):
            ultima_af = vivo["afFuente"]
        vivo = vivo or decisiones.vivo_del_csv()
        if vivo and not vivo.get("afFuente") and ultima_af:
            vivo["afFuente"] = ultima_af        # el CSV no guarda afFuente: el último visto en vivo
        af = decisiones.fuente_afuera(vivo)      # 🆕 "afFuente" del 8081 (sin la clave: "sensor")
        p = plan.construir_plan(af)
        plan.guardar(p)
        try:
            try:
                if not (vivo or {}).get("origen"):  # 🆕 una repetición o un guion no van al historial del día
                    historial.anotar(vivo, af)
            except Exception:
                pass                            # el historial roto no tumba las decisiones
            p["decisiones"] = decisiones.construir(p, vivo, historial=historial)
        except Exception as e:                  # decisiones roto no tumba el plan
            p["decisiones"] = {"error": str(e)}
        try:                                    # 🆕 05/12 (B4): lo de anoche, o null si la noche no está completa
            p["anoche"], p["anoche_motivo"] = ahorro_serie.anoche_cacheado()
        except Exception as e:
            p["anoche"], p["anoche_motivo"] = None, f"error: {e}"
        p["ultima_ronda"] = resumen_ronda()     # 🆕 05/12: la última ronda del visor, o null (try adentro)
        ultimo = json.dumps(p, ensure_ascii=False)
    except (SystemExit, Exception) as e:        # un pronóstico vencido no tumba el servidor
        ultimo = json.dumps({"error": str(e), "ultima_ronda": resumen_ronda()}, ensure_ascii=False)
    return ultimo

async def atender(ws):
    global ultimo
    clientes.add(ws)
    try:
        await ws.send(ultimo)                   # el que entra recibe el plan al toque
        async for msg in ws:                    # la IA no recibe órdenes: solo acepta rondas (un dato)
            if not manejar_mensaje(msg):
                continue                        # lo que no es una ronda válida se ignora en silencio
            base = ultimo
            nuevo = con_ronda(base)             # 🆕 05/12: el mismo plan con la ronda nueva, a todos
            if ultimo is base:                  # si recalcular escribió uno más nuevo en el medio, gana ese
                ultimo = nuevo
            broadcast(clientes, nuevo)
            try:
                u = resumen_ronda() or {}
                print(f"Ronda del visor guardada: {u.get('hora')} · {u.get('estado')} · "
                      f"van {u.get('hoy')} hoy", flush=True)
            except Exception:
                pass                            # un log roto no corta la conexión del visor
    finally:
        clientes.discard(ws)

def releer_config():
    """🆕 Si config.json cambió, lo relee y lo dice (los avisos de valores inválidos salen solos)."""
    try:
        if config.recargar_si_cambio():
            r = config.resumen()
            print(f"Config releída de config.json: potencia {r['potencia_w']} W · temporizador {r['temporizador']} · "
                  f"texto {r['modelo_texto']} · visión {r['modelo_vision']}", flush=True)
            if config.get("servidor.puerto_ia") != PUERTO or f"ws://localhost:{config.get('servidor.puerto_silo')}" != SILO:
                print("⚠ los puertos cambiados en config.json se aplican al reiniciar servidor_ia", flush=True)
    except Exception as e:                      # una config rota no tumba el servidor
        print(f"⚠ no pude releer config.json ({e}): sigo con la anterior", flush=True)

async def ciclo():
    while True:
        releer_config()
        vivo = await leer_vivo()
        broadcast(clientes, await asyncio.to_thread(recalcular, vivo))   # Ollama tarda: fuera del bucle
        await asyncio.sleep(config.get("servidor.intervalo_s"))

async def main():
    await asyncio.to_thread(recalcular, await leer_vivo())
    async with serve(atender, "0.0.0.0", PUERTO):
        print(f"IA en ws://0.0.0.0:{PUERTO} (plan cada {config.get('servidor.intervalo_s'):g} s) · "
              f"config: {'config.json' if config._estado['mtime'] else 'valores por defecto (no hay config.json)'}", flush=True)
        await ciclo()

if __name__ == "__main__":
    try:
        asyncio.run(main())
    except KeyboardInterrupt:
        pass

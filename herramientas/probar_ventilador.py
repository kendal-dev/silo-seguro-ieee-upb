# Prueba guiada del ventilador de 12 V con el TIP31C (05/12, IEEE UPB 4.0).
# Se conecta al puente (ws://localhost:8081), revisa la puerta, manda 30 % → 60 % → 100 % en manual,
# te pregunta si gira en cada paso y al final DEVUELVE EL SILO A AUTOMÁTICO (pase lo que pase).
# Si algo falla, dice qué revisar con el multímetro.
# Uso:  python -I herramientas\probar_ventilador.py            (te pregunta s/n en cada paso)
#       python -I herramientas\probar_ventilador.py --solo-mirar  (no manda nada: solo lee la puerta y el duty)
import asyncio, json, sys, time
import websockets

try:
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")
except Exception:
    pass

URL = "ws://localhost:8081"
PASOS = [30, 60, 100]

SI_NO_GIRA = """  Revisá, en este orden (con la fuente APAGADA para tocar cables):
   1. GND del ESP32 unido al GND (−) de los 12 V. Sin eso no gira nunca.
   2. TIP31C de frente (letras hacia vos): B · C · E de izquierda a derecha.
      B ← 220 Ω ← D5 · 10 kΩ de B a GND · C → negro del ventilador · E → GND.
   3. Rojo del ventilador a +12 V DESPUÉS del fin de carrera.
   4. Con multímetro y el silo al 100 %: entre B y E ≈ 0,7 V (si da 0 V, no llega el D5).
      Entre C y E menos de 1 V (si da casi 12 V, el transistor no conduce).
   5. Diodo 1N4007: la raya del lado del +12 V. Al revés hace corto."""

SI_GIRA_FLOJO = """  Gira flojo:
   · ¿La de la base es de 220 Ω (rojo-rojo-marrón)? Con 1 kΩ gira flojo.
   · Medí la fuente con el ventilador girando: tiene que dar más de 11 V."""

async def leer(ws, segundos=3):
    """Última lectura de la placa en 'segundos'."""
    ultimo, fin = None, time.monotonic() + segundos
    while time.monotonic() < fin:
        try:
            m = await asyncio.wait_for(ws.recv(), max(0.1, fin - time.monotonic()))
            d = json.loads(m)
            if isinstance(d, dict) and "duty" in d:
                ultimo = d
        except (asyncio.TimeoutError, ValueError):
            pass
    return ultimo

def pregunta(texto):
    try:
        return input(texto + " [s/n] ").strip().lower().startswith("s")
    except EOFError:
        return False

async def main():
    solo_mirar = "--solo-mirar" in sys.argv
    try:
        ws = await websockets.connect(URL, open_timeout=5)
    except Exception as e:
        print(f"✖ No conecta a {URL} ({type(e).__name__}). Abrí el puente: python -I herramientas\\puente_usb.py COM7 8081")
        return 1
    mande = [False]                                   # solo se devuelve a automático si esta prueba mandó algo
    try:
        d = await leer(ws, 5)
        if not d:
            print("✖ El puente conecta pero la placa no manda datos: desenchufá y enchufá el USB.")
            return 1
        print(f"Placa OK · estado={d.get('estado')} · modo={d.get('modo')} · duty={d.get('duty')} % · puerta={'ABIERTA' if d.get('puerta') else 'cerrada'}")
        if d.get("puerta"):
            print("""✖ La placa ve la PUERTA ABIERTA: el firmware deja el ventilador en 0 % a propósito.
  D23 lee los 12 V por el divisor (33 kΩ de «12 V después del fin de carrera» al medio, 10 kΩ del medio a GND).
   · ¿Está enchufada la fuente de 12 V? Sin 12 V, la puerta se lee «abierta».
   · ¿El fin de carrera está apretado (puerta cerrada)?
   · Multímetro entre el medio y GND: ≈ 2,8 V cerrada, 0 V abierta. Más de 3,3 V → cambiá la 33 kΩ por 47 kΩ.""")
            return 1
        if solo_mirar:
            return 0
        resultados = {}
        mande[0] = True
        for duty in PASOS:
            await ws.send(json.dumps({"cmd": "manual", "duty": duty}))
            d = await leer(ws, 4)
            real = d.get("duty") if d else "?"
            print(f"\n→ Mandé {duty} %. La placa dice duty={real} %, estado={d.get('estado') if d else '?'}")
            if d and d.get("puerta"):
                print("  ✖ Se abrió la puerta en el medio de la prueba. Corto acá.")
                break
            gira = pregunta(f"  ¿El ventilador gira{' (más rápido que antes)' if duty > PASOS[0] else ''}?")
            resultados[duty] = gira
            if not gira:
                print(SI_NO_GIRA if duty == PASOS[0] else SI_GIRA_FLOJO)
                break
        print("\nResumen:", " · ".join(f"{k} % {'✔' if v else '✖'}" for k, v in resultados.items()) or "sin pasos")
        if resultados and all(resultados.values()) and len(resultados) == len(PASOS):
            print("✔ Ventilador y TIP31C OK. Ahora probá la puerta: con el ventilador girando, soltá el fin de carrera → se para en el acto.")
        return 0
    finally:
        if mande[0]:
          try:
            await ws.send(json.dumps({"cmd": "auto"}))       # siempre vuelve a automático
            print("(el silo volvió a automático)")
          except Exception:
            print("⚠ No pude devolverlo a automático: mandá {\"cmd\":\"auto\"} desde el tablero.")
        await ws.close()

if __name__ == "__main__":
    try:
        sys.exit(asyncio.run(main()))
    except KeyboardInterrupt:
        print("\nCortado. Si quedó en manual, el tablero → Automático.")

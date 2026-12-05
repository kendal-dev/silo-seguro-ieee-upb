# Servidor falso del silo: hace de ESP32 mientras no hay piezas.
# Manda el mismo JSON que manda el ESP32 (firmware silo_seguro.ino) cada 1 s, por WebSocket.
# Uso:  pip install websockets   y después   python servidor_falso.py
# El Quest se conecta a  ws://IP-DE-LA-LAPTOP:8081  (la IP sale impresa al arrancar).
#
# Órdenes que acepta (las mismas que el firmware del 04/12):
#   {"cmd":"manual","duty":60} · {"cmd":"auto"} · {"cmd":"limite","max":40}
#   {"cmd":"led","color":"verde"|"rojo","on":1|0}  → modo prueba 30 s (prueba=1), se renueva con cada orden de LED
#   {"cmd":"pitido","ms":300}                        → 50 a 2000 ms. Igual que el firmware, NO entra en modo prueba
#   {"cmd":"fin_prueba"}                             → prueba=0, los LEDs vuelven a la regla
#   {"cmd":"persona","on":1|0}                       → 🆕 05/12: lo que manda vision_persona.py. Como el firmware,
#                                                      suelta solo si pasan 8 s sin un on:1
#   python servidor_falso.py --persona               → 🆕 además el guion simula a alguien adentro: 4-10 s
#                                                      (puerta cerrada: "estado":"persona") y 36-40 s (con la puerta abierta)
# Imprime cada orden y lo que harían los LEDs y el buzzer de verdad.
import asyncio, json, math, socket, sys, time
import websockets

try:  # que una tilde o un ° no tumben el servidor si la consola no es UTF-8
    sys.stdout.reconfigure(errors="replace", line_buffering=True)
except Exception:
    pass

estado = {"modo": "auto", "duty_manual": 60, "manual_hasta": 0.0,
          "lim": 40.0, "sonda": -1,
          "prueba_hasta": 0.0, "led_v": False, "led_r": False,
          "ultimo_est": "estable", "persona_hasta": 0.0}
GUION_PERSONA = "--persona" in sys.argv

def es(t):  # presión de vapor de saturación (hPa), Magnus
    return 6.112 * math.exp(17.67 * t / (t + 243.5))

def ah(t, hr):  # humedad absoluta (g/m³)
    return es(t) * hr / 100 * 100 / (461.5 * (t + 273.15)) * 1000

def rocio(t, hr):
    g = math.log(max(hr, 1) / 100) + 17.67 * t / (243.5 + t)
    return 243.5 * g / (17.67 - g)

def en_prueba():
    return time.time() < estado["prueba_hasta"]

def leds_regla(est):
    bien = est in ("ventilando", "estable", "manual")
    return bien, not bien

def lectura():
    # Guion de 40 s que se repite: estable → paño húmedo (se niega) → aire seco (ventila) → puerta abierta
    s = time.time() % 40
    abajo = {"T": 22.0, "HR": 72.0}
    afuera = {"T": 26.0, "HR": 77.0}
    puerta = 0
    if 10 <= s < 20:
        abajo["HR"] = 90.0                      # paño húmedo
    elif 20 <= s < 32:
        abajo["HR"] = 90.0 - (s - 20) * 1.2     # aire seco: va bajando
        afuera = {"T": 22.0, "HR": 50.0}
    elif s >= 32:
        abajo["HR"] = 78.0
        afuera = {"T": 22.0, "HR": 50.0}
        puerta = 1
    arriba = {"T": abajo["T"] + 1.0, "HR": abajo["HR"] - 2.0}
    ds = [round(abajo["T"] + i * 0.35 + (2.5 if 10 <= s < 20 and i < 2 else 0), 2) for i in range(4)]

    ventilaba = estado["ultimo_est"] == "ventilando"
    necesita = abajo["HR"] > (67 if ventilaba else 70) or (arriba["T"] - abajo["T"]) > 4
    sirve = ah(afuera["T"], afuera["HR"]) < ah(abajo["T"], abajo["HR"]) - 1 and abajo["T"] > rocio(afuera["T"], afuera["HR"]) + 2
    if estado["modo"] == "manual" and time.time() > estado["manual_hasta"]:
        estado["modo"] = "auto"                  # el manual vuelve solo a automático (2 min), como el firmware
        print("Manual vencido: vuelve a automático")

    # alarma por sonda con histéresis de 1 °C, como el firmware
    antes, peor = estado["sonda"], -1000.0
    estado["sonda"] = -1
    for i, v in enumerate(ds):
        lim = estado["lim"] - 1 if antes == i else estado["lim"]
        if v > lim and v > peor:
            peor, estado["sonda"] = v, i
    if estado["sonda"] >= 0 and antes < 0:
        print(f"ALARMA: la sonda {estado['sonda'] + 1} pasó {estado['lim']:.1f} °C  (el buzzer sonaría 600 ms)")

    persona = 1 if (time.time() < estado["persona_hasta"]
                    or (GUION_PERSONA and (4 <= s < 10 or s >= 36))) else 0
    if puerta:
        est, duty = "puerta", 0
    elif persona:
        est, duty = "persona", 0                 # prioridad del firmware: puerta → persona → sonda → manual → regla
    elif estado["sonda"] >= 0:
        est, duty = "sonda", 0
    elif estado["modo"] == "manual":
        est, duty = "manual", estado["duty_manual"]
    elif necesita and sirve:
        est, duty = "ventilando", 80
    elif necesita:
        est, duty = "bloqueado", 0
    else:
        est, duty = "estable", 0
    estado["ultimo_est"] = est

    prueba = en_prueba()
    if not prueba and estado["prueba_hasta"]:
        estado["prueba_hasta"] = 0.0
        print("Fin del modo prueba (pasaron 30 s): los LEDs vuelven a la regla")
    return {"abajo": abajo, "arriba": arriba, "afuera": afuera, "ds": ds,
            "duty": duty, "puerta": puerta, "estado": est, "modo": estado["modo"],
            "lim": round(estado["lim"], 1), "sonda": estado["sonda"], "prueba": 1 if prueba else 0,
            "persona": persona}

def numero(cmd, clave, defecto):
    try:
        return float(cmd.get(clave, defecto))
    except (TypeError, ValueError):
        return float(defecto)

def ordenar(cmd):
    c = cmd.get("cmd")
    if c == "manual":
        estado["modo"] = "manual"
        estado["duty_manual"] = int(max(0, min(100, numero(cmd, "duty", 60))))
        estado["manual_hasta"] = time.time() + 120
        print(f"  -> ventilador manual al {estado['duty_manual']} % por 2 min")
    elif c == "auto":
        estado["modo"] = "auto"
        print("  -> vuelve a automático")
    elif c == "limite":
        estado["lim"] = max(0.0, min(120.0, numero(cmd, "max", estado["lim"])))
        print(f"  -> límite de las sondas: {estado['lim']:.1f} °C")
    elif c == "led":
        on = cmd.get("on") in (1, True, "1")
        if not en_prueba():                      # igual que el firmware: arranca desde lo que mostraba la regla
            estado["led_v"], estado["led_r"] = leds_regla(estado["ultimo_est"])
        color = str(cmd.get("color", ""))
        if "verde" in color:
            estado["led_v"] = on
        elif "rojo" in color:
            estado["led_r"] = on
        estado["prueba_hasta"] = time.time() + 30
        print(f"  -> MODO PRUEBA 30 s · LED verde {'PRENDIDO' if estado['led_v'] else 'apagado'} · "
              f"LED rojo {'PRENDIDO' if estado['led_r'] else 'apagado'}")
    elif c == "pitido":
        ms = int(max(50, min(2000, numero(cmd, "ms", 300))))
        print(f"  -> PIIIP {ms} ms (el buzzer del pin 22)")
    elif c == "persona":
        on = cmd.get("on") in (1, True, "1")
        estado["persona_hasta"] = time.time() + 8 if on else 0.0
        print("  -> PERSONA DENTRO: ventilador cortado (suelta solo a los 8 s sin otro on:1)" if on
              else "  -> la cámara ya no ve a nadie")
    elif c == "fin_prueba":
        estado["prueba_hasta"] = 0.0
        print("  -> fin de la prueba: los LEDs vuelven a la regla")
    else:
        print("  -> orden desconocida: el firmware la ignoraría")

async def atender(ws):
    print("Conectado:", ws.remote_address)
    async def recibir():
        async for msg in ws:
            try:
                cmd = json.loads(msg)
                print("Orden:", cmd)
                ordenar(cmd)
            except Exception as e:
                print("Mensaje raro:", msg, e)
    tarea = asyncio.create_task(recibir())
    try:
        while True:
            await ws.send(json.dumps(lectura()))
            await asyncio.sleep(1)
    except websockets.ConnectionClosed:
        print("Desconectado")
    finally:
        tarea.cancel()

async def main():
    ip = socket.gethostbyname(socket.gethostname())
    print(f"Servidor falso en ws://{ip}:8081  (si esa IP no es la del hotspot, mirala con ipconfig)")
    async with websockets.serve(atender, "0.0.0.0", 8081):
        await asyncio.Future()

if __name__ == "__main__":
    asyncio.run(main())

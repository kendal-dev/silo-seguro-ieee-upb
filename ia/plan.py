# Junta clima.py + sensores.py → ia/datos/plan-24h.json
# 🔴 El plan NO prende nada: solo informa. La IA solo puede frenar (la regla manda en el ESP32).
# sensores_seca: el pronóstico corregido con lo que mide el sensor de afuera ahora
#   (sesgo = afuera medido − pronóstico de esta hora, sumado a cada hora siguiente).
# acuerdo: las dos dicen que seca → "fuerte" · una sola → "punteado" · ninguna → "no".
# Uso: python plan.py
import datetime, json, os, sys
import clima, sensores
from magnus import aire_sirve

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

SALIDA = os.path.join(clima.DATOS, "plan-24h.json")

def construir_plan(af_fuente="sensor"):
    """af_fuente = "afFuente" del 8081: "sensor" | "clima" | "viejo" | "ninguno" (si no viene: "sensor").
    Solo con "sensor" se calcula el sesgo: con "clima" el dato de afuera ES el pronóstico,
    y con "viejo"/"ninguno" no hay dato fresco que comparar."""
    af_fuente = af_fuente or "sensor"
    s = sensores.analizar()
    if s["hay_datos"]:
        grano_T, grano_HR = s["grano_ahora"]["T"], s["grano_ahora"]["HR"]
    else:
        grano_T, grano_HR = clima.grano_del_csv() or (22.0, 72.0)
    d, nombre = clima.ultimo_pronostico()
    horas = clima.proximas_24h(d, grano_T, grano_HR)

    if s["hay_datos"] and horas and af_fuente == "sensor":
        sesgo_T = s["afuera_medio"]["T"] - horas[0]["afuera_T"]
        sesgo_HR = s["afuera_medio"]["HR"] - horas[0]["afuera_HR"]
    else:
        sesgo_T = sesgo_HR = None

    entradas = []
    for h in horas:
        T, HR = h["afuera_T"], h["afuera_HR"]
        if sesgo_T is None:
            sens = None                                   # sin sensor no se opina
        else:
            T = h["afuera_T"] + sesgo_T
            HR = min(100.0, max(1.0, h["afuera_HR"] + sesgo_HR))
            sens = aire_sirve(grano_T, grano_HR, T, HR)
        votos = [h["clima_seca"]] + ([sens] if sens is not None else [])
        acuerdo = "fuerte" if all(votos) and len(votos) == 2 else ("punteado" if any(votos) else "no")
        entradas.append({"hora": h["hora"], "sol_o_luna": h["sol_o_luna"],
                         "clima_seca": h["clima_seca"], "sensores_seca": sens, "acuerdo": acuerdo,
                         "afuera_T": round(T, 1), "afuera_HR": round(HR, 1)})   # el aire usado (corregido si hay sensor)

    return {
        "generado": datetime.datetime.now().isoformat(timespec="seconds"),
        "regla": "El plan no prende nada: solo informa. La IA solo puede frenar.",
        "pronostico": nombre,
        "afuera_fuente": af_fuente,
        "grano": {"T": grano_T, "HR": grano_HR},
        "sesgo_sensor_afuera": None if sesgo_T is None else {"T": round(sesgo_T, 1), "HR": round(sesgo_HR, 1)},
        "horas": entradas,
        "punto_caliente": s.get("punto_caliente", {"alerta": False, "motivo": s.get("motivo")}),
        "hr_70": s.get("hr_70"),
    }

def guardar(plan):
    with open(SALIDA, "w", encoding="utf-8") as f:
        json.dump(plan, f, ensure_ascii=False, indent=1)

if __name__ == "__main__":
    p = construir_plan()
    guardar(p)
    secas = [e["hora"][11:16] for e in p["horas"] if e["acuerdo"] != "no"]
    print("Plan guardado en", SALIDA)
    print(f'Grano {p["grano"]["T"]} °C {p["grano"]["HR"]} % · horas que secarían: {", ".join(secas) or "ninguna"}')
    print("Punto caliente:", p["punto_caliente"].get("alerta"), "· HR 70 %:", p["hr_70"])

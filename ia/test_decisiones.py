# 3 casos armados a mano para decisiones.py. Uso: python test_decisiones.py
import decisiones as D

def horas_falsas(secas):
    """24 horas desde las 12:00; 'secas' = horas del día (0-23) en que el aire seca (fuerte)."""
    out = []
    for i in range(24):
        h = (12 + i) % 24
        dia = 5 if 12 + i < 24 else 6
        out.append({"hora": f"2026-12-{dia:02d}T{h:02d}:00",
                    "acuerdo": "fuerte" if h in secas else "no",
                    "afuera_T": 18.0 if h in secas else 24.0,
                    "afuera_HR": 50.0 if h in secas else 90.0})
    return out

# 1) riesgo
assert D.riesgo(72, None, False)["nivel"] == "rojo"
assert D.riesgo(60, None, True)["nivel"] == "rojo"
assert D.riesgo(60, 6.7, False)["nivel"] == "amarillo"
assert D.riesgo(66, None, False)["nivel"] == "amarillo"
assert D.riesgo(60, 30, False)["nivel"] == "verde"

# 2) ahorro: el aire seca solo 02:00-05:00 (3 h); el temporizador ventila 22-06 (8 h)
h = horas_falsas({2, 3, 4})
a = D.ahorro(h, 20.0, 69.0, potencia_w=5500)
assert a["horas_regla"] == 3, a
assert a["horas_ahorradas"] == 5, a
assert a["kwh_ahorrados"] == 27.5, a
assert a["horas_aire_humedo_evitadas"] == 5, a          # 22,23,0,1,5 traen aire de 24 °C 90 %
v = D.ventanas(h)
assert v == [{"desde": "02:00", "hasta": "05:00", "horas": 3, "acuerdo": "fuerte"}], v

# 3) validador: rechaza una cifra inventada, acepta las que están
datos = {"riesgo": {"motivo": "cerca del 70 %", "hr_abajo": 68.7, "horas_hasta_70": 6.7}, "kwh_ahorrados": 27.5,
         "ventanas": [{"desde": "02:00", "hasta": "05:00", "horas": 3}]}
assert D.numeros_validos("La humedad está en 69 % y pasa el 70 % en 6,7 h. Ventilá de 02:00 a 05:00.", datos)
assert not D.numeros_validos("Ahorrás un 40 % de energía.", datos)
assert not D.numeros_validos("Ahorrás 120 kWh.", datos)

print("test_decisiones: 3 casos OK")

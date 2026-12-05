# Casos armados a mano para prediccion.py. Uso: python test_prediccion.py
import datetime
import prediccion as P

T0 = datetime.datetime(2026, 12, 5, 12, 0, 0)

def serie(f, minutos, paso_s=10):
    """Filas tipo CSV con HR abajo = f(minuto)."""
    return [{"hora": (T0 + datetime.timedelta(seconds=s)).isoformat(timespec="seconds"),
             "abajo_HR": str(round(f(s / 60), 2)), "abajo_T": "20.0"} for s in range(0, minutos * 60, paso_s)]

fin = lambda filas: datetime.datetime.fromisoformat(filas[-1]["hora"])

# 1) sin serie → no inventa horas
p = P.predecir(filas=[])
assert p["horas"] == [] and p["confianza"] == "baja" and p["linea_base"] == "persistencia", p

# 2) muy pocos minutos → no opina
f = serie(lambda m: 70.0, 10)
p = P.predecir(filas=f, ahora=fin(f))
assert p["horas"] == [] and "minutos" in p["motivo"], p

# 3) HR constante → 6 horas, todas iguales a la de ahora, empate con la persistencia → confianza baja
f = serie(lambda m: 68.0, 120)
p = P.predecir(filas=f, ahora=fin(f))
assert len(p["horas"]) == 6 and all(h["hr_abajo"] == 68.0 for h in p["horas"]), p
assert p["prueba"]["error_metodo"] == p["prueba"]["error_persistencia"] == 0.0, p
assert p["confianza"] == "baja" and p["usar"] == "persistencia", p

# 4) subida lineal de 2 %/h → la recta le gana a la persistencia → confianza media, nunca alta
f = serie(lambda m: 60.0 + 2.0 * m / 60, 120)
p = P.predecir(filas=f, ahora=fin(f))
assert abs(p["pendiente_pct_h"] - 2.0) < 0.05, p
assert p["prueba"]["error_metodo"] < p["prueba"]["error_persistencia"], p
assert p["confianza"] == "media" and p["usar"] == "metodo", p
assert abs(p["horas"][0]["hr_abajo"] - (p["hr_abajo_ahora"] + 2.0)) < 0.2, p
assert all(h["min"] <= h["hr_abajo"] <= h["max"] for h in p["horas"]), p

# 5) nunca pasa de 100 % ni baja de 0 %
f = serie(lambda m: 90.0 + 20.0 * m / 60, 40)      # 20 %/h desde 90 % (la recta llega a 100 en minutos)
f = [r for r in f if float(r["abajo_HR"]) <= 100]
p = P.predecir(filas=f, ahora=fin(f))
assert all(0 <= h["min"] <= h["hr_abajo"] <= h["max"] <= 100 for h in p["horas"]), p

# 6) filas rotas se ignoran
f = serie(lambda m: 68.0, 60) + [{"hora": "x", "abajo_HR": "nan?"}, {"hora": T0.isoformat(), "abajo_HR": ""}]
p = P.predecir(filas=f, ahora=T0 + datetime.timedelta(hours=1))
assert len(p["horas"]) == 6, p

# 7) el contrato de decisiones sigue igual y suma prediccion_grano
import decisiones as D
plan = {"horas": [], "grano": {"T": 20.0, "HR": 68.0}, "punto_caliente": {"alerta": False}, "hr_70": None}
d = D.construir(plan, None, usar_ollama=False, arriba_vario=False)
for k in ("riesgo", "ventanas", "recomendacion", "ahorro", "punto_caliente", "explicacion", "config", "prediccion_grano"):
    assert k in d, k
assert d["prediccion_grano"]["linea_base"] == "persistencia"
print("test_prediccion: todo OK")

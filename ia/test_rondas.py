# Las rondas del visor: se guardan las buenas, se descarta la basura, el resumen dice la última.
# Uso: python test_rondas.py
import os, tempfile
import rondas as R

d = tempfile.mkdtemp()
r = R.Rondas(d)
assert r.resumen() is None
assert r.anotar({"tipo": "otra"}) is None                                   # no es una ronda
assert r.anotar({"tipo": "ronda", "abT": "abc", "abHR": 60}) is None        # basura
assert r.anotar({"tipo": "ronda", "abT": 20, "abHR": 160}) is None          # fuera de rango
assert r.anotar({"tipo": "ronda", "abHR": 60}) is None                      # sin el grano de abajo
f = r.anotar({"tipo": "ronda", "ronda": 3, "hora": "2026-12-05 22:01:00", "estado": "vigilar",
              "abT": 20.04, "abHR": 71, "arT": "", "duty": 0, "puerta": 0, "min_ventilo": 12, "min_aire_secaba": 30})
assert f and f["estado"] == "VIGILAR" and f["abT"] == 20.0 and f["arT"] == "", f
s = r.resumen()
assert s["hoy"] == 1 and s["estado"] == "VIGILAR" and s["ronda"] == 3.0, s
assert R.Rondas(d).resumen()["hoy"] == 1                                    # se relee del CSV al reiniciar
s2 = R.Rondas(d).resumen()                                                  # 🆕 05/12: releída, sigue en números
assert s2["abT"] == 20.0 and s2["abHR"] == 71.0 and s2["ronda"] == 3.0 and s2["estado"] == "VIGILAR", s2
print("test_rondas: OK")

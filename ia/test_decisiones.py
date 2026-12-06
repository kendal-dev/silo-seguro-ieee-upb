# Casos armados a mano para decisiones.py. Uso: python test_decisiones.py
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

# 3b) validador de lugares: no pegar la temperatura de abajo a «afuera» (ni al revés)
L = {"abajo": {"T": 21.1, "HR": 69.7}, "afuera": {"T": 26.0, "HR": 77.0}}
assert D.lugares_validos("Abajo el grano está a 21,1 °C y 69,7 %; afuera hace 26 °C con 77 %.", L)
assert not D.lugares_validos("Afuera hace 21,1 °C.", L)
assert not D.lugares_validos("El grano está a 26 °C y 77 %.", L)
assert D.lugares_validos("Ventilá de 02:00 a 05:00.", L)

# 4) afFuente: sin la clave → "sensor"; clima → plan sin sesgo y por_que lo dice
import datetime, tempfile, plan as PL, sensores as S
assert D.fuente_afuera({"estado": "estable"}) == "sensor"
assert D.fuente_afuera({"afFuente": "clima"}) == "clima"
assert D.fuente_afuera(None) == "sensor"
_ahora = datetime.datetime.now().replace(second=0, microsecond=0)
_filas = [{"hora": (_ahora - datetime.timedelta(seconds=30 * k)).isoformat(), "abajo_T": "21", "abajo_HR": "66",
           "arriba_T": "23.0", "arriba_HR": "70.0", "afuera_T": "30", "afuera_HR": "40"} for k in range(10, -1, -1)]
_orig = S.leer_serie
S.leer_serie = lambda: _filas                  # 5 min de datos con afuera muy distinto del pronóstico
try:
    pc = PL.construir_plan("clima")
    assert pc["sesgo_sensor_afuera"] is None and pc["afuera_fuente"] == "clima", pc["sesgo_sensor_afuera"]
    assert all(e["sensores_seca"] is None for e in pc["horas"])
    ps = PL.construir_plan()                   # sin afFuente = sensor: sí calcula el sesgo
    assert ps["sesgo_sensor_afuera"] is not None
    assert not S.arriba_real()                 # 23.0/70.0 fijo = relleno, no es un sensor
    _filas[-1] = dict(_filas[-1], arriba_T="23.4")
    assert S.arriba_real()
finally:
    S.leer_serie = _orig
vivo = {"abajo": {"T": 21.0, "HR": 69.0}, "afuera": {"T": 25.5, "HR": 71.0}, "arriba": {"T": 23.0, "HR": 70.0},
        "estado": "bloqueado", "duty": 0, "afFuente": "clima", "_fuente": "8081"}
assert "afuera (clima de Santa Cruz) 25,5 °C y 71 %" in D.por_que(vivo, "clima"), D.por_que(vivo, "clima")   # 🆕 coma
d = D.construir({"horas": h, "grano": {"T": 21, "HR": 69}}, vivo, usar_ollama=False, arriba_vario=False)
assert d["afuera_fuente"] == "clima" and d["sensores_reales"] == ["abajo"], d["sensores_reales"]
est = dict(vivo, estado="estable")
assert "arriba" not in D.por_que(est, "clima", ["abajo"])      # arriba de relleno: no se afirma nada
assert "arriba" in D.por_que(est, "sensor", ["abajo", "afuera", "arriba"])

# 5) afFuente ninguno/viejo → riesgo con motivo y recomendación de revisar AFUERA = CLIMA
for f in ("ninguno", "viejo"):
    d = D.construir({"horas": h, "grano": {"T": 21, "HR": 60}}, dict(vivo, afFuente=f, abajo={"T": 21.0, "HR": 60.0}),
                    usar_ollama=False, arriba_vario=False)
    assert d["riesgo"]["nivel"] == "amarillo" and d["riesgo"]["motivo"].startswith("Sin dato de afuera: la regla no ventila sola"), d["riesgo"]
    assert "AFUERA = CLIMA" in d["recomendacion"] and d["sensores_reales"] == ["abajo"]
assert D.riesgo(72, None, False, "ninguno")["nivel"] == "rojo"

# 6) historial: solo anota CAMBIOS de estado en vivo, los guarda en el jsonl y los recarga
with tempfile.TemporaryDirectory() as tmp:
    H = D.Historial(tmp)
    t0 = datetime.datetime(2026, 12, 5, 12, 3)
    e = H.anotar(vivo, "sensor", t0)
    assert e == {"hora": "12:03", "estado": "bloqueado",
                 "motivo": "bloqueó: el grano está húmedo (69 %) pero el aire de afuera (71 %) lo mojaría"}, e
    assert H.anotar(vivo, "sensor", t0) is None                  # mismo estado: nada
    assert H.anotar(dict(vivo, _fuente="csv x", estado="estable"), "sensor", t0) is None   # CSV: no es en vivo
    H.anotar(dict(vivo, estado="ventilando", duty=60), "sensor", t0 + datetime.timedelta(minutes=7))
    assert [x["estado"] for x in H.ultimos()] == ["ventilando", "bloqueado"]
    H2 = D.Historial(tmp).cargar(t0.date())
    assert H2.items == H.items
    d = D.construir({"horas": h}, vivo, usar_ollama=False, historial=H2, arriba_vario=False)
    assert d["historial"][0]["hora"] == "12:10" and "ventila al 60 %" in d["historial"][0]["motivo"], d["historial"]
    for k in range(10):
        H2.anotar(dict(vivo, estado="estable" if k % 2 else "bloqueado"), "sensor", t0)
    assert len(H2.ultimos()) == 8

# 7) 🆕 B1: la diferencia de arriba en palabras, con coma (antes «arriba -0.9 °C»)
assert D._dif_arriba(-0.9) == "arriba 0,9 °C más fría que abajo"
assert D._dif_arriba(1.25) == "arriba 1,2 °C más caliente que abajo" or D._dif_arriba(1.25) == "arriba 1,3 °C más caliente que abajo"
assert D._dif_arriba(0.1) == "arriba igual que abajo"
est7 = {"estado": "estable", "abajo": {"T": 20.0, "HR": 60}, "afuera": {"T": 25, "HR": 50}, "arriba": {"T": 19.1, "HR": 60}}
assert "arriba 0,9 °C más fría que abajo" in D.por_que(est7, "sensor", ["abajo", "afuera", "arriba"]), D.por_que(est7)
assert "-0.9" not in D.por_que(est7, "sensor", ["abajo", "afuera", "arriba"])

# 8) 🆕 Repetición y simulado se dicen como lo que son
rp = dict(est7, origen="repeticion", repHora="15:49:23")
assert D.por_que(rp, "sensor", ["abajo"]).startswith("REPETICIÓN de lo que midió la placa a las 15:49: "), D.por_que(rp)
assert D.por_que(dict(est7, origen="simulado"), "sensor", ["abajo"]).startswith("DATOS SIMULADOS"), D.por_que(dict(est7, origen="simulado"))

# 9) 🆕 05/12: coma decimal en todo texto para personas; los números del JSON siguen siendo números
import re
assert D.riesgo(72.4, None, False)["motivo"] == "La humedad de abajo está en 72,4 %, arriba del 70 %.", D.riesgo(72.4, None, False)
assert D.riesgo(72.4, None, False)["hr_abajo"] == 72.4                       # el número, intacto
assert "abajo 21,0 °C y 69 %" in D.por_que(vivo, "clima"), D.por_que(vivo, "clima")
assert "límite de 45,5 °C" in D.por_que(dict(vivo, estado="sonda", lim=45.5))
assert "límite de 45 °C" in D.motivo_estado(dict(vivo, estado="sonda", lim=45.0))
assert D.por_que(dict(vivo, estado="ventilando", duty=60.0)).startswith("Ventila al 60 %:")
assert D.motivo_estado(dict(vivo, estado="manual", duty=37.5)) == "manual: el operador fijó el ventilador al 37,5 %"
assert D.por_que(dict(vivo, estado="sonda")).endswith("límite de ? °C.")     # sin dato, como antes
d9 = D.construir({"horas": h, "grano": {"T": 21, "HR": 72.4}}, dict(vivo, abajo={"T": 21.3, "HR": 72.4}),
                 usar_ollama=False, arriba_vario=False)
for k in ("por_que", "recomendacion", "explicacion"):
    assert not re.search(r"\d\.\d", d9[k]), (k, d9[k])                      # ningún «21.3» en un texto
assert "21,3 °C" in d9["por_que"] and "72,4 %" in d9["explicacion"], d9["explicacion"]
assert d9["riesgo"]["hr_abajo"] == 72.4 and isinstance(d9["energia"]["kwh"], float)
assert D._coma_texto("Abajo 19.7 °C y afuera 25.5 °C; ahorra 27.5 kWh de 02:00 a 05:00.") == \
       "Abajo 19,7 °C y afuera 25,5 °C; ahorra 27,5 kWh de 02:00 a 05:00."
assert D._coma_texto("Un ventilador de 5.500 W.") == "Un ventilador de 5.500 W."    # punto de miles: no se toca
assert D._coma_texto("Pasa el 70 %. 3 horas.") == "Pasa el 70 %. 3 horas."
assert D.numeros_validos("Abajo 21,3 °C y 72,4 %.", {"por_que": d9["por_que"], "riesgo": d9["riesgo"]})

print("test_decisiones: 9 casos OK")

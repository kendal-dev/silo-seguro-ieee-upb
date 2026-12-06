# Punto caliente: no salta con el ruido del DHT22, sí con una mano sobre el sensor.
# Uso: python test_sensores.py
import csv, datetime, os
import sensores as S

AQUI = os.path.dirname(os.path.abspath(__file__))

def fila(t, abajo, afuera=26.0, hr=69.7):
    return {"hora": t.isoformat(timespec="seconds"), "abajo_T": str(abajo), "abajo_HR": str(hr),
            "afuera_T": str(afuera), "afuera_HR": "77.0"}

def serie(temps, afuera=None, paso_s=2):
    t0 = datetime.datetime(2026, 12, 5, 13, 0, 0)
    return [fila(t0 + datetime.timedelta(seconds=i * paso_s), T, (afuera[i] if afuera else 26.0))
            for i, T in enumerate(temps)]

# 1) Ruido: 20,9 → 21,1 °C en 10 min (lo que dio ROJO hoy). La recta pasa 1 °C/h; la subida total no.
ruido = serie([20.9] * 100 + [21.0] * 100 + [21.1] * 100)
r = S.analizar(filas=ruido)
assert r["pendiente_abajo_T_c_h"] > 1.0, r
assert not r["punto_caliente"]["alerta"], r

# 2) Mano sobre el sensor: 8 min quieto en 21 °C, después sube 4 °C en 90 s y se queda.
quieto = [21.0] * 240
mano = [21.0 + 4.0 * i / 45 for i in range(1, 46)] + [25.0] * 15     # 90 s subiendo + 30 s arriba
r = S.analizar(filas=serie(quieto + mano))
assert r["punto_caliente"]["alerta"], r
# ... y ya salta a los 60 s de apoyar la mano (+2,7 °C)
r = S.analizar(filas=serie(quieto + mano[:30]))
assert r["punto_caliente"]["alerta"], r

# 3) Si afuera sube lo mismo, el aire lo explica: no salta.
sube = [21.0 + 3.0 * i / 300 for i in range(300)]
r = S.analizar(filas=serie(sube, afuera=[26.0 + 3.0 * i / 300 for i in range(300)]))
assert not r["punto_caliente"]["alerta"], r

# 3b) 🆕 Calentamiento con la puerta CERRADA (4 °C/h, sin mano): tiene que avisar.
lento = [21.0 + 4.0 * (i * 2 / 3600) for i in range(300)]          # 10 min a 4 °C/h = +0,67 °C
r = S.analizar(filas=serie(lento))
assert r["punto_caliente"]["alerta"], r
# ... y el mismo calentamiento con la puerta abierta: se pausa (hay alguien adentro tocando).
abierta = serie(lento)
for f in abierta: f["puerta"] = "1"
r = S.analizar(filas=abierta)
assert not r["punto_caliente"]["alerta"] and r["punto_caliente"]["pausado_por_puerta"], r
# ... y si la puerta se abrió hace más de 10 min, ya no pausa.
vieja = serie([21.0] * 30) ; t0 = datetime.datetime.fromisoformat(vieja[-1]["hora"])
for f in vieja: f["puerta"] = "1"
siguen = [fila(t0 + datetime.timedelta(minutes=12, seconds=i * 2), T) for i, T in enumerate(lento)]
r = S.analizar(filas=vieja + siguen)
assert r["punto_caliente"]["alerta"] and not r["punto_caliente"]["pausado_por_puerta"], r

# 4) La serie REAL de la placa de hoy, recorrida cada 10 s: cero alertas.
real = os.path.join(AQUI, "datos", "serie-2026-12-05.csv")
if os.path.exists(real):
    with open(real, encoding="utf-8") as f:
        filas = list(csv.DictReader(f))
    alertas = [filas[i - 1]["hora"] for i in range(30, len(filas) + 1, 5)
               if S.analizar(filas=filas[:i]).get("punto_caliente", {}).get("alerta")]
    assert not alertas, f"falsos positivos en la serie real: {alertas[:5]} ({len(alertas)})"
    print(f"serie real: {len(filas)} filas, 0 alertas")
else:
    print("serie real: no está (se salta el caso 4)")

print("test_sensores: OK")

# 5) 🆕 B3: con la columna arOk manda la placa; sin ella, se adivina por si varía
f1 = serie([21.0] * 10)
for f in f1: f.update(arriba_T="23.0", arriba_HR="70.0", arOk="1")
assert S.arriba_real(filas=f1) is True                   # fijo pero la placa dice que es real
for f in f1: f["arOk"] = "0"
assert S.arriba_real(filas=f1) is False
for f in f1: del f["arOk"]
assert S.arriba_real(filas=f1) is False                  # sin columna y sin variar: relleno
print("test_sensores (arOk): OK")

# 6) 🆕 Punto caliente por sonda: abajo quieto, la sonda 3 de la varilla sube 4 °C/h → avisa y dice dónde
import decisiones as D
var = serie([21.0] * 300)
for i, f in enumerate(var):
    f.update(ds0="21.0", ds1="21.1", ds2=str(round(21.0 + 4.0 * (i * 2 / 3600), 2)), ds3="-127")
r = S.analizar(filas=var)
pc = r["punto_caliente"]
assert pc["alerta"] and pc["donde"] == "sonda 3", pc
assert [e["donde"] for e in pc["puntos"]] == ["abajo", "sonda 1", "sonda 2", "sonda 3"], pc["puntos"]   # la 4 (−127) no está
acc = D.punto_caliente(pc)["accion"]
assert "la sonda 3 de la varilla" in acc and "°C en la ventana" in acc, acc
# ... sin sondas, el resultado es el de siempre (solo abajo)
r = S.analizar(filas=serie([21.0] * 300))
assert not r["punto_caliente"]["alerta"] and len(r["punto_caliente"]["puntos"]) == 1
print("test_sensores (sondas): OK")

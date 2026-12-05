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

# «Anoche» (B4): la noche completa da números; una incompleta o en curso da None, nunca un parcial.
# Uso: python test_anoche.py
import csv, datetime, os, tempfile
import ahorro_serie as A, registrar as R

d = tempfile.mkdtemp()
def escribir(dia, desde, hasta, paso_min=1, HR_ab=75.0, HR_af=50.0):
    ruta = os.path.join(d, f"serie-{dia}.csv")
    nuevo = not os.path.exists(ruta)
    with open(ruta, "a", newline="", encoding="utf-8") as f:
        w = csv.DictWriter(f, fieldnames=R.COLUMNAS, extrasaction="ignore")
        if nuevo: w.writeheader()
        t = desde
        while t < hasta:
            w.writerow({"hora": t.isoformat(timespec="seconds"), "abajo_T": 22, "abajo_HR": HR_ab,
                        "arriba_T": 23.0, "arriba_HR": 70.0, "afuera_T": 20, "afuera_HR": HR_af})
            t += datetime.timedelta(minutes=paso_min)

D5, D6 = datetime.datetime(2026, 12, 5), datetime.datetime(2026, 12, 6)
# a las 03:00 la noche sigue: None
r, m = A.anoche(D6.replace(hour=3), d)
assert r is None and "no terminó" in m, m
# noche con la mitad de los minutos: None
escribir("2026-12-05", D5.replace(hour=22), D5.replace(hour=23, minute=59, second=59))
r, m = A.anoche(D6.replace(hour=7), d)
assert r is None and "incompleta" in m, m
# noche entera (22:00 → 06:00): números, con el grano húmedo y el aire seco la regla ventila
escribir("2026-12-05", D5.replace(hour=23, minute=59, second=59) + datetime.timedelta(seconds=1), D6)
escribir("2026-12-06", D6, D6.replace(hour=6))
r, m = A.anoche(D6.replace(hour=7), d)
assert m == "ok" and r["minutos_noche"] == 480 and r["minutos_con_dato"] == 480, (m, r and r["minutos_con_dato"])
assert r["horas_temporizador"] == 8.0 and r["noche"] == "05/12 22:00 a 06/12 06:00", r
print(f"anoche: regla {r['horas_regla']} h · temporizador {r['horas_temporizador']} h · ahorro {r['kwh_ahorrados']} kWh")
# 🆕 el texto del guion (--anoche): la noche entera y coma decimal, sin puntos en los números
t = A.texto_anoche(r)
assert t.startswith("Noche 05/12 22:00 a 06/12 06:00 · 480 de 480 min con dato"), t
assert ": 8 h (" in t and A._coma(1.25) == "1,25" and A._coma(0.5) == "0,5" and A._coma(8.0) == "8", t
print("test_anoche: OK")

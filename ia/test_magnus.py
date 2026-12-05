# Test sin pytest: python test_magnus.py
# Valores esperados calculados a mano con la fórmula del firmware (calculadora, 2 decimales).
from magnus import es, humedad_absoluta, rocio, necesita_ventilar, aire_sirve

def cerca(a, b, tol=0.02):
    return abs(a - b) <= tol

# 1) 20 °C: es = 6.112·e^(17.67·20/263.5) = 6.112·e^1.3412 = 23.37 hPa
assert cerca(es(20), 23.37), es(20)
# 2) 20 °C y 100 %: AH = 2337 Pa / (461.5·293.15) ·1000 = 17.27 g/m³
assert cerca(humedad_absoluta(20, 100), 17.27, 0.03), humedad_absoluta(20, 100)
# 3) a 100 % el rocío es la misma temperatura; a 25 °C y 50 % ≈ 13.85 °C
assert cerca(rocio(25, 100), 25.0)
assert cerca(rocio(25, 50), 13.85, 0.05), rocio(25, 50)
# 4) el caso del servidor falso: grano 22 °C 72 %, afuera 26 °C 77 % → afuera MOJA, no sirve
assert necesita_ventilar(72, 22, 23) is True
assert aire_sirve(22, 72, 26, 77) is False
# 5) noche seca: grano 25 °C 75 % (AH 17.3), afuera 18 °C 50 % (AH 7.7, rocío 7.4) → sirve
assert aire_sirve(25, 75, 18, 50) is True
# 6) histéresis: 68 % no pide si no ventilaba, sí si ya ventilaba
assert necesita_ventilar(68, 22, 23, ventilaba=False) is False
assert necesita_ventilar(68, 22, 23, ventilaba=True) is True
# 7) punto caliente arriba: +5 °C sobre abajo pide aunque la HR esté bien
assert necesita_ventilar(50, 20, 25) is True
print("OK: 7 casos, la regla coincide con el firmware")

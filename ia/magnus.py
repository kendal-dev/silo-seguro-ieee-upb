# La regla del aire, COPIADA del firmware (firmware/silo_seguro/silo_seguro.ino, es/AH/rocio/decidir).
# Si cambia el firmware, cambia acá. Mismos números: Magnus 6.112 · 17.67 · 243.5.
import math

def es(T):
    """Presión de vapor de saturación en hPa."""
    return 6.112 * math.exp(17.67 * T / (T + 243.5))

def humedad_absoluta(T, HR):
    """g de agua por m³ de aire."""
    return es(T) * HR / 100.0 * 100.0 / (461.5 * (T + 273.15)) * 1000.0

def rocio(T, HR):
    """Punto de rocío en °C."""
    g = math.log(max(HR, 1) / 100.0) + 17.67 * T / (243.5 + T)
    return 243.5 * g / (17.67 - g)

def necesita_ventilar(abajo_HR, abajo_T, arriba_T, ventilaba=False):
    """HR abajo > 70 % (67 % si ya ventilaba) o arriba más de 4 °C sobre abajo."""
    return abajo_HR > (67 if ventilaba else 70) or (arriba_T - abajo_T) > 4

def aire_sirve(grano_T, grano_HR, afuera_T, afuera_HR):
    """El aire de afuera seca: AH afuera < AH grano − 1 g/m³ y T grano > rocío afuera + 2 °C."""
    return (humedad_absoluta(afuera_T, afuera_HR) < humedad_absoluta(grano_T, grano_HR) - 1
            and grano_T > rocio(afuera_T, afuera_HR) + 2)

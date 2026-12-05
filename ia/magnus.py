# La regla del aire, COPIADA del firmware (firmware/silo_seguro/silo_seguro.ino, es/AH/rocio/decidir).
# Si cambia el firmware, cambia acá. Mismos números: Magnus 6.112 · 17.67 · 243.5.
import math
import config      # 🆕 05/12: los umbrales de la regla salen de config.json (regla_firmware). EL FIRMWARE MANDA:
                   # los valores por defecto son los del firmware; si config.json los cambia, este espejo deja de coincidir.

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
    rf = config.get("regla_firmware")
    return abajo_HR > (rf["hr_apaga"] if ventilaba else rf["hr_prende"]) or (arriba_T - abajo_T) > rf["delta_arriba_c"]

def aire_sirve(grano_T, grano_HR, afuera_T, afuera_HR):
    """El aire de afuera seca: AH afuera < AH grano − 1 g/m³ y T grano > rocío afuera + 2 °C."""
    rf = config.get("regla_firmware")
    return (humedad_absoluta(afuera_T, afuera_HR) < humedad_absoluta(grano_T, grano_HR) - rf["ah_margen_gm3"]
            and grano_T > rocio(afuera_T, afuera_HR) + rf["rocio_margen_c"])

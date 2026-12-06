# 🆕 05/12 22:00 · Las rondas del operario que manda el visor (RondaOperario.cs) por el 8082.
# Es lo que pidió el mentor de soya: «cómo sincronizar» lo que mide el operario en su ronda 24/7.
# Una ronda es un DATO, no una orden: servidor_ia la guarda y la muestra, y no cambia nada del silo.
# Se guarda en datos/rondas-AAAA-MM-DD.csv (git lo ignora, como las series).
import csv, datetime, os

AQUI = os.path.dirname(os.path.abspath(__file__))
DATOS = os.path.join(AQUI, "datos")
COLUMNAS = ["recibida", "ronda", "hora_visor", "estado", "abT", "abHR", "arT", "arHR", "afT", "afHR",
            "duty", "puerta", "min_ventilo", "min_aire_secaba"]
NUM = {"abT": (-20, 80), "abHR": (0, 100), "arT": (-20, 80), "arHR": (0, 100), "afT": (-20, 80), "afHR": (0, 100),
       "duty": (0, 100), "puerta": (0, 1), "min_ventilo": (0, 100000), "min_aire_secaba": (0, 100000), "ronda": (0, 1000000)}
ESTADOS = {"BIEN", "VIGILAR", "SECANDO", "ALERTA", "PERSONA", "SIN DATO", "PUERTA"}

def validar(m):
    """La ronda limpia, o None si no es una ronda o trae algo fuera de rango (no se guarda basura)."""
    if not isinstance(m, dict) or m.get("tipo") != "ronda":
        return None
    f = {}
    for k, (lo, hi) in NUM.items():
        v = m.get(k)
        if v is None or v == "":
            f[k] = ""
            continue
        try:
            v = float(v)
        except (TypeError, ValueError):
            return None
        if not lo <= v <= hi:
            return None
        f[k] = round(v, 1)
    if f["abT"] == "" or f["abHR"] == "":
        return None                               # sin el grano de abajo no es una ronda
    est = str(m.get("estado") or "").upper()[:12]
    f["estado"] = est if est in ESTADOS else "?"
    f["hora_visor"] = str(m.get("hora") or "")[:19]
    f["recibida"] = datetime.datetime.now().isoformat(timespec="seconds")
    return f

class Rondas:
    def __init__(self, datos=None):
        self.datos = datos or DATOS
        self.ultima, self.hoy, self._dia = None, 0, None
        self._cargar()

    def _ruta(self, dia=None):
        return os.path.join(self.datos, f"rondas-{(dia or datetime.date.today()).isoformat()}.csv")

    def _cargar(self):
        self._dia = datetime.date.today()
        ruta = self._ruta()
        if os.path.exists(ruta):
            try:
                with open(ruta, encoding="utf-8") as f:
                    filas = list(csv.DictReader(f))
            except (OSError, ValueError, csv.Error):
                filas = []                        # 🆕 05/12: un CSV roto no tumba servidor_ia al arrancar
            self.hoy = len(filas)
            self.ultima = filas[-1] if filas else None

    def anotar(self, m):
        f = validar(m)
        if f is None:
            return None
        if self._dia != datetime.date.today():
            self.ultima, self.hoy = None, 0
            self._dia = datetime.date.today()
        os.makedirs(self.datos, exist_ok=True)
        ruta = self._ruta()
        nuevo = not os.path.exists(ruta)
        with open(ruta, "a", newline="", encoding="utf-8") as fh:
            w = csv.DictWriter(fh, fieldnames=COLUMNAS)
            if nuevo:
                w.writeheader()
            w.writerow(f)
        self.ultima, self.hoy = f, self.hoy + 1
        return f

    def resumen(self):
        if self._dia != datetime.date.today():
            self.ultima, self.hoy, self._dia = None, 0, datetime.date.today()
        if not self.ultima:
            return None
        u = self.ultima
        # 🆕 05/12: números siempre (releída del CSV, la fila trae textos «20.0»); vacío → null
        return {"hora": str(u.get("recibida", ""))[11:16], "estado": u.get("estado"), "abT": _num(u.get("abT")),
                "abHR": _num(u.get("abHR")), "ronda": _num(u.get("ronda")), "hoy": self.hoy}

def _num(v):
    try:
        return float(v)
    except (TypeError, ValueError):
        return None

# 🆕 06/12 (madrugada) · Calibración RELATIVA de los 3 DHT22 de la placa.
# Con los tres sensores JUNTOS, en el mismo aire, quietos varios minutos, cada uno debería leer lo mismo. Este
# script toma los últimos minutos de la serie, mira cuánto se aparta cada sensor del PROMEDIO de los tres y
# escribe las correcciones para pegar en el firmware (CAL_AB_T … CAL_AF_HR, arriba de silo_seguro.ino).
# 🔴 No hay instrumento patrón: los hace coincidir entre sí, no los hace exactos. Y solo vale si estuvieron
#    juntos y quietos: con uno recién tocado con la mano, calibra el calor de la mano. Por eso avisa si la
#    temperatura de alguno todavía se mueve.
# Uso (desde ia/): python calibrar_sensores.py [minutos]   (por defecto, los últimos 8 min)
import csv, datetime, os, sys

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

AQUI = os.path.dirname(os.path.abspath(__file__))
SENSORES = (("abajo", "AB"), ("arriba", "AR"), ("afuera", "AF"))


def main():
    minutos = float(sys.argv[1]) if len(sys.argv) > 1 else 8
    ruta = os.path.join(AQUI, "datos", f"serie-{datetime.date.today().isoformat()}.csv")
    with open(ruta, encoding="utf-8") as f:
        filas = list(csv.DictReader(f))
    fin = datetime.datetime.fromisoformat(filas[-1]["hora"])
    desde = fin - datetime.timedelta(minutes=minutos)
    v = []
    for r in filas:
        try:
            t = datetime.datetime.fromisoformat(r["hora"])
            if t < desde or r.get("afFuente") != "sensor":      # afuera tiene que ser el sensor, no el clima
                continue
            v.append({f"{n}_{k}": float(r[f"{n}_{k}"]) for n, _ in SENSORES for k in ("T", "HR")})
        except (ValueError, KeyError, TypeError):
            continue
    if len(v) < 60:
        print(f"Pocas lecturas con los tres sensores ({len(v)}): esperá unos minutos más."); return
    media = {k: sum(x[k] for x in v) / len(v) for k in v[0]}
    # ¿quietos? la temperatura de cada uno en la primera y la última cuarta parte de la ventana
    q = max(1, len(v) // 4)
    deriva = {n: abs(sum(x[f"{n}_T"] for x in v[-q:]) / q - sum(x[f"{n}_T"] for x in v[:q]) / q) for n, _ in SENSORES}
    gT = sum(media[f"{n}_T"] for n, _ in SENSORES) / 3
    gH = sum(media[f"{n}_HR"] for n, _ in SENSORES) / 3
    print(f"{len(v)} lecturas · {desde:%H:%M} a {fin:%H:%M} · promedio de los tres: {gT:.2f} °C · {gH:.1f} %\n")
    lineas = []
    for n, s in SENSORES:
        cT, cH = gT - media[f"{n}_T"], gH - media[f"{n}_HR"]
        aviso = "  ⚠️ todavía se mueve" if deriva[n] > 0.3 else ""
        print(f"  {n:<7} {media[n + '_T']:.2f} °C · {media[n + '_HR']:.1f} %  →  corrección {cT:+.2f} °C · {cH:+.1f} %{aviso}")
        lineas.append(f"const float CAL_{s}_T = {cT:.2f}f, CAL_{s}_HR = {cH:.1f}f;")
    print("\nPara silo_seguro.ino (reemplazar las tres líneas CAL_…):")
    for l in lineas:
        print("  " + l)
    if any(d > 0.3 for d in deriva.values()):
        print("\n⚠️ Algún sensor todavía cambia de temperatura: esperá y volvé a correrlo antes de usar estos números.")


if __name__ == "__main__":
    main()

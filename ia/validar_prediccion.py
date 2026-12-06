# 🆕 06/12 (madrugada) · Validación de la predicción de la HR del grano con la NOCHE medida (la primera serie
# continua de horas: placa enchufada desde las 21:48 del 05/12). No entrena una red: busca, con datos reales,
# qué VENTANA de la recta predice mejor y si la recta le gana a la PERSISTENCIA («dentro de X la HR será la de
# ahora»), a 30, 60 y 120 min. Corta la serie cada 5 min, predice con lo de antes y compara con lo que pasó.
# También prueba la recta AMORTIGUADA (la pendiente se va apagando con la distancia), que en series de aire
# suele ganarle a la recta pura en horizontes largos.
# Uso (desde ia/): python validar_prediccion.py [serie1.csv serie2.csv ...]
#   sin argumentos usa datos/serie-2026-12-05.csv y datos/serie-2026-12-06.csv.
# Escribe datos/validacion-prediccion.json (git lo ignora junto con datos/). 🔴 Solo mide: no cambia nada.
import csv, datetime, json, os, sys
import prediccion

if hasattr(sys.stdout, "reconfigure"):
    sys.stdout.reconfigure(encoding="utf-8", errors="replace")

AQUI = os.path.dirname(os.path.abspath(__file__))
VENTANAS = [30, 60, 90, 120, 180]
HORIZONTES = [30, 60, 120]
PASO_MIN = 5
AMORTIGUA = [1.0, 0.5, 0.25]   # 1 = recta pura · <1 = la pendiente pesa menos (fracción de la pendiente que se usa)


def leer(rutas):
    filas = []
    for r in rutas:
        if os.path.exists(r):
            with open(r, encoding="utf-8") as f:
                filas += list(csv.DictReader(f))
    return filas


def tramo_continuo(puntos, hueco_max_min=3):
    """El tramo más largo sin huecos de más de hueco_max_min minutos (la noche medida)."""
    mejor, actual = [], []
    for p in puntos:
        if actual and (p[0] - actual[-1][0]).total_seconds() / 60 > hueco_max_min:
            if len(actual) > len(mejor):
                mejor = actual
            actual = []
        actual.append(p)
    return actual if len(actual) > len(mejor) else mejor


def evaluar(puntos, ventana, horizonte, amortigua):
    reales = dict(puntos)
    t_ini, t_fin = puntos[0][0], puntos[-1][0]
    t0 = t_ini + datetime.timedelta(minutes=ventana)
    e_m, e_p, n = 0.0, 0.0, 0
    while t0 + datetime.timedelta(minutes=horizonte) <= t_fin:
        obj = t0 + datetime.timedelta(minutes=horizonte)
        a = prediccion.ajustar(puntos, t0, ventana_min=ventana)
        if a is not None and obj in reales and t0 in reales:
            m = a[0]
            ahora = reales[t0]
            pred = prediccion._acotar(ahora + amortigua * m * horizonte / 60)
            e_m += abs(pred - reales[obj]); e_p += abs(ahora - reales[obj]); n += 1
        t0 += datetime.timedelta(minutes=PASO_MIN)
    if n == 0:
        return None
    return {"cortes": n, "error_metodo": round(e_m / n, 3), "error_persistencia": round(e_p / n, 3)}


def evaluar3(puntos, horizonte):
    """🆕 06/12 05:45: los TRES métodos que usa prediccion.py (recta, vuelta al promedio de 3 h, persistencia),
    cortando la serie cada PASO_MIN minutos. Error medio absoluto en puntos de HR."""
    reales = dict(puntos)
    t0 = puntos[0][0] + datetime.timedelta(minutes=prediccion.VENTANA_PROMEDIO_MIN)
    e = {"recta": [], "promedio": [], "persistencia": []}
    while t0 + datetime.timedelta(minutes=horizonte) <= puntos[-1][0]:
        obj = t0 + datetime.timedelta(minutes=horizonte)
        a, pv = prediccion.ajustar(puntos, t0), prediccion.promedio_ventana(puntos, t0)
        if a is not None and pv is not None and obj in reales and t0 in reales:
            ahora, real = reales[t0], reales[obj]
            e["recta"].append(abs(prediccion._acotar(ahora + a[0] * horizonte / 60) - real))
            e["promedio"].append(abs(ahora + prediccion.alfa_promedio(horizonte / 60) * (pv[0] - ahora) - real))
            e["persistencia"].append(abs(ahora - real))
        t0 += datetime.timedelta(minutes=PASO_MIN)
    if not e["recta"]:
        return None
    return {k: round(sum(v) / len(v), 2) for k, v in e.items()} | {"cortes": len(e["recta"])}


def resumen(puntos):
    """Lo que se muestra en el clip C2: una tabla corta y la conclusión, sin elegir en silencio."""
    print(f"Noche medida: {puntos[0][0]:%d/%m %H:%M} → {puntos[-1][0]:%d/%m %H:%M} · {len(puntos)} min con dato")
    print("¿Qué método predice mejor la humedad del grano? (error medio, puntos de HR; menor = mejor)\n")
    print(f"  {'dentro de':<10}{'recta':>8}{'promedio 3 h':>15}{'persistencia':>15}   cortes   gana")
    nombres = {"recta": "recta", "promedio": "promedio 3 h", "persistencia": "persistencia"}
    for h in HORIZONTES:
        r = evaluar3(puntos, h)
        if r is None:
            print(f"  {str(h) + ' min':<10}  sin cortes suficientes"); continue
        g = min(("persistencia", "promedio", "recta"), key=lambda k: r[k])   # empate: gana la persistencia
        print(f"  {str(h) + ' min':<10}{r['recta']:>8.2f}{r['promedio']:>15.2f}{r['persistencia']:>15.2f}"
              f"{r['cortes']:>9}   {nombres[g]}")
    print("\nLa IA usa en vivo el método que menos erró con la propia serie. Solo informa: no prende nada.")


def main():
    if "--resumen" in sys.argv:
        sys.argv.remove("--resumen")
        rutas = sys.argv[1:] or [os.path.join(AQUI, "datos", "serie-2026-12-05.csv"),
                                 os.path.join(AQUI, "datos", "serie-2026-12-06.csv")]
        puntos = tramo_continuo(prediccion.por_minuto(leer(rutas)))
        if len(puntos) < prediccion.VENTANA_PROMEDIO_MIN + 60:
            print(f"Serie continua de {len(puntos)} min: no alcanza para comparar."); return
        resumen(puntos); return
    rutas = sys.argv[1:] or [os.path.join(AQUI, "datos", "serie-2026-12-05.csv"),
                             os.path.join(AQUI, "datos", "serie-2026-12-06.csv")]
    puntos = tramo_continuo(prediccion.por_minuto(leer(rutas)))
    if len(puntos) < 120:
        print(f"Serie continua de {len(puntos)} min: hace falta al menos 2 h para validar."); return
    print(f"Serie continua: {puntos[0][0]:%d/%m %H:%M} → {puntos[-1][0]:%d/%m %H:%M} · {len(puntos)} min con dato")
    print(f"HR abajo: de {min(y for _, y in puntos):.1f} a {max(y for _, y in puntos):.1f} %\n")
    resultados = []
    for h in HORIZONTES:
        print(f"── A {h} min ──  (error medio absoluto, puntos de HR; menor = mejor)")
        for v in VENTANAS:
            for k in AMORTIGUA:
                r = evaluar(puntos, v, h, k)
                if r is None:
                    continue
                r.update({"horizonte_min": h, "ventana_min": v, "amortigua": k})
                resultados.append(r)
                gana = "le gana" if r["error_metodo"] < r["error_persistencia"] else "no le gana"
                print(f"  ventana {v:>3} min · pendiente ×{k:<4}: recta {r['error_metodo']:.2f} · persistencia "
                      f"{r['error_persistencia']:.2f} · {r['cortes']} cortes · {gana}")
        print()
    mejores = {}
    for h in HORIZONTES:
        cand = [r for r in resultados if r["horizonte_min"] == h]
        if cand:
            b = min(cand, key=lambda r: r["error_metodo"])
            mejores[h] = b
            print(f"Mejor a {h} min: ventana {b['ventana_min']} min, pendiente ×{b['amortigua']} → "
                  f"{b['error_metodo']:.2f} contra {b['error_persistencia']:.2f} de la persistencia")
    salida = {"serie": {"desde": puntos[0][0].isoformat(timespec="minutes"), "hasta": puntos[-1][0].isoformat(timespec="minutes"),
                        "minutos": len(puntos)}, "resultados": resultados,
              "mejores": {str(k): v for k, v in mejores.items()}}
    with open(os.path.join(AQUI, "datos", "validacion-prediccion.json"), "w", encoding="utf-8") as f:
        json.dump(salida, f, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()

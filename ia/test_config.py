# Casos de config.py. Uso: python test_config.py
# No toca ia/config.json: trabaja con archivos temporales y al final vuelve a cargar el real.
import json, os, tempfile, time
import config as C
import decisiones as D

tmp = tempfile.mkdtemp()
ruta = os.path.join(tmp, "config.json")

def escribir(d):
    with open(ruta, "w", encoding="utf-8") as f:
        json.dump(d, f)
    # el mtime tiene que cambiar aunque se escriba dos veces en el mismo segundo
    t = time.time() + escribir.n
    escribir.n += 2
    os.utime(ruta, (t, t))
escribir.n = 0

try:
    # 1) archivo ausente → todo por defecto, y los resultados son los de siempre
    C.cargar(ruta)
    assert C.get() == C.DEFAULTS, C.get()
    assert C.get("ventilador.potencia_w") == 5500
    assert C.horas_timer() == [22, 23, 0, 1, 2, 3, 4, 5]
    assert C.texto_timer() == "22:00-06:00"
    assert C.resumen() == {"potencia_w": 5500, "temporizador": "22:00-06:00",
                           "modelo_texto": "qwen2.5:3b", "modelo_vision": "qwen2.5vl:3b"}
    assert D.energia([{"acuerdo": "fuerte"}])["kwh"] == 5.5
    assert C.get("no.existe", "x") == "x"

    # 2) valor inválido → aviso y default; los válidos se aplican; "_nota" se ignora
    escribir({"_nota": "comentario", "ventilador": {"potencia_w": "mucho", "_nota": "x"},
              "ollama": {"timeout_s": -3, "modelo_texto": "otro:1b"},
              "vision": {"prompt": 7, "puerto": True, "lado_px": 300.5},
              "temporizador": {"desde": "22:30"}, "servidor": {"intervalo_s": 5},
              "inventado": {"a": 1}, "punto_caliente": {"clave_rara": 1}})
    C.cargar(ruta)
    assert C.get("ventilador.potencia_w") == 5500
    assert C.get("ollama.timeout_s") == 8
    assert C.get("ollama.modelo_texto") == "otro:1b"
    assert C.get("vision.prompt") == 2 and C.get("vision.puerto") == 8083 and C.get("vision.lado_px") == 448
    assert C.get("temporizador.desde") == "22:00"
    assert C.get("servidor.intervalo_s") == 5.0
    assert len(C._estado["avisos"]) >= 7, C._estado["avisos"]

    # 2b) coherencias: hr_apaga > hr_prende o desde = hasta → defaults
    escribir({"regla_firmware": {"hr_prende": 60, "hr_apaga": 65}, "temporizador": {"desde": "06:00", "hasta": "06:00"}})
    C.cargar(ruta)
    assert (C.get("regla_firmware.hr_prende"), C.get("regla_firmware.hr_apaga")) == (70.0, 67.0)
    assert C.texto_timer() == "22:00-06:00"

    # 2c) JSON roto → sigue la config anterior (no se cae)
    escribir({"ventilador": {"potencia_w": 3000}})
    C.cargar(ruta)
    with open(ruta, "w", encoding="utf-8") as f:
        f.write("{ roto")
    t = time.time() + 50
    os.utime(ruta, (t, t))
    assert C.recargar_si_cambio() is True
    assert C.get("ventilador.potencia_w") == 3000

    # 3) recarga en caliente: cambia el mtime → se relee; sin cambios → no
    escribir({"ventilador": {"potencia_w": 4000}, "temporizador": {"desde": "20:00", "hasta": "04:00"}})
    assert C.recargar_si_cambio() is True
    assert C.recargar_si_cambio() is False
    assert C.get("ventilador.potencia_w") == 4000
    assert C.horas_timer() == [20, 21, 22, 23, 0, 1, 2, 3]
    e = D.energia([{"acuerdo": "fuerte"}])            # el módulo lo toma sin reimportar
    assert e["potencia_w"] == 4000 and e["kwh"] == 4.0, e
    assert "~7,5 HP" not in e["supuesto"]             # no se inventa la equivalencia en HP
    assert "20:00-04:00" in D.ahorro([], 20.0, 69.0)["supuesto"]

    # 3b) el archivo desaparece → vuelve a los defaults
    os.remove(ruta)
    assert C.recargar_si_cambio() is True
    assert C.get() == C.DEFAULTS
finally:
    C.cargar(C.RUTA)                                   # deja cargado el ia/config.json real
    try:
        os.remove(ruta)
    except OSError:
        pass
    os.rmdir(tmp)

print("test_config: OK")

# 🆕 05/12: lo que llega al 8082. Una ronda válida del visor se guarda y sale en "ultima_ronda";
# cualquier otra cosa (una orden, basura) se ignora y no abre ningún camino al silo.
# Trabaja en un directorio temporal: no toca ia/datos ni levanta el servidor.
# Uso: python test_servidor_rondas.py
import json, tempfile
import rondas as R
import servidor_ia as S

# Si algo de lo que llega intentara hablar con el 8081, esto lo hace saltar
def _prohibido(*a, **k):
    raise AssertionError("manejar_mensaje intentó conectarse a otro servidor")
S.websockets.connect = _prohibido

d = tempfile.mkdtemp()
r = R.Rondas(d)
assert S.resumen_ronda(r) is None                                           # hoy no hubo ronda → null

# 1) la ronda del contrato (la que manda RondaOperario.cs)
contrato = {"tipo": "ronda", "ronda": 3, "hora": "2026-12-05 22:01:00", "estado": "VIGILAR", "abT": 20.0, "abHR": 71,
            "arT": 20.4, "arHR": 70, "afT": 19.8, "afHR": 72, "duty": 0, "puerta": 0, "min_ventilo": 12,
            "min_aire_secaba": 30}
assert S.manejar_mensaje(json.dumps(contrato), r) is True
s = S.resumen_ronda(r)
assert set(s) == {"hora", "estado", "abT", "abHR", "ronda", "hoy"}, s
assert s["estado"] == "VIGILAR" and s["abT"] == 20.0 and s["abHR"] == 71.0 and s["ronda"] == 3.0 and s["hoy"] == 1, s
assert len(s["hora"]) == 5 and s["hora"][2] == ":", s                        # «22:01»

# 2) sin sensor arriba ni afuera: llegan como "" y la ronda vale igual (también en bytes)
sin = dict(contrato, ronda=4, arT="", arHR="", afT="", afHR="")
assert S.manejar_mensaje(json.dumps(sin).encode("utf-8"), r) is True
assert S.resumen_ronda(r)["hoy"] == 2 and S.resumen_ronda(r)["ronda"] == 4.0

# 3) todo lo que no es una ronda válida: False, en silencio, y no se guarda nada
for basura in ["no es json", "", "null", "[1, 2]", "42",
               json.dumps({"on": 1}),                                       # una «orden» al ventilador
               json.dumps({"tipo": "orden", "duty": 100}),
               json.dumps({"tipo": "manual", "duty": 100, "estado": "ventilando"}),
               json.dumps(dict(contrato, abHR=160)),                         # fuera de rango
               json.dumps(dict(contrato, abT="")),                           # sin el grano de abajo
               json.dumps(dict(contrato, tipo="RONDA")),
               b"\xff\xfe", None, 3.5]:
    assert S.manejar_mensaje(basura, r) is False, basura
assert S.resumen_ronda(r)["hoy"] == 2

# 4) el plan que se reenvía a todos lleva la ronda nueva, sin tocar el resto
plan = json.dumps({"horas": [], "decisiones": {"riesgo": {"nivel": "verde"}}, "ultima_ronda": None})
p = json.loads(S.con_ronda(plan, r))
assert p["ultima_ronda"]["ronda"] == 4.0 and p["decisiones"] == {"riesgo": {"nivel": "verde"}}, p
assert S.con_ronda("no es json", r) == "no es json"                         # algo raro se manda como estaba
assert json.loads(S.con_ronda("{}", R.Rondas(tempfile.mkdtemp())))["ultima_ronda"] is None

# 5) un registro que se rompe no tumba el plan: ultima_ronda = null
class Roto:
    def resumen(self): raise OSError("disco")
    def anotar(self, m): raise OSError("disco")
assert S.resumen_ronda(Roto()) is None
assert S.manejar_mensaje(json.dumps(contrato), Roto()) is False

# 6) de punta a punta: atender en un puerto libre (no el 8082), un cliente manda una orden y una ronda
import asyncio
from websockets.asyncio.client import connect as _cliente   # el parche de arriba solo tapa websockets.connect (leer_vivo)
S.registro_rondas = R.Rondas(tempfile.mkdtemp())
S.ultimo = json.dumps({"horas": [], "ultima_ronda": None})

async def _punta_a_punta():
    async with S.serve(S.atender, "127.0.0.1", 0) as srv:
        puerto = list(srv.sockets)[0].getsockname()[1]
        async with _cliente(f"ws://127.0.0.1:{puerto}") as ws:
            assert json.loads(await ws.recv())["ultima_ronda"] is None    # al entrar, el plan tal cual
            await ws.send(json.dumps({"on": 1, "duty": 100}))            # una orden: silencio
            await ws.send(json.dumps(dict(contrato, ronda=7)))            # una ronda: vuelve el plan con ella
            p = json.loads(await asyncio.wait_for(ws.recv(), 5))
            assert p["ultima_ronda"]["ronda"] == 7.0 and p["ultima_ronda"]["hoy"] == 1, p
            assert json.loads(S.ultimo)["ultima_ronda"]["ronda"] == 7.0  # el que entre después también la ve

asyncio.run(_punta_a_punta())

print("test_servidor_rondas: OK")

# Arma ../maqueta-3d-v2.html y ../maqueta-3d-v3.html: el HTML fuente + Three.js r128 y OrbitControls copiados de
# docs/pitch/maqueta-3d.html (MIT). Uso: python -I armar.py  (arma las dos)
import re, pathlib
aqui = pathlib.Path(__file__).resolve().parent
vieja = (aqui / '../../pitch/maqueta-3d.html').read_text(encoding='utf-8')
libs = [m.group(0) for m in re.finditer(r'<script[^>]*>.*?</script>', vieja, re.S) if len(m.group(0)) > 20000 and 'id="app"' not in m.group(0)[:40]]
nota = '<!-- Three.js r128 y OrbitControls · Copyright 2010-2021 Three.js Authors · MIT License -->\n'
for v in ('v2', 'v3'):
    src = (aqui / f'maqueta-3d-{v}.src.html').read_text(encoding='utf-8')
    (aqui / f'../maqueta-3d-{v}.html').write_text(src.replace('<!--THREE-->', nota + '\n'.join(libs)), encoding='utf-8')
    print(v, len(libs), 'librerias')

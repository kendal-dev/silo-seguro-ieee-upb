# Compila los scripts de Assets/SiloSeguro (sin Editor/) contra las DLL del proyecto, para ver errores sin Unity.
# Uso: python -I herramientas/compilar_quest.py  → termina en «ERRORES: N». Lee la copia de trabajo de Unity
# (C:\Users\kevin\ieee-entorno\silo-quest), no quest/ del repo: después de cambiar un .cs, copiarlo al repo.
# Necesita que Unity haya compilado una vez (Library/ScriptAssemblies). No reemplaza ver la escena en el visor.
import glob, os, subprocess, sys
U = r"C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Data"
P = r"C:\Users\kevin\ieee-entorno\silo-quest"
refs = [os.path.join(U, r"NetStandard\ref\2.1.0\netstandard.dll")]
refs += [r for r in glob.glob(os.path.join(U, r"Managed\UnityEngine\UnityEngine*.dll"))]
for r in glob.glob(os.path.join(P, r"Library\ScriptAssemblies\*.dll")):
    n = os.path.basename(r)
    if "Editor" in n or n.startswith("Assembly-CSharp-Editor"): continue
    refs.append(r)
for r in glob.glob(os.path.join(P, r"Library\PackageCache\**\*.dll"), recursive=True):
    n = os.path.basename(r).lower()
    if "editor" in n or "test" in n: continue
    if any(k in n for k in ("newtonsoft", "websocket")): refs.append(r)
src = [f for f in glob.glob(os.path.join(P, r"Assets\SiloSeguro\*.cs"))]
out = os.path.join(os.environ.get("TEMP", "."), "silo_check.dll")
rsp = os.path.join(os.environ.get("TEMP", "."), "silo_check.rsp")
with open(rsp, "w", encoding="utf-8") as f:
    f.write("-target:library -nologo -nostdlib -langversion:9 -nowarn:0436,0414,0649,0169,0618 -out:\"%s\"\n" % out)
    f.write("-define:UNITY_ANDROID;UNITY_2023_1_OR_NEWER;UNITY_6000_0_OR_NEWER;ENABLE_INPUT_SYSTEM\n")
    for r in refs: f.write('-r:"%s"\n' % r)
    for s in src: f.write('"%s"\n' % s)
p = subprocess.run([os.path.join(U, r"NetCoreRuntime\dotnet.exe"), os.path.join(U, r"DotNetSdkRoslyn\csc.dll"), "@" + rsp], capture_output=True, text=True, encoding="utf-8", errors="replace")
lines = [l for l in (p.stdout + p.stderr).splitlines() if l.strip()]
err = [l for l in lines if " error " in l]
print("\n".join(err[:40]) if err else "\n".join(lines[:15]))
print("ERRORES:", len(err), "· archivos:", len(src), "· código", p.returncode)

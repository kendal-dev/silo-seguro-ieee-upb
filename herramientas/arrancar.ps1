# Arranque del sábado 05/12 (IEEE UPB 4.0) · un solo comando deja todo andando.
#   1. Busca el ESP32 por USB. Si está → puente USB en ws://localhost:8081. Si no → servidor falso en el mismo puerto.
#   2. Revisa que estén los modelos de Ollama (texto y visión, de ia\config.json) y los deja cargados 12 h:
#      la primera pregunta tarda ~2 min en frío, cargado ~1 s.
#   3. Dice la IP de la laptop (para el Quest: ws://IP:8081) y si el Quest está conectado por adb.
#   4. Abre el tablero y la agenda.
#   5. 🆕 Corre herramientas\diagnostico.py (semáforo de todas las piezas, ~15 s).
# Uso:  powershell -ExecutionPolicy Bypass -File herramientas/arrancar.ps1   [-Falso]  (fuerza el servidor falso)
param([switch]$Falso)
$ErrorActionPreference = 'Continue'
$raiz = Split-Path $PSScriptRoot -Parent
$adb  = "C:\Program Files\Unity\Hub\Editor\6000.4.6f1\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platform-tools\adb.exe"
function Ok($t)   { Write-Host "OK  $t" -ForegroundColor Green }
function Ojo($t)  { Write-Host "!!  $t" -ForegroundColor Yellow }

# 0. ¿Ya hay algo en el 8081?
if (Get-NetTCPConnection -LocalPort 8081 -State Listen -ErrorAction SilentlyContinue) {
  Ojo "El puerto 8081 ya está ocupado (otro puente o servidor falso abierto). No arranco otro."
  $ya = $true
}

# 1. ESP32: un puerto COM que NO sea Bluetooth (los COM3-6 de esta laptop son Bluetooth)
$esp = Get-CimInstance Win32_PnPEntity -ErrorAction SilentlyContinue |
  Where-Object { $_.Name -match '\((COM\d+)\)' -and $_.Name -notmatch 'Bluetooth' } |
  ForEach-Object { if ($_.Name -match '\((COM\d+)\)') { [pscustomobject]@{ Puerto = $Matches[1]; Nombre = $_.Name } } } |
  Select-Object -First 1

if (-not $ya) {
  if ($esp -and -not $Falso) {
    Ok "ESP32 en $($esp.Puerto) ($($esp.Nombre)). Arranco el puente USB."
    Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$host.UI.RawUI.WindowTitle='PUENTE USB $($esp.Puerto)'; python -I '$raiz\herramientas\puente_usb.py' $($esp.Puerto) 8081"
    # 🆕 05/12: el aire de afuera con el clima real (sin sensor de afuera, la regla no ventila sola)
    Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$host.UI.RawUI.WindowTitle='AFUERA = CLIMA'; Start-Sleep 4; python -I '$raiz\herramientas\afuera_clima.py'"
    # 🆕 05/12: VISIÓN · PERSONA DENTRO (cámara de la laptop + qwen2.5vl:3b). Solo FRENA el ventilador, nunca lo prende.
    #   Estado en ws://localhost:8083 · la primera respuesta tarda ~40 s (carga el modelo); después ~3 s por cuadro
    #   🔧 arranca en --seco: la cámara de la laptop mira a quien está sentado y frenaría el silo toda la demo.
    #   Cuando la cámara apunte al balde: Ctrl+C en esa ventana y correrlo SIN --seco (LEEME-vision)
    Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$host.UI.RawUI.WindowTitle='VISION · PERSONA'; Start-Sleep 6; python -I '$raiz\herramientas\vision_persona.py' --seco"
  } else {
    if (-not $Falso) { Ojo "No veo el ESP32 por USB. Arranco el SERVIDOR FALSO (datos inventados) en el 8081." }
    Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$host.UI.RawUI.WindowTitle='SERVIDOR FALSO'; Set-Location '$raiz\herramientas'; python -I servidor_falso.py"
  }
}

# 1b. La IA: guarda la serie (8081 → CSV) y sirve el plan de 24 h en el 8082
if (-not (Get-NetTCPConnection -LocalPort 8082 -State Listen -ErrorAction SilentlyContinue)) {
  Start-Sleep 2   # que el 8081 ya esté escuchando
  Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$host.UI.RawUI.WindowTitle='IA · REGISTRAR SERIE'; Set-Location '$raiz\ia'; python registrar.py"
  Start-Process powershell -ArgumentList '-NoExit', '-Command', "`$host.UI.RawUI.WindowTitle='IA · PLAN 8082'; Set-Location '$raiz\ia'; python servidor_ia.py"
  Ok "IA arrancada: serie en ia\datos\ y plan de 24 h en ws://localhost:8082."
} else { Ojo "El 8082 ya está ocupado: la IA ya estaba corriendo." }

# 2. Ollama: ¿están los dos modelos? Y los deja cargados en memoria 12 h (texto + visión)
#    🆕 05/12: los nombres salen de ia\config.json (ollama.modelo_texto y vision.modelo). Si falta uno, NO lo baja:
#    dice el comando para que lo corra Daniel.
$mTexto = 'qwen2.5:3b'; $mVision = 'qwen2.5vl:3b'
try {
  $cj = Get-Content -Raw -Encoding UTF8 "$raiz\ia\config.json" | ConvertFrom-Json
  if ($cj.ollama.modelo_texto) { $mTexto = $cj.ollama.modelo_texto }
  if ($cj.vision.modelo)       { $mVision = $cj.vision.modelo }
} catch { Ojo "No pude leer ia\config.json: uso $mTexto y $mVision." }
try {
  $tags = Invoke-RestMethod -TimeoutSec 5 http://localhost:11434/api/tags
  $hay  = @($tags.models | ForEach-Object { $_.name })
  Ok "Ollama responde."
  foreach ($m in @($mTexto, $mVision)) {
    if ($hay -contains $m) {
      Ok "Modelo $m instalado. Lo cargo en memoria 12 h (en segundo plano)…"
      # proceso aparte (un Start-Job moriría al cerrarse esta ventana)
      $cuerpo = '"{\"model\":\"' + $m + '\",\"prompt\":\"ok\",\"stream\":false,\"keep_alive\":\"12h\"}"'
      Start-Process -WindowStyle Hidden curl.exe -ArgumentList '-s', 'http://localhost:11434/api/generate', '-d', $cuerpo
    } else {
      Ojo "FALTA el modelo $m. Bajalo en una terminal con:  ollama pull $m"
    }
  }
} catch { Ojo "Ollama no responde: abrilo desde el menú Inicio (Ollama)." }

# 3. IP para el Quest y estado de adb
# la placa de red con puerta de enlace (así no agarra la vEthernet de WSL, que da 172.x)
$cfg = Get-NetIPConfiguration -ErrorAction SilentlyContinue | Where-Object { $_.IPv4DefaultGateway } | Select-Object -First 1
$ip  = $cfg.IPv4Address.IPAddress | Select-Object -First 1
$red = $cfg.NetProfile.Name
if ($ip) { Ok "Laptop en la red «$red» con IP $ip  →  en el Quest: ws://$($ip):8081" } else { Ojo "Sin red WiFi." }
if (Test-Path $adb) {
  $q = (& $adb devices) | Select-String '\sdevice$'
  if ($q) { Ok "Quest conectado por adb: $($q -join ', ')" } else { Ojo "Quest sin conectar. Enchufalo y corré: powershell -File C:\Users\kevin\ieee-entorno\tools\quest-wifi.ps1" }
}

# 4. Tablero y agenda
Start-Process "$raiz\tablero\tablero.html"
Start-Process "C:\Users\kevin\ieee-entorno\AGENDA-POR-BLOQUES.html"
Ok "Abrí el tablero y la agenda. En el tablero: botón Conectar (ws://localhost:8081)."

# 5. 🆕 05/12: semáforo de todo (le da 20 s a las ventanas para levantar y a Ollama para cargar)
Write-Host ""
Write-Host "Espero 20 s y corro el diagnóstico…"
Start-Sleep 20
python -I "$raiz\herramientas\diagnostico.py"

// Se conecta al silo (el servidor falso hoy, el ESP32 después) y reparte cada lectura.
// Usa la copia de NativeWebSocket que ya trae el SDK de voz de Meta (Meta.Net.NativeWebSocket).
// Instalar el paquete aparte chocaba con esa copia (mismos GUID) y no compilaba.
// Esa copia no tiene DispatchMessageQueue: los mensajes pueden llegar desde otro hilo,
// así que se guardan en una cola y se procesan en Update (hilo principal de Unity).
using System;
using System.Collections.Concurrent;
using UnityEngine;
using Meta.Net.NativeWebSocket;

[Serializable] public class Aire { public float T; public float HR; }
[Serializable] public class LecturaSilo {
    public Aire abajo; public Aire arriba; public Aire afuera;
    public float[] ds; public int duty; public int puerta; public string estado; public string modo;
    public float lim; public int sonda = -1;   // 🆕 04/12: alarma por sonda
    public int prueba;
    public string afFuente;                    // 🆕 05/12: de dónde sale «afuera»: sensor | clima | viejo | ninguno (null = no vino)
    public int compuerta;                      // 🆕 05/12: ángulo del servo de la compuerta que informa el ESP32                         // 🆕 04/12: 1 = los LEDs los manda la prueba del visor (30 s)
    public int persona;                        // 🆕 05/12: 1 = la cámara (vision_persona.py) vio a alguien dentro; si no viene, 0
    public int abOk = 1, arOk = 1;             // 🆕 05/12 15:30: 0 = ese DHT22 no leyó bien en 30 s (firmware viejo: no viene → 1)
    public string origen;                      // 🆕 05/12 21:40: null = la placa · "repeticion" / "simulado" = servidor_falso.py
    public string repHora;                     // 🆕 en una repetición, la hora en que se midió esa fila
    // Cómo decirlo en una etiqueta: null si es la placa en vivo
    public string Marca => origen == "repeticion" ? "REPETICIÓN " + (repHora != null && repHora.Length >= 5 ? repHora.Substring(0, 5) : "")
                         : origen == "simulado" ? "SIMULADO" : null;
}

public class SiloWebSocket : MonoBehaviour
{
    [Tooltip("Editor: ws://localhost:8081 · Quest: ws://IP-DE-LA-LAPTOP:8081 (servidor falso)")]
    public string url = "ws://localhost:8081";
    [Tooltip("La red propia del ESP32 (WiFi «SiloSeguro»): dirección fija. Vacío = no la intenta")]
    public string urlEsp32 = "ws://192.168.4.1:81";
    public static event Action<LecturaSilo> AlLlegar;
    public LecturaSilo ultima;
    public bool conectado;
    public string urlActual;

    WebSocket ws;
    readonly ConcurrentQueue<string> cola = new ConcurrentQueue<string>();
    volatile bool seCerro;
    float proximoIntento, inicioIntento;
    int intento;

    void Start() { Conectar(); }

    // Prueba una dirección y después la otra: la misma app sirve con el servidor falso y con el ESP32, sin recompilar.
    // 🆕 06/12 (auditoría Q1): también prueba ws://localhost:8081, que llega a la laptop por el cable USB con
    // «adb reverse tcp:8081 tcp:8081». La IP del WiFi queda grabada al compilar y, si la red de la sala cambia
    // (o hay una VPN), el visor no la ve: por USB anda igual. Orden: url · localhost · ESP32.
    string[] Candidatas()
    {
        var l = new System.Collections.Generic.List<string>();
        if (!string.IsNullOrEmpty(url)) l.Add(url);
        const string usb = "ws://localhost:8081";
        if (!l.Contains(usb)) l.Add(usb);
        if (!string.IsNullOrEmpty(urlEsp32)) l.Add(urlEsp32);
        return l.ToArray();
    }

    // El host de la laptop para los otros puertos (8082 la IA, 8083 la cámara): el que conectó, si no es el ESP32.
    public string HostLaptop()
    {
        // conectado a la WiFi propia de la placa: la laptop no está en esa red, se llega por el cable USB (adb reverse)
        if (conectado && !string.IsNullOrEmpty(urlActual) && urlActual == urlEsp32) return "localhost";
        // 06/12 08:15: sin conexión todavía, también por el cable. Antes devolvía la IP del WiFi grabada al compilar:
        // sin WiFi, la conexión a la IA quedaba colgada y el panel decía «SIN CONEXIÓN» aunque la IA andaba.
        if (!conectado) return "localhost";
        string u = (conectado && !string.IsNullOrEmpty(urlActual)) ? urlActual : url;
        try { return new Uri(u).Host; } catch (Exception) { return "localhost"; }
    }

    async void Conectar()
    {
        seCerro = false;
        var c = Candidatas();
        urlActual = c[intento++ % c.Length];
        inicioIntento = Time.time;
        var esta = new WebSocket(urlActual);
        ws = esta;
        esta.OnOpen += () => { if (esta == ws) { conectado = true; Debug.Log("Silo: conectado a " + urlActual); } };
        esta.OnClose += (c) => { if (esta == ws) { conectado = false; seCerro = true; } };
        esta.OnError += (e) => { if (esta == ws) seCerro = true; };
        esta.OnMessage += (data, offset, length) => { if (esta == ws) cola.Enqueue(System.Text.Encoding.UTF8.GetString(data, offset, length)); };
        try { await esta.Connect(); } catch (Exception e) { if (esta == ws) { Debug.LogWarning("Silo: no conecta a " + urlActual + " · " + e.Message); seCerro = true; } }
    }

    void Update()
    {
        while (cola.TryDequeue(out var json))
        {
            try { ultima = JsonUtility.FromJson<LecturaSilo>(json); AlLlegar?.Invoke(ultima); }
            catch (Exception e) { Debug.LogWarning("Silo: JSON raro " + e.Message); }
        }
        // Si una dirección no responde en 5 s (red equivocada), se abandona y se prueba la otra.
        if (!conectado && !seCerro && Time.time - inicioIntento > 5f)
        {
            var vieja = ws; ws = null; seCerro = true;
            try { _ = vieja?.Close(); } catch { }
        }
        if (seCerro && Time.time > proximoIntento)          // reconecta solo, cada 2 s, alternando direcciones
        {
            proximoIntento = Time.time + 2f;
            Conectar();
        }
    }

    // Lo llama el slider del visor (0 a 100) y el botón «automático».
    public async void Manual(float duty) { if (conectado && ws != null) await ws.SendText("{\"cmd\":\"manual\",\"duty\":" + Mathf.RoundToInt(duty) + "}"); }
    public async void Automatico() { if (conectado && ws != null) await ws.SendText("{\"cmd\":\"auto\"}"); }

    // 🆕 04/12: prueba de LEDs y buzzer desde los controles (ControlesPrueba). Devuelven false si no hay conexión.
    // El ESP32 entra en «modo prueba» 30 s: los LEDs los manda la prueba; el ventilador y la puerta siguen su regla.
    public bool Led(string color, bool on) => Mandar("{\"cmd\":\"led\",\"color\":\"" + color + "\",\"on\":" + (on ? 1 : 0) + "}");
    public bool Pitido(int ms) => Mandar("{\"cmd\":\"pitido\",\"ms\":" + Mathf.Clamp(ms, 50, 2000) + "}");
    public bool FinPrueba() => Mandar("{\"cmd\":\"fin_prueba\"}");
    // 🆕 05/12 (evento): el servo de la compuerta, 0-180°. El ESP32 entra en modo prueba 30 s.
    public bool Servo(int ang) => Mandar("{\"cmd\":\"servo\",\"ang\":" + Mathf.Clamp(ang, 0, 180) + "}");

    bool Mandar(string json)
    {
        if (!conectado || ws == null) return false;
        Enviar(ws, json);
        return true;
    }

    static async void Enviar(WebSocket destino, string json)
    {
        try { await destino.SendText(json); }
        catch (Exception e) { Debug.LogWarning("Silo: no se pudo mandar " + json + " · " + e.Message); }
    }

    async void OnApplicationQuit() { if (ws != null) { seCerro = false; await ws.Close(); } }
}

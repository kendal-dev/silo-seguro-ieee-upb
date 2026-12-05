// Panel «la IA ayuda a decidir»: lee la clave "decisiones" del 8082 (ia/servidor_ia.py) y la muestra
// al costado derecho del silo, a la altura de los ojos, girada hacia quien tiene el visor.
//   · semáforo de riesgo (esfera de color + VERDE / AMARILLO / ROJO)
//   · la recomendación, el ahorro contra un temporizador a ciegas y el por qué
//   · las últimas 3 del historial, si el servidor lo manda (puede no venir)
// La física (Magnus, en el ESP32) controla el ventilador. La IA solo aconseja: este panel no manda nada.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity. Hecho en el evento (sáb 05/12).
using System;
using System.Collections.Concurrent;
using System.Text;
using UnityEngine;
using Meta.Net.NativeWebSocket;

[Serializable] public class RiesgoIA { public string nivel; public string motivo; }
[Serializable] public class AhorroIA { public float horas_ahorradas = -1f; public float kwh_ahorrados = -1f; }
[Serializable] public class HistIA { public string hora; public string estado; public string motivo; }
[Serializable] public class DecisionesIA
{
    public RiesgoIA riesgo; public string recomendacion; public AhorroIA ahorro; public string por_que;
    public string error; public HistIA[] historial;
}
[Serializable] public class DecisionesIASinHist
{
    public RiesgoIA riesgo; public string recomendacion; public AhorroIA ahorro; public string por_que; public string error;
}
[Serializable] public class MensajeDecisiones { public DecisionesIA decisiones; }
[Serializable] public class MensajeDecisionesSinHist { public DecisionesIASinHist decisiones; }
// 🆕 05/12: lo que manda herramientas/vision_persona.py por el 8083. La foto viene pero no se lee (no está el campo).
// «activa» NO quiere decir «cámara prendida»: es si el script tiene al silo frenado (LEEME-vision). No se usa acá.
[Serializable] public class MensajeCamara { public bool persona; public string crudo; public string hora; }

public class PanelDecisiones : MonoBehaviour
{
    [Tooltip("Vacío = usa la misma máquina que SiloWebSocket, puerto 8082")]
    public string url = "";
    [Tooltip("Metros a la derecha del centro del silo")]
    public float aLaDerecha = 0.55f;
    [Tooltip("Metros por debajo de los ojos")]
    public float bajoLosOjos = 0.02f;
    public float tamanoLetra = 0.003f;
    [Tooltip("Sin mensajes durante esto (s), se muestra «sin conexión»")]
    public float sinDatosTras = 30f;
    public int anchoLinea = 38;

    const string Pie = "La física controla el ventilador. La IA solo aconseja.";
    static readonly Color Verde = new Color(0.27f, 0.88f, 0.56f), Oro = new Color(1f, 0.79f, 0.30f),
                          Rojo = new Color(1f, 0.35f, 0.42f), Gris = new Color(0.55f, 0.55f, 0.6f);
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");

    readonly ConcurrentQueue<string> cola = new ConcurrentQueue<string>();
    WebSocket ws; float reintento; volatile bool abierto;
    float ultimoMensaje = -999f; bool hayDatos;

    // 🆕 05/12: línea «Cámara: nadie / PERSONA» (vision_persona.py, puerto 8083). Solo informa: no manda nada.
    [Tooltip("Vacío = usa la misma máquina que SiloWebSocket, puerto 8083")]
    public string urlCamara = "";
    readonly ConcurrentQueue<string> colaCam = new ConcurrentQueue<string>();
    WebSocket wsCam; float reintentoCam; volatile bool abiertoCam;
    float ultimoCam = -999f; int estadoCam = -2;   // -2 sin conexión · -1 la IA no respondió · 0 nadie · 1 persona
    TextMesh camara;

    Transform raiz; TextMesh titulo, cuerpo, pie; Renderer luz; Renderer fondo;
    MaterialPropertyBlock mpb; RayosX rayos;

    // Arranca solo, sin tocar la escena. Si la escena ya lo trae (ArmarSilo), no se duplica.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<PanelDecisiones>() != null) return;
        new GameObject("Panel decisiones IA").AddComponent<PanelDecisiones>();
    }

    void Start()
    {
        mpb = new MaterialPropertyBlock();
        rayos = FindAnyObjectByType<RayosX>();
        raiz = new GameObject("Panel decisiones (visual)").transform;
        raiz.SetParent(transform, false);

        // fondo oscuro: copia del material de los botones de la mano (ya está en el APK); si no hay, sin fondo
        var botones = FindAnyObjectByType<BotonesMano>();
        if (botones != null && botones.materialBase != null)
        {
            var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Destroy(q.GetComponent<Collider>());
            q.name = "Fondo"; q.transform.SetParent(raiz, false);
            q.transform.localPosition = new Vector3(0f, -0.05f, 0.006f);   // detrás del texto (el panel mira lejos de la cámara)
            q.transform.localScale = new Vector3(0.42f, 0.36f, 1f);
            fondo = q.GetComponent<Renderer>();
            fondo.material = new Material(botones.materialBase);
            fondo.material.SetColor(ColorId, new Color(0.04f, 0.07f, 0.08f, 1f));
        }

        // semáforo: esfera con el material transparente de los rayos X (ya está en el APK)
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.name = "Semaforo"; s.transform.SetParent(raiz, false);
        s.transform.localPosition = new Vector3(-0.16f, 0.095f, 0f);
        s.transform.localScale = Vector3.one * 0.035f;
        luz = s.GetComponent<Renderer>();
        if (rayos != null && rayos.materialCapa != null) luz.sharedMaterial = rayos.materialCapa;

        titulo = Texto("Titulo", new Vector3(-0.13f, 0.11f, 0f), tamanoLetra * 1.5f);
        cuerpo = Texto("Cuerpo", new Vector3(-0.185f, 0.065f, 0f), tamanoLetra);
        pie = Texto("Pie", new Vector3(-0.185f, -0.205f, 0f), tamanoLetra * 0.85f);
        pie.text = Partir(Pie, anchoLinea + 6); pie.color = new Color(0.75f, 0.8f, 0.85f);

        camara = Texto("Camara", new Vector3(-0.185f, 0.175f, 0f), tamanoLetra * 1.2f);
        MostrarCamara(-2);

        SinConexion();
        Conectar();
        ConectarCamara();
    }

    TextMesh Texto(string nombre, Vector3 pos, float tam)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(raiz, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMesh>();
        // sin fuente asignada, un TextMesh creado por código no se ve
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.font = fuente; go.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        t.characterSize = tam; t.fontSize = 64;
        t.anchor = TextAnchor.UpperLeft; t.alignment = TextAlignment.Left;
        t.color = Color.white;
        return t;
    }

    // ───────────── conexión (igual que PlanCielo: cola + reintento cada 5 s) ─────────────

    string Url()
    {
        if (!string.IsNullOrEmpty(url)) return url;
        var s = FindAnyObjectByType<SiloWebSocket>();
        try { if (s) return "ws://" + new Uri(s.url).Host + ":8082"; } catch (Exception) { }
        return "ws://localhost:8082";
    }

    async void Conectar()
    {
        var esta = new WebSocket(Url()); ws = esta;
        esta.OnOpen += () => { if (esta == ws) abierto = true; };
        esta.OnMessage += (data, off, len) => { if (esta == ws) cola.Enqueue(Encoding.UTF8.GetString(data, off, len)); };
        esta.OnClose += (c) => { if (esta == ws) { abierto = false; reintento = Time.time + 5f; } };
        esta.OnError += (e) => { if (esta == ws) { abierto = false; reintento = Time.time + 5f; } };
        try { await esta.Connect(); } catch (Exception) { if (esta == ws) { abierto = false; reintento = Time.time + 5f; } }
    }

    string UrlCamara()
    {
        if (!string.IsNullOrEmpty(urlCamara)) return urlCamara;
        var s = FindAnyObjectByType<SiloWebSocket>();
        try { if (s) return "ws://" + new Uri(s.url).Host + ":8083"; } catch (Exception) { }
        return "ws://localhost:8083";
    }

    async void ConectarCamara()
    {
        var esta = new WebSocket(UrlCamara()); wsCam = esta;
        esta.OnOpen += () => { if (esta == wsCam) abiertoCam = true; };
        esta.OnMessage += (data, off, len) => { if (esta == wsCam) colaCam.Enqueue(Encoding.UTF8.GetString(data, off, len)); };
        esta.OnClose += (c) => { if (esta == wsCam) { abiertoCam = false; reintentoCam = Time.time + 5f; } };
        esta.OnError += (e) => { if (esta == wsCam) { abiertoCam = false; reintentoCam = Time.time + 5f; } };
        try { await esta.Connect(); } catch (Exception) { if (esta == wsCam) { abiertoCam = false; reintentoCam = Time.time + 5f; } }
    }

    void LeerCamara(string json)
    {
        MensajeCamara m = null;
        try { m = JsonUtility.FromJson<MensajeCamara>(json); }
        catch (Exception e) { Debug.LogWarning("Cámara: JSON raro " + e.Message); }
        if (m == null) return;
        ultimoCam = Time.time;
        MostrarCamara(m.crudo == "ERROR" ? -1 : m.persona ? 1 : 0);
    }

    void MostrarCamara(int e)
    {
        if (camara == null || e == estadoCam) return;
        estadoCam = e;
        camara.text = e == 1 ? "Cámara: PERSONA" : e == 0 ? "Cámara: nadie" : e == -1 ? "Cámara: la IA no respondió" : "Cámara: sin conexión";
        camara.color = e == 1 ? Rojo : e == 0 ? Verde : Gris;
    }

    void Update()
    {
        while (colaCam.TryDequeue(out var jc)) LeerCamara(jc);
        if (reintentoCam > 0f && Time.time > reintentoCam) { reintentoCam = 0f; ConectarCamara(); }
        // el servidor manda cada ~3 s: 15 s sin nada = sin conexión (no se muestra un dato viejo)
        if (estadoCam != -2 && (!abiertoCam || Time.time - ultimoCam > 15f)) MostrarCamara(-2);

        // Esta copia de NativeWebSocket no tiene DispatchMessageQueue: los mensajes llegan a la cola y se leen acá.
        while (cola.TryDequeue(out var json)) Leer(json);
        if (reintento > 0f && Time.time > reintento) { reintento = 0f; Conectar(); }
        if (hayDatos && (!abierto || Time.time - ultimoMensaje > sinDatosTras)) { hayDatos = false; SinConexion(); }
    }

    void Leer(string json)
    {
        DecisionesIA d = null;
        try { d = JsonUtility.FromJson<MensajeDecisiones>(json)?.decisiones; }
        catch (Exception)
        {
            // el historial vino con otra forma: se lee lo demás igual
            try
            {
                var s = JsonUtility.FromJson<MensajeDecisionesSinHist>(json)?.decisiones;
                if (s != null) d = new DecisionesIA { riesgo = s.riesgo, recomendacion = s.recomendacion, ahorro = s.ahorro, por_que = s.por_que, error = s.error };
            }
            catch (Exception e) { Debug.LogWarning("Decisiones IA: JSON raro " + e.Message); }
        }
        if (d == null || (d.riesgo == null && string.IsNullOrEmpty(d.recomendacion) && string.IsNullOrEmpty(d.error))) return;
        ultimoMensaje = Time.time; hayDatos = true;
        Mostrar(d);
    }

    // ───────────── lo que se ve ─────────────

    void Mostrar(DecisionesIA d)
    {
        if (!string.IsNullOrEmpty(d.error) && d.riesgo == null)
        {
            Luz(Gris, 0.6f); titulo.text = "IA: sin decisión"; titulo.color = Gris;
            cuerpo.text = Partir("El servidor de la IA tuvo un error. El ventilador sigue su regla.", anchoLinea); cuerpo.color = Gris;
            return;
        }
        string nivel = d.riesgo != null && d.riesgo.nivel != null ? d.riesgo.nivel.ToLowerInvariant() : "";
        Color c = nivel == "rojo" ? Rojo : nivel == "amarillo" ? Oro : nivel == "verde" ? Verde : Gris;
        Luz(c, 0.9f);
        titulo.text = "Riesgo: " + (nivel == "" ? "?" : nivel.ToUpperInvariant());
        titulo.color = c;

        var sb = new StringBuilder();
        if (d.riesgo != null && !string.IsNullOrEmpty(d.riesgo.motivo)) sb.Append(Partir(d.riesgo.motivo, anchoLinea)).Append("\n\n");
        if (!string.IsNullOrEmpty(d.recomendacion)) sb.Append(Partir("» " + d.recomendacion, anchoLinea)).Append("\n\n");
        if (d.ahorro != null && d.ahorro.horas_ahorradas >= 0f && d.ahorro.kwh_ahorrados >= 0f)
            sb.Append("Ahorro: ").Append(d.ahorro.horas_ahorradas.ToString("0.#")).Append(" h · ")
              .Append(d.ahorro.kwh_ahorrados.ToString("0.#")).Append(" kWh\n(cálculo con pronóstico)\n\n");
        else sb.Append("Ahorro: sin dato\n\n");
        if (!string.IsNullOrEmpty(d.por_que)) sb.Append(Partir("Por qué: " + d.por_que, anchoLinea));
        if (d.historial != null && d.historial.Length > 0)
        {
            sb.Append("\n\nÚltimas:");
            // el servidor manda el más nuevo primero (ia/decisiones.py Historial.ultimos): los 3 primeros
            for (int i = 0; i < Mathf.Min(3, d.historial.Length); i++)
            {
                var h = d.historial[i]; if (h == null) continue;
                sb.Append('\n').Append(Partir("· " + h.hora + " " + h.estado + (string.IsNullOrEmpty(h.motivo) ? "" : ": " + h.motivo), anchoLinea));
            }
        }
        cuerpo.text = sb.ToString(); cuerpo.color = Color.white;
        AjustarFondo();
    }

    void SinConexion()
    {
        if (titulo == null) return;
        Luz(Gris, 0.3f);
        titulo.text = "IA: sin conexión"; titulo.color = Gris;
        cuerpo.text = Partir("El ventilador sigue su regla en la placa.", anchoLinea); cuerpo.color = Gris;
        AjustarFondo();
    }

    void Luz(Color c, float alfa) { c.a = alfa; mpb.SetColor(ColorId, c); luz.SetPropertyBlock(mpb); }

    // El fondo crece hacia abajo según cuántas líneas tenga el cuerpo; el pie va debajo.
    void AjustarFondo()
    {
        int lineas = 1; foreach (char ch in cuerpo.text) if (ch == '\n') lineas++;
        float altoLinea = tamanoLetra * 64f * 0.1f * 1.1f;            // aprox. de TextMesh: characterSize · fontSize / 10
        float yFinCuerpo = 0.065f - lineas * altoLinea;
        pie.transform.localPosition = new Vector3(-0.185f, yFinCuerpo - 0.015f, 0f);
        if (fondo == null) return;
        float arriba = 0.20f, abajo = yFinCuerpo - 0.015f - 2.5f * altoLinea;
        fondo.transform.localPosition = new Vector3(0.01f, (arriba + abajo) * 0.5f, 0.006f);
        fondo.transform.localScale = new Vector3(0.42f, arriba - abajo, 1f);
    }

    // Parte el texto a mano en líneas de ~n caracteres, por palabras.
    static string Partir(string s, int n)
    {
        if (string.IsNullOrEmpty(s)) return "";
        var sb = new StringBuilder(); int col = 0;
        foreach (var palabra in s.Split(' '))
        {
            if (palabra.Length == 0) continue;
            if (col > 0 && col + 1 + palabra.Length > n) { sb.Append('\n'); col = 0; }
            else if (col > 0) { sb.Append(' '); col++; }
            sb.Append(palabra); col += palabra.Length;
        }
        return sb.ToString();
    }

    // ───────────── dónde va: a la derecha del silo, a la altura de los ojos, mirando a la cámara ─────────────

    void LateUpdate()
    {
        var cam = Camera.main;
        if (rayos == null) rayos = FindAnyObjectByType<RayosX>();
        Vector3 baseSilo = rayos != null ? rayos.transform.position : new Vector3(0f, 0.8f, 0.6f);
        Vector3 ojos = cam != null ? cam.transform.position : new Vector3(0f, 1.5f, 0f);

        // «derecha» vista desde quien mira el silo (no la del objeto: el ancla puede estar girada)
        Vector3 haciaSilo = baseSilo - ojos; haciaSilo.y = 0f;
        if (haciaSilo.sqrMagnitude < 1e-4f) haciaSilo = Vector3.forward;
        Vector3 derecha = Vector3.Cross(Vector3.up, haciaSilo.normalized);
        float altoSilo = rayos != null ? rayos.alto : 0.30f;
        float y = Mathf.Max(ojos.y - bajoLosOjos, baseSilo.y + altoSilo * 0.6f);
        Vector3 objetivo = baseSilo + derecha * aLaDerecha; objetivo.y = y;
        transform.position = Vector3.Lerp(transform.position, objetivo, transform.position == Vector3.zero ? 1f : Time.deltaTime * 3f);

        Vector3 mirar = transform.position - ojos; mirar.y = 0f;          // solo gira en horizontal: más estable
        if (mirar.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(mirar, Vector3.up);
    }

    void OnDestroy()
    {
        if (ws != null) { var w = ws; ws = null; _ = w.Close(); }
        if (wsCam != null) { var w = wsCam; wsCam = null; _ = w.Close(); }
    }
}

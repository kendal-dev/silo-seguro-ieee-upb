// Panel «la IA ayuda a decidir»: lee la clave "decisiones" del 8082 (ia/servidor_ia.py) y la muestra
// al costado derecho del silo, a la altura de los ojos, girada hacia quien tiene el visor.
//   🆕 05/12 (noche): ya NO sigue la cabeza. Se ubica una vez al arrancar (y otra vez si el silo se mueve —calibrar
//   el gemelo— mientras nadie lo movió) y queda fijo en el mundo; se mueve con la barra de abajo (AgarrarPanel).
//   🆕 05/12 (interfaz): de arriba abajo — semáforo + VERDE / AMARILLO / ROJO · qué hacer · ahorro · por qué ·
//   cámara · últimas · pie, con placa oscura y borde del color del riesgo (EstiloSilo). Antes:
//   · semáforo de riesgo (esfera de color + VERDE / AMARILLO / ROJO)
//   · la recomendación, el ahorro contra un temporizador a ciegas y el por qué
//   · las últimas 3 del historial, si el servidor lo manda (puede no venir)
// La física (Magnus, en el ESP32) controla el ventilador. La IA solo aconseja: este panel no manda nada.
//   🆕 05/12: salvo la ronda del operario (EnviarRonda), que es un DATO para la laptop, nunca una orden.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity. Hecho en el evento (sáb 05/12).
using System;
using System.Collections.Concurrent;
using System.Globalization;
using System.Text;
using UnityEngine;
using Meta.Net.NativeWebSocket;

[Serializable] public class RiesgoIA { public string nivel; public string motivo; }
[Serializable] public class AhorroIA { public float horas_ahorradas = -1f; public float kwh_ahorrados = -1f; }
[Serializable] public class HistIA { public string hora; public string estado; public string motivo; }
// 🆕 05/12 21:00: el punto caliente (con la pausa por puerta) y «anoche» (null si la noche no está completa)
[Serializable] public class PuntoCalienteIA { public bool alerta; public bool pausado_por_puerta; public string accion; public string donde; }
[Serializable] public class AnocheIA { public float horas_regla = -1f; public float horas_temporizador = -1f; public float horas_ahorradas = -1f; public float kwh_ahorrados = -1f; public string noche; }
[Serializable] public class MensajeAnoche { public AnocheIA anoche; public string anoche_motivo; }
[Serializable] public class DecisionesIA
{
    public RiesgoIA riesgo; public string recomendacion; public AhorroIA ahorro; public string por_que;
    public string error; public HistIA[] historial; public PuntoCalienteIA punto_caliente;
}
[Serializable] public class DecisionesIASinHist
{
    public RiesgoIA riesgo; public string recomendacion; public AhorroIA ahorro; public string por_que; public string error;
    public PuntoCalienteIA punto_caliente;
}
[Serializable] public class MensajeDecisiones { public DecisionesIA decisiones; }
[Serializable] public class MensajeDecisionesSinHist { public DecisionesIASinHist decisiones; }
// 🆕 05/12: lo que manda herramientas/vision_persona.py por el 8083. La foto viene pero no se lee (no está el campo).
// «activa» NO quiere decir «cámara prendida»: es si el script tiene al silo frenado (LEEME-vision). No se usa acá.
[Serializable] public class MensajeCamara { public bool persona; public string crudo; public string hora; }
// 🆕 05/12: «ultima_ronda» de la raíz del 8082 (ia/rondas.py Rondas.resumen). OJO: «hora» es la hora en que la
// LAPTOP la recibió («22:01», su reloj), no la del visor · «ronda» = el número que mandó el visor · «hoy» = cuántas
// van hoy. Si viene null (o no viene), JsonUtility igual arma el objeto: hoy < 1 = no hay ronda.
[Serializable] public class UltimaRondaIA { public string hora; public string estado; public float abT = -999f; public float abHR = -999f; public float ronda = -1f; public int hoy = -1; }
[Serializable] public class MensajeRonda { public UltimaRondaIA ultima_ronda; }

public class PanelDecisiones : MonoBehaviour
{
    // 🆕 05/12 21:00: lo último que dijo la IA, para la consola (PanelControl). Null / viejo = no mostrar nada.
    public static DecisionesIA Ultima { get; private set; }
    public static AnocheIA Anoche { get; private set; }
    public static float UltimaHora { get; private set; } = -999f;
    public static bool Fresca => Ultima != null && Time.time - UltimaHora < 30f;

    // 🆕 05/12: la ronda del operario (RondaOperario) viaja a la laptop por este mismo 8082. Es un DATO, no una
    // orden: la IA la guarda (ia/rondas.py) y no cambia nada del silo. False = no hay conexión abierta con la IA.
    // 🆕 05/12: True = SALIÓ con la conexión abierta, no que la laptop la guardó. La confirmación es UltimaRonda:
    // la IA, cuando guarda una ronda válida, manda a todos el plan con «ultima_ronda» nueva (lo inválido lo ignora).
    static PanelDecisiones instancia;
    public static UltimaRondaIA UltimaRonda { get; private set; }
    // 🆕 05/12: qué ronda tiene la laptop (hora de la laptop · número · cuántas hoy). Cambia con cada ronda guardada:
    // RondaOperario la anota antes de mandar, para no tomar como confirmación la que la laptop ya tenía.
    public static string ClaveRonda { get; private set; } = "";
    public static bool EnviarRonda(string json)
    {
        var p = instancia;
        if (p == null || p.ws == null || !p.abierto || string.IsNullOrEmpty(json)) return false;
        Enviar(p.ws, json);
        return true;
    }

    // SendText es async: se llama sin bloquear y el error se atrapa acá (si no, se pierde en silencio)
    static async void Enviar(WebSocket destino, string json)
    {
        try { await destino.SendText(json); }
        catch (Exception e) { Debug.LogWarning("Decisiones IA: no se pudo mandar la ronda · " + e.Message); }
    }

    [Tooltip("Vacío = usa la misma máquina que SiloWebSocket, puerto 8082")]
    public string url = "";
    [Tooltip("Metros a la derecha del centro del silo")]
    public float aLaDerecha = 0.55f;
    [Tooltip("Metros por debajo de los ojos")]
    public float bajoLosOjos = 0.02f;
    [Tooltip("Ancho del panel, en metros")]
    public float ancho = 0.44f;
    [Tooltip("Sin mensajes durante esto (s), se muestra «sin conexión»")]
    public float sinDatosTras = 30f;

    const string Pie = "La IA solo aconseja: puede frenar, nunca prender.";   // 06/12 09:20: más corto
    // 🆕 05/12 (interfaz): la paleta y los tamaños salen de EstiloSilo (los mismos que el tablero)
    static readonly Color Verde = EstiloSilo.Verde, Oro = EstiloSilo.Ambar, Rojo = EstiloSilo.Rojo, Gris = EstiloSilo.Gris;
    static readonly int ColorId = Shader.PropertyToID("_BaseColor"), ColorIdSprite = Shader.PropertyToID("_Color");

    readonly ConcurrentQueue<string> cola = new ConcurrentQueue<string>();
    WebSocket ws; float reintento; volatile bool abierto;
    float ultimoMensaje = -999f; bool hayDatos;

    // 🆕 05/12: línea «Cámara: nadie / PERSONA» (vision_persona.py, puerto 8083). Solo informa: no manda nada.
    [Tooltip("Vacío = usa la misma máquina que SiloWebSocket, puerto 8083")]
    public string urlCamara = "";
    readonly ConcurrentQueue<string> colaCam = new ConcurrentQueue<string>();
    WebSocket wsCam; float reintentoCam; volatile bool abiertoCam;
    float ultimoCam = -999f; int estadoCam = -3;   // 🔧 -3 = todavía nada: así el primer MostrarCamara(-2) escribe «sin conexión»
      // -2 sin conexión · -1 la IA no respondió · 0 nadie · 1 persona
    TextMesh camara;

    // 🆕 05/12 (interfaz): jerarquía de arriba abajo — semáforo + palabra · qué hacer · ahorro · por qué · cámara · últimas · pie
    Transform raiz; TextMesh titulo, que, ahorro, porque, ultimas, pie; Renderer luz; Renderer fondo, borde, raya;
    MaterialPropertyBlock mpb, mpbFondo, mpbBorde, mpbRaya; RayosX rayos;
    // 🆕 05/12 (noche): la barra para moverlo, y dónde estaba el silo cuando se ubicó (si se mueve, se reubica)
    AgarrarPanel agarre; Vector3 siloAlUbicar; float altoAlUbicar = -1f;
    string sQue = "", sAhorro = "", sPorque = "", sUltimas = "", sCamara = "";
    float X0 => -ancho * 0.5f;
    const float Arriba = 0.20f, Margen = 0.018f, Hueco = 0.012f;

    // Arranca solo, sin tocar la escena. Si la escena ya lo trae (ArmarSilo), no se duplica.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<PanelDecisiones>() != null) return;
        new GameObject("Panel decisiones IA").AddComponent<PanelDecisiones>();
    }

    void Start()
    {
        instancia = this;   // 🆕 05/12: para EnviarRonda
        mpb = new MaterialPropertyBlock(); mpbFondo = new MaterialPropertyBlock();
        mpbBorde = new MaterialPropertyBlock(); mpbRaya = new MaterialPropertyBlock();
        rayos = FindAnyObjectByType<RayosX>();
        raiz = new GameObject("Panel decisiones (visual)").transform;
        raiz.SetParent(transform, false);

        // placa: borde del color del riesgo y fondo oscuro semitransparente, con material creado por código
        // (EstiloSilo). Detrás del texto: +Z (el panel mira lejos de la cámara). Si no hay shader, sin placa.
        borde = EstiloSilo.Quad(raiz, "Borde", 0.009f, Gris, mpbBorde, EstiloSilo.OrdenBorde);
        fondo = EstiloSilo.Quad(raiz, "Fondo", 0.006f, EstiloSilo.Placa, mpbFondo, EstiloSilo.OrdenFondo);
        raya = EstiloSilo.Quad(raiz, "Separador", 0.003f, new Color(Gris.r, Gris.g, Gris.b, 0.45f), mpbRaya, EstiloSilo.OrdenRaya);

        // semáforo: esfera con el material transparente de los rayos X (ya está en el APK); si no, el de las placas
        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.name = "Semaforo"; s.transform.SetParent(raiz, false);
        s.transform.localScale = Vector3.one * 0.05f;
        luz = s.GetComponent<Renderer>();
        luz.sortingOrder = EstiloSilo.OrdenTexto;   // 🔧 si no, el fondo (transparente) la tapaba
        if (rayos != null && rayos.materialCapa != null) luz.sharedMaterial = rayos.materialCapa;
        else if (EstiloSilo.MaterialPlaca != null) luz.sharedMaterial = EstiloSilo.MaterialPlaca;

        titulo  = Texto("Titulo",  EstiloSilo.AltoTitulo);
        que     = Texto("Que hacer", EstiloSilo.AltoValor);
        ahorro  = Texto("Ahorro",  EstiloSilo.AltoValor);
        porque  = Texto("Por que", EstiloSilo.AltoDetalle);
        camara  = Texto("Camara",  EstiloSilo.AltoDetalle);
        ultimas = Texto("Ultimas", EstiloSilo.AltoMinimo);
        pie     = Texto("Pie",     EstiloSilo.AltoMinimo);
        pie.text = Partir(Pie, Chars(EstiloSilo.AltoMinimo)); pie.color = Gris;
        ultimas.color = EstiloSilo.Gris;
        agarre = AgarrarPanel.Agregar(gameObject, AnchoPlaca, 0f);   // 🆕 05/12 (noche): Acomodar le pasa el borde

        MostrarCamara(-2);
        SinConexion();
        Conectar();
        ConectarCamara();
    }

    TextMesh Texto(string nombre, float alto)
    {
        var t = EstiloSilo.Texto(raiz, nombre, Vector3.zero, alto, TextAnchor.UpperLeft, TextAlignment.Left);
        t.color = EstiloSilo.Tinta;
        return t;
    }

    // Cuántas letras entran por línea a ese alto (LegacyRuntime: ~0,5 del alto por letra, promedio).
    int Chars(float alto) => Mathf.Max(12, Mathf.FloorToInt((ancho - 0.01f) / (0.5f * alto)));

    // ───────────── conexión (igual que PlanCielo: cola + reintento cada 5 s) ─────────────

    string Url()
    {
        if (!string.IsNullOrEmpty(url)) return url;
        var s = FindAnyObjectByType<SiloWebSocket>();
        try { if (s) return "ws://" + s.HostLaptop() + ":8082"; } catch (Exception) { }
        return "ws://localhost:8082";
    }

    float inicioIA; string pendienteIA;
    async void Conectar()
    {
        inicioIA = Time.time;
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
        try { if (s) return "ws://" + s.HostLaptop() + ":8083"; } catch (Exception) { }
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
        // 🔧 06/12 05:40: sin cámara (8083 apagada a propósito: no está validada) la línea NO aparece. Decía «Cámara: sin
        //    conexión» y en el visor se leía como una falla del sistema. Si la cámara se prende, vuelve sola.
        sCamara = e == 1 ? "Cámara: PERSONA" : e == 0 ? "Cámara: nadie" : e == -1 ? "Cámara: la IA no respondió" : "";
        camara.text = sCamara;
        camara.color = e == 1 ? Rojo : e == 0 ? Verde : Gris;
        Acomodar();
    }

    void Update()
    {
        while (colaCam.TryDequeue(out var jc)) LeerCamara(jc);
        if (reintentoCam > 0f && Time.time > reintentoCam) { reintentoCam = 0f; ConectarCamara(); }
        // el servidor manda cada ~3 s: 15 s sin nada = sin conexión (no se muestra un dato viejo)
        if (estadoCam != -2 && (!abiertoCam || Time.time - ultimoCam > 15f)) MostrarCamara(-2);

        // Esta copia de NativeWebSocket no tiene DispatchMessageQueue: los mensajes llegan a la cola y se leen acá.
        while (cola.TryDequeue(out var trozo)) { var json = JuntarJson.Juntar(ref pendienteIA, trozo); if (json != null) Leer(json); }
        if (reintento > 0f && Time.time > reintento) { reintento = 0f; Conectar(); }
        // 06/12 08:15: si en 8 s no abrió (conexión colgada), se suelta y se prueba de nuevo con la dirección de ahora
        if (!abierto && reintento == 0f && Time.time - inicioIA > 8f) { var w = ws; ws = null; try { if (w != null) _ = w.Close(); } catch (Exception) { } Conectar(); }
        if (hayDatos && (!abierto || Time.time - ultimoMensaje > sinDatosTras)) { hayDatos = false; SinConexion(); }
    }

    // 🆕 05/12: «ultima_ronda» (la confirmación de la ronda del visor). Corre en Update, en el hilo principal. Va antes
    // que las decisiones: un plan con error igual la trae. JSON raro = no se toca nada (la ronda queda en ámbar).
    void LeerRonda(string json)
    {
        try
        {
            var u = JsonUtility.FromJson<MensajeRonda>(json)?.ultima_ronda;
            if (u == null || u.hoy < 1 || string.IsNullOrEmpty(u.hora)) { UltimaRonda = null; ClaveRonda = ""; return; }
            UltimaRonda = u;
            ClaveRonda = u.hora + "|" + u.ronda.ToString("0.#", CultureInfo.InvariantCulture) + "|" + u.hoy + "|" + u.estado;
        }
        catch (Exception) { }
    }

    void Leer(string json)
    {
        LeerRonda(json);   // 🆕 05/12
        DecisionesIA d = null;
        try { d = JsonUtility.FromJson<MensajeDecisiones>(json)?.decisiones; }
        catch (Exception)
        {
            // el historial vino con otra forma: se lee lo demás igual
            try
            {
                var s = JsonUtility.FromJson<MensajeDecisionesSinHist>(json)?.decisiones;
                if (s != null) d = new DecisionesIA { riesgo = s.riesgo, recomendacion = s.recomendacion, ahorro = s.ahorro, por_que = s.por_que, error = s.error, punto_caliente = s.punto_caliente };
            }
            catch (Exception e) { Debug.LogWarning("Decisiones IA: JSON raro " + e.Message); }
        }
        if (d == null || (d.riesgo == null && string.IsNullOrEmpty(d.recomendacion) && string.IsNullOrEmpty(d.error))) return;
        ultimoMensaje = Time.time; hayDatos = true;
        Ultima = d; UltimaHora = Time.time;
        try
        {
            var an = JsonUtility.FromJson<MensajeAnoche>(json);
            Anoche = an != null && an.anoche != null && an.anoche.horas_temporizador >= 0f ? an.anoche : null;
        }
        catch (Exception) { Anoche = null; }
        Mostrar(d);
    }

    // ───────────── lo que se ve ─────────────

    void Mostrar(DecisionesIA d)
    {
        if (!string.IsNullOrEmpty(d.error) && d.riesgo == null)
        {
            Semaforo(Gris, 0.6f, "SIN DECISIÓN");
            sQue = Partir("La IA tuvo un error. La placa sigue sola.", Chars(EstiloSilo.AltoValor));
            sAhorro = ""; sPorque = ""; sUltimas = "";
            que.color = Gris;
            Poner();
            return;
        }
        string nivel = d.riesgo != null && d.riesgo.nivel != null ? d.riesgo.nivel.ToLowerInvariant() : "";
        Color c = nivel == "rojo" ? Rojo : nivel == "amarillo" ? Oro : nivel == "verde" ? Verde : Gris;
        Semaforo(c, 0.95f, nivel == "" ? "SIN DATO" : nivel.ToUpperInvariant());

        // 1) qué hacer, en una frase y grande
        int chico = EstiloSilo.Tamano(EstiloSilo.AltoDetalle, EstiloSilo.AltoValor);
        var sb = new StringBuilder();
        if (!string.IsNullOrEmpty(d.recomendacion)) sb.Append(Partir(d.recomendacion, Chars(EstiloSilo.AltoValor)));
        // 🆕 05/12: el punto caliente, con DÓNDE lo ve la IA (la recomendación dice siempre «abajo»), y la pausa
        // por puerta en tenue. Líneas chicas dentro del mismo bloque: Bloque() las cuenta como líneas de AltoValor
        // (se sobra alto, nunca se pisa el bloque de abajo).
        var pc = d.punto_caliente;
        if (pc != null && pc.alerta && !string.IsNullOrEmpty(pc.donde))
            LineasChicas(sb, "Punto caliente " + Lugar(pc.donde), chico, EstiloSilo.HexRojo);
        if (pc != null && pc.pausado_por_puerta)
            LineasChicas(sb, "Aviso de calor en pausa: la puerta está abierta", chico, EstiloSilo.HexGris);
        sQue = sb.ToString();
        que.color = EstiloSilo.Tinta;

        // 2) ahorro (solo si vinieron los dos números; si no, se dice que no hay dato)
        sb.Length = 0;
        sb.Append("<size=").Append(chico).Append("><color=").Append(EstiloSilo.HexGris).Append(">Ahorro  </color></size>");
        // 🔧 05/12: los números con coma decimal, como el resto del visor (antes salían con la cultura del equipo)
        if (d.ahorro != null && d.ahorro.horas_ahorradas >= 0f && d.ahorro.kwh_ahorrados >= 0f)
            // 06/12 09:20: solo las horas (los kWh son de un ventilador supuesto) y «pronóstico» en la misma línea
            sb.Append(F(d.ahorro.horas_ahorradas, "0.#")).Append(" h de ventilador")
              .Append(" <size=").Append(chico).Append("><color=").Append(EstiloSilo.HexGris).Append(">(pronóstico)</color></size>");
        else sb.Append("<size=").Append(chico).Append("><color=").Append(EstiloSilo.HexGris).Append(">sin dato</color></size>");
        // 🆕 05/12: lo MEDIDO anoche (ia/ahorro_serie.py), debajo del cálculo con pronóstico. Sin «anoche» no se agrega
        // nada; cada número sale solo si vino (−1 = no vino: no se inventa). Con 2 decimales, como los manda la IA.
        var an = Anoche;
        if (an != null && an.horas_regla >= 0f && an.horas_temporizador >= 0f)
        {
            string medido = "Anoche (medido): " + F(an.horas_regla, "0.#") + " h contra " + F(an.horas_temporizador, "0.#") + " h a ciegas";
            LineasChicas(sb, medido, chico, EstiloSilo.HexCian);
        }
        sAhorro = sb.ToString();

        // 3) por qué (motivo del riesgo + por qué de la recomendación)
        sb.Length = 0;
        int n = Chars(EstiloSilo.AltoDetalle);
        if (d.riesgo != null && !string.IsNullOrEmpty(d.riesgo.motivo)) sb.Append(Partir(d.riesgo.motivo, n));
        if (!string.IsNullOrEmpty(d.por_que))
        {
            if (sb.Length > 0) sb.Append('\n');
            sb.Append(Partir("Por qué: " + d.por_que, n));
        }
        // 06/12 09:20 (Daniel: menos texto): el porqué largo ya está en la consola (las 3 fichas) y en el tablero.
        // Acá queda solo el motivo del riesgo, en una línea.
        sPorque = d.riesgo != null && !string.IsNullOrEmpty(d.riesgo.motivo) ? Partir(d.riesgo.motivo, n) : "";

        // 4) últimas 3 del historial (el servidor manda el más nuevo primero: ia/decisiones.py Historial.ultimos)
        sb.Length = 0;
        if (d.historial != null && d.historial.Length > 0)
        {
            int m = Chars(EstiloSilo.AltoMinimo);
            sb.Append("Últimas:");
            for (int i = 0; i < Mathf.Min(3, d.historial.Length); i++)
            {
                var h = d.historial[i]; if (h == null) continue;
                sb.Append('\n').Append(Partir("· " + h.hora + " " + h.estado + (string.IsNullOrEmpty(h.motivo) ? "" : ": " + h.motivo), m));
            }
        }
        sUltimas = "";   // 06/12 09:20: el historial ya está en la consola y en el tablero
        Poner();
    }

    void SinConexion()
    {
        if (titulo == null) return;
        Semaforo(Gris, 0.3f, "SIN CONEXIÓN");
        sQue = Partir("La placa sigue decidiendo sola.", Chars(EstiloSilo.AltoValor));
        que.color = Gris;
        sAhorro = ""; sPorque = ""; sUltimas = "";
        Poner();
    }

    void Semaforo(Color c, float alfa, string palabra)
    {
        Luz(c, alfa);
        titulo.text = "<size=" + EstiloSilo.Tamano(EstiloSilo.AltoDetalle, EstiloSilo.AltoTitulo) + "><color=" + EstiloSilo.HexGris + ">Riesgo  </color></size>" + palabra;
        titulo.color = c;
        EstiloSilo.Pintar(borde, c, mpbBorde);
    }

    void Luz(Color c, float alfa)
    {
        c.a = alfa;
        mpb.SetColor(ColorId, c); mpb.SetColor(ColorIdSprite, c);   // URP (rayos X) o Sprites/Default (placa)
        luz.SetPropertyBlock(mpb);
    }

    void Poner()
    {
        que.text = sQue; ahorro.text = sAhorro; porque.text = sPorque; ultimas.text = sUltimas;
        Acomodar();
    }

    // Apila los bloques de arriba abajo según cuántas líneas tiene cada uno (con los strings que ya
    // tenemos: no se lee TextMesh.text). Solo se llama cuando cambia algo, nunca por frame.
    void Acomodar()
    {
        if (titulo == null || pie == null) return;
        float x0 = X0, y = Arriba;
        float altoT = EstiloSilo.AltoTitulo * EstiloSilo.FactorLinea;
        luz.transform.localPosition = new Vector3(x0 + 0.03f, y - altoT * 0.5f, 0f);
        titulo.transform.localPosition = new Vector3(x0 + 0.07f, y, 0f);
        y -= altoT + Hueco;
        y = Bloque(que, sQue, EstiloSilo.AltoValor, x0, y);
        y = Bloque(ahorro, sAhorro, EstiloSilo.AltoValor, x0, y);
        y = Bloque(porque, sPorque, EstiloSilo.AltoDetalle, x0, y);
        if (raya != null)
        {
            raya.transform.localPosition = new Vector3(0f, y + Hueco * 0.5f, 0.003f);
            raya.transform.localScale = new Vector3(ancho, 0.002f, 1f);
        }
        y -= Hueco * 0.5f;
        y = Bloque(camara, sCamara, EstiloSilo.AltoDetalle, x0, y);
        y = Bloque(ultimas, sUltimas, EstiloSilo.AltoMinimo, x0, y);
        y = Bloque(pie, Pie, EstiloSilo.AltoMinimo, x0, y, Chars(EstiloSilo.AltoMinimo));
        float abajo = y + Hueco - Margen;
        float alto = (Arriba + Margen) - abajo, centroY = (Arriba + Margen + abajo) * 0.5f;
        if (fondo != null)
        {
            fondo.transform.localPosition = new Vector3(0f, centroY, 0.006f);
            fondo.transform.localScale = new Vector3(ancho + 2f * Margen, alto, 1f);
        }
        if (borde != null)
        {
            borde.transform.localPosition = new Vector3(0f, centroY, 0.009f);
            borde.transform.localScale = new Vector3(ancho + 2f * Margen + 0.012f, alto + 0.012f, 1f);
        }
        // 🆕 05/12 (noche): la barra de agarre va justo debajo del borde (el borde sobresale 6 mm del fondo)
        if (agarre != null) agarre.Medidas(AnchoPlaca, abajo - 0.006f);
    }

    float AnchoPlaca => ancho + 2f * Margen + 0.012f;   // 🆕 05/12 (noche): ancho del borde, el de afuera

    // Un bloque de texto en (x, y), arriba a la izquierda. Devuelve la «y» donde empieza el siguiente.
    float Bloque(TextMesh t, string s, float alto, float x, float y, int partirEn = 0)
    {
        int lineas = partirEn > 0 ? EstiloSilo.Lineas(Partir(s, partirEn)) : EstiloSilo.Lineas(s);
        if (lineas == 0) return y;
        t.transform.localPosition = new Vector3(x, y, 0f);
        return y - lineas * alto * EstiloSilo.FactorLinea - Hueco;
    }

    // 🆕 05/12: agrega «texto» en líneas chicas (alto de detalle) y de un color, debajo de lo que ya tiene sb.
    // Cada línea lleva sus propias etiquetas: así ninguna <size>/<color> queda abierta de una línea a otra.
    void LineasChicas(StringBuilder sb, string texto, int tamano, string hex)
    {
        foreach (var linea in Partir(texto, Chars(EstiloSilo.AltoDetalle)).Split('\n'))
        {
            if (linea.Length == 0) continue;
            if (sb.Length > 0) sb.Append('\n');
            sb.Append("<size=").Append(tamano).Append("><color=").Append(hex).Append('>').Append(linea).Append("</color></size>");
        }
    }

    // 🆕 05/12: «donde» del punto caliente dicho en palabras, igual que ia/decisiones.py (punto_caliente):
    // abajo / arriba = la capa · «sonda N» = esa sonda de la varilla.
    static string Lugar(string donde)
    {
        if (donde == "abajo") return "en la capa de abajo";
        if (donde == "arriba") return "en la capa de arriba";
        if (donde.StartsWith("sonda ", StringComparison.Ordinal)) return "en la " + donde + " de la varilla";
        return "en " + donde;
    }

    // Número con coma decimal (cultura invariante + coma), como el resto del visor
    static string F(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture).Replace('.', ',');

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
    // 🆕 05/12 (noche): se ubica UNA vez y queda fijo. Antes corría cada frame (seguía la cabeza: la altura de los
    // ojos, el costado y el giro). Ahora: mientras AgarrarPanel no lo da por Fijo (1,5 s al arrancar o al recentrar),
    // y otra vez si el silo se movió o cambió de tamaño (calibrar el gemelo) mientras nadie lo movió con la barra.

    void LateUpdate()
    {
        if (rayos == null) rayos = FindAnyObjectByType<RayosX>();
        if (agarre == null || !agarre.Fijo) { Colocar(); return; }
        if (agarre.Movido || agarre.Arrastrando) return;
        Vector3 baseSilo = rayos != null ? rayos.transform.position : new Vector3(0f, 0.8f, 0.6f);
        float altoSilo = rayos != null ? rayos.alto : 0.30f;
        if (Vector3.Distance(baseSilo, siloAlUbicar) > 0.05f || Mathf.Abs(altoSilo - altoAlUbicar) > 0.01f) Colocar();
    }

    void Colocar()
    {
        var cam = Camera.main;
        Vector3 baseSilo = rayos != null ? rayos.transform.position : new Vector3(0f, 0.8f, 0.6f);
        Vector3 ojos = cam != null ? cam.transform.position : new Vector3(0f, 1.5f, 0f);

        // «derecha» vista desde quien mira el silo (no la del objeto: el ancla puede estar girada)
        Vector3 haciaSilo = baseSilo - ojos; haciaSilo.y = 0f;
        if (haciaSilo.sqrMagnitude < 1e-4f) haciaSilo = Vector3.forward;
        Vector3 derecha = Vector3.Cross(Vector3.up, haciaSilo.normalized);
        float altoSilo = rayos != null ? rayos.alto : 0.30f;
        float y = Mathf.Max(ojos.y - bajoLosOjos, baseSilo.y + altoSilo * 0.6f);
        Vector3 objetivo = baseSilo + derecha * aLaDerecha; objetivo.y = y;
        transform.position = objetivo;   // 🆕 05/12 (noche): de una (antes se acercaba de a poco cada frame)
        siloAlUbicar = baseSilo; altoAlUbicar = altoSilo;

        Vector3 mirar = transform.position - ojos; mirar.y = 0f;          // solo gira en horizontal: más estable
        if (mirar.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.LookRotation(mirar, Vector3.up);
    }

    void OnDestroy()
    {
        if (instancia == this) instancia = null;
        if (ws != null) { var w = ws; ws = null; _ = w.Close(); }
        if (wsCam != null) { var w = wsCam; wsCam = null; _ = w.Close(); }
    }
}

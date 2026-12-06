// 🆕 05/12 20:30 · CONSOLA DEL SILO en el visor. Daniel: «el profesional con los botones del simple, que me siga
// la vista, el gemelo digital, las etapas y los valores de los sensores bien detallado, y la sombra de las manos».
// Reemplaza a los dos paneles de antes (el PANEL DE CONTROL de las 17:30 y los botones de mano redondos).
//   Fila 1  ESTADO · PUERTA · VENTILADOR · COMPUERTA
//   Medio   GEMELO (el silo dibujado: capa de abajo y de arriba con el color del grano, la varilla con sus 4
//           sondas, el ventilador, la compuerta y la puerta) + SENSORES (abajo, arriba, afuera, varilla, con agua
//           en g/m³ y punto de rocío) + ETAPAS de la decisión (¿necesita? → ¿el aire de afuera seca? → decisión),
//           con las mismas cuentas y umbrales que el firmware.
//   Botones VENTILADOR auto · 0 · 30 · 60 · 100 % — COMPUERTA abrir · cerrar
//           LUZ VERDE · LUZ ROJA · BUZZER · NAVIDAD · FIN PRUEBA (los ejecuta BotonesMano, que queda escondido)
// 🆕 05/12 (noche): ya NO sigue la vista (Daniel, con el visor: «fijos en el mundo, con una barra para agarrarlos»).
// Se ubica UNA vez al arrancar (delante, a la altura de las manos) y queda fija; se mueve con la barra de abajo:
// grip del control o pellizco de la mano (AgarrarPanel). Mientras se arrastra no aprieta botones.
// 🗄️ Decía: «Sigue la vista: se acomoda cuando girás la cabeza más de 35°» (campo seguirDesde, borrado).
// Se aprieta con la punta del dedo índice (o del
// control) entrando desde adelante; la SOMBRA del dedo aparece sobre el panel al acercarte (DedosSilo).
// Seguridad: con la puerta abierta solo quedan AUTO, CERRAR, luces, buzzer y Navidad; la puerta gana a todo en la
// placa igual. La IA no toca esta consola. Arranca sola (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity.
// 🗄️ La versión de las 17:30 (panel pegado al silo, 3 tarjetas) está en el historial de git (commit d465d9b).
// 🆕 06/12 (madrugada, Daniel): DOS PESTAÑAS en la cabecera. SILO (arranca acá): estado, gemelo, sensores, etapas
//    y la decisión en grande, SIN botones. PRUEBAS: los botones (ventilador, compuerta, luces, buzzer, Navidad, fin).
//    Se recuerda la última elegida. Y «por cable» → «por la puerta» (auditoría: el corte es por el firmware).
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;

public class PanelControl : MonoBehaviour
{
    [Tooltip("Metros delante de los ojos")] public float distancia = 0.50f;
    [Tooltip("Metros por debajo de los ojos")] public float abajo = 0.27f;
    [Tooltip("Inclinación de consola: 0 = parada, 90 = acostada")] public float inclinacion = 30f;
    // 🆕 05/12 (noche): sin «seguirDesde» (35°): la consola ya no sigue la cabeza, queda fija (AgarrarPanel)
    [Tooltip("Cada cuánto se renueva la orden manual (la placa la suelta a los 120 s)")] public float renovarManual = 90f;
    [Tooltip("Cada cuánto se renueva la compuerta abierta (la placa la suelta a los 30 s)")] public float renovarServo = 25f;
    [Tooltip("Temperatura de alarma de la varilla si la placa no la manda")] public float limSonda = 40f;

    const float Ancho = 0.52f, Alto = 0.36f;
    const float AltoTxt = 0.0135f;

    class Boton
    {
        public string id, texto; public float x, y, w, h; public Color acento;
        public Transform raiz; public Renderer cara, borde; public TextMesh txt;
        public MaterialPropertyBlock mpbCara, mpbBorde;
        public bool habilitado = true, elegido; public float empuje, ultimo = -9f;
        public int pestana = 2;   // 🆕 06/12: 0 = siempre (las pestañas) · 1 = SILO · 2 = PRUEBAS
    }
    class Tile { public TextMesh rotulo, valor, detalle; public Renderer barra; public MaterialPropertyBlock mpb; }
    class Pieza { public Renderer r; public MaterialPropertyBlock mpb; }

    SiloWebSocket silo;
    readonly List<Boton> botones = new List<Boton>();
    Tile tEstado, tPuerta, tVent, tComp;
    TextMesh enLinea, pie, txtSensores, txtEtapas, txtGemelo;
    Renderer bordePanel; MaterialPropertyBlock mpbPanel;
    Pieza gAbajo, gArriba, gVent, gPuerta, gComp, gPersona;
    readonly Pieza[] gSonda = new Pieza[4];
    SombrasPanel sombras;
    readonly int[] armado = { -1, -1, -1, -1 };
    readonly int[] estadoDedo = new int[4];
    int pestanaActual = 1;                                  // 🆕 06/12: 1 = SILO · 2 = PRUEBAS · 3 = RONDA (09:15)
    // 06/12 09:15 (Daniel: «menos texto, gráficos»): barras de humedad y 3 fichas de la decisión en vez de 7 líneas
    readonly List<GameObject> soloSiloPruebas = new List<GameObject>();
    readonly Renderer[] barFill = new Renderer[3]; readonly MaterialPropertyBlock[] barMpb = new MaterialPropertyBlock[3]; readonly TextMesh[] barVal = new TextMesh[3];
    readonly Renderer[] chip = new Renderer[3]; readonly MaterialPropertyBlock[] chipMpb = new MaterialPropertyBlock[3]; readonly TextMesh[] chipTxt = new TextMesh[3];
    const float BarX0 = -0.062f, BarW = 0.20f, BarH = 0.014f;
    readonly List<TextMesh> rotulosPruebas = new List<TextMesh>();
    TextMesh txtResumen;
    AgarrarPanel agarre;   // 🆕 05/12 (noche): la barra para moverla; mientras no está Fijo, se acomoda delante

    int dutyRenovar = -1; float proxManual, ultimaOrden = -9f;
    bool compAbierta; float proxServo;
    bool puertaAntes;
    string aviso; float avisoHasta; Color avisoColor;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        BotonesMano.Oculto = true;
        if (FindAnyObjectByType<PanelControl>() != null) return;
        new GameObject("Consola del silo").AddComponent<PanelControl>();
    }

    void Start()
    {
        silo = FindAnyObjectByType<SiloWebSocket>();
        int guardada = PlayerPrefs.GetInt("silo_consola_pestana", 1);
        pestanaActual = guardada >= 1 && guardada <= 3 ? guardada : 1;
        Construir();
        sombras = new SombrasPanel(transform, Ancho * 0.5f, Alto * 0.5f);
        agarre = AgarrarPanel.Agregar(gameObject, Ancho, -(Alto * 0.5f + 0.004f));   // 🆕 05/12 (noche): debajo del marco
        Colocar();
    }

    // ───────────────────────────── se arma ─────────────────────────────

    Renderer Rect(string nombre, float x, float y, float w, float h, float z, Color c, MaterialPropertyBlock mpb, int orden, Transform padre = null)
    {
        var r = EstiloSilo.Quad(padre != null ? padre : transform, nombre, z, c, mpb, orden);
        if (r == null) return null;
        r.transform.localPosition = new Vector3(x, y, z);
        r.transform.localScale = new Vector3(w, h, 1f);
        return r;
    }

    Pieza P(string nombre, float x, float y, float w, float h, Color c, int orden = EstiloSilo.OrdenRaya)
    {
        var p = new Pieza { mpb = new MaterialPropertyBlock() };
        p.r = Rect(nombre, x, y, w, h, 0.002f, c, p.mpb, orden);
        return p;
    }

    TextMesh Txt(string nombre, float x, float y, float alto, TextAnchor a, string s, Color c, Transform padre = null)
    {
        var al = a == TextAnchor.MiddleCenter || a == TextAnchor.UpperCenter ? TextAlignment.Center
               : a == TextAnchor.MiddleRight || a == TextAnchor.UpperRight ? TextAlignment.Right : TextAlignment.Left;
        var t = EstiloSilo.Texto(padre != null ? padre : transform, nombre, new Vector3(x, y, 0f), alto, a, al);
        t.text = s; t.color = c;
        return t;
    }

    void Construir()
    {
        var tarjeta = new Color(0.10f, 0.22f, 0.30f, 0.92f);
        mpbPanel = new MaterialPropertyBlock();
        bordePanel = Rect("Borde", 0f, 0f, Ancho + 0.008f, Alto + 0.008f, 0.006f, EstiloSilo.Gris, mpbPanel, EstiloSilo.OrdenBorde);
        Rect("Fondo", 0f, 0f, Ancho, Alto, 0.005f, new Color(0.04f, 0.11f, 0.15f, 0.97f), new MaterialPropertyBlock(), EstiloSilo.OrdenBorde);
        Rect("Cabecera", 0f, 0.158f, Ancho, 0.044f, 0.004f, new Color(0.07f, 0.16f, 0.22f, 0.95f), new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        Rect("Raya", 0f, 0.1355f, Ancho, 0.002f, 0.003f, EstiloSilo.Cian, new MaterialPropertyBlock(), EstiloSilo.OrdenRaya);
        Txt("Titulo", -0.248f, 0.158f, EstiloSilo.AltoMinimo, TextAnchor.MiddleLeft, "<b>CONSOLA DEL SILO</b>", EstiloSilo.Tinta);
        enLinea = Txt("En linea", 0.248f, 0.158f, EstiloSilo.AltoMinimo, TextAnchor.MiddleRight, "", EstiloSilo.Gris);

        tEstado = NuevaTile("ESTADO", -0.195f, tarjeta);
        tPuerta = NuevaTile("PUERTA", -0.065f, tarjeta);
        tVent   = NuevaTile("VENTILADOR", 0.065f, tarjeta);
        tComp   = NuevaTile("COMPUERTA", 0.195f, tarjeta);

        // ── gemelo dibujado ──
        Rect("Gemelo fondo", -0.193f, 0.006f, 0.126f, 0.112f, 0.004f, tarjeta, new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        txtGemelo = Txt("Gemelo rotulo", -0.252f, 0.056f, AltoTxt * 0.75f, TextAnchor.MiddleLeft, "GEMELO", EstiloSilo.Gris);
        P("Silo borde", -0.193f, 0.000f, 0.074f, 0.089f, EstiloSilo.Gris, EstiloSilo.OrdenFondo);
        gAbajo  = P("Capa abajo", -0.193f, -0.0215f, 0.070f, 0.042f, EstiloSilo.Gris);
        gArriba = P("Capa arriba", -0.193f, 0.0215f, 0.070f, 0.042f, EstiloSilo.Gris);
        P("Techo", -0.193f, 0.049f, 0.050f, 0.006f, EstiloSilo.Gris);
        gComp   = P("Compuerta", -0.193f, 0.056f, 0.022f, 0.006f, EstiloSilo.Gris);
        P("Varilla", -0.193f, 0.000f, 0.002f, 0.082f, EstiloSilo.Tinta, EstiloSilo.OrdenTexto);
        for (int i = 0; i < 4; i++) gSonda[i] = P("Sonda " + (i + 1), -0.193f, -0.030f + i * 0.020f, 0.009f, 0.009f, EstiloSilo.Gris, EstiloSilo.OrdenTexto);
        gVent   = P("Ventilador", -0.243f, -0.036f, 0.016f, 0.016f, EstiloSilo.Gris);
        Txt("Vent M", -0.243f, -0.036f, AltoTxt * 0.7f, TextAnchor.MiddleCenter, "<b>M</b>", new Color(0.04f, 0.11f, 0.15f, 1f));
        gPuerta = P("Puerta", -0.154f, -0.018f, 0.006f, 0.030f, EstiloSilo.Gris);
        gPersona = P("Persona", -0.193f, -0.050f, 0.0f, 0.0f, EstiloSilo.Rojo, EstiloSilo.OrdenTexto);

        // ── sensores y etapas ──
        // 06/12 09:15: la humedad de cada sensor en una barra (la raya blanca es el 70 %) y la decisión en 3 fichas
        string[] nb = { "ABAJO", "ARRIBA", "AFUERA" };
        for (int i = 0; i < 3; i++)
        {
            float y = 0.050f - i * 0.025f;
            Guardar(Txt("Barra rotulo " + i, -0.118f, y, AltoTxt * 0.78f, TextAnchor.MiddleLeft, nb[i], EstiloSilo.Gris));
            Guardar(Rect("Barra fondo " + i, BarX0 + BarW * 0.5f, y, BarW, BarH, 0.003f, new Color(0.10f, 0.22f, 0.30f, 0.92f), new MaterialPropertyBlock(), EstiloSilo.OrdenFondo));
            barMpb[i] = new MaterialPropertyBlock();
            barFill[i] = Rect("Barra " + i, BarX0, y, 0.001f, BarH, 0.002f, EstiloSilo.Gris, barMpb[i], EstiloSilo.OrdenRaya);
            Guardar(barFill[i]);
            if (i < 2) Guardar(Rect("Barra 70 " + i, BarX0 + BarW * 0.70f, y, 0.0016f, BarH + 0.006f, 0.0015f, EstiloSilo.Tinta, new MaterialPropertyBlock(), EstiloSilo.OrdenTexto));
            barVal[i] = Txt("Barra valor " + i, BarX0 + BarW + 0.008f, y, AltoTxt * 0.95f, TextAnchor.MiddleLeft, "—", EstiloSilo.Tinta);
            Guardar(barVal[i]);
        }
        string[] nc = { "¿HACE FALTA?", "¿AFUERA SECA?", "¿SIN ROCÍO?" };
        for (int i = 0; i < 3; i++)
        {
            float x = -0.060f + i * 0.126f;
            chipMpb[i] = new MaterialPropertyBlock();
            chip[i] = Rect("Ficha " + i, x, -0.032f, 0.118f, 0.034f, 0.003f, tarjeta, chipMpb[i], EstiloSilo.OrdenFondo);
            Guardar(chip[i]);
            chipTxt[i] = Txt("Ficha texto " + i, x, -0.032f, AltoTxt * 0.8f, TextAnchor.MiddleCenter, nc[i] + "\n—", EstiloSilo.Tinta);
            Guardar(chipTxt[i]);
        }

        // ── botones ──
        // 🆕 06/12: las pestañas, en la cabecera
        NuevoBoton("tab_silo", "SILO", -0.058f, 0.158f, 0.068f, 0.030f, EstiloSilo.Cian, 0);
        NuevoBoton("tab_ronda", "RONDA", 0.016f, 0.158f, 0.068f, 0.030f, EstiloSilo.Verde, 0);   // 06/12 09:15
        NuevoBoton("tab_pruebas", "PRUEBAS", 0.090f, 0.158f, 0.068f, 0.030f, EstiloSilo.Ambar, 0);
        rotulosPruebas.Add(Txt("Rotulo vent", -0.256f, -0.0595f, AltoTxt * 0.75f, TextAnchor.MiddleLeft, "VENTILADOR", EstiloSilo.Gris));
        rotulosPruebas.Add(Txt("Rotulo comp", 0.086f, -0.0595f, AltoTxt * 0.75f, TextAnchor.MiddleLeft, "COMPUERTA", EstiloSilo.Gris));
        rotulosPruebas.Add(Txt("Rotulo prueba", -0.256f, -0.1065f, AltoTxt * 0.75f, TextAnchor.MiddleLeft, "PRUEBA DE LA PLACA (30 s)", EstiloSilo.Gris));
        // 🆕 06/12: en la pestaña SILO, donde estaban los botones, la decisión en grande
        txtResumen = Txt("Resumen", 0f, -0.097f, EstiloSilo.AltoDetalle * 1.15f, TextAnchor.MiddleCenter, "", EstiloSilo.Tinta);
        string[] ids = { "auto", "0", "30", "60", "100" };
        string[] tx = { "AUTO", "0 %", "30 %", "60 %", "100 %" };
        for (int i = 0; i < 5; i++) NuevoBoton(ids[i], tx[i], -0.225f + i * 0.066f, -0.083f, 0.062f, 0.032f, EstiloSilo.Cian);
        NuevoBoton("abrir", "ABRIR", 0.126f, -0.083f, 0.080f, 0.032f, EstiloSilo.Agua);
        NuevoBoton("cerrar", "CERRAR", 0.211f, -0.083f, 0.080f, 0.032f, EstiloSilo.Agua);
        string[] ids2 = { "verde", "rojo", "buzzer", "navidad", "terminar" };
        string[] tx2 = { "LUZ VERDE", "LUZ ROJA", "BUZZER", "NAVIDAD", "FIN PRUEBA" };
        Color[] ac2 = { EstiloSilo.Verde, EstiloSilo.Rojo, EstiloSilo.Ambar, new Color(1f, 0.80f, 0.22f), EstiloSilo.Gris };
        for (int i = 0; i < 5; i++) NuevoBoton(ids2[i], tx2[i], -0.208f + i * 0.104f, -0.130f, 0.098f, 0.032f, ac2[i]);

        pie = Txt("Pie", 0f, -0.164f, AltoTxt * 0.95f, TextAnchor.MiddleCenter, "", EstiloSilo.Gris);
    }

    void Guardar(Component c) { if (c != null) soloSiloPruebas.Add(c.gameObject); }

    void PintarBarra(int i, bool ok, Aire a, bool grano)
    {
        if (barFill[i] == null) return;
        float hr = ok ? Mathf.Clamp(a.HR, 0f, 100f) : 0f;
        float w = Mathf.Max(0.001f, BarW * hr / 100f);
        var tr = barFill[i].transform;
        tr.localScale = new Vector3(w, BarH, 1f);
        tr.localPosition = new Vector3(BarX0 + w * 0.5f, tr.localPosition.y, tr.localPosition.z);
        Color c = !ok ? EstiloSilo.Gris : grano ? EstiloSilo.EstadoGrano(a.T, a.HR) : EstiloSilo.Agua;
        EstiloSilo.Pintar(barFill[i], c, barMpb[i]);
        Poner(barVal[i], ok ? F(a.HR, "0") + " % · " + F(a.T, "0.0") + "°" : "sin dato");
    }

    // k: -1 sin dato · 1 SÍ · 0 NO. siBueno: si el SÍ es lo que deja ventilar (verde) o un aviso (ámbar)
    void PintarFicha(int i, int k, bool siBueno, string nombre)
    {
        if (chip[i] == null) return;
        var fondo = new Color(0.10f, 0.22f, 0.30f, 0.92f);
        Color c = k < 0 ? fondo : (k == 1) == siBueno ? Color.Lerp(fondo, EstiloSilo.Verde, 0.55f) : Color.Lerp(fondo, EstiloSilo.Ambar, 0.55f);
        EstiloSilo.Pintar(chip[i], c, chipMpb[i]);
        Poner(chipTxt[i], nombre + "\n<b>" + (k < 0 ? "—" : k == 1 ? "SÍ" : "NO") + "</b>");
    }

    Tile NuevaTile(string rotulo, float x, Color fondo)
    {
        var t = new Tile { mpb = new MaterialPropertyBlock() };
        Rect("Tile " + rotulo, x, 0.103f, 0.124f, 0.060f, 0.004f, fondo, new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        t.barra = Rect("Barra " + rotulo, x - 0.059f, 0.103f, 0.005f, 0.060f, 0.003f, EstiloSilo.Gris, t.mpb, EstiloSilo.OrdenRaya);
        t.rotulo = Txt("Rotulo " + rotulo, x - 0.051f, 0.124f, AltoTxt * 0.75f, TextAnchor.MiddleLeft, rotulo, EstiloSilo.Gris);
        t.valor = Txt("Valor " + rotulo, x - 0.051f, 0.104f, EstiloSilo.AltoDetalle, TextAnchor.MiddleLeft, "—", EstiloSilo.Tinta);
        t.detalle = Txt("Detalle " + rotulo, x - 0.051f, 0.083f, AltoTxt * 0.72f, TextAnchor.MiddleLeft, "", EstiloSilo.Gris);
        return t;
    }

    void NuevoBoton(string id, string texto, float x, float y, float w, float h, Color acento, int pestana = 2)
    {
        var b = new Boton { id = id, texto = texto, x = x, y = y, w = w, h = h, acento = acento, pestana = pestana, mpbCara = new MaterialPropertyBlock(), mpbBorde = new MaterialPropertyBlock() };
        b.raiz = new GameObject("Boton " + id).transform;
        b.raiz.SetParent(transform, false);
        b.raiz.localPosition = new Vector3(x, y, 0f);
        b.borde = Rect("Borde", 0f, 0f, w + 0.004f, h + 0.004f, 0.0025f, acento, b.mpbBorde, EstiloSilo.OrdenFondo, b.raiz);
        b.cara = Rect("Cara", 0f, 0f, w, h, 0.002f, new Color(0.13f, 0.27f, 0.36f, 1f), b.mpbCara, EstiloSilo.OrdenRaya, b.raiz);
        b.txt = Txt("Texto", 0f, 0f, AltoTxt, TextAnchor.MiddleCenter, "<b>" + texto + "</b>", EstiloSilo.Tinta, b.raiz);
        botones.Add(b);
    }

    // ───────────────────────────── cada frame ─────────────────────────────

    LecturaSilo L => silo != null ? silo.ultima : null;
    bool Conectado => silo != null && silo.conectado && L != null;
    bool Puerta => L != null && L.puerta == 1;

    void Update()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        BotonesMano.Oculto = true;

        // La puerta le gana a todo: al abrirse, vuelve a automático UNA vez y deja de renovar.
        bool p = Puerta;
        if (p && !puertaAntes)
        {
            if ((dutyRenovar >= 0 || compAbierta) && Conectado) { silo.Automatico(); silo.Servo(0); }
            dutyRenovar = -1; compAbierta = false;
        }
        puertaAntes = p;
        if (dutyRenovar >= 0 && L != null && L.modo == "auto" && Time.time - ultimaOrden > 6f) dutyRenovar = -1;
        if (dutyRenovar >= 0 && !p && Conectado && Time.time >= proxManual) { silo.Manual(dutyRenovar); proxManual = Time.time + renovarManual; }
        if (compAbierta && !p && Conectado && Time.time >= proxServo) { silo.Servo(90); proxServo = Time.time + renovarServo; }

        DedosSilo.Actualizar();
        DedosSilo.CortarVibracion();
        if (!InicioSilo.Oculto) { Tocar(); ClicMouse(); }   // 06/12 10:15
        Pintar();
    }

    void LateUpdate()
    {
        if (agarre == null || !agarre.Fijo) Colocar();   // 🆕 05/12 (noche): solo al arrancar (1,5 s) o al recentrar
        DedosSilo.Actualizar();
        if (sombras != null) sombras.Mostrar(estadoDedo);
    }

    // Delante de quien mira, a la altura de las manos, inclinada como una consola.
    // 🆕 05/12 (noche): ya no sigue el giro de la cabeza; esto corre solo mientras AgarrarPanel no la dio por Fija.
    void Colocar()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 mira = cam.transform.forward; mira.y = 0f;
        if (mira.sqrMagnitude < 1e-4f) mira = Vector3.forward;
        mira.Normalize();
        transform.position = cam.transform.position + mira * distancia + Vector3.up * -abajo;
        transform.rotation = Quaternion.LookRotation(mira, Vector3.up) * Quaternion.Euler(inclinacion, 0f, 0f);
    }

    // ───────────────────────────── apretar ─────────────────────────────

    int BotonEn(Vector3 local, float margen)
    {
        for (int k = 0; k < botones.Count; k++)
        {
            var b = botones[k];
            if (!Visible(b)) continue;   // 🆕 06/12: los de la otra pestaña no se aprietan
            if (Mathf.Abs(local.x - b.x) <= b.w * 0.5f + margen && Mathf.Abs(local.y - b.y) <= b.h * 0.5f + margen) return k;
        }
        return -1;
    }

    // Se arma con la punta DELANTE del botón (z < -2 cm) y se dispara al llegar a la cara (z > -0,4 cm).
    void Tocar()
    {
        // 🆕 05/12 (noche): mientras se arrastra un panel (y un instante después de soltarlo) no se aprieta nada
        if (AgarrarPanel.Ocupado) { for (int i = 0; i < 4; i++) { armado[i] = -1; estadoDedo[i] = 0; } return; }
        for (int i = 0; i < 4; i++)
        {
            estadoDedo[i] = 0;
            if (!DedosSilo.Valido[i]) { armado[i] = -1; continue; }
            Vector3 lp = transform.InverseTransformPoint(DedosSilo.Punto[i]);
            int k = BotonEn(lp, 0.006f);
            if (k < 0 || lp.z < -0.12f) { armado[i] = -1; continue; }
            estadoDedo[i] = 1;
            if (lp.z < -0.02f) { armado[i] = k; continue; }
            if (lp.z > -0.006f) estadoDedo[i] = 2;
            if (armado[i] == k && lp.z > -0.004f)
            {
                armado[i] = -1;
                Apretar(botones[k]);
                DedosSilo.Vibrar(i);
            }
        }
    }

    void ClicMouse()
    {
        var m = Mouse.current;
        if (m == null || !m.leftButton.wasPressedThisFrame) return;
        var cam = Camera.main;
        if (cam == null) return;
        var rayo = cam.ScreenPointToRay(m.position.ReadValue());
        var plano = new Plane(-transform.forward, transform.position);
        if (!plano.Raycast(rayo, out float d)) return;
        int k = BotonEn(transform.InverseTransformPoint(rayo.GetPoint(d)), 0f);
        if (k >= 0) Apretar(botones[k]);
    }

    bool Visible(Boton b) => b.pestana == 0 || b.pestana == pestanaActual;

    void CambiarPestana(int n)
    {
        pestanaActual = n;
        PlayerPrefs.SetInt("silo_consola_pestana", n); PlayerPrefs.Save();
        Avisar(n == 2 ? "PRUEBAS: 30 s cada prueba" : n == 3 ? "RONDA: anotá lo que mediste" : "SILO: qué decide y por qué", EstiloSilo.Cian);
    }

    bool EsDePrueba(string id) => id == "verde" || id == "rojo" || id == "buzzer" || id == "navidad" || id == "terminar";

    void Apretar(Boton b)
    {
        if (Time.time - b.ultimo < 0.35f) return;
        b.ultimo = Time.time; b.empuje = 1f;
        if (b.id == "tab_silo") { CambiarPestana(1); return; }      // 🆕 06/12
        if (b.id == "tab_pruebas") { CambiarPestana(2); return; }
        if (b.id == "tab_ronda") { CambiarPestana(3); return; }
        if (EsDePrueba(b.id))
        {
            var bm = BotonesMano.Instancia;
            if (bm == null) { Avisar("Los botones de prueba no están en la escena (Silo → 1)", EstiloSilo.Ambar); return; }
            bm.Ejecutar(b.id);   // BotonesMano avisa solo (sin conexión, prendida, apagada…) y lo mostramos en el pie
            return;
        }
        if (!Conectado) { Avisar("Sin conexión con la placa: no se mandó", EstiloSilo.Ambar); return; }
        if (Puerta && b.id != "auto" && b.id != "cerrar") { Avisar("Puerta abierta: bloqueado por seguridad", EstiloSilo.Rojo); return; }
        ultimaOrden = Time.time;
        switch (b.id)
        {
            case "auto": silo.Automatico(); dutyRenovar = -1; Avisar("Ventilador en automático: decide la regla", EstiloSilo.Verde); break;
            case "abrir": silo.Servo(90); compAbierta = true; proxServo = Time.time + renovarServo; Avisar("Compuerta abierta (90°)", EstiloSilo.Cian); break;
            case "cerrar": silo.Servo(0); compAbierta = false; Avisar("Compuerta cerrada (0°)", EstiloSilo.Verde); break;
            default:
                int duty = int.Parse(b.id);
                silo.Manual(duty); dutyRenovar = duty; proxManual = Time.time + renovarManual;
                Avisar("Ventilador manual al " + duty + " % (vuelve solo a automático si lo pedís)", EstiloSilo.Cian);
                break;
        }
    }

    void Avisar(string s, Color c) { aviso = s; avisoColor = c; avisoHasta = Time.time + 4f; }

    void OnApplicationPause(bool pausa)
    {
        if (!pausa || silo == null || !silo.conectado) return;
        if (dutyRenovar >= 0) silo.Automatico();
        if (compAbierta) silo.Servo(0);
        dutyRenovar = -1; compAbierta = false;
    }

    // ───────────────────────────── las cuentas (iguales al firmware) ─────────────────────────────

    static float Es(float T) => 6.112f * Mathf.Exp(17.67f * T / (T + 243.5f));
    static float AH(float T, float HR) => Es(T) * HR / 100f * 100f / (461.5f * (T + 273.15f)) * 1000f;
    static float Rocio(float T, float HR) { float g = Mathf.Log(Mathf.Max(HR, 1f) / 100f) + 17.67f * T / (243.5f + T); return 243.5f * g / (17.67f - g); }
    static bool Valido(Aire a) => a != null && !float.IsNaN(a.T) && !float.IsNaN(a.HR) && a.HR > 0f;
    static bool SondaOk(float v) => !(float.IsNaN(v) || v <= -100f || v == 85f);
    static string F(float v, string fmt) => v.ToString(fmt, CultureInfo.InvariantCulture).Replace('.', ',');
    // 🆕 05/12 21:00: la IA en el pie. Punto caliente primero; si no, se alterna cada 5 s entre la
    // recomendación (con el color del riesgo) y lo de anoche (solo si la noche estuvo completa).
    bool LineaIA(out string s, out Color c)
    {
        s = null; c = EstiloSilo.Gris;
        if (!PanelDecisiones.Fresca) return false;
        var d = PanelDecisiones.Ultima;
        if (d.punto_caliente != null && d.punto_caliente.alerta)
        { s = "IA · PUNTO CALIENTE: " + Corto(d.punto_caliente.accion, 70); c = EstiloSilo.Rojo; return true; }
        var an = PanelDecisiones.Anoche;
        bool turnoAnoche = an != null && ((int)(Time.time / 5f)) % 2 == 1;
        if (turnoAnoche)
        {
            s = "IA · ANOCHE: la regla ventiló " + F(an.horas_regla, "0.#") + " h contra " + F(an.horas_temporizador, "0.#")
              + " h del temporizador · " + F(an.kwh_ahorrados, "0.#") + " kWh menos";
            c = EstiloSilo.Cian; return true;
        }
        if (string.IsNullOrEmpty(d.recomendacion)) return false;
        string nivel = d.riesgo != null && d.riesgo.nivel != null ? d.riesgo.nivel.ToLowerInvariant() : "";
        c = nivel == "rojo" ? EstiloSilo.Rojo : nivel == "amarillo" ? EstiloSilo.Ambar : nivel == "verde" ? EstiloSilo.Verde : EstiloSilo.Gris;
        s = "IA · " + (nivel == "" ? "" : nivel.ToUpperInvariant() + " · ") + Corto(d.recomendacion, 78);
        return true;
    }

    static string Corto(string s, int n)
    {
        if (string.IsNullOrEmpty(s)) return "";
        s = s.Replace("\n", " ").Replace("\r", "");
        return s.Length <= n ? s : s.Substring(0, n - 1).TrimEnd() + "…";
    }

    static string Hex(Color c) => "#" + ColorUtility.ToHtmlStringRGB(c);
    static void Poner(TextMesh t, string s) { if (t != null && t.text != s) t.text = s; }

    // ───────────────────────────── se ve ─────────────────────────────

    void PintarTile(Tile t, string valor, string detalle, Color c)
    {
        Poner(t.valor, "<b>" + valor + "</b>"); t.valor.color = c;
        Poner(t.detalle, detalle);
        EstiloSilo.Pintar(t.barra, c, t.mpb);
    }
    void Pintar(Pieza p, Color c) { if (p != null) EstiloSilo.Pintar(p.r, c, p.mpb); }

    void Pintar()
    {
        var l = L; bool con = Conectado, puerta = Puerta;
        float lim = l != null && l.lim > 0f ? l.lim : limSonda;
        string marca = con ? l.Marca : null;      // 🆕 05/12 21:40: repetición o simulado, nunca «EN LÍNEA»
        Poner(enLinea, marca != null ? "<color=" + EstiloSilo.HexAmbar + ">• " + marca + "</color>  (no es en vivo)"
                     : con ? "<color=" + EstiloSilo.HexVerde + ">•</color> " + System.DateTime.Now.ToString("HH:mm") : "<color=" + EstiloSilo.HexRojo + ">•</color> SIN CONEXIÓN");

        bool abOk = con && Valido(l.abajo) && l.abOk != 0;
        bool arOk = con && Valido(l.arriba) && l.arOk != 0;
        bool afOk = con && Valido(l.afuera) && l.afFuente != "viejo" && l.afFuente != "ninguno";
        int smaxI = -1; float smax = float.NegativeInfinity;
        if (con && l.ds != null) for (int i = 0; i < l.ds.Length; i++) if (SondaOk(l.ds[i]) && l.ds[i] > smax) { smax = l.ds[i]; smaxI = i; }

        // ── fila de tarjetas ──
        if (!con)
        {
            PintarTile(tEstado, "SIN DATO", "no llega la placa", EstiloSilo.Gris);
            PintarTile(tPuerta, "—", "sin dato", EstiloSilo.Gris); PintarTile(tVent, "—", "sin dato", EstiloSilo.Gris); PintarTile(tComp, "—", "sin dato", EstiloSilo.Gris);
        }
        else
        {
            bool capas = abOk && arOk && l.arriba.T - l.abajo.T > 4f;
            var ia = PanelDecisiones.Fresca ? PanelDecisiones.Ultima : null;
            if (smaxI >= 0 && smax > lim) PintarTile(tEstado, "ALERTA", "sonda T" + (smaxI + 1) + " sobre " + F(lim, "0") + " °C", EstiloSilo.Rojo);
            else if (ia != null && ia.punto_caliente != null && ia.punto_caliente.alerta) PintarTile(tEstado, "ALERTA", "IA: abajo se calienta solo", EstiloSilo.Rojo);
            else if (l.persona == 1) PintarTile(tEstado, "PERSONA", "alguien dentro: frenado", EstiloSilo.Rojo);
            else if (!abOk) PintarTile(tEstado, "SIN DATO", "el sensor de abajo no lee", EstiloSilo.Gris);
            else if (l.duty > 0) PintarTile(tEstado, "SECANDO", "ventilador al " + l.duty + " %", EstiloSilo.Cian);
            else if (l.abajo.HR > 70f || capas) PintarTile(tEstado, "VIGILAR", capas ? "arriba más caliente" : "humedad alta abajo", EstiloSilo.Ambar);
            else PintarTile(tEstado, "BIEN", "grano estable", EstiloSilo.Verde);

            if (puerta) PintarTile(tPuerta, "ABIERTA", "ventilador frenado", EstiloSilo.Rojo);
            else PintarTile(tPuerta, "CERRADA", "enclavamiento listo", EstiloSilo.Verde);
            bool manual = l.modo == "manual";
            Color cv = l.duty > 0 ? (manual ? EstiloSilo.Cian : EstiloSilo.Ambar) : EstiloSilo.Verde;
            PintarTile(tVent, l.duty > 0 ? l.duty + " %" : "APAGADO", manual ? "manual" : "automático", cv);
            PintarTile(tComp, l.compuerta + "°", l.compuerta > 10 ? "abierta" : "cerrada", l.compuerta > 10 ? EstiloSilo.Cian : EstiloSilo.Gris);
        }

        // ── gemelo ──
        // 🆕 05/12 21:20: dónde ve la IA el punto caliente → esa capa o esa sonda titila en rojo
        var iaPc = PanelDecisiones.Fresca && PanelDecisiones.Ultima.punto_caliente != null && PanelDecisiones.Ultima.punto_caliente.alerta
            ? (PanelDecisiones.Ultima.punto_caliente.donde ?? "abajo") : null;
        float titila = 0.5f + 0.5f * Mathf.Sin(Time.time * 6f);
        Color capaAb = abOk ? EstiloSilo.EstadoGrano(l.abajo.T, l.abajo.HR) : new Color(0.25f, 0.32f, 0.36f, 1f);
        Color capaAr = arOk ? EstiloSilo.EstadoGrano(l.arriba.T, l.arriba.HR) : new Color(0.25f, 0.32f, 0.36f, 1f);
        if (iaPc == "abajo") capaAb = Color.Lerp(capaAb, EstiloSilo.Rojo, titila);
        if (iaPc == "arriba") capaAr = Color.Lerp(capaAr, EstiloSilo.Rojo, titila);
        Pintar(gAbajo, capaAb);
        Pintar(gArriba, capaAr);
        Pintar(gVent, con && l.duty > 0 ? EstiloSilo.Cian : EstiloSilo.Gris);
        Pintar(gPuerta, !con ? EstiloSilo.Gris : puerta ? EstiloSilo.Rojo : EstiloSilo.Verde);
        Pintar(gComp, con && l.compuerta > 10 ? EstiloSilo.Cian : EstiloSilo.Gris);
        for (int i = 0; i < 4; i++)
        {
            Color c = new Color(0.30f, 0.36f, 0.40f, 1f);
            if (con && l.ds != null && i < l.ds.Length && SondaOk(l.ds[i]))
                c = l.ds[i] > lim ? EstiloSilo.Rojo : l.ds[i] > lim - 5f ? EstiloSilo.Ambar : EstiloSilo.Verde;
            if (iaPc == "sonda " + (i + 1)) c = Color.Lerp(c, EstiloSilo.Rojo, titila);
            Pintar(gSonda[i], c);
        }
        if (gPersona != null && gPersona.r != null)
            gPersona.r.transform.localScale = con && l.persona == 1 ? new Vector3(0.012f, 0.012f, 1f) : Vector3.zero;
        Poner(txtGemelo, con && l.duty > 0 ? "GEMELO · <color=" + EstiloSilo.HexCian + ">aire entrando</color>" : "GEMELO");

        // ── sensores ──
        string gris = EstiloSilo.HexGris;
        string sAb = abOk ? F(l.abajo.T, "0.0") + " °C · " + F(l.abajo.HR, "0") + " % · agua " + F(AH(l.abajo.T, l.abajo.HR), "0.0") + " g/m³" : "sin dato";
        string sAr = arOk ? F(l.arriba.T, "0.0") + " °C · " + F(l.arriba.HR, "0") + " %" + (abOk ? " · capas " + (l.arriba.T - l.abajo.T >= 0 ? "+" : "") + F(l.arriba.T - l.abajo.T, "0.0") + " °C" : "") : "sin dato";
        string sAf = afOk ? F(l.afuera.T, "0.0") + " °C · " + F(l.afuera.HR, "0") + " % · agua " + F(AH(l.afuera.T, l.afuera.HR), "0.0") + " · rocío " + F(Rocio(l.afuera.T, l.afuera.HR), "0.0")
                   : con && Valido(l.afuera) ? "dato viejo (" + l.afFuente + ")" : "sin dato";
        string fuente = afOk && l.afFuente == "clima" ? " <color=" + gris + ">(pron.)</color>" : "";
        string sVa;
        if (con && smaxI >= 0)
        {
            var partes = new List<string>();
            for (int i = 0; i < l.ds.Length && i < 4; i++) partes.Add("T" + (i + 1) + " " + (SondaOk(l.ds[i]) ? F(l.ds[i], "0.0") : "—"));
            sVa = string.Join(" · ", partes) + " °C";
        }
        else sVa = "<color=" + gris + ">sin sondas (D18 listo para 4)</color>";
        Poner(txtSensores,
            "<color=" + gris + ">ABAJO  </color> " + sAb + "\n" +
            "<color=" + gris + ">ARRIBA </color> " + sAr + "\n" +
            "<color=" + gris + ">AFUERA </color> " + sAf + fuente + "\n" +
            "<color=" + gris + ">VARILLA</color> " + sVa);

        // ── etapas de la decisión (mismas reglas que decidir() en el firmware) ──
        string e1, e2, e3; int k1 = -1, k2 = -1, k3 = -1;
        if (!con) { e1 = "1. ¿Necesita?  —"; e2 = "2. ¿Seca el aire de afuera?  —"; e3 = "3. Decisión:  sin datos de la placa"; }
        else
        {
            bool ventilaba = l.estado == "ventilando";
            float umbral = ventilaba ? 67f : 70f;
            bool porHR = abOk && l.abajo.HR > umbral;
            bool porCapas = abOk && arOk && l.arriba.T - l.abajo.T > 4f;
            bool necesita = porHR || porCapas;
            k1 = !abOk ? -1 : necesita ? 1 : 0;
            string si = "<color=" + EstiloSilo.HexAmbar + "><b>SÍ</b></color>", no = "<color=" + EstiloSilo.HexVerde + "><b>NO</b></color>";
            e1 = "1. ¿Necesita?  " + (!abOk ? "— sin sensor abajo"
                 : necesita ? si + (porHR ? " · HR abajo " + F(l.abajo.HR, "0") + " % > " + F(umbral, "0") + " %" : " · arriba +" + F(l.arriba.T - l.abajo.T, "0.0") + " °C")
                 : no + " · HR abajo " + F(l.abajo.HR, "0") + " % (desde " + F(umbral, "0") + " %)");
            bool sirve = false;
            if (!abOk || !afOk) e2 = "2. ¿Seca el aire de afuera?  — sin dato: no ventila sola";
            else
            {
                float haAf = AH(l.afuera.T, l.afuera.HR), haLim = AH(l.abajo.T, l.abajo.HR) - 1f, roc = Rocio(l.afuera.T, l.afuera.HR);
                bool seca = haAf < haLim, sinCondensar = l.abajo.T > roc + 2f;
                sirve = seca && sinCondensar;
                k2 = seca ? 1 : 0; k3 = sinCondensar ? 1 : 0;
                string siV = "<color=" + EstiloSilo.HexVerde + "><b>SÍ</b></color>", noA = "<color=" + EstiloSilo.HexAmbar + "><b>NO</b></color>";
                e2 = "2. ¿Seca el aire de afuera?  " + (sirve ? siV + " · agua " + F(haAf, "0.0") + " < " + F(haLim, "0.0") + " g/m³"
                     : !seca ? noA + " · agua afuera " + F(haAf, "0.0") + ", hace falta < " + F(haLim, "0.0")
                     : noA + " · condensaría: grano " + F(l.abajo.T, "0.0") + " °C, rocío + 2 = " + F(roc + 2f, "0.0"));
            }
            string dec;
            if (puerta) dec = "<color=" + EstiloSilo.HexRojo + "><b>FRENADO</b></color> · la puerta está abierta";
            else if (l.persona == 1) dec = "<color=" + EstiloSilo.HexRojo + "><b>FRENADO</b></color> · hay una persona dentro";
            else if (l.modo == "manual") dec = "<color=" + EstiloSilo.HexCian + "><b>MANUAL " + l.duty + " %</b></color> · lo pediste vos";
            else if (necesita && sirve) dec = "<color=" + EstiloSilo.HexCian + "><b>VENTILA</b></color> · necesita y el aire seca";
            else if (necesita) dec = "<color=" + EstiloSilo.HexAmbar + "><b>ESPERA</b></color> · el aire de afuera mojaría";
            else dec = "<color=" + EstiloSilo.HexVerde + "><b>NO VENTILA</b></color> · el grano está bien";
            e3 = "3. Decisión:  " + dec;
        }
        Poner(txtEtapas, e1 + "\n" + e2 + "\n" + e3);
        // 🆕 06/12: pestaña SILO = la decisión en grande donde estaban los botones; PRUEBAS = los botones
        bool enSilo = pestanaActual == 1;
        if (txtResumen != null)
        {
            txtResumen.gameObject.SetActive(enSilo);
            if (enSilo) Poner(txtResumen, e3.StartsWith("3. Decisión:  ") ? e3.Substring(14) : e3);
        }
        // 06/12 09:15: barras, fichas y la ronda dentro de la consola
        PintarBarra(0, abOk, abOk ? l.abajo : null, true);
        PintarBarra(1, arOk, arOk ? l.arriba : null, true);
        PintarBarra(2, afOk, afOk ? l.afuera : null, false);
        PintarFicha(0, k1, false, "¿HACE FALTA?");
        PintarFicha(1, k2, true, "¿AFUERA SECA?");
        PintarFicha(2, k3, true, "¿SIN ROCÍO?");
        bool enRonda = pestanaActual == 3;
        foreach (var g in soloSiloPruebas) if (g != null && g.activeSelf == enRonda) g.SetActive(!enRonda);
        if (RondaOperario.Instancia != null) RondaOperario.Instancia.Acoplar(transform, enRonda);
        foreach (var r in rotulosPruebas) if (r != null) r.gameObject.SetActive(!enSilo);

        // ── botones ──
        var bm = BotonesMano.Instancia;
        string idElegido = !con ? null : l.modo == "auto" ? "auto" : (l.duty == 0 || l.duty == 30 || l.duty == 60 || l.duty == 100) ? l.duty.ToString() : null;
        foreach (var b in botones)
        {
            b.raiz.gameObject.SetActive(Visible(b));   // 🆕 06/12
            if (b.pestana == 0)
            {
                bool act = (b.id == "tab_silo" && pestanaActual == 1) || (b.id == "tab_pruebas" && pestanaActual == 2) || (b.id == "tab_ronda" && pestanaActual == 3);
                EstiloSilo.Pintar(b.cara, act ? Color.Lerp(new Color(0.13f, 0.27f, 0.36f, 1f), b.acento, 0.6f) : new Color(0.10f, 0.20f, 0.27f, 1f), b.mpbCara);
                EstiloSilo.Pintar(b.borde, act ? EstiloSilo.Tinta : b.acento, b.mpbBorde);
                b.txt.color = act ? new Color(0.03f, 0.08f, 0.10f, 1f) : EstiloSilo.Tinta;
                b.empuje = Mathf.MoveTowards(b.empuje, 0f, Time.deltaTime * 6f);
                b.raiz.localPosition = new Vector3(b.x, b.y, b.empuje * 0.006f);
                continue;
            }
            bool prueba = EsDePrueba(b.id);
            b.habilitado = prueba ? bm != null : con && (!puerta || b.id == "auto" || b.id == "cerrar");
            b.elegido = prueba
                ? bm != null && ((b.id == "verde" && bm.LedVerde) || (b.id == "rojo" && bm.LedRojo) || (b.id == "navidad" && bm.NavidadSonando))
                : b.id == idElegido || (con && b.id == "abrir" && l.compuerta > 10) || (con && b.id == "cerrar" && l.compuerta <= 10);
            Color cara = !b.habilitado ? new Color(0.10f, 0.15f, 0.18f, 1f)
                       : b.elegido ? Color.Lerp(new Color(0.13f, 0.27f, 0.36f, 1f), b.acento, 0.55f)
                       : new Color(0.13f, 0.27f, 0.36f, 1f);
            Color borde = !b.habilitado ? new Color(0.25f, 0.30f, 0.33f, 1f) : b.elegido ? EstiloSilo.Tinta : b.acento;
            EstiloSilo.Pintar(b.cara, cara, b.mpbCara);
            EstiloSilo.Pintar(b.borde, borde, b.mpbBorde);
            b.txt.color = !b.habilitado ? new Color(0.45f, 0.52f, 0.56f, 1f) : b.elegido ? new Color(0.03f, 0.08f, 0.10f, 1f) : EstiloSilo.Tinta;
            b.empuje = Mathf.MoveTowards(b.empuje, 0f, Time.deltaTime * 6f);
            b.raiz.localPosition = new Vector3(b.x, b.y, b.empuje * 0.006f);
        }

        // ── pie ──
        string s; Color cp;
        string avisoBm = bm != null ? bm.UltimoAviso : null;
        if (aviso != null && Time.time < avisoHasta) { s = aviso; cp = avisoColor; }
        else if (avisoBm != null) { s = avisoBm; cp = bm.UltimoFueError ? EstiloSilo.Ambar : EstiloSilo.Verde; }
        else if (!con) { s = "Sin datos de la placa: revisá el puente USB o la WiFi SiloSeguro"; cp = EstiloSilo.Ambar; }
        else if (puerta) { s = "PUERTA ABIERTA · ventilador y compuerta frenados por la puerta"; cp = EstiloSilo.Rojo; }
        else if (LineaIA(out var sIA, out var cIA)) { s = sIA; cp = cIA; }
        else { s = "Dedo: tocar · barra de abajo: mover"; cp = EstiloSilo.Gris; }   // 🆕 05/12 (noche)
        Poner(pie, s); pie.color = cp;
        EstiloSilo.Pintar(bordePanel, !con || L.Marca != null ? EstiloSilo.Ambar : puerta ? EstiloSilo.Rojo : EstiloSilo.Gris, mpbPanel);
    }
}

// 🆕 05/12 17:30 · PANEL DE CONTROL del silo en el visor, tipo consola de planta (pedido de Daniel: «más profesional,
// tipo ya para control»). Va apoyado delante del silo, inclinado hacia quien mira, y muestra en un vistazo:
//   · PUERTA      CERRADA ✔ / ABIERTA ✖ — es el ENCLAVAMIENTO por cable: no se puede abrir ni anular desde el visor
//                 (a propósito: la seguridad la da el cable). Con la puerta abierta los botones quedan bloqueados.
//   · VENTILADOR  N % · AUTOMÁTICO / MANUAL     · COMPUERTA  N° · ABIERTA / CERRADA
//   · Botones del ventilador: AUTO · 0 % · 30 % · 60 % · 100 %   · Botones de la compuerta: ABRIR · CERRAR
// Se aprietan con la PUNTA DEL DEDO ÍNDICE (manos) o con la PUNTA DEL CONTROL, entrando al botón desde adelante.
// En el Editor: clic del mouse. Servo y ventilador van separados (firmware 17:10, COMPUERTA_CON_VENTILADOR 0).
// Órdenes: manual dura 2 min en la placa → se renueva cada 90 s mientras quede elegida; el servo dura 30 s → se
// renueva cada 25 s mientras la compuerta quede ABIERTA. Si otro (la palanca, el tablero) vuelve a automático, deja
// de renovar. Si se abre la puerta: vuelve a automático UNA vez y no manda nada más.
// La IA no toca este panel. Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public class PanelControl : MonoBehaviour
{
    [Tooltip("Metros desde el borde del silo hacia quien mira")] public float delante = 0.16f;
    [Tooltip("Altura del centro del panel sobre la base del silo")] public float altura = 0.07f;
    [Tooltip("Inclinación de consola: 0 = parado, 90 = acostado")] public float inclinacion = 50f;
    [Tooltip("Cada cuánto se renueva la orden manual (la placa la suelta a los 120 s)")] public float renovarManual = 90f;
    [Tooltip("Cada cuánto se renueva la compuerta abierta (la placa la suelta a los 30 s)")] public float renovarServo = 25f;

    const float Ancho = 0.48f, Alto = 0.30f;

    class Boton
    {
        public string id, texto; public float x, y, w, h;
        public Transform raiz; public Renderer cara, borde; public TextMesh txt;
        public MaterialPropertyBlock mpbCara, mpbBorde;
        public bool habilitado = true, elegido; public float empuje, ultimo = -9f;
    }
    class Tile { public TextMesh rotulo, valor, detalle; public Renderer barra; public MaterialPropertyBlock mpb; }

    SiloWebSocket silo; RayosX rayos; OVRCameraRig rig;
    readonly List<Boton> botones = new List<Boton>();
    Tile tPuerta, tVent, tComp;
    TextMesh enLinea, pie;
    Renderer bordePanel; MaterialPropertyBlock mpbPanel;
    OVRHand[] manos = new OVRHand[0]; float proximaBusqueda;
    readonly int[] armado = { -1, -1, -1, -1 };

    int dutyRenovar = -1; float proxManual, ultimaOrden = -9f;
    bool compAbierta; float proxServo;
    bool puertaAntes;
    string aviso; float avisoHasta;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        // 🗄️ 05/12 18:15: apagado por Daniel («hay 2 tablas de control… quita la primera»). El ventilador y la
        // compuerta pasaron a los botones de mano (BotonesMano). Para volver a verlo, borrar este return.
        return;
    }

    void Start()
    {
        silo = FindAnyObjectByType<SiloWebSocket>();
        rayos = FindAnyObjectByType<RayosX>();
        rig = FindAnyObjectByType<OVRCameraRig>();
        Construir();
        Colocar(true);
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

    TextMesh Txt(string nombre, float x, float y, float alto, TextAnchor a, string s, Color c, Transform padre = null)
    {
        var t = EstiloSilo.Texto(padre != null ? padre : transform, nombre, new Vector3(x, y, 0f), alto, a,
            a == TextAnchor.MiddleCenter || a == TextAnchor.UpperCenter ? TextAlignment.Center : a == TextAnchor.MiddleRight || a == TextAnchor.UpperRight ? TextAlignment.Right : TextAlignment.Left);
        t.text = s; t.color = c;
        return t;
    }

    void Construir()
    {
        var cabeza = new Color(0.07f, 0.16f, 0.22f, 0.95f);
        var tarjeta = new Color(0.10f, 0.22f, 0.30f, 0.92f);
        mpbPanel = new MaterialPropertyBlock();
        bordePanel = Rect("Borde", 0f, 0f, Ancho + 0.008f, Alto + 0.008f, 0.006f, EstiloSilo.Gris, mpbPanel, EstiloSilo.OrdenBorde);
        Rect("Fondo", 0f, 0f, Ancho, Alto, 0.005f, new Color(0.04f, 0.11f, 0.15f, 0.96f), new MaterialPropertyBlock(), EstiloSilo.OrdenBorde);
        Rect("Cabecera", 0f, 0.13f, Ancho, 0.04f, 0.004f, cabeza, new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        Rect("Raya", 0f, 0.1095f, Ancho, 0.002f, 0.003f, EstiloSilo.Cian, new MaterialPropertyBlock(), EstiloSilo.OrdenRaya);
        Txt("Titulo", -0.225f, 0.13f, EstiloSilo.AltoMinimo, TextAnchor.MiddleLeft, "<b>PANEL DE CONTROL</b>  ·  SILO SEGURO", EstiloSilo.Tinta);
        enLinea = Txt("En linea", 0.225f, 0.13f, EstiloSilo.AltoMinimo, TextAnchor.MiddleRight, "", EstiloSilo.Gris);

        tPuerta = NuevaTile("PUERTA", -0.157f, tarjeta);
        tVent   = NuevaTile("VENTILADOR", 0f, tarjeta);
        tComp   = NuevaTile("COMPUERTA", 0.157f, tarjeta);

        Txt("Rotulo vent", -0.225f, 0.012f, EstiloSilo.AltoMinimo, TextAnchor.MiddleLeft, "VENTILADOR", EstiloSilo.Gris);
        string[] ids = { "auto", "0", "30", "60", "100" };
        string[] tx = { "AUTO", "0 %", "30 %", "60 %", "100 %" };
        for (int i = 0; i < 5; i++) NuevoBoton(ids[i], tx[i], -0.184f + i * 0.092f, -0.025f, 0.084f, 0.045f);

        Txt("Rotulo comp", -0.225f, -0.082f, EstiloSilo.AltoMinimo, TextAnchor.MiddleLeft, "COMPUERTA", EstiloSilo.Gris);
        NuevoBoton("abrir", "ABRIR", 0.009f, -0.082f, 0.13f, 0.04f);
        NuevoBoton("cerrar", "CERRAR", 0.155f, -0.082f, 0.13f, 0.04f);

        pie = Txt("Pie", 0f, -0.128f, EstiloSilo.AltoMinimo, TextAnchor.MiddleCenter, "", EstiloSilo.Gris);
    }

    Tile NuevaTile(string rotulo, float x, Color fondo)
    {
        var t = new Tile { mpb = new MaterialPropertyBlock() };
        Rect("Tile " + rotulo, x, 0.065f, 0.148f, 0.075f, 0.004f, fondo, new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        t.barra = Rect("Barra " + rotulo, x - 0.071f, 0.065f, 0.006f, 0.075f, 0.003f, EstiloSilo.Gris, t.mpb, EstiloSilo.OrdenRaya);
        t.rotulo = Txt("Rotulo " + rotulo, x - 0.06f, 0.091f, EstiloSilo.AltoMinimo * 0.85f, TextAnchor.MiddleLeft, rotulo, EstiloSilo.Gris);
        t.valor = Txt("Valor " + rotulo, x - 0.06f, 0.064f, EstiloSilo.AltoDetalle * 1.1f, TextAnchor.MiddleLeft, "—", EstiloSilo.Tinta);
        t.detalle = Txt("Detalle " + rotulo, x - 0.06f, 0.039f, EstiloSilo.AltoMinimo * 0.8f, TextAnchor.MiddleLeft, "", EstiloSilo.Gris);
        return t;
    }

    void NuevoBoton(string id, string texto, float x, float y, float w, float h)
    {
        var b = new Boton { id = id, texto = texto, x = x, y = y, w = w, h = h, mpbCara = new MaterialPropertyBlock(), mpbBorde = new MaterialPropertyBlock() };
        b.raiz = new GameObject("Boton " + id).transform;
        b.raiz.SetParent(transform, false);
        b.raiz.localPosition = new Vector3(x, y, 0f);
        b.borde = Rect("Borde", 0f, 0f, w + 0.004f, h + 0.004f, 0.0025f, EstiloSilo.Gris, b.mpbBorde, EstiloSilo.OrdenFondo, b.raiz);
        b.cara = Rect("Cara", 0f, 0f, w, h, 0.002f, new Color(0.13f, 0.27f, 0.36f, 1f), b.mpbCara, EstiloSilo.OrdenRaya, b.raiz);
        b.txt = Txt("Texto", 0f, 0f, EstiloSilo.AltoMinimo * 1.05f, TextAnchor.MiddleCenter, "<b>" + texto + "</b>", EstiloSilo.Tinta, b.raiz);
        botones.Add(b);
    }

    // ───────────────────────────── cada frame ─────────────────────────────

    LecturaSilo L => silo != null ? silo.ultima : null;
    bool Conectado => silo != null && silo.conectado && L != null;
    bool Puerta => L != null && L.puerta == 1;

    void Update()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();

        // La puerta le gana a todo: al abrirse, vuelve a automático UNA vez y deja de renovar.
        bool p = Puerta;
        if (p && !puertaAntes)
        {
            if ((dutyRenovar >= 0 || compAbierta) && Conectado) { silo.Automatico(); silo.Servo(0); }
            dutyRenovar = -1; compAbierta = false;
        }
        puertaAntes = p;

        // Si otro volvió a automático (palanca, tablero), deja de renovar el manual.
        if (dutyRenovar >= 0 && L != null && L.modo == "auto" && Time.time - ultimaOrden > 6f) dutyRenovar = -1;
        if (dutyRenovar >= 0 && !p && Conectado && Time.time >= proxManual) { silo.Manual(dutyRenovar); proxManual = Time.time + renovarManual; }
        if (compAbierta && !p && Conectado && Time.time >= proxServo) { silo.Servo(90); proxServo = Time.time + renovarServo; }

        Tocar();
        ClicMouse();
        Pintar();
    }

    void LateUpdate() { Colocar(false); }

    // 05/12 18:00: delante de QUIEN MIRA, a la altura de las manos, inclinado como una consola.
    // Antes iba pegado al silo virtual, y si el gemelo quedó guardado en otro lugar de la sala el panel no se veía.
    // Sigue el giro de la cabeza solo cuando te das vuelta más de 40°, así no se escapa mientras lo apretás.
    Vector3 haciaFijo; bool hayHacia;
    void Colocar(bool deUna)
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 ojos = cam.transform.position;
        Vector3 mira = cam.transform.forward; mira.y = 0f;
        if (mira.sqrMagnitude < 1e-4f) mira = Vector3.forward;
        mira.Normalize();
        if (!hayHacia || deUna || Vector3.Angle(haciaFijo, mira) > 40f) { haciaFijo = mira; hayHacia = true; }
        Vector3 hacia = haciaFijo;
        Vector3 objetivo = ojos + hacia * 0.45f + Vector3.up * -0.32f;
        transform.position = deUna ? objetivo : Vector3.Lerp(transform.position, objetivo, Time.deltaTime * 3f);
        // +Z mira al silo (el texto se lee desde -Z); +inclinación tira la cara hacia arriba.
        Quaternion q = Quaternion.LookRotation(hacia, Vector3.up) * Quaternion.Euler(inclinacion, 0f, 0f);
        transform.rotation = deUna ? q : Quaternion.Slerp(transform.rotation, q, Time.deltaTime * 3f);
    }

    // ───────────────────────────── apretar ─────────────────────────────

    bool Punto(int i, out Vector3 p)
    {
        p = Vector3.zero;
        if (i < 2)
        {
            var c = i == 0 ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            if (rig == null || !OVRInput.IsControllerConnected(c)) return false;
            var a = i == 0 ? rig.leftControllerAnchor : rig.rightControllerAnchor;
            if (a == null) return false;
            p = a.position + a.forward * 0.03f;
            return true;
        }
        if (Time.time >= proximaBusqueda) { manos = FindObjectsByType<OVRHand>(); proximaBusqueda = Time.time + 2f; }
        var lado = i == 2 ? OVRPlugin.Hand.HandLeft : OVRPlugin.Hand.HandRight;
        foreach (var m in manos)
        {
            if (m == null || !m.IsTracked || m.GetHand() != lado) continue;
            var sk = m.GetComponent<OVRSkeleton>();
            var punta = sk != null ? PuntaIndice(sk) : null;
            if (punta == null) return false;
            p = punta.position;
            return true;
        }
        return false;
    }

    static Transform PuntaIndice(OVRSkeleton sk)
    {
        if (sk == null || !sk.IsInitialized) return null;
        var tipo = sk.GetSkeletonType();
        var id = (tipo == OVRSkeleton.SkeletonType.XRHandLeft || tipo == OVRSkeleton.SkeletonType.XRHandRight)
            ? OVRSkeleton.BoneId.XRHand_IndexTip : OVRSkeleton.BoneId.Hand_IndexTip;
        var huesos = sk.Bones;
        if (huesos == null) return null;
        for (int i = 0; i < huesos.Count; i++) if (huesos[i] != null && huesos[i].Id == id) return huesos[i].Transform;
        return null;
    }

    int BotonEn(Vector3 local, float margen)
    {
        for (int k = 0; k < botones.Count; k++)
        {
            var b = botones[k];
            if (Mathf.Abs(local.x - b.x) <= b.w * 0.5f + margen && Mathf.Abs(local.y - b.y) <= b.h * 0.5f + margen) return k;
        }
        return -1;
    }

    // Se arma cuando la punta está DELANTE del botón (z < -2 cm) y se dispara al llegar a la cara (z > -0,4 cm).
    void Tocar()
    {
        for (int i = 0; i < 4; i++)
        {
            if (!Punto(i, out var p)) { armado[i] = -1; continue; }
            Vector3 lp = transform.InverseTransformPoint(p);
            int k = BotonEn(lp, 0.008f);
            if (k < 0 || lp.z < -0.12f) { armado[i] = -1; continue; }
            if (lp.z < -0.02f) { armado[i] = k; continue; }
            if (armado[i] == k && lp.z > -0.004f)
            {
                armado[i] = -1;
                Apretar(botones[k]);
                if (i < 2) Vibrar(i == 0 ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch);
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

    float vibrarHasta = -1f; OVRInput.Controller vibrando;
    void Vibrar(OVRInput.Controller c)
    {
        OVRInput.SetControllerVibration(0.5f, 0.5f, c); vibrando = c; vibrarHasta = Time.time + 0.08f;
    }

    void Apretar(Boton b)
    {
        if (Time.time - b.ultimo < 0.35f) return;
        b.ultimo = Time.time; b.empuje = 1f;
        if (!Conectado) { Avisar("sin conexión con la placa: no se mandó"); return; }
        if (Puerta && b.id != "auto" && b.id != "cerrar") { Avisar("puerta abierta: bloqueado por seguridad"); return; }
        ultimaOrden = Time.time;
        switch (b.id)
        {
            case "auto": silo.Automatico(); dutyRenovar = -1; Avisar("ventilador en automático (manda la regla)"); break;
            case "abrir": silo.Servo(90); compAbierta = true; proxServo = Time.time + renovarServo; break;
            case "cerrar": silo.Servo(0); compAbierta = false; break;
            default:
                int duty = int.Parse(b.id);
                silo.Manual(duty); dutyRenovar = duty; proxManual = Time.time + renovarManual;
                break;
        }
    }

    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 4f; }

    void OnApplicationPause(bool pausa)
    {
        if (!pausa || silo == null || !silo.conectado) return;
        if (dutyRenovar >= 0) silo.Automatico();
        if (compAbierta) silo.Servo(0);
        dutyRenovar = -1; compAbierta = false;
    }

    // ───────────────────────────── se ve ─────────────────────────────

    static void Poner(TextMesh t, string s) { if (t != null && t.text != s) t.text = s; }

    void PintarTile(Tile t, string valor, string detalle, Color c)
    {
        Poner(t.valor, "<b>" + valor + "</b>"); t.valor.color = c;
        Poner(t.detalle, detalle);
        EstiloSilo.Pintar(t.barra, c, t.mpb);
    }

    void Pintar()
    {
        if (vibrarHasta > 0f && Time.time >= vibrarHasta) { OVRInput.SetControllerVibration(0f, 0f, vibrando); vibrarHasta = -1f; }
        var l = L; bool con = Conectado, puerta = Puerta;

        Poner(enLinea, con ? "<color=" + EstiloSilo.HexVerde + ">•</color> EN LÍNEA" : "<color=" + EstiloSilo.HexRojo + ">•</color> SIN CONEXIÓN");

        if (!con) { PintarTile(tPuerta, "—", "sin dato", EstiloSilo.Gris); PintarTile(tVent, "—", "sin dato", EstiloSilo.Gris); PintarTile(tComp, "—", "sin dato", EstiloSilo.Gris); }
        else
        {
            if (puerta) PintarTile(tPuerta, "ABIERTA", "enclavamiento activo", EstiloSilo.Rojo);
            else PintarTile(tPuerta, "CERRADA", "enclavamiento listo", EstiloSilo.Verde);
            bool manual = l.modo == "manual";
            Color cv = l.duty > 0 ? (manual ? EstiloSilo.Cian : EstiloSilo.Ambar) : EstiloSilo.Verde;
            PintarTile(tVent, l.duty > 0 ? l.duty + " %" : "APAGADO", manual ? "manual · vuelve solo en 2 min" : "automático · manda la regla", cv);
            PintarTile(tComp, l.compuerta + "°", l.compuerta > 10 ? "abierta" : "cerrada", l.compuerta > 10 ? EstiloSilo.Cian : EstiloSilo.Gris);
        }

        string idElegido = !con ? null : l.modo == "auto" ? "auto" : (l.duty == 0 || l.duty == 30 || l.duty == 60 || l.duty == 100) ? l.duty.ToString() : null;
        foreach (var b in botones)
        {
            b.habilitado = con && (!puerta || b.id == "auto" || b.id == "cerrar");
            b.elegido = b.id == idElegido || (con && b.id == "abrir" && l.compuerta > 10) || (con && b.id == "cerrar" && l.compuerta <= 10);
            Color cara = !b.habilitado ? new Color(0.10f, 0.15f, 0.18f, 1f)
                       : b.elegido ? (b.id == "auto" || b.id == "cerrar" ? new Color(0.12f, 0.42f, 0.28f, 1f) : new Color(0.10f, 0.40f, 0.50f, 1f))
                       : new Color(0.13f, 0.27f, 0.36f, 1f);
            Color borde = !b.habilitado ? new Color(0.25f, 0.30f, 0.33f, 1f) : b.elegido ? EstiloSilo.Tinta : EstiloSilo.Gris;
            EstiloSilo.Pintar(b.cara, cara, b.mpbCara);
            EstiloSilo.Pintar(b.borde, borde, b.mpbBorde);
            b.txt.color = b.habilitado ? EstiloSilo.Tinta : new Color(0.45f, 0.52f, 0.56f, 1f);
            b.empuje = Mathf.MoveTowards(b.empuje, 0f, Time.deltaTime * 6f);
            b.raiz.localPosition = new Vector3(b.x, b.y, b.empuje * 0.006f);
        }

        string s; Color cp;
        if (aviso != null && Time.time < avisoHasta) { s = aviso; cp = EstiloSilo.Ambar; }
        else if (!con) { s = "Sin datos de la placa: revisá el puente USB o la WiFi SiloSeguro"; cp = EstiloSilo.Ambar; }
        else if (puerta) { s = "PUERTA ABIERTA · ventilador y compuerta bloqueados por cable"; cp = EstiloSilo.Rojo; }
        else { s = "Tocá un botón con la punta del dedo o del control"; cp = EstiloSilo.Gris; }
        Poner(pie, s); pie.color = cp;
        EstiloSilo.Pintar(bordePanel, con ? (puerta ? EstiloSilo.Rojo : EstiloSilo.Gris) : EstiloSilo.Ambar, mpbPanel);
    }
}

// 🆕 05/12 (noche) · AGARRAR UN PANEL, como las ventanas de Meta. Daniel, con el visor puesto: «los paneles no
// tienen que seguir la cabeza: tienen que quedar fijos en el mundo, y cada uno con una barra para agarrarlo».
//   · Cada panel lleva una BARRA clara y redondeada, justo debajo de su borde inferior (≈ 65 % del ancho).
//   · Control: GRIP (botón del costado) con la punta del control a menos de 8 cm de la barra.
//   · Mano: PELLIZCO índice + pulgar con la punta del índice a menos de 8 cm de la barra.
//     Solo se agarra si el grip / el pellizco EMPIEZA cerca de la barra, y nunca desde la zona de los botones
//     (la punta tiene que estar a menos de 2 cm por encima del borde de abajo del panel).
//   · Mientras se agarra: el panel sigue a la mano con el mismo desfase del agarre, gira solo en Y para mirar a
//     la cabeza y la barra se pone cian. Al soltar queda FIJO en el mundo, ahí.
//   · Mientras un panel se arrastra (y 0,35 s después de soltarlo) ningún panel aprieta botones: Ocupado.
//   · Al arrancar, el panel se acomoda delante durante 1,5 s (lo hace el panel mientras Fijo sea false) y queda
//     fijo. Mantener apretado el botón de Meta (recentrar) los vuelve a poner a todos delante.
// No choca con: PalancaSilo (grip / pellizco cerca de SU bolita: si la bolita está a 8 cm, gana la palanca),
// ControlesPrueba (A/B/X/Y y gatillo derecho), PerillaVentilador (joystick derecho), GemeloBalde (joystick
// izquierdo y gatillo derecho). Las puntas salen de DedosSilo (la misma lectura que aprieta los botones).
// No manda NADA a la placa. Materiales creados por código (Sprites/Default, como EstiloSilo): sin .mat nuevo.
using UnityEngine;

public class AgarrarPanel : MonoBehaviour
{
    [Tooltip("Distancia máxima de la punta (control o índice) a la barra para agarrarla")] public float radioAgarre = 0.08f;
    [Tooltip("Segundos que el panel se acomoda delante al arrancar, antes de quedar fijo")] public float ubicarDurante = 1.5f;

    const float AltoBarra = 0.012f, Hueco = 0.014f, ParteDelAncho = 0.65f;
    static readonly Color Quieta = EstiloSilo.Gris, Cerca = EstiloSilo.Tinta, Agarrada = EstiloSilo.Cian;

    // ───── lo que comparten todos los paneles ─────
    static readonly AgarrarPanel[] dueno = new AgarrarPanel[4];   // qué panel tiene agarrada cada punta (0-1 controles, 2-3 manos)
    static float soltadoA = -9f;
    // True = algún panel se está arrastrando o se soltó hace menos de 0,35 s: los paneles no aprietan botones.
    public static bool Ocupado
    {
        get
        {
            for (int i = 0; i < 4; i++) if (dueno[i] != null) return true;
            return Time.time < soltadoA + 0.35f;
        }
    }
    static OVRHand[] manos = new OVRHand[0]; static float proximaBusqueda;
    static int recentrados; static OVRDisplay suscritoA;
    // 06/12 10:15: InicioSilo lo llama al apretar «Iniciar gemelo digital»: los paneles se ubican delante, como al arrancar
    public static void RecentrarTodos() { recentrados++; }

    // En el editor, sin recarga de dominio, lo estático sobrevive de una prueba a otra: se limpia al dar Play.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reiniciar()
    {
        for (int i = 0; i < 4; i++) dueno[i] = null;
        soltadoA = -9f; manos = new OVRHand[0]; proximaBusqueda = 0f; recentrados = 0; suscritoA = null;
    }

    // ───── lo de este panel ─────
    // False = el panel todavía se acomoda delante de la cabeza (lo hace el panel en su LateUpdate). Después, fijo.
    public bool Fijo { get; private set; }
    public bool Arrastrando => agarradoPor >= 0;
    // True = alguien lo movió con la barra (PanelDecisiones deja de acompañar al silo si se calibra)
    public bool Movido { get; private set; }

    float anchoPanel = 0.4f, yBorde;
    Transform barra; Renderer rCentro, rIzq, rDer; MaterialPropertyBlock mpb;
    int agarradoPor = -1; float sinApretarDesde = -1f;
    Vector3 desfase; Quaternion inclinacion = Quaternion.identity;
    float ubicarHasta, brillo; int recentradosVistos;
    readonly bool[] antes = new bool[4];
    readonly Vector3[] ultimaBuena = new Vector3[4];
    Transform bolaPalanca; float proximaBola;

    // Lo agrega el panel: ancho del panel y la «y» local de su borde inferior (con el marco incluido).
    public static AgarrarPanel Agregar(GameObject panel, float ancho, float yBordeInferior)
    {
        var a = panel.GetComponent<AgarrarPanel>();
        if (a == null) a = panel.AddComponent<AgarrarPanel>();
        a.Medidas(ancho, yBordeInferior);
        return a;
    }

    // Si el panel cambia de alto (PanelDecisiones), la barra baja o sube con su borde.
    public void Medidas(float ancho, float yBordeInferior)
    {
        anchoPanel = ancho; yBorde = yBordeInferior;
        if (barra == null) Construir();
        Dibujar(brillo);
    }

    void Awake()
    {
        ubicarHasta = Time.time + ubicarDurante;
        recentradosVistos = recentrados;
    }

    void Construir()
    {
        barra = new GameObject("Barra para agarrar").transform;
        barra.SetParent(transform, false);
        mpb = new MaterialPropertyBlock();
        rCentro = EstiloSilo.Quad(barra, "Centro", 0f, Quieta, mpb, EstiloSilo.OrdenTexto);
        rIzq = Punta(barra, "Punta izq");
        rDer = Punta(barra, "Punta der");
    }

    // ───────────────────────────── cada frame ─────────────────────────────

    void LateUpdate()
    {
        Suscribir();
        if (recentrados != recentradosVistos)
        {   // recentrado (botón de Meta mantenido): todos los paneles vuelven delante, como al arrancar
            recentradosVistos = recentrados;
            Soltar(); Fijo = false; Movido = false;
            ubicarHasta = Mathf.Max(ubicarHasta, Time.time + 0.25f);   // si llega al arrancar, no acorta el 1,5 s
        }
        if (!Fijo && Time.time >= ubicarHasta) Fijo = true;

        if (InicioSilo.Oculto) { Soltar(); return; }   // 06/12 10:15: oculto = no se agarra nada
        DedosSilo.Actualizar();
        float k = Agarrar();
        DedosSilo.CortarVibracion();
        brillo = Mathf.MoveTowards(brillo, k, Time.deltaTime * 8f);
        Dibujar(brillo);
    }

    // Devuelve cómo se ve la barra: 0 quieta · 1 una punta cerca · 2 agarrada.
    float Agarrar()
    {
        float k = 0f;
        for (int i = 0; i < 4; i++)
        {
            bool hay = Leer(i, out Vector3 p, out bool aprieta);
            bool empezo = hay && aprieta && !antes[i];
            antes[i] = hay && aprieta;

            if (i == agarradoPor)
            {
                if (hay && aprieta) { sinApretarDesde = -1f; Seguir(p); }
                else
                {   // la mano parpadea un instante al pellizcar: 0,15 s de gracia antes de soltar
                    if (sinApretarDesde < 0f) sinApretarDesde = Time.time;
                    if (Time.time - sinApretarDesde > (i >= 2 ? 0.15f : 0f)) Soltar();
                }
                continue;
            }
            if (!Fijo || agarradoPor >= 0 || !hay) continue;
            float d = DistanciaBarra(p, out bool debajo);
            if (d > radioAgarre || !debajo) continue;
            k = 1f;
            if (empezo && dueno[i] == null && !PalancaCerca(p)) Tomar(i, p);
        }
        return agarradoPor >= 0 ? 2f : k;
    }

    // Punta i (0-1 controles, 2-3 manos): dónde está y si está apretando (grip o pellizco).
    bool Leer(int i, out Vector3 p, out bool aprieta)
    {
        p = DedosSilo.Punto[i]; aprieta = false;
        bool posOk = DedosSilo.Valido[i];
        if (i < 2)
        {   // DedosSilo ya miró que el control esté conectado y su ancla
            if (!posOk) return false;
            var c = i == 0 ? OVRInput.Controller.LTouch : OVRInput.Controller.RTouch;
            float g = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, c);
            aprieta = g > (agarradoPor == i ? 0.3f : 0.6f);   // histéresis, igual que la palanca
            return true;
        }
        if (Time.time >= proximaBusqueda) { manos = FindObjectsByType<OVRHand>(); proximaBusqueda = Time.time + 2f; }
        var lado = i == 2 ? OVRPlugin.Hand.HandLeft : OVRPlugin.Hand.HandRight;
        foreach (var m in manos)
        {
            if (m == null || !m.IsTracked || m.GetHand() != lado) continue;
            aprieta = m.GetFingerIsPinching(OVRHand.HandFinger.Index);
            if (posOk) ultimaBuena[i] = p;
            else if (agarradoPor == i) p = ultimaBuena[i];   // mientras se arrastra: la última punta buena (el panel no salta)
            else return false;
            return true;
        }
        return false;
    }

    // Distancia de la punta a la barra (al segmento de la barra). «debajo» = no viene de la zona de los botones.
    float DistanciaBarra(Vector3 p, out bool debajo)
    {
        Vector3 lp = transform.InverseTransformPoint(p);
        debajo = lp.y <= yBorde + 0.02f;
        float medio = AnchoBarra * 0.5f;
        Vector3 cerca = transform.TransformPoint(new Vector3(Mathf.Clamp(lp.x, -medio, medio), barra != null ? barra.localPosition.y : yBorde, 0f));
        return Vector3.Distance(p, cerca);
    }

    // La palanca (PalancaSilo) agarra con el mismo grip / pellizco a 8 cm de su bolita: ahí gana ella.
    bool PalancaCerca(Vector3 p)
    {
        if (bolaPalanca == null && Time.time >= proximaBola)
        {
            proximaBola = Time.time + 2f;
            var pal = FindAnyObjectByType<PalancaSilo>();
            if (pal != null) bolaPalanca = pal.transform.Find("Palanca (visual)/Pivote/Bola");
        }
        return bolaPalanca != null && Vector3.Distance(p, bolaPalanca.position) <= 0.08f;
    }

    void Tomar(int i, Vector3 p)
    {
        agarradoPor = i; dueno[i] = this; sinApretarDesde = -1f; Movido = true;
        Quaternion giro = Giro(p);
        desfase = Quaternion.Inverse(giro) * (transform.position - p);           // el desfase del agarre, sin el giro
        Vector3 f = transform.forward; f.y = 0f;
        Quaternion propio = f.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(f.normalized, Vector3.up) : giro;
        inclinacion = Quaternion.Inverse(propio) * transform.rotation;            // solo la inclinación (consola: 30°)
        if (i < 2) DedosSilo.Vibrar(i);
    }

    void Seguir(Vector3 p)
    {
        Vector3 objetivo = p + Giro(p) * desfase;
        Quaternion rot = Giro(objetivo) * inclinacion;                            // gira solo en Y hacia la cabeza
        float t = 1f - Mathf.Exp(-Time.deltaTime * 18f);                          // suaviza el temblor de la mano
        transform.SetPositionAndRotation(Vector3.Lerp(transform.position, objetivo, t), Quaternion.Slerp(transform.rotation, rot, t));
    }

    void Soltar()
    {
        if (agarradoPor < 0) return;
        if (agarradoPor < 2) DedosSilo.Vibrar(agarradoPor);
        if (dueno[agarradoPor] == this) dueno[agarradoPor] = null;
        agarradoPor = -1; sinApretarDesde = -1f; soltadoA = Time.time;
    }

    void OnDisable() => Soltar();

    // Giro en Y que mira desde la cabeza hacia x (el panel se lee desde -Z: su +Z apunta lejos de quien mira).
    Quaternion Giro(Vector3 x)
    {
        var cam = Camera.main;
        Vector3 d = cam != null ? x - cam.transform.position : transform.forward;
        d.y = 0f;
        if (d.sqrMagnitude < 0.0025f) { d = transform.forward; d.y = 0f; }       // pegado a la cabeza: no se gira
        if (d.sqrMagnitude < 1e-6f) d = Vector3.forward;
        return Quaternion.LookRotation(d.normalized, Vector3.up);
    }

    static void Suscribir()
    {
        var disp = OVRManager.display;
        if (disp == null || disp == suscritoA) return;
        disp.RecenteredPose += () => recentrados++;
        suscritoA = disp;
    }

    // ───────────────────────────── se ve ─────────────────────────────

    float AnchoBarra => Mathf.Max(0.06f, anchoPanel * ParteDelAncho);

    // k: 0 quieta (gris claro) · 1 una punta cerca (blanca y un poco más gruesa) · 2 agarrada (cian)
    void Dibujar(float k)
    {
        if (barra == null) return;
        float w = AnchoBarra, h = AltoBarra * (1f + 0.35f * Mathf.Clamp01(k));
        barra.localPosition = new Vector3(0f, yBorde - Hueco - AltoBarra * 0.5f, 0f);
        bool puntas = rIzq != null && rDer != null;
        float wc = puntas ? Mathf.Max(0.001f, w - h) : w;
        if (rCentro != null) rCentro.transform.localScale = new Vector3(wc, h, 1f);
        if (puntas)
        {
            rIzq.transform.localPosition = new Vector3(-wc * 0.5f, 0f, 0f); rIzq.transform.localScale = new Vector3(h, h, 1f);
            rDer.transform.localPosition = new Vector3(wc * 0.5f, 0f, 0f); rDer.transform.localScale = new Vector3(h, h, 1f);
        }
        Color c = k <= 1f ? Color.Lerp(Quieta, Cerca, k) : Color.Lerp(Cerca, Agarrada, k - 1f);
        c.a = 1f;   // opaca: las puntas redondas se pisan con el centro sin que se note
        EstiloSilo.Pintar(rCentro, c, mpb);
        EstiloSilo.Pintar(rIzq, c, mpb);
        EstiloSilo.Pintar(rDer, c, mpb);
    }

    // Las puntas redondas de la barra: un quad con un disco dibujado por código.
    static Material matDisco; static bool discoBuscado;
    static Material MaterialDisco
    {
        get
        {
            if (discoBuscado) return matDisco;
            discoBuscado = true;
            var sh = Shader.Find("Sprites/Default");
            if (sh == null) return null;
            const int N = 64;
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float a = Mathf.Clamp01((1f - Mathf.Sqrt(dx * dx + dy * dy)) * N * 0.5f);   // borde suave de 1 píxel
                    px[y * N + x] = new Color32(255, 255, 255, (byte)(a * 255));
                }
            tex.SetPixels32(px); tex.Apply();
            matDisco = new Material(sh) { name = "Barra punta (código)", mainTexture = tex, color = Color.white };
            return matDisco;
        }
    }

    static Renderer Punta(Transform padre, string nombre)
    {
        var m = MaterialDisco;
        if (m == null) return null;   // sin shader: la barra queda rectangular, igual se agarra
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        var col = q.GetComponent<Collider>(); if (col != null) Destroy(col);
        q.name = nombre;
        q.transform.SetParent(padre, false);
        var r = q.GetComponent<Renderer>();
        r.sharedMaterial = m;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
        r.sortingOrder = EstiloSilo.OrdenTexto;
        return r;
    }
}

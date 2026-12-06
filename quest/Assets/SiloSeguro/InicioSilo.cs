// 🆕 06/12 10:15 · PANTALLA DE INICIO (pedido de Daniel): al abrir la app solo hay UN botón, «INICIAR GEMELO
// DIGITAL», con un ícono de silo con sus capas (los rayos X). Debajo se va validando la conexión: la placa (8081) y
// la IA (8082). Mientras tanto todo lo demás ya corre (se conecta, cuenta, recibe datos) pero no se ve ni se puede
// tocar. Al apretarlo aparece todo lo de siempre y el botón queda chico, con «OCULTAR» / «MOSTRAR», para volver
// a esconderlo. Se aprieta con el dedo (o la punta del control), con un clic en el Editor o con la tecla G.
// Cómo oculta: apaga los Renderer de las piezas del silo cada frame (no las desactiva: así siguen conectadas) y al
// mostrar devuelve el estado que tenían. Mientras está oculto, las piezas que mandan órdenes no leen toques,
// palancas ni joysticks (miran InicioSilo.Oculto). Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DefaultExecutionOrder(10000)]   // corre después de los paneles: su LateUpdate apaga lo que ellos prendieron
public class InicioSilo : MonoBehaviour
{
    public static bool Oculto = true;   // lo leen los paneles, la palanca, la perilla, el gemelo y los controles

    [Tooltip("Metros delante de los ojos")] public float distancia = 0.55f;
    [Tooltip("Metros por debajo de los ojos")] public float abajo = 0.12f;

    const float AnchoG = 0.30f, AltoG = 0.20f;          // la tarjeta grande (inicio)
    const float BW = 0.24f, BH = 0.062f, BY = 0.012f;    // el botón grande
    const float AnchoC = 0.13f, AltoC = 0.05f;           // el botón chico (después de iniciar)

    Transform grande, chico;
    TextMesh txtEstado, txtChico;
    Renderer caraBoton, caraChico, bordeChico;
    MaterialPropertyBlock mpbCara = new MaterialPropertyBlock(), mpbChico = new MaterialPropertyBlock(), mpbBordeChico = new MaterialPropertyBlock();
    readonly Renderer[] capas = new Renderer[3]; readonly MaterialPropertyBlock[] mpbCapas = new MaterialPropertyBlock[3];
    readonly int[] armado = { -1, -1, -1, -1 };
    bool iniciado, ubicado; float desde, empuje;
    SiloWebSocket silo;

    readonly List<Renderer> apagados = new List<Renderer>();   // los que apagó esta pieza (para devolverlos)
    readonly List<Transform> raices = new List<Transform>(); float proximaBusqueda;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        Oculto = true;
        if (FindAnyObjectByType<InicioSilo>() != null) return;
        new GameObject("Inicio del silo").AddComponent<InicioSilo>();
    }

    void Start()
    {
        desde = Time.time;
        silo = FindAnyObjectByType<SiloWebSocket>();
        Construir();
    }

    // ───────────── se arma ─────────────

    Renderer Rect(Transform padre, string n, float x, float y, float w, float h, float z, Color c, MaterialPropertyBlock mpb, int orden)
    {
        var r = EstiloSilo.Quad(padre, n, z, c, mpb, orden);
        if (r == null) return null;
        r.transform.localPosition = new Vector3(x, y, z);
        r.transform.localScale = new Vector3(w, h, 1f);
        return r;
    }

    TextMesh Txt(Transform padre, string n, float x, float y, float alto, string s, Color c)
    {
        var t = EstiloSilo.Texto(padre, n, new Vector3(x, y, 0f), alto, TextAnchor.MiddleCenter, TextAlignment.Center);
        t.text = s; t.color = c; return t;
    }

    void Construir()
    {
        grande = new GameObject("Tarjeta de inicio").transform; grande.SetParent(transform, false);
        Rect(grande, "Borde", 0f, 0f, AnchoG + 0.008f, AltoG + 0.008f, 0.006f, EstiloSilo.Cian, new MaterialPropertyBlock(), EstiloSilo.OrdenBorde);
        Rect(grande, "Fondo", 0f, 0f, AnchoG, AltoG, 0.005f, new Color(0.04f, 0.11f, 0.15f, 0.97f), new MaterialPropertyBlock(), EstiloSilo.OrdenBorde);
        Txt(grande, "Titulo", 0f, 0.078f, EstiloSilo.AltoMinimo, "<b>SILO SEGURO</b>", EstiloSilo.Gris);
        // el botón: ícono de silo con 3 capas (los rayos X) + el texto
        caraBoton = Rect(grande, "Boton", 0f, BY, BW, BH, 0.003f, new Color(0.13f, 0.27f, 0.36f, 1f), mpbCara, EstiloSilo.OrdenFondo);
        Rect(grande, "Boton borde", 0f, BY, BW + 0.005f, BH + 0.005f, 0.004f, EstiloSilo.Ambar, new MaterialPropertyBlock(), EstiloSilo.OrdenFondo);
        float ix = -0.085f;
        Rect(grande, "Icono silo", ix, BY, 0.030f, 0.046f, 0.002f, new Color(0.05f, 0.13f, 0.18f, 1f), new MaterialPropertyBlock(), EstiloSilo.OrdenRaya);
        Rect(grande, "Icono techo", ix, BY + 0.027f, 0.022f, 0.005f, 0.002f, EstiloSilo.Gris, new MaterialPropertyBlock(), EstiloSilo.OrdenRaya);
        Color[] cc = { new Color(0.69f, 0.83f, 0.41f), new Color(0.76f, 0.82f, 0.38f), new Color(0.80f, 0.82f, 0.37f) };   // los colores del visor (RayosX.Riesgo)
        for (int i = 0; i < 3; i++)
        {
            mpbCapas[i] = new MaterialPropertyBlock();
            capas[i] = Rect(grande, "Icono capa " + i, ix, BY + 0.013f - i * 0.013f, 0.026f, 0.010f, 0.0015f, cc[i], mpbCapas[i], EstiloSilo.OrdenTexto);
        }
        Txt(grande, "Boton texto", 0.022f, BY, EstiloSilo.AltoDetalle * 0.95f, "<b>INICIAR</b>\n<b>GEMELO DIGITAL</b>", EstiloSilo.Tinta);
        txtEstado = Txt(grande, "Estado", 0f, -0.058f, EstiloSilo.AltoMinimo, "", EstiloSilo.Gris);

        chico = new GameObject("Boton ocultar").transform; chico.SetParent(transform, false);
        bordeChico = Rect(chico, "Borde", 0f, 0f, AnchoC + 0.005f, AltoC + 0.005f, 0.004f, EstiloSilo.Ambar, mpbBordeChico, EstiloSilo.OrdenFondo);
        caraChico = Rect(chico, "Cara", 0f, 0f, AnchoC, AltoC, 0.003f, new Color(0.13f, 0.27f, 0.36f, 1f), mpbChico, EstiloSilo.OrdenFondo);
        txtChico = Txt(chico, "Texto", 0f, 0f, EstiloSilo.AltoMinimo, "", EstiloSilo.Tinta);
        chico.gameObject.SetActive(false);
    }

    // ───────────── cada frame ─────────────

    void Update()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        if (!ubicado && Time.time - desde > 1.2f) { Colocar(); ubicado = true; }   // espera a que el visor dé la cabeza
        else if (!ubicado) Colocar();

        Tocar();
        var m = Mouse.current; if (m != null && m.leftButton.wasPressedThisFrame) ClicMouse();
        var kb = Keyboard.current; if (kb != null && kb.gKey.wasPressedThisFrame) Apretar();

        // estado de la conexión, validándose mientras se espera
        bool placa = silo != null && silo.conectado && silo.ultima != null;
        bool ia = PanelDecisiones.Fresca;
        string punto = new string('.', 1 + (int)(Time.time * 2f) % 3);
        string s = (placa ? "<color=" + EstiloSilo.HexVerde + ">•</color> Placa conectada" : "<color=" + EstiloSilo.HexAmbar + ">•</color> Buscando la placa" + punto)
                 + "     " + (ia ? "<color=" + EstiloSilo.HexVerde + ">•</color> IA conectada" : "<color=" + EstiloSilo.HexAmbar + ">•</color> Buscando la IA" + punto);
        if (txtEstado != null && txtEstado.text != s) txtEstado.text = s;

        // el ícono late (las capas suben y bajan de brillo, como un barrido)
        for (int i = 0; i < 3; i++)
            if (capas[i] != null)
            {
                float k = 0.55f + 0.45f * Mathf.Sin(Time.time * 3f - i * 0.9f);
                var c = new Color(0.69f + 0.04f * i, 0.83f - 0.005f * i, 0.41f - 0.02f * i, 1f) * (0.6f + 0.4f * k); c.a = 1f;
                EstiloSilo.Pintar(capas[i], c, mpbCapas[i]);
            }

        empuje = Mathf.MoveTowards(empuje, 0f, Time.deltaTime * 6f);
        if (caraBoton != null) EstiloSilo.Pintar(caraBoton, Color.Lerp(new Color(0.13f, 0.27f, 0.36f, 1f), EstiloSilo.Ambar, empuje * 0.6f), mpbCara);
        if (caraChico != null) EstiloSilo.Pintar(caraChico, Color.Lerp(new Color(0.13f, 0.27f, 0.36f, 1f), EstiloSilo.Ambar, empuje * 0.6f), mpbChico);
        string sc = Oculto ? "<b>MOSTRAR</b>" : "<b>OCULTAR</b>";
        if (txtChico != null && txtChico.text != sc) txtChico.text = sc;
    }

    void LateUpdate()
    {
        if (Oculto) Apagar();
    }

    // ───────────── ocultar y mostrar las piezas del silo ─────────────

    void BuscarRaices()
    {
        raices.Clear();
        void Sumar<T>() where T : Component { foreach (var c in FindObjectsByType<T>(FindObjectsSortMode.None)) if (c != null && !raices.Contains(c.transform)) raices.Add(c.transform); }
        Sumar<RayosX>(); Sumar<GemeloBalde>(); Sumar<PanelControl>(); Sumar<PanelDecisiones>(); Sumar<RondaOperario>();
        Sumar<PalancaSilo>(); Sumar<AvisoPersona>(); Sumar<ControlesPrueba>(); Sumar<PerillaVentilador>();
        Sumar<CartelesSensores>(); Sumar<PlanCielo>();
    }

    static bool EsDelVisor(Transform t)   // las manos y el rig no se tocan nunca
    {
        for (var p = t; p != null; p = p.parent)
            if (p.GetComponent<OVRCameraRig>() != null || p.GetComponent<OVRHand>() != null || p.GetComponent<OVRSkeleton>() != null || p.GetComponent<InicioSilo>() != null) return true;
        return false;
    }

    void Apagar()
    {
        if (Time.time >= proximaBusqueda) { BuscarRaices(); proximaBusqueda = Time.time + 0.5f; }
        foreach (var raiz in raices)
        {
            if (raiz == null) continue;
            foreach (var r in raiz.GetComponentsInChildren<Renderer>(false))
                if (r != null && r.enabled && !EsDelVisor(r.transform)) { r.enabled = false; apagados.Add(r); }
        }
    }

    void Prender()
    {
        // los textos con placa vuelven a lo que pidió su dueño (no al estado de cuando se ocultó)
        var placas = new HashSet<PlacaTexto>();
        foreach (var r in apagados)
        {
            if (r == null) continue;
            var pt = r.GetComponentInParent<PlacaTexto>();
            if (pt != null) { placas.Add(pt); continue; }
            r.enabled = true;
        }
        foreach (var pt in placas) pt.Reaplicar();
        apagados.Clear();
    }

    // ───────────── el botón ─────────────

    void Apretar()
    {
        empuje = 1f;
        if (!iniciado)
        {
            iniciado = true;
            // el botón grande se va; queda el chico abajo a la izquierda de donde estaba la tarjeta
            grande.gameObject.SetActive(false);
            chico.gameObject.SetActive(true);
            chico.localPosition = new Vector3(-AnchoG * 0.5f + AnchoC * 0.5f, -AltoG * 0.5f - 0.01f, 0f);
            AgarrarPanel.RecentrarTodos();   // los paneles se ubican delante de quien mira, como al arrancar
        }
        Oculto = !Oculto;
        if (!Oculto) Prender();
    }

    bool EnBoton(Vector3 lp, float margen)
    {
        if (!iniciado) return Mathf.Abs(lp.x) <= BW * 0.5f + margen && Mathf.Abs(lp.y - BY) <= BH * 0.5f + margen;
        Vector3 c = chico.localPosition;
        return Mathf.Abs(lp.x - c.x) <= AnchoC * 0.5f + margen && Mathf.Abs(lp.y - c.y) <= AltoC * 0.5f + margen;
    }

    void Tocar()
    {
        DedosSilo.Actualizar();
        if (AgarrarPanel.Ocupado) { for (int i = 0; i < 4; i++) armado[i] = -1; return; }
        for (int i = 0; i < 4; i++)
        {
            if (!DedosSilo.Valido[i]) { armado[i] = -1; continue; }
            Vector3 lp = transform.InverseTransformPoint(DedosSilo.Punto[i]);
            if (!EnBoton(lp, 0.008f) || lp.z < -0.12f) { armado[i] = -1; continue; }
            if (lp.z < -0.02f) { armado[i] = 1; continue; }
            if (armado[i] == 1 && lp.z > -0.004f) { armado[i] = -1; Apretar(); DedosSilo.Vibrar(i); }
        }
        DedosSilo.CortarVibracion();
    }

    void ClicMouse()
    {
        var cam = Camera.main; var m = Mouse.current;
        if (cam == null || m == null) return;
        var rayo = cam.ScreenPointToRay(m.position.ReadValue());
        var plano = new Plane(-transform.forward, transform.position);
        if (!plano.Raycast(rayo, out float d)) return;
        if (EnBoton(transform.InverseTransformPoint(rayo.GetPoint(d)), 0f)) Apretar();
    }

    // Delante de quien mira, un poco abajo, girada hacia los ojos (como los otros paneles al arrancar)
    void Colocar()
    {
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 mira = cam.transform.forward; mira.y = 0f;
        if (mira.sqrMagnitude < 1e-4f) mira = Vector3.forward;
        mira.Normalize();
        transform.position = cam.transform.position + mira * distancia + Vector3.down * abajo;
        transform.rotation = Quaternion.LookRotation(mira, Vector3.up) * Quaternion.Euler(10f, 0f, 0f);
    }
}

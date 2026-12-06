// Los «rayos X» del silo: N capas apiladas que se pintan por zona de color según lo que mide el silo.
// Verde = seguro · amarillo = atención · rojo = riesgo. Se pone como hijo del ancla (QR o colocado a mano).
using UnityEngine;

public class RayosX : MonoBehaviour
{
    [Tooltip("Un material TRANSPARENTE creado en el editor (URP/Unlit, Surface Type: Transparent)")]
    public Material materialCapa;
    public int capas = 6;
    public float radio = 0.12f;      // en metros: medí tu balde (radio interior)
    public float alto = 0.30f;       // alto del grano dentro del balde
    public float alfa = 0.45f;
    public TextMesh etiqueta;        // opcional: un TextMesh arriba para el estado

    Renderer[] rs; MaterialPropertyBlock mpb;
    Color[] base_;                   // 🆕 05/12 21:25: el color de cada capa, para titilar la del punto caliente
    int capaTitila = -1;
    float limite;                    // 🆕 04/12: límite de las sondas que manda el ESP32 (0 = no vino)
    bool enAlarma;                   // en alarma, la capa sigue roja hasta 1 °C por debajo (igual que el ESP32)
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    // 🆕 05/12 15:10: sin datos frescos el silo se pinta gris y lo dice. Antes quedaba congelado
    // en el último estado y parecía en vivo (no mostrar un dato viejo como si fuera de ahora).
    public float sinDatosTras = 10f;
    float ultimaLectura = -999f;
    bool mostrandoSinDatos;
    SiloWebSocket silo;

    void Awake()
    {
        mpb = new MaterialPropertyBlock();
        rs = new Renderer[capas]; base_ = new Color[capas];
        float h = alto / capas;
        for (int i = 0; i < capas; i++)
        {
            var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            Destroy(c.GetComponent<Collider>());
            c.name = "Capa " + (i + 1);
            c.transform.SetParent(transform, false);
            // El cilindro de Unity mide 2 de alto: escala Y = h/2 · se deja una rayita entre capas
            c.transform.localScale = new Vector3(radio * 2f, h * 0.45f, radio * 2f);
            c.transform.localPosition = new Vector3(0f, h * (i + 0.5f), 0f);
            var r = c.GetComponent<Renderer>(); r.sharedMaterial = materialCapa; rs[i] = r;
        }
        Pintar(22, 72, 23, 70, null, "Esperando datos…");
        mostrandoSinDatos = false;
    }

    void OnEnable() { SiloWebSocket.AlLlegar += AlLlegar; }
    void OnDisable() { SiloWebSocket.AlLlegar -= AlLlegar; }

    void Start() { silo = FindAnyObjectByType<SiloWebSocket>(); }

    // Qué capa señala la IA: «abajo» = la primera, «arriba» = la última, «sonda N» = la de esa altura.
    int CapaDeLaIA()
    {
        if (!PanelDecisiones.Fresca) return -1;
        var pc = PanelDecisiones.Ultima.punto_caliente;
        if (pc == null || !pc.alerta) return -1;
        string d = pc.donde ?? "abajo";
        if (d == "abajo") return 0;
        if (d == "arriba") return capas - 1;
        if (d.StartsWith("sonda ") && int.TryParse(d.Substring(6), out int n) && n >= 1 && n <= 4)
            return Mathf.Clamp(Mathf.RoundToInt((n - 1) / 3f * (capas - 1)), 0, capas - 1);
        return -1;
    }

    void Update()
    {
        if (!mostrandoSinDatos)
        {
            int c = CapaDeLaIA();
            if (capaTitila >= 0 && capaTitila != c && capaTitila < capas)
            { mpb.SetColor(ColorId, base_[capaTitila]); rs[capaTitila].SetPropertyBlock(mpb); }
            capaTitila = c;
            if (c >= 0)
            {
                Color r = Color.Lerp(base_[c], new Color(1f, 0.35f, 0.42f, Mathf.Max(alfa, 0.8f)), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
                mpb.SetColor(ColorId, r); rs[c].SetPropertyBlock(mpb);
            }
        }
        bool enLinea = silo == null || silo.conectado;
        bool viejo = !enLinea || Time.time - ultimaLectura > sinDatosTras;
        if (viejo && !mostrandoSinDatos)
        {
            mostrandoSinDatos = true;
            Color g = new Color(0.55f, 0.58f, 0.60f, alfa);
            mpb.SetColor(ColorId, g);
            for (int i = 0; i < capas; i++) rs[i].SetPropertyBlock(mpb);
            if (etiqueta) etiqueta.text = ultimaLectura < 0f ? "Esperando datos de la placa…" : "Sin datos de la placa";
        }
    }

    void AlLlegar(LecturaSilo l)
    {
        if (l == null || l.abajo == null || l.arriba == null) return;   // lectura incompleta: no pinta basura
        ultimaLectura = Time.time; mostrandoSinDatos = false;
        string txt = l.estado == "bloqueado" ? "No ventila: el aire de afuera mojaría el grano"
                   : l.estado == "ventilando" ? "Ventilando " + l.duty + " %: el aire de afuera seca"
                   : l.estado == "puerta" ? "Puerta abierta: ventilador cortado"
                   : l.estado == "persona" ? "Persona dentro: ventilador frenado"
                   : l.estado == "manual" ? "Manual " + l.duty + " %"
                   : l.estado == "sonda" ? "Alarma: sonda " + (l.sonda + 1) + " pasó " + l.lim.ToString("0") + " °C"
                   : "Grano estable";
        limite = l.lim; enAlarma = l.estado == "sonda";
        // 🆕 05/12 15:30: un DHT22 sin dato (abOk/arOk = 0) no pinta: se usa el otro. Sin ninguno, gris.
        if (l.abOk == 0 && l.arOk == 0) { ultimaLectura = -999f; mostrandoSinDatos = false; return; }
        Aire ab = l.abOk == 0 ? l.arriba : l.abajo, ar = l.arOk == 0 ? l.abajo : l.arriba;
        if (l.Marca != null) txt = l.Marca + " · " + txt;     // 🆕 05/12 21:40: nunca parece en vivo
        Pintar(ab.T, ab.HR, ar.T, ar.HR, l.ds, txt);
    }

    void Pintar(float tAb, float hrAb, float tAr, float hrAr, float[] ds, string txt)
    {
        for (int i = 0; i < capas; i++)
        {
            float k = capas == 1 ? 0 : i / (float)(capas - 1);   // 0 = abajo, 1 = arriba
            float t = Mathf.Lerp(tAb, tAr, k);
            bool sondaValida = false;
            if (ds != null && ds.Length > 0)
            {
                float v = ds[Mathf.Clamp(Mathf.RoundToInt(k * (ds.Length - 1)), 0, ds.Length - 1)];
                if (v > -100f) { t = v; sondaValida = true; }   // -127 = sonda desconectada
            }
            float hr = Mathf.Lerp(hrAb, hrAr, k);
            Color c = (sondaValida && limite > 0f && (t > limite || (enAlarma && t > limite - 1f))) ? new Color(1f, 0.35f, 0.42f) : Riesgo(t, hr);   // 🆕 capa en alarma = rojo
            c.a = alfa; base_[i] = c;
            mpb.SetColor(ColorId, c); rs[i].SetPropertyBlock(mpb);
        }
        if (etiqueta) etiqueta.text = txt;
    }

    // Mismo criterio que el deck: humedad pesa 75 %, temperatura 25 %
    public static Color Riesgo(float t, float hr)
    {
        float r = Mathf.Clamp01((hr - 60f) / 30f) * 0.75f + Mathf.Clamp01((t - 24f) / 10f) * 0.25f;
        Color verde = new Color(0.27f, 0.88f, 0.56f), oro = new Color(1f, 0.79f, 0.30f), rojo = new Color(1f, 0.35f, 0.42f);
        return r < 0.5f ? Color.Lerp(verde, oro, r * 2f) : Color.Lerp(oro, rojo, (r - 0.5f) * 2f);
    }
}

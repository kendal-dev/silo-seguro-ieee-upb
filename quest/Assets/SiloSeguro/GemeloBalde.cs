// Top 5 · punto 1: el GEMELO ANCLADO AL BALDE. El silo virtual (RayosX) toma las medidas del balde real
// (Ø boca 0,19 m · Ø fondo 0,16 m · alto 0,21 m: capas en cono, más anchas arriba) y se calibra para quedar
// encima de la maqueta vista en passthrough. La pose se guarda en PlayerPrefs y se restaura al arrancar.
// Controles (elegidos para NO chocar con lo que ya existe: ControlesPrueba usa A/B/X/Y y el gatillo derecho,
// PerillaVentilador usa el joystick DERECHO, la Palanca usa el grip):
//   · Joystick IZQUIERDO apretado (clic) 1 s ........ entra en «Calibrar» (otra vez 1 s: cancela)
//   · En «Calibrar»: el silo sigue la punta del control derecho; apretar y SOLTAR el gatillo derecho lo fija.
//     Mientras se calibra, ControlesPrueba se apaga (así el gatillo no prende el ventilador) y vuelve al fijar.
//   · Joystick IZQUIERDO hacia ARRIBA 1 s ............ alterna «tamaño real del silo» (×30) / tamaño maqueta
// Editor (sin visor): C mantenida 1 s = calibrar (sigue a la cámara, 60 cm adelante) · Enter = fijar ·
// T mantenida 1 s = tamaño real.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity. Hecho en el evento (sáb 05/12).
using UnityEngine;
using UnityEngine.InputSystem;

public class GemeloBalde : MonoBehaviour
{
    [Header("Medidas del balde real (metros)")]
    public float diametroBoca = 0.19f;
    public float diametroFondo = 0.16f;
    public float altoBalde = 0.21f;
    [Tooltip("Escala del modo «tamaño real del silo»")]
    public float escalaReal = 30f;
    [Tooltip("Segundos que hay que mantener apretado para entrar en Calibrar o cambiar el tamaño")]
    public float mantener = 1f;

    const string K = "silo_gemelo_";
    RayosX rayos; Transform ancla; OVRCameraRig rig;
    bool calibrando, gatilloVisto, tamanoReal;
    float clicDesde = -1f, arribaDesde = -1f;
    bool clicUsado, arribaUsado;
    Vector3 posAntes; Quaternion rotAntes;
    ControlesPrueba controlesApagados;
    PlacaTexto guia; float guiaHasta; string ultimaGuia;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<GemeloBalde>() != null) return;
        new GameObject("Gemelo balde").AddComponent<GemeloBalde>();
    }

    // Awake corre antes que los Start de CartelesSensores y PlanCielo: así ya toman el radio y el alto del balde.
    void Awake()
    {
        rayos = FindAnyObjectByType<RayosX>();
        if (rayos == null) return;
        ancla = rayos.transform.parent != null ? rayos.transform.parent : rayos.transform;
        AplicarTamano();
        if (PlayerPrefs.GetInt(K + "ok", 0) == 1)
        {
            ancla.position = new Vector3(PlayerPrefs.GetFloat(K + "x"), PlayerPrefs.GetFloat(K + "y"), PlayerPrefs.GetFloat(K + "z"));
            ancla.rotation = Quaternion.Euler(0f, PlayerPrefs.GetFloat(K + "yaw"), 0f);
        }
    }

    void Start()
    {
        guia = EstiloSilo.TextoConPlaca(transform, "Guia gemelo", Vector3.zero, EstiloSilo.AltoDetalle, TextAnchor.MiddleCenter, TextAlignment.Center);
        guia.gameObject.AddComponent<MirarCamara>();
        guia.ColorBorde(EstiloSilo.Cian);
        guia.Mostrar(false);
    }

    // ───────────── tamaño: capas en cono con las medidas del balde ─────────────

    void AplicarTamano()
    {
        if (rayos == null) return;
        float k = tamanoReal ? escalaReal : 1f;
        float rF = diametroFondo * 0.5f * k, rB = diametroBoca * 0.5f * k, alto = altoBalde * k;
        rayos.radio = (rF + rB) * 0.5f;      // lo leen el panel, el aviso, la palanca y los carteles
        rayos.alto = alto;
        int n = 0; for (int i = 0; i < rayos.transform.childCount; i++) if (rayos.transform.GetChild(i).name.StartsWith("Capa ")) n++;
        if (n == 0) return;
        float h = alto / n;
        for (int i = 0; i < rayos.transform.childCount; i++)
        {
            var c = rayos.transform.GetChild(i);
            if (c.name.StartsWith("Capa ") && int.TryParse(c.name.Substring(5), out int num))
            {
                int j = num - 1;
                float r = Mathf.Lerp(rF, rB, (j + 0.5f) / n);
                c.localScale = new Vector3(r * 2f, h * 0.45f, r * 2f);       // igual que RayosX: rayita entre capas
                c.localPosition = new Vector3(0f, h * (j + 0.5f), 0f);
            }
            else if (c.name == "Tinte persona")                              // la funda de AvisoPersona
            {
                c.localScale = new Vector3(rayos.radio * 2.15f, alto * 0.51f, rayos.radio * 2.15f);
                c.localPosition = new Vector3(0f, alto * 0.5f, 0f);
            }
        }
    }

    // ───────────── controles ─────────────

    void Update()
    {
        if (rayos == null) { rayos = FindAnyObjectByType<RayosX>(); if (rayos == null) return; ancla = rayos.transform.parent != null ? rayos.transform.parent : rayos.transform; AplicarTamano(); }
        if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();
        var kb = Keyboard.current;

        bool clic = OVRInput.Get(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.LTouch) || (kb != null && kb.cKey.isPressed);
        if (Mantenido(clic, ref clicDesde, ref clicUsado)) { if (calibrando) Terminar(false); else Empezar(); }

        float y = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.LTouch).y;
        bool subir = y > 0.8f || (kb != null && kb.tKey.isPressed);
        if (Mantenido(subir, ref arribaDesde, ref arribaUsado))
        {
            CambiarTamano(!tamanoReal);
            Guia(tamanoReal ? "Tamaño REAL del silo (×" + escalaReal.ToString("0") + ")\nJoystick izquierdo arriba 1 s: volver a la maqueta"
                            : "Tamaño MAQUETA (el balde)\nJoystick izquierdo arriba 1 s: tamaño real", 4f);
        }

        if (calibrando) Calibrar(kb);
        MoverGuia();
    }

    // ×30 el silo mide ~6 m de alto y ~5 m de ancho: si creciera en el lugar del balde, quien mira quedaría ADENTRO.
    // Por eso se aleja hacia adelante (en la dirección en que se lo mira) hasta que el borde cercano quede a 1,5 m,
    // apoyado a la altura de la mesa. Al volver a maqueta, el ancla regresa exacto a donde estaba. (revisión 14:00)
    Vector3 posMaqueta; bool hayPosMaqueta;
    void CambiarTamano(bool real)
    {
        if (real == tamanoReal) return;
        tamanoReal = real;
        if (ancla != null)
        {
            if (real)
            {
                posMaqueta = ancla.position; hayPosMaqueta = true;
                var cam = Camera.main;
                Vector3 ojos = cam != null ? cam.transform.position : ancla.position - Vector3.forward;
                Vector3 dir = ancla.position - ojos; dir.y = 0f;
                if (dir.sqrMagnitude < 1e-4f) dir = cam != null ? cam.transform.forward : Vector3.forward;
                dir.y = 0f; if (dir.sqrMagnitude < 1e-4f) dir = Vector3.forward;
                dir.Normalize();
                float rReal = diametroBoca * 0.5f * escalaReal;
                Vector3 o = new Vector3(ojos.x, posMaqueta.y, ojos.z);
                ancla.position = o + dir * (rReal + 1.5f);
            }
            else if (hayPosMaqueta) { ancla.position = posMaqueta; hayPosMaqueta = false; }
        }
        AplicarTamano();
    }

    // true UNA vez cuando el botón lleva «mantener» segundos apretado; se rearma al soltarlo.
    bool Mantenido(bool apretado, ref float desde, ref bool usado)
    {
        if (!apretado) { desde = -1f; usado = false; return false; }
        if (desde < 0f) desde = Time.time;
        if (!usado && Time.time - desde >= mantener) { usado = true; return true; }
        return false;
    }

    void Empezar()
    {
        if (ancla == null) return;
        CambiarTamano(false);   // se calibra siempre a tamaño maqueta: lo que se guarda es la pose del balde
        calibrando = true; gatilloVisto = false;
        posAntes = ancla.position; rotAntes = ancla.rotation;
        var cp = FindAnyObjectByType<ControlesPrueba>();
        if (cp != null && cp.enabled) { cp.enabled = false; controlesApagados = cp; }
        Guia("CALIBRAR EL SILO\nApoyá la punta del control derecho en la mesa,\npegada al balde por delante y apuntando a su centro.\nApretá y soltá el GATILLO derecho para fijarlo.\nJoystick izquierdo apretado 1 s: cancelar", 0f);
    }

    void Calibrar(Keyboard kb)
    {
        Vector3 punta, adelante;
        float g = 0f;
        Transform a = rig != null ? rig.rightControllerAnchor : null;
        if (a != null && OVRInput.IsControllerConnected(OVRInput.Controller.RTouch))
        {
            punta = a.position + a.forward * 0.03f;   // la punta del anillo del control, aprox.
            adelante = a.forward;
            g = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        }
        else
        {
            var cam = Camera.main;
            if (cam == null) return;
            punta = cam.transform.position + cam.transform.forward * 0.6f + Vector3.down * 0.3f;
            adelante = cam.transform.forward;
        }
        adelante.y = 0f;
        if (adelante.sqrMagnitude < 1e-4f) adelante = Vector3.forward;
        adelante.Normalize();
        // la punta toca el balde por delante, en la mesa: el centro del fondo está un radio de fondo más allá
        float k = tamanoReal ? escalaReal : 1f;
        ancla.position = punta + adelante * (diametroFondo * 0.5f * k);
        ancla.rotation = Quaternion.LookRotation(adelante, Vector3.up);

        if (g > 0.6f) gatilloVisto = true;
        bool fijar = (gatilloVisto && g < 0.3f) || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
        if (fijar) Terminar(true);
    }

    void Terminar(bool guardar)
    {
        calibrando = false;
        if (guardar)
        {
            var p = ancla.position;
            PlayerPrefs.SetFloat(K + "x", p.x); PlayerPrefs.SetFloat(K + "y", p.y); PlayerPrefs.SetFloat(K + "z", p.z);
            PlayerPrefs.SetFloat(K + "yaw", ancla.eulerAngles.y);
            PlayerPrefs.SetInt(K + "ok", 1);
            PlayerPrefs.Save();
            Guia("Silo fijado sobre el balde (guardado)", 3f);
        }
        else
        {
            ancla.position = posAntes; ancla.rotation = rotAntes;
            Guia("Calibración cancelada", 2f);
        }
        if (controlesApagados != null) { controlesApagados.enabled = true; controlesApagados = null; }
    }

    // ───────────── texto guía con placa, frente a los ojos y un poco abajo ─────────────

    void Guia(string s, float segundos)
    {
        if (guia == null) return;
        if (s != ultimaGuia) { ultimaGuia = s; guia.Poner(s); }
        guiaHasta = segundos <= 0f ? float.MaxValue : Time.time + segundos;
        guia.Mostrar(true);
    }

    void MoverGuia()
    {
        if (guia == null) return;
        if (!calibrando && Time.time >= guiaHasta && guiaHasta > 0f) { guia.Mostrar(false); guiaHasta = 0f; }
        var cam = Camera.main;
        if (cam == null) return;
        Vector3 f = cam.transform.forward; f.y = 0f;
        if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
        transform.position = cam.transform.position + f.normalized * 0.7f + Vector3.up * 0.12f;
    }

    void OnDisable() { if (calibrando && ancla != null) Terminar(false); }
}

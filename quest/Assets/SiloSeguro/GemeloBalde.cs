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
// 🆕 06/12 (madrugada): SIN CONTROLES, CON LAS MANOS (Daniel no tiene los controles):
//   · PELLIZCO CON LAS DOS MANOS (índice y pulgar) mantenido 1,5 s .... entra en «Calibrar» (otra vez: cancela)
//   · En «Calibrar»: el silo sigue la punta del ÍNDICE DERECHO. Apoyala en la mesa, pegada al balde por delante,
//     apuntando a su centro, y hacé un PELLIZCO con la mano IZQUIERDA (apretar y soltar): queda fijado y guardado.
//   Con controles sigue andando todo como antes. Si está GemeloQR (QR en la base), no hace falta calibrar.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity. Hecho en el evento (sáb 05/12).
//
// 🆕 05/12 (noche): POR QUÉ EL SILO APARECÍA MUY ARRIBA. El «Ancla» de Silo.unity está en (0; 0,8; 0,6), pensada
// como si el piso fuera y = 0. Pero el OVRCameraRig usa Tracking Origin = «Eye Level» (_trackingOriginType: 0 en
// OVRCameraRig.prefab, la escena no lo cambia): y = 0 son LOS OJOS al arrancar. Sin calibración guardada, la base
// del silo quedaba 0,8 m POR ENCIMA de los ojos, y el arco del plan y su leyenda ~1,4 m por encima. Arreglo:
//   · sin calibración: el silo arranca 0,5 m por debajo de los ojos y 0,65 m adelante, mirando hacia donde se mira;
//   · con calibración: la altura se guarda SOBRE EL PISO (el del Guardian), no sobre los ojos del arranque,
//     así no cambia si se abre la app sentado o parado. Si la pose guardada quedó absurda (a la altura de los
//     ojos o más arriba, debajo del piso o a más de 3 m), se descarta y se usa la de arriba;
//   · el arco del plan y la etiqueta de estado se acomodan al alto del balde (estaban medidos para 0,30 m).
// Los controles de calibración NO cambian.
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
    // 🆕 05/12 (noche): dónde aparece sin calibración, medido desde los ojos al arrancar (ver arriba)
    [Header("Pose sin calibración (desde los ojos)")]
    [Tooltip("Metros por debajo de los ojos: la mesa (parado ~0,8 · sentado ~0,4)")]
    public float bajoLosOjos = 0.50f;
    [Tooltip("Metros hacia adelante, en horizontal")]
    public float distanciaInicial = 0.65f;
    [Tooltip("Una calibración guardada a más de esto (en horizontal) se descarta")]
    public float distanciaMaxima = 3f;

    const string K = "silo_gemelo_";
    bool pendienteArranque;   // 🆕 05/12 (noche): la pose final se elige cuando el visor ya da la cabeza
    RayosX rayos; Transform ancla; OVRCameraRig rig;
    bool calibrando, gatilloVisto, tamanoReal;
    float clicDesde = -1f, arribaDesde = -1f;
    bool clicUsado, arribaUsado;
    // 🆕 06/12: con las manos
    [Tooltip("Segundos de pellizco con las dos manos para entrar o cancelar Calibrar")]
    public float mantenerManos = 1.5f;
    float manosDesde = -1f; bool manosUsado;
    bool esperaSoltarIzq, izqVisto;
    OVRHand[] manos = new OVRHand[0]; float proximaBusquedaManos;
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
        AcomodarAlrededor();
        // 🆕 05/12 (noche): pose PROVISORIA (el visor todavía no dio la cabeza). La final la elige ColocarAlArrancar.
        if (HayGuardada()) AplicarGuardada(false); else PonerPorDefecto();
        pendienteArranque = true;
    }

    // 🆕 05/12 (noche): para otro script que ancle el silo (GemeloQR, preparado y NO activo todavía).
    // No mueve nada mientras se calibra a mano ni en tamaño real; y gana sobre la pose de arranque.
    public bool Calibrando => calibrando;
    public bool TamanoReal => tamanoReal;
    public void ColocarBase(Vector3 basePos, Quaternion giro)
    {
        if (ancla == null || calibrando || tamanoReal) return;
        pendienteArranque = false;
        ancla.SetPositionAndRotation(basePos, giro);
    }
    public void Avisar(string s, float segundos) => Guia(s, segundos);

    // ───────────── 🆕 05/12 (noche): dónde arranca el silo ─────────────

    bool HayGuardada() => PlayerPrefs.GetInt(K + "ok", 0) == 1;

    // Adelante y abajo de los ojos, girado hacia donde se mira (igual que al calibrar: +Z del ancla = lejos de quien mira,
    // así el arco del plan queda detrás del silo y «ahora» a la izquierda).
    void PonerPorDefecto()
    {
        if (ancla == null) return;
        var cam = Camera.main;
        Vector3 ojos = cam != null ? cam.transform.position : Vector3.zero;
        Vector3 f = cam != null ? cam.transform.forward : Vector3.forward;
        f.y = 0f; if (f.sqrMagnitude < 1e-4f) f = Vector3.forward;
        f.Normalize();
        ancla.position = ojos + f * distanciaInicial + Vector3.down * bajoLosOjos;
        ancla.rotation = Quaternion.LookRotation(f, Vector3.up);
    }

    // conPiso: usa la altura sobre el piso si se guardó y el visor sabe dónde está el piso (no en Awake: todavía no).
    void AplicarGuardada(bool conPiso)
    {
        float y = PlayerPrefs.GetFloat(K + "y");
        if (conPiso && PlayerPrefs.HasKey(K + "piso") && AlturaPiso(out float piso)) y = piso + PlayerPrefs.GetFloat(K + "piso");
        ancla.position = new Vector3(PlayerPrefs.GetFloat(K + "x"), y, PlayerPrefs.GetFloat(K + "z"));
        ancla.rotation = Quaternion.Euler(0f, PlayerPrefs.GetFloat(K + "yaw"), 0f);
    }

    // El piso en coordenadas del mundo. Con «Eye Level», y = 0 son los ojos al arrancar: una altura guardada así
    // cambia si se abre la app sentado o parado. Sobre el piso, no. false si el visor no lo sabe (Editor, sin visor).
    bool AlturaPiso(out float y)
    {
        y = 0f;
        if (!OVRManager.isHmdPresent) return false;
        Vector3 piso = OVRPlugin.GetTrackingTransformRelativePose(OVRPlugin.TrackingOrigin.FloorLevel).ToOVRPose().position;
        if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();
        if (rig != null && rig.trackingSpace != null) piso = rig.trackingSpace.TransformPoint(piso);
        y = piso.y;
        var cam = Camera.main;
        float ojosSobrePiso = (cam != null ? cam.transform.position.y : 0f) - y;
        return ojosSobrePiso > 0.4f && ojosSobrePiso < 2.4f;   // si falla, devuelve el origen (0) y esto da ~0: no vale
    }

    // null si la pose del ancla es razonable; si no, el porqué (para la guía y el log).
    string PoseAbsurda(Vector3 ojos)
    {
        Vector3 p = ancla.position;
        if (p.y > ojos.y - 0.10f) return "a la altura de los ojos o más arriba";
        if (p.y < ojos.y - 2.2f) return "debajo del piso";
        Vector3 d = p - ojos; d.y = 0f;
        if (d.magnitude > distanciaMaxima) return "a " + d.magnitude.ToString("0.0") + " m";
        return null;
    }

    // Una sola vez, cuando el visor ya da la cabeza (o a los 3 s, pase lo que pase).
    void ColocarAlArrancar()
    {
        var cam = Camera.main;
        float t = Time.timeSinceLevelLoad;
        bool cabeza = !OVRManager.isHmdPresent || OVRPlugin.GetNodePositionTracked(OVRPlugin.Node.Head);
        if (cam == null || t < 0.5f || (!cabeza && t < 3f)) return;
        pendienteArranque = false;
        if (tamanoReal) CambiarTamano(false);
        if (!HayGuardada()) { PonerPorDefecto(); return; }
        AplicarGuardada(true);
        string porque = PoseAbsurda(cam.transform.position);
        if (porque == null) return;
        Debug.LogWarning("Gemelo balde: la calibración guardada quedó " + porque + "; se descarta y el silo va adelante, a la altura de la mesa.");
        PlayerPrefs.SetInt(K + "ok", 0); PlayerPrefs.Save();
        PonerPorDefecto();
        Guia("La calibración guardada quedó " + porque + ": se descartó.\nEl silo va adelante, a la altura de la mesa.\nJoystick izquierdo apretado 1 s: calibrar", 6f);
    }

    // El arco del plan (PlanCielo: 0,45 m sobre la base, radio 0,28) y la etiqueta de estado (0,38 m) estaban
    // medidos para un silo de 0,30 m: con el balde de 0,21 quedaban flotando. Se acomodan ANTES de que
    // PlanCielo.Start arme el arco (todos los Awake corren antes que cualquier Start). Siempre a tamaño maqueta:
    // con ×30 no crecen (si crecieran, el arco se iría a 14 m de alto).
    void AcomodarAlrededor()
    {
        float rB = diametroBoca * 0.5f;
        var plan = rayos.GetComponent<PlanCielo>();
        if (plan != null)
        {
            plan.alturaArco = altoBalde + 0.16f;                    // 0,37: deja lugar a la etiqueta y al aviso de persona
            plan.radioArco = Mathf.Clamp(rB * 2.4f, 0.20f, 0.28f);  // 0,23: la misma proporción que con el silo de 0,30
        }
        if (rayos.etiqueta != null && rayos.etiqueta.transform.parent == ancla)
            rayos.etiqueta.transform.localPosition = new Vector3(0f, altoBalde + 0.08f, 0f);   // 0,29: 8 cm sobre la boca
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
        // 06/12 07:55 (Daniel): el gemelo un poquito más chico que el balde real (0,9)
        float k = tamanoReal ? escalaReal : 0.9f;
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
        if (rayos == null) { rayos = FindAnyObjectByType<RayosX>(); if (rayos == null) return; ancla = rayos.transform.parent != null ? rayos.transform.parent : rayos.transform; AplicarTamano(); pendienteArranque = true; }
        if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();
        if (pendienteArranque && !calibrando) ColocarAlArrancar();   // 🆕 05/12 (noche)
        if (InicioSilo.Oculto) return;   // 06/12 10:15: oculto = no se calibra ni se cambia el tamaño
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

        // 🆕 06/12: las dos manos en pellizco 1,5 s = entrar o cancelar (no choca con agarrar un panel ni la palanca:
        // esos usan UNA mano cerca de su barra o su bolita)
        bool dos = Pellizca(OVRPlugin.Hand.HandLeft) && Pellizca(OVRPlugin.Hand.HandRight);
        if (Mantenido(dos, ref manosDesde, ref manosUsado, mantenerManos)) { if (calibrando) Terminar(false); else Empezar(); }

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
    bool Mantenido(bool apretado, ref float desde, ref bool usado) => Mantenido(apretado, ref desde, ref usado, mantener);
    bool Mantenido(bool apretado, ref float desde, ref bool usado, float segundos)
    {
        if (!apretado) { desde = -1f; usado = false; return false; }
        if (desde < 0f) desde = Time.time;
        if (!usado && Time.time - desde >= segundos) { usado = true; return true; }
        return false;
    }

    // 🆕 06/12: ¿esa mano está rastreada y haciendo pellizco con el índice?
    bool Pellizca(OVRPlugin.Hand lado)
    {
        if (Time.time >= proximaBusquedaManos) { manos = FindObjectsByType<OVRHand>(); proximaBusquedaManos = Time.time + 2f; }
        foreach (var m in manos)
            if (m != null && m.IsTracked && m.GetHand() == lado) return m.GetFingerIsPinching(OVRHand.HandFinger.Index);
        return false;
    }

    void Empezar()
    {
        if (ancla == null) return;
        CambiarTamano(false);   // se calibra siempre a tamaño maqueta: lo que se guarda es la pose del balde
        calibrando = true; gatilloVisto = false;
        esperaSoltarIzq = true; izqVisto = false;   // 🆕 06/12: primero soltar el pellizco con que se entró
        posAntes = ancla.position; rotAntes = ancla.rotation;
        var cp = FindAnyObjectByType<ControlesPrueba>();
        if (cp != null && cp.enabled) { cp.enabled = false; controlesApagados = cp; }
        bool hayControl = OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
        Guia(hayControl
            ? "CALIBRAR EL SILO\nApoyá la punta del control derecho en la mesa,\npegada al balde por delante y apuntando a su centro.\nApretá y soltá el GATILLO derecho para fijarlo.\nJoystick izquierdo apretado 1 s: cancelar"
            : "CALIBRAR EL SILO (con las manos)\nApoyá la punta del ÍNDICE DERECHO en la mesa,\npegada al balde por delante y apuntando a su centro.\nPellizco con la mano IZQUIERDA para fijarlo.\nPellizco con las dos manos 1,5 s: cancelar", 0f);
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
        else if (ManoDerecha(out punta))   // 🆕 06/12: la punta del índice derecho
        {
            var cam = Camera.main;
            adelante = cam != null ? punta - cam.transform.position : Vector3.forward;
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
        // 🆕 06/12: pellizco con la mano izquierda (apretar y soltar), después de soltar el de entrada
        bool izq = Pellizca(OVRPlugin.Hand.HandLeft);
        if (esperaSoltarIzq) { if (!izq) esperaSoltarIzq = false; }
        else if (izq) izqVisto = true;
        bool fijarMano = izqVisto && !izq && !Pellizca(OVRPlugin.Hand.HandRight);
        bool fijar = (gatilloVisto && g < 0.3f) || fijarMano || (kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame));
        if (fijar) Terminar(true);
    }

    bool ManoDerecha(out Vector3 p)
    {
        DedosSilo.Actualizar();
        p = DedosSilo.Punto[3];
        return DedosSilo.Valido[3];
    }

    void Terminar(bool guardar)
    {
        calibrando = false;
        if (guardar)
        {
            var p = ancla.position;
            PlayerPrefs.SetFloat(K + "x", p.x); PlayerPrefs.SetFloat(K + "y", p.y); PlayerPrefs.SetFloat(K + "z", p.z);
            PlayerPrefs.SetFloat(K + "yaw", ancla.eulerAngles.y);
            // 🆕 05/12 (noche): la altura también sobre el piso (ver AlturaPiso). Sin piso, queda la de siempre.
            if (AlturaPiso(out float piso)) PlayerPrefs.SetFloat(K + "piso", p.y - piso); else PlayerPrefs.DeleteKey(K + "piso");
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

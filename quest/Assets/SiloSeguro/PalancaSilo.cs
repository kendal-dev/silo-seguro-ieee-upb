// Top 5 · punto 5: la PALANCA del ventilador, al lado del silo (del lado opuesto al panel de decisiones).
//   · Se agarra con el GRIP (botón del costado) de cualquiera de los dos controles, con la punta del control
//     cerca de la bolita (≤ 8 cm), o con la mano: pellizco (índice + pulgar) cerca de la bolita.
//   · 06/12 07:55 (Daniel): SE INVIRTIÓ. En reposo está ARRIBA (automático); BAJARLA abre.
//   · ABAJO   = {"cmd":"manual","duty":100} + {"cmd":"servo","ang":90} (abre la compuerta).
//   · ARRIBA  = {"cmd":"auto"} + {"cmd":"servo","ang":0}.
//   · La variable «arriba» quedó con su nombre viejo: quiere decir ACTIVA (manual), que ahora se ve abajo.
//   · Mientras queda arriba, renueva la orden manual cada 90 s (el firmware vuelve solo a auto a los 2 min).
//   · La puerta abierta le gana: con "puerta" = 1 no manda nada, baja sola y dice «puerta abierta: no arranca».
// Usa el GRIP y no el gatillo: el gatillo derecho ya es «ventilador 60 %» en ControlesPrueba.
// Editor (sin visor): tecla P alterna arriba/abajo.
// Arranca solo (RuntimeInitializeOnLoadMethod), sin tocar Silo.unity. Hecho en el evento (sáb 05/12).
using UnityEngine;
using UnityEngine.InputSystem;

public class PalancaSilo : MonoBehaviour
{
    [Tooltip("Metros desde el borde del silo hacia el costado (lado opuesto al panel de decisiones)")]
    public float alCostado = 0.32f;   // 06/12 08:05: más afuera, para no chocar con los medidores de adentro (izquierda)
    [Tooltip("Distancia máxima de la punta del control / del pellizco a la bolita para agarrarla")]
    public float radioAgarre = 0.08f;
    [Tooltip("Cada cuánto se renueva la orden manual mientras la palanca está arriba (el firmware la suelta a los 120 s)")]
    public float renovarCada = 90f;

    const float Angulo = 40f;          // la palanca va de -40° (abajo) a +40° (arriba)
    const float Largo = 0.13f;         // largo del brazo

    SiloWebSocket silo; RayosX rayos; OVRCameraRig rig;
    Transform cuerpo, pivote, bola;
    PlacaTexto rotulo;
    float angulo = Angulo;             // lo que se ve (reposo = arriba)
    bool arriba;                       // lo que se mandó
    float proximaRenovacion;
    int agarradoPor = -1;              // 0 = control izq · 1 = control der · 2/3 = mano izq/der
    float vibrarHasta = -1f; OVRInput.Controller vibrando = OVRInput.Controller.None;
    string aviso; float avisoHasta;
    string ultimoTexto;
    OVRHand[] manos = new OVRHand[0]; float proximaBusqueda;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<PalancaSilo>() != null) return;
        new GameObject("Palanca silo").AddComponent<PalancaSilo>();
    }

    void Start()
    {
        silo = FindAnyObjectByType<SiloWebSocket>();
        rayos = FindAnyObjectByType<RayosX>();
        rig = FindAnyObjectByType<OVRCameraRig>();

        cuerpo = new GameObject("Palanca (visual)").transform;
        cuerpo.SetParent(transform, false);

        var b = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(b.GetComponent<Collider>());
        b.name = "Base"; b.transform.SetParent(cuerpo, false);
        b.transform.localScale = new Vector3(0.07f, 0.025f, 0.07f);
        b.transform.localPosition = new Vector3(0f, 0.0125f, 0f);
        EstiloSilo.Solido(b.GetComponent<Renderer>(), new Color(0.18f, 0.22f, 0.25f));

        pivote = new GameObject("Pivote").transform;
        pivote.SetParent(cuerpo, false);
        pivote.localPosition = new Vector3(0f, 0.03f, 0f);

        var brazo = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(brazo.GetComponent<Collider>());
        brazo.name = "Brazo"; brazo.transform.SetParent(pivote, false);
        brazo.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);          // eje del cilindro sobre -Z/+Z
        brazo.transform.localPosition = new Vector3(0f, 0f, -Largo * 0.5f);     // sale hacia quien mira
        brazo.transform.localScale = new Vector3(0.014f, Largo * 0.5f, 0.014f);
        EstiloSilo.Solido(brazo.GetComponent<Renderer>(), EstiloSilo.Gris);

        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        Destroy(s.GetComponent<Collider>());
        s.name = "Bola"; s.transform.SetParent(pivote, false);
        s.transform.localPosition = new Vector3(0f, 0f, -Largo);
        s.transform.localScale = Vector3.one * 0.04f;
        bola = s.transform;

        rotulo = EstiloSilo.TextoConPlaca(transform, "Rotulo palanca", new Vector3(0f, -0.06f, 0f), EstiloSilo.AltoDetalle, TextAnchor.LowerCenter, TextAlignment.Center);
        rotulo.gameObject.AddComponent<MirarCamara>();
        Pintar();
        Colocar(true);
    }

    LecturaSilo Lectura => silo != null ? silo.ultima : null;
    bool PuertaAbierta => Lectura != null && Lectura.puerta == 1;

    void Update()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        if (rig == null) rig = FindAnyObjectByType<OVRCameraRig>();
        if (vibrarHasta > 0f && Time.time >= vibrarHasta) { OVRInput.SetControllerVibration(0f, 0f, vibrando); vibrarHasta = -1f; }

        // La puerta abierta le gana: la palanca baja sola y no se manda nada.
        if (PuertaAbierta && (arriba || angulo < Angulo))
        {
            // Si estaba arriba, se devuelve a automático UNA vez: si no, al cerrar la puerta el ventilador
            // volvería al 100 % en manual hasta 2 min con la palanca dibujada abajo. (revisión 14:00)
            if (arriba && silo != null && silo.conectado) { silo.Automatico(); silo.Servo(0); }
            arriba = false; agarradoPor = -1; angulo = Angulo;
            Avisar("puerta abierta: no arranca");
        }

        if (!InicioSilo.Oculto) Agarrar();   // 06/12 10:15

        var kb = Keyboard.current;
        if (kb != null && kb.pKey.wasPressedThisFrame && !InicioSilo.Oculto) Cambiar(!arriba, OVRInput.Controller.None);

        // Renovación: el firmware vuelve solo a automático a los 2 min de la última orden manual.
        if (arriba && !PuertaAbierta && silo != null && Time.time >= proximaRenovacion)
        {
            silo.Manual(100); proximaRenovacion = Time.time + renovarCada;
        }

        if (agarradoPor < 0) angulo = Mathf.MoveTowards(angulo, arriba ? -Angulo : Angulo, 240f * Time.deltaTime);
        Pintar();
    }

    void LateUpdate() { Colocar(false); }

    // ───────────── agarre: grip del control o pellizco de la mano, cerca de la bolita ─────────────

    void Agarrar()
    {
        Vector3 p; bool agarra;
        if (agarradoPor < 0)
        {
            for (int i = 0; i < 4; i++)
                if (Punto(i, out p, out agarra) && agarra && !PuertaAbierta && Vector3.Distance(p, bola.position) <= radioAgarre)
                { agarradoPor = i; Vibrar(i, 0.25f, 0.06f); break; }
            return;
        }
        if (!Punto(agarradoPor, out p, out agarra) || !agarra)
        {
            // al soltar: queda donde está más cerca
            int quien = agarradoPor; agarradoPor = -1;
            Cambiar(angulo < 0f, Control(quien));
            return;
        }
        // el ángulo sale de dónde está la mano respecto del pivote, en el plano de la palanca
        Vector3 q = cuerpo.InverseTransformPoint(p) - pivote.localPosition;
        angulo = Mathf.Clamp(Mathf.Atan2(q.y, Mathf.Max(0.01f, -q.z)) * Mathf.Rad2Deg, -Angulo, Angulo);
        // con histéresis: cruza arriba sobre +20°, abajo bajo -20°
        // invertida (06/12): bajar bajo -20° abre, subir sobre +20° vuelve a automático
        if (!arriba && angulo < -20f) Cambiar(true, Control(agarradoPor));
        else if (arriba && angulo > 20f) Cambiar(false, Control(agarradoPor));
    }

    static OVRInput.Controller Control(int i) => i == 0 ? OVRInput.Controller.LTouch : i == 1 ? OVRInput.Controller.RTouch : OVRInput.Controller.None;

    bool Punto(int i, out Vector3 p, out bool agarra)
    {
        p = Vector3.zero; agarra = false;
        if (i < 2)
        {
            var c = Control(i);
            if (rig == null || !OVRInput.IsControllerConnected(c)) return false;
            var a = i == 0 ? rig.leftControllerAnchor : rig.rightControllerAnchor;
            if (a == null) return false;
            p = a.position + a.forward * 0.03f;
            float g = OVRInput.Get(OVRInput.Axis1D.PrimaryHandTrigger, c);
            agarra = agarradoPor == i ? g > 0.3f : g > 0.6f;   // histéresis
            return true;
        }
        if (Time.time >= proximaBusqueda) { manos = FindObjectsByType<OVRHand>(); proximaBusqueda = Time.time + 2f; }
        var lado = i == 2 ? OVRPlugin.Hand.HandLeft : OVRPlugin.Hand.HandRight;
        foreach (var m in manos)
        {
            if (m == null || !m.IsTracked || m.GetHand() != lado) continue;
            var sk = m.GetComponent<OVRSkeleton>();
            var punta = sk != null ? PuntaIndice(sk) : null;
            p = punta != null ? punta.position : m.transform.position;
            agarra = m.GetFingerIsPinching(OVRHand.HandFinger.Index);
            return true;
        }
        return false;
    }

    // Igual que BotonesMano.PuntaIndice (allí es privada).
    static Transform PuntaIndice(OVRSkeleton sk)
    {
        if (sk == null || !sk.IsInitialized) return null;
        var tipo = sk.GetSkeletonType();
        OVRSkeleton.BoneId id;
        if (tipo == OVRSkeleton.SkeletonType.XRHandLeft || tipo == OVRSkeleton.SkeletonType.XRHandRight) id = OVRSkeleton.BoneId.XRHand_IndexTip;
        else id = OVRSkeleton.BoneId.Hand_IndexTip;
        var huesos = sk.Bones;
        if (huesos == null) return null;
        for (int i = 0; i < huesos.Count; i++) if (huesos[i] != null && huesos[i].Id == id) return huesos[i].Transform;
        return null;
    }

    // ───────────── órdenes ─────────────

    void Cambiar(bool subir, OVRInput.Controller control)
    {
        if (subir == arriba) return;
        if (subir && PuertaAbierta) { Avisar("puerta abierta: no arranca"); agarradoPor = -1; return; }
        if (silo == null || !silo.conectado) { Avisar("sin conexión: no se mandó"); agarradoPor = -1; return; }
        arriba = subir;
        if (subir) { silo.Manual(100); silo.Servo(90); proximaRenovacion = Time.time + renovarCada; }
        else { silo.Automatico(); silo.Servo(0); }
        aviso = null;
        if (control != OVRInput.Controller.None) Vibrar(control == OVRInput.Controller.LTouch ? 0 : 1, 0.6f, 0.12f);
    }

    void Vibrar(int i, float fuerza, float segundos)
    {
        var c = Control(i);
        if (c == OVRInput.Controller.None || !Application.isPlaying) return;
        if (vibrarHasta > 0f && vibrando != c) OVRInput.SetControllerVibration(0f, 0f, vibrando);
        OVRInput.SetControllerVibration(0.5f, fuerza, c);
        vibrando = c; vibrarHasta = Time.time + segundos;
    }

    void Avisar(string s) { aviso = s; avisoHasta = Time.time + 4f; }

    // Si se saca el visor con la palanca arriba, vuelve a automático (igual que el gatillo de ControlesPrueba).
    void OnApplicationPause(bool pausa) { if (pausa && arriba && silo != null && silo.conectado) { arriba = false; silo.Automatico(); silo.Servo(0); } }
    void OnDisable() { if (vibrarHasta > 0f) OVRInput.SetControllerVibration(0f, 0f, vibrando); vibrarHasta = -1f; }

    // ───────────── se ve ─────────────

    void Pintar()
    {
        if (pivote) pivote.localRotation = Quaternion.Euler(angulo, 0f, 0f);   // + = la bola sube
        bool puerta = PuertaAbierta;
        string s; Color c;
        if (puerta) { s = "Palanca: puerta abierta: no arranca"; c = EstiloSilo.Rojo; }
        else if (aviso != null && Time.time < avisoHasta) { s = "Palanca: " + aviso; c = EstiloSilo.Ambar; }
        else if (arriba && (silo == null || !silo.conectado)) { s = "Palanca: sin conexión (la placa vuelve sola a automático en 2 min)"; c = EstiloSilo.Ambar; }
        else if (arriba) { s = "Palanca: VENTILADOR 100 %"; c = EstiloSilo.Cian; }
        else { s = "Palanca: AUTOMÁTICO"; c = EstiloSilo.Verde; }
        if (bola) { var r = bola.GetComponent<Renderer>(); if (r) EstiloSilo.Solido(r, agarradoPor >= 0 ? EstiloSilo.Tinta : c); }
        if (rotulo != null && s != ultimoTexto) { ultimoTexto = s; rotulo.Poner(s); rotulo.ColorBorde(c); }
    }

    // A la IZQUIERDA del silo vista desde quien mira (el panel de decisiones va a la derecha), apoyada en la base.
    void Colocar(bool deUna)
    {
        if (agarradoPor >= 0) return;          // no se mueve mientras se la agarra
        if (rayos == null) rayos = FindAnyObjectByType<RayosX>();
        var cam = Camera.main;
        Vector3 baseSilo = rayos != null ? rayos.transform.position : new Vector3(0f, 0.8f, 0.6f);
        Vector3 ojos = cam != null ? cam.transform.position : new Vector3(0f, 1.5f, 0f);
        Vector3 haciaSilo = baseSilo - ojos; haciaSilo.y = 0f;
        if (haciaSilo.sqrMagnitude < 1e-4f) haciaSilo = Vector3.forward;
        haciaSilo.Normalize();
        Vector3 derecha = Vector3.Cross(Vector3.up, haciaSilo);
        float radio = rayos != null ? rayos.radio : 0.12f;
        // 06/12 07:55 (Daniel): 6 cm más abajo que la base del balde, como la perilla del ventilador
        Vector3 objetivo = baseSilo - derecha * (radio + alCostado) - haciaSilo * 0.24f + Vector3.down * 0.10f;   // 08:30 (Daniel): más abajo y más adelante
        transform.position = deUna ? objetivo : Vector3.Lerp(transform.position, objetivo, Time.deltaTime * 3f);
        transform.rotation = Quaternion.LookRotation(haciaSilo, Vector3.up);   // el brazo sale hacia quien mira (-Z)
    }
}

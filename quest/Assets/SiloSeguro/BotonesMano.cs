// 🆕 04/12: botones de realidad mixta para probar el ESP32 SIN CONTROLES (los controles no tienen pilas).
// Aparecen flotando frente a Daniel y se aprietan con la punta del dedo índice (seguimiento de manos):
//   LUZ VERDE (prende/apaga) · LUZ ROJA (prende/apaga) · BUZZER (pitido 300 ms) · TERMINAR (fin de la prueba)
//   y un botón chico «ACOMODAR» que vuelve a poner el panel frente a la cabeza.
// 🆕 04/12 noche: NAVIDAD (dorado, 2.ª fila): Jingle Bells sintetizado en el visor + LEDs y buzzer de la placa
//   al compás + nieve + guirnalda. Tocarlo otra vez lo corta. El show vive en BotonesManoNavidad.cs.
// En el Editor (sin manos) se aprietan con un clic del mouse.
// El dedo se lee de los OVRSkeleton de la escena (los pone el menú Silo → AgregarManos). Se dispara al ENTRAR
// al botón viniendo de adelante, y no se repite hasta que el dedo sale (histéresis) + 0,35 s de enfriamiento.
// Convive con ControlesPrueba: si hay controles con pilas, A/B/X/Y siguen andando.
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public partial class BotonesMano : MonoBehaviour
{
    [Tooltip("La conexión al silo. Vacío = la busca en la escena")]
    public SiloWebSocket silo;
    [Tooltip("Material URP/Unlit OPACO del que se copian los colores (PanelFondo.mat). Así el shader entra al APK")]
    public Material materialBase;

    [Header("Dónde aparece")]
    [Tooltip("Metros delante de los ojos")] public float distancia = 0.45f;
    [Tooltip("Metros por debajo de los ojos")] public float abajo = 0.25f;
    [Tooltip("Si te alejás más que esto, el panel te sigue")] public float distanciaMaxima = 1.2f;

    [Header("Botones")]
    public float separacion = 0.09f;
    [Tooltip("Diámetro del disco que se aprieta")] public float diametro = 0.06f;
    [Tooltip("Radio de la zona que cuenta como apretar (un poco más que el disco)")] public float radioPresion = 0.035f;
    [Tooltip("Hasta cuánto detrás de la cara del botón sigue contando")] public float profundidad = 0.02f;
    public float enfriamiento = 0.35f;
    public int msPitido = 300;

    const float DuracionPrueba = 30f;   // igual que el ESP32 (pruebaHasta = millis() + 30000)
    const float Grosor = 0.010f;        // grosor del disco
    const float ZReposo = -0.002f;      // centro del disco en reposo (negativo = hacia el usuario)
    const float Hundir = 0.010f;        // cuánto se hunde al apretar
    static float ZCara => ZReposo - Grosor * 0.5f;   // cara del disco en reposo

    enum Accion { Verde, Rojo, Buzzer, Terminar, Acomodar, Navidad, Compuerta, Ventilador }

    class Boton
    {
        public Accion accion;
        public Transform pivote, tapa;
        public Renderer disco, aro;
        public Material matDisco, matAro;
        public TextMesh cara, etiqueta;
        public Color color;
        public float radio;             // radio de presión de este botón
        public float flashHasta, errorHasta, ultimoDisparo = -10f;
        public float hundido;           // 0..1, lo que se ve
        public float empuje;            // 0..1, lo que empuja el dedo este frame
    }

    // Estado de cada dedo contra cada botón
    class Dedo
    {
        public bool[] adelante = new bool[8];    // uno por botón (hay 6)
        public bool[] bloqueado = new bool[8];
        public Transform punto;         // la bolita que marca la punta del dedo
    }

    readonly List<Boton> botones = new List<Boton>();
    readonly Dictionary<OVRSkeleton, Dedo> dedos = new Dictionary<OVRSkeleton, Dedo>();
    OVRSkeleton[] esqueletos = new OVRSkeleton[0];
    float proximaBusqueda;

    Transform raiz;
    TextMesh textoEstado, textoUltimo;
    AudioSource audioFuente;
    AudioClip clipClic, clipError;
    Material matPunto;
    Material matPlaca;                  // la placa de fondo (el destello final la pinta)

    bool colocado;
    int framesEsperados;
    float bloqueoHasta;                 // tras mover el panel, nada se dispara un ratito
    float lejosDesde = -1f;

    bool ledV, ledR;                    // lo que la app cree que muestran los LEDs durante la prueba
    float pruebaHasta, ultimaOrdenLed = -100f;
    string ultimo = "Tocá un botón con la punta del dedo";
    float ultimoHasta;
    bool ultimoEsError;
    float proximoTexto;

    static readonly Color Verde = new Color(0.20f, 0.90f, 0.45f);
    static readonly Color Rojo = new Color(1.00f, 0.25f, 0.30f);
    static readonly Color Ambar = new Color(1.00f, 0.72f, 0.15f);
    static readonly Color Gris = new Color(0.62f, 0.66f, 0.70f);
    static readonly Color Azul = new Color(0.35f, 0.65f, 1.00f);
    static readonly Color Dorado = new Color(1.00f, 0.80f, 0.22f);
    static readonly Color ColorPlaca = new Color(0.04f, 0.07f, 0.08f);
    const float PlacaAncho = 0.42f, PlacaAlto = 0.31f, PlacaCentroY = -0.045f;   // la guirnalda la rodea
    static readonly int ColorId = Shader.PropertyToID("_BaseColor");
    static readonly int ColorLegacyId = Shader.PropertyToID("_Color");

    // ───────────────────────────── arranque ─────────────────────────────

    void Start()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        CrearSonidos();
        PrepararMusica();                   // Jingle Bells se sintetiza en otro hilo, antes de que lo pidan
        CrearPanel();
        raiz.gameObject.SetActive(false);   // aparece cuando la cabeza ya tiene pose
        if (OVRManager.display != null) OVRManager.display.RecenteredPose += AlRecentrar;
    }

    void OnDestroy()
    {
        CortarNavidadSiHay();               // siempre termina con fin_prueba
        DestruirNavidad();
        if (OVRManager.display != null) OVRManager.display.RecenteredPose -= AlRecentrar;
        if (raiz != null) Destroy(raiz.gameObject);
        foreach (var dd in dedos.Values) if (dd.punto != null) Destroy(dd.punto.gameObject);
    }

    void AlRecentrar() { colocado = false; framesEsperados = 0; }

    void CrearPanel()
    {
        raiz = new GameObject("Botones mano (panel)").transform;

        // 🔧 04/12 noche: 6 botones en DOS filas. Fila 1 (y = 0): verde · rojo · buzzer · terminar.
        // Fila 2 (y = −11 cm): NAVIDAD al centro y ACOMODAR debajo de TERMINAR. La placa pasa de 46 × 20 cm a
        // 42 × 31 cm, centrada: cubre de y = +11 cm (renglones de estado) a y = −20 cm (renglón «último»).
        float x0 = -1.5f * separacion;
        float y2 = -0.11f;

        // Placa de fondo, oscura y opaca, 1,2 cm detrás de los botones
        var placa = GameObject.CreatePrimitive(PrimitiveType.Quad);
        QuitarCollider(placa);
        placa.name = "Placa";
        placa.transform.SetParent(raiz, false);
        placa.transform.localPosition = new Vector3(0f, PlacaCentroY, 0.012f);
        placa.transform.localScale = new Vector3(PlacaAncho, PlacaAlto, 1f);
        matPlaca = NuevoMaterial(ColorPlaca);
        placa.GetComponent<Renderer>().sharedMaterial = matPlaca;

        // Renglón de estado arriba y renglón de «último» abajo de todo
        textoEstado = NuevoTexto(raiz, "Estado", new Vector3(-0.185f, 0.100f, -0.001f), 0.0016f, TextAnchor.UpperLeft, TextAlignment.Left);
        textoUltimo = NuevoTexto(raiz, "Ultimo", new Vector3(0f, -0.182f, -0.001f), 0.0016f, TextAnchor.UpperCenter, TextAlignment.Center);

        botones.Add(NuevoBoton(Accion.Verde, "LUZ VERDE", Verde, new Vector3(x0, 0f, 0f), diametro));
        botones.Add(NuevoBoton(Accion.Rojo, "LUZ ROJA", Rojo, new Vector3(x0 + separacion, 0f, 0f), diametro));
        botones.Add(NuevoBoton(Accion.Buzzer, "BUZZER", Ambar, new Vector3(x0 + 2f * separacion, 0f, 0f), diametro));
        botones.Add(NuevoBoton(Accion.Terminar, "TERMINAR", Gris, new Vector3(x0 + 3f * separacion, 0f, 0f), diametro));
        // 🔧 05/12 18:15: fila 2 en grilla: COMPUERTA · NAVIDAD · VENTILADOR · ACOMODAR (el panel de control aparte se quitó)
        botones.Add(NuevoBoton(Accion.Navidad, "NAVIDAD", Dorado, new Vector3(x0 + separacion, y2, 0f), diametro));
        botones.Add(NuevoBoton(Accion.Ventilador, "VENTILADOR", Verde, new Vector3(x0 + 2f * separacion, y2, 0f), diametro));
        // 🆕 05/12 (evento): COMPUERTA abre (90°) y cierra (0°) el servo, a la izquierda de NAVIDAD
        botones.Add(NuevoBoton(Accion.Compuerta, "COMPUERTA", Azul, new Vector3(x0, y2, 0f), diametro));
        // ACOMODAR, chico, debajo de TERMINAR (en la fila 1 a la derecha ensanchaba la placa a 46 cm)
        botones.Add(NuevoBoton(Accion.Acomodar, "ACOMODAR", Azul, new Vector3(x0 + 3f * separacion, y2, 0f), 0.032f));

        Escribir();
    }

    Boton NuevoBoton(Accion accion, string nombre, Color color, Vector3 pos, float diam)
    {
        var b = new Boton { accion = accion, color = color, radio = accion == Accion.Acomodar ? 0.022f : radioPresion };
        var piv = new GameObject("Boton " + nombre).transform;
        piv.SetParent(raiz, false);
        piv.localPosition = pos;
        b.pivote = piv;

        // Aro / base: un poco más ancho que el disco, detrás
        var aro = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        QuitarCollider(aro);
        aro.name = "Aro";
        aro.transform.SetParent(piv, false);
        aro.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // el eje del cilindro mira al usuario
        aro.transform.localPosition = new Vector3(0f, 0f, 0.008f);
        aro.transform.localScale = new Vector3(diam * 1.28f, 0.003f, diam * 1.28f);
        b.aro = aro.GetComponent<Renderer>();
        b.matAro = NuevoMaterial(color * 0.25f);
        b.aro.sharedMaterial = b.matAro;

        // Tapa: el disco que se hunde (pivote propio para mover disco y texto juntos)
        var tapa = new GameObject("Tapa").transform;
        tapa.SetParent(piv, false);
        tapa.localPosition = new Vector3(0f, 0f, ZReposo);
        b.tapa = tapa;
        var disco = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        QuitarCollider(disco);
        disco.name = "Disco";
        disco.transform.SetParent(tapa, false);
        disco.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        disco.transform.localScale = new Vector3(diam, Grosor * 0.5f, diam);   // el cilindro de Unity mide 2 de alto
        b.disco = disco.GetComponent<Renderer>();
        b.matDisco = NuevoMaterial(color);
        b.disco.sharedMaterial = b.matDisco;

        // Texto sobre la cara del disco (se hunde con él)
        b.cara = NuevoTexto(tapa, "Cara", new Vector3(0f, 0f, -Grosor * 0.5f - 0.0012f),
                            accion == Accion.Acomodar ? 0.0010f : 0.0018f, TextAnchor.MiddleCenter, TextAlignment.Center);
        b.cara.color = new Color(0.05f, 0.05f, 0.06f);
        b.cara.text = accion == Accion.Buzzer ? "BIP" : accion == Accion.Terminar ? "FIN" : accion == Accion.Acomodar ? "AQUÍ"
                    : accion == Accion.Navidad ? "♪" : accion == Accion.Compuerta ? "ABRIR" : accion == Accion.Ventilador ? "AUTO" : "OFF";

        // Etiqueta grande debajo
        if (accion != Accion.Acomodar)
        {
            b.etiqueta = NuevoTexto(piv, "Etiqueta", new Vector3(0f, -diam * 0.5f - 0.012f, -0.001f), 0.0021f,
                                    TextAnchor.UpperCenter, TextAlignment.Center);
            b.etiqueta.text = nombre;
            b.etiqueta.color = Color.Lerp(color, Color.white, 0.35f);
        }
        else
        {
            b.etiqueta = NuevoTexto(piv, "Etiqueta", new Vector3(0f, -diam * 0.5f - 0.010f, -0.001f), 0.0014f,
                                    TextAnchor.UpperCenter, TextAlignment.Center);
            b.etiqueta.text = nombre;
            b.etiqueta.color = Color.Lerp(color, Color.white, 0.35f);
        }

        // Collider solo para el clic del mouse en el Editor (el dedo se mide con geometría, no con física)
        var col = piv.gameObject.AddComponent<SphereCollider>();
        col.radius = diam * 0.6f;
        col.center = new Vector3(0f, 0f, ZReposo);
        return b;
    }

    // ───────────────────────────── cada frame ─────────────────────────────

    void Update()
    {
        Colocar();
        ClicMouse();
        SincronizarConElSilo();
        RenovarVentilador();
        ActualizarNavidad();
        if (Time.time >= proximoTexto) Escribir();
    }

    // Después de que OVRCameraRig y OVRSkeleton movieron cabeza y huesos
    void LateUpdate()
    {
        foreach (var b in botones) b.empuje = 0f;
        if (colocado && raiz.gameObject.activeSelf) Dedos();
        Animar();
    }

    // ───────────────────────────── dónde va el panel ─────────────────────────────

    void Colocar()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (!colocado)
        {
            // Espera unos frames a que el visor entregue una pose válida (en el Editor, a los 2 s igual aparece)
            framesEsperados++;
            bool poseLista = cam.transform.localPosition.sqrMagnitude > 1e-6f || Time.time > 2f;
            if (framesEsperados < 15 || !poseLista) return;
            PonerFrente(cam.transform);
            return;
        }
        // Si te alejaste más de 1,2 m durante más de 1,5 s, el panel viene a vos
        Vector3 d = raiz.position - cam.transform.position; d.y = 0f;
        if (d.magnitude > distanciaMaxima)
        {
            if (lejosDesde < 0f) lejosDesde = Time.time;
            else if (Time.time - lejosDesde > 1.5f) PonerFrente(cam.transform);
        }
        else lejosDesde = -1f;
    }

    void PonerFrente(Transform cabeza)
    {
        Vector3 fwd = cabeza.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 pos = cabeza.position + fwd * distancia - Vector3.up * abajo;
        raiz.position = pos;
        // Mira al usuario: la cara de los botones queda perpendicular a la línea de la mirada
        Vector3 mirar = pos - cabeza.position;
        raiz.rotation = Quaternion.LookRotation(mirar.sqrMagnitude > 1e-6f ? mirar : fwd, Vector3.up);
        raiz.gameObject.SetActive(!Oculto);   // 🆕 05/12 20:30: con la consola (PanelControl) este panel queda escondido
        colocado = true;
        lejosDesde = -1f;
        bloqueoHasta = Time.time + 0.6f;
        foreach (var dd in dedos.Values) for (int i = 0; i < dd.bloqueado.Length; i++) { dd.bloqueado[i] = true; dd.adelante[i] = false; }
    }

    // ───────────────────────────── el dedo ─────────────────────────────

    void Dedos()
    {
        if (Time.time >= proximaBusqueda)
        {
            esqueletos = FindObjectsByType<OVRSkeleton>();
            proximaBusqueda = Time.time + 2f;
        }
        foreach (var sk in esqueletos)
        {
            if (sk == null) continue;
            if (!dedos.TryGetValue(sk, out var dedo)) { dedo = new Dedo(); dedos[sk] = dedo; }
            Transform punta = sk.isActiveAndEnabled && sk.IsInitialized && sk.IsDataValid && sk.IsDataHighConfidence ? PuntaIndice(sk) : null;
            if (punta == null)
            {
                // Sin dato este frame: se conserva el estado (no se «sale» del botón por un parpadeo del tracking)
                if (dedo.punto != null) dedo.punto.gameObject.SetActive(false);
                continue;
            }
            Vector3 p = punta.position;
            MostrarPunto(dedo, p);
            for (int i = 0; i < botones.Count; i++) Probar(botones[i], i, dedo, p);
        }
    }

    // OVR y OpenXR numeran los huesos distinto (el 10 de OpenXR es otro hueso en OVR): se elige por tipo.
    static Transform PuntaIndice(OVRSkeleton sk)
    {
        var tipo = sk.GetSkeletonType();
        OVRSkeleton.BoneId id;
        if (tipo == OVRSkeleton.SkeletonType.XRHandLeft || tipo == OVRSkeleton.SkeletonType.XRHandRight) id = OVRSkeleton.BoneId.XRHand_IndexTip;
        else if (tipo == OVRSkeleton.SkeletonType.HandLeft || tipo == OVRSkeleton.SkeletonType.HandRight) id = OVRSkeleton.BoneId.Hand_IndexTip;
        else return null;
        var huesos = sk.Bones;
        if (huesos == null) return null;
        for (int i = 0; i < huesos.Count; i++)
            if (huesos[i] != null && huesos[i].Id == id) return huesos[i].Transform;
        return null;
    }

    void Probar(Boton b, int i, Dedo dedo, Vector3 puntaMundo)
    {
        Vector3 q = b.pivote.InverseTransformPoint(puntaMundo);   // el pivote no tiene escala: metros
        float r = new Vector2(q.x, q.y).magnitude;
        float z = q.z;                                           // negativo = delante del botón (lado del usuario)
        float zCara = ZCara;

        // Cuánto empuja (para que el disco siga al dedo)
        if (r < b.radio && z > zCara - 0.002f && z < zCara + profundidad + 0.02f)
            b.empuje = Mathf.Max(b.empuje, Mathf.Clamp01((z - zCara) / Hundir));

        // Histéresis: se libera cuando el dedo sale de costado, vuelve 1 cm hacia atrás o se va muy por detrás
        if (dedo.bloqueado[i] && (r > b.radio * 1.25f || z < zCara - 0.010f || z > zCara + 0.06f)) dedo.bloqueado[i] = false;

        // 🔧 Entre «armado» (6 mm delante) y «dentro» (1 mm antes de la cara) hay 5 mm de margen: un dedo quieto
        // justo sobre la cara, con el temblor del tracking, ya no se arma y dispara solo.
        bool dentro = r < b.radio && z >= zCara - 0.001f && z <= zCara + profundidad + 0.02f;   // +2 cm: empujones rápidos
        if (dentro && dedo.adelante[i] && !dedo.bloqueado[i])
        {
            dedo.bloqueado[i] = true;
            dedo.adelante[i] = false;
            if (Time.time >= bloqueoHasta && Time.time - b.ultimoDisparo >= enfriamiento) Disparar(b);
            return;
        }

        // «Viene de adelante»: estuvo delante de la cara, centrado y a menos de 12 cm
        if (z < zCara - 0.006f && z > zCara - 0.12f && r < b.radio * 1.4f) dedo.adelante[i] = true;
        else if (r > b.radio * 1.4f || z > zCara + profundidad + 0.02f) dedo.adelante[i] = false;
    }

    void MostrarPunto(Dedo dedo, Vector3 p)
    {
        if (dedo.punto == null)
        {
            var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            QuitarCollider(s);
            s.name = "Punta del índice";
            s.transform.localScale = Vector3.one * 0.012f;
            if (matPunto == null) matPunto = NuevoMaterial(new Color(0.85f, 0.97f, 1f));
            s.GetComponent<Renderer>().sharedMaterial = matPunto;
            dedo.punto = s.transform;
        }
        // Solo se ve cerca del panel (a menos de 20 cm): ayuda a apuntar sin ensuciar la vista
        bool cerca = (p - raiz.position).sqrMagnitude < 0.04f;
        dedo.punto.gameObject.SetActive(cerca);
        if (cerca) dedo.punto.position = p;
    }

    // ───────────────────────────── el mouse (Editor) ─────────────────────────────

    void ClicMouse()
    {
        var m = UnityEngine.InputSystem.Mouse.current;
        if (Oculto || m == null || !m.leftButton.wasPressedThisFrame || !colocado) return;
        var cam = Camera.main;
        if (cam == null) return;
        var rayo = cam.ScreenPointToRay(m.position.ReadValue());
        if (!Physics.Raycast(rayo, out var hit, 10f)) return;
        foreach (var b in botones)
            if (hit.collider != null && hit.collider.transform == b.pivote)
            {
                if (Time.time - b.ultimoDisparo >= enfriamiento) { b.empuje = 1f; Disparar(b); }
                return;
            }
    }

    // ───────────────────────────── acciones ─────────────────────────────

    bool EnPrueba => Time.time < pruebaHasta;

    // Fuera de la prueba, el LED sigue la regla del ESP32 (verde = estable/ventilando/manual, rojo = el resto).
    bool VerdeSegunRegla()
    {
        var l = silo != null ? silo.ultima : null;
        if (l == null || string.IsNullOrEmpty(l.estado)) return false;
        return l.estado == "ventilando" || l.estado == "estable" || l.estado == "manual";
    }

    void Disparar(Boton b)
    {
        b.ultimoDisparo = Time.time;
        // Durante el show, cualquier otro botón (menos ACOMODAR) primero lo corta: manda fin_prueba y sigue
        if (b.accion != Accion.Navidad && b.accion != Accion.Acomodar) CortarNavidadSiHay();
        bool ok;
        switch (b.accion)
        {
            case Accion.Navidad: ok = AlternarNavidad(); break;
            case Accion.Verde: ok = AlternarLed("verde"); break;
            case Accion.Rojo: ok = AlternarLed("rojo"); break;
            case Accion.Buzzer:
                ok = silo != null && silo.Pitido(msPitido);
                Avisar(ok ? "BUZZER: pitido de " + msPitido + " ms" : "BUZZER: sin conexión, no se mandó", !ok);
                break;
            case Accion.Compuerta:
                {
                    bool abrir = !compuertaAbierta;
                    ok = silo != null && silo.Servo(abrir ? 90 : 0);
                    if (ok) { compuertaAbierta = abrir; pruebaHasta = Time.time + DuracionPrueba; b.cara.text = abrir ? "CERRAR" : "ABRIR"; }
                    Avisar(ok ? "COMPUERTA: " + (abrir ? "abierta (90°)" : "cerrada (0°)") : "COMPUERTA: sin conexión, no se mandó", !ok);
                }
                break;
            case Accion.Ventilador:
                {
                    // Cada toque: AUTO → 30 % → 60 % → 100 % → 0 % → AUTO. Con la puerta abierta, la placa manda (0 %).
                    var lv = silo != null ? silo.ultima : null;
                    ok = silo != null && silo.conectado;
                    if (ok && lv != null && lv.puerta == 1) { Avisar("VENTILADOR: puerta abierta, bloqueado por seguridad", true); ok = false; break; }
                    if (!ok) { Avisar("VENTILADOR: sin conexión, no se mandó", true); break; }
                    pasoVent = (pasoVent + 1) % PasosVent.Length;
                    int d = PasosVent[pasoVent];
                    if (d < 0) { silo.Automatico(); dutyVent = -1; b.cara.text = "AUTO"; Avisar("VENTILADOR: automático (decide la placa)", false); }
                    else { silo.Manual(d); dutyVent = d; proxVent = Time.time + 90f; b.cara.text = d + "%"; Avisar("VENTILADOR: manual al " + d + " %", false); }
                }
                break;
            case Accion.Terminar:
                ok = silo != null && silo.FinPrueba();
                if (ok) pruebaHasta = 0f;
                Avisar(ok ? "Prueba terminada: los LEDs vuelven a la regla del silo" : "TERMINAR: sin conexión, no se mandó", !ok);
                break;
            default:
                var cam = Camera.main;
                if (cam != null) PonerFrente(cam.transform);
                ok = true;
                Avisar("Panel acomodado frente a vos", false);
                break;
        }
        if (ok) { b.flashHasta = Time.time + 0.18f; Sonar(clipClic, 0.9f); }
        else { b.errorHasta = Time.time + 0.6f; Sonar(clipError, 0.8f); }
        Debug.Log("Silo botones: " + b.accion + (ok ? " ok" : " sin conexión"));
    }

    bool compuertaAbierta;   // 🆕 05/12

    // ───── 🆕 05/12 20:30: la CONSOLA (PanelControl) usa estos botones sin mostrar este panel ─────
    // Daniel: «el profesional con los botones de este simple». Las órdenes, el estado de los LEDs y el show de
    // Navidad siguen viviendo acá; la consola solo los llama. Oculto = true esconde el panel y apaga su toque.
    public static bool Oculto = true;
    public static BotonesMano Instancia { get; private set; }
    void Awake() { Instancia = this; }
    public bool Ejecutar(string que)
    {
        Accion a;
        switch (que)
        {
            case "verde": a = Accion.Verde; break;
            case "rojo": a = Accion.Rojo; break;
            case "buzzer": a = Accion.Buzzer; break;
            case "navidad": a = Accion.Navidad; break;
            case "terminar": a = Accion.Terminar; break;
            default: return false;
        }
        foreach (var b in botones) if (b.accion == a) { Disparar(b); return true; }
        return false;
    }
    public bool LedVerde => VerdePrendido;
    public bool LedRojo => RojoPrendido;
    public bool NavidadSonando => showActivo || esperandoMusica;
    public bool EnPruebaPublico => EnPrueba;
    public string UltimoAviso => Time.time < ultimoHasta ? ultimo : null;
    public bool UltimoFueError => ultimoEsError;
    static readonly int[] PasosVent = { -1, 30, 60, 100, 0 };   // -1 = automático
    int pasoVent, dutyVent = -1; float proxVent;   // 🆕 05/12 18:15: el manual de la placa dura 2 min; se renueva cada 90 s

    void RenovarVentilador()
    {
        if (dutyVent < 0 || silo == null || !silo.conectado) return;
        var l = silo.ultima;
        if (l != null && l.puerta == 1) { dutyVent = -1; pasoVent = 0; ActualizarCaraVent("AUTO"); return; }   // la puerta le gana
        if (Time.time >= proxVent) { silo.Manual(dutyVent); proxVent = Time.time + 90f; }
    }

    void ActualizarCaraVent(string t) { foreach (var b in botones) if (b.accion == Accion.Ventilador) b.cara.text = t; }

    bool AlternarLed(string color)
    {
        if (!EnPrueba) { ledV = VerdeSegunRegla(); ledR = !ledV; }   // el ESP32 copia los LEDs actuales al entrar
        bool nuevo = color == "verde" ? !ledV : !ledR;
        string nombre = color == "verde" ? "LUZ VERDE" : "LUZ ROJA";
        if (silo == null || !silo.Led(color, nuevo)) { Avisar(nombre + ": sin conexión, no se mandó", true); return false; }
        if (color == "verde") ledV = nuevo; else ledR = nuevo;
        pruebaHasta = Time.time + DuracionPrueba;
        ultimaOrdenLed = Time.time;
        Avisar(nombre + ": " + (nuevo ? "prendida" : "apagada"), false);
        return true;
    }

    // Si el ESP32 dice que ya no está en prueba (se reinició o venció su reloj), la app le cree.
    void SincronizarConElSilo()
    {
        var l = silo != null ? silo.ultima : null;
        if (l == null || !EnPrueba) return;
        if (l.prueba == 0 && Time.time - ultimaOrdenLed > 4f) pruebaHasta = 0f;   // 4 s: dos lecturas de margen
    }

    // Lo que muestran los LEDs según la app: en prueba, lo que mandó; fuera de prueba, la regla del silo.
    bool VerdePrendido => EnPrueba ? ledV : (silo != null && silo.conectado && VerdeSegunRegla());
    bool RojoPrendido => EnPrueba ? ledR : (silo != null && silo.conectado && silo.ultima != null && !string.IsNullOrEmpty(silo.ultima.estado) && !VerdeSegunRegla());

    void Avisar(string texto, bool error)
    {
        ultimo = texto; ultimoEsError = error; ultimoHasta = Time.time + (error ? 3f : 6f);
        Escribir();
    }

    // ───────────────────────────── lo que se ve ─────────────────────────────

    void Animar()
    {
        float dt = Time.deltaTime;
        foreach (var b in botones)
        {
            bool flash = Time.time < b.flashHasta;
            float meta = flash ? 1f : b.empuje;
            // Baja rápido (sigue al dedo) y sube con resorte suave
            float vel = meta > b.hundido ? 30f : 10f;
            b.hundido = Mathf.Lerp(b.hundido, meta, 1f - Mathf.Exp(-vel * dt));
            b.tapa.localPosition = new Vector3(0f, 0f, ZReposo + Hundir * b.hundido);

            bool prendido = b.accion == Accion.Verde ? VerdePrendido : b.accion == Accion.Rojo ? RojoPrendido : false;
            bool esLuz = b.accion == Accion.Verde || b.accion == Accion.Rojo;
            if (b.accion == Accion.Navidad && Time.time >= b.errorHasta) { AnimarBotonNavidad(b, flash); continue; }
            Color c;
            if (Time.time < b.errorHasta)
            {
                // Error: parpadeo rojo
                c = Mathf.Repeat(Time.time * 8f, 1f) < 0.5f ? Rojo : Rojo * 0.35f;
            }
            else if (flash) c = Color.Lerp(b.color, Color.white, 0.55f);
            else if (esLuz) c = prendido ? b.color : b.color * 0.32f;
            else c = Color.Lerp(b.color * 0.75f, b.color, b.hundido);
            c.a = 1f;
            PintarMaterial(b.matDisco, c);
            Color ca = (esLuz && prendido) || flash ? b.color * 0.75f : b.color * 0.22f; ca.a = 1f;
            PintarMaterial(b.matAro, ca);

            if (esLuz)
            {
                // Apagado el disco queda oscuro: el texto pasa a claro para que «OFF» se lea en passthrough
                string txt = prendido ? "ON" : "OFF";
                if (b.cara.text != txt) b.cara.text = txt;   // TextMesh rehace la malla en cada asignación
                Color ct = prendido || flash ? new Color(0.05f, 0.05f, 0.06f) : new Color(0.90f, 0.93f, 0.95f);
                if (b.cara.color != ct) b.cara.color = ct;
            }
        }
    }

    void Escribir()
    {
        proximoTexto = Time.time + 0.25f;
        if (textoEstado == null) return;
        var l = silo != null ? silo.ultima : null;
        string linea1, linea2;
        if (silo == null) { linea1 = "No hay objeto Silo en la escena"; linea2 = ""; }
        else if (!silo.conectado) { linea1 = "Sin conexión con el silo"; linea2 = "El Quest tiene que estar en el WiFi «SiloSeguro»"; }
        else
        {
            linea1 = "Conectado al silo";
            linea2 = l == null || string.IsNullOrEmpty(l.estado) ? "esperando la primera lectura…"
                   : "Estado: " + l.estado + " · puerta " + (l.puerta == 1 ? "ABIERTA" : "cerrada") +
                     (EnPrueba ? " · prueba " + Mathf.CeilToInt(pruebaHasta - Time.time) + " s" : (l.prueba == 1 ? " · en prueba" : ""));
        }
        textoEstado.text = linea1 + "\n" + linea2;
        textoEstado.color = silo != null && silo.conectado ? new Color(0.75f, 1f, 0.85f) : new Color(1f, 0.55f, 0.55f);

        bool vigente = Time.time < ultimoHasta || ultimoHasta == 0f;
        textoUltimo.text = vigente ? ultimo : "";
        textoUltimo.color = ultimoEsError ? new Color(1f, 0.45f, 0.45f) : new Color(0.85f, 0.92f, 0.95f);
    }

    // ───────────────────────────── utilidades ─────────────────────────────

    Material NuevoMaterial(Color c)
    {
        Material m;
        if (materialBase != null) m = new Material(materialBase);
        else
        {
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Unlit/Color");
            m = new Material(sh);
        }
        PintarMaterial(m, c);
        return m;
    }

    // URP/Unlit usa _BaseColor; el respaldo (Unlit/Color) usa _Color. Nunca Material.color a ciegas: avisa cada frame si falta.
    static void PintarMaterial(Material m, Color c)
    {
        c.a = 1f;
        if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        else if (m.HasProperty(ColorLegacyId)) m.SetColor(ColorLegacyId, c);
    }

    static TextMesh NuevoTexto(Transform padre, string nombre, Vector3 pos, float tam, TextAnchor ancla, TextAlignment alin)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var t = go.AddComponent<TextMesh>();
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fuente != null) { t.font = fuente; go.GetComponent<MeshRenderer>().sharedMaterial = fuente.material; }
        t.fontSize = 64; t.characterSize = tam;
        t.anchor = ancla; t.alignment = alin;
        t.color = Color.white;
        return t;
    }

    static void QuitarCollider(GameObject go)
    {
        var c = go.GetComponent<Collider>();
        if (c != null) Destroy(c);
    }

    void CrearSonidos()
    {
        audioFuente = gameObject.AddComponent<AudioSource>();
        audioFuente.playOnAwake = false;
        audioFuente.spatialBlend = 0f;
        int fs = AudioSettings.outputSampleRate > 0 ? AudioSettings.outputSampleRate : 48000;

        // Clic: un «tic» corto y brillante (2,2 kHz + un poco de ruido, 45 ms, caída rápida)
        int n = Mathf.RoundToInt(fs * 0.045f);
        var datos = new float[n];
        var rnd = new System.Random(7);
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)fs;
            float env = Mathf.Exp(-t * 90f);
            datos[i] = env * (0.7f * Mathf.Sin(2f * Mathf.PI * 2200f * t) + 0.25f * (float)(rnd.NextDouble() * 2 - 1));
        }
        clipClic = AudioClip.Create("clic", n, 1, fs, false);
        clipClic.SetData(datos, 0);

        // Error: dos «bups» graves (220 Hz), 2 × 90 ms
        n = Mathf.RoundToInt(fs * 0.24f);
        datos = new float[n];
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)fs;
            float tt = t < 0.12f ? t : t - 0.13f;
            float env = tt < 0 || tt > 0.09f ? 0f : Mathf.Sin(Mathf.PI * tt / 0.09f);
            datos[i] = 0.6f * env * Mathf.Sign(Mathf.Sin(2f * Mathf.PI * 220f * t)) * 0.5f;
        }
        clipError = AudioClip.Create("error", n, 1, fs, false);
        clipError.SetData(datos, 0);
    }

    void Sonar(AudioClip clip, float vol)
    {
        if (audioFuente == null || clip == null) return;
        audioFuente.PlayOneShot(clip, vol);
    }
}

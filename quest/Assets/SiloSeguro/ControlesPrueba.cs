// Prueba del ESP32 desde el visor: prender y apagar los LEDs, hacer sonar el buzzer y mover el ventilador
// con los botones de los controles del Quest. Un panel de texto flota abajo a la izquierda de la mirada.
//   A = LED verde (prende/apaga) · B = LED rojo · X = pitido 300 ms · Y = terminar la prueba
//   Gatillo derecho mantenido = ventilador manual al 60 % · al soltar vuelve a automático
//   En el Editor (sin visor): teclas 1, 2, 3, 4 y 5 (mantener) hacen lo mismo.
// Las órdenes salen solo en el flanco (al apretar o soltar), nunca cada frame.
// El ESP32 no informa en qué estado dejó cada LED: este script lo lleva. Fuera de la prueba, los LEDs los
// manda la regla del ESP32 (verde = estable/ventilando/manual, rojo = el resto); de ahí parte el primer cambio.
using UnityEngine;
using UnityEngine.InputSystem;

public class ControlesPrueba : MonoBehaviour
{
    [Tooltip("La conexión al silo. Vacío = la busca en la escena")]
    public SiloWebSocket silo;
    [Tooltip("El texto del panel. Vacío = se crea solo al arrancar")]
    public TextMesh panel;
    [Tooltip("Material opaco y oscuro para el fondo del panel (URP/Unlit). Vacío = sin fondo")]
    public Material materialFondo;

    public int dutyGatillo = 60;
    public int msPitido = 300;
    [Tooltip("Metros delante de los ojos")] public float distancia = 0.9f;
    [Tooltip("Metros a la izquierda de la mirada (para no tapar el silo)")] public float aLaIzquierda = 0.28f;
    [Tooltip("Metros por debajo de los ojos")] public float abajo = 0.12f;

    const float DuracionPrueba = 30f;   // igual que el ESP32 (pruebaHasta = millis() + 30000)

    bool ledV, ledR;                    // lo que la app cree que muestran los LEDs durante la prueba
    float pruebaHasta;                  // reloj local de la prueba (Time.time)
    float ultimaOrdenLed = -100f;
    bool gatilloApretado;
    string ultimoBoton = "nada todavía";
    float proximoTexto;
    Transform fondo;
    OVRInput.Controller vibrando = OVRInput.Controller.None;
    float vibrarHasta = -1f;
    bool moviendo;

    void Start()
    {
        if (silo == null) silo = FindAnyObjectByType<SiloWebSocket>();
        if (panel == null) panel = CrearPanel();
        if (materialFondo != null && panel != null) fondo = CrearFondo(panel.transform, materialFondo);
        Seguir(true);
        Escribir();
    }

    void Update()
    {
        // Apaga la vibración cuando se cumple el tiempo
        if (vibrarHasta > 0f && Time.time >= vibrarHasta)
        {
            OVRInput.SetControllerVibration(0f, 0f, vibrando);
            vibrarHasta = -1f;
        }

        if (InicioSilo.Oculto) return;   // 06/12 10:15: oculto = los botones del control no mandan órdenes
        var kb = Keyboard.current;
        bool a = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.RTouch) || (kb != null && kb.digit1Key.wasPressedThisFrame);
        bool b = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.RTouch) || (kb != null && kb.digit2Key.wasPressedThisFrame);
        bool x = OVRInput.GetDown(OVRInput.Button.One, OVRInput.Controller.LTouch) || (kb != null && kb.digit3Key.wasPressedThisFrame);
        bool y = OVRInput.GetDown(OVRInput.Button.Two, OVRInput.Controller.LTouch) || (kb != null && kb.digit4Key.wasPressedThisFrame);

        if (a) AlternarLed("verde", OVRInput.Controller.RTouch);
        if (b) AlternarLed("rojo", OVRInput.Controller.RTouch);
        if (x) HacerPitido(OVRInput.Controller.LTouch);
        if (y) TerminarPrueba(OVRInput.Controller.LTouch);

        // Gatillo derecho con histéresis: apretado sobre 0,6 · suelto bajo 0,3. Una orden por flanco.
        float g = OVRInput.Get(OVRInput.Axis1D.PrimaryIndexTrigger, OVRInput.Controller.RTouch);
        bool tecla5 = kb != null && kb.digit5Key.isPressed;
        bool apretado = gatilloApretado ? (g > 0.3f || tecla5) : (g > 0.6f || tecla5);
        if (apretado != gatilloApretado)
        {
            gatilloApretado = apretado;
            if (apretado) Ventilador(true); else Ventilador(false);
        }

        SincronizarConElSilo();
        if (Time.time >= proximoTexto) Escribir();
    }

    void LateUpdate() { Seguir(false); AjustarFondo(); }

    // Si se pierde el foco (se saca el visor) con el gatillo apretado, el ventilador vuelve a automático.
    void OnApplicationPause(bool pausa) { if (pausa) SoltarGatillo(); }
    void OnDisable() { SoltarGatillo(); if (vibrarHasta > 0f) OVRInput.SetControllerVibration(0f, 0f, vibrando); vibrarHasta = -1f; }

    void SoltarGatillo() { if (gatilloApretado) { gatilloApretado = false; Ventilador(false); } }

    bool Conectado => silo != null && silo.conectado;
    bool EnPrueba => Time.time < pruebaHasta;

    // Fuera de la prueba, el LED sigue la regla del ESP32 (línea «bien» del firmware).
    bool VerdeSegunRegla()
    {
        var l = silo != null ? silo.ultima : null;
        if (l == null || string.IsNullOrEmpty(l.estado)) return false;
        return l.estado == "ventilando" || l.estado == "estable" || l.estado == "manual";
    }

    void AlternarLed(string color, OVRInput.Controller control)
    {
        if (!EnPrueba) { ledV = VerdeSegunRegla(); ledR = !ledV; }   // el ESP32 copia los LEDs actuales al entrar
        bool nuevo = color == "verde" ? !ledV : !ledR;
        string nombre = "LED " + color;
        if (silo == null || !silo.Led(color, nuevo)) { Avisar(nombre + ": sin conexión, no se mandó", control); return; }
        if (color == "verde") ledV = nuevo; else ledR = nuevo;
        pruebaHasta = Time.time + DuracionPrueba;
        ultimaOrdenLed = Time.time;
        Avisar(nombre + ": " + (nuevo ? "prendido" : "apagado"), control);
    }

    void HacerPitido(OVRInput.Controller control)
    {
        if (silo == null || !silo.Pitido(msPitido)) { Avisar("Pitido: sin conexión, no se mandó", control); return; }
        Avisar("Pitido: " + msPitido + " ms", control);
    }

    void TerminarPrueba(OVRInput.Controller control)
    {
        if (silo == null || !silo.FinPrueba()) { Avisar("Fin de prueba: sin conexión, no se mandó", control); return; }
        pruebaHasta = 0f;
        Avisar("Prueba terminada: los LEDs vuelven a la regla", control);
    }

    void Ventilador(bool prender)
    {
        if (!Conectado) { Avisar("Ventilador: sin conexión, no se mandó", OVRInput.Controller.RTouch); return; }
        if (prender) { silo.Manual(dutyGatillo); Avisar("Ventilador: manual " + dutyGatillo + " %", OVRInput.Controller.RTouch); }
        else { silo.Automatico(); Avisar("Ventilador: automático", OVRInput.Controller.RTouch); }
    }

    // Si el ESP32 dice que ya no está en prueba (se reinició o venció su reloj), la app le cree.
    void SincronizarConElSilo()
    {
        var l = silo != null ? silo.ultima : null;
        if (l == null || !EnPrueba) return;
        if (l.prueba == 0 && Time.time - ultimaOrdenLed > 4f) pruebaHasta = 0f;   // 4 s: dos lecturas de margen
    }

    void Avisar(string texto, OVRInput.Controller control)
    {
        ultimoBoton = texto;
        Debug.Log("Silo prueba: " + texto);
        if (control != OVRInput.Controller.None && Application.isPlaying)
        {
            if (vibrarHasta > 0f && vibrando != control) OVRInput.SetControllerVibration(0f, 0f, vibrando);
            vibrando = control;
            OVRInput.SetControllerVibration(0.5f, 0.4f, control);
            vibrarHasta = Time.time + 0.08f;
        }
        Escribir();
    }

    void Escribir()
    {
        proximoTexto = Time.time + 0.25f;
        if (panel == null) return;
        // 🆕 06/12 (auditoría Q17: demasiadas cosas flotando): sin controles, este panel de A/B/X/Y no sirve y se esconde.
        // Las mismas pruebas están en la consola, pestaña PRUEBAS, con el dedo.
        bool hayControles = Application.isEditor || OVRInput.IsControllerConnected(OVRInput.Controller.LTouch)
                            || OVRInput.IsControllerConnected(OVRInput.Controller.RTouch);
        if (panel.gameObject.activeSelf != hayControles) panel.gameObject.SetActive(hayControles);
        if (!hayControles) return;
        var l = silo != null ? silo.ultima : null;
        string conexion = silo == null ? "no hay objeto Silo en la escena"
                        : silo.conectado ? "sí · " + silo.urlActual
                        : "buscando… " + (string.IsNullOrEmpty(silo.urlActual) ? "" : silo.urlActual);
        string estado = l == null || string.IsNullOrEmpty(l.estado) ? "sin datos todavía"
                      : l.estado + " · ventilador " + l.duty + " % · " + (l.modo == "manual" ? "manual" : "automático");
        string prueba = EnPrueba
            ? "sí (" + Mathf.CeilToInt(pruebaHasta - Time.time) + " s) · verde " + (ledV ? "ON" : "off") + " · rojo " + (ledR ? "ON" : "off")
            : (l != null && l.prueba == 1 ? "sí (la dejó otro)" : "no");
        panel.text =
            "PRUEBA DESDE EL VISOR\n" +
            "A  LED verde        B  LED rojo\n" +
            "X  pitido           Y  terminar prueba\n" +
            "Gatillo derecho  ventilador " + dutyGatillo + " %\n" +
            (Application.isEditor ? "Teclado: 1 2 3 4 · 5 mantenido\n" : "") +
            "\n" +
            "Conexión: " + conexion + "\n" +
            "Silo: " + estado + "\n" +
            "Prueba: " + prueba + "\n" +
            "Último: " + ultimoBoton;
    }

    // El panel sigue la mirada con calma: solo se mueve si quedó fuera de la vista (más de 35°).
    void Seguir(bool deUna)
    {
        if (panel == null) return;
        var cam = Camera.main;
        if (cam == null) return;
        Transform h = cam.transform;
        Vector3 fwd = h.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 derecha = Vector3.Cross(Vector3.up, fwd);
        Vector3 meta = h.position + fwd * distancia - derecha * aLaIzquierda - Vector3.up * abajo;
        Transform p = panel.transform;

        Vector3 haciaPanel = p.position - h.position; haciaPanel.y = 0f;
        float angulo = haciaPanel.sqrMagnitude < 1e-4f ? 180f : Vector3.Angle(fwd, haciaPanel);
        float lejos = Vector3.Distance(p.position, meta);
        if (deUna) { p.position = meta; moviendo = false; }
        else
        {
            if (angulo > 35f || lejos > 0.6f) moviendo = true;
            if (moviendo)
            {
                p.position = Vector3.Lerp(p.position, meta, 1f - Mathf.Exp(-4f * Time.deltaTime));
                if (Vector3.Distance(p.position, meta) < 0.02f) moviendo = false;
            }
        }
        Vector3 mirar = p.position - h.position;
        if (mirar.sqrMagnitude > 1e-6f) p.rotation = Quaternion.LookRotation(mirar);
    }

    TextMesh CrearPanel()
    {
        var go = new GameObject("Panel prueba");
        var t = go.AddComponent<TextMesh>();
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (fuente != null) { t.font = fuente; go.GetComponent<MeshRenderer>().sharedMaterial = fuente.material; }
        ConfigurarTexto(t);
        return t;
    }

    public static void ConfigurarTexto(TextMesh t)
    {
        t.fontSize = 48; t.characterSize = 0.0042f;
        t.anchor = TextAnchor.MiddleCenter; t.alignment = TextAlignment.Left;
        t.color = new Color(0.92f, 1f, 0.95f);
        t.text = "PRUEBA DESDE EL VISOR";
    }

    static Transform CrearFondo(Transform padre, Material mat)
    {
        var q = GameObject.CreatePrimitive(PrimitiveType.Quad);
        var col = q.GetComponent<Collider>(); if (col != null) Destroy(col);
        q.name = "Fondo";
        q.transform.SetParent(padre, false);
        q.GetComponent<Renderer>().sharedMaterial = mat;
        return q.transform;
    }

    // El fondo se ajusta al tamaño del texto (en coordenadas del panel), un poco más grande y 1 cm detrás.
    void AjustarFondo()
    {
        if (fondo == null || panel == null) return;
        var r = panel.GetComponent<MeshRenderer>();
        if (r == null) return;
        Bounds b = r.localBounds;
        if (b.size.x < 1e-4f || b.size.y < 1e-4f) return;
        Vector3 escalaPanel = panel.transform.lossyScale;
        float sx = Mathf.Approximately(escalaPanel.x, 0f) ? 1f : escalaPanel.x;
        float sy = Mathf.Approximately(escalaPanel.y, 0f) ? 1f : escalaPanel.y;
        float margen = 0.025f;
        fondo.localPosition = new Vector3(b.center.x, b.center.y, 0.01f / Mathf.Max(0.0001f, panel.transform.lossyScale.z));
        fondo.localScale = new Vector3(b.size.x + margen / sx, b.size.y + margen / sy, 1f);
    }
}

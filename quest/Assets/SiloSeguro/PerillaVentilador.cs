// Top 5 · punto 4: la perilla del ventilador en el visor (versión con el joystick; la de agarrar con la mano
// usa el Interaction SDK y se hace con Daniel).
//   · Joystick derecho a izquierda/derecha: gira la perilla y manda {"cmd":"manual","duty":N} (0-100 %).
//   · Apretar el joystick derecho: vuelve a automático {"cmd":"auto"}.
// Manda como mucho 3 órdenes por segundo, y solo si el duty cambió. Teclado en el editor: flechas ← → y A.
// Se pone en el MISMO objeto que RayosX. Hecho en el evento (sáb 05/12).
using UnityEngine;
using UnityEngine.InputSystem;

public class PerillaVentilador : MonoBehaviour
{
    public float velocidad = 60f;        // % por segundo con el joystick a fondo
    public float zonaMuerta = 0.25f;
    public Vector3 posicion = new Vector3(0.22f, 0.05f, -0.08f);   // al costado del silo, abajo

    SiloWebSocket silo;
    Transform cuerpo, marca; TextMesh texto;
    float duty = 0f; int enviado = -1; bool manual; float proximoEnvio;

    void Start()
    {
        silo = FindAnyObjectByType<SiloWebSocket>();
        // 06/12 07:55 (Daniel): más abajo, debajo de la base del balde (la escena guarda el valor viejo, y = 0,05)
        posicion = new Vector3(posicion.x, -0.05f, posicion.z);
        var raiz = new GameObject("Perilla ventilador").transform;
        raiz.SetParent(transform, false); raiz.localPosition = posicion;

        var c = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        Destroy(c.GetComponent<Collider>());
        c.transform.SetParent(raiz, false); c.transform.localScale = new Vector3(0.06f, 0.012f, 0.06f);
        cuerpo = c.transform;
        EstiloSilo.Solido(c.GetComponent<Renderer>(), EstiloSilo.Gris);
        var m = GameObject.CreatePrimitive(PrimitiveType.Cube);
        Destroy(m.GetComponent<Collider>());
        m.transform.SetParent(cuerpo, false);
        m.transform.localPosition = new Vector3(0f, 1.05f, 0.35f); m.transform.localScale = new Vector3(0.12f, 0.4f, 0.35f);
        marca = m.transform;
        EstiloSilo.Solido(m.GetComponent<Renderer>(), new Color(1f, 0.79f, 0.3f));

        var t = new GameObject("Texto perilla");
        t.transform.SetParent(raiz, false); t.transform.localPosition = new Vector3(0f, 0.05f, 0f);
        texto = t.AddComponent<TextMesh>();
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.font = fuente; t.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        texto.characterSize = 0.004f; texto.fontSize = 64; texto.anchor = TextAnchor.MiddleCenter;
        t.AddComponent<MirarCamara>();
        Mostrar();
    }

    void Update()
    {
        if (InicioSilo.Oculto) return;   // 06/12 10:15: oculto = el joystick no manda órdenes
        var kb = Keyboard.current;
        float x = OVRInput.Get(OVRInput.Axis2D.PrimaryThumbstick, OVRInput.Controller.RTouch).x;
        if (kb != null) { if (kb.rightArrowKey.isPressed) x = 1f; if (kb.leftArrowKey.isPressed) x = -1f; }
        bool volverAuto = OVRInput.GetDown(OVRInput.Button.PrimaryThumbstick, OVRInput.Controller.RTouch)
                          || (kb != null && kb.aKey.wasPressedThisFrame);

        if (Mathf.Abs(x) > zonaMuerta)
        {
            manual = true;
            duty = Mathf.Clamp(duty + x * velocidad * Time.deltaTime, 0f, 100f);
        }
        if (volverAuto && silo) { manual = false; enviado = -1; silo.Automatico(); }

        int d = Mathf.RoundToInt(duty / 5f) * 5;   // de a 5 %
        if (manual && silo && d != enviado && Time.time >= proximoEnvio)
        {
            silo.Manual(d); enviado = d; proximoEnvio = Time.time + 0.33f;
        }
        Mostrar();
    }

    void Mostrar()
    {
        // la perilla gira de -135° (0 %) a +135° (100 %)
        if (cuerpo) cuerpo.localRotation = Quaternion.Euler(0f, -135f + 270f * duty / 100f, 0f);
        if (texto) texto.text = manual ? "Ventilador\nmanual " + Mathf.RoundToInt(duty / 5f) * 5 + " %" : "Ventilador\nautomático";
    }
}

// 🆕 05/12 (noche): EL GEMELO ANCLADO CON UN QR.
// 🆕 06/12 (madrugada, Daniel lo pidió sin controles): ACTIVO. Ahora el QR va EN LA BASE de cartón, adelante del
//    balde (del lado de quien mira), con el borde de arriba del código tocando la caja. Así no se mueve al abrir la
//    tapa (la puerta). El centro del balde queda «distanciaAlCentro» más allá del centro del QR, y su fondo
//    «alturaCaja» más arriba (el balde va sobre la caja de 4 cm). El sentido se decide una vez, la primera vez que
//    se ve el QR (el balde está del otro lado del QR, visto desde quien mira), y después usa el giro del propio QR:
//    caminar alrededor no lo mueve. Después de afinar 4 s queda FIJO; solo se vuelve a anclar si se mueve la base.
//    enLaTapa = true vuelve al modo viejo (QR centrado sobre la tapa). Imprimir: docs/maqueta/qr-silo-seguro.pdf
// Para apagarlo: borrarlo de Assets/SiloSeguro/ (la copia del repo vive en quest/opcional/).
//
// Un QR impreso con el texto SILO-SEGURO, pegado PLANO y CENTRADO sobre la TAPA del balde. MRUK lo detecta con las
// cámaras del Quest 3 y el silo virtual se pone con la base «bajoElQR» metros (el alto del balde) debajo del centro del QR.
// Por qué sobre la tapa: el balde es redondo, así que con el QR en el centro de la tapa la base queda justo debajo
// y el giro del QR no importa (no hace falta saber hacia dónde apunta el borde de arriba del código). El giro del
// silo (arco detrás, «ahora» a la izquierda) se toma de quien mira, igual que la pose por defecto de GemeloBalde.
//
// Todo por código, sin tocar la escena ni ningún .asset/.prefab:
//   · crea el componente MRUK en un objeto nuevo, INACTIVO mientras se configura (sin cargar la escena del cuarto,
//     sin world lock: no mueve el TrackingSpace), con solo el tracker de QR prendido;
//   · pide el permiso de datos espaciales (com.oculus.permission.USE_SCENE, ya está en el manifiesto: Scene Support
//     = Required en OculusProjectConfig);
//   · si MRUK no logra prender el tracker (lo intenta una sola vez), lo reintenta apagando y prendiendo el componente.
// La calibración a mano (GemeloBalde, joystick izquierdo 1 s) sigue igual: si se calibra a mano, gana hasta que el QR
// se mueva más de «umbralMovido». Mientras se calibra o en tamaño real (×30), el QR no mueve nada.
using System;
using System.Collections.Generic;
using Meta.XR.MRUtilityKit;
using UnityEngine;

public class GemeloQR : MonoBehaviour
{
    [Tooltip("Texto del QR (se compara sin distinguir mayúsculas y sin espacios en los bordes)")]
    public string payload = "SILO-SEGURO";
    [Tooltip("true = QR centrado sobre la tapa (modo viejo). false = QR en la base, adelante del balde (06/12)")]
    public bool enLaTapa = false;
    [Tooltip("QR en la base: metros en horizontal del centro del QR al centro del balde (caja 20 cm / 2 + medio QR de 12 cm + su margen blanco de 1,9 cm)")]
    public float distanciaAlCentro = 0.18f;
    [Tooltip("QR en la base: metros del QR (sobre la base) al fondo del balde (la caja de abajo mide 4 cm)")]
    public float alturaCaja = 0.04f;
    [Tooltip("Metros desde el centro del QR hasta la BASE del balde, hacia abajo. Solo con enLaTapa (alto del balde, 0,21)")]
    public float bajoElQR = 0.21f;
    [Tooltip("Desfase horizontal extra, visto desde quien mira: x = derecha, z = hacia el fondo. 0 con el QR sobre la tapa")]
    public Vector3 desfase = Vector3.zero;
    [Tooltip("Segundos que sigue al QR después de verlo por primera vez (la primera estimación mejora al acercarse)")]
    public float afinarDurante = 4f;
    [Tooltip("Después de afinar, solo se vuelve a anclar si el QR se movió más que esto (m). Así gana la calibración a mano")]
    public float umbralMovido = 0.05f;

    MRUK mruk; bool mrukPropio;
    readonly List<MRUKTrackable> qrs = new List<MRUKTrackable>();
    GemeloBalde gemelo; RayosX rayos;
    float vistoDesde = -1f; Vector3 ultimoObjetivo; bool anclado;
    float signo = 0f;   // 🆕 06/12: +1 o −1 sobre el «arriba» del QR, decidido la primera vez que se lo ve
    float proximoPermiso, proximoReintento, permisoDesde = -1f; int pedidosPermiso, reintentos;
    bool avisoPermiso, avisoSoporte, avisoDeCostado;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void AutoArranque()
    {
        if (FindAnyObjectByType<GemeloQR>() != null) return;
        new GameObject("Gemelo QR").AddComponent<GemeloQR>();
    }

    void Start()
    {
        gemelo = FindAnyObjectByType<GemeloBalde>();
        rayos = FindAnyObjectByType<RayosX>();
        if (gemelo != null) bajoElQR = gemelo.altoBalde;   // solo con enLaTapa: la base está un balde más abajo
        proximoPermiso = Time.time + 1f;                    // deja pasar los permisos que pide OVRManager al arrancar
        PrepararMRUK();
    }

    void PrepararMRUK()
    {
        mruk = MRUK.Instance;
        if (mruk == null)
        {
            var go = new GameObject("MRUK (QR del silo)");
            go.SetActive(false);                            // Awake de MRUK corre recién al activarlo, ya configurado
            mruk = go.AddComponent<MRUK>();
            mruk.SceneSettings = new MRUK.MRUKSettings { LoadSceneOnStartup = false };
            mruk.EnableWorldLock = false;                   // sin cuarto cargado no hace nada; igual, que no toque el rig
            mrukPropio = true;
        }
        if (mruk.SceneSettings == null) mruk.SceneSettings = new MRUK.MRUKSettings { LoadSceneOnStartup = false };
        var cfg = mruk.SceneSettings.TrackerConfiguration;
        cfg.QRCodeTrackingEnabled = true;
        mruk.SceneSettings.TrackerConfiguration = cfg;
        mruk.SceneSettings.TrackableAdded.AddListener(AlAparecer);
        mruk.SceneSettings.TrackableRemoved.AddListener(AlDesaparecer);
        if (mrukPropio) mruk.gameObject.SetActive(true);
    }

    void OnDestroy()
    {
        if (mruk == null) return;
        mruk.SceneSettings.TrackableAdded.RemoveListener(AlAparecer);
        mruk.SceneSettings.TrackableRemoved.RemoveListener(AlDesaparecer);
        if (mrukPropio) Destroy(mruk.gameObject);
    }

    void AlAparecer(MRUKTrackable t)
    {
        if (t == null || t.TrackableType != OVRAnchor.TrackableType.QRCode) return;
        if (!qrs.Contains(t)) qrs.Add(t);
        Debug.Log("Gemelo QR: QR detectado «" + t.MarkerPayloadString + "»");
    }

    void AlDesaparecer(MRUKTrackable t) { }   // se queda la última pose: el silo no desaparece si se tapa el QR

    // El texto puede llegar después de la primera detección: se mira en cada cuadro, no solo al aparecer.
    MRUKTrackable NuestroQR()
    {
        for (int i = qrs.Count - 1; i >= 0; i--)
        {
            var t = qrs[i];
            if (t == null) { qrs.RemoveAt(i); continue; }
            if (t.IsTracked && t.MarkerPayloadString != null &&
                string.Equals(t.MarkerPayloadString.Trim(), payload, StringComparison.OrdinalIgnoreCase)) return t;
        }
        return null;
    }

    void Update()
    {
        Vigilar();
        var qr = NuestroQR();
        if (qr == null) return;
        if (gemelo != null && (gemelo.Calibrando || gemelo.TamanoReal)) return;

        Vector3 c = qr.transform.position;
        if (!avisoDeCostado && Mathf.Abs(qr.transform.forward.y) < 0.7f)
        {
            avisoDeCostado = true;   // el plano del QR es el XY local: forward = la normal. De costado = no está acostado
            Avisar(enLaTapa ? "El QR está de costado: pegalo PLANO y centrado sobre la tapa del balde"
                            : "El QR está de costado: pegalo PLANO sobre la base, adelante del balde", 5f);
        }
        var cam = Camera.main;
        Vector3 haciaQR = cam != null ? c - cam.transform.position : Vector3.forward;
        haciaQR.y = 0f; if (haciaQR.sqrMagnitude < 1e-4f) haciaQR = Vector3.forward;
        haciaQR.Normalize();
        Quaternion giro; Vector3 objetivo;
        if (enLaTapa)
        {
            giro = Quaternion.LookRotation(haciaQR, Vector3.up);
            objetivo = c + Vector3.down * bajoElQR + giro * desfase;
        }
        else
        {
            // 🆕 06/12: el «arriba» del código, acostado sobre la base, apunta al balde (o al revés): el sentido se fija
            // la primera vez con la mirada (el balde queda del otro lado del QR) y después no depende de dónde se pare uno
            Vector3 arriba = qr.transform.up; arriba.y = 0f;
            if (arriba.sqrMagnitude < 1e-4f) arriba = haciaQR;
            arriba.Normalize();
            if (signo == 0f) signo = Vector3.Dot(arriba, haciaQR) >= 0f ? 1f : -1f;
            Vector3 alBalde = arriba * signo;
            giro = Quaternion.LookRotation(alBalde, Vector3.up);
            objetivo = c + alBalde * distanciaAlCentro + Vector3.up * alturaCaja + giro * desfase;
        }

        if (vistoDesde < 0f) vistoDesde = Time.time;
        bool afinando = Time.time - vistoDesde < afinarDurante;
        bool movido = anclado && !afinando && Vector3.Distance(objetivo, ultimoObjetivo) > umbralMovido;
        if (!afinando && anclado && !movido) return;          // quieto: no tiembla y respeta la calibración a mano
        if (movido) vistoDesde = Time.time;                    // se movió el balde: salta y vuelve a afinar

        Transform ancla = Ancla();
        if (ancla == null) return;
        Vector3 pos = objetivo; Quaternion rot = giro;
        if (anclado && afinando)                               // suave mientras afina (el QR se actualiza ~1 vez por segundo)
        {
            float k = Mathf.Clamp01(Time.deltaTime * 4f);
            pos = Vector3.Lerp(ancla.position, objetivo, k);
            rot = Quaternion.Slerp(ancla.rotation, giro, k);
        }
        if (gemelo != null) gemelo.ColocarBase(pos, rot); else ancla.SetPositionAndRotation(pos, rot);
        ultimoObjetivo = objetivo;
        if (!anclado || movido) Avisar(enLaTapa ? "Silo anclado al QR del balde" : "Silo anclado al QR de la base", 3f);
        anclado = true;
    }

    Transform Ancla()
    {
        if (rayos == null) rayos = FindAnyObjectByType<RayosX>();
        if (rayos == null) return null;
        return rayos.transform.parent != null ? rayos.transform.parent : rayos.transform;
    }

    // Permiso, soporte y reintento del tracker. Nada de esto corre por cuadro más de lo necesario.
    void Vigilar()
    {
        if (mruk == null) return;
        bool permiso = OVRPermissionsRequester.IsPermissionGranted(OVRPermissionsRequester.Permission.Scene);
        if (!permiso)
        {
            if (Time.time >= proximoPermiso && pedidosPermiso < 3)
            {
                pedidosPermiso++; proximoPermiso = Time.time + 12f;
                OVRPermissionsRequester.Request(new[] { OVRPermissionsRequester.Permission.Scene });
            }
            else if (pedidosPermiso >= 3 && !avisoPermiso && Time.time >= proximoPermiso)
            {
                avisoPermiso = true;
                Avisar("Sin permiso de DATOS ESPACIALES: el QR no se puede leer.\nDalo en la configuración del Quest (permisos de la app)\ny volvé a abrir Silo Seguro. Mientras: calibrá a mano", 8f);
            }
            return;
        }
        // el primer intento lo hace MRUK solo, apenas ve el permiso: el reintento se mide desde ahí
        if (permisoDesde < 0f) { permisoDesde = Time.time; proximoReintento = Time.time + 6f; }
        if (mruk.TrackerConfiguration.QRCodeTrackingEnabled || Time.time < proximoReintento) return;
        if (!mruk.QRCodeTrackingSupported)
        {
            if (!avisoSoporte && !Application.isEditor) { avisoSoporte = true; Avisar("Este visor no lee QR (MRUK): calibrá a mano", 6f); }
            return;
        }
        // MRUK pide la configuración una sola vez: si falló, apagar y prender el componente borra lo pedido y reintenta
        if (reintentos < 5)
        {
            reintentos++; proximoReintento = Time.time + 6f;
            Debug.LogWarning("Gemelo QR: el tracker de QR no prendió; reintento " + reintentos);
            mruk.enabled = false; mruk.enabled = true;
        }
    }

    void Avisar(string s, float segundos)
    {
        if (gemelo != null) gemelo.Avisar(s, segundos);
        Debug.Log("Gemelo QR: " + s.Replace('\n', ' '));
    }
}

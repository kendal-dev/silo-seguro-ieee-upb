// Menú «Silo» en la barra de Unity: arma la escena, cambia la URL y compila al Quest con un clic cada cosa.
// Reemplaza los pasos B, C, D y F del tutorial. Los tipos de Meta se buscan por nombre (reflexión) para que
// este archivo compile aunque cambien los ensamblados del SDK.
using System;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class ArmarSilo
{
    const string Carpeta = "Assets/SiloSeguro";
    const string RutaEscena = Carpeta + "/Silo.unity";
    const string RutaMaterial = Carpeta + "/CapaRayosX.mat";
    const string RutaFondo = Carpeta + "/PanelFondo.mat";
    const string RutaNieve = Carpeta + "/Nieve.mat";   // 🆕 04/12 noche: la nieve del botón NAVIDAD
    const string RutaRig = "Packages/com.meta.xr.sdk.core/Prefabs/OVRCameraRig.prefab";

    static Type Tipo(string nombre) =>
        AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType(nombre)).FirstOrDefault(t => t != null);

    [MenuItem("Silo/1 · Armar la escena")]
    public static void ArmarEscena()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        var escena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        // Luz
        var luz = new GameObject("Luz").AddComponent<Light>();
        luz.type = LightType.Directional; luz.transform.rotation = Quaternion.Euler(50, -30, 0);

        // Camera Rig de Meta + passthrough
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(RutaRig);
        if (prefab == null) { EditorUtility.DisplayDialog("Silo", "No encontré OVRCameraRig.prefab en el SDK de Meta.", "OK"); return; }
        var rig = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        var tManager = Tipo("OVRManager");
        var manager = tManager != null ? rig.GetComponent(tManager) : null;
        if (manager != null)
        {
            var campo = tManager.GetField("isInsightPassthroughEnabled");
            if (campo != null) campo.SetValue(manager, true);
        }
        var tPass = Tipo("OVRPassthroughLayer");
        if (tPass != null)
        {
            var capa = rig.AddComponent(tPass);
            var campoTipo = tPass.GetField("overlayType");
            if (campoTipo != null) campoTipo.SetValue(capa, Enum.Parse(campoTipo.FieldType, "Underlay"));
        }
        var centro = rig.GetComponentsInChildren<Camera>(true).FirstOrDefault(c => c.name == "CenterEyeAnchor");
        if (centro != null) { centro.clearFlags = CameraClearFlags.SolidColor; centro.backgroundColor = new Color(0, 0, 0, 0); }

        // Material transparente (URP/Unlit)
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, RutaMaterial);
        }
        mat.SetFloat("_Surface", 1); mat.SetFloat("_Blend", 0);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", new Color(0.27f, 0.88f, 0.56f, 0.45f));
        EditorUtility.SetDirty(mat);

        // La conexión
        var silo = new GameObject("Silo");
        var ws = silo.AddComponent<SiloWebSocket>();
        ws.url = "ws://localhost:8081";

        // El ancla y los rayos X
        var ancla = new GameObject("Ancla");
        ancla.transform.position = new Vector3(0f, 0.8f, 0.6f);
        var rayosGo = new GameObject("RayosX");
        rayosGo.transform.SetParent(ancla.transform, false);
        var rayos = rayosGo.AddComponent<RayosX>();
        rayos.materialCapa = mat; rayos.radio = 0.12f; rayos.alto = 0.30f;
        rayosGo.AddComponent<CartelesSensores>();   // 🆕 05/12 (evento): un cartel por sensor a su altura real
        rayosGo.AddComponent<PlanCielo>();          // 🆕 05/12 (evento): plan de 24 h en el cielo + punto caliente (IA, puerto 8082)
        rayosGo.AddComponent<PerillaVentilador>();  // 🆕 05/12 (evento): perilla con el joystick derecho (manual/auto)

        // Etiqueta de estado arriba del cilindro
        var etiqueta = new GameObject("Estado");
        etiqueta.transform.SetParent(ancla.transform, false);
        etiqueta.transform.localPosition = new Vector3(0f, 0.38f, 0f);
        var texto = etiqueta.AddComponent<TextMesh>();
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        texto.font = fuente; texto.fontSize = 48; texto.characterSize = 0.006f;
        texto.anchor = TextAnchor.MiddleCenter; texto.alignment = TextAlignment.Center; texto.color = Color.white;
        texto.text = "Esperando datos…";
        etiqueta.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
        etiqueta.AddComponent<MirarCamara>();
        rayos.etiqueta = texto;

        // 🆕 05/12 (evento): panel «la IA ayuda a decidir» (8082). También arranca solo sin la escena: no se duplica.
        if (UnityEngine.Object.FindAnyObjectByType<PanelDecisiones>() == null)
            new GameObject("Panel decisiones IA").AddComponent<PanelDecisiones>();
        // 🆕 05/12 (evento): aviso de persona dentro (la cámara le avisa al ESP32). También arranca solo: no se duplica.
        if (UnityEngine.Object.FindAnyObjectByType<AvisoPersona>() == null)
            new GameObject("Aviso persona").AddComponent<AvisoPersona>();
        // 🆕 05/12 (evento): palanca del ventilador (grip) y gemelo anclado al balde. También arrancan solos: no se duplican.
        if (UnityEngine.Object.FindAnyObjectByType<PalancaSilo>() == null)
            new GameObject("Palanca silo").AddComponent<PalancaSilo>();
        if (UnityEngine.Object.FindAnyObjectByType<GemeloBalde>() == null)
            new GameObject("Gemelo balde").AddComponent<GemeloBalde>();

        AgregarControles();   // 🆕 04/12: prueba de LEDs y buzzer con los controles
        AgregarManos();       // 🆕 04/12 noche: seguimiento de manos (los controles no tienen pilas)
        AgregarBotones();     // 🆕 04/12 noche: botones flotantes que se aprietan con el dedo

        EditorSceneManager.SaveScene(escena, RutaEscena);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
        AssetDatabase.SaveAssets();
        Selection.activeGameObject = ancla;
        Debug.Log("Silo: escena armada en " + RutaEscena + ". Ahora: servidor falso + Play.");
    }

    [MenuItem("Silo/2 · URL para el editor (localhost)")]
    public static void UrlEditor() => PonerUrl("ws://localhost:8081");

    [MenuItem("Silo/3 · URL para el Quest (IP de esta laptop)")]
    public static void UrlQuest() => PonerUrl("ws://" + IpLocal() + ":8081");

    [MenuItem("Silo/4 · Compilar y correr en el Quest %&4")]
    public static void CompilarQuest()
    {
        // 🆕 04/12: se compila la escena del silo aunque esté abierta otra, y siempre con los controles de prueba.
        var activa = EditorSceneManager.GetActiveScene();
        if (activa.path != RutaEscena)
        {
            if (!System.IO.File.Exists(RutaEscena)) { ArmarEscena(); if (EditorSceneManager.GetActiveScene().path != RutaEscena) return; }
            else
            {
                if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
                EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
            }
        }
        bool cambio = AgregarControles();
        cambio |= AgregarManos();
        cambio |= AgregarBotones();
        if (cambio) EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        // Sin WiFi en la laptop no hay IP para el servidor falso: se avisa y se compila igual (el ESP32 no la necesita).
        try { UrlQuest(); }
        catch (Exception e) { Debug.LogWarning(e.Message + " · Sigo igual: la app va a probar el ESP32 (ws://192.168.4.1:81)."); }
        EditorSceneManager.SaveOpenScenes();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        System.IO.Directory.CreateDirectory("Builds");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { RutaEscena },
            locationPathName = "Builds/SiloSeguro.apk",
            target = BuildTarget.Android,
            options = BuildOptions.AutoRunPlayer
        });
        Debug.Log("Silo: build " + r.summary.result + " · " + r.summary.totalErrors + " errores · " + r.summary.totalTime +
                  " · la app prueba la laptop (servidor falso) y el ESP32 (WiFi «SiloSeguro», ws://192.168.4.1:81) por turnos");
        UrlEditor();
    }

    // 🆕 04/12 tarde: lo mismo que el menú 4, pero sin instalar (sirve desde la línea de comandos, con Unity cerrado):
    // Unity.exe -batchmode -projectPath silo-quest -executeMethod ArmarSilo.CompilarApkBatch -quit
    public static void CompilarApkBatch()
    {
        if (!System.IO.File.Exists(RutaEscena)) ArmarEscena();
        EditorSceneManager.OpenScene(RutaEscena, OpenSceneMode.Single);
        AgregarControles();
        AgregarManos();
        AgregarBotones();
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        try { UrlQuest(); } catch (Exception) { }
        EditorSceneManager.SaveOpenScenes();
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);
        System.IO.Directory.CreateDirectory("Builds");
        var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { RutaEscena }, locationPathName = "Builds/SiloSeguro.apk", target = BuildTarget.Android, options = BuildOptions.None
        });
        Debug.Log("SILO-BUILD " + r.summary.result + " · " + r.summary.totalErrors + " errores");
        UrlEditor();
        EditorApplication.Exit(r.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded ? 0 : 1);
    }

    // 🆕 04/12: pone ControlesPrueba en el objeto Silo, con su panel de texto y su fondo. Si ya está, no lo duplica:
    // solo completa lo que falte. Devuelve true si cambió algo en la escena.
    public static bool AgregarControles()
    {
        var ws = UnityEngine.Object.FindAnyObjectByType<SiloWebSocket>();
        if (ws == null) { Debug.LogWarning("Silo: no hay objeto Silo en la escena; no agrego los controles de prueba."); return false; }
        bool cambio = false;
        var controles = UnityEngine.Object.FindAnyObjectByType<ControlesPrueba>();
        if (controles == null) { controles = ws.gameObject.AddComponent<ControlesPrueba>(); cambio = true; }
        if (controles.silo == null) { controles.silo = ws; cambio = true; }
        if (controles.panel == null)
        {
            var go = new GameObject("Panel prueba");
            go.transform.position = new Vector3(-0.28f, 1.4f, 0.9f);
            var t = go.AddComponent<TextMesh>();
            var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            t.font = fuente;
            go.GetComponent<MeshRenderer>().sharedMaterial = fuente.material;
            ControlesPrueba.ConfigurarTexto(t);
            controles.panel = t; cambio = true;
        }
        if (controles.materialFondo == null)
        {
            var mat = MaterialFondo();
            if (mat != null) { controles.materialFondo = mat; cambio = true; }
        }
        if (cambio) { EditorUtility.SetDirty(controles); Debug.Log("Silo: controles de prueba listos (A, B, X, Y y gatillo derecho)."); }
        return cambio;
    }

    // El material opaco URP/Unlit del fondo (PanelFondo.mat). Lo usan el panel de texto y los botones de la mano:
    // al estar referenciado por la escena, su shader entra al APK y BotonesMano puede copiarlo en runtime.
    static Material MaterialFondo()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaFondo);
        if (mat == null)
        {
            var shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader != null)
            {
                mat = new Material(shader);                       // opaco por defecto
                mat.SetColor("_BaseColor", new Color(0.04f, 0.07f, 0.08f, 1f));
                AssetDatabase.CreateAsset(mat, RutaFondo);
            }
        }
        return mat;
    }

    // 🆕 04/12 noche: pone BotonesMano en el objeto Silo (como AgregarControles). No duplica: si ya está, completa.
    public static bool AgregarBotones()
    {
        var ws = UnityEngine.Object.FindAnyObjectByType<SiloWebSocket>();
        if (ws == null) { Debug.LogWarning("Silo: no hay objeto Silo en la escena; no agrego los botones de la mano."); return false; }
        bool cambio = false;
        var botones = UnityEngine.Object.FindAnyObjectByType<BotonesMano>();
        if (botones == null) { botones = ws.gameObject.AddComponent<BotonesMano>(); cambio = true; }
        if (botones.silo == null) { botones.silo = ws; cambio = true; }
        if (botones.materialBase == null)
        {
            var mat = MaterialFondo();
            if (mat != null) { botones.materialBase = mat; cambio = true; }
        }
        if (botones.materialNieve == null)
        {
            var nieve = MaterialNieve();
            if (nieve != null) { botones.materialNieve = nieve; cambio = true; }
        }
        if (cambio) { EditorUtility.SetDirty(botones); Debug.Log("Silo: botones de la mano listos (verde, rojo, buzzer, terminar, navidad, acomodar)."); }
        return cambio;
    }

    // 🆕 04/12 noche: material de partículas URP/Particles/Unlit TRANSPARENTE para la nieve del show de Navidad.
    // Si no existe, lo crea; si existe, no lo toca. Referenciado por BotonesMano (escena) → shader y variante entran al APK.
    static Material MaterialNieve()
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaNieve);
        if (mat != null) return mat;
        var shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (shader == null) { Debug.LogWarning("Silo: no encontré el shader URP/Particles/Unlit; la nieve usará un respaldo."); return null; }
        mat = new Material(shader);
        mat.SetFloat("_Surface", 1f);
        mat.SetFloat("_Blend", 0f);
        mat.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        mat.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_SrcBlendAlpha", (float)UnityEngine.Rendering.BlendMode.One);
        mat.SetFloat("_DstBlendAlpha", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        mat.SetFloat("_ZWrite", 0f);
        mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        mat.SetOverrideTag("RenderType", "Transparent");
        mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
        mat.SetColor("_BaseColor", Color.white);
        AssetDatabase.CreateAsset(mat, RutaNieve);
        AssetDatabase.SaveAssets();
        Debug.Log("Silo: creé " + RutaNieve + " (nieve del botón NAVIDAD).");
        return mat;
    }

    // 🆕 04/12 noche: seguimiento de manos. Bajo LeftHandAnchor y RightHandAnchor del OVRCameraRig pone un objeto con
    // OVRHand + OVRSkeleton (sin malla: en passthrough las manos reales ya se ven, y una malla encima tapa y se desfasa).
    // OVRSkeleton busca su proveedor de datos (OVRHand) en Awake con GetComponentsInParent y lo acepta SOLO si
    // OVRHand.GetSkeletonType() == _skeletonType. OVRHand devuelve HandLeft/HandRight (esqueleto OVR) o
    // XRHandLeft/XRHandRight (OpenXR) según OVRRuntimeSettings.HandSkeletonVersion — este proyecto tiene 1 = OpenXR.
    // Por eso _skeletonType se calcula con la misma regla (AsSkeletonType + la versión) y no se escribe a mano.
    // No duplica: si el ancla ya tiene un OVRHand, solo corrige lado y tipo de esqueleto.
    public static bool AgregarManos()
    {
        bool cambio = false;
        var cfg = OVRProjectConfig.CachedProjectConfig;     // null si el SDK todavía no terminó de cargar
        if (cfg != null && cfg.handTrackingSupport == OVRProjectConfig.HandTrackingSupport.ControllersOnly)
        {
            cfg.handTrackingSupport = OVRProjectConfig.HandTrackingSupport.ControllersAndHands;   // el manifest pide el permiso
            OVRProjectConfig.CommitProjectConfig(cfg);
            AssetDatabase.SaveAssets();
            Debug.Log("Silo: seguimiento de manos activado en OVRProjectConfig (controles y manos).");
        }

        var rig = UnityEngine.Object.FindAnyObjectByType<OVRCameraRig>();
        if (rig == null) { Debug.LogWarning("Silo: no hay OVRCameraRig en la escena; no agrego las manos."); return cambio; }
        var version = OVRRuntimeSettings.GetRuntimeSettings().HandSkeletonVersion;
        cambio |= PonerMano(rig.transform, "LeftHandAnchor", OVRHand.Hand.HandLeft, version, "Mano izquierda (silo)");
        cambio |= PonerMano(rig.transform, "RightHandAnchor", OVRHand.Hand.HandRight, version, "Mano derecha (silo)");
        return cambio;
    }

    static bool PonerMano(Transform rig, string nombreAncla, OVRHand.Hand lado, OVRHandSkeletonVersion version, string nombre)
    {
        var ancla = rig.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == nombreAncla);
        if (ancla == null) { Debug.LogWarning("Silo: no encontré " + nombreAncla + " en el OVRCameraRig."); return false; }

        bool cambio = false;
        var mano = ancla.GetComponentsInChildren<OVRHand>(true).FirstOrDefault();
        if (mano == null)
        {
            var go = new GameObject(nombre);
            go.transform.SetParent(ancla, false);
            mano = go.AddComponent<OVRHand>();
            cambio = true;
        }
        var esqueleto = mano.GetComponent<OVRSkeleton>();
        if (esqueleto == null) { esqueleto = mano.gameObject.AddComponent<OVRSkeleton>(); cambio = true; }

        var soMano = new SerializedObject(mano);
        var pLado = soMano.FindProperty("HandType");
        if (pLado != null && pLado.intValue != (int)lado) { pLado.intValue = (int)lado; soMano.ApplyModifiedPropertiesWithoutUndo(); cambio = true; }

        var tipo = lado.AsSkeletonType(version);
        var soEsq = new SerializedObject(esqueleto);
        var pTipo = soEsq.FindProperty("_skeletonType");
        if (pTipo != null && pTipo.intValue != (int)tipo) { pTipo.intValue = (int)tipo; soEsq.ApplyModifiedPropertiesWithoutUndo(); cambio = true; }
        // 🔧 Como el OVRHandPrefab del SDK: con esqueleto OpenXR los huesos se dividen por la escala de la mano;
        // sin _updateRootScale la punta del índice queda corrida (≈1 cm en una mano de escala 1,05).
        var pEscala = soEsq.FindProperty("_updateRootScale");
        if (pEscala != null && !pEscala.boolValue) { pEscala.boolValue = true; soEsq.ApplyModifiedPropertiesWithoutUndo(); cambio = true; }
        if (pLado == null || pTipo == null) Debug.LogWarning("Silo: el SDK cambió los nombres de HandType/_skeletonType; revisá " + nombre + " a mano.");

        if (cambio)
        {
            EditorUtility.SetDirty(mano); EditorUtility.SetDirty(esqueleto);
            Debug.Log("Silo: " + mano.name + " en " + nombreAncla + " · lado " + lado + " · esqueleto " + tipo + " (versión " + version + ").");
        }
        return cambio;
    }

    static void PonerUrl(string url)
    {
        var ws = UnityEngine.Object.FindAnyObjectByType<SiloWebSocket>();
        if (ws == null) { Debug.LogWarning("Silo: no hay objeto Silo en la escena (usá Silo → 1 · Armar la escena)."); return; }
        Undo.RecordObject(ws, "URL del silo"); ws.url = url; EditorUtility.SetDirty(ws);
        EditorSceneManager.MarkSceneDirty(ws.gameObject.scene); EditorSceneManager.SaveOpenScenes();
        Debug.Log("Silo: URL = " + url);
    }

    // Solo tarjetas reales con puerta de enlace (WiFi o cable): nunca la IP virtual de WSL/Hyper-V (172.x).
    static string IpLocal()
    {
        var ips = System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces()
            .Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up)
            .Where(n => n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211
                     || n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Ethernet)
            .Where(n => !new[] { "WSL", "vEthernet", "Hyper-V", "Virtual" }.Any(marker =>
                (n.Name + " " + n.Description).IndexOf(marker, System.StringComparison.OrdinalIgnoreCase) >= 0))
            .Where(n => n.GetIPProperties().GatewayAddresses.Any(g => g.Address.AddressFamily == AddressFamily.InterNetwork))
            .OrderByDescending(n => n.NetworkInterfaceType == System.Net.NetworkInformation.NetworkInterfaceType.Wireless80211)
            .SelectMany(n => n.GetIPProperties().UnicastAddresses)
            .Where(u => u.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(u.Address))
            .Select(u => u.Address.ToString()).ToList();
        if (ips.Count == 0)
            throw new System.InvalidOperationException("Silo: conectá la laptop al WiFi o Ethernet del visor y volvé a intentar.");
        var ip = ips[0];
        Debug.Log("Silo: IP elegida " + ip + " (candidatas: " + string.Join(", ", ips) + ")");
        return ip;
    }
}

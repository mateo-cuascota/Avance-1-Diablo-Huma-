#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// FASE 1 · Salto visual. Lo llama "Diablo Huma > Construir juego completo" al final de armar el Nivel 1.
// Todo queda como objetos y assets normales de Unity que se pueden ajustar a mano:
//   · Luces 2D (URP): luz global animada, luz del Diablo Huma, del látigo de fuego, de los Inti,
//     de las bolas de fuego y del portal.                                   → IluminacionNivel, LuzParpadeo
//   · Post-procesado: Volume global con bloom, viñeta, aberración cromática y ajustes de color
//     (perfil Assets/Settings/PostProcesado_Nivel.asset).                   → EfectosPantalla
//   · Partículas (ParticleSystem) guardadas como prefabs en Assets/Prefabs/Particulas_*.
//   · Transición iris al empezar, reiniciar o volver al menú.              → TransicionIris
// Si el perfil de post-procesado o el material de partículas ya existen, no se sobrescriben
// (así se conservan los ajustes hechos a mano en el Inspector).
public static class PulidoVisual
{
    const string CarpetaGen = "Assets/Sprites/Generados";
    const string CarpetaPrefabs = "Assets/Prefabs";
    const string RutaPerfil = "Assets/Settings/PostProcesado_Nivel.asset";
    const string RutaMaterial = CarpetaGen + "/Particula_Brillo.mat";
    const string RutaIris = CarpetaGen + "/Iris.png";

    static Material material;

    public static void Aplicar(UnityEngine.SceneManagement.Scene escena, Transform raiz, GameObject jugador,
                               GameManager gm, GameObject meta, Sprite chispa)
    {
        material = MaterialParticulas(chispa != null ? chispa.texture : null);

        // ---------- Prefabs de partículas ----------
        GameObject pInti = Rafaga("Particulas_Inti", 28, new Color(1f, 0.85f, 0.25f), new Color(1f, 1f, 0.8f),
                                  2.5f, 6f, 0.4f, 0.8f, 0.12f, 0.3f, 0.4f, 0.2f, 0.1f);
        GameObject pSupay = Rafaga("Particulas_Supay", 22, new Color(0.5f, 0.12f, 0.6f, 0.85f), new Color(0.15f, 0.05f, 0.2f, 0.85f),
                                   0.8f, 2.8f, 0.6f, 1f, 0.3f, 0.6f, -0.15f, 1.8f, 0.3f);
        GameObject pFuego = Rafaga("Particulas_Brasas", 16, new Color(1f, 0.45f, 0.1f), new Color(1f, 0.85f, 0.3f),
                                   1.5f, 3.5f, 0.4f, 0.9f, 0.08f, 0.2f, -0.4f, 0.3f, 0.6f);
        Ruido(pFuego, 0.6f, 1.5f);
        PrefabUtility.SavePrefabAsset(pFuego);

        gm.particulasInti = pInti;
        gm.particulasSupay = pSupay;
        EditorUtility.SetDirty(gm);

        // ---------- Luz global ----------
        Light2D global = null;
        foreach (Light2D l in Object.FindObjectsByType<Light2D>())
            if (l.lightType == Light2D.LightType.Global) { global = l; break; }
        if (global == null)
        {
            var g = new GameObject("Global Light 2D");
            global = g.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
            CapasDeOrden(global);
        }
        global.intensity = 0.82f;

        // ---------- Luces del Diablo Huma ----------
        var mov = jugador.GetComponent<MovimientoJugador>();
        Collider2D col = jugador.GetComponent<Collider2D>();
        Vector3 centro = jugador.transform.InverseTransformPoint(col.bounds.center);
        Light2D luzJugador = Luz("Luz_Jugador", jugador.transform, centro, new Color(1f, 0.82f, 0.6f), 0.2f, 4.5f, 0.6f);

        Light2D luzLatigo = null;
        foreach (Transform t in jugador.GetComponentsInChildren<Transform>(true))
            if (t.name == "Latigo")
            {
                luzLatigo = Luz("Luz_Latigo", t, Vector3.zero, new Color(1f, 0.55f, 0.15f), 0f, 3f, 0.3f);
                break;
            }

        // Polvo al correr, en los pies
        Transform viejoPolvo = jugador.transform.Find("Polvo_Correr");
        if (viejoPolvo != null) Object.DestroyImmediate(viejoPolvo.gameObject);
        ParticleSystem polvo = PolvoCorrer(jugador.transform,
            jugador.transform.InverseTransformPoint(new Vector3(col.bounds.center.x, col.bounds.min.y + 0.1f, 0f)));
        mov.polvoCorrer = polvo;
        mov.particulasFuego = pFuego;
        EditorUtility.SetDirty(mov);

        // ---------- Luces de los Inti ----------
        if (gm.contenedorMonedas != null)
            foreach (Transform m in gm.contenedorMonedas)
            {
                Light2D l = Luz("Luz_Inti", m, Vector3.zero, new Color(1f, 0.8f, 0.3f), 0.7f, 1.5f, 0.2f);
                var p = l.gameObject.AddComponent<LuzParpadeo>();
                p.variacion = 0.2f;
                p.velocidad = 2f;
            }

        // ---------- Bolas de fuego (prefab) ----------
        string rutaFuego = CarpetaPrefabs + "/BolaFuego.prefab";
        if (File.Exists(rutaFuego))
        {
            GameObject contenido = PrefabUtility.LoadPrefabContents(rutaFuego);
            Light2D l = Luz("Luz_Fuego", contenido.transform, Vector3.zero, new Color(1f, 0.5f, 0.15f), 1f, 1.6f, 0.2f);
            var p = l.gameObject.AddComponent<LuzParpadeo>();
            p.variacion = 0.35f;
            p.velocidad = 10f;
            PrefabUtility.SaveAsPrefabAsset(contenido, rutaFuego);
            PrefabUtility.UnloadPrefabContents(contenido);
        }

        // ---------- Portal inca: luz y chispas al abrirse ----------
        if (meta != null)
        {
            var portal = meta.GetComponent<PortalInca>();
            if (portal != null)
            {
                portal.luz = Luz("Luz_Portal", meta.transform, new Vector3(0f, 2f, 0f), new Color(1f, 0.8f, 0.35f), 0f, 4.5f, 0.8f);
                Transform viejo = meta.transform.Find("Particulas_Portal");
                if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
                portal.particulas = ParticulasPortal(meta.transform);
                EditorUtility.SetDirty(portal);
            }
        }

        // ---------- Cámara: post-procesado y partículas de ambiente ----------
        var camSeguir = Object.FindAnyObjectByType<CamaraSeguir>();
        Camera cam = camSeguir != null ? camSeguir.GetComponent<Camera>() : Camera.main;
        ParticleSystem polen = null, luciernagas = null;
        if (cam != null)
        {
            var datos = cam.GetUniversalAdditionalCameraData();
            datos.renderPostProcessing = true;
            EditorUtility.SetDirty(datos);

            foreach (string n in new[] { "Ambiente_Polen", "Ambiente_Luciernagas" })
            {
                Transform v = cam.transform.Find(n);
                if (v != null) Object.DestroyImmediate(v.gameObject);
            }
            float z = -cam.transform.position.z;
            polen = Ambiente("Ambiente_Polen", cam.transform, z, new Color(1f, 0.85f, 0.4f, 0.9f), new Color(1f, 0.95f, 0.7f, 0.6f),
                             0.06f, 0.14f, 5f, 8f, 0.25f, 0.4f, false);
            luciernagas = Ambiente("Ambiente_Luciernagas", cam.transform, z, new Color(0.8f, 1f, 0.4f), new Color(1f, 0.95f, 0.5f),
                                   0.1f, 0.2f, 3f, 5f, 0.8f, 0.6f, true);
        }

        // ---------- Iluminación animada ----------
        var ilum = global.GetComponent<IluminacionNivel>();
        if (ilum == null) ilum = global.gameObject.AddComponent<IluminacionNivel>();
        ilum.luzGlobal = global;
        ilum.luzJugador = luzJugador;
        ilum.luzLatigo = luzLatigo;
        ilum.polen = polen;
        ilum.luciernagas = luciernagas;
        EditorUtility.SetDirty(ilum);
        EditorUtility.SetDirty(global);

        // ---------- Volume de post-procesado ----------
        var volGO = new GameObject("PostProcesado");
        volGO.transform.SetParent(raiz, false);
        var vol = volGO.AddComponent<Volume>();
        vol.isGlobal = true;
        vol.priority = 1f;
        vol.sharedProfile = PerfilPostProcesado();
        volGO.AddComponent<EfectosPantalla>();

        // ---------- Transición iris ----------
        CrearIris(escena);
    }

    // =====================================================================
    // Luces
    // =====================================================================

    static Light2D Luz(string nombre, Transform padre, Vector3 local, Color color, float intensidad, float radio, float interior)
    {
        Transform viejo = padre.Find(nombre);
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);

        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = local;
        var l = go.AddComponent<Light2D>();
        l.lightType = Light2D.LightType.Point;
        l.color = color;
        l.intensity = intensidad;
        l.pointLightOuterRadius = radio;
        l.pointLightInnerRadius = interior;
        l.falloffIntensity = 0.6f;
        CapasDeOrden(l);
        return l;
    }

    // La luz debe afectar a todas las capas de orden (sorting layers) del proyecto
    public static void CapasDeOrden(Light2D l)
    {
        var so = new SerializedObject(l);
        SerializedProperty capas = so.FindProperty("m_ApplyToSortingLayers");
        if (capas == null) return;
        SortingLayer[] todas = SortingLayer.layers;
        capas.arraySize = todas.Length;
        for (int i = 0; i < todas.Length; i++) capas.GetArrayElementAtIndex(i).intValue = todas[i].id;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // =====================================================================
    // Post-procesado
    // =====================================================================

    static VolumeProfile PerfilPostProcesado()
    {
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>(RutaPerfil);
        if (perfil != null) return perfil;

        perfil = ScriptableObject.CreateInstance<VolumeProfile>();
        AssetDatabase.CreateAsset(perfil, RutaPerfil);

        Bloom bloom = perfil.Add<Bloom>();
        bloom.threshold.Override(0.95f);
        bloom.intensity.Override(0.6f);
        bloom.scatter.Override(0.65f);
        bloom.tint.Override(new Color(1f, 0.92f, 0.8f));

        Vignette vineta = perfil.Add<Vignette>();
        vineta.intensity.Override(0.28f);
        vineta.smoothness.Override(0.45f);
        vineta.color.Override(Color.black);

        ChromaticAberration aberracion = perfil.Add<ChromaticAberration>();
        aberracion.intensity.Override(0f);

        ColorAdjustments ajustes = perfil.Add<ColorAdjustments>();
        ajustes.contrast.Override(8f);
        ajustes.saturation.Override(10f);
        ajustes.colorFilter.Override(Color.white);

        foreach (VolumeComponent c in perfil.components)
        {
            c.hideFlags = HideFlags.HideInInspector | HideFlags.HideInHierarchy;
            AssetDatabase.AddObjectToAsset(c, perfil);
        }
        EditorUtility.SetDirty(perfil);
        AssetDatabase.SaveAssets();
        return perfil;
    }

    // =====================================================================
    // Partículas
    // =====================================================================

    static Material MaterialParticulas(Texture2D textura)
    {
        var mat = AssetDatabase.LoadAssetAtPath<Material>(RutaMaterial);
        if (mat != null) return mat;

        // Sin iluminación: las partículas brillan igual de día y de noche
        Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (s == null) s = Shader.Find("Sprites/Default");
        mat = new Material(s) { name = "Particula_Brillo" };
        if (textura != null) mat.mainTexture = textura;
        AssetDatabase.CreateAsset(mat, RutaMaterial);
        return mat;
    }

    static ParticleSystem NuevoSistema(string nombre, Transform padre, int orden)
    {
        var go = new GameObject(nombre);
        if (padre != null) go.transform.SetParent(padre, false);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var r = go.GetComponent<ParticleSystemRenderer>();
        r.sharedMaterial = material;
        r.sortingOrder = orden;

        ParticleSystem.MainModule main = ps.main;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.scalingMode = ParticleSystemScalingMode.Local;
        main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        ParticleSystem.ShapeModule forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Circle;     // círculo en el plano XY (2D)
        forma.radius = 0.1f;
        return ps;
    }

    // Transparencia a lo largo de la vida: aparece (si entrada > 0) y se desvanece
    static void Desvanecer(ParticleSystem ps, float entrada)
    {
        ParticleSystem.ColorOverLifetimeModule c = ps.colorOverLifetime;
        c.enabled = true;
        var g = new Gradient();
        g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                  entrada > 0f
                      ? new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, entrada), new GradientAlphaKey(1f, 1f - entrada), new GradientAlphaKey(0f, 1f) }
                      : new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.5f), new GradientAlphaKey(0f, 1f) });
        c.color = new ParticleSystem.MinMaxGradient(g);
    }

    static void Tamano(ParticleSystem ps, AnimationCurve curva)
    {
        ParticleSystem.SizeOverLifetimeModule s = ps.sizeOverLifetime;
        s.enabled = true;
        s.size = new ParticleSystem.MinMaxCurve(1f, curva);
    }

    static void Ruido(ParticleSystem ps, float fuerza, float frecuencia)
    {
        ParticleSystem.NoiseModule n = ps.noise;
        n.enabled = true;
        n.strength = fuerza;
        n.frequency = frecuencia;
    }

    static void Ruido(GameObject prefab, float fuerza, float frecuencia)
    {
        Ruido(prefab.GetComponent<ParticleSystem>(), fuerza, frecuencia);
    }

    static void Velocidad(ParticleSystem ps, float xMin, float xMax, float yMin, float yMax)
    {
        ParticleSystem.VelocityOverLifetimeModule v = ps.velocityOverLifetime;
        v.enabled = true;
        v.space = ParticleSystemSimulationSpace.World;
        v.x = new ParticleSystem.MinMaxCurve(xMin, xMax);
        v.y = new ParticleSystem.MinMaxCurve(yMin, yMax);
        v.z = new ParticleSystem.MinMaxCurve(0f, 0f);
    }

    // Estallido de un solo disparo que se destruye solo (se instancia desde los scripts)
    static GameObject Rafaga(string nombre, int cantidad, Color a, Color b, float velMin, float velMax,
                             float vidaMin, float vidaMax, float tamMin, float tamMax, float gravedad, float tamFinal, float radio)
    {
        ParticleSystem ps = NuevoSistema(nombre, null, 25);
        ParticleSystem.MainModule main = ps.main;
        main.duration = 1f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vidaMin, vidaMax);
        main.startSpeed = new ParticleSystem.MinMaxCurve(velMin, velMax);
        main.startSize = new ParticleSystem.MinMaxCurve(tamMin, tamMax);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.gravityModifier = gravedad;
        main.maxParticles = cantidad + 10;
        main.stopAction = ParticleSystemStopAction.Disable;     // Fase 8: se reutiliza (Reciclador)

        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;
        em.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)cantidad) });

        ParticleSystem.ShapeModule forma = ps.shape;
        forma.radius = radio;

        Desvanecer(ps, 0f);
        Tamano(ps, AnimationCurve.EaseInOut(0f, 1f, 1f, tamFinal));
        return Guardar(ps.gameObject);
    }

    static GameObject Guardar(GameObject go)
    {
        string ruta = CarpetaPrefabs + "/" + go.name + ".prefab";
        GameObject prefab = PrefabUtility.SaveAsPrefabAsset(go, ruta);
        Object.DestroyImmediate(go);
        return prefab;
    }

    static ParticleSystem PolvoCorrer(Transform jugador, Vector3 pies)
    {
        ParticleSystem ps = NuevoSistema("Polvo_Correr", jugador, 3);
        ps.transform.localPosition = pies;
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.35f, 0.55f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(0.3f, 1f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.2f, 0.4f);
        main.startColor = new Color(0.75f, 0.62f, 0.45f, 0.7f);
        main.gravityModifier = -0.05f;
        main.maxParticles = 40;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;                 // MovimientoJugador lo activa al correr
        ParticleSystem.ShapeModule forma = ps.shape;
        forma.radius = 0.15f;
        Desvanecer(ps, 0f);
        Tamano(ps, AnimationCurve.Linear(0f, 1f, 1f, 1.6f));
        return ps;
    }

    static ParticleSystem ParticulasPortal(Transform meta)
    {
        ParticleSystem ps = NuevoSistema("Particulas_Portal", meta, -2);
        ps.transform.localPosition = new Vector3(0f, 2f, 0f);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = false;             // PortalInca la enciende al abrirse
        main.startLifetime = new ParticleSystem.MinMaxCurve(1f, 1.8f);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.18f);
        main.startColor = new ParticleSystem.MinMaxGradient(new Color(1f, 0.8f, 0.3f), new Color(1f, 1f, 0.75f));
        main.maxParticles = 60;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 18f;
        ParticleSystem.ShapeModule forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Rectangle;
        forma.scale = new Vector3(1.4f, 3.2f, 1f);
        Velocidad(ps, -0.1f, 0.1f, 0.6f, 1.6f);
        Desvanecer(ps, 0.2f);
        return ps;
    }

    // Motas que flotan alrededor de la cámara (polen dorado de día, luciérnagas de noche)
    static ParticleSystem Ambiente(string nombre, Transform cam, float z, Color a, Color b, float tamMin, float tamMax,
                                   float vidaMin, float vidaMax, float ruido, float frecuencia, bool latido)
    {
        ParticleSystem ps = NuevoSistema(nombre, cam, 15);
        ps.transform.localPosition = new Vector3(0f, 0f, z);
        ParticleSystem.MainModule main = ps.main;
        main.loop = true;
        main.playOnAwake = true;
        main.duration = 5f;
        main.startLifetime = new ParticleSystem.MinMaxCurve(vidaMin, vidaMax);
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(tamMin, tamMax);
        main.startColor = new ParticleSystem.MinMaxGradient(a, b);
        main.maxParticles = 150;
        ParticleSystem.EmissionModule em = ps.emission;
        em.rateOverTime = 0f;                 // IluminacionNivel decide cuántas según el amanecer y la máscara
        ParticleSystem.ShapeModule forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Rectangle;
        forma.scale = new Vector3(24f, 14f, 1f);
        Velocidad(ps, -0.25f, 0.25f, 0.05f, 0.35f);
        Ruido(ps, ruido, frecuencia);
        Desvanecer(ps, 0.2f);
        if (latido)
        {
            var curva = new AnimationCurve(new Keyframe(0f, 0f), new Keyframe(0.2f, 1f), new Keyframe(0.45f, 0.5f),
                                           new Keyframe(0.7f, 1f), new Keyframe(1f, 0f));
            Tamano(ps, curva);
        }
        return ps;
    }

    // =====================================================================
    // Transición iris
    // =====================================================================

    public static TransicionIris CrearIris(UnityEngine.SceneManagement.Scene escena)
    {
        foreach (GameObject r in escena.GetRootGameObjects())
            if (r.name == "Transicion_Iris") Object.DestroyImmediate(r);

        Sprite iris = SpriteIris();

        var go = new GameObject("Transicion_Iris", typeof(RectTransform));
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;                    // por encima del HUD

        var circulo = new GameObject("Iris", typeof(RectTransform));
        var rt = (RectTransform)circulo.transform;
        rt.SetParent(go.transform, false);
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = Vector2.zero;
        var img = circulo.AddComponent<Image>();
        img.sprite = iris;
        img.color = Color.black;
        img.raycastTarget = false;

        // Cuatro bordes negros pegados al círculo: tapan el resto de la pantalla
        Borde(rt, "Borde_Izq", new Vector2(0f, 0.5f), new Vector2(1f, 0.5f), new Vector2(8000f, 16000f));
        Borde(rt, "Borde_Der", new Vector2(1f, 0.5f), new Vector2(0f, 0.5f), new Vector2(8000f, 16000f));
        Borde(rt, "Borde_Arr", new Vector2(0.5f, 1f), new Vector2(0.5f, 0f), new Vector2(16000f, 8000f));
        Borde(rt, "Borde_Aba", new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), new Vector2(16000f, 8000f));

        var t = go.AddComponent<TransicionIris>();
        t.circulo = rt;
        EditorUtility.SetDirty(t);
        return t;
    }

    static void Borde(RectTransform padre, string nombre, Vector2 ancla, Vector2 pivote, Vector2 tam)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(padre, false);
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = pivote;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = tam;
        var img = go.AddComponent<Image>();
        img.color = Color.black;
        img.raycastTarget = false;
    }

    // Cuadro negro con un círculo transparente en el centro (borde suave)
    static Sprite SpriteIris()
    {
        const int n = 256;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var px = new Color32[n * n];
        float r = n * 0.5f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                byte a = (byte)(Mathf.Clamp01((d - (r - 5f)) / 4f) * 255f);
                px[y * n + x] = new Color32(255, 255, 255, a);
            }
        tex.SetPixels32(px);
        File.WriteAllBytes(RutaIris, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(RutaIris, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(RutaIris);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(RutaIris);
    }
}
#endif

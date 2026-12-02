#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// FASE 3 · Ukuku, el oso guardián (parte de "Diablo Huma > Construir juego completo").
// Usa las piezas dibujadas por el equipo (Assets/Sprites/Oso) y arma un personaje por piezas:
//   OsoUkuku
//    ├ Sombra
//    └ Torso ── Pierna_Izq, Pierna_Der, Calavera, Brazo_Izq, Brazo_Der, Cabeza (── Estrellas)
// Cada pieza gira desde su articulación (hombro, cadera, cuello). Las 6 animaciones son clips normales
// que se pueden abrir y retocar en la ventana Animation; el Animator está en Assets/Sprites/Oso/Animaciones.
// También crea la escena PruebaOso para ver cada animación con las teclas 1 a 6.
public static partial class ConstruirJuego
{
    const string CarpetaOso = "Assets/Sprites/Oso";
    const string CarpetaAnimOso = "Assets/Sprites/Oso/Animaciones";
    const string RutaPruebaOso = "Assets/Scenes/PruebaOso.unity";
    const float PpuOso = 100f;

    // Articulaciones de cada pieza (pivote en proporción de la imagen: 0,0 abajo a la izquierda)
    static readonly Dictionary<string, Vector2> pivotesOso = new Dictionary<string, Vector2>
    {
        { "Oso_Torso", new Vector2(0.5f, 0.10f) },        // cadera
        { "Oso_Calavera", new Vector2(0.5f, 0.10f) },     // mismo lienzo que el torso
        { "Oso_Cabeza", new Vector2(0.49f, 0.06f) },      // cuello
        { "Oso_Cabeza_Feliz", new Vector2(0.49f, 0.06f) },  // la misma cabeza, tranquila (al liberarlo)
        { "Oso_Brazo_Der", new Vector2(0.38f, 0.77f) },   // hombro
        { "Oso_Brazo_Izq", new Vector2(0.69f, 0.77f) },
        { "Oso_Pierna_Der", new Vector2(0.49f, 0.90f) },  // cadera
        { "Oso_Pierna_Izq", new Vector2(0.51f, 0.90f) },
    };

    // Posición de reposo de cada pieza (respecto al torso) y altura del torso sobre el suelo
    const float AlturaTorso = 2.1f;
    static readonly Vector2 PosCabeza = new Vector2(0f, 2.0f);
    static readonly Vector2 PosBrazoIzq = new Vector2(-0.94f, 1.74f);
    static readonly Vector2 PosBrazoDer = new Vector2(0.94f, 1.74f);
    static readonly Vector2 PosPiernaIzq = new Vector2(-0.46f, 0.09f);
    static readonly Vector2 PosPiernaDer = new Vector2(0.46f, 0.09f);

    // Abre la escena de prueba del oso y le da Play (las teclas 1 a 6 cambian la animación)
    [MenuItem("Diablo Huma/Probar el oso Ukuku (Fase 3)")]
    public static void ProbarOso()
    {
        // Si el juego está en Play, primero lo detiene y vuelve a ejecutar este botón al salir
        if (EditorApplication.isPlaying) { DetenerYRepetir(ProbarOso); return; }
        // Si la escena todavía no existe, construye el juego primero (y luego abre la escena de prueba)
        if (!File.Exists(RutaPruebaOso))
        {
            bool construir = EditorUtility.DisplayDialog("Diablo Huma",
                "La escena de prueba todavía no existe. ¿Construir el juego ahora? (tarda unos segundos)", "Construir y probar", "Cancelar");
            if (!construir || !ConstruirTodo() || !File.Exists(RutaPruebaOso)) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(RutaPruebaOso, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    static void CrearOso()
    {
        if (!File.Exists(CarpetaOso + "/Oso_Torso.png"))
        {
            Debug.LogWarning("No están las piezas del oso en " + CarpetaOso + ". Se salta la Fase 3.");
            return;
        }
        CrearCarpeta(CarpetaOso, "Animaciones");

        var piezas = new Dictionary<string, Sprite>();
        foreach (var p in pivotesOso) piezas[p.Key] = ImportarPieza(p.Key, p.Value);

        ObtenerSombra();

        // ---------- Armado por piezas ----------
        var oso = new GameObject("OsoUkuku");
        oso.transform.localScale = Vector3.one * 0.85f;
        // Todas las piezas se ordenan juntas, detrás del Diablo Huma y delante del fondo
        oso.AddComponent<UnityEngine.Rendering.SortingGroup>().sortingOrder = -1;
        var rb = oso.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        var col = oso.AddComponent<BoxCollider2D>();
        col.isTrigger = true;
        col.size = new Vector2(3.2f, 5f);
        col.offset = new Vector2(0f, 2.5f);

        // Sombra que se queda en el suelo aunque el oso salte (SombraSuelo)
        SpriteRenderer sombraOso = Pieza(oso.transform, "Sombra", ObtenerSombra(), Vector2.zero, 4);
        sombraOso.gameObject.AddComponent<SombraSuelo>().ancho = 3.4f;
        Transform torso = Pieza(oso.transform, "Torso", piezas["Oso_Torso"], new Vector2(0f, AlturaTorso), 10).transform;
        Transform piernaIzq = Pieza(torso, "Pierna_Izq", piezas["Oso_Pierna_Izq"], PosPiernaIzq, 9).transform;
        Transform piernaDer = Pieza(torso, "Pierna_Der", piezas["Oso_Pierna_Der"], PosPiernaDer, 9).transform;
        SpriteRenderer calavera = Pieza(torso, "Calavera", piezas["Oso_Calavera"], Vector2.zero, 11);
        Transform brazoIzq = Pieza(torso, "Brazo_Izq", piezas["Oso_Brazo_Izq"], PosBrazoIzq, 12).transform;
        Transform brazoDer = Pieza(torso, "Brazo_Der", piezas["Oso_Brazo_Der"], PosBrazoDer, 12).transform;
        Transform cabeza = Pieza(torso, "Cabeza", piezas["Oso_Cabeza"], PosCabeza, 13).transform;

        // Puntos de referencia para efectos (manos y pies)
        Transform manoIzq = Punto(brazoIzq, "Mano", new Vector2(-1.1f, -3.4f));
        Transform manoDer = Punto(brazoDer, "Mano", new Vector2(1.1f, -3.4f));
        Transform pieIzq = Punto(piernaIzq, "Pie", new Vector2(0f, -2.2f));
        Transform pieDer = Punto(piernaDer, "Pie", new Vector2(0f, -2.2f));

        // Luz morada de la calavera del Supay
        var luz = new GameObject("Luz_Calavera").AddComponent<Light2D>();
        luz.transform.SetParent(torso, false);
        luz.transform.localPosition = new Vector3(0f, 0.15f, 0f);
        luz.lightType = Light2D.LightType.Point;
        luz.color = new Color(0.75f, 0.3f, 1f);
        luz.intensity = 1f;
        luz.pointLightOuterRadius = 2.2f;
        luz.pointLightInnerRadius = 0.2f;
        PulidoVisual.CapasDeOrden(luz);

        // Estrellas de aturdido sobre la cabeza
        var estrellas = new Transform[3];
        for (int i = 0; i < 3; i++)
        {
            SpriteRenderer e = Pieza(cabeza, "Estrella_" + (i + 1), sprites["Estrella"], new Vector2(0f, 1.7f), 14);
            e.transform.localScale = Vector3.one * 0.35f;
            estrellas[i] = e.transform;
        }

        // ---------- Animaciones ----------
        var anim = oso.AddComponent<Animator>();
        anim.runtimeAnimatorController = ControladorOso();

        var ukuku = oso.AddComponent<OsoUkuku>();
        ukuku.animador = anim;
        ukuku.calavera = calavera;
        ukuku.luzCalavera = luz;
        ukuku.estrellasAturdido = estrellas;
        ukuku.cabeza = cabeza;
        ukuku.cabezaLiberada = piezas["Oso_Cabeza_Feliz"];
        ukuku.manos = new[] { manoIzq, manoDer };
        ukuku.pies = new[] { pieIzq, pieDer };
        ukuku.prefabDestello = prefabs["Destello"];
        ukuku.sonidoRugido = sonidos["rugido"];
        ukuku.sonidoImpacto = sonidos["impacto_suelo"];
        ukuku.sonidoPaso = sonidos["aterrizar"];
        ukuku.sonidoLiberacion = sonidos["etapa"];

        GameObject prefab = GuardarPrefab(oso);
        prefabs["OsoUkuku"] = prefab;

        CrearPruebaOso(prefab);
    }

    // Sombra ovalada que usan todos los personajes (se dibuja una vez por construcción)
    static Sprite ObtenerSombra()
    {
        if (sprites.TryGetValue("Sombra", out Sprite s) && s != null) return s;
        var l = new Lienzo(128, 32);
        l.Elipse(64, 16, 60, 13, new Color(0f, 0f, 0f, 0.35f));
        return l.Guardar("Sombra", 40f, Centro);
    }

    // Agrega a un personaje una sombra que sigue al suelo (SombraSuelo)
    static void AgregarSombra(GameObject duenio, float ancho)
    {
        Transform vieja = duenio.transform.Find("Sombra");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);
        var go = new GameObject("Sombra");
        go.transform.SetParent(duenio.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ObtenerSombra();
        sr.color = new Color(1f, 1f, 1f, 0.4f);
        sr.sortingOrder = 3;
        go.AddComponent<SombraSuelo>().ancho = ancho;
    }

    static Sprite ImportarPieza(string nombre, Vector2 pivote)
    {
        string ruta = CarpetaOso + "/" + nombre + ".png";
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = PpuOso;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.filterMode = FilterMode.Bilinear;
        var ajustes = new TextureImporterSettings();
        imp.ReadTextureSettings(ajustes);
        ajustes.spriteAlignment = (int)SpriteAlignment.Custom;
        ajustes.spritePivot = pivote;
        ajustes.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(ajustes);
        imp.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    static SpriteRenderer Pieza(Transform padre, string nombre, Sprite sprite, Vector2 pos, int orden)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = orden;
        return sr;
    }

    static Transform Punto(Transform padre, string nombre, Vector2 pos)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.localPosition = pos;
        return go.transform;
    }

    // =====================================================================
    // Animator y clips
    // =====================================================================

    const string T = "Torso";
    const string Cab = "Torso/Cabeza";
    const string BI = "Torso/Brazo_Izq";
    const string BD = "Torso/Brazo_Der";
    const string PI = "Torso/Pierna_Izq";
    const string PD = "Torso/Pierna_Der";

    static AnimatorController ControladorOso()
    {
        string ruta = CarpetaAnimOso + "/Oso.controller";
        AssetDatabase.DeleteAsset(ruta);
        var ctrl = AnimatorController.CreateAnimatorControllerAtPath(ruta);
        AnimatorStateMachine sm = ctrl.layers[0].stateMachine;

        AnimatorState idle = sm.AddState("Idle", new Vector3(300, 0, 0));
        idle.motion = ClipIdle();
        sm.defaultState = idle;
        sm.AddState("Correr", new Vector3(300, 120, 0)).motion = ClipCorrer();
        sm.AddState("Aturdido", new Vector3(300, 240, 0)).motion = ClipAturdido();
        sm.AddState("Liberacion", new Vector3(300, 360, 0)).motion = ClipLiberacion();

        // Los ataques vuelven solos a Idle al terminar
        AnimatorState rugido = sm.AddState("Rugido", new Vector3(600, 60, 0));
        rugido.motion = ClipRugido();
        AnimatorState golpe = sm.AddState("GolpeSuelo", new Vector3(600, 180, 0));
        golpe.motion = ClipGolpe();
        foreach (AnimatorState s in new[] { rugido, golpe })
        {
            AnimatorStateTransition tr = s.AddTransition(idle);
            tr.hasExitTime = true;
            tr.exitTime = 1f;
            tr.duration = 0.15f;
            tr.hasFixedDuration = true;
        }
        return ctrl;
    }

    static AnimationClip ClipIdle()
    {
        var c = NuevoClip();
        PosY(c, T, AlturaTorso, 0f, 0f, 0.8f, 0.06f, 1.6f, 0f);
        Rot(c, Cab, 0f, 0f, 0.4f, 3f, 0.8f, 0f, 1.2f, -3f, 1.6f, 0f);
        Rot(c, BD, 0f, 0f, 0.8f, 5f, 1.6f, 0f);
        Rot(c, BI, 0f, 0f, 0.8f, -5f, 1.6f, 0f);
        Rot(c, PI, 0f, 0f, 1.6f, 0f);
        Rot(c, PD, 0f, 0f, 1.6f, 0f);
        Rot(c, T, 0f, 0f, 1.6f, 0f);
        return GuardarClip(c, "Idle", true);
    }

    static AnimationClip ClipCorrer()
    {
        var c = NuevoClip();
        // Vista de frente: las piernas se levantan una y otra (rodilla arriba) y se abren un poco
        PosY(c, PI, PosPiernaIzq.y, 0f, 0.35f, 0.25f, 0f, 0.5f, 0.35f);
        PosY(c, PD, PosPiernaDer.y, 0f, 0f, 0.25f, 0.35f, 0.5f, 0f);
        Rot(c, PI, 0f, -8f, 0.25f, 0f, 0.5f, -8f);
        Rot(c, PD, 0f, 0f, 0.25f, 8f, 0.5f, 0f);
        Rot(c, BD, 0f, 14f, 0.25f, -8f, 0.5f, 14f);
        Rot(c, BI, 0f, 8f, 0.25f, -14f, 0.5f, 8f);
        PosY(c, T, AlturaTorso, 0f, 0f, 0.125f, 0.18f, 0.25f, 0f, 0.375f, 0.18f, 0.5f, 0f);
        Rot(c, T, 0f, 4f, 0.25f, -4f, 0.5f, 4f);
        Rot(c, Cab, 0f, -5f, 0.25f, 5f, 0.5f, -5f);
        Evento(c, 0.125f, "EventoPaso");
        Evento(c, 0.375f, "EventoPaso");
        return GuardarClip(c, "Correr", true);
    }

    static AnimationClip ClipRugido()
    {
        var c = NuevoClip();
        Rot(c, Cab, 0f, 0f, 0.25f, 14f, 0.8f, 12f, 1.05f, 0f);
        PosY(c, Cab, PosCabeza.y, 0f, 0f, 0.25f, 0.15f, 0.8f, 0.15f, 1.05f, 0f);
        PosY(c, T, AlturaTorso, 0f, 0f, 0.25f, 0.12f, 0.8f, 0.12f, 1.05f, 0f);
        Rot(c, BD, 0f, 0f, 0.25f, 55f, 0.8f, 62f, 1.05f, 0f);
        Rot(c, BI, 0f, 0f, 0.25f, -55f, 0.8f, -62f, 1.05f, 0f);
        Rot(c, T, 0f, 0f, 1.05f, 0f);
        Rot(c, PI, 0f, 0f, 1.05f, 0f);
        Rot(c, PD, 0f, 0f, 1.05f, 0f);
        Evento(c, 0.2f, "EventoRugido");
        return GuardarClip(c, "Rugido", false);
    }

    static AnimationClip ClipGolpe()
    {
        var c = NuevoClip();
        // Levanta los brazos sobre la cabeza y los baja de golpe contra el suelo
        Rot(c, BD, 0f, 0f, 0.35f, 150f, 0.5f, -5f, 0.7f, -5f, 0.95f, 0f);
        Rot(c, BI, 0f, 0f, 0.35f, -150f, 0.5f, 5f, 0.7f, 5f, 0.95f, 0f);
        PosY(c, T, AlturaTorso, 0f, 0f, 0.35f, 0.22f, 0.5f, -0.22f, 0.7f, -0.22f, 0.95f, 0f);
        Rot(c, Cab, 0f, 0f, 0.35f, 8f, 0.5f, -6f, 0.95f, 0f);
        Rot(c, T, 0f, 0f, 0.95f, 0f);
        Rot(c, PI, 0f, 0f, 0.5f, -5f, 0.7f, -5f, 0.95f, 0f);
        Rot(c, PD, 0f, 0f, 0.5f, 5f, 0.7f, 5f, 0.95f, 0f);
        Evento(c, 0.5f, "EventoImpacto");
        return GuardarClip(c, "GolpeSuelo", false);
    }

    static AnimationClip ClipAturdido()
    {
        var c = NuevoClip();
        Rot(c, Cab, 0f, 0f, 0.3f, 14f, 0.6f, 0f, 0.9f, -14f, 1.2f, 0f);
        Rot(c, T, 0f, 0f, 0.3f, -6f, 0.6f, 0f, 0.9f, 6f, 1.2f, 0f);
        PosY(c, T, AlturaTorso, 0f, -0.12f, 0.6f, -0.2f, 1.2f, -0.12f);
        Rot(c, BD, 0f, -12f, 0.6f, -20f, 1.2f, -12f);
        Rot(c, BI, 0f, 12f, 0.6f, 20f, 1.2f, 12f);
        Rot(c, PI, 0f, -4f, 1.2f, -4f);
        Rot(c, PD, 0f, 4f, 1.2f, 4f);
        return GuardarClip(c, "Aturdido", true);
    }

    static AnimationClip ClipLiberacion()
    {
        var c = NuevoClip();
        // Se sienta tranquilo: baja el torso, abre las piernas y apoya los brazos
        PosY(c, T, AlturaTorso, 0f, 0f, 0.3f, 0.15f, 1.1f, -1.2f, 2f, -1.2f);
        Rot(c, PI, 0f, 0f, 0.3f, 0f, 1.1f, -60f, 2f, -60f);
        Rot(c, PD, 0f, 0f, 0.3f, 0f, 1.1f, 60f, 2f, 60f);
        Rot(c, BD, 0f, 0f, 0.3f, 15f, 1.1f, 38f, 2f, 38f);
        Rot(c, BI, 0f, 0f, 0.3f, -15f, 1.1f, -38f, 2f, -38f);
        Rot(c, Cab, 0f, 0f, 0.3f, 10f, 1.4f, 6f, 2f, 8f);
        Rot(c, T, 0f, 0f, 2f, 0f);
        return GuardarClip(c, "Liberacion", false);
    }

    static AnimationClip NuevoClip() => new AnimationClip { frameRate = 60f };

    // Rotación en Z: pares (tiempo, grados)
    static void Rot(AnimationClip c, string ruta, params float[] tv)
    {
        c.SetCurve(ruta, typeof(Transform), "localEulerAnglesRaw.z", Curva(tv, 0f));
        float fin = tv[tv.Length - 2];
        c.SetCurve(ruta, typeof(Transform), "localEulerAnglesRaw.x", AnimationCurve.Constant(0f, fin, 0f));
        c.SetCurve(ruta, typeof(Transform), "localEulerAnglesRaw.y", AnimationCurve.Constant(0f, fin, 0f));
    }

    // Altura: base + pares (tiempo, desplazamiento). X se mantiene en su lugar de reposo.
    static void PosY(AnimationClip c, string ruta, float baseY, params float[] tv)
    {
        float baseX = ruta == PI ? PosPiernaIzq.x : ruta == PD ? PosPiernaDer.x : ruta == Cab ? PosCabeza.x : 0f;
        float fin = tv[tv.Length - 2];
        c.SetCurve(ruta, typeof(Transform), "m_LocalPosition.y", Curva(tv, baseY));
        c.SetCurve(ruta, typeof(Transform), "m_LocalPosition.x", AnimationCurve.Constant(0f, fin, baseX));
        c.SetCurve(ruta, typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0f, fin, 0f));
    }

    static AnimationCurve Curva(float[] tv, float suma)
    {
        var curva = new AnimationCurve();
        for (int i = 0; i + 1 < tv.Length; i += 2) curva.AddKey(new Keyframe(tv[i], tv[i + 1] + suma));
        for (int i = 0; i < curva.length; i++) curva.SmoothTangents(i, 0f);
        return curva;
    }

    static void Evento(AnimationClip c, float tiempo, string funcion)
    {
        var lista = new List<AnimationEvent>(AnimationUtility.GetAnimationEvents(c))
        {
            new AnimationEvent { time = tiempo, functionName = funcion }
        };
        AnimationUtility.SetAnimationEvents(c, lista.ToArray());
    }

    static AnimationClip GuardarClip(AnimationClip c, string nombre, bool bucle)
    {
        c.name = "Oso_" + nombre;
        AnimationClipSettings ajustes = AnimationUtility.GetAnimationClipSettings(c);
        ajustes.loopTime = bucle;
        AnimationUtility.SetAnimationClipSettings(c, ajustes);
        string ruta = CarpetaAnimOso + "/Oso_" + nombre + ".anim";
        AssetDatabase.DeleteAsset(ruta);
        AssetDatabase.CreateAsset(c, ruta);
        return c;
    }

    // =====================================================================
    // Escena de prueba
    // =====================================================================

    static void CrearPruebaOso(GameObject prefab)
    {
        NuevaEscenaConCamara();
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var camGO = GameObject.Find("Main Camera");
        var cam = camGO.GetComponent<Camera>();
        cam.orthographicSize = 5f;
        camGO.transform.position = new Vector3(0f, 2f, -10f);
        // La cámara sigue un punto fijo: así funciona la sacudida de los golpes
        var foco = new GameObject("Foco_Camara");
        foco.transform.position = new Vector3(0f, 2f, 0f);
        var seguir = camGO.AddComponent<CamaraSeguir>();
        seguir.jugador = foco.transform;
        seguir.adelanto = 0f;
        seguir.suavidad = 10f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var luz = new GameObject("Global Light 2D").AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Global;
        luz.intensity = 1f;
        PulidoVisual.CapasDeOrden(luz);

        Transform fondo = new GameObject("Fondo").transform;
        CapaMapa(fondo, "Capa_Cielo", sprites["Cielo"], new Vector3(0f, 3f, 0f), 1.25f, 0f, -50);
        CapaMapa(fondo, "Capa_Colinas", sprites["Colinas"], new Vector3(0f, -2.9f, 0f), 1f, 0f, -40);

        // Suelo de piedra
        var suelo = new GameObject("Suelo");
        suelo.transform.position = new Vector3(0f, -0.5f, 0f);
        var sr = suelo.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Piedra"];
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(24f, 1f);
        sr.sortingOrder = 2;

        var oso = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        oso.transform.position = Vector3.zero;
        oso.GetComponent<OsoUkuku>().modoDemostracion = true;

        EditorSceneManager.SaveScene(escena, RutaPruebaOso);
    }
}
#endif

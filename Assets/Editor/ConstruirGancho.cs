#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

// FASE 4 · Látigo gancho (parte de "Diablo Huma > Construir juego completo").
//   · Sprites: rama dorada (firme), rama seca (se rompe), lianas y anillo indicador.
//   · Prefabs: RamaGancho, RamaFragil, BarreraLianas y DiabloHuma (el jugador, para usarlo en otras escenas).
//   · Al Diablo Huma del Nivel 1 se le agrega el componente LatigoGancho (con DistanceJoint2D y la cuerda).
//   · Escena PracticaGancho para aprender la mecánica (menú "Probar el látigo gancho").
public static partial class ConstruirJuego
{
    const string RutaPracticaGancho = "Assets/Scenes/PracticaGancho.unity";

    [MenuItem("Diablo Huma/Probar el látigo gancho (Fase 4)")]
    public static void ProbarGancho()
    {
        // Si el juego está en Play, primero lo detiene y vuelve a ejecutar este botón al salir
        if (EditorApplication.isPlaying) { DetenerYRepetir(ProbarGancho); return; }
        // Si la escena todavía no existe, construye el juego primero (y luego abre la escena de prueba)
        if (!File.Exists(RutaPracticaGancho))
        {
            bool construir = EditorUtility.DisplayDialog("Diablo Huma",
                "La escena de prueba todavía no existe. ¿Construir el juego ahora? (tarda unos segundos)", "Construir y probar", "Cancelar");
            if (!construir || !ConstruirTodo() || !File.Exists(RutaPracticaGancho)) return;
        }
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        EditorSceneManager.OpenScene(RutaPracticaGancho, OpenSceneMode.Single);
        EditorApplication.isPlaying = true;
    }

    static System.Action alSalirDePlay;

    // Detiene el Play y, cuando Unity vuelve al modo edición, ejecuta la acción
    static void DetenerYRepetir(System.Action accion)
    {
        alSalirDePlay = accion;
        EditorApplication.playModeStateChanged -= CambioDePlay;
        EditorApplication.playModeStateChanged += CambioDePlay;
        EditorApplication.isPlaying = false;
    }

    static void CambioDePlay(PlayModeStateChange estado)
    {
        if (estado != PlayModeStateChange.EnteredEditMode) return;
        EditorApplication.playModeStateChanged -= CambioDePlay;
        System.Action accion = alSalirDePlay;
        alSalirDePlay = null;
        if (accion != null) EditorApplication.delayCall += () => accion();
    }

    // =====================================================================
    // Sprites
    // =====================================================================

    static void GenerarSpritesGancho()
    {
        // Rama dorada: sale de un follaje y tiene un nudo de oro donde se engancha el látigo
        for (int f = 0; f < 2; f++)
        {
            bool seca = f == 1;
            var l = new Lienzo(192, 128);
            Color madera = seca ? C(0.55f, 0.47f, 0.4f) : C(0.45f, 0.3f, 0.16f);
            Color hoja = C(0.18f, 0.5f, 0.22f);

            // Follaje arriba (en la rama seca, pocas hojas secas)
            if (!seca)
            {
                l.Elipse(70, 96, 58, 26, Tono(hoja, 0.8f));
                l.Elipse(120, 100, 50, 24, hoja);
                l.Elipse(96, 112, 44, 16, Tono(hoja, 1.15f));
            }
            else
            {
                l.Elipse(60, 92, 26, 10, C(0.6f, 0.5f, 0.25f));
                l.Elipse(140, 96, 22, 9, C(0.55f, 0.45f, 0.22f));
            }

            // La rama: gruesa a la izquierda, fina a la derecha
            l.Poligono(madera, V(4, 34), V(4, 58), V(100, 50), V(188, 44), V(188, 36), V(100, 34));
            l.Poligono(Tono(madera, 1.2f), V(4, 50), V(4, 58), V(100, 50), V(188, 44), V(188, 42), V(100, 46));
            // Ramitas
            l.Poligono(madera, V(130, 44), V(136, 44), V(156, 78), V(150, 80));
            l.Poligono(madera, V(50, 52), V(56, 52), V(40, 84), V(34, 82));

            if (seca)
            {
                // Grietas
                l.Poligono(C(0.25f, 0.18f, 0.12f), V(80, 36), V(84, 36), V(96, 52), V(92, 52));
                l.Poligono(C(0.25f, 0.18f, 0.12f), V(110, 34), V(113, 34), V(104, 48), V(101, 48));
            }
            else
            {
                // Nudo dorado donde se engancha el látigo
                l.Elipse(96, 42, 14, 16, C(1f, 0.78f, 0.2f));
                l.Elipse(96, 42, 8, 10, C(1f, 0.92f, 0.55f));
                l.Rectangulo(82, 38, 110, 42, C(0.85f, 0.55f, 0.1f));
            }

            l.Contorno(C(0.12f, 0.08f, 0.05f), 2);
            l.Ruido(0.07f, 31 + f);
            l.Guardar(seca ? "Rama_Seca" : "Rama_Dorada", 64f, new Vector2(0.5f, 0.33f));
        }

        // Lianas: varias enredaderas verticales con hojas
        {
            var l = new Lienzo(96, 384);
            var r = new System.Random(5);
            for (int k = 0; k < 4; k++)
            {
                float x0 = 16 + k * 21;
                Color c = Tono(C(0.2f, 0.45f, 0.18f), 0.85f + k * 0.07f);
                for (int y = 0; y < 384; y += 2)
                    l.Circulo(x0 + Mathf.Sin(y * 0.05f + k * 1.7f) * 6f, y, 4f, c);
                for (int h = 0; h < 9; h++)
                {
                    float y = 20 + h * 40 + r.Next(0, 18);
                    float x = x0 + Mathf.Sin(y * 0.05f + k * 1.7f) * 6f;
                    l.Elipse(x + (h % 2 == 0 ? 8 : -8), y, 9, 5, C(0.3f, 0.62f, 0.25f), h % 2 == 0 ? 0.5f : -0.5f);
                }
            }
            l.Contorno(C(0.06f, 0.15f, 0.05f), 2);
            l.Guardar("Lianas", 96f, new Vector2(0.5f, 0f));
        }

        // Anillo que marca la rama al alcance
        {
            var l = new Lienzo(64, 64);
            for (int a = 0; a < 72; a++)
            {
                float ang = a * Mathf.PI * 2f / 72f;
                l.Circulo(32 + Mathf.Cos(ang) * 24f, 32 + Mathf.Sin(ang) * 24f, 3.2f, Color.white);
            }
            l.Guardar("Anillo_Gancho", 64f, Centro);
        }
    }

    // =====================================================================
    // Prefabs
    // =====================================================================

    static void CrearPrefabsGancho()
    {
        for (int f = 0; f < 2; f++)
        {
            bool fragil = f == 1;
            var go = new GameObject(fragil ? "RamaFragil" : "RamaGancho");
            var rama = new GameObject("Rama");
            rama.transform.SetParent(go.transform, false);
            var sr = rama.AddComponent<SpriteRenderer>();
            sr.sprite = sprites[fragil ? "Rama_Seca" : "Rama_Dorada"];
            sr.sortingOrder = 3;
            var p = go.AddComponent<PuntoGancho>();
            p.rama = sr;
            p.fragil = fragil;
            p.prefabDestello = prefabs["Destello"];
            p.sonidoCrujido = sonidos["aterrizar"];
            p.sonidoRotura = sonidos["roca"];
            GuardarPrefab(go);
        }

        var barrera = new GameObject("BarreraLianas");
        var col = barrera.AddComponent<BoxCollider2D>();
        col.size = new Vector2(1f, 4f);
        col.offset = new Vector2(0f, 2f);
        var lianas = new GameObject("Lianas");
        lianas.transform.SetParent(barrera.transform, false);
        var srL = lianas.AddComponent<SpriteRenderer>();
        srL.sprite = sprites["Lianas"];
        srL.sortingOrder = 8;
        var b = barrera.AddComponent<BarreraLianas>();
        b.lianas = srL;
        b.prefabDestello = prefabs["Destello"];
        b.particulasFuego = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/Particulas_Brasas.prefab");
        b.sonidoQuemar = sonidos["disparo"];
        b.sonidoRebote = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/golpe.wav");
        GuardarPrefab(barrera);
    }

    // Le agrega el látigo gancho al Diablo Huma (lo llama AmpliarNivel1) y guarda una copia como prefab
    static void PrepararGancho(GameObject jugador)
    {
        var junta = jugador.GetComponent<DistanceJoint2D>();
        if (junta == null) junta = jugador.AddComponent<DistanceJoint2D>();
        junta.enabled = false;
        junta.autoConfigureDistance = false;
        junta.autoConfigureConnectedAnchor = false;
        junta.enableCollision = true;

        var gancho = jugador.GetComponent<LatigoGancho>();
        if (gancho == null) gancho = jugador.AddComponent<LatigoGancho>();

        foreach (string n in new[] { "Cuerda_Gancho", "Guia_Gancho", "Indicador_Gancho" })
        {
            Transform viejo = jugador.transform.Find(n);
            if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        }

        Material mat = MaterialCuerda();
        gancho.cuerda = Linea(jugador.transform, "Cuerda_Gancho", mat, 0.08f, 5);
        gancho.guia = Linea(jugador.transform, "Guia_Gancho", mat, 0.04f, 5);

        var ind = new GameObject("Indicador_Gancho");
        ind.transform.SetParent(jugador.transform, false);
        var srI = ind.AddComponent<SpriteRenderer>();
        srI.sprite = sprites["Anillo_Gancho"];
        srI.sortingOrder = 20;
        srI.sharedMaterial = mat;
        gancho.indicador = srI;

        gancho.prefabDestello = prefabs["Destello"];
        gancho.sonidoEnganche = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/latigo.wav");
        gancho.sonidoSoltar = sonidos["salto"];
        EditorUtility.SetDirty(gancho);

        // Copia del jugador como prefab para las escenas de práctica y el Nivel 2
        GameObject copia = Object.Instantiate(jugador);
        copia.name = "DiabloHuma";
        GuardarPrefab(copia);
    }

    static Material MaterialCuerda()
    {
        string ruta = CarpetaGen + "/Cuerda.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (mat != null) return mat;
        Shader s = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
        if (s == null) s = Shader.Find("Sprites/Default");
        mat = new Material(s) { name = "Cuerda" };
        AssetDatabase.CreateAsset(mat, ruta);
        return mat;
    }

    static LineRenderer Linea(Transform padre, string nombre, Material mat, float ancho, int orden)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.sharedMaterial = mat;
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.widthMultiplier = ancho;
        lr.numCapVertices = 3;
        lr.sortingOrder = orden;
        lr.enabled = false;
        return lr;
    }

    // =====================================================================
    // Escena de práctica
    // =====================================================================

    static void CrearPracticaGancho()
    {
        GameObject prefabJugador = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/DiabloHuma.prefab");
        if (prefabJugador == null) { Debug.LogWarning("Falta el prefab DiabloHuma; se salta la práctica del gancho."); return; }

        NuevaEscenaConCamara();
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var camGO = GameObject.Find("Main Camera");
        var cam = camGO.GetComponent<Camera>();
        cam.orthographicSize = 5f;
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        var luz = new GameObject("Global Light 2D").AddComponent<Light2D>();
        luz.lightType = Light2D.LightType.Global;
        luz.intensity = 1f;
        PulidoVisual.CapasDeOrden(luz);
        var perfil = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Settings/PostProcesado_Nivel.asset");
        if (perfil != null)
        {
            var vol = new GameObject("PostProcesado").AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = perfil;
        }

        // Fondo con parallax (se llama Fondo_Parallax para que la cara KILLA lo oscurezca)
        Transform fondo = new GameObject("Fondo_Parallax").transform;
        CapaPractica(fondo, "Capa_Cielo", sprites["Cielo"], new Vector3(0f, 1f, 0f), 1.25f, 0.92f, 0.9f, 0f, -50);
        CapaPractica(fondo, "Capa_Nubes", sprites["Nubes"], new Vector3(0f, 3.7f, 0f), 1f, 0.8f, 0.85f, 0.35f, -45);
        CapaPractica(fondo, "Capa_Colinas", sprites["Colinas"], new Vector3(0f, -4.9f, 0f), 1f, 0.55f, 0.5f, 0f, -40);

        // Suelos con pozos entre ellos
        Transform suelos = new GameObject("Suelos").transform;
        SueloPractica(suelos, "Suelo_Inicio", -6f, 6f);
        SueloPractica(suelos, "Suelo_2", 16f, 22f);
        SueloPractica(suelos, "Suelo_3", 37f, 44f);
        SueloPractica(suelos, "Suelo_Final", 54f, 72f);

        // Ramas: una firme, dos seguidas y una frágil
        Transform ramas = new GameObject("Ramas").transform;
        InstanciarEn("RamaGancho", ramas, 11f, 3.2f);
        InstanciarEn("RamaGancho", ramas, 26f, 3.6f);
        InstanciarEn("RamaGancho", ramas, 32.5f, 3.6f);
        InstanciarEn("RamaFragil", ramas, 49f, 3.3f);

        // Barrera de lianas antes de la meta (se quema con KILLA)
        InstanciarEn("BarreraLianas", null, 60f, -2.5f);

        // Meta: bandera del Ecuador
        GameObject meta = InstanciarEn("PuntoControl", null, 65f, -2.5f);

        // Jugador
        var jugador = (GameObject)PrefabUtility.InstantiatePrefab(prefabJugador);
        jugador.transform.position = new Vector3(0f, -0.9f, 0f);
        var retorno = new GameObject("Punto_Retorno");
        retorno.transform.position = jugador.transform.position;
        var rea = jugador.GetComponent<ReaparicionJugador>();
        if (rea != null) rea.puntoInicio = retorno.transform;

        var seguir = camGO.AddComponent<CamaraSeguir>();
        seguir.jugador = jugador.transform;
        seguir.usarLimites = true;
        seguir.minX = 0f;
        seguir.maxX = 64f;
        seguir.minY = -0.5f;
        seguir.maxY = 3f;
        camGO.transform.position = new Vector3(0f, 0f, -10f);

        var practica = new GameObject("PracticaGancho").AddComponent<PracticaGancho>();
        practica.jugador = jugador.GetComponent<MovimientoJugador>();
        practica.puntoRetorno = retorno.transform;
        practica.xMeta = meta.transform.position.x - 1f;

        TransicionIris iris = PulidoVisual.CrearIris(escena);
        iris.foco = jugador.transform;

        EditorSceneManager.SaveScene(escena, RutaPracticaGancho);
    }

    static GameObject InstanciarEn(string prefab, Transform padre, float x, float y)
    {
        var go = (GameObject)PrefabUtility.InstantiatePrefab(prefabs.ContainsKey(prefab)
            ? prefabs[prefab] : AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/" + prefab + ".prefab"), padre);
        go.transform.position = new Vector3(x, y, 0f);
        return go;
    }

    static void CapaPractica(Transform padre, string nombre, Sprite sprite, Vector3 pos, float escala,
                             float factorX, float factorY, float viento, int orden)
    {
        CapaMapa(padre, nombre, sprite, pos, escala, viento, orden);
        var p = padre.Find(nombre).GetComponent<CapaParallax>();
        p.factorX = factorX;
        p.factorY = factorY;
    }

    // Suelo de piedra con pasto encima (superficie en y = -2.5)
    static void SueloPractica(Transform padre, string nombre, float x0, float x1)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        Vector2 tam = new Vector2(x1 - x0, 6f);
        go.transform.position = new Vector3((x0 + x1) / 2f, -2.5f - tam.y / 2f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Piedra"];
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = tam;
        sr.sortingOrder = 1;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = tam;

        var pasto = new GameObject("Pasto");
        pasto.transform.SetParent(go.transform, false);
        pasto.transform.localPosition = new Vector3(0f, tam.y / 2f + 0.11f, 0f);
        var srP = pasto.AddComponent<SpriteRenderer>();
        srP.sprite = sprites["Pasto"];
        srP.drawMode = SpriteDrawMode.Tiled;
        srP.size = new Vector2(tam.x + 0.1f, 0.5f);
        srP.sortingOrder = 2;
    }
}
#endif

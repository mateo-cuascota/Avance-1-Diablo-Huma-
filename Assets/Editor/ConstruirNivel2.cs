#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// FASE 5 · Nivel 2, parte 1: el Bosque Marchito (parte de "Diablo Huma > Construir juego completo").
//   · Arte del bosque en Assets/Sprites/Bosque (cielo, árboles lejanos y medianos, helechos, tierra, musgo, tronco),
//     cada capa con su versión gris: el bosque empieza seco y reverdece con cada Inti (AmanecerInti).
//   · Recorrido: tutorial del gancho, troncos que caen, camino secreto tras las lianas, ramas seguidas
//     y rama seca. Al final, el portal (en las Fases 6 y 7 se agregan la persecución y el combate con el Ukuku).
public static partial class ConstruirJuego
{
    const string CarpetaBosque = "Assets/Sprites/Bosque";
    const string RutaNivel2 = "Assets/Scenes/Nivel 2.unity";
    const float FinBosque = 108f;           // fin del bosque (antes estaba aquí el portal)
    const float FinNivel2 = 234f;           // x del portal, después de la persecución y la arena del Ukuku

    // Datos del Nivel 1 que se copian al Nivel 2 (sonidos, música y ajustes del GameManager)
    static string jsonGameManager;

    // Textos del HUD (CrearHUD los usa; cada nivel pone los suyos)
    static string subtituloHUD = "Recupera todos los Inti, vence al Gran Supay y llega a la meta";
    static string controlesHUD = "A/D o ← → moverse   ·   ESPACIO saltar   ·   X latigazo   ·   C máscara   ·   ESC pausa";
    static Sprite iconoDestinoHUD;        // ícono al final de la barra de recorrido (null = el Supay)

    static Sprite SpriteBosque(string nombre, float ppu, Vector2 pivote)
    {
        string ruta = CarpetaBosque + "/" + nombre + ".png";
        if (!File.Exists(ruta)) return null;
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.filterMode = FilterMode.Bilinear;
        imp.wrapMode = TextureWrapMode.Clamp;
        var ajustes = new TextureImporterSettings();
        imp.ReadTextureSettings(ajustes);
        ajustes.spriteAlignment = (int)SpriteAlignment.Custom;
        ajustes.spritePivot = pivote;
        ajustes.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(ajustes);
        imp.SaveAndReimport();
        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        sprites[nombre] = s;
        return s;
    }

    static void ImportarArteBosque()
    {
        Vector2 abajo = new Vector2(0.5f, 0f);
        foreach (string capa in new[] { "Bosque_Lejano", "Bosque_Medio", "Bosque_Helechos" })
        {
            SpriteBosque(capa, 24f, abajo);
            SpriteBosque(capa + "_Gris", 24f, abajo);
        }
        SpriteBosque("Bosque_Cielo", 24f, Centro);
        SpriteBosque("Bosque_Cielo_Gris", 24f, Centro);
        SpriteBosque("Tierra_Bosque", 128f, Centro);
        SpriteBosque("Musgo", 128f, Centro);
        SpriteBosque("Musgo_Gris", 128f, Centro);
        SpriteBosque("Tronco", 64f, Centro);
        SpriteBosque("Arbol_Caido", 64f, new Vector2(0.5f, 0.005f));
    }

    static void CrearPrefabsBosque()
    {
        var tronco = new GameObject("TroncoCaedizo");
        var rb = tronco.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        var box = tronco.AddComponent<BoxCollider2D>();
        box.size = new Vector2(2.7f, 0.6f);
        box.offset = new Vector2(-0.05f, 0.02f);
        var visual = new GameObject("Visual");
        visual.transform.SetParent(tronco.transform, false);
        var sr = visual.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Tronco"];
        sr.sortingOrder = 3;
        var tc = tronco.AddComponent<TroncoCaedizo>();
        tc.visual = visual.transform;
        tc.sonidoCrujido = sonidos["aterrizar"];
        tc.prefabDestello = prefabs["Destello"];
        GuardarPrefab(tronco);

        // Árbol que el Ukuku derriba durante la persecución
        var arbol = new GameObject("ArbolCaido");
        var col = arbol.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.62f, 4.4f);
        col.offset = new Vector2(0f, 2.3f);
        var img = new GameObject("Imagen");
        img.transform.SetParent(arbol.transform, false);
        var srA = img.AddComponent<SpriteRenderer>();
        srA.sprite = sprites["Arbol_Caido"];
        srA.sortingOrder = -2;
        var aq = arbol.AddComponent<ArbolQueCae>();
        aq.tronco = col;
        aq.sonidoCrujido = sonidos["roca"];
        aq.sonidoImpacto = sonidos["impacto_suelo"];
        aq.prefabDestello = prefabs["Destello"];
        GuardarPrefab(arbol);
    }

    // =====================================================================
    // Escena
    // =====================================================================

    static void CrearNivel2()
    {
        if (sprites.ContainsKey("Tierra_Bosque") == false || sprites["Tierra_Bosque"] == null)
        {
            Debug.LogWarning("Falta el arte del bosque en " + CarpetaBosque + ". Se salta el Nivel 2.");
            return;
        }
        GameObject prefabJugador = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/DiabloHuma.prefab");
        GameObject prefabMoneda = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/MonedaInti.prefab");
        if (prefabJugador == null || prefabMoneda == null || string.IsNullOrEmpty(jsonGameManager))
        {
            Debug.LogWarning("Faltan el jugador, la moneda o los datos del Nivel 1. Se salta el Nivel 2.");
            return;
        }

        NuevaEscenaConCamara();
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        var camGO = GameObject.Find("Main Camera");
        var cam = camGO.GetComponent<Camera>();
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.2f, 0.35f, 0.3f);

        var raiz = new GameObject("Nivel_Bosque").transform;
        Transform tSuelos = Hijo(raiz, "Suelos");
        Transform tObjetos = Hijo(raiz, "Objetos");
        Transform tEnemigos = Hijo(raiz, "Enemigos");
        Transform tRamas = Hijo(raiz, "Ramas");
        Transform tFondos = Hijo(raiz, "Fondo_Parallax");

        // --- Fondo: capas del bosque con su versión gris (los nombres los usa AmanecerInti) ---
        CapaFondo(tFondos, "Capa_CieloBosque", sprites["Bosque_Cielo"], sprites["Bosque_Cielo_Gris"], new Vector3(0f, 1f, 0f), 1.3f, 0.92f, 0.9f, 0f, -50);
        CapaFondo(tFondos, "Capa_BosqueLejano", sprites["Bosque_Lejano"], sprites["Bosque_Lejano_Gris"], new Vector3(0f, -3.3f, 0f), 1f, 0.75f, 0.7f, 0f, -45);
        CapaFondo(tFondos, "Capa_BosqueMedio", sprites["Bosque_Medio"], sprites["Bosque_Medio_Gris"], new Vector3(0f, -4.3f, 0f), 0.9f, 0.5f, 0.45f, 0f, -40);
        CapaFondo(tFondos, "Capa_Helechos", sprites["Bosque_Helechos"], sprites["Bosque_Helechos_Gris"], new Vector3(0f, -5.6f, 0f), 1f, -0.35f, 1f, 0f, -5);

        // --- Suelos (superficie en y = -2.5) con pozos entre ellos ---
        SueloBosque(tSuelos, "Suelo_A", -8f, 22f, -2.5f, 6f);
        SueloBosque(tSuelos, "Suelo_B", 30f, 36f, -2.5f, 6f);
        SueloBosque(tSuelos, "Suelo_C", 49f, 66f, -2.5f, 6f);
        SueloBosque(tSuelos, "Repisa_Secreta", 52f, 60.5f, 2.2f, 0.7f);       // camino secreto en lo alto
        SueloBosque(tSuelos, "Suelo_D", 82f, 88f, -2.5f, 6f);
        SueloBosque(tSuelos, "Suelo_Final", 96f, 132f, -2.5f, 6f);
        // Tramo de la persecución (Fase 6): pozos con puente de madera, con rama y uno corto
        SueloBosque(tSuelos, "Suelo_P1", 140f, 156f, -2.5f, 6f);
        SueloBosque(tSuelos, "Suelo_P2", 166f, 186f, -2.5f, 6f);
        SueloBosque(tSuelos, "Suelo_P3", 191f, FinNivel2 + 10f, -2.5f, 6f);

        // --- Ramas para el látigo gancho ---
        RamaEn(tRamas, "RamaGancho", 26f, 3.2f);        // tutorial
        RamaEn(tRamas, "RamaGancho", 50.5f, 5.8f);      // sube a la repisa secreta (balancearse y soltar con ESPACIO)
        RamaEn(tRamas, "RamaGancho", 70.5f, 3.6f);      // dos seguidas
        RamaEn(tRamas, "RamaGancho", 77f, 3.6f);
        RamaEn(tRamas, "RamaFragil", 92f, 3.3f);        // se rompe

        // --- Troncos que caen sobre el pozo ---
        foreach (var p in new[] { V(39f, -1.5f), V(43f, -0.9f), V(47f, -1.5f) })
            InstanciarEn("TroncoCaedizo", tObjetos, p.x, p.y);

        // --- Lianas que esconden los Inti de la repisa (solo se queman con KILLA) ---
        InstanciarEn("BarreraLianas", tObjetos, 56f, 2.2f).transform.localScale = new Vector3(1f, 0.8f, 1f);

        // --- Monedas Inti (15: 3 por cada etapa del bosque) ---
        var monedas = new GameObject("Monedas").transform;
        monedas.SetParent(raiz, false);
        Vector2[] posMonedas =
        {
            V(5f, -1.2f), V(9f, 0.5f), V(14f, -1.2f),            // inicio
            V(26f, 1f), V(33f, -1.2f),                            // primera rama
            V(39f, 0.3f), V(43f, 1f), V(47f, 0.3f),               // troncos
            V(57.6f, 3.4f), V(58.8f, 3.4f), V(60f, 3.4f),         // repisa secreta
            V(73.8f, 1.5f), V(80f, 0f),                           // ramas seguidas
            V(92f, 0.5f), V(104f, -1.2f),                         // rama seca y final
        };
        for (int i = 0; i < posMonedas.Length; i++)
        {
            var m = (GameObject)PrefabUtility.InstantiatePrefab(prefabMoneda, monedas);
            m.name = "Inti_" + (i + 1);
            m.transform.position = posMonedas[i];
        }

        // --- Enemigos ---
        Enemigo("Supay", tEnemigos, 12f, -1.3f, 1.75f);
        Enemigo("Supay", tEnemigos, 55f, -1.3f, 2.5f);
        Enemigo("SupayTirador", tEnemigos, 85.5f, 3.5f, 0f);
        Enemigo("Supay", tEnemigos, 101f, -1.3f, 2f);

        // --- Puntos de control y power-ups ---
        Instanciar("PuntoControl", tObjetos, 31.5f, -2.5f);
        Instanciar("PuntoControl", tObjetos, 50.5f, -2.5f);
        Instanciar("PuntoControl", tObjetos, 83f, -2.5f);
        Instanciar("PuntoControl", tObjetos, 97.5f, -2.5f);
        Instanciar("PowerUp_Pluma", tObjetos, 63.5f, -1f);       // doble salto: otra forma de llegar a la repisa
        Instanciar("PowerUp_Choclo", tObjetos, 99f, -1.2f);

        // --- Carteles ---
        Aviso(tObjetos, "Aviso_Bosque", 3f, "El Supay secó el Bosque de Ukuku. Cada Inti le devuelve la vida");
        Aviso(tObjetos, "Aviso_Gancho", 19f, "Salta y pulsa X en el aire cerca de la rama dorada para balancearte  ·  Suelta X para soltarte");
        Aviso(tObjetos, "Aviso_Troncos", 35f, "¡Los troncos se caen al pisarlos! Crúzalos rápido");
        Aviso(tObjetos, "Aviso_Secreto", 48.5f, "Algo brilla arriba, tras las lianas... Usa la rama y quémalas con KILLA (C)");
        Aviso(tObjetos, "Aviso_RamaSeca", 87f, "Las ramas secas se rompen: ¡suéltate a tiempo!");

        // --- Fase 6: persecución del Ukuku ---
        CrearPersecucion(raiz, tObjetos, tRamas);

        // --- Fase 7: arena del Ukuku ---
        CrearArenaUkuku(raiz, tObjetos, tRamas);

        // --- Jugador y punto de inicio ---
        var inicio = new GameObject("PuntoInicio");
        inicio.transform.position = new Vector3(0f, -0.9f, 0f);
        var jugador = (GameObject)PrefabUtility.InstantiatePrefab(prefabJugador);
        jugador.transform.position = inicio.transform.position;
        var rea = jugador.GetComponent<ReaparicionJugador>();
        if (rea != null) rea.puntoInicio = inicio.transform;

        // --- Cámara ---
        var seguir = camGO.AddComponent<CamaraSeguir>();
        seguir.jugador = jugador.transform;
        seguir.usarLimites = true;
        seguir.minX = 0f;
        seguir.maxX = FinNivel2 - 6.5f;
        seguir.minY = -0.5f;
        seguir.maxY = 3f;
        camGO.transform.position = new Vector3(0f, 0f, -10f);

        // --- Portal (meta) ---
        var meta = new GameObject("Meta_Nivel");
        meta.AddComponent<SpriteRenderer>();
        meta.AddComponent<BoxCollider2D>().isTrigger = true;
        meta.AddComponent<MetaNivel>();
        ConfigurarPortal(meta);
        meta.transform.position = new Vector3(FinNivel2, -2.5f, 0f);

        // --- GameManager: mismos sonidos y ajustes que el Nivel 1 ---
        var gmGO = new GameObject("GameManager");
        var gm = gmGO.AddComponent<GameManager>();
        EditorJsonUtility.FromJsonOverwrite(jsonGameManager, gm);
        gm.contenedorMonedas = monedas;
        gm.nombreNivel = "NIVEL 2 · El Bosque de Ukuku";
        gm.numeroNivel = 2;
        gm.exigirTodosLosInti = false;
        var musicaBosque = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/Musica/musica_bosque.wav");
        if (musicaBosque != null) gm.musicaFondo = musicaBosque;     // el bosque tiene su propia música     // nivel largo: si faltan Inti, la meta abre igual y solo se pierde esa estrella
        gm.tiempoEstrella = 420f;          // 7 minutos (bosque + persecución + combate)
        gm.escenaMenu = "Mapa";
        gm.hud = null;
        var dep = gmGO.AddComponent<DepuracionJuego>();
        dep.xArenaJefe = 203f;      // F4: justo antes de la arena del Ukuku (F2 recorre las banderas, incluida la de la persecución)
        var fiesta = gmGO.AddComponent<CelebracionVictoria>();
        fiesta.spriteConfeti = sprites["Confeti"];

        // --- El bosque reverdece con cada Inti (mismo sistema del Amanecer del Nivel 1) ---
        var solGO = new GameObject("Sol_Bosque");
        solGO.transform.SetParent(tObjetos, false);
        var srSol = solGO.AddComponent<SpriteRenderer>();
        srSol.sprite = prefabMoneda.GetComponent<SpriteRenderer>().sprite;
        srSol.sortingOrder = -47;
        var amanecer = gmGO.AddComponent<AmanecerInti>();
        amanecer.sol = srSol;
        amanecer.spriteOnda = sprites["Chispa"];
        amanecer.prefabDestello = prefabs["Destello"];
        amanecer.sonidoEtapa = sonidos["etapa"];
        amanecer.puntoRegreso = inicio.transform;
        amanecer.condores = new GameObject[0];
        amanecer.capaCielo = "Capa_CieloBosque";
        amanecer.capaNubes = "Capa_BosqueLejano";
        amanecer.capaColinas = "Capa_BosqueMedio";
        amanecer.capaPrimerPlano = "Capa_Helechos";
        amanecer.mensajesEtapa = new[]
        {
            "¡La luz vuelve a entrar entre los árboles!",
            "Los árboles lejanos reverdecen  ·  +1 vida",
            "El bosque despierta  ·  Látigo más largo",
            "Vuelven las flores y los hongos del bosque",
            "¡El Bosque de Ukuku vive de nuevo!",
        };

        // --- HUD ---
        subtituloHUD = "Devuelve la vida al bosque, escapa del Ukuku y libéralo de la marca del Supay";
        iconoDestinoHUD = sprites.ContainsKey("Oso_Cabeza") ? sprites["Oso_Cabeza"] : AssetDatabase.LoadAssetAtPath<Sprite>(CarpetaOso + "/Oso_Cabeza.png");
        controlesHUD = "← → moverse   ·   ESPACIO saltar   ·   X latigazo  (en el aire: gancho)   ·   C máscara   ·   ESC pausa";
        gm.hud = CrearHUD(escena, gm);
        gm.hud.xInicioRecorrido = 0f;
        gm.hud.xFinRecorrido = FinNivel2;
        subtituloHUD = "Recupera todos los Inti, vence al Gran Supay y llega a la meta";
        iconoDestinoHUD = null;
        controlesHUD = "A/D o ← → moverse   ·   ESPACIO saltar   ·   X latigazo   ·   C máscara   ·   ESC pausa";

        // --- Fase 1: luces, post-procesado, partículas y transición iris ---
        PulidoVisual.Aplicar(escena, raiz, jugador, gm, meta, sprites["Chispa"]);

        EditorUtility.SetDirty(gm);
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena, RutaNivel2);
    }

    static void CrearPersecucion(Transform raiz, Transform tObjetos, Transform tRamas)
    {
        Instanciar("PuntoControl", tObjetos, 111f, -2.5f);
        Aviso(tObjetos, "Aviso_Persecucion", 106f, "El suelo tiembla... algo enorme se acerca por detrás");

        // Puente de madera sobre el primer pozo (el oso lo derriba al pasar) y una rama de respaldo
        var puentes = new TroncoCaedizo[3];
        for (int i = 0; i < 3; i++)
            puentes[i] = InstanciarEn("TroncoCaedizo", tObjetos, 133.5f + i * 2.6f, -2.82f).GetComponent<TroncoCaedizo>();
        var ramas = new[]
        {
            InstanciarEn("RamaGancho", tRamas, 136f, 3.4f).GetComponent<PuntoGancho>(),
            InstanciarEn("RamaGancho", tRamas, 161f, 3.4f).GetComponent<PuntoGancho>(),
        };
        Instanciar("PowerUp_Choclo", tObjetos, 150f, -1.2f);

        // El oso espera escondido; la persecución lo activa
        GameObject oso = InstanciarEn("OsoUkuku", raiz, 100f, -2.5f);

        var p = new GameObject("Persecucion").AddComponent<Persecucion>();
        p.transform.SetParent(raiz, false);
        p.oso = oso.GetComponent<OsoUkuku>();
        p.xInicio = 114f;
        p.xFin = 198f;
        p.pozos = new[] { V(132f, 140f), V(156f, 166f), V(186f, 191f) };
        p.prefabArbol = prefabs["ArbolCaido"];
        p.prefabRoca = prefabs["Roca"];
        p.puentes = puentes;
        p.ramas = ramas;
    }

    static void CrearArenaUkuku(Transform raiz, Transform tObjetos, Transform tRamas)
    {
        Transform arena = Hijo(raiz, "Arena_Ukuku");
        Instanciar("PuntoControl", tObjetos, 202f, -2.5f);
        Aviso(tObjetos, "Aviso_Claro", 200f, "Un claro en el bosque... el Ukuku te espera");

        // Árboles grandes en los bordes (contra ellos se estrella al embestir) y muros mágicos
        foreach (float x in new[] { 207.3f, 226.7f })
        {
            var arbol = new GameObject("Arbol_Borde");
            arbol.transform.SetParent(arena, false);
            arbol.transform.position = new Vector3(x, -2.5f, 0f);
            arbol.transform.localScale = Vector3.one * 1.15f;
            var sr = arbol.AddComponent<SpriteRenderer>();
            sr.sprite = sprites["Arbol_Caido"];
            sr.sortingOrder = -3;
        }
        GameObject muroIzq = MuroMagico(arena, "Muro_Izq", 206.4f);
        GameObject muroDer = MuroMagico(arena, "Muro_Der", 227.6f);

        // Ramas para esquivar la embestida
        InstanciarEn("RamaGancho", tRamas, 211.5f, 4.4f);
        InstanciarEn("RamaGancho", tRamas, 222.5f, 4.4f);

        // El Ukuku del combate (espera fuera de la arena) y el controlador
        GameObject oso = InstanciarEn("OsoUkuku", arena, 232f, -2.5f);
        var jefe = new GameObject("Jefe_Ukuku").AddComponent<JefeUkuku>();
        jefe.transform.SetParent(arena, false);
        oso.AddComponent<GolpeAlJefe>().jefe = jefe;
        jefe.oso = oso.GetComponent<OsoUkuku>();
        jefe.muros = new[] { muroIzq, muroDer };
        jefe.xEntrada = 208f;
        jefe.xIzquierda = 209f;
        jefe.xDerecha = 225f;
        jefe.centroCamara = new Vector2(217f, 1.6f);
        jefe.prefabRoca = prefabs["Roca"];
        jefe.prefabDestello = prefabs["Destello"];
        jefe.sonidoGolpeado = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/Audio/golpe.wav");
        jefe.sonidoBloqueo = sonidos["aterrizar"];

        // Troncos colgantes (se queman con KILLA y le caen encima)
        Material mat = MaterialCuerda();
        var troncos = new TroncoColgante[2];
        float[] xs = { 214.5f, 219.5f };
        for (int i = 0; i < 2; i++)
        {
            var go = new GameObject("TroncoColgante_" + (i + 1));
            go.transform.SetParent(arena, false);
            go.transform.position = new Vector3(xs[i], 3.3f, 0f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.8f, 1.4f);
            var img = new GameObject("Tronco");
            img.transform.SetParent(go.transform, false);
            var sr = img.AddComponent<SpriteRenderer>();
            sr.sprite = sprites["Tronco"];
            sr.sortingOrder = 4;
            var lr = go.AddComponent<LineRenderer>();
            lr.sharedMaterial = mat;
            lr.positionCount = 2;
            lr.useWorldSpace = true;
            lr.widthMultiplier = 0.09f;
            lr.startColor = lr.endColor = new Color(0.55f, 0.4f, 0.22f);
            lr.sortingOrder = 3;
            lr.SetPosition(0, new Vector3(xs[i], 10f, 0f));
            lr.SetPosition(1, new Vector3(xs[i], 3.5f, 0f));
            var tc = go.AddComponent<TroncoColgante>();
            tc.jefe = jefe;
            tc.tronco = sr;
            tc.cuerda = lr;
            tc.particulasFuego = AssetDatabase.LoadAssetAtPath<GameObject>(CarpetaPrefabs + "/Particulas_Brasas.prefab");
            tc.prefabDestello = prefabs["Destello"];
            tc.sonidoQuemar = sonidos["disparo"];
            tc.sonidoRebote = sonidos["aterrizar"];
            tc.sonidoRomper = sonidos["roca"];
            troncos[i] = tc;
        }
        jefe.troncos = troncos;
    }

    // Muro morado semitransparente que cierra la arena durante el combate
    static GameObject MuroMagico(Transform padre, string nombre, float x)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        go.transform.position = new Vector3(x, 4.5f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Piedra"];
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = new Vector2(0.4f, 14f);
        sr.color = new Color(0.55f, 0.2f, 0.85f, 0.45f);
        sr.sortingOrder = 9;
        go.AddComponent<BoxCollider2D>().size = new Vector2(0.4f, 14f);
        go.AddComponent<MuroMagico>().prefabDestello = prefabs["Destello"];    // sube desde el suelo al cerrar la arena
        return go;
    }

    static void RamaEn(Transform padre, string prefab, float x, float y)
    {
        InstanciarEn(prefab, padre, x, y);
    }

    // Suelo de tierra del bosque con musgo encima (y su versión gris, que se desvanece con el amanecer)
    static void SueloBosque(Transform padre, string nombre, float x0, float x1, float arriba, float grosor)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        Vector2 tam = new Vector2(x1 - x0, grosor);
        go.transform.position = new Vector3((x0 + x1) / 2f, arriba - grosor / 2f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprites["Tierra_Bosque"];
        sr.drawMode = SpriteDrawMode.Tiled;
        sr.size = tam;
        sr.sortingOrder = 1;
        var box = go.AddComponent<BoxCollider2D>();
        box.size = tam;

        var musgo = new GameObject("Pasto");
        musgo.transform.SetParent(go.transform, false);
        musgo.transform.localPosition = new Vector3(0f, tam.y / 2f + 0.09f, 0f);
        var srM = musgo.AddComponent<SpriteRenderer>();
        srM.sprite = sprites["Musgo"];
        srM.drawMode = SpriteDrawMode.Tiled;
        srM.size = new Vector2(tam.x + 0.1f, 0.5f);
        srM.sortingOrder = 2;

        var gris = new GameObject("Pasto_Gris");
        gris.transform.SetParent(musgo.transform, false);
        var srG = gris.AddComponent<SpriteRenderer>();
        srG.sprite = sprites["Musgo_Gris"];
        srG.drawMode = SpriteDrawMode.Tiled;
        srG.size = srM.size;
        srG.sortingOrder = 3;
    }
}
#endif

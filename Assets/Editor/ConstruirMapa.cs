#if UNITY_EDITOR
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// FASE 2 · Estructura de juego completo (parte de "Diablo Huma > Construir juego completo").
//   · Escena Mapa: Mapa de los Andes para elegir nivel, con sendero, candados, estrellas y mejor tiempo.
//   · Escena Creditos: créditos que suben por la pantalla (el texto se edita en el Inspector).
// Todo queda como objetos normales en la escena: se pueden mover y ajustar a mano.
public static partial class ConstruirJuego
{
    const string RutaMapa = "Assets/Scenes/Mapa.unity";
    const string RutaCreditos = "Assets/Scenes/Creditos.unity";

    // =====================================================================
    // Íconos del mapa (dibujados por código)
    // =====================================================================

    static void GenerarIconosMapa()
    {
        // Candado
        {
            var l = new Lienzo(64, 80);
            Color metal = C(0.78f, 0.75f, 0.7f);
            for (int a = 0; a <= 40; a++)
            {
                float ang = Mathf.PI * a / 40f;
                l.Circulo(32 + Mathf.Cos(ang) * 16f, 44 + Mathf.Sin(ang) * 18f, 5f, metal);
            }
            l.Rectangulo(10, 6, 54, 46, C(0.85f, 0.62f, 0.18f));
            l.Rectangulo(10, 38, 54, 46, C(0.95f, 0.76f, 0.3f));
            l.Circulo(32, 28, 6f, C(0.2f, 0.12f, 0.05f));
            l.Rectangulo(29, 13, 35, 26, C(0.2f, 0.12f, 0.05f));
            l.Contorno(C(0.15f, 0.08f, 0.05f), 2);
            l.Guardar("Mapa_Candado", 64f, Centro);
        }

        // Bosque (tres pinos) para el Nivel 2
        {
            var l = new Lienzo(128, 128);
            Pino(l, 34, 6, 86, 52, C(0.15f, 0.42f, 0.22f));
            Pino(l, 96, 6, 92, 54, C(0.17f, 0.45f, 0.2f));
            Pino(l, 64, 2, 120, 66, C(0.22f, 0.55f, 0.26f));
            l.Contorno(C(0.06f, 0.15f, 0.08f), 2);
            l.Ruido(0.06f, 21);
            l.Guardar("Mapa_Bosque", 100f, new Vector2(0.5f, 0f));
        }

        // Pedestal de piedra donde se para el Diablo Huma
        {
            var l = new Lienzo(128, 48);
            l.Elipse(64, 14, 56, 11, C(0.38f, 0.34f, 0.3f));
            l.Rectangulo(8, 14, 120, 30, C(0.46f, 0.41f, 0.36f));
            l.Elipse(64, 30, 56, 13, C(0.6f, 0.55f, 0.48f));
            l.Elipse(64, 32, 44, 8, C(0.68f, 0.63f, 0.55f));
            for (int i = 0; i < 9; i++)
                l.Elipse(16 + i * 12, 38 + (i % 2) * 2, 5, 3, C(0.35f, 0.62f, 0.25f));
            l.Contorno(C(0.15f, 0.12f, 0.1f), 2);
            l.Ruido(0.08f, 7);
            l.Guardar("Mapa_Pedestal", 100f, new Vector2(0.5f, 0.55f));
        }

        // El Diablo Huma del menú, como sprite único para caminar por el mapa
        {
            string ruta = CarpetaGen + "/DH_Mapa.png";
            AssetDatabase.DeleteAsset(ruta);
            if (AssetDatabase.CopyAsset("Assets/Sprites/DH.png", ruta))
            {
                var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
                imp.GetSourceTextureWidthAndHeight(out int ancho, out int alto);
                imp.textureType = TextureImporterType.Sprite;
                imp.spriteImportMode = SpriteImportMode.Single;
                imp.spritePixelsPerUnit = alto / 1.9f;          // mide 1.9 unidades de alto
                imp.mipmapEnabled = false;
                var ajustes = new TextureImporterSettings();
                imp.ReadTextureSettings(ajustes);
                ajustes.spriteAlignment = (int)SpriteAlignment.BottomCenter;
                imp.SetTextureSettings(ajustes);
                imp.SaveAndReimport();
                sprites["DH_Mapa"] = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
            }
        }
    }

    static void Pino(Lienzo l, float x, float suelo, float alto, float ancho, Color c)
    {
        l.Rectangulo(x - 4, suelo, x + 4, suelo + alto * 0.22f, C(0.4f, 0.25f, 0.12f));
        for (int k = 0; k < 3; k++)
        {
            float y0 = suelo + alto * (0.15f + k * 0.24f);
            float w = ancho * (1f - k * 0.24f);
            l.Poligono(Tono(c, 1f + k * 0.1f), V(x - w / 2f, y0), V(x + w / 2f, y0), V(x, y0 + alto * 0.42f));
        }
    }

    // =====================================================================
    // Escena: Mapa de los Andes
    // =====================================================================

    const string CarpetaMapa = "Assets/Sprites/Mapa";

    static Sprite SpriteMapa(string nombre, float ppu, Vector2 pivote, bool repetir = false)
    {
        string ruta = CarpetaMapa + "/" + nombre + ".png";
        if (!File.Exists(ruta)) return null;
        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = ppu;
        imp.alphaIsTransparency = true;
        imp.mipmapEnabled = false;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.wrapMode = repetir ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        imp.maxTextureSize = 2048;
        var ajustes = new TextureImporterSettings();
        imp.ReadTextureSettings(ajustes);
        ajustes.spriteAlignment = (int)SpriteAlignment.Custom;
        ajustes.spritePivot = pivote;
        ajustes.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(ajustes);
        imp.SaveAndReimport();
        Sprite sp = AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
        sprites[nombre] = sp;
        return sp;
    }

    // Mapa de los Andes ilustrado: la montaña del Inti (Nivel 1) y el valle del bosque (Nivel 2)
    // unidos por un sendero. El dibujo (Assets/Sprites/Mapa/Mapa_Andes.png) ocupa toda la cámara
    // y el sendero del juego sigue la misma curva que el camino de tierra del dibujo.
    static void CrearMapa()
    {
        NuevaEscenaConCamara();
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        Sprite arte = SpriteMapa("Mapa_Andes", 108f, Centro);          // 1920 x 1080 px = 17.8 x 10 unidades
        SpriteMapa("Medallon_Inti", 200f, Centro);
        SpriteMapa("Medallon_Bosque", 200f, Centro);
        SpriteMapa("Franja_Andina", 100f, Centro, true);

        var camGO = GameObject.Find("Main Camera");
        var cam = camGO.GetComponent<Camera>();
        cam.orthographicSize = 5f;
        cam.backgroundColor = new Color(0.12f, 0.08f, 0.06f);
        camGO.transform.position = new Vector3(0f, 0f, -10f);
        cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;

        // Luz y post-procesado (el mismo perfil del Nivel 1)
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

        // Fondo ilustrado
        var fondo = new GameObject("Mapa_Ilustrado");
        var srF = fondo.AddComponent<SpriteRenderer>();
        srF.sprite = arte;
        srF.sortingOrder = -50;

        GameObject condor = Instanciar("Condor", null, 1f, 3.6f);
        condor.GetComponent<SpriteRenderer>().sortingOrder = -42;
        var cd = condor.GetComponent<CondorDecorativo>();
        cd.xMin = -11f;
        cd.xMax = 11f;

        // Sendero: la misma curva del camino de tierra dibujado (de px a unidades: (px - 960) / 108, (540 - py) / 108)
        Vector2 a = V(-3.33f, 0.65f), control = V(-1.11f, -1.67f), b = V(4.35f, -1.39f);
        const int puntos = 13;
        Transform sendero = new GameObject("Sendero").transform;
        var ruta = new Transform[puntos];
        Sprite inti = AssetDatabase.LoadAllAssetsAtPath("Assets/Sprites/Reto/Moneda_Inti.png").OfType<Sprite>().FirstOrDefault();

        var mapa = new GameObject("MapaAndes").AddComponent<MapaAndes>();
        mapa.nodos = new MapaAndes.Nodo[2];

        for (int i = 0; i < puntos; i++)
        {
            float t = i / (float)(puntos - 1);
            Vector2 p = (1 - t) * (1 - t) * a + 2 * (1 - t) * t * control + t * t * b;
            if (i == 0)
                ruta[i] = NodoMapa(mapa, 0, "Nivel_1", p, sprites["Medallon_Inti"], inti, 0.85f, new Color(1f, 0.8f, 0.3f),
                                   "LAS CUMBRES DEL INTI", "Recupera los 15 Inti, devuelve el color a los Andes y vence al Gran Supay.");
            else if (i == puntos - 1)
                ruta[i] = NodoMapa(mapa, 1, "Nivel_2", p, sprites["Medallon_Bosque"], sprites["Mapa_Bosque"], 0.8f, new Color(0.6f, 1f, 0.5f),
                                   "EL BOSQUE DE UKUKU", "El oso guardián fue corrompido por el Supay. Escapa de él y libéralo con tu látigo y tu máscara.");
            else
            {
                var punto = new GameObject("Punto_" + i);
                punto.transform.SetParent(sendero, false);
                punto.transform.position = p;
                punto.transform.localScale = Vector3.one * 0.28f;
                var sr = punto.AddComponent<SpriteRenderer>();
                sr.sprite = sprites["Chispa"];
                sr.sortingOrder = 2;
                ruta[i] = punto.transform;
            }
        }
        mapa.nodos[0].indiceRuta = 0;
        mapa.nodos[1].indiceRuta = puntos - 1;
        mapa.ruta = ruta;

        // El Diablo Huma que camina por el mapa
        var marcador = new GameObject("DiabloHuma_Mapa");
        marcador.transform.position = a;
        var srM = marcador.AddComponent<SpriteRenderer>();
        srM.sprite = sprites.ContainsKey("DH_Mapa") ? sprites["DH_Mapa"] : null;
        srM.sortingOrder = 6;
        marcador.transform.localScale = Vector3.one * 0.85f;
        mapa.marcador = marcador.transform;

        // Sonidos y efectos
        mapa.musica = Audio("musica_andina");
        mapa.sonidoMover = sonidos["salto"];
        mapa.sonidoBloqueado = sonidos["danio"];
        mapa.sonidoDesbloqueo = sonidos["etapa"];
        mapa.sonidoElegir = sonidos["powerup"];
        mapa.prefabDestello = prefabs["Destello"];

        InterfazMapa(mapa);

        TransicionIris iris = PulidoVisual.CrearIris(escena);
        iris.foco = marcador.transform;

        var es = new GameObject("EventSystem");
        es.AddComponent<EventSystem>();
        es.AddComponent<InputSystemUIInputModule>();

        EditorSceneManager.SaveScene(escena, RutaMapa);
    }

    static void CapaMapa(Transform padre, string nombre, Sprite sprite, Vector3 pos, float escala, float viento, int orden)
    {
        var capa = new GameObject(nombre);
        capa.transform.SetParent(padre, false);
        capa.transform.position = pos;
        var p = capa.AddComponent<CapaParallax>();
        p.factorX = 1f;
        p.factorY = 1f;
        p.viento = viento;
        var img = new GameObject("Imagen");
        img.transform.SetParent(capa.transform, false);
        img.transform.localScale = Vector3.one * escala;
        var sr = img.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = orden;
    }

    // Nivel del mapa: pedestal donde se para el Diablo Huma y, encima, un medallón dorado con su símbolo
    static Transform NodoMapa(MapaAndes mapa, int i, string nombre, Vector2 pos, Sprite medallon, Sprite simbolo, float alto,
                              Color colorLuz, string titulo, string descripcion)
    {
        var nodo = new GameObject(nombre);
        nodo.transform.position = pos;

        var ped = new GameObject("Pedestal");
        ped.transform.SetParent(nodo.transform, false);
        var srP = ped.AddComponent<SpriteRenderer>();
        srP.sprite = sprites["Mapa_Pedestal"];
        srP.sortingOrder = 1;

        // El medallón es lo que flota y late (MapaAndes lo anima); el símbolo va dentro
        var med = new GameObject("Medallon");
        med.transform.SetParent(nodo.transform, false);
        med.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        var srMed = med.AddComponent<SpriteRenderer>();
        srMed.sprite = medallon;
        srMed.sortingOrder = 3;

        var sim = new GameObject("Simbolo");
        sim.transform.SetParent(med.transform, false);
        var srS = sim.AddComponent<SpriteRenderer>();
        srS.sprite = simbolo;
        srS.sortingOrder = 4;
        if (simbolo != null)
        {
            sim.transform.localScale = Vector3.one * (alto / simbolo.bounds.size.y);
            sim.transform.localPosition = new Vector3(0f, -simbolo.bounds.center.y * sim.transform.localScale.y, 0f);
        }

        var l = new GameObject("Luz").AddComponent<Light2D>();
        l.transform.SetParent(nodo.transform, false);
        l.transform.localPosition = new Vector3(0f, 2.2f, 0f);
        l.lightType = Light2D.LightType.Point;
        l.color = colorLuz;
        l.intensity = 0.8f;
        l.pointLightOuterRadius = 2.2f;
        l.pointLightInnerRadius = 0.5f;
        PulidoVisual.CapasDeOrden(l);
        l.gameObject.AddComponent<LuzParpadeo>().variacion = 0.15f;

        var cand = new GameObject("Candado");
        cand.transform.SetParent(nodo.transform, false);
        cand.transform.localPosition = new Vector3(0f, 2.1f, 0f);
        cand.AddComponent<SpriteRenderer>().sortingOrder = 6;
        cand.GetComponent<SpriteRenderer>().sprite = sprites["Mapa_Candado"];

        mapa.nodos[i] = new MapaAndes.Nodo
        {
            nombre = titulo,
            descripcion = descripcion,
            icono = srMed,
            candado = cand,
        };
        return nodo.transform;
    }

    // Panel de la interfaz con el mismo marco andino del menú: fondo oscuro, franjas tejidas y líneas doradas
    static RectTransform MarcoUI(Transform padre, string nombre, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam, float franja = 22f)
    {
        var rt = UI(nombre, padre, ancla, ancla, pivote, pos, tam);
        var fondo = rt.gameObject.AddComponent<Image>();
        fondo.color = new Color(0.06f, 0.03f, 0.08f, 0.88f);
        fondo.raycastTarget = false;
        FranjaUI(rt, "Franja_Arriba", true, franja);
        FranjaUI(rt, "Franja_Abajo", false, franja);
        return rt;
    }

    static void FranjaUI(RectTransform padre, string nombre, bool arriba, float alto)
    {
        float y = arriba ? 1f : 0f;
        var r = UI(nombre, padre, new Vector2(0f, y), new Vector2(1f, y), new Vector2(0.5f, y), Vector2.zero, new Vector2(0f, alto));
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = sprites["Franja_Andina"];
        img.type = Image.Type.Tiled;
        img.pixelsPerUnitMultiplier = sprites["Franja_Andina"].rect.height / alto;
        img.raycastTarget = false;

        var linea = UI(nombre + "_Oro", padre, new Vector2(0f, y), new Vector2(1f, y), new Vector2(0.5f, y),
                       new Vector2(0f, arriba ? -alto : alto), new Vector2(0f, 3f));
        var imgL = linea.gameObject.AddComponent<Image>();
        imgL.color = new Color(1f, 0.82f, 0.2f);
        imgL.raycastTarget = false;
    }

    static void InterfazMapa(MapaAndes mapa)
    {
        Color dorado = new Color(1f, 0.85f, 0.25f);
        var raiz = new GameObject("Interfaz_Mapa");
        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 10;
        var escalador = raiz.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        raiz.AddComponent<GraphicRaycaster>();
        Transform c = raiz.transform;

        Vector2 arriba = new Vector2(0.5f, 1f), arribaDer = new Vector2(1f, 1f), abajo = new Vector2(0.5f, 0f), centro = Centro;
        Vector2 arribaIzq = new Vector2(0f, 1f);

        // Título en un cartel andino
        var cartel = MarcoUI(c, "Cartel_Titulo", arriba, arriba, new Vector2(0, -18), new Vector2(760, 120));
        TextoUI(cartel, "Titulo", centro, Vector2.zero, new Vector2(740, 80), 58, dorado, TextAnchor.MiddleCenter, "MAPA DE LOS ANDES");

        // Estrellas totales (arriba a la derecha)
        ImagenUI(c, "Icono_Estrellas", arribaDer, new Vector2(-230, -50), new Vector2(70, 70), sprites["Estrella"], Color.white);
        mapa.textoTotal = TextoUI(c, "Texto_Estrellas", arribaDer, new Vector2(-40, -50), new Vector2(180, 70), 46, dorado, TextAnchor.MiddleRight, "0 / 6");

        // Ficha del nivel elegido: abajo a la izquierda, sin tapar el sendero
        var ficha = MarcoUI(c, "Ficha_Nivel", Vector2.zero, Vector2.zero, new Vector2(40, 70), new Vector2(900, 290));
        mapa.textoNombre = TextoUI(ficha, "Texto_Nombre", arribaIzq, new Vector2(30, -36), new Vector2(620, 56), 38, dorado, TextAnchor.MiddleLeft, "NIVEL 1");
        mapa.textoEstado = TextoUI(ficha, "Texto_Estado", new Vector2(1f, 1f), new Vector2(-30, -36), new Vector2(230, 56), 30, Color.white, TextAnchor.MiddleRight, "");
        mapa.textoDescripcion = TextoUI(ficha, "Texto_Descripcion", arribaIzq, new Vector2(30, -96), new Vector2(840, 90), 26, Color.white, TextAnchor.UpperLeft, "");
        mapa.estrellas = new Image[3];
        for (int i = 0; i < 3; i++)
            mapa.estrellas[i] = ImagenUI(ficha, "Estrella_" + (i + 1), Vector2.zero, new Vector2(30 + i * 70, 36), new Vector2(60, 60), sprites["Estrella_Vacia"], Color.white);
        mapa.textoTiempo = TextoUI(ficha, "Texto_Tiempo", Vector2.zero, new Vector2(250, 36), new Vector2(600, 60), 28, Color.white, TextAnchor.MiddleLeft, "");
        mapa.estrellaGanada = sprites["Estrella"];
        mapa.estrellaVacia = sprites["Estrella_Vacia"];

        // Botones para jugar con el mouse
        var botones = UI("Botones", c, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40, 70), new Vector2(320, 260));
        BotonUI(botones, "Boton_Jugar", new Vector2(0, 55), "Jugar", mapa.Jugar);
        BotonUI(botones, "Boton_Menu", new Vector2(0, -55), "Menú", mapa.Volver);

        // Aviso (bloqueado, próximamente, nuevo camino...) y ayuda de teclas
        mapa.textoAviso = TextoUI(c, "Texto_Aviso", centro, new Vector2(0, 300), new Vector2(1600, 70), 40, dorado, TextAnchor.MiddleCenter, "");
        TextoUI(c, "Texto_Ayuda", abajo, new Vector2(0, 18), new Vector2(1600, 40), 24, new Color(1f, 1f, 1f, 0.75f), TextAnchor.MiddleCenter,
                "← →  elegir nivel     ·     ENTER  jugar     ·     H  ver la historia     ·     ESC  menú");
    }

    // =====================================================================
    // Escena: Créditos
    // =====================================================================

    static void CrearCreditos()
    {
        NuevaEscenaConCamara();
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var raiz = new GameObject("Creditos_Canvas");
        var canvas = raiz.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = raiz.AddComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        Transform c = raiz.transform;

        var fondo = UI("Fondo", c, Vector2.zero, Vector2.one, Centro, Vector2.zero, Vector2.zero);
        var img = fondo.gameObject.AddComponent<RawImage>();
        img.texture = Tex("Assets/Environment/Fondo1.jpg");
        img.color = new Color(0.4f, 0.32f, 0.45f);
        img.raycastTarget = false;
        var velo = UI("Velo", c, Vector2.zero, Vector2.one, Centro, Vector2.zero, Vector2.zero);
        velo.gameObject.AddComponent<Image>().color = new Color(0.05f, 0.02f, 0.08f, 0.55f);

        // Texto que sube: empieza justo debajo de la pantalla
        var rt = UI("Texto_Creditos", c, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0.5f, 1f), Vector2.zero, new Vector2(1500, 100));
        var texto = rt.gameObject.AddComponent<Text>();
        texto.font = fuente;
        texto.fontSize = 40;
        texto.alignment = TextAnchor.UpperCenter;
        texto.color = Color.white;
        texto.supportRichText = true;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.lineSpacing = 1.15f;
        texto.raycastTarget = false;
        texto.text = TextoCreditos();
        var borde = rt.gameObject.AddComponent<Outline>();
        borde.effectColor = new Color(0f, 0f, 0f, 0.85f);
        borde.effectDistance = new Vector2(2, -2);
        rt.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TextoUI(c, "Texto_Ayuda", new Vector2(0.5f, 0f), new Vector2(0, 16), new Vector2(1400, 40), 24, new Color(1f, 1f, 1f, 0.6f),
                TextAnchor.MiddleCenter, "ESPACIO  más rápido     ·     ESC  volver al menú");

        var cr = raiz.AddComponent<Creditos>();
        cr.contenido = rt;
        cr.musica = Audio("musica_andina");

        PulidoVisual.CrearIris(escena);
        EditorSceneManager.SaveScene(escena, RutaCreditos);
    }

    // Los tres participantes del proyecto (aparecen en cada sección de los créditos)
    const string Equipo = "Mateo Cuascota\nJulian Gordon\nMiguel Zambrano";

    static string TextoCreditos()
    {
        const string oro = "<color=#FFD23F>";
        const string fin = "</color>";
        return
            "<size=96>" + oro + "DIABLO HUMA" + fin + "</size>\n" +
            "<size=52>Guardián de los Andes</size>\n\n\n\n" +
            oro + "UN JUEGO DE" + fin + "\n" +
            Equipo + "\n\n\n" +
            oro + "IDEA Y DISEÑO DEL JUEGO" + fin + "\n" +
            Equipo + "\n\n" +
            oro + "PROGRAMACIÓN" + fin + "\n" +
            Equipo + "\n\n" +
            oro + "ARTE Y PERSONAJES" + fin + "\n" +
            Equipo + "\n" +
            "Diseño del Ukuku por el equipo  ·  Escenarios, Supay y efectos dibujados por código\n\n" +
            oro + "MÚSICA Y SONIDOS" + fin + "\n" +
            Equipo + "\n" +
            "Sonidos sintetizados por código\n\n" +
            oro + "PRUEBAS Y DEPURACIÓN" + fin + "\n" +
            Equipo + "\n\n\n" +
            oro + "INSPIRACIÓN" + fin + "\n" +
            "El Diablo Huma (Aya Huma), danzante del Inti Raymi\n" +
            "de los Andes ecuatorianos, cuya máscara de dos caras\n" +
            "mira al pasado y al futuro.\n\n\n" +
            oro + "HECHO CON" + fin + "\n" +
            "Unity 6  ·  URP 2D  ·  Input System\n\n\n" +
            oro + "ASIGNATURA" + fin + "\n" +
            "Desarrollo de Videojuegos\n" +
            "Docente: Ing. Patricio Andrés León\n\n\n\n" +
            "<size=60>" + oro + "¡Gracias por jugar!" + fin + "</size>\n\n" +
            "Que el Inti nunca se apague";
    }
}
#endif

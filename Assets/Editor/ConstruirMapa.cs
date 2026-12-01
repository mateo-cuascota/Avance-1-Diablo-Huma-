#if UNITY_EDITOR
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

    static void CrearMapa()
    {
        NuevaEscenaConCamara();
        var escena = UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var camGO = GameObject.Find("Main Camera");
        var cam = camGO.GetComponent<Camera>();
        cam.orthographicSize = 5f;
        camGO.transform.position = new Vector3(0f, 0.5f, -10f);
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

        // Fondo: las mismas capas de los Andes del Nivel 1 (las nubes avanzan solas)
        Transform fondo = new GameObject("Fondo_Parallax").transform;
        CapaMapa(fondo, "Capa_Cielo", sprites["Cielo"], new Vector3(0f, 1.5f, 0f), 1.25f, 0f, -50);
        CapaMapa(fondo, "Capa_Nubes", sprites["Nubes"], new Vector3(0f, 4.2f, 0f), 1f, 0.35f, -45);
        CapaMapa(fondo, "Capa_Colinas", sprites["Colinas"], new Vector3(0f, -4.4f, 0f), 1f, 0f, -40);
        CapaMapa(fondo, "Capa_PrimerPlano", sprites["PrimerPlano"], new Vector3(0f, -5.6f, 0f), 1f, 0f, -5);

        GameObject condor = Instanciar("Condor", null, -3f, 3.4f);
        condor.GetComponent<SpriteRenderer>().sortingOrder = -42;
        var cd = condor.GetComponent<CondorDecorativo>();
        cd.xMin = -14f;
        cd.xMax = 14f;

        // Sendero curvo entre los niveles
        Vector2 a = V(-5.5f, -2f), b = V(5.5f, -1.6f), control = V(0f, 0.7f);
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
                ruta[i] = NodoMapa(mapa, 0, "Nivel_1", p, inti, 1.3f, new Color(1f, 0.8f, 0.3f),
                                   "LAS CUMBRES DEL INTI", "Recupera los 15 Inti, devuelve el color a los Andes y vence al Gran Supay.");
            else if (i == puntos - 1)
                ruta[i] = NodoMapa(mapa, 1, "Nivel_2", p, sprites["Mapa_Bosque"], 1.8f, new Color(0.6f, 1f, 0.5f),
                                   "EL BOSQUE DE UKUKU", "El oso guardián del bosque fue corrompido por el Supay. Libéralo con tu látigo y tu máscara.");
            else
            {
                var punto = new GameObject("Punto_" + i);
                punto.transform.SetParent(sendero, false);
                punto.transform.position = p;
                punto.transform.localScale = Vector3.one * 0.32f;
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

    // Nivel del mapa: pedestal donde se para el Diablo Huma, ícono flotando arriba, luz y candado
    static Transform NodoMapa(MapaAndes mapa, int i, string nombre, Vector2 pos, Sprite icono, float alto, Color colorLuz,
                              string titulo, string descripcion)
    {
        var nodo = new GameObject(nombre);
        nodo.transform.position = pos;

        var ped = new GameObject("Pedestal");
        ped.transform.SetParent(nodo.transform, false);
        var srP = ped.AddComponent<SpriteRenderer>();
        srP.sprite = sprites["Mapa_Pedestal"];
        srP.sortingOrder = 1;

        var ic = new GameObject("Icono");
        ic.transform.SetParent(nodo.transform, false);
        ic.transform.localPosition = new Vector3(0f, 2.7f, 0f);
        var srI = ic.AddComponent<SpriteRenderer>();
        srI.sprite = icono;
        srI.sortingOrder = 3;
        if (icono != null) ic.transform.localScale = Vector3.one * (alto / icono.bounds.size.y);

        var l = new GameObject("Luz").AddComponent<Light2D>();
        l.transform.SetParent(nodo.transform, false);
        l.transform.localPosition = new Vector3(0f, 2.7f, 0f);
        l.lightType = Light2D.LightType.Point;
        l.color = colorLuz;
        l.intensity = 0.9f;
        l.pointLightOuterRadius = 2.6f;
        l.pointLightInnerRadius = 0.4f;
        PulidoVisual.CapasDeOrden(l);
        l.gameObject.AddComponent<LuzParpadeo>().variacion = 0.15f;

        var cand = new GameObject("Candado");
        cand.transform.SetParent(nodo.transform, false);
        cand.transform.localPosition = new Vector3(0f, 2.5f, 0f);
        cand.AddComponent<SpriteRenderer>().sortingOrder = 5;
        cand.GetComponent<SpriteRenderer>().sprite = sprites["Mapa_Candado"];

        mapa.nodos[i] = new MapaAndes.Nodo
        {
            nombre = titulo,
            descripcion = descripcion,
            icono = srI,
            candado = cand,
        };
        return nodo.transform;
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

        TextoUI(c, "Titulo", arriba, new Vector2(0, -30), new Vector2(1200, 90), 70, dorado, TextAnchor.MiddleCenter, "MAPA DE LOS ANDES");

        // Estrellas totales (arriba a la derecha)
        ImagenUI(c, "Icono_Estrellas", arribaDer, new Vector2(-230, -40), new Vector2(70, 70), sprites["Estrella"], Color.white);
        mapa.textoTotal = TextoUI(c, "Texto_Estrellas", arribaDer, new Vector2(-40, -40), new Vector2(180, 70), 46, dorado, TextAnchor.MiddleRight, "0 / 6");

        // Panel con los datos del nivel elegido
        var panel = ImagenUI(c, "Panel_Nivel", abajo, new Vector2(-150, 70), new Vector2(1100, 260), null, new Color(0.05f, 0.02f, 0.08f, 0.8f));
        Transform tp = panel.transform;
        Vector2 arribaIzq = new Vector2(0f, 1f);
        mapa.textoNombre = TextoUI(tp, "Texto_Nombre", arribaIzq, new Vector2(30, -14), new Vector2(800, 60), 44, dorado, TextAnchor.MiddleLeft, "NIVEL 1");
        mapa.textoEstado = TextoUI(tp, "Texto_Estado", new Vector2(1f, 1f), new Vector2(-30, -14), new Vector2(300, 60), 34, Color.white, TextAnchor.MiddleRight, "");
        mapa.textoDescripcion = TextoUI(tp, "Texto_Descripcion", arribaIzq, new Vector2(30, -78), new Vector2(1040, 90), 30, Color.white, TextAnchor.UpperLeft, "");
        mapa.estrellas = new Image[3];
        for (int i = 0; i < 3; i++)
            mapa.estrellas[i] = ImagenUI(tp, "Estrella_" + (i + 1), Vector2.zero, new Vector2(30 + i * 74, 22), new Vector2(66, 66), sprites["Estrella_Vacia"], Color.white);
        mapa.textoTiempo = TextoUI(tp, "Texto_Tiempo", Vector2.zero, new Vector2(270, 22), new Vector2(500, 66), 32, Color.white, TextAnchor.MiddleLeft, "");
        mapa.estrellaGanada = sprites["Estrella"];
        mapa.estrellaVacia = sprites["Estrella_Vacia"];

        // Botones para jugar con el mouse
        var botones = UI("Botones", c, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-40, 70), new Vector2(320, 260));
        BotonUI(botones, "Boton_Jugar", new Vector2(0, 55), "Jugar", mapa.Jugar);
        BotonUI(botones, "Boton_Menu", new Vector2(0, -55), "Menú", mapa.Volver);

        // Aviso (bloqueado, próximamente, nuevo camino...) y ayuda de teclas
        mapa.textoAviso = TextoUI(c, "Texto_Aviso", centro, new Vector2(0, 330), new Vector2(1600, 70), 42, dorado, TextAnchor.MiddleCenter, "");
        TextoUI(c, "Texto_Ayuda", abajo, new Vector2(0, 18), new Vector2(1600, 40), 26, new Color(1f, 1f, 1f, 0.7f), TextAnchor.MiddleCenter,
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

    static string TextoCreditos()
    {
        const string oro = "<color=#FFD23F>";
        const string fin = "</color>";
        return
            "<size=96>" + oro + "DIABLO HUMA" + fin + "</size>\n" +
            "<size=52>Guardián de los Andes</size>\n\n\n\n" +
            oro + "UN JUEGO DE" + fin + "\n" +
            "Mateo Cuascota\n" +
            "[Nombre de tu compañero de equipo]\n\n\n" +
            oro + "IDEA Y DISEÑO DEL JUEGO" + fin + "\n" +
            "[Nombres]\n\n" +
            oro + "PROGRAMACIÓN" + fin + "\n" +
            "[Nombres]\n\n" +
            oro + "ARTE Y PERSONAJES" + fin + "\n" +
            "[Nombres]\n" +
            "Escenarios, Supay y efectos dibujados por código\n\n" +
            oro + "MÚSICA Y SONIDOS" + fin + "\n" +
            "Sonidos sintetizados por código\n\n\n" +
            oro + "INSPIRACIÓN" + fin + "\n" +
            "El Diablo Huma (Aya Huma), danzante del Inti Raymi\n" +
            "de los Andes ecuatorianos, cuya máscara de dos caras\n" +
            "mira al pasado y al futuro.\n\n\n" +
            oro + "HECHO CON" + fin + "\n" +
            "Unity 6  ·  URP 2D  ·  Input System\n\n\n" +
            oro + "ASIGNATURA" + fin + "\n" +
            "[Nombre de la materia]\n" +
            "Docente: [Nombre del docente]\n\n\n\n" +
            "<size=60>" + oro + "¡Gracias por jugar!" + fin + "</size>\n\n" +
            "Que el Inti nunca se apague";
    }
}
#endif

using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Pantalla de inicio: título, personaje, brasas doradas y botones Jugar / Opciones / Controles / Créditos / Salir.
// JUGAR lleva a la historia la primera vez y después directo al Mapa de los Andes.
// Se maneja con mouse o con teclado (↑ ↓ y ENTER).
public class MenuPrincipal : MonoBehaviour
{
    [Header("Imágenes")]
    public Texture2D fondo;
    public Texture2D diabloHuma;
    public Texture2D supay;
    public Texture2D inti;

    [Header("Audio")]
    public AudioClip musica;
    public AudioClip sonidoSeleccion;

    public string escenaHistoria = "Historia";
    public string escenaMapa = "Mapa";
    public string escenaCreditos = "Creditos";

    private readonly string[] opciones = { "JUGAR", "OPCIONES", "CONTROLES", "CRÉDITOS", "SALIR" };
    private int seleccion;
    private bool mostrandoControles;
    private bool mostrandoOpciones;
    private int filaOpcion;
    private bool confirmarBorrado;
    private string avisoOpciones = "";
    private string destino;
    private AudioSource fuenteMusica;
    private float fadeSalida = -1f;
    private Vector2 ultimoMouse;
    private float mejorTiempo = -1f;

    private AudioSource fuente;
    private GUIStyle estilo;
    private GUIStyle sombra;
    private Vector2[] brasas;
    private float[] velBrasas;

    void Awake()
    {
        Time.timeScale = 1f;
        fuente = gameObject.AddComponent<AudioSource>();
        mejorTiempo = PlayerPrefs.GetFloat(GameManager.ClaveRecord, -1f);
        if (musica != null)
        {
            fuenteMusica = gameObject.AddComponent<AudioSource>();
            fuenteMusica.clip = musica;
            fuenteMusica.loop = true;
            fuenteMusica.volume = 0.4f * Ajustes.VolumenMusica;
            fuenteMusica.Play();
        }

        brasas = new Vector2[40];
        velBrasas = new float[brasas.Length];
        for (int i = 0; i < brasas.Length; i++)
        {
            brasas[i] = new Vector2(Random.value, Random.value);
            velBrasas[i] = Random.Range(0.03f, 0.09f);
        }
    }

    void Update()
    {
        for (int i = 0; i < brasas.Length; i++)
        {
            brasas[i].y -= velBrasas[i] * Time.deltaTime;
            brasas[i].x += Mathf.Sin(Time.time + i) * 0.01f * Time.deltaTime;
            if (brasas[i].y < 0f) brasas[i] = new Vector2(Random.value, 1f);
        }

        if (fadeSalida >= 0f)
        {
            fadeSalida += Time.deltaTime * 1.5f;
            if (fadeSalida >= 1f) SceneManager.LoadScene(destino);
            return;
        }

        if (fuenteMusica != null) fuenteMusica.volume = 0.4f * Ajustes.VolumenMusica;

        Keyboard k = Keyboard.current;
        if (k == null) return;

        if (mostrandoOpciones)
        {
            TeclasOpciones(k);
            return;
        }

        if (mostrandoControles)
        {
            if (k.escapeKey.wasPressedThisFrame || k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame)
                mostrandoControles = false;
            return;
        }

        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) Mover(-1);
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) Mover(1);
        if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) Elegir(seleccion);
    }

    void Mover(int d)
    {
        seleccion = (seleccion + d + opciones.Length) % opciones.Length;
        Sonar();
    }

    void Sonar()
    {
        if (sonidoSeleccion != null) fuente.PlayOneShot(sonidoSeleccion, 0.6f * Ajustes.VolumenEfectos);
    }

    void Elegir(int i)
    {
        Sonar();
        if (i == 0) Ir(Progreso.HistoriaVista ? escenaMapa : escenaHistoria);
        else if (i == 1) { mostrandoOpciones = true; filaOpcion = 0; confirmarBorrado = false; avisoOpciones = ""; }
        else if (i == 2) mostrandoControles = true;
        else if (i == 3) Ir(escenaCreditos);
        else
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }

    void Ir(string escena)
    {
        // Sin mapa se va directo al Nivel 1; sin créditos no hace nada (nunca se queda trabado)
        escena = Progreso.EscenaSegura(escena, escena == escenaMapa ? Progreso.Escenas[0] : null);
        if (escena == null) return;
        destino = escena;
        fadeSalida = 0f;
    }

    void OnGUI()
    {
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sombra = new GUIStyle(estilo);
            sombra.normal.textColor = Color.black;
        }

        float w = Screen.width, h = Screen.height;
        float t = Time.time;

        // Fondo con paneo lento y un velo para que se lea el texto
        if (fondo != null)
        {
            float pan = (Mathf.Sin(t * 0.08f) + 1f) * 0.08f;
            GUI.DrawTextureWithTexCoords(new Rect(0, 0, w, h), fondo, new Rect(pan, 0.05f, 0.8f, 0.9f));
        }
        Rectangulo(new Rect(0, 0, w, h), new Color(0.08f, 0.02f, 0.12f, 0.45f));

        // Brasas doradas que caen
        foreach (Vector2 b in brasas)
            Rectangulo(new Rect(b.x * w, (1f - b.y) * h, 4, 4), new Color(1f, 0.75f, 0.2f, 0.8f));

        // Personajes: el Diablo Huma a la derecha y el Supay acechando arriba (nada encima del panel)
        if (diabloHuma != null)
        {
            float alto = h * 0.68f;
            float ancho = alto * diabloHuma.width / diabloHuma.height;
            GUI.DrawTexture(new Rect(w * 0.72f - ancho / 2, h * 0.26f + Mathf.Sin(t * 1.5f) * 6f, ancho, alto), diabloHuma);
        }
        if (supay != null)
        {
            float s = h * 0.15f;
            Color antes = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.85f);
            GUI.DrawTexture(new Rect(w * 0.88f - s / 2, h * 0.06f + Mathf.Sin(t * 2.2f) * 10f, s, s), supay);
            GUI.color = antes;
        }

        // ---- Panel izquierdo con marco andino: título, progreso y botones, cada cosa en su espacio ----
        float pw = Mathf.Min(w * 0.42f, h * 0.95f);
        Rect panel = new Rect(w * 0.05f, h * 0.05f, pw, h * 0.9f);
        float franja = Mathf.Max(8f, h * 0.022f);
        Marco(panel, franja);

        int tam = Mathf.Max(20, (int)Mathf.Min(h / 10f, pw / 7f));
        float y = panel.y + franja + h * 0.025f;

        if (inti != null)
        {
            float s = tam * 1.05f;
            float giro = Mathf.Abs(Mathf.Cos(t * 1.8f));
            GUI.DrawTexture(new Rect(panel.center.x - s * giro / 2, y, s * giro, s), inti);
            y += s * 0.95f;
        }
        Texto(new Rect(panel.x, y, pw, tam * 1.3f), "DIABLO HUMA", tam, new Color(1f, 0.82f, 0.2f));
        y += tam * 1.2f;
        Texto(new Rect(panel.x, y, pw, tam * 0.7f), "Guardián de los Andes", tam / 2, Color.white);
        y += tam * 0.75f;

        string progreso = "Estrellas  " + Progreso.EstrellasTotales + " / " + (Progreso.TotalNiveles * 3);
        if (mejorTiempo >= 0f) progreso += "     ·     Mejor tiempo  " + GameManager.Formato(mejorTiempo);
        Texto(new Rect(panel.x, y, pw, tam * 0.5f), progreso, Mathf.Max(13, tam / 3), new Color(1f, 0.82f, 0.2f));
        y += tam * 0.62f;
        Rectangulo(new Rect(panel.x + pw * 0.15f, y, pw * 0.7f, 2), new Color(1f, 0.82f, 0.2f, 0.5f));
        y += tam * 0.3f;

        if (mostrandoControles)
        {
            PanelControles(w, h, tam);
        }
        else if (mostrandoOpciones)
        {
            PanelOpciones(w, h);
        }
        else
        {
            // Botones repartidos en el espacio que queda dentro del panel
            float ayuda = Mathf.Max(14f, tam * 0.45f);
            float disponible = panel.yMax - franja - ayuda - h * 0.02f - y;
            float paso = disponible / opciones.Length;
            float alto = Mathf.Min(paso * 0.78f, tam * 0.9f);
            int tb = Mathf.Max(14, (int)(alto * 0.55f));
            bool mouseMovido = Event.current.type == EventType.Repaint && Event.current.mousePosition != ultimoMouse;
            if (Event.current.type == EventType.Repaint) ultimoMouse = Event.current.mousePosition;
            for (int i = 0; i < opciones.Length; i++)
            {
                Rect r = new Rect(panel.x + pw * 0.12f, y + i * paso + (paso - alto) / 2f, pw * 0.76f, alto);
                bool encima = r.Contains(Event.current.mousePosition);
                // Si el mouse se movió sobre un botón, ese pasa a estar seleccionado
                if (encima && mouseMovido && seleccion != i) { seleccion = i; Sonar(); }
                bool activo = seleccion == i;

                Rectangulo(r, activo ? new Color(0.72f, 0.12f, 0.12f, 0.95f) : new Color(1f, 1f, 1f, 0.07f));
                if (activo)
                {
                    Rectangulo(new Rect(r.x, r.yMax - 3, r.width, 3), new Color(1f, 0.82f, 0.2f));
                    Rectangulo(new Rect(r.x, r.y, 3, r.height), new Color(1f, 0.82f, 0.2f));
                }
                string txt = activo ? "►  " + opciones[i] + "  ◄" : opciones[i];
                Texto(r, txt, tb, activo ? Color.white : new Color(1f, 1f, 1f, 0.8f));

                if (Event.current.type == EventType.MouseDown && encima) Elegir(i);
            }

            Texto(new Rect(panel.x, panel.yMax - franja - ayuda - h * 0.01f, pw, ayuda),
                  "↑ ↓ elegir   ·   ENTER aceptar", Mathf.Max(12, (int)(ayuda * 0.7f)), new Color(1f, 1f, 1f, 0.55f));
        }

        // Transición a negro al empezar
        if (fadeSalida > 0f)
            Rectangulo(new Rect(0, 0, w, h), new Color(0, 0, 0, fadeSalida));
    }

    // ---------------- Opciones ----------------
    // Filas: 0 música · 1 efectos · 2 pantalla completa · 3 borrar progreso · 4 volver

    void TeclasOpciones(Keyboard k)
    {
        if (k.escapeKey.wasPressedThisFrame) { CerrarOpciones(); return; }
        if (k.upArrowKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame) { filaOpcion = (filaOpcion + 4) % 5; confirmarBorrado = false; Sonar(); }
        if (k.downArrowKey.wasPressedThisFrame || k.sKey.wasPressedThisFrame) { filaOpcion = (filaOpcion + 1) % 5; confirmarBorrado = false; Sonar(); }

        int dir = 0;
        if (k.leftArrowKey.wasPressedThisFrame || k.aKey.wasPressedThisFrame) dir = -1;
        if (k.rightArrowKey.wasPressedThisFrame || k.dKey.wasPressedThisFrame) dir = 1;
        if (dir != 0)
        {
            if (filaOpcion == 0) Ajustes.VolumenMusica += dir * 0.1f;
            else if (filaOpcion == 1) Ajustes.VolumenEfectos += dir * 0.1f;
            else if (filaOpcion == 2) Ajustes.PantallaCompleta = !Ajustes.PantallaCompleta;
            Sonar();
        }

        if (k.enterKey.wasPressedThisFrame || k.spaceKey.wasPressedThisFrame) ActivarOpcion(filaOpcion);
    }

    void ActivarOpcion(int fila)
    {
        filaOpcion = fila;
        if (fila == 2) Ajustes.PantallaCompleta = !Ajustes.PantallaCompleta;
        else if (fila == 3)
        {
            if (!confirmarBorrado) { confirmarBorrado = true; avisoOpciones = ""; }
            else
            {
                Progreso.Borrar();
                mejorTiempo = -1f;
                confirmarBorrado = false;
                avisoOpciones = "Progreso borrado";
            }
        }
        else if (fila == 4) { CerrarOpciones(); return; }
        Sonar();
    }

    void CerrarOpciones()
    {
        Ajustes.Guardar();
        mostrandoOpciones = false;
        Sonar();
    }

    void PanelOpciones(float w, float h)
    {
        Color dorado = new Color(1f, 0.82f, 0.2f);
        int tt = Mathf.Max(14, (int)(h / 30f));
        float fila = tt * 2.4f;

        Rectangulo(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.6f));
        float pw = Mathf.Min(w * 0.85f, tt * 34f);
        float ph = tt * 4f + fila * 5f + tt * 3f;
        Rect panel = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        Marco(panel, Mathf.Max(8f, h * 0.022f));
        Texto(new Rect(panel.x, panel.y + tt * 0.8f, pw, tt * 1.8f), "OPCIONES", tt + 8, dorado);

        Event e = Event.current;
        bool clic = e.type == EventType.MouseDown || e.type == EventType.MouseDrag;
        float margen = tt * 1.4f;
        float y = panel.y + tt * 3.4f;
        string[] nombres = { "Música", "Efectos", "Pantalla completa", "Borrar progreso", "Volver" };

        for (int i = 0; i < 5; i++)
        {
            Rect r = new Rect(panel.x + margen, y, pw - margen * 2, fila - tt * 0.4f);
            bool activo = filaOpcion == i;
            Rectangulo(r, activo ? new Color(0.62f, 0.12f, 0.12f, 0.9f) : new Color(1f, 1f, 1f, 0.06f));
            Rect etiqueta = new Rect(r.x + tt, r.y, r.width * 0.45f, r.height);

            if (i <= 1)
            {
                // Barra de volumen: se ajusta con ← → o haciendo clic / arrastrando sobre ella
                TextoIzquierda(etiqueta, nombres[i], tt, Color.white);
                float valor = i == 0 ? Ajustes.VolumenMusica : Ajustes.VolumenEfectos;
                Rect barra = new Rect(r.x + r.width * 0.45f, r.y + r.height * 0.35f, r.width * 0.4f, r.height * 0.3f);
                Rectangulo(barra, new Color(0f, 0f, 0f, 0.6f));
                Rectangulo(new Rect(barra.x, barra.y, barra.width * valor, barra.height), dorado);
                Texto(new Rect(barra.xMax, r.y, r.width * 0.13f, r.height), Mathf.RoundToInt(valor * 100f) + "%", tt - 2, Color.white);
                Rect zona = new Rect(barra.x - 6, r.y, barra.width + 12, r.height);
                if (clic && zona.Contains(e.mousePosition))
                {
                    filaOpcion = i;
                    float v = Mathf.Clamp01((e.mousePosition.x - barra.x) / barra.width);
                    if (i == 0) Ajustes.VolumenMusica = v; else Ajustes.VolumenEfectos = v;
                    e.Use();
                }
            }
            else if (i == 2)
            {
                TextoIzquierda(etiqueta, nombres[i], tt, Color.white);
                Texto(new Rect(r.x + r.width * 0.45f, r.y, r.width * 0.5f, r.height),
                      Ajustes.PantallaCompleta ? "◄  SÍ  ►" : "◄  NO  ►", tt, dorado);
            }
            else
            {
                string txt = nombres[i];
                if (i == 3 && confirmarBorrado) txt = "¿Seguro? Pulsa otra vez para borrar";
                Texto(r, txt, tt, i == 3 ? new Color(1f, 0.55f, 0.5f) : Color.white);
            }

            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                if (i >= 2) ActivarOpcion(i);
                else filaOpcion = i;
                e.Use();
            }
            y += fila;
        }

        string pie = avisoOpciones != "" ? avisoOpciones : "↑ ↓ elegir   ·   ← → cambiar   ·   ESC volver";
        Texto(new Rect(panel.x, panel.yMax - tt * 2.2f, pw, tt * 1.5f), pie, tt - 3,
              avisoOpciones != "" ? dorado : new Color(1f, 1f, 1f, 0.55f));
    }

    // ---------------- Estilo andino ----------------

    // Panel oscuro con líneas doradas y una franja tejida arriba y abajo
    void Marco(Rect r, float franja)
    {
        Rectangulo(r, new Color(0.06f, 0.03f, 0.08f, 0.86f));
        FranjaAndina(new Rect(r.x, r.y, r.width, franja));
        FranjaAndina(new Rect(r.x, r.yMax - franja, r.width, franja));
        Rectangulo(new Rect(r.x, r.y + franja, r.width, 2), new Color(1f, 0.82f, 0.2f));
        Rectangulo(new Rect(r.x, r.yMax - franja - 2, r.width, 2), new Color(1f, 0.82f, 0.2f));
    }

    // Franja como un tejido andino: rombos escalonados en rojo, dorado y verde
    static void FranjaAndina(Rect r)
    {
        Rectangulo(r, new Color(0.45f, 0.06f, 0.08f));
        float c = r.height;
        Color[] colores = { new Color(1f, 0.78f, 0.2f), new Color(0.2f, 0.55f, 0.3f), new Color(1f, 0.78f, 0.2f), new Color(0.95f, 0.45f, 0.15f) };
        int n = Mathf.CeilToInt(r.width / c);
        for (int i = 0; i < n; i++)
        {
            float x = r.x + i * c;
            float ancho = Mathf.Min(c, r.xMax - x);
            Color col = colores[i % colores.Length];
            // rombo escalonado: un cuadrado al centro y medio paso arriba y abajo
            Rectangulo(new Rect(x + c * 0.3f, r.y + c * 0.15f, Mathf.Min(c * 0.4f, ancho), c * 0.7f), col);
            Rectangulo(new Rect(x + c * 0.15f, r.y + c * 0.35f, Mathf.Min(c * 0.7f, ancho), c * 0.3f), col);
            Rectangulo(new Rect(x + c * 0.42f, r.y + c * 0.42f, Mathf.Min(c * 0.16f, ancho), c * 0.16f), new Color(0.12f, 0.03f, 0.04f));
        }
    }

    // Panel de controles: tabla con la tecla en un recuadro a la izquierda y la acción a la derecha
    void PanelControles(float w, float h, int tam)
    {
        Color dorado = new Color(1f, 0.82f, 0.2f);
        int tt = Mathf.Max(14, (int)(h / 32f));
        float fila = tt * 2f;

        string[,] teclas =
        {
            { "A / D   ← →", "Moverse" },
            { "ESPACIO", "Saltar  ·  mantén = más alto" },
            { "X", "Latigazo sagrado" },
            { "C", "Girar la máscara (Inti / Killa)" },
            { "ESC", "Pausa" }
        };
        int n = teclas.GetLength(0);

        // Oscurece todo el menú y centra el panel
        Rectangulo(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.6f));
        float pw = Mathf.Min(w * 0.85f, tt * 36f);
        float ph = tt * 3f + n * fila + tt * 6.4f + tt * 2.2f;
        Rect panel = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        Marco(panel, Mathf.Max(8f, h * 0.022f));

        float y = panel.y + tt * 0.8f;
        Texto(new Rect(panel.x, y, panel.width, tt * 1.8f), "CONTROLES", tt + 8, dorado);
        y += tt * 2.4f;

        // Filas de teclas
        float margen = tt * 1.2f;
        float anchoTecla = pw * 0.3f;
        for (int i = 0; i < n; i++)
        {
            Rect tecla = new Rect(panel.x + margen, y + tt * 0.2f, anchoTecla, fila - tt * 0.4f);
            Rectangulo(tecla, new Color(0.62f, 0.12f, 0.12f, 0.95f));
            Texto(tecla, teclas[i, 0], tt, Color.white);
            TextoIzquierda(new Rect(tecla.xMax + tt, y, pw - anchoTecla - margen * 2 - tt, fila), teclas[i, 1], tt, Color.white);
            y += fila;
        }

        // Separador y explicación de la máscara
        y += tt * 0.4f;
        Rectangulo(new Rect(panel.x + margen, y, pw - margen * 2, 2), new Color(1f, 1f, 1f, 0.25f));
        y += tt * 0.6f;
        Texto(new Rect(panel.x, y, pw, tt * 1.6f), "Cara KILLA: látigo de fuego, más salto y velocidad", tt, new Color(1f, 0.6f, 0.25f));
        y += tt * 1.7f;
        Texto(new Rect(panel.x, y, pw, tt * 1.6f), "Salta sobre un Supay para vencerlo", tt, Color.white);
        y += tt * 1.7f;
        Texto(new Rect(panel.x, y, pw, tt * 1.6f), "Recoge los Inti y vence al Gran Supay", tt, dorado);

        Texto(new Rect(panel.x, panel.yMax - tt * 2f, pw, tt * 1.5f), "ESC o ENTER para volver", tt - 3, new Color(1f, 1f, 1f, 0.55f));

        if (Event.current.type == EventType.MouseDown) mostrandoControles = false;
    }

    void TextoIzquierda(Rect r, string s, int tam, Color c)
    {
        TextAnchor antes = estilo.alignment;
        estilo.alignment = sombra.alignment = TextAnchor.MiddleLeft;
        Texto(r, s, tam, c);
        estilo.alignment = sombra.alignment = antes;
    }

    void Texto(Rect r, string s, int tam, Color c)
    {
        estilo.fontSize = sombra.fontSize = tam;
        estilo.normal.textColor = c;
        float d = Mathf.Max(2, tam / 14);
        GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), s, sombra);
        GUI.Label(r, s, estilo);
    }

    static void Rectangulo(Rect r, Color c)
    {
        Color antes = GUI.color;
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = antes;
    }
}

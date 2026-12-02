using UnityEngine;

// Panel de opciones con el marco andino. Lo usan el menú principal y la pausa (misma apariencia y controles).
//   Música y efectos (barras), pantalla completa, dificultad Normal/Fácil y, solo en el menú, borrar el progreso.
//   Teclado, mouse o gamepad: ↑ ↓ elegir · ← → cambiar · ENTER/A aceptar · ESC/B volver.
public class PanelAjustes
{
    private readonly bool conBorrar;
    private readonly string nota;               // aviso fijo al pie (en la pausa: la dificultad se aplica al reiniciar)
    private readonly System.Action sonar;
    private int fila;
    private bool confirmarBorrado;
    private string aviso = "";
    private GUIStyle estilo, sombra;

    public PanelAjustes(bool conBorrar, string nota, System.Action sonar)
    {
        this.conBorrar = conBorrar;
        this.nota = nota;
        this.sonar = sonar;
    }

    string[] Filas => conBorrar
        ? new[] { "Música", "Efectos", "Pantalla completa", "Dificultad", "Borrar progreso", "Volver" }
        : new[] { "Música", "Efectos", "Pantalla completa", "Dificultad", "Volver" };

    public void Abrir()
    {
        fila = 0;
        confirmarBorrado = false;
        aviso = "";
    }

    void Sonar() { sonar?.Invoke(); }

    // Devuelve true cuando el panel se debe cerrar
    public bool Teclas()
    {
        int n = Filas.Length;
        if (Controles.Atras) { Ajustes.Guardar(); Sonar(); return true; }
        if (Controles.ArribaPulsado) { fila = (fila + n - 1) % n; confirmarBorrado = false; Sonar(); }
        if (Controles.AbajoPulsado) { fila = (fila + 1) % n; confirmarBorrado = false; Sonar(); }

        int dir = Controles.IzquierdaPulsado ? -1 : Controles.DerechaPulsado ? 1 : 0;
        if (dir != 0 && fila <= 3)
        {
            if (fila == 0) Ajustes.VolumenMusica += dir * 0.1f;
            else if (fila == 1) Ajustes.VolumenEfectos += dir * 0.1f;
            else if (fila == 2) Ajustes.PantallaCompleta = !Ajustes.PantallaCompleta;
            else Ajustes.ModoFacil = !Ajustes.ModoFacil;
            Sonar();
        }
        return Controles.Aceptar && Activar(fila);
    }

    bool Activar(int f)
    {
        fila = f;
        string nombre = Filas[f];
        if (nombre == "Pantalla completa") Ajustes.PantallaCompleta = !Ajustes.PantallaCompleta;
        else if (nombre == "Dificultad") Ajustes.ModoFacil = !Ajustes.ModoFacil;
        else if (nombre == "Borrar progreso")
        {
            if (!confirmarBorrado) { confirmarBorrado = true; aviso = ""; }
            else
            {
                Progreso.Borrar();
                confirmarBorrado = false;
                aviso = "Progreso borrado";
            }
        }
        else if (nombre == "Volver") { Ajustes.Guardar(); Sonar(); return true; }
        Sonar();
        return false;
    }

    // Dibuja el panel centrado. Devuelve true si se pulsó "Volver" con el mouse.
    public bool Dibujar(float w, float h)
    {
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            sombra = new GUIStyle(estilo);
            sombra.normal.textColor = Color.black;
        }
        Color dorado = EstiloAndino.Dorado;
        string[] filas = Filas;
        int tt = Mathf.Max(14, (int)(h / 30f));
        float alto = tt * 2.3f;

        EstiloAndino.Rectangulo(new Rect(0, 0, w, h), new Color(0f, 0f, 0f, 0.6f));
        float pw = Mathf.Min(w * 0.85f, tt * 34f);
        float ph = tt * 4f + alto * filas.Length + tt * 3f;
        Rect panel = new Rect((w - pw) / 2f, (h - ph) / 2f, pw, ph);
        EstiloAndino.Marco(panel, Mathf.Max(8f, h * 0.022f), 0.95f);
        Texto(new Rect(panel.x, panel.y + tt * 0.9f, pw, tt * 1.8f), "OPCIONES", tt + 8, dorado, TextAnchor.MiddleCenter);

        Event e = Event.current;
        bool clic = e.type == EventType.MouseDown || e.type == EventType.MouseDrag;
        bool cerrar = false;
        float margen = tt * 1.4f;
        float y = panel.y + tt * 3.4f;

        for (int i = 0; i < filas.Length; i++)
        {
            Rect r = new Rect(panel.x + margen, y, pw - margen * 2, alto - tt * 0.4f);
            EstiloAndino.Rectangulo(r, fila == i ? new Color(0.62f, 0.12f, 0.12f, 0.9f) : new Color(1f, 1f, 1f, 0.06f));
            Rect etiqueta = new Rect(r.x + tt, r.y, r.width * 0.45f, r.height);
            string nombre = filas[i];

            if (i <= 1)
            {
                // Barra de volumen: ← → o clic / arrastrar
                Texto(etiqueta, nombre, tt, Color.white, TextAnchor.MiddleLeft);
                float valor = i == 0 ? Ajustes.VolumenMusica : Ajustes.VolumenEfectos;
                Rect barra = new Rect(r.x + r.width * 0.45f, r.y + r.height * 0.35f, r.width * 0.4f, r.height * 0.3f);
                EstiloAndino.Rectangulo(barra, new Color(0f, 0f, 0f, 0.6f));
                EstiloAndino.Rectangulo(new Rect(barra.x, barra.y, barra.width * valor, barra.height), dorado);
                Texto(new Rect(barra.xMax, r.y, r.width * 0.13f, r.height), Mathf.RoundToInt(valor * 100f) + "%", tt - 2, Color.white, TextAnchor.MiddleCenter);
                Rect zona = new Rect(barra.x - 6, r.y, barra.width + 12, r.height);
                if (clic && zona.Contains(e.mousePosition))
                {
                    fila = i;
                    float v = Mathf.Clamp01((e.mousePosition.x - barra.x) / barra.width);
                    if (i == 0) Ajustes.VolumenMusica = v; else Ajustes.VolumenEfectos = v;
                    e.Use();
                }
            }
            else if (i == 2 || i == 3)
            {
                Texto(etiqueta, nombre, tt, Color.white, TextAnchor.MiddleLeft);
                string valor = i == 2 ? (Ajustes.PantallaCompleta ? "SÍ" : "NO") : (Ajustes.ModoFacil ? "FÁCIL" : "NORMAL");
                Texto(new Rect(r.x + r.width * 0.45f, r.y, r.width * 0.5f, r.height), "◄  " + valor + "  ►", tt, dorado, TextAnchor.MiddleCenter);
            }
            else
            {
                string txt = nombre;
                if (nombre == "Borrar progreso" && confirmarBorrado) txt = "¿Seguro? Pulsa otra vez para borrar";
                Texto(r, txt, tt, nombre == "Borrar progreso" ? new Color(1f, 0.55f, 0.5f) : Color.white, TextAnchor.MiddleCenter);
            }

            if (e.type == EventType.MouseDown && r.Contains(e.mousePosition))
            {
                if (i >= 2) cerrar = Activar(i);
                else fila = i;
                e.Use();
            }
            y += alto;
        }

        string pie = aviso != "" ? aviso
                   : fila == 3 ? (Ajustes.ModoFacil ? "Fácil: todas las vidas, más tiempo de protección y jefes más débiles" + nota
                                                    : "Normal: el desafío pensado para el juego" + nota)
                   : "↑ ↓ elegir   ·   ← → cambiar   ·   ESC volver";
        Texto(new Rect(panel.x, panel.yMax - tt * 2.4f, pw, tt * 1.6f), pie, tt - 4,
              aviso != "" || fila == 3 ? dorado : new Color(1f, 1f, 1f, 0.55f), TextAnchor.MiddleCenter);
        return cerrar;
    }

    void Texto(Rect r, string s, int tam, Color c, TextAnchor alineacion)
    {
        estilo.fontSize = sombra.fontSize = tam;
        estilo.alignment = sombra.alignment = alineacion;
        estilo.normal.textColor = c;
        float d = Mathf.Max(2, tam / 14);
        GUI.Label(new Rect(r.x + d, r.y + d, r.width, r.height), s, sombra);
        GUI.Label(r, s, estilo);
    }
}

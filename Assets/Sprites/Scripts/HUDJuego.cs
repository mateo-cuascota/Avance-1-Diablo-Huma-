using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// HUD del juego hecho con Canvas: cada elemento es un objeto de la jerarquía (HUD_Canvas)
// que se puede mover, cambiar de tamaño o de color en el editor. Este script solo actualiza los valores.
public class HUDJuego : MonoBehaviour
{
    [Header("Contadores")]
    public Image[] iconosVida;
    public Text textoInti;
    public Text textoSupay;
    public Text textoTiempo;
    public Text textoDobleSalto;

    [Header("Máscara")]
    public Image iconoCara;
    public Text textoCara;
    public Sprite spriteSol;
    public Sprite spriteLuna;

    [Header("Mensajes")]
    public Text textoMensaje;
    public CanvasGroup cartelNivel;

    [Header("Jefe")]
    public GameObject panelJefe;
    public RectTransform rellenoJefe;
    public Image imagenRellenoJefe;
    public Text nombreJefe;

    [Header("Pausa y final")]
    public GameObject panelFinal;
    public Text tituloFinal;
    public Text fraseFinal;
    public Text datoFinal;
    public GameObject botonContinuar;
    public GameObject botonOpciones;
    public Image fondoFinal;

    [Header("Puntaje")]
    public Text textoPuntaje;

    [Header("Barra del recorrido")]
    public RectTransform rellenoRecorrido;
    public RectTransform marcaRecorrido;
    public float xInicioRecorrido;
    public float xFinRecorrido = 64.5f;

    [Header("Entrada del jefe")]
    public Text textoNombreJefe;

    [Header("Estrellas de la victoria")]
    public GameObject panelEstrellas;
    public Image[] estrellas;
    public Sprite estrellaGanada;
    public Sprite estrellaVacia;
    public AudioClip sonidoEstrella;
    public Text textoRecord;

    private float puntajeMostrado;
    private Text textoBotonMenu;
    private bool estrellasMostradas;

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        // Vidas: una máscara por vida
        for (int i = 0; i < iconosVida.Length; i++)
        {
            bool tiene = i < gm.Vidas;
            iconosVida[i].enabled = i < gm.vidasMaximas;
            iconosVida[i].color = tiene ? Color.white : new Color(0f, 0f, 0f, 0.35f);
        }

        textoInti.text = gm.MonedasRecogidas + " / " + gm.TotalMonedas;
        textoSupay.text = gm.EnemigosDerrotados.ToString();
        textoTiempo.text = GameManager.Formato(gm.TiempoJuego);

        bool doble = gm.Jugador != null && gm.Jugador.TieneDobleSalto;
        textoDobleSalto.enabled = doble;
        if (doble) textoDobleSalto.text = "Doble salto  " + Mathf.CeilToInt(gm.Jugador.TiempoDobleSalto) + " s";

        // Cara actual de la máscara
        bool inti = MascaraDual.Actual == Cara.Inti;
        iconoCara.sprite = inti ? spriteSol : spriteLuna;
        textoCara.text = inti ? "INTI" : "KILLA";
        textoCara.color = inti ? new Color(1f, 0.85f, 0.25f) : new Color(0.65f, 0.75f, 1f);

        textoMensaje.text = gm.Mensaje;

        // El puntaje sube contando en vez de saltar de golpe
        puntajeMostrado = Mathf.MoveTowards(puntajeMostrado, gm.Puntaje, 2500f * Time.unscaledDeltaTime);
        if (textoPuntaje != null) textoPuntaje.text = Mathf.RoundToInt(puntajeMostrado).ToString();

        // Barra del recorrido: el Diablo Huma avanza hacia el Gran Supay
        if (gm.Jugador != null && rellenoRecorrido != null && marcaRecorrido != null)
        {
            float avance = Mathf.InverseLerp(xInicioRecorrido, xFinRecorrido, gm.Jugador.transform.position.x);
            rellenoRecorrido.anchorMax = new Vector2(avance, 1f);
            marcaRecorrido.anchorMin = marcaRecorrido.anchorMax = new Vector2(avance, 0.5f);
        }

        // Cartel con el nombre del nivel que se desvanece
        if (cartelNivel != null)
        {
            cartelNivel.alpha = Mathf.Clamp01(3f - gm.TiempoJuego);
            cartelNivel.gameObject.SetActive(cartelNivel.alpha > 0f);
        }

        // Barra del jefe
        IJefe jefe = gm.Jefe;
        bool mostrarJefe = jefe != null && jefe.Activo && !jefe.Muerto && !gm.Ganado;
        panelJefe.SetActive(mostrarJefe);
        if (mostrarJefe)
        {
            rellenoJefe.anchorMax = new Vector2(jefe.VidaNormalizada, 1f);
            imagenRellenoJefe.color = jefe.EnFase2 ? new Color(1f, 0.25f, 0.1f) : new Color(0.65f, 0.2f, 0.9f);
            nombreJefe.text = jefe.Nombre + (jefe.EnFase2 ? "  ·  ¡FURIOSO!" : "");
        }

        // Pausa, victoria o derrota
        bool final = gm.Pausado || gm.Ganado || gm.Perdido;
        // Con las opciones de la pausa abiertas se oculta la tarjeta (para que un clic no active sus botones)
        bool opciones = OpcionesPausa.Instance != null && OpcionesPausa.Instance.Abierta;
        panelFinal.SetActive(final && !opciones);
        if (!final || opciones) return;

        botonContinuar.SetActive(gm.Pausado || gm.Perdido);     // en Game Over: continuar desde la bandera
        if (botonOpciones != null) botonOpciones.SetActive(gm.Pausado);
        CentrarBotones();

        // Al ganar el fondo es más claro para que se vea el confeti
        // (con comprobaciones: un HUD de una versión anterior nunca debe impedir que salga esta pantalla)
        if (fondoFinal != null) fondoFinal.color = new Color(0f, 0f, 0f, gm.Ganado ? 0.4f : 0.65f);
        if (panelEstrellas != null) panelEstrellas.SetActive(gm.Ganado);
        if (textoRecord != null) textoRecord.gameObject.SetActive(gm.Ganado);
        if (gm.Ganado && !estrellasMostradas && estrellas != null && estrellas.Length == 3)
        {
            estrellasMostradas = true;
            StartCoroutine(AnimarEstrellas(gm));
        }
        // En el último nivel, al ganar, el botón "Mapa" pasa a ser "Ver el final" (epílogo y créditos)
        if (textoBotonMenu == null)
        {
            Transform b = panelFinal.transform.Find("Boton_Menu/Texto");
            if (b != null) textoBotonMenu = b.GetComponent<Text>();
        }
        if (textoBotonMenu != null) textoBotonMenu.text = gm.Ganado && gm.UltimoNivel ? "Ver el final" : "Mapa";

        if (gm.Ganado)
        {
            tituloFinal.text = gm.UltimoNivel ? "¡JUEGO COMPLETADO!" : "¡NIVEL COMPLETADO!";
            tituloFinal.color = new Color(1f, 0.85f, 0.2f);
            fraseFinal.text = gm.UltimoNivel ? "El Inti brilla y el Ukuku vuelve a cuidar el bosque" : "El Diablo Huma protegió los Andes";
            datoFinal.text = "Tiempo " + GameManager.Formato(gm.TiempoJuego) + "   ·   Puntaje " + gm.Puntaje +
                             "   ·   Inti " + gm.MonedasRecogidas + "/" + gm.TotalMonedas +
                             "   ·   Supay vencidos: " + gm.EnemigosDerrotados +
                             (gm.JefeVencido ? (gm.Jefe is JefeUkuku ? "   ·   Ukuku liberado ✔" : "   ·   Gran Supay ✔") : "");
            if (textoRecord != null) textoRecord.text = gm.MejorTiempo < 0f ? ""
                : (gm.NuevoRecord ? "¡NUEVO RÉCORD!  " : "Mejor tiempo  ") + GameManager.Formato(gm.MejorTiempo);
        }
        else if (gm.Perdido)
        {
            tituloFinal.text = "GAME OVER";
            tituloFinal.color = new Color(1f, 0.35f, 0.35f);
            fraseFinal.text = "Los Inti quedaron sin guardián";
            datoFinal.text = "Inti recuperados: " + gm.MonedasRecogidas + " / " + gm.TotalMonedas +
                             "   ·   ENTER o Continuar: vuelves a la última bandera";
        }
        else
        {
            tituloFinal.text = "PAUSA";
            tituloFinal.color = Color.white;
            fraseFinal.text = "El sol espera a su guardián";
            datoFinal.text = "ESC continuar   ·   O opciones   ·   R reiniciar   ·   M mapa";
        }
    }

    // +100 / +500 que sube desde donde ocurrió la acción y se desvanece
    public void MostrarPuntos(int puntos, Vector3 mundo)
    {
        if (Camera.main != null)
            StartCoroutine(NumeroFlotante("+" + puntos, Camera.main.WorldToScreenPoint(mundo)));
    }

    IEnumerator NumeroFlotante(string contenido, Vector3 inicio)
    {
        var go = new GameObject("Puntos", typeof(RectTransform));
        var rt = (RectTransform)go.transform;
        rt.SetParent(transform, false);
        rt.sizeDelta = new Vector2(400f, 90f);
        var texto = go.AddComponent<Text>();
        texto.font = textoInti.font;
        texto.fontSize = 52;
        texto.fontStyle = FontStyle.Bold;
        texto.alignment = TextAnchor.MiddleCenter;
        texto.raycastTarget = false;
        texto.text = contenido;
        var borde = go.AddComponent<Outline>();
        borde.effectColor = new Color(0f, 0f, 0f, 0.85f);
        borde.effectDistance = new Vector2(2f, -2f);

        const float duracion = 0.9f;
        float subida = 130f * transform.lossyScale.y;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float p = t / duracion;
            rt.position = inicio + Vector3.up * subida * Mathf.Sqrt(p);
            rt.localScale = Vector3.one * Mathf.Lerp(1.3f, 1f, p * 3f);
            texto.color = new Color(1f, 0.85f, 0.25f, 1f - p * p);
            yield return null;
        }
        Destroy(go);
    }

    // Nombre grande del jefe en su entrada
    public void MostrarNombreJefe(string nombre, float duracion)
    {
        if (textoNombreJefe != null) StartCoroutine(NombreJefe(nombre, duracion));
    }

    IEnumerator NombreJefe(string nombre, float duracion)
    {
        textoNombreJefe.text = nombre;
        textoNombreJefe.gameObject.SetActive(true);
        RectTransform rt = textoNombreJefe.rectTransform;
        Color color = textoNombreJefe.color;

        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            color.a = Mathf.Min(Mathf.Clamp01(t / 0.25f), Mathf.Clamp01((duracion - t) / 0.4f));
            textoNombreJefe.color = color;
            rt.localScale = Vector3.one * Mathf.Lerp(1.8f, 1f, Mathf.Clamp01(t / 0.25f));
            yield return null;
        }
        textoNombreJefe.gameObject.SetActive(false);
    }

    // Las estrellas aparecen una por una: todos los Inti, las vidas (sin continuar) y el tiempo
    IEnumerator AnimarEstrellas(GameManager gm)
    {
        bool[] ganadas = { gm.EstrellaInti, gm.EstrellaVidas, gm.EstrellaTiempo };
        foreach (Image e in estrellas) e.transform.localScale = Vector3.zero;

        for (int i = 0; i < estrellas.Length; i++)
        {
            yield return new WaitForSecondsRealtime(0.35f);
            estrellas[i].sprite = ganadas[i] ? estrellaGanada : estrellaVacia;
            if (ganadas[i]) gm.ReproducirSonido(sonidoEstrella);

            const float duracion = 0.25f;
            for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
            {
                float p = t / duracion;
                estrellas[i].transform.localScale = Vector3.one * (p < 0.7f ? Mathf.Lerp(0f, 1.3f, p / 0.7f) : Mathf.Lerp(1.3f, 1f, (p - 0.7f) / 0.3f));
                yield return null;
            }
            estrellas[i].transform.localScale = Vector3.one;
        }
    }

    // Reparte los botones visibles alrededor del centro (2 en victoria/derrota, 3 en pausa)
    void CentrarBotones()
    {
        const float separacion = 360f;
        var visibles = new System.Collections.Generic.List<RectTransform>();
        foreach (Transform hijo in panelFinal.transform)
            if (hijo.name.StartsWith("Boton_") && hijo.gameObject.activeSelf)
                visibles.Add((RectTransform)hijo);
        visibles.Sort((a, b) => a.GetSiblingIndex().CompareTo(b.GetSiblingIndex()));

        float inicio = -separacion * (visibles.Count - 1) / 2f;
        for (int i = 0; i < visibles.Count; i++)
        {
            Vector2 p = visibles[i].anchoredPosition;
            p.x = inicio + i * separacion;
            visibles[i].anchoredPosition = p;
        }
    }
}

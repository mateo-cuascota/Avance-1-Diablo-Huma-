using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// El Amanecer del Inti: el mundo empieza gris y sin sol. Cada Inti hace subir el sol por el cielo
// (es la barra de progreso del nivel) y cada 3 Inti el mundo recupera color y da una recompensa:
//   3  El cielo despierta
//   6  Vuelve el color de las montañas y las nubes, +1 vida
//   9  Las terrazas reverdecen, látigo más largo
//   12 Vuelven las flores y los cóndores, se abre la arena del Gran Supay
//   15 Amanecer total, golpe extra contra el jefe
public class AmanecerInti : MonoBehaviour
{
    public static AmanecerInti Instance { get; private set; }

    public int intiPorEtapa = 3;
    public int intiParaArena = 12;

    [Header("Sol (barra de progreso en el cielo)")]
    public SpriteRenderer sol;
    public Color colorSolApagado = new Color(0.25f, 0.25f, 0.32f);
    public float tamanoSolInicial = 2.4f;
    public float tamanoSolFinal = 3.6f;

    [Header("Efectos")]
    public Sprite spriteOnda;
    public GameObject prefabDestello;
    public AudioClip sonidoEtapa;

    [Header("Recompensas")]
    public GameObject puertaArena;
    public GameObject[] condores;
    public Transform puntoRegreso;      // si llega a la puerta sin suficientes Inti, el cóndor lo regresa aquí

    [Header("Capas que recuperan el color (nombres de los objetos del fondo)")]
    public string capaCielo = "Capa_Cielo";
    public string capaNubes = "Capa_Nubes";
    public string capaColinas = "Capa_Colinas";
    public string capaPrimerPlano = "Capa_PrimerPlano";

    [Header("Mensajes de cada etapa (vacío = los del Nivel 1)")]
    public string[] mensajesEtapa = new string[0];

    public int Etapa { get; private set; }
    public int DanoExtraJefe => Etapa >= 5 ? 1 : 0;

    private class GrupoGris
    {
        public string capa;
        public SpriteRenderer[] renders;
        public float alfa = 1f;
    }

    private GrupoGris cielo, nubes, colinas, pasto, primerPlano;
    private GrupoGris[] grupos;
    private bool listo;
    private float progresoSol;
    private float objetivoSol;
    private float finParpadeo;
    private float finTemblor;
    private float pulso;
    private float proximoAviso;
    private Camera cam;
    private MovimientoJugador jugador;

    void Awake()
    {
        Instance = this;
    }

    void Start()
    {
        cam = Camera.main;
        jugador = FindAnyObjectByType<MovimientoJugador>();
        foreach (GameObject c in condores)
            if (c != null) c.SetActive(false);
    }

    // Se hace en el primer Update porque las copias del fondo se crean en los Start de CapaParallax
    void Preparar()
    {
        listo = true;
        cielo = Grupo(capaCielo);
        nubes = Grupo(capaNubes);
        colinas = Grupo(capaColinas);
        primerPlano = Grupo(capaPrimerPlano);

        var listaPasto = new List<SpriteRenderer>();
        foreach (SpriteRenderer sr in FindObjectsByType<SpriteRenderer>())
            if (sr.name == "Pasto_Gris") listaPasto.Add(sr);
        pasto = new GrupoGris { capa = "Pasto", renders = listaPasto.ToArray() };

        grupos = new[] { cielo, nubes, colinas, pasto, primerPlano };
        if (GameManager.Instance != null) GameManager.Instance.ProgresoMusica(0f);
    }

    GrupoGris Grupo(string capa)
    {
        var lista = new List<SpriteRenderer>();
        GameObject go = GameObject.Find(capa);
        if (go != null)
            foreach (SpriteRenderer sr in go.GetComponentsInChildren<SpriteRenderer>())
                if (sr.name == "Gris") lista.Add(sr);
        return new GrupoGris { capa = capa, renders = lista.ToArray() };
    }

    void Update()
    {
        if (!listo) Preparar();

        // Cada capa pasa de gris a color según la etapa alcanzada
        float paso = 0.8f * Time.unscaledDeltaTime;
        cielo.alfa = Mathf.MoveTowards(cielo.alfa, Etapa >= 2 ? 0f : (Etapa == 1 ? 0.45f : 1f), paso);
        nubes.alfa = Mathf.MoveTowards(nubes.alfa, Etapa >= 2 ? 0f : 1f, paso);
        colinas.alfa = Mathf.MoveTowards(colinas.alfa, Etapa >= 3 ? 0f : 1f, paso);
        pasto.alfa = Mathf.MoveTowards(pasto.alfa, Etapa >= 3 ? 0f : 1f, paso);
        primerPlano.alfa = Mathf.MoveTowards(primerPlano.alfa, Etapa >= 4 ? 0f : 1f, paso);

        // Al recibir un golpe el color parpadea, pero no se pierde lo recuperado
        float parpadeo = Time.unscaledTime < finParpadeo ? (finParpadeo - Time.unscaledTime) / 0.35f * 0.6f : 0f;
        foreach (GrupoGris g in grupos)
        {
            float a = Mathf.Max(g.alfa, parpadeo);
            foreach (SpriteRenderer sr in g.renders)
            {
                if (sr == null) continue;
                Color c = sr.color;      // solo cambia el alfa: el color lo maneja la noche de la máscara
                c.a = a;
                sr.color = c;
            }
        }

        RevisarPuerta();
    }

    void LateUpdate()
    {
        if (sol == null || cam == null) return;

        progresoSol = Mathf.MoveTowards(progresoSol, objetivoSol, 0.5f * Time.unscaledDeltaTime);
        pulso = Mathf.MoveTowards(pulso, 0f, 1.5f * Time.unscaledDeltaTime);

        float t = progresoSol;
        Vector3 pos = cam.transform.position;
        pos.x += Mathf.Lerp(-7f, 4f, t);
        pos.y += Mathf.Lerp(0.3f, 3.2f, Mathf.Sin(t * Mathf.PI / 2f));
        pos.z = 0f;
        if (Time.unscaledTime < finTemblor) pos += (Vector3)(Random.insideUnitCircle * 0.18f);
        sol.transform.position = pos;

        float tamano = Mathf.Lerp(tamanoSolInicial, tamanoSolFinal, t) * (1f + pulso * 0.35f);
        sol.transform.localScale = Vector3.one * (tamano / sol.sprite.bounds.size.y);

        Color color = Color.Lerp(colorSolApagado, Color.white, t);
        if (MascaraDual.Actual == Cara.Killa) color = new Color(color.r * 0.7f, color.g * 0.7f, color.b * 0.85f);
        sol.color = color;
    }

    // --- Lo llama el GameManager ---

    public void IntiRecogido(int recogidos, int total, Vector3 posicion)
    {
        objetivoSol = total > 0 ? Mathf.Clamp01(recogidos / (float)total) : 1f;
        StartCoroutine(OndaDeLuz(posicion));
        Destello.Crear(prefabDestello, posicion, new Color(1f, 0.85f, 0.25f), 14);

        GameManager gm = GameManager.Instance;
        if (gm != null) gm.ProgresoMusica(objetivoSol);

        int nueva = recogidos >= total ? 5 : Mathf.Min(4, recogidos / intiPorEtapa);
        while (Etapa < nueva)
        {
            Etapa++;
            AplicarEtapa(Etapa);
        }
    }

    public void JugadorGolpeado()
    {
        finParpadeo = Time.unscaledTime + 0.35f;
        finTemblor = Time.unscaledTime + 0.3f;
    }

    void AplicarEtapa(int etapa)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        pulso = 1f;
        gm.ReproducirSonido(sonidoEtapa);
        gm.Impacto(0f, 0.12f);

        // Mensaje propio del nivel (por ejemplo, el bosque que reverdece en el Nivel 2)
        bool propio = mensajesEtapa != null && etapa - 1 < mensajesEtapa.Length && !string.IsNullOrEmpty(mensajesEtapa[etapa - 1]);

        switch (etapa)
        {
            case 1:
                gm.MostrarMensaje(propio ? mensajesEtapa[0] : "¡El cielo despierta!", 3f);
                break;
            case 2:
                gm.GanarVida();
                gm.MostrarMensaje(propio ? mensajesEtapa[1] : "Vuelve el color a las montañas  ·  +1 vida", 3f);
                break;
            case 3:
                if (jugador != null) jugador.AlargarLatigo();
                gm.MostrarMensaje(propio ? mensajesEtapa[2] : "Las terrazas reverdecen  ·  Látigo más largo", 3f);
                break;
            case 4:
                foreach (GameObject c in condores)
                    if (c != null) c.SetActive(true);
                AbrirPuerta();
                gm.MostrarMensaje(propio ? mensajesEtapa[3] : "Vuelven los cóndores  ·  ¡Se abrió el camino al Gran Supay!", 3.5f);
                break;
            default:
                gm.MostrarMensaje(propio ? mensajesEtapa[4] : "¡AMANECER!  El sol llegó a lo más alto  ·  Golpe extra contra el jefe", 4f);
                break;
        }
    }

    public void AbrirPuerta()
    {
        if (puertaArena == null || !puertaArena.activeSelf) return;
        Destello.Crear(prefabDestello, puertaArena.transform.position + Vector3.down * 3f, new Color(1f, 0.85f, 0.25f), 24);
        puertaArena.SetActive(false);
    }

    // Si llega a la puerta sin suficientes Inti, el cóndor lo lleva al inicio para que no quede atrapado
    void RevisarPuerta()
    {
        if (puertaArena == null || !puertaArena.activeSelf || jugador == null) return;
        if (jugador.transform.position.x < puertaArena.transform.position.x - 1.7f || Time.unscaledTime < proximoAviso) return;

        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        proximoAviso = Time.unscaledTime + 1f;
        int faltan = intiParaArena - gm.MonedasRecogidas;
        gm.MostrarMensaje("Te faltan " + faltan + " Inti para abrir el camino. ¡El cóndor te lleva a buscarlos!", 4f);
        LlevarAlInicio();
    }

    // El cóndor regresa al jugador al inicio para buscar los Inti que le faltan (sin cambiar sus puntos de control)
    public void LlevarAlInicio()
    {
        if (jugador == null || puntoRegreso == null) return;
        Destello.Crear(prefabDestello, jugador.transform.position, new Color(1f, 0.85f, 0.25f), 16);
        jugador.transform.position = puntoRegreso.position;
        jugador.Detener();
    }

    // Círculo de luz que se expande desde el Inti recogido
    IEnumerator OndaDeLuz(Vector3 posicion)
    {
        if (spriteOnda == null) yield break;

        var go = new GameObject("OndaLuz");
        go.transform.position = posicion;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = spriteOnda;
        sr.sortingOrder = 15;

        const float duracion = 0.6f;
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)
        {
            float p = t / duracion;
            go.transform.localScale = Vector3.one * Mathf.Lerp(1f, 16f, p);
            sr.color = new Color(1f, 0.9f, 0.5f, 0.45f * (1f - p));
            yield return null;
        }
        Destroy(go);
    }
}

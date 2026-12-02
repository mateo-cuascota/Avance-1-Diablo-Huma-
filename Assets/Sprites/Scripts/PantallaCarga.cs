using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

// Pantalla de carga entre escenas: marco andino, el Inti girando y un dato cultural o un consejo al azar.
// Carga la escena en segundo plano (LoadSceneAsync) y se queda al menos unos segundos para que se pueda leer.
// Uso: PantallaCarga.Cargar("Nivel 2");
public class PantallaCarga : MonoBehaviour
{
    public const float TiempoMinimo = 2f;

    static PantallaCarga instancia;

    // Datos culturales del mundo del juego y consejos de las mecánicas
    static readonly string[] consejos =
    {
        "El Inti Raymi es la Fiesta del Sol que los pueblos andinos celebran en el solsticio de junio.",
        "El Aya Huma (Diablo Huma) lleva una máscara de dos caras: una mira al día y la otra a la noche.",
        "El oso de anteojos es el único oso de Sudamérica y vive en los bosques andinos del Ecuador.",
        "En las fiestas andinas, el Ukuku (el oso) es un personaje guardián que cuida a su comunidad.",
        "El cóndor andino es un símbolo del Ecuador y aparece en su escudo.",
        "Las terrazas andinas permitían sembrar en las laderas de las montañas sin que la lluvia se llevara la tierra.",
        "El choclo es el maíz tierno, base de la comida andina. En el juego te devuelve una vida.",
        "Consejo: en la cara KILLA tu látigo es de fuego. Quema lianas y cuerdas.",
        "Consejo: suelta X a tiempo, las ramas secas se rompen.",
        "Consejo: si un jefe está furioso, primero atúrdelo; luego atácalo.",
        "Consejo: junta los 15 Inti, no pierdas vidas y sé rápido para ganar las 3 estrellas.",
        "Consejo: en la persecución no te detengas. El Ukuku rompe los puentes a su paso.",
    };

    private string consejo;
    private float alfa = 1f;
    private Texture2D inti;
    private GUIStyle estilo;

    public static bool Cargando => instancia != null;

    public static void Cargar(string escena)
    {
        if (instancia != null) return;      // ya está cargando
        var go = new GameObject("PantallaCarga");
        DontDestroyOnLoad(go);
        instancia = go.AddComponent<PantallaCarga>();
        instancia.StartCoroutine(instancia.Proceso(escena));
    }

    IEnumerator Proceso(string escena)
    {
        consejo = consejos[Random.Range(0, consejos.Length)];
        inti = Resources.Load<Texture2D>("UI/Inti");
        float inicio = Time.unscaledTime;
        Time.timeScale = 1f;

        AsyncOperation op = SceneManager.LoadSceneAsync(escena);
        op.allowSceneActivation = false;
        while (op.progress < 0.9f || Time.unscaledTime - inicio < TiempoMinimo) yield return null;
        op.allowSceneActivation = true;
        while (!op.isDone) yield return null;

        // Se desvanece sobre la nueva escena
        for (float t = 0f; t < 0.4f; t += Time.unscaledDeltaTime)
        {
            alfa = 1f - t / 0.4f;
            yield return null;
        }
        instancia = null;
        Destroy(gameObject);
    }

    void OnGUI()
    {
        GUI.depth = -1000;      // por encima de todo
        float w = Screen.width, h = Screen.height;
        Color antes = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alfa);

        EstiloAndino.Rectangulo(new Rect(0, 0, w, h), new Color(0.04f, 0.02f, 0.05f, 1f));
        float franja = Mathf.Max(10f, h * 0.025f);
        EstiloAndino.Franja(new Rect(0, 0, w, franja));
        EstiloAndino.Franja(new Rect(0, h - franja, w, franja));

        if (estilo == null)
            estilo = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, wordWrap = true, fontStyle = FontStyle.Bold };

        // El Inti gira en el centro
        float s = h * 0.18f;
        if (inti != null)
        {
            float giro = Mathf.Abs(Mathf.Cos(Time.unscaledTime * 2f));
            GUI.DrawTexture(new Rect(w / 2f - s * giro / 2f, h * 0.22f, s * giro, s), inti);
        }

        // Dato o consejo en un panel con marco andino
        Rect panel = new Rect(w * 0.12f, h * 0.5f, w * 0.76f, h * 0.24f);
        EstiloAndino.Marco(panel, Mathf.Max(8f, h * 0.018f), 0.9f);
        estilo.fontSize = Mathf.Max(14, (int)(h / 30f));
        estilo.normal.textColor = new Color(1f, 1f, 1f, alfa);
        GUI.Label(new Rect(panel.x + panel.width * 0.05f, panel.y, panel.width * 0.9f, panel.height), consejo, estilo);

        // "Cargando..." con puntos que avanzan
        int puntos = 1 + (int)(Time.unscaledTime * 2.5f) % 3;
        estilo.fontSize = Mathf.Max(13, (int)(h / 36f));
        estilo.normal.textColor = new Color(EstiloAndino.Dorado.r, EstiloAndino.Dorado.g, EstiloAndino.Dorado.b, alfa);
        GUI.Label(new Rect(0, h * 0.8f, w, h * 0.06f), "Cargando" + new string('.', puntos), estilo);

        GUI.color = antes;
    }
}

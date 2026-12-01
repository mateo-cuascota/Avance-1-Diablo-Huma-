using System;
using System.Collections;
using UnityEngine;

// Transición "iris": un círculo que se abre desde el Diablo Huma al empezar el nivel
// y se cierra sobre él al reiniciar o volver al menú.
// Es un Canvas de la escena (Transicion_Iris) con una imagen agujereada y cuatro bordes negros.
public class TransicionIris : MonoBehaviour
{
    public static TransicionIris Instance { get; private set; }

    public RectTransform circulo;       // imagen negra con el agujero redondo; los bordes son sus hijos
    public float duracion = 0.65f;
    public bool abrirAlEmpezar = true;
    public Transform foco;              // opcional: centro del círculo (si no, el Diablo Huma del nivel)

    public bool Cerrando { get; private set; }

    void Awake()
    {
        Instance = this;
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    void Start()
    {
        if (circulo == null) return;
        if (abrirAlEmpezar) StartCoroutine(Animar(0f, 1f, null));
        else circulo.gameObject.SetActive(false);
    }

    // Cierra el iris y, al terminar, ejecuta la acción (normalmente cargar otra escena)
    public void Cerrar(Action alTerminar)
    {
        if (Cerrando) return;
        if (circulo == null) { alTerminar?.Invoke(); return; }
        Cerrando = true;
        StopAllCoroutines();
        StartCoroutine(Animar(1f, 0f, alTerminar));
    }

    IEnumerator Animar(float desde, float hasta, Action alTerminar)
    {
        circulo.gameObject.SetActive(true);
        for (float t = 0f; t < duracion; t += Time.unscaledDeltaTime)   // funciona aunque el juego esté en pausa
        {
            float p = t / duracion;
            Fijar(Mathf.Lerp(desde, hasta, p * p * (3f - 2f * p)));
            yield return null;
        }
        Fijar(hasta);
        if (hasta >= 1f) circulo.gameObject.SetActive(false);
        alTerminar?.Invoke();
    }

    // abierto: 0 = pantalla negra, 1 = todo visible
    void Fijar(float abierto)
    {
        Vector2 centro = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        GameManager gm = GameManager.Instance;
        Camera cam = Camera.main;
        if (foco != null && cam != null)
            centro = cam.WorldToScreenPoint(foco.position);
        else if (gm != null && gm.Jugador != null && cam != null)
            centro = cam.WorldToScreenPoint(gm.Jugador.transform.position + Vector3.up);

        // Radio necesario para destapar hasta la esquina más lejana
        float rx = Mathf.Max(centro.x, Screen.width - centro.x);
        float ry = Mathf.Max(centro.y, Screen.height - centro.y);
        float radio = Mathf.Sqrt(rx * rx + ry * ry) * 1.1f;

        circulo.position = centro;
        float escala = Mathf.Max(circulo.lossyScale.x, 0.0001f);
        circulo.sizeDelta = Vector2.one * (2f * radio * abierto / escala);
    }
}

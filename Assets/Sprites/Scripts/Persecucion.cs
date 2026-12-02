using System.Collections;
using System.Collections.Generic;
using UnityEngine;

// Persecución del Ukuku (Nivel 2, Fase 6).
// Al pasar xInicio: cinemática (el oso llega corriendo, ruge, aparece su nombre) y empieza a perseguir.
//   · Ritmo "elástico": si el jugador se aleja, el oso acelera; si está muy cerca, afloja un poco.
//     Así la persecución siempre se siente al límite, pero es justa.
//   · Derriba árboles delante del jugador, golpea el suelo para que caigan rocas,
//     rompe los puentes de madera y las ramas por las que pasa.
//   · Si alcanza al jugador lo golpea y lo empuja hacia adelante; luego tropieza un momento.
//   · Si el jugador cae y reaparece en un punto de control, la persecución se reinicia detrás de él.
// Al pasar xFin el oso se detiene, ruge y la persecución termina.
public class Persecucion : MonoBehaviour
{
    [Header("Recorrido")]
    public OsoUkuku oso;
    public float xInicio = 114f;
    public float xFin = 198f;
    public float ySuelo = -2.5f;
    public Vector2[] pozos;                     // (desde, hasta): el oso los cruza de un salto

    [Header("Ritmo")]
    public float distanciaIdeal = 6.5f;
    public float velocidadNormal = 6.2f;
    public float velocidadLenta = 4.6f;
    public float velocidadAlcance = 8.6f;

    [Header("Obstáculos")]
    public GameObject prefabArbol;
    public GameObject prefabRoca;
    public float cadaCuantoArbol = 4.5f;
    public float cadaCuantoGolpe = 7f;
    public TroncoCaedizo[] puentes;
    public PuntoGancho[] ramas;

    [Header("Presentación")]
    public string nombre = "UKUKU · GUARDIÁN CORROMPIDO";

    public bool Activa => fase == Fase.Persiguiendo;

    private enum Fase { Esperando, Entrada, Persiguiendo, Terminada }
    private Fase fase = Fase.Esperando;
    private MovimientoJugador jugador;
    private CamaraSeguir camara;
    private float adelantoOriginal;
    private float xAnterior;
    private float velocidad;
    private float tropiezoHasta;
    private float proximoArbol;
    private float proximoGolpe;
    private float invulnerableHasta;
    private bool golpeando;
    private readonly List<ArbolQueCae> arboles = new List<ArbolQueCae>();

    void Start()
    {
        if (Ajustes.ModoFacil)      // modo fácil: el oso corre un poco menos y hay menos obstáculos
        {
            velocidadNormal *= 0.88f;
            velocidadAlcance *= 0.9f;
            cadaCuantoArbol *= 1.3f;
            cadaCuantoGolpe *= 1.3f;
        }
        jugador = FindAnyObjectByType<MovimientoJugador>();
        camara = FindAnyObjectByType<CamaraSeguir>();
        if (camara != null) adelantoOriginal = camara.adelanto;
        if (oso != null) oso.gameObject.SetActive(false);
        if (jugador != null) xAnterior = jugador.transform.position.x;
    }

    void Update()
    {
        if (jugador == null || oso == null) return;
        GameManager gm = GameManager.Instance;
        float x = jugador.transform.position.x;

        // Reapareció en un punto de control (salto grande hacia atrás): se reinicia la persecución
        if ((fase == Fase.Persiguiendo || fase == Fase.Entrada) && x < xAnterior - 4f) Reiniciar(x);
        xAnterior = x;

        if (gm != null && !gm.Jugando) return;

        if (fase == Fase.Esperando && x > xInicio) StartCoroutine(Entrada());
        else if (fase == Fase.Persiguiendo)
        {
            MoverOso();
            Obstaculos();
            RevisarAlcance();
            if (x > xFin) Terminar();
        }
    }

    // --- Cinemática de entrada ---

    IEnumerator Entrada()
    {
        fase = Fase.Entrada;
        GameManager gm = GameManager.Instance;
        float x = jugador.transform.position.x;
        jugador.BloquearControl(2.4f);
        jugador.Detener();

        oso.gameObject.SetActive(true);
        oso.transform.position = new Vector3(x - 15f, ySuelo, 0f);
        oso.Correr();
        if (camara != null) camara.Enfocar(new Vector2(x - 4f, 0.8f), 4.3f);
        if (gm != null && gm.hud != null) gm.hud.MostrarNombreJefe(nombre, 2.2f);

        // Llega corriendo y se planta detrás del Diablo Huma
        Vector3 desde = oso.transform.position, hasta = new Vector3(x - 8f, ySuelo, 0f);
        for (float t = 0f; t < 0.8f; t += Time.unscaledDeltaTime)
        {
            oso.transform.position = Vector3.Lerp(desde, hasta, t / 0.8f);
            yield return null;
        }
        oso.transform.position = hasta;
        oso.Rugir();
        yield return new WaitForSecondsRealtime(1.3f);

        if (camara != null) { camara.SoltarEnfoque(); camara.adelanto = 0.5f; }
        if (gm != null)
        {
            gm.MusicaPersecucion(true);
            gm.MostrarMensaje("¡CORRE! El Ukuku te persigue", 2.5f);
        }
        oso.Correr();
        velocidad = velocidadNormal;
        proximoArbol = Time.time + 2f;
        proximoGolpe = Time.time + 4.5f;
        fase = Fase.Persiguiendo;
    }

    // --- Persecución ---

    void MoverOso()
    {
        float distancia = jugador.transform.position.x - oso.transform.position.x;

        float objetivo = velocidadNormal;
        if (distancia > distanciaIdeal + 3f) objetivo = velocidadAlcance;        // se quedó atrás: acelera
        else if (distancia < distanciaIdeal - 2f) objetivo = velocidadLenta;     // muy cerca: afloja
        if (distancia < 0f || golpeando) objetivo = 0f;
        if (Time.time < tropiezoHasta) objetivo = 1.5f;
        velocidad = Mathf.MoveTowards(velocidad, objetivo, 8f * Time.deltaTime);

        float nx = Mathf.Min(oso.transform.position.x + velocidad * Time.deltaTime, xFin + 2f);
        oso.transform.position = new Vector3(nx, ySuelo + SaltoEnPozo(nx), 0f);
    }

    // Altura del salto del oso al cruzar un pozo (una parábola de borde a borde)
    float SaltoEnPozo(float x)
    {
        foreach (Vector2 p in pozos)
        {
            float a = p.x - 1.5f, b = p.y + 1.5f;
            if (x <= a || x >= b) continue;
            float t = (x - a) / (b - a);
            float alto = 1.5f + (b - a) * 0.15f;
            return 4f * alto * t * (1f - t);
        }
        return 0f;
    }

    bool SobrePozo(float x)
    {
        foreach (Vector2 p in pozos) if (x > p.x - 1f && x < p.y + 1f) return true;
        return false;
    }

    void Obstaculos()
    {
        float x = jugador.transform.position.x;
        float xOso = oso.transform.position.x;

        // Árboles que caen delante del jugador (nunca sobre un pozo ni pasada la meta)
        if (Time.time >= proximoArbol && prefabArbol != null)
        {
            float xa = x + Random.Range(8.5f, 10f);
            if (!SobrePozo(xa) && !SobrePozo(xa - 6f) && xa < xFin - 2f)
            {
                var a = Instantiate(prefabArbol, new Vector3(xa, ySuelo, 0f), Quaternion.identity).GetComponent<ArbolQueCae>();
                if (a != null) arboles.Add(a);
            }
            proximoArbol = Time.time + cadaCuantoArbol * Random.Range(0.85f, 1.2f);
        }

        // Golpe al suelo: caen rocas delante del jugador
        if (Time.time >= proximoGolpe && !golpeando && !SobrePozo(xOso))
        {
            StartCoroutine(GolpeAlSuelo());
            proximoGolpe = Time.time + cadaCuantoGolpe * Random.Range(0.85f, 1.2f);
        }

        // El oso aplasta los árboles caídos, derriba los puentes y rompe las ramas al pasar
        for (int i = arboles.Count - 1; i >= 0; i--)
        {
            if (arboles[i] == null) { arboles.RemoveAt(i); continue; }
            if (xOso > arboles[i].transform.position.x - 6.5f && arboles[i].EnElSuelo)
            {
                arboles[i].Aplastar();
                arboles.RemoveAt(i);
            }
        }
        foreach (TroncoCaedizo p in puentes)
            if (p != null && xOso > p.transform.position.x - 2.5f) p.Derribar();
        foreach (PuntoGancho r in ramas)
            if (r != null && r.Disponible && Mathf.Abs(xOso - r.transform.position.x) < 1.5f) r.Quebrar();
    }

    IEnumerator GolpeAlSuelo()
    {
        golpeando = true;
        oso.GolpearSuelo();
        yield return new WaitForSeconds(0.5f);       // momento del impacto en la animación

        if (prefabRoca != null && Camera.main != null)
        {
            float x = jugador.transform.position.x;
            float y = Camera.main.transform.position.y + Camera.main.orthographicSize + 0.5f;
            for (int i = 0; i < 3; i++)
                Reciclador.Obtener(prefabRoca, new Vector3(x + 2.5f + i * 2.6f + Random.Range(-0.5f, 0.5f), y, 0f), Quaternion.identity);
        }
        yield return new WaitForSeconds(0.45f);
        golpeando = false;
        if (fase == Fase.Persiguiendo) oso.Correr();
    }

    // Si el oso alcanza al Diablo Huma: golpe, empujón hacia adelante y el oso tropieza
    void RevisarAlcance()
    {
        Vector2 d = jugador.transform.position - oso.transform.position;
        if (Mathf.Abs(d.x) > 1.5f || d.y > 4.5f || Time.time < invulnerableHasta) return;

        invulnerableHasta = Time.time + 2f;
        tropiezoHasta = Time.time + 1.4f;
        if (GameManager.Instance != null) GameManager.Instance.JugadorGolpeado(oso.transform.position);
    }

    void Terminar()
    {
        fase = Fase.Terminada;
        StartCoroutine(Salir());
        if (camara != null) camara.adelanto = adelantoOriginal;
        if (GameManager.Instance != null)
        {
            GameManager.Instance.MusicaPersecucion(false);
            GameManager.Instance.MostrarMensaje("¡Escapaste! Pero el Ukuku sigue corrompido...", 3.5f);
        }
    }

    // Ruge y se adelanta de un salto hacia el claro del bosque, donde espera para el combate final
    IEnumerator Salir()
    {
        oso.Rugir();
        yield return new WaitForSeconds(1.3f);
        oso.Correr();
        Vector3 desde = oso.transform.position;
        float hastaX = jugador.transform.position.x + 22f;
        for (float t = 0f; t < 1.4f; t += Time.deltaTime)
        {
            float p = t / 1.4f;
            oso.transform.position = new Vector3(Mathf.Lerp(desde.x, hastaX, p), ySuelo + Mathf.Sin(p * Mathf.PI) * 5.5f, 0f);
            yield return null;
        }
        oso.gameObject.SetActive(false);
    }

    // Reaparición en un punto de control
    void Reiniciar(float x)
    {
        StopAllCoroutines();
        golpeando = false;
        foreach (ArbolQueCae a in arboles) if (a != null) Destroy(a.gameObject);
        arboles.Clear();
        if (camara != null) camara.SoltarEnfoque();

        if (x < xInicio)
        {
            // Volvió antes de la zona de persecución: el oso espera otra vez
            fase = Fase.Esperando;
            oso.gameObject.SetActive(false);
            if (camara != null) camara.adelanto = adelantoOriginal;
            if (GameManager.Instance != null) GameManager.Instance.MusicaPersecucion(false);
            return;
        }

        // Dentro de la persecución: el oso vuelve a aparecer detrás, con un respiro para el jugador
        oso.gameObject.SetActive(true);
        oso.transform.position = new Vector3(x - 11f, ySuelo, 0f);
        oso.Correr();
        tropiezoHasta = Time.time + 1.2f;
        velocidad = 0f;
        proximoArbol = Time.time + 2.5f;
        proximoGolpe = Time.time + 5f;
        fase = Fase.Persiguiendo;
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.4f, 0.2f);
        Gizmos.DrawLine(new Vector3(xInicio, -3f, 0f), new Vector3(xInicio, 6f, 0f));
        Gizmos.color = new Color(0.3f, 1f, 0.4f);
        Gizmos.DrawLine(new Vector3(xFin, -3f, 0f), new Vector3(xFin, 6f, 0f));
    }
}

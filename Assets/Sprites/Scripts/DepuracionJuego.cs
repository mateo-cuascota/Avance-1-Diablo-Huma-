using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

// Herramientas de prueba y depuración (para probar rápido y mostrar en la presentación):
//   F1  muestra/oculta el panel de datos (FPS, posición, velocidad, suelo, cara, vidas, Inti)
//   F2  teletransporta al siguiente punto de control
//   F3  restaura las vidas
//   F4  abre la puerta del sol y teletransporta a la entrada de la arena del jefe
//   F6  suma 3 Inti para probar las etapas del amanecer
//   F7  prueba de rendimiento: mide 10 segundos y muestra FPS promedio, mínimo y el peor cuadro (Fase 8)
public class DepuracionJuego : MonoBehaviour
{
    public bool mostrarPanel;
    public float xArenaJefe = 62.5f;

    private MovimientoJugador jugador;
    private Rigidbody2D rbJugador;
    private PuntoControl[] puntos;
    private int indicePunto = -1;
    private float fps;

    // Rendimiento (Fase 8)
    private readonly float[] cuadros = new float[300];     // últimos 300 tiempos de cuadro
    private int indiceCuadro;
    private bool midiendo;
    private float finMedicion, sumaMedicion, peorMedicion;
    private int cuadrosMedicion;
    private string resultadoMedicion = "";

    void Start()
    {
        jugador = FindAnyObjectByType<MovimientoJugador>();
        if (jugador != null) rbJugador = jugador.GetComponent<Rigidbody2D>();
        puntos = FindObjectsByType<PuntoControl>()
                 .OrderBy(p => p.transform.position.x).ToArray();
    }

    void Update()
    {
        fps = Mathf.Lerp(fps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.1f);
        cuadros[indiceCuadro] = Time.unscaledDeltaTime;
        indiceCuadro = (indiceCuadro + 1) % cuadros.Length;
        if (midiendo) Medir();

        Keyboard k = Keyboard.current;
        if (k == null || jugador == null) return;

        // Usar los atajos de prueba invalida el récord de esta partida
        if (GameManager.Instance != null && (k.f2Key.wasPressedThisFrame || k.f3Key.wasPressedThisFrame ||
                                             k.f4Key.wasPressedThisFrame || k.f6Key.wasPressedThisFrame))
            GameManager.Instance.partidaDePrueba = true;

        if (k.f1Key.wasPressedThisFrame) mostrarPanel = !mostrarPanel;
        if (k.f7Key.wasPressedThisFrame && !midiendo) EmpezarMedicion();
        if (k.f3Key.wasPressedThisFrame && GameManager.Instance != null) GameManager.Instance.RestaurarVidas();

        if (k.f2Key.wasPressedThisFrame && puntos.Length > 0)
        {
            indicePunto = (indicePunto + 1) % puntos.Length;
            Teletransportar(puntos[indicePunto].transform.position + Vector3.up * 1.8f, "punto de control " + (indicePunto + 1));
        }

        if (k.f4Key.wasPressedThisFrame)
        {
            if (AmanecerInti.Instance != null) AmanecerInti.Instance.AbrirPuerta();
            Teletransportar(new Vector3(xArenaJefe, -0.8f, 0f), "arena del jefe");
        }

        // F6 suma 3 Inti para probar las etapas del amanecer sin recorrer el nivel
        if (k.f6Key.wasPressedThisFrame && GameManager.Instance != null)
            for (int i = 0; i < 3; i++)
                GameManager.Instance.RecogerMoneda(jugador.transform.position);
    }

    // --- Prueba de rendimiento (F7) ---

    void EmpezarMedicion()
    {
        midiendo = true;
        mostrarPanel = true;
        finMedicion = Time.unscaledTime + 10f;
        sumaMedicion = 0f;
        peorMedicion = 0f;
        cuadrosMedicion = 0;
        resultadoMedicion = "Midiendo 10 s... juega normalmente";
    }

    void Medir()
    {
        float dt = Time.unscaledDeltaTime;
        sumaMedicion += dt;
        peorMedicion = Mathf.Max(peorMedicion, dt);
        cuadrosMedicion++;
        if (Time.unscaledTime < finMedicion) return;

        midiendo = false;
        float promedio = cuadrosMedicion / Mathf.Max(sumaMedicion, 0.0001f);
        resultadoMedicion = "Prueba 10 s: " + Mathf.RoundToInt(promedio) + " FPS promedio · " +
                            Mathf.RoundToInt(1f / Mathf.Max(peorMedicion, 0.0001f)) + " FPS en el peor cuadro (" +
                            (peorMedicion * 1000f).ToString("F0") + " ms)";
        Debug.Log("[Rendimiento] " + resultadoMedicion + " · " + Application.platform + " · " + SystemInfo.graphicsDeviceName);
        if (GameManager.Instance != null) GameManager.Instance.MostrarMensaje(resultadoMedicion, 6f);
    }

    // FPS mínimo y tiempo de cuadro promedio de los últimos 300 cuadros
    void Estadisticas(out float fpsMinimo, out float msPromedio)
    {
        float peor = 0f, suma = 0f;
        foreach (float c in cuadros) { peor = Mathf.Max(peor, c); suma += c; }
        fpsMinimo = peor > 0f ? 1f / peor : 0f;
        msPromedio = suma / cuadros.Length * 1000f;
    }

    void Teletransportar(Vector3 destino, string nombre)
    {
        jugador.transform.position = destino;
        rbJugador.linearVelocity = Vector2.zero;
        if (GameManager.Instance != null) GameManager.Instance.MostrarMensaje("[Prueba] Teletransporte a " + nombre);
    }

    void OnGUI()
    {
        if (!mostrarPanel || jugador == null) return;

        GameManager gm = GameManager.Instance;
        Estadisticas(out float fpsMinimo, out float msPromedio);
        string texto =
            "DEPURACIÓN (F1)\n" +
            "FPS: " + Mathf.RoundToInt(fps) + "   (mín. " + Mathf.RoundToInt(fpsMinimo) + ")   " + msPromedio.ToString("F1") + " ms/cuadro\n" +
            "Memoria: " + (System.GC.GetTotalMemory(false) / (1024f * 1024f)).ToString("F1") + " MB\n" +
            "Reciclador: " + Reciclador.Activos + " activos · " + Reciclador.EnReserva + " en reserva · " +
            Reciclador.Reutilizados + " reusos / " + Reciclador.Creados + " creados\n" +
            "Posición: " + jugador.transform.position.ToString("F1") + "\n" +
            "Velocidad: " + rbJugador.linearVelocity.ToString("F1") + "\n" +
            "En suelo: " + (jugador.EnSuelo ? "sí" : "no") + "\n" +
            "Cara: " + MascaraDual.Actual + "\n" +
            (gm != null ? "Vidas: " + gm.Vidas + "   Inti: " + gm.MonedasRecogidas + "/" + gm.TotalMonedas + "\n" : "") +
            "Rocas activas: " + FindObjectsByType<Roca>().Length + "\n" +
            "Fuegos activos: " + FindObjectsByType<ProyectilFuego>().Length + "\n" +
            "F2 punto de control · F3 vidas · F4 jefe · F6 +3 Inti · F7 rendimiento\n" +
            resultadoMedicion;

        Rect r = new Rect(Screen.width - 430, Screen.height * 0.2f, 410, 330);
        Color antes = GUI.color;
        GUI.color = new Color(0, 0, 0, 0.75f);
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = antes;
        GUI.Label(new Rect(r.x + 10, r.y + 8, r.width - 20, r.height - 16), texto);
    }
}

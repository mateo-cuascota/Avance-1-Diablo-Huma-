using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Escena de práctica del látigo gancho (Fase 4), hasta que exista el Nivel 2.
// Muestra las instrucciones, guarda el último suelo pisado para volver ahí al caer y avisa al llegar a la meta.
public class PracticaGancho : MonoBehaviour
{
    public static PracticaGancho Instance { get; private set; }

    public MovimientoJugador jugador;
    public Transform puntoRetorno;          // lo usa ReaparicionJugador al caer al vacío
    public float xMeta = 64f;

    private string aviso = "";
    private float finAviso;
    private bool terminado;
    private GUIStyle estilo;

    void Awake() { Instance = this; }
    void OnDestroy() { if (Instance == this) Instance = null; }

    public void Aviso(string texto, float duracion = 3f)
    {
        aviso = texto;
        finAviso = Time.time + duracion;
    }

    void Update()
    {
        if (jugador == null) return;

        // Al pisar suelo firme se guarda ese lugar como punto de retorno
        if (jugador.EnSuelo && puntoRetorno != null)
        {
            var gancho = jugador.GetComponent<LatigoGancho>();
            if (gancho == null || !gancho.Enganchado) puntoRetorno.position = jugador.transform.position + Vector3.up * 0.2f;
        }

        if (!terminado && jugador.transform.position.x > xMeta)
        {
            terminado = true;
            Aviso("¡Práctica completada! Ya dominas el látigo gancho", 5f);
        }

        Keyboard k = Keyboard.current;
        if (k == null) return;
        if (k.rKey.wasPressedThisFrame) SceneManager.LoadScene(gameObject.scene.name);
        if (k.escapeKey.wasPressedThisFrame && Application.CanStreamedLevelBeLoaded("MenuPrincipal")) SceneManager.LoadScene("MenuPrincipal");
    }

    void OnGUI()
    {
        if (estilo == null)
            estilo = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, wordWrap = true };
        estilo.fontSize = Mathf.Max(15, Screen.height / 36);

        Rect barra = new Rect(10, 10, Screen.width - 20, estilo.fontSize * 3.6f);
        Color antes = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(barra, Texture2D.whiteTexture);
        GUI.color = antes;
        GUI.Label(new Rect(24, 14, Screen.width - 48, barra.height),
            "PRÁCTICA DEL LÁTIGO GANCHO  ·  Salta y, en el aire, pulsa X cerca de una rama dorada\n" +
            "← → balancearte   ·   ↑ ↓ subir/bajar   ·   suelta X para soltarte   ·   ESPACIO salto extra   ·   C máscara (KILLA quema lianas)   ·   R reiniciar",
            estilo);

        if (Time.time < finAviso)
        {
            var grande = new GUIStyle(estilo) { alignment = TextAnchor.MiddleCenter, fontSize = estilo.fontSize + 6 };
            grande.normal.textColor = new Color(1f, 0.85f, 0.3f);
            GUI.Label(new Rect(0, Screen.height * 0.22f, Screen.width, estilo.fontSize * 3f), aviso, grande);
        }
    }
}

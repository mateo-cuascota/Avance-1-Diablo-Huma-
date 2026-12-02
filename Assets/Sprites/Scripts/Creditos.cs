using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Créditos que suben por la pantalla. El texto está en el objeto "Texto_Creditos" de la escena
// y se edita directamente en el Inspector (componente Text).
//   ESPACIO o clic sostenido: más rápido   ·   ESC / ENTER: volver
public class Creditos : MonoBehaviour
{
    public RectTransform contenido;
    public float velocidad = 70f;
    public AudioClip musica;
    public string escenaSalida = "MenuPrincipal";

    private bool saliendo;

    void Start()
    {
        Time.timeScale = 1f;
        if (musica != null)
        {
            AudioSource m = gameObject.AddComponent<AudioSource>();
            m.clip = musica;
            m.loop = true;
            m.volume = 0.35f * Ajustes.VolumenMusica;
            m.Play();
        }
    }

    void Update()
    {
        if (contenido == null || saliendo) return;

        Keyboard k = Keyboard.current;
        Mouse m = Mouse.current;
        Gamepad g = Gamepad.current;
        bool rapido = (k != null && k.spaceKey.isPressed) || (m != null && m.leftButton.isPressed) || (g != null && g.buttonSouth.isPressed);
        contenido.anchoredPosition += Vector2.up * velocidad * (rapido ? 4f : 1f) * Time.deltaTime;

        // Termina cuando todo el texto pasó por arriba de la pantalla
        RectTransform canvas = (RectTransform)contenido.root;
        if (contenido.anchoredPosition.y > contenido.rect.height + canvas.rect.height) Salir();

        if (Controles.Atras || (k != null && k.enterKey.wasPressedThisFrame) || (g != null && g.startButton.wasPressedThisFrame)) Salir();
    }

    void Salir()
    {
        saliendo = true;
        if (TransicionIris.Instance != null) TransicionIris.Instance.Cerrar(() => PantallaCarga.Cargar(escenaSalida));
        else PantallaCarga.Cargar(escenaSalida);
    }
}

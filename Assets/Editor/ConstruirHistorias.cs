#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// MEJORAS · Bloque 3: historia completa (parte de "Diablo Huma > Construir juego completo").
//   · Prologo2: antes del Nivel 2 (solo la primera vez), presenta al Ukuku corrompido por el Supay.
//   · Epilogo: al ganar el Nivel 2, el cierre de la historia antes de los créditos.
// Usan el mismo sistema de diapositivas de la historia inicial (Historia.cs) y las ilustraciones
// de Assets/Sprites/Historia (fondos del bosque y retratos del Ukuku armados con las piezas del equipo).
public static partial class ConstruirJuego
{
    const string RutaPrologo2 = "Assets/Scenes/Prologo2.unity";
    const string RutaEpilogo = "Assets/Scenes/Epilogo.unity";
    const string CarpetaHistoria = "Assets/Sprites/Historia";

    static void CrearPrologoYEpilogo()
    {
        Texture2D marchito = Tex(CarpetaHistoria + "/Bosque_Marchito_Fondo.png");
        Texture2D vivo = Tex(CarpetaHistoria + "/Bosque_Vivo_Fondo.png");
        Texture2D corrompido = Tex(CarpetaHistoria + "/Ukuku_Corrompido.png");
        Texture2D libre = Tex(CarpetaHistoria + "/Ukuku_Libre.png");
        if (marchito == null || vivo == null)
        {
            Debug.LogWarning("Faltan las ilustraciones de " + CarpetaHistoria + ". Se saltan el prólogo y el epílogo.");
            return;
        }
        Texture2D inti = Tex("Assets/Sprites/Reto/Moneda_Inti.png");
        Texture2D supay = sprites["Supay_0"].texture;
        Texture2D dh = Tex("Assets/Sprites/DH.png");

        // Prólogo del Nivel 2
        CrearEscenaHistoria("Prologo", RutaPrologo2, marchito, "Nivel 2", "PrologoNivel2", new[]
        {
            D("Con el Gran Supay vencido, el Inti volvió a brillar sobre las cumbres de los Andes.",
              inti, new Color(0.3f, 0.15f, 0f, 0.3f)),
            D("Pero el Supay huyó montaña abajo y escondió su oscuridad en el bosque. Los árboles se secaron y perdieron su color.",
              supay, new Color(0.15f, 0f, 0.25f, 0.55f)),
            D("Allí dejó su marca en el Ukuku, el oso guardián del bosque. Ahora el guardián ya no protege: ataca.",
              corrompido, new Color(0.18f, 0f, 0.25f, 0.5f)),
            D("El Diablo Huma entra al bosque con su nuevo látigo gancho, para devolverle la vida... y liberar al guardián.",
              dh, new Color(0.25f, 0.1f, 0f, 0.35f)),
        });

        // Epílogo del juego
        CrearEscenaHistoria("Epilogo", RutaEpilogo, vivo, "Creditos", "EpilogoVisto", new[]
        {
            D("La luz del Inti rompió la marca del Supay. El Ukuku despertó en paz y volvió a ser el guardián del bosque.",
              libre, new Color(0.1f, 0.25f, 0.05f, 0.25f)),
            D("Los árboles reverdecieron, las flores volvieron y la luz del Inti entró de nuevo entre las ramas.",
              inti, new Color(0.2f, 0.2f, 0f, 0.2f)),
            D("El Diablo Huma regresó a su pueblo justo a tiempo para el Inti Raymi, la gran Fiesta del Sol.",
              dh, new Color(0.35f, 0.15f, 0f, 0.3f)),
            D("Y mientras alguien cuide la luz, el Inti nunca se apagará.",
              inti, new Color(0.4f, 0.2f, 0f, 0.35f)),
        });
    }

    static void CrearEscenaHistoria(string nombre, string ruta, Texture2D fondo, string siguiente, string claveVista,
                                    Historia.Diapositiva[] diapositivas)
    {
        NuevaEscenaConCamara();
        var go = new GameObject(nombre);
        var h = go.AddComponent<Historia>();
        h.fondo = fondo;
        h.musica = Audio("musica_andina");
        h.escenaJuego = siguiente;
        h.claveVista = claveVista;
        h.diapositivas = diapositivas;
        EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(), ruta);
    }
}
#endif

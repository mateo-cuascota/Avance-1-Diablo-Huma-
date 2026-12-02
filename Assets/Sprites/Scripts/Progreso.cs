using UnityEngine;

// Progreso guardado entre partidas (PlayerPrefs; en la versión web queda guardado en el navegador):
// niveles completados, estrellas, mejores tiempos, si ya se vio la historia y qué nivel se acaba de desbloquear.
public static class Progreso
{
    // Escenas de los niveles, en orden. El Nivel 2 aparece en el mapa aunque todavía no exista (Próximamente).
    public static readonly string[] Escenas = { "Nivel 1", "Nivel 2" };
    public static int TotalNiveles => Escenas.Length;

    const string ClaveHistoria = "HistoriaVista";
    const string ClaveUltimo = "UltimoNivel";
    const string ClaveNuevo = "NuevoDesbloqueo";

    static string Clave(int n, string dato) => "Nivel" + n + "_" + dato;

    // El Nivel 1 conserva la clave del récord que ya existía para no perder los tiempos guardados
    public static string ClaveTiempo(int n) => n == 1 ? GameManager.ClaveRecord : GameManager.ClaveRecord + "_" + n;

    public static bool HistoriaVista
    {
        get => PlayerPrefs.GetInt(ClaveHistoria, 0) == 1;
        set { PlayerPrefs.SetInt(ClaveHistoria, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    // Último nivel jugado: el mapa empieza con el Diablo Huma sobre él
    public static int UltimoNivel
    {
        get => Mathf.Clamp(PlayerPrefs.GetInt(ClaveUltimo, 1), 1, TotalNiveles);
        set => PlayerPrefs.SetInt(ClaveUltimo, value);
    }

    // Nivel recién desbloqueado (el mapa hace la animación una vez y lo borra)
    public static int NuevoDesbloqueo
    {
        get => PlayerPrefs.GetInt(ClaveNuevo, 0);
        set { PlayerPrefs.SetInt(ClaveNuevo, value); PlayerPrefs.Save(); }
    }

    public static bool PrologoNivel2Visto => PlayerPrefs.GetInt("PrologoNivel2", 0) == 1;

    public static bool Completado(int n) => PlayerPrefs.GetInt(Clave(n, "Completado"), 0) == 1;
    public static int Estrellas(int n) => PlayerPrefs.GetInt(Clave(n, "Estrellas"), 0);
    public static float MejorTiempo(int n) => PlayerPrefs.GetFloat(ClaveTiempo(n), -1f);
    public static bool Desbloqueado(int n) => n <= 1 || Completado(n - 1);
    public static bool Existe(int n) => n >= 1 && n <= TotalNiveles && Application.CanStreamedLevelBeLoaded(Escenas[n - 1]);

    public static int EstrellasTotales
    {
        get
        {
            int total = 0;
            for (int n = 1; n <= TotalNiveles; n++) total += Estrellas(n);
            return total;
        }
    }

    // Si una escena no está en el Build (por ejemplo, si no se ejecutó el constructor), usa la de respaldo
    public static string EscenaSegura(string escena, string respaldo)
    {
        if (Application.CanStreamedLevelBeLoaded(escena)) return escena;
        Debug.LogWarning("La escena '" + escena + "' no está en el Build. Ejecuta 'Diablo Huma > Construir juego completo'. Se abre '" + respaldo + "'.");
        return respaldo;
    }

    // Lo llama el GameManager al ganar un nivel
    public static void GuardarNivel(int n, int estrellas)
    {
        bool primeraVez = !Completado(n);
        PlayerPrefs.SetInt(Clave(n, "Completado"), 1);
        if (estrellas > Estrellas(n)) PlayerPrefs.SetInt(Clave(n, "Estrellas"), estrellas);
        if (primeraVez && n < TotalNiveles) PlayerPrefs.SetInt(ClaveNuevo, n + 1);
        PlayerPrefs.Save();
    }

    // Opción "Borrar progreso" del menú (no borra el volumen ni la pantalla completa)
    public static void Borrar()
    {
        for (int n = 1; n <= TotalNiveles; n++)
        {
            PlayerPrefs.DeleteKey(Clave(n, "Completado"));
            PlayerPrefs.DeleteKey(Clave(n, "Estrellas"));
            PlayerPrefs.DeleteKey(ClaveTiempo(n));
        }
        PlayerPrefs.DeleteKey(ClaveHistoria);
        PlayerPrefs.DeleteKey("PrologoNivel2");
        PlayerPrefs.DeleteKey("EpilogoVisto");
        PlayerPrefs.DeleteKey(ClaveUltimo);
        PlayerPrefs.DeleteKey(ClaveNuevo);
        PlayerPrefs.Save();
    }
}

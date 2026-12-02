using UnityEngine;

// Opciones del jugador guardadas entre partidas: volumen de la música, de los efectos y pantalla completa.
// La música y los sonidos multiplican su volumen por estos valores.
public static class Ajustes
{
    const string ClaveMusica = "VolumenMusica";
    const string ClaveEfectos = "VolumenEfectos";

    static float musica = -1f;
    static float efectos = -1f;

    public static float VolumenMusica
    {
        get { if (musica < 0f) musica = PlayerPrefs.GetFloat(ClaveMusica, 0.8f); return musica; }
        set { musica = Mathf.Clamp01(value); PlayerPrefs.SetFloat(ClaveMusica, musica); }
    }

    public static float VolumenEfectos
    {
        get { if (efectos < 0f) efectos = PlayerPrefs.GetFloat(ClaveEfectos, 1f); return efectos; }
        set { efectos = Mathf.Clamp01(value); PlayerPrefs.SetFloat(ClaveEfectos, efectos); }
    }

    // En la versión web el navegador pasa a pantalla completa con el siguiente clic o tecla
    public static bool PantallaCompleta
    {
        get => Screen.fullScreen;
        set => Screen.fullScreen = value;
    }

    // Modo fácil: todas las vidas al empezar, más tiempo de protección tras un golpe y jefes más débiles
    public static bool ModoFacil
    {
        get => PlayerPrefs.GetInt("ModoFacil", 0) == 1;
        set => PlayerPrefs.SetInt("ModoFacil", value ? 1 : 0);
    }

    public static void Guardar() => PlayerPrefs.Save();
}

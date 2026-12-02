using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Controla el reto del nivel: monedas Inti, vidas, enemigos, power-ups, pausa, meta, mensajes y sonidos.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    [Header("Reto")]
    public Transform contenedorMonedas;   // Objeto padre que contiene todas las monedas
    public int vidasIniciales = 5;
    public int vidasMaximas = 6;
    public float tiempoInvulnerable = 2f;
    public string nombreNivel = "NIVEL 1 · Las cumbres del Inti";
    public string escenaMenu = "MenuPrincipal";    // el constructor la cambia a "Mapa"
    public int numeroNivel = 1;                     // para guardar el progreso en el mapa
    public bool exigirTodosLosInti = true;          // Nivel 1: la meta pide los 15 Inti. Nivel 2: si faltan, solo se pierde la estrella

    [Header("Sonidos (opcional)")]
    public AudioClip sonidoMoneda;
    public AudioClip sonidoGolpe;
    public AudioClip sonidoVictoria;
    public AudioClip musicaFondo;
    public AudioClip sonidoPowerUp;
    public AudioClip sonidoEnemigo;
    public AudioClip sonidoDanio;
    public AudioClip sonidoCheckpoint;
    public AudioClip musicaPersecucion;   // la música cambia según el momento (si falta, se acelera la de fondo)
    public AudioClip musicaJefe;

    [Header("Partículas (Fase 1)")]
    public GameObject particulasInti;     // estallido dorado al recoger un Inti
    public GameObject particulasSupay;    // humo morado al vencer a un Supay

    [Header("Estrellas de la victoria")]
    public int vidasEstrella = 4;
    public float tiempoEstrella = 240f;      // segundos

    public const string ClaveRecord = "MejorTiempo";

    [HideInInspector] public bool partidaDePrueba;    // si se usaron las teclas F, el tiempo no cuenta como récord

    private enum Estado { Jugando, Celebrando, Pausado, Ganado, Perdido }

    private int puntaje;
    private bool estrellaVidas;
    private bool estrellaTiempo;
    private bool nuevoRecord;
    private float mejorTiempo = -1f;

    private AudioSource fuenteMusica;
    private bool congelando;
    private bool hayJefe;
    private bool jefeDerrotado;
    private IJefe jefe;
    private Estado estado = Estado.Jugando;

    [Header("Interfaz")]
    public HUDJuego hud;    // HUD hecho con Canvas; si no hay, se dibuja el HUD de respaldo con OnGUI

    // --- Datos que lee el HUD ---
    public int Vidas => vidas;
    public int MonedasRecogidas => monedasRecogidas;
    public int TotalMonedas => totalMonedas;
    public int EnemigosDerrotados => enemigosDerrotados;
    public float TiempoJuego => tiempoJuego;
    public bool Jugando => estado == Estado.Jugando;
    public bool Pausado => estado == Estado.Pausado;
    public bool Ganado => estado == Estado.Ganado;
    public bool Perdido => estado == Estado.Perdido;
    public bool JefeVencido => jefeDerrotado;
    public int Puntaje => puntaje;
    public bool EstrellaVidas => estrellaVidas;
    public bool EstrellaTiempo => estrellaTiempo;
    public bool NuevoRecord => nuevoRecord;
    public float MejorTiempo => mejorTiempo;
    public bool MetaAbierta => (monedasRecogidas >= totalMonedas || !exigirTodosLosInti) && (!hayJefe || jefeDerrotado);
    public bool EstrellaInti => monedasRecogidas >= totalMonedas;
    public int Continuaciones => continuaciones;
    private int continuaciones;
    private Coroutine parpadeo;
    public IJefe Jefe => jefe;
    public MovimientoJugador Jugador => jugador;
    public string Mensaje => Time.unscaledTime < tiempoMensaje ? mensajeTemporal : "";
    public static string Formato(float t) => FormatoTiempo(t);

    private int totalMonedas;
    private int monedasRecogidas;
    private int vidas;
    private int enemigosDerrotados;
    private float tiempoJuego;
    private bool invulnerable;
    private string mensajeTemporal = "";
    private float tiempoMensaje;

    private MovimientoJugador jugador;
    private ReaparicionJugador reaparicion;
    private CamaraSeguir camara;
    private AudioSource fuenteEfectos;
    private GUIStyle estiloTexto;
    private GUIStyle estiloSombra;

    void Awake()
    {
        Instance = this;
        Time.timeScale = 1f;

        fuenteEfectos = gameObject.AddComponent<AudioSource>();
        fuenteEfectos.playOnAwake = false;

        if (musicaFondo != null)
        {
            fuenteMusica = gameObject.AddComponent<AudioSource>();
            fuenteMusica.clip = musicaFondo;
            fuenteMusica.loop = true;
            volumenMusica = 0.35f;
            AplicarVolumenMusica();
            fuenteMusica.Play();
        }
        if (GetComponent<OpcionesPausa>() == null) gameObject.AddComponent<OpcionesPausa>();
    }

    void Start()
    {
        totalMonedas = contenedorMonedas != null ? contenedorMonedas.childCount : 0;
        // Modo fácil: empieza con todas las vidas y queda protegido más tiempo después de un golpe
        if (Ajustes.ModoFacil)
        {
            vidasIniciales = vidasMaximas;
            tiempoInvulnerable += 1f;
        }
        vidas = vidasIniciales;
        jugador = FindAnyObjectByType<MovimientoJugador>();
        reaparicion = jugador != null ? jugador.GetComponent<ReaparicionJugador>() : null;
        camara = FindAnyObjectByType<CamaraSeguir>();
        // Hay jefe si algún objeto del nivel es un jefe final (Gran Supay o Ukuku)
        foreach (MonoBehaviour mb in FindObjectsByType<MonoBehaviour>())
            if (mb is IJefe) { hayJefe = true; break; }
        Progreso.UltimoNivel = numeroNivel;
    }

    void Update()
    {
        if (estado == Estado.Jugando) tiempoJuego += Time.deltaTime;
        AplicarVolumenMusica();

        // Con las opciones de la pausa abiertas, el panel maneja los controles
        OpcionesPausa op = OpcionesPausa.Instance;
        if (op != null && (op.Abierta || op.CuadroCierre == Time.frameCount)) return;

        if (Controles.PausaPulsada)
        {
            if (estado == Estado.Jugando) Pausar(true);
            else if (estado == Estado.Pausado) Pausar(false);
        }

        Keyboard k = Keyboard.current;
        Gamepad g = Gamepad.current;

        // Game Over: ENTER (o A) continúa desde la última bandera. Victoria: ENTER (o A) sigue al mapa o al final.
        bool aceptar = (k != null && (k.enterKey.wasPressedThisFrame || k.numpadEnterKey.wasPressedThisFrame)) ||
                       (g != null && g.buttonSouth.wasPressedThisFrame);
        if (estado == Estado.Perdido && aceptar) { ContinuarDesdeBandera(); return; }
        if (estado == Estado.Ganado && aceptar) { IrAlMenu(); return; }

        if (estado != Estado.Jugando)
        {
            if ((k != null && k.rKey.wasPressedThisFrame) || (g != null && g.buttonWest.wasPressedThisFrame)) Reiniciar();
            if ((k != null && k.mKey.wasPressedThisFrame) || (g != null && g.buttonEast.wasPressedThisFrame)) IrAlMenu();
            if (estado == Estado.Pausado && ((k != null && k.oKey.wasPressedThisFrame) || (g != null && g.buttonNorth.wasPressedThisFrame)))
                AbrirOpciones();
        }
    }

    void Pausar(bool pausa)
    {
        estado = pausa ? Estado.Pausado : Estado.Jugando;
        Time.timeScale = pausa ? 0f : 1f;
        AudioListener.pause = pausa;
    }

    // Botón "Opciones" de la pausa (también la tecla O)
    public void AbrirOpciones()
    {
        if (estado == Estado.Pausado && OpcionesPausa.Instance != null) OpcionesPausa.Instance.Abrir();
    }

    // --- Música: volumen según las opciones y cambio de pista según el momento ---

    private float volumenMusica = 0.35f;
    private float fundidoMusica = 1f;

    void AplicarVolumenMusica()
    {
        if (fuenteMusica != null) fuenteMusica.volume = volumenMusica * fundidoMusica * Ajustes.VolumenMusica;
    }

    // Cambia de pista con un fundido corto (bosque → persecución → jefe → bosque)
    void CambiarMusica(AudioClip clip, float tono, float volumen)
    {
        if (fuenteMusica == null) return;
        StopCoroutine(nameof(CruzarMusica));
        StartCoroutine(CruzarMusica(clip != null ? clip : musicaFondo, tono, volumen));
    }

    IEnumerator CruzarMusica(AudioClip clip, float tono, float volumen)
    {
        if (fuenteMusica.clip != clip)
        {
            for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) { fundidoMusica = 1f - t / 0.35f; yield return null; }
            fuenteMusica.clip = clip;
            fuenteMusica.Play();
        }
        fuenteMusica.pitch = tono;
        volumenMusica = volumen;
        for (float t = 0f; t < 0.35f; t += Time.unscaledDeltaTime) { fundidoMusica = t / 0.35f; yield return null; }
        fundidoMusica = 1f;
    }

    // Botones del panel de pausa / final
    public void Continuar()
    {
        if (estado == Estado.Pausado) Pausar(false);
        else if (estado == Estado.Perdido) ContinuarDesdeBandera();
    }

    // Después de un Game Over se puede seguir desde la última bandera (o dentro de la arena si había un jefe),
    // con las vidas recargadas. Así no hay que repetir todo un nivel largo. Usarlo quita la estrella de las vidas.
    void ContinuarDesdeBandera()
    {
        if (estado != Estado.Perdido) return;
        continuaciones++;
        vidas = vidasIniciales;
        estado = Estado.Jugando;
        Time.timeScale = 1f;
        AudioListener.pause = false;

        if (jefe != null && jefe.Activo && !jefe.Muerto && jugador != null)
        {
            jugador.transform.position = jefe.PuntoReaparicion;
            jugador.Detener();
        }
        else if (reaparicion != null) reaparicion.Reaparecer();

        if (jugador != null) Parpadear(jugador.gameObject);
        MostrarMensaje("¡El Diablo Huma se levanta!  ·  Vidas recuperadas", 2.5f);
    }

    void Parpadear(GameObject objetivo)
    {
        if (parpadeo != null) StopCoroutine(parpadeo);
        parpadeo = StartCoroutine(Parpadeo(objetivo));
    }

    // Herramienta de pruebas (F3)
    public void RestaurarVidas(string mensaje = "[Prueba] Vidas restauradas")
    {
        vidas = vidasMaximas;
        MostrarMensaje(mensaje);
    }

    public void Reiniciar()
    {
        string escena = SceneManager.GetActiveScene().name;
        CambiarEscena(() => PantallaCarga.Cargar(escena));
    }

    public void IrAlMenu()
    {
        // Al ganar el último nivel, el final del juego son los créditos
        string destino = Progreso.EscenaSegura(escenaMenu, "MenuPrincipal");
        if (estado == Estado.Ganado && UltimoNivel)
        {
            if (Application.CanStreamedLevelBeLoaded("Epilogo")) destino = "Epilogo";
            else if (Application.CanStreamedLevelBeLoaded("Creditos")) destino = "Creditos";
        }
        CambiarEscena(() => PantallaCarga.Cargar(destino));
    }

    // Si hay transición iris, primero se cierra sobre el Diablo Huma y luego cambia la escena
    void CambiarEscena(System.Action cargar)
    {
        System.Action alTerminar = () =>
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            cargar();
        };
        if (TransicionIris.Instance != null) TransicionIris.Instance.Cerrar(alTerminar);
        else alTerminar();
    }

    public void ReproducirSonido(AudioClip clip)
    {
        if (clip != null && fuenteEfectos != null)
            fuenteEfectos.PlayOneShot(clip, Ajustes.VolumenEfectos);
    }

    public void GanarVida()
    {
        if (vidas < vidasMaximas) vidas++;
    }

    // La música empieza lenta y bajita, y se recupera con cada Inti
    // Persecución del Ukuku: la música se acelera mientras dura
    private bool musicaRapida;
    public void MusicaPersecucion(bool activa)
    {
        musicaRapida = activa;
        if (activa) CambiarMusica(musicaPersecucion, musicaPersecucion != null ? 1f : 1.25f, 0.4f);
        else CambiarMusica(musicaFondo, 1f, 0.35f);
    }

    public void ProgresoMusica(float t)
    {
        if (fuenteMusica == null || musicaRapida || (jefe != null && jefe.Activo && !jefe.Muerto)) return;
        fuenteMusica.pitch = Mathf.Lerp(0.85f, 1f, t);
        volumenMusica = Mathf.Lerp(0.18f, 0.35f, t);
    }

    public void RecogerMoneda(Vector3 posicion)
    {
        if (estado != Estado.Jugando) return;

        monedasRecogidas++;
        ReproducirSonido(sonidoMoneda);
        Particulas(particulasInti, posicion);
        SumarPuntos(100, posicion);

        if (AmanecerInti.Instance != null)
            AmanecerInti.Instance.IntiRecogido(monedasRecogidas, totalMonedas, posicion);
        else if (monedasRecogidas == totalMonedas)
            MostrarMensaje("¡Tienes todos los Inti! Ve a la meta");
    }

    public void EnemigoDerrotado(Vector3 posicion)
    {
        enemigosDerrotados++;
        ReproducirSonido(sonidoEnemigo);
        Particulas(particulasSupay, posicion);
        SumarPuntos(500, posicion);
    }

    // Instancia un prefab de partículas (se destruye solo al terminar)
    public static void Particulas(GameObject prefab, Vector3 posicion)
    {
        // Fase 8: se reutilizan con el Reciclador; al terminar, el sistema se desactiva solo
        GameObject go = Reciclador.Obtener(prefab, new Vector3(posicion.x, posicion.y, 0f), Quaternion.identity);
        if (go == null) return;
        ParticleSystem ps = go.GetComponent<ParticleSystem>();
        if (ps == null) return;
        ParticleSystem.MainModule main = ps.main;
        main.stopAction = ParticleSystemStopAction.Disable;
        ps.Clear(true);
        ps.Play(true);
    }

    public void SumarPuntos(int puntos, Vector3 posicion)
    {
        puntaje += puntos;
        if (hud != null) hud.MostrarPuntos(puntos, posicion);
    }

    public void PuntoDeControl()
    {
        ReproducirSonido(sonidoCheckpoint != null ? sonidoCheckpoint : sonidoPowerUp);
        MostrarMensaje("¡Punto de control!");
    }

    // "Hit-stop": congela la imagen un instante y sacude la cámara para que el golpe se sienta fuerte
    public void Impacto(float pausa, float sacudida)
    {
        if (camara != null && sacudida > 0f) camara.Sacudir(sacudida, 0.2f);
        if (pausa > 0f && !congelando && estado == Estado.Jugando) StartCoroutine(CongelarImagen(pausa));
    }

    IEnumerator CongelarImagen(float segundos)
    {
        congelando = true;
        Time.timeScale = 0.05f;
        yield return new WaitForSecondsRealtime(segundos);
        if (estado == Estado.Jugando) Time.timeScale = 1f;
        congelando = false;
    }

    // --- Jefe final ---

    public void IniciarJefe(IJefe j)
    {
        jefe = j;
        musicaRapida = false;
        // Música del jefe (si no hay, la de fondo más rápida)
        CambiarMusica(musicaJefe, musicaJefe != null ? 1f : 1.18f, 0.42f);
        string titulo = j is JefeSupay ? "¡EL GRAN SUPAY DESPIERTA!" : "¡" + j.Nombre + " TE ENFRENTA!";
        RestaurarVidas(titulo + "  ·  Vidas recuperadas");   // entra a la pelea con todas las vidas
    }

    // logro: "Venciste al Gran Supay", "Liberaste al Ukuku"...
    public void JefeDerrotado(string logro = "¡Venciste al Gran Supay!")
    {
        jefeDerrotado = true;
        enemigosDerrotados++;
        if (jefe != null) SumarPuntos(500, jefe.Posicion);
        CambiarMusica(musicaFondo, 1f, 0.35f);
        ReproducirSonido(sonidoVictoria);
        MostrarMensaje(MetaAbierta
            ? logro + " La meta está abierta"
            : logro + " Aún faltan Inti", 4f);
    }

    // ¿Es el último nivel del juego? (al ganarlo, el botón lleva a los créditos)
    public bool UltimoNivel => numeroNivel >= Progreso.TotalNiveles;

    public void RecogerPowerUp(PowerUp.Tipo tipo)
    {
        if (estado != Estado.Jugando) return;
        ReproducirSonido(sonidoPowerUp);

        if (tipo == PowerUp.Tipo.Vida)
        {
            if (vidas < vidasMaximas)
            {
                vidas++;
                MostrarMensaje("¡Choclo sagrado! +1 vida");
            }
            else MostrarMensaje("¡Vidas al máximo!");
        }
        else if (tipo == PowerUp.Tipo.PlumaCondor && jugador != null)
        {
            jugador.ActivarDobleSalto(10f);
            MostrarMensaje("¡Pluma de cóndor! Doble salto por 10 s");
        }
    }

    // Lo llaman los pinchos (esCaida = false) y la caída al vacío (esCaida = true).
    // El jugador vuelve al último punto de control.
    public void JugadorHerido(ReaparicionJugador jugadorHerido, bool esCaida)
    {
        if (estado != Estado.Jugando) return;

        // Durante la invulnerabilidad los pinchos no hacen daño,
        // pero si cae al vacío igual debe reaparecer.
        if (invulnerable)
        {
            if (esCaida) jugadorHerido.Reaparecer();
            return;
        }

        if (!QuitarVida()) return;
        jugadorHerido.Reaparecer();
        Parpadear(jugadorHerido.gameObject);
    }

    // Lo llaman enemigos, rocas y bolas de fuego: el jugador sale empujado pero no reaparece
    public void JugadorGolpeado(Vector2 desde)
    {
        if (estado != Estado.Jugando || invulnerable || jugador == null) return;

        if (!QuitarVida()) return;
        jugador.Empujar(desde);
        Parpadear(jugador.gameObject);
    }

    // Devuelve false si el jugador se quedó sin vidas
    bool QuitarVida()
    {
        vidas--;
        ReproducirSonido(sonidoDanio != null ? sonidoDanio : sonidoGolpe);
        Impacto(0.08f, 0.3f);
        if (AmanecerInti.Instance != null) AmanecerInti.Instance.JugadorGolpeado();

        if (vidas <= 0)
        {
            estado = Estado.Perdido;
            Time.timeScale = 0f;
            return false;
        }
        return true;
    }

    public void LlegoMeta()
    {
        if (estado != Estado.Jugando) return;

        int faltan = totalMonedas - monedasRecogidas;
        if (faltan > 0 && exigirTodosLosInti)
        {
            MostrarMensaje("Te faltan " + faltan + " Inti para abrir la meta");
            if (AmanecerInti.Instance != null) AmanecerInti.Instance.LlevarAlInicio();
            return;
        }
        if (hayJefe && !jefeDerrotado)
        {
            MostrarMensaje(numeroNivel == 1 ? "Derrota al Gran Supay para abrir la meta" : "Libera al Ukuku para abrir la meta");
            return;
        }

        // Fiesta: el juego no se corta de golpe, primero hay confeti y música
        estado = Estado.Celebrando;
        CalcularResultado();
        ReproducirSonido(sonidoVictoria);
        if (fuenteMusica != null)
        {
            fuenteMusica.pitch = 1.05f;
            volumenMusica = 0.55f;
        }
        CelebracionVictoria fiesta = GetComponent<CelebracionVictoria>();
        if (fiesta != null) fiesta.Iniciar(jugador);
        StartCoroutine(MostrarVictoria());
    }

    IEnumerator MostrarVictoria()
    {
        yield return new WaitForSecondsRealtime(2.8f);
        estado = Estado.Ganado;
    }

    // 1 estrella por completar el nivel con todos los Inti; otra por las vidas y otra por el tiempo.
    // También guarda el mejor tiempo.
    void CalcularResultado()
    {
        estrellaVidas = vidas >= vidasEstrella && continuaciones == 0;
        estrellaTiempo = tiempoJuego <= tiempoEstrella;

        string clave = Progreso.ClaveTiempo(numeroNivel);
        mejorTiempo = PlayerPrefs.GetFloat(clave, -1f);
        if (!partidaDePrueba && (mejorTiempo < 0f || tiempoJuego < mejorTiempo))
        {
            nuevoRecord = true;
            mejorTiempo = tiempoJuego;
            PlayerPrefs.SetFloat(clave, mejorTiempo);
            PlayerPrefs.Save();
        }

        // Progreso para el mapa: nivel completado, estrellas y desbloqueo del siguiente.
        // Con las teclas de prueba el nivel cuenta como completado, pero solo con 1 estrella.
        int estrellas = (EstrellaInti ? 1 : 0) + (estrellaVidas ? 1 : 0) + (estrellaTiempo ? 1 : 0);
        Progreso.GuardarNivel(numeroNivel, partidaDePrueba ? 1 : estrellas);
    }

    public void MostrarMensaje(string texto, float duracion = 2.5f)
    {
        mensajeTemporal = texto;
        tiempoMensaje = Time.unscaledTime + duracion;
    }

    // El personaje parpadea en rojo mientras es invulnerable
    IEnumerator Parpadeo(GameObject objetivo)
    {
        invulnerable = true;
        SpriteRenderer[] partes = objetivo.GetComponentsInChildren<SpriteRenderer>();
        float fin = Time.time + tiempoInvulnerable;
        bool rojo = false;

        while (Time.time < fin)
        {
            rojo = !rojo;
            foreach (SpriteRenderer sr in partes)
                sr.color = rojo ? new Color(1f, 0.4f, 0.4f, 0.6f) : Color.white;
            yield return new WaitForSeconds(0.1f);
        }

        foreach (SpriteRenderer sr in partes)
            sr.color = Color.white;
        invulnerable = false;
    }

    void OnGUI()
    {
        if (hud != null) return;    // el HUD de Canvas se encarga

        if (estiloTexto == null)
        {
            estiloTexto = new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold };
            estiloSombra = new GUIStyle(estiloTexto);
        }

        int tam = Mathf.Max(18, Screen.height / 22);
        estiloTexto.fontSize = tam;
        estiloSombra.fontSize = tam;
        estiloTexto.normal.textColor = new Color(1f, 0.85f, 0.2f);
        estiloSombra.normal.textColor = Color.black;
        estiloTexto.alignment = TextAnchor.UpperLeft;
        estiloSombra.alignment = TextAnchor.UpperLeft;

        // HUD
        Texto(new Rect(20, 15, 600, tam * 1.5f), "Inti: " + monedasRecogidas + " / " + totalMonedas);
        estiloTexto.normal.textColor = new Color(1f, 0.45f, 0.45f);
        Texto(new Rect(20, 15 + tam * 1.4f, 600, tam * 1.5f), "Vidas: " + new string('♥', Mathf.Max(0, vidas)));
        estiloTexto.normal.textColor = new Color(0.8f, 0.6f, 1f);
        Texto(new Rect(20, 15 + tam * 2.8f, 600, tam * 1.5f), "Supay: " + enemigosDerrotados);

        estiloTexto.alignment = estiloSombra.alignment = TextAnchor.UpperRight;
        estiloTexto.normal.textColor = Color.white;
        Texto(new Rect(Screen.width - 420, 15, 400, tam * 1.5f), FormatoTiempo(tiempoJuego));
        if (jugador != null && jugador.TieneDobleSalto)
        {
            estiloTexto.normal.textColor = new Color(0.6f, 0.9f, 1f);
            Texto(new Rect(Screen.width - 620, 15 + tam * 1.4f, 600, tam * 1.5f),
                  "Doble salto: " + Mathf.CeilToInt(jugador.TiempoDobleSalto) + " s");
        }
        estiloTexto.alignment = estiloSombra.alignment = TextAnchor.UpperLeft;

        estiloTexto.fontSize = estiloSombra.fontSize = Mathf.Max(12, tam / 2);
        estiloTexto.normal.textColor = Color.white;
        Texto(new Rect(20, Screen.height - tam * 1.2f, 1200, tam),
              "← → moverse   ESPACIO saltar   X latigazo   ESC pausa");

        estiloTexto.alignment = estiloSombra.alignment = TextAnchor.MiddleCenter;
        Rect centro = new Rect(0, Screen.height * 0.3f, Screen.width, tam * 3);

        // Barra de vida del jefe
        if (jefe != null && jefe.Activo && !jefe.Muerto && estado != Estado.Ganado)
        {
            float ancho = Screen.width * 0.5f;
            Rect barra = new Rect((Screen.width - ancho) / 2f, Screen.height - tam * 2.6f, ancho, tam * 0.6f);
            Color antes = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, 0.7f);
            GUI.DrawTexture(new Rect(barra.x - 3, barra.y - 3, barra.width + 6, barra.height + 6), Texture2D.whiteTexture);
            GUI.color = new Color(0.3f, 0.05f, 0.1f);
            GUI.DrawTexture(barra, Texture2D.whiteTexture);
            GUI.color = jefe.EnFase2 ? new Color(1f, 0.25f, 0.1f) : new Color(0.65f, 0.2f, 0.9f);
            GUI.DrawTexture(new Rect(barra.x, barra.y, barra.width * jefe.VidaNormalizada, barra.height), Texture2D.whiteTexture);
            GUI.color = antes;
            estiloTexto.fontSize = estiloSombra.fontSize = Mathf.Max(12, tam * 2 / 3);
            estiloTexto.normal.textColor = Color.white;
            Texto(new Rect(0, barra.y - tam * 1.1f, Screen.width, tam), jefe.Nombre + (jefe.EnFase2 ? "  ·  ¡FURIOSO!" : ""));
        }

        // Cartel del nombre del nivel al empezar
        if (tiempoJuego < 3f && estado == Estado.Jugando)
        {
            float a = Mathf.Clamp01(3f - tiempoJuego);
            estiloTexto.fontSize = estiloSombra.fontSize = Mathf.RoundToInt(tam * 1.3f);
            estiloTexto.normal.textColor = new Color(1f, 0.85f, 0.2f, a);
            estiloSombra.normal.textColor = new Color(0, 0, 0, a);
            Texto(new Rect(0, Screen.height * 0.18f, Screen.width, tam * 2), nombreNivel);
            estiloTexto.fontSize = estiloSombra.fontSize = tam * 2 / 3;
            estiloTexto.normal.textColor = new Color(1, 1, 1, a);
            Texto(new Rect(0, Screen.height * 0.18f + tam * 1.8f, Screen.width, tam * 1.2f),
                  "Recupera todos los Inti y llega a la meta");
            estiloSombra.normal.textColor = Color.black;
        }

        if (estado == Estado.Ganado)
        {
            PantallaFinal(tam, "¡NIVEL COMPLETADO!", "El Diablo Huma protegió los Andes",
                          "Tiempo " + FormatoTiempo(tiempoJuego) + "  ·  Supay vencidos: " + enemigosDerrotados +
                          (jefeDerrotado ? "  ·  Gran Supay ✔" : ""),
                          "R jugar otra vez   ·   M menú", new Color(1f, 0.85f, 0.2f));
        }
        else if (estado == Estado.Perdido)
        {
            PantallaFinal(tam, "GAME OVER", "Los Inti quedaron sin guardián",
                          "Inti recuperados: " + monedasRecogidas + " / " + totalMonedas,
                          "R reintentar   ·   M menú", new Color(1f, 0.35f, 0.35f));
        }
        else if (estado == Estado.Pausado)
        {
            PantallaFinal(tam, "PAUSA", "El sol espera a su guardián", "",
                          "ESC continuar   ·   R reiniciar   ·   M menú", Color.white);
        }
        else if (Time.unscaledTime < tiempoMensaje)
        {
            estiloTexto.fontSize = estiloSombra.fontSize = tam;
            estiloTexto.normal.textColor = Color.white;
            Texto(centro, mensajeTemporal);
        }
    }

    static string FormatoTiempo(float t)
    {
        int s = Mathf.FloorToInt(t);
        return (s / 60).ToString("00") + ":" + (s % 60).ToString("00");
    }

    // Fondo oscuro + título, frase, dato y subtítulo en filas separadas para que no se corten
    void PantallaFinal(int tam, string titulo, string frase, string dato, string subtitulo, Color color)
    {
        Color anterior = GUI.color;
        GUI.color = new Color(0f, 0f, 0f, 0.6f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = anterior;

        float y = Screen.height * 0.24f;

        estiloTexto.fontSize = estiloSombra.fontSize = Mathf.RoundToInt(tam * 1.8f);
        estiloTexto.normal.textColor = color;
        Texto(new Rect(0, y, Screen.width, tam * 2.6f), titulo);

        estiloTexto.fontSize = estiloSombra.fontSize = Mathf.RoundToInt(tam * 1.1f);
        Texto(new Rect(0, y + tam * 2.6f, Screen.width, tam * 1.8f), frase);

        estiloTexto.fontSize = estiloSombra.fontSize = tam;
        estiloTexto.normal.textColor = new Color(1f, 1f, 1f, 0.8f);
        Texto(new Rect(0, y + tam * 4.4f, Screen.width, tam * 1.6f), dato);

        estiloTexto.normal.textColor = Color.white;
        Texto(new Rect(0, y + tam * 6.2f, Screen.width, tam * 1.6f), subtitulo);
    }

    void Texto(Rect r, string texto)
    {
        Rect sombra = new Rect(r.x + 2, r.y + 2, r.width, r.height);
        GUI.Label(sombra, texto, estiloSombra);
        GUI.Label(r, texto, estiloTexto);
    }
}

using System.Collections.Generic;
using UnityEngine;

// Efecto de partículas hecho con sprites: aparece al recoger, golpear o destruir algo.
// Varias chispas salen disparadas, se achican y se desvanecen.
// Fase 8: se reutiliza con el Reciclador (object pooling) en vez de crearse y destruirse cada vez.
public class Destello : MonoBehaviour
{
    public Sprite particula;
    public Color color = Color.white;
    public int cantidad = 12;
    public float velocidad = 4f;
    public float duracion = 0.5f;
    public float tamano = 0.3f;

    private readonly List<Transform> chispas = new List<Transform>();
    private readonly List<SpriteRenderer> renders = new List<SpriteRenderer>();
    private Vector2[] direcciones = new Vector2[0];
    private float inicio;
    private bool iniciado;

    // Valores originales del prefab (cada uso los modifica, al reutilizarlo se restauran)
    private int cantidadBase;
    private float velocidadBase, duracionBase, tamanoBase;

    // Pide un destello al reciclador en una posición y con un color (atajo para los demás scripts)
    public static Destello Crear(GameObject prefab, Vector3 posicion, Color color, int cantidad = 12)
    {
        if (prefab == null) return null;
        GameObject go = Reciclador.Obtener(prefab, posicion, Quaternion.identity);
        Destello d = go.GetComponent<Destello>();
        if (d != null)
        {
            d.color = color;
            d.cantidad = cantidad;
        }
        return d;
    }

    // Nube de polvo pequeña y lenta (al saltar y aterrizar)
    public static void Polvo(GameObject prefab, Vector3 posicion, int cantidad = 7)
    {
        Destello d = Crear(prefab, posicion, new Color(0.75f, 0.62f, 0.45f, 0.8f), cantidad);
        if (d == null) return;
        d.velocidad = 2.2f;
        d.tamano = 0.45f;
        d.duracion = 0.4f;
    }

    void Awake()
    {
        cantidadBase = cantidad;
        velocidadBase = velocidad;
        duracionBase = duracion;
        tamanoBase = tamano;
    }

    void OnEnable()
    {
        // Vuelve a los valores del prefab; quien lo pidió los cambia justo después (antes del primer Update)
        cantidad = cantidadBase;
        velocidad = velocidadBase;
        duracion = duracionBase;
        tamano = tamanoBase;
        color = Color.white;
        iniciado = false;
    }

    void Iniciar()
    {
        iniciado = true;
        inicio = Time.time;
        transform.localScale = Vector3.one;

        // Reutiliza las chispas que ya tiene y crea solo las que falten
        while (chispas.Count < cantidad)
        {
            GameObject c = new GameObject("Chispa");
            c.transform.SetParent(transform, false);
            SpriteRenderer sr = c.AddComponent<SpriteRenderer>();
            sr.sprite = particula;
            sr.sortingOrder = 20;
            chispas.Add(c.transform);
            renders.Add(sr);
        }
        if (direcciones.Length < chispas.Count) direcciones = new Vector2[chispas.Count];

        for (int i = 0; i < chispas.Count; i++)
        {
            bool usar = i < cantidad;
            chispas[i].gameObject.SetActive(usar);
            if (!usar) continue;
            chispas[i].localPosition = Vector3.zero;
            chispas[i].localScale = Vector3.one * tamano * Random.Range(0.6f, 1.3f);
            renders[i].color = color;
            float ang = (i / (float)cantidad) * Mathf.PI * 2f + Random.Range(-0.3f, 0.3f);
            direcciones[i] = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * velocidad * Random.Range(0.5f, 1.2f);
        }
    }

    void Update()
    {
        if (!iniciado) Iniciar();

        float p = (Time.time - inicio) / duracion;
        if (p >= 1f)
        {
            Reciclador.Devolver(gameObject);
            return;
        }

        for (int i = 0; i < cantidad && i < chispas.Count; i++)
        {
            chispas[i].localPosition += (Vector3)(direcciones[i] * Time.deltaTime);
            direcciones[i] *= 0.92f;
            Color c = color;
            c.a = color.a * (1f - p);
            renders[i].color = c;
        }
        transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, p);
    }
}

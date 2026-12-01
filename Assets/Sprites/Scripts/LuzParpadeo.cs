using UnityEngine;
using UnityEngine.Rendering.Universal;

// Hace que una luz 2D titile suavemente, como una llama o el brillo de un Inti.
[RequireComponent(typeof(Light2D))]
public class LuzParpadeo : MonoBehaviour
{
    [Range(0f, 1f)] public float variacion = 0.2f;
    public float velocidad = 3f;

    private Light2D luz;
    private float intensidadBase;
    private float semilla;

    void Awake()
    {
        luz = GetComponent<Light2D>();
        intensidadBase = luz.intensity;
        semilla = Random.value * 100f;
    }

    void Update()
    {
        float ruido = Mathf.PerlinNoise(semilla, Time.time * velocidad) * 2f - 1f;
        luz.intensity = intensidadBase * (1f + variacion * ruido);
    }
}

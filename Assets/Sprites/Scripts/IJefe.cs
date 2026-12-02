using UnityEngine;

// Lo que el GameManager, el HUD y los efectos de pantalla necesitan saber de un jefe final.
// Lo implementan el Gran Supay (Nivel 1) y el Ukuku (Nivel 2).
public interface IJefe
{
    string Nombre { get; }
    bool Activo { get; }
    bool Muerto { get; }            // derrotado (o liberado, en el caso del Ukuku)
    bool EnFase2 { get; }
    float VidaNormalizada { get; }
    Vector3 Posicion { get; }
    Vector3 PuntoReaparicion { get; }   // dónde vuelve el jugador si continúa tras un Game Over durante la pelea
}

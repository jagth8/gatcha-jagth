using UnityEngine;

namespace StatuaNagrod.Gameplay
{
    // Pusty znacznik na domyślnym modelu statuy (kapsuła 3D albo kwadrat 2D).
    // Dzięki niemu Studio wie, które dziecko można wymienić na Twój własny model. Własny model nie potrzebuje tego znacznika.
    [DisallowMultipleComponent]
    public sealed class StatuePlaceholder : MonoBehaviour
    {
    }
}

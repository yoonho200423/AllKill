using UnityEngine;

/// <summary>Explicit semantic surface classification; never inferred from a normal.</summary>
[DisallowMultipleComponent]
public sealed class ImpactAudioSurface : MonoBehaviour
{
    public enum Kind { Wall, Floor }
    public Kind kind;
}

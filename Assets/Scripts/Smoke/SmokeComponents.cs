using Unity.Entities;
using Unity.Mathematics;

public enum SmokeLevel : byte { Sober, Level1, Level2, Level3 }

public struct SmokeComponent : IComponentData
{
    // Smoke center in world space.
    public float3 Position;
    // Detection radius for this smoke source.
    public float Radius;
    // Smoke level.
    public SmokeLevel Level;
    // Smoke amount.
    public int Amount;
    // Whether this smoke source is currently active for detection.
    public bool Active;
}

using Unity.Entities;
using Unity.Mathematics;


public struct PlayerComponent : IComponentData
{
    public float3 Position;
    public SmokeLevel CurrentHighestSmokeLevel;
    public SmokeLevel LastHighestSmokeLevel;
    public bool HasGasMask;
}

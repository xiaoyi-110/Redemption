using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;

[UpdateInGroup(typeof(LateSimulationSystemGroup))]
public partial class SmokeDetectionSystem : SystemBase
{
    protected override void OnUpdate()
    {
        var smokeEntities = SystemAPI.QueryBuilder().WithAll<SmokeComponent>().Build().ToEntityArray(Allocator.Temp);

        foreach (var playerRef in SystemAPI.Query<RefRW<PlayerComponent>>())
        {
            var player = playerRef.ValueRO;
            var playerPos = new float2(player.Position.x, player.Position.y);

            SmokeLevel highestLevel = SmokeLevel.Sober;

            for (int i = 0; i < smokeEntities.Length; i++)
            {
                SmokeComponent smoke = SystemAPI.GetComponent<SmokeComponent>(smokeEntities[i]);
                if (!smoke.Active || smoke.Amount <= 0)
                {
                    continue;
                }

                float2 smokePos = new float2(smoke.Position.x, smoke.Position.y);
                float radius = math.max(0f, smoke.Radius);
                if (math.distancesq(playerPos, smokePos) > radius * radius)
                {
                    continue;
                }

                if (smoke.Level > highestLevel)
                {
                    highestLevel = smoke.Level;
                    if (highestLevel == SmokeLevel.Level3)
                    {
                        break;
                    }
                }
            }

            var updated = playerRef.ValueRO;
            updated.LastHighestSmokeLevel = updated.CurrentHighestSmokeLevel;
            updated.CurrentHighestSmokeLevel = highestLevel;
            playerRef.ValueRW = updated;
        }

        smokeEntities.Dispose();
    }
}

using System.Collections.Generic;
using System.Linq;
using Unity.Entities;
using UnityEngine;

public class SmokeManager : MonoSingleton<SmokeManager>
{
    [Header("Smoke prefabs")]
    public GameObject soberParticlePrefab;
    public GameObject level1ParticlePrefab;
    public GameObject level2ParticlePrefab;
    public GameObject level3ParticlePrefab;

    [Header("Smoke detection settings")]
    public float smokeSourceRadius = 4f;
    public int initialSmokeAmount = 100;
    public CameraEffectsController cameraEffects;

    private PlayerController playerMono;
    private SmokeLevel lastPresentedSmokeLevel = SmokeLevel.Sober;

    [System.Serializable]
    public class SmokeArea
    {
        public GameObject smokeObject;
        public SmokeLevel level;
        public int amount = 100;
        public Unity.Entities.Entity entity;
    }

    [System.Serializable]
    public class TagLevelPair
    {
        public string tag;
        public SmokeLevel level;
    }

    [Header("Tag settings")]
    public List<TagLevelPair> tagLevelMap = new List<TagLevelPair>
    {
        new TagLevelPair { tag = "SoberSmoke", level = SmokeLevel.Sober },
        new TagLevelPair { tag = "Level1Smoke", level = SmokeLevel.Level1 },
        new TagLevelPair { tag = "Level2Smoke", level = SmokeLevel.Level2 },
        new TagLevelPair { tag = "Level3Smoke", level = SmokeLevel.Level3 }
    };

    public List<SmokeArea> activeSmoke = new List<SmokeArea>();

    private Unity.Entities.Entity playerEntity;

    private void Start()
    {
        playerMono = FindObjectOfType<PlayerController>();
        InitializePlayerEntity();
        InitializeSceneSmoke();
    }

    private void Update()
    {
        if (playerMono == null)
        {
            return;
        }

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null)
        {
            return;
        }

        var em = world.EntityManager;
        if (!em.Exists(playerEntity))
        {
            return;
        }

        var playerComp = em.GetComponentData<PlayerComponent>(playerEntity);
        playerComp.Position = playerMono.transform.position;
        playerComp.HasGasMask = PlayerEquipmentManager.Instance.EquippedMask;
        em.SetComponentData(playerEntity, playerComp);

        if (playerComp.CurrentHighestSmokeLevel != lastPresentedSmokeLevel)
        {
            HandleSmokeEffect(playerComp.CurrentHighestSmokeLevel);
            lastPresentedSmokeLevel = playerComp.CurrentHighestSmokeLevel;
        }
    }

    private void InitializePlayerEntity()
    {
        if (playerMono == null)
        {
            Debug.LogError("SmokeManager: Can't find PlayerController to initialize Player Entity.");
            return;
        }

        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        playerEntity = em.CreateEntity();
        em.AddComponentData(playerEntity, new PlayerComponent
        {
            Position = playerMono.transform.position,
            CurrentHighestSmokeLevel = SmokeLevel.Sober,
            LastHighestSmokeLevel = SmokeLevel.Sober,
            HasGasMask = false
        });
    }

    private void InitializeSceneSmoke()
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        foreach (var pair in tagLevelMap)
        {
            GameObject[] sceneSmokes = GameObject.FindGameObjectsWithTag(pair.tag);
            foreach (GameObject smokeObj in sceneSmokes)
            {
                Unity.Entities.Entity smokeEntity = em.CreateEntity();
                em.AddComponentData(smokeEntity, new SmokeComponent
                {
                    Position = smokeObj.transform.position,
                    Radius = smokeSourceRadius,
                    Level = pair.level,
                    Amount = initialSmokeAmount,
                    Active = true
                });

                activeSmoke.Add(new SmokeArea
                {
                    smokeObject = smokeObj,
                    level = pair.level,
                    amount = initialSmokeAmount,
                    entity = smokeEntity
                });
            }
        }
    }

    public void AddSmoke(Vector3 position, SmokeLevel level, int amount, Quaternion rotation = default)
    {
        var em = World.DefaultGameObjectInjectionWorld.EntityManager;

        SmokeArea existingSmoke = activeSmoke.Find(s => Vector3.Distance(s.smokeObject.transform.position, position) < 1f);

        if (existingSmoke != null)
        {
            existingSmoke.amount += amount;
            if (level > existingSmoke.level)
            {
                existingSmoke.level = level;
                existingSmoke.smokeObject.tag = GetTagFromLevel(level);
            }

            em.SetComponentData(existingSmoke.entity, new SmokeComponent
            {
                Position = existingSmoke.smokeObject.transform.position,
                Radius = smokeSourceRadius,
                Level = existingSmoke.level,
                Amount = existingSmoke.amount,
                Active = true
            });
        }
        else
        {
            GameObject prefab = GetParticlePrefab(level);
            GameObject particle = Instantiate(prefab, position, rotation);
            particle.tag = GetTagFromLevel(level);

            var smokeEntity = em.CreateEntity();
            em.AddComponentData(smokeEntity, new SmokeComponent
            {
                Position = position,
                Radius = smokeSourceRadius,
                Level = level,
                Amount = amount,
                Active = true
            });

            activeSmoke.Add(new SmokeArea
            {
                smokeObject = particle,
                level = level,
                amount = amount,
                entity = smokeEntity
            });

            var ps = particle.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
            }
        }
    }

    public void UpsertSmokeEntity(GameObject smokeObject, SmokeLevel level, int amount)
    {
        if (smokeObject == null)
        {
            return;
        }

        var world = World.DefaultGameObjectInjectionWorld;
        if (world == null)
        {
            return;
        }

        var em = world.EntityManager;
        SmokeArea existingSmoke = activeSmoke.Find(s => s.smokeObject == smokeObject);
        if (existingSmoke != null && em.Exists(existingSmoke.entity))
        {
            existingSmoke.level = level > existingSmoke.level ? level : existingSmoke.level;
            existingSmoke.amount = amount;

            em.SetComponentData(existingSmoke.entity, new SmokeComponent
            {
                Position = smokeObject.transform.position,
                Radius = smokeSourceRadius,
                Level = existingSmoke.level,
                Amount = existingSmoke.amount,
                Active = true
            });
            return;
        }

        var smokeEntity = em.CreateEntity();
        em.AddComponentData(smokeEntity, new SmokeComponent
        {
            Position = smokeObject.transform.position,
            Radius = smokeSourceRadius,
            Level = level,
            Amount = amount,
            Active = true
        });

        activeSmoke.Add(new SmokeArea
        {
            smokeObject = smokeObject,
            level = level,
            amount = amount,
            entity = smokeEntity
        });
    }

    public void HandleSmokeEffect(SmokeLevel newLevel)
    {
        bool hasMask = PlayerEquipmentManager.Instance.EquippedMask;

        var smokeSystem = SmokeSystem.Instance;
        if (smokeSystem != null)
        {
            smokeSystem.ApplySmokeLevel(ToSmokeSystemLevel(newLevel), hasMask);
            return;
        }

        if (playerMono == null || cameraEffects == null)
        {
            return;
        }

        switch (newLevel)
        {
            case SmokeLevel.Level2:
                if (!hasMask && !cameraEffects.isIllusion)
                {
                    cameraEffects.EnterIllusionWorld();
                }
                break;

            case SmokeLevel.Level1:
            case SmokeLevel.Sober:
                if (cameraEffects.isIllusion)
                {
                    cameraEffects.ReturnFromIllusionWorld();
                }
                break;

            case SmokeLevel.Level3:
                break;
        }
    }

    private static SmokeSystem.SmokeLevel ToSmokeSystemLevel(SmokeLevel level)
    {
        return level switch
        {
            SmokeLevel.Sober => SmokeSystem.SmokeLevel.Sober,
            SmokeLevel.Level1 => SmokeSystem.SmokeLevel.Level1,
            SmokeLevel.Level2 => SmokeSystem.SmokeLevel.Level2,
            SmokeLevel.Level3 => SmokeSystem.SmokeLevel.Level3,
            _ => SmokeSystem.SmokeLevel.Sober
        };
    }

    public string GetTagFromLevel(SmokeLevel level)
    {
        var pair = tagLevelMap.FirstOrDefault(p => p.level == level);
        return pair != null ? pair.tag : "Level1Smoke";
    }

    public SmokeLevel GetLevelFromTag(string tag)
    {
        var pair = tagLevelMap.FirstOrDefault(p => p.tag == tag);
        return pair != null ? pair.level : SmokeLevel.Level1;
    }

    public GameObject GetParticlePrefab(SmokeLevel level)
    {
        return level switch
        {
            SmokeLevel.Sober => soberParticlePrefab,
            SmokeLevel.Level1 => level1ParticlePrefab,
            SmokeLevel.Level2 => level2ParticlePrefab,
            SmokeLevel.Level3 => level3ParticlePrefab,
            _ => level1ParticlePrefab
        };
    }
}

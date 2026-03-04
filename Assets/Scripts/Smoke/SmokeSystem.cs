using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class SmokeSystem : MonoSingleton<SmokeSystem>
{
    public enum SmokeLevel { Sober, Level1, Level2, Level3 }

    [Header("Smoke prefabs")]
    public GameObject soberParticlePrefab;
    public GameObject level1ParticlePrefab;
    public GameObject level2ParticlePrefab;
    public GameObject level3ParticlePrefab;

    [Header("Smoke settings")]
    public float spreadInterval = 1.0f;
    public int initialSmokeAmount = 100;
    public CameraEffectsController cameraEffects;

    [System.Serializable]
    public class SmokeArea
    {
        public GameObject smokeObject;
        public SmokeLevel level;
        public int amount = 100;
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

    private void Start()
    {
        InitializeSceneSmoke();
    }

    private void InitializeSceneSmoke()
    {
        foreach (var pair in tagLevelMap)
        {
            GameObject[] sceneSmokes = GameObject.FindGameObjectsWithTag(pair.tag);
            foreach (GameObject smokeObj in sceneSmokes)
            {
                var smokeArea = new SmokeArea
                {
                    smokeObject = smokeObj,
                    level = pair.level,
                    amount = initialSmokeAmount
                };
                activeSmoke.Add(smokeArea);
                SmokeManager.Instance?.UpsertSmokeEntity(
                    smokeArea.smokeObject,
                    ToEcsSmokeLevel(smokeArea.level),
                    smokeArea.amount);
            }
        }
    }

    public void AddSmoke(Vector3 position, SmokeLevel level, int amount, Quaternion rotation = default)
    {
        SmokeArea existingSmoke = activeSmoke.Find(s => Vector3.Distance(s.smokeObject.transform.position, position) < 1.0f);
        if (existingSmoke != null)
        {
            existingSmoke.amount += amount;
            if (level > existingSmoke.level)
            {
                existingSmoke.level = level;
                existingSmoke.smokeObject.tag = GetTagFromLevel(level);
            }

            SmokeManager.Instance?.UpsertSmokeEntity(
                existingSmoke.smokeObject,
                ToEcsSmokeLevel(existingSmoke.level),
                existingSmoke.amount);
        }
        else
        {
            GameObject prefab = GetParticlePrefab(level);
            GameObject particle = Instantiate(prefab, position, rotation);
            particle.transform.position = position;
            particle.tag = GetTagFromLevel(level);

            var ps = particle.GetComponent<ParticleSystem>();
            if (ps != null)
            {
                ps.Play();
            }

            var smokeArea = new SmokeArea
            {
                smokeObject = particle,
                level = level,
                amount = amount
            };
            activeSmoke.Add(smokeArea);
            SmokeManager.Instance?.UpsertSmokeEntity(
                smokeArea.smokeObject,
                ToEcsSmokeLevel(smokeArea.level),
                smokeArea.amount);
        }
    }

    public void ApplySmokeLevel(SmokeLevel level, bool hasMask)
    {
        if (cameraEffects == null)
        {
            return;
        }

        switch (level)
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

    private string GetTagFromLevel(SmokeLevel level)
    {
        var pair = tagLevelMap.FirstOrDefault(p => p.level == level);
        return pair != null ? pair.tag : "Level1Smoke";
    }

    private GameObject GetParticlePrefab(SmokeLevel level)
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

    private static global::SmokeLevel ToEcsSmokeLevel(SmokeLevel level)
    {
        return level switch
        {
            SmokeLevel.Sober => global::SmokeLevel.Sober,
            SmokeLevel.Level1 => global::SmokeLevel.Level1,
            SmokeLevel.Level2 => global::SmokeLevel.Level2,
            SmokeLevel.Level3 => global::SmokeLevel.Level3,
            _ => global::SmokeLevel.Sober
        };
    }
}

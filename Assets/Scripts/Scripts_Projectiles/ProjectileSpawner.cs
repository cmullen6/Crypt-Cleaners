using System.Collections;
using System.Collections.Generic;
using UnityEngine;


public class ProjectileSpawner : MonoBehaviour
{
    [System.Serializable]
    public struct PatternAnimationEntry
    {
        public BulletPatternData pattern;
        public AnimationClip windupClip;
        public AnimationClip fireClip;
        public AnimationClip projectileClip;
        [Min(0f)] public float windupDelay;
    }

    [Header("Pattern Sequencing")]
    [SerializeField] private BulletPatternData[] patternSequence;
    private int currentPatternIndex = 0;

    [Header("References")]
    [SerializeField] private Transform firePoint;
    [SerializeField] private GameObject fallbackProjectilePrefab; // Used if a ScriptableObject prefab field is empty

    [Header("Automation Settings")]
    [SerializeField] private float attackInterval = 2.0f; // Make sure to have it at the very least match the duration of pattern.
                                                          // Any less will result in more than one of the same pattern in that duration

    [Header("Animation")]
    [SerializeField] private Animator attackAnimator;
    [SerializeField] private AnimationClip defaultWindupClip;
    [SerializeField] private AnimationClip defaultFireClip;
    [SerializeField] private AnimationClip defaultProjectileClip;
    [SerializeField, Min(0f)] private float defaultWindupDelay = 0f;
    [SerializeField] private List<PatternAnimationEntry> patternAnimations = new List<PatternAnimationEntry>();

    [Header("Audio")]
    [SerializeField] private AudioClip[] enemyAudioClips;

    private Coroutine activeSpiralRoutine; // Safety check to prevent multiple routines
    private Coroutine activeAttackRoutine;

    private void Start()
    {
        if (firePoint == null)
        {
            firePoint = transform;
        }

        if (patternSequence != null && patternSequence.Length > 0)
        {
            StartCoroutine(AutomatedSequenceRoutine());
        }
        else
        {
            Debug.LogWarning("No pattern sequence assigned to ProjectileSpawner!", this);
        }
    }

    private IEnumerator AutomatedSequenceRoutine()
    {

        yield return new WaitForSeconds(0.5f); // Initial startup delay

        while (true)
        {
            BulletPatternData currentPatternData = patternSequence[currentPatternIndex];

            if (currentPatternData != null)
            {

                ExecuteAttack(currentPatternData);

                // Checks index so it only plays sound at start of cycle
                if (currentPatternIndex == 0)
                {

                    // Plays enemy attack audio clip
                    if (enemyAudioClips != null && AudioManager.instance != null)
                    {

                        AudioManager.instance.RandomSoundFXPlay(enemyAudioClips, transform, 1f);

                    }

                }


            }

            // Advance index, looping back to the start when reaching the end of the array
            currentPatternIndex = (currentPatternIndex + 1) % patternSequence.Length;

            yield return new WaitForSeconds(attackInterval);
        }


    }

    public void ExecuteAttack(BulletPatternData patternData)
    {
        if (patternData == null) return;

        if (activeAttackRoutine != null)
        {
            StopCoroutine(activeAttackRoutine);
        }

        activeAttackRoutine = StartCoroutine(ExecuteAttackRoutine(patternData));
    }

    public void ExecuteAttack()
    {
        if (patternSequence != null && patternSequence.Length > 0)
        {

            ExecuteAttack(patternSequence[currentPatternIndex]);

        }
    }

    private IEnumerator ExecuteAttackRoutine(BulletPatternData patternData)
    {
        GetPatternClips(
            patternData,
            out AnimationClip windupClip,
            out AnimationClip fireClip,
            out _,
            out float windupDelay
        );

        if (windupClip != null)
        {
            PlayClipOnAnimator(attackAnimator, windupClip);
        }

        if (windupDelay > 0f)
        {
            yield return new WaitForSeconds(windupDelay);
        }

        if (fireClip != null)
        {
            PlayClipOnAnimator(attackAnimator, fireClip);
        }

        if (patternData is LinearPatternData linearData)
        {
            HandleLinear(linearData);
        }

        else if (patternData is RadialBurstPatternData radialData)
        {
            HandleRadialBurst(radialData);
        }
        else if (patternData is SpiralPatternData spiralData)
        {
            HandleSpiral(spiralData);
        }
        else if (patternData is SpreadPatternData spreadData)
        {
            HandleSpread(spreadData);
        }

        activeAttackRoutine = null;
    }

    // Helper to get the correct prefab from data, falling back if necessary
    private GameObject GetPrefabToSpawn(BulletPatternData data, GameObject specificPrefab = null)
    {
        if (specificPrefab != null) return specificPrefab;
        if (data != null && data.ProjectilePrefab != null) return data.ProjectilePrefab;
        return fallbackProjectilePrefab;
    }

    //---------------------------------
    // ANIMATION HELPERS
    //---------------------------------

    private bool TryGetAnimationEntry(BulletPatternData patternData, out PatternAnimationEntry entry)
    {
        if (patternData != null && patternAnimations != null)
        {
            for (int i = 0; i < patternAnimations.Count; i++)
            {
                if (patternAnimations[i].pattern == patternData)
                {
                    entry = patternAnimations[i];
                    return true;
                }
            }
        }

        entry = default;
        return false;
    }

    private void GetPatternClips(
        BulletPatternData patternData,
        out AnimationClip windupClip,
        out AnimationClip fireClip,
        out AnimationClip projectileClip,
        out float windupDelay)
    {
        windupClip = defaultWindupClip;
        fireClip = defaultFireClip;
        projectileClip = defaultProjectileClip;
        windupDelay = defaultWindupDelay;

        if (TryGetAnimationEntry(patternData, out PatternAnimationEntry entry))
        {
            if (entry.windupClip != null) windupClip = entry.windupClip;
            if (entry.fireClip != null) fireClip = entry.fireClip;
            if (entry.projectileClip != null) projectileClip = entry.projectileClip;
            if (entry.windupDelay > 0f) windupDelay = entry.windupDelay;
        }
    }

    private void PlayClipOnAnimator(Animator targetAnimator, AnimationClip clip)
    {
        if (targetAnimator == null || clip == null) return;

        if (targetAnimator.runtimeAnimatorController is AnimatorOverrideController overrideController)
        {
            overrideController[clip.name] = clip;
            targetAnimator.Play(clip.name, 0, 0f);
            return;
        }

        if (targetAnimator.runtimeAnimatorController != null)
        {
            var tempOverride = new AnimatorOverrideController(targetAnimator.runtimeAnimatorController);
            foreach (var animClip in tempOverride.animationClips)
            {
                tempOverride[animClip.name] = clip;
            }
            targetAnimator.runtimeAnimatorController = tempOverride;
            targetAnimator.Play(clip.name, 0, 0f);
        }
    }

    private void ApplyProjectileAnimation(GameObject spawnedProjectile, AnimationClip projectileClip)
    {
        if (spawnedProjectile == null || projectileClip == null) return;

        Animator projAnimator = spawnedProjectile.GetComponentInChildren<Animator>();
        if (projAnimator != null)
        {
            PlayClipOnAnimator(projAnimator, projectileClip);
        }
    }

    //--------------------------------- 
    // HANDLER METHODS
    //--------------------------------- 

    private void HandleLinear(LinearPatternData data)
    {
        StartCoroutine(FireLinearPatternRoutine(data));
    }

    private IEnumerator FireLinearPatternRoutine(LinearPatternData data)
    {
        int shotsToFire = data.isBurst ? Mathf.Max(1, data.burstCount) : 1;
        float delayBetweenShots = data.isBurst ? data.burstInterval : 0f;

        GetPatternClips(data, out _, out _, out AnimationClip projectileClip, out _);

        for (int i = 0; i < shotsToFire; i++)
        {
            GameObject prefabToUse = GetPrefabToSpawn(data);
            if (prefabToUse != null)
            {
                Vector2 direction = transform.up;
                float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
                Quaternion rotation = Quaternion.Euler(0, 0, angle);

                GameObject spawnedProjectile = Instantiate(prefabToUse, firePoint.position, rotation);

                // Apply scale
                spawnedProjectile.transform.localScale = Vector3.one * data.ProjectileScale;
                ApplyProjectileAnimation(spawnedProjectile, projectileClip);

                // Check if it's a standard projectile
                HazardProjectile hazard = spawnedProjectile.GetComponent<HazardProjectile>();
                if (hazard != null)
                {
                    hazard.Initialize(
                        direction,
                        data.ProjectileSpeed,
                        data.Damage,
                        data.IsPiercing,
                        data.IsReturning,
                        this.transform
                    );
                }
                else
                {
                    // Check if it's a Laser Hazard (Holy Barrier)
                    LaserHazard laser = spawnedProjectile.GetComponent<LaserHazard>();
                    if (laser != null)
                    {
                        laser.InitializeLaser(data);
                    }
                }
            }

            if (i < shotsToFire - 1 && delayBetweenShots > 0f)
            {
                yield return new WaitForSeconds(delayBetweenShots);
            }
        }
    }


    private void HandleRadialBurst(RadialBurstPatternData data)
    {
        int shotsToFire = data.isBurst ? Mathf.Max(1, data.burstCount) : 1;
        float delayBetweenShots = data.isBurst ? data.burstInterval : 0f;

        GameObject prefabToUse = GetPrefabToSpawn(data);
        if (prefabToUse == null) return;

        GetPatternClips(data, out _, out _, out AnimationClip projectileClip, out _);

        float angleStep = 360f / data.ProjectileCount;
        float currentAngle = 0f;

        for (int i = 0; i < data.ProjectileCount; i++)
        {
            float angleRad = currentAngle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            Quaternion rotation = Quaternion.Euler(0, 0, currentAngle);

            GameObject spawnedProjectile = Instantiate(prefabToUse, firePoint.position, rotation);
            ApplyProjectileAnimation(spawnedProjectile, projectileClip);

            HazardProjectile hazard = spawnedProjectile.GetComponent<HazardProjectile>();

            if (hazard != null)
            {
                hazard.Initialize(direction,
                data.ProjectileSpeed,
                data.Damage,
                false,
                false,
                null);
            }

            currentAngle += angleStep;
        }
    }

    private void HandleSpread(SpreadPatternData data)
    {
        GameObject prefabToUse = GetPrefabToSpawn(data);
        if (prefabToUse == null) return;

        GetPatternClips(data, out _, out _, out AnimationClip projectileClip, out _);

        float centerAngle = firePoint.eulerAngles.z;
        float startAngle = centerAngle - (data.SpreadAngle / 2f);
        float angleStep = data.ProjectileCount > 1 ? data.SpreadAngle / (data.ProjectileCount - 1) : 0f;

        for (int i = 0; i < data.ProjectileCount; i++)
        {
            float currentAngle = startAngle + (angleStep * i);
            float angleRad = currentAngle * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angleRad), Mathf.Sin(angleRad));
            Quaternion rotation = Quaternion.Euler(0, 0, currentAngle);

            GameObject spawnedProjectile = Instantiate(prefabToUse, firePoint.position, rotation);

            // Apply scale
            spawnedProjectile.transform.localScale = Vector3.one * data.ProjectileScale;
            ApplyProjectileAnimation(spawnedProjectile, projectileClip);

            HazardProjectile hazard = spawnedProjectile.GetComponent<HazardProjectile>();

            if (hazard != null)
            {
                // Now correctly passes the Speed, Damage, and flags from SpreadPatternData
                hazard.Initialize(
                    direction,
                    data.ProjectileSpeed,
                    data.Damage,
                    data.IsPiercing,
                    false,
                    null
                );
            }
        }
    }

    private void HandleSpiral(SpiralPatternData data)
    {
        // If a spiral is already running, stop it so they don't overlap
        if (activeSpiralRoutine != null)
        {
            StopCoroutine(activeSpiralRoutine);
        }

        activeSpiralRoutine = StartCoroutine(RunSpiral(data));
    }

    private IEnumerator RunSpiral(BulletPatternData basePattern)
    {
        // Cast base pattern to SpiralPatternData so we can access spiral properties
        if (basePattern is not SpiralPatternData pattern) yield break;

        float elapsed = 0f;
        float currentAngle = 0f;

        float fireInterval = Mathf.Max(
            0.01f,
            pattern.FireInterval
        );

        while (elapsed < pattern.Duration)
        {
            float radians = currentAngle * Mathf.Deg2Rad;

            Vector2 direction = new Vector2(
                Mathf.Cos(radians),
                Mathf.Sin(radians)
            );

            SpawnProjectile(
                direction,
                4f,
                pattern.Damage,
                pattern
            );

            currentAngle += pattern.SpiralRotation;

            yield return new WaitForSeconds(fireInterval);

            elapsed += fireInterval;
        }

        activeSpiralRoutine = null;
    }

    // Helper method to handle the actual instantiation using multi-prefab system
    private void SpawnProjectile(Vector2 direction, float speed, int damage, BulletPatternData patternData)
    {
        GameObject prefabToUse = GetPrefabToSpawn(patternData);
        if (prefabToUse == null) return;

        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        Quaternion rotation = Quaternion.Euler(0, 0, angle);

        GameObject spawnedProjectile = Instantiate(prefabToUse, firePoint.position, rotation);

        GetPatternClips(patternData, out _, out _, out AnimationClip projectileClip, out _);
        ApplyProjectileAnimation(spawnedProjectile, projectileClip);

        HazardProjectile hazard = spawnedProjectile.GetComponent<HazardProjectile>();

        if (hazard != null)
        {
            hazard.Initialize(direction, speed, damage);
        }
    }
}

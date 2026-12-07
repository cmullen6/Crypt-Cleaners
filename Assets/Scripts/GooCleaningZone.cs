using UnityEngine;

[RequireComponent(typeof(BoxCollider2D))]
public class GooCleaningZone : MonoBehaviour
{
    private BoxCollider2D boxCollider;
    private ParticleSystem dirtyParticle;
    private ParticleSystem clearingParticle;

    private ParticleSystem.EmissionModule dirtEmission;
    private ParticleSystem.EmissionModule clearingEmission;

    private float initialDirtRate = 6f;
    private bool clearingEffectTriggered = false;
    private bool isCleaned = false;

    void Awake()
    {
        boxCollider = GetComponent<BoxCollider2D>();
        if (boxCollider == null)
        {
            Debug.LogError("[GooCleaningZone] Missing BoxCollider2D component!", this);
            return;
        }

        // --- 1. DIRTY PARTICLE SETUP (Full Box Volume) ---
        GameObject dirtObj = new GameObject("DirtyParticle");
        dirtObj.transform.SetParent(transform);
        dirtObj.transform.localPosition = boxCollider.offset;
        dirtObj.transform.localRotation = Quaternion.identity;
        dirtObj.transform.localScale = Vector3.one;

        dirtyParticle = dirtObj.AddComponent<ParticleSystem>();
        var dirtMain = dirtyParticle.main;
        dirtMain.startColor = new Color(0.8f, 0.55f, 1f, 0.85f);
        dirtMain.startSize = new ParticleSystem.MinMaxCurve(0.10f, 0.28f);
        dirtMain.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.015f);
        dirtMain.startLifetime = 2.0f;
        dirtMain.gravityModifier = -0.005f;
        dirtMain.simulationSpace = ParticleSystemSimulationSpace.World;
        dirtMain.maxParticles = 10;

        dirtEmission = dirtyParticle.emission;
        dirtEmission.rateOverTime = initialDirtRate;

        var dirtShape = dirtyParticle.shape;
        dirtShape.shapeType = ParticleSystemShapeType.Box;
        dirtShape.scale = new Vector3(boxCollider.size.x, boxCollider.size.y, 1f);

        var dirtNoise = dirtyParticle.noise;
        dirtNoise.enabled = true;
        dirtNoise.strength = 0.2f;
        dirtNoise.frequency = 0.4f;
        dirtNoise.scrollSpeed = 0.2f;

        var dirtRenderer = dirtObj.GetComponent<ParticleSystemRenderer>();
        Material gooMat = Resources.Load<Material>("Mat_Goo_Surface");
        dirtRenderer.material = gooMat != null ? gooMat : new Material(Shader.Find("Sprites/Default"));
        dirtRenderer.sortingOrder = 5;

        // --- 2. SECOND SET / CLEARING PARTICLE SETUP ---
        GameObject clearingObj = new GameObject("ClearingParticle");
        clearingObj.transform.SetParent(transform);
        clearingObj.transform.localPosition = boxCollider.offset;
        clearingObj.transform.localRotation = Quaternion.identity;
        clearingObj.transform.localScale = Vector3.one;

        clearingParticle = clearingObj.AddComponent<ParticleSystem>();
        var clearingMain = clearingParticle.main;
        clearingMain.startColor = new Color(1.0f, 0.9f, 1.0f, 0.9f);
        clearingMain.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.35f);
        clearingMain.startSpeed = new ParticleSystem.MinMaxCurve(0.005f, 0.015f);
        clearingMain.startLifetime = 4.0f;
        clearingMain.gravityModifier = -0.0005f;
        clearingMain.simulationSpace = ParticleSystemSimulationSpace.World;
        clearingMain.maxParticles = 5;

        clearingEmission = clearingParticle.emission;
        clearingEmission.rateOverTime = initialDirtRate;
        clearingEmission.enabled = false; // Disabled until triggered at 50% progress

        var clearingShape = clearingParticle.shape;
        clearingShape.shapeType = ParticleSystemShapeType.Box;
        clearingShape.scale = new Vector3(boxCollider.size.x, boxCollider.size.y, 1f);

        var clearingNoise = clearingParticle.noise;
        clearingNoise.enabled = true;
        clearingNoise.strength = 0.2f;
        clearingNoise.frequency = 0.4f;
        clearingNoise.scrollSpeed = 0.2f;

        var clearingRenderer = clearingObj.GetComponent<ParticleSystemRenderer>();
        clearingRenderer.material = dirtRenderer.material;
        clearingRenderer.sortingOrder = 6;
    }

    void Start()
    {
        if (dirtyParticle != null) dirtyParticle.Play();
        if (clearingParticle != null) clearingParticle.Stop();
    }

    public void UpdateCleaningProgress(float progress)
    {
        if (isCleaned) return;

        // Gradually lower emission rate down to zero for the first set
        dirtEmission.rateOverTime = Mathf.Lerp(initialDirtRate, 0f, progress);

        // Trigger the second set of white particles at 50% progress
        if (progress >= 0.5f && !clearingEffectTriggered)
        {
            clearingEffectTriggered = true;
            if (clearingParticle != null)
            {
                clearingEmission.enabled = true;
                clearingParticle.Play();
            }
        }
    }

    public void FinishCleaning()
    {
        if (isCleaned) return;
        isCleaned = true;

        // Instantly kill and clear both particle systems so nothing lingers
        if (dirtyParticle != null)
        {
            dirtEmission.enabled = false;
            dirtyParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            dirtyParticle.Clear(true);
        }

        if (clearingParticle != null)
        {
            clearingEmission.enabled = false;
            clearingParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            clearingParticle.Clear(true);
        }
    }
}
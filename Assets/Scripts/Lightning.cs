using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Light))]
public class Lightning : MonoBehaviour
{
    [Header("Timing")]
    [Tooltip("Minimum delay between lightning strikes in seconds.")]
    [Min(0f)]
    public float minimumDelay = 4f;

    [Tooltip("Maximum delay between lightning strikes in seconds.")]
    [Min(0f)]
    public float maximumDelay = 10f;

    [Header("Flash")]
    [Tooltip("How many flashes make up each lightning strike.")]
    [Min(1)]
    public int flashesPerStrike = 2;

    [Tooltip("How long each flash lasts in seconds.")]
    [Min(0.01f)]
    public float flashDuration = 0.08f;

    [Tooltip("Delay between flashes in the same strike in seconds.")]
    [Min(0f)]
    public float delayBetweenFlashes = 0.06f;

    [Tooltip("Multiplier applied to the light's normal intensity during a flash.")]
    [Min(0f)]
    public float intensityMultiplier = 4f;

    private Light lightningLight;
    private float originalIntensity;
    private bool originalEnabled;
    private Coroutine lightningRoutine;

    private void Awake()
    {
        lightningLight = GetComponent<Light>();
        originalIntensity = lightningLight.intensity;
        originalEnabled = lightningLight.enabled;
    }

    private void OnEnable()
    {
        lightningRoutine = StartCoroutine(FlashPeriodically());
    }

    private void OnDisable()
    {
        if (lightningRoutine != null)
        {
            StopCoroutine(lightningRoutine);
            lightningRoutine = null;
        }

        RestoreLightState();
    }

    private IEnumerator FlashPeriodically()
    {
        while (true)
        {
            float delay = Random.Range(Mathf.Min(minimumDelay, maximumDelay), Mathf.Max(minimumDelay, maximumDelay));
            yield return new WaitForSeconds(delay);

            for (int flash = 0; flash < Mathf.Max(1, flashesPerStrike); flash++)
            {
                lightningLight.enabled = true;
                lightningLight.intensity = originalIntensity * intensityMultiplier;
                yield return new WaitForSeconds(flashDuration);

                RestoreLightState();

                if (flash < flashesPerStrike - 1)
                {
                    yield return new WaitForSeconds(delayBetweenFlashes);
                }
            }
        }
    }

    private void RestoreLightState()
    {
        lightningLight.intensity = originalIntensity;
        lightningLight.enabled = originalEnabled;
    }
}
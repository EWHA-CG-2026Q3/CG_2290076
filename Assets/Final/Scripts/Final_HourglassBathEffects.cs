using UnityEngine;
using UnityEngine.VFX;

[DisallowMultipleComponent]
public sealed class Final_HourglassBathEffects : MonoBehaviour
{
    static readonly int EmissionColor = Shader.PropertyToID("_EmissionColor");

    [SerializeField] Light redLight;
    [SerializeField] Light blueLight;
    [SerializeField] VisualEffect hotEffect;
    [SerializeField] ParticleSystem coldSnow;
    [SerializeField] Renderer[] sandRenderers;
    [SerializeField, ColorUsage(false, true)] Color hotEmission = new(1.65f, 0.16f, 0.065f);
    [SerializeField, ColorUsage(false, true)] Color coldEmission = new(0.11f, 0.58f, 1.6f);

    enum Phase { Off, Hot, Cold }

    MaterialPropertyBlock sandProperties;
    Phase? currentPhase;

    public void SetPhase(float progress, bool startsInverted)
    {
        if (!isActiveAndEnabled) return;

        // The outgoing bath stays active until the hourglass reaches the opposite orientation.
        bool inverted = progress >= 1f ? !startsInverted : startsInverted;
        ApplyPhase(inverted ? Phase.Cold : Phase.Hot);
    }

    public void StopEffects() => ApplyPhase(Phase.Off);

    void OnDisable() => StopEffects();

    void ApplyPhase(Phase phase)
    {
        if (currentPhase == phase) return;
        currentPhase = phase;

        if (redLight) redLight.enabled = phase == Phase.Hot;
        if (blueLight) blueLight.enabled = phase == Phase.Cold;

        // Clear the outgoing effect before activating the incoming effect.
        if (phase != Phase.Hot) SetEffectActive(hotEffect, false);
        if (phase != Phase.Cold) SetSnowActive(false);
        if (phase == Phase.Hot) SetEffectActive(hotEffect, true);
        if (phase == Phase.Cold) SetSnowActive(true);

        if (sandRenderers == null) return;
        Color emission = phase == Phase.Hot ? hotEmission : phase == Phase.Cold ? coldEmission : Color.black;
        sandProperties ??= new MaterialPropertyBlock();
        foreach (Renderer sand in sandRenderers)
        {
            if (!sand) continue;
            sand.GetPropertyBlock(sandProperties);
            sandProperties.SetColor(EmissionColor, emission);
            sand.SetPropertyBlock(sandProperties);
        }
    }

    void SetSnowActive(bool active)
    {
        if (!coldSnow || coldSnow.gameObject.activeSelf == active) return;
        if (!active) coldSnow.Stop(false, ParticleSystemStopBehavior.StopEmittingAndClear);
        coldSnow.gameObject.SetActive(active);
        if (active) coldSnow.Play(false);
    }

    static void SetEffectActive(VisualEffect effect, bool active)
    {
        if (!effect || effect.gameObject.activeSelf == active) return;
        effect.gameObject.SetActive(active);
        if (active) effect.Reinit();
    }
}

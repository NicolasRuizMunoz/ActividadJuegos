// Assets/Scenes/Scripts/World/DayNightManager.cs
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DayNightManager : MonoBehaviour
{
    public static DayNightManager Instance { get; private set; }
    public static bool IsNight { get; private set; }

    [Header("Scene Refs")]
    [SerializeField] private Transform backgroundRoot; // tu GameObject "background"

    [Header("Timing (seconds)")]
    [SerializeField] private float dayDuration = 30f;
    [SerializeField] private float nightDuration = 20f;
    [SerializeField] private float transitionDuration = 2.5f;

    [Header("Colors")]
    [SerializeField] private Color dayTint = Color.white;
    [SerializeField] private Color nightTint = new Color(0.35f, 0.40f, 0.55f, 1f);

    public event Action<bool> OnIsNightChanged; // true = night

    private readonly List<SpriteRenderer> _bgSprites = new List<SpriteRenderer>();

    void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (!backgroundRoot) Debug.LogWarning("[DayNightManager] Falta backgroundRoot");

        _bgSprites.Clear();
        if (backgroundRoot)
        {
            backgroundRoot.GetComponentsInChildren(true, _bgSprites);
        }
    }

    void Start()
    {
        // Inicia en “día”
        IsNight = false;
        ApplyTintImmediate(dayTint);
        StartCoroutine(CycleRoutine());
    }

    private IEnumerator CycleRoutine()
    {
        while (true)
        {
            // DÍA estable
            yield return new WaitForSeconds(dayDuration);

            // Transición a NOCHE
            yield return LerpTint(dayTint, nightTint, transitionDuration);
            SetNight(true);

            // NOCHE estable
            yield return new WaitForSeconds(nightDuration);

            // Transición a DÍA
            yield return LerpTint(nightTint, dayTint, transitionDuration);
            SetNight(false);
        }
    }

    private void SetNight(bool value)
    {
        if (IsNight == value) return;
        IsNight = value;
        OnIsNightChanged?.Invoke(IsNight);
    }

    private void ApplyTintImmediate(Color c)
    {
        for (int i = 0; i < _bgSprites.Count; i++)
            if (_bgSprites[i]) _bgSprites[i].color = c;
    }

    private IEnumerator LerpTint(Color from, Color to, float t)
    {
        if (t <= 0f) { ApplyTintImmediate(to); yield break; }
        float elapsed = 0f;
        while (elapsed < t)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / t);
            Color c = Color.Lerp(from, to, u);
            for (int i = 0; i < _bgSprites.Count; i++)
                if (_bgSprites[i]) _bgSprites[i].color = c;
            yield return null;
        }
        ApplyTintImmediate(to);
    }
}

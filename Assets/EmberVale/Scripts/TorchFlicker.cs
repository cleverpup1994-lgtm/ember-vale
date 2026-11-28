using UnityEngine;

/// <summary>Organic torch/candle flicker for point lights.</summary>
[RequireComponent(typeof(Light))]
public class TorchFlicker : MonoBehaviour
{
    public float amount = 0.35f;
    public float speed = 7f;
    Light l;
    float baseIntensity, seed;

    void Awake()
    {
        l = GetComponent<Light>();
        baseIntensity = l.intensity;
        seed = Random.value * 100f;
    }

    void Update()
    {
        float n = Mathf.PerlinNoise(seed, Time.time * speed) - 0.5f;
        l.intensity = baseIntensity * (1f + n * 2f * amount);
    }
}

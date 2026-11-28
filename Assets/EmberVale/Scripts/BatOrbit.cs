using UnityEngine;

/// <summary>Ambient creature: circles a point with a wobble (bats over the village, the forest...).</summary>
public class BatOrbit : MonoBehaviour
{
    public Vector3 center;
    public float radius = 8f;
    public float height = 9f;
    public float speed = 0.6f;
    float phase, wobble;

    void Start()
    {
        phase = Random.value * Mathf.PI * 2f;
        wobble = Random.Range(0.5f, 1.5f);
    }

    void Update()
    {
        float a = phase + Time.time * speed;
        Vector3 pos = center + new Vector3(Mathf.Cos(a) * radius, height + Mathf.Sin(Time.time * wobble * 2f) * 1.2f, Mathf.Sin(a) * radius);
        Vector3 vel = pos - transform.position;
        transform.position = pos;
        if (vel.sqrMagnitude > 0.0001f) transform.rotation = Quaternion.LookRotation(vel.normalized);
    }
}

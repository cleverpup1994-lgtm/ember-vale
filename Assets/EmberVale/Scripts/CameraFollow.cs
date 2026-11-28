using UnityEngine;

/// <summary>Smooth follow camera with screen shake. Cutscenes take over by setting Overridden.</summary>
public class CameraFollow : MonoBehaviour
{
    public Transform target;
    public Vector3 offset = new Vector3(0f, 7f, -9f);
    public float smooth = 6f;

    public static bool Overridden;
    static Transform bossFocus;
    public static void SetFocus(Transform t) { bossFocus = t; }
    static float shakeUntil;
    static float shakeMag;

    public static void Shake(float seconds, float magnitude)
    {
        shakeUntil = Time.time + seconds;
        shakeMag = magnitude;
    }

    void Awake()
    {
        Overridden = false;
        shakeUntil = 0f;
        bossFocus = null;
    }

    void Start()
    {
        if (!target)
        {
            var p = GameObject.FindWithTag("Player");
            if (p) target = p.transform;
        }
        if (target) transform.position = target.position + offset;
    }

    void LateUpdate()
    {
        if (!Overridden && target)
        {
            Vector3 basePos = target.position;
            Vector3 look = target.position + Vector3.up * 1.2f;
            float mult = 1f;
            if (bossFocus)
            {
                Vector3 b = bossFocus.position;
                b.y = target.position.y;
                basePos = Vector3.Lerp(target.position, b, 0.38f);
                look = basePos + Vector3.up * 2.5f;
                mult = 1.4f;
            }
            Vector3 desired = basePos + offset * mult;
            float k = 1f - Mathf.Exp(-smooth * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, k);
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(look - transform.position), bossFocus ? k : 1f);
        }
        if (Time.time < shakeUntil) transform.position += Random.insideUnitSphere * shakeMag;
    }
}

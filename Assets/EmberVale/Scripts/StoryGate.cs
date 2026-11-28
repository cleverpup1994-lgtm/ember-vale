using System.Collections;
using UnityEngine;

/// <summary>A magic barrier that blocks progress until a story event opens it.</summary>
public class StoryGate : MonoBehaviour
{
    [TextArea] public string lockedMessage = "A shimmering barrier blocks the path. Speak with the Elder first.";
    [TextArea] public string openMessage = "The barrier fades. The forest path is open.";
    public float warnDistance = 4f;
    public GameObject beacon;
    [TextArea] public string openObjective = "Head north through the village gate";

    Transform player;
    float nextWarn;
    bool opening;

    void Start()
    {
        var p = GameObject.FindWithTag("Player");
        if (p) player = p.transform;
    }

    void Update()
    {
        if (opening || !player) return;
        if (Vector3.Distance(player.position, transform.position) < warnDistance && Time.time > nextWarn)
        {
            StoryUI.I.Caption(lockedMessage, 3f);
            nextWarn = Time.time + 4f;
        }
    }

    public void Open()
    {
        if (opening) return;
        opening = true;
        StartCoroutine(OpenRoutine());
    }

    IEnumerator OpenRoutine()
    {
        StoryUI.I.Caption(openMessage, 3.5f);
        StoryUI.I.Objective(openObjective);
        if (beacon) beacon.SetActive(true);
        CameraFollow.Shake(0.4f, 0.08f);
        Vector3 s0 = transform.localScale;
        float t = 0f;
        while (t < 1.2f)
        {
            t += Time.deltaTime;
            transform.localScale = Vector3.Lerp(s0, new Vector3(s0.x, 0.01f, s0.z), t / 1.2f);
            yield return null;
        }
        gameObject.SetActive(false);
    }
}

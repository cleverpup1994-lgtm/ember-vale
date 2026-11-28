using UnityEngine;

/// <summary>Small wrapper over Animator: cross-fades between named states and handles one-shot actions (attacks, hits).</summary>
public class CharacterAnim : MonoBehaviour
{
    public Animator animator;
    string current;
    float lockedUntil;
    bool dead;

    bool Has(string state) => animator && animator.HasState(0, Animator.StringToHash(state));

    public void Loop(string state, float fade = 0.15f)
    {
        if (dead || Time.time < lockedUntil || current == state || !Has(state)) return;
        animator.CrossFadeInFixedTime(state, fade);
        current = state;
    }

    public void OneShot(string state, float lockSeconds, float fade = 0.08f)
    {
        if (dead || !Has(state)) return;
        animator.CrossFadeInFixedTime(state, fade, 0, 0f);
        current = state;
        lockedUntil = Time.time + lockSeconds;
    }

    public void Die(string state = "Death")
    {
        if (dead || !Has(state)) return;
        animator.CrossFadeInFixedTime(state, 0.1f, 0, 0f);
        current = state;
        dead = true;
    }

    public bool Busy => Time.time < lockedUntil;
}

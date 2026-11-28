using UnityEngine;

/// <summary>Dragon fire projectile. Simple distance hit-test keeps it independent of physics layers.</summary>
public class Fireball : MonoBehaviour
{
    Vector3 dir;
    float speed, damage;
    Transform player;
    PlayerCombat pc;
    float life = 6f;

    public void Init(Vector3 d, float s, float dmg, Transform p, PlayerCombat c)
    {
        dir = d; speed = s; damage = dmg; player = p; pc = c;
    }

    void Update()
    {
        transform.position += dir * speed * Time.deltaTime;
        life -= Time.deltaTime;
        if (life <= 0f || transform.position.y < -1f) { Destroy(gameObject); return; }
        if (player && Vector3.Distance(transform.position, player.position + Vector3.up * 0.5f) < 1.3f)
        {
            if (pc) pc.TakeDamage(damage);
            Destroy(gameObject);
        }
    }
}

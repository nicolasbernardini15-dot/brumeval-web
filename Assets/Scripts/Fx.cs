using UnityEngine;

namespace Brumeval
{
    /// Petits effets : textes flottants, ondes de choc, projectiles, pièges.
    public static class Fx
    {
        public static void Text(Vector2 pos, string s, Color c, float size = 0.36f)
        {
            var tm = Art.WorldText(null, s, c, size, new Vector3(pos.x + Random.Range(-0.2f, 0.2f), pos.y + 0.6f, 0));
            tm.gameObject.AddComponent<Floater>();
        }

        public static void Ring(Vector2 pos, float radius, Color c, float life)
        {
            var go = new GameObject("onde");
            go.transform.position = pos;
            go.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            sr.color = c;
            sr.sortingOrder = 5;
            go.AddComponent<Fader>().life = life;
        }
    }

    public class Floater : MonoBehaviour
    {
        float t;
        TextMesh tm;

        void Awake() { tm = GetComponent<TextMesh>(); }

        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 1.2f;
            var c = tm.color;
            c.a = Mathf.Clamp01(1.6f - t * 2f);
            tm.color = c;
            if (t > 0.8f) Destroy(gameObject);
        }
    }

    public class Fader : MonoBehaviour
    {
        public float life = 0.3f;
        float t, a0 = -1f;
        SpriteRenderer sr;

        void Update()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (a0 < 0f) a0 = sr.color.a;
            t += Time.deltaTime;
            var c = sr.color;
            c.a = a0 * Mathf.Clamp01(1f - t / life);
            sr.color = c;
            if (t >= life) Destroy(gameObject);
        }
    }

    public class Projectile : MonoBehaviour
    {
        Actor src, tgt;
        float mult, explode, slow;

        public static void Spawn(Actor src, Actor tgt, float mult, Color color, float explode = 0f, float slow = 0f)
        {
            var go = new GameObject("projectile");
            go.transform.position = src.Pos;
            go.transform.localScale = Vector3.one * 0.35f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_projectile", Shape.Disc, Color.white, false);
            sr.color = color;
            sr.sortingOrder = 5500;
            var p = go.AddComponent<Projectile>();
            p.src = src; p.tgt = tgt; p.mult = mult; p.explode = explode; p.slow = slow;
        }

        void Update()
        {
            if (src == null || tgt == null || tgt.dead) { Destroy(gameObject); return; }
            Vector2 pos = transform.position;
            Vector2 to = tgt.Pos - pos;
            float step = 11f * Time.deltaTime;
            if (to.magnitude <= step + 0.2f)
            {
                var g = Game.I;
                Vector2 hit = tgt.Pos;
                g.Damage(src, tgt, mult);
                if (slow > 0f) tgt.slowUntil = Time.time + slow;
                if (explode > 0f)
                {
                    foreach (var f in g.Foes(src))
                        if (f != tgt && (f.Pos - hit).magnitude <= explode) g.Damage(src, f, mult * 0.7f);
                    Fx.Ring(hit, explode, new Color(1f, 0.6f, 0.3f, 0.5f), 0.3f);
                }
                Destroy(gameObject);
                return;
            }
            transform.position = pos + to.normalized * step;
        }
    }

    public class Trap : MonoBehaviour
    {
        Actor src;
        float mult, radius, stun, dieAt;

        public static void Spawn(Actor src, float mult, float radius, float stun)
        {
            var go = new GameObject("piege");
            go.transform.position = src.Pos;
            go.transform.localScale = Vector3.one * 0.6f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_piege", Shape.Diamond, new Color(0.8f, 0.7f, 0.3f));
            sr.sortingOrder = 6;
            var t = go.AddComponent<Trap>();
            t.src = src; t.mult = mult; t.radius = radius; t.stun = stun; t.dieAt = Time.time + 20f;
        }

        void Update()
        {
            if (src == null || Time.time > dieAt) { Destroy(gameObject); return; }
            var g = Game.I;
            Vector2 pos = transform.position;
            var foes = g.Foes(src);
            bool triggered = false;
            foreach (var f in foes) if ((f.Pos - pos).magnitude <= 0.9f) { triggered = true; break; }
            if (!triggered) return;
            foreach (var f in foes)
            {
                if ((f.Pos - pos).magnitude > radius) continue;
                g.Damage(src, f, mult);
                f.stunUntil = Time.time + stun;
            }
            Fx.Ring(pos, radius, new Color(1f, 0.8f, 0.3f, 0.5f), 0.35f);
            Destroy(gameObject);
        }
    }
}

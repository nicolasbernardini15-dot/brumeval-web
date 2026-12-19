using UnityEngine;

namespace Brumeval
{
    /// Petits effets : textes flottants, ondes de choc, annonces d'attaque au sol, pièces, projectiles, pièges.
    public static class Fx
    {
        const int GroundOrder = 5;          // au-dessus de la carte peinte, sous les personnages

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
            sr.sortingOrder = GroundOrder;
            go.AddComponent<Fader>().life = life;
        }

        /// Annonce d'une attaque de zone : contour rouge à la taille réelle du coup, qui se remplit
        /// depuis le centre pendant « life » secondes. Le coup tombe quand la zone est pleine.
        public static void Zone(Vector2 pos, float radius, float life)
        {
            var go = new GameObject("annonce zone");
            go.transform.position = pos;

            var edge = new GameObject("contour");
            edge.transform.SetParent(go.transform, false);
            // Dans l'image d'anneau, le trait est à 0,4 unité du centre.
            edge.transform.localScale = Vector3.one * (radius / 0.4f);
            var er = edge.AddComponent<SpriteRenderer>();
            er.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            er.color = new Color(1f, 0.25f, 0.15f, 0.9f);
            er.sortingOrder = GroundOrder + 1;

            var fill = new GameObject("remplissage");
            fill.transform.SetParent(go.transform, false);
            var fr = fill.AddComponent<SpriteRenderer>();
            fr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            fr.color = new Color(1f, 0.2f, 0.1f, 0.6f);
            fr.sortingOrder = GroundOrder;

            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.grow = fill.transform;
            t.growSize = radius * 2f;
        }

        /// Annonce d'une charge : bande rouge au sol entre deux points, de plus en plus vive.
        public static void Line(Vector2 from, Vector2 to, float width, float life)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.0001f) return;
            var go = new GameObject("annonce charge");
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(d.magnitude, width, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.White;
            sr.color = new Color(1f, 0.2f, 0.12f, 0.55f);
            sr.sortingOrder = GroundOrder;
            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.pulse = sr;
        }

        /// Petite pluie de pièces dorées quand un monstre lâche de l'or.
        public static void Coins(Vector2 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("piece");
                go.transform.position = pos + Random.insideUnitCircle * 0.15f;
                go.transform.localScale = Vector3.one * 0.17f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Art.Get("fx_piece", Shape.Disc, new Color(1f, 0.82f, 0.25f), false);
                sr.sortingOrder = 5600;
                go.AddComponent<Coin>().vel = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(2.6f, 4.6f));
            }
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

    /// Annonce au sol : dure « life » secondes puis disparaît. Le temps ne s'écoule pas pendant un menu
    /// ou un dialogue, pour rester calé sur l'attaque du monstre.
    public class Telegraph : MonoBehaviour
    {
        public float life = 0.9f;
        public Transform grow;          // remplissage qui grandit jusqu'à growSize
        public float growSize = 1f;
        public SpriteRenderer pulse;    // bande dont l'opacité monte
        float t, a0 = -1f;

        void Update()
        {
            var g = Game.I;
            if (g == null || !g.modal) t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            if (grow != null) grow.localScale = Vector3.one * Mathf.Lerp(growSize * 0.15f, growSize, k);
            if (pulse != null)
            {
                if (a0 < 0f) a0 = pulse.color.a;
                var c = pulse.color;
                c.a = a0 * Mathf.Lerp(0.45f, 1f, k);
                pulse.color = c;
            }
            if (t >= life) Destroy(gameObject);
        }
    }

    /// Pièce qui saute et retombe (décor seulement : l'or est déjà compté).
    public class Coin : MonoBehaviour
    {
        public Vector2 vel;
        const float Life = 0.55f, Gravity = 13f;
        float t;
        SpriteRenderer sr;

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        void Update()
        {
            t += Time.deltaTime;
            vel.y -= Gravity * Time.deltaTime;
            transform.position += new Vector3(vel.x, vel.y, 0f) * Time.deltaTime;
            if (sr != null)
            {
                var c = sr.color;
                c.a = Mathf.Clamp01((Life - t) / 0.2f);
                sr.color = c;
            }
            if (t >= Life) Destroy(gameObject);
        }
    }

    public class Projectile : MonoBehaviour
    {
        Actor src, tgt;
        float mult, explode, slow;
        string hitSfx;                  // bruitage de l'impact (celui de la classe du tireur)

        public static void Spawn(Actor src, Actor tgt, float mult, Color color, float explode = 0f, float slow = 0f, string hitSfx = Database.SfxHit)
        {
            var go = new GameObject("projectile");
            go.transform.position = src.Pos;
            go.transform.localScale = Vector3.one * 0.35f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_projectile", Shape.Disc, Color.white, false);
            sr.color = color;
            sr.sortingOrder = 5500;
            var p = go.AddComponent<Projectile>();
            p.src = src; p.tgt = tgt; p.mult = mult; p.explode = explode; p.slow = slow; p.hitSfx = hitSfx;
        }

        void Update()
        {
            if (src == null || tgt == null || tgt.dead) { Destroy(gameObject); return; }
            var g = Game.I;
            if (g == null || g.modal) return;           // en pause pendant un menu ou un dialogue
            Vector2 pos = transform.position;
            Vector2 to = tgt.Pos - pos;
            float step = 11f * Time.deltaTime;
            if (to.magnitude <= step + 0.2f)
            {
                Vector2 hit = tgt.Pos;
                g.Damage(src, tgt, mult, hitSfx);
                if (slow > 0f) tgt.slowUntil = Time.time + slow;
                if (explode > 0f)
                {
                    var foes = g.Foes(src);
                    for (int i = 0; i < foes.Count; i++)
                    {
                        var f = foes[i];
                        if (f != tgt && !f.dead && (f.Pos - hit).magnitude <= explode) g.Damage(src, f, mult * 0.7f);
                    }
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
            for (int i = 0; i < foes.Count; i++)
                if (!foes[i].dead && (foes[i].Pos - pos).magnitude <= 0.9f) { triggered = true; break; }
            if (!triggered) return;
            g.CombatSfx(Database.SfxTrapBoom, null, src);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f.dead || (f.Pos - pos).magnitude > radius) continue;
                g.Damage(src, f, mult);
                f.stunUntil = Time.time + stun;
            }
            Fx.Ring(pos, radius, new Color(1f, 0.8f, 0.3f, 0.5f), 0.35f);
            Destroy(gameObject);
        }
    }
}

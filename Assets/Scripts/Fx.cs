using UnityEngine;

namespace Brumeval
{
    /// Petits effets : textes flottants, ondes de choc, annonces d'attaque au sol, pièces, projectiles, pièges.
    public static class Fx
    {
        public const int GroundOrder = 5;   // au-dessus de la carte peinte, sous les personnages
        // Couleurs des annonces des sorts du groupe (les annonces rouges sont celles des monstres).
        static readonly Color AllyEdge = new Color(1f, 0.85f, 0.4f, 0.9f);
        static readonly Color AllyFill = new Color(1f, 0.8f, 0.35f, 0.4f);
        const int SlashSegs = 11;           // petits traits du croissant d'un coup de mêlée
        const float SlashLife = 0.22f;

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

        /// Annonce d'une attaque de zone : contour à la taille réelle du coup, qui se remplit depuis le centre
        /// pendant « life » secondes. Le coup tombe quand la zone est pleine. Rouge pour un monstre (danger) ;
        /// « ally » : doré, pour un sort du groupe (le joueur ne doit pas le prendre pour une attaque à fuir).
        public static void Zone(Vector2 pos, float radius, float life, bool ally = false)
        {
            var go = new GameObject("annonce zone");
            go.transform.position = pos;

            var edge = new GameObject("contour");
            edge.transform.SetParent(go.transform, false);
            // Dans l'image d'anneau, le trait est à 0,4 unité du centre.
            edge.transform.localScale = Vector3.one * (radius / 0.4f);
            var er = edge.AddComponent<SpriteRenderer>();
            er.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            er.color = ally ? AllyEdge : new Color(1f, 0.25f, 0.15f, 0.9f);
            er.sortingOrder = GroundOrder + 1;

            var fill = new GameObject("remplissage");
            fill.transform.SetParent(go.transform, false);
            var fr = fill.AddComponent<SpriteRenderer>();
            fr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            fr.color = ally ? AllyFill : new Color(1f, 0.2f, 0.1f, 0.6f);
            fr.sortingOrder = GroundOrder;

            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.grow = fill.transform;
            t.growSize = radius * 2f;
        }

        /// Annonce d'une charge ou d'un tir en ligne : bande au sol entre deux points, de plus en plus vive.
        /// Rouge pour un monstre, dorée (« ally ») pour un sort du groupe.
        public static void Line(Vector2 from, Vector2 to, float width, float life, bool ally = false)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.0001f) return;
            var go = new GameObject("annonce ligne");
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(d.magnitude, width, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.White;
            sr.color = ally ? AllyFill : new Color(1f, 0.2f, 0.12f, 0.55f);
            sr.sortingOrder = GroundOrder;
            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.pulse = sr;
        }

        /// Éclair d'un tir en ligne : bande claire qui s'efface en « life » secondes.
        public static void Beam(Vector2 from, Vector2 to, float width, Color c, float life)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.0001f) return;
            var go = new GameObject("rayon");
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(d.magnitude, width, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.White;
            sr.color = c;
            sr.sortingOrder = 5500;
            go.AddComponent<Fader>().life = life;
        }

        /// Image fantôme d'une lame : une barre fine, tournée de « angle » degrés, qui s'efface en « life » secondes.
        public static void Ghost(Vector2 pos, float angle, float length, float width, Color c, float life, int order)
        {
            var go = new GameObject("fantome");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            go.transform.localScale = new Vector3(length, width, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.White;
            sr.color = c;
            sr.sortingOrder = order;
            go.AddComponent<Fader>().life = life;
        }

        /// Trace d'un coup de mêlée : un croissant lumineux sur l'arc du coup, fait de petits traits tangents. Le
        /// début de l'arc s'efface plus vite que la fin, ce qui donne l'impression d'un balayage rapide de la lame.
        /// On la voit même quand le coup part dans le vide.
        public static void Slash(Vector2 pos, Vector2 dir, float reach, float arcDeg, Color c)
        {
            float mid = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float r = reach * 0.78f;
            float segLen = r * arcDeg * Mathf.Deg2Rad / (SlashSegs - 1) * 1.35f;
            for (int i = 0; i < SlashSegs; i++)
            {
                float k = i / (float)(SlashSegs - 1);                       // 0 = début du coup, 1 = fin
                float ang = mid + (k - 0.5f) * arcDeg;
                float rad = ang * Mathf.Deg2Rad;
                Vector2 o = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                float bell = 1f - Mathf.Abs(k - 0.5f) * 2f;                 // plus épais au milieu du croissant
                float width = 0.07f + 0.13f * bell;
                float life = SlashLife * (0.55f + 0.9f * k);
                // Halo de la couleur de la classe, puis cœur blanc plus fin par-dessus.
                Ghost(pos + o * r, ang + 90f, segLen, width * 1.9f, new Color(c.r, c.g, c.b, 0.45f + 0.3f * bell), life, 5500);
                Ghost(pos + o * r, ang + 90f, segLen, width, new Color(1f, 1f, 1f, 0.7f + 0.3f * bell), life, 5501);
            }
            // Éclat au bout de la lame.
            float endRad = (mid + arcDeg * 0.5f) * Mathf.Deg2Rad;
            Vector2 tip = pos + new Vector2(Mathf.Cos(endRad), Mathf.Sin(endRad)) * r;
            var go = new GameObject("eclat");
            go.transform.position = tip;
            go.transform.localScale = Vector3.one * 0.55f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            sr.color = new Color(1f, 1f, 1f, 0.8f);
            sr.sortingOrder = 5502;
            go.AddComponent<Fader>().life = SlashLife;
        }

        /// Grain de poussière projeté : il file dans la direction « vel » en s'effaçant.
        public static void Dust(Vector2 pos, Vector2 vel, Color c)
        {
            var go = new GameObject("poussiere");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.22f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            sr.color = c;
            sr.sortingOrder = GroundOrder + 1;
            go.AddComponent<Drift>().vel = vel;
        }

        /// Vrai si « p » est sur la bande qui part de « from » dans la direction « dir » (normalisée), longue de
        /// « length » et large de 2 x « halfWidth ».
        public static bool OnLine(Vector2 from, Vector2 dir, float length, Vector2 p, float halfWidth)
        {
            Vector2 rel = p - from;
            float along = Vector2.Dot(rel, dir);
            if (along < 0f || along > length) return false;
            return (rel - dir * along).sqrMagnitude <= halfWidth * halfWidth;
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

    /// Grain de poussière : avance tout droit en ralentissant et s'efface.
    public class Drift : MonoBehaviour
    {
        public Vector2 vel;
        const float Life = 0.3f;
        float t, a0 = -1f;
        SpriteRenderer sr;

        void Update()
        {
            if (sr == null) sr = GetComponent<SpriteRenderer>();
            if (a0 < 0f) a0 = sr.color.a;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(1f - t / Life);
            transform.position += new Vector3(vel.x, vel.y, 0f) * (Time.deltaTime * k);
            var c = sr.color;
            c.a = a0 * k;
            sr.color = c;
            if (t >= Life) Destroy(gameObject);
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
        int skill = -1;                 // compétence du tireur qui a lancé ce tir (-1 : aucune), pour ses PM et son XP
        int pierce;                     // nombre d'ennemis touchés en plus, sur la ligne derrière la cible
        Vector2 from;
        // Tir sans cible (coup de base tiré dans le vide) : il file tout droit sur « reach » cases et touche le
        // premier ennemi qu'il croise.
        bool free;
        Vector2 dir;
        float reach;
        const float Speed = 11f, FreeHit = 0.45f;

        public static Projectile Spawn(Actor src, Actor tgt, float mult, Color color, float explode = 0f, float slow = 0f, string hitSfx = Database.SfxHit, int skill = -1, int pierce = 0)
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
            p.skill = skill; p.pierce = pierce; p.from = src.Pos;
            return p;
        }

        /// Tir dans une direction, sans cible : il part quand même (le joueur voit son coup), et touche le premier
        /// ennemi sur sa route.
        public static void SpawnFree(Actor src, Vector2 dir, float reach, float mult, Color color, string hitSfx, int skill, int pierce)
        {
            var p = Spawn(src, null, mult, color, 0f, 0f, hitSfx, skill, pierce);
            p.free = true;
            p.dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            p.reach = reach;
        }

        void Update()
        {
            var g = Game.I;
            if (free && tgt == null)
            {
                if (src == null || g == null) { Destroy(gameObject); return; }
                if (g.modal) return;
                Vector2 at = transform.position;
                at += dir * (Speed * Time.deltaTime);
                transform.position = at;
                // Premier ennemi croisé : il devient la cible, et le tir se termine comme un tir normal.
                var all = g.Foes(src);
                for (int i = 0; i < all.Count; i++)
                {
                    var f = all[i];
                    if (f != null && !f.dead && (f.Pos - at).sqrMagnitude <= FreeHit * FreeHit) { tgt = f; break; }
                }
                // Rien touché : le tir s'arrête au bout de sa portée, ou contre les arbres du bord de carte.
                if (tgt == null && ((at - from).magnitude >= reach || World.CellAt(at) == '#')) Destroy(gameObject);
                return;
            }
            if (src == null || tgt == null || tgt.dead) { Destroy(gameObject); return; }
            if (g == null || g.modal) return;           // en pause pendant un menu ou un dialogue
            Vector2 pos = transform.position;
            Vector2 to = tgt.Pos - pos;
            float step = Speed * Time.deltaTime;
            if (to.magnitude <= step + 0.2f)
            {
                Vector2 hit = tgt.Pos;
                float dealt = g.Damage(src, tgt, mult, hitSfx);
                int hits = dealt > 0f ? 1 : 0;
                if (slow > 0f) tgt.Slow(slow);
                if (explode > 0f || pierce > 0)
                {
                    // Tir qui traverse : les ennemis sur la ligne, derrière la cible, prennent le coup entier.
                    // Explosion : les voisins prennent 70 %. Un même ennemi ne prend pas les deux.
                    Vector2 dir = hit - from;
                    if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
                    dir.Normalize();
                    int left = pierce;
                    var foes = g.Foes(src);
                    for (int i = 0; i < foes.Count; i++)
                    {
                        var f = foes[i];
                        if (f == null || f == tgt || f.dead) continue;
                        if (left > 0 && Fx.OnLine(hit, dir, Database.PierceLength, f.Pos, Database.PierceHalfWidth))
                        {
                            left--;
                            if (g.Damage(src, f, mult) > 0f) hits++;
                        }
                        else if (explode > 0f && (f.Pos - hit).magnitude <= explode)
                        {
                            if (g.Damage(src, f, mult * Database.SplashMult) > 0f) hits++;
                        }
                    }
                    if (explode > 0f) Fx.Ring(hit, explode, new Color(1f, 0.6f, 0.3f, 0.5f), 0.3f);
                    if (pierce > 0) Fx.Beam(hit, hit + dir * Database.PierceLength, 0.12f, new Color(1f, 1f, 0.85f, 0.7f), 0.18f);
                }
                if (skill >= 0) src.ProjectileLanded(skill, tgt, hit, dealt, hits);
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
        int skill = -1;                 // compétence qui a posé le piège, pour son XP
        string map;

        public static void Spawn(Actor src, Vector2 pos, float mult, float radius, float stun, int skill)
        {
            var go = new GameObject("piege");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.6f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_piege", Shape.Diamond, new Color(0.8f, 0.7f, 0.3f));
            sr.sortingOrder = 6;
            var t = go.AddComponent<Trap>();
            t.src = src; t.mult = mult; t.radius = radius; t.stun = stun; t.dieAt = Time.time + 20f;
            t.skill = skill; t.map = Game.I.mapId;
        }

        void Update()
        {
            var g = Game.I;
            // Un piège ne suit pas le groupe sur une autre carte.
            if (src == null || g == null || g.mapId != map || Time.time > dieAt) { Destroy(gameObject); return; }
            Vector2 pos = transform.position;
            var foes = g.Foes(src);
            bool triggered = false;
            for (int i = 0; i < foes.Count; i++)
                if (!foes[i].dead && (foes[i].Pos - pos).magnitude <= 0.9f) { triggered = true; break; }
            if (!triggered) return;
            g.CombatSfx(Database.SfxTrapBoom, null, src);
            int hits = 0;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f.dead || (f.Pos - pos).magnitude > radius) continue;
                if (g.Damage(src, f, mult) > 0f) hits++;
                f.Stun(stun);
            }
            Fx.Ring(pos, radius, new Color(1f, 0.8f, 0.3f, 0.5f), 0.35f);
            if (skill >= 0) src.AwardUse(skill, hits, false);
            Destroy(gameObject);
        }
    }

    /// Zone au sol qui dure : sol brûlant (blesse les ennemis), dôme (protège et soigne le groupe, ralentit les
    /// ennemis). Elle agit toutes les « ZoneTick » secondes ; le temps ne s'écoule pas pendant un menu.
    public class GroundArea : MonoBehaviour
    {
        const float FadeOut = 0.4f;

        Actor src;
        float radius, life, t, tickT;
        float dmg;          // dégâts par seconde, en x l'attaque du lanceur
        float healPct;      // soin des alliés par seconde, en part de leurs PV max
        float slowK = 1f;   // vitesse des ennemis dans la zone (1 = pas de ralentissement)
        float guard;        // part des dégâts évitée par les alliés dans la zone
        string map;
        SpriteRenderer fill, edge;
        float fillA, edgeA;

        public static void Spawn(Actor src, Vector2 pos, float radius, float life, Color color, float dmgPerSec, float healPctPerSec = 0f, float slowFactor = 1f, float guard = 0f)
        {
            var go = new GameObject("zone au sol");
            go.transform.position = pos;
            var a = go.AddComponent<GroundArea>();
            a.src = src; a.radius = radius; a.life = Mathf.Max(0.1f, life);
            a.dmg = dmgPerSec; a.healPct = healPctPerSec; a.slowK = slowFactor; a.guard = guard;
            a.map = Game.I.mapId;

            var f = new GameObject("fond");
            f.transform.SetParent(go.transform, false);
            f.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            a.fill = f.AddComponent<SpriteRenderer>();
            a.fill.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            a.fill.color = color;
            a.fill.sortingOrder = Fx.GroundOrder;
            a.fillA = color.a;

            var e = new GameObject("contour");
            e.transform.SetParent(go.transform, false);
            e.transform.localScale = Vector3.one * (radius / 0.4f);     // trait de l'anneau à 0,4 unité du centre
            a.edge = e.AddComponent<SpriteRenderer>();
            a.edge.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            a.edgeA = Mathf.Min(1f, color.a * 1.6f);
            a.edge.color = new Color(color.r, color.g, color.b, a.edgeA);
            a.edge.sortingOrder = Fx.GroundOrder + 1;
        }

        void Update()
        {
            var g = Game.I;
            // Le lanceur n'existe plus (nouvelle partie, retour au titre) ou le groupe a changé de carte.
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal) return;
            t += Time.deltaTime;
            tickT += Time.deltaTime;
            if (tickT >= Database.ZoneTick)
            {
                tickT -= Database.ZoneTick;
                Pulse(g);
            }
            float k = Mathf.Clamp01((life - t) / FadeOut);
            var c = fill.color; c.a = fillA * k; fill.color = c;
            c = edge.color; c.a = edgeA * k; edge.color = c;
            if (t >= life) Destroy(gameObject);
        }

        void Pulse(Game g)
        {
            Vector2 pos = transform.position;
            float r2 = radius * radius, step = Database.ZoneTick;
            var foes = g.Foes(src);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead || (f.Pos - pos).sqrMagnitude > r2) continue;
                if (dmg > 0f) g.Damage(src, f, dmg * step, Database.SfxHit, true);
                if (slowK < 1f) f.Slow(step + 0.2f, slowK);
            }
            if (healPct <= 0f && guard <= 0f) return;
            var allies = g.party;
            for (int i = 0; i < allies.Count; i++)
            {
                var p = allies[i];
                if (p == null || p.dead || (p.Pos - pos).sqrMagnitude > r2) continue;
                if (healPct > 0f) p.Heal(p.maxHp * healPct * step, false);
                if (guard > 0f) p.Guard(step + 0.2f, guard);
            }
        }
    }

    /// Impact de zone annoncé (Chute d'étoile) : un cercle doré se remplit pendant « delay » secondes, puis tout
    /// ennemi resté dedans prend le coup. Peut laisser un sol brûlant.
    public class DelayedBlast : MonoBehaviour
    {
        Actor src;
        int skill;
        float radius, delay, power, burn, burnTime, t;
        string map;

        public static void Spawn(Actor src, int skill, Vector2 pos, float radius, float delay, float power, float burn, float burnTime)
        {
            var go = new GameObject("impact annonce");
            go.transform.position = pos;
            var b = go.AddComponent<DelayedBlast>();
            b.src = src; b.skill = skill; b.radius = radius; b.delay = delay; b.power = power; b.burn = burn; b.burnTime = burnTime;
            b.map = Game.I.mapId;
            Fx.Zone(pos, radius, delay, true);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal) return;
            t += Time.deltaTime;
            if (t < delay) return;

            Vector2 pos = transform.position;
            int hits = 0;
            var foes = g.Foes(src);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead || (f.Pos - pos).magnitude > radius) continue;
                if (g.Damage(src, f, power) > 0f) hits++;
            }
            Fx.Ring(pos, radius, new Color(1f, 0.85f, 0.5f, 0.7f), 0.45f);
            Fx.Ring(pos, radius * 0.5f, new Color(1f, 1f, 1f, 0.8f), 0.2f);
            g.Shake(0.22f);
            if (burn > 0f && burnTime > 0f) GroundArea.Spawn(src, pos, radius, burnTime, new Color(1f, 0.45f, 0.15f, 0.35f), burn);
            if (skill >= 0) src.AwardUse(skill, hits, false);
            Destroy(gameObject);
        }
    }
}

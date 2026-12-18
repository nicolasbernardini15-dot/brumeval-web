using System.Collections;
using UnityEngine;

namespace Brumeval
{
    public enum Team { Party, Enemy }

    /// Un combattant : héros du groupe ou monstre.
    public class Actor : MonoBehaviour
    {
        public string displayName;
        public Team team;
        public ClassDef cls;
        public MonsterDef mob;
        public int level = 1, xp, skillPoints;
        public int[] skillLv = new int[0];
        public int[] aiMode = new int[0];        // 0 = Normal, 1 = Élevé, 2 = Off
        public float[] cdReady = new float[0];
        public string weaponId = "", armorId = "";
        public float hp, maxHp, mp, maxMp, atk, def, crit, speed, range, interval;
        public bool dead, nextCrit;
        public float stunUntil, slowUntil, atkBuffUntil, critBuffUntil, vulnUntil, tauntUntil, shield;
        public Actor tauntBy, target;
        public Vector2 home;

        SpriteRenderer sr, ring;
        Sprite[] dirSprites;          // bas, haut, gauche, droite
        bool flipWhenRight;           // monstres dessinés tournés vers la gauche
        Vector2 facing = Vector2.down;
        float halfH = 0.45f;
        GameObject bar;
        Transform barFill;
        float nextAttack, respawnAt, wanderUntil, nextAiSkill, nextSpecial, flashUntil;
        Vector2 wanderDir;
        bool casting;

        public Vector2 Pos { get { return transform.position; } }

        // ------------------------------------------------------------------ création

        static Actor Create(string name, Team team, Color color, float scale, string spriteId)
        {
            var go = new GameObject(name);
            var a = go.AddComponent<Actor>();
            a.displayName = name;
            a.team = team;
            a.sr = go.AddComponent<SpriteRenderer>();
            a.sr.sprite = Art.Get(spriteId, Shape.Disc, color);
            go.transform.localScale = Vector3.one * scale;

            a.bar = new GameObject("barre");
            a.bar.transform.SetParent(go.transform, false);
            a.bar.transform.localPosition = new Vector3(0, 0.68f, 0);
            var bg = a.bar.AddComponent<SpriteRenderer>();
            bg.sprite = Art.White;
            bg.color = new Color(0, 0, 0, 0.7f);
            bg.sortingOrder = 5800;
            a.bar.transform.localScale = new Vector3(0.9f, 0.1f, 1f);
            var fill = new GameObject("pv");
            fill.transform.SetParent(a.bar.transform, false);
            var fs = fill.AddComponent<SpriteRenderer>();
            fs.sprite = Art.White;
            fs.color = team == Team.Party ? new Color(0.35f, 0.85f, 0.45f) : new Color(0.9f, 0.3f, 0.3f);
            fs.sortingOrder = 5801;
            a.barFill = fill.transform;

            // Anneau au sol : vert sous le héros contrôlé, rouge sous sa cible (comme dans Inotia).
            var rg = new GameObject("anneau");
            rg.transform.SetParent(go.transform, false);
            rg.transform.localPosition = new Vector3(0, -0.38f, 0);
            rg.transform.localScale = new Vector3(1.15f, 0.55f, 1f);
            a.ring = rg.AddComponent<SpriteRenderer>();
            a.ring.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            a.ring.sortingOrder = 4;
            a.ring.enabled = false;
            return a;
        }

        public static Actor CreateHero(ClassDef c, string name)
        {
            var a = Create(name, Team.Party, c.color, 0.9f, "heros_" + c.id);
            a.cls = c;
            var sheet = Art.Sheet("heros_" + c.id, 1.7f);
            if (sheet != null) a.UseArt(sheet, null, 0.62f);
            int n = c.skills.Length;
            a.skillLv = new int[n];
            a.aiMode = new int[n];
            a.cdReady = new float[n];
            for (int i = 0; i < n; i++) a.skillLv[i] = 1;
            a.Recompute(true);
            return a;
        }

        public static Actor CreateMob(MonsterDef m, Vector2 pos)
        {
            var a = Create(m.name, Team.Enemy, m.color, m.scale, "monstre_" + m.id);
            a.mob = m;
            var art = Art.Single("monstre_" + m.id, 1.9f * m.scale);
            if (art != null) a.UseArt(null, art, 0.36f * 1.9f * m.scale);
            a.home = pos;
            a.transform.position = pos;
            a.nextSpecial = 4f;
            a.Recompute(true);
            if (m.boss) Art.WorldText(a.transform, m.name, new Color(1f, 0.85f, 0.6f), 0.2f, new Vector3(0, a.halfH + 0.4f, 0));
            return a;
        }

        /// Remplace la forme provisoire par l'illustration et recale barre de vie et anneau.
        void UseArt(Sprite[] sheet, Sprite single, float half)
        {
            transform.localScale = Vector3.one;
            dirSprites = sheet;
            if (sheet != null) sr.sprite = sheet[0];
            else { sr.sprite = single; flipWhenRight = true; }
            halfH = half;
            bar.transform.localPosition = new Vector3(0, half + 0.12f, 0);
            ring.transform.localPosition = new Vector3(0, -half * 0.75f, 0);
            float rw = Mathf.Max(1.1f, half * 1.6f);
            ring.transform.localScale = new Vector3(rw, rw * 0.48f, 1f);
        }

        public int SkillLevel(string id)
        {
            if (cls == null) return 0;
            for (int i = 0; i < cls.skills.Length; i++)
                if (cls.skills[i].id == id) return skillLv[i];
            return 0;
        }

        public void Recompute(bool full)
        {
            if (cls != null)
            {
                int l = level - 1;
                maxHp = cls.hp + cls.hpLv * l;
                maxMp = cls.mp + cls.mpLv * l;
                atk = cls.atk + cls.atkLv * l;
                def = cls.def + cls.defLv * l;
                var w = Database.Item(weaponId);
                if (w != null) atk += w.atk;
                var ar = Database.Item(armorId);
                if (ar != null) def += ar.def;
                int cl = SkillLevel("coups_critiques");
                crit = cls.crit + (cl > 0 ? 0.07f + 0.03f * cl : 0f);
                speed = cls.speed; range = cls.range; interval = cls.interval;
            }
            else
            {
                maxHp = mob.hp; maxMp = 0; atk = mob.atk; def = mob.def; crit = 0.03f;
                speed = mob.speed; range = mob.range; interval = mob.interval;
            }
            if (full) { hp = maxHp; mp = maxMp; }
            else { hp = Mathf.Min(hp, maxHp); mp = Mathf.Min(mp, maxMp); }
        }

        // ------------------------------------------------------------------ boucle

        void Update()
        {
            var g = Game.I;
            if (g == null || g.modal || !g.started) return;

            if (dead)
            {
                if (team == Team.Enemy && !mob.boss && Time.time >= respawnAt) Respawn();
                return;
            }

            if (team == Team.Party) mp = Mathf.Min(maxMp, mp + maxMp * 0.012f * Time.deltaTime);
            if (Time.time < stunUntil || casting) return;

            if (team == Team.Enemy) EnemyThink();
            else if (g.Leader == this) LeaderThink();
            else FollowerThink();
        }

        void LateUpdate()
        {
            sr.sortingOrder = 2000 - Mathf.RoundToInt(transform.position.y * 10f);
            if (target != null && !target.dead && (target.Pos - Pos).sqrMagnitude < range * range * 1.6f) facing = (target.Pos - Pos).normalized;
            if (dirSprites != null)
            {
                int d = Mathf.Abs(facing.x) > Mathf.Abs(facing.y) ? (facing.x < 0 ? 2 : 3) : (facing.y > 0 ? 1 : 0);
                sr.sprite = dirSprites[d];
            }
            else if (flipWhenRight) sr.flipX = facing.x > 0.05f;
            if (!dead && !casting) sr.color = Time.time < flashUntil ? new Color(1f, 0.45f, 0.45f) : Color.white;
            float r = maxHp > 0 ? Mathf.Clamp01(hp / maxHp) : 0f;
            barFill.localScale = new Vector3(r, 1f, 1f);
            barFill.localPosition = new Vector3(-0.5f + r * 0.5f, 0, 0);
            bar.SetActive(!dead && (team == Team.Party || hp < maxHp));

            var L = Game.I != null ? Game.I.Leader : null;
            bool isLeader = L == this;
            bool isTarget = L != null && L.target == this;
            ring.enabled = !dead && (isLeader || isTarget);
            ring.color = isLeader ? new Color(0.4f, 1f, 0.5f, 0.9f) : new Color(1f, 0.35f, 0.3f, 0.9f);
        }

        public void Move(Vector2 dir, float mult = 1f)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            if (mult > 0.4f) facing = dir;
            float s = speed * mult * (Time.time < slowUntil ? 0.5f : 1f) * Time.deltaTime;
            Vector2 p = Pos;
            Vector2 nx = new Vector2(p.x + dir.x * s, p.y);
            if (World.Walkable(nx, 0.28f)) p = nx;
            Vector2 ny = new Vector2(p.x, p.y + dir.y * s);
            if (World.Walkable(ny, 0.28f)) p = ny;
            transform.position = p;
        }

        void MoveToward(Vector2 dest, float mult = 1f)
        {
            Vector2 before = Pos;
            Vector2 dir = dest - before;
            if (dir.sqrMagnitude < 0.0004f) return;
            dir.Normalize();
            Move(dir, mult);
            // Coincé contre un obstacle : on glisse sur le côté.
            if ((Pos - before).sqrMagnitude < 0.000001f) Move(new Vector2(-dir.y, dir.x), mult);
        }

        void LeaderThink()
        {
            var g = Game.I;
            Vector2 m = g.hud.joy + InputBridge.KeyboardMove();
            Move(m);
            target = g.Nearest(this, 7f);
            if (g.hud.attackHeld || InputBridge.Held(GKey.Attack)) BasicAttack(target);
        }

        void FollowerThink()
        {
            var g = Game.I;
            var leader = g.Leader;
            float dl = (leader.Pos - Pos).magnitude;
            if (dl > 9f)
            {
                transform.position = leader.Pos + new Vector2(0.5f, -0.5f);
                return;
            }

            Actor foe = g.Nearest(this, 6f);
            if (foe != null && (foe.Pos - leader.Pos).magnitude > 8f) foe = null;
            AiSkills(foe);

            if (foe != null)
            {
                target = foe;
                float d = (foe.Pos - Pos).magnitude;
                if (d > range * 0.9f) MoveToward(foe.Pos);
                else BasicAttack(foe);
            }
            else
            {
                target = null;
                int idx = g.party.IndexOf(this);
                Vector2 slot = leader.Pos + new Vector2(idx % 2 == 0 ? -0.9f : 0.9f, -0.8f);
                if ((slot - Pos).magnitude > 0.5f && dl > 1.3f) MoveToward(slot);
            }
        }

        void AiSkills(Actor foe)
        {
            if (Time.time < nextAiSkill) return;
            nextAiSkill = Time.time + 0.5f;
            var g = Game.I;
            for (int i = 0; i < cls.skills.Length; i++)
            {
                var s = cls.skills[i];
                if (s.kind == SkillKind.Passive || aiMode[i] == 2) continue;
                if (Time.time < cdReady[i] || mp < s.mp) continue;
                bool high = aiMode[i] == 1;
                bool use = false;
                switch (s.kind)
                {
                    case SkillKind.Heal:
                        var low = g.MostWounded();
                        use = low != null && low.hp / low.maxHp < (high ? 0.8f : 0.55f);
                        break;
                    case SkillKind.BuffAtk: use = foe != null && Time.time > atkBuffUntil && (high || Random.value < 0.5f); break;
                    case SkillKind.BuffCrit: use = foe != null && Time.time > critBuffUntil && (high || Random.value < 0.5f); break;
                    case SkillKind.Shield: use = foe != null && shield <= 0f && (high || hp < maxHp * 0.6f); break;
                    case SkillKind.Taunt:
                        if (foe != null)
                            foreach (var e in g.Foes(this))
                                if (e.target != null && e.target != this) { use = true; break; }
                        break;
                    case SkillKind.MeleeArea:
                        use = foe != null && (foe.Pos - Pos).magnitude <= s.radius && (high || Random.value < 0.4f);
                        break;
                    case SkillKind.Trap:
                        use = foe != null && (foe.Pos - Pos).magnitude < 3f && (high || Random.value < 0.3f);
                        break;
                    default:
                        use = foe != null && (foe.Pos - Pos).magnitude <= Mathf.Max(s.range, range) && (high || Random.value < 0.4f);
                        break;
                }
                if (use && UseSkill(i)) return;
            }
        }

        void EnemyThink()
        {
            var g = Game.I;
            if (Time.time < tauntUntil && tauntBy != null && !tauntBy.dead) target = tauntBy;
            if (target != null && (target.dead || (target.Pos - Pos).magnitude > 11f)) target = null;
            if ((Pos - home).magnitude > 13f) target = null;
            if (target == null) target = g.Nearest(this, mob.aggro);

            if (target == null)
            {
                if ((home - Pos).magnitude > 3f)
                {
                    MoveToward(home);
                    hp = Mathf.Min(maxHp, hp + maxHp * 0.2f * Time.deltaTime);
                }
                else
                {
                    if (Time.time > wanderUntil)
                    {
                        wanderUntil = Time.time + Random.Range(1.5f, 3.5f);
                        wanderDir = Random.value < 0.5f ? Vector2.zero : Random.insideUnitCircle.normalized;
                    }
                    Move(wanderDir, 0.35f);
                }
                return;
            }

            // On évite que les monstres s'empilent.
            foreach (var o in g.mobs)
            {
                if (o == this || o.dead) continue;
                Vector2 away = Pos - o.Pos;
                if (away.sqrMagnitude < 0.36f && away.sqrMagnitude > 0.0001f) Move(away.normalized, 0.5f);
            }

            float d = (target.Pos - Pos).magnitude;
            if (mob.boss && Time.time > nextSpecial && d < 4f)
            {
                nextSpecial = Time.time + 6f;
                StartCoroutine(BossSlam());
                return;
            }
            if (d > range) MoveToward(target.Pos);
            else BasicAttack(target);
        }

        /// Attaque spéciale du boss : le sol rougit, puis tout ce qui reste dans la zone prend le coup.
        IEnumerator BossSlam()
        {
            casting = true;
            const float radius = 2.4f;
            sr.color = new Color(1f, 0.6f, 0.3f);
            Fx.Ring(Pos, radius, new Color(1f, 0.25f, 0.15f, 0.55f), 0.9f);
            yield return new WaitForSeconds(0.9f);
            if (!dead)
            {
                foreach (var f in Game.I.Foes(this))
                    if ((f.Pos - Pos).magnitude <= radius) Game.I.Damage(this, f, 1.7f);
                Fx.Ring(Pos, radius, new Color(1f, 1f, 1f, 0.6f), 0.25f);
            }
            casting = false;
        }

        // ------------------------------------------------------------------ combat

        public void BasicAttack(Actor t)
        {
            if (t == null || t.dead || Time.time < nextAttack) return;
            if ((t.Pos - Pos).magnitude > range + 0.25f) return;
            nextAttack = Time.time + interval;
            if (cls != null && cls.ranged) Projectile.Spawn(this, t, 1f, cls.color);
            else Game.I.Damage(this, t, 1f);
        }

        public bool UseSkill(int i)
        {
            var g = Game.I;
            if (dead || cls == null || i < 0 || i >= cls.skills.Length) return false;
            var s = cls.skills[i];
            if (s.kind == SkillKind.Passive) return false;
            bool isLeader = g.Leader == this;
            if (Time.time < stunUntil) return false;
            if (Time.time < cdReady[i]) { if (isLeader) g.hud.Toast("Pas encore prêt"); return false; }
            if (mp < s.mp) { if (isLeader) g.hud.Toast("Pas assez de PM"); return false; }

            float power = s.power * (1f + 0.15f * (skillLv[i] - 1));
            Actor t = target != null && !target.dead ? target : g.Nearest(this, 7f);
            bool needTarget = s.kind == SkillKind.MeleeSingle || s.kind == SkillKind.Projectile || s.kind == SkillKind.AreaAtTarget
                              || s.kind == SkillKind.Dash || s.kind == SkillKind.Debuff;
            if (needTarget && (t == null || (t.Pos - Pos).magnitude > s.range + 0.3f))
            {
                if (isLeader) g.hud.Toast("Aucune cible à portée");
                return false;
            }

            switch (s.kind)
            {
                case SkillKind.MeleeSingle:
                    g.Damage(this, t, power);
                    if (s.stun > 0f) t.stunUntil = Time.time + s.stun;
                    Fx.Ring(t.Pos, 0.8f, new Color(1f, 1f, 0.7f, 0.6f), 0.2f);
                    break;
                case SkillKind.MeleeArea:
                    foreach (var f in g.Foes(this))
                        if ((f.Pos - Pos).magnitude <= s.radius) g.Damage(this, f, power);
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.8f, 0.5f, 0.5f), 0.3f);
                    break;
                case SkillKind.Projectile:
                    Projectile.Spawn(this, t, power, Color.Lerp(cls.color, Color.white, 0.4f), s.radius, s.slow);
                    break;
                case SkillKind.AreaAtTarget:
                    Vector2 c = t.Pos;
                    foreach (var f in g.Foes(this))
                    {
                        if ((f.Pos - c).magnitude > s.radius) continue;
                        g.Damage(this, f, power);
                        if (s.slow > 0f) f.slowUntil = Time.time + s.slow;
                    }
                    Fx.Ring(c, s.radius, new Color(0.6f, 0.85f, 1f, 0.55f), 0.5f);
                    break;
                case SkillKind.Heal:
                    var w = g.MostWounded();
                    if (w == null) w = this;
                    float amount = 12f + atk * power * 1.5f;
                    w.hp = Mathf.Min(w.maxHp, w.hp + amount);
                    Fx.Text(w.Pos, "+" + Mathf.RoundToInt(amount), new Color(0.5f, 1f, 0.6f));
                    Fx.Ring(w.Pos, 0.9f, new Color(0.5f, 1f, 0.6f, 0.5f), 0.4f);
                    break;
                case SkillKind.BuffAtk:
                    foreach (var p in g.party) if (!p.dead) p.atkBuffUntil = Time.time + s.duration;
                    Fx.Ring(Pos, 2.5f, new Color(1f, 0.5f, 0.3f, 0.4f), 0.5f);
                    Fx.Text(Pos, "Attaque +", new Color(1f, 0.7f, 0.4f));
                    break;
                case SkillKind.BuffCrit:
                    foreach (var p in g.party) if (!p.dead) p.critBuffUntil = Time.time + s.duration;
                    Fx.Ring(Pos, 2.5f, new Color(1f, 1f, 0.6f, 0.4f), 0.5f);
                    Fx.Text(Pos, "Critique +", new Color(1f, 1f, 0.6f));
                    break;
                case SkillKind.Taunt:
                    foreach (var f in g.Foes(this))
                    {
                        if ((f.Pos - Pos).magnitude > s.radius) continue;
                        f.tauntBy = this; f.tauntUntil = Time.time + s.duration; f.target = this;
                    }
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.9f, 0.4f, 0.35f), 0.4f);
                    break;
                case SkillKind.Dash:
                    Vector2 dir = (t.Pos - Pos).normalized;
                    Vector2 behind = t.Pos + dir * 0.8f;
                    if (!World.Walkable(behind, 0.28f)) behind = t.Pos - dir * 0.8f;
                    if (World.Walkable(behind, 0.28f)) transform.position = behind;
                    nextCrit = true;
                    g.Damage(this, t, power);
                    nextCrit = true;
                    break;
                case SkillKind.Debuff:
                    t.vulnUntil = Time.time + s.duration;
                    Fx.Text(t.Pos, "Exposé", new Color(0.8f, 0.5f, 1f));
                    break;
                case SkillKind.Trap:
                    Trap.Spawn(this, power, s.radius, s.stun);
                    break;
                case SkillKind.Shield:
                    shield = 15f + atk * power * 1.5f;
                    Fx.Ring(Pos, 1f, new Color(0.4f, 0.6f, 1f, 0.6f), 0.5f);
                    Fx.Text(Pos, "Bouclier", new Color(0.6f, 0.8f, 1f));
                    break;
            }

            mp -= s.mp;
            cdReady[i] = Time.time + s.cooldown;
            return true;
        }

        public void TakeDamage(float dmg, Actor src, bool isCrit)
        {
            if (dead) return;
            if (shield > 0f)
            {
                float absorbed = Mathf.Min(shield, dmg);
                shield -= absorbed;
                dmg -= absorbed;
            }
            hp -= dmg;
            flashUntil = Time.time + 0.12f;
            Color c = team == Team.Party ? new Color(1f, 0.4f, 0.4f) : (isCrit ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 0.65f, 0.2f));
            Fx.Text(Pos, Mathf.RoundToInt(dmg) + (isCrit ? " !" : ""), c, isCrit ? 0.46f : 0.34f);
            if (team == Team.Enemy && target == null && src != null && !src.dead) target = src;
            if (hp <= 0f) Die(src);
        }

        void Die(Actor killer)
        {
            hp = 0f;
            dead = true;
            target = null;
            casting = false;
            StopAllCoroutines();
            if (team == Team.Enemy)
            {
                sr.enabled = false;
                foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
                respawnAt = Time.time + 25f;
                Game.I.OnKill(this);
            }
            else
            {
                sr.color = new Color(0.35f, 0.35f, 0.4f, 0.8f);
                Fx.Text(Pos, "K.O.", new Color(1f, 0.5f, 0.5f), 0.45f);
                Game.I.OnPartyDeath();
            }
        }

        void Respawn()
        {
            dead = false;
            transform.position = home;
            Recompute(true);
            foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = true;
            sr.color = Color.white;
            stunUntil = slowUntil = vulnUntil = tauntUntil = 0f;
        }

        public void Revive(float ratio)
        {
            dead = false;
            hp = Mathf.Max(hp, maxHp * ratio);
            mp = Mathf.Max(mp, maxMp * ratio);
            sr.color = Color.white;
            stunUntil = slowUntil = 0f;
        }
    }
}

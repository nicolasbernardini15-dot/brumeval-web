using System.Collections;
using UnityEngine;

namespace Brumeval
{
    public enum Team { Party, Enemy }

    /// Un combattant : héros du groupe ou monstre.
    public class Actor : MonoBehaviour
    {
        // --- Réglages du ressenti des combats (durées en secondes, vitesses en cases par seconde)
        public const float DodgeTime = 0.2f, DodgeCooldown = 1.6f, DodgeSpeed = 11f;
        const float FlashTime = 0.1f;               // flash de la cible touchée
        const float DeathTime = 0.4f;               // fondu des monstres vaincus
        const float RespawnDelay = 25f;             // retour des monstres ordinaires
        const float BossRespawnHold = 8f;           // pas de retour de monstre pendant un combat de boss
        const float LungeTime = 0.12f, LungeSpeed = 7.5f, WindupBackSpeed = 1.6f;   // morsure annoncée (loups)
        const float SlamRecover = 0.35f, ChargeRecover = 0.6f;                      // récupération du boss après une attaque
        const float BodyRadius = 0.28f;
        const float KnockDecay = 12f;               // amortissement du recul : une vitesse v fait reculer de v / 12 case
        // --- Bond (les réglages chiffrés du sort sont dans Database : SkillDef du « bond »)
        const float LeapHeight = 1.1f;              // hauteur du saut au sommet, en cases (l'image monte, l'ombre reste au sol)
        const float LeapGrow = 0.15f;               // agrandissement de l'image au sommet
        const float LeapProbe = 0.25f;              // pas de vérification du trajet
        const float ShadowW = 0.95f, ShadowH = 0.42f, ShadowShrink = 0.35f;   // ombre au sol, plus petite au sommet
        // --- Tourbillon : l'image alterne ses 4 directions et une lame tourne autour du héros
        const float SpinTurn = 0.3f;                // durée d'un tour complet (un tour par coup)
        const float BladeWidth = 0.1f;
        static readonly int[] SpinOrder = { 0, 2, 1, 3 };     // bas, gauche, haut, droite
        // --- Compagnons : ils doivent suivre un héros qui bondit
        const float FollowRush = 6f, FollowRushStop = 3f;     // au-delà de 6 cases ils accélèrent, jusqu'à revenir à 3
        const float FollowRushMult = 2f;
        const float FollowRushMax = 2.5f;           // coincé derrière un obstacle plus longtemps que cela : il rejoint d'un coup
        const float FollowTeleport = 12f;           // au-delà : il réapparaît près du héros
        // --- Meutes et encerclement
        const float PackAlertRange = 5f;            // un monstre qui repère ou subit un coup alerte sa meute dans ce rayon
        const float SeparationDist = 0.8f, SeparationPush = 0.5f;   // les monstres ne s'empilent pas
        const float RingRadius = 0.85f;             // place d'attaque autour de la cible, en part de la portée
        const float RingSlack = 0.15f;              // à cette distance de sa place, le monstre ne bouge plus
        const float RingShuffle = 0.6f;             // vitesse de replacement entre deux coups
        const float OrbitStep = 0.6f;               // en attendant son tour, il vise un point plus loin sur l'anneau (radians)
        // --- Jetons d'attaque : une cible ne reçoit pas plus de « AttackTokens » attaques de monstres ordinaires
        // par tranche de « TokenTime » secondes. Les autres monstres tournent autour en attendant leur tour.
        const int AttackTokens = 2;
        const float TokenTime = 1.5f;
        // --- Choix de la cible des monstres ordinaires
        const float LeaderPull = 2f;                // le héros contrôlé attire les monstres jusqu'à repérage + 2 cases
        const int LeaderFocusLevel = 3;             // jusqu'à ce niveau, ils le visent toujours en priorité
        // --- Marche des héros. Feuilles optionnelles heros_<classe>_marche1.png et _marche2.png (même format que la
        // feuille de repos). Cycle : repos, marche1, repos, marche2.
        const float HeroUnits = 1.7f;               // taille d'une case de feuille de héros, en unités du monde
        const float WalkFps = 8f;                   // images par seconde à la vitesse de référence
        const float WalkRefSpeed = 3.6f;            // vitesse de marche normale d'un héros (cases par seconde)
        const float WalkRateMin = 0.6f, WalkRateMax = 1.5f;   // le cycle suit la vitesse réelle, dans ces limites
        const float WalkHold = 0.08f;               // un arrêt plus court que cela ne coupe pas le cycle (arrêt sur image)
        const float BobPlain = 0.06f, BobAnimated = 0.02f;    // rebond de marche, réduit quand de vraies images existent

        static readonly Color HeroHurt = new Color(1f, 0.45f, 0.45f);
        static readonly Color WindupTint = new Color(1f, 0.85f, 0.55f);
        static readonly Color BossCastTint = new Color(1f, 0.6f, 0.3f);
        static readonly Color Phase2Tint = new Color(1f, 0.8f, 0.8f);
        static readonly Color DustColor = new Color(0.85f, 0.76f, 0.6f, 0.55f);
        static readonly Color BladeColor = new Color(1f, 0.88f, 0.6f, 0.75f);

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
        public bool phase2;                      // boss sous 50 % de PV
        public float stunUntil, slowUntil, atkBuffUntil, critBuffUntil, vulnUntil, tauntUntil, shield;
        public Actor tauntBy, target;
        public Vector2 home;
        public Texture2D face;                   // feuille du héros (portraits de l'interface), null pour un monstre
        public int pack;                         // numéro de meute d'un monstre (0 = solitaire)

        SpriteRenderer sr, ring, flash;
        Sprite[] dirSprites;          // bas, haut, gauche, droite
        Sprite[] walk1, walk2;        // images de marche (même ordre), null si les fichiers n'existent pas
        float stepT, lastMoveAt = -10f;
        bool wasMoving;
        bool flipWhenRight;           // monstres dessinés tournés vers la gauche
        Vector2 facing = Vector2.down;
        float halfH = 0.45f;
        float baseScale = 1f, punch, walkT;
        Vector2 lastPos, dodgeDir;
        public Vector2 knock;
        public float dodgeUntil, dodgeReady;
        GameObject bar, label;
        Transform barFill;
        float nextAttack, respawnAt, wanderUntil, nextAiSkill, nextSpecial, flashUntil, deathT;
        Vector2 wanderDir;
        bool casting, dying;
        int lastSpecial;              // 0 = aucune, 1 = piétinement, 2 = charge
        Color tint = Color.white, castTint = Color.white;
        bool[] chargeHit;             // héros déjà touchés par la charge en cours

        // Bond : pendant le saut, « ground » est la vraie position (au sol) ; l'image, elle, monte et redescend.
        bool leaping;
        Vector2 ground, leapFrom, leapTo;
        float leapK;                  // avancement du saut (0 à 1)
        int leapCharges;
        float leapNextAt;             // heure du retour de la prochaine charge
        SpriteRenderer shadow;
        // Tourbillon
        bool spinning;
        float spinT, spinMove = 1f;
        SpriteRenderer blade;
        // Compagnon en train de rattraper le héros contrôlé
        bool catchUp;
        float catchUpSince;
        // Jetons d'attaque de cette cible : heure à laquelle chacun redevient libre
        readonly float[] tokenFreeAt = new float[AttackTokens];

        /// Position au sol. Pendant un bond, ce n'est pas celle de l'image (qui est en l'air).
        public Vector2 Pos
        {
            get
            {
                if (leaping) return ground;
                return transform.position;
            }
        }

        public bool Leaping { get { return leaping; } }

        /// Charges de bond disponibles (0 pour une classe sans bond).
        public int LeapCharges { get { return leapCharges; } }

        /// Avancement du retour de la prochaine charge, de 0 à 1 (1 quand toutes les charges sont là).
        public float LeapProgress
        {
            get
            {
                var s = cls != null ? cls.mobility : null;
                if (s == null || leapCharges >= s.charges || s.cooldown <= 0f) return 1f;
                return Mathf.Clamp01(1f - (leapNextAt - Time.time) / s.cooldown);
            }
        }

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
            a.baseScale = scale;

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

            // Anneau au sol : vert sous le héros contrôlé, rouge sous sa cible.
            var rg = new GameObject("anneau");
            rg.transform.SetParent(go.transform, false);
            rg.transform.localPosition = new Vector3(0, -0.38f, 0);
            rg.transform.localScale = new Vector3(1.15f, 0.55f, 1f);
            a.ring = rg.AddComponent<SpriteRenderer>();
            a.ring.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            a.ring.sortingOrder = 4;
            a.ring.enabled = false;

            // Flash blanc des monstres touchés : la même image, en silhouette blanche, affichée un instant par-dessus.
            if (team == Team.Enemy && Art.FlashMaterial != null)
            {
                var fl = new GameObject("flash");
                fl.transform.SetParent(go.transform, false);
                a.flash = fl.AddComponent<SpriteRenderer>();
                a.flash.sharedMaterial = Art.FlashMaterial;
                a.flash.color = new Color(1f, 1f, 1f, 0.8f);
                a.flash.enabled = false;
            }
            return a;
        }

        public static Actor CreateHero(ClassDef c, string name)
        {
            var a = Create(name, Team.Party, c.color, 0.9f, "heros_" + c.id);
            a.cls = c;
            a.face = Art.Texture("heros_" + c.id);
            var sheet = Art.Sheet("heros_" + c.id, HeroUnits);
            if (sheet != null)
            {
                a.UseArt(sheet, null, 0.62f);
                // Images de marche : chargées seulement pour les héros du groupe (mémoire de l'iPhone).
                a.walk1 = Art.Sheet("heros_" + c.id + "_marche1", HeroUnits);
                a.walk2 = Art.Sheet("heros_" + c.id + "_marche2", HeroUnits);
                // Une seule des deux existe : on alterne simplement repos et cette image.
                if (a.walk1 == null) { a.walk1 = a.walk2; a.walk2 = null; }
            }
            int n = c.skills.Length;
            a.skillLv = new int[n];
            a.aiMode = new int[n];
            a.cdReady = new float[n];
            for (int i = 0; i < n; i++) a.skillLv[i] = 1;
            if (c.mobility != null) a.leapCharges = c.mobility.charges;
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
            a.Recompute(true);
            if (m.boss)
            {
                a.label = Art.WorldText(a.transform, m.name, new Color(1f, 0.85f, 0.6f), 0.2f, new Vector3(0, a.halfH + 0.4f, 0)).gameObject;
                a.chargeHit = new bool[8];
            }
            return a;
        }

        /// Remplace la forme provisoire par l'illustration et recale barre de vie et anneau.
        void UseArt(Sprite[] sheet, Sprite single, float half)
        {
            transform.localScale = Vector3.one;
            baseScale = 1f;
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
                speed = mob.speed * (phase2 ? mob.phase2Speed : 1f); range = mob.range; interval = mob.interval;
            }
            if (full) { hp = maxHp; mp = maxMp; }
            else { hp = Mathf.Min(hp, maxHp); mp = Mathf.Min(mp, maxMp); }
        }

        // ------------------------------------------------------------------ boucle

        /// Vrai quand le temps du combat est suspendu : menu, dialogue, fondu ou arrêt sur image.
        static bool Halted
        {
            get
            {
                var g = Game.I;
                return g == null || g.modal || Time.time < g.freezeUntil;
            }
        }

        /// Attente de combat : ne s'écoule pas pendant un menu, un dialogue ou un arrêt sur image.
        IEnumerator Wait(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                if (!Halted) t += Time.deltaTime;
                yield return null;
            }
        }

        void Update()
        {
            var g = Game.I;
            RefillLeap();
            if (g == null || g.modal || !g.started) return;

            if (dead)
            {
                if (team == Team.Enemy && !mob.boss)
                {
                    // Pendant un combat de boss, les monstres ordinaires ne reviennent pas.
                    if (g.bossActive != null) respawnAt = Mathf.Max(respawnAt, Time.time + BossRespawnHold);
                    else if (Time.time >= respawnAt) Respawn();
                }
                return;
            }

            if (team == Team.Party) mp = Mathf.Min(maxMp, mp + maxMp * 0.012f * Time.deltaTime);
            // Recul après un coup reçu
            if (knock.sqrMagnitude > 0.02f)
            {
                Push(knock * Time.deltaTime);
                knock = Vector2.Lerp(knock, Vector2.zero, KnockDecay * Time.deltaTime);
            }
            if (Time.time < g.freezeUntil) return;          // arrêt sur image à l'impact
            if (Time.time < dodgeUntil) { Push(dodgeDir * DodgeSpeed * Time.deltaTime); return; }
            if (Time.time < stunUntil || casting || leaping) return;    // en l'air : aucune autre action

            if (team == Team.Enemy) EnemyThink();
            else if (g.Leader == this) LeaderThink();
            else FollowerThink();
        }

        /// Déplacement brut (recul, esquive) qui respecte les murs.
        void Push(Vector2 delta)
        {
            Vector2 p = Pos;
            Vector2 nx = new Vector2(p.x + delta.x, p.y);
            if (World.Walkable(nx, BodyRadius)) p = nx;
            Vector2 ny = new Vector2(p.x, p.y + delta.y);
            if (World.Walkable(ny, BodyRadius)) p = ny;
            transform.position = p;
        }

        /// Esquive : court élan pendant lequel on ne prend aucun coup.
        public bool Dodge(Vector2 dir)
        {
            if (dead || leaping || Time.time < dodgeReady || Time.time < stunUntil) return false;
            if (dir.sqrMagnitude < 0.05f) dir = facing;
            dodgeDir = dir.normalized;
            facing = dodgeDir;
            dodgeUntil = Time.time + DodgeTime;
            dodgeReady = Time.time + DodgeCooldown;
            Fx.Ring(Pos, 0.8f, new Color(1f, 1f, 1f, 0.45f), 0.25f);
            Game.I.Sfx("esquive");
            return true;
        }

        // ------------------------------------------------------------------ bond (mobilité du Barbare)

        /// Rend les charges de bond revenues depuis le dernier passage (une à la fois).
        void RefillLeap()
        {
            var s = cls != null ? cls.mobility : null;
            if (s == null || s.cooldown <= 0f) return;
            while (leapCharges < s.charges && Time.time >= leapNextAt)
            {
                leapCharges++;
                leapNextAt += s.cooldown;
            }
        }

        /// Bond dans la direction « dir » (droit devant si elle est nulle). Si un ennemi se trouve à peu près dans
        /// cette direction, on vise sa position et on atterrit à côté de lui. Le saut s'arrête devant un mur et ne
        /// se pose jamais dans l'eau. Renvoie faux si le bond n'a pas pu partir.
        public bool Leap(Vector2 dir)
        {
            var s = cls != null ? cls.mobility : null;
            var g = Game.I;
            if (s == null || g == null || dead || leaping || Time.time < stunUntil) return false;
            RefillLeap();
            if (leapCharges <= 0)
            {
                if (g.Leader == this) g.hud.Toast("Pas encore prêt");
                return false;
            }

            if (dir.sqrMagnitude < 0.05f) dir = facing;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();
            float dist = s.range;
            Vector2 origin = Pos;

            // Visée assistée. On ignore les ennemis collés au héros (sinon le bond resterait sur place) ; parmi ceux
            // du cône, on retient l'atterrissage dont l'onde de choc touche le plus d'ennemis (à égalité, le plus proche).
            var foes = g.Foes(this);
            float minDot = Mathf.Cos(s.aimCone * Mathf.Deg2Rad), hitR2 = s.radius * s.radius;
            int bestHits = 0;
            float bestFd = float.MaxValue;
            Vector2 aimDir = dir;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                Vector2 to = f.Pos - origin;
                float fd = to.magnitude;
                if (fd < s.aimMin || fd > s.aimRange || fd < 0.01f) continue;
                Vector2 toDir = to / fd;
                if (Vector2.Dot(toDir, dir) < minDot) continue;
                float landDist = Mathf.Clamp(fd - s.landGap, s.minRange, s.range);
                Vector2 spot = origin + toDir * landDist;
                int hits = 0;
                for (int k = 0; k < foes.Count; k++)
                {
                    var e = foes[k];
                    if (e != null && !e.dead && (e.Pos - spot).sqrMagnitude <= hitR2) hits++;
                }
                if (hits > bestHits || (hits == bestHits && hits > 0 && fd < bestFd))
                {
                    bestHits = hits;
                    bestFd = fd;
                    aimDir = toDir;
                    dist = landDist;
                }
            }
            dir = aimDir;
            // Jamais moins que la distance minimale : le bond sert d'abord à se déplacer.
            dist = Mathf.Clamp(dist, Mathf.Min(s.minRange, s.range), s.range);

            // Trajet suivi pas à pas : on retient le dernier point praticable, et on s'arrête au premier mur.
            Vector2 land = origin;
            bool open = true;
            for (float d = LeapProbe; d < dist; d += LeapProbe)
            {
                Vector2 p = origin + dir * d;
                if (World.Solid(p, BodyRadius)) { open = false; break; }
                if (World.Walkable(p, BodyRadius)) land = p;
            }
            if (open)
            {
                Vector2 end = origin + dir * dist;
                if (World.Walkable(end, BodyRadius)) land = end;
            }

            // Une charge part ; si la réserve était pleine, le retour de la première commence maintenant.
            if (leapCharges >= s.charges) leapNextAt = Time.time + s.cooldown;
            leapCharges--;

            if (shadow == null)
            {
                var sh = new GameObject("ombre");
                sh.transform.SetParent(transform, false);
                shadow = sh.AddComponent<SpriteRenderer>();
                shadow.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                shadow.color = new Color(0f, 0f, 0f, 0.55f);
                shadow.sortingOrder = 4;
            }
            shadow.enabled = true;

            facing = dir;
            knock = Vector2.zero;
            leapFrom = origin;
            leapTo = land;
            ground = origin;
            leapK = 0f;
            leaping = true;
            Fx.Ring(origin, 0.7f, DustColor, 0.2f);
            StartCoroutine(LeapRoutine(s));
            return true;
        }

        IEnumerator LeapRoutine(SkillDef s)
        {
            float t = 0f, air = Mathf.Max(0.05f, s.duration);
            while (t < air)
            {
                if (!Halted)
                {
                    t += Time.deltaTime;
                    leapK = Mathf.Clamp01(t / air);
                    ground = Vector2.Lerp(leapFrom, leapTo, leapK);
                }
                yield return null;
            }
            EndLeap();
            LeapLand(s);
        }

        /// Repose le héros au sol (fin du saut, ou saut coupé par un changement de carte).
        void EndLeap()
        {
            if (!leaping) return;
            leaping = false;
            transform.position = ground;
            if (shadow != null) shadow.enabled = false;
        }

        /// Atterrissage : onde de choc qui blesse, ralentit et repousse les ennemis autour. Le boss prend les
        /// dégâts mais n'est ni ralenti ni repoussé (son combat reste celui d'avant).
        void LeapLand(SkillDef s)
        {
            var g = Game.I;
            Vector2 c = Pos;
            // Le son d'abord : si « comp_bond » manque, c'est le coup générique qui tombe, une seule fois.
            g.CombatSfx(s.sfx, Database.SfxHit, this);
            var foes = g.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                Vector2 away = f.Pos - c;
                if (away.magnitude > s.radius) continue;
                g.Damage(this, f, s.power);
                if (f.dead || f.mob == null || f.mob.boss) continue;
                if (s.slow > 0f) f.slowUntil = Time.time + s.slow;
                if (away.sqrMagnitude < 0.0001f) away = facing;
                // Vitesse de départ qui donne le recul voulu une fois amortie (les murs l'arrêtent, voir Push).
                f.knock = away.normalized * (s.knockback * KnockDecay);
            }
            punch = 0.14f;
            Fx.Ring(c, s.radius, DustColor, 0.35f);
            Fx.Ring(c, s.radius * 0.6f, new Color(1f, 1f, 1f, 0.6f), 0.15f);
            g.Shake(0.12f);
        }

        /// Coupe net un bond ou un tourbillon en cours (changement de carte). Réservé aux héros.
        public void CancelMotion()
        {
            if (!leaping && !spinning) return;
            StopAllCoroutines();
            EndLeap();
            spinning = false;
        }

        void LateUpdate()
        {
            if (dying)
            {
                // Monstre vaincu : il s'efface en rétrécissant un peu.
                deathT += Time.deltaTime;
                float k = Mathf.Clamp01(deathT / DeathTime);
                float sc = baseScale * (1f - 0.35f * k);
                transform.localScale = new Vector3(sc, sc, 1f);
                sr.color = new Color(1f, 1f, 1f, 1f - k);
                if (k >= 1f) { dying = false; sr.enabled = false; }
            }
            else if (!dead)
            {
                // Petite vie dans les sprites : rebond de marche et à-coup d'attaque.
                float moved = (Pos - lastPos).magnitude;
                bool moving = moved > 0.002f && !leaping;       // en l'air, on ne marche pas
                if (moving) walkT += Time.deltaTime * 13f;
                float bob = moving ? Mathf.Abs(Mathf.Sin(walkT)) * (walk1 != null ? BobAnimated : BobPlain) : 0f;
                if (walk1 != null) StepWalk(moving, moved);
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 1.2f);
                float sx = baseScale * (1f + punch * 0.5f), sy = baseScale * (1f + bob + punch);
                if (leaping)
                {
                    // Trajectoire en cloche : l'image monte puis redescend, un peu agrandie au sommet.
                    float arc = Mathf.Sin(leapK * Mathf.PI);
                    transform.position = new Vector3(ground.x, ground.y + arc * LeapHeight, 0f);
                    sx *= 1f + LeapGrow * arc;
                    sy *= 1f + LeapGrow * arc;
                    if (shadow != null)
                    {
                        // L'ombre reste au sol, sous les pieds, et rétrécit quand le héros est haut. Elle est rangée
                        // sous le héros : on annule donc son agrandissement.
                        float k = 1f - ShadowShrink * arc;
                        shadow.transform.position = new Vector3(ground.x, ground.y - halfH * 0.75f, 0f);
                        shadow.transform.localScale = new Vector3(ShadowW * k / sx, ShadowH * k / sy, 1f);
                    }
                }
                transform.localScale = new Vector3(sx, sy, 1f);
            }
            lastPos = Pos;

            sr.sortingOrder = 2000 - Mathf.RoundToInt(Pos.y * 10f);
            // En plein bond, le héros garde la direction de son saut.
            if (!casting && !leaping && target != null && !target.dead && (target.Pos - Pos).sqrMagnitude < range * range * 1.6f) facing = (target.Pos - Pos).normalized;
            if (dirSprites != null)
            {
                int d = Mathf.Abs(facing.x) > Mathf.Abs(facing.y) ? (facing.x < 0 ? 2 : 3) : (facing.y > 0 ? 1 : 0);
                // Tourbillon : l'image passe par ses 4 directions, un tour par coup.
                if (spinning) d = SpinOrder[Mathf.FloorToInt(spinT / SpinTurn * 4f) % 4];
                sr.sprite = WalkSheet()[d];
            }
            else if (flipWhenRight) sr.flipX = facing.x > 0.05f;

            if (blade != null)
            {
                // Lame du tourbillon : une barre claire qui tourne autour du héros, juste derrière son image.
                bool spin = spinning && !dead;
                if (blade.enabled != spin) blade.enabled = spin;
                if (spin)
                {
                    blade.transform.localRotation = Quaternion.Euler(0f, 0f, -spinT / SpinTurn * 360f);
                    blade.sortingOrder = sr.sortingOrder - 1;
                }
            }

            bool hit = !dead && Time.time < flashUntil;
            if (!dead)
            {
                // Teinte : rouge bref sur un héros touché ; pour un monstre, le flash blanc passe par-dessus.
                Color c = casting ? castTint : tint;
                if (hit && (team == Team.Party || flash == null)) c = HeroHurt;
                sr.color = c;
            }
            if (flash != null)
            {
                bool on = hit && team == Team.Enemy;
                if (flash.enabled != on) flash.enabled = on;
                if (on)
                {
                    flash.sprite = sr.sprite;
                    flash.flipX = sr.flipX;
                    flash.sortingOrder = sr.sortingOrder + 1;
                }
            }

            float r = maxHp > 0 ? Mathf.Clamp01(hp / maxHp) : 0f;
            barFill.localScale = new Vector3(r, 1f, 1f);
            barFill.localPosition = new Vector3(-0.5f + r * 0.5f, 0, 0);
            bool showBar = !dead && (team == Team.Party || hp < maxHp);
            if (bar.activeSelf != showBar) bar.SetActive(showBar);

            var L = Game.I != null ? Game.I.Leader : null;
            bool isLeader = L == this;
            bool isTarget = L != null && L.target == this;
            ring.enabled = !dead && !leaping && (isLeader || isTarget);
            ring.color = isLeader ? new Color(0.4f, 1f, 0.5f, 0.9f) : new Color(1f, 0.35f, 0.3f, 0.9f);
        }

        /// Fait avancer le cycle de marche d'un héros. « moved » = distance parcourue pendant cette image.
        void StepWalk(bool moving, float moved)
        {
            if (moving) lastMoveAt = Time.time;
            bool walking = Time.time - lastMoveAt < WalkHold;
            if (!walking)
            {
                wasMoving = false;
                stepT = 0f;                         // à l'arrêt : image de repos
                return;
            }
            // Premier pas : on commence tout de suite par une image de marche, pour que les jambes bougent dès le départ.
            if (!wasMoving) { wasMoving = true; stepT = 1f; }
            if (!moving || Time.deltaTime <= 0f) return;
            float rate = Mathf.Clamp(moved / Time.deltaTime / WalkRefSpeed, WalkRateMin, WalkRateMax);
            stepT += Time.deltaTime * WalkFps * rate;
            if (stepT >= 4f) stepT -= 4f * Mathf.Floor(stepT / 4f);
        }

        /// Feuille à afficher maintenant : repos, ou une image de marche si le héros se déplace.
        Sprite[] WalkSheet()
        {
            if (walk1 == null || !wasMoving || dead) return dirSprites;
            int f = (int)stepT;                     // 0 repos, 1 marche1, 2 repos, 3 marche2
            if (f == 1) return walk1;
            if (f == 3) return walk2 != null ? walk2 : walk1;
            return dirSprites;
        }

        public void Move(Vector2 dir, float mult = 1f)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            if (mult > 0.4f) facing = dir;
            float s = speed * mult * (Time.time < slowUntil ? 0.5f : 1f) * Time.deltaTime;
            Vector2 p = Pos;
            Vector2 nx = new Vector2(p.x + dir.x * s, p.y);
            if (World.Walkable(nx, BodyRadius)) p = nx;
            Vector2 ny = new Vector2(p.x, p.y + dir.y * s);
            if (World.Walkable(ny, BodyRadius)) p = ny;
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
            float mv = MoveMult;                            // ralenti pendant un tourbillon
            Move(m, mv);
            target = g.Nearest(this, 7f);
            if ((g.hud.attackHeld || InputBridge.Held(GKey.Attack)) && target != null)
            {
                // Attaque maintenue : le héros va de lui-même au contact de sa cible.
                float d = (target.Pos - Pos).magnitude;
                if (d > range + 0.2f && m.sqrMagnitude < 0.01f) MoveToward(target.Pos, mv);
                else BasicAttack(target);
            }
        }

        /// Vitesse de déplacement du moment : réduite pendant un tourbillon.
        float MoveMult { get { return spinning ? spinMove : 1f; } }

        void FollowerThink()
        {
            var g = Game.I;
            var leader = g.Leader;
            float dl = (leader.Pos - Pos).magnitude;
            // Le héros contrôlé peut bondir loin : trop distancé, le compagnon lâche tout et court le rejoindre ;
            // vraiment trop loin (ou coincé derrière un obstacle), il réapparaît à côté de lui.
            if (dl > FollowTeleport) { JoinLeader(leader); return; }
            if (!catchUp && dl > FollowRush)
            {
                catchUp = true;
                catchUpSince = Time.time;
            }
            if (catchUp)
            {
                if (dl <= FollowRushStop) catchUp = false;
                else if (Time.time - catchUpSince > FollowRushMax) { JoinLeader(leader); return; }
                else
                {
                    target = null;
                    MoveToward(leader.Pos, FollowRushMult);
                    return;
                }
            }

            Actor foe = g.Nearest(this, 6f);
            if (foe != null && (foe.Pos - leader.Pos).magnitude > 8f) foe = null;
            AiSkills(foe);

            if (foe != null)
            {
                target = foe;
                float d = (foe.Pos - Pos).magnitude;
                if (d > range * 0.9f) MoveToward(foe.Pos, MoveMult);
                else BasicAttack(foe);
            }
            else
            {
                target = null;
                int idx = g.party.IndexOf(this);
                Vector2 slot = leader.Pos + new Vector2(idx % 2 == 0 ? -0.9f : 0.9f, -0.8f);
                if ((slot - Pos).magnitude > 0.5f && dl > 1.3f) MoveToward(slot, MoveMult);
            }
        }

        /// Le compagnon réapparaît à côté du héros contrôlé, avec un petit effet à l'arrivée.
        void JoinLeader(Actor leader)
        {
            int idx = Game.I.party.IndexOf(this);
            Vector2 p = leader.Pos + new Vector2(idx % 2 == 0 ? -0.7f : 0.7f, -0.6f);
            if (!World.Walkable(p, BodyRadius)) p = leader.Pos;
            CancelMotion();
            transform.position = p;
            knock = Vector2.zero;
            target = null;
            catchUp = false;
            Fx.Ring(p, 0.9f, new Color(cls.color.r, cls.color.g, cls.color.b, 0.55f), 0.35f);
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
                        {
                            var foes = g.Foes(this);
                            for (int k = 0; k < foes.Count; k++)
                            {
                                var e = foes[k];
                                if (!e.dead && e.target != null && e.target != this) { use = true; break; }
                            }
                        }
                        break;
                    case SkillKind.MeleeArea:
                    case SkillKind.Whirl:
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

        // ------------------------------------------------------------------ monstres

        bool Taunted { get { return Time.time < tauntUntil && tauntBy != null && !tauntBy.dead; } }

        /// Cible qu'un monstre ordinaire préfère à « candidate » : le héros contrôlé, s'il est à sa portée, quand le
        /// groupe est de bas niveau (1 à 3) ou quand « candidate » est le soigneur. Sinon « candidate ».
        Actor Preferred(Actor candidate)
        {
            var lead = Game.I.Leader;
            if (candidate == null || lead == null || lead.dead || lead == candidate) return candidate;
            if ((lead.Pos - Pos).magnitude > mob.aggro + LeaderPull) return candidate;
            bool healer = candidate.cls != null && candidate.cls.support;
            return (lead.level <= LeaderFocusLevel || healer) ? lead : candidate;
        }

        /// Un monstre demande à attaquer cette cible : vrai s'il reste un jeton (il est alors pris pour 1,5 s).
        public bool TakeAttackToken()
        {
            for (int i = 0; i < tokenFreeAt.Length; i++)
            {
                if (Time.time < tokenFreeAt[i]) continue;
                tokenFreeAt[i] = Time.time + TokenTime;
                return true;
            }
            return false;
        }

        void EnemyThink()
        {
            var g = Game.I;
            if (Taunted) target = tauntBy;
            else if (!mob.boss && target != null && !target.dead) target = Preferred(target);
            if (target != null && (target.dead || (target.Pos - Pos).magnitude > 11f)) target = null;
            if ((Pos - home).magnitude > 13f) target = null;
            if (target == null)
            {
                target = g.Nearest(this, mob.aggro);
                if (!mob.boss) target = Preferred(target);
                // Le boss laisse le temps d'engager le combat avant sa première attaque spéciale.
                if (target != null && mob.boss) nextSpecial = Mathf.Max(nextSpecial, Time.time + 2.5f);
                if (target != null) AlertPack(target);      // un membre a repéré quelqu'un : toute la meute attaque
            }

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

            // On évite que les monstres s'empilent (petite force de séparation), et on compte au passage ceux qui
            // visent la même cible : « rank » = le rang de celui-ci parmi eux, « around » = leur nombre,
            // « anchor » = le premier d'entre eux (c'est lui qui donne l'angle de départ de l'anneau).
            var others = g.mobs;
            int rank = 0, around = 1;
            bool before = true;
            Actor anchor = null;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (o == this) { before = false; continue; }
                if (o.dead) continue;
                if (o.target == target)
                {
                    around++;
                    if (before)
                    {
                        rank++;
                        if (anchor == null) anchor = o;
                    }
                }
                Vector2 away = Pos - o.Pos;
                if (away.sqrMagnitude >= SeparationDist * SeparationDist) continue;
                // Exactement au même point : on part chacun de son côté.
                if (away.sqrMagnitude < 0.0001f) away = new Vector2(Mathf.Cos(i * 2.4f), Mathf.Sin(i * 2.4f));
                Move(away.normalized, SeparationPush);
            }
            if (anchor == null) anchor = this;

            float d = (target.Pos - Pos).magnitude;
            if (mob.boss)
            {
                if (!phase2 && hp < maxHp * mob.phase2At) EnterPhase2();
                if (Time.time > nextSpecial && BossSpecial(d)) return;
            }

            // Encerclement : à plusieurs sur la même cible, chacun vise sa place sur un anneau autour d'elle.
            // L'angle de départ est celui du premier monstre (il arrive donc tout droit) ; les suivants se placent
            // tour à tour à sa gauche et à sa droite, à 360° / nombre les uns des autres, jusqu'à fermer l'anneau.
            // Le boss, lui, va droit sur sa cible.
            float ringR = range * RingRadius;
            Vector2 dest = target.Pos;
            bool placed = true;
            if (!mob.boss && around > 1)
            {
                Vector2 ad = anchor.Pos - target.Pos;
                float ang = ad.sqrMagnitude > 0.0001f ? Mathf.Atan2(ad.y, ad.x) : 0f;
                int steps = (rank + 1) / 2;                 // rang 0, 1, 2, 3, 4 : 0, 1, 1, 2, 2 pas
                ang += (rank % 2 == 1 ? steps : -steps) * (2f * Mathf.PI / around);
                Vector2 slot = target.Pos + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * ringR;
                if (World.Walkable(slot, BodyRadius))
                {
                    dest = slot;
                    placed = (slot - Pos).sqrMagnitude < RingSlack * RingSlack;
                }
            }

            if (d > range) MoveToward(dest);
            else if (Time.time < nextAttack)
            {
                // Entre deux coups, il rejoint sa place dans l'anneau.
                if (!placed) MoveToward(dest, RingShuffle);
            }
            else if (!mob.boss && !target.TakeAttackToken())
            {
                // Prêt, mais la cible a déjà ses deux attaquants : il tourne autour d'elle en attendant son tour.
                Vector2 rel = Pos - target.Pos;
                float oa = (rel.sqrMagnitude > 0.0001f ? Mathf.Atan2(rel.y, rel.x) : 0f) + (rank % 2 == 0 ? OrbitStep : -OrbitStep);
                Vector2 orbit = target.Pos + new Vector2(Mathf.Cos(oa), Mathf.Sin(oa)) * ringR;
                if (World.Walkable(orbit, BodyRadius)) MoveToward(orbit, RingShuffle);
            }
            else if (mob.windup > 0f) StartCoroutine(Bite(target));
            else BasicAttack(target);
        }

        /// Aggro de meute : les membres de la même meute encore sans cible, à moins de 5 cases, attaquent « who ».
        void AlertPack(Actor who)
        {
            if (pack == 0 || who == null || who.dead) return;
            var all = Game.I.mobs;
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i];
                if (o == this || o.dead || o.pack != pack || o.target != null) continue;
                if ((o.Pos - Pos).sqrMagnitude <= PackAlertRange * PackAlertRange) o.target = who;
            }
        }

        /// Morsure annoncée (loups) : petit recul, puis bond. Le coup ne porte que si la cible est encore
        /// à portée à la fin du bond : on peut l'éviter en s'écartant ou en esquivant.
        IEnumerator Bite(Actor t)
        {
            casting = true;
            castTint = WindupTint;
            nextAttack = Time.time + interval + mob.windup;
            Vector2 dir = (t.Pos - Pos).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            facing = dir;

            float e = 0f;
            while (e < mob.windup)
            {
                if (!Halted)
                {
                    if (Time.time < stunUntil) { casting = false; yield break; }     // étourdi : la morsure est annulée
                    Push(-dir * WindupBackSpeed * Time.deltaTime);
                    e += Time.deltaTime;
                }
                yield return null;
            }

            punch = 0.14f;
            e = 0f;
            while (e < LungeTime)
            {
                if (!Halted)
                {
                    if (Time.time < stunUntil) { casting = false; yield break; }
                    Push(dir * LungeSpeed * Time.deltaTime);
                    e += Time.deltaTime;
                }
                yield return null;
            }

            if (t != null && !t.dead && (t.Pos - Pos).magnitude <= range + 0.3f) Game.I.Damage(this, t, 1f);
            casting = false;
        }

        // ------------------------------------------------------------------ boss

        void EnterPhase2()
        {
            phase2 = true;
            tint = Phase2Tint;
            speed = mob.speed * mob.phase2Speed;
            nextSpecial = Mathf.Min(nextSpecial, Time.time + 1.2f);
            var g = Game.I;
            if (!string.IsNullOrEmpty(mob.phase2Msg))
            {
                g.hud.Toast(mob.phase2Msg);
                Fx.Text(Pos + Vector2.up * 0.6f, mob.phase2Msg, new Color(1f, 0.5f, 0.4f), 0.42f);
            }
            Fx.Ring(Pos, 3f, new Color(1f, 0.3f, 0.2f, 0.5f), 0.5f);
            g.Shake(0.2f);
            g.Sfx("boss_phase");
        }

        /// Choisit et lance une attaque spéciale. Renvoie faux si la cible est trop loin pour l'une comme pour l'autre.
        bool BossSpecial(float dist)
        {
            bool near = dist <= mob.slamRadius + 0.3f;
            bool charge;
            if (near) charge = lastSpecial == 1 && Random.value < 0.6f;      // au contact : on alterne pour varier
            else if (dist <= mob.chargeLength) charge = true;                // à distance : la charge rattrape les fuyards
            else return false;

            nextSpecial = Time.time + (phase2 ? mob.specialEveryP2 : mob.specialEvery);
            lastSpecial = charge ? 2 : 1;
            StartCoroutine(charge ? BossCharge() : BossSlam());
            return true;
        }

        /// Piétinement : le sol rougit, puis tout ce qui reste dans la zone prend le coup.
        /// En phase 2, un second anneau plus large suit le premier.
        IEnumerator BossSlam()
        {
            casting = true;
            castTint = BossCastTint;
            Fx.Zone(Pos, mob.slamRadius, mob.slamDelay);
            yield return Wait(mob.slamDelay);
            SlamHit(mob.slamRadius, mob.slamMult);
            if (phase2)
            {
                Fx.Zone(Pos, mob.ring2Radius, mob.ring2Delay);
                yield return Wait(mob.ring2Delay);
                SlamHit(mob.ring2Radius, mob.ring2Mult);
            }
            yield return Wait(SlamRecover);
            casting = false;
        }

        void SlamHit(float radius, float mult)
        {
            var g = Game.I;
            var foes = g.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (!f.dead && (f.Pos - Pos).magnitude <= radius) g.Damage(this, f, mult);
            }
            Fx.Ring(Pos, radius, new Color(1f, 1f, 1f, 0.6f), 0.25f);
            g.Shake(0.12f);
            g.Sfx("pietinement");
        }

        /// Charge : une bande rouge montre la trajectoire, puis le boss fonce en ligne droite jusqu'au bout
        /// ou jusqu'au premier mur. Tout héros traversé prend le coup (une seule fois par charge).
        IEnumerator BossCharge()
        {
            casting = true;
            castTint = BossCastTint;
            Vector2 dir = target != null ? (target.Pos - Pos).normalized : facing;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            facing = dir;

            // Longueur réelle : on avance par petits pas jusqu'au premier obstacle.
            float len = 0f;
            while (len < mob.chargeLength && World.Walkable(Pos + dir * (len + 0.25f), BodyRadius)) len += 0.25f;
            Fx.Line(Pos, Pos + dir * (len + 0.4f), mob.chargeWidth * 1.6f, mob.chargeDelay);
            yield return Wait(mob.chargeDelay);

            for (int i = 0; i < chargeHit.Length; i++) chargeHit[i] = false;
            var g = Game.I;
            g.Sfx("charge");
            float done = 0f;
            while (done < len)
            {
                if (!Halted)
                {
                    float step = Mathf.Min(mob.chargeSpeed * Time.deltaTime, len - done + 0.001f);
                    Vector2 next = Pos + dir * step;
                    if (!World.Walkable(next, BodyRadius)) break;
                    transform.position = next;
                    done += step;
                    var foes = g.Foes(this);
                    for (int i = 0; i < foes.Count && i < chargeHit.Length; i++)
                    {
                        var f = foes[i];
                        if (chargeHit[i] || f.dead || (f.Pos - Pos).magnitude > mob.chargeWidth) continue;
                        chargeHit[i] = true;
                        g.Damage(this, f, mob.chargeMult);
                    }
                }
                yield return null;
            }
            g.Shake(0.1f);
            yield return Wait(ChargeRecover);
            casting = false;
        }

        // ------------------------------------------------------------------ combat

        public void BasicAttack(Actor t)
        {
            if (t == null || t.dead || spinning || Time.time < nextAttack) return;     // la toupie remplace les coups
            if ((t.Pos - Pos).magnitude > range + 0.25f) return;
            nextAttack = Time.time + interval;
            punch = 0.12f;
            var g = Game.I;
            // Son propre à la classe au départ du coup ou du tir. Tant que le fichier manque : rien de plus
            // qu'avant (l'impact générique se joue toujours quand le coup porte).
            if (cls != null) g.CombatSfx(cls.sfxAttack, null, this);
            if (cls != null && cls.ranged) Projectile.Spawn(this, t, 1f, cls.color, 0f, 0f, cls.sfxImpact);
            else g.Damage(this, t, 1f);
        }

        public bool UseSkill(int i)
        {
            var g = Game.I;
            if (dead || cls == null || i < 0 || i >= cls.skills.Length) return false;
            var s = cls.skills[i];
            if (s.kind == SkillKind.Passive) return false;
            bool isLeader = g.Leader == this;
            if (Time.time < stunUntil || leaping || spinning) return false;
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

            // Son de la compétence au lancement. Repli : le son de soin pour les soins (comme avant), rien pour les
            // autres, dont l'impact générique se joue toujours quand le coup porte.
            g.CombatSfx(s.sfx, s.kind == SkillKind.Heal ? Database.SfxHeal : null, this);

            var foes = g.Foes(this);
            switch (s.kind)
            {
                case SkillKind.MeleeSingle:
                    g.Damage(this, t, power);
                    if (s.stun > 0f) t.stunUntil = Time.time + s.stun;
                    Fx.Ring(t.Pos, 0.8f, new Color(1f, 1f, 0.7f, 0.6f), 0.2f);
                    break;
                case SkillKind.MeleeArea:
                    for (int k = 0; k < foes.Count; k++)
                        if (!foes[k].dead && (foes[k].Pos - Pos).magnitude <= s.radius) g.Damage(this, foes[k], power);
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.8f, 0.5f, 0.5f), 0.3f);
                    break;
                case SkillKind.Whirl:
                    StartCoroutine(WhirlRoutine(s, power * s.hitMult));
                    break;
                case SkillKind.Projectile:
                    Projectile.Spawn(this, t, power, Color.Lerp(cls.color, Color.white, 0.4f), s.radius, s.slow, cls.sfxImpact);
                    break;
                case SkillKind.AreaAtTarget:
                    Vector2 c = t.Pos;
                    for (int k = 0; k < foes.Count; k++)
                    {
                        var f = foes[k];
                        if (f.dead || (f.Pos - c).magnitude > s.radius) continue;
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
                    for (int k = 0; k < foes.Count; k++)
                    {
                        var f = foes[k];
                        if (f.dead || (f.Pos - Pos).magnitude > s.radius) continue;
                        f.tauntBy = this; f.tauntUntil = Time.time + s.duration; f.target = this;
                    }
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.9f, 0.4f, 0.35f), 0.4f);
                    break;
                case SkillKind.Dash:
                    Vector2 dir = (t.Pos - Pos).normalized;
                    Vector2 behind = t.Pos + dir * 0.8f;
                    if (!World.Walkable(behind, BodyRadius)) behind = t.Pos - dir * 0.8f;
                    if (World.Walkable(behind, BodyRadius)) transform.position = behind;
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

        /// Tourbillon : le héros tourne pendant « duration » secondes et frappe « hits » fois tout ce qui l'entoure.
        /// Il peut se déplacer pendant ce temps (plus lentement) ; ses coups de base attendent la fin.
        IEnumerator WhirlRoutine(SkillDef s, float hitPower)
        {
            if (blade == null)
            {
                var b = new GameObject("lame");
                b.transform.SetParent(transform, false);
                blade = b.AddComponent<SpriteRenderer>();
                blade.sprite = Art.White;
                blade.color = BladeColor;
                blade.enabled = false;
            }
            blade.transform.localScale = new Vector3(s.radius * 2f, BladeWidth, 1f);
            spinMove = s.moveMult;
            spinT = 0f;
            spinning = true;

            int done = 0;
            while (spinT < s.duration)
            {
                if (!Halted)
                {
                    // Premier coup tout de suite, puis un toutes les « hitEvery » secondes.
                    if (done < s.hits && spinT >= done * s.hitEvery)
                    {
                        WhirlHit(s, hitPower);
                        done++;
                    }
                    spinT += Time.deltaTime;
                }
                yield return null;
            }
            spinning = false;
        }

        void WhirlHit(SkillDef s, float hitPower)
        {
            var g = Game.I;
            var foes = g.Foes(this);
            Vector2 c = Pos;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f != null && !f.dead && (f.Pos - c).magnitude <= s.radius) g.Damage(this, f, hitPower);
            }
            punch = 0.1f;
            Fx.Ring(c, s.radius, new Color(1f, 0.8f, 0.5f, 0.45f), 0.22f);
        }

        /// Renvoie faux si le coup a été esquivé (aucun effet d'impact à jouer).
        public bool TakeDamage(float dmg, Actor src, bool isCrit)
        {
            if (dead) return false;
            // Intouchable pendant une esquive ou un bond.
            if (leaping || Time.time < dodgeUntil) { Fx.Text(Pos, "Esquive", new Color(0.8f, 0.9f, 1f)); return false; }
            if (shield > 0f)
            {
                float absorbed = Mathf.Min(shield, dmg);
                shield -= absorbed;
                dmg -= absorbed;
            }
            hp -= dmg;
            flashUntil = Time.time + FlashTime;
            Color c = team == Team.Party ? new Color(1f, 0.4f, 0.4f) : (isCrit ? new Color(1f, 0.9f, 0.3f) : new Color(1f, 0.65f, 0.2f));
            Fx.Text(Pos, Mathf.RoundToInt(dmg) + (isCrit ? " !" : ""), c, isCrit ? 0.46f : 0.34f);
            if (team == Team.Enemy && src != null && !src.dead)
            {
                if (mob.boss || Taunted)
                {
                    if (target == null) target = src;
                }
                else
                {
                    // Il se retourne contre le héros contrôlé qui le frappe, et lâche le soigneur pour quiconque
                    // le frappe ; sinon il garde sa cible.
                    Actor want = Preferred(src);
                    if (target == null || want == Game.I.Leader || (target.cls != null && target.cls.support)) target = want;
                }
                AlertPack(target != null ? target : src);   // un membre est frappé : toute la meute attaque
            }
            if (hp <= 0f) Die();
            return true;
        }

        void Die()
        {
            hp = 0f;
            dead = true;
            target = null;
            casting = false;
            knock = Vector2.zero;
            StopAllCoroutines();
            // Un bond ou un tourbillon en cours s'arrête avec le héros.
            EndLeap();
            spinning = false;
            catchUp = false;
            if (team == Team.Enemy)
            {
                Fx.Ring(Pos, 1.1f, new Color(1f, 1f, 1f, 0.55f), 0.3f);
                // L'image s'efface en 0,4 s (voir LateUpdate) ; le reste disparaît tout de suite.
                dying = true;
                deathT = 0f;
                if (label != null) label.SetActive(false);
                if (flash != null) flash.enabled = false;
                respawnAt = Time.time + RespawnDelay;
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
            dying = false;
            phase2 = false;
            tint = Color.white;
            target = null;
            transform.position = home;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            Recompute(true);
            sr.enabled = true;
            sr.color = Color.white;
            if (label != null) label.SetActive(true);
            stunUntil = slowUntil = vulnUntil = tauntUntil = 0f;
        }

        public void Revive(float ratio)
        {
            dead = false;
            hp = Mathf.Max(hp, maxHp * ratio);
            mp = Mathf.Max(mp, maxMp * ratio);
            sr.color = Color.white;
            knock = Vector2.zero;
            stunUntil = slowUntil = dodgeUntil = 0f;
        }
    }
}

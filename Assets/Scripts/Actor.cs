using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    public enum Team { Party, Enemy }

    /// Un combattant : héros du groupe ou monstre.
    public class Actor : MonoBehaviour
    {
        // --- Réglages du ressenti des combats (durées en secondes, vitesses en cases par seconde)
        const float DodgeSpeed = 11f;               // durée et recharge de la roulade : SkillDef « esquive » (Database)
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
        const float LeapProbe = 0.25f;              // pas de recherche du point d'atterrissage, en reculant depuis le point visé
        const float ShadowW = 0.95f, ShadowH = 0.42f, ShadowShrink = 0.35f;   // ombre au sol, plus petite au sommet
        // --- Tourbillon : l'image alterne ses 4 directions et une lame tourne autour du héros
        const float SpinFps = 12f;                  // l'image du héros change de direction 12 fois par seconde
        const float BlurAlpha = 0.4f;               // image précédente gardée en transparence : léger flou de rotation
        const float BladeTurn = 0.16f;              // durée d'un tour de lame (rapide : on doit sentir la vitesse)
        const float BladeWidth = 0.1f;
        const float GhostEvery = 0.025f, GhostLife = 0.14f;   // images fantômes de la lame, qui s'estompent
        const float DustEvery = 0.07f, DustSpeed = 3.2f;      // poussière projetée vers l'extérieur
        const float TrailTurn = 0.5f;               // l'anneau de sillage tourne plus lentement que la lame
        // --- Coup de base du héros contrôlé (façon hack'n'slash : chaque appui donne un coup, même dans le vide)
        const float SwingReach = 0.5f;              // le coup vise et touche jusqu'à portée + 0,5 case
        const float SwingArc = 100f;                // arc frontal d'un coup de mêlée, en degrés
        const float SwingDot = 0.643f;              // cosinus de la moitié de cet arc (50°)
        const float SwingClose = 0.35f;             // un ennemi collé au héros est toujours dans l'arc
        const float SwingBuffer = 0.2f;             // un appui bref donné pendant la recharge du coup n'est pas perdu
        const float ExitAssist = 1.2f;              // aide aux sorties : à moins de 1,2 case d'une case de sortie…
        const float ExitAssistDot = 0.3f;           // …si la manette pousse à peu près vers elle…
        const float ExitAssistPull = 0.6f;          // …le héros est tiré vers elle à 60 % de sa vitesse
        const float AutoApproach = 4f;              // manette au repos : le héros va de lui-même vers un ennemi à moins de 4 cases
        // --- Aide aux passages d'une case : le héros qui bute contre un coin glisse jusqu'en face du passage
        const float CornerAssist = 0.75f;           // le passage doit être à moins de 0,75 case, le long du mur
        const float CornerPush = 0.3f;              // la manette doit pousser franchement vers le mur
        const float CornerPull = 0.7f;              // vitesse du glissement, en part de la vitesse de marche
        const float CornerStuck = 0.0005f;          // en dessous de ce déplacement, le héros est considéré bloqué
        static readonly int[] SpinOrder = { 0, 2, 1, 3 };     // bas, gauche, haut, droite
        // --- Compagnons : ils doivent suivre un héros qui bondit
        const float FollowRush = 6f, FollowRushStop = 3f;     // au-delà de 6 cases ils accélèrent, jusqu'à revenir à 3
        const float FollowRushMult = 2f;
        const float FollowRushMax = 2.5f;           // coincé derrière un obstacle plus longtemps que cela : il rejoint d'un coup
        const float FollowTeleport = 12f;           // au-delà : il réapparaît près du héros
        // --- Compagnons : usage des compétences (voir AiSkills et TryMobility)
        const float AiMobRejoin = 7f;               // au-delà de 7 cases du meneur, la mobilité sert à le rejoindre
        const float AiMobFlee = 1.5f;               // un tireur s'écarte d'un ennemi plus proche que cela
        const float AiMobEngageMin = 3f, AiMobEngageMax = 6f;   // réglage « Élevé » : la mobilité sert aussi à engager
        const float AiUltCrowdRange = 4f;           // ultime en réglage Normal : 3 ennemis à moins de 4 cases, ou un boss
        const int AiUltCrowd = 3;
        const float AiUltHealAt = 0.35f, AiUltHealAtHigh = 0.55f;   // ultime de soin : un allié sous cette part de PV
        const float SkillTargetRange = 7f;          // une compétence vise la cible du héros, ou l'ennemi le plus proche à 7 cases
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

        // --- Pierre tombale d'un héros K.O. (aucune image : une pierre grise faite d'une forme, et une lueur)
        const float TombW = 0.46f, TombH = 0.62f;
        const float TombGlow = 1.9f;
        const float ReviveStay = 0.7f;              // un compagnon qui relève se tient à cette part de la portée
        const float EliteHaloSize = 2.3f;
        const float EliteTintK = 0.45f, EnrageTintK = 0.75f;
        static readonly Color TombStone = new Color(0.62f, 0.66f, 0.74f);
        static readonly Color TombLight = new Color(0.65f, 0.85f, 1f);

        static readonly Color HeroHurt = new Color(1f, 0.45f, 0.45f);
        static readonly Color WindupTint = new Color(1f, 0.85f, 0.55f);
        static readonly Color BossCastTint = new Color(1f, 0.6f, 0.3f);
        static readonly Color Phase2Tint = new Color(1f, 0.8f, 0.8f);
        static readonly Color DustColor = new Color(0.85f, 0.76f, 0.6f, 0.55f);
        static readonly Color BladeColor = new Color(1f, 0.95f, 0.8f, 0.9f);
        static readonly Color GhostColor = new Color(1f, 0.88f, 0.6f, 0.45f);
        static readonly Color TrailColor = new Color(1f, 0.9f, 0.65f, 0.5f);
        static readonly Color GoldFx = new Color(1f, 0.85f, 0.4f, 0.6f);
        static readonly Color UltCastTint = new Color(1f, 0.92f, 0.6f);
        static readonly Color ColossusTint = new Color(1f, 0.78f, 0.62f);

        public string displayName;
        public Team team;
        public ClassDef cls;
        public MonsterDef mob;
        public int level = 1, xp;
        // --- Compétences d'un héros. Ces tableaux suivent l'ordre de cls.skills (les sauvegardes retiennent les id).
        public int[] skillLv = new int[0];       // niveau de 1 à 10, gagné à l'usage
        public int[] skillXp = new int[0];       // XP dans le niveau en cours
        public int[] aiMode = new int[0];        // 0 = Normal, 1 = Élevé, 2 = Off
        public bool[] skillSeen = new bool[0];   // faux : débloquée mais pas encore regardée dans le menu
        // Barre de combat : pour chaque emplacement (Database.Slot…), le numéro de la compétence, ou -1 s'il est vide.
        public int[] bar;
        int[] charges = new int[0];              // utilisations disponibles (1 au plus pour une recharge simple)
        float[] chargeAt = new float[0];         // heure du retour de la prochaine charge
        // Équipement porté : un id d'objet par emplacement (Database.Eq…), vide ou null = rien.
        public readonly string[] gear = new string[Database.EquipSlots];
        // Part de chaque caractéristique qui vient de l'équipement (affichée en vert dans la fiche du héros).
        public float gearAtk, gearDef, gearHp, gearMp, gearCrit, gearMove;
        // Bêta 0.9 : vitesse d'attaque, réduction de recharge (parts), PV et PM rendus par coup de base qui touche.
        public float gearAspd, gearCdr, gearLifeHit, gearManaHit;
        float[] skillBonus = new float[0];       // bonus de dégâts de chaque compétence venu de l'équipement
        // --- Élite (monstre) : chef de meute plus gros, plus solide, avec un trait (Database.Trait…).
        public bool elite;
        public int eliteTrait;
        bool enraged, shieldShown;
        SpriteRenderer eliteHalo;
        // --- Héros K.O. : avancement du relèvement par un allié (secondes), temps passé à terre hors combat, et
        // heure de départ du relèvement en cours (un coup reçu après elle l'interrompt).
        public float reviveT, downT, reviveMark;
        GameObject tomb;
        SpriteRenderer tombGlow, tombStone;
        public float lastHurtAt = -100f;         // heure du dernier coup reçu (il interrompt l'incantation du portail)
        public float hp, maxHp, mp, maxMp, atk, def, crit, speed, range, interval;
        public bool dead, nextCrit;
        public bool phase2;                      // boss sous 50 % de PV
        public float stunUntil, slowUntil, slowK = 0.5f, vulnUntil, vulnK, tauntUntil, shield;
        public float atkBuffUntil, atkBuffK, critBuffUntil, critBuffK, dmgBuffUntil;
        public float guardUntil, guardK;         // part des dégâts évitée (Provocation, Rempart, Aube)
        public float colossusUntil;              // ultime du Barbare en cours
        public float frostAt = -100f;            // dernière Pluie de givre reçue (palier 5 : deux de suite gèlent)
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
        public float dodgeUntil;
        GameObject hpBar, label;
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
        SpriteRenderer shadow;
        // Tourbillon
        bool spinning;
        float spinT, spinMove = 1f;
        SpriteRenderer blade, trail, blur;
        float attackWanted;           // le joueur a demandé un coup de base (heure limite de la demande)
        // Compagnon en train de rattraper le héros contrôlé
        bool catchUp;
        float catchUpSince;
        // Jetons d'attaque de cette cible : heure à laquelle chacun redevient libre
        readonly float[] tokenFreeAt = new float[AttackTokens];
        // Compétences
        int basicCount;               // coups de base donnés (paliers « 1 coup sur 3 »)
        bool flurry;                  // Mille entailles en cours : intouchable
        int mobPending = -1;          // esquive en cours : elle rapporte de l'XP si elle a servi
        float mobCheckAt;
        bool rageOn;                  // la Rage est active (pour n'afficher « Rage ! » qu'une fois)
        bool shieldBurst;             // le bouclier explose en cassant (palier 5)
        float shieldBurstPower;
        float burnUntil, burnPerSec, burnTickAt;     // brûlure en cours sur ce monstre
        Actor burnSrc;
        readonly List<Actor> whirlSeen = new List<Actor>();   // ennemis différents touchés par le tourbillon en cours
        int[] tmpBar;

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

            a.hpBar = new GameObject("barre");
            a.hpBar.transform.SetParent(go.transform, false);
            a.hpBar.transform.localPosition = new Vector3(0, 0.68f, 0);
            var bg = a.hpBar.AddComponent<SpriteRenderer>();
            bg.sprite = Art.White;
            bg.color = new Color(0, 0, 0, 0.7f);
            bg.sortingOrder = 5800;
            a.hpBar.transform.localScale = new Vector3(0.9f, 0.1f, 1f);
            var fill = new GameObject("pv");
            fill.transform.SetParent(a.hpBar.transform, false);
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
            a.InitSkills();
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
            hpBar.transform.localPosition = new Vector3(0, half + 0.12f, 0);
            ring.transform.localPosition = new Vector3(0, -half * 0.75f, 0);
            float rw = Mathf.Max(1.1f, half * 1.6f);
            ring.transform.localScale = new Vector3(rw, rw * 0.48f, 1f);
        }

        // ------------------------------------------------------------------ compétences : barre, niveaux, charges

        /// Remet les compétences du héros à neuf pour son niveau : tout au niveau 1, barre conseillée, tout prêt.
        /// (Nouveau héros, mercenaire, ou base de départ avant de relire une sauvegarde.)
        public void InitSkills()
        {
            int n = cls.skills.Length;
            if (skillLv.Length != n)
            {
                skillLv = new int[n];
                skillXp = new int[n];
                aiMode = new int[n];
                skillSeen = new bool[n];
                charges = new int[n];
                chargeAt = new float[n];
                skillBonus = new float[n];
            }
            if (bar == null || bar.Length != Database.BarSlots) bar = new int[Database.BarSlots];
            for (int i = 0; i < n; i++)
            {
                skillLv[i] = 1;
                skillXp[i] = 0;
                aiMode[i] = 0;
                skillSeen[i] = true;
            }
            RecommendedBar(bar);
            ReadyAll();
        }

        /// Toutes les compétences prêtes, charges pleines (chargement d'une partie, repos).
        public void ReadyAll()
        {
            for (int i = 0; i < charges.Length; i++)
            {
                charges[i] = MaxCharges(i);
                chargeAt[i] = 0f;
            }
        }

        public bool Unlocked(int i) { return i >= 0 && i < skillLv.Length && level >= cls.skills[i].unlock; }

        /// Vrai dès que le héros a débloqué un ultime : l'emplacement doré n'accepte alors plus que les ultimes.
        public bool HasUltimate
        {
            get
            {
                for (int i = 0; i < cls.skills.Length; i++)
                    if (cls.skills[i].cat == SkillCat.Ultime && level >= cls.skills[i].unlock) return true;
                return false;
            }
        }

        /// L'emplacement « slot » accepte-t-il une compétence de cette catégorie ? Chaque emplacement a la sienne ;
        /// l'emplacement doré accepte aussi une compétence ordinaire tant que le héros n'a pas d'ultime.
        public bool AcceptsCat(int slot, SkillCat cat)
        {
            if (cat == Database.SlotCat(slot)) return true;
            return slot == Database.SlotUlt && cat == SkillCat.Competence && !HasUltimate;
        }

        public bool Accepts(int slot, int i)
        {
            return slot >= 0 && slot < Database.BarSlots && Unlocked(i) && AcceptsCat(slot, cls.skills[i].cat);
        }

        /// Emplacement de la barre où se trouve la compétence « i » (-1 si elle n'est pas équipée).
        public int SlotOf(int i)
        {
            if (bar == null || i < 0) return -1;
            for (int k = 0; k < bar.Length; k++) if (bar[k] == i) return k;
            return -1;
        }

        /// Compétence équipée dans l'emplacement « slot » (null s'il est vide).
        public SkillDef SlotSkill(int slot)
        {
            if (cls == null || bar == null || slot < 0 || slot >= bar.Length) return null;
            int i = bar[slot];
            return i >= 0 && i < cls.skills.Length ? cls.skills[i] : null;
        }

        /// Niveau du passif « id » s'il est équipé, 0 sinon (un passif non équipé n'a aucun effet).
        public int PassiveLv(string id)
        {
            if (cls == null || bar == null) return 0;
            int i = bar[Database.SlotPassive];
            return i >= 0 && cls.skills[i].id == id ? skillLv[i] : 0;
        }

        /// Vrai si la compétence « i » est celle nommée « id » et a atteint le niveau « step » (palier 5 ou 10).
        bool Step(int i, string id, int step)
        {
            return i >= 0 && skillLv[i] >= step && cls.skills[i].id == id;
        }

        /// Multiplicateur de dégâts, de soin ou d'effet d'une compétence : +5 % par niveau au-dessus du premier.
        public float LvMult(int i) { return 1f + Database.SkillDmgPerLv * (skillLv[i] - 1); }

        /// Puissance d'une compétence : son niveau, plus le bonus « dégâts de cette compétence » de l'équipement.
        public float Power(int i) { return cls.skills[i].power * LvMult(i) * (1f + SkillBonus(i)); }

        /// Bonus de dégâts que l'équipement donne à la compétence « i » (0,12 = +12 %).
        public float SkillBonus(int i) { return i >= 0 && i < skillBonus.Length ? skillBonus[i] : 0f; }

        /// Recharge réelle : -2 % par niveau au-dessus du premier, puis la réduction de recharge de l'équipement
        /// (plafonnée, voir Database.CdrCap).
        public float Cooldown(int i)
        {
            return cls.skills[i].cooldown * (1f - Database.SkillCdPerLv * (skillLv[i] - 1)) * (1f - Mathf.Clamp(gearCdr, 0f, Database.CdrCap));
        }

        public float Cost(int i)
        {
            var s = cls.skills[i];
            if (s.id == "soin" && skillLv[i] >= Database.SkillStep1) return Mathf.Min(s.mp, Database.SoinCostP5);
            return s.mp;
        }

        public int MaxCharges(int i)
        {
            var s = cls.skills[i];
            int n = Mathf.Max(1, s.charges);
            // Palier 5 de l'Esquive et du Pas de l'ombre : une charge de plus.
            if (skillLv[i] >= Database.SkillStep1 && (s.kind == SkillKind.Dodge || s.kind == SkillKind.Dash)) n += Database.ExtraChargeP5;
            return n;
        }

        public int Charges(int i) { return i >= 0 && i < charges.Length ? charges[i] : 0; }

        /// Secondes avant le retour de la prochaine charge (0 si toutes les charges sont là).
        public float ChargeLeft(int i)
        {
            if (i < 0 || i >= charges.Length || charges[i] >= MaxCharges(i)) return 0f;
            return Mathf.Max(0f, chargeAt[i] - Time.time);
        }

        /// Avancement du retour de la prochaine charge, de 0 à 1 (1 quand toutes les charges sont là).
        public float ChargeProgress(int i)
        {
            if (i < 0 || i >= charges.Length || charges[i] >= MaxCharges(i)) return 1f;
            float cd = Cooldown(i);
            if (cd <= 0f) return 1f;
            return Mathf.Clamp01(1f - (chargeAt[i] - Time.time) / cd);
        }

        /// Rend les charges revenues depuis le dernier passage (une à la fois par compétence).
        void RefillCharges()
        {
            for (int i = 0; i < charges.Length; i++)
            {
                int max = MaxCharges(i);
                if (charges[i] >= max) { charges[i] = max; continue; }
                float cd = Cooldown(i);
                if (cd <= 0f) { charges[i] = max; continue; }
                while (charges[i] < max && Time.time >= chargeAt[i])
                {
                    charges[i]++;
                    chargeAt[i] += cd;
                }
            }
        }

        void SpendCharge(int i)
        {
            float cd = Cooldown(i);
            if (cd <= 0f) return;
            // Si la réserve était pleine, le retour de la première charge commence maintenant.
            if (charges[i] >= MaxCharges(i)) chargeAt[i] = Time.time + cd;
            charges[i]--;
        }

        /// La compétence « i » repart avec sa recharge entière (équipée en plein combat).
        void StartOnCooldown(int i)
        {
            float cd = Cooldown(i);
            if (cd <= 0f) return;
            charges[i] = 0;
            chargeAt[i] = Time.time + cd;
        }

        /// Un ennemi vient de tomber : la recharge des ultimes du héros avance d'autant.
        public void UltKill(float seconds)
        {
            if (cls == null || dead) return;
            for (int i = 0; i < charges.Length; i++)
                if (cls.skills[i].cat == SkillCat.Ultime && charges[i] < MaxCharges(i)) chargeAt[i] -= seconds;
        }

        /// Barre conseillée pour le niveau du héros : la barre de départ de la classe, l'ultime dès qu'il est
        /// débloqué, puis les emplacements restés vides remplis avec ce qui est disponible.
        public void RecommendedBar(int[] dst)
        {
            for (int slot = 0; slot < dst.Length; slot++) dst[slot] = -1;
            for (int slot = 0; slot < dst.Length; slot++)
            {
                int i = cls.Index(cls.defaultBar[slot]);
                if (i >= 0 && Unlocked(i) && AcceptsCat(slot, cls.skills[i].cat)) dst[slot] = i;
            }
            for (int slot = 0; slot < dst.Length; slot++)
            {
                if (dst[slot] >= 0) continue;
                for (int i = 0; i < cls.skills.Length; i++)
                {
                    if (!Unlocked(i) || !AcceptsCat(slot, cls.skills[i].cat)) continue;
                    bool used = false;
                    for (int k = 0; k < dst.Length; k++) if (dst[k] == i) used = true;
                    if (used) continue;
                    dst[slot] = i;
                    break;
                }
            }
        }

        /// Bouton « Barre conseillée » du menu.
        public void ApplyRecommended()
        {
            if (tmpBar == null) tmpBar = new int[Database.BarSlots];
            RecommendedBar(tmpBar);
            bool fight = Game.I != null && Game.I.Nearest(this, Database.SwapCdRange) != null;
            for (int slot = 0; slot < bar.Length; slot++)
            {
                int i = tmpBar[slot];
                // Une compétence qui n'était pas sur la barre et arrive en plein combat part en recharge.
                if (i >= 0 && fight && SlotOf(i) < 0) StartOnCooldown(i);
            }
            for (int slot = 0; slot < bar.Length; slot++) bar[slot] = tmpBar[slot];
            Recompute(false);
        }

        /// Équipe la compétence « i » dans l'emplacement « slot ». Si elle était déjà sur la barre, les deux
        /// emplacements échangent leur contenu. Près d'un monstre, une compétence qui arrive sur la barre part
        /// avec sa recharge entière : on ne relance pas un ultime en le retirant puis en le remettant.
        public bool Equip(int slot, int i)
        {
            if (cls == null || !Accepts(slot, i)) return false;
            int cur = bar[slot];
            if (cur == i) return true;
            int from = SlotOf(i);
            if (from >= 0) bar[from] = cur >= 0 && Accepts(from, cur) ? cur : -1;
            else if (Game.I != null && Game.I.Nearest(this, Database.SwapCdRange) != null) StartOnCooldown(i);
            bar[slot] = i;
            Recompute(false);
            return true;
        }

        /// Vide un emplacement (l'attaque de base, elle, ne se retire pas).
        public void Unequip(int slot)
        {
            if (bar == null || slot <= Database.SlotAttack || slot >= bar.Length) return;
            bar[slot] = -1;
            Recompute(false);
        }

        /// Compétence tout juste débloquée : elle va d'elle-même dans un emplacement vide de sa catégorie.
        /// Un ultime prend l'emplacement doré ; la compétence qui s'y trouvait est renvoyée (elle passe dans un
        /// emplacement de compétence libre s'il y en a un, sinon elle attend dans la liste).
        public SkillDef AutoEquip(int i)
        {
            var s = cls.skills[i];
            if (SlotOf(i) >= 0) return null;
            if (s.cat == SkillCat.Ultime)
            {
                int old = bar[Database.SlotUlt];
                if (old >= 0 && cls.skills[old].cat == SkillCat.Ultime) return null;     // déjà un ultime en place
                bar[Database.SlotUlt] = i;
                if (old < 0) return null;
                for (int slot = Database.SlotSkill1; slot <= Database.SlotSkill2; slot++)
                    if (bar[slot] < 0) { bar[slot] = old; return null; }
                return cls.skills[old];
            }
            for (int slot = 0; slot < bar.Length; slot++)
            {
                if (bar[slot] >= 0 || !Accepts(slot, i)) continue;
                bar[slot] = i;
                Recompute(false);
                break;
            }
            return null;
        }

        /// Vrai si le héros a une compétence débloquée que le joueur n'a pas encore regardée (le Menu clignote).
        public bool HasUnseen
        {
            get
            {
                if (cls == null) return false;
                for (int i = 0; i < skillSeen.Length; i++)
                    if (!skillSeen[i] && level >= cls.skills[i].unlock) return true;
                return false;
            }
        }

        /// Même question pour les compétences que l'emplacement « slot » peut recevoir.
        public bool UnseenIn(int slot)
        {
            if (cls == null) return false;
            for (int i = 0; i < skillSeen.Length; i++)
                if (!skillSeen[i] && Accepts(slot, i)) return true;
            return false;
        }

        /// Donne de l'XP à une compétence. Aux paliers, elle monte de niveau (jusqu'à 10).
        public void GainSkillXp(int i, float amount)
        {
            if (dead || cls == null || i < 0 || i >= skillLv.Length || amount <= 0f) return;
            if (skillLv[i] >= Database.SkillMaxLv) return;      // niveau maximal : l'XP n'est plus comptée
            skillXp[i] += Mathf.Max(1, Mathf.RoundToInt(amount));
            bool up = false;
            while (skillLv[i] < Database.SkillMaxLv && skillXp[i] >= Database.SkillXpCost[skillLv[i] - 1])
            {
                skillXp[i] -= Database.SkillXpCost[skillLv[i] - 1];
                skillLv[i]++;
                up = true;
                Game.I.OnSkillLevel(this, i);
            }
            if (skillLv[i] >= Database.SkillMaxLv) skillXp[i] = 0;
            if (up) Recompute(false);       // un passif plus fort change les caractéristiques
        }

        /// XP d'une utilisation, selon la catégorie. « hits » = ennemis différents touchés ; « useful » = la
        /// compétence a servi sans toucher (soin rendu, bonus lancé près d'un ennemi, mobilité qui finit au contact).
        public void AwardUse(int i, int hits, bool useful)
        {
            if (cls == null || i < 0 || i >= cls.skills.Length) return;
            if (hits <= 0 && !useful) return;
            var s = cls.skills[i];
            switch (s.cat)
            {
                case SkillCat.Attaque: GainSkillXp(i, Database.BaseXp); break;
                case SkillCat.Mobilite: GainSkillXp(i, Database.MobXp); break;
                case SkillCat.Ultime: GainSkillXp(i, Database.UltXp); break;
                case SkillCat.Competence:
                    // XP = recharge de base : une compétence lente monte aussi vite qu'une rapide.
                    float x = Mathf.Max(Database.MinSkillXp, s.cooldown);
                    if (hits > 1) x *= 1f + Mathf.Min(Database.MultiTargetXpMax, Database.MultiTargetXp * (hits - 1));
                    GainSkillXp(i, x);
                    break;
            }
        }

        /// Bonus de dégâts de la Rage en ce moment (0 si le passif n'est pas équipé ou si les PV sont au-dessus du seuil).
        public float RageBonus()
        {
            int lv = PassiveLv("rage");
            if (lv <= 0) return 0f;
            float at = lv >= Database.SkillStep1 ? Database.RageAtP5 : Database.RageAt;
            return hp < maxHp * at ? Database.RageBase + Database.RagePerLv * (lv - 1) : 0f;
        }

        /// Appelé par Game.Damage quand un coup de ce héros a porté : XP et effets des passifs.
        public void OnDealt(bool crit, bool raged)
        {
            if (cls == null || bar == null) return;
            int p = bar[Database.SlotPassive];
            if (p < 0) return;
            string id = cls.skills[p].id;
            if (raged && id == "rage") GainSkillXp(p, Database.PassiveXp);
            else if (crit && id == "coups_critiques")
            {
                if (skillLv[p] >= Database.SkillStep1) mp = Mathf.Min(maxMp, mp + Database.CritPmP5);
                GainSkillXp(p, Database.PassiveXp);
            }
        }

        /// Soigne ce héros. Renvoie les PV réellement rendus.
        public float Heal(float amount, bool show = true)
        {
            if (dead || amount <= 0f) return 0f;
            float before = hp;
            hp = Mathf.Min(maxHp, hp + amount);
            float got = hp - before;
            if (show && got >= 1f)
            {
                Fx.Text(Pos, "+" + Mathf.RoundToInt(got), new Color(0.5f, 1f, 0.6f));
                Fx.Ring(Pos, 0.9f, new Color(0.5f, 1f, 0.6f, 0.5f), 0.4f);
            }
            return got;
        }

        /// Étourdit pendant « seconds » (sans effet sur un Colosse).
        public void Stun(float seconds)
        {
            if (seconds <= 0f || Time.time < colossusUntil) return;
            stunUntil = Mathf.Max(stunUntil, Time.time + seconds);
        }

        /// Ralentit pendant « seconds ». « factor » = part de la vitesse gardée (0,5 par défaut).
        public void Slow(float seconds, float factor = 0.5f)
        {
            if (seconds <= 0f) return;
            // Un ralentissement plus fort en cours n'est pas remplacé par un plus faible.
            if (Time.time < slowUntil && slowK < factor) return;
            slowK = factor;
            slowUntil = Mathf.Max(slowUntil, Time.time + seconds);
        }

        /// Réduit les dégâts subis de « k » (0 à 1) pendant « seconds ». La protection la plus forte l'emporte.
        public void Guard(float seconds, float k)
        {
            if (Time.time < guardUntil && guardK > k) return;
            guardK = k;
            guardUntil = Time.time + seconds;
        }

        /// Brûlure : « perSec » x l'attaque de « src » par seconde pendant « seconds ».
        public void Burn(Actor src, float perSec, float seconds)
        {
            burnSrc = src;
            burnPerSec = perSec;
            burnUntil = Time.time + seconds;
            burnTickAt = Time.time + Database.ZoneTick;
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
                // Équipement : on additionne les bonus des 6 emplacements.
                gearAtk = gearDef = gearHp = gearMp = gearCrit = gearMove = 0f;
                gearAspd = gearCdr = gearLifeHit = gearManaHit = 0f;
                for (int k = 0; k < skillBonus.Length; k++) skillBonus[k] = 0f;
                for (int k = 0; k < gear.Length; k++)
                {
                    var it = Database.Item(gear[k]);
                    if (it == null) continue;
                    gearAtk += it.atk;
                    gearDef += it.def;
                    gearHp += it.hp;
                    gearMp += it.mp;
                    gearCrit += it.crit;
                    gearMove += it.move;
                    gearAspd += it.aspd;
                    gearCdr += it.cdr;
                    gearLifeHit += it.lifeHit;
                    gearManaHit += it.manaHit;
                    // « Dégâts d'une compétence » : ne compte que si cette classe a la compétence visée.
                    int si = it.skillDmg > 0f ? cls.Index(it.skillId) : -1;
                    if (si >= 0 && si < skillBonus.Length) skillBonus[si] += it.skillDmg;
                }
                maxHp += gearHp;
                maxMp += gearMp;
                atk += gearAtk;
                def += gearDef;
                // Passif du Voleur, s'il est équipé : +8 % de critique, +1 % par niveau au-dessus du premier.
                int cl = PassiveLv("coups_critiques");
                crit = cls.crit + gearCrit + (cl > 0 ? Database.CritBase + Database.CritPerLv * (cl - 1) : 0f);
                speed = cls.speed * (1f + gearMove); range = cls.range;
                // Vitesse d'attaque de l'équipement : +10 % = des coups 10 % plus rapprochés.
                interval = cls.interval / (1f + Mathf.Max(0f, gearAspd));
            }
            else
            {
                // Élite : x3 PV, x1,5 dégâts ; le trait « Rapide » court et frappe plus vite.
                bool fast = elite && eliteTrait == Database.TraitFast;
                maxHp = mob.hp * (elite ? Database.EliteHp : 1f); maxMp = 0;
                atk = mob.atk * (elite ? Database.EliteAtk : 1f); def = mob.def; crit = 0.03f;
                speed = mob.speed * (phase2 ? mob.phase2Speed : 1f) * (fast ? Database.EliteFastMove : 1f);
                range = mob.range; interval = mob.interval * (fast ? Database.EliteFastInterval : 1f);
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
            if (cls != null) RefillCharges();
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
            if (Time.time < burnUntil && Time.time >= burnTickAt)
            {
                // Brûlure : petits dégâts réguliers, sans arrêt sur image ni recul.
                burnTickAt = Time.time + Database.ZoneTick;
                g.Damage(burnSrc, this, burnPerSec * Database.ZoneTick, Database.SfxHit, true);
                if (dead) return;
            }
            if (mobPending >= 0 && Time.time >= mobCheckAt)
            {
                // Fin d'une esquive : elle a servi si elle se termine près d'un ennemi.
                int mi = mobPending;
                mobPending = -1;
                AwardUse(mi, 0, g.Nearest(this, Database.MobXpRange) != null);
            }
            if (Time.time < dodgeUntil) { Push(dodgeDir * DodgeSpeed * Time.deltaTime); return; }
            if (Time.time < stunUntil || casting || leaping) return;    // en l'air ou en pleine action : rien d'autre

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

        /// Esquive : court élan pendant lequel on ne prend aucun coup. La recharge est gérée par UseSkill.
        bool Dodge(SkillDef s, int idx, Vector2 dir)
        {
            if (dir.sqrMagnitude < 0.05f) dir = facing;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dodgeDir = dir.normalized;
            facing = dodgeDir;
            dodgeUntil = Time.time + s.duration;
            // XP de mobilité : accordée si un coup est évité, ou si la roulade finit près d'un ennemi (voir Update).
            mobPending = idx;
            mobCheckAt = dodgeUntil;
            Fx.Ring(Pos, 0.8f, new Color(1f, 1f, 1f, 0.45f), 0.25f);
            return true;
        }

        // ------------------------------------------------------------------ bond (mobilité du Barbare)

        /// Point d'atterrissage d'un saut de « dist » cases dans la direction « dir ». C'est un saut : il passe
        /// AU-DESSUS des rochers, des murs, de l'eau et des monstres. On vise le point demandé ; s'il n'est pas
        /// praticable, on recule le long de la ligne jusqu'à la première place libre. Jamais hors de la carte,
        /// jamais dans l'eau ni dans un mur, et jamais dans une partie de la carte fermée (voir World.SameArea).
        Vector2 LandingSpot(Vector2 origin, Vector2 dir, float dist)
        {
            for (float d = dist; d > LeapProbe * 0.5f; d -= LeapProbe)
            {
                Vector2 p = origin + dir * d;
                if (World.Walkable(p, BodyRadius) && World.SameArea(origin, p)) return p;
            }
            return origin;
        }

        /// Bond dans la direction « dir » (droit devant si elle est nulle). Si un ennemi se trouve à peu près dans
        /// cette direction, on vise sa position et on atterrit à côté de lui. « aim » faux : pas de visée assistée
        /// (un compagnon qui bondit pour rejoindre le meneur). Les charges sont gérées par UseSkill.
        bool Leap(SkillDef s, int idx, Vector2 dir, bool aim)
        {
            var g = Game.I;
            if (dir.sqrMagnitude < 0.05f) dir = facing;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();
            float dist = s.range;
            Vector2 origin = Pos;

            // Visée assistée. On ignore les ennemis collés au héros (sinon le bond resterait sur place) ; parmi ceux
            // du cône, on retient l'atterrissage dont l'onde de choc touche le plus d'ennemis (à égalité, le plus proche).
            if (aim)
            {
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
            }
            // Jamais moins que la distance minimale : le bond sert d'abord à se déplacer.
            dist = Mathf.Clamp(dist, Mathf.Min(s.minRange, s.range), s.range);
            Vector2 land = LandingSpot(origin, dir, dist);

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
            StartCoroutine(LeapRoutine(s, idx));
            return true;
        }

        IEnumerator LeapRoutine(SkillDef s, int idx)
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
            LeapLand(s, idx);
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
        /// dégâts mais n'est ni ralenti, ni repoussé, ni étourdi (son combat reste celui d'avant).
        void LeapLand(SkillDef s, int idx)
        {
            var g = Game.I;
            Vector2 c = Pos;
            float power = idx >= 0 ? Power(idx) : s.power;
            bool stuns = Step(idx, "bond", Database.SkillStep1);       // palier 5 : l'atterrissage étourdit
            // Le son d'abord : si « comp_bond » manque, c'est le coup générique qui tombe, une seule fois.
            g.CombatSfx(s.sfx, Database.SfxHit, this);
            var foes = g.Foes(this);
            int hits = 0;
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                Vector2 away = f.Pos - c;
                if (away.magnitude > s.radius) continue;
                if (g.Damage(this, f, power) > 0f) hits++;
                if (f.dead || f.mob == null || f.mob.boss) continue;
                if (s.slow > 0f) f.Slow(s.slow);
                if (stuns) f.Stun(Database.BondStun);
                if (away.sqrMagnitude < 0.0001f) away = facing;
                // Vitesse de départ qui donne le recul voulu une fois amortie (les murs l'arrêtent, voir Push).
                f.knock = away.normalized * (s.knockback * KnockDecay);
            }
            punch = 0.14f;
            Fx.Ring(c, s.radius, DustColor, 0.35f);
            Fx.Ring(c, s.radius * 0.6f, new Color(1f, 1f, 1f, 0.6f), 0.15f);
            g.Shake(0.12f);
            // XP de mobilité : le bond a servi s'il touche, ou s'il finit près d'un ennemi.
            if (idx >= 0) AwardUse(idx, hits, g.Nearest(this, Database.MobXpRange) != null);
        }

        /// Coupe net un bond, un tourbillon, une série de frappes ou une visée en cours (changement de carte,
        /// compagnon qui réapparaît près du meneur). Réservé aux héros.
        public void CancelMotion()
        {
            if (!leaping && !spinning && !flurry && !casting) return;
            StopAllCoroutines();
            EndLeap();
            spinning = false;
            flurry = false;
            casting = false;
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
                // Tourbillon : l'image passe très vite par ses 4 directions, et l'image d'avant reste un instant
                // en transparence derrière elle (léger flou de rotation).
                int prev = d;
                if (spinning)
                {
                    int step = Mathf.FloorToInt(spinT * SpinFps);
                    d = SpinOrder[step % 4];
                    prev = SpinOrder[(step + 3) % 4];
                }
                sr.sprite = WalkSheet()[d];
                bool blurOn = spinning && !dead;
                if (blurOn && blur == null)
                {
                    var bl = new GameObject("flou");
                    bl.transform.SetParent(transform, false);
                    blur = bl.AddComponent<SpriteRenderer>();
                    blur.color = new Color(1f, 1f, 1f, BlurAlpha);
                }
                if (blur != null)
                {
                    if (blur.enabled != blurOn) blur.enabled = blurOn;
                    if (blurOn)
                    {
                        blur.sprite = dirSprites[prev];
                        blur.sortingOrder = sr.sortingOrder + 1;
                    }
                }
            }
            else if (flipWhenRight) sr.flipX = facing.x > 0.05f;

            if (blade != null)
            {
                // Lame du tourbillon : une barre claire qui tourne autour du héros, juste derrière son image.
                bool spin = spinning && !dead;
                if (blade.enabled != spin) blade.enabled = spin;
                if (spin)
                {
                    blade.transform.localRotation = Quaternion.Euler(0f, 0f, -spinT / BladeTurn * 360f);
                    blade.sortingOrder = sr.sortingOrder - 1;
                }
                // Sillage : anneau translucide sur le cercle balayé par la lame.
                if (trail.enabled != spin) trail.enabled = spin;
                if (spin)
                {
                    trail.transform.localRotation = Quaternion.Euler(0f, 0f, -spinT / TrailTurn * 360f);
                    trail.sortingOrder = sr.sortingOrder - 2;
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

            if (tomb != null)
            {
                // Pierre tombale du héros K.O. : sa lueur pulse, plus vive pendant qu'un allié le relève.
                bool down = dead && team == Team.Party;
                if (tomb.activeSelf != down) tomb.SetActive(down);
                if (down)
                {
                    float beat = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * (reviveT > 0f ? 9f : 3f));
                    tombGlow.color = new Color(TombLight.r, TombLight.g, TombLight.b, 0.35f + 0.3f * beat);
                    tombStone.sortingOrder = sr.sortingOrder;
                }
            }
            if (eliteHalo != null)
            {
                bool glowOn = elite && !dead;
                if (eliteHalo.enabled != glowOn) eliteHalo.enabled = glowOn;
                if (glowOn)
                {
                    Color hc = Database.TraitColors[Mathf.Clamp(eliteTrait, 0, Database.EliteTraitCount)];
                    eliteHalo.color = new Color(hc.r, hc.g, hc.b, 0.4f + 0.2f * Mathf.Sin(Time.time * 4f));
                }
            }

            float r = maxHp > 0 ? Mathf.Clamp01(hp / maxHp) : 0f;
            barFill.localScale = new Vector3(r, 1f, 1f);
            barFill.localPosition = new Vector3(-0.5f + r * 0.5f, 0, 0);
            bool showBar = !dead && (team == Team.Party || hp < maxHp);
            if (hpBar.activeSelf != showBar) hpBar.SetActive(showBar);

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
            float s = speed * mult * (Time.time < slowUntil ? slowK : 1f) * Time.deltaTime;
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
            Vector2 beforeStep = Pos;
            Move(m, mv);
            CornerSlide(m, beforeStep, mv);
            // Aide aux sorties : près d'un couloir de sortie, si la manette pousse vers lui, le héros y glisse
            // (au téléphone, viser un couloir étroit au pixel près est pénible).
            Vector2 exitCell;
            if (m.sqrMagnitude > 0.04f && World.ExitNear(Pos, ExitAssist, out exitCell))
            {
                Vector2 toExit = exitCell - Pos;
                if (toExit.sqrMagnitude > 0.01f && Vector2.Dot(toExit.normalized, m.normalized) > ExitAssistDot) MoveToward(exitCell, ExitAssistPull * mv);
            }
            target = g.Nearest(this, SkillTargetRange);
            // Près d'un PNJ, du coffre ou d'un allié à relever (et sans ennemi proche), le gros bouton ne frappe pas.
            if (g.hud.ActionMode != Hud.ActAttack) { attackWanted = 0f; return; }
            if (g.hud.attackHeld || InputBridge.Held(GKey.Attack)) attackWanted = Time.time + SwingBuffer;
            if (Time.time >= attackWanted) return;
            // Chaque appui donne un coup, au rythme de la vitesse d'attaque, qu'il y ait une cible ou non.
            // Manette au repos et ennemi à moins de 4 cases, mais hors de portée : le héros s'approche d'abord.
            if (m.sqrMagnitude < 0.01f && target != null)
            {
                float d = (target.Pos - Pos).magnitude;
                if (d > range + 0.2f && d <= AutoApproach) { MoveToward(target.Pos, mv); return; }
            }
            if (Swing(m)) attackWanted = 0f;        // coup donné : la demande est servie (le maintien la renouvelle)
        }

        /// Aide aux passages étroits. Le héros a un rayon de 0,28 case : devant un passage d'une seule case, il
        /// bute contre le coin du mur dès qu'il n'est pas aligné à 0,22 case près. Quand la manette pousse vers un
        /// mur et qu'une case libre s'ouvre juste devant, sur sa ligne ou sur une ligne voisine, il glisse le
        /// long du mur jusqu'à se trouver en face. « before » = sa position avant le pas de cette image.
        void CornerSlide(Vector2 m, Vector2 before, float mult)
        {
            bool horiz = Mathf.Abs(m.x) >= Mathf.Abs(m.y);
            float push = horiz ? m.x : m.y;
            if (Mathf.Abs(push) < CornerPush || Time.deltaTime <= 0f) return;
            Vector2 p = Pos;
            float done = horiz ? Mathf.Abs(p.x - before.x) : Mathf.Abs(p.y - before.y);
            if (done > CornerStuck) return;             // il avance : rien à faire
            float dir = Mathf.Sign(push);
            float along = horiz ? p.y : p.x;            // position le long du mur
            float here = Mathf.Round(horiz ? p.x : p.y);
            float best = CornerAssist, lane = along;
            bool found = false;
            for (int k = -1; k <= 1; k++)
            {
                float c = Mathf.Round(along) + k;
                float gap = Mathf.Abs(c - along);
                if (gap >= best) continue;
                // Il faut pouvoir se mettre en face (case à côté de soi) puis avancer (case de devant).
                Vector2 side = horiz ? new Vector2(here, c) : new Vector2(c, here);
                Vector2 ahead = horiz ? new Vector2(here + dir, c) : new Vector2(c, here + dir);
                if (!World.Open(side) || !World.Open(ahead)) continue;
                best = gap;
                lane = c;
                found = true;
            }
            if (!found || Mathf.Abs(lane - along) < 0.02f) return;
            float toward = Mathf.Sign(lane - along);
            Vector2 look = facing;                      // le héros continue de regarder là où pousse la manette
            Move(horiz ? new Vector2(0f, toward) : new Vector2(toward, 0f), CornerPull * mult);
            facing = look;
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
                    // Vraiment distancé : la mobilité (Bond, Esquive…) sert à rattraper le meneur.
                    if (dl > AiMobRejoin && TryMobility(leader.Pos - Pos, true)) return;
                    MoveToward(leader.Pos, FollowRushMult);
                    return;
                }
            }

            Actor foe = g.Nearest(this, 6f);
            if (foe != null && (foe.Pos - leader.Pos).magnitude > 8f) foe = null;
            AiSkills(foe);
            if (casting || leaping || dead) return;         // une compétence vient de partir

            if (foe != null)
            {
                target = foe;
                float d = (foe.Pos - Pos).magnitude;
                // Un tireur s'écarte de l'ennemi qui arrive au contact ; en réglage « Élevé », un combattant
                // de mêlée se sert aussi de sa mobilité pour engager.
                if (cls.ranged && d < AiMobFlee && TryMobility(Pos - foe.Pos, true)) return;
                if (!cls.ranged && d > AiMobEngageMin && d < AiMobEngageMax && MobilityMode() == 1 && TryMobility(foe.Pos - Pos, false)) return;
                if (d > range * 0.9f) MoveToward(foe.Pos, MoveMult);
                else Swing(foe.Pos - Pos);
            }
            else
            {
                target = null;
                // Aucun ennemi proche : s'il y a un allié à terre pas trop loin du héros contrôlé, il va se tenir
                // à côté de sa pierre tombale (c'est la présence d'un allié debout qui relève, voir Game.TickRevive).
                Actor fallen = FallenAlly(leader);
                if (fallen != null)
                {
                    if ((fallen.Pos - Pos).magnitude > Database.ReviveRange * ReviveStay) MoveToward(fallen.Pos, MoveMult);
                    return;
                }
                int idx = g.party.IndexOf(this);
                Vector2 slot = leader.Pos + new Vector2(idx % 2 == 0 ? -0.9f : 0.9f, -0.8f);
                if ((slot - Pos).magnitude > 0.5f && dl > 1.3f) MoveToward(slot, MoveMult);
            }
        }

        /// Allié K.O. le plus proche de ce compagnon, à condition qu'il soit resté près du héros contrôlé (sinon
        /// le compagnon ferait des allers-retours entre la tombe et le meneur). Null s'il n'y en a pas.
        Actor FallenAlly(Actor leader)
        {
            var all = Game.I.party;
            Actor best = null;
            float bd = float.MaxValue;
            for (int k = 0; k < all.Count; k++)
            {
                var o = all[k];
                if (o == null || !o.dead || o == this) continue;
                if ((o.Pos - leader.Pos).magnitude > Database.ReviveAiLeash) continue;
                float od = (o.Pos - Pos).sqrMagnitude;
                if (od < bd) { bd = od; best = o; }
            }
            return best;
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

        /// Réglage d'IA de la mobilité équipée (0 Normal, 1 Élevé, 2 Off ; 2 s'il n'y en a pas).
        int MobilityMode()
        {
            int i = bar[Database.SlotMove];
            return i >= 0 ? aiMode[i] : 2;
        }

        /// Un compagnon utilise sa mobilité dans la direction « dir ». « moveOnly » : pour se déplacer seulement
        /// (rejoindre le meneur, s'écarter), sans viser d'ennemi.
        bool TryMobility(Vector2 dir, bool moveOnly)
        {
            int i = bar[Database.SlotMove];
            if (i < 0 || aiMode[i] == 2 || charges[i] <= 0 || mp < Cost(i)) return false;
            return UseSkill(i, dir, moveOnly);
        }

        int FoesWithin(float dist)
        {
            var foes = Game.I.Foes(this);
            int n = 0;
            for (int k = 0; k < foes.Count; k++)
            {
                var e = foes[k];
                if (e != null && !e.dead && (e.Pos - Pos).sqrMagnitude <= dist * dist) n++;
            }
            return n;
        }

        /// Compagnon : lance les compétences de sa barre (compétences 1 et 2, emplacement doré) selon leur réglage.
        /// La mobilité est gérée à part (TryMobility), l'attaque de base est toujours utilisée.
        void AiSkills(Actor foe)
        {
            if (Time.time < nextAiSkill) return;
            nextAiSkill = Time.time + 0.5f;
            var g = Game.I;
            float fd = foe != null ? (foe.Pos - Pos).magnitude : float.MaxValue;
            for (int slot = Database.SlotSkill1; slot <= Database.SlotUlt; slot++)
            {
                int i = bar[slot];
                if (i < 0 || aiMode[i] == 2) continue;
                var s = cls.skills[i];
                if (charges[i] <= 0 || mp < Cost(i)) continue;
                bool high = aiMode[i] == 1;
                bool use = false;
                if (s.cat == SkillCat.Ultime)
                {
                    if (s.kind == SkillKind.HealAll)
                    {
                        // Ultime de soin : un allié est tombé, ou quelqu'un est vraiment bas.
                        bool fallen = false;
                        for (int k = 0; k < g.party.Count; k++) if (g.party[k].dead) fallen = true;
                        var low = g.MostWounded();
                        use = fallen || (low != null && low.hp / low.maxHp < (high ? AiUltHealAtHigh : AiUltHealAt));
                    }
                    else
                    {
                        // Normal : contre un boss ou une meute de 3. Élevé : dès qu'un ennemi est à portée.
                        float reach = s.range > 0f ? s.range : Mathf.Max(range, s.radius);
                        bool inReach = foe != null && fd <= reach + 0.3f;
                        use = inReach && (high || g.bossActive != null || FoesWithin(AiUltCrowdRange) >= AiUltCrowd);
                    }
                }
                else switch (s.kind)
                {
                    case SkillKind.Heal:
                        var w = g.MostWounded();
                        use = w != null && w.hp / w.maxHp < (high ? 0.8f : 0.55f);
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
                        use = foe != null && fd <= s.radius && (high || Random.value < 0.4f);
                        break;
                    case SkillKind.Trap:
                        use = foe != null && fd < 3f && (high || Random.value < 0.3f);
                        break;
                    default:
                        use = foe != null && fd <= Mathf.Max(s.range, range) && (high || Random.value < 0.4f);
                        break;
                }
                if (use && UseSkill(i, foe != null ? foe.Pos - Pos : facing, false)) return;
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
            nextAttack = Time.time + MobInterval() + mob.windup;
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

        // ------------------------------------------------------------------ élites

        /// Fait de ce monstre le chef d'élite de sa meute : plus gros, teinté, entouré d'un halo, nom complété
        /// (« Loup gris enragé »), x3 PV, x1,5 dégâts, et un trait (Database.Trait…).
        public void MakeElite(int trait)
        {
            if (mob == null || mob.boss || elite) return;
            elite = true;
            eliteTrait = Mathf.Clamp(trait, Database.TraitFast, Database.EliteTraitCount);
            enraged = false;
            shieldShown = false;
            baseScale *= Database.EliteScale;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            string adj = (mob.fem ? Database.TraitAdjFem : Database.TraitAdjMasc)[eliteTrait];
            displayName = mob.name + " " + adj;
            Color tc = Database.TraitColors[eliteTrait];
            tint = Color.Lerp(Color.white, tc, EliteTintK);
            Recompute(true);
            if (eliteHalo == null)
            {
                var hg = new GameObject("halo elite");
                hg.transform.SetParent(transform, false);
                hg.transform.localPosition = new Vector3(0f, -halfH * 0.6f, 0f);
                hg.transform.localScale = new Vector3(EliteHaloSize, EliteHaloSize * 0.6f, 1f);
                eliteHalo = hg.AddComponent<SpriteRenderer>();
                eliteHalo.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                eliteHalo.sortingOrder = 4;
            }
            if (label != null) Destroy(label);
            label = Art.WorldText(transform, displayName, Color.Lerp(tc, Color.white, 0.3f), 0.2f, new Vector3(0, halfH + 0.34f, 0)).gameObject;
        }

        /// Le chef d'élite redevient un monstre ordinaire (quand il réapparaît : pas d'élite à la chaîne).
        void ClearElite()
        {
            if (!elite) return;
            elite = false;
            eliteTrait = Database.TraitNone;
            enraged = false;
            shieldShown = false;
            baseScale /= Database.EliteScale;
            displayName = mob.name;
            tint = Color.white;
            if (label != null) { Destroy(label); label = null; }
            if (eliteHalo != null) eliteHalo.enabled = false;
        }

        /// Temps entre deux coups d'un monstre. Une élite « Enragée » frappe plus vite sous 50 % de PV.
        float MobInterval()
        {
            if (elite && eliteTrait == Database.TraitEnrage && hp < maxHp * Database.EliteEnrageAt) return interval * Database.EliteEnrageInterval;
            return interval;
        }

        /// Vrai si un autre membre de la meute de ce monstre est encore debout (trait « Bouclier »).
        bool PackmateAlive()
        {
            if (pack == 0) return false;
            var all = Game.I.mobs;
            for (int i = 0; i < all.Count; i++)
            {
                var o = all[i];
                if (o != null && o != this && !o.dead && o.pack == pack) return true;
            }
            return false;
        }

        /// Nom du trait de cette élite (« Rapide », « Bouclier »…), "" pour un monstre ordinaire.
        public string TraitName { get { return elite ? Database.TraitNames[Mathf.Clamp(eliteTrait, 0, Database.EliteTraitCount)] : ""; } }

        /// Coup de base d'un monstre sur sa cible.
        public void BasicAttack(Actor t)
        {
            if (t == null || t.dead || Time.time < nextAttack) return;
            if ((t.Pos - Pos).magnitude > range + 0.25f) return;
            nextAttack = Time.time + MobInterval();
            punch = 0.12f;
            Game.I.Damage(this, t, 1f);
        }

        /// Ennemi que vise le coup de base d'un héros : le plus proche à portée + 0,5 case (null s'il n'y en a pas).
        Actor SwingTarget()
        {
            return Game.I.Nearest(this, range + SwingReach);
        }

        /// Coup (ou tir) de base d'un héros : il part TOUJOURS, qu'il y ait une cible ou non (animation, trace de
        /// lame, son de la classe). Il vise l'ennemi le plus proche à portée ; sinon la direction « dir » (manette),
        /// sinon droit devant. Mêlée : tous les ennemis dans un arc frontal d'environ 100° sont touchés.
        /// Distance : un tir part dans la direction visée. C'est la compétence de l'emplacement Attaque : elle rend
        /// des PM quand elle touche et gagne de l'XP comme les autres. Renvoie faux si le coup n'est pas encore prêt.
        public bool Swing(Vector2 dir)
        {
            if (cls == null || dead || spinning || leaping || flurry || casting) return false;    // la toupie remplace les coups
            if (Time.time < nextAttack || Time.time < stunUntil || Time.time < dodgeUntil) return false;
            var g = Game.I;
            // Colosse : +25 % de vitesse d'attaque.
            nextAttack = Time.time + interval / (Time.time < colossusUntil ? Database.ColosseHaste : 1f);
            punch = 0.12f;

            Actor t = SwingTarget();
            if (t != null && (t.Pos - Pos).sqrMagnitude > 0.0001f) dir = t.Pos - Pos;
            else if (dir.sqrMagnitude < 0.05f) dir = facing;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();
            facing = dir;

            int bi = bar[Database.SlotAttack];
            float power = bi >= 0 ? Power(bi) : 1f;
            basicCount++;
            // Son propre à la classe au départ du coup ou du tir (l'impact générique se joue quand le coup porte).
            g.CombatSfx(cls.sfxAttack, null, this);

            if (cls.ranged)
            {
                // Palier 5 du Carreau : 1 tir sur 4 traverse. Les PM et l'XP arrivent à l'impact (ProjectileLanded).
                int pierce = Step(bi, "carreau", Database.SkillStep1) && basicCount % Database.CarreauPierceEvery == 0 ? Database.PierceAll : 0;
                if (t != null) Projectile.Spawn(this, t, power, cls.color, 0f, 0f, cls.sfxImpact, bi, pierce);
                else Projectile.SpawnFree(this, dir, range, power, cls.color, cls.sfxImpact, bi, pierce);
                return true;
            }

            // Mêlée : trace de lame devant le héros, puis tout ce qui est dans l'arc prend le coup.
            Fx.Slash(Pos, dir, range + SwingReach, SwingArc, Color.Lerp(cls.color, Color.white, 0.6f));
            // Palier 5 de la Taille : 1 coup sur 3 a un arc plus large et plus long.
            bool wide = Step(bi, "taille", Database.SkillStep1) && basicCount % Database.TailleArcEvery == 0;
            float reach = wide ? Mathf.Max(range + SwingReach, Database.TailleArcRange + SwingReach) : range + SwingReach;
            float minDot = wide ? Database.TailleArcDot : SwingDot;
            if (wide) Fx.Ring(Pos + dir * 0.6f, reach, new Color(1f, 0.8f, 0.5f, 0.4f), 0.2f);
            bool stuns = Step(bi, "coup_ecu", Database.SkillStep1) && basicCount % Database.EcuStunEvery == 0;      // palier 5
            bool twice = Step(bi, "lames_jumelles", Database.SkillStep1) && Random.value < Database.LamesDoubleChance;   // palier 5
            var foes = g.Foes(this);
            int hits = 0;
            float dealt = 0f;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead) continue;
                Vector2 to = f.Pos - Pos;
                float fd = to.magnitude;
                // Un ennemi collé au héros est toujours dans l'arc.
                if (fd > reach || (fd > SwingClose && Vector2.Dot(to / fd, dir) < minDot)) continue;
                float d = g.Damage(this, f, power);
                if (d <= 0f) continue;
                hits++;
                dealt += d;
                if (twice && !f.dead) dealt += g.Damage(this, f, power);
                if (stuns && !f.dead) f.Stun(Database.EcuStun);
            }
            BasicLanded(bi, t, dealt, hits);
            return true;
        }

        /// Un coup de base a porté : PM rendus, XP de l'attaque, et effets de palier qui dépendent des dégâts.
        void BasicLanded(int bi, Actor t, float dealt, int hits)
        {
            if (bi < 0 || hits <= 0 || dead) return;
            var s = cls.skills[bi];
            mp = Mathf.Min(maxMp, mp + s.pmHit + gearManaHit);
            if (gearLifeHit > 0f) Heal(gearLifeHit, false);     // « PV par coup » de l'équipement
            AwardUse(bi, hits, false);
            if (dealt <= 0f) return;
            if (Step(bi, "trait_lumineux", Database.SkillStep1))
            {
                // Palier 5 du Trait lumineux : chaque tir soigne l'allié le plus blessé.
                var w = Game.I.MostWounded();
                if (w != null && w.hp < w.maxHp) w.Heal(Mathf.Max(1f, dealt * Database.TraitHealShare));
            }
            if (t != null && !t.dead && Step(bi, "etincelle", Database.SkillStep1) && Random.value < Database.EtincelleBurnChance)
            {
                // Palier 5 de l'Étincelle : la cible brûle (0,3 x l'attaque sur 3 s).
                t.Burn(this, Database.EtincelleBurn / Database.EtincelleBurnTime, Database.EtincelleBurnTime);
                Fx.Text(t.Pos, "Brûlure", new Color(1f, 0.6f, 0.3f), 0.3f);
            }
        }

        /// Appelé par un projectile de ce héros quand il touche. « hits » = ennemis touchés (explosion et
        /// traversée comprises), « at » = point d'impact.
        public void ProjectileLanded(int i, Actor t, Vector2 at, float dealt, int hits)
        {
            if (cls == null || i < 0 || i >= cls.skills.Length) return;
            var s = cls.skills[i];
            if (s.cat == SkillCat.Attaque) { BasicLanded(i, t, dealt, hits); return; }
            if (Step(i, "boule_feu", Database.SkillStep1))
            {
                // Palier 5 de la Boule de feu : le sol brûle 2 s à l'endroit de l'explosion.
                GroundArea.Spawn(this, at, s.radius, Database.BouleBurnTime, new Color(1f, 0.45f, 0.15f, 0.35f), Database.BouleBurn);
            }
            AwardUse(i, hits, false);
        }

        /// Lance la compétence de l'emplacement « slot » de la barre. « dir » : direction de la manette (mobilité).
        public bool UseSlot(int slot, Vector2 dir)
        {
            if (cls == null || bar == null || slot < 0 || slot >= bar.Length) return false;
            int i = bar[slot];
            if (i < 0) return false;
            return UseSkill(i, dir, false);
        }

        /// Lance la compétence numéro « i » de la classe. « dir » sert aux mobilités ; « moveOnly » : la mobilité
        /// ne vise aucun ennemi (compagnon qui rejoint le meneur ou qui s'écarte).
        public bool UseSkill(int i, Vector2 dir, bool moveOnly)
        {
            var g = Game.I;
            if (g == null || dead || cls == null || i < 0 || i >= cls.skills.Length) return false;
            var s = cls.skills[i];
            if (s.cat == SkillCat.Passif || s.cat == SkillCat.Attaque) return false;
            bool isLeader = g.Leader == this;
            if (Time.time < stunUntil || Time.time < dodgeUntil || leaping || flurry || casting) return false;
            // Pendant un tourbillon, seule la mobilité reste possible (toupie puis saut dans la meute suivante).
            if (spinning && s.cat != SkillCat.Mobilite) return false;
            RefillCharges();
            if (charges[i] <= 0) { if (isLeader) g.hud.Toast("Pas encore prêt"); return false; }
            float cost = Cost(i);
            if (mp < cost) { if (isLeader) g.hud.Toast("Pas assez de PM"); return false; }

            float power = Power(i);
            bool step1 = skillLv[i] >= Database.SkillStep1;        // palier 5 atteint
            Actor t = target != null && !target.dead ? target : g.Nearest(this, SkillTargetRange);
            bool needTarget = s.kind == SkillKind.MeleeSingle || s.kind == SkillKind.Projectile || s.kind == SkillKind.AreaAtTarget
                              || s.kind == SkillKind.Debuff || s.kind == SkillKind.LineShot || s.kind == SkillKind.Meteor;
            if (needTarget && (t == null || (t.Pos - Pos).magnitude > s.range + 0.3f))
            {
                if (isLeader) g.hud.Toast("Aucune cible à portée");
                return false;
            }

            // « hits » : ennemis touchés (pour l'XP). « useful » : la compétence a servi sans toucher.
            // « later » : l'XP sera donnée plus tard (à l'impact du projectile, à la fin de la toupie…).
            int hits = 0;
            bool useful = false, later = false;
            bool foeNear = g.Nearest(this, Database.BuffXpRange) != null;
            var foes = g.Foes(this);
            switch (s.kind)
            {
                case SkillKind.MeleeSingle:
                    if (g.Damage(this, t, power) > 0f) hits = 1;
                    if (s.stun > 0f) t.Stun(s.stun);
                    Fx.Ring(t.Pos, 0.8f, new Color(1f, 1f, 0.7f, 0.6f), 0.2f);
                    if (step1 && s.id == "coup_justice")
                    {
                        // Palier 5 : les ennemis autour de la cible sont étourdis aussi.
                        for (int k = 0; k < foes.Count; k++)
                        {
                            var f = foes[k];
                            if (f == null || f == t || f.dead || (f.Pos - t.Pos).magnitude > Database.JusticeSplashRange) continue;
                            f.Stun(Database.JusticeSplashStun);
                        }
                        Fx.Ring(t.Pos, Database.JusticeSplashRange, new Color(1f, 1f, 0.7f, 0.4f), 0.3f);
                    }
                    if (step1 && s.id == "double_frappe" && !t.dead)
                    {
                        // Palier 5 : un 3e coup, plus léger.
                        if (g.Damage(this, t, Database.DoubleFrappeThird * LvMult(i)) > 0f) hits = 1;
                    }
                    break;
                case SkillKind.MeleeArea:
                    for (int k = 0; k < foes.Count; k++)
                        if (!foes[k].dead && (foes[k].Pos - Pos).magnitude <= s.radius && g.Damage(this, foes[k], power) > 0f) hits++;
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.8f, 0.5f, 0.5f), 0.3f);
                    break;
                case SkillKind.Whirl:
                    // Palier 5 du Tourbillon : un coup de plus.
                    StartCoroutine(WhirlRoutine(s, i, power * s.hitMult, s.hits + (step1 ? Database.TourbillonExtraHits : 0)));
                    later = true;
                    break;
                case SkillKind.Projectile:
                    int pierce = 0;
                    if (step1 && s.id == "tir_perforant") pierce = Database.PierceAll;      // traverse toute la ligne
                    else if (step1 && s.id == "lumiere_sacree") pierce = 1;                 // touche un 2e ennemi en ligne
                    Projectile.Spawn(this, t, power, Color.Lerp(cls.color, Color.white, 0.4f), s.radius, s.slow, cls.sfxImpact, i, pierce);
                    later = true;
                    break;
                case SkillKind.AreaAtTarget:
                    Vector2 c = t.Pos;
                    for (int k = 0; k < foes.Count; k++)
                    {
                        var f = foes[k];
                        if (f == null || f.dead || (f.Pos - c).magnitude > s.radius) continue;
                        if (g.Damage(this, f, power) > 0f) hits++;
                        if (f.dead) continue;
                        if (s.slow > 0f) f.Slow(s.slow);
                        if (step1 && s.id == "pluie_givre" && f.mob != null && !f.mob.boss)
                        {
                            // Palier 5 : touché par deux pluies de suite, l'ennemi gèle (pas les boss).
                            if (Time.time - f.frostAt < Database.GivreMemory)
                            {
                                f.Stun(Database.GivreFreeze);
                                f.frostAt = -100f;
                                Fx.Text(f.Pos, "Gelé", new Color(0.7f, 0.9f, 1f), 0.3f);
                            }
                            else f.frostAt = Time.time;
                        }
                    }
                    Fx.Ring(c, s.radius, new Color(0.6f, 0.85f, 1f, 0.55f), 0.5f);
                    break;
                case SkillKind.Heal:
                    var w = g.MostWounded();
                    if (w == null) w = this;
                    float amount = 12f + atk * power * 1.5f;
                    float healed = w.Heal(amount);
                    if (step1 && s.id == "priere_lumiere")
                    {
                        // Palier 5 : un 2e allié (le plus blessé des autres) reçoit la moitié du soin.
                        Actor second = null;
                        float br = 1f;
                        for (int k = 0; k < g.party.Count; k++)
                        {
                            var p = g.party[k];
                            if (p == w || p.dead) continue;
                            float r = p.hp / p.maxHp;
                            if (r < br) { br = r; second = p; }
                        }
                        if (second != null) healed += second.Heal(amount * Database.PriereSecondShare);
                    }
                    useful = healed >= 1f;
                    break;
                case SkillKind.BuffAtk:
                    for (int k = 0; k < g.party.Count; k++)
                    {
                        var p = g.party[k];
                        if (p.dead) continue;
                        p.atkBuffUntil = Time.time + s.duration;
                        p.atkBuffK = Database.CriAtk * LvMult(i);
                    }
                    Fx.Ring(Pos, 2.5f, new Color(1f, 0.5f, 0.3f, 0.4f), 0.5f);
                    Fx.Text(Pos, "Attaque +", new Color(1f, 0.7f, 0.4f));
                    if (step1 && s.id == "cri_guerre")
                    {
                        // Palier 5 : les ennemis proches reculent, et leur attaque annoncée est annulée
                        // (un très court étourdissement coupe la morsure en préparation). Pas les boss.
                        for (int k = 0; k < foes.Count; k++)
                        {
                            var f = foes[k];
                            if (f == null || f.dead || f.mob == null || f.mob.boss) continue;
                            Vector2 away = f.Pos - Pos;
                            if (away.magnitude > Database.CriPushRange) continue;
                            if (away.sqrMagnitude < 0.0001f) away = facing;
                            f.knock = away.normalized * (Database.CriPush * KnockDecay);
                            f.Stun(Database.CriInterrupt);
                        }
                        Fx.Ring(Pos, Database.CriPushRange, new Color(1f, 0.7f, 0.4f, 0.35f), 0.35f);
                    }
                    useful = foeNear;
                    break;
                case SkillKind.BuffCrit:
                    for (int k = 0; k < g.party.Count; k++)
                    {
                        var p = g.party[k];
                        if (p.dead) continue;
                        p.critBuffUntil = Time.time + s.duration;
                        p.critBuffK = Database.BenedictionCrit * LvMult(i);
                        if (step1 && s.id == "benediction") p.dmgBuffUntil = Time.time + s.duration;     // palier 5 : +10 % de dégâts
                    }
                    Fx.Ring(Pos, 2.5f, new Color(1f, 1f, 0.6f, 0.4f), 0.5f);
                    Fx.Text(Pos, "Critique +", new Color(1f, 1f, 0.6f));
                    useful = foeNear;
                    break;
                case SkillKind.Taunt:
                    float taunt = s.duration * LvMult(i);
                    for (int k = 0; k < foes.Count; k++)
                    {
                        var f = foes[k];
                        if (f == null || f.dead || (f.Pos - Pos).magnitude > s.radius) continue;
                        f.tauntBy = this; f.tauntUntil = Time.time + taunt; f.target = this;
                        hits++;
                    }
                    if (step1 && s.id == "provocation") Guard(taunt, Database.ProvocGuard);     // palier 5 : il encaisse mieux
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.9f, 0.4f, 0.35f), 0.4f);
                    useful = foeNear;
                    break;
                case SkillKind.Dash:
                    if (!moveOnly && t != null && (t.Pos - Pos).magnitude <= s.range + 0.3f)
                    {
                        // Surgit dans le dos de la cible ; ce coup et le suivant sont critiques.
                        Vector2 to = t.Pos - Pos;
                        if (to.sqrMagnitude < 0.01f) to = facing;
                        to.Normalize();
                        Vector2 behind = t.Pos + to * 0.8f;
                        if (!World.Walkable(behind, BodyRadius)) behind = t.Pos - to * 0.8f;
                        if (World.Walkable(behind, BodyRadius) && World.SameArea(Pos, behind)) transform.position = behind;
                        nextCrit = true;
                        if (g.Damage(this, t, power) > 0f) hits = 1;
                        nextCrit = true;
                    }
                    else
                    {
                        // Sans cible : saut de 4 cases dans la direction de la manette (ou droit devant).
                        if (dir.sqrMagnitude < 0.05f) dir = facing;
                        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
                        dir.Normalize();
                        Vector2 from = Pos;
                        Vector2 land = LandingSpot(from, dir, Database.DashFree);
                        transform.position = land;
                        facing = dir;
                        Fx.Ring(from, 0.7f, new Color(0.6f, 0.5f, 0.8f, 0.5f), 0.25f);
                        Fx.Ring(land, 0.7f, new Color(0.6f, 0.5f, 0.8f, 0.5f), 0.25f);
                        useful = g.Nearest(this, Database.MobXpRange) != null;
                    }
                    break;
                case SkillKind.Debuff:
                    t.vulnUntil = Time.time + s.duration;
                    t.vulnK = Database.FaiblesseVuln * LvMult(i);
                    Fx.Text(t.Pos, "Exposé", new Color(0.8f, 0.5f, 1f));
                    hits = 1;
                    if (step1 && s.id == "faiblesse")
                    {
                        // Palier 5 : deux voisins de la cible sont exposés aussi.
                        int extra = Database.FaiblesseExtra;
                        for (int k = 0; k < foes.Count && extra > 0; k++)
                        {
                            var f = foes[k];
                            if (f == null || f == t || f.dead || (f.Pos - t.Pos).magnitude > Database.FaiblesseSpread) continue;
                            f.vulnUntil = t.vulnUntil;
                            f.vulnK = t.vulnK;
                            Fx.Text(f.Pos, "Exposé", new Color(0.8f, 0.5f, 1f), 0.3f);
                            extra--;
                            hits++;
                        }
                    }
                    break;
                case SkillKind.Trap:
                    Trap.Spawn(this, Pos, power, s.radius, s.stun, i);
                    if (step1 && s.id == "piege")
                    {
                        // Palier 5 : un 2e piège, posé juste devant le héros (ou derrière si la place manque).
                        Vector2 side = facing.sqrMagnitude > 0.01f ? facing.normalized : Vector2.down;
                        Vector2 p2 = Pos + side * Database.PiegeSecondGap;
                        if (!World.Walkable(p2, BodyRadius)) p2 = Pos - side * Database.PiegeSecondGap;
                        if (World.Walkable(p2, BodyRadius)) Trap.Spawn(this, p2, power, s.radius, s.stun, i);
                    }
                    later = true;
                    break;
                case SkillKind.Shield:
                    shield = 15f + atk * power * 1.5f;
                    shieldBurst = step1 && s.id == "bouclier_mana";       // palier 5 : il explose en cassant
                    shieldBurstPower = Database.BouclierBurst * LvMult(i);
                    Fx.Ring(Pos, 1f, new Color(0.4f, 0.6f, 1f, 0.6f), 0.5f);
                    Fx.Text(Pos, "Bouclier", new Color(0.6f, 0.8f, 1f));
                    useful = foeNear;
                    break;
                case SkillKind.Leap:
                    if (!Leap(s, i, dir, !moveOnly)) return false;
                    later = true;
                    break;
                case SkillKind.Dodge:
                    if (!Dodge(s, i, dir)) return false;
                    later = true;
                    break;
                case SkillKind.SelfBuff:
                    // Colosse : la durée passe à 15 s au palier 5.
                    colossusUntil = Time.time + (step1 ? Database.ColosseTimeP5 : s.duration);
                    stunUntil = 0f;
                    knock = Vector2.zero;
                    punch = 0.2f;
                    Fx.Ring(Pos, 2.2f, GoldFx, 0.6f);
                    Fx.Text(Pos, s.name + " !", new Color(1f, 0.85f, 0.4f), 0.45f);
                    g.Shake(0.12f);
                    useful = foeNear;
                    break;
                case SkillKind.Dome:
                    // Rempart de lumière : zone posée, qui protège et soigne le groupe et ralentit les ennemis.
                    GroundArea.Spawn(this, Pos, s.radius, step1 ? Database.RempartTimeP5 : s.duration, new Color(1f, 0.92f, 0.55f, 0.3f),
                        0f, Database.RempartHeal * LvMult(i), Database.RempartSlow, Database.RempartGuard);
                    Fx.Ring(Pos, s.radius, GoldFx, 0.5f);
                    Fx.Text(Pos, s.name, new Color(1f, 0.9f, 0.5f), 0.4f);
                    useful = foeNear;
                    break;
                case SkillKind.MultiStrike:
                    StartCoroutine(FlurryRoutine(s, i, power, step1 ? Database.EntaillesP5 : s.hits));
                    later = true;
                    break;
                case SkillKind.LineShot:
                    StartCoroutine(LineShotRoutine(s, i, t, step1 ? Database.LanterneWidthP5 : s.width));
                    later = true;
                    break;
                case SkillKind.HealAll:
                    // Aube : tout le groupe à 100 %, plus d'étourdissement ni de ralentissement, les tombés se relèvent.
                    float given = 0f;
                    bool raised = false, anyDown = false;
                    for (int k = 0; k < g.party.Count; k++)
                    {
                        var p = g.party[k];
                        if (p.dead || p.hp < p.maxHp - 0.5f) anyDown = true;
                    }
                    if (!anyDown)
                    {
                        // Rien à soigner : on ne gâche pas 90 s de recharge.
                        if (isLeader) g.hud.Toast("Tout le groupe est en pleine forme");
                        return false;
                    }
                    for (int k = 0; k < g.party.Count; k++)
                    {
                        var p = g.party[k];
                        if (p.dead)
                        {
                            p.Revive(Database.AubeRevive);
                            raised = true;
                            Fx.Text(p.Pos, "Relevé !", new Color(1f, 0.95f, 0.6f), 0.42f);
                        }
                        else given += p.Heal(p.maxHp);
                        p.stunUntil = 0f;
                        p.slowUntil = 0f;
                        if (step1) p.Guard(Database.AubeGuardTime, Database.AubeGuard);      // palier 5
                        Fx.Ring(p.Pos, 1.3f, new Color(1f, 0.95f, 0.6f, 0.5f), 0.6f);
                    }
                    Fx.Ring(Pos, 4f, GoldFx, 0.7f);
                    useful = raised || given >= 1f;
                    break;
                case SkillKind.Meteor:
                    // Chute d'étoile : le rayon passe à 4,5 cases au palier 5. L'XP arrive à l'impact.
                    DelayedBlast.Spawn(this, i, t.Pos, step1 ? Database.EtoileRadiusP5 : s.radius, s.delay, power, s.dot * LvMult(i), s.dotTime);
                    later = true;
                    break;
            }

            // Son de la compétence au lancement. Repli : le son de soin pour les soins, un son marqué pour un
            // ultime dont le fichier manque encore, rien pour les autres (leur impact générique se joue quand le
            // coup porte). Le Bond, lui, sonne à l'atterrissage.
            if (s.kind != SkillKind.Leap)
            {
                string fallback = s.kind == SkillKind.Heal || s.kind == SkillKind.HealAll ? Database.SfxHeal
                    : (s.cat == SkillCat.Ultime ? Database.SfxCrit : null);
                g.CombatSfx(s.sfx, fallback, this);
            }

            mp -= cost;
            SpendCharge(i);
            if (!later) AwardUse(i, hits, useful);
            return true;
        }

        /// Tourbillon : le héros tourne et frappe « count » fois tout ce qui l'entoure. Il peut se déplacer
        /// pendant ce temps (plus lentement) ; ses coups de base attendent la fin.
        /// Impression de vitesse : l'image change de direction 12 fois par seconde (LateUpdate), une lame claire
        /// tourne vite en laissant derrière elle des images fantômes qui s'estompent, un anneau translucide
        /// marque le cercle balayé, et de la poussière est projetée vers l'extérieur.
        IEnumerator WhirlRoutine(SkillDef s, int idx, float hitPower, int count)
        {
            if (blade == null)
            {
                var b = new GameObject("lame");
                b.transform.SetParent(transform, false);
                blade = b.AddComponent<SpriteRenderer>();
                blade.sprite = Art.White;
                blade.color = BladeColor;
                blade.enabled = false;
                var tr = new GameObject("sillage");
                tr.transform.SetParent(transform, false);
                trail = tr.AddComponent<SpriteRenderer>();
                trail.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
                trail.color = TrailColor;
                trail.enabled = false;
            }
            blade.transform.localScale = new Vector3(s.radius * 2f, BladeWidth, 1f);
            // Dans l'image d'anneau, le trait est à 0,4 unité du centre.
            trail.transform.localScale = Vector3.one * (s.radius * 0.92f / 0.4f);
            spinMove = s.moveMult;
            spinT = 0f;
            spinning = true;
            whirlSeen.Clear();
            // Avec un coup de plus (palier 5), la rotation dure un tour de plus.
            float total = Mathf.Max(s.duration, count * s.hitEvery);

            int done = 0;
            float ghostT = 0f, dustT = 0f;
            while (spinT < total)
            {
                if (!Halted)
                {
                    // Premier coup tout de suite, puis un toutes les « hitEvery » secondes.
                    if (done < count && spinT >= done * s.hitEvery)
                    {
                        WhirlHit(s, hitPower);
                        done++;
                    }
                    float ang = -spinT / BladeTurn * 360f;
                    ghostT += Time.deltaTime;
                    if (ghostT >= GhostEvery)
                    {
                        // Image fantôme de la lame, laissée là où elle vient de passer.
                        ghostT = 0f;
                        Fx.Ghost(Pos, ang, s.radius * 2f, BladeWidth * 1.6f, GhostColor, GhostLife, sr.sortingOrder - 1);
                    }
                    dustT += Time.deltaTime;
                    if (dustT >= DustEvery)
                    {
                        // Poussière projetée vers l'extérieur, du bout de la lame.
                        dustT = 0f;
                        float a = ang * Mathf.Deg2Rad;
                        Vector2 o = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                        Fx.Dust(Pos + o * s.radius * 0.8f, o * DustSpeed, DustColor);
                        Fx.Dust(Pos - o * s.radius * 0.8f, -o * DustSpeed, DustColor);
                    }
                    spinT += Time.deltaTime;
                }
                yield return null;
            }
            spinning = false;
            // XP : on compte les ennemis différents touchés par cette activation, pas les coups.
            AwardUse(idx, whirlSeen.Count, false);
            whirlSeen.Clear();
        }

        void WhirlHit(SkillDef s, float hitPower)
        {
            var g = Game.I;
            var foes = g.Foes(this);
            Vector2 c = Pos;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead || (f.Pos - c).magnitude > s.radius) continue;
                if (g.Damage(this, f, hitPower) <= 0f) continue;
                if (!whirlSeen.Contains(f)) whirlSeen.Add(f);
                // Petit éclat blanc sur chaque ennemi touché, à chaque coup.
                Fx.Ring(f.Pos, 0.55f, new Color(1f, 1f, 1f, 0.85f), 0.12f);
            }
            punch = 0.1f;
            Fx.Ring(c, s.radius, new Color(1f, 0.8f, 0.5f, 0.45f), 0.22f);
        }

        /// Prochaine victime de Mille entailles : l'ennemi debout suivant dans la liste, à portée de « center ».
        /// S'il n'y en a qu'un (un boss seul), c'est toujours lui.
        Actor NextStrikeTarget(Actor prev, Vector2 center, float reach)
        {
            var foes = Game.I.Foes(this);
            int n = foes.Count;
            if (n == 0) return null;
            int start = prev != null ? foes.IndexOf(prev) : -1;
            for (int k = 1; k <= n; k++)
            {
                var f = foes[(start + k + n) % n];
                if (f != null && !f.dead && (f.Pos - center).magnitude <= reach) return f;
            }
            return null;
        }

        /// Mille entailles : le Voleur disparaît dans une série de frappes critiques, intouchable. La première
        /// vise sa cible, les suivantes passent d'un ennemi à l'autre autour du point de départ.
        IEnumerator FlurryRoutine(SkillDef s, int idx, float power, int strikes)
        {
            var g = Game.I;
            flurry = true;
            casting = true;
            castTint = UltCastTint;
            knock = Vector2.zero;
            Vector2 center = Pos;
            float every = s.duration / Mathf.Max(1, strikes);
            int landed = 0;
            Actor cur = target != null && !target.dead && (target.Pos - center).magnitude <= s.range ? target : null;
            for (int n = 0; n < strikes; n++)
            {
                if (cur == null || cur.dead) cur = NextStrikeTarget(cur, center, s.range);
                if (cur != null)
                {
                    // Il surgit contre sa victime, du côté d'où il vient.
                    Vector2 to = cur.Pos - Pos;
                    if (to.sqrMagnitude < 0.01f) to = facing;
                    to.Normalize();
                    Vector2 spot = cur.Pos - to * Database.EntaillesGap;
                    if (World.Walkable(spot, BodyRadius) && World.SameArea(center, spot)) transform.position = spot;
                    facing = to;
                    punch = 0.14f;
                    nextCrit = true;                // toutes les frappes sont critiques
                    if (g.Damage(this, cur, power) > 0f) landed++;
                    nextCrit = false;
                    Fx.Ring(cur.Pos, 0.9f, new Color(0.8f, 0.6f, 1f, 0.6f), 0.18f);
                }
                yield return Wait(every);
                // Frappe suivante sur un autre ennemi s'il y en a un.
                cur = NextStrikeTarget(cur, center, s.range);
            }
            flurry = false;
            casting = false;
            AwardUse(idx, landed, false);
        }

        /// Tir de lanterne : le Chasseur vise « delay » secondes (bande dorée au sol), puis un rayon traverse tout.
        /// Le premier ennemi sur la ligne prend le coup entier, les suivants un coup plus faible et un recul.
        IEnumerator LineShotRoutine(SkillDef s, int idx, Actor aim, float width)
        {
            var g = Game.I;
            casting = true;
            castTint = UltCastTint;
            Vector2 origin = Pos;
            Vector2 dir = aim != null ? aim.Pos - origin : facing;
            if (dir.sqrMagnitude < 0.0001f) dir = facing.sqrMagnitude > 0.0001f ? facing : Vector2.down;
            dir.Normalize();
            facing = dir;
            Fx.Line(origin, origin + dir * s.range, width, s.delay, true);
            yield return Wait(s.delay);
            casting = false;

            float half = width * 0.5f + BodyRadius;
            var foes = g.Foes(this);
            // Premier passage : qui est le premier sur la ligne ?
            Actor first = null;
            float best = float.MaxValue;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead || !Fx.OnLine(origin, dir, s.range, f.Pos, half)) continue;
                float along = Vector2.Dot(f.Pos - origin, dir);
                if (along < best) { best = along; first = f; }
            }
            int hits = 0;
            float lv = LvMult(idx);
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead || !Fx.OnLine(origin, dir, s.range, f.Pos, half)) continue;
                if (g.Damage(this, f, (f == first ? s.power : s.power2) * lv) > 0f) hits++;
                if (!f.dead && f.mob != null && !f.mob.boss) f.knock = dir * (Database.LanternePush * KnockDecay);
            }
            Fx.Beam(origin, origin + dir * s.range, width, new Color(1f, 0.95f, 0.7f, 0.85f), 0.25f);
            g.Shake(0.18f);
            punch = 0.16f;
            AwardUse(idx, hits, false);
        }

        /// Renvoie faux si le coup a été esquivé (aucun effet d'impact à jouer).
        public bool TakeDamage(float dmg, Actor src, bool isCrit)
        {
            if (dead) return false;
            // Intouchable pendant une esquive, un bond ou Mille entailles.
            if (leaping || flurry || Time.time < dodgeUntil)
            {
                Fx.Text(Pos, "Esquive", new Color(0.8f, 0.9f, 1f));
                // Une esquive qui évite un coup a servi : XP de mobilité, une seule fois.
                if (mobPending >= 0)
                {
                    int mi = mobPending;
                    mobPending = -1;
                    AwardUse(mi, 0, true);
                }
                return false;
            }
            if (Time.time < guardUntil) dmg *= 1f - Mathf.Clamp01(guardK);
            if (elite && eliteTrait == Database.TraitShield && PackmateAlive())
            {
                // Élite « Bouclier » : protégée tant qu'un compagnon de meute vit. Il faut d'abord tuer la meute.
                dmg *= 1f - Database.EliteShieldGuard;
                Fx.Ring(Pos, 0.9f, new Color(0.5f, 0.72f, 1f, 0.55f), 0.18f);
                if (!shieldShown)
                {
                    shieldShown = true;
                    Fx.Text(Pos + Vector2.up * 0.5f, "Bouclier : tue sa meute !", new Color(0.6f, 0.8f, 1f), 0.36f);
                }
            }
            if (shield > 0f)
            {
                float absorbed = Mathf.Min(shield, dmg);
                shield -= absorbed;
                dmg -= absorbed;
                if (shield <= 0f && shieldBurst) ShieldBurst();
            }
            hp -= dmg;
            lastHurtAt = Time.time;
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
            if (hp <= 0f) { Die(); return true; }
            if (elite && eliteTrait == Database.TraitEnrage && !enraged && hp < maxHp * Database.EliteEnrageAt)
            {
                // Élite « Enragée » : sous la moitié de ses PV, elle rougit et frappe plus vite (voir MobInterval).
                enraged = true;
                tint = Color.Lerp(Color.white, Database.TraitColors[Database.TraitEnrage], EnrageTintK);
                Fx.Text(Pos + Vector2.up * 0.5f, "Enragé !", new Color(1f, 0.45f, 0.35f), 0.4f);
                Fx.Ring(Pos, 1.3f, new Color(1f, 0.35f, 0.25f, 0.55f), 0.3f);
            }
            if (cls != null)
            {
                // Passif du Barbare : un petit texte quand la Rage s'allume.
                bool raging = RageBonus() > 0f;
                if (raging && !rageOn) Fx.Text(Pos + Vector2.up * 0.3f, "Rage !", new Color(1f, 0.5f, 0.3f), 0.4f);
                rageOn = raging;
            }
            return true;
        }

        /// Palier 5 du Bouclier de mana : en cassant, il blesse et repousse les ennemis autour.
        void ShieldBurst()
        {
            shieldBurst = false;
            var g = Game.I;
            var foes = g.Foes(this);
            Vector2 c = Pos;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead) continue;
                Vector2 away = f.Pos - c;
                if (away.magnitude > Database.BouclierBurstRadius) continue;
                g.Damage(this, f, shieldBurstPower);
                if (f.dead || f.mob == null || f.mob.boss) continue;
                if (away.sqrMagnitude < 0.0001f) away = facing;
                f.knock = away.normalized * (Database.BouclierPush * KnockDecay);
            }
            Fx.Ring(c, Database.BouclierBurstRadius, new Color(0.5f, 0.7f, 1f, 0.6f), 0.35f);
        }

        void Die()
        {
            hp = 0f;
            dead = true;
            target = null;
            casting = false;
            knock = Vector2.zero;
            StopAllCoroutines();
            // Un bond, un tourbillon ou une série de frappes en cours s'arrête avec le héros.
            EndLeap();
            spinning = false;
            flurry = false;
            catchUp = false;
            mobPending = -1;
            rageOn = false;
            shield = 0f;
            shieldBurst = false;
            colossusUntil = 0f;
            burnUntil = 0f;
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
                // Le héros laisse une pierre tombale lumineuse à l'endroit où il est tombé ; son image est cachée
                // jusqu'à ce qu'on le relève.
                sr.enabled = false;
                reviveT = 0f;
                downT = 0f;
                ShowTomb();
                Fx.Text(Pos, "K.O.", new Color(1f, 0.5f, 0.5f), 0.45f);
                Game.I.OnPartyDeath();
            }
        }

        /// Fabrique (une fois) et montre la pierre tombale du héros : une pierre grise et une lueur bleutée au sol.
        void ShowTomb()
        {
            if (tomb == null)
            {
                tomb = new GameObject("tombe");
                tomb.transform.SetParent(transform, false);
                var tg = new GameObject("lueur");
                tg.transform.SetParent(tomb.transform, false);
                tg.transform.localPosition = new Vector3(0f, -halfH * 0.5f, 0f);
                tg.transform.localScale = new Vector3(TombGlow, TombGlow * 0.6f, 1f);
                tombGlow = tg.AddComponent<SpriteRenderer>();
                tombGlow.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                tombGlow.sortingOrder = Fx.GroundOrder;
                var ts = new GameObject("pierre");
                ts.transform.SetParent(tomb.transform, false);
                ts.transform.localPosition = new Vector3(0f, -halfH * 0.2f, 0f);
                ts.transform.localScale = new Vector3(TombW, TombH, 1f);
                tombStone = ts.AddComponent<SpriteRenderer>();
                tombStone.sprite = Art.Get("fx_tombe", Shape.Block, TombStone);
            }
            tomb.SetActive(true);
        }

        void Respawn()
        {
            dead = false;
            dying = false;
            phase2 = false;
            tint = Color.white;
            target = null;
            transform.position = home;
            ClearElite();               // une élite vaincue revient en monstre ordinaire
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            Recompute(true);
            sr.enabled = true;
            sr.color = Color.white;
            if (label != null) label.SetActive(true);
            stunUntil = slowUntil = vulnUntil = tauntUntil = burnUntil = 0f;
            frostAt = -100f;
        }

        public void Revive(float ratio)
        {
            dead = false;
            reviveT = 0f;
            downT = 0f;
            if (tomb != null) tomb.SetActive(false);
            sr.enabled = true;
            hp = Mathf.Max(hp, maxHp * ratio);
            mp = Mathf.Max(mp, maxMp * ratio);
            sr.color = Color.white;
            knock = Vector2.zero;
            stunUntil = slowUntil = dodgeUntil = guardUntil = 0f;
        }
    }
}

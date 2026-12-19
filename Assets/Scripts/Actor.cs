using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    public enum Team { Party, Enemy }

    /// Un combattant : héros du groupe ou monstre.
    /// Bêta 0.13 : la classe est partielle ; les aspects des légendaires sont dans ActorAspects.cs.
    public partial class Actor : MonoBehaviour
    {
        // --- Réglages du ressenti des combats (durées en secondes, vitesses en cases par seconde)
        const float DodgeSpeed = 11f;               // durée et recharge de la roulade : SkillDef « esquive » (Database)
        const float LungeTime = 0.12f;              // durée du bond d'un monstre après son annonce (longueur : MonsterDef.lunge)
        const float SlamRecover = 0.35f, ChargeRecover = 0.6f;                      // récupération du boss après une attaque
        const float BodyRadius = 0.28f;
        const float KnockDecay = Feel.KnockDecay;   // amortissement du recul : une vitesse v fait reculer de v / 12 case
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
        // --- Coup de base des héros (bêta 0.10) : chaque appui donne un coup, même dans le vide, en trois temps :
        // préparation (pose « armé »), contact (pose « frappe », dégâts, trace), récupération. Les réglages
        // chiffrés sont dans Feel et dans les « combo » des classes (Database).
        const int AtkNone = 0, AtkWindup = 1, AtkRecover = 2;
        const int PoseNone = 0, PoseArmed = 1, PoseStrike = 2;
        const float DeformSpeed = 18f;              // vitesse à laquelle un monstre prend sa pose d'annonce
        static readonly Color LilacMote = new Color(0.82f, 0.72f, 1f, 0.9f);
        static readonly Color AmberGlow = new Color(1f, 0.75f, 0.35f, 0.6f);
        static readonly Color SlimePuddle = new Color(0.45f, 0.8f, 0.35f, 0.55f);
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
        // feuille de repos). Cycle en 4 temps : marche1, passage, marche2, passage. L'image de « passage » est la
        // case de la feuille de repos D'ORIGINE (heros_<classe>.png), jamais le profil immobile pieds joints : ses
        // bras et son arme sont dessinés comme sur les images de marche, alors que le profil immobile les tient
        // autrement (l'arme sauterait à chaque pas). Le profil pieds joints ne sert qu'à l'arrêt.
        // Bêta 0.15c (retour iPhone : « de profil il glisse, de dos on dirait un canard ») : depuis la 0.12, le
        // cycle n'alternait plus que marche1 et marche2. De profil, ces deux images ont presque la même silhouette
        // (jambes écartées toutes les deux) : le héros semblait glisser. De dos, les deux genoux se levaient tour à
        // tour sans jamais repasser par les pieds joints, et le squelette ajoutait son propre balancement du
        // bassin, hors cadence : on aurait dit un canard.
        const float HeroUnits = 1.7f;               // taille d'une case de feuille de héros, en unités du monde
        const float WalkFps = 8f;                   // images par seconde à la vitesse de référence (2 pas par cycle de 4 images)
        const float WalkRefSpeed = 3.6f;            // vitesse de marche normale d'un héros (cases par seconde)
        const float WalkRateMin = 0.3f, WalkRateMax = 1.5f;   // le cycle suit la vitesse réelle, dans ces limites
        const float WalkHold = 0.08f;               // un arrêt plus court que cela ne coupe pas le cycle (arrêt sur image)
        // Bêta 0.15d (retour iPhone : « les jambes du Barbare ne sont toujours pas bonnes », celles du compagnon
        // oui). Trois causes trouvées, propres au héros dirigé ou au Barbare :
        // 1) La croix dérive sous le pouce : près d'une diagonale, la direction passait de face à profil et
        //    retour presque à chaque image, et la feuille changeait avec. Il faut maintenant que l'autre axe
        //    l'emporte nettement (DirKeep) pour quitter la direction affichée.
        // 2) Le héros dirigé regardait l'ennemi le plus proche à portée, même en marchant dans l'autre sens : il
        //    reculait en marchant à l'envers. Tant que la croix le fait avancer, il regarde où il va (SteerHold).
        // 3) La case de repos de profil du Barbare a les jambes écartées : voir ClassDef.profilPassage.
        // 4) Croix à demi poussée, le héros dirigé va lentement, mais le cycle ne descendait pas sous 60 % de sa
        //    cadence : les jambes allaient deux fois trop vite et il patinait. Plancher abaissé à 30 % (le
        //    compagnon, lui, marche toujours à pleine vitesse, d'où la différence).
        const float DirKeep = 1.35f;                // l'autre axe doit être 1,35 fois plus fort pour changer d'image
        const float SteerHold = 0.2f;               // après la croix lâchée, ce temps avant de se tourner vers l'ennemi
        // Rebond de marche d'un acteur sans images de marche (forme provisoire). Avec de vraies images, aucun rebond
        // ajouté : il n'était pas calé sur les pas et faisait flotter les pieds (l'image s'étire depuis la taille).
        const float BobPlain = 0.06f;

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
        Rig rig;                      // squelette de déformation (specs/squelettes.md)
        bool rigCast;                 // ce monstre préparait son coup à l'image précédente
        Sprite[] dirSprites;          // bas, haut, gauche, droite
        Sprite[] walk1, walk2;        // images de marche (même ordre), null si les fichiers n'existent pas
        Sprite[] walkPass;            // image de passage du cycle de marche : feuille de repos d'origine (voir WalkFps)
        int dirShown;                 // direction affichée (0 face, 1 dos, 2 gauche, 3 droite), voir DirKeep
        float steerUntil;             // héros dirigé : jusque-là, il regarde où la croix l'emmène (voir SteerHold)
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
        float nextAttack, wanderUntil, nextAiSkill, nextSpecial, flashUntil, deathT;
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
        // Coup de base en cours : état, numéro du coup dans le combo, temps écoulé et durée de l'état.
        int atkState, atkStep, comboStep;
        float atkT, atkDur, atkLock, comboUntil;
        Vector2 atkDir = Vector2.down;
        float lungeLeft;              // élan réel au contact : temps restant et vitesse
        Vector2 lungeVel;
        float basicXpRest;            // XP de l'attaque de base : reste à virgule
        Sprite[] atkSheet;            // poses d'attaque (armé de face, frappe de face, armé de profil, frappe de profil), ou null
        int poseKind;                 // pose tenue après un contact ou un sort
        float poseT, poseHold, poseK = 1f;
        // Dernier coup reçu : sens, nature, critique, donné par le héros contrôlé, dégâts.
        Vector2 hitDir = Vector2.down;
        int hitKind;
        bool hitCrit, hitLead;
        float hitDmg;
        // Réaction au coup : écrasement et inclinaison brefs, flash (plein puis fondu).
        float reactT = 10f, reactSx = 1f, reactSy = 1f, reactTilt;
        float flashT = 10f, flashFull, flashFade, flashA = 1f;
        float lastRot;
        // Mort d'un monstre : sa façon de mourir, le sens du dernier coup, l'endroit.
        DeathStyle deathStyle;
        Vector2 deathDir, deathFrom;
        int deathMotes;
        public bool burst;            // mort par éclatement (coup énorme, élite)
        // Annonce d'un monstre : déformation visée pendant la préparation, et interruption possible.
        float castSx = 1f, castSy = 1f, castTilt;
        float deformX = 1f, deformY = 1f, deformTilt;
        bool winding;                 // en pleine préparation de son coup : un coup fort peut l'interrompre
        float staggerSafeUntil;       // après une interruption, il ne peut plus être interrompu pendant un moment
        bool eliteSeen;
        // --- Marais : attaques spéciales, invocations, plongée, carapace
        float[] skillAt;              // heure à laquelle chaque attaque spéciale du monstre redevient prête
        float hopReadyAt;             // prochain saut en arrière d'un tireur
        int addsDone;                 // vagues de renforts déjà appelées
        bool bossEnraged;
        public bool summoned;         // invoqué par un autre monstre : ni XP, ni butin, ni retour
        public Actor owner;           // celui qui l'a invoqué : il s'éteint avec lui
        public bool noReward;         // mort sans récompense (follet qui a explosé)
        bool submerged;               // boss en pleine plongée : intouchable
        int crustStep;                // quarts de PV déjà perdus par une élite « Enracinée »
        float crustUntil;
        string customName = "";
        Vector2[] rainSpots;
        // --- Chapitre 1 : éveil d'un boss (messages, cri), résistance et noir complet (le Veilleur sans visage),
        // cris d'alerte des Échos (la 1re fois, puis une fois sur trois).
        bool bossWoke, resisting, darkSaid;
        float engagedAt;
        int resistCount, alertCount;
        static readonly Color SummonTint = new Color(0.78f, 0.6f, 1f);
        static readonly Color FuseTint = new Color(1f, 0.45f, 0.35f);
        static readonly Color SpitTint = new Color(1f, 0.7f, 0.35f);
        static readonly Color CrustTint = new Color(0.62f, 0.48f, 0.32f);
        static readonly Color VioletEdge = new Color(0.7f, 0.45f, 1f, 0.9f);
        static readonly Color VioletFill = new Color(0.6f, 0.35f, 1f, 0.35f);
        static readonly Color WaterEdge = new Color(0.5f, 0.8f, 1f, 0.9f);
        static readonly Color WaterFill = new Color(0.35f, 0.65f, 1f, 0.35f);
        static readonly Color BoltColor = new Color(0.72f, 0.6f, 1f, 1f);
        public DmgNumber dmgNum;      // chiffre de dégâts posé sur lui en ce moment (pour le cumul)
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

        /// Sens du dernier coup reçu (de celui qui frappait vers ce combattant).
        public Vector2 HitDir { get { return hitDir; } }

        /// Vrai quand l'image d'un monstre mort a fini de s'effacer (il peut être réutilisé pour une invocation).
        public bool Gone { get { return dead && !dying; } }

        /// Hauteur de la tête au-dessus des pieds, en cases (bulles des Échos).
        public float HeadHeight { get { return halfH; } }

        /// Chapitre 1 : le Veilleur sans visage résiste (une attaque spéciale sur trois annulée, brasiers rallumés).
        public bool Resisting { get { return resisting; } }

        /// Élite « Enracinée » (Grand Tourbier) : ni recul, ni étourdissement.
        public bool Rooted { get { return elite && eliteTrait == Database.TraitRooted; } }

        bool Elder { get { return elite && eliteTrait == Database.TraitElder; } }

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
            // Squelette : une ligne pour héros et monstres, il suit ensuite tout seul les changements d'image.
            a.rig = Rig.Attach(a.sr, RigProfils.NomPour(spriteId));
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
                // Profils immobiles (feuille facultative heros_<classe>_profil.png : gauche, droite, pieds joints) :
                // ils remplacent les cases gauche et droite de la feuille de repos. On travaille sur une copie,
                // la feuille d'origine est partagée par tous les héros de la classe.
                var sides = Art.SideSheet("heros_" + c.id + "_profil", HeroUnits);
                Sprite[] rest = sides != null ? new[] { sheet[0], sheet[1], sides[0], sides[1] } : sheet;
                a.UseArt(rest, null, 0.62f);
                // Passage du cycle de marche : la feuille d'origine, déjà en mémoire (aucun chargement de plus).
                // Bêta 0.15d : de profil, le profil pieds joints pour les classes qui le demandent (Barbare).
                a.walkPass = c.profilPassage && sides != null ? rest : sheet;
                // Images de marche : chargées seulement pour les héros du groupe (mémoire de l'iPhone).
                a.walk1 = Art.Sheet("heros_" + c.id + "_marche1", HeroUnits);
                a.walk2 = Art.Sheet("heros_" + c.id + "_marche2", HeroUnits);
                // Poses d'attaque (facultatives) : sans la feuille, les mêmes déformations se font sur l'image de repos.
                a.atkSheet = Art.Sheet("heros_" + c.id + "_attaque", HeroUnits);
                // Une seule des deux existe : on alterne simplement passage et cette image.
                if (a.walk1 == null) { a.walk1 = a.walk2; a.walk2 = null; }
                // Les jambes sont dessinées : le squelette ne rajoute pas sa marche à lui (bassin, rebond).
                if (a.rig != null) a.rig.marcheDessinee = a.walk1 != null;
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
                a.label = Art.WorldText(a.transform, m.name, new Color(1f, 0.85f, 0.6f, 0.9f), Feel.LabelSize, new Vector3(0, a.halfH + 0.4f, 0)).gameObject;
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
                    // L'ultime du héros contrôlé est de nouveau prêt : un petit carillon.
                    var gm = Game.I;
                    if (gm != null && gm.started && cls.skills[i].cat == SkillCat.Ultime && gm.Leader == this) gm.SfxOnce(Feel.SfxUltReady, "ui");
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

        /// Vrai si le héros a une compétence débloquée que le joueur n'a pas encore regardée (point doré sur l'icône Compétences).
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
            if (seconds <= 0f || Time.time < colossusUntil || Rooted) return;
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
                // Équipement : on additionne les bonus de tous les emplacements.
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
                // Bêta 0.10 : durée moyenne d'un coup du combo (les vraies durées sont celles de cls.combo).
                interval = cls.comboTime / (1f + Mathf.Max(0f, gearAspd));
                RecomputeAspect();          // bêta 0.13 : l'aspect du légendaire porté (ActorAspects.cs)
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

            // Bêta 0.14 : un monstre vaincu ne revient plus tout seul. La carte se repeuple (boss compris) quand
            // le groupe la quitte et y revient : World.Load la reconstruit entièrement.
            if (dead) return;
            // Chapitre 1 : un monstre immobile (Œil de brume) n'est jamais déplacé par un coup, un bond ou un grappin.
            if (mob != null && mob.speed <= 0f) knock = Vector2.zero;

            if (team == Team.Party) mp = Mathf.Min(maxMp, mp + maxMp * 0.012f * Time.deltaTime);
            if (Time.time < g.freezeUntil) return;          // arrêt sur image à l'impact
            // Recul après un coup reçu : il part à la fin de l'arrêt sur image (pendant l'arrêt, le coup paraîtrait mou).
            if (knock.sqrMagnitude > 0.02f)
            {
                Push(knock * Time.deltaTime);
                knock = Vector2.Lerp(knock, Vector2.zero, KnockDecay * Time.deltaTime);
            }
            if (lungeLeft > 0f)
            {
                // Élan réel d'un coup de mêlée : le héros avance vraiment (les murs l'arrêtent).
                float lungeStep = Mathf.Min(Time.deltaTime, lungeLeft);
                lungeLeft -= lungeStep;
                Push(lungeVel * lungeStep);
            }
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
            if (cls != null && atkState != AtkNone) TickSwing();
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
            AspDodge(s);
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
                if (g.Damage(this, f, power, Database.SfxHit, false, Feel.KindHeavy) > 0f) hits++;
                if (f.dead || f.mob == null || f.mob.boss) continue;
                if (s.slow > 0f) f.Control(this, CtlSlow, s.slow);
                if (stuns) f.Control(this, CtlStun, Database.BondStun);
                if (f.mob.weight >= Database.TooHeavy || f.Rooted) continue;        // trop lourd pour être repoussé
                if (away.sqrMagnitude < 0.0001f) away = facing;
                // Vitesse de départ qui donne le recul voulu une fois amortie (les murs l'arrêtent, voir Push).
                f.knock = away.normalized * (s.knockback * KnockDecay);
            }
            punch = 0.14f;
            Fx.Ring(c, s.radius, DustColor, 0.35f);
            Fx.Wave(c, s.radius * 2f, new Color(1f, 1f, 1f, 0.6f), 0.2f);
            g.Shake(0.12f);
            // XP de mobilité : le bond a servi s'il touche, ou s'il finit près d'un ennemi.
            if (idx >= 0) AwardUse(idx, hits, g.Nearest(this, Database.MobXpRange) != null);
            AspLeapLanded(s, idx, power);       // aspects de mobilité, Ricochets
        }

        /// Coupe net un bond, un tourbillon, une série de frappes ou une visée en cours (changement de carte,
        /// compagnon qui réapparaît près du meneur). Réservé aux héros.
        public void CancelMotion()
        {
            atkState = AtkNone;
            poseKind = PoseNone;
            lungeLeft = 0f;
            if (!leaping && !spinning && !flurry && !casting) return;
            StopAllCoroutines();
            EndLeap();
            spinning = false;
            flurry = false;
            casting = false;
        }

        void LateUpdate()
        {
            // Pose d'attaque d'un héros : « armé » pendant la préparation d'un coup (ou une visée), « frappe » un
            // court instant après le contact. « poseAmount » = intensité des déformations (plus forte au coup 3).
            int pose = PoseNone;
            float poseAmount = 1f, poseAge = 0f;
            bool halted = Halted;
            if (cls != null && !dead && !leaping && !spinning)
            {
                if (atkState == AtkWindup)
                {
                    pose = PoseArmed;
                    poseAmount = cls.ranged ? Feel.PoseShot / Feel.PoseSquash : (cls.combo[atkStep].heavy ? Feel.HeavyK : 1f);
                }
                else if (poseKind != PoseNone)
                {
                    // Pendant un arrêt sur image, le héros reste figé sur la pose « frappe », étirée.
                    if (!halted) poseT += Time.deltaTime;
                    if (poseT >= poseHold) poseKind = PoseNone;
                    else
                    {
                        pose = poseKind;
                        poseAmount = poseK;
                        poseAge = poseT;
                    }
                }
                else if (casting && !flurry) pose = PoseArmed;      // visée d'un ultime
            }

            if (dying)
            {
                // Monstre vaincu : chacun meurt à sa façon (voir Die). Rien ne reste au sol.
                deathT += Time.deltaTime;
                float alpha = 1f, dsx = baseScale, dsy = baseScale, drot = 0f;
                bool gone = false;
                switch (deathStyle)
                {
                    case DeathStyle.Projete:
                        // Il glisse dans le sens du coup, bascule sur le flanc, puis s'efface.
                        float slide = Mathf.Clamp01(deathT / Feel.ThrowTime);
                        if (deathT < Feel.ThrowTime) Push(deathDir * (Feel.ThrowDist / Feel.ThrowTime * Time.deltaTime));
                        drot = Feel.ThrowTilt * slide * (deathDir.x >= 0f ? -1f : 1f);
                        alpha = 1f - Mathf.Clamp01((deathT - Feel.ThrowTime) / (Feel.ThrowLife - Feel.ThrowTime));
                        gone = deathT >= Feel.ThrowLife;
                        break;
                    case DeathStyle.Pouf:
                        // Il s'aplatit, puis s'efface.
                        float flat = Mathf.Clamp01(deathT / Feel.PoufTime);
                        dsx *= Mathf.Lerp(1f, Feel.PoufWide, flat);
                        dsy *= Mathf.Lerp(1f, Feel.PoufSquash, flat);
                        alpha = 1f - Mathf.Clamp01((deathT - Feel.PoufTime) / (Feel.PoufLife - Feel.PoufTime));
                        gone = deathT >= Feel.PoufLife;
                        break;
                    case DeathStyle.Eclabousse:
                        // Il gonfle et disparaît d'un coup (les gouttelettes et la flaque sont lancées par Die).
                        float puff = Mathf.Lerp(1f, Feel.SplashGrow, Mathf.Clamp01(deathT / Feel.SplashTime));
                        dsx *= puff;
                        dsy *= puff;
                        gone = deathT >= Feel.SplashTime;
                        break;
                    case DeathStyle.Eclatement:
                        alpha = 1f - Mathf.Clamp01(deathT / Feel.BurstLife);
                        gone = deathT >= Feel.BurstLife;
                        break;
                    case DeathStyle.Dissolution:
                        // Boss : il monte doucement et s'efface en grandissant, des lueurs s'en échappent.
                        float melt = Mathf.Clamp01(deathT / Feel.DissolveLife);
                        transform.position = new Vector3(deathFrom.x, deathFrom.y + Feel.DissolveRise * melt, 0f);
                        dsx *= 1f + Feel.DissolveGrow * melt;
                        dsy *= 1f + Feel.DissolveGrow * melt;
                        alpha = 1f - melt;
                        int motesWanted = Mathf.FloorToInt(melt * Feel.DissolveMotes);
                        while (deathMotes < motesWanted)
                        {
                            deathMotes++;
                            Vector2 moteAt = deathFrom + Random.insideUnitCircle * halfH;
                            Fx.Particle(moteAt, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.6f)), deathMotes % 2 == 0 ? LilacMote : Color.white, 0.18f, 0.9f, 0f);
                        }
                        gone = melt >= 1f;
                        break;
                    default:
                        // Fondu simple : il s'efface en rétrécissant un peu.
                        float fade = Mathf.Clamp01(deathT / Feel.DeathFade);
                        dsx *= 1f - 0.35f * fade;
                        dsy *= 1f - 0.35f * fade;
                        alpha = 1f - fade;
                        gone = fade >= 1f;
                        break;
                }
                transform.localScale = new Vector3(dsx, dsy, 1f);
                transform.localRotation = Quaternion.Euler(0f, 0f, drot);
                lastRot = drot;
                sr.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
                if (gone) { dying = false; sr.enabled = false; }
            }
            else if (!dead)
            {
                // Petite vie dans les sprites : rebond de marche (seulement sans images de marche : les images
                // dessinées portent déjà le mouvement) et à-coup d'attaque.
                float moved = (Pos - lastPos).magnitude;
                bool moving = moved > 0.002f && !leaping;       // en l'air, on ne marche pas
                if (moving) walkT += Time.deltaTime * 13f;
                float bob = moving && walk1 == null ? Mathf.Abs(Mathf.Sin(walkT)) * BobPlain : 0f;
                if (walk1 != null) StepWalk(moving, moved);
                punch = Mathf.MoveTowards(punch, 0f, Time.deltaTime * 1.2f);
                float sx = baseScale * (1f + punch * 0.5f), sy = baseScale * (1f + bob + punch);
                float rot = 0f;

                // Pose d'attaque d'un héros : écrasé en se préparant, étiré au contact, penché de profil.
                bool profile = Mathf.Abs(facing.x) > Mathf.Abs(facing.y);
                float side = facing.x >= 0f ? 1f : -1f;
                if (pose == PoseArmed)
                {
                    sx *= 1f + Feel.PoseSquash * poseAmount;
                    sy *= 1f - Feel.PoseSquash * poseAmount;
                    if (profile) rot += side * Feel.PoseTiltBack * poseAmount;
                }
                else if (pose == PoseStrike)
                {
                    float stretch = Feel.PoseStretch * poseAmount * (1f - Mathf.Clamp01(poseAge / Feel.PoseScaleBack));
                    sx *= 1f - stretch;
                    sy *= 1f + stretch;
                    if (profile) rot -= side * Feel.PoseTiltFwd * poseAmount * (1f - Mathf.Clamp01(poseAge / Feel.PoseTiltReturn));
                }

                // Réaction à un coup reçu : écrasement et inclinaison à l'opposé du coup, qui reviennent vite.
                if (reactT < Feel.ReactTime)
                {
                    if (!halted) reactT += Time.deltaTime;
                    float back = 1f - Mathf.Clamp01(reactT / Feel.ReactTime);
                    sx *= Mathf.Lerp(1f, reactSx, back);
                    sy *= Mathf.Lerp(1f, reactSy, back);
                    rot += reactTilt * back;
                }

                // Annonce d'un monstre : il se ramasse, gonfle ou se cabre pendant qu'il prépare son coup.
                if (mob != null)
                {
                    float ease = 1f - Mathf.Exp(-DeformSpeed * Time.deltaTime);
                    deformX = Mathf.Lerp(deformX, casting ? castSx : 1f, ease);
                    deformY = Mathf.Lerp(deformY, casting ? castSy : 1f, ease);
                    deformTilt = Mathf.Lerp(deformTilt, casting ? castTilt * (facing.x > 0.05f ? 1f : -1f) : 0f, ease);
                    sx *= deformX;
                    sy *= deformY;
                    rot += deformTilt;
                }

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
                if (Mathf.Abs(rot - lastRot) > 0.01f)
                {
                    // L'image penche ; la barre de vie et le nom, eux, restent droits.
                    lastRot = rot;
                    transform.localRotation = Quaternion.Euler(0f, 0f, rot);
                    var upright = Quaternion.Euler(0f, 0f, -rot);
                    hpBar.transform.localRotation = upright;
                    if (label != null) label.transform.localRotation = upright;
                }
            }
            lastPos = Pos;

            sr.sortingOrder = 2000 - Mathf.RoundToInt(Pos.y * 10f);
            // En plein bond ou en plein coup, le héros garde sa direction.
            // Bêta 0.15d : sauf le héros dirigé pendant qu'il marche (il regarde où il va, voir SteerHold).
            if (!casting && !leaping && atkState == AtkNone && Time.time >= steerUntil && target != null && !target.dead && (target.Pos - Pos).sqrMagnitude < range * range * 1.6f) facing = (target.Pos - Pos).normalized;
            if (dirSprites != null)
            {
                int d = ShownDir(facing);
                // Tourbillon : l'image passe très vite par ses 4 directions, et l'image d'avant reste un instant
                // en transparence derrière elle (léger flou de rotation).
                int prev = d;
                if (spinning)
                {
                    int step = Mathf.FloorToInt(spinT * SpinFps);
                    d = SpinOrder[step % 4];
                    prev = SpinOrder[(step + 3) % 4];
                }
                Sprite img = WalkSheet()[d];
                bool mirror = false;
                if (pose != PoseNone && atkSheet != null && d != 1)
                {
                    // Feuille d'attaque : armé puis frappe, de face (ligne du haut) et de profil droit (ligne du
                    // bas). Le profil gauche est le droit en miroir ; de dos, l'image de repos suffit (l'arme est
                    // cachée par le corps, la trace de lame fait le coup).
                    img = atkSheet[(d == 0 ? 0 : 2) + (pose == PoseStrike ? 1 : 0)];
                    mirror = d == 2;
                }
                sr.sprite = img;
                if (sr.flipX != mirror) sr.flipX = mirror;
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
                // Teinte : rouge bref sur un héros touché ; pour un monstre, le flash passe par-dessus.
                Color c = casting ? castTint : tint;
                if (Time.time < crustUntil) c = CrustTint;      // carapace de vase : bien visible
                if (Time.time < frozenUntil) c = FrozenTint;    // gelé : bleu pâle
                if (hit && (team == Team.Party || flash == null)) c = HeroHurt;
                if (Time.time < mistUntil) c = new Color(c.r, c.g, c.b, 0.5f);      // Dernière brume : à demi transparent
                if (submerged) c = new Color(c.r, c.g, c.b, 0.12f);     // en plongée : on ne voit plus que son ombre
                sr.color = c;
            }
            if (flash != null)
            {
                // Flash du monstre touché : sa silhouette à la couleur du flash (blanc, rouge pâle sur le Cerf),
                // pleine un instant puis en fondu. À la mort : un flash plein, très bref.
                bool on = team == Team.Enemy && flashT < flashFull + flashFade && (!dead || dying);
                // Squelette actif : c'est lui qui dessine le flash, déformé comme le monstre ; sinon l'ancien flash.
                bool byRig = rig != null && rig.Affiche;
                if (flash.enabled != (on && !byRig)) flash.enabled = on && !byRig;
                Color flashNow = Color.clear;
                if (on)
                {
                    if (!halted) flashT += Time.deltaTime;
                    float fa = flashT <= flashFull ? 1f : 1f - (flashT - flashFull) / Mathf.Max(0.01f, flashFade);
                    Color fc = mob.flash;
                    flashNow = new Color(fc.r, fc.g, fc.b, flashA * Mathf.Clamp01(fa));
                    if (!byRig)
                    {
                        flash.color = flashNow;
                        flash.sprite = sr.sprite;
                        flash.flipX = sr.flipX;
                        flash.sortingOrder = sr.sortingOrder + 1;
                    }
                }
                if (rig != null) rig.Flash(byRig ? flashNow : Color.clear);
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
                    Color hc = Database.TraitColors[Mathf.Clamp(eliteTrait, 0, Database.TraitMax)];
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

            // Squelette (specs/squelettes.md) : on lui dit seulement où en est l'acteur ; il se débrouille pour
            // la marche (il mesure la vitesse) et passe après ce script pour lire l'image et la couleur du jour.
            if (rig != null)
            {
                rig.fige = halted;
                rig.Direction(facing);
                rig.vue = dirSprites != null ? dirShown : -1;      // bêta 0.15d : même vue que l'image (ShownDir)
                if (leaping) rig.Vitesse(Vector2.zero);     // en l'air, on ne marche pas
                RigEtat e = RigEtat.Repos;
                if (dead) e = RigEtat.Mort;
                else if (pose == PoseStrike) e = RigEtat.Frappe;
                else if (pose == PoseArmed) e = RigEtat.Arme;
                else if (casting) e = mob != null ? RigEtat.Arme : RigEtat.Incantation;
                // Monstre : la fin de sa préparation, s'il n'a pas été étourdi, c'est son coup qui part.
                else if (mob != null && rigCast && Time.time >= stunUntil) e = RigEtat.Frappe;
                rigCast = mob != null && casting && !dead;
                rig.Etat(e, poseAmount);
            }
        }

        /// Bêta 0.15d : direction à afficher (0 face, 1 dos, 2 gauche, 3 droite), avec une marge autour des
        /// diagonales : on ne quitte le profil que si le haut ou le bas l'emporte nettement, et inversement
        /// (DirKeep). Le sens (gauche ou droite, face ou dos) change, lui, tout de suite.
        int ShownDir(Vector2 f)
        {
            float ax = Mathf.Abs(f.x), ay = Mathf.Abs(f.y);
            if (ax + ay < 0.0001f) return dirShown;
            bool side = dirShown >= 2 ? ax * DirKeep >= ay : ax > ay * DirKeep;
            dirShown = side ? (f.x < 0f ? 2 : 3) : (f.y > 0f ? 1 : 0);
            return dirShown;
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

        /// Feuille à afficher maintenant : repos à l'arrêt (profils pieds joints compris), sinon le cycle en
        /// 4 temps : passage, marche1, passage, marche2 (le premier pas commence sur marche1, voir StepWalk).
        /// Le passage, c'est la feuille de repos d'origine, dessinée comme les images de marche (voir WalkFps).
        Sprite[] WalkSheet()
        {
            if (walk1 == null || !wasMoving || dead) return dirSprites;
            int f = (int)stepT;                     // quart du cycle, de 0 à 3
            if (f == 1) return walk1;
            if (f == 3) return walk2 != null ? walk2 : walk1;
            return walkPass != null ? walkPass : dirSprites;
        }

        public void Move(Vector2 dir, float mult = 1f)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            if (dir.sqrMagnitude > 1f) dir.Normalize();
            if (mult > 0.4f) facing = dir;
            float s = speed * mult * (Time.time < slowUntil ? slowK : 1f) * (Time.time < hasteUntil ? 1f + hasteK : 1f) * Time.deltaTime;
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
            // Incantation du portail : le héros reste planté. La manette qui dérive sous le pouce ne l'annule plus ;
            // c'est Game.TickPortal qui décide si la poussée est assez franche pour vouloir dire « j'annule ».
            if (g.PortalCasting) m = Vector2.zero;
            float mv = MoveMult;                            // ralenti pendant un tourbillon
            // Pendant la préparation d'un coup, et au tout début de la récupération d'un coup de mêlée, le héros
            // ne se déplace pas. Ensuite, pousser la manette coupe la récupération : il repart aussitôt.
            if (!SwingLocked)
            {
                if (atkState == AtkRecover && !cls.ranged && m.sqrMagnitude > 0.04f) EndSwing();
                Vector2 beforeStep = Pos;
                Move(m, mv);
                CornerSlide(m, beforeStep, mv);
                if (m.sqrMagnitude > 0.04f) steerUntil = Time.time + SteerHold;
                // Aide aux sorties : près d'un couloir de sortie, si la manette pousse vers lui, le héros y glisse
                // (au téléphone, viser un couloir étroit au pixel près est pénible).
                Vector2 exitCell;
                if (m.sqrMagnitude > 0.04f && World.ExitNear(Pos, ExitAssist, out exitCell))
                {
                    Vector2 toExit = exitCell - Pos;
                    if (toExit.sqrMagnitude > 0.01f && Vector2.Dot(toExit.normalized, m.normalized) > ExitAssistDot) MoveToward(exitCell, ExitAssistPull * mv);
                }
            }
            target = g.Nearest(this, SkillTargetRange);
            // Pendant l'incantation du portail, ni coup ni approche automatique (elle ferait sortir du cercle).
            if (g.PortalCasting) { attackWanted = 0f; return; }
            // Près d'un PNJ, du coffre ou d'un allié à relever (et sans ennemi proche), le gros bouton ne frappe pas.
            if (g.hud.ActionMode != Hud.ActAttack) { attackWanted = 0f; return; }
            if (g.hud.attackHeld || (InputBridge.Held(GKey.Attack) && !g.pickKeyHeld)) attackWanted = Time.time + Feel.SwingBuffer;
            if (Time.time >= attackWanted) return;
            // Un coup est déjà en cours : l'appui est gardé en mémoire et servi dès qu'il finit.
            if (atkState != AtkNone) return;
            // Chaque appui donne un coup, au rythme de la vitesse d'attaque, qu'il y ait une cible ou non.
            // Manette au repos et ennemi à moins de 4 cases, mais hors de portée : le héros s'approche d'abord.
            if (m.sqrMagnitude < 0.01f && target != null)
            {
                float d = (target.Pos - Pos).magnitude;
                if (d > range + 0.2f && d <= AutoApproach) { MoveToward(target.Pos, mv); return; }
            }
            if (Swing(m)) attackWanted = 0f;        // coup donné : la demande est servie (le maintien la renouvelle)
        }

        /// Vrai tant qu'un coup de base retient le héros sur place : pendant toute la préparation, et pendant le
        /// court début de la récupération d'un coup de mêlée (un tireur, lui, marche dès que le tir est parti).
        bool SwingLocked
        {
            get { return atkState == AtkWindup || (atkState == AtkRecover && !cls.ranged && atkT < atkLock); }
        }

        /// Vitesse d'attaque du moment : équipement, et Colosse (+25 %). Les durées d'un coup sont divisées par elle.
        float Haste
        {
            get { return (1f + Mathf.Max(0f, gearAspd)) * (Time.time < colossusUntil ? Database.ColosseHaste : 1f); }
        }

        /// Fait avancer le coup de base en cours : la préparation mène au contact, la récupération à la fin.
        /// Un étourdissement ou une autre action le coupe.
        void TickSwing()
        {
            if (Time.time < stunUntil || casting || leaping || spinning || flurry) { EndSwing(); return; }
            atkT += Time.deltaTime;
            if (atkState == AtkWindup)
            {
                if (atkT >= atkDur) SwingContact();
            }
            else if (atkT >= atkDur) EndSwing();
        }

        /// Fin d'un coup de base, ou coupure (manette, mobilité, compétence, étourdissement). Le combo reste
        /// ouvert un court instant : il ne repart du premier coup que par le temps.
        void EndSwing()
        {
            if (atkState == AtkNone) return;
            atkState = AtkNone;
            poseKind = PoseNone;
            comboUntil = Mathf.Max(Time.time, nextAttack) + Feel.ComboWindow;
        }

        /// Montre une pose d'attaque (« kind » : PoseArmed ou PoseStrike) pendant « hold » secondes, avec des
        /// déformations d'intensité « k ».
        void ShowPose(int kind, float k, float hold)
        {
            poseKind = kind;
            poseK = k;
            poseT = 0f;
            poseHold = hold;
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
            if (SwingLocked) return;                        // en plein coup : il ne bouge pas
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
            // Un invoqué s'éteint avec celui qui l'a appelé.
            if (summoned && owner != null && owner.dead) { Die(); return; }
            if (mob.wakeX > 0 && target == null && !Taunted)
            {
                // Boss endormi : il ne s'éveille que quand un héros entre dans sa salle (ou le frappe).
                bool inside = false;
                for (int i = 0; i < g.party.Count; i++)
                    if (!g.party[i].dead && g.party[i].Pos.x >= mob.wakeX - 0.5f) inside = true;
                if (!inside) return;
                g.Sfx(mob.sfxWake, null);
            }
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
                if (target != null && elite && !eliteSeen)
                {
                    eliteSeen = true;
                    g.Sfx(Feel.SfxEliteShow, null);
                }
                // Chapitre 1 : le premier Écho de la meute qui repère crie (une fois par visite).
                if (target != null && !mob.boss) g.EchoPackCry(this);
            }
            if (target != null && mob.boss && !bossWoke) BossWoke();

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
                // Chapitre 1 : résistance du Veilleur, sous 25 % de ses PV ou au bout de 100 s de combat.
                if (mob.resistAt > 0f && !resisting && (hp < maxHp * mob.resistAt || (mob.resistTime > 0f && Time.time - engagedAt >= mob.resistTime))) StartResist();
                // Le Cerf garde son combat d'origine (piétinement, charge) ; les boss du Marais ont leurs « skills ».
                if (mob.skills == null && Time.time > nextSpecial && BossSpecial(d)) return;
            }
            if (mob.addsAt != null && addsDone < mob.addsAt.Length && hp < maxHp * mob.addsAt[addsDone])
            {
                addsDone++;
                StartCoroutine(CallAdds());
            }
            if (mob.enrageAt > 0f && !bossEnraged && hp < maxHp * mob.enrageAt)
            {
                // Dernier souffle : il accélère et rougit.
                bossEnraged = true;
                speed *= mob.enrageSpeed;
                tint = Color.Lerp(Color.white, Database.TraitColors[Database.TraitEnrage], EnrageTintK);
                Fx.Text(Pos + Vector2.up * 0.6f, mob.enrageMsg, new Color(1f, 0.45f, 0.35f), Feel.TextBig);
                Fx.Ring(Pos, 2.5f, new Color(1f, 0.35f, 0.25f, 0.5f), 0.4f);
            }
            if (mob.skills != null && MobSkills(d)) return;
            if (mob.ai == Database.AiKamikaze) { KamikazeThink(d); return; }
            if (mob.ai == Database.AiRanged) { RangedThink(d); return; }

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
            else StartBasic(target);
        }

        // ------------------------------------------------------------------ monstres du Marais

        /// Lance le coup de base du monstre, selon sa forme : bond annoncé, coup de bec en ligne, tir lobé,
        /// projectile lent, ou coup en cône (Sonneur).
        void StartBasic(Actor t)
        {
            switch (mob.basic)
            {
                case Database.BasicLine: StartCoroutine(Peck(t)); break;
                case Database.BasicLob: StartCoroutine(Spit(t)); break;
                case Database.BasicBolt: StartCoroutine(Bolt(t)); break;
                case Database.BasicCone:
                    if (mob.basicSkill == null) { BasicAttack(t); break; }
                    nextAttack = Time.time + MobInterval() + mob.basicSkill.delay;
                    StartCoroutine(MobCone(mob.basicSkill));
                    break;
                default:
                    if (mob.windup > 0f) StartCoroutine(Bite(t));
                    else BasicAttack(t);
                    break;
            }
        }

        /// Direction numéro « n » d'un éventail de « count » directions centré sur « dir », espacées de « spread » degrés.
        static Vector2 Fan(Vector2 dir, int n, int count, float spread)
        {
            if (count <= 1) return dir;
            float a = (n - (count - 1) * 0.5f) * spread * Mathf.Deg2Rad;
            float ca = Mathf.Cos(a), sa = Mathf.Sin(a);
            return new Vector2(dir.x * ca - dir.y * sa, dir.x * sa + dir.y * ca);
        }

        /// Attente de la préparation d'un coup de base de monstre. Renvoie par « winding » resté vrai que rien ne
        /// l'a interrompue : un étourdissement (ou une interruption par un coup fort) remet « winding » à faux.
        IEnumerator WindUp(float seconds)
        {
            float e = 0f;
            while (e < seconds)
            {
                if (!Halted)
                {
                    if (Time.time < stunUntil) { winding = false; yield break; }
                    e += Time.deltaTime;
                }
                yield return null;
            }
        }

        /// Tireur (Crapaud-falot, Lanternier) : il garde ses distances, bondit en arrière quand un héros arrive
        /// sur lui, et tire quand son tour vient.
        void RangedThink(float d)
        {
            Vector2 away = Pos - target.Pos;
            away = away.sqrMagnitude > 0.0001f ? away.normalized : Vector2.down;
            if (mob.hopAt > 0f && d < mob.hopAt && Time.time >= hopReadyAt)
            {
                // Saut en arrière : un recul qu'il se donne lui-même (les murs et l'eau l'arrêtent).
                hopReadyAt = Time.time + mob.hopEvery;
                knock = away * (mob.hopDist * KnockDecay);
                punch = 0.14f;
                return;
            }
            if (d > range) { MoveToward(target.Pos); return; }
            if (mob.keep > 0f && d < mob.keep - 0.8f) Move(away, 0.8f);     // trop près : il recule
            if (Time.time < nextAttack) return;
            if (!target.TakeAttackToken()) return;
            StartBasic(target);
        }

        /// Kamikaze (Follet de tourbe) : il fonce sur sa cible ; arrivé à portée, il s'arrête et allume sa mèche.
        void KamikazeThink(float d)
        {
            if (d > range) { MoveToward(target.Pos); return; }
            StartCoroutine(Fuse());
        }

        /// Embrasement du follet : il gonfle et rougit, un anneau rouge se remplit autour de lui, puis il explose.
        /// Tué avant la fin, il s'éteint sans exploser (la mort arrête cette routine).
        IEnumerator Fuse()
        {
            casting = true;
            castTint = FuseTint;
            castSx = 1.4f;
            castSy = 1.4f;
            castTilt = 0f;
            Vector2 at = Pos;
            Game.I.CombatSfx(mob.sfxBasic, null, null);
            Fx.Zone(at, mob.fuseRadius, mob.fuseTime);
            yield return Wait(mob.fuseTime);
            Explode(at);
        }

        /// Explosion du follet : dégâts aux héros dans l'anneau, et une part aux autres monstres. Contre un boss
        /// qui y est sensible (l'Avaleuse), elle l'étourdit : c'est la bonne réponse à ses follets.
        void Explode(Vector2 at)
        {
            var g = Game.I;
            float r2 = mob.fuseRadius * mob.fuseRadius;
            g.CombatSfx(mob.sfxImpact, Database.SfxTrapBoom, null);
            var heroes = g.party;
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                if (h != null && !h.dead && (h.Pos - at).sqrMagnitude <= r2) g.Damage(this, h, 1f);
            }
            var others = g.mobs;
            for (int i = 0; i < others.Count; i++)
            {
                var o = others[i];
                if (o == null || o == this || o.dead || (o.Pos - at).sqrMagnitude > r2) continue;
                if (g.Damage(this, o, mob.fuseAllies) <= 0f || o.dead) continue;
                if (o.mob.fuseStun > 0f)
                {
                    o.stunUntil = Mathf.Max(o.stunUntil, Time.time + o.mob.fuseStun);
                    Fx.Text(o.Pos + Vector2.up * 0.7f, o.mob.fem ? "Étourdie !" : "Étourdi !", new Color(1f, 0.95f, 0.6f), Feel.TextBig);
                }
            }
            Fx.Ring(at, mob.fuseRadius, new Color(mob.color.r, mob.color.g, mob.color.b, 0.6f), 0.35f);
            Fx.Burst(at, mob.color, 8, 3.5f, 0.16f, 0.4f, 4f);
            g.Shake(0.08f);
            // Il s'est consumé : ni XP ni butin pour une explosion.
            noReward = true;
            hitDmg = 0f;
            hitDir = Vector2.up;
            Die();
        }

        /// Coup de bec (Échassier) : il replie le cou, une fine ligne rouge montre où il va piquer, puis il pique
        /// en ligne. Un pas de côté suffit. Une élite pique sur deux lignes écartées.
        IEnumerator Peck(Actor t)
        {
            casting = true;
            winding = true;
            castTint = WindupTint;
            castSx = mob.windSx;
            castSy = mob.windSy;
            castTilt = 8f;
            nextAttack = Time.time + MobInterval() + mob.windup;
            Vector2 dir = (t.Pos - Pos).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            facing = dir;
            Vector2 origin = Pos;
            int lines = elite ? Mathf.Max(1, mob.eliteShots) : 1;
            Game.I.CombatSfx(mob.sfxAnnounce, null, null);
            for (int n = 0; n < lines; n++)
                Fx.Line(origin, origin + Fan(dir, n, lines, mob.eliteSpread) * mob.shotLen, 0.22f, mob.windup);
            yield return WindUp(mob.windup);
            if (!winding) { casting = false; yield break; }
            winding = false;
            castTilt = -8f;
            punch = 0.14f;
            Game.I.CombatSfx(mob.sfxBasic, null, null);
            var foes = Game.I.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                for (int n = 0; n < lines; n++)
                {
                    if (!Fx.OnLine(origin, Fan(dir, n, lines, mob.eliteSpread), mob.shotLen, f.Pos, 0.3f + BodyRadius)) continue;
                    Game.I.Damage(this, f, 1f);
                    break;
                }
            }
            // Il suit son coup d'un petit bond.
            float e = 0f, jump = mob.lunge / LungeTime;
            while (e < LungeTime)
            {
                if (!Halted)
                {
                    Push(dir * jump * Time.deltaTime);
                    e += Time.deltaTime;
                }
                yield return null;
            }
            casting = false;
        }

        /// Crachat de vase (Crapaud-falot) : sa gorge gonfle, puis il crache en cloche là où se tient sa cible.
        /// Le cercle rouge se remplit pendant le vol (voir LobShot).
        IEnumerator Spit(Actor t)
        {
            casting = true;
            winding = true;
            castTint = SpitTint;
            castSx = mob.windSx;
            castSy = mob.windSy;
            castTilt = 0f;
            nextAttack = Time.time + MobInterval() + mob.windup;
            if ((t.Pos - Pos).sqrMagnitude > 0.01f) facing = (t.Pos - Pos).normalized;
            if (mob.alertBasic) TryAlert();         // chapitre 1 : le Cirier crie « Pas là ! » avant son jet
            yield return WindUp(mob.windup);
            if (!winding) { casting = false; yield break; }
            winding = false;
            Vector2 spot = t != null && !t.dead ? t.Pos : Pos + facing * 3f;
            Game.I.CombatSfx(mob.sfxBasic, null, null);
            LobShot.Spawn(this, Pos + Vector2.up * 0.3f, spot, mob.shotDelay, mob.shotRadius, 1f, mob.slowTime, mob.slowK, mob.puddleTime, mob.sfxImpact);
            punch = 0.12f;
            casting = false;
        }

        /// Lueur froide (Lanternier) : il pointe sa perche, puis une boule lente part vers sa cible. Une élite en
        /// tire trois en éventail.
        IEnumerator Bolt(Actor t)
        {
            casting = true;
            winding = true;
            castTint = WindupTint;
            castSx = mob.windSx;
            castSy = mob.windSy;
            castTilt = 0f;
            nextAttack = Time.time + MobInterval() + mob.windup;
            yield return WindUp(mob.windup);
            if (!winding) { casting = false; yield break; }
            winding = false;
            Vector2 dir = t != null ? t.Pos - Pos : facing;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            facing = dir;
            int shots = elite ? Mathf.Max(1, mob.eliteShots) : 1;
            for (int n = 0; n < shots; n++)
                MobShot.Spawn(this, Pos + Vector2.up * 0.3f, Fan(dir, n, shots, mob.eliteSpread), mob.shotSpeed, range + 2f, 1f, BoltColor);
            punch = 0.1f;
            casting = false;
        }

        /// Choisit et lance une attaque spéciale prête (la première de la liste qui convient). Les attaques « de
        /// fond » (lueurs relâchées par les bassins) partent sans interrompre le monstre. Renvoie vrai si le
        /// monstre vient de commencer une attaque.
        bool MobSkills(float d)
        {
            var list = mob.skills;
            if (skillAt == null || skillAt.Length != list.Length)
            {
                // Premier engagement : chaque attaque attend son délai de départ.
                skillAt = new float[list.Length];
                for (int i = 0; i < list.Length; i++) skillAt[i] = Time.time + list[i].first;
            }
            for (int i = 0; i < list.Length; i++)
            {
                var s = list[i];
                if ((s.phase == 1 && phase2) || (s.phase == 2 && !phase2)) continue;
                if (Time.time < skillAt[i]) continue;
                float every = phase2 && s.everyP2 > 0f ? s.everyP2 : s.every;
                if (s.background)
                {
                    skillAt[i] = Time.time + every;
                    Summon(s);
                    continue;
                }
                if (Time.time < nextSpecial) continue;
                if ((s.reach > 0f && d > s.reach) || d < s.minReach) continue;
                if (s.kind == Database.SkSummon && Minions() >= s.max + (Elder ? 1 : 0))
                {
                    // Déjà entouré de tous ses follets : il réessaiera un peu plus tard.
                    skillAt[i] = Time.time + 2f;
                    continue;
                }
                // Chapitre 1 : le mouchage vise le brasier allumé le plus proche ; plus de brasier, ou la résistance
                // (les brasiers se sont rallumés seuls) : il fait autre chose.
                Prop brazier = null;
                if (s.kind == Database.SkSnuff)
                {
                    brazier = resisting ? null : Game.I.NearestLitBrazier(Pos);
                    if (brazier == null) { skillAt[i] = Time.time + 2f; continue; }
                }
                // Noir complet : ses attaques spéciales reviennent 25 % plus vite.
                if (Dark) every /= Database.DarkHaste;
                skillAt[i] = Time.time + every;
                // Résistance : une attaque spéciale sur trois est annulée, il hésite 2 s.
                if (resisting && ++resistCount % Database.ResistEvery == 0)
                {
                    nextSpecial = Time.time + Database.ResistHesitate + Database.SkillGap;
                    StartCoroutine(Hesitate());
                    return true;
                }
                nextSpecial = Time.time + s.delay + Database.SkillGap;
                if (s.alert) TryAlert();
                switch (s.kind)
                {
                    case Database.SkCone: StartCoroutine(MobCone(s)); break;
                    case Database.SkRing: StartCoroutine(MobRing(s)); break;
                    case Database.SkSummon: StartCoroutine(MobSummon(s)); break;
                    case Database.SkRush: StartCoroutine(MobRush(s)); break;
                    case Database.SkDive: StartCoroutine(MobDive(s)); break;
                    case Database.SkSnuff: StartCoroutine(MobSnuff(s, brazier)); break;
                    default: StartCoroutine(MobRain(s)); break;
                }
                return true;
            }
            return false;
        }

        /// Coup d'une attaque spéciale sur un héros, avec ses suites : étourdissement, ralentissement, recul
        /// (depuis « from »). Rien si le coup a été esquivé.
        void Smite(Actor h, MobSkill s, Vector2 from)
        {
            if (Game.I.Damage(this, h, s.mult) <= 0f || h.dead) return;
            if (s.stun > 0f) h.Stun(s.stun);
            if (s.slow > 0f) h.Slow(s.slow, s.slowK);
            if (s.knock > 0f && !h.Leaping)
            {
                Vector2 away = h.Pos - from;
                if (away.sqrMagnitude < 0.0001f) away = facing;
                h.knock = away.normalized * (s.knock * KnockDecay);
            }
        }

        /// Attaque en cône (écrasement du Tourbier, volée du Sonneur, souffle de l'Avaleuse) : le cône rouge se
        /// remplit, puis tout héros resté dedans prend le coup.
        IEnumerator MobCone(MobSkill s)
        {
            casting = true;
            castTint = BossCastTint;
            castSx = 1.05f;
            castSy = 1.05f;
            castTilt = 7f;
            Vector2 dir = target != null ? target.Pos - Pos : facing;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            facing = dir;
            Vector2 origin = Pos;
            Game.I.CombatSfx(s.sfx, null, null);
            Fx.Cone(origin, dir, s.radius, s.angle, s.delay);
            yield return Wait(s.delay);
            castTilt = -7f;
            punch = 0.16f;
            float minDot = Mathf.Cos(s.angle * 0.5f * Mathf.Deg2Rad);
            var foes = Game.I.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                Vector2 to = f.Pos - origin;
                float fd = to.magnitude;
                // Un héros collé au monstre est toujours dans le cône.
                if (fd > s.radius + BodyRadius || (fd > 0.5f && Vector2.Dot(to / fd, dir) < minDot)) continue;
                Smite(f, s, origin);
            }
            Game.I.Shake(0.08f);
            yield return Wait(SlamRecover);
            casting = false;
        }

        /// Attaque en anneau (glas du Sonneur) : une couronne rouge se remplit autour de lui, un disque bleu reste
        /// sûr à ses pieds. En phase 2 : un second anneau, plus large, suit le premier.
        IEnumerator MobRing(MobSkill s)
        {
            casting = true;
            castTint = BossCastTint;
            castSx = 1f;
            castSy = 1.08f;
            castTilt = 8f;
            Vector2 origin = Pos;
            bool twice = s.radius2 > 0f;
            Game.I.CombatSfx(s.sfx, null, null);
            Fx.Donut(origin, s.inner, s.radius, s.delay);
            if (twice) Fx.Donut(origin, s.inner2, s.radius2, s.delay + s.gap);
            Fx.Safe(origin, s.inner, s.delay + (twice ? s.gap : 0f));
            yield return Wait(s.delay);
            castSy = 1f;
            castTilt = 0f;
            RingHit(s, origin, s.inner, s.radius);
            if (twice)
            {
                yield return Wait(s.gap);
                Game.I.CombatSfx(s.sfx, null, null);
                RingHit(s, origin, s.inner2, s.radius2);
            }
            yield return Wait(SlamRecover);
            casting = false;
        }

        void RingHit(MobSkill s, Vector2 origin, float inner, float outer)
        {
            var g = Game.I;
            var foes = g.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead) continue;
                float fd = (f.Pos - origin).magnitude;
                if (fd < inner || fd > outer) continue;
                Smite(f, s, origin);
            }
            Fx.Ring(origin, outer, new Color(1f, 1f, 1f, 0.45f), 0.25f);
            punch = 0.14f;
            g.Shake(0.12f);
        }

        /// Ruée en ligne (gueule en avant de l'Avaleuse) : une bande rouge montre la trajectoire, puis le monstre
        /// fonce jusqu'au bout ou jusqu'au premier mur. Tout héros traversé prend le coup, une seule fois.
        IEnumerator MobRush(MobSkill s)
        {
            casting = true;
            castTint = BossCastTint;
            castSx = 1.08f;
            castSy = 0.92f;
            castTilt = 0f;
            Vector2 dir = target != null ? target.Pos - Pos : facing;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            facing = dir;
            float len = 0f;
            while (len < s.length && World.Walkable(Pos + dir * (len + 0.25f), BodyRadius)) len += 0.25f;
            Game.I.CombatSfx(s.sfx, null, null);
            Fx.Line(Pos, Pos + dir * (len + 0.4f), s.width, s.delay);
            yield return Wait(s.delay);

            var g = Game.I;
            if (chargeHit == null) chargeHit = new bool[8];
            for (int i = 0; i < chargeHit.Length; i++) chargeHit[i] = false;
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
                        if (chargeHit[i] || f.dead || (f.Pos - Pos).magnitude > s.width * 0.5f + BodyRadius + 0.3f) continue;
                        chargeHit[i] = true;
                        Smite(f, s, Pos);
                    }
                }
                yield return null;
            }
            g.Shake(0.1f);
            yield return Wait(ChargeRecover);
            casting = false;
        }

        /// Plongée (Avaleuse) : elle s'enfonce dans le sol, intouchable. Un cercle rouge suit le héros contrôlé
        /// pendant la première moitié de l'annonce, puis se fige : il suffit de bouger après. Elle jaillit là.
        IEnumerator MobDive(MobSkill s)
        {
            var g = Game.I;
            casting = true;
            castTint = BossCastTint;
            castSx = 1f;
            castSy = 1f;
            castTilt = 0f;
            g.CombatSfx(s.sfx, null, null);
            Fx.Ring(Pos, 1.8f, WaterFill, 0.4f);
            submerged = true;
            knock = Vector2.zero;
            yield return Wait(Database.DiveSink);

            Vector2 spot = Pos;
            var lead = g.Leader;
            if (lead != null && !lead.dead) spot = lead.Pos;
            Transform mark = Fx.ZoneMoving(spot, s.radius, s.delay);
            float e = 0f, follow = s.delay * 0.5f;
            while (e < s.delay)
            {
                if (!Halted)
                {
                    e += Time.deltaTime;
                    if (e < follow)
                    {
                        lead = g.Leader;
                        if (lead != null && !lead.dead) spot = lead.Pos;
                        if (mark != null) mark.position = spot;
                    }
                }
                yield return null;
            }

            // Elle jaillit sous le cercle.
            if (World.Walkable(spot, BodyRadius)) transform.position = spot;
            submerged = false;
            punch = 0.22f;
            g.CombatSfx(s.sfx, null, null);
            var foes = g.Foes(this);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f != null && !f.dead && (f.Pos - spot).magnitude <= s.radius) Smite(f, s, spot);
            }
            Fx.Ring(spot, s.radius, new Color(1f, 1f, 1f, 0.55f), 0.3f);
            Fx.Burst(spot, WaterEdge, 10, 3.5f, 0.16f, 0.45f, 8f);
            g.Shake(0.14f);
            yield return Wait(ChargeRecover);
            casting = false;
        }

        /// Pluie de lueurs (Avaleuse, phase 2) : de petits cercles rouges autour des héros, puis des flammes y tombent.
        IEnumerator MobRain(MobSkill s)
        {
            var g = Game.I;
            casting = true;
            castTint = BossCastTint;
            castSx = 1f;
            castSy = 1.06f;
            castTilt = 6f;
            g.CombatSfx(s.sfx, null, null);
            if (rainSpots == null) rainSpots = new Vector2[8];
            int count = Mathf.Clamp(s.count, 1, rainSpots.Length);
            var heroes = g.party;
            for (int n = 0; n < count; n++)
            {
                // Un cercle sur chaque héros debout, les autres semés autour d'eux.
                Actor h = heroes.Count > 0 ? heroes[n % heroes.Count] : null;
                Vector2 p = h != null && !h.dead ? h.Pos : Pos;
                if (n >= heroes.Count) p += Random.insideUnitCircle * 2.4f;
                rainSpots[n] = p;
                Fx.Zone(p, s.radius, s.delay);
            }
            yield return Wait(s.delay);
            castTilt = 0f;
            for (int n = 0; n < count; n++)
            {
                Vector2 p = rainSpots[n];
                for (int i = 0; i < heroes.Count; i++)
                {
                    var h = heroes[i];
                    if (h != null && !h.dead && (h.Pos - p).magnitude <= s.radius) Smite(h, s, p);
                }
                Fx.Ring(p, s.radius, new Color(1f, 0.8f, 0.4f, 0.6f), 0.3f);
                Fx.Particle(p + Vector2.up * 1.2f, Vector2.down * 4f, new Color(1f, 0.85f, 0.5f), 0.3f, 0.3f, 0f);
            }
            yield return Wait(0.3f);
            casting = false;
        }

        /// Nombre d'invoqués de ce monstre encore debout.
        int Minions()
        {
            var all = Game.I.mobs;
            int n = 0;
            for (int i = 0; i < all.Count; i++)
                if (all[i] != null && all[i].summoned && !all[i].dead && all[i].owner == this) n++;
            return n;
        }

        /// Appel des follets (Lanternier) : sa lanterne brille, un cercle violet se remplit à ses pieds, puis les
        /// follets sortent de l'eau.
        IEnumerator MobSummon(MobSkill s)
        {
            casting = true;
            castTint = SummonTint;
            castSx = 1f;
            castSy = 1.06f;
            castTilt = 0f;
            Game.I.CombatSfx(s.sfx, null, null);
            Fx.ZoneColor(Pos, 1.3f, s.delay, VioletEdge, VioletFill, true);
            yield return Wait(s.delay);
            Summon(s);
            casting = false;
        }

        /// Fait apparaître les monstres d'une invocation, sans dépasser le nombre vivant permis : sur les cases
        /// données (une par case), sinon autour de l'invocateur. Une élite « Ancienne » en appelle un de plus.
        void Summon(MobSkill s)
        {
            MonsterDef md;
            if (!Database.Monsters.TryGetValue(s.summon, out md)) return;
            int bonus = Elder ? 1 : 0;
            int alive = Minions(), max = s.max + bonus, count = s.count + bonus;
            int pairs = s.cells != null ? s.cells.Length / 2 : 0;
            for (int n = 0; n < count && alive < max; n++)
            {
                Vector2 p = Pos;
                if (pairs > 0) p = World.CellPos(s.cells[(n % pairs) * 2], s.cells[(n % pairs) * 2 + 1]);
                else
                {
                    for (int tries = 0; tries < 6; tries++)
                    {
                        Vector2 q = Pos + Random.insideUnitCircle.normalized * Random.Range(1f, 1.8f);
                        if (!World.Walkable(q, BodyRadius) || !World.SameArea(Pos, q)) continue;
                        p = q;
                        break;
                    }
                }
                Game.I.SpawnMinion(md, p, this);
                alive++;
            }
        }

        /// Renforts d'un boss (les noyés du Sonneur) : l'eau bouillonne un moment aux points d'arrivée, puis ils
        /// sortent. Le boss continue de se battre pendant ce temps.
        IEnumerator CallAdds()
        {
            MonsterDef md;
            if (mob.addsCells == null || mob.addsCells.Length < 2 || !Database.Monsters.TryGetValue(mob.addsMob, out md)) yield break;
            int pairs = mob.addsCells.Length / 2;
            for (int n = 0; n < pairs; n++)
                Fx.ZoneColor(World.CellPos(mob.addsCells[n * 2], mob.addsCells[n * 2 + 1]), 0.9f, Database.AddsBubble, WaterEdge, WaterFill, true);
            if (mob.addsMsg.Length > 0) Game.I.hud.Toast(mob.addsMsg);
            yield return Wait(Database.AddsBubble);
            for (int n = 0; n < mob.addsCount; n++)
                Game.I.SpawnMinion(md, World.CellPos(mob.addsCells[(n % pairs) * 2], mob.addsCells[(n % pairs) * 2 + 1]), this);
        }

        /// Fait de ce monstre (neuf, ou mort et réutilisé) l'invoqué de « caller », posé en « pos ».
        public void BeSummoned(Vector2 pos, Actor caller)
        {
            summoned = true;
            owner = caller;
            home = pos;
            Respawn();
            pack = 0;
            target = caller != null ? caller.target : null;
            Fx.Ring(pos, 0.9f, new Color(mob.color.r, mob.color.g, mob.color.b, 0.6f), 0.35f);
            // Chapitre 1 : les armures appelées par le Veilleur crient elles aussi (les follets et les Éteignoirs, non).
            if (mob.echoCry.Length > 0) Game.I.EchoSay(this, mob.echoCry, false);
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

        /// Coup annoncé d'un monstre ordinaire : il se ramasse (ou gonfle, ou recule) pendant « windup » secondes,
        /// teinté d'ambre, puis bondit. Le coup ne porte que si la cible est encore à portée à la fin du bond :
        /// on peut l'éviter en s'écartant ou en esquivant. Un coup fort du héros contrôlé pendant la préparation
        /// l'interrompt (voir TryInterrupt).
        IEnumerator Bite(Actor t)
        {
            casting = true;
            winding = true;
            castTint = WindupTint;
            castSx = mob.windSx;
            castSy = mob.windSy;
            castTilt = 0f;
            nextAttack = Time.time + MobInterval() + mob.windup;
            Vector2 dir = (t.Pos - Pos).normalized;
            if (dir.sqrMagnitude < 0.01f) dir = Vector2.down;
            facing = dir;
            Game.I.CombatSfx(mob.sfxAnnounce, null, null);

            float e = 0f;
            while (e < mob.windup)
            {
                if (!Halted)
                {
                    if (Time.time < stunUntil) { casting = false; winding = false; yield break; }     // étourdi : le coup est annulé
                    if (mob.windBack > 0f) Push(-dir * mob.windBack * Time.deltaTime);
                    if (mob.windPulses > 0)
                    {
                        // Il gonfle par à-coups (slime).
                        float beat = Mathf.Abs(Mathf.Sin(e / mob.windup * Mathf.PI * mob.windPulses));
                        castSx = Mathf.Lerp(1f, mob.windSx, beat);
                        castSy = Mathf.Lerp(1f, mob.windSy, beat);
                    }
                    e += Time.deltaTime;
                }
                yield return null;
            }

            winding = false;
            castSx = 1f;
            castSy = 1f;
            punch = 0.14f;
            e = 0f;
            float jump = mob.lunge / LungeTime;
            while (e < LungeTime)
            {
                if (!Halted)
                {
                    if (Time.time < stunUntil) { casting = false; yield break; }
                    Push(dir * jump * Time.deltaTime);
                    e += Time.deltaTime;
                }
                yield return null;
            }

            if (t != null && !t.dead && (t.Pos - Pos).magnitude <= range + 0.3f) Game.I.Damage(this, t, 1f);
            casting = false;
        }

        /// Un coup 3 ou un critique du héros contrôlé, pendant la préparation d'un monstre ordinaire, annule son
        /// attaque : il vacille un instant (petite étoile au-dessus de lui). Ensuite il ne peut plus être
        /// interrompu pendant 2 s. Jamais un boss.
        void TryInterrupt()
        {
            if (!winding || dead || mob == null || mob.boss || Rooted || Time.time < staggerSafeUntil) return;
            staggerSafeUntil = Time.time + Feel.InterruptStun + Feel.InterruptImmune;
            Stun(Feel.InterruptStun);
            Fx.Spark(Pos + Vector2.up * (halfH + 0.3f), 0.5f, Color.white, 0.2f);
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
                Fx.Text(Pos + Vector2.up * 0.6f, mob.phase2Msg, new Color(1f, 0.5f, 0.4f), Feel.TextBig);
            }
            Fx.Ring(Pos, 3f, new Color(1f, 0.3f, 0.2f, 0.5f), 0.5f);
            g.Shake(0.2f);
            g.Sfx(mob.sfxPhase2.Length > 0 ? mob.sfxPhase2 : "boss_phase", "boss_phase");
            // Chapitre 1 : sa voix (Écho), et l'œil du mur qui s'ouvre (Salle de l'Œil).
            if (mob.echoPhase2.Length > 0) g.EchoSay(this, mob.echoPhase2, true);
            if (mob.phase2Fx.Length > 0 && mob.phase2FxCell != null && mob.phase2FxCell.Length >= 2) World.PlaceFx(mob.phase2Fx, mob.phase2FxCell[0], mob.phase2FxCell[1], 3f);
        }

        // ------------------------------------------------------------------ chapitre 1 : éveil, résistance, mouchage

        /// Noir complet : tous les brasiers sont éteints et le Veilleur ne résiste pas encore.
        bool Dark { get { return mob != null && mob.resistAt > 0f && bossWoke && !resisting && Game.I.LitBraziers() == 0; } }

        /// Un boss engage le combat : son message (ou celui d'un combat refait), son cri d'Écho, l'astuce des brasiers.
        void BossWoke()
        {
            bossWoke = true;
            engagedAt = Time.time;
            var g = Game.I;
            if (g.bosses.Contains(mob.id) && mob.refightMsg.Length > 0) g.hud.ToastGold(mob.refightMsg, 3.5f);
            else if (!mob.wakeOnClear && mob.wakeMsg.Length > 0) g.hud.ToastGold(mob.wakeMsg, 4f);
            if (mob.echoCry.Length > 0) g.EchoSay(this, mob.echoCry, true);
            if (mob.resistAt > 0f) g.TipOnce(Database.TipBrazier);
        }

        /// Cri d'alerte d'un Écho, juste avant son attaque annoncée : la première fois, puis une fois sur trois.
        /// Une fois traduit, c'est un conseil de combat (le Sonneur : « Rentrez ! » = l'abri est sous la cloche).
        void TryAlert()
        {
            if (mob == null || mob.echoAlert.Length == 0) return;
            alertCount++;
            if (alertCount == 1 || alertCount % Mathf.RoundToInt(Database.EchoAlertEvery) == 0) Game.I.EchoSay(this, mob.echoAlert, mob.boss);
        }

        /// La résistance : sous 25 % de ses PV ou au bout de 100 s, les brasiers se rallument seuls et il hésite
        /// une attaque spéciale sur trois. Elle ne se déclenche qu'une fois.
        void StartResist()
        {
            resisting = true;
            var g = Game.I;
            g.hud.ToastGold(Database.ResistMsg, 3.5f);
            g.hud.ToastGold(Database.RelightMsg, 3.5f);
            Fx.Text(Pos + Vector2.up * 0.7f, Database.ResistMsg, new Color(0.75f, 0.88f, 1f), Feel.TextBig);
            Fx.Ring(Pos, 3.5f, new Color(1f, 0.85f, 0.5f, 0.55f), 0.7f);
            g.RelightBraziers();
            g.Sfx(Database.SfxResist, "boss_phase");
            if (mob.echoPhase3.Length > 0) g.EchoSay(this, mob.echoPhase3, true);
        }

        /// Une attaque annulée par la résistance : il s'arrête 2 s, ébranlé (+10 % de dégâts subis).
        IEnumerator Hesitate()
        {
            casting = true;
            castTint = Color.white;
            castSx = 0.96f;
            castSy = 0.96f;
            castTilt = -6f;
            Fx.Text(Pos + Vector2.up * 0.6f, "Il hésite…", new Color(0.8f, 0.9f, 1f), Feel.TextBig);
            Unsettle(Database.ResistHesitate);
            yield return Wait(Database.ResistHesitate);
            castTilt = 0f;
            casting = false;
        }

        /// Mouchage : il se tourne vers le brasier, une ligne bleue relie sa lanterne au brasier pendant l'annonce
        /// (il ne bouge pas : fenêtre pour frapper), puis le brasier s'éteint.
        IEnumerator MobSnuff(MobSkill s, Prop b)
        {
            var g = Game.I;
            casting = true;
            castTint = SummonTint;
            castSx = 1f;
            castSy = 1.06f;
            castTilt = 0f;
            Vector2 to = b.Pos - Pos;
            if (to.sqrMagnitude > 0.01f) facing = to.normalized;
            g.CombatSfx(s.sfx, null, null);
            Fx.Beam(Pos + Vector2.up * 0.4f, b.Pos + Vector2.up * 0.5f, 0.12f, new Color(0.45f, 0.65f, 1f, 0.85f), s.delay);
            g.hud.Toast("Il souffle un brasier !");
            if (mob.echoSnuff.Length > 0) g.EchoSay(this, mob.echoSnuff, true);
            yield return Wait(s.delay);
            if (!resisting) g.SnuffBrazier(b);
            if (!resisting && !darkSaid && g.LitBraziers() == 0)
            {
                // Noir complet, une fois par combat.
                darkSaid = true;
                g.hud.ToastGold("Dans le noir, il s'emballe !", 3.5f);
                Fx.Text(Pos + Vector2.up * 0.7f, "Dans le noir, il s'emballe !", new Color(0.6f, 0.75f, 1f), Feel.TextBig);
            }
            casting = false;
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
            // Il se cabre pendant l'annonce (penché en arrière, étiré), puis retombe.
            castSx = 1f;
            castSy = 1f + Feel.CerfRearStretch;
            castTilt = Feel.CerfRearTilt;
            Game.I.CombatSfx(mob.sfxAnnounce, null, null);
            Fx.Zone(Pos, mob.slamRadius, mob.slamDelay);
            yield return Wait(mob.slamDelay);
            castSy = 1f;
            castTilt = 0f;
            reactSx = 1.1f;
            reactSy = 0.9f;
            reactTilt = 0f;
            reactT = 0f;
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
            // Tête baissée pendant l'annonce, de la poussière aux sabots.
            castSx = 1f;
            castSy = 1f;
            castTilt = -Feel.CerfHeadTilt;
            float waited = 0f, dustAt = 0f;
            while (waited < mob.chargeDelay)
            {
                if (!Halted)
                {
                    waited += Time.deltaTime;
                    if (waited >= dustAt)
                    {
                        dustAt += Feel.CerfDustEvery;
                        Fx.Dust(Pos + Vector2.down * (halfH * 0.7f), -dir * 1.5f + Vector2.up * 0.4f, DustColor);
                    }
                }
                yield return null;
            }
            castTilt = 0f;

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
        public void MakeElite(int trait, string fixedName)
        {
            if (mob == null || mob.boss || elite) return;
            elite = true;
            customName = fixedName ?? "";
            crustStep = 0;
            eliteTrait = Mathf.Clamp(trait, Database.TraitFast, Database.TraitMax);
            enraged = false;
            shieldShown = false;
            baseScale *= Database.EliteScale;
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            string adj = (mob.fem ? Database.TraitAdjFem : Database.TraitAdjMasc)[eliteTrait];
            // Une élite placée par le level-designer porte son propre nom (« Grand Tourbier »).
            displayName = customName.Length > 0 ? customName : mob.name + " " + adj;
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
            label = Art.WorldText(transform, displayName, Color.Lerp(tc, Color.white, 0.3f), Feel.LabelSize, new Vector3(0, halfH + 0.34f, 0)).gameObject;
        }

        /// Le chef d'élite redevient un monstre ordinaire (un invoqué réutilisé repart de zéro, voir Respawn).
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
            if (Dark) return interval / Database.DarkHaste;     // chapitre 1 : dans le noir complet, il s'emballe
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
        public string TraitName { get { return elite ? Database.TraitNames[Mathf.Clamp(eliteTrait, 0, Database.TraitMax)] : ""; } }

        /// Coup de base d'un monstre sur sa cible.
        public void BasicAttack(Actor t)
        {
            if (t == null || t.dead || Time.time < nextAttack) return;
            if ((t.Pos - Pos).magnitude > range + 0.25f) return;
            nextAttack = Time.time + MobInterval();
            punch = 0.12f;
            Game.I.Damage(this, t, 1f);
        }

        /// Ennemi que vise le coup de base d'un héros : le plus proche à portée + 0,5 case (plus la portée en
        /// plus du coup), ou null s'il n'y en a pas.
        Actor SwingTarget(float extra)
        {
            return Game.I.Nearest(this, range + Feel.SwingReach + extra);
        }

        /// Coup (ou tir) de base d'un héros : il part TOUJOURS, qu'il y ait une cible ou non (pose, trace de lame,
        /// son de la classe), et il fait avancer le combo. La pose « armé » apparaît tout de suite ; les dégâts
        /// tombent au contact, à la fin de la courte préparation (voir SwingContact). Il vise l'ennemi le plus
        /// proche à portée ; sinon la direction « dir » (manette), sinon droit devant. C'est la compétence de
        /// l'emplacement Attaque. Renvoie faux si le coup ne peut pas partir maintenant.
        public bool Swing(Vector2 dir)
        {
            if (cls == null || dead || spinning || leaping || flurry || casting) return false;    // la toupie remplace les coups
            if (atkState != AtkNone) return false;
            if (Time.time < nextAttack || Time.time < stunUntil || Time.time < dodgeUntil) return false;
            var g = Game.I;
            // En mêlée les coups vont par trois ; après un temps sans frapper, on repart du premier.
            if (Time.time > comboUntil || comboStep >= cls.combo.Length) comboStep = 0;
            atkStep = comboStep;
            comboStep = (comboStep + 1) % cls.combo.Length;
            var hit = cls.combo[atkStep];

            Actor t = SwingTarget(hit.reachBonus);
            if (t != null && (t.Pos - Pos).sqrMagnitude > 0.0001f) dir = t.Pos - Pos;
            else if (dir.sqrMagnitude < 0.05f) dir = facing;
            if (dir.sqrMagnitude < 0.0001f) dir = Vector2.down;
            dir.Normalize();
            facing = dir;
            atkDir = dir;

            float haste = Haste;
            atkState = AtkWindup;
            atkT = 0f;
            atkDur = hit.windup / haste;
            atkLock = hit.moveCancel;
            // Le coup suivant ne part pas avant la fin de celui-ci, même si la récupération est coupée par un
            // déplacement ou une esquive : couper ne fait pas frapper plus vite.
            nextAttack = Time.time + (hit.windup + hit.recover) / haste;
            basicCount++;
            // Son du geste, propre à la classe et au coup du combo (l'impact se joue quand le coup porte).
            g.CombatSfx(cls.sfxSwing[atkStep], cls.sfxAttack, this);
            // Coup 3 : petit éclat blanc sur l'arme pendant l'élan.
            if (hit.heavy) Fx.Ring(Pos + dir * 0.45f + Vector2.up * 0.25f, Feel.WeaponGlint * 0.5f, new Color(1f, 1f, 1f, 0.85f), 0.1f);
            return true;
        }

        /// Contact du coup de base : pose « frappe », élan vers l'avant, trace de lame, et les dégâts. Mêlée : tous
        /// les ennemis dans l'arc frontal du coup sont touchés. Distance : le tir part dans la direction visée.
        void SwingContact()
        {
            var g = Game.I;
            var hit = cls.combo[atkStep];
            atkState = AtkRecover;
            atkT = 0f;
            atkDur = hit.recover / Haste;
            bool lead = g.Leader == this;
            int bi = bar[Database.SlotAttack];
            float power = (bi >= 0 ? Power(bi) : 1f) * hit.power * AspBasicBonus();

            // On vise de nouveau au moment du contact : la cible a pu bouger pendant la préparation.
            Vector2 dir = atkDir;
            Actor t = SwingTarget(hit.reachBonus);
            if (t != null && (t.Pos - Pos).sqrMagnitude > 0.0001f) dir = (t.Pos - Pos).normalized;
            facing = dir;
            atkDir = dir;
            punch = 0.06f;

            if (cls.ranged)
            {
                ShowPose(PoseStrike, 1f, Feel.PoseShotHold);
                // Palier 5 du Carreau : 1 tir sur 4 traverse. Les PM et l'XP arrivent à l'impact (ProjectileLanded).
                int pierce = Step(bi, "carreau", Database.SkillStep1) && basicCount % Database.CarreauPierceEvery == 0 ? Database.PierceAll : 0;
                power = AspVolley(dir, power);      // Repli de chasse : le tir part par trois
                if (t != null) Projectile.Spawn(this, t, power, cls.color, 0f, 0f, cls.sfxImpact, bi, pierce);
                else Projectile.SpawnFree(this, dir, range, power, cls.color, cls.sfxImpact, bi, pierce);
                // Lueur à la couleur de la classe au bout de l'arme, d'où part le tir.
                Fx.Ring(Pos + dir * 0.45f, 0.3f, new Color(cls.color.r, cls.color.g, cls.color.b, lead ? 0.7f : 0.4f), 0.12f);
                return;
            }

            ShowPose(PoseStrike, hit.heavy ? Feel.HeavyK : 1f, Mathf.Max(Feel.PoseTiltReturn, atkDur * 0.5f));
            // Élan réel : le héros avance vraiment (voir Update), sans traverser l'ennemi visé.
            float advance = hit.lunge;
            if (t != null) advance = Mathf.Min(advance, Mathf.Max(0f, (t.Pos - Pos).magnitude - Feel.LungeStop));
            if (advance > 0.01f)
            {
                lungeVel = dir * (advance / Feel.LungeTime);
                lungeLeft = Feel.LungeTime;
            }

            // Paliers 5 : la Taille élargit et allonge le 3e coup, le Coup d'écu l'étourdit, les Lames jumelles
            // ont une chance de frapper deux fois.
            bool wide = hit.heavy && Step(bi, "taille", Database.SkillStep1);
            float arcDeg = wide ? Feel.TailleArcP5 : hit.arc;
            float reach = range + Feel.SwingReach + hit.reachBonus + (wide ? Feel.TailleReachP5 : 0f);
            float minDot = Mathf.Cos(arcDeg * 0.5f * Mathf.Deg2Rad);
            bool stuns = hit.heavy && Step(bi, "coup_ecu", Database.SkillStep1);
            bool twice = Step(bi, "lames_jumelles", Database.SkillStep1) && Random.value < Database.LamesDoubleChance;

            // Trace de lame : elle apparaît au contact. Coup vers le haut : derrière le héros ; sinon devant.
            // Le 2e coup balaie dans l'autre sens. Un compagnon : trace plus discrète.
            int order = dir.y > 0.5f ? sr.sortingOrder - 1 : 5500;
            Fx.SlashArc(Pos, dir, reach, arcDeg, Color.Lerp(cls.color, Color.white, 0.6f), hit.heavy, atkStep == 1, order,
                lead ? 1f : Feel.AllyFxAlpha, lead ? 1f : Feel.AllyFxScale);

            int kind = hit.heavy ? Feel.KindHeavy : Feel.KindNormal;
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
                if (fd > reach || (fd > Feel.SwingClose && Vector2.Dot(to / fd, dir) < minDot)) continue;
                float d = g.Damage(this, f, power, cls.sfxImpact, false, kind);
                if (d <= 0f) continue;
                hits++;
                dealt += d;
                if (twice && !f.dead) dealt += g.Damage(this, f, power, cls.sfxImpact, false, kind);
                if (stuns && !f.dead) f.Control(this, CtlStun, Database.EcuStun);
            }
            if (hit.heavy) AspHeavy(t, dir, power);     // Écu vagabond, Éventail
            BasicLanded(bi, t, dealt, hits, hit.power);
        }

        /// Un coup de base a porté : PM rendus, XP de l'attaque, et effets de palier qui dépendent des dégâts.
        /// « hitPower » : puissance du coup dans le combo. Les PM, les PV par coup et l'XP sont à sa mesure : les
        /// coups du combo sont plus nombreux et plus légers qu'avant, le gain par seconde ne change pas.
        void BasicLanded(int bi, Actor t, float dealt, int hits, float hitPower)
        {
            if (bi < 0 || hits <= 0 || dead) return;
            var s = cls.skills[bi];
            mp = Mathf.Min(maxMp, mp + (s.pmHit + gearManaHit) * hitPower);
            if (gearLifeHit > 0f) Heal(gearLifeHit * hitPower, false);      // « PV par coup » de l'équipement
            // L'XP d'une compétence est entière : la part à virgule est gardée pour le coup suivant.
            basicXpRest += Database.BaseXp * hitPower;
            if (basicXpRest >= 1f)
            {
                int whole = Mathf.FloorToInt(basicXpRest);
                basicXpRest -= whole;
                GainSkillXp(bi, whole);
            }
            AspBasicLanded(bi, t, hitPower);        // Encrier sans fond
            AspLanterne(t);                         // chapitre 1 : Lanterne sourde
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
                Fx.Text(t.Pos, "Brûlure", new Color(1f, 0.6f, 0.3f), Feel.TextSmall);
            }
        }

        /// Appelé par un projectile de ce héros quand il touche. « hits » = ennemis touchés (explosion et
        /// traversée comprises), « at » = point d'impact.
        public void ProjectileLanded(int i, Actor t, Vector2 at, float dealt, int hits)
        {
            if (cls == null || i < 0 || i >= cls.skills.Length) return;
            var s = cls.skills[i];
            if (s.cat == SkillCat.Attaque) { BasicLanded(i, t, dealt, hits, cls.combo[0].power); return; }
            AspProjectile(i, s, t, at);             // Carreau fendu, Prisme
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
            if (charges[i] <= 0) { if (isLeader) { g.SfxOnce(Feel.SfxUiNo, null); g.hud.Toast("Pas encore prêt"); } return false; }
            float cost = Cost(i);
            if (mp < cost) { if (isLeader) { g.SfxOnce(Feel.SfxUiNo, null); g.hud.Toast("Pas assez de PM"); } return false; }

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
            // Une compétence (ou une mobilité) coupe le coup de base en cours, préparation comprise.
            EndSwing();
            lungeLeft = 0f;
            // Nature des coups de cette compétence : un ultime frappe plus fort à l'écran qu'un coup appuyé.
            int kind = s.cat == SkillCat.Ultime ? Feel.KindUlt : Feel.KindHeavy;
            switch (s.kind)
            {
                case SkillKind.MeleeSingle:
                    if (s.id == "coup_justice") AspGrappin(t);      // Grappin de veille : il attire d'abord
                    if (g.Damage(this, t, power, cls.sfxImpact, false, kind) > 0f) hits = 1;
                    if (s.stun > 0f) t.Control(this, CtlStun, s.stun);
                    AspStrike(s, t);                                // Plaie lente
                    Fx.Ring(t.Pos, 0.8f, new Color(1f, 1f, 0.7f, 0.6f), 0.2f);
                    if (step1 && s.id == "coup_justice")
                    {
                        // Palier 5 : les ennemis autour de la cible sont étourdis aussi.
                        for (int k = 0; k < foes.Count; k++)
                        {
                            var f = foes[k];
                            if (f == null || f == t || f.dead || (f.Pos - t.Pos).magnitude > Database.JusticeSplashRange) continue;
                            f.Control(this, CtlStun, Database.JusticeSplashStun);
                        }
                        Fx.Ring(t.Pos, Database.JusticeSplashRange, new Color(1f, 1f, 0.7f, 0.4f), 0.3f);
                    }
                    if (step1 && s.id == "double_frappe" && !t.dead)
                    {
                        // Palier 5 : un 3e coup, plus léger.
                        if (g.Damage(this, t, Database.DoubleFrappeThird * LvMult(i), cls.sfxImpact, false, kind) > 0f) hits = 1;
                    }
                    break;
                case SkillKind.MeleeArea:
                    for (int k = 0; k < foes.Count; k++)
                        if (!foes[k].dead && (foes[k].Pos - Pos).magnitude <= s.radius && g.Damage(this, foes[k], power, cls.sfxImpact, false, kind) > 0f) hits++;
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
                    if (s.id == "pluie_givre" && Asp("asp_tempete"))
                    {
                        // Tempête blanche : la pluie reste et frappe 4 fois (l'XP arrive à la fin).
                        StartCoroutine(StormRoutine(s, i, t.Pos, step1));
                        later = true;
                        break;
                    }
                    Vector2 c = t.Pos;
                    for (int k = 0; k < foes.Count; k++)
                    {
                        var f = foes[k];
                        if (f == null || f.dead || (f.Pos - c).magnitude > s.radius) continue;
                        if (g.Damage(this, f, power) > 0f) hits++;
                        if (f.dead) continue;
                        if (s.slow > 0f) f.Control(this, CtlSlow, s.slow);
                        if (step1 && s.id == "pluie_givre" && f.mob != null && !f.mob.boss)
                        {
                            // Palier 5 : touché par deux pluies de suite, l'ennemi gèle (pas les boss).
                            if (Time.time - f.frostAt < Database.GivreMemory)
                            {
                                // Bêta 0.13 : un vrai gel (teinte bleue, +20 % de dégâts subis) ; il affiche « Gelé » lui-même.
                                f.Control(this, CtlFreeze, Database.GivreFreeze);
                                f.frostAt = -100f;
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
                    AspHeal(s, w, amount - healed);     // Cercle de cierges, Coupe pleine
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
                    if (s.id == "cri_guerre") AspCri();     // Voix de fer : bouclier de groupe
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
                    provokeUntil = Time.time + taunt;       // Ronces de fer : les coups reçus pendant ce temps sont renvoyés
                    if (step1 && s.id == "provocation") Guard(taunt, Database.ProvocGuard);     // palier 5 : il encaisse mieux
                    Fx.Ring(Pos, s.radius, new Color(1f, 0.9f, 0.4f, 0.35f), 0.4f);
                    useful = foeNear;
                    break;
                case SkillKind.Dash:
                    aspFrom = Pos;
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
                        if (g.Damage(this, t, power, cls.sfxImpact, false, kind) > 0f) hits = 1;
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
                    AspDash(t, power, kind, hits > 0);      // aspects de mobilité, Ombre chaînée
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
                            Fx.Text(f.Pos, "Exposé", new Color(0.8f, 0.5f, 1f), Feel.TextSmall);
                            extra--;
                            hits++;
                        }
                    }
                    AspDebuff(t);                           // Contagion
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
                    Fx.Text(Pos, s.name + " !", new Color(1f, 0.85f, 0.4f), Feel.TextBig);
                    g.Shake(0.12f);
                    useful = foeNear;
                    break;
                case SkillKind.Dome:
                    // Rempart de lumière : zone posée, qui protège et soigne le groupe et ralentit les ennemis.
                    GroundArea.Spawn(this, Pos, s.radius, step1 ? Database.RempartTimeP5 : s.duration, new Color(1f, 0.92f, 0.55f, 0.3f),
                        0f, Database.RempartHeal * LvMult(i), Database.RempartSlow, Database.RempartGuard);
                    Fx.Ring(Pos, s.radius, GoldFx, 0.5f);
                    Fx.Text(Pos, s.name, new Color(1f, 0.9f, 0.5f), Feel.TextBig);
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
                            Fx.Text(p.Pos, "Relevé !", new Color(1f, 0.95f, 0.6f), Feel.TextBig);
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
            // Pose « frappe » au départ du sort ou du coup (le Bond, l'Esquive, la toupie et les ultimes à visée ont
            // leur propre animation).
            if (s.kind != SkillKind.Leap && s.kind != SkillKind.Dodge && s.kind != SkillKind.Whirl && s.kind != SkillKind.MultiStrike && s.kind != SkillKind.LineShot)
                ShowPose(PoseStrike, s.cat == SkillCat.Ultime || s.kind == SkillKind.MeleeSingle ? Feel.HeavyK : 1f, s.cat == SkillCat.Ultime ? Feel.PoseUltHold : Feel.PoseSkillHold);
            if (s.kind != SkillKind.Leap)
            {
                string fallback = s.kind == SkillKind.Heal || s.kind == SkillKind.HealAll ? Database.SfxHeal
                    : (s.cat == SkillCat.Ultime ? Database.SfxCrit : null);
                g.CombatSfx(s.sfx, fallback, this);
            }

            mp -= cost;
            AspSpent(cost);                 // Économe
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
            AspWhirlStart();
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
                        WhirlHit(s, hitPower, done == count - 1);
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

        /// « last » : dernier coup de cette rotation (l'aspect du Vertige l'attend).
        void WhirlHit(SkillDef s, float hitPower, bool last)
        {
            var g = Game.I;
            var foes = g.Foes(this);
            Vector2 c = Pos;
            for (int k = 0; k < foes.Count; k++)
            {
                var f = foes[k];
                if (f == null || f.dead || (f.Pos - c).magnitude > s.radius) continue;
                if (g.Damage(this, f, hitPower, cls.sfxImpact, false, Feel.KindWhirl) <= 0f) continue;
                if (!whirlSeen.Contains(f)) whirlSeen.Add(f);
                AspWhirl(f, last);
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
                    ShowPose(PoseStrike, Feel.HeavyK, Feel.PoseSkillHold);
                    if (g.Damage(this, cur, power, cls.sfxImpact, false, Feel.KindUlt) > 0f) landed++;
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
            ShowPose(PoseStrike, Feel.HeavyK, Feel.PoseUltHold);
            g.CombatSfx(s.sfx + "_tir", null, this);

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
                if (g.Damage(this, f, (f == first ? s.power : s.power2) * lv, cls.sfxImpact, false, Feel.KindUlt) > 0f) hits++;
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
            if (dead || submerged) return false;        // en plongée : rien ne la touche
            // Intouchable pendant une esquive, un bond ou Mille entailles.
            if (leaping || flurry || Time.time < dodgeUntil || Time.time < mistUntil)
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
                    Fx.Text(Pos + Vector2.up * 0.5f, "Bouclier : tue sa meute !", new Color(0.6f, 0.8f, 1f), Feel.TextNote);
                }
            }
            dmg = AspWard(dmg);             // bouclier des aspects : avant le Bouclier de mana
            if (shield > 0f)
            {
                float absorbed = Mathf.Min(shield, dmg);
                shield -= absorbed;
                dmg -= absorbed;
                if (shield <= 0f && shieldBurst) ShieldBurst();
                if (shield <= 0f) AspShieldBroken();        // Miroir de givre
            }
            dmg = AspMistClamp(dmg);        // Dernière brume
            hp -= dmg;
            AspAfterHurt(dmg, src);         // Dernière brume, Écorce, Ronces de fer
            hitDmg = dmg;
            lastHurtAt = Time.time;
            flashUntil = Time.time + Feel.HeroFlash;
            if (rig != null && cls != null)
            {
                // Squelette : le héros accuse le coup (les monstres le font dans React).
                rig.Etat(RigEtat.Touche);
                rig.Impulsion(hitDir, 1f);
            }
            ShowNumber(dmg, isCrit);
            if (team == Team.Enemy && src != null && !src.dead && src.team != team)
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
                if (!mob.boss) Game.I.EchoPackCry(this);    // chapitre 1 : un Écho frappé le premier crie aussi
            }
            // Chapitre 1 : Dernier passage (aspect) : un héros qui tomberait près du porteur se relève aussitôt.
            if (hp <= 0f && cls != null && Game.I.AspPassage(this)) return true;
            if (hp <= 0f) { Die(); return true; }
            if (Rooted)
            {
                // Carapace de vase : à chaque quart de PV perdu, une croûte brune le protège quelques secondes.
                int quarter = Mathf.FloorToInt((1f - hp / maxHp) * 4f);
                if (quarter > crustStep)
                {
                    crustStep = quarter;
                    crustUntil = Time.time + Database.CrustTime;
                    Guard(Database.CrustTime, Database.CrustGuard);
                    Fx.Text(Pos + Vector2.up * 0.5f, mob.crustText, new Color(0.85f, 0.7f, 0.5f), Feel.TextNote);
                    Fx.Ring(Pos, 1.4f, new Color(CrustTint.r, CrustTint.g, CrustTint.b, 0.6f), 0.3f);
                }
            }
            if (elite && eliteTrait == Database.TraitEnrage && !enraged && hp < maxHp * Database.EliteEnrageAt)
            {
                // Élite « Enragée » : sous la moitié de ses PV, elle rougit et frappe plus vite (voir MobInterval).
                enraged = true;
                tint = Color.Lerp(Color.white, Database.TraitColors[Database.TraitEnrage], EnrageTintK);
                Fx.Text(Pos + Vector2.up * 0.5f, "Enragé !", new Color(1f, 0.45f, 0.35f), Feel.TextBig);
                Fx.Ring(Pos, 1.3f, new Color(1f, 0.35f, 0.25f, 0.55f), 0.3f);
            }
            if (cls != null)
            {
                // Passif du Barbare : un petit texte quand la Rage s'allume.
                bool raging = RageBonus() > 0f;
                if (raging && !rageOn) Fx.Text(Pos + Vector2.up * 0.3f, "Rage !", new Color(1f, 0.5f, 0.3f), Feel.TextBig);
                rageOn = raging;
            }
            return true;
        }

        /// Retient le coup qui arrive (appelé par Game.Damage juste avant TakeDamage) : son sens, sa nature, s'il
        /// est critique et s'il vient du héros contrôlé. Sert au chiffre, à la réaction et à la façon de mourir.
        public void NoteHit(Vector2 dir, int kind, bool crit, bool lead)
        {
            hitDir = dir;
            hitKind = kind;
            hitCrit = crit;
            hitLead = lead;
        }

        /// Chiffre de dégâts, selon l'option « Chiffres de dégâts » : tous, seulement ceux du héros contrôlé (et
        /// ceux qu'il reçoit), ou aucun. Les coups du héros contrôlé sont gros et chauds, les critiques en or,
        /// ceux des compagnons petits et pâles, les dégâts reçus rouges.
        void ShowNumber(float dmg, bool isCrit)
        {
            if (dmg < 0.5f || Settings.numbers >= 2) return;
            bool mineOnly = Settings.numbers == 1;
            if (team == Team.Party)
            {
                if (mineOnly && Game.I.Leader != this) return;
                Fx.Number(this, dmg, Feel.NumHurt, hitDir);
                return;
            }
            if (mineOnly && !hitLead) return;
            int style = !hitLead ? Feel.NumAlly : (isCrit ? Feel.NumCrit : (hitKind == Feel.KindHeavy ? Feel.NumHeavy : Feel.NumLead));
            Fx.Number(this, dmg, style, hitDir);
        }

        /// Un monstre accuse le coup d'un héros (appelé par Game.Damage quand le coup a porté) : éclat au point de
        /// contact, particules de sa matière, flash, écrasement, inclinaison à l'opposé du coup, et recul selon
        /// son poids. Les coups d'un compagnon restent en retrait : petit éclat, pas de particules.
        public void React(Vector2 dir, int kind, bool crit, bool lead)
        {
            if (mob == null) return;
            bool heavy = kind == Feel.KindHeavy || kind == Feel.KindUlt;
            bool big = crit || kind == Feel.KindUlt;
            // Point de contact : sur le monstre, du côté du héros, à mi-hauteur du corps.
            Vector2 at = Pos - dir * Feel.SparkSide + Vector2.up * Feel.SparkUp;
            if (!lead) Fx.Spark(at, Feel.SparkAlly, new Color(1f, 1f, 1f, Feel.AllyFxAlpha), Feel.SparkTime);
            else if (kind == Feel.KindUlt) Fx.Spark(at, Feel.SparkUlt, Color.white, Feel.SparkTime);
            else if (crit) Fx.Spark(at, Feel.SparkCrit, new Color(1f, 0.84f, 0.25f), Feel.SparkTime);
            else Fx.Spark(at, heavy ? Feel.SparkHeavy : Feel.SparkLight, Color.white, Feel.SparkTime);
            if (lead && kind == Feel.KindHeavy) Fx.Wave(Pos, Feel.WaveHeavy, new Color(1f, 1f, 1f, 0.5f), Feel.WaveTime);
            if (lead) Fx.Matter(mob.matter, at, dir, kind == Feel.KindUlt ? Feel.BitsUlt : (crit || heavy ? Feel.BitsHeavy : Feel.BitsLight));
            if (dead) return;

            // Flash : plein un instant, puis en fondu.
            flashT = 0f;
            flashFull = big ? Feel.FlashBigFull : Feel.FlashFull;
            flashFade = big ? Feel.FlashBigFade : Feel.FlashFade;
            flashA = mob.flashAlpha * (lead ? 1f : Feel.FlashAllyAlpha);
            // Écrasement et inclinaison (un monstre mou s'écrase beaucoup, le Cerf tremble à peine).
            float squash = (!lead ? Feel.SquashAlly : (kind == Feel.KindUlt ? Feel.SquashUlt : (crit || heavy ? Feel.SquashHeavy : Feel.SquashLight))) * mob.squash;
            reactSx = 1f + squash;
            reactSy = 1f - squash;
            float tilt = !lead ? 0f : (kind == Feel.KindUlt ? Feel.TiltUlt : (crit || heavy ? Feel.TiltHeavy : Feel.TiltLight));
            reactTilt = tilt * (dir.x >= 0f ? -1f : 1f);
            reactT = 0f;
            if (rig != null)
            {
                // Squelette : écrasement bref et recul amorti du haut du corps, plus marqués sur un coup fort.
                rig.Etat(RigEtat.Touche);
                rig.Impulsion(dir, lead ? (crit || heavy ? 1.4f : 1f) : 0.5f);
            }
            // Recul : divisé par le poids, plafonné. Il partira à la fin de l'arrêt sur image (voir Update).
            if (mob.weight > 0f && !Rooted && Time.time >= frozenUntil)     // un monstre gelé ne recule pas
            {
                float w = mob.weight + (elite ? Feel.EliteWeight : 0f);
                float dist = Mathf.Min(Feel.KnockMax, Feel.Knock(kind, crit) * (lead ? 1f : Feel.KnockAllyMult) / w);
                knock = dir * (dist * KnockDecay);
            }
            // Un coup fort du héros contrôlé interrompt le monstre qui préparait son attaque.
            if (lead && (crit || kind == Feel.KindHeavy)) TryInterrupt();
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
            ward = 0f;
            shieldBurst = false;
            colossusUntil = 0f;
            burnUntil = 0f;
            winding = false;
            submerged = false;
            crustUntil = 0f;
            atkState = AtkNone;
            poseKind = PoseNone;
            lungeLeft = 0f;
            if (team == Team.Enemy)
            {
                // Chaque monstre meurt à sa façon (voir LateUpdate) ; un coup énorme, ou une élite, le fait éclater.
                bool huge = hitDmg >= maxHp * Feel.HugeHit || (hitLead && hitCrit && hitKind == Feel.KindHeavy);
                deathStyle = !mob.boss && (huge || elite) ? DeathStyle.Eclatement : mob.death;
                burst = deathStyle == DeathStyle.Eclatement;
                deathDir = hitDir;
                deathFrom = Pos;
                deathMotes = 0;
                dying = true;
                deathT = 0f;
                // Flash plein, très bref, à tout kill.
                flashT = 0f;
                flashFull = Feel.FlashKill;
                flashFade = 0.03f;
                flashA = 1f;
                DeathFx();
                if (label != null) label.SetActive(false);
                // Chapitre 1 : le dernier mot d'un Écho (« Je rentre. »), à l'endroit où il se défait.
                if (!summoned && !noReward && mob.echoDeath.Length > 0) Game.I.EchoSay(this, mob.echoDeath, mob.boss);
                Game.I.OnKill(this);
                // Ses invoqués s'éteignent avec lui : c'est lui qu'il fallait viser.
                var all = Game.I.mobs;
                for (int i = 0; i < all.Count; i++)
                {
                    var o = all[i];
                    if (o != null && o != this && o.summoned && !o.dead && o.owner == this) o.Die();
                }
            }
            else
            {
                Game.I.CombatSfx(Feel.SfxHeroDown, null, null);
                // Le héros laisse une pierre tombale lumineuse à l'endroit où il est tombé ; son image est cachée
                // jusqu'à ce qu'on le relève.
                sr.enabled = false;
                reviveT = 0f;
                downT = 0f;
                ShowTomb();
                Fx.Text(Pos, "K.O.", new Color(1f, 0.5f, 0.5f), Feel.TextBig);
                Game.I.OnPartyDeath();
            }
        }

        /// Effets lancés au début de la mort d'un monstre, selon sa façon de mourir. Rien de gore, rien qui reste.
        void DeathFx()
        {
            Vector2 at = Pos;
            switch (deathStyle)
            {
                case DeathStyle.Projete:
                    // Bouffées de poussière et touffes de poils.
                    for (int i = 0; i < 4; i++) Fx.Dust(at + Random.insideUnitCircle * 0.3f, deathDir * 1.5f + Random.insideUnitCircle, DustColor);
                    Fx.Burst(at + Vector2.up * 0.2f, Feel.FurColor, 6, 2.2f, 0.12f, 0.35f, 8f);
                    break;
                case DeathStyle.Pouf:
                    Fx.Matter(Feel.MatChampignon, at, deathDir, 10);
                    break;
                case DeathStyle.Eclabousse:
                    Fx.Matter(Feel.MatGelee, at, deathDir, 12);
                    if (!Settings.fxLow) Fx.Puddle(at + Vector2.down * (halfH * 0.6f), 1.2f, 0.5f, SlimePuddle, Feel.PuddleLife);
                    break;
                case DeathStyle.Dissolution:
                    // La lueur ambrée de sa lanterne reste un moment au sol, puis s'éteint.
                    Fx.Puddle(at + Vector2.down * (halfH * 0.5f), 1.8f, 1f, AmberGlow, Feel.LanternGlow);
                    Fx.Ring(at, 3f, new Color(1f, 1f, 1f, 0.5f), 0.6f);
                    break;
                case DeathStyle.Eclatement:
                    Fx.Wave(at, Feel.BurstWave, new Color(1f, 1f, 1f, 0.7f), 0.3f);
                    Fx.Burst(at + Vector2.up * 0.2f, mob.color, Feel.BurstShards, 4f, 0.17f, 0.4f, 6f);
                    Fx.Matter(mob.matter, at, deathDir, Feel.BitsHeavy * 2);
                    break;
                default:
                    Fx.Ring(at, 1.1f, new Color(1f, 1f, 1f, 0.55f), 0.3f);
                    break;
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

        /// Remet un monstre debout, à neuf, à sa place. Ne sert plus qu'aux invoqués, qu'on réutilise (voir
        /// BeSummoned) : depuis la bêta 0.14, aucun monstre ne revient par minuterie.
        void Respawn()
        {
            dead = false;
            dying = false;
            phase2 = false;
            tint = Color.white;
            target = null;
            transform.position = home;
            ClearElite();
            transform.localScale = new Vector3(baseScale, baseScale, 1f);
            transform.localRotation = Quaternion.identity;
            lastRot = 0f;
            burst = false;
            winding = false;
            eliteSeen = false;
            noReward = false;
            submerged = false;
            bossEnraged = false;
            casting = false;
            skillAt = null;
            addsDone = 0;
            bossWoke = resisting = darkSaid = false;
            resistCount = alertCount = 0;
            crustStep = 0;
            crustUntil = 0f;
            reactT = 10f;
            flashT = 10f;
            deformX = deformY = 1f;
            deformTilt = 0f;
            knock = Vector2.zero;
            Recompute(true);
            sr.enabled = true;
            sr.color = Color.white;
            if (label != null) label.SetActive(true);
            stunUntil = slowUntil = vulnUntil = tauntUntil = burnUntil = 0f;
            frozenUntil = shakenUntil = plaieUntil = 0f;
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

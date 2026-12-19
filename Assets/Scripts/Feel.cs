using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.10 « Les coups » : toutes les valeurs du ressenti des combats au même endroit
    /// (specs/coups-0.10.md). Durées en secondes, distances en cases, angles en degrés.
    public static class Feel
    {
        // --- Nature d'un coup, passée à Game.Damage : elle règle l'arrêt sur image, le recul, la secousse, l'éclat.
        public const int KindNormal = 0;        // coups 1 et 2 du combo, compétences ordinaires
        public const int KindShot = 1;          // tir (recul plus faible)
        public const int KindHeavy = 2;         // coup 3 du combo, compétences de mêlée appuyées
        public const int KindUlt = 3;           // ultime
        public const int KindWhirl = 4;         // tourbillon : arrêt sur image très court à chaque tour
        public const int KindBlast = 5;         // explosion d'un aspect (Mèche) : arrêt léger ; une explosion n'en déclenche pas d'autre

        // --- Arrêt sur image (héros contrôlé seulement)
        public const float StopLight = 0.05f, StopHeavy = 0.08f, StopCrit = 0.10f, StopHeavyCrit = 0.12f, StopUlt = 0.13f;
        public const float StopWhirl = 0.03f;
        public const float StopKill = 0.02f;            // ajouté quand le coup tue
        public const float StopGap = 0.08f;             // après un arrêt, pas de nouvel arrêt pendant ce temps…
        public const float StopLong = 0.10f;            // …sauf s'il dure au moins autant (critique, ultime)
        public const float StopBossHit = 0.06f;         // coup d'un boss sur le héros contrôlé
        public const float StopBossDeath = 0.25f;

        // --- Secousses d'écran dirigées : amplitude (cases) et durée. L'écran oscille dans le sens du coup.
        public const float ShakeHz = 28f;
        public const float ShakeHeavyAmp = 0.05f, ShakeHeavyTime = 0.10f;
        public const float ShakeCritAmp = 0.07f, ShakeCritTime = 0.12f;
        public const float ShakeUltAmp = 0.14f, ShakeUltTime = 0.25f;
        public const float ShakeBossHitAmp = 0.10f, ShakeBossHitTime = 0.12f;
        public const float ShakeBossDeathAmp = 0.2f, ShakeBossDeathTime = 0.4f;
        public const float ShakeSoft = 0.5f;            // réglage « Douces »
        public const float ShakeAllyUlt = 0.5f;         // ultime d'un compagnon
        public const float ShakeRandomDecay = 0.9f;     // secousses aléatoires (piétinement, bond) : amortissement par seconde

        // --- Flash de la cible touchée
        public const float FlashFull = 0.06f, FlashFade = 0.06f;            // coup ordinaire
        public const float FlashBigFull = 0.08f, FlashBigFade = 0.08f;      // critique, ultime
        public const float FlashAllyAlpha = 0.6f;       // coup d'un compagnon
        public const float FlashKill = 0.08f;           // flash plein à la mort
        public const float HeroFlash = 0.1f;            // teinte rouge d'un héros touché

        // --- Écrasement et inclinaison de la cible (avant le réglage « squash » du monstre)
        public const float ReactTime = 0.12f;
        public const float SquashLight = 0.12f, SquashHeavy = 0.2f, SquashUlt = 0.25f, SquashAlly = 0.06f;
        public const float TiltLight = 5f, TiltHeavy = 10f, TiltUlt = 12f;

        // --- Recul. Une vitesse v fait reculer de v / KnockDecay case.
        public const float KnockDecay = 12f;
        public const float KnockLight = 0.2f, KnockShot = 0.12f, KnockHeavy = 0.55f;
        public const float KnockCritMult = 1.5f, KnockAllyMult = 0.5f, KnockMax = 1f;
        public const float HeroKnock = 0.1f, HeroKnockBoss = 0.4f;

        // --- Éclat au point de contact (taille en cases, durée)
        public const float SparkLight = 0.6f, SparkHeavy = 0.9f, SparkCrit = 1.1f, SparkUlt = 1.2f, SparkAlly = 0.45f;
        public const float SparkTime = 0.1f, WaveHeavy = 1.2f, WaveTime = 0.22f;
        public const float SparkSide = 0.25f, SparkUp = 0.3f;       // sur le monstre, du côté du héros, à mi-hauteur
        // --- Particules de matière par coup
        public const int BitsLight = 3, BitsHeavy = 6, BitsUlt = 8;
        public const int FxBudget = 60, FxBudgetLow = 30;           // particules à l'écran au plus (Effets réduits : 30)

        // --- Matières des monstres : sons d'impact et particules
        public const int MatChair = 0, MatOs = 1, MatGelee = 2, MatChampignon = 3, MatTourbe = 4, MatBrume = 5, MatCount = 6;
        public static readonly string[] MatSfxA = { "impact_chair_1", "impact_os_1", "impact_gelee_1", "impact_champignon_1", "impact_tourbe_1", "impact_brume_1" };
        public static readonly string[] MatSfxB = { "impact_chair_2", "impact_os_2", "impact_gelee_2", "impact_champignon_2", "impact_tourbe_2", "impact_brume_2" };
        public static readonly Color[] MatColor =
        {
            new Color(0.45f, 0.12f, 0.1f), new Color(0.95f, 0.92f, 0.85f), new Color(0.5f, 0.85f, 0.35f, 0.8f),
            new Color(1f, 0.82f, 0.86f), new Color(0.36f, 0.26f, 0.16f), new Color(0.7f, 0.85f, 1f, 0.8f)
        };
        public static readonly Color FurColor = new Color(0.6f, 0.6f, 0.62f);

        // --- Sons du coup en trois couches
        public const float LayerDry = 0.8f, LayerBody = 1f, LayerTail = 0.7f;
        public const string SfxHeavyTail = "impact_lourd", SfxHeroHit = "heros_touche", SfxHeroDown = "heros_ko";
        public const string SfxBurst = "mort_eclatement", SfxUltReady = "ultime_pret", SfxPortalPass = "portail_passage";
        public const string SfxUiOpen = "ui_ouvrir", SfxUiClose = "ui_fermer", SfxUiTab = "ui_onglet", SfxUiEquip = "ui_equiper";
        public const string SfxUiBuy = "ui_achat", SfxUiNo = "ui_refus";
        public const string SfxLootLand = "butin_tombe", SfxPick = "ramassage", SfxEliteShow = "elite_apparition", SfxEliteDie = "elite_mort";

        // --- Chiffres de dégâts
        public const int NumLead = 0, NumHeavy = 1, NumCrit = 2, NumAlly = 3, NumHurt = 4;
        // Bêta 0.11 (écran allégé) : chiffres réduits d'un quart, cumul plus long, 10 à l'écran au plus.
        public static readonly float[] NumSize = { 0.30f, 0.36f, 0.46f, 0.22f, 0.26f };
        public static readonly Color[] NumColor =
        {
            new Color(1f, 0.95f, 0.85f), new Color(1f, 0.75f, 0.35f), new Color(1f, 0.84f, 0.25f),
            new Color(1f, 0.88f, 0.75f, 0.7f), new Color(1f, 0.35f, 0.35f)
        };
        public const float NumLife = 0.7f, NumCritHold = 0.15f, NumRise = 0.6f, NumSide = 0.3f, NumDown = 0.2f;
        public const float NumPop = 1.6f, NumPopTime = 0.08f, NumCritPop = 2f, NumCritPopTime = 0.1f, NumShake = 0.04f;
        public const float NumShadow = 0.025f, NumShadowAlpha = 0.8f;
        public const float NumMerge = 0.4f, NumMergeGrow = 0.08f, NumMergeMax = 1.4f;
        public const int MaxNumbers = 10;
        // Textes flottants (« Esquive », « +12 or », « Niveau 5 ! »), en cases : petit, normal, grand. Le plus
        // petit fait environ 14 points à l'écran : on ne descend pas en dessous.
        public const float TextSmall = 0.22f, TextNote = 0.26f, TextBig = 0.34f;
        // Noms au-dessus des têtes et des objets : petits (0,22 case = 14 points à l'écran, le minimum lisible sur
        // iPhone), et seulement de près (PNJ, sorties, coffres, balises).
        public const float LabelSize = 0.22f, LabelRange = 3f;
        public const float HurtEdgeAt = 0.1f, HurtEdgeAlpha = 0.35f, HurtEdgeTime = 0.3f;   // bords rougis : coup d'au moins 10 % des PV

        // --- Coup de base des héros
        public const float SwingReach = 0.5f;           // le coup vise et touche jusqu'à portée + 0,5 case
        public const float SwingClose = 0.35f;          // un ennemi collé au héros est toujours dans l'arc
        public const float SwingBuffer = 0.2f;          // mémoire de l'appui
        public const float ComboWindow = 0.45f;         // sans coup pendant ce temps, le combo repart du coup 1
        public const float LungeTime = 0.05f, LungeStop = 0.6f;     // élan réel au contact ; il s'arrête à 0,6 case d'un ennemi
        public const float HeavyK = 1.6f;               // intensité des déformations du coup 3
        public const float PoseSquash = 0.06f, PoseStretch = 0.08f, PoseTiltBack = 6f, PoseTiltFwd = 8f;
        public const float PoseScaleBack = 0.08f, PoseTiltReturn = 0.1f;        // retour à la normale après le contact
        public const float PoseShot = 0.04f, PoseShotHold = 0.1f, PoseSkillHold = 0.18f, PoseUltHold = 0.25f;
        public const float BladeSweep = 0.06f, BladeSweepHeavy = 0.09f, BladeWidth = 0.09f;
        public const int BladeGhosts = 4;
        public const float SlashLife = 0.18f, SlashFill = 1.25f;    // trace peinte : durée, marge de l'image autour du croissant
        public const float SlashArtAngle = -135f;       // dans fx_coups.png, la bosse du croissant pointe vers le haut-gauche (135°) : on la ramène dans le sens du coup
        public const float AllyFxAlpha = 0.6f, AllyFxScale = 0.8f;
        public const float TailleArcP5 = 220f, TailleReachP5 = 0.5f;            // palier 5 de la Taille : le coup 3 s'élargit
        public const float WeaponGlint = 0.35f;         // petit éclat blanc sur l'arme pendant la préparation du coup 3

        // --- Annonces et interruption des monstres
        public const float InterruptStun = 0.35f, InterruptImmune = 2f;
        public const float HugeHit = 0.6f;              // coup énorme : au moins 60 % des PV max du monstre
        public const float EliteWeight = 0.5f;          // une élite pèse plus lourd
        public const float CerfRearTilt = 12f, CerfRearStretch = 0.08f, CerfHeadTilt = 8f, CerfDustEvery = 0.2f;

        // --- Morts
        public const float DeathFade = 0.4f;            // fondu simple (style par défaut)
        public const float ThrowDist = 0.7f, ThrowTime = 0.2f, ThrowTilt = 70f, ThrowLife = 0.6f;
        public const float PoufSquash = 0.35f, PoufWide = 1.25f, PoufTime = 0.15f, PoufLife = 0.5f;
        public const float SplashGrow = 1.25f, SplashTime = 0.06f, PuddleLife = 1.2f;
        public const float DissolveLife = 2f, DissolveRise = 0.3f, DissolveGrow = 0.05f, LanternGlow = 2f;
        public const float BurstLife = 0.05f, BurstWave = 1.4f;
        public const int BurstShards = 10, DissolveMotes = 30;
        public const float LootDelay = 0.2f;            // le butin jaillit 0,2 s après le début de la mort
        public const float WhiteFlashTime = 0.1f, WhiteFlashAlpha = 0.5f;

        /// Durée de l'arrêt sur image d'un coup du héros contrôlé.
        public static float Stop(int kind, bool crit)
        {
            switch (kind)
            {
                case KindUlt: return StopUlt;
                case KindWhirl: return StopWhirl;
                case KindHeavy: return crit ? StopHeavyCrit : StopHeavy;
                default: return crit ? StopCrit : StopLight;
            }
        }

        /// Recul de base d'un coup, en cases (avant le poids du monstre).
        public static float Knock(int kind, bool crit)
        {
            float k = kind == KindShot ? KnockShot : (kind == KindHeavy || kind == KindUlt ? KnockHeavy : KnockLight);
            return crit ? k * KnockCritMult : k;
        }
    }
}

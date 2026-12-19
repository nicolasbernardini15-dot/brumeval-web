using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Petit cache de texte : l'interface est redessinée à chaque image, on ne refabrique donc une chaîne
    /// (« 128/130 », « x3 », « Ilan Nv 4 »…) que lorsque le nombre affiché change.
    sealed class Txt
    {
        object tag;
        int a = int.MinValue, b = int.MinValue;
        string v = "";

        public string Of(object owner, int key, string pre, string mid, string post)
        {
            if (!ReferenceEquals(owner, tag) || key != a)
            {
                tag = owner;
                a = key;
                v = pre + mid + key + post;
            }
            return v;
        }

        public string Pair(int x, int y)
        {
            if (x != a || y != b)
            {
                a = x;
                b = y;
                v = x + "/" + y;
            }
            return v;
        }
    }

    /// Interface : écran titre, choix du héros, manette tactile, boutons, portraits, barre de boss,
    /// flèche d'objectif, notifications, dialogues, menus, boutique, options, fin de chapitre, fondus.
    /// Tout est placé en unités virtuelles (hauteur 720) à l'intérieur de la zone sûre de l'écran.
    public partial class Hud : MonoBehaviour
    {
        public Vector2 joy;
        // Dernière direction connue de la manette. Les boutons sont lus avant la manette dans Tick : au moment où un
        // bouton de mobilité est touché, « joy » de cette image n'est pas encore calculé, « joyAim » si.
        public Vector2 joyAim;
        public bool attackHeld;

        enum Mode { Title, ClassPick, Play, Menu, Shop, Options, ChapterEnd, Slots, Stash }
        Mode mode = Mode.Title;

        // Rôle du gros bouton rond : attaquer, parler à un PNJ, ouvrir le coffre, ou relever un allié (il suffit
        // alors de rester à côté : le bouton montre seulement l'avancement). Bêta 0.14 : « Ramasser » un objet
        // au sol, hors combat (ActPick).
        public const int ActAttack = 0, ActTalk = 1, ActChest = 2, ActRevive = 3, ActProp = 4, ActPick = 5;

        // ------------------------------------------------------------------ réglages d'interface

        const float VH = 720f;                 // hauteur virtuelle
        const float FadeTime = 0.35f;          // fondu au noir
        const float JoyR = 96f;                // rayon de la base de la manette
        const float JoyTravel = 62f;           // course du pouce pour la vitesse maximale
        const float JoyDead = 0.15f;           // zone morte
        const float TypeSpeed = 48f;           // lettres par seconde dans les dialogues
        const float NoteLife = 3.2f, TipLife = 6.5f, NoteFade = 0.5f;
        const int MaxNotes = 3;
        const float DragStart = 12f;           // déplacement du doigt à partir duquel on fait défiler une liste
        const float EndDelay = 1.6f;           // temps laissé à la récompense avant l'écran de fin de chapitre
        const int NoPointer = int.MinValue;
        const float TalkFoeRange = 3f;         // un ennemi à moins de 3 cases : le bouton Attaque attaque, il ne parle pas
        // --- Menu Compétences
        static readonly string[] LvText = { "", "niv 1", "niv 2", "niv 3", "niv 4", "niv 5", "niv 6", "niv 7", "niv 8", "niv 9", "niv 10" };
        static readonly string[] AiLabels = { "IA : Normal", "IA : Élevé", "IA : Off" };
        // Couleur du contour par catégorie : attaque, mobilité, compétence, ultime, passif.
        static readonly Color[] CatColors =
        {
            new Color(0.95f, 0.45f, 0.35f), new Color(0.55f, 0.85f, 1f), new Color(0.85f, 0.87f, 0.95f),
            new Color(0.96f, 0.82f, 0.45f), new Color(0.65f, 0.9f, 0.6f)
        };

        // --- Choix du héros
        const float PickHeroSize = 432f;       // côté de l'image du héros : 60 % de la hauteur de l'écran
        const float PickSwapTime = 0.25f;      // durée du passage d'un héros au suivant
        const float PickSlide = 110f;          // distance du glissement pendant ce passage
        const float PickTurnEvery = 2f;        // le héros pivote tout seul à ce rythme (face, gauche, dos, droite)
        const float PickTurnSquash = 0.14f;    // durée du petit écrasement qui marque le pivot
        const float PickSwipe = 48f;           // glissement du doigt qui fait changer de héros
        const float PickDark = 0.62f;          // voile sombre sur la carte floutée
        const float PickBarFloor = 0.2f;       // remplissage de la barre de la classe la plus faible
        const float PickBarFill = 0.45f, PickBarStagger = 0.07f;   // les barres se remplissent l'une après l'autre
        const float PickMedPitch = 104f;       // écart entre deux médaillons (réduit sur un écran étroit)
        const float PickMedTime = 0.18f;       // temps que met un médaillon à grandir ou à rétrécir
        const int PickStats = 4, PickMotes = 12;
        // --- Bouton du Bond : pastilles de charges et anneau de recharge
        const float LeapDot = 14f, LeapDotGap = 5f;     // taille et écart des pastilles
        const float LeapRingScale = 1.14f;              // l'anneau de recharge entoure le bouton
        static readonly string[] PickStatNames = { "Vie", "Attaque", "Défense", "Magie" };
        // Cases de la feuille du héros dans l'ordre du pivot : face, gauche, dos, droite. Légèrement rentrées,
        // pour ne pas laisser déborder un liseré de la case voisine.
        static readonly Rect[] PickCells =
        {
            new Rect(0.001f, 0.501f, 0.498f, 0.498f), new Rect(0.001f, 0.001f, 0.498f, 0.498f),
            new Rect(0.501f, 0.501f, 0.498f, 0.498f), new Rect(0.501f, 0.001f, 0.498f, 0.498f)
        };

        // Partie de la feuille du héros montrée dans les portraits : tête et épaules de la pose de face (case haut-gauche).
        static readonly Rect FaceCrop = new Rect(0.11f, 0.71f, 0.28f, 0.28f);
        static readonly Rect FaceFull = new Rect(0f, 0.5f, 0.5f, 0.5f);
        static readonly Color Gold = new Color(0.96f, 0.82f, 0.45f);
        static readonly Color HpColor = new Color(0.35f, 0.85f, 0.45f);
        static readonly Color MpColor = new Color(0.35f, 0.55f, 0.95f);
        static readonly Color HpRed = new Color(0.86f, 0.24f, 0.22f);
        static readonly Color PortalColor = new Color(0.6f, 0.5f, 1f);
        static readonly Color ReviveColor = new Color(0.65f, 0.85f, 1f);
        // --- Bêta 0.9 : relèvement, coffre, choix de la partie
        const int ReviveDots = 12;             // jauge circulaire : 12 points qui s'allument autour de la tombe
        const float ReviveDotRadius = 38f, ReviveDotSize = 11f;
        const float ChestTapRadius = 60f;      // toucher le coffre à l'écran, à cette distance au plus
        const int StashCols = 8, StashRows = 5;
        const float SlotCardW = 380f, SlotCardH = 470f, SlotGap = 16f;

        // ------------------------------------------------------------------ fenêtres de menu (bêta 0.8)

        // Bêta 0.12 : le Sac réunit l'inventaire et l'équipement (l'ancien onglet Personnage a disparu) ; chaque
        // fenêtre s'ouvre par son icône ronde, en haut à droite de l'écran de jeu.
        // Bêta 0.13 : l'Encyclopédie est le 4e onglet (touche L), entre Quêtes et Réglages. Pas de 5e icône à
        // l'écran : la fenêtre se rouvre sur l'Encyclopédie quand c'est le dernier onglet consulté.
        public const int TabBag = 0, TabSkills = 1, TabQuests = 2, TabEnc = 3, TabOptions = 4;
        static readonly string[] Tabs = { "Sac", "Compétences", "Quêtes", "Encyclopédie", "Réglages" };
        static readonly string[] TabsShort = { "Sac", "Compét.", "Quêtes", "Encyclo.", "Réglages" };   // écran étroit (4:3)
        const float TabShortBelow = 124f;      // largeur d'onglet sous laquelle on passe aux noms courts
        const float MenuOpenTime = 0.15f;      // ouverture de la fenêtre : léger zoom et sortie du noir
        const float MenuOpenZoom = 0.04f;
        const float MenuDark = 0.8f;           // voile sombre sur le jeu, derrière la fenêtre
        // Cadre de fenêtre (UI/cadre, 1008 x 562) : épaisseur réelle de sa bordure de bois, en pixels de l'image.
        // Le contenu se place à l'intérieur. (Les marges du fichier cadre_marges.txt, plus grandes, servent au
        // découpage en 9 tranches : elles englobent les ferrures et les lanternes des coins.)
        const float FrameInsetX = 76f, FrameInsetY = 72f;
        const float FramePad = 6f, FrameFallbackPad = 18f;
        const float TopRowH = 50f;             // rangée des onglets
        // Les images « actives » (onglet, bouton, case dorée ou bleue) ont un halo autour : elles sont dessinées
        // plus grandes que l'image normale, dans ces proportions (largeur, hauteur).
        const float TabOnW = 1.11f, TabOnH = 1.41f, BtnOnW = 1.14f, BtnOnH = 1.44f, CellOnScale = 1.25f;
        // Parchemin des fiches (UI/info, 228 x 169) : marges des 9 tranches en pixels de l'image (les baguettes
        // du haut et du bas), taille à l'écran d'un pixel, et retrait du texte.
        const float InfoMarginX = 36f, InfoMarginY = 46f, InfoK = 0.7f, InfoPadX = 22f, InfoPadY = 34f;
        // Cadre de portrait (UI/cadre_portrait, 229 x 241) : centre et rayon du rond intérieur, en parts de l'image.
        const float MedalCx = 0.498f, MedalCy = 0.498f, MedalHole = 0.288f, MedalFeather = 0.012f;
        const float MedalAspect = 241f / 229f; // hauteur / largeur du cadre
        const float MedalFace = 0.6f;          // diamètre du visage, en part de la largeur du cadre
        // Jauges encadrées (UI/barre_xp) : retrait du remplissage à l'intérieur du cadre de fer.
        const float GaugeInsetX = 0.13f, GaugeInsetY = 0.3f;
        const float IconInDisc = 0.8f;         // côté de l'icône carrée dans un bouton rond de combat
        const float IconInSocket = 0.58f;      // côté de l'icône posée sur un socle rond
        const float IconInCell = 0.74f;        // côté de l'icône d'objet dans sa case
        const int BagCols = 8, BagRows = 4;
        const float BagGap = 6f;
        const float BagHeadH = 36f;            // ligne « Sac 12/32, or, Trier » au-dessus de la grille
        // --- Écran Sac (bêta 0.12) : à gauche le héros et ses emplacements, à droite la grille.
        // Bêta 0.14 : 8 emplacements, 4 de chaque côté du héros (à gauche : tête, torse, mains, pieds ; à
        // droite : arme, amulette, anneau 1, anneau 2).
        const float DollShare = 0.4f, DollMinW = 280f, DollMaxW = 440f, DollGap = 16f;   // largeur de la partie héros
        const float DollCellShare = 0.2f;      // côté d'une case d'équipement, en part de cette largeur (88 au plus)
        const float DollRowGap = 6f;           // écart entre deux cases d'équipement
        const int DollRows = 4;                // cases par colonne
        const float DollCellMin = 40f, DollCellMax = 88f;
        static readonly int[] DollSlots =
        {
            Database.EqTete, Database.EqTorse, Database.EqMains, Database.EqPieds,
            Database.EqArme, Database.EqAmulette, Database.EqAnneau, Database.EqAnneau2
        };
        const float RingHintH = 40f;           // « Touche l'autre anneau… » dans la bulle, quand les deux sont pris
        static readonly Color PickColor = new Color(0.4f, 0.85f, 0.5f);     // bouton « Ramasser » : vert
        const float DollHeroZoom = 1.2f;       // le héros déborde un peu derrière les cases (ses marges sont vides)
        const float DollStatRow = 22f, DollStatLabelW = 68f;   // caractéristiques sous le héros : 3 lignes de 2
        const float DollStatsH = 3f * DollStatRow + 2f;
        const float DollBonusMinW = 140f;      // colonne trop étroite (4:3) : le bonus d'équipement n'est pas affiché
        // Bulle de l'objet touché : une fiche sur toute la hauteur, posée à côté de lui.
        const float BubbleShare = 0.3f, BubbleMinW = 300f, BubbleMaxW = 360f, BubbleGap = 8f, BubbleBtnH = 46f;
        const float FicheBtnW = 78f, FicheBtnH = 30f;      // petit bouton « Fiche » (encyclopédie) en haut d'une fiche d'objet
        const float DollAspectH = 24f;         // ligne de l'aspect du légendaire porté, sous le héros
        static readonly string[] BagStatNames = { "Vie", "Attaque", "Défense", "Magie", "Critique" };
        static readonly int[] BagStatSrc = { 0, 2, 3, 1, 4 };      // rang du bonus d'équipement dans chBonus
        // Profils immobiles facultatifs (heros_<classe>_profil.png) : case gauche, case droite.
        static readonly Rect SideLeft = new Rect(0.001f, 0.001f, 0.498f, 0.998f), SideRight = new Rect(0.501f, 0.001f, 0.498f, 0.998f);
        // --- Icônes rondes de l'écran de jeu, en haut à droite (bêta 0.12) : Sac, Compétences, Quêtes, Réglages.
        // 66 points virtuels : la taille d'un pouce sur l'iPhone, avec un écart qui évite de toucher la voisine.
        const int IconCount = 4;
        const float IconBtn = 66f, IconGap = 12f, IconTop = 6f, IconMargin = 10f;
        const float IconPicScale = 1f;         // part du rond occupée par l'image (UI/icone_*)
        static readonly int[] IconTabs = { TabBag, TabSkills, TabQuests, TabOptions };
        static readonly string[] IconImages = { "icone_sac", "icone_competences", "icone_quetes", "icone_reglages" };
        static readonly string[] IconLetters = { "S", "C", "Q", "R" };     // repli tant que l'image manque
        // --- Portraits d'équipe (en haut à gauche)
        // Bêta 0.11 (écran allégé) : médaillons, suivi de quête, mini-carte et boutons d'objets réduits.
        const float PortraitBig = 96f, PortraitSmall = 78f, PortraitGap = 6f, PortraitTop = 4f;
        const float QuestW = 320f, QuestH = 32f;
        const float ItemBtn = 64f, ItemBtnGap = 9f;        // potions et parchemin, en bas au centre
        const float HudBackAlpha = 0.72f;                  // fonds sombres à demi transparents de l'écran de jeu
        const float PortraitPunch = 0.18f;     // petit rebond du médaillon quand on prend le contrôle du héros
        const float PortraitBarsH = 20f;       // place des deux jauges sous le médaillon
        const float PortalTapRadius = 70f;     // toucher le portail à l'écran, à cette distance au plus
        // --- Couleurs des textes. Sur le cadre sombre : clair. Sur le parchemin clair des fiches : encre.
        static readonly Color Cream = new Color(0.93f, 0.88f, 0.74f);
        static readonly Color Dim = new Color(0.72f, 0.68f, 0.58f);
        static readonly Color Good = new Color(0.45f, 0.95f, 0.5f);
        static readonly Color Bad = new Color(1f, 0.45f, 0.4f);
        // Raretés : commun (blanc), magique (bleu), rare (jaune), unique (orange).
        static readonly Color[] RarityColors = { new Color(0.95f, 0.95f, 0.95f), new Color(0.45f, 0.68f, 1f), new Color(1f, 0.9f, 0.35f), new Color(1f, 0.6f, 0.2f) };
        static readonly Color Ink = new Color(0.20f, 0.13f, 0.07f);
        static readonly Color InkDim = new Color(0.42f, 0.30f, 0.18f);
        static readonly Color InkTitle = new Color(0.47f, 0.22f, 0.04f);
        static readonly Color InkGood = new Color(0.08f, 0.42f, 0.12f);
        static readonly Color InkBad = new Color(0.64f, 0.10f, 0.08f);
        static readonly Color[] InkRarity = { new Color(0.20f, 0.13f, 0.07f), new Color(0.10f, 0.26f, 0.70f), new Color(0.52f, 0.40f, 0f), new Color(0.76f, 0.30f, 0.02f) };
        // Nombres déjà écrits (niveaux, quantités) : rien à fabriquer pendant le dessin.
        static readonly string[] Num = MakeNums("", 100), Qty = MakeNums("x", 100), LockShort = MakeNums("Niveau ", 31);
        static readonly string[] SlotShort = { "Attaque", "Mobilité", "Comp. 1", "Comp. 2", "Ultime", "Passif" };

        static string[] MakeNums(string pre, int n)
        {
            var t = new string[n];
            for (int i = 0; i < n; i++) t[i] = pre + i;
            return t;
        }

        // ------------------------------------------------------------------ état

        // Dialogue
        readonly Queue<string> lines = new Queue<string>();
        string speaker;
        System.Action onDialogueDone;
        string choiceTitle;
        string[] choiceOpts;
        System.Action<int> onChoice;
        bool introPlaying;
        int dialogueFrame;
        float typed;                    // nombre de lettres déjà affichées
        string typedSrc, typedText = "";
        int typedN = -1;

        // Notifications (les plus anciennes en premier)
        struct Note { public string text; public float until; public bool tip; }
        readonly Note[] notes = new Note[MaxNotes];
        int noteCount;

        // Mesures de l'écran : échelle, largeur virtuelle, coin haut-gauche de la zone sûre (en pixels), écran entier (en unités virtuelles)
        float s = 1f, vw = 1280f, ox, oy;
        Rect full = new Rect(0, 0, 1280, 720);

        // Manette
        int joyId = NoPointer;
        Vector2 joyOrigin, joyPos, joyHome;

        // Zones du jeu
        Rect rAttack, rDodge, rPotion, rMana, rPortal, rMini, rQuest;
        readonly Rect[] rIcon = new Rect[IconCount];
        readonly bool[] pIcon = new bool[IconCount];
        readonly Texture2D[] uiIcon = new Texture2D[IconCount];
        readonly Rect[] rSkill = new Rect[3];
        readonly Rect[] rPortrait = new Rect[3];
        float topY = 86f;               // hauteur du bandeau de cible / barre de boss
        float bandBottom = 86f;         // bas de ce bandeau quand il est affiché (les notifications se rangent dessous)
        bool pAttack, pDodge, pPotion, pMana, pPortal;
        readonly bool[] pSkill = new bool[3];
        int actionMode;                 // rôle du gros bouton (Act…), recalculé à chaque image
        string actionVerb = "";         // mot du gros bouton près d'un objet à toucher (« Allumer », « Ouvrir », « Lire »)
        string questLine = "";
        bool questMain;
        float nextQuestRefresh;

        // Menus
        int menuHero, menuTab;
        Vector2 scroll;
        Rect listRect;
        float listContentH;
        int dragId = NoPointer;
        Vector2 dragLast;
        float dragTotal;
        bool dragMoved;
        int menuClosedFrame = -1;
        // Menu Compétences : héros affiché, emplacement choisi, compétence montrée dans la fiche
        Actor skHero;
        int skSlot = Database.SlotSkill1, skSel = -1;
        // Textes de la fiche, refaits seulement quand ce qu'ils montrent change
        Actor fHero;
        int fIdx = -1, fLv, fXp, fAtk, fLevel;
        string fLevelText = "", fXpText = "", fBody = "", fCost = "", fNext = "", fP5 = "", fP10 = "";

        // Fenêtre de menu (bêta 0.8)
        float menuOpenAt = -10f;
        readonly float[] portraitTapAt = { -10f, -10f, -10f };
        string bagSel = "";                 // écran Sac : objet du sac dont la bulle est ouverte ("" = aucun)
        int bagWorn = -1;                   // écran Sac : emplacement porté dont la bulle est ouverte (-1 = aucun)
        bool dropArmed;                     // « Jeter » demande une confirmation
        int bagLegSlot = -1;                // écran Sac : emplacement du légendaire que l'objet choisi remplacerait (-1 = aucun)
        float legArmedUntil;                // « Échanger » le légendaire attend un 2e toucher jusqu'à cette heure
        // Barre de boss ou d'élite : sa zone, le monstre montré et l'appui long en cours (bêta 0.13)
        Rect rBand;
        Actor bandFor;
        string bandKey = "", bandForKey = "";
        int bandPressId = NoPointer;
        float bandPressAt;
        readonly List<string> bagIds = new List<string>();
        // Bêta 0.9 : coffre, échoppe, choix de la partie, barre d'élite
        readonly List<string> stashIds = new List<string>();
        string stashNote = "";              // dernière action dans la fenêtre du coffre
        ItemDef stashHover;                 // objet survolé à la souris dans la fenêtre du coffre
        int slotArmed;                      // emplacement dont « Nouvelle partie » attend une confirmation (0 = aucun)
        readonly bool[] slUsed = new bool[Database.SaveSlots];
        readonly string[] slName = new string[Database.SaveSlots], slLine = new string[Database.SaveSlots], slPlace = new string[Database.SaveSlots];
        readonly Texture2D[] slTex = new Texture2D[Database.SaveSlots];
        readonly Color[] slColor = new Color[Database.SaveSlots];
        static readonly string[] SlotTitles = { "Partie 1", "Partie 2", "Partie 3" };
        Actor eliteBarFor;
        string eliteBarText = "";
        readonly Txt tBagCount = new Txt(), tStashCount = new Txt(), tStashBag = new Txt();
        // Textes de la fiche du héros, refaits seulement quand ses chiffres changent
        Actor chHero;
        int chKey;
        string chTitle = "", chWorn = "", chLevel = "";
        readonly string[] chVal = { "", "", "", "", "", "", "" }, chBonus = { "", "", "", "", "", "", "" };
        readonly string[] bagVal = { "", "", "", "", "" };      // écran Sac : vie, attaque, défense, magie, critique
        // Textes de la fiche d'objet
        ItemDef itDef, itWorn;
        string itType = "", itSell = "", itVs = "", itClass = "";
        readonly string[] itCmp = new string[Database.ItemStats];
        readonly bool[] itCmpGood = new bool[Database.ItemStats];
        int itCmpCount;
        // Images des menus (UI/…). Chacune peut manquer : le dessin a alors son repli.
        bool uiReady;
        Texture2D uiFrame, uiCase, uiCaseGold, uiCaseBlue, uiSocket, uiTab, uiTabOn, uiButton, uiButtonOn;
        Texture2D uiBarXp, uiClose, uiSep, uiInfo, uiLock, uiCoin, uiMedal, uiScroll;
        readonly Texture2D[] uiSil = new Texture2D[Database.EquipSlots];
        readonly float[] frameM = { Art.FrameMarginDefault, Art.FrameMarginDefault, Art.FrameMarginDefault, Art.FrameMarginDefault };
        // Couleurs des textes d'une fiche : claires sur le cadre sombre, encre sur le parchemin (voir PrepareUi)
        Color kText = Cream, kDim = Dim, kTitle = Gold, kGood = Good, kBad = Bad;
        Color kMagic = new Color(0.45f, 0.68f, 1f);     // propriétés tirées d'un objet généré, en bleu
        Color[] kRarity = RarityColors;

        // Boutons de menu : ils suivent les mêmes touchers que le jeu (InputBridge), pas les clics simulés par Unity.
        // Un bouton se déclenche quand le doigt se pose ET se relève dessus, sur le même écran (« epoch » inchangé).
        int uiId = NoPointer;
        Vector2 uiStart, uiPos;
        bool uiDown, uiReleased, clickUsed;
        int epoch, pressEpoch = -1;
        Vector2 guiOffset;              // décalage des boutons dessinés dans une liste défilante
        bool clipOn;                    // dans une liste : seuls les boutons visibles répondent
        bool tapOff;                    // une bulle couvre ce qu'on dessine : ces boutons-là ne répondent pas

        // Choix du héros
        int pickIdx, pickPrev = -1, pickDir = 1;    // héros montré, héros qui sort, sens du passage
        float pickT = 1f;                           // avancement du passage (0 à 1)
        float pickTime, pickPrevTime;               // temps écoulé depuis l'arrivée du héros (pivot, respiration, barres)
        float[] pickBar, pickMed;                   // barres de caractéristiques (classe x 4), taille des médaillons
        string[] pickNum;                           // valeurs affichées au bout des barres
        int[] pickNameSize;
        Texture2D[] pickTex, pickSide;              // feuille de repos ; profils immobiles (facultatifs)
        Texture texPickBg;                          // carte floutée (ou la carte d'origine)

        // Fondu, carton de chapitre, fin de chapitre
        float fadeA;
        string cardSmall = "", cardBig = "";
        float cardStart = -100f, cardDur = 1f;
        bool endPending;
        readonly string[] endValues = { "", "", "", "" };
        static readonly string[] EndLabels = { "Temps de jeu", "Niveau du héros", "Monstres vaincus", "Quêtes terminées" };

        // Textes mis en cache
        // Boutons de la barre de combat : compétence 1, compétence 2, emplacement doré, mobilité
        readonly Txt[] tCost = { new Txt(), new Txt(), new Txt(), new Txt() };
        readonly Txt[] tCd = { new Txt(), new Txt(), new Txt(), new Txt() };
        readonly Txt tPotion = new Txt(), tMana = new Txt(), tGold = new Txt(), tTarget = new Txt(), tBossHp = new Txt();
        readonly Txt tVolMusic = new Txt(), tVolSfx = new Txt(), tGoldMenu = new Txt();

        // Styles et textures
        GUIStyle sTitle, sText, sTextMid, sSmall, sTiny, sCenter, sCenterSmall, sBig, sBarNum, sDisc, sDiscBig, sLine, sSkill;
        GUIStyle sBtn, sBtnBig, sTab, sParch, sParchName, sBossName, sNote, sNoteSide, sValue;
        GUIStyle sPickName, sPickSkill, sPickDesc, sPickNum;
        GUIStyle sSkName, sSkInfo, sSkTag, sSkLv;
        GUIStyle sWNameFit;                         // copie de sWName, police réduite pour les noms longs
        GUIStyle sWTitleC, sWName, sWRow, sWLine, sWNum, sWText, sWSmall, sWSmallC, sWBtn, sWTab, sQty, sCellName;
        GUIStyle bxPanel, bxDark, bxGold, bxParch;
        Texture2D texDisc, texRing, texGlow, texDiamond, texTitle, texEnd, texVignette;
        readonly Texture2D[] texArrows = new Texture2D[Art.ArrowSteps];
        bool stylesReady;

        Game g { get { return Game.I; } }

        public bool InDialogue { get { return lines.Count > 0 || choiceOpts != null; } }
        public bool IntroPlaying { get { return introPlaying && InDialogue; } }
        public bool CardShowing { get { return Time.unscaledTime < cardStart + cardDur; } }
        static bool IsPortrait { get { return Screen.height > Screen.width; } }

        /// Vrai quand le gros bouton Attaque sert à parler : un PNJ est à portée de voix et aucun ennemi n'est proche.
        public bool TalkMode { get { return actionMode == ActTalk; } }

        /// Rôle du gros bouton en ce moment (ActAttack, ActTalk, ActChest, ActRevive, ActProp ou ActPick).
        public int ActionMode { get { return actionMode; } }

        /// Vrai quand le jeu doit attendre l'interface (menu, dialogue, écran de fin, téléphone à la verticale).
        public bool Blocking { get { return mode != Mode.Play || InDialogue || endPending || IsPortrait; } }

        void Awake()
        {
            // Aucun GUILayout ici : on évite à Unity un passage de mise en page par image.
            useGUILayout = false;
        }

        // ------------------------------------------------------------------ API utilisée par le jeu

        /// Notification courte. Jusqu'à 3 à l'écran : elles s'empilent, puis s'effacent en fondu.
        public void Toast(string t) { AddNote(t, NoteLife, false); }

        /// Notification importante (ultime débloqué, palier de compétence) : texte doré, durée choisie.
        public void ToastGold(string t, float life) { AddNote(t, life, true); }

        /// Astuce de première fois : reste plus longtemps et se distingue par sa couleur.
        public void Tip(string t) { AddNote(t, TipLife, true); }

        void AddNote(string t, float life, bool tip)
        {
            if (string.IsNullOrEmpty(t)) return;
            float until = Time.unscaledTime + life;
            // Même message que le dernier (bouton martelé) : on prolonge au lieu d'empiler.
            if (noteCount > 0 && notes[noteCount - 1].text == t) { notes[noteCount - 1].until = until; return; }
            if (noteCount == MaxNotes) DropNote(0);
            notes[noteCount].text = t;
            notes[noteCount].until = until;
            notes[noteCount].tip = tip;
            noteCount++;
        }

        void DropNote(int index)
        {
            for (int i = index; i < noteCount - 1; i++) notes[i] = notes[i + 1];
            noteCount--;
            notes[noteCount].text = null;
        }

        public void Say(string who, string[] ls, System.Action done)
        {
            speaker = who;
            dialogueFrame = Time.frameCount;
            lines.Clear();
            foreach (var l in ls) lines.Enqueue(l);
            onDialogueDone = done;
            typed = 0f;
            epoch++;
            DlgReset();                     // chapitre 1 : image de scène et crochet du dialogue précédent oubliés
            if (lines.Count == 0) Advance();
        }

        public void Choose(string title, string[] opts, System.Action<int> cb)
        {
            choiceTitle = title;
            choiceOpts = opts;
            onChoice = cb;
            epoch++;
        }

        public void Intro()
        {
            introPlaying = true;
            Say("Brumeval", new[]
            {
                "Brumeval vit sous la brume depuis toujours. Une lanterne la tient à distance.",
                "Dans la brume rôdent les Échos. Ils parlent avec de la lumière, et personne ne les comprend.",
                "Chaque hiver, deux jeunes passent la Veille : une nuit de garde au phare. Cette année, c'est ton tour.",
                "Mais ce matin, la lanterne s'est éteinte. Seule.",
                "Maëlle l'Ancienne t'attend au nord-ouest du village. Suis la flèche dorée."
            }, () => { introPlaying = false; g.RefreshMarkers(); });
        }

        public void OpenMenu() { OpenMenu(-1); }

        public void OpenMenu(int tab)
        {
            if (Time.frameCount == menuClosedFrame) return;      // la touche qui vient de fermer le menu ne le rouvre pas
            SetMode(Mode.Menu);
            g.Sfx(Feel.SfxUiOpen, "ui");
            if (tab >= 0) menuTab = tab;
            menuTab = Mathf.Clamp(menuTab, 0, Tabs.Length - 1);
            menuHero = Mathf.Clamp(g.leaderIdx, 0, Mathf.Max(0, g.party.Count - 1));
            menuOpenAt = Time.unscaledTime;
            bagSel = "";
            bagWorn = -1;
            dropArmed = false;
            ResetList();
            joyId = NoPointer;
            encReturn = null;
            if (menuTab == TabEnc) EncOnOpen();     // en plein combat : le bestiaire « Autour de toi »
        }

        /// Ouvre la fenêtre du coffre de l'auberge (coffre à gauche, sac à droite).
        public void OpenStash()
        {
            if (Time.frameCount == menuClosedFrame) return;     // la touche qui vient de fermer la fenêtre ne la rouvre pas
            SetMode(Mode.Stash);
            g.Sfx(Feel.SfxUiOpen, "ui");
            stashNote = "";
            stashHover = null;
            ResetList();
            joyId = NoPointer;
        }

        /// Passe à l'écran de jeu (après un chargement, une nouvelle partie, une défaite).
        public void EnterPlay()
        {
            SetMode(Mode.Play);
            joyId = NoPointer;
            nextQuestRefresh = 0f;
        }

        /// Revient à l'écran titre et oublie le dialogue en cours.
        public void EnterTitle()
        {
            SetMode(Mode.Title);
            joyId = NoPointer;
            lines.Clear();
            choiceOpts = null;
            onChoice = null;
            onDialogueDone = null;
            DlgReset();
            ActionProp = null;
            introPlaying = false;
            endPending = false;
            questLine = "";
            actionMode = ActAttack;
        }

        /// Fondu vers le noir (1) ou retour à l'image (0). À utiliser dans une coroutine : yield return hud.Fade(1f);
        public IEnumerator Fade(float to)
        {
            while (!Mathf.Approximately(fadeA, to))
            {
                fadeA = Mathf.MoveTowards(fadeA, to, Mathf.Min(Time.unscaledDeltaTime, 0.05f) / FadeTime);
                yield return null;
            }
        }

        /// Carton de chapitre affiché sur fond noir pendant « seconds » secondes.
        public void ShowCard(string small, string big, float seconds)
        {
            cardSmall = small;
            cardBig = big;
            cardStart = Time.unscaledTime;
            cardDur = Mathf.Max(0.1f, seconds);
        }

        /// Écran de fin de chapitre (appelé par Game.FinishQuest après la sauvegarde).
        public void ShowChapterEnd()
        {
            if (endPending || mode == Mode.ChapterEnd) return;
            StartCoroutine(ChapterEndRoutine());
        }

        IEnumerator ChapterEndRoutine()
        {
            endPending = true;                              // le jeu attend pendant qu'on lit la récompense
            yield return new WaitForSecondsRealtime(EndDelay);
            yield return Fade(1f);
            // Carton de fin sur fond noir, puis l'écran des chiffres de la partie.
            ShowCard(Database.EndTitle, Database.EndCardBig, Database.EndCardTime);
            yield return new WaitForSecondsRealtime(Database.EndCardTime);
            // Chapitre 1 : un second carton annonce la suite.
            ShowCard(Database.EndCard2Small, Database.EndCard2Big, Database.EndCardTime);
            yield return new WaitForSecondsRealtime(Database.EndCardTime);
            endValues[0] = TimeText(g.playTime);
            endValues[1] = g.party.Count > 0 ? g.party[0].level.ToString() : "-";
            endValues[2] = g.kills.ToString();
            endValues[3] = g.QuestsDone() + " / " + Database.Quests.Count;
            SetMode(Mode.ChapterEnd);
            endPending = false;
            yield return Fade(0f);
        }

        /// Temps de jeu en clair : « 1 h 05 min », ou « 12 min 30 s » en dessous d'une heure.
        static string TimeText(float seconds)
        {
            int total = Mathf.FloorToInt(Mathf.Max(0f, seconds));
            int h = total / 3600, m = (total / 60) % 60, sec = total % 60;
            return h > 0 ? h + " h " + m.ToString("00") + " min" : m + " min " + sec.ToString("00") + " s";
        }

        /// Change d'écran. Un toucher commencé sur l'écran précédent ne clique rien sur le nouveau.
        void SetMode(Mode m)
        {
            mode = m;
            epoch++;
        }

        void CloseOverlay()
        {
            ShopClosing();                  // un ré-enchantement payé mais pas choisi garde l'ancienne propriété
            SetMode(Mode.Play);
            g.Sfx(Feel.SfxUiClose, null);
            menuClosedFrame = Time.frameCount;
            nextQuestRefresh = 0f;
            EncAfterClose();                // encyclopédie ouverte depuis un marchand : on y retourne
        }

        void ResetList()
        {
            scroll = Vector2.zero;
            listContentH = 0f;
            listRect = new Rect(0, 0, 0, 0);
            dragId = NoPointer;
            dragMoved = false;
        }

        void Advance()
        {
            // Ligne trop longue pour la fenêtre : on passe d'abord à sa page suivante (HudLangue.cs).
            if (lines.Count > 0 && DlgNextPage())
            {
                typed = 0f;
                epoch++;
                return;
            }
            if (lines.Count > 0) { lines.Dequeue(); DlgForgetLine(); }
            typed = 0f;
            epoch++;
            if (lines.Count > 0) { DlgNextLine(); return; }
            DlgReset();
            var cb = onDialogueDone;
            onDialogueDone = null;
            if (cb != null) cb();
        }

        // Le texte à écrire est celui de la ligne sans ses marques (récit, chant) ; une phrase en glyphes est entière tout de suite.
        bool LineDone { get { return lines.Count == 0 || typed >= DlgText.Length; } }

        // ------------------------------------------------------------------ mesures et zones

        /// Zone sûre de l'écran (encoche, barre d'accueil) convertie en unités virtuelles de hauteur 720.
        void Metrics()
        {
            Rect sa = Screen.safeArea;
            if (sa.width < 16f || sa.height < 16f) sa = new Rect(0f, 0f, Screen.width, Screen.height);
            s = Mathf.Max(0.01f, sa.height / VH);
            vw = sa.width / s;
            ox = sa.x;
            oy = Screen.height - sa.yMax;
            full = new Rect(-ox / s, -oy / s, Screen.width / s, Screen.height / s);
        }

        /// Position écran (pixels, origine en bas à gauche) vers unités virtuelles (origine en haut à gauche de la zone sûre).
        /// C'est l'inverse exact de la matrice utilisée pour dessiner : les zones de toucher tombent sur les boutons.
        Vector2 ToGui(Vector2 screen)
        {
            return new Vector2((screen.x - ox) / s, (Screen.height - screen.y - oy) / s);
        }

        static Rect Around(Vector2 c, float size)
        {
            return new Rect(c.x - size * 0.5f, c.y - size * 0.5f, size, size);
        }

        static Rect Grow(Rect r, float m)
        {
            return new Rect(r.x - m, r.y - m, r.width + m * 2f, r.height + m * 2f);
        }

        static Rect Scaled(Rect r, float k)
        {
            float w = r.width * k, h = r.height * k;
            return new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h);
        }

        /// Test de toucher d'un bouton rond, avec une petite tolérance autour.
        static bool InDisc(Rect r, Vector2 q)
        {
            float rad = r.width * 0.5f + 8f;
            return (q - r.center).sqrMagnitude <= rad * rad;
        }

        void Layout()
        {
            // Portraits d'équipe : un médaillon par héros, plus grand pour celui que l'on contrôle.
            int lead = g != null ? g.leaderIdx : 0;
            float px = 10f;
            for (int i = 0; i < 3; i++)
            {
                float size = i == lead ? PortraitBig : PortraitSmall;
                rPortrait[i] = new Rect(px, PortraitTop + (PortraitBig - size) * MedalAspect * 0.5f, size, size * MedalAspect);
                px += size + PortraitGap;
            }
            float underPortraits = PortraitTop + PortraitBig * MedalAspect + PortraitBarsH;
            rQuest = new Rect(10, underPortraits + 6f, QuestW, QuestH);
            // Icônes rondes en haut à droite (Sac, Compétences, Quêtes, Réglages), la mini-carte juste dessous.
            float ix = vw - IconMargin - (IconBtn * IconCount + IconGap * (IconCount - 1));
            for (int k = 0; k < IconCount; k++) rIcon[k] = new Rect(ix + k * (IconBtn + IconGap), IconTop, IconBtn, IconBtn);
            rMini = new Rect(vw - 172, IconTop + IconBtn + 8f, 162, 91);

            // Pouce droit : l'attaque, la plus grosse, et autour d'elle la mobilité, les deux compétences et,
            // le plus loin du pouce (pas d'appui par erreur), l'emplacement doré de l'ultime.
            var a = new Vector2(vw - 108, VH - 132);
            rAttack = Around(a, 136);
            rDodge = Around(a + new Vector2(-141, 51), 84);
            rSkill[0] = Around(a + new Vector2(-158, -64), 92);
            rSkill[1] = Around(a + new Vector2(-85, -147), 92);
            rSkill[2] = Around(a + new Vector2(24, -168), 92);

            // Bas de l'écran, au centre : potion de soin, potion de mana, parchemin de portail.
            float bx = vw * 0.5f - (ItemBtn * 3f + ItemBtnGap * 2f) * 0.5f;
            rPotion = new Rect(bx, VH - ItemBtn - 14f, ItemBtn, ItemBtn);
            rMana = new Rect(bx + ItemBtn + ItemBtnGap, rPotion.y, ItemBtn, ItemBtn);
            rPortal = new Rect(bx + (ItemBtn + ItemBtnGap) * 2f, rPotion.y, ItemBtn, ItemBtn);
            joyHome = new Vector2(44 + JoyR, VH - 44 - JoyR);
            // Sur un écran étroit (4:3), le bandeau du haut passe sous le suivi de quête.
            topY = vw >= 1180f ? 86f : rQuest.yMax + 8f;
        }

        /// Portrait touché, ou -1. La zone comprend le médaillon et ses jauges.
        int PortraitAt(Vector2 q)
        {
            for (int i = 0; i < g.party.Count && i < 3; i++)
            {
                var r = rPortrait[i];
                if (new Rect(r.x - 2f, 0f, r.width + 4f, r.yMax + PortraitBarsH).Contains(q)) return i;
            }
            return -1;
        }

        /// Prend le contrôle du héros « i » depuis son portrait : petit rebond du médaillon, anneau doré sur le héros.
        void TakeControl(int i)
        {
            int before = g.leaderIdx;
            g.SetLeader(i);
            portraitTapAt[i] = Time.unscaledTime;
            var L = g.Leader;
            if (g.leaderIdx != before && L != null) Fx.Ring(L.Pos, 1.1f, new Color(Gold.r, Gold.g, Gold.b, 0.7f), 0.35f);
        }

        /// Vrai si le point touché « q » est sur le portail ouvert de la carte.
        bool PortalAt(Vector2 q)
        {
            var portal = g.portal;
            var cam = g.Cam;
            if (portal == null || !portal.open || cam == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(portal.Pos.x, portal.Pos.y + 0.9f, 0f));
            return (ToGui(new Vector2(sp.x, sp.y)) - q).sqrMagnitude < PortalTapRadius * PortalTapRadius;
        }

        /// Vrai si le point touché « q » est sur le coffre de la carte.
        bool ChestAt(Vector2 q)
        {
            var chest = g.chest;
            var cam = g.Cam;
            if (chest == null || cam == null) return false;
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(chest.Pos.x, chest.Pos.y + 0.3f, 0f));
            return (ToGui(new Vector2(sp.x, sp.y)) - q).sqrMagnitude < ChestTapRadius * ChestTapRadius;
        }

        /// Clavier dans le menu : I ou C (Sac) et K (Compétences) changent d'onglet, ou referment le menu si
        /// l'onglet est déjà ouvert.
        void MenuKeys()
        {
            int want = -1;
            if (InputBridge.Down(GKey.Bag) || InputBridge.Down(GKey.Character)) want = TabBag;
            else if (InputBridge.Down(GKey.SkillMenu)) want = TabSkills;
            else if (InputBridge.Down(GKey.Codex)) want = TabEnc;
            if (want < 0) return;
            if (want == menuTab) CloseOverlay();
            else SwitchTab(want);
        }

        void SwitchTab(int tab)
        {
            menuTab = Mathf.Clamp(tab, 0, Tabs.Length - 1);
            g.Sfx(Feel.SfxUiTab, null);
            bagSel = "";
            bagWorn = -1;
            dropArmed = false;
            ResetList();
            if (menuTab == TabEnc) EncOnOpen();
        }

        /// Charge une fois les images des menus et prépare celle qui en dérive. Fait hors du dessin de
        /// l'interface : le cadre de portrait troué passe par la carte graphique.
        void PrepareUi()
        {
            uiReady = true;
            uiFrame = Art.UiImage("cadre");
            uiCase = Art.UiImage("case");
            uiCaseGold = Art.UiImage("case_or");
            uiCaseBlue = Art.UiImage("case_bleue");
            uiSocket = Art.UiImage("socle_rond");
            uiTab = Art.UiImage("onglet");
            uiTabOn = Art.UiImage("onglet_actif");
            uiButton = Art.UiImage("bouton");
            uiButtonOn = Art.UiImage("bouton_actif");
            uiBarXp = Art.UiImage("barre_xp");
            uiClose = Art.UiImage("fermer");
            uiSep = Art.UiImage("separateur");
            uiInfo = Art.UiImage("info");
            uiLock = Art.UiImage("cadenas");
            uiCoin = Art.UiImage("piece");
            uiScroll = Art.UiImage("parchemin_portail");
            for (int i = 0; i < IconCount; i++) uiIcon[i] = Art.UiImage(IconImages[i]);
            EncPrepareUi();                 // bêta 0.13 : étoile des légendaires, plaques de l'encyclopédie
            for (int i = 0; i < uiSil.Length; i++)
            {
                // Amulette et anneaux : leur silhouette, sinon l'ancienne silhouette de bijou.
                uiSil[i] = Art.UiImage(Database.EquipSil[i]);
                if (uiSil[i] == null && (i == Database.EqAmulette || i >= Database.EqAnneau)) uiSil[i] = Art.UiImage(Database.EquipSilAlt);
            }
            // Cadre de portrait : son rond intérieur est plein ; on le troue pour voir le visage à travers.
            uiMedal = Art.Masked(Art.UiImage("cadre_portrait"), "ui_portrait_troue", MedalCx, MedalCy, MedalHole, MedalFeather, false);
            if (uiFrame != null)
            {
                // Marges des 9 tranches, jamais plus de 45 % de l'image.
                var m = Art.FrameMargins;
                frameM[0] = Mathf.Min(m[0], uiFrame.width * 0.45f);
                frameM[1] = Mathf.Min(m[1], uiFrame.height * 0.45f);
                frameM[2] = Mathf.Min(m[2], uiFrame.width * 0.45f);
                frameM[3] = Mathf.Min(m[3], uiFrame.height * 0.45f);
            }
            if (uiInfo != null)
            {
                // Les fiches sont sur un parchemin clair : textes à l'encre.
                kText = Ink; kDim = InkDim; kTitle = InkTitle; kGood = InkGood; kBad = InkBad;
                kRarity = InkRarity;
                kMagic = InkRarity[Database.RarMagic];
            }
        }

        /// Où un toucher peut-il saisir la manette ? Fixe : autour de sa base. Flottante : moitié gauche, partie basse.
        bool JoyZone(Vector2 q)
        {
            if (Settings.joyFixed) return (q - joyHome).magnitude < JoyR * 1.6f;
            return q.x < vw * 0.5f && q.y > VH * 0.32f;
        }

        // ------------------------------------------------------------------ entrées (appelé par Game.Update)

        public void Tick()
        {
            Metrics();
            Layout();
            joy = Vector2.zero;
            attackHeld = false;
            pAttack = pDodge = pPotion = pMana = pPortal = false;
            pSkill[0] = pSkill[1] = pSkill[2] = false;
            for (int k = 0; k < IconCount; k++) pIcon[k] = false;
            if (g == null) return;
            if (!uiReady) PrepareUi();

            var ptrs = InputBridge.Pointers;
            TrackUiPointer();
            while (noteCount > 0 && Time.unscaledTime >= notes[0].until) DropNote(0);

            // Le choix du héros reste animé même pendant le fondu de départ.
            if (mode == Mode.ClassPick) AnimateClassPick();

            if (IsPortrait || g.busy || endPending) { joyId = NoPointer; return; }

            if (mode == Mode.ClassPick)
            {
                joyId = NoPointer;
                ClassPickInput();
                return;
            }
            if (mode == Mode.Menu || mode == Mode.Shop || mode == Mode.Options || mode == Mode.Slots || mode == Mode.Stash)
            {
                joyId = NoPointer;
                // L'encyclopédie a deux listes qui défilent côte à côte (la grille et la fiche) : elle suit le doigt elle-même.
                if (mode == Mode.Menu && menuTab == TabEnc)
                {
                    EncTickScroll();
                    Art.ThumbStep();            // vignettes de l'encyclopédie : une par image, hors du dessin
                }
                else TickScroll();
                if (mode == Mode.Menu) MenuKeys();
                if (InputBridge.Down(GKey.Menu))
                {
                    if (mode == Mode.Options || mode == Mode.Slots) SetMode(Mode.Title);
                    else CloseOverlay();
                }
                return;
            }
            if (mode != Mode.Play || !g.started) { joyId = NoPointer; return; }
            if (choiceOpts != null) { joyId = NoPointer; return; }

            if (lines.Count > 0)
            {
                joyId = NoPointer;
                typed += Time.unscaledDeltaTime * TypeSpeed;
                // Le toucher qui a ouvert le dialogue ne doit pas faire passer la première phrase.
                if (Time.frameCount <= dialogueFrame + 1) return;
                bool tap = false;
                for (int n = 0; n < ptrs.Count; n++) if (ptrs[n].began) tap = true;
                if (tap || InputBridge.Down(GKey.Interact) || InputBridge.Down(GKey.Attack))
                {
                    // Premier toucher : toute la phrase. Deuxième toucher : phrase suivante.
                    if (!LineDone) typed = 100000f;
                    else { g.Sfx("ui"); Advance(); }
                }
                return;
            }

            // Le gros bouton change de rôle selon ce qui est à portée : « Parler » près d'un PNJ, « Coffre » près
            // du coffre (le plus proche des deux l'emporte), « Relever » à côté d'un allié K.O. Un ennemi tout
            // près : il attaque (priorité au combat).
            actionMode = ActAttack;
            if (!g.FoeNear(TalkFoeRange))
            {
                var npc = g.TalkTarget();
                var me = g.Leader;
                float npcDist = npc != null && me != null ? (npc.Pos - me.Pos).magnitude : float.MaxValue;
                float chestDist = g.ChestDistance();
                // Objet à toucher (balise, coffre du marais, page) : même bouton, avec son verbe.
                var prop = g.PropTarget();
                float propDist = prop != null && me != null ? (prop.Pos - me.Pos).magnitude : float.MaxValue;
                if (chestDist <= Database.ChestRange && chestDist < npcDist && chestDist <= propDist) actionMode = ActChest;
                else if (prop != null && propDist < npcDist)
                {
                    actionMode = ActProp;
                    actionVerb = prop.def.verb;
                }
                else if (npc != null) actionMode = ActTalk;
                else if (g.ReviveTarget() != null) actionMode = ActRevive;
            }
            // Chapitre 1 : un brasier éteint de la Salle de l'Œil à portée, même en plein combat : le gros bouton
            // devient « Allumer » (c'est tout le combat contre le Veilleur).
            ActionProp = null;
            if (actionMode == ActAttack)
            {
                var bz = g.BrazierTarget();
                if (bz != null)
                {
                    actionMode = ActProp;
                    actionVerb = bz.def.verb;
                    ActionProp = bz;
                }
            }
            // Bêta 0.14 : un objet au sol à portée, hors combat (aucun ennemi à moins de 4 cases, pas de combat
            // de boss) : le bouton devient « Ramasser ». Il passe avant « Parler » : un toucher, et c'est pris.
            g.pickAim = g.ground.Count > 0 && g.PickAllowed() ? g.PickTarget() : null;
            if (g.pickAim != null) actionMode = ActPick;
            if (Time.unscaledTime >= nextQuestRefresh)
            {
                nextQuestRefresh = Time.unscaledTime + 0.3f;
                RefreshQuestLine();
            }

            bool joyAlive = false;
            var L = g.Leader;
            for (int n = 0; n < ptrs.Count; n++)
            {
                var p = ptrs[n];
                Vector2 q = ToGui(p.pos);
                if (p.id == joyId)
                {
                    if (p.ended) joyId = NoPointer;
                    else { joyPos = q; joyAlive = true; }
                    continue;
                }
                // Appui long (0,5 s) sur la barre de boss ou d'élite : sa fiche dans l'encyclopédie. Un toucher
                // bref ne fait rien : un doigt maladroit en plein combat ne met pas le jeu en pause.
                if (p.id == bandPressId && !p.began)
                {
                    if (p.ended || bandKey.Length == 0 || !rBand.Contains(q)) bandPressId = NoPointer;
                    else if (Time.unscaledTime - bandPressAt >= Database.EncLongPress)
                    {
                        bandPressId = NoPointer;
                        OpenEnc("m:" + bandKey);
                        return;
                    }
                    continue;
                }
                if (p.began)
                {
                    if (p.id == pickId) pickId = NoPointer;
                    if (bandKey.Length > 0 && rBand.Contains(q))
                    {
                        bandPressId = p.id;
                        bandPressAt = Time.unscaledTime;
                        continue;
                    }
                    int hero = PortraitAt(q);
                    if (hero >= 0) { g.Sfx("ui"); TakeControl(hero); continue; }
                    // Icônes du haut : chacune ouvre directement sa fenêtre. L'icône Sac rouvre l'Encyclopédie
                    // (qui n'a pas d'icône) quand c'est le dernier onglet consulté.
                    int icon = -1;
                    for (int k = 0; k < IconCount; k++) if (InDisc(rIcon[k], q)) { icon = k; break; }
                    if (icon >= 0) { OpenMenu(IconTabs[icon] == TabBag && menuTab == TabEnc ? TabEnc : IconTabs[icon]); return; }
                    if (questLine.Length > 0 && rQuest.Contains(q)) { OpenMenu(TabQuests); return; }
                    bool used = false;
                    for (int i = 0; i < 3; i++)
                    {
                        if (!InDisc(rSkill[i], q)) continue;
                        // Compétence 1, compétence 2, emplacement doré. La direction sert aux compétences qui se dirigent.
                        if (L != null) L.UseSlot(Database.SlotSkill1 + i, joyAim + InputBridge.KeyboardMove());
                        used = true;
                        break;
                    }
                    if (used) continue;
                    if (InDisc(rDodge, q)) { g.DoMobility(); continue; }
                    if (InDisc(rPotion, q)) { g.UsePotion(); continue; }
                    if (InDisc(rMana, q)) { g.UseManaPotion(); continue; }
                    if (InDisc(rPortal, q)) { g.TryPortal(); continue; }
                    // Le gros bouton parle ou ouvre le coffre quand il y en a un à portée (voir actionMode) ; sinon
                    // il attaque (plus bas). « Relever » : rien à déclencher, il suffit de rester à côté.
                    if (actionMode == ActRevive && InDisc(rAttack, q)) { pAttack = true; continue; }
                    // « Ramasser » : l'objet part dans le sac, la manette n'est pas lâchée (on continue de marcher).
                    if (actionMode == ActPick && InDisc(rAttack, q)) { g.TryPick(); pickId = p.id; pAttack = true; continue; }
                    if (actionMode != ActAttack && InDisc(rAttack, q)) { g.Sfx("ui"); g.DoAction(); joyId = NoPointer; return; }
                    // Tap très bref (posé et levé dans la même image, fréquent sur iPhone) : le coup part quand même.
                    if (InDisc(rAttack, q)) { attackHeld = true; pAttack = true; if (p.ended) continue; }
                    // Toucher le portail ouvert, s'il est à l'écran : on y entre (si le héros est assez près).
                    if (!InDisc(rAttack, q) && PortalAt(q)) { g.TouchPortal(); continue; }
                    // Toucher le coffre : on l'ouvre si le héros est à côté.
                    if (!InDisc(rAttack, q) && ChestAt(q))
                    {
                        if (g.ChestNear()) { OpenStash(); joyId = NoPointer; return; }
                        Toast("Approche-toi du coffre");
                        continue;
                    }
                    if (!InDisc(rAttack, q) && JoyZone(q))
                    {
                        joyId = p.id;
                        joyPos = q;
                        joyAlive = true;
                        if (Settings.joyFixed) joyOrigin = joyHome;
                        else joyOrigin = new Vector2(Mathf.Clamp(q.x, JoyR + 6f, vw - JoyR - 6f), Mathf.Clamp(q.y, JoyR + 6f, VH - JoyR - 6f));
                        continue;
                    }
                }
                if (p.ended)
                {
                    if (p.id == pickId) pickId = NoPointer;
                    continue;
                }
                // Doigt posé : on allume le bouton qu'il couvre ; l'attaque reste active tant qu'on la maintient
                // (sauf le doigt qui vient de ramasser le dernier objet : il ne donne pas un coup dans le vide).
                if (InDisc(rAttack, q)) { attackHeld = actionMode == ActAttack && p.id != pickId; pAttack = true; }
                else if (InDisc(rDodge, q)) pDodge = true;
                else if (InDisc(rPotion, q)) pPotion = true;
                else if (InDisc(rMana, q)) pMana = true;
                else if (InDisc(rPortal, q)) pPortal = true;
                else
                {
                    for (int i = 0; i < 3; i++) if (InDisc(rSkill[i], q)) pSkill[i] = true;
                    for (int k = 0; k < IconCount; k++) if (InDisc(rIcon[k], q)) pIcon[k] = true;
                }
            }
            if (InputBridge.Held(GKey.Attack)) pAttack = true;

            if (!joyAlive) joyId = NoPointer;
            if (joyId != NoPointer)
            {
                Vector2 off = joyPos - joyOrigin;
                // Manette flottante : si le pouce s'éloigne trop, la base le suit (pas besoin de le reposer).
                if (!Settings.joyFixed && off.magnitude > JoyR)
                {
                    joyOrigin = joyPos - off.normalized * JoyR;
                    off = joyPos - joyOrigin;
                }
                Vector2 d = off / JoyTravel;
                d.y = -d.y;
                joy = Vector2.ClampMagnitude(d, 1f);
                if (joy.magnitude < JoyDead) joy = Vector2.zero;
            }
            joyAim = joy;
        }

        /// Suit le toucher qui sert aux boutons de menu : le dernier doigt posé (ou la souris).
        void TrackUiPointer()
        {
            uiReleased = false;
            clickUsed = false;
            var ptrs = InputBridge.Pointers;
            bool seen = false;
            for (int n = 0; n < ptrs.Count; n++)
            {
                var p = ptrs[n];
                Vector2 q = ToGui(p.pos);
                if (p.began)
                {
                    uiId = p.id;
                    uiStart = q;
                    uiDown = true;
                    pressEpoch = epoch;
                    dragMoved = false;          // un nouveau toucher n'hérite pas d'un ancien glissement
                    dragTotal = 0f;
                }
                if (p.id != uiId) continue;
                seen = true;
                uiPos = q;
                if (p.ended)
                {
                    uiDown = false;
                    uiReleased = true;
                    uiId = NoPointer;
                }
            }
            // Toucher perdu sans signal de fin (fenêtre quittée, appel entrant) : on l'oublie, sans clic.
            if (uiDown && !seen) { uiDown = false; uiId = NoPointer; }
        }

        /// Défilement des listes au doigt (menus, boutique) : on glisse dans la liste pour la faire monter ou descendre.
        void TickScroll()
        {
            var ptrs = InputBridge.Pointers;
            for (int n = 0; n < ptrs.Count; n++)
            {
                var p = ptrs[n];
                Vector2 q = ToGui(p.pos);
                if (p.began)
                {
                    dragId = listRect.Contains(q) ? p.id : NoPointer;
                    dragLast = q;
                    dragTotal = 0f;
                    dragMoved = false;
                    continue;
                }
                if (p.id != dragId) continue;
                float dy = q.y - dragLast.y;
                dragLast = q;
                dragTotal += Mathf.Abs(dy);
                if (dragTotal > DragStart) dragMoved = true;
                if (dragMoved) scroll.y -= dy;
                if (p.ended) dragId = NoPointer;
            }
        }

        void RefreshQuestLine()
        {
            var q = g.TrackedQuest();
            if (q != null)
            {
                questMain = q.main;
                // Bêta 0.15c : objectif atteint, quête pas encore rendue : on dit à qui la rendre, pas « (1/1) ».
                string back = g.TurnInName(q);
                questLine = back.Length > 0 ? q.title + " : voir " + back : q.title + g.Progress(q);
                return;
            }
            // Rien en cours : on indique à qui parler pour la suite de l'histoire.
            var next = g.NextMainOffer();
            if (next == null) { questLine = ""; return; }
            NpcDef who;
            questMain = true;
            questLine = Database.Npcs.TryGetValue(next.giver, out who) ? "Parler à " + who.name : next.title;
        }

        // ------------------------------------------------------------------ styles et petits outils de dessin

        /// Donne à tous les états d'un style (survol, appui, sélection…) le fond et la couleur de l'état normal.
        /// Sans cela, un texte ou un cadre change d'aspect dès que le pointeur passe dessus ; or sur iPhone,
        /// chaque toucher déplace ce pointeur.
        static void SameStates(GUIStyle st)
        {
            var bg = st.normal.background;
            var c = st.normal.textColor;
            st.hover.background = bg; st.hover.textColor = c;
            st.active.background = bg; st.active.textColor = c;
            st.focused.background = bg; st.focused.textColor = c;
            st.onNormal.background = bg; st.onNormal.textColor = c;
            st.onHover.background = bg; st.onHover.textColor = c;
            st.onActive.background = bg; st.onActive.textColor = c;
            st.onFocused.background = bg; st.onFocused.textColor = c;
        }

        static GUIStyle TextStyle(int size, TextAnchor anchor, Color color, bool wrap)
        {
            // Style neuf (et non une copie du style par défaut d'Unity, qui a ses propres couleurs de survol).
            var st = new GUIStyle { fontSize = size, alignment = anchor, wordWrap = wrap, richText = false };
            st.padding = new RectOffset(3, 3, 2, 2);
            st.normal.textColor = color;
            SameStates(st);
            return st;
        }

        static GUIStyle BoxStyle(Texture2D tex)
        {
            var st = new GUIStyle();
            st.normal.background = tex;
            st.border = new RectOffset(14, 14, 14, 14);
            SameStates(st);
            return st;
        }

        static GUIStyle ButtonStyle(Texture2D up, Texture2D down, int size)
        {
            var st = new GUIStyle();
            st.normal.background = up;
            st.border = new RectOffset(14, 14, 14, 14);
            st.padding = new RectOffset(10, 10, 6, 6);
            st.alignment = TextAnchor.MiddleCenter;
            st.fontSize = size;
            st.wordWrap = true;
            st.clipping = TextClipping.Clip;
            st.normal.textColor = new Color(0.95f, 0.93f, 0.86f);
            SameStates(st);
            // Seul l'état enfoncé diffère ; c'est Btn qui décide quand l'afficher.
            st.active.background = down;
            st.active.textColor = Color.white;
            st.onActive.background = down;
            st.onActive.textColor = Color.white;
            return st;
        }

        void BuildStyles()
        {
            texDisc = Art.UiDisc;
            texRing = Art.UiRing;
            for (int i = 0; i < texArrows.Length; i++) texArrows[i] = Art.UiArrow(i);
            texDiamond = Art.UiDiamond;
            texGlow = Art.UiGlow;
            texTitle = Art.Texture("carte_brumeval");
            // Fond de l'écran de fin : l'image de fin du chapitre si elle est là, sinon le Marais, sinon la Lisière.
            texEnd = Art.Texture(Database.EndPicture);
            if (texEnd == null) texEnd = Art.Texture("carte_marais");
            if (texEnd == null) texEnd = Art.Texture("carte_lisiere");

            var light = new Color(0.92f, 0.92f, 0.96f);
            var ink = new Color(0.22f, 0.14f, 0.08f);
            sText = TextStyle(24, TextAnchor.UpperLeft, light, true);
            sTextMid = TextStyle(24, TextAnchor.MiddleLeft, light, true);
            sSmall = TextStyle(18, TextAnchor.UpperLeft, light, true);
            sTiny = TextStyle(15, TextAnchor.MiddleLeft, light, false);
            sTiny.clipping = TextClipping.Clip;
            sLine = TextStyle(17, TextAnchor.MiddleLeft, light, false);
            sLine.clipping = TextClipping.Clip;
            sCenter = TextStyle(24, TextAnchor.MiddleCenter, light, true);
            sCenterSmall = TextStyle(17, TextAnchor.MiddleCenter, light, true);
            sBig = TextStyle(34, TextAnchor.MiddleCenter, light, true);
            sNote = TextStyle(19, TextAnchor.MiddleCenter, light, true);
            sNote.clipping = TextClipping.Clip;
            // En jeu, les notifications se rangent à gauche sous le suivi de quête, en petit : le centre reste libre.
            sNoteSide = TextStyle(15, TextAnchor.MiddleLeft, light, true);
            sNoteSide.clipping = TextClipping.Clip;
            sNoteSide.wordWrap = true;
            sBarNum = TextStyle(14, TextAnchor.MiddleCenter, Color.white, false);
            sBarNum.fontStyle = FontStyle.Bold;
            sBarNum.clipping = TextClipping.Overflow;
            sDisc = TextStyle(15, TextAnchor.MiddleCenter, Color.white, true);
            sDisc.clipping = TextClipping.Overflow;
            sSkill = TextStyle(15, TextAnchor.MiddleCenter, Color.white, false);     // lignes préparées par SkillLabel
            sSkill.clipping = TextClipping.Overflow;
            sDiscBig = TextStyle(22, TextAnchor.MiddleCenter, Color.white, false);
            sDiscBig.fontStyle = FontStyle.Bold;
            sDiscBig.clipping = TextClipping.Overflow;
            sTitle = TextStyle(58, TextAnchor.MiddleCenter, Gold, false);
            sTitle.fontStyle = FontStyle.Bold;
            sTitle.clipping = TextClipping.Overflow;
            sValue = TextStyle(34, TextAnchor.MiddleCenter, Gold, false);
            sValue.fontStyle = FontStyle.Bold;
            sBossName = TextStyle(22, TextAnchor.MiddleCenter, Gold, false);
            sBossName.fontStyle = FontStyle.Bold;
            sParch = TextStyle(26, TextAnchor.UpperLeft, ink, true);
            sParch.richText = true;         // la partie pas encore « écrite » de la phrase est rendue transparente
            sParchName = TextStyle(26, TextAnchor.MiddleLeft, new Color(0.42f, 0.26f, 0.12f), false);
            sParchName.fontStyle = FontStyle.Bold;
            sPickName = TextStyle(40, TextAnchor.MiddleLeft, Gold, false);
            sPickName.fontStyle = FontStyle.Bold;
            sPickName.clipping = TextClipping.Overflow;
            sPickSkill = TextStyle(19, TextAnchor.MiddleLeft, light, false);
            sPickSkill.fontStyle = FontStyle.Bold;
            sPickSkill.clipping = TextClipping.Clip;
            sPickDesc = TextStyle(15, TextAnchor.UpperLeft, new Color(0.78f, 0.80f, 0.86f), true);
            sPickDesc.clipping = TextClipping.Clip;
            sPickNum = TextStyle(17, TextAnchor.MiddleRight, light, false);
            sSkName = TextStyle(20, TextAnchor.MiddleLeft, light, false);
            sSkName.fontStyle = FontStyle.Bold;
            sSkName.clipping = TextClipping.Clip;
            sSkInfo = TextStyle(17, TextAnchor.UpperLeft, new Color(0.8f, 0.82f, 0.88f), true);
            sSkInfo.clipping = TextClipping.Clip;
            sSkTag = TextStyle(15, TextAnchor.MiddleLeft, light, false);
            sSkTag.fontStyle = FontStyle.Bold;
            sSkTag.clipping = TextClipping.Clip;
            sSkLv = TextStyle(18, TextAnchor.MiddleRight, Gold, false);
            sSkLv.fontStyle = FontStyle.Bold;

            // --- Fenêtres de menu (bêta 0.8). Styles blancs : la couleur est donnée au moment du dessin, pour
            // servir aussi bien sur le cadre sombre (texte clair) que sur le parchemin des fiches (encre).
            sWTitleC = TextStyle(22, TextAnchor.MiddleCenter, Gold, false);
            sWTitleC.fontStyle = FontStyle.Bold;
            sWTitleC.clipping = TextClipping.Clip;
            sWName = TextStyle(21, TextAnchor.MiddleLeft, Color.white, false);
            sWName.fontStyle = FontStyle.Bold;
            sWName.clipping = TextClipping.Clip;
            sWRow = TextStyle(18, TextAnchor.MiddleLeft, Color.white, false);
            sWRow.clipping = TextClipping.Clip;
            sWLine = TextStyle(15, TextAnchor.MiddleLeft, Color.white, false);
            sWLine.clipping = TextClipping.Clip;
            sWNum = TextStyle(16, TextAnchor.MiddleRight, Color.white, false);
            sWNum.fontStyle = FontStyle.Bold;
            sWText = TextStyle(17, TextAnchor.UpperLeft, Color.white, true);
            sWText.clipping = TextClipping.Clip;
            sWSmall = TextStyle(15, TextAnchor.UpperLeft, Color.white, true);
            sWSmall.clipping = TextClipping.Clip;
            sWSmallC = TextStyle(14, TextAnchor.MiddleCenter, Color.white, false);
            sWSmallC.clipping = TextClipping.Clip;
            sWBtn = TextStyle(19, TextAnchor.MiddleCenter, Color.white, false);
            sWBtn.fontStyle = FontStyle.Bold;
            sWBtn.clipping = TextClipping.Clip;
            sWTab = TextStyle(17, TextAnchor.MiddleCenter, Color.white, false);
            sWTab.fontStyle = FontStyle.Bold;
            sWTab.clipping = TextClipping.Clip;
            sQty = TextStyle(15, TextAnchor.LowerRight, Color.white, false);
            sQty.fontStyle = FontStyle.Bold;
            sCellName = TextStyle(14, TextAnchor.MiddleCenter, Color.white, true);
            sCellName.clipping = TextClipping.Clip;

            var border = new Color(0.62f, 0.58f, 0.46f, 0.9f);
            bxPanel = BoxStyle(Art.UiBox("panneau", new Color(0.04f, 0.05f, 0.10f, 0.78f), border));
            bxDark = BoxStyle(Art.UiBox("sombre", new Color(0.07f, 0.08f, 0.13f, 0.94f), new Color(0.35f, 0.36f, 0.44f, 0.95f)));
            bxGold = BoxStyle(Art.UiBox("contour_or", new Color(1f, 0.85f, 0.4f, 0f), new Color(1f, 0.85f, 0.4f, 1f)));
            bxParch = BoxStyle(Art.UiBox("parchemin", new Color(0.87f, 0.78f, 0.59f, 1f), new Color(0.45f, 0.30f, 0.15f, 1f)));
            var up = Art.UiBox("bouton", new Color(0.15f, 0.18f, 0.27f, 0.97f), new Color(0.80f, 0.74f, 0.55f, 1f));
            var down = Art.UiBox("bouton_enfonce", new Color(0.36f, 0.41f, 0.54f, 1f), new Color(1f, 0.95f, 0.75f, 1f));
            sBtn = ButtonStyle(up, down, 24);
            sBtnBig = ButtonStyle(up, down, 28);
            sBtnBig.fontStyle = FontStyle.Bold;
            sTab = ButtonStyle(up, down, 19);
            stylesReady = true;
        }

        static void Panel(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Tint(Texture tex, Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, tex);
            GUI.color = old;
        }

        static void Box(Rect r, GUIStyle st)
        {
            // Dessin direct, toujours dans l'état normal : la position du pointeur n'y change rien.
            if (Event.current.type == EventType.Repaint) st.Draw(r, GUIContent.none, false, false, false, false);
        }

        static void Bar(Rect r, float ratio, Color c)
        {
            Panel(r, new Color(0, 0, 0, 0.65f));
            Panel(new Rect(r.x, r.y, r.width * Mathf.Clamp01(ratio), r.height), c);
        }

        /// Texte avec une ombre, pour rester lisible sur le décor.
        static void Shadow(Rect r, string t, GUIStyle st)
        {
            var old = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, old.a * 0.75f);
            GUI.Label(new Rect(r.x + 2f, r.y + 2f, r.width, r.height), t, st);
            GUI.color = old;
            GUI.Label(r, t, st);
        }

        /// Vrai si le toucher suivi a commencé sur « r » et s'y trouve encore (même écran, sans glissement).
        bool Over(Rect r)
        {
            if (tapOff) return false;
            var hit = new Rect(r.x + guiOffset.x, r.y + guiOffset.y, r.width, r.height);
            return pressEpoch == epoch && !dragMoved && hit.Contains(uiStart) && hit.Contains(uiPos)
                   && (!clipOn || listRect.Contains(uiPos));
        }

        /// Zone touchable sans dessin (médaillon, flèche ronde) : vrai quand le doigt se pose puis se relève dessus.
        bool Tap(Rect r)
        {
            if (Event.current.type != EventType.Repaint) return false;
            if (!Over(r) || !uiReleased || clickUsed || g.busy) return false;
            clickUsed = true;               // un toucher = un seul bouton
            g.Sfx("ui");
            return true;
        }

        /// Bouton de menu : rend vrai quand le doigt (ou la souris) se pose puis se relève dessus.
        /// Joue le bruitage d'interface. Inactif pendant un fondu ou après un glissement dans une liste.
        bool Btn(Rect r, string label, GUIStyle st = null)
        {
            if (Event.current.type != EventType.Repaint) return false;
            if (st == null) st = sBtn;
            st.Draw(r, label, false, Over(r) && uiDown, false, false);
            return Tap(r);
        }

        /// Départ rapide puis arrivée en douceur (0 à 1).
        static float EaseOut(float t)
        {
            t = 1f - Mathf.Clamp01(t);
            return 1f - t * t * t;
        }

        /// Flèche qui pointe dans la direction « dir », donnée en coordonnées d'écran (x vers la droite, y vers le BAS).
        /// On choisit parmi des flèches déjà tournées (une tous les 15 degrés) : pas de rotation à l'affichage.
        void DrawArrow(Vector2 center, float size, Vector2 dir, Color c)
        {
            if (dir.sqrMagnitude < 0.0001f) return;
            // -dir.y : les flèches sont rangées en tournant vers le haut de l'écran.
            float turn = Mathf.Atan2(-dir.y, dir.x) / (2f * Mathf.PI);
            int step = Mathf.RoundToInt(turn * Art.ArrowSteps);
            step = ((step % Art.ArrowSteps) + Art.ArrowSteps) % Art.ArrowSteps;
            Tint(texArrows[step], new Rect(center.x - size * 0.5f, center.y - size * 0.5f, size, size), c);
        }

        /// Nom d'une compétence pour son bouton rond : coupé aux espaces seulement, jamais au milieu d'un mot ;
        /// si un mot est trop long, c'est la police qui rétrécit. Calculé une fois par compétence.
        static void SkillLabel(SkillDef sk)
        {
            const int perLine = 9;              // lettres par ligne à la taille normale (15)
            string[] words = sk.name.Split(' ');
            string text = "", line = "";
            int longest = 0;
            foreach (var w in words)
            {
                if (line.Length > 0 && line.Length + 1 + w.Length > perLine)
                {
                    text += line + "\n";
                    longest = Mathf.Max(longest, line.Length);
                    line = w;
                }
                else line = line.Length > 0 ? line + " " + w : w;
            }
            text += line;
            longest = Mathf.Max(longest, line.Length);
            sk.hudLabel = text;
            sk.hudSize = longest <= perLine ? 15 : Mathf.Max(14, Mathf.FloorToInt(15f * perLine / longest));
        }

        /// Bouton rond du jeu : disque teinté, contour clair, état enfoncé (plus clair et un peu réduit),
        /// recharge en remplissage sombre qui se vide vers le bas.
        void Disc(Rect r, Color col, bool pressed, bool disabled, float cooldown01)
        {
            if (pressed) r = Scaled(r, 0.93f);
            Color fill = disabled ? new Color(0.22f, 0.22f, 0.26f, 0.6f) : new Color(col.r * 0.55f, col.g * 0.55f, col.b * 0.55f, 0.82f);
            if (pressed) fill = Color.Lerp(fill, Color.white, 0.4f);
            Tint(texDisc, r, fill);
            if (cooldown01 > 0.001f)
            {
                float h = r.height * Mathf.Clamp01(cooldown01);
                GUI.BeginGroup(new Rect(r.x, r.yMax - h, r.width, h));
                Tint(texDisc, new Rect(0f, h - r.height, r.width, r.height), new Color(0f, 0f, 0f, 0.62f));
                GUI.EndGroup();
            }
            Tint(texRing, r, pressed ? Color.white : new Color(1f, 1f, 1f, disabled ? 0.35f : 0.8f));
        }

        /// Image de fond qui couvre tout l'écran (carte peinte), avec un zoom très lent, puis un voile sombre.
        void DrawBackdrop(Texture tex, float dark)
        {
            Panel(full, new Color(0.03f, 0.04f, 0.07f, 1f));
            if (tex != null)
            {
                float zoom = 1.07f + 0.05f * Mathf.Sin(Time.unscaledTime * 0.11f);
                const float ta = 16f / 9f;         // cartes peintes en 16:9, même si Unity en a changé la taille à l'import
                float w = full.width, h = w / ta;
                if (h < full.height) { h = full.height; w = h * ta; }
                w *= zoom;
                h *= zoom;
                GUI.DrawTexture(new Rect(full.center.x - w * 0.5f, full.center.y - h * 0.5f, w, h), tex);
            }
            Panel(full, new Color(0.02f, 0.03f, 0.06f, dark));
        }

        // ------------------------------------------------------------------ dessin

        void OnGUI()
        {
            if (g == null) return;
            if (!stylesReady) BuildStyles();
            Metrics();
            var ev = Event.current;

            if (IsPortrait) { DrawRotate(); return; }
            guiOffset = Vector2.zero;
            clipOn = false;
            tapOff = false;

            GUI.matrix = Matrix4x4.TRS(new Vector3(ox, oy, 0f), Quaternion.identity, new Vector3(s, s, 1f));

            // Seuls le dessin et la molette (listes) nous intéressent : les boutons lisent les touchers eux-mêmes.
            if (ev.type != EventType.Repaint && ev.type != EventType.ScrollWheel) return;

            bool repaint = ev.type == EventType.Repaint;
            switch (mode)
            {
                case Mode.Title: DrawTitle(); break;
                case Mode.ClassPick: DrawClassPick(); break;
                case Mode.Play: if (repaint) DrawHud(); break;
                case Mode.Menu: DrawMenu(); break;
                case Mode.Shop: DrawShop(); break;
                case Mode.Options: DrawOptionsScreen(); break;
                case Mode.ChapterEnd: DrawChapterEnd(); break;
                case Mode.Slots: DrawSlots(); break;
                case Mode.Stash: DrawStash(); break;
            }
            if (InDialogue) DrawDialogue();

            if (repaint)
            {
                DrawNotes();
                if (fadeA > 0.001f) Panel(full, new Color(0f, 0f, 0f, fadeA));
                if (CardShowing) DrawCard();
            }
        }

        void DrawRotate()
        {
            if (Event.current.type != EventType.Repaint) return;
            float k = Mathf.Max(0.01f, Screen.width / 720f);
            GUI.matrix = Matrix4x4.Scale(new Vector3(k, k, 1f));
            float h = Screen.height / k;
            Panel(new Rect(0, 0, 720, h), new Color(0.03f, 0.04f, 0.07f, 1f));
            string msg = Application.isMobilePlatform
                ? "Tourne ton téléphone\nà l'horizontale pour jouer."
                : "Élargis la fenêtre pour jouer :\nle jeu s'affiche à l'horizontale.";
            GUI.Label(new Rect(40, h * 0.5f - 140, 640, 280), msg, sBig);
        }

        void DrawTitle()
        {
            DrawBackdrop(texTitle, 0.55f);
            Shadow(new Rect(0, 110, vw, 90), Database.GameTitle, sTitle);
            Shadow(new Rect(40, 204, vw - 80, 70), Database.GameSubtitle, sCenter);

            // Bêta 0.9 : « Jouer » mène au choix de la partie (3 emplacements : Continuer ou Nouvelle partie).
            float bw = 360f, x = vw * 0.5f - bw * 0.5f, y = 330f;
            if (Btn(new Rect(x, y, bw, 76), "Jouer", sBtnBig)) OpenSlots();
            y += 92f;
            if (Btn(new Rect(x, y, bw, 72), "Options")) SetMode(Mode.Options);

            // L'aide clavier n'a de sens que sur ordinateur.
            if (!Application.isMobilePlatform)
                GUI.Label(new Rect(20, VH - 88, vw - 40, 52), "Clavier : ZQSD ou flèches · Espace attaque · Maj mobilité · 1-2 compétences · 3 ultime · R potion · T portail · E parler · Tab héros · I ou C sac · K compétences · L encyclopédie · Échap réglages", sCenterSmall);
            GUI.Label(new Rect(20, VH - 36, vw - 40, 28), Database.Version, sCenterSmall);
        }

        // ------------------------------------------------------------------ choix du héros

        void OpenClassPick()
        {
            SetMode(Mode.ClassPick);
            pickIdx = Mathf.Clamp(pickIdx, 0, Database.Classes.Count - 1);
            pickPrev = -1;
            pickT = 1f;
            pickTime = 0f;
        }

        static float PickStat(ClassDef c, int k)
        {
            switch (k)
            {
                case 0: return c.hp;
                case 1: return c.atk;
                case 2: return c.def;
                default: return c.mp;       // Magie = PM de base
            }
        }

        /// Prépare une fois ce que l'écran affiche pour chaque classe : barres comparées entre les classes
        /// (la plus faible à 20 %, la plus forte à 100 %), valeurs en chiffres, taille du nom, image.
        void BuildPickData()
        {
            int n = Database.Classes.Count;
            pickBar = new float[n * PickStats];
            pickNum = new string[n * PickStats];
            pickNameSize = new int[n];
            pickTex = new Texture2D[n];
            pickSide = new Texture2D[n];
            pickMed = new float[n];
            for (int k = 0; k < PickStats; k++)
            {
                float min = float.MaxValue, max = float.MinValue;
                for (int i = 0; i < n; i++)
                {
                    float v = PickStat(Database.Classes[i], k);
                    min = Mathf.Min(min, v);
                    max = Mathf.Max(max, v);
                }
                for (int i = 0; i < n; i++)
                {
                    float v = PickStat(Database.Classes[i], k);
                    float t = max - min > 0.001f ? (v - min) / (max - min) : 1f;
                    pickBar[i * PickStats + k] = PickBarFloor + (1f - PickBarFloor) * t;
                    pickNum[i * PickStats + k] = Mathf.RoundToInt(v).ToString();
                }
            }
            for (int i = 0; i < n; i++)
            {
                var c = Database.Classes[i];
                pickNameSize[i] = c.name.Length <= 12 ? 40 : 30;      // « Chasseur de l'ombre » doit tenir sur une ligne
                pickTex[i] = Art.Texture("heros_" + c.id);
                pickSide[i] = Art.Texture("heros_" + c.id + "_profil");     // facultatif : profils pieds joints
            }
        }

        /// Passe au héros « i » (la liste boucle). « dir » : +1 si le nouveau arrive par la droite, -1 par la gauche.
        void PickClass(int i, int dir)
        {
            int n = Database.Classes.Count;
            i = ((i % n) + n) % n;
            if (i == pickIdx) return;
            pickPrev = pickIdx;
            pickPrevTime = pickTime;        // le héros qui sort garde sa pose
            pickIdx = i;
            pickDir = dir;
            pickT = 0f;
            pickTime = 0f;
        }

        /// Animations de l'écran (appelé à chaque image par Tick, hors du dessin).
        void AnimateClassPick()
        {
            if (pickMed == null || pickMed.Length != Database.Classes.Count) BuildPickData();
            pickIdx = Mathf.Clamp(pickIdx, 0, pickMed.Length - 1);
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            pickTime += dt;
            pickT = Mathf.MoveTowards(pickT, 1f, dt / PickSwapTime);
            for (int i = 0; i < pickMed.Length; i++)
                pickMed[i] = Mathf.MoveTowards(pickMed[i], i == pickIdx ? 1f : 0f, dt / PickMedTime);
            // Carte floutée : fabriquée ici et non pendant le dessin (elle se calcule sur la carte graphique).
            texPickBg = Art.Blurred("carte_brumeval");
        }

        /// Glissement du doigt et clavier (flèches, Entrée, Échap). Les boutons et médaillons se lisent au dessin.
        void ClassPickInput()
        {
            if (pressEpoch == epoch && (uiDown || uiReleased))
            {
                float dx = uiPos.x - uiStart.x, dy = uiPos.y - uiStart.y;
                if (Mathf.Abs(dx) > PickSwipe && Mathf.Abs(dx) > Mathf.Abs(dy) * 1.5f)
                {
                    dragMoved = true;       // ce toucher est un glissement : il ne cliquera aucun bouton en se relevant
                    if (uiReleased)
                    {
                        // Doigt vers la gauche : héros suivant, qui arrive par la droite.
                        int dir = dx < 0f ? 1 : -1;
                        g.Sfx("ui");
                        PickClass(pickIdx + dir, dir);
                    }
                }
            }
            if (InputBridge.Down(GKey.Right)) { g.Sfx("ui"); PickClass(pickIdx + 1, 1); }
            if (InputBridge.Down(GKey.Left)) { g.Sfx("ui"); PickClass(pickIdx - 1, -1); }
            if (InputBridge.Down(GKey.Interact)) { g.Sfx("ui"); g.NewGame(Database.Classes[pickIdx]); }
            else if (InputBridge.Down(GKey.Menu)) OpenSlots();
        }

        void DrawClassPick()
        {
            if (Event.current.type != EventType.Repaint) return;
            if (pickMed == null || pickMed.Length != Database.Classes.Count) BuildPickData();
            int n = pickMed.Length;
            pickIdx = Mathf.Clamp(pickIdx, 0, n - 1);
            var c = Database.Classes[pickIdx];
            bool swapping = pickT < 1f && pickPrev >= 0 && pickPrev < n;
            float e = EaseOut(pickT);
            var old = GUI.color;

            DrawBackdrop(texPickBg != null ? texPickBg : texTitle, PickDark);

            // --- Mise en page : panneau à droite, scène du héros à gauche, médaillons sous la scène.
            const float m = 16f;
            float pw = Mathf.Clamp(vw * 0.40f, 420f, 560f);
            var panel = new Rect(vw - m - pw, 14f, pw, VH - 28f);
            float sx0 = m, sx1 = panel.x - m;
            float sw = Mathf.Max(120f, sx1 - sx0), scx = sx0 + sw * 0.5f;
            float hs = Mathf.Min(PickHeroSize, sw - 8f);
            float feetY = VH - 152f;                      // bas de l'image du héros
            var heart = new Vector2(scx, feetY - hs * 0.5f);

            // --- Halo derrière le héros : lumière chaude, puis lueur à la couleur de la classe.
            Color glow = swapping ? Color.Lerp(Database.Classes[pickPrev].color, c.color, e) : c.color;
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 1.3f);
            Tint(texGlow, Around(heart, hs * 2.1f), new Color(1f, 0.93f, 0.78f, 0.20f + 0.06f * pulse));
            Tint(texGlow, Around(heart, hs * 1.45f), new Color(glow.r, glow.g, glow.b, 0.40f + 0.08f * pulse));

            // Poussières de lumière qui montent lentement (positions tirées de l'heure : rien à retenir).
            for (int i = 0; i < PickMotes; i++)
            {
                float seed = i * 0.618034f;
                float life = Mathf.Repeat(Time.unscaledTime * (0.05f + 0.03f * Mathf.Repeat(seed * 7f, 1f)) + seed, 1f);
                float px = scx + (Mathf.Repeat(seed * 13f, 1f) - 0.5f) * hs * 1.3f + Mathf.Sin(Time.unscaledTime * 0.7f + i) * 10f;
                float py = feetY - life * hs * 1.05f;
                float size = 6f + 8f * Mathf.Repeat(seed * 29f, 1f);
                Tint(texGlow, Around(new Vector2(px, py), size), new Color(1f, 0.92f, 0.7f, Mathf.Sin(life * Mathf.PI) * 0.55f));
            }

            // --- Socle : ombre, lueur et anneau aplatis sous les pieds.
            float sy = feetY - hs * 0.055f;
            Tint(texGlow, new Rect(scx - hs * 0.42f, sy - hs * 0.085f, hs * 0.84f, hs * 0.17f), new Color(0f, 0f, 0f, 0.85f));
            Tint(texGlow, new Rect(scx - hs * 0.36f, sy - hs * 0.06f, hs * 0.72f, hs * 0.12f), new Color(glow.r, glow.g, glow.b, 0.45f));
            Tint(texRing, new Rect(scx - hs * 0.34f, sy - hs * 0.075f, hs * 0.68f, hs * 0.15f), new Color(glow.r, glow.g, glow.b, 0.85f));

            // --- Le héros en grand. Pendant un passage : l'ancien sort d'un côté, le nouveau entre de l'autre.
            if (swapping) DrawPickHero(pickPrev, scx - pickDir * PickSlide * e, feetY, hs, 1f - e, pickPrevTime);
            DrawPickHero(pickIdx, scx + (swapping ? pickDir * PickSlide * (1f - e) : 0f), feetY, hs, swapping ? e : 1f, pickTime);

            // --- Flèches de chaque côté du héros
            float ay = feetY - hs * 0.45f - 32f;
            if (RoundArrow(new Rect(sx0 + 2f, ay, 64f, 64f), Art.ArrowSteps / 2)) PickClass(pickIdx - 1, -1);
            if (RoundArrow(new Rect(sx1 - 66f, ay, 64f, 64f), 0)) PickClass(pickIdx + 1, 1);

            // --- Médaillons : un par classe, le choisi plus grand et doré.
            float pitch = Mathf.Min(PickMedPitch, sw / (n + 0.3f));
            float mx0 = scx - pitch * n * 0.5f, my = VH - 70f;
            for (int i = 0; i < n; i++)
            {
                var cc = Database.Classes[i];
                float k = pickMed[i];
                k = k * k * (3f - 2f * k);
                var hit = new Rect(mx0 + pitch * i, my - pitch * 0.62f, pitch, pitch * 1.24f);
                float size = pitch * Mathf.Lerp(0.76f, 0.98f, k) * (Over(hit) && uiDown ? 0.93f : 1f);
                var r = Around(new Vector2(mx0 + pitch * (i + 0.5f), my - 8f * k), size);
                if (k > 0.01f) Tint(texGlow, Scaled(r, 1.7f), new Color(Gold.r, Gold.g, Gold.b, 0.55f * k));
                Tint(texDisc, r, new Color(cc.color.r * 0.22f + 0.03f, cc.color.g * 0.22f + 0.03f, cc.color.b * 0.22f + 0.05f, 0.96f));
                if (pickTex[i] != null)
                {
                    // Le visage tient dans le rond : rien ne dépasse du contour.
                    float shade = Mathf.Lerp(0.7f, 1f, k);
                    GUI.color = new Color(shade, shade, shade, 1f);
                    GUI.DrawTextureWithTexCoords(Scaled(r, 0.78f), pickTex[i], FaceCrop);
                    GUI.color = old;
                }
                else Tint(texDisc, Scaled(r, 0.6f), cc.color);
                Tint(texRing, r, Color.Lerp(cc.color, Gold, k));
                if (k > 0.01f) Tint(texRing, Scaled(r, 1.09f), new Color(Gold.r, Gold.g, Gold.b, k));
                if (Tap(hit) && i != pickIdx) PickClass(i, i > pickIdx ? 1 : -1);
            }

            // --- Haut de l'écran
            // Sur un écran étroit (4:3), le titre passe en plus petit pour tenir sur une ligne.
            float titleW = Mathf.Max(60f, sx1 - 176f);
            Shadow(new Rect(176f, 10f, titleW, 64f), "Choisis ton héros", titleW < 400f ? sCenter : sBig);
            if (!Application.isMobilePlatform)
                GUI.Label(new Rect(176f, 72f, titleW, 24f), "Flèches : changer · Entrée : commencer", sCenterSmall);

            DrawPickPanel(panel, c, swapping ? e : 1f, swapping ? pickDir * 14f * (1f - e) : 0f);

            if (Btn(new Rect(16, 14, 150, 60), "Retour")) OpenSlots();
        }

        /// Le héros en grand : il respire, et pivote tout seul toutes les deux secondes (petit écrasement au pivot).
        /// « time » = temps écoulé depuis son arrivée à l'écran.
        void DrawPickHero(int idx, float cx, float feetY, float size, float alpha, float time)
        {
            float turn = Mathf.Max(0f, time) / PickTurnEvery;
            int step = (int)turn;
            float since = (turn - step) * PickTurnEvery;
            float squash = step == 0 ? 1f : 1f - 0.22f * (1f - Mathf.Clamp01(since / PickTurnSquash));
            float breath = Mathf.Sin(time * 2.4f);
            float w = size * squash, h = size * (1f + 0.012f * breath);
            var r = new Rect(cx - w * 0.5f, feetY - h - 2f - 2f * breath, w, h);
            var tex = pickTex[idx];
            if (tex != null)
            {
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, alpha);
                // De profil, la feuille des profils immobiles remplace les cases gauche et droite si elle existe.
                int view = step % PickCells.Length;
                var side = pickSide[idx];
                if (side != null && (view == 1 || view == 3)) GUI.DrawTextureWithTexCoords(r, side, view == 1 ? SideLeft : SideRight);
                else GUI.DrawTextureWithTexCoords(r, tex, PickCells[view]);
                GUI.color = old;
            }
            else
            {
                // Image absente : un disque à la couleur de la classe tient la place.
                var cc = Database.Classes[idx].color;
                Tint(texDisc, Scaled(r, 0.55f), new Color(cc.r, cc.g, cc.b, alpha));
            }
        }

        /// Flèche ronde (héros précédent ou suivant). « step » : sens de la flèche (0 = droite, moitié du tour = gauche).
        bool RoundArrow(Rect r, int step)
        {
            var hit = Grow(r, 10f);
            bool held = Over(hit) && uiDown;
            var d = held ? Scaled(r, 0.92f) : r;
            Tint(texDisc, d, held ? new Color(0.36f, 0.41f, 0.54f, 0.95f) : new Color(0.07f, 0.08f, 0.13f, 0.82f));
            Tint(texRing, d, new Color(Gold.r, Gold.g, Gold.b, 0.9f));
            Tint(texArrows[step], Scaled(d, 0.5f), Color.white);
            return Tap(hit);
        }

        /// Panneau de droite : nom, rôle, phrase d'accroche, 4 barres, 3 compétences, bouton de départ.
        /// « a » et « shift » : fondu et léger glissement du contenu quand on change de héros.
        void DrawPickPanel(Rect panel, ClassDef c, float a, float shift)
        {
            var old = GUI.color;
            Box(panel, bxDark);
            Panel(new Rect(panel.x + 14f, panel.y + 8f, panel.width - 28f, 4f), c.color);

            float x = panel.x + 22f + shift, w = panel.width - 44f;
            // Hauteurs fixes : nom 52, rôle 26, trait 2, accroche 56, barres 4 x 30, compétences 3 x 64, bouton 76.
            const float fixedH = 52f + 26f + 2f + 56f + 120f + 192f + 76f;
            float gap = Mathf.Clamp((panel.height - 36f - fixedH) / 4f, 4f, 26f);
            float y = panel.y + 18f;
            var white = new Color(1f, 1f, 1f, a);

            GUI.color = white;
            sPickName.fontSize = pickNameSize[pickIdx];
            Shadow(new Rect(x, y, w, 52f), c.name, sPickName);
            y += 52f;
            GUI.color = new Color(Gold.r, Gold.g, Gold.b, a);
            GUI.Label(new Rect(x, y, w, 26f), c.role, sLine);
            y += 26f + gap * 0.5f;
            Panel(new Rect(x, y, w, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.35f * a));
            y += 2f + gap * 0.5f;
            GUI.color = white;
            GUI.Label(new Rect(x, y, w, 56f), c.pitch, sSmall);
            y += 56f + gap;

            // Barres : elles se remplissent l'une après l'autre à l'arrivée du héros.
            Color fill = Color.Lerp(c.color, Color.white, 0.25f);
            fill.a = a;
            for (int k = 0; k < PickStats; k++)
            {
                GUI.color = white;
                GUI.Label(new Rect(x, y, 96f, 28f), PickStatNames[k], sLine);
                GUI.Label(new Rect(x + w - 48f, y, 48f, 28f), pickNum[pickIdx * PickStats + k], sPickNum);
                var br = new Rect(x + 100f, y + 8f, Mathf.Max(20f, w - 100f - 56f), 12f);
                float grow = EaseOut((pickTime - k * PickBarStagger) / PickBarFill);
                float fw = br.width * pickBar[pickIdx * PickStats + k] * grow;
                Panel(br, new Color(0f, 0f, 0f, 0.6f * a));
                Panel(new Rect(br.x, br.y, fw, br.height), fill);
                if (fw > 3f) Panel(new Rect(br.x + fw - 3f, br.y, 3f, br.height), new Color(1f, 1f, 1f, 0.75f * a));
                y += 30f;
            }
            y += gap;

            // Compétences : nom et une courte description.
            // Les 3 compétences à montrer sont choisies dans Database (ClassDef.showcase).
            for (int i = 0; i < 3 && i < c.showcase.Length; i++)
            {
                var sk = c.showcase[i];
                Tint(texDisc, new Rect(x, y + 4f, 16f, 16f), new Color(c.color.r, c.color.g, c.color.b, a));
                GUI.color = white;
                GUI.Label(new Rect(x + 26f, y, w - 26f, 24f), sk.name, sPickSkill);
                GUI.Label(new Rect(x + 26f, y + 24f, w - 26f, 38f), sk.desc, sPickDesc);
                y += 64f;
            }
            GUI.color = old;

            // Gros bouton, toujours au même endroit : en bas du panneau, sous le pouce droit.
            var start = new Rect(panel.x + 22f, panel.yMax - 18f - 76f, w, 76f);
            bool go = Btn(start, "Commencer l'aventure", sBtnBig);
            GUI.color = new Color(1f, 1f, 1f, 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * 3f));
            Box(start, bxGold);
            GUI.color = old;
            if (go) g.NewGame(c);
        }

        // ------------------------------------------------------------------ écran de jeu

        void DrawHud()
        {
            if (!g.started) return;
            var L = g.Leader;

            DrawObjective();

            for (int i = 0; i < g.party.Count && i < 3; i++) DrawPortrait(i, g.party[i], rPortrait[i]);

            // Suivi de quête : une ligne, touchable (ouvre l'onglet Quêtes)
            if (questLine.Length > 0)
            {
                // Une ligne fine sur fond sombre à demi transparent : elle se lit sans peser sur l'image.
                var oldQ = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, HudBackAlpha);
                Box(rQuest, bxDark);
                GUI.color = oldQ;
                Tint(texDiamond, new Rect(rQuest.x + 9, rQuest.y + 9, 14, 14), questMain ? Gold : new Color(0.7f, 0.75f, 0.85f));
                GUI.Label(new Rect(rQuest.x + 28, rQuest.y, rQuest.width - 34, rQuest.height), questLine, sTiny);
            }

            // Icônes rondes : Sac, Compétences, Quêtes, Réglages. Une compétence débloquée pas encore regardée :
            // un point doré clignote sur l'icône Compétences.
            bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;
            bool newSkill = AnyUnseen() && blink;
            bool newWord = g.carnetNew && blink;    // chapitre 1 : un mot appris, pas encore vu au Carnet des Échos
            for (int k = 0; k < IconCount; k++)
                DrawHudIcon(k, rIcon[k], pIcon[k], (newSkill && IconTabs[k] == TabSkills) || (newWord && IconTabs[k] == TabQuests));
            DrawMiniMap(L);
            bandBottom = topY;
            DrawTargetBar(L);

            // Pendant un dialogue ou un choix, les commandes sont rangées : rien ne transparaît sous le parchemin.
            if (InDialogue) return;

            DrawPortalCast(L);
            DrawRevive();
            DrawImpactVeils();
            DrawEchoBubble();

            // Manette
            if (joyId != NoPointer)
            {
                Tint(texDisc, Around(joyOrigin, JoyR * 2f), new Color(0f, 0f, 0f, 0.22f));
                Tint(texRing, Around(joyOrigin, JoyR * 2f), new Color(1f, 1f, 1f, 0.55f));
                Vector2 k = joyOrigin + Vector2.ClampMagnitude(joyPos - joyOrigin, JoyTravel);
                Tint(texDisc, Around(k, 76f), new Color(0.75f, 0.95f, 1f, 0.6f));
                Tint(texRing, Around(k, 76f), new Color(1f, 1f, 1f, 0.9f));
            }
            else
            {
                // Au repos : un repère discret à l'endroit habituel du pouce.
                float a = Settings.joyFixed ? 0.4f : 0.2f;
                Tint(texRing, Around(joyHome, JoyR * 2f), new Color(1f, 1f, 1f, a));
                Tint(texDisc, Around(joyHome, 76f), new Color(1f, 1f, 1f, a * 0.5f));
            }

            // Barre de combat : compétence 1, compétence 2, emplacement doré, mobilité. Un emplacement vide n'est pas dessiné.
            if (L != null)
            {
                for (int i = 0; i < 3; i++) DrawBarButton(L, Database.SlotSkill1 + i, rSkill[i], pSkill[i], i);
                DrawBarButton(L, Database.SlotMove, rDodge, pDodge, 3);
            }
            // Gros bouton : « Attaque », ou (doré) « Parler » près d'un PNJ et « Coffre » près du coffre, ou (vert)
            // « Ramasser » près d'un objet au sol, ou (bleu pâle) « Relever » à côté d'un allié K.O. — toujours
            // quand aucun ennemi n'est proche.
            if (actionMode == ActTalk || actionMode == ActChest || actionMode == ActProp)
            {
                Disc(rAttack, Gold, pAttack, false, 0f);
                Tint(texRing, Scaled(rAttack, 1.06f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f)), Gold);
                Shadow(rAttack, actionMode == ActTalk ? "Parler" : (actionMode == ActChest ? "Coffre" : actionVerb), sDiscBig);
            }
            else if (actionMode == ActPick)
            {
                // Vert : un objet au sol est à portée, hors combat. Son image, discrète, derrière le mot.
                Disc(rAttack, PickColor, pAttack, false, 0f);
                Tint(texRing, Scaled(rAttack, 1.06f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f)), PickColor);
                var loot = g.pickAim != null ? Database.Item(g.pickAim.itemId) : null;
                var lootPic = loot != null ? Art.Icon(loot.icon) : null;
                if (lootPic != null) Tint(lootPic, Scaled(rAttack, 0.6f), new Color(1f, 1f, 1f, 0.35f));
                Shadow(rAttack, "Ramasser", sDiscBig);
            }
            else if (actionMode == ActRevive)
            {
                // Le bouton se remplit à mesure que l'allié se relève (il suffit de rester à côté de sa tombe).
                var fallen = g.ReviveTarget();
                float k01 = fallen != null ? Mathf.Clamp01(fallen.reviveT / Database.ReviveTime) : 0f;
                Disc(rAttack, ReviveColor, pAttack, false, 1f - k01);
                Tint(texRing, Scaled(rAttack, 1.06f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f)), ReviveColor);
                Shadow(rAttack, "Relever", sDiscBig);
            }
            else
            {
                Disc(rAttack, new Color(0.95f, 0.4f, 0.3f), pAttack, L != null && L.dead, 0f);
                // L'icône de l'attaque de base, discrète, derrière le mot.
                var basic = L != null ? L.SlotSkill(Database.SlotAttack) : null;
                var basicPic = basic != null ? Art.Icon(basic.icon) : null;
                if (basicPic != null) Tint(basicPic, Scaled(rAttack, 0.6f), new Color(1f, 1f, 1f, 0.3f));
                Shadow(rAttack, "Attaque", sDiscBig);
            }

            // Potions et parchemin de portail
            int nSoin = g.PotionCount(false), nMana = g.PotionCount(true), nScroll = g.Count(Database.PortalScroll);
            ItemButton(rPotion, Art.Icon("obj_potion_soin"), "Soin", new Color(0.9f, 0.3f, 0.35f), pPotion, nSoin, false, 0f);
            ItemButton(rMana, Art.Icon("obj_potion_mana"), "Mana", new Color(0.3f, 0.5f, 0.95f), pMana, nMana, false, 0f);
            // Au village, le parchemin ne sert à rien : le bouton est grisé. Pendant l'incantation, il se remplit.
            bool inTown = g.mapId == Database.TownMap;
            ItemButton(rPortal, uiScroll != null ? uiScroll : Art.Icon("obj_parchemin_portail"), "Portail", PortalColor, pPortal, nScroll, inTown,
                g.PortalCasting ? 1f - g.PortalCast01 : 0f);
        }

        /// Bouton rond d'un objet (potion, parchemin) : son image, ou son nom si elle manque, et la quantité.
        void ItemButton(Rect r, Texture2D pic, string label, Color col, bool pressed, int count, bool dim, float fill01)
        {
            bool off = count <= 0 || dim;
            Disc(r, col, pressed && !off, off, fill01);
            if (pic != null) Tint(pic, Scaled(r, 0.66f), new Color(1f, 1f, 1f, off ? 0.45f : 1f));
            else Shadow(new Rect(r.x, r.y + 8, r.width, 26), label, sDisc);
            Shadow(new Rect(r.x, r.yMax - 24, r.width, 20), Qty[Mathf.Clamp(count, 0, Qty.Length - 1)], sBarNum);
        }

        /// Incantation du parchemin de portail : au-dessus du héros, une barre qui se remplit sur un fond sombre,
        /// avec la consigne. Petit, mais impossible à manquer : c'est le seul retour pendant 1,5 s.
        void DrawPortalCast(Actor L)
        {
            var cam = g.Cam;
            if (!g.PortalCasting || L == null || cam == null) return;
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(L.Pos.x, L.Pos.y + 1.35f, 0f));
            Vector2 c = ToGui(new Vector2(sp.x, sp.y));
            var back = new Rect(c.x - 96f, c.y - 34f, 192f, 46f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, HudBackAlpha);
            Box(back, bxDark);
            GUI.color = old;
            Shadow(new Rect(back.x, back.y + 3f, back.width, 20f), "Portail… reste sur place", sBarNum);
            Bar(new Rect(back.x + 12f, back.y + 27f, back.width - 24f, 10f), g.PortalCast01, PortalColor);
        }

        /// Bords de l'écran rougis un instant quand le héros contrôlé prend un gros coup, et écran blanchi un
        /// instant à la mort d'un boss. Avec l'option Effets réduits : moitié moins forts.
        void DrawImpactVeils()
        {
            float soft = Settings.fxLow ? 0.5f : 1f;
            float hurt = 1f - (Time.unscaledTime - g.hurtAt) / Feel.HurtEdgeTime;
            if (hurt > 0f)
            {
                if (texVignette == null) texVignette = Art.UiVignette;
                Tint(texVignette, full, new Color(0.85f, 0.05f, 0.05f, Feel.HurtEdgeAlpha * hurt * soft));
            }
            float white = 1f - (Time.unscaledTime - g.whiteAt) / Feel.WhiteFlashTime;
            if (white > 0f) Panel(full, new Color(1f, 1f, 1f, Feel.WhiteFlashAlpha * white * soft));
        }

        /// Héros K.O. : jauge circulaire autour de sa pierre tombale (des points qui s'allument un à un pendant
        /// qu'un allié le relève), et secondes restantes au centre. Hors combat, sans allié à côté : le compte à
        /// rebours du relèvement tout seul.
        void DrawRevive()
        {
            var cam = g.Cam;
            if (cam == null) return;
            var party = g.party;
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (!p.dead) continue;
                bool helped = p.reviveT > 0f;
                if (!helped && g.inCombat) continue;
                Vector3 sp = cam.WorldToScreenPoint(new Vector3(p.Pos.x, p.Pos.y + 0.1f, 0f));
                Vector2 c = ToGui(new Vector2(sp.x, sp.y));
                float left = helped ? Database.ReviveTime - p.reviveT : Database.ReviveAlone - p.downT;
                if (helped)
                {
                    int lit = Mathf.Clamp(Mathf.FloorToInt(p.reviveT / Database.ReviveTime * ReviveDots + 0.5f), 0, ReviveDots);
                    for (int k = 0; k < ReviveDots; k++)
                    {
                        // Premier point en haut, puis dans le sens des aiguilles d'une montre.
                        float ang = k * (2f * Mathf.PI / ReviveDots) - Mathf.PI * 0.5f;
                        var dot = Around(c + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * ReviveDotRadius, ReviveDotSize);
                        Tint(texDisc, dot, new Color(0f, 0f, 0f, 0.6f));
                        if (k < lit) Tint(texDisc, Scaled(dot, 0.8f), ReviveColor);
                    }
                }
                Shadow(Around(c, 44f), Num[Mathf.Clamp(Mathf.CeilToInt(left), 0, Num.Length - 1)], sDiscBig);
            }
        }

        bool AnyUnseen()
        {
            var party = g.party;
            for (int i = 0; i < party.Count; i++) if (party[i].HasUnseen) return true;
            return false;
        }

        /// Bouton rond d'un emplacement de la barre de combat, avec l'icône de la compétence (ou son nom si
        /// l'image manque). Recharge simple : voile sombre qui se retire et secondes restantes. Plusieurs charges
        /// (Bond, Esquive au palier 5) : une pastille par charge et un anneau doré qui monte pendant qu'une charge
        /// revient. Ultime : contour doré, anneau de recharge doré, et le bouton pulse lentement quand il est
        /// prêt. « cache » : numéro des textes mis en cache pour ce bouton.
        void DrawBarButton(Actor L, int slot, Rect r, bool pressed, int cache)
        {
            int idx = L.bar[slot];
            if (idx < 0) return;
            var sk = L.cls.skills[idx];
            bool ult = sk.cat == SkillCat.Ultime;
            int max = L.MaxCharges(idx), n = L.Charges(idx);
            float prog = L.ChargeProgress(idx), left = L.ChargeLeft(idx);
            float cost = L.Cost(idx);
            bool empty = n <= 0;
            bool disabled = L.dead || empty || L.mp < cost;
            bool down = pressed && !disabled;
            Color col = slot == Database.SlotMove && sk.kind == SkillKind.Dodge ? new Color(0.55f, 0.8f, 0.95f) : L.cls.color;
            var pic = Art.Icon(sk.icon);
            // Avec une icône, la recharge se lit sur l'icône elle-même : le disque du fond reste plein.
            Disc(r, col, down, disabled, pic == null && empty ? 1f - prog : 0f);
            if (pic != null)
            {
                var ir = Scaled(down ? Scaled(r, 0.93f) : r, IconInDisc);
                Tint(pic, ir, disabled ? new Color(0.5f, 0.5f, 0.55f, 0.95f) : Color.white);
                if (empty)
                {
                    // En recharge : un voile sombre couvre l'icône et se retire vers le bas.
                    float veil = ir.height * Mathf.Clamp01(1f - prog);
                    Panel(new Rect(ir.x, ir.yMax - veil, ir.width, veil), new Color(0f, 0f, 0f, 0.62f));
                }
            }

            if (slot == Database.SlotUlt)
            {
                // Emplacement doré : contour doré pour un ultime, gris pour une compétence ordinaire (avant le niveau 5).
                Color edge = ult ? Gold : new Color(0.7f, 0.72f, 0.78f, 0.9f);
                var rr = Scaled(r, LeapRingScale);
                if (ult && empty && !L.dead)
                {
                    // En recharge : l'anneau doré se dessine de bas en haut, à mesure que l'ultime revient.
                    Tint(texRing, rr, new Color(edge.r, edge.g, edge.b, 0.25f));
                    float h = rr.height * Mathf.Clamp01(prog);
                    GUI.BeginGroup(new Rect(rr.x, rr.yMax - h, rr.width, h));
                    Tint(texRing, new Rect(0f, h - rr.height, rr.width, rr.height), edge);
                    GUI.EndGroup();
                }
                else if (ult && !disabled)
                {
                    // Prêt : pulsation lente.
                    float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.2f);
                    Tint(texGlow, Scaled(r, 1.5f), new Color(Gold.r, Gold.g, Gold.b, 0.18f + 0.22f * pulse));
                    Tint(texRing, Scaled(r, LeapRingScale + 0.05f * pulse), edge);
                }
                else Tint(texRing, rr, edge);
            }
            else if (max > 1 && n < max && !L.dead)
            {
                // Charges : l'anneau se dessine de bas en haut, on ne montre que la part déjà revenue.
                var rr = Scaled(r, LeapRingScale);
                float h = rr.height * Mathf.Clamp01(prog);
                GUI.BeginGroup(new Rect(rr.x, rr.yMax - h, rr.width, h));
                Tint(texRing, new Rect(0f, h - rr.height, rr.width, rr.height), Gold);
                GUI.EndGroup();
            }

            if (empty && max <= 1)
            {
                // En recharge : les secondes restantes, en gros.
                Shadow(r, tCd[cache].Of(L, Mathf.CeilToInt(left), "", "", ""), sDiscBig);
                return;
            }

            if (pic == null)
            {
                // Image absente : le nom de la compétence, comme avant.
                if (sk.hudLabel == null) SkillLabel(sk);
                sSkill.fontSize = sk.hudSize;
                Shadow(new Rect(r.x + 6, r.y + 12, r.width - 12, r.height - 36), sk.hudLabel, sSkill);
            }

            if (max > 1)
            {
                // Une pastille par charge ; celle qui revient grossit dans son rond.
                float total = max * LeapDot + (max - 1) * LeapDotGap;
                float x0 = r.center.x - total * 0.5f, y = r.yMax - 16f - LeapDot;
                for (int i = 0; i < max; i++)
                {
                    var dot = new Rect(x0 + i * (LeapDot + LeapDotGap), y, LeapDot, LeapDot);
                    Tint(texDisc, dot, new Color(0f, 0f, 0f, 0.65f));
                    if (i < n) Tint(texDisc, Scaled(dot, 0.78f), Gold);
                    else if (i == n && !L.dead) Tint(texDisc, Scaled(dot, 0.78f * Mathf.Clamp01(prog)), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
                }
                return;
            }

            // En bas du bouton : le coût en PM, en petit (ou « Ultime » quand il n'y a pas d'image).
            var old = GUI.color;
            var line = new Rect(r.x, r.yMax - (pic != null ? 24 : 30), r.width, 20);
            if (ult)
            {
                if (pic == null)
                {
                    GUI.color = Gold;
                    GUI.Label(line, "Ultime", sBarNum);
                }
            }
            else if (cost > 0f)
            {
                GUI.color = new Color(0.65f, 0.8f, 1f);
                Shadow(line, tCost[cache].Of(sk, Mathf.RoundToInt(cost), "", "", " PM"), sBarNum);
            }
            GUI.color = old;
        }

        /// Icône ronde de l'écran de jeu (elle ouvre une fenêtre) : disque sombre à demi transparent, puis
        /// l'image UI/icone_*. Tant que l'image manque : un liseré doré et l'initiale de la fenêtre.
        /// « dot » : point doré (compétence pas encore regardée).
        void DrawHudIcon(int k, Rect r, bool pressed, bool dot)
        {
            var d = pressed ? Scaled(r, 0.93f) : r;
            Tint(texDisc, d, pressed ? new Color(0.36f, 0.41f, 0.54f, 0.95f) : new Color(0.05f, 0.06f, 0.1f, HudBackAlpha));
            var pic = uiIcon[k];
            if (pic != null) GUI.DrawTexture(Scaled(d, IconPicScale), pic);
            else
            {
                Tint(texRing, d, new Color(Gold.r, Gold.g, Gold.b, 0.85f));
                var old = GUI.color;
                GUI.color = Gold;
                Shadow(d, IconLetters[k], sDiscBig);
                GUI.color = old;
            }
            if (!dot) return;
            var mark = new Rect(r.xMax - 20f, r.y, 20f, 20f);
            Tint(texDisc, mark, new Color(0f, 0f, 0f, 0.7f));
            Tint(texDisc, Scaled(mark, 0.78f), Gold);
        }

        /// Portrait d'équipe : médaillon du héros (plus grand et doré pour celui que l'on contrôle, grisé s'il est
        /// K.O.), son niveau, et dessous sa jauge de PV (rouge) et sa fine jauge de PM (bleue).
        /// Toucher le portrait prend le contrôle du héros (voir Tick).
        void DrawPortrait(int i, Actor p, Rect r)
        {
            bool lead = i == g.leaderIdx;
            float t = (Time.unscaledTime - portraitTapAt[i]) / PortraitPunch;
            Medal(t < 1f ? Scaled(r, 1f + 0.12f * (1f - Mathf.Clamp01(t))) : r, p, lead, p.dead);
            var old = GUI.color;
            if (p.dead)
            {
                // K.O. : le mot en haut du médaillon, et au centre les secondes avant qu'il se relève (relevé
                // par un allié, ou tout seul hors combat). En plein combat sans allié à côté : pas de compte.
                Shadow(new Rect(r.x, r.y + r.height * 0.2f, r.width, 20f), "K.O.", sBarNum);
                bool helped = p.reviveT > 0f;
                if (helped || !g.inCombat)
                {
                    float left = helped ? Database.ReviveTime - p.reviveT : Database.ReviveAlone - p.downT;
                    GUI.color = helped ? ReviveColor : Color.white;
                    Shadow(new Rect(r.x, r.y + r.height * 0.36f, r.width, 34f), Num[Mathf.Clamp(Mathf.CeilToInt(left), 0, Num.Length - 1)], sDiscBig);
                    GUI.color = old;
                }
            }
            else if (p.HasUnseen && Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f)
            {
                // Nouvelle compétence à regarder dans le menu : pastille dorée qui clignote.
                var dot = new Rect(r.xMax - 26f, r.y + 6f, 22f, 22f);
                Tint(texDisc, dot, Gold);
                GUI.color = Color.black;
                GUI.Label(dot, "+", sBarNum);
                GUI.color = old;
            }
            // Niveau, dans une pastille en bas à droite du médaillon.
            var lv = new Rect(r.xMax - 28f, r.yMax - 30f, 26f, 26f);
            Tint(texDisc, lv, new Color(0.06f, 0.05f, 0.05f, 0.95f));
            Tint(texRing, lv, Gold);
            GUI.Label(lv, Num[Mathf.Clamp(p.level, 0, Num.Length - 1)], sBarNum);

            float bx = r.x + 6f, bw = r.width - 12f, by = r.yMax + 1f;
            Bar(new Rect(bx, by, bw, 10f), p.hp / Mathf.Max(1f, p.maxHp), HpRed);
            Bar(new Rect(bx + 4f, by + 12f, bw - 8f, 5f), p.mp / Mathf.Max(1f, p.maxMp), MpColor);
        }

        void DrawMiniMap(Actor L)
        {
            if (World.MiniMap == null || World.map == null) return;
            Panel(Grow(rMini, 2f), new Color(0f, 0f, 0f, 0.5f));
            float sc = Mathf.Min(rMini.width / World.W, rMini.height / World.H);
            var mr = new Rect(rMini.x, rMini.y, World.W * sc, World.H * sc);
            GUI.DrawTexture(mr, World.MiniMap);
            var mobs = g.mobs;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m.dead) continue;
                // Boss en violet, élite en orange (un peu plus gros), monstre ordinaire en rouge.
                float ms = m.elite ? 6f : 4f;
                Panel(new Rect(mr.x + m.Pos.x * sc - ms * 0.5f, mr.y + (World.H - 1 - m.Pos.y) * sc - ms * 0.5f, ms, ms),
                    m.mob.boss ? new Color(1f, 0.3f, 0.9f) : (m.elite ? new Color(1f, 0.65f, 0.15f) : new Color(1f, 0.3f, 0.3f)));
            }
            var npcs = g.npcs;
            for (int i = 0; i < npcs.Count; i++)
                Panel(new Rect(mr.x + npcs[i].Pos.x * sc - 2, mr.y + (World.H - 1 - npcs[i].Pos.y) * sc - 2, 4, 4), new Color(1f, 0.85f, 0.2f));
            var props = g.props;
            for (int i = 0; i < props.Count; i++)
            {
                // Balises, coffres, pages : bleu pâle tant qu'ils restent à toucher, doré une fois faits.
                var pr = props[i];
                if (pr == null || !pr.shown) continue;
                Panel(new Rect(mr.x + pr.Pos.x * sc - 2, mr.y + (World.H - 1 - pr.Pos.y) * sc - 2, 4, 4), pr.lit ? new Color(1f, 0.8f, 0.4f) : new Color(0.6f, 0.85f, 1f));
            }
            // Bêta 0.13 : un objet légendaire resté au sol, point orange qui pulse (pour ne pas l'oublier).
            var loot = g.ground;
            for (int i = 0; i < loot.Count; i++)
            {
                var gl = loot[i];
                if (gl == null || !gl.Legend) continue;
                float ps = 5f + 3f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6f));
                Panel(new Rect(mr.x + gl.Pos.x * sc - ps * 0.5f, mr.y + (World.H - 1 - gl.Pos.y) * sc - ps * 0.5f, ps, ps), Database.RarityFrame[Database.RarLegend]);
            }
            if (g.objValid && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f)
                Tint(texDiamond, new Rect(mr.x + g.objPos.x * sc - 6, mr.y + (World.H - 1 - g.objPos.y) * sc - 6, 12, 12), Gold);
            if (L != null) Panel(new Rect(mr.x + L.Pos.x * sc - 3, mr.y + (World.H - 1 - L.Pos.y) * sc - 3, 6, 6), Color.white);

            // Sous la mini-carte : l'or seulement (le nom de la carte est annoncé à l'arrivée, il ne reste pas affiché).
            var old = GUI.color;
            GUI.color = Gold;
            sTiny.alignment = TextAnchor.MiddleRight;
            Shadow(new Rect(rMini.xMax - 110, rMini.yMax + 3, 110, 22), tGold.Of(null, g.gold, "", "", " or"), sTiny);
            sTiny.alignment = TextAnchor.MiddleLeft;
            GUI.color = old;
        }

        /// Haut de l'écran, au centre : grande barre du boss pendant son combat, sinon bandeau de la cible.
        void DrawTargetBar(Actor L)
        {
            var boss = g.bossActive;
            if (boss != null && boss.dead) boss = null;
            bandKey = "";                   // pas de barre : pas d'appui long possible
            // Bêta 0.9 : une élite ciblée a droit à la même grande barre qu'un boss, avec son trait.
            bool eliteBar = false;
            if (boss == null && L != null && L.target != null && !L.target.dead && L.target.elite)
            {
                boss = L.target;
                eliteBar = true;
                if (!ReferenceEquals(boss, eliteBarFor) || eliteBarText.Length == 0)
                {
                    eliteBarFor = boss;
                    eliteBarText = boss.displayName + "  ·  " + boss.TraitName;
                }
            }
            if (boss != null)
            {
                // Barre fine en haut : nom et vie, sans chiffres, pour garder le centre de l'écran dégagé.
                // Elle tient entre les portraits et les icônes : centrée sur l'écran quand il y a la place (16:9 et
                // plus large), sinon centrée dans ce qui reste (4:3).
                float x0 = rPortrait[2].xMax + 12f, x1 = rIcon[0].x - 12f;
                float w = Mathf.Clamp(x1 - x0, 100f, 420f);
                float cx = Mathf.Clamp(vw * 0.5f, x0 + w * 0.5f, Mathf.Max(x0 + w * 0.5f, x1 - w * 0.5f));
                var r = new Rect(cx - w * 0.5f, 8f, w, 44);
                // Bêta 0.13 : appui long sur cette barre = la fiche du monstre (voir Tick).
                rBand = r;
                if (!ReferenceEquals(boss, bandFor))
                {
                    bandFor = boss;
                    bandForKey = boss.mob != null ? Database.EncMobKey(boss.mob.id, boss.EliteName) : "";
                }
                bandKey = bandForKey;
                var oldA = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.85f);
                Box(r, bxDark);
                GUI.color = oldA;
                var oldName = GUI.color;
                if (eliteBar) GUI.color = Database.TraitColors[Mathf.Clamp(boss.eliteTrait, 0, Database.TraitMax)];
                sTiny.alignment = TextAnchor.MiddleCenter;
                Shadow(new Rect(r.x, r.y + 2, r.width, 22), eliteBar ? eliteBarText : boss.mob.name, sTiny);
                sTiny.alignment = TextAnchor.MiddleLeft;
                GUI.color = oldName;
                var br = new Rect(r.x + 12, r.y + 26, r.width - 24, 10);
                // Phase 2 : la barre vire à l'orange et pulse.
                Color c = new Color(0.85f, 0.22f, 0.25f);
                if (boss.phase2) c = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.75f, 0.2f), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
                Bar(br, boss.hp / Mathf.Max(1f, boss.maxHp), c);
                return;
            }
            // Monstre ordinaire : rien au centre, sa barre de vie au-dessus de la tête suffit.
        }

        /// Flèche d'objectif : au bord de l'écran, elle pointe vers la suite de la quête principale.
        /// Elle disparaît dès que l'objectif est visible.
        void DrawObjective()
        {
            var L = g.Leader;
            var cam = g.Cam;
            if (!g.objValid || cam == null || L == null || InDialogue) return;

            // Objectif déjà à l'écran ? On compare dans le monde, avec ce que voit la caméra.
            Vector2 camPos = cam.transform.position;
            float halfH = cam.orthographicSize, halfW = halfH * cam.aspect;
            if (Mathf.Abs(g.objPos.x - camPos.x) < halfW - 0.5f && Mathf.Abs(g.objPos.y - camPos.y) < halfH - 0.7f) return;

            // Direction : du héros vers l'objectif, dans le monde. À l'écran, y est inversé (le haut du monde est en haut).
            Vector2 world = g.objPos - L.Pos;
            if (world.sqrMagnitude < 0.01f) return;
            Vector2 dir = new Vector2(world.x, -world.y).normalized;

            // Zone de jeu libre : à droite de la manette, à gauche des boutons ronds,
            // sous les bandeaux du haut et la mini-carte, au-dessus des potions.
            float x0 = joyHome.x + JoyR + 30f, x1 = rSkill[0].x - 40f;
            float y0 = rMini.yMax + 40f, y1 = rPotion.y - 30f;
            if (x1 - x0 < 60f || y1 - y0 < 60f) return;

            // On part du héros à l'écran (ramené dans la zone libre) et on avance dans la direction jusqu'au bord de la zone.
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(L.Pos.x, L.Pos.y, 0f));
            Vector2 start = ToGui(new Vector2(sp.x, sp.y));
            start.x = Mathf.Clamp(start.x, x0, x1);
            start.y = Mathf.Clamp(start.y, y0, y1);
            float tx = dir.x > 0.0001f ? (x1 - start.x) / dir.x : (dir.x < -0.0001f ? (x0 - start.x) / dir.x : float.MaxValue);
            float ty = dir.y > 0.0001f ? (y1 - start.y) / dir.y : (dir.y < -0.0001f ? (y0 - start.y) / dir.y : float.MaxValue);
            Vector2 p = start + dir * Mathf.Min(tx, ty);

            float size = 46f * (1f + 0.12f * Mathf.Sin(Time.unscaledTime * 5f));
            DrawArrow(p + new Vector2(2f, 2f), size, dir, new Color(0f, 0f, 0f, 0.5f));
            DrawArrow(p, size, dir, Gold);
        }

        void DrawNotes()
        {
            if (noteCount == 0) return;
            float w, x, y;
            if (mode == Mode.Play)
            {
                DrawNotesSide();
                return;
            }
            else if (mode == Mode.Menu || mode == Mode.Shop || mode == Mode.Stash)
            {
                // Dans les fenêtres : tout en haut, sur la bordure du cadre. En bas, elles couvriraient les boutons.
                w = Mathf.Min(520f, vw - 40f);
                x = vw * 0.5f - w * 0.5f;
                y = 6f;
            }
            else
            {
                // Écran titre, options : en bas.
                w = Mathf.Min(520f, vw - 40f);
                x = vw * 0.5f - w * 0.5f;
                y = VH - 30f - noteCount * 66f;
            }
            var old = GUI.color;
            for (int i = 0; i < noteCount; i++)
            {
                float a = Mathf.Clamp01((notes[i].until - Time.unscaledTime) / NoteFade);
                // Message long (récompense de quête) : deux lignes.
                float nh = notes[i].text.Length * 10.5f > w - 30f ? 62f : 40f;
                var r = new Rect(x, y, w, nh);
                GUI.color = new Color(1f, 1f, 1f, a);
                Box(r, bxDark);
                if (notes[i].tip)
                {
                    Box(r, bxGold);
                    GUI.color = new Color(Gold.r, Gold.g, Gold.b, a);
                }
                GUI.Label(new Rect(r.x + 10, r.y, r.width - 20, r.height), notes[i].text, sNote);
                y += nh + 4f;
            }
            GUI.color = old;
        }

        /// En jeu : notifications discrètes à gauche, sous le suivi de quête. Les 2 plus récentes seulement,
        /// petit texte sur fond sombre transparent ; les astuces en doré. Le centre de l'écran reste libre.
        void DrawNotesSide()
        {
            float w = rQuest.width;
            float x = rQuest.x;
            float y = (questLine.Length > 0 ? rQuest.yMax : rQuest.y) + 6f;
            int first = Mathf.Max(0, noteCount - 2);
            var old = GUI.color;
            for (int i = first; i < noteCount; i++)
            {
                float a = Mathf.Clamp01((notes[i].until - Time.unscaledTime) / NoteFade);
                float nh = notes[i].text.Length * 8.2f > w - 20f ? 48f : 28f;
                var r = new Rect(x, y, w, nh);
                GUI.color = new Color(1f, 1f, 1f, a * 0.75f);
                Box(r, bxDark);
                GUI.color = notes[i].tip ? new Color(Gold.r, Gold.g, Gold.b, a) : new Color(1f, 1f, 1f, a);
                GUI.Label(new Rect(r.x + 10, r.y, r.width - 16, r.height), notes[i].text, sNoteSide);
                y += nh + 3f;
            }
            GUI.color = old;
        }

        void DrawCard()
        {
            float t = Time.unscaledTime - cardStart;
            float a = Mathf.Clamp01(Mathf.Min(t / 0.5f, (cardDur - t) / 0.5f));
            Panel(full, Color.black);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, a);
            GUI.Label(new Rect(0, VH * 0.5f - 92, vw, 44), cardSmall, sCenter);
            Panel(new Rect(vw * 0.5f - 120, VH * 0.5f - 42, 240, 2), new Color(Gold.r, Gold.g, Gold.b, 0.8f));
            GUI.Label(new Rect(0, VH * 0.5f - 34, vw, 80), cardBig, sTitle);
            GUI.color = old;
        }

        void DrawDialogue()
        {
            if (choiceOpts != null)
            {
                if (Event.current.type != EventType.Repaint) return;
                // Bêta 0.15c : même largeur que le parchemin, posée en bas au centre : l'action reste visible.
                float h = ChoiceHead + choiceOpts.Length * ChoiceRow + ChoicePadBottom;
                float w = DlgMaxWidth();
                var r = new Rect(vw * 0.5f - w * 0.5f, Mathf.Max(DlgBottom, VH - DlgBottom - h), w, h);
                Box(r, bxDark);
                GUI.Label(new Rect(r.x + 12, r.y + 12, r.width - 24, 44), choiceTitle, sCenter);
                int picked = -1;
                for (int i = 0; i < choiceOpts.Length; i++)
                    if (Btn(new Rect(r.x + 30, r.y + ChoiceHead + i * ChoiceRow, r.width - 60, ChoiceBtnH), choiceOpts[i])) picked = i;
                if (picked >= 0)
                {
                    var cb = onChoice;
                    choiceOpts = null;
                    onChoice = null;
                    epoch++;
                    if (cb != null) cb(picked);
                }
                return;
            }
            if (lines.Count == 0 || Event.current.type != EventType.Repaint) return;

            // Parchemin : nom du personnage, phrase qui s'écrit lettre par lettre, flèche qui pulse quand on peut
            // continuer. Chapitre 1 : récit sans nom, chant en italique, phrase des Échos en glyphes (HudLangue.cs).
            // Bêta 0.15c : fenêtre centrée en bas, à la taille de son texte (DialogueBox, HudLangue.cs).
            var box = DialogueBox();
            Box(box, bxParch);
            DrawDialogueLine(box);
        }

        // ------------------------------------------------------------------ listes défilantes

        /// Ouvre une liste que l'on fait défiler au doigt (ou à la molette). La hauteur du contenu est celle
        /// mesurée au dessin précédent : il suffit de la rendre à EndList.
        void BeginList(Rect area)
        {
            listRect = area;
            scroll.x = 0f;
            scroll.y = Mathf.Clamp(scroll.y, 0f, Mathf.Max(0f, listContentH - area.height));
            scroll = GUI.BeginScrollView(area, scroll, new Rect(0, 0, area.width - 8f, Mathf.Max(listContentH, area.height)), false, false, GUIStyle.none, GUIStyle.none);
            guiOffset = new Vector2(area.x, area.y - scroll.y);
            clipOn = true;
        }

        void EndList(float contentHeight)
        {
            GUI.EndScrollView();
            guiOffset = Vector2.zero;
            clipOn = false;
            listContentH = contentHeight;
            if (listContentH > listRect.height + 1f)
            {
                // Repère de position à droite de la liste
                float k = listRect.height / listContentH;
                float y = listRect.y + (scroll.y / listContentH) * listRect.height;
                Panel(new Rect(listRect.xMax - 5f, y, 4f, listRect.height * k), new Color(1f, 1f, 1f, 0.4f));
            }
        }

        // ------------------------------------------------------------------ fenêtres de menu : outils de dessin

        /// Morceau d'image : la partie (u, v, uw, vh) de « tex » (parts de 0 à 1, origine en BAS à gauche) dans « dst ».
        static void Part(Rect dst, Texture2D tex, float u, float v, float uw, float vh)
        {
            if (dst.width <= 0.01f || dst.height <= 0.01f || uw <= 0f || vh <= 0f) return;
            GUI.DrawTextureWithTexCoords(dst, tex, new Rect(u, v, uw, vh));
        }

        /// Image dessinée en 9 tranches : coins à taille fixe, bords étirés dans un sens, centre étiré dans les deux.
        /// Marges « ml, mt, mr, mb » en pixels de l'image ; « k » = taille à l'écran d'un pixel de l'image.
        static void Nine(Rect r, Texture2D tex, float ml, float mt, float mr, float mb, float k)
        {
            float tw = tex.width, th = tex.height;
            ml = Mathf.Clamp(ml, 0f, tw * 0.45f);
            mr = Mathf.Clamp(mr, 0f, tw * 0.45f);
            mt = Mathf.Clamp(mt, 0f, th * 0.45f);
            mb = Mathf.Clamp(mb, 0f, th * 0.45f);
            // Rectangle trop petit pour les coins : on les réduit ensemble, sans jamais les faire se croiser.
            float fit = Mathf.Min(1f, Mathf.Min(r.width * 0.5f / Mathf.Max(1f, Mathf.Max(ml, mr) * k), r.height * 0.5f / Mathf.Max(1f, Mathf.Max(mt, mb) * k)));
            float dl = ml * k * fit, dr = mr * k * fit, dt = mt * k * fit, db = mb * k * fit;
            float x1 = r.x + dl, x2 = r.xMax - dr, y1 = r.y + dt, y2 = r.yMax - db;
            float u1 = ml / tw, u2 = 1f - mr / tw;
            float vTop = 1f - mt / th, vBot = mb / th;      // bas de la bande du haut, haut de la bande du bas
            // Rangée du haut
            Part(new Rect(r.x, r.y, dl, dt), tex, 0f, vTop, u1, 1f - vTop);
            Part(new Rect(x1, r.y, x2 - x1, dt), tex, u1, vTop, u2 - u1, 1f - vTop);
            Part(new Rect(x2, r.y, dr, dt), tex, u2, vTop, 1f - u2, 1f - vTop);
            // Rangée du milieu
            Part(new Rect(r.x, y1, dl, y2 - y1), tex, 0f, vBot, u1, vTop - vBot);
            Part(new Rect(x1, y1, x2 - x1, y2 - y1), tex, u1, vBot, u2 - u1, vTop - vBot);
            Part(new Rect(x2, y1, dr, y2 - y1), tex, u2, vBot, 1f - u2, vTop - vBot);
            // Rangée du bas
            Part(new Rect(r.x, y2, dl, db), tex, 0f, 0f, u1, vBot);
            Part(new Rect(x1, y2, x2 - x1, db), tex, u1, 0f, u2 - u1, vBot);
            Part(new Rect(x2, y2, dr, db), tex, u2, 0f, 1f - u2, vBot);
        }

        /// Image dessinée en 3 tranches horizontales (bouton, onglet, jauge) : les deux bouts gardent leurs
        /// proportions, le milieu s'étire. Ainsi une même image sert à toutes les largeurs.
        static void Slice3(Rect r, Texture2D tex)
        {
            float cap = Mathf.Min(tex.width * 0.35f, tex.height * 0.6f);       // largeur d'un bout, en pixels de l'image
            float d = Mathf.Min(cap * r.height / tex.height, r.width * 0.5f);
            float u = cap / tex.width;
            Part(new Rect(r.x, r.y, d, r.height), tex, 0f, 0f, u, 1f);
            Part(new Rect(r.x + d, r.y, r.width - d * 2f, r.height), tex, u, 0f, 1f - u * 2f, 1f);
            Part(new Rect(r.xMax - d, r.y, d, r.height), tex, 1f - u, 0f, u, 1f);
        }

        /// Même centre, largeur x « kw », hauteur x « kh » (images « actives », plus grandes à cause de leur halo).
        static Rect Stretch(Rect r, float kw, float kh)
        {
            float w = r.width * kw, h = r.height * kh;
            return new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.5f, w, h);
        }

        /// Fenêtre de menu : le cadre de bois et de fer en 9 tranches (les coins gardent leurs proportions, quel que
        /// soit l'écran), ou un cadre sombre si l'image manque. Renvoie la zone utile, à l'intérieur de la bordure.
        Rect Frame(Rect r)
        {
            if (uiFrame == null)
            {
                Box(r, bxDark);
                return new Rect(r.x + FrameFallbackPad, r.y + FrameFallbackPad, r.width - FrameFallbackPad * 2f, r.height - FrameFallbackPad * 2f);
            }
            float k = r.height / uiFrame.height;
            Nine(r, uiFrame, frameM[0], frameM[1], frameM[2], frameM[3], k);
            float ix = FrameInsetX * k + FramePad, iy = FrameInsetY * k + FramePad;
            return new Rect(r.x + ix, r.y + iy, r.width - ix * 2f, r.height - iy * 2f);
        }

        /// Fond d'une fiche (objet, compétence) : le petit parchemin déroulé, en 9 tranches. Renvoie la zone du
        /// texte. Sans l'image : un cadre sombre.
        Rect InfoBox(Rect r)
        {
            if (uiInfo == null)
            {
                Box(r, bxDark);
                return new Rect(r.x + 14f, r.y + 10f, r.width - 28f, r.height - 20f);
            }
            Nine(r, uiInfo, InfoMarginX, InfoMarginY, InfoMarginX, InfoMarginY, InfoK);
            return new Rect(r.x + InfoPadX, r.y + InfoPadY, r.width - InfoPadX * 2f, r.height - InfoPadY * 2f);
        }

        /// Case d'objet. « state » : 0 normale, 1 choisie (dorée), 2 survolée ou objet magique (bleue).
        void Cell(Rect r, int state)
        {
            if (uiCase == null)
            {
                Box(r, bxDark);
                if (state == 1) Box(r, bxGold);
                else if (state == 2) Panel(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), new Color(0.3f, 0.5f, 1f, 0.22f));
                return;
            }
            if (state == 1 && uiCaseGold != null) GUI.DrawTexture(Scaled(r, CellOnScale), uiCaseGold);
            else if (state == 2 && uiCaseBlue != null) GUI.DrawTexture(Scaled(r, CellOnScale), uiCaseBlue);
            else
            {
                GUI.DrawTexture(r, uiCase);
                if (state == 1) Box(r, bxGold);
            }
        }

        /// Image d'un objet dans sa case. Sans l'image : son nom en petit, à la couleur de sa rareté.
        void ItemIcon(Rect r, ItemDef d, float alpha)
        {
            var pic = Art.Icon(d.icon);
            if (pic != null)
            {
                Tint(pic, Scaled(r, IconInCell), new Color(1f, 1f, 1f, alpha));
                return;
            }
            var old = GUI.color;
            var c = RarityColors[Database.Rar(d)];
            GUI.color = new Color(c.r, c.g, c.b, alpha);
            GUI.Label(new Rect(r.x + 4f, r.y + 4f, r.width - 8f, r.height - 8f), d.name, sCellName);
            GUI.color = old;
        }

        /// État de la case d'un objet : 1 choisie (dorée), 2 objet magique ou survolé (bleue), 0 sinon.
        static int CellState(ItemDef d, bool selected, bool over)
        {
            if (selected) return 1;
            return over || (d != null && d.rarity == Database.RarMagic) ? 2 : 0;
        }

        /// Lueur derrière l'image d'un objet rare (jaune) ou unique (orange).
        /// Bêta 0.13 : et le liseré de la case à la couleur de la rareté (bleu, jaune, orange), avec pour un
        /// légendaire une lueur qui respire et une petite étoile (voir RarityFrame, HudEncyclopedie.cs).
        void RarityGlow(Rect r, ItemDef d)
        {
            if (d == null) return;
            if (d.rarity >= Database.RarRare)
            {
                var c = RarityColors[Database.Rar(d)];
                Tint(texGlow, Scaled(r, 0.95f), new Color(c.r, c.g, c.b, 0.5f));
            }
            RarityFrame(r, Database.Rar(d), !d.unid);
        }

        /// Icône carrée d'une compétence (son cadre de fer fait partie de l'image), assombrie si elle est
        /// bloquée. Sans l'image : le disque coloré de la bêta 0.7.
        void SkillPic(Rect r, Actor h, SkillDef sk, bool dim)
        {
            var pic = Art.Icon(sk.icon);
            if (pic != null) Tint(pic, r, dim ? new Color(0.32f, 0.32f, 0.36f, 1f) : Color.white);
            else SkillIcon(r, h, sk.cat, dim);
        }

        /// Cadenas d'une compétence bloquée, centré sur « c ».
        void LockPic(Vector2 c, float height)
        {
            if (uiLock != null) GUI.DrawTexture(new Rect(c.x - height * 0.37f, c.y - height * 0.5f, height * 0.74f, height), uiLock);
            else DrawLock(new Rect(c.x - height * 0.37f, c.y - height * 0.45f, height * 0.74f, height * 0.9f));
        }

        /// Médaillon d'un héros dans le cadre de portrait : fond sombre, visage, cadre par-dessus (son rond
        /// intérieur est troué). « chosen » : lueur et liseré dorés. « gray » : héros K.O.
        /// Sans l'image du cadre : un disque et un anneau.
        void Medal(Rect r, Actor p, bool chosen, bool gray)
        {
            var old = GUI.color;
            var c = new Vector2(r.center.x, r.y + r.height * MedalCy);
            var face = Around(c, r.width * MedalFace);
            if (chosen) Tint(texGlow, Around(c, r.width * 1.25f), new Color(Gold.r, Gold.g, Gold.b, 0.5f));
            Tint(texDisc, Scaled(face, 1.08f), new Color(p.cls.color.r * 0.22f + 0.03f, p.cls.color.g * 0.22f + 0.03f, p.cls.color.b * 0.22f + 0.05f, 1f));
            if (p.face != null)
            {
                GUI.color = gray ? new Color(0.4f, 0.4f, 0.45f, 0.9f) : Color.white;
                GUI.DrawTextureWithTexCoords(uiMedal != null ? face : Scaled(face, 0.74f), p.face, FaceCrop);
                GUI.color = old;
            }
            else Tint(texDisc, Scaled(face, 0.6f), p.cls.color);
            if (uiMedal != null)
            {
                Tint(uiMedal, r, gray ? new Color(0.6f, 0.6f, 0.65f, 1f) : Color.white);
                if (chosen) Tint(texRing, Scaled(face, 1.06f), Gold);
            }
            else Tint(texRing, Scaled(face, 1.12f), chosen ? Gold : p.cls.color);
        }

        /// Jauge dans son cadre de fer (« frame », en 3 tranches) ; sans l'image, une jauge simple.
        void Gauge(Rect r, float ratio, Color c, Texture2D frame)
        {
            if (frame == null) { Bar(r, ratio, c); return; }
            var inner = new Rect(r.x + r.height * GaugeInsetX * 2f, r.y + r.height * GaugeInsetY, r.width - r.height * GaugeInsetX * 4f, r.height * (1f - GaugeInsetY * 2f));
            Bar(inner, ratio, c);
            Slice3(r, frame);
        }

        /// Bouton des fenêtres : la plaque de bois en 3 tranches, allumée quand on appuie (ou si « on »), texte crème.
        /// Sans l'image : le bouton de la bêta 0.7.
        bool WBtn(Rect r, string label, bool on = false)
        {
            if (Event.current.type != EventType.Repaint) return false;
            if (uiButton == null)
            {
                bool hit = Btn(r, label, sTab);
                if (on) Box(r, bxGold);
                return hit;
            }
            bool held = Over(r) && uiDown;
            if ((held || on) && uiButtonOn != null) Slice3(Stretch(r, BtnOnW, BtnOnH), uiButtonOn);
            else Slice3(r, uiButton);
            var old = GUI.color;
            GUI.color = held ? Color.white : Cream;
            Shadow(r, label, sWBtn);
            GUI.color = old;
            return Tap(r);
        }

        /// Onglet du haut de la fenêtre : plaque de bois, allumée et texte doré pour l'onglet ouvert.
        bool TabBtn(Rect r, string label, bool on)
        {
            if (Event.current.type != EventType.Repaint) return false;
            bool held = Over(r) && uiDown;
            if (uiTab == null)
            {
                sTab.Draw(r, GUIContent.none, false, held, false, false);
                if (on) Panel(new Rect(r.x + 8f, r.yMax - 6f, r.width - 16f, 4f), Gold);
            }
            else if (on && uiTabOn != null) Slice3(Stretch(r, TabOnW, TabOnH), uiTabOn);
            else Slice3(r, uiTab);
            var old = GUI.color;
            GUI.color = on ? Gold : (held ? Color.white : Cream);
            Shadow(r, label, sWTab);
            GUI.color = old;
            return Tap(r);
        }

        /// Bouton rond « fermer » de la fenêtre.
        bool CloseBtn(Rect r)
        {
            if (uiClose == null) return Btn(r, "X", sTab);
            if (Event.current.type != EventType.Repaint) return false;
            GUI.DrawTexture(Over(r) && uiDown ? Scaled(r, 0.9f) : r, uiClose);
            return Tap(r);
        }

        /// Trait de séparation doré, avec la petite lanterne du séparateur au milieu si « ornament ».
        void Rule(Rect r, bool ornament)
        {
            Panel(new Rect(r.x, r.center.y - 1f, r.width, 2f), new Color(Gold.r, Gold.g, Gold.b, 0.3f));
            if (!ornament || uiSep == null) return;
            float h = 34f, w = h * uiSep.width / Mathf.Max(1f, uiSep.height);
            GUI.DrawTexture(new Rect(r.center.x - w * 0.5f, r.center.y - h * 0.42f, w, h), uiSep);
        }

        /// L'or du groupe : une pièce et le montant.
        void GoldLine(Rect r)
        {
            var coin = new Rect(r.x, r.center.y - 12f, 24f, 24f);
            if (uiCoin != null) GUI.DrawTexture(coin, uiCoin);
            else Tint(texDisc, coin, Gold);
            var old = GUI.color;
            GUI.color = Gold;
            GUI.Label(new Rect(coin.xMax + 6f, r.y, r.width - 30f, r.height), tGoldMenu.Of(null, g.gold, "", "", " or"), sWRow);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ menus

        /// Fenêtre de menu, plein écran : onglets en haut à gauche (Sac, Compétences, Quêtes, Réglages) pour passer
        /// de l'un à l'autre sans refermer, médaillons des héros (Sac et Compétences) et bouton fermer en haut à
        /// droite, puis le contenu de l'onglet.
        void DrawMenu()
        {
            if (g.party.Count == 0) { CloseOverlay(); return; }
            Panel(full, new Color(0.01f, 0.02f, 0.04f, MenuDark));

            // Ouverture : la fenêtre grandit très légèrement et sort du noir.
            float open = Mathf.Clamp01((Time.unscaledTime - menuOpenAt) / MenuOpenTime);
            var baseMatrix = GUI.matrix;
            if (open < 1f)
            {
                float z = 1f - MenuOpenZoom * (1f - EaseOut(open));
                var pivot = new Vector3(vw * 0.5f, VH * 0.5f, 0f);
                GUI.matrix = baseMatrix * Matrix4x4.TRS(pivot * (1f - z), Quaternion.identity, new Vector3(z, z, 1f));
            }

            Rect a = Frame(new Rect(6f, 4f, vw - 12f, VH - 8f));
            menuHero = Mathf.Clamp(menuHero, 0, g.party.Count - 1);
            menuTab = Mathf.Clamp(menuTab, 0, Tabs.Length - 1);
            bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;
            bool close = CloseBtn(new Rect(a.xMax - 48f, a.y, 48f, 48f));

            // --- Héros du groupe : le même écran sert au héros et à ses compagnons.
            float right = a.xMax - 58f;
            if (menuTab <= TabSkills || menuTab == TabEnc)
            {
                int n = Mathf.Min(3, g.party.Count);
                right -= n * 54f;
                for (int i = 0; i < n; i++)
                {
                    var p = g.party[i];
                    var mr = new Rect(right + i * 54f, a.y - 2f, 50f, 50f * MedalAspect);
                    Medal(mr, p, i == menuHero, p.dead);
                    // Pastille dorée : ce héros a une compétence débloquée pas encore regardée.
                    if (p.HasUnseen && blink) Tint(texDisc, new Rect(mr.xMax - 14f, mr.y + 2f, 14f, 14f), Gold);
                    if (Tap(mr) && i != menuHero)
                    {
                        menuHero = i;
                        bagWorn = -1;
                        dropArmed = false;
                        ResetList();
                    }
                }
                right -= 8f;
            }

            // --- Onglets
            float tw = Mathf.Min(178f, (right - a.x) / Tabs.Length - 4f);
            sWTab.fontSize = tw < 132f ? 14 : 17;
            var tabNames = tw < TabShortBelow ? TabsShort : Tabs;
            for (int i = 0; i < Tabs.Length; i++)
            {
                var tr = new Rect(a.x + i * (tw + 4f), a.y + 2f, tw, TopRowH - 6f);
                if (TabBtn(tr, tabNames[i], i == menuTab) && i != menuTab) SwitchTab(i);
                if (i == TabSkills && blink && AnyUnseen()) Tint(texDisc, new Rect(tr.xMax - 16f, tr.y + 2f, 12f, 12f), Gold);
                if (i == TabQuests && blink && g.carnetNew) Tint(texDisc, new Rect(tr.xMax - 16f, tr.y + 2f, 12f, 12f), Gold);
            }
            Rule(new Rect(a.x, a.y + TopRowH, a.width, 10f), false);

            var body = new Rect(a.x, a.y + TopRowH + 12f, a.width, a.height - TopRowH - 12f);
            var h = g.party[menuHero];
            if (!close)
            {
                switch (menuTab)
                {
                    case TabBag: DrawBagTab(h, body); break;
                    case TabSkills: DrawSkillsTab(h, body); break;
                    case TabQuests: DrawQuests(body); break;
                    case TabEnc: DrawEncTab(h, body); break;
                    default: DrawOptions(body, true); break;
                }
            }
            GUI.matrix = baseMatrix;
            if (open < 1f) Panel(full, new Color(0.01f, 0.02f, 0.04f, (1f - open) * 0.85f));
            if (close) CloseOverlay();
        }

        // ------------------------------------------------------------------ chiffres et équipement du héros

        static string BonusText(float v, bool percent)
        {
            if (v < 0.0001f) return "";
            return "(+" + Mathf.RoundToInt(v * (percent ? 100f : 1f)) + (percent ? " %)" : ")");
        }

        /// Refait les textes de la fiche du héros seulement quand un de ses chiffres a changé.
        void BuildCharTexts(Actor h)
        {
            int key = h.level * 7919 + h.xp * 31 + Mathf.CeilToInt(h.hp) * 131 + Mathf.FloorToInt(h.mp) * 17
                + Mathf.RoundToInt(h.maxHp * 3f + h.maxMp * 5f + h.atk * 7f + h.def * 11f + h.crit * 1300f + h.speed * 170f + h.interval * 190f);
            if (ReferenceEquals(h, chHero) && key == chKey) return;
            chHero = h;
            chKey = key;
            chTitle = h.displayName + " — " + h.cls.name;
            chWorn = "Porté par " + h.displayName;
            chLevel = "Niveau " + h.level;
            chVal[0] = Mathf.CeilToInt(Mathf.Max(0f, h.hp)) + " / " + Mathf.RoundToInt(h.maxHp);
            chVal[1] = Mathf.FloorToInt(h.mp) + " / " + Mathf.RoundToInt(h.maxMp);
            chVal[2] = Mathf.RoundToInt(h.atk).ToString();
            chVal[3] = Mathf.RoundToInt(h.def).ToString();
            chVal[4] = Mathf.RoundToInt(h.crit * 100f) + " %";
            chVal[5] = (h.interval > 0.01f ? 1f / h.interval : 0f).ToString("0.00") + " /s";
            chVal[6] = Mathf.RoundToInt(100f + h.gearMove * 100f) + " %";
            // En vert : la part qui vient de l'équipement.
            chBonus[0] = BonusText(h.gearHp, false);
            chBonus[1] = BonusText(h.gearMp, false);
            chBonus[2] = BonusText(h.gearAtk, false);
            chBonus[3] = BonusText(h.gearDef, false);
            chBonus[4] = BonusText(h.gearCrit, true);
            chBonus[5] = BonusText(h.gearAspd, true);
            chBonus[6] = BonusText(h.gearMove, true);
            // Écran Sac : les cinq chiffres qui comptent, en court (vie et magie : le maximum).
            bagVal[0] = Mathf.RoundToInt(h.maxHp).ToString();
            bagVal[1] = chVal[2];
            bagVal[2] = chVal[3];
            bagVal[3] = Mathf.RoundToInt(h.maxMp).ToString();
            bagVal[4] = chVal[4];
        }

        /// Case d'équipement : l'objet porté, ou la silhouette grise de l'emplacement vide.
        void EquipCell(Rect r, Actor h, int slot, bool selected)
        {
            var d = Database.Item(h.gear[slot]);
            Cell(r, CellState(d, selected, false));
            if (d != null)
            {
                RarityGlow(r, d);
                ItemIcon(r, d, 1f);
                return;
            }
            if (uiSil[slot] != null) Tint(uiSil[slot], Scaled(r, 0.6f), new Color(1f, 1f, 1f, 0.55f));
            else
            {
                var old = GUI.color;
                GUI.color = new Color(1f, 1f, 1f, 0.4f);
                GUI.Label(r, Database.EquipNames[slot], sWSmallC);
                GUI.color = old;
            }
        }

        // ------------------------------------------------------------------ fiche d'objet

        /// Refait les textes de la fiche d'objet quand l'objet montré, ou l'objet porté en face, change.
        void BuildItemCard(ItemDef d, Actor h)
        {
            // Emplacement comparé : celui où l'objet irait (un anneau : l'emplacement libre, ou celui choisi).
            int slot = CmpSlot(d, h);
            var worn = slot >= 0 && h != null ? Database.Item(h.gear[slot]) : null;
            if (ReferenceEquals(d, itDef) && ReferenceEquals(worn, itWorn)) return;
            itDef = d;
            itWorn = worn;
            itType = d.typeName + " · " + Database.RarityNames[Database.Rar(d)];
            // Objet généré : son niveau d'objet (il fixe la force de ses bonus).
            if (d.generated) itType += " · niv. " + d.ilvl;
            if (d.unid) itType += " · non identifié";
            itClass = d.forCls.Length > 0 ? "Réservé : " + Database.Class(d.forCls).name : "";
            itSell = d.kind == ItemKind.Quest || d.kind == ItemKind.Key ? "" : "Revente : " + Game.SellPrice(d) + " or";
            itVs = worn != null ? "Par rapport à " + worn.name + " :" : "";
            itCmpCount = 0;
            if (slot < 0 || worn == null || ReferenceEquals(worn, d) || d.unid) return;
            for (int k = 0; k < Database.ItemStats; k++)
            {
                float delta = Database.ItemStat(d, k) - Database.ItemStat(worn, k);
                if (Mathf.Abs(delta) < 0.0001f) continue;
                itCmp[itCmpCount] = Database.StatText(k, delta);
                itCmpGood[itCmpCount] = delta > 0f;
                itCmpCount++;
            }
        }

        /// Fiche d'un objet dans « r » : nom à la couleur de sa rareté (commun, magique, rare, unique), type,
        /// bonus de base, propriétés tirées en bleu, description. Si « compare » : l'écart avec l'objet que « h »
        /// porte au même emplacement (vert : mieux, rouge : moins bien), sur deux colonnes, et le prix de revente.
        /// « headReserve » : largeur laissée libre en haut à droite pour un bouton. Les couleurs « k… » s'adaptent
        /// au fond (parchemin clair ou cadre sombre). Rien n'est dessiné sous le bas de « r ».
        /// Bêta 0.11 : une arme de classe dit à qui elle est réservée (rouge si ce héros ne peut pas la porter) ;
        /// un objet non identifié cache ses bonus ; « sell » = faux retire la ligne du prix de revente (boutiques).
        void ItemCard(Rect r, ItemDef d, Actor h, bool compare, float headReserve, bool sell = true)
        {
            BuildItemCard(d, h);
            var old = GUI.color;
            const float lineH = 19f;
            float x = r.x, w = r.width, y = r.y;
            GUI.color = kRarity[Database.Rar(d)];
            // Nom long (légendaires : « Bottes ferrées des Ricochets ») : la police rétrécit pour tenir sur la
            // ligne, jusqu'à 15 px ; au-delà, le nom passe sur deux lignes au lieu d'être coupé.
            float nameW = w - headReserve;
            var nameSt = sWName;
            float nameH = 26f;
            float needW = sWName.CalcSize(new GUIContent(d.name)).x;
            if (needW > nameW && needW > 1f)
            {
                if (sWNameFit == null || sWNameFit.font != sWName.font) sWNameFit = new GUIStyle(sWName);
                int fs = Mathf.Max(15, Mathf.FloorToInt(sWName.fontSize * nameW / needW));
                sWNameFit.fontSize = fs;
                sWNameFit.wordWrap = false;
                nameSt = sWNameFit;
                if (sWNameFit.CalcSize(new GUIContent(d.name)).x > nameW)
                {
                    sWNameFit.wordWrap = true;
                    nameH = 44f;
                }
            }
            GUI.Label(new Rect(x, y, nameW, nameH), d.name, nameSt);
            y += nameH;
            GUI.color = kDim;
            GUI.Label(new Rect(x, y, w - headReserve, 20f), itType, sWLine);
            y += 24f;
            if (itClass.Length > 0)
            {
                GUI.color = h == null || Database.CanWear(d, h.cls) ? kGood : kBad;
                GUI.Label(new Rect(x, y, w, 20f), itClass, sWLine);
                y += 22f;
            }
            if (d.unid)
            {
                // Rien n'est montré avant l'identification, pas même les bonus de base.
                GUI.color = kMagic;
                GUI.Label(new Rect(x, y, w, 22f), "Propriétés inconnues", sWLine);
                y += 24f;
                GUI.color = kDim;
                GUI.Label(new Rect(x, y, w, 64f), "À faire identifier par Aubin le joaillier, ou avec un parchemin d'identification.", sWSmall);
                y += 68f;
                if (sell && compare && itSell.Length > 0 && y + 22f <= r.yMax + 2f)
                {
                    GUI.color = kTitle;
                    GUI.Label(new Rect(x, y, w, 22f), itSell, sWLine);
                }
                GUI.color = old;
                return;
            }
            if (d.statCount > 0)
            {
                GUI.color = kText;
                GUI.Label(new Rect(x, y, w, d.statCount * lineH + 4f), d.stats, sWSmall);
                y += d.statCount * lineH + 2f;
            }
            if (d.propCount > 0)
            {
                // Propriétés tirées au hasard : en bleu, comme dans tous les jeux du genre.
                GUI.color = kMagic;
                GUI.Label(new Rect(x, y, w, d.propCount * lineH + 4f), d.propText, sWSmall);
                y += d.propCount * lineH + 2f;
            }
            // Bêta 0.13 : l'aspect d'un légendaire, en orange (gris s'il ne sert pas à la classe du héros comparé).
            if (d.aspectId.Length > 0) y = AspectLines(x, y, w, d, h);
            y += 2f;
            // Description : on réserve le nombre de lignes qu'elle occupe à peu près (15 points, 7,6 de large par
            // lettre). Un objet à propriétés n'a pas la place : il s'en passe.
            if (d.propCount == 0)
            {
                int descLines = Mathf.Clamp(Mathf.CeilToInt(d.desc.Length * 7.6f / Mathf.Max(60f, w)), 1, 4);
                GUI.color = kDim;
                GUI.Label(new Rect(x, y, w, descLines * lineH + 4f), d.desc, sWSmall);
                y += descLines * lineH + 8f;
            }
            if (compare)
            {
                if (Database.EquipSlot(d.kind) >= 0 && y + 20f <= r.yMax)
                {
                    if (itWorn == null)
                    {
                        GUI.color = kGood;
                        GUI.Label(new Rect(x, y, w, 20f), "Emplacement libre", sWLine);
                        y += 22f;
                    }
                    else if (ReferenceEquals(itWorn, d))
                    {
                        GUI.color = kDim;
                        GUI.Label(new Rect(x, y, w, 20f), "Le même que l'objet porté", sWLine);
                        y += 22f;
                    }
                    else
                    {
                        GUI.color = kDim;
                        GUI.Label(new Rect(x, y, w, 20f), itVs, sWLine);
                        y += 20f;
                        // Les écarts sur deux colonnes : un objet rare peut en avoir six ou sept.
                        float half = (w - 10f) * 0.5f;
                        for (int k = 0; k < itCmpCount; k++)
                        {
                            float ly = y + (k / 2) * 20f;
                            if (ly + 20f > r.yMax) break;
                            GUI.color = itCmpGood[k] ? kGood : kBad;
                            GUI.Label(new Rect(x + 10f + (k % 2) * half, ly, half, 20f), itCmp[k], sWLine);
                        }
                        y += ((itCmpCount + 1) / 2) * 20f;
                        if (itCmpCount == 0)
                        {
                            GUI.Label(new Rect(x + 10f, y, w - 10f, 20f), "Mêmes bonus", sWLine);
                            y += 20f;
                        }
                        y += 2f;
                    }
                }
                // Bêta 0.13 : aspect de l'objet porté, et légendaire que celui-ci remplacerait ailleurs.
                y = LegendCompare(x, y, w, r.yMax, d, h);
                if (sell && itSell.Length > 0 && y + 22f <= r.yMax + 2f)
                {
                    var coin = new Rect(x, y + 1f, 20f, 20f);
                    GUI.color = old;
                    if (uiCoin != null) GUI.DrawTexture(coin, uiCoin);
                    else Tint(texDisc, coin, Gold);
                    GUI.color = kTitle;
                    GUI.Label(new Rect(x + 26f, y, w - 26f, 22f), itSell, sWLine);
                }
            }
            GUI.color = old;
        }

        // ------------------------------------------------------------------ écran Sac

        static Rect BagCellRect(float gx, float gy, float cell, int i)
        {
            return new Rect(gx + (i % BagCols) * (cell + BagGap), gy + (i / BagCols) * (cell + BagGap), cell, cell);
        }

        /// Emplacement porté où « d » irait sur « h » (-1 si ce n'est pas un équipement) : pour un anneau,
        /// l'emplacement libre, sinon celui que le joueur a touché dans l'écran Sac, sinon le premier.
        int CmpSlot(ItemDef d, Actor h)
        {
            return Game.EquipTarget(h, d, mode == Mode.Menu ? bagRing : -1);
        }

        int bagRing = -1;                       // écran Sac : anneau porté que l'anneau choisi remplacera (-1 = le premier)
        int pickId = NoPointer;                 // doigt qui vient de ramasser : tant qu'il reste posé, il n'attaque pas

        /// Écran Sac (bêta 0.12), comme dans les jeux du genre : à gauche le héros choisi en pied, entouré de ses
        /// 8 emplacements d'équipement, ses caractéristiques dessous ; à droite la grille du sac (8 x 4 cases).
        /// On voit donc en même temps ce qu'on porte et ce qu'on possède. Toucher un objet du sac ouvre sa bulle
        /// à côté de lui (fiche, comparaison avec l'objet porté, Équiper ou Utiliser, Jeter) et allume
        /// l'emplacement où il irait ; toucher un emplacement porté ouvre la sienne (Retirer). Toucher de nouveau
        /// le même objet, ou ailleurs, referme la bulle. À la souris : fiche au survol, sans boutons.
        void DrawBagTab(Actor h, Rect a)
        {
            BuildCharTexts(h);
            var old = GUI.color;
            float dollW = Mathf.Floor(Mathf.Clamp(a.width * DollShare, DollMinW, DollMaxW));
            var doll = new Rect(a.x, a.y, dollW, a.height);
            var grid = new Rect(doll.xMax + DollGap, a.y, a.width - dollW - DollGap, a.height);

            // Contenu du sac, dans l'ordre où les objets y sont entrés (ou dans celui du dernier tri).
            bagIds.Clear();
            foreach (var kv in g.inv)
                if (kv.Value > 0 && Database.Item(kv.Key) != null) bagIds.Add(kv.Key);

            float cell = Mathf.Floor(Mathf.Min((grid.width - BagGap * (BagCols - 1)) / BagCols, (grid.height - BagHeadH - BagGap * (BagRows - 1)) / BagRows));
            cell = Mathf.Clamp(cell, 40f, 96f);
            float gridW = BagCols * cell + (BagCols - 1) * BagGap;
            float gx = grid.x + Mathf.Max(0f, (grid.width - gridW) * 0.5f), gy = grid.y + BagHeadH;
            int cells = BagCols * BagRows;

            // --- Quel objet a sa bulle ouverte ? Celui du sac, sinon l'emplacement porté, sinon (souris) le survolé.
            ItemDef show = null;
            bool isWorn = false;
            int showIdx = -1;
            int selIdx = bagSel.Length > 0 ? bagIds.IndexOf(bagSel) : -1;
            if (selIdx >= cells) selIdx = -1;
            if (selIdx >= 0)
            {
                show = Database.Item(bagSel);
                showIdx = selIdx;
            }
            else
            {
                // L'objet choisi n'est plus dans le sac (équipé, bu, jeté) : sa bulle se referme.
                if (bagSel.Length > 0) dropArmed = false;
                bagSel = "";
                if (bagWorn >= Database.EquipSlots) bagWorn = -1;
                if (bagWorn >= 0)
                {
                    show = Database.Item(h.gear[bagWorn]);
                    isWorn = show != null;
                    if (!isWorn) bagWorn = -1;
                }
            }
            bool pinned = show != null;
            int hoverIdx = -1;
            if (!pinned && InputBridge.HasHover)
            {
                Vector2 mouse = ToGui(InputBridge.HoverPos);
                int filled = Mathf.Min(bagIds.Count, cells);
                for (int i = 0; i < filled; i++)
                {
                    if (!BagCellRect(gx, gy, cell, i).Contains(mouse)) continue;
                    hoverIdx = i;
                    showIdx = i;
                    show = Database.Item(bagIds[i]);
                    break;
                }
            }

            // --- Place de la bulle : à côté de l'objet, du côté où elle tient sans cacher le héros.
            var bubble = new Rect(0f, 0f, 0f, 0f);
            if (show != null)
            {
                float bw = Mathf.Clamp(a.width * BubbleShare, BubbleMinW, BubbleMaxW), bx;
                if (isWorn)
                {
                    bx = doll.xMax + BubbleGap;
                    bw = Mathf.Min(bw, Mathf.Max(BubbleMinW, a.xMax - bx));
                }
                else
                {
                    var anchor = BagCellRect(gx, gy, cell, showIdx);
                    float roomRight = a.xMax - anchor.xMax - BubbleGap;
                    float roomLeft = anchor.x - BubbleGap - (doll.xMax + BubbleGap);
                    if (roomRight >= BubbleMinW)
                    {
                        bw = Mathf.Min(bw, roomRight);
                        bx = anchor.xMax + BubbleGap;
                    }
                    else if (roomLeft >= BubbleMinW)
                    {
                        bw = Mathf.Min(bw, roomLeft);
                        bx = anchor.x - BubbleGap - bw;
                    }
                    else bx = anchor.x - BubbleGap - bw;        // écran étroit (4:3) : elle passe devant le héros
                }
                bx = Mathf.Clamp(bx, a.x, Mathf.Max(a.x, a.xMax - bw));
                bubble = new Rect(bx, a.y, bw, a.height);
            }
            // Un toucher posé sur la bulle ne doit rien déclencher de ce qu'elle recouvre.
            tapOff = pinned && bubble.Contains(uiStart);

            // --- Le héros et ses emplacements. L'emplacement allumé : celui de la bulle, ou celui où irait l'objet.
            int lit = isWorn ? bagWorn : (show != null ? CmpSlot(show, h) : -1);
            // Un anneau du sac alors que les deux emplacements d'anneau sont pris : on choisit lequel remplacer
            // en touchant l'anneau porté (l'emplacement allumé suit).
            bool ringBoth = pinned && !isWorn && show.kind == ItemKind.Anneau && !show.unid
                && !string.IsNullOrEmpty(h.gear[Database.EqAnneau]) && !string.IsNullOrEmpty(h.gear[Database.EqAnneau2]);
            // Un seul légendaire par héros : l'emplacement de celui que l'objet choisi remplacerait clignote en orange.
            bagLegSlot = show != null && !isWorn && Database.IsLegend(show) && Database.CanWear(show, h.cls) ? Game.OtherLegendSlot(h, lit) : -1;
            int slotTap = DrawBagDoll(h, doll, lit);

            // --- En-tête de la grille : cases occupées, or du groupe, « Trier » (par type, puis du plus rare au moins rare).
            GUI.color = Gold;
            Shadow(new Rect(gx, grid.y, 60f, 28f), "Sac", sWName);
            GUI.color = bagIds.Count >= Database.BagSize ? Bad : Dim;
            GUI.Label(new Rect(gx + 62f, grid.y, 64f, 28f), tBagCount.Pair(bagIds.Count, Database.BagSize), sWRow);
            GUI.color = old;
            GoldLine(new Rect(gx + 132f, grid.y, Mathf.Max(60f, gridW - 132f - 112f), 28f));
            bool sort = WBtn(new Rect(gx + gridW - 104f, grid.y - 3f, 104f, 34f), "Trier");

            // --- La grille
            string tapped = null;
            for (int i = 0; i < cells; i++)
            {
                var cr = BagCellRect(gx, gy, cell, i);
                if (i >= bagIds.Count)
                {
                    Cell(cr, 0);
                    continue;
                }
                string id = bagIds[i];
                var d = Database.Item(id);
                Cell(cr, CellState(d, i == selIdx, i == hoverIdx));
                RarityGlow(cr, d);
                ItemIcon(cr, d, 1f);
                DrawMark(cr, CompareMark(d, h));        // flèche verte ou rouge : mieux ou moins bien que l'objet porté
                int n = g.Count(id);
                if (n > 1) Shadow(new Rect(cr.x, cr.y, cr.width - 7f, cr.height - 5f), Qty[Mathf.Min(n, Qty.Length - 1)], sQty);
                if (Tap(cr)) tapped = id;
            }
            tapOff = false;

            // Les choix se règlent ici, après le dessin : rien ne change sous les doigts au milieu d'une image.
            if (sort)
            {
                g.SortBag();
                bagSel = "";
                bagWorn = -1;
                dropArmed = false;
                GUI.color = old;
                return;
            }
            if (slotTap >= 0 && ringBoth && Database.SlotType(slotTap) == Database.EqAnneau)
            {
                // Bulle d'un anneau du sac ouverte : toucher un anneau porté choisit celui qui sera remplacé.
                bagRing = slotTap;
                legArmedUntil = 0f;
                GUI.color = old;
                return;
            }
            if (slotTap >= 0)
            {
                // Emplacement porté : sa bulle s'ouvre ; le toucher de nouveau (ou un emplacement vide) la referme.
                bagWorn = slotTap != bagWorn && !string.IsNullOrEmpty(h.gear[slotTap]) ? slotTap : -1;
                bagSel = "";
                bagRing = -1;
                dropArmed = false;
                GUI.color = old;
                return;
            }
            if (tapped != null)
            {
                bagSel = tapped == bagSel ? "" : tapped;
                bagWorn = -1;
                bagRing = -1;
                dropArmed = false;
                legArmedUntil = 0f;
                GUI.color = old;
                return;
            }
            if (show == null)
            {
                GUI.color = old;
                return;
            }

            // --- La bulle, par-dessus le reste : fiche de l'objet, comparaison avec l'objet porté, boutons.
            Panel(Grow(bubble, 5f), new Color(0f, 0f, 0f, 0.45f));
            var inner = InfoBox(bubble);
            float foot = (pinned ? BubbleBtnH + 8f : 0f) + (ringBoth ? RingHintH : 0f);
            ItemCard(new Rect(inner.x, inner.y, inner.width, inner.height - foot), show, h, !isWorn, pinned ? FicheBtnW + 6f : 0f);
            if (ringBoth)
            {
                GUI.color = kDim;
                GUI.Label(new Rect(inner.x, inner.yMax - BubbleBtnH - 6f - RingHintH, inner.width, RingHintH),
                    "Il remplacera l'" + Database.EquipNames[lit] + ". Touche l'autre anneau porté pour changer.", sWSmall);
            }
            GUI.color = old;
            // Simple survol à la souris : la fiche seule, les boutons viennent quand on choisit l'objet.
            if (!pinned) return;
            // Petit bouton « Fiche » : la fiche de sa base (ou de l'objet nommé) dans l'encyclopédie.
            if (WBtn(new Rect(inner.xMax - FicheBtnW, inner.y - 2f, FicheBtnW, FicheBtnH), "Fiche"))
            {
                OpenEnc("i:" + (show.generated ? show.baseId : show.id));
                return;
            }

            float half = (inner.width - 10f) * 0.5f;
            var b1 = new Rect(inner.x, inner.yMax - BubbleBtnH, half, BubbleBtnH);
            var b2 = new Rect(b1.xMax + 10f, b1.y, half, BubbleBtnH);
            if (isWorn)
            {
                // Sac plein : l'objet reste porté (Game.Unequip le dit) ; sinon la bulle se referme d'elle-même.
                if (WBtn(b1, "Retirer")) g.Unequip(h, bagWorn);
            }
            else
            {
                if (show.unid)
                {
                    // Objet caché : un parchemin d'identification le révèle sur place.
                    if (WBtn(b1, "Identifier")) g.IdentifyItem(bagSel, true);
                }
                else if (Database.EquipSlot(show.kind) >= 0)
                {
                    if (bagLegSlot < 0)
                    {
                        if (WBtn(b1, ringBoth ? "Remplacer" : "Équiper")) g.UseItemOn(bagSel, h, bagRing);
                    }
                    else
                    {
                        // Le héros porte déjà un légendaire ailleurs : l'échange demande un 2e toucher (2 s).
                        bool armed = Time.unscaledTime < legArmedUntil;
                        if (WBtn(b1, armed ? "Confirmer ?" : "Échanger", armed))
                        {
                            if (armed)
                            {
                                legArmedUntil = 0f;
                                g.UseItemOn(bagSel, h, bagRing);
                            }
                            else legArmedUntil = Time.unscaledTime + Database.LegendSwapConfirm;
                        }
                    }
                }
                else if (show.kind == ItemKind.Potion)
                {
                    if (WBtn(b1, "Utiliser")) g.UseItemOn(bagSel, h);
                }
                else if (show.kind == ItemKind.Parchemin)
                {
                    if (WBtn(b1, "Utiliser"))
                    {
                        if (show.id == Database.PortalScroll)
                        {
                            // Le portail s'incante en jeu : on referme le menu.
                            CloseOverlay();
                            g.TryPortal();
                            return;
                        }
                        // Parchemin d'identification : il révèle le premier objet caché du sac, et on montre sa fiche.
                        string hidden = g.FirstUnid();
                        if (hidden.Length == 0) Toast("Aucun objet à identifier dans le sac");
                        else if (g.IdentifyItem(hidden, true)) bagSel = hidden;
                        return;
                    }
                }
                if (show.kind != ItemKind.Quest && show.kind != ItemKind.Key && WBtn(b2, dropArmed ? "Confirmer ?" : "Jeter", dropArmed))
                {
                    if (dropArmed) g.Drop(bagSel);
                    dropArmed = !dropArmed;
                }
            }

            // Toucher ailleurs que sur la bulle la referme.
            if (Event.current.type == EventType.Repaint && uiReleased && !clickUsed && pressEpoch == epoch && !dragMoved && !bubble.Contains(uiStart))
            {
                clickUsed = true;
                bagSel = "";
                bagWorn = -1;
                dropArmed = false;
            }
        }

        /// Partie gauche de l'écran Sac : nom et classe du héros, le héros en pied (son image de face) sur un socle,
        /// ses 8 cases d'équipement autour de lui (tête, torse, mains et pieds à gauche ; arme, amulette et les
        /// deux anneaux à droite ; silhouette grise si la case est vide), puis ses caractéristiques en petit, avec en vert ce qu'apporte
        /// l'équipement, et son niveau sur la jauge d'expérience. « lit » : emplacement allumé en doré (-1 = aucun).
        /// Renvoie l'emplacement touché, ou -1.
        int DrawBagDoll(Actor h, Rect doll, int lit)
        {
            var old = GUI.color;
            int tapped = -1;
            sWTitleC.fontSize = doll.width < 340f ? 17 : 22;       // « Ilan — Chasseur de l'ombre » doit tenir en 4:3
            Shadow(new Rect(doll.x, doll.y, doll.width, 28f), chTitle, sWTitleC);

            // --- Mesures : les caractéristiques en bas, le héros et ses cases dans ce qui reste.
            float statsY = doll.yMax - DollStatsH;
            // Bêta 0.13 : une ligne pour l'aspect du légendaire porté, juste au-dessus des caractéristiques.
            float aspH = h.aspSlot >= 0 ? DollAspectH : 0f;
            float top = doll.y + 32f, areaH = Mathf.Max(60f, statsY - 12f - aspH - top);
            float cell = Mathf.Floor(Mathf.Clamp(Mathf.Min((areaH - (DollRows - 1) * DollRowGap) / DollRows, doll.width * DollCellShare), DollCellMin, DollCellMax));
            float colH = DollRows * cell + (DollRows - 1) * DollRowGap;
            float y0 = top + Mathf.Max(0f, (areaH - colH) * 0.5f);

            // --- Le héros en pied, de face, sur un socle sombre. Dessiné avant les cases : elles passent devant.
            float hs = Mathf.Max(60f, Mathf.Min((doll.width - 2f * cell - 8f) * DollHeroZoom, areaH));
            var hc = new Vector2(doll.center.x, top + areaH * 0.5f);
            var hr = Around(hc, hs);
            float feet = hr.yMax - hs * 0.06f;
            var cc = h.cls.color;
            Tint(texGlow, Around(hc, hs * 1.3f), new Color(0f, 0f, 0f, 0.6f));
            Tint(texGlow, Around(hc, hs * 1.05f), new Color(cc.r, cc.g, cc.b, 0.25f));
            Tint(texGlow, new Rect(hc.x - hs * 0.42f, feet - hs * 0.085f, hs * 0.84f, hs * 0.17f), new Color(0f, 0f, 0f, 0.9f));
            Tint(texRing, new Rect(hc.x - hs * 0.34f, feet - hs * 0.075f, hs * 0.68f, hs * 0.15f), new Color(Gold.r, Gold.g, Gold.b, 0.75f));
            if (h.face != null)
            {
                float breath = Mathf.Sin(Time.unscaledTime * 2.4f);
                GUI.color = h.dead ? new Color(0.5f, 0.5f, 0.55f, 0.9f) : Color.white;
                GUI.DrawTextureWithTexCoords(new Rect(hr.x, hr.y - 2f * breath, hr.width, hr.height * (1f + 0.012f * breath)), h.face, PickCells[0]);
                GUI.color = old;
            }
            else Tint(texDisc, Scaled(hr, 0.5f), cc);

            // --- Les 8 cases d'équipement : 4 à gauche du héros, 4 à droite (ordre de DollSlots)
            for (int n = 0; n < DollSlots.Length; n++)
            {
                int slot = DollSlots[n];
                var er = new Rect(n < DollRows ? doll.x + 4f : doll.xMax - 4f - cell, y0 + (n % DollRows) * (cell + DollRowGap), cell, cell);
                EquipCell(er, h, slot, slot == lit);
                if (slot == bagLegSlot && Mathf.Repeat(Time.unscaledTime, 0.6f) < 0.4f) FrameLines(Grow(er, 2f), Database.RarityFrame[Database.RarLegend], 4f);
                if (Tap(er)) tapped = slot;
            }
            if (aspH > 0f && DollAspect(h, new Rect(doll.x, statsY - 10f - aspH, doll.width, aspH))) tapped = h.aspSlot;

            // --- Caractéristiques : 2 colonnes, le total et, en vert à droite, la part de l'équipement.
            Rule(new Rect(doll.x, statsY - 9f, doll.width, 6f), false);
            float cw = doll.width * 0.5f;
            bool bonusRoom = cw >= DollBonusMinW;
            for (int k = 0; k < BagStatNames.Length; k++)
            {
                float x = doll.x + (k % 2) * cw, y = statsY + (k / 2) * DollStatRow;
                GUI.color = Dim;
                GUI.Label(new Rect(x, y, DollStatLabelW, DollStatRow), BagStatNames[k], sWLine);
                GUI.color = Color.white;
                GUI.Label(new Rect(x + DollStatLabelW, y, cw - DollStatLabelW, DollStatRow), bagVal[k], sWLine);
                string bonus = chBonus[BagStatSrc[k]];
                if (bonusRoom && bonus.Length > 0)
                {
                    GUI.color = Good;
                    sWLine.alignment = TextAnchor.MiddleRight;
                    GUI.Label(new Rect(x, y, cw - 8f, DollStatRow), bonus, sWLine);
                    sWLine.alignment = TextAnchor.MiddleLeft;
                }
            }
            GUI.color = old;
            // Dernière case : le niveau, sur la jauge d'expérience.
            int need = Game.XpNeed(h.level);
            var xr = new Rect(doll.x + cw + 2f, statsY + 2f * DollStatRow, cw - 6f, DollStatRow);
            Gauge(xr, need > 0 ? (float)h.xp / need : 0f, Gold, uiBarXp);
            Shadow(xr, chLevel, sBarNum);
            return tapped;
        }

        // ------------------------------------------------------------------ onglet Compétences

        /// Onglet Compétences : en haut la barre du héros en 6 grands socles (attaque, mobilité, compétence 1,
        /// compétence 2, ultime au liseré doré, passif). Toucher un socle montre dessous, en grille d'icônes, les
        /// compétences qu'il peut recevoir (bloquées : assombries, cadenas et niveau requis). À droite, la fiche
        /// de la compétence touchée. La toucher une 2e fois l'équipe. Le même écran sert aux compagnons.
        void DrawSkillsTab(Actor h, Rect a)
        {
            if (!ReferenceEquals(h, skHero))
            {
                skHero = h;
                skSlot = Database.SlotSkill1;
                skSel = h.bar[skSlot];
            }
            skSlot = Mathf.Clamp(skSlot, 0, Database.BarSlots - 1);
            if (skSel >= h.cls.skills.Length) skSel = -1;
            var old = GUI.color;
            bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;

            float cardW = Mathf.Clamp(a.width * 0.42f, 300f, 520f);
            var left = new Rect(a.x, a.y, a.width - cardW - 16f, a.height);
            var cr = new Rect(left.xMax + 16f, a.y, cardW, a.height);

            // --- La barre du héros
            float pitch = left.width / Database.BarSlots;
            float sock = Mathf.Clamp(pitch - 10f, 44f, 76f);
            for (int slot = 0; slot < Database.BarSlots; slot++)
            {
                int idx = h.bar[slot];
                var cat = Database.SlotCat(slot);
                bool chosen = slot == skSlot;
                var sr = Around(new Vector2(left.x + pitch * (slot + 0.5f), left.y + sock * 0.5f + 2f), sock);
                if (chosen) Tint(texGlow, Scaled(sr, 1.5f), new Color(Gold.r, Gold.g, Gold.b, 0.55f));
                if (uiSocket != null) GUI.DrawTexture(sr, uiSocket);
                else
                {
                    Tint(texDisc, sr, new Color(0.06f, 0.07f, 0.1f, 0.95f));
                    Tint(texRing, sr, CatColors[(int)cat]);
                }
                if (idx >= 0) SkillPic(Scaled(sr, IconInSocket), h, h.cls.skills[idx], false);
                // Liseré doré : l'emplacement de l'ultime, et l'emplacement choisi.
                if (chosen) Tint(texRing, Scaled(sr, 1.08f), Gold);
                else if (slot == Database.SlotUlt) Tint(texRing, Scaled(sr, 1.04f), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
                var col = new Rect(left.x + pitch * slot, left.y, pitch, sock + 26f);
                GUI.color = chosen ? Gold : CatColors[(int)cat];
                GUI.Label(new Rect(col.x, sr.yMax + 3f, pitch, 18f), SlotShort[slot], sWSmallC);
                GUI.color = old;
                // Pastille dorée : une compétence pas encore regardée attend dans cette catégorie.
                if (blink && h.UnseenIn(slot)) Tint(texDisc, new Rect(sr.xMax - 12f, sr.y, 14f, 14f), Gold);
                if (Tap(col))
                {
                    skSlot = slot;
                    skSel = h.bar[slot];
                    scroll = Vector2.zero;
                }
            }

            // --- Les compétences de la catégorie choisie
            float gy = left.y + sock + 32f;
            var slotCat = Database.SlotCat(skSlot);
            GUI.color = CatColors[(int)slotCat];
            GUI.Label(new Rect(left.x + 2f, gy, left.width - 4f, 22f), Database.CatLists[(int)slotCat], sSkTag);
            GUI.color = old;
            Rule(new Rect(left.x, gy + 22f, left.width, 6f), false);
            var la = new Rect(left.x, gy + 32f, left.width, Mathf.Max(40f, left.yMax - 54f - gy - 32f));
            BeginList(la);
            float lw = la.width - 8f;
            int cols = Mathf.Max(2, Mathf.FloorToInt(lw / 104f));
            float cw = lw / cols;
            const float iconS = 62f, cellH = 108f;
            int shown = 0, equip = -1;
            for (int i = 0; i < h.cls.skills.Length; i++)
            {
                var sk = h.cls.skills[i];
                if (!h.AcceptsCat(skSlot, sk.cat)) continue;
                bool locked = !h.Unlocked(i);
                var cellR = new Rect((shown % cols) * cw, (shown / cols) * cellH, cw, cellH - 4f);
                var ir = new Rect(cellR.center.x - iconS * 0.5f, cellR.y + 6f, iconS, iconS);
                if (i == skSel) Tint(texGlow, Scaled(ir, 1.6f), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
                SkillPic(ir, h, sk, locked);
                if (i == skSel) Box(Grow(ir, 3f), bxGold);
                if (locked) LockPic(ir.center, 32f);
                GUI.color = locked ? Dim : Cream;
                GUI.Label(new Rect(cellR.x + 2f, ir.yMax + 3f, cw - 4f, 18f), sk.name, sWSmallC);
                var sub = new Rect(cellR.x + 2f, ir.yMax + 20f, cw - 4f, 16f);
                if (locked)
                {
                    GUI.color = Dim;
                    GUI.Label(sub, LockShort[Mathf.Clamp(sk.unlock, 0, LockShort.Length - 1)], sWSmallC);
                }
                else if (h.SlotOf(i) >= 0)
                {
                    GUI.color = Gold;
                    GUI.Label(sub, "ÉQUIPÉE", sWSmallC);
                }
                else if (!h.skillSeen[i])
                {
                    GUI.color = Good;
                    GUI.Label(sub, "NOUVEAU", sWSmallC);
                }
                else
                {
                    GUI.color = Dim;
                    GUI.Label(sub, LvText[Mathf.Clamp(h.skillLv[i], 1, 10)], sWSmallC);
                }
                GUI.color = old;
                if (Tap(cellR))
                {
                    // Toucher une 2e fois la compétence déjà choisie l'équipe directement.
                    if (i == skSel && !locked && h.bar[skSlot] != i) equip = i;
                    skSel = i;
                }
                shown++;
            }
            if (shown == 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(4f, 0f, lw - 8f, 60f), "Aucune compétence de cette catégorie pour l'instant.", sWSmall);
                GUI.color = old;
            }
            EndList(shown == 0 ? 64f : ((shown + cols - 1) / cols) * cellH);
            if (equip >= 0 && h.Equip(skSlot, equip)) Toast(h.cls.skills[equip].name + " équipée");

            if (WBtn(new Rect(left.x, left.yMax - 46f, Mathf.Min(250f, left.width), 46f), "Barre conseillée"))
            {
                h.ApplyRecommended();
                skSel = h.bar[skSlot];
            }

            // --- La fiche
            if (skSel < 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(cr.x + 8f, cr.y + 8f, cr.width - 16f, 120f), "Touche un emplacement en haut, puis une compétence pour voir sa fiche et l'équiper.", sWSmall);
                GUI.color = old;
                return;
            }
            DrawSkillCard(h, skSel, InfoBox(cr));
        }

        /// Icône ronde d'une compétence quand son image manque : disque à la couleur de la classe, contour à la
        /// couleur de la catégorie.
        void SkillIcon(Rect r, Actor h, SkillCat cat, bool dim)
        {
            var c = h.cls.color;
            float k = dim ? 0.25f : 0.6f;
            Tint(texDisc, r, new Color(c.r * k, c.g * k, c.b * k, 0.95f));
            var e = CatColors[(int)cat];
            Tint(texRing, r, new Color(e.r, e.g, e.b, dim ? 0.45f : 1f));
        }

        /// Petit cadenas dessiné avec les formes de l'interface (anse en anneau, corps plein), si l'image manque.
        void DrawLock(Rect r)
        {
            var c = new Color(0.85f, 0.85f, 0.9f, 0.95f);
            Tint(texRing, new Rect(r.x + 2f, r.y, r.width - 4f, r.width - 4f), c);
            Panel(new Rect(r.x, r.y + r.height * 0.42f, r.width, r.height * 0.58f), c);
        }

        /// Refait les textes de la fiche quand la compétence montrée, son niveau, son XP ou l'attaque du héros changent.
        void BuildSkillCard(Actor h, int i)
        {
            var sk = h.cls.skills[i];
            int lv = h.skillLv[i], atk = Mathf.RoundToInt(h.atk);
            if (ReferenceEquals(h, fHero) && i == fIdx && lv == fLv && h.skillXp[i] == fXp && atk == fAtk && h.level == fLevel) return;
            fHero = h; fIdx = i; fLv = lv; fXp = h.skillXp[i]; fAtk = atk; fLevel = h.level;

            fLevelText = "niveau " + lv + " / " + Database.SkillMaxLv;
            fXpText = lv >= Database.SkillMaxLv ? "Max" : h.skillXp[i] + " / " + Database.SkillXpCost[lv - 1] + " XP";

            // Effet, avec les vrais chiffres au niveau actuel.
            float power = h.Power(i);
            string num = "";
            switch (sk.kind)
            {
                case SkillKind.Basic:
                    num = h.cls.ranged
                        ? "Dégâts : " + (power * h.cls.combo[0].power).ToString("0.00") + " x ATQ par tir (environ " + Mathf.RoundToInt(h.atk * power * h.cls.combo[0].power) + "). +" + (sk.pmHit * h.cls.combo[0].power).ToString("0.0") + " PM par tir qui touche."
                        : "Coups 1 et 2 : " + (power * h.cls.combo[0].power).ToString("0.00") + " x ATQ. Coup 3 : " + (power * h.cls.combo[h.cls.combo.Length - 1].power).ToString("0.00") + " x ATQ (environ " + Mathf.RoundToInt(h.atk * power * h.cls.combo[h.cls.combo.Length - 1].power) + "), il repousse. PM rendus : " + Mathf.RoundToInt(sk.pmHit) + " x la puissance du coup.";
                    break;
                case SkillKind.Whirl:
                    int hits = sk.hits + (lv >= Database.SkillStep1 ? Database.TourbillonExtraHits : 0);
                    num = hits + " coups de " + (power * sk.hitMult).ToString("0.00") + " x ATQ (environ " + Mathf.RoundToInt(h.atk * power * sk.hitMult) + " chacun).";
                    break;
                case SkillKind.Heal:
                    num = "Soin : environ " + Mathf.RoundToInt(12f + h.atk * power * 1.5f) + " PV.";
                    break;
                case SkillKind.Shield:
                    num = "Absorbe environ " + Mathf.RoundToInt(15f + h.atk * power * 1.5f) + " dégâts.";
                    break;
                case SkillKind.BuffAtk:
                    num = "Bonus actuel : +" + Mathf.RoundToInt(Database.CriAtk * h.LvMult(i) * 100f) + " % d'attaque.";
                    break;
                case SkillKind.BuffCrit:
                    num = "Bonus actuel : +" + Mathf.RoundToInt(Database.BenedictionCrit * h.LvMult(i) * 100f) + " % de critique.";
                    break;
                case SkillKind.Debuff:
                    num = "Effet actuel : +" + Mathf.RoundToInt(Database.FaiblesseVuln * h.LvMult(i) * 100f) + " % de dégâts subis.";
                    break;
                case SkillKind.Taunt:
                    num = "Durée actuelle : " + (sk.duration * h.LvMult(i)).ToString("0.0") + " s.";
                    break;
                case SkillKind.LineShot:
                    num = "Dégâts : " + power.ToString("0.0") + " x ATQ sur le premier ennemi (environ " + Mathf.RoundToInt(h.atk * power) + "), " + (sk.power2 * h.LvMult(i)).ToString("0.0") + " x sur les suivants.";
                    break;
                case SkillKind.Meteor:
                    num = "Dégâts : " + power.ToString("0.0") + " x ATQ (environ " + Mathf.RoundToInt(h.atk * power) + "), puis " + (sk.dot * h.LvMult(i)).ToString("0.00") + " x par seconde pendant " + sk.dotTime + " s.";
                    break;
                case SkillKind.MultiStrike:
                    num = (lv >= Database.SkillStep1 ? Database.EntaillesP5 : sk.hits) + " frappes critiques de " + power.ToString("0.00") + " x ATQ (environ " + Mathf.RoundToInt(h.atk * power * Database.CritMult) + " chacune).";
                    break;
                case SkillKind.Dome:
                    num = "Soin actuel : " + (Database.RempartHeal * h.LvMult(i) * 100f).ToString("0.0") + " % des PV par seconde.";
                    break;
                case SkillKind.Passive:
                    if (sk.id == "rage") num = "Bonus actuel : +" + Mathf.RoundToInt((Database.RageBase + Database.RagePerLv * (lv - 1)) * 100f) + " % de dégâts.";
                    else if (sk.id == "coups_critiques") num = "Bonus actuel : +" + Mathf.RoundToInt((Database.CritBase + Database.CritPerLv * (lv - 1)) * 100f) + " % de critique.";
                    break;
                case SkillKind.Dodge:
                case SkillKind.SelfBuff:
                case SkillKind.HealAll:
                    break;
                default:
                    if (sk.power > 0f) num = "Dégâts : " + power.ToString("0.00") + " x ATQ (environ " + Mathf.RoundToInt(h.atk * power) + ").";
                    break;
            }
            fBody = num.Length > 0 ? sk.desc + "\n" + num : sk.desc;

            // Coût et recharge.
            float cd = h.Cooldown(i);
            int max = h.MaxCharges(i);
            float cost = h.Cost(i);
            if (sk.cat == SkillCat.Passif) fCost = "Toujours actif quand il est équipé";
            else if (sk.cat == SkillCat.Attaque) fCost = "Sans PM, sans recharge";
            else
            {
                fCost = cost > 0f ? Mathf.RoundToInt(cost) + " PM" : "Sans PM";
                if (max > 1) fCost += " · " + max + " charges, une toutes les " + cd.ToString("0.0") + " s";
                else if (cd > 0f) fCost += " · recharge " + cd.ToString("0.0") + " s";
                if (sk.cat == SkillCat.Ultime) fCost += " (1 s de moins par ennemi tué)";
            }

            fNext = lv >= Database.SkillMaxLv ? "Niveau maximal atteint" : (sk.perLv.Length > 0 ? "Niveau suivant : " + sk.perLv : "");
            fP5 = sk.p5.Length > 0 ? "Niv 5 : " + sk.p5 : "";
            fP10 = sk.p10.Length > 0 ? "Niv 10 : " + sk.p10 : "";
        }

        /// Fiche d'une compétence dans « cr » : grande icône, nom, catégorie, niveau, barre d'XP, effet chiffré,
        /// coût, paliers 5 et 10, et les deux boutons (Équiper ou Retirer, réglage de l'IA).
        /// Les couleurs « k… » s'adaptent au fond (parchemin clair ou cadre sombre).
        void DrawSkillCard(Actor h, int i, Rect cr)
        {
            var sk = h.cls.skills[i];
            bool locked = !h.Unlocked(i);
            if (!locked) h.skillSeen[i] = true;        // montrée dans la fiche : elle n'est plus « nouvelle »
            BuildSkillCard(h, i);
            int lv = h.skillLv[i];
            float x = cr.x, w = cr.width, y = cr.y;
            var old = GUI.color;

            // Grande icône, puis nom, catégorie et niveau à sa droite.
            var pic = new Rect(x, y, 72f, 72f);
            SkillPic(pic, h, sk, locked);
            if (locked) LockPic(pic.center, 36f);
            float tx = pic.xMax + 12f, tw = Mathf.Max(40f, w - 84f);
            GUI.color = kTitle;
            GUI.Label(new Rect(tx, y, tw, 28f), sk.name, sWName);
            GUI.color = kDim;
            GUI.Label(new Rect(tx, y + 28f, tw, 20f), Database.CatNames[(int)sk.cat], sWLine);
            GUI.color = kText;
            GUI.Label(new Rect(tx, y + 49f, tw, 20f), locked ? sk.lockText : fLevelText, sWLine);
            GUI.color = old;
            y += 78f;

            // Barre d'XP chiffrée.
            if (!locked)
            {
                float ratio = lv >= Database.SkillMaxLv ? 1f : (float)h.skillXp[i] / Database.SkillXpCost[lv - 1];
                var br = new Rect(x, y, w, 26f);
                Gauge(br, ratio, Gold, uiBarXp);
                Shadow(br, fXpText, sBarNum);
            }
            y += 32f;

            // Le texte occupe la place libre entre la barre d'XP et les boutons.
            const float btnH = 48f, stepH = 40f, lineH = 22f;
            float bottom = cr.yMax - btnH - 8f;
            // Bêta 0.13 : l'aspect du légendaire porté touche cette compétence : une ligne orange le dit.
            bool modded = h.aspect != null && h.aspect.skill == sk.id;
            float bodyH = Mathf.Max(44f, bottom - y - lineH * (modded ? 3f : 2f) - stepH * 2f - 6f);
            GUI.color = kText;
            GUI.Label(new Rect(x, y, w, bodyH), fBody, sWSmall);
            y += bodyH;
            if (modded)
            {
                StarAt(new Rect(x, y + 2f, 18f, 18f), kRarity[Database.RarLegend]);
                GUI.color = kRarity[Database.RarLegend];
                GUI.Label(new Rect(x + 22f, y, w - 22f, lineH), "Modifiée par l'" + h.aspect.name, sWLine);
                y += lineH;
            }
            // Lien vers l'encyclopédie : les aspects qui modifient cette compétence.
            if (Database.EncAspectsOf(sk.id).Count > 0 && WBtn(new Rect(cr.xMax - 104f, cr.y + 44f, 104f, 30f), "Aspects"))
            {
                OpenEnc("s:" + sk.id);
                GUI.color = old;
                return;
            }
            GUI.color = kTitle;
            GUI.Label(new Rect(x, y, w, lineH), fCost, sWLine);
            y += lineH;
            GUI.color = kDim;
            GUI.Label(new Rect(x, y, w, lineH), fNext, sWLine);
            y += lineH + 4f;
            // Paliers : estompés tant qu'ils ne sont pas atteints, mis en valeur une fois acquis.
            GUI.color = !locked && lv >= Database.SkillStep1 ? kGood : kDim;
            GUI.Label(new Rect(x, y, w, stepH), fP5, sWSmall);
            y += stepH;
            GUI.color = !locked && lv >= Database.SkillStep2 ? kGood : kDim;
            GUI.Label(new Rect(x, y, w, stepH), fP10, sWSmall);
            GUI.color = old;

            // Boutons : Équiper ou Retirer à gauche, réglage de l'IA à droite.
            float by = cr.yMax - btnH, bw = (w - 10f) * 0.5f;
            var b1 = new Rect(x, by, bw, btnH);
            var b2 = new Rect(x + bw + 10f, by, bw, btnH);
            if (locked)
            {
                GUI.color = kDim;
                GUI.Label(new Rect(x, by, w, btnH), sk.lockText, sWLine);
                GUI.color = old;
                return;
            }
            int at = h.SlotOf(i);
            if (h.bar[skSlot] == i)
            {
                // L'attaque de base ne se retire pas : on la remplace par une autre.
                if (skSlot != Database.SlotAttack)
                {
                    if (WBtn(b1, "Retirer")) h.Unequip(skSlot);
                }
                else
                {
                    GUI.color = kDim;
                    GUI.Label(b1, "Équipée", sWLine);
                    GUI.color = old;
                }
            }
            else if (h.Accepts(skSlot, i))
            {
                if (WBtn(b1, "Équiper") && h.Equip(skSlot, i)) Toast(sk.name + " équipée");
            }
            // L'IA ne se règle que pour ce qu'un compagnon peut choisir de lancer.
            if (at >= 0 && sk.cat != SkillCat.Passif && sk.cat != SkillCat.Attaque)
            {
                if (WBtn(b2, AiLabels[Mathf.Clamp(h.aiMode[i], 0, 2)])) h.aiMode[i] = (h.aiMode[i] + 1) % 3;
            }
        }

        /// La liste des quêtes (en cours, terminées). L'onglet lui-même, avec le Carnet des Échos : HudLangue.cs.
        void DrawQuestList(Rect a)
        {
            BeginList(a);
            float lw = a.width - 8f;
            float y = 0f;
            for (int pass = 1; pass <= 2; pass++)
            {
                var old = GUI.color;
                GUI.color = Gold;
                GUI.Label(new Rect(0, y, lw, 28), pass == 1 ? "En cours" : "Terminées (" + g.QuestsDone() + " / " + Database.Quests.Count + ")", sWName);
                GUI.color = old;
                y += 32f;
                bool any = false;
                foreach (var q in Database.Quests)
                {
                    if (g.St(q.id) != pass) continue;
                    any = true;
                    Tint(texDiamond, new Rect(4, y + 6, 14, 14), q.main ? Gold : new Color(0.7f, 0.75f, 0.85f));
                    GUI.color = pass == 1 ? Cream : Dim;
                    GUI.Label(new Rect(28, y, lw - 36, 26), q.title + (pass == 1 ? g.Progress(q) : ""), sWRow);
                    if (pass == 1)
                    {
                        // Bêta 0.15c : objectif atteint : la ligne dit à qui rendre la quête, en doré.
                        string back = g.TurnInName(q);
                        GUI.color = back.Length > 0 ? Gold : Dim;
                        GUI.Label(new Rect(28, y + 26, lw - 36, 40), back.Length > 0 ? "Objectif atteint. Retourne voir " + back + "." : g.Summary(q), sWSmall);
                        y += 72f;
                    }
                    else y += 30f;
                    GUI.color = old;
                }
                if (!any)
                {
                    GUI.color = Dim;
                    GUI.Label(new Rect(28, y, lw - 36, 24), pass == 1 ? "Aucune quête en cours. Les villageois marqués d'un « ! » ont besoin d'aide." : "Aucune pour l'instant.", sWSmall);
                    GUI.color = old;
                    y += 30f;
                }
                y += 16f;
            }
            EndList(y);
        }

        // ------------------------------------------------------------------ options

        void DrawOptionsScreen()
        {
            DrawBackdrop(texTitle, 0.82f);
            if (Btn(new Rect(16, 14, 150, 60), "Retour")) { SetMode(Mode.Title); return; }
            Shadow(new Rect(170, 10, vw - 340, 70), "Options", sBig);
            float w = Mathf.Min(900f, vw - 40f);
            DrawOptions(new Rect(vw * 0.5f - w * 0.5f, 110, w, VH - 130), false);
        }

        /// Réglages : volumes, manette, et le confort des combats (secousses, arrêt sur image, effets, chiffres de
        /// dégâts : tout se coupe ou s'atténue). En jeu s'y ajoutent la sauvegarde et le retour à l'écran titre.
        void DrawOptions(Rect a, bool inGame)
        {
            const float rowH = 52f, gap = 8f;
            float y = a.y;
            float m = VolumeRow(new Rect(a.x, y, a.width, rowH), "Musique", Settings.music, tVolMusic);
            y += rowH + gap;
            float e = VolumeRow(new Rect(a.x, y, a.width, rowH), "Effets sonores", Settings.sfx, tVolSfx);
            y += rowH + gap;
            bool changed = !Mathf.Approximately(m, Settings.music) || !Mathf.Approximately(e, Settings.sfx);
            Settings.music = m;
            Settings.sfx = e;

            float half = (a.width - gap) * 0.5f;
            float x2 = a.x + half + gap;
            if (Btn(new Rect(a.x, y, half, rowH), Settings.joyFixed ? "Manette : fixe" : "Manette : flottante", sTab))
            {
                Settings.joyFixed = !Settings.joyFixed;
                changed = true;
            }
            if (Btn(new Rect(x2, y, half, rowH), Settings.ShakeNames[Mathf.Clamp(Settings.shakeMode, 0, 2)], sTab))
            {
                // Non, douces (amplitudes divisées par deux), normales.
                Settings.shakeMode = (Settings.shakeMode + 1) % 3;
                changed = true;
            }
            y += rowH + gap;
            if (Btn(new Rect(a.x, y, half, rowH), Settings.hitStop ? "Arrêt sur image : oui" : "Arrêt sur image : non", sTab))
            {
                Settings.hitStop = !Settings.hitStop;
                changed = true;
            }
            if (Btn(new Rect(x2, y, half, rowH), Settings.fxLow ? "Effets : réduits" : "Effets : complets", sTab))
            {
                Settings.fxLow = !Settings.fxLow;
                changed = true;
            }
            y += rowH + gap;
            if (Btn(new Rect(a.x, y, half, rowH), Settings.NumberNames[Mathf.Clamp(Settings.numbers, 0, 2)], sTab))
            {
                Settings.numbers = (Settings.numbers + 1) % 3;
                changed = true;
            }
            // Squelettes (specs/squelettes.md) : coupé, les personnages reprennent leur image fixe.
            if (Btn(new Rect(x2, y, half, rowH), Settings.rigs ? "Animations détaillées : oui" : "Animations détaillées : non", sTab))
            {
                Settings.rigs = !Settings.rigs;
                changed = true;
            }
            y += rowH + gap;
            // Chapitre 1 : bulles des Échos en combat (celles des boss restent toujours).
            if (Btn(new Rect(a.x, y, half, rowH), Settings.echoBubbles ? "Paroles des Échos : oui" : "Paroles des Échos : non", sTab))
            {
                Settings.echoBubbles = !Settings.echoBubbles;
                changed = true;
            }
            if (changed) Settings.Save();

            y += rowH + gap;
            if (!inGame)
            {
                GUI.Label(new Rect(a.x, y, a.width, 30), Settings.joyFixed
                    ? "Manette fixe : elle reste en bas à gauche."
                    : "Manette flottante : elle apparaît là où tu poses le pouce, dans la moitié gauche de l'écran.", sSmall);
                return;
            }
            if (Btn(new Rect(a.x, y, half, rowH), "Sauvegarder", sTab))
            {
                g.Save();
                Toast("Partie sauvegardée");
            }
            if (Btn(new Rect(x2, y, half, rowH), "Écran titre (sauvegarde)", sTab)) g.ToTitle();
            y += rowH + gap;
            GUI.Label(new Rect(a.x, y, a.width, 30), "Sauvegarde automatique : changement de carte, chaque minute hors combat, auberge.   " + Database.Version, sSmall);
        }

        /// Ligne de volume : gros boutons - et + (plus sûrs au pouce qu'une glissière), jauge et pourcentage.
        float VolumeRow(Rect r, string label, float value, Txt cache)
        {
            float lw = Mathf.Min(260f, r.width * 0.3f);
            GUI.Label(new Rect(r.x, r.y, lw, r.height), label, sTextMid);
            float bx = r.x + lw;
            float barW = Mathf.Max(60f, r.xMax - bx - 84f * 2f - 100f);
            int steps = Mathf.RoundToInt(Mathf.Clamp01(value) * 10f);
            if (Btn(new Rect(bx, r.y, 76, r.height), "-")) steps--;
            Bar(new Rect(bx + 84, r.y + r.height * 0.5f - 9f, barW, 18), steps / 10f, Gold);
            if (Btn(new Rect(bx + 92 + barW, r.y, 76, r.height), "+")) steps++;
            steps = Mathf.Clamp(steps, 0, 10);
            GUI.Label(new Rect(bx + 180 + barW, r.y, 90, r.height), cache.Of(null, steps * 10, "", "", " %"), sTextMid);
            return steps / 10f;
        }

        // ------------------------------------------------------------------ coffre de l'auberge

        /// Grille d'objets (coffre ou sac) : « cols » x « rows » cases de côté « cell », remplies avec « ids »
        /// (quantités lues dans « box »). Renvoie l'identifiant de l'objet touché, ou "". L'objet survolé à la
        /// souris est retenu dans « stashHover ».
        string ItemGrid(float x0, float y0, float cell, int cols, int rows, List<string> ids, Dictionary<string, int> box, Vector2 mouse)
        {
            string tapped = "";
            for (int i = 0; i < cols * rows; i++)
            {
                var cr = new Rect(x0 + (i % cols) * (cell + BagGap), y0 + (i / cols) * (cell + BagGap), cell, cell);
                if (i >= ids.Count)
                {
                    Cell(cr, 0);
                    continue;
                }
                var d = Database.Item(ids[i]);
                bool over = cr.Contains(mouse);
                if (over) stashHover = d;
                Cell(cr, CellState(d, false, over));
                RarityGlow(cr, d);
                ItemIcon(cr, d, 1f);
                int n;
                if (box.TryGetValue(ids[i], out n) && n > 1) Shadow(new Rect(cr.x, cr.y, cr.width - 7f, cr.height - 5f), Qty[Mathf.Min(n, Qty.Length - 1)], sQty);
                if (Tap(cr)) tapped = ids[i];
            }
            return tapped;
        }

        /// Fenêtre du coffre : à gauche le coffre (40 cases), à droite le sac (32 cases), dans le même cadre que le
        /// menu. Toucher un objet le fait passer de l'un à l'autre (toute la pile d'un coup). Un bouton « Trier »
        /// sous chaque titre. En bas : le nom et les bonus de l'objet survolé, ou la dernière action.
        void DrawStash()
        {
            Panel(full, new Color(0.01f, 0.02f, 0.04f, MenuDark));
            Rect a = Frame(new Rect(6f, 4f, vw - 12f, VH - 8f));
            var old = GUI.color;
            GUI.color = Gold;
            Shadow(new Rect(a.x, a.y, Mathf.Max(60f, a.width - 250f), 44f), "Coffre de l'auberge", sWName);
            GUI.color = old;
            GoldLine(new Rect(a.xMax - 220f, a.y + 8f, 150f, 28f));
            if (CloseBtn(new Rect(a.xMax - 48f, a.y, 48f, 48f))) { CloseOverlay(); return; }
            Rule(new Rect(a.x, a.y + TopRowH, a.width, 10f), true);

            var body = new Rect(a.x, a.y + TopRowH + 14f, a.width, a.height - TopRowH - 14f);
            const float headH = 40f, footH = 30f, midGap = 20f;
            float halfW = (body.width - midGap) * 0.5f;
            float cell = Mathf.Floor(Mathf.Min((halfW - BagGap * (StashCols - 1)) / StashCols, (body.height - headH - footH - BagGap * (StashRows - 1)) / StashRows));
            cell = Mathf.Clamp(cell, 30f, 84f);
            float gridW = StashCols * cell + (StashCols - 1) * BagGap;
            float lx = body.x + Mathf.Max(0f, (halfW - gridW) * 0.5f);
            float rx = body.x + halfW + midGap + Mathf.Max(0f, (halfW - gridW) * 0.5f);
            float gy = body.y + headH;

            // Contenu, recopié avant d'être parcouru : un transfert modifie le coffre et le sac.
            stashIds.Clear();
            foreach (var kv in g.stash)
                if (kv.Value > 0 && Database.Item(kv.Key) != null) stashIds.Add(kv.Key);
            bagIds.Clear();
            foreach (var kv in g.inv)
                if (kv.Value > 0 && Database.Item(kv.Key) != null) bagIds.Add(kv.Key);

            // --- Titres, cases occupées et boutons « Trier »
            GUI.color = Gold;
            Shadow(new Rect(lx, body.y, 90f, 30f), "Coffre", sWName);
            Shadow(new Rect(rx, body.y, 60f, 30f), "Sac", sWName);
            GUI.color = stashIds.Count >= Database.StashSize ? Bad : Dim;
            GUI.Label(new Rect(lx + 92f, body.y, 70f, 30f), tStashCount.Pair(stashIds.Count, Database.StashSize), sWRow);
            GUI.color = bagIds.Count >= Database.BagSize ? Bad : Dim;
            GUI.Label(new Rect(rx + 62f, body.y, 70f, 30f), tStashBag.Pair(bagIds.Count, Database.BagSize), sWRow);
            GUI.color = old;
            bool sortStash = WBtn(new Rect(lx + gridW - 104f, body.y - 2f, 104f, 34f), "Trier");
            bool sortBag = WBtn(new Rect(rx + gridW - 104f, body.y - 2f, 104f, 34f), "Trier");

            // --- Les deux grilles
            stashHover = null;
            Vector2 mouse = InputBridge.HasHover ? ToGui(InputBridge.HoverPos) : new Vector2(-9999f, -9999f);
            string take = ItemGrid(lx, gy, cell, StashCols, StashRows, stashIds, g.stash, mouse);
            string put = ItemGrid(rx, gy, cell, BagCols, BagRows, bagIds, g.inv, mouse);

            // --- Bas de la fenêtre : l'objet survolé (souris), sinon la dernière action, sinon le mode d'emploi.
            var foot = new Rect(body.x, body.yMax - footH + 4f, body.width, footH - 4f);
            if (stashHover != null)
            {
                GUI.color = RarityColors[Database.Rar(stashHover)];
                GUI.Label(new Rect(foot.x, foot.y, foot.width * 0.4f, foot.height), stashHover.name, sWRow);
                GUI.color = Dim;
                GUI.Label(new Rect(foot.x + foot.width * 0.4f, foot.y, foot.width * 0.6f, foot.height), ItemLine(stashHover), sWLine);
            }
            else
            {
                GUI.color = Dim;
                GUI.Label(foot, stashNote.Length > 0 ? stashNote : "Touche un objet pour le ranger au coffre ou le reprendre. Le coffre est commun à tout le groupe.", sWLine);
            }
            GUI.color = old;

            // Les actions après le dessin : elles changent les listes que l'on vient de parcourir.
            if (sortStash) { g.SortStash(); stashNote = "Coffre trié"; }
            else if (sortBag) { g.SortBag(); stashNote = "Sac trié"; }
            else if (take.Length > 0)
            {
                var d = Database.Item(take);
                if (g.FromStash(take) && d != null) stashNote = "Repris : " + d.name;
            }
            else if (put.Length > 0)
            {
                var d = Database.Item(put);
                if (g.ToStash(put) && d != null) stashNote = "Rangé au coffre : " + d.name;
            }
        }

        // ------------------------------------------------------------------ choix de la partie

        /// Ouvre l'écran « Choisir une partie » : 3 emplacements de sauvegarde.
        void OpenSlots()
        {
            SetMode(Mode.Slots);
            slotArmed = 0;
            RefreshSlots();
        }

        /// Relit les 3 emplacements et prépare ce que l'écran en montre (héros, niveau, temps de jeu, lieu).
        void RefreshSlots()
        {
            for (int i = 0; i < Database.SaveSlots; i++)
            {
                bool fromBackup;
                var data = g.ReadSlot(i + 1, out fromBackup);
                slUsed[i] = data != null;
                slTex[i] = null;
                slColor[i] = Color.gray;
                slLine[i] = "";
                slPlace[i] = "";
                if (data == null)
                {
                    // Vide, ou perdu : ni la sauvegarde ni sa copie de secours ne se lisent.
                    slName[i] = g.SlotHasSave(i + 1) ? "Sauvegarde illisible" : "Emplacement libre";
                    continue;
                }
                var hero = data.heroes[0];
                var cls = Database.Class(hero.cls);
                slName[i] = hero.name + " — " + cls.name;
                slLine[i] = "Niveau " + Mathf.Max(1, hero.level) + "  ·  " + TimeText(data.playTime);
                MapDef place;
                if (!Database.Maps.TryGetValue(data.mapId ?? "", out place)) place = Database.Maps[Database.TownMap];
                slPlace[i] = place.name + (data.heroes.Count > 1 ? "  ·  groupe de " + data.heroes.Count : "") + (fromBackup ? "  ·  copie de secours" : "");
                slTex[i] = Art.Texture("heros_" + cls.id);
                slColor[i] = cls.color;
            }
        }

        /// Écran « Choisir une partie » : une carte par emplacement, avec le héros, son niveau, le temps de jeu
        /// et le lieu, et les boutons Continuer et Nouvelle partie. Recommencer sur un emplacement occupé
        /// demande un second toucher (l'ancienne partie sera remplacée à la première sauvegarde).
        void DrawSlots()
        {
            DrawBackdrop(texTitle, 0.72f);
            if (Btn(new Rect(16, 14, 150, 60), "Retour")) { SetMode(Mode.Title); return; }
            Shadow(new Rect(170, 10, vw - 340, 70), "Choisir une partie", sBig);

            int count = Database.SaveSlots;
            float cw = Mathf.Min(SlotCardW, (vw - 32f - SlotGap * (count - 1)) / count);
            float ch = Mathf.Min(SlotCardH, VH - 110f - 60f);
            float x0 = vw * 0.5f - (cw * count + SlotGap * (count - 1)) * 0.5f, y0 = 104f;
            int last = g.LastSlot;
            var old = GUI.color;
            int startNew = 0, resume = 0;
            for (int i = 0; i < count; i++)
            {
                var r = new Rect(x0 + i * (cw + SlotGap), y0, cw, ch);
                Box(r, bxDark);
                // Liseré doré : la dernière partie jouée.
                if (slUsed[i] && i + 1 == last) Box(r, bxGold);
                GUI.color = Gold;
                GUI.Label(new Rect(r.x, r.y + 10f, r.width, 30f), SlotTitles[i], sCenter);
                GUI.color = old;

                // Médaillon du héros (ou un rond vide).
                float ms = Mathf.Min(132f, ch * 0.3f);
                var face = Around(new Vector2(r.center.x, r.y + 50f + ms * 0.5f), ms);
                Tint(texDisc, face, new Color(slColor[i].r * 0.22f + 0.03f, slColor[i].g * 0.22f + 0.03f, slColor[i].b * 0.22f + 0.05f, 0.96f));
                if (slTex[i] != null) GUI.DrawTextureWithTexCoords(Scaled(face, 0.78f), slTex[i], FaceCrop);
                Tint(texRing, face, slUsed[i] ? Color.Lerp(slColor[i], Gold, 0.5f) : new Color(0.5f, 0.5f, 0.55f, 0.7f));

                float ty = face.yMax + 10f;
                GUI.color = slUsed[i] ? Color.white : Dim;
                GUI.Label(new Rect(r.x + 8f, ty, r.width - 16f, 30f), slName[i], sCenter);
                GUI.color = old;
                GUI.Label(new Rect(r.x + 8f, ty + 32f, r.width - 16f, 26f), slLine[i], sCenterSmall);
                GUI.color = Dim;
                GUI.Label(new Rect(r.x + 8f, ty + 58f, r.width - 16f, 26f), slPlace[i], sCenterSmall);
                GUI.color = old;

                // Boutons, toujours en bas de la carte.
                float bx = r.x + 16f, bw = r.width - 32f;
                bool armed = slotArmed == i + 1;
                if (slUsed[i])
                {
                    if (Btn(new Rect(bx, r.yMax - 146f, bw, 64f), "Continuer", sBtnBig)) resume = i + 1;
                    if (Btn(new Rect(bx, r.yMax - 72f, bw, 56f), armed ? "Remplacer cette partie ?" : "Nouvelle partie", sTab))
                    {
                        if (armed) startNew = i + 1;
                        else slotArmed = i + 1;
                    }
                    if (armed) Box(new Rect(bx, r.yMax - 72f, bw, 56f), bxGold);
                }
                else if (Btn(new Rect(bx, r.yMax - 80f, bw, 64f), "Nouvelle partie")) startNew = i + 1;
            }
            GUI.Label(new Rect(20, VH - 46, vw - 40, 28), "La partie se sauvegarde toute seule, avec une copie de secours.   " + Database.Version, sCenterSmall);

            if (resume > 0)
            {
                g.saveSlot = resume;
                g.ContinueGame();
            }
            else if (startNew > 0)
            {
                // La partie commence sur cet emplacement ; il n'est écrit qu'à la première sauvegarde.
                g.saveSlot = startNew;
                slotArmed = 0;
                OpenClassPick();
            }
        }

        // ------------------------------------------------------------------ fin de chapitre

        void DrawChapterEnd()
        {
            DrawBackdrop(texEnd, 0.78f);
            Shadow(new Rect(0, 56, vw, 84), Database.EndTitle, sTitle);
            Shadow(new Rect(0, 140, vw, 40), Database.ChapterLabel + " — " + Database.ChapterName, sCenter);

            const float gap = 14f;
            float tw = Mathf.Min(260f, (vw - 40f - gap * 3f) / 4f);
            float x0 = vw * 0.5f - (tw * 4f + gap * 3f) * 0.5f;
            for (int i = 0; i < 4; i++)
            {
                var r = new Rect(x0 + i * (tw + gap), 210, tw, 130);
                Box(r, bxDark);
                GUI.Label(new Rect(r.x, r.y + 14, r.width, 56), endValues[i], sValue);
                GUI.Label(new Rect(r.x + 6, r.y + 76, r.width - 12, 44), EndLabels[i], sCenterSmall);
            }

            Shadow(new Rect(40, 358, vw - 80, 100), Database.ChapterTeaser, sCenter);

            float bw1 = 360f, bw2 = 260f, bx = vw * 0.5f - (bw1 + bw2 + 20f) * 0.5f;
            if (Btn(new Rect(bx, 476, bw1, 76), "Continuer à explorer")) { SetMode(Mode.Play); nextQuestRefresh = 0f; }
            if (Btn(new Rect(bx + bw1 + 20f, 476, bw2, 76), "Écran titre")) g.ToTitle();
            GUI.Label(new Rect(20, VH - 46, vw - 40, 28), "Partie sauvegardée.   " + Database.Version, sCenterSmall);
        }
    }
}

using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    [System.Serializable]
    public class HeroSave
    {
        public string cls, name, weapon, armor;
        public int level, xp;
        // Ancien système (avant la bêta 0.7) : points à répartir et niveaux des 3 compétences de la classe, dans
        // l'ordre de ClassDef.legacy. Encore lus pour convertir une ancienne sauvegarde ; plus jamais remplis.
        public int sp;
        public int[] skillLv, ai;
        // Ajoutés en bêta 0.7 (absents d'une ancienne sauvegarde : « ver » vaut alors 0 et tout est converti).
        public int ver;                                         // 2 = barre de combat et progression à l'usage
        public List<string> skIds = new List<string>();         // compétences de niveau > 1 ou avec de l'XP
        public List<int> skLv = new List<int>();                // même ordre que skIds
        public List<int> skXp = new List<int>();                // XP dans le niveau en cours
        public string[] bar;                                    // 6 id : attaque, mobilité, comp. 1, comp. 2, doré, passif ("" = vide)
        public List<string> aiIds = new List<string>();         // réglage d'IA par compétence (0 Normal, 1 Élevé, 2 Off)
        public List<int> aiModes = new List<int>();
        public List<string> skSeen = new List<string>();        // compétences débloquées déjà regardées dans le menu
        // Ajouté en bêta 0.8 : les 6 emplacements d'équipement (ordre de Database.Eq…). Absent d'une ancienne
        // sauvegarde : on relit alors « weapon » et « armor », qui restent écrits pour les versions précédentes.
        // Bêta 0.14 : 8 emplacements (les 6 d'avant dans le même ordre, puis Anneau 1 et Anneau 2). Une
        // sauvegarde à 6 emplacements se lit telle quelle : son ancien bijou va à l'Amulette ou à l'Anneau 1
        // selon son type (voir Game.ReadGear).
        public string[] gear;
    }

    [System.Serializable]
    public class SaveData
    {
        public List<HeroSave> heroes = new List<HeroSave>();
        public int gold;
        public List<string> invIds = new List<string>();
        public List<int> invCounts = new List<int>();
        public List<string> qIds = new List<string>();
        public List<int> qStates = new List<int>();
        public List<int> qProg = new List<int>();
        public List<string> bosses = new List<string>();
        // Ajoutés en bêta 0.4 : absents des anciennes sauvegardes, ils valent alors 0.
        public float playTime;
        public int kills;
        // Ajoutés en bêta 0.8 (absents avant : « fileVer » vaut alors 0 et le portail est fermé).
        public int fileVer;                 // 3 = bêta 0.8 (parchemins de portail déjà donnés)
        public bool portalOpen;
        public string portalMap = "";
        public float portalBackX, portalBackY, portalGateX, portalGateY;
        // Ajoutés en bêta 0.9 (absents avant : listes vides, coffre vide, reprise au village).
        public List<GenItemSave> gen = new List<GenItemSave>();     // objets générés du sac, du coffre et de l'équipement
        public int genNext;                                         // numéro du prochain objet généré
        public List<string> stashIds = new List<string>();          // coffre de l'auberge
        public List<int> stashCounts = new List<int>();
        public string mapId = "";                                   // carte où la partie a été sauvegardée
        // Ajouté avec le Marais (absent avant : aucun drapeau) : balises allumées, coffres ouverts, pages lues,
        // cartes déjà visitées, répliques déjà dites.
        public List<string> flags = new List<string>();
        // Ajouté en bêta 0.11 (absent avant : 0) : fragments de récupération rendus par Bram.
        public int shards;
        // Ajoutés en bêta 0.13 (absents avant : listes vides et 0). Légendaires : recueil des aspects (ids et
        // meilleures qualités, même ordre), garde-chance.
        public List<string> codexIds = new List<string>();
        public List<int> codexQ = new List<int>();
        public int legPity;
        // Encyclopédie : victoires par monstre (et par élite nommée « id:nom »), bases et objets fixes déjà
        // obtenus avec leurs raretés (1 commun, 2 magique, 4 rare, 8 légendaire). Simple information sur les
        // fiches : depuis la bêta 0.14, l'encyclopédie montre tout dès le début. Les champs « encAspSeen »,
        // « encNpcs » et « encNew » de la 0.13 (découverte progressive, points dorés) ne sont plus ni écrits ni
        // lus : JsonUtility ignore un champ inconnu, une sauvegarde 0.13 se charge donc sans rien perdre.
        public List<string> encMobIds = new List<string>();
        public List<int> encMobKills = new List<int>();
        public List<string> encItemIds = new List<string>();
        public List<int> encItemMask = new List<int>();
        // Ajoutés au chapitre 1 (fileVer 8 ; absents avant : listes vides). Langue des Échos : mots appris (ordre
        // d'apprentissage) et clé de leur source (même ordre), phrases entendues, phrases comprises. Garde du
        // légendaire propre à chaque boss : victoires de suite sans lui (ids et compteurs, même ordre).
        public List<string> words = new List<string>();
        public List<string> wordSrc = new List<string>();
        public List<string> heard = new List<string>();
        public List<string> understood = new List<string>();
        public List<string> sigIds = new List<string>();
        public List<int> sigMiss = new List<int>();
    }

    /// Réglages du joueur, enregistrés à part de la sauvegarde (ils survivent à une nouvelle partie).
    public static class Settings
    {
        public static float music = 0.8f, sfx = 0.8f;      // volumes de 0 à 1
        public static bool joyFixed;                       // manette fixe (sinon flottante)
        // Bêta 0.10 : confort (specs/coups-0.10.md § 8). Tout se coupe ou s'atténue.
        public static int shakeMode = 2;                   // secousses d'écran : 0 = non, 1 = douces, 2 = normales
        public static bool hitStop = true;                 // arrêt sur image à l'impact
        public static bool fxLow;                          // effets réduits (moitié moins de particules)
        public static int numbers;                         // chiffres de dégâts : 0 = tous, 1 = les miens, 2 = aucun
        public static bool rigs = true;                    // animations détaillées (squelettes, specs/squelettes.md)
        public static bool echoBubbles = true;             // chapitre 1 : bulles des Échos en combat (jamais coupées pour un boss)
        public static readonly string[] ShakeNames = { "Secousses : non", "Secousses : douces", "Secousses : normales" };
        public static readonly string[] NumberNames = { "Chiffres de dégâts : tous", "Chiffres de dégâts : les miens", "Chiffres de dégâts : aucun" };

        const string Prefix = "brumeval_opt_";

        public static void Load()
        {
            music = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "musique", 0.8f));
            sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "effets", 0.8f));
            joyFixed = PlayerPrefs.GetInt(Prefix + "manette_fixe", 0) == 1;
            // L'ancien réglage « secousses » oui / non devient Normales / Non.
            int oldShake = PlayerPrefs.GetInt(Prefix + "secousses", 1);
            shakeMode = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "secousses_force", oldShake == 1 ? 2 : 0), 0, 2);
            hitStop = PlayerPrefs.GetInt(Prefix + "arret_image", 1) == 1;
            fxLow = PlayerPrefs.GetInt(Prefix + "effets_reduits", 0) == 1;
            numbers = Mathf.Clamp(PlayerPrefs.GetInt(Prefix + "chiffres", 0), 0, 2);
            // Nouvelle clé : absente d'anciens réglages, elle vaut « oui ».
            rigs = PlayerPrefs.GetInt(Prefix + "animations_detaillees", 1) == 1;
            Rig.Actif = rigs;
            echoBubbles = PlayerPrefs.GetInt(Prefix + "bulles_echos", 1) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "musique", music);
            PlayerPrefs.SetFloat(Prefix + "effets", sfx);
            PlayerPrefs.SetInt(Prefix + "manette_fixe", joyFixed ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "secousses", shakeMode > 0 ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "secousses_force", shakeMode);
            PlayerPrefs.SetInt(Prefix + "arret_image", hitStop ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "effets_reduits", fxLow ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "chiffres", numbers);
            PlayerPrefs.SetInt(Prefix + "animations_detaillees", rigs ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "bulles_echos", echoBubbles ? 1 : 0);
            Rig.Actif = rigs;
            PlayerPrefs.Save();
        }

        public static bool TipSeen(string id) { return PlayerPrefs.GetInt(Prefix + "astuce_" + id, 0) == 1; }

        public static void SetTipSeen(string id, bool seen)
        {
            PlayerPrefs.SetInt(Prefix + "astuce_" + id, seen ? 1 : 0);
        }
    }

    /// Chef d'orchestre : se crée tout seul au lancement (aucune scène à préparer),
    /// gère le groupe, les combats, les quêtes, l'inventaire, la sauvegarde et la musique.
    [DefaultExecutionOrder(-100)]
    public partial class Game : MonoBehaviour
    {
        public static Game I;

        public readonly List<Actor> party = new List<Actor>();
        public readonly List<Actor> mobs = new List<Actor>();
        public readonly List<Npc> npcs = new List<Npc>();
        public readonly Dictionary<string, int> inv = new Dictionary<string, int>();
        public readonly Dictionary<string, int> qState = new Dictionary<string, int>();   // 0 = non prise, 1 = en cours, 2 = terminée
        public readonly Dictionary<string, int> qProg = new Dictionary<string, int>();
        public readonly HashSet<string> bosses = new HashSet<string>();
        // Marais : drapeaux de la partie (balises allumées, coffres ouverts, cartes visitées…) et objets à toucher
        // de la carte en cours.
        public readonly HashSet<string> flags = new HashSet<string>();
        public readonly List<Prop> props = new List<Prop>();
        readonly Dictionary<string, int> talkIdx = new Dictionary<string, int>();
        // Bêta 0.9 : coffre de l'auberge (commun à tout le groupe), butin posé sur la carte en cours, coffre de la carte.
        public readonly Dictionary<string, int> stash = new Dictionary<string, int>();
        public readonly List<GroundLoot> ground = new List<GroundLoot>();
        public StashChest chest;
        public int saveSlot = 1;            // emplacement de sauvegarde de la partie en cours (1 à 3)
        public bool inCombat;               // un monstre debout a une cible (recalculé 4 fois par seconde)
        float nextAutoSave, lastFocusSave = -100f;
        readonly HashSet<string> keepIds = new HashSet<string>();
        readonly List<string> sortIds = new List<string>();
        readonly List<int> sortCounts = new List<int>();

        public Hud hud;
        public bool started;
        public bool busy;                   // fondu en cours (changement de carte, chargement, défaite) : le jeu attend
        public float freezeUntil;
        float shake;
        // Secousse dirigée (bêta 0.10) : l'écran oscille dans le sens du coup, en s'amortissant.
        Vector2 shakeAxis;
        float shakeAmp, shakeDur = 0.1f, shakeT = 10f;
        // Heure (temps réel) du dernier gros coup reçu par le héros contrôlé et de la mort d'un boss : l'interface
        // rougit les bords de l'écran, ou le blanchit un instant.
        public float hurtAt = -10f, whiteAt = -10f;
        // Mobilité demandée pendant un arrêt sur image : elle part à la fin de l'arrêt.
        bool mobWanted;
        Vector2 mobDir;
        public string mapId = "brumeval";
        public int gold;
        public int leaderIdx;

        // Statistiques de la partie (sauvegardées, affichées à la fin du chapitre)
        public float playTime;
        public int kills;

        // Boss en plein combat (null sinon) : barre de boss, musique.
        public Actor bossActive;
        // Objet au sol que le bouton « Ramasser » prendrait (null sinon) : réglé par l'interface à chaque image.
        public GroundLoot pickAim;
        public bool pickKeyHeld;            // la touche d'attaque vient de ramasser et n'a pas encore été relâchée

        // Prochain objectif de la quête principale (flèche au bord de l'écran, point sur la mini-carte).
        public bool objValid;
        public Vector2 objPos;
        public string lastQuestId = "";     // dernière quête acceptée (suivi de quête)

        Camera cam;
        Transform vignette;
        AudioSource musicCur, musicOld, sfx, ambience;
        string curAmbience = "";
        float musicCurK, musicOldK;         // avancement des fondus (0 à 1)
        string curMusic;
        bool wiping, snapCam, inInn;
        float exitLock, nextSlowTick;
        int session;                        // change à chaque nouvelle partie, chargement ou retour au titre
        readonly Dictionary<string, AudioClip> sfxCache = new Dictionary<string, AudioClip>();
        // Sons de combat : quelques pistes à tour de rôle, pour varier la hauteur d'un son sans toucher aux autres.
        readonly AudioSource[] combatSrc = new AudioSource[CombatVoices];
        int combatNext;
        readonly Dictionary<string, float> sfxLast = new Dictionary<string, float>();   // dernier départ de chaque son de combat
        readonly bool[] tipSeen = new bool[Database.TipIds.Length];
        // Montées de niveau de compétences en attente d'annonce (regroupées, et retenues pendant un boss).
        string upText = "";
        int upCount;
        float upFlushAt;
        const int SaveVersion = 2;
        const int FileVersion = 8;          // version du fichier de sauvegarde (SaveData.fileVer) : 5 = bêta 0.11, 6 = bêta 0.13, 7 = bêta 0.14 (8 emplacements), 8 = chapitre 1 (langue des Échos)
        const int SlotsFileVersion = 7;     // avant cette version : 6 emplacements d'équipement (message « 2 anneaux et 1 amulette »)
        const int LangueFileVersion = 8;    // avant cette version : mots déjà acquis rattrapés une fois (Langue.cs)
        const int LegendFileVersion = 6;    // avant cette version : conversion des légendaires et de l'encyclopédie, une fois
        const int ScrollFileVersion = 3;    // à partir de cette version, les parchemins de départ ont déjà été donnés

        // --- Portail de ville. Ouvert, il relie le village à l'endroit où le parchemin a été lu, dans les deux
        // sens, jusqu'à ce qu'on le reprenne depuis le village.
        public bool portalOpen;
        public string portalMap = "";       // carte où il a été ouvert
        public Vector2 portalBack;          // où le groupe reparaît en revenant du village
        public Vector2 portalGate;          // où le portail se dresse sur cette carte
        public TownPortal portal;           // portail de la carte en cours (ouvert, ou arche éteinte du village), null sinon
        bool portalCasting;
        bool portalStickFree;               // la manette est revenue au repos depuis le début de l'incantation
        float portalCastT, portalCastStart, portalPushT, portalFxAt;
        Vector2 portalCastPos;
        Actor portalCaster;
        // Cases essayées autour du Maître des portails (ou autour du héros), de la préférée à la dernière.
        static readonly Vector2[] GateSpots =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(0f, 1f), new Vector2(1f, -1f), new Vector2(-1f, -1f),
            new Vector2(0f, -1f), new Vector2(1f, 1f), new Vector2(-1f, 1f), new Vector2(2f, 0f), new Vector2(-2f, 0f)
        };
        static readonly Vector2[] ArriveSpots =
        {
            new Vector2(0f, -1f), new Vector2(0f, -2f), new Vector2(1f, -1f), new Vector2(-1f, -1f), new Vector2(-1f, 0f),
            new Vector2(1f, 0f), new Vector2(2f, 0f), new Vector2(-2f, 0f), new Vector2(0f, 1f), new Vector2(0f, 2f)
        };
        const float ArriveMinGap = 1.3f;    // le groupe arrive à plus de 1,3 case du portail (sinon il y rentrerait aussitôt)

        const int MercenaryPrice = 60;
        static readonly string[] MercNames = { "Brenn", "Sora", "Talis", "Mirko", "Ivy", "Corwin" };

        // --- Réglages
        const float MusicBase = 0.6f;       // volume de la musique quand le réglage est à 100 %
        const float MusicFade = 1f;         // fondu enchaîné entre deux morceaux
        const float TalkRange = 1.7f;
        const float CamOverLeft = 1.5f, CamOverRight = 3f, CamOverBottom = 2f;   // dépassement de la caméra, en cases
        const float WipeDelay = 1.4f;       // temps laissé au message de défaite avant le fondu
        const int CombatVoices = 6;         // pistes des sons de combat (un coup = jusqu'à 3 couches)
        const float PitchMin = 0.93f, PitchMax = 1.07f;   // variation de hauteur des sons de combat
        const float CompanionSfx = 0.55f;   // volume des sons des compagnons (non contrôlés), pour ne pas saturer
        const float SfxRepeatGap = 0.05f;   // un même son de combat ne repart pas deux fois dans cet intervalle

        public Camera Cam { get { return cam; } }

        /// Vrai quand le jeu doit attendre : menu, dialogue, écran de fin, fondu…
        public bool modal { get { return busy || hud == null || hud.Blocking; } }

        public Actor Leader
        {
            get
            {
                if (party.Count == 0) return null;
                leaderIdx = Mathf.Clamp(leaderIdx, 0, party.Count - 1);
                return party[leaderIdx];
            }
        }

        // Sauvegarde dans PlayerPrefs : fonctionne aussi bien dans l'éditeur que dans le navigateur (version web).
        // Bêta 0.9 : 3 emplacements, chacun écrit deux fois (clé principale et copie de secours). L'emplacement 1
        // garde la clé d'avant : l'ancienne sauvegarde y est donc retrouvée telle quelle.
        const string SaveKey = "brumeval_save_v1";
        const string SlotPref = "brumeval_emplacement";     // dernier emplacement joué

        static string SlotKey(int n) { return n <= 1 ? SaveKey : "brumeval_save_e" + n; }
        static string BackupKey(int n) { return SlotKey(n) + "_secours"; }

        /// Vrai si l'emplacement « n » (1 à 3) contient une partie, lisible ou non.
        public bool SlotHasSave(int n) { return PlayerPrefs.HasKey(SlotKey(n)) || PlayerPrefs.HasKey(BackupKey(n)); }

        /// Dernier emplacement joué (1 à 3).
        public int LastSlot { get { return Mathf.Clamp(PlayerPrefs.GetInt(SlotPref, 1), 1, Database.SaveSlots); } }

        // ------------------------------------------------------------------ démarrage

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Boot()
        {
            if (I != null) return;
            var go = new GameObject("Brumeval (jeu)");
            DontDestroyOnLoad(go);
            go.AddComponent<Game>();
        }

        void Awake()
        {
            I = this;
            Application.targetFrameRate = 60;
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;
            Settings.Load();
            for (int i = 0; i < tipSeen.Length; i++) tipSeen[i] = Settings.TipSeen(Database.TipIds[i]);

            cam = Camera.main;
            if (cam == null)
            {
                var c = new GameObject("Main Camera");
                c.tag = "MainCamera";
                cam = c.AddComponent<Camera>();
                c.AddComponent<AudioListener>();
            }
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.04f, 0.06f, 0.08f);
            cam.transform.position = new Vector3(0, 0, -10);
            cam.transform.rotation = Quaternion.identity;

            var v = new GameObject("vignette");
            v.transform.SetParent(cam.transform, false);
            v.transform.localPosition = new Vector3(0, 0, 10);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_vignette", Shape.Vignette, new Color(0.01f, 0.02f, 0.05f, 0.85f));
            sr.sortingOrder = 5900;
            vignette = v.transform;

            // Deux pistes de musique pour le fondu enchaîné, une piste pour les effets.
            musicCur = gameObject.AddComponent<AudioSource>();
            musicOld = gameObject.AddComponent<AudioSource>();
            musicCur.loop = musicOld.loop = true;
            musicCur.playOnAwake = musicOld.playOnAwake = false;
            musicCur.volume = musicOld.volume = 0f;
            sfx = gameObject.AddComponent<AudioSource>();
            sfx.playOnAwake = false;
            // Boucle d'ambiance de la zone (grenouilles du marais, gouttes de la crypte), sous la musique.
            ambience = gameObject.AddComponent<AudioSource>();
            ambience.playOnAwake = false;
            ambience.loop = true;
            ambience.volume = 0f;
            for (int i = 0; i < combatSrc.Length; i++)
            {
                combatSrc[i] = gameObject.AddComponent<AudioSource>();
                combatSrc[i].playOnAwake = false;
            }

            hud = gameObject.AddComponent<Hud>();
            PlayMusic("titre");
        }

        void ClearParty()
        {
            foreach (var p in party) if (p != null) Destroy(p.gameObject);
            party.Clear();
            leaderIdx = 0;
        }

        Actor AddHero(ClassDef c, string name, int level)
        {
            var a = Actor.CreateHero(c, name);
            a.level = Mathf.Max(1, level);
            a.InitSkills();                 // barre conseillée pour ce niveau (un mercenaire arrive avec son ultime)
            a.Recompute(true);
            party.Add(a);
            return a;
        }

        /// Nouvelle partie : fondu au noir, carton de chapitre, puis l'introduction.
        public void NewGame(ClassDef heroClass)
        {
            if (busy) return;
            StartCoroutine(NewGameRoutine(heroClass));
        }

        IEnumerator NewGameRoutine(ClassDef heroClass)
        {
            busy = true;
            yield return hud.Fade(1f);
            SetupNewGame(heroClass);
            hud.EnterPlay();
            hud.ShowCard(Database.ChapterLabel, Database.ChapterName, Database.ChapterCardTime);
            yield return new WaitForSecondsRealtime(Database.ChapterCardTime);
            hud.Intro();
            busy = false;
            yield return hud.Fade(0f);
        }

        void SetupNewGame(ClassDef heroClass)
        {
            session++;
            ClearParty();
            Database.ClearGenerated();
            Database.GenNext = 1;
            shards = 0;
            ResetShops();
            ResetLegends();
            stash.Clear();
            ground.Clear();
            chest = null;
            inCombat = false;
            nextAutoSave = Time.unscaledTime + Database.AutoSaveEvery;
            gold = 30;
            inv.Clear();
            inv["potion_soin"] = 3;
            inv[Database.PortalScroll] = Database.StartScrolls;
            EncReset();                     // encyclopédie vide, sauf ce qu'on a déjà en poche
            ResetLangue();                  // chapitre 1 : aucun mot appris, aucune phrase entendue
            ResetChapter();                 // chapitre 1 : pas de nuit refaite, gardes des légendaires propres à zéro
            portalOpen = false;
            portalMap = "";
            portalCasting = false;
            qState.Clear();
            qProg.Clear();
            bosses.Clear();
            flags.Clear();
            talkIdx.Clear();
            playTime = 0f;
            kills = 0;
            lastQuestId = "";
            inInn = false;
            wiping = false;
            upCount = 0;
            // Un nouveau joueur revoit les astuces de première fois.
            for (int i = 0; i < tipSeen.Length; i++)
            {
                tipSeen[i] = false;
                Settings.SetTipSeen(Database.TipIds[i], false);
            }

            AddHero(heroClass, "Ilan", 1);
            var companion = heroClass.id == "pretre" ? Database.Class("templier") : Database.Class("pretre");
            AddHero(companion, companion.id == "pretre" ? "Aela" : "Garen", 1);

            started = true;
            World.Load("brumeval", '@');
        }

        /// « Continuer » depuis l'écran titre.
        public void ContinueGame()
        {
            if (busy) return;
            StartCoroutine(ContinueRoutine());
        }

        IEnumerator ContinueRoutine()
        {
            busy = true;
            yield return hud.Fade(1f);
            if (LoadGame())
            {
                hud.EnterPlay();
                hud.Toast(World.map.name);
            }
            else
            {
                // Ni la sauvegarde ni sa copie de secours ne se lisent : on reste sur le choix de la partie.
                hud.Toast("Sauvegarde illisible");
            }
            busy = false;
            yield return hud.Fade(0f);
        }

        /// Retour à l'écran titre (la partie est sauvegardée avant).
        public void ToTitle()
        {
            if (busy) return;
            StartCoroutine(ToTitleRoutine());
        }

        IEnumerator ToTitleRoutine()
        {
            busy = true;
            if (started && party.Count > 0) Save();
            yield return hud.Fade(1f);
            session++;
            started = false;
            wiping = false;
            upCount = 0;
            bossActive = null;
            nightReplay = false;
            objValid = false;
            World.Unload();
            ClearParty();
            Database.ClearGenerated();
            ResetShops();
            stash.Clear();
            inCombat = false;
            hud.EnterTitle();
            PlayMusic("titre");
            busy = false;
            yield return hud.Fade(0f);
        }

        // ------------------------------------------------------------------ boucle

        void Update()
        {
            InputBridge.Poll();
            // Si un menu ou un dialogue se referme pendant cette image, la touche qui l'a refermé
            // ne doit pas agir en plus dans le jeu (reparler au PNJ, rouvrir le menu).
            bool wasModal = modal;
            hud.Tick();
            FadeMusic();
            if (!started) { PlayMusic("titre"); SetAmbience(""); return; }

            // Le temps de jeu ne compte pas les longues pauses (onglet en arrière-plan).
            playTime += Mathf.Min(Time.unscaledDeltaTime, 0.25f);
            UpdateMusic();
            if (Time.time >= nextSlowTick)
            {
                // Calculs qui n'ont pas besoin d'être refaits à chaque image.
                nextSlowTick = Time.time + 0.25f;
                UpdateObjective();
                if (!modal) CheckTips();
                FlushSkillUps();
                UpdateCombatState();
                ChapterTick();              // chapitre 1 : le Passeur qui sort de l'étang, la nuit (GameChapitre1.cs)
                // Sauvegarde automatique : toutes les 60 s, jamais en plein combat ni pendant un fondu.
                if (!busy && !wiping && !inCombat && Time.unscaledTime >= nextAutoSave) Save();
            }
            if (modal || wasModal) return;

            var L = Leader;
            if (L == null) return;
            if (L.dead) { SwitchToNextAlive(); L = Leader; }
            TickRevive();
            if (mobWanted && Time.time >= freezeUntil)
            {
                // Mobilité demandée pendant l'arrêt sur image : elle part maintenant.
                mobWanted = false;
                L.UseSlot(Database.SlotMove, mobDir);
            }

            if (InputBridge.Down(GKey.Switch)) CycleLeader();
            // Clavier : Espace attaque (voir Actor.LeaderThink), Maj mobilité, 1 et 2 compétences, 3 ultime.
            Vector2 aim = hud.joyAim + InputBridge.KeyboardMove();
            if (InputBridge.Down(GKey.Skill1)) L.UseSlot(Database.SlotSkill1, aim);
            if (InputBridge.Down(GKey.Skill2)) L.UseSlot(Database.SlotSkill2, aim);
            if (InputBridge.Down(GKey.Skill3)) L.UseSlot(Database.SlotUlt, aim);
            if (InputBridge.Down(GKey.Potion)) UsePotion();
            if (InputBridge.Down(GKey.Dodge)) DoMobility();
            // Près d'un PNJ, du coffre ou d'un objet au sol, la touche d'attaque sert aussi à parler, à ouvrir ou
            // à ramasser (comme le gros bouton) ; E parle, ouvre ou ramasse toujours.
            // Espace vient de ramasser : tant que la touche reste enfoncée, elle ne donne pas un coup dans le vide.
            if (!InputBridge.Held(GKey.Attack)) pickKeyHeld = false;
            else if (hud.ActionMode == Hud.ActPick && InputBridge.Down(GKey.Attack)) pickKeyHeld = true;
            if (InputBridge.Down(GKey.Interact) || (hud.ActionMode != Hud.ActAttack && InputBridge.Down(GKey.Attack))) DoAction();
            // Bêta 0.12 : Échap ouvre les Réglages, I et C le Sac (inventaire et équipement réunis), K les Compétences.
            if (InputBridge.Down(GKey.Menu)) hud.OpenMenu(Hud.TabOptions);
            if (InputBridge.Down(GKey.Bag) || InputBridge.Down(GKey.Character)) hud.OpenMenu(Hud.TabBag);
            if (InputBridge.Down(GKey.SkillMenu)) hud.OpenMenu(Hud.TabSkills);
            if (InputBridge.Down(GKey.Codex)) hud.OpenMenu(Hud.TabEnc);     // bêta 0.13 : L comme « livre »
            if (InputBridge.Down(GKey.Map)) hud.OpenMap(false);              // bêta 0.15f : M comme « carte »
            if (InputBridge.Down(GKey.Portal)) TryPortal();
            TickPortal(L);
            if (busy) return;           // on vient d'entrer dans un portail : le fondu a commencé

            ExitDef ex;
            // Un héros en plein bond ne change pas de carte en survolant une sortie : il faut s'y poser.
            if (!L.dead && !L.Leaping && !wiping && Time.time > exitLock && World.map != null && World.map.exits.TryGetValue(World.CellAt(L.Pos), out ex))
            {
                exitLock = Time.time + 1.5f;
                StartCoroutine(ChangeMap(ex.map, ex.spawn));
            }
        }

        /// Changement de carte avec fondu au noir.
        IEnumerator ChangeMap(string map, char spawn)
        {
            busy = true;
            portalCasting = false;
            yield return hud.Fade(1f);
            World.Load(map, spawn);
            UpdateObjective();
            hud.Toast(World.map.name);
            Save();                         // sauvegarde automatique à chaque changement de carte
            busy = false;
            yield return hud.Fade(0f);
        }

        /// Action du gros bouton quand il ne frappe pas, et de la touche E : ramasser l'objet au sol, parler au
        /// PNJ ou ouvrir le coffre, selon ce que l'interface affiche ; à défaut (touche E avec un ennemi tout
        /// près), ce qui est à portée.
        public void DoAction()
        {
            switch (hud.ActionMode)
            {
                case Hud.ActPick: TryPick(); break;
                case Hud.ActTalk: TryTalk(); break;
                case Hud.ActChest: hud.OpenStash(); break;
                case Hud.ActProp: UseProp(hud.ActionProp != null ? hud.ActionProp : PropTarget()); break;
                case Hud.ActRevive: break;          // rien à faire : il suffit de rester à côté
                default:
                    if (PickTarget() != null) TryPick();
                    else if (TalkTarget() != null) TryTalk();
                    else if (ChestNear()) hud.OpenStash();
                    else UseProp(PropTarget());
                    break;
            }
        }

        /// Bêta 0.14 : objet au sol que le héros contrôlé peut ramasser (le plus proche à moins de
        /// Database.ItemPickRange), ou null. L'or n'en fait pas partie : il se ramasse tout seul.
        public GroundLoot PickTarget()
        {
            var L = Leader;
            if (L == null || L.dead || L.Leaping) return null;
            GroundLoot best = null;
            float bd = Database.ItemPickRange * Database.ItemPickRange;
            Vector2 at = L.Pos;
            for (int i = 0; i < ground.Count; i++)
            {
                var l = ground[i];
                if (l == null || !l.CanPick) continue;
                float d = (l.Pos - at).sqrMagnitude;
                if (d <= bd) { bd = d; best = l; }
            }
            return best;
        }

        /// Vrai quand le bouton peut proposer « Ramasser » : aucun ennemi debout à moins de
        /// Database.PickFoeRange cases du héros contrôlé, et pas de combat de boss. Sinon il reste « Attaque ».
        public bool PickAllowed()
        {
            return !BossFight() && !FoeNear(Database.PickFoeRange);
        }

        /// Ramasse l'objet au sol à portée du héros contrôlé. Sac plein : il reste au sol, mis de côté (le bouton
        /// redevient « Attaque » tant que le héros ne s'est pas écarté).
        public void TryPick()
        {
            var l = PickTarget();
            if (l == null) return;
            if (!PickItem(l)) l.SetAside();
        }

        /// Distance du héros contrôlé au coffre de la carte (très grande s'il n'y en a pas).
        public float ChestDistance()
        {
            var L = Leader;
            if (chest == null || L == null || L.dead) return float.MaxValue;
            return (chest.Pos - L.Pos).magnitude;
        }

        public bool ChestNear() { return ChestDistance() <= Database.ChestRange; }

        // ------------------------------------------------------------------ conditions, objets à toucher (Marais)

        /// Condition écrite dans les données : « quest:id » (quête rendue), « boss:id » (boss vaincu), « item:id »
        /// (objet dans le sac), « flag:id » ou « id » seul (drapeau levé). Vide : toujours vraie.
        /// Chapitre 1 : « encours:id » (quête en cours), « mot:id » ou « word:id » (mot des Échos connu), « mots:n »,
        /// « phrase:id » (tous ses mots connus), « !cond » (le contraire), « a&b » (toutes), « a|b » (l'une des deux ;
        /// « | » est lu avant « & »).
        public bool Cond(string c)
        {
            if (string.IsNullOrEmpty(c)) return true;
            if (c.IndexOf('|') >= 0)
            {
                var any = c.Split('|');
                for (int i = 0; i < any.Length; i++) if (Cond(any[i].Trim())) return true;
                return false;
            }
            if (c.IndexOf('&') >= 0)
            {
                var all = c.Split('&');
                for (int i = 0; i < all.Length; i++) if (!Cond(all[i].Trim())) return false;
                return true;
            }
            if (c.StartsWith("!")) return !Cond(c.Substring(1));
            bool langue;
            if (CondLangue(c, out langue)) return langue;
            if (c.StartsWith("encours:")) return St(c.Substring(8)) == 1;
            if (c.StartsWith("quest:")) return St(c.Substring(6)) == 2;
            if (c.StartsWith("boss:")) return bosses.Contains(c.Substring(5));
            if (c.StartsWith("item:")) return Count(c.Substring(5)) > 0;
            if (c.StartsWith("flag:")) return flags.Contains(c.Substring(5));
            return flags.Contains(c);
        }

        /// Objet à toucher à portée du héros contrôlé (le plus proche), ou null.
        public Prop PropTarget()
        {
            var L = Leader;
            if (L == null || L.dead) return null;
            Prop best = null;
            float bd = TalkRange;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null || !p.shown) continue;
                float d = (p.Pos - L.Pos).magnitude;
                if (d <= bd) { bd = d; best = p; }
            }
            return best;
        }

        /// Le héros touche un objet de la carte : il rallume la balise, ouvre le coffre, lit la page.
        /// Chapitre 1 : rallume un brasier (même en plein combat), déchiffre une Pierre d'Écho, allume la lanterne
        /// qui fait refaire un combat.
        public void UseProp(Prop p)
        {
            if (p == null || !p.shown) return;
            var d = p.def;
            switch (d.kind)
            {
                case Database.PropBeacon:
                case Database.PropFire:
                    if (!p.lit)
                    {
                        if (d.need.Length > 0 && Count(d.need) <= 0) { hud.Toast(d.needMsg); return; }
                        p.SetLit(true);
                        p.used = true;
                        flags.Add(d.flag);
                        Sfx(d.sfx, "quete");
                        Fx.Ring(p.Pos, 3f, new Color(1f, 0.8f, 0.4f, 0.6f), 0.7f);
                        HealParty(d.heal);
                        if (d.quest.Length > 0) QuestEvent(d.quest);
                        if (d.kind == Database.PropBeacon) BeaconLit(p);
                        else hud.ToastGold("Feu de veille allumé : le groupe est soigné. En cas de défaite, vous reviendrez ici.", 4f);
                        // Lanterne de Veilleur : le nom gravé sur le socle se lit juste après l'allumage.
                        if (d.lines != null && d.lines.Length > 0) hud.Say(d.name, d.lines, null);
                        Save();
                    }
                    else if (!p.used && !inCombat)
                    {
                        // Lieu sûr : la flamme soigne le groupe une fois par visite, hors combat.
                        p.used = true;
                        HealParty(d.heal);
                        hud.Toast("Vous soufflez près de la flamme.");
                    }
                    else hud.Toast(inCombat ? "Pas en plein combat." : "La flamme brûle doucement.");
                    break;
                case Database.PropBrazier:
                    LightBrazier(p);
                    break;
                case Database.PropReplay:
                    AskReplay(p);
                    break;
                case Database.PropChest:
                    if (p.lit) { hud.Toast("Le coffre est vide."); return; }
                    p.SetLit(true);
                    flags.Add(d.flag);
                    Sfx(d.sfx, "ui");
                    string got = "";
                    var it = Database.Item(d.item);
                    if (it != null) { GiveItem(it.id, Mathf.Max(1, d.count)); got = it.name + (d.count > 1 ? " x" + d.count : ""); }
                    var it2 = Database.Item(d.item2);
                    if (it2 != null) { GiveItem(it2.id, Mathf.Max(1, d.count2)); got += (got.Length > 0 ? ", " : "") + it2.name + (d.count2 > 1 ? " x" + d.count2 : ""); }
                    if (d.gold > 0)
                    {
                        gold += d.gold;
                        got += (got.Length > 0 ? ", " : "") + d.gold + " or";
                        Fx.Coins(p.Pos, 8);
                    }
                    Fx.Ring(p.Pos, 1.4f, new Color(1f, 0.85f, 0.4f, 0.6f), 0.5f);
                    hud.ToastGold(d.name + " : " + got, 4f);
                    Save();
                    break;
                default:
                    // Page, gravure, Pierre d'Écho : on la lit ; la première fois, on emporte l'objet qui va avec et on
                    // apprend les mots qu'elle relie. Texte en deux états : « altLines » si « altCond » est remplie
                    // (le sceau ouvert), « lines2 » à la relecture (la Pierre).
                    bool first = !flags.Contains(d.flag);
                    var read = d.lines;
                    if (d.altCond.Length > 0 && d.altLines != null && Cond(d.altCond)) read = d.altLines;
                    else if (!first && d.lines2 != null) read = d.lines2;
                    if (first)
                    {
                        flags.Add(d.flag);
                        p.SetLit(true);
                        var page = Database.Item(d.item);
                        if (page != null)
                        {
                            GiveItem(page.id, Mathf.Max(1, d.count));
                            hud.Toast("Reçu : " + page.name);
                        }
                        if (d.sfx.Length > 0) Sfx(d.sfx, "quete");
                    }
                    string who = d.name, words = first ? d.words : "";
                    if (read != null && read.Length > 0)
                        hud.Say(who, read, () =>
                        {
                            // Les mots s'apprennent à la fin de la lecture : la notification ne passe pas sous le parchemin.
                            if (words.Length > 0)
                            {
                                LearnWords(words, "p:" + d.id);
                                if (d.kind == Database.PropEcho) Tip(Database.TipStone);
                            }
                            RefreshMarkers();
                            UpdateObjective();
                        });
                    else if (words.Length > 0) LearnWords(words, "p:" + d.id);
                    if (first) Save();
                    break;
            }
        }

        /// Une balise (ou une lanterne de Veilleur) vient d'être rallumée. Quand tout son groupe brûle sur cette
        /// carte, le drapeau du groupe se lève : la porte de la chapelle (3 balises du Marais), la grille du fond de
        /// la Galerie (4 lanternes). Voir Database.GroupNeed.
        void BeaconLit(Prop lit)
        {
            string group = lit.def.group.Length > 0 ? lit.def.group : Database.FlagBeacons;
            int need;
            if (!Database.GroupNeed.TryGetValue(group, out need)) need = Database.BeaconsNeeded;
            int n = 0;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p != null && p.def.kind == Database.PropBeacon && p.lit && (p.def.group.Length > 0 ? p.def.group : Database.FlagBeacons) == group) n++;
            }
            bool lantern = group == Database.FlagLanterns;
            if (n < need || flags.Contains(group))
            {
                hud.Toast((lantern ? "Lanterne rallumée : " : "Balise rallumée : ") + n + "/" + need + ". Le groupe est soigné.");
                return;
            }
            flags.Add(group);
            for (int i = 0; i < props.Count; i++)
                if (props[i] != null && props[i].lit) Fx.Ring(props[i].Pos, 5f, new Color(1f, 0.85f, 0.45f, 0.5f), 1.2f);
            Shake(0.1f);
            // La Galerie : la grille dit elle-même qu'elle remonte (ExitGate.openMsg).
            if (!lantern) hud.ToastGold("Toutes les lanternes du marais se rallument… et une cloche sonne, dans un clocher vide.", 5f);
        }

        /// Rend au groupe « ratio » de ses PV et de ses PM (balise, feu de veille).
        void HealParty(float ratio)
        {
            if (ratio <= 0f) return;
            for (int i = 0; i < party.Count; i++)
            {
                var h = party[i];
                if (h.dead) continue;
                h.Heal(h.maxHp * ratio);
                h.mp = Mathf.Min(h.maxMp, h.mp + h.maxMp * ratio);
            }
            Sfx("soin");
        }

        /// Avance les quêtes « à faire » (QuestType.Do) qui attendent l'événement « what » (« balise »).
        public void QuestEvent(string what)
        {
            foreach (var q in Database.Quests)
            {
                if (St(q.id) != 1 || q.type != QuestType.Do || q.target != what) continue;
                int v = Mathf.Min(q.count, Prog(q.id) + 1);
                qProg[q.id] = v;
                hud.Toast(q.title + " : " + v + "/" + q.count);
            }
            RefreshMarkers();
            UpdateObjective();
        }

        /// Fait apparaître un monstre invoqué par « caller » (follets du Lanternier, noyés du Sonneur). On réutilise
        /// un invoqué mort de la même espèce quand il y en a un : un long combat n'entasse pas les objets.
        public Actor SpawnMinion(MonsterDef md, Vector2 pos, Actor caller)
        {
            Actor m = null;
            for (int i = 0; i < mobs.Count; i++)
            {
                var o = mobs[i];
                if (o != null && o.summoned && o.Gone && o.mob == md) { m = o; break; }
            }
            if (m == null)
            {
                m = Actor.CreateMob(md, pos);
                if (World.Root != null) m.transform.SetParent(World.Root, true);
                mobs.Add(m);
            }
            m.BeSummoned(pos, caller);
            return m;
        }

        /// Texte du suivi d'une quête : son étape en cours si elle en a (la première dont la condition n'est pas
        /// encore remplie), sinon son résumé.
        public string Summary(QuestDef q)
        {
            if (q.stepTexts == null || q.stepTexts.Length == 0) return q.summary;
            int n = q.stepConds != null ? q.stepConds.Length : 0;
            for (int i = 0; i < n && i < q.stepTexts.Length; i++)
                if (!Cond(q.stepConds[i])) return q.stepTexts[i];
            return q.stepTexts[q.stepTexts.Length - 1];
        }

        // ------------------------------------------------------------------ relever un héros K.O.

        /// Vrai si un monstre debout a une cible : le groupe est en combat.
        void UpdateCombatState()
        {
            bool fight = false;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m != null && !m.dead && m.target != null) { fight = true; break; }
            }
            inCombat = fight;
        }

        /// Allié K.O. à portée de relèvement du héros contrôlé (null s'il n'y en a pas).
        public Actor ReviveTarget()
        {
            var L = Leader;
            if (L == null || L.dead) return null;
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (p.dead && (p.Pos - L.Pos).sqrMagnitude <= Database.ReviveRange * Database.ReviveRange) return p;
            }
            return null;
        }

        /// Héros K.O. : un allié debout qui reste 3 s à côté de sa pierre tombale sans prendre de coup le relève
        /// à 30 % de ses PV. Hors combat, il se relève seul au bout de 20 s.
        void TickRevive()
        {
            float dt = Time.deltaTime;
            float r2 = Database.ReviveRange * Database.ReviveRange;
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (!p.dead) continue;
                // L'allié qui relève : celui, à portée, qui a pris son dernier coup il y a le plus longtemps.
                Actor helper = null;
                for (int k = 0; k < party.Count; k++)
                {
                    var o = party[k];
                    if (o.dead || o.Leaping || (o.Pos - p.Pos).sqrMagnitude > r2) continue;
                    if (helper == null || o.lastHurtAt < helper.lastHurtAt) helper = o;
                }
                if (helper == null) p.reviveT = 0f;
                else
                {
                    if (p.reviveT <= 0f) p.reviveMark = Time.time;
                    if (helper.lastHurtAt > p.reviveMark)
                    {
                        // Un coup reçu interrompt : on repart de zéro.
                        if (p.reviveT > 0.4f) Fx.Text(p.Pos + Vector2.up * 0.4f, "Interrompu", new Color(1f, 0.6f, 0.5f), Feel.TextNote);
                        p.reviveT = 0f;
                        p.reviveMark = Time.time;
                    }
                    p.reviveT += dt;
                    if (p.reviveT >= Database.ReviveTime) { Raise(p); continue; }
                }
                if (inCombat) continue;
                p.downT += dt;
                if (p.downT >= Database.ReviveAlone) Raise(p);
            }
        }

        void Raise(Actor p)
        {
            p.Revive(Database.ReviveHp);
            Fx.Text(p.Pos, "Relevé !", new Color(1f, 0.95f, 0.6f), Feel.TextBig);
            Fx.Ring(p.Pos, 1.3f, new Color(0.65f, 0.85f, 1f, 0.6f), 0.5f);
            Sfx(Database.SfxRevive, Database.SfxHeal);
            hud.Toast(p.displayName + " se relève");
        }

        // ------------------------------------------------------------------ portail de ville

        /// Vrai pendant l'incantation du parchemin de portail.
        public bool PortalCasting { get { return portalCasting; } }

        /// Avancement de l'incantation, de 0 à 1.
        public float PortalCast01 { get { return portalCasting ? Mathf.Clamp01(portalCastT / Database.PortalCastTime) : 0f; } }

        /// Vrai quand un boss se bat vraiment contre le groupe : il a une cible ET il est à moins de 9 cases du
        /// héros contrôlé, ou il a été touché il y a moins de 8 s. Un boss réveillé puis semé, à l'autre bout de
        /// la carte, n'empêche plus d'ouvrir un portail (bêta 0.11 : c'était la cause du « portail qui ne marche pas »).
        public bool BossFight()
        {
            var b = bossActive;
            var L = Leader;
            if (b == null || b.dead || L == null) return false;
            if ((b.Pos - L.Pos).sqrMagnitude <= Database.BossFightRange * Database.BossFightRange) return true;
            return Time.time - b.lastHurtAt < Database.BossFightMemory;
        }

        /// Le portail ne s'ouvre pas : on le dit clairement, au-dessus du héros et dans les messages, avec un son.
        void PortalDenied(string msg, string overHead)
        {
            var L = Leader;
            Sfx(Feel.SfxUiNo, "ui");
            hud.Toast(msg);
            if (L != null && overHead.Length > 0) Fx.Text(L.Pos + Vector2.up * 0.5f, overHead, new Color(1f, 0.55f, 0.5f), Feel.TextNote);
        }

        /// Bouton « Portail » (ou touche T, ou parchemin utilisé depuis le sac) : commence l'incantation.
        public void TryPortal()
        {
            var L = Leader;
            if (!started || busy || wiping || L == null || L.dead || portalCasting) return;
            if (mapId == Database.TownMap)
            {
                hud.Toast(portalOpen ? "Le portail de retour t'attend près de l'arche de Sibre" : "Tu es déjà au village");
                return;
            }
            // La nuit bleue : on est déjà au village, et la brume a pris les portails pour la nuit.
            if (mapId == Database.NightMap) { PortalDenied("Pas cette nuit : tu es déjà à Brumeval", "Pas cette nuit"); return; }
            if (BossFight()) { PortalDenied(Database.PortalRefused, "Pas maintenant !"); return; }
            if (Count(Database.PortalScroll) <= 0) { PortalDenied("Plus de parchemin de portail (Mahaut et Oriane en vendent)", "Plus de parchemin"); return; }
            portalCasting = true;
            portalCastT = 0f;
            portalPushT = 0f;
            portalFxAt = 0f;
            // Le joueur courait peut-être encore, pouce sur la manette, en touchant le bouton : cette poussée-là
            // ne compte pas. Seule une nouvelle poussée, après un retour au repos, annulera.
            // (« joyAim » : le bouton est lu avant la manette, « joy » de cette image n'est pas encore calculé.)
            portalStickFree = (hud.joyAim + InputBridge.KeyboardMove()).magnitude < Database.PortalCancelPush;
            portalCastStart = Time.time;
            portalCastPos = L.Pos;
            portalCaster = L;
            Sfx(Database.SfxPortalCast, "ui");
            Fx.Ring(L.Pos, 0.9f, new Color(0.6f, 0.5f, 1f, 0.6f), 0.4f);
        }

        /// Incantation en cours, puis entrée dans le portail quand le héros contrôlé marche dedans.
        /// Bêta 0.11 : pendant l'incantation le héros est retenu sur place (voir Actor.LeaderThink) ; la manette
        /// qui dérive ne l'annule donc plus. Elle s'arrête si le héros prend un coup, tombe, est emporté loin
        /// (esquive, bond), si on change de héros, ou si on pousse franchement la manette un court instant
        /// (une poussée nouvelle : celle qui durait déjà quand on a touché le bouton ne compte pas).
        void TickPortal(Actor L)
        {
            if (portalCasting)
            {
                bool pushing = (hud.joy + InputBridge.KeyboardMove()).magnitude >= Database.PortalCancelPush;
                if (!pushing) portalStickFree = true;
                portalPushT = pushing && portalStickFree ? portalPushT + Time.deltaTime : 0f;
                bool moved = (L.Pos - portalCastPos).sqrMagnitude > Database.PortalCastMove * Database.PortalCastMove;
                if (L != portalCaster || L.dead)
                {
                    // Changement de héros, ou héros tombé : l'incantation s'arrête, sans rien consommer.
                    portalCasting = false;
                    hud.Toast("Incantation annulée");
                }
                else if (L.lastHurtAt > portalCastStart)
                {
                    portalCasting = false;
                    PortalDenied("Incantation interrompue par un coup : écarte-toi des monstres", "Interrompu !");
                }
                else if (moved || portalPushT >= Database.PortalCancelHold)
                {
                    portalCasting = false;
                    hud.Toast("Incantation annulée");
                    Sfx(Feel.SfxUiClose, "ui");
                }
                else if (BossFight())
                {
                    portalCasting = false;
                    PortalDenied(Database.PortalRefused, "Pas maintenant !");
                }
                else
                {
                    portalCastT += Time.deltaTime;
                    // Ondes violettes qui grandissent sous le héros : on voit que ça avance, même sans regarder la barre.
                    if (Time.time >= portalFxAt)
                    {
                        portalFxAt = Time.time + Database.PortalFxEvery;
                        Fx.Ring(L.Pos, 0.6f + 0.9f * PortalCast01, new Color(0.6f, 0.5f, 1f, 0.55f), 0.35f);
                        Fx.Dust(L.Pos + new Vector2(Random.Range(-0.4f, 0.4f), 0.1f), new Vector2(0f, Random.Range(0.9f, 1.5f)), new Color(0.72f, 0.62f, 1f, 0.7f));
                    }
                    if (portalCastT >= Database.PortalCastTime) OpenPortal(L);
                }
                return;
            }
            if (portal == null || !portal.open || L.dead || L.Leaping) return;
            float d = (L.Pos - portal.Pos).sqrMagnitude;
            // Le portail ne prend le héros qu'après qu'il s'en est écarté une fois : pas d'aller-retour involontaire.
            if (!portal.armed) { if (d > Database.PortalArm * Database.PortalArm) portal.armed = true; return; }
            if (d < Database.PortalEnter * Database.PortalEnter) EnterPortal();
        }

        /// Fin de l'incantation : le parchemin est consommé et le portail s'ouvre à côté du héros.
        /// Chapitre 1 : « free » = portail offert, sans parchemin (après la révélation d'Ancel).
        void OpenPortal(Actor L, bool free = false)
        {
            portalCasting = false;
            if (!free && !RemoveItem(Database.PortalScroll, 1)) { PortalDenied("Plus de parchemin de portail", "Plus de parchemin"); return; }
            if (portal != null) Destroy(portal.gameObject);     // un seul portail à la fois : l'ancien se referme
            portalOpen = true;
            portalMap = mapId;
            portalBack = L.Pos;
            portalGate = FreeSpot(L.Pos, GateSpots, L.Pos, 0f, L.Pos);
            portal = TownPortal.Create(portalGate, true, Database.Maps[Database.TownMap].name);
            if (portal != null && World.Root != null) portal.transform.SetParent(World.Root, true);
            Sfx(Database.SfxPortal, "quete");
            Fx.Ring(portalGate, 1.4f, new Color(0.6f, 0.5f, 1f, 0.7f), 0.5f);
            Fx.Text(portalGate + Vector2.up * 1.2f, "Portail ouvert", new Color(0.8f, 0.75f, 1f), Feel.TextNote);
            hud.ToastGold("Portail ouvert : marche dedans (ou touche-le) pour rentrer à Brumeval", 4f);
        }

        /// Première place libre autour de « center » parmi « spots » (décalages en cases) : praticable, reliée à
        /// pied à « center », et à plus de « minGap » cases de « avoid ». À défaut : « fallback ».
        static Vector2 FreeSpot(Vector2 center, Vector2[] spots, Vector2 avoid, float minGap, Vector2 fallback)
        {
            for (int i = 0; i < spots.Length; i++)
            {
                Vector2 p = center + spots[i];
                if (!World.Walkable(p, 0.28f) || !World.SameArea(center, p)) continue;
                if ((p - avoid).sqrMagnitude < minGap * minGap) continue;
                return p;
            }
            return fallback;
        }

        /// Le joueur a touché le portail du doigt (ou cliqué dessus) : on y entre s'il est assez près.
        public void TouchPortal()
        {
            var L = Leader;
            if (L == null || L.dead || portal == null || !portal.open) return;
            if ((L.Pos - portal.Pos).sqrMagnitude > Database.PortalTouch * Database.PortalTouch) { hud.Toast("Approche-toi du portail"); return; }
            EnterPortal();
        }

        void EnterPortal()
        {
            if (busy || wiping || portal == null || !portal.open) return;
            if (BossFight())
            {
                // Pas de fuite par un portail déjà ouvert pendant un combat de boss.
                portal.armed = false;
                PortalDenied(Database.PortalRefused, "Pas maintenant !");
                return;
            }
            exitLock = Time.time + 1.5f;
            StartCoroutine(PortalTravel(mapId != Database.TownMap));
        }

        /// Voyage par le portail, avec fondu. « toTown » : vers le village (le portail reste ouvert) ; sinon retour
        /// à l'endroit exact où il a été ouvert, et il se referme derrière le groupe.
        IEnumerator PortalTravel(bool toTown)
        {
            busy = true;
            portalCasting = false;
            Sfx(Feel.SfxPortalPass, "quete");
            yield return hud.Fade(1f);
            if (toTown)
            {
                World.Load(Database.TownMap, '@');
                Vector2 gate, arrive;
                ArchSpots(out gate, out arrive);
                PlaceParty(arrive);
                hud.Toast(World.map.name + " — le portail reste ouvert pour repartir");
            }
            else
            {
                string map = portalMap;
                Vector2 back = portalBack;
                portalOpen = false;
                portalMap = "";
                if (Database.Maps.ContainsKey(map))
                {
                    // On charge la carte par son entrée habituelle, puis on pose le groupe là où le portail
                    // avait été ouvert (si la carte a changé depuis et que l'endroit est bouché, on reste à l'entrée).
                    World.Load(map, EntrySpawn(map));
                    if (World.Walkable(back, 0.28f))
                    {
                        PlaceParty(back);
                        ClearMobsAround(back, Database.PortalSafeRange);
                    }
                }
                else World.Load(Database.TownMap, '@');      // carte inconnue (sauvegarde abîmée) : on reste au village
                hud.Toast(World.map.name);
            }
            UpdateObjective();
            Save();                         // sauvegarde automatique à chaque changement de carte
            busy = false;
            yield return hud.Fade(0f);
        }

        /// Retire les monstres placés à moins de « range » cases de « at » (retour par le portail : la carte vient
        /// d'être repeuplée, mais le groupe ne doit pas reparaître au milieu d'une meute ou devant le boss).
        void ClearMobsAround(Vector2 at, float range)
        {
            for (int i = mobs.Count - 1; i >= 0; i--)
            {
                var m = mobs[i];
                if (m == null || (m.home - at).sqrMagnitude > range * range) continue;
                mobs.RemoveAt(i);
                Destroy(m.gameObject);
            }
        }

        /// Repère d'arrivée sur la carte « map » quand on y vient du village à pied.
        static char EntrySpawn(string map)
        {
            foreach (var kv in Database.Maps[Database.TownMap].exits)
                if (kv.Value.map == map) return kv.Value.spawn;
            return '<';
        }

        /// Au village : place du portail (à côté du Maître des portails) et place d'arrivée du groupe (devant lui).
        void ArchSpots(out Vector2 gate, out Vector2 arrive)
        {
            Vector2 arch = Leader != null ? Leader.Pos : Vector2.zero;
            bool found = false;
            for (int i = 0; i < npcs.Count; i++)
            {
                if (npcs[i].def.role != "portal") continue;
                arch = npcs[i].Pos;
                found = true;
                break;
            }
            gate = FreeSpot(arch, GateSpots, arch, 0.5f, arch);
            // Sans Maître des portails sur la carte, le groupe reste où il est.
            arrive = found ? FreeSpot(arch, ArriveSpots, gate, ArriveMinGap, arch) : arch;
        }

        /// Appelé par World.Load quand une carte vient d'être construite : redresse le portail s'il doit y être.
        /// Au village : le portail de retour s'il est ouvert, sinon l'arche éteinte. Ailleurs : le portail ouvert
        /// sur cette carte, s'il y en a un.
        public void OnMapReady()
        {
            portal = null;                  // l'ancien a disparu avec la carte précédente
            portalCasting = false;
            inCombat = false;
            pickAim = null;
            // Carte visitée (étapes de quête : « Entrer dans la chapelle »). Chapitre 1 : un message à la première visite.
            if (flags.Add("vu_" + mapId) && World.map != null && World.map.enterMsg.Length > 0) hud.ToastGold(World.map.enterMsg, 4.5f);
            EchoNewMap();                   // les meutes d'Échos pourront de nouveau crier
            ChapterMapReady();              // chapitre 1 : nuit refaite, Passeur, brasiers (GameChapitre1.cs)
            // Marchands : le rachat ne vaut que sur place, et les vitrines se refont à chaque arrivée.
            buybackId = "";
            enchItem = "";
            RollStocks();
            PurgeLoot();                    // le butin resté au sol sur la carte précédente est oublié
            if (mapId == Database.TownMap)
            {
                Vector2 gate, arrive;
                ArchSpots(out gate, out arrive);
                MapDef origin;
                string dest = portalOpen && Database.Maps.TryGetValue(portalMap, out origin) ? "Retour : " + origin.name : "";
                portal = TownPortal.Create(gate, portalOpen, dest);
            }
            else if (portalOpen && portalMap == mapId)
                portal = TownPortal.Create(portalGate, true, Database.Maps[Database.TownMap].name);
            if (portal != null && World.Root != null) portal.transform.SetParent(World.Root, true);
        }

        /// Bouton de mobilité du héros contrôlé (Esquive, Bond, Pas de l'ombre…), dans la direction de la
        /// manette, ou droit devant.
        public void DoMobility()
        {
            var L = Leader;
            if (L == null) return;
            Vector2 dir = hud.joyAim + InputBridge.KeyboardMove();
            if (Time.time < freezeUntil)
            {
                // En plein arrêt sur image : l'appui est gardé et servi dès la fin de l'arrêt (voir Update).
                mobWanted = true;
                mobDir = dir;
                return;
            }
            L.UseSlot(Database.SlotMove, dir);
        }

        /// Vrai si un ennemi debout se trouve à moins de « dist » cases du héros contrôlé.
        public bool FoeNear(float dist)
        {
            var L = Leader;
            return L != null && Nearest(L, dist) != null;
        }

        /// Force des secousses selon l'option : 0 (aucune), 0,5 (douces) ou 1 (normales).
        static float ShakeScale
        {
            get { return Settings.shakeMode <= 0 ? 0f : (Settings.shakeMode == 1 ? Feel.ShakeSoft : 1f); }
        }

        /// Secousse aléatoire (onde au sol : piétinement, atterrissage d'un bond, changement de phase).
        public void Shake(float amount)
        {
            float k = ShakeScale;
            if (k <= 0f) return;
            shake = Mathf.Max(shake, amount * k);
        }

        /// Secousse dirigée : l'écran bouge dans le sens du coup (« dir »), d'une amplitude « amp » (en cases),
        /// en oscillation amortie pendant « time » secondes. La plus forte en cours l'emporte.
        public void ShakeDir(Vector2 dir, float amp, float time)
        {
            float k = ShakeScale;
            if (k <= 0f || amp <= 0f) return;
            amp *= k;
            float running = shakeT < shakeDur ? shakeAmp * (1f - shakeT / shakeDur) : 0f;
            if (amp < running) return;
            shakeAxis = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.right;
            shakeAmp = amp;
            shakeDur = Mathf.Max(0.02f, time);
            shakeT = 0f;
        }

        /// Arrêt sur image à l'impact. Le plus long l'emporte (on n'additionne pas). Juste après un arrêt, aucun
        /// autre ne commence pendant un court instant, sauf s'il est long (critique, ultime) : sans cela, un
        /// tourbillon dans une meute transforme le combat en diaporama.
        public void HitStop(float seconds)
        {
            if (!Settings.hitStop || seconds <= 0f) return;
            // À 30 images par seconde, l'arrêt dure au moins 2 images.
            seconds = Mathf.Max(seconds, 2f * Mathf.Min(Time.deltaTime, 0.04f));
            float now = Time.time;
            if (now >= freezeUntil && now - freezeUntil < Feel.StopGap && seconds < Feel.StopLong) return;
            freezeUntil = Mathf.Max(freezeUntil, now + seconds);
        }

        void LateUpdate()
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            vignette.localScale = new Vector3(w * 2.3f, h * 2.3f, 1f);
            var L = Leader;
            if (!started || L == null || World.map == null) return;

            Vector2 t = L.Pos;                  // position au sol : la caméra ne suit pas la cloche d'un bond
            // La caméra peut dépasser un peu le bord de la carte (fond sombre) : ainsi le héros et les PNJ
            // du bord droit ou du bas ne se retrouvent pas sous les boutons ni sous la manette.
            float minX = w - 0.5f - CamOverLeft, maxX = World.W - 0.5f - w + CamOverRight;
            float minY = h - 0.5f - CamOverBottom, maxY = World.H - 0.5f - h;
            float x = minX > maxX ? (minX + maxX) * 0.5f : Mathf.Clamp(t.x, minX, maxX);
            float y = minY > maxY ? (minY + maxY) * 0.5f : Mathf.Clamp(t.y, minY, maxY);
            var dest = new Vector3(x, y, -10f);
            cam.transform.position = snapCam ? dest : Vector3.Lerp(cam.transform.position, dest, 1f - Mathf.Exp(-10f * Time.deltaTime));
            snapCam = false;
            if (shake > 0.001f)
            {
                Vector2 o = Random.insideUnitCircle * shake;
                cam.transform.position += new Vector3(o.x, o.y, 0f);
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * Feel.ShakeRandomDecay);
            }
            if (shakeT < shakeDur)
            {
                // Secousse dirigée : décalage = sens x amplitude x sinus x amortissement.
                shakeT += Time.deltaTime;
                float swing = shakeAmp * Mathf.Sin(2f * Mathf.PI * Feel.ShakeHz * shakeT) * Mathf.Max(0f, 1f - shakeT / shakeDur);
                cam.transform.position += new Vector3(shakeAxis.x * swing, shakeAxis.y * swing, 0f);
            }
        }

        public void PlaceParty(Vector2 pos)
        {
            for (int i = 0; i < party.Count; i++)
            {
                Vector2 p = pos;
                if (i == 1) p += new Vector2(-0.7f, -0.6f);
                if (i == 2) p += new Vector2(0.7f, -0.6f);
                if (!World.Walkable(p, 0.28f)) p = pos;
                party[i].CancelMotion();            // un bond ou un tourbillon en cours ne continue pas sur la nouvelle carte
                party[i].transform.position = p;
                party[i].target = null;
                party[i].knock = Vector2.zero;
            }
            snapCam = true;
            shake = 0f;
            shakeT = shakeDur;
        }

        // ------------------------------------------------------------------ groupe

        public void SetLeader(int i)
        {
            if (i < 0 || i >= party.Count) return;
            if (party[i].dead) { hud.Toast(party[i].displayName + " est K.O."); return; }
            leaderIdx = i;
        }

        public void CycleLeader()
        {
            for (int k = 1; k <= party.Count; k++)
            {
                int i = (leaderIdx + k) % party.Count;
                if (!party[i].dead) { leaderIdx = i; return; }
            }
        }

        void SwitchToNextAlive()
        {
            for (int i = 0; i < party.Count; i++)
                if (!party[i].dead) { leaderIdx = i; return; }
        }

        /// Camp adverse de « a ». Attention : la liste contient aussi les K.O. (tester « dead »).
        /// On renvoie la liste elle-même pour ne rien allouer à chaque image.
        public List<Actor> Foes(Actor a)
        {
            return a.team == Team.Party ? mobs : party;
        }

        public Actor Nearest(Actor a, float range)
        {
            Actor best = null;
            float bd = range;
            var src = Foes(a);
            for (int i = 0; i < src.Count; i++)
            {
                var f = src[i];
                if (f == null || f.dead) continue;
                float d = (f.Pos - a.Pos).magnitude;
                if (d <= bd) { bd = d; best = f; }
            }
            return best;
        }

        public Actor MostWounded()
        {
            Actor best = null;
            float br = 1.01f;
            foreach (var p in party)
            {
                if (p.dead) continue;
                float r = p.hp / p.maxHp;
                if (r < br) { br = r; best = p; }
            }
            return best;
        }

        public Npc NearestNpc(float range)
        {
            var L = Leader;
            if (L == null) return null;
            Npc best = null;
            float bd = range;
            foreach (var n in npcs)
            {
                float d = (n.Pos - L.Pos).magnitude;
                if (d <= bd) { bd = d; best = n; }
            }
            return best;
        }

        /// PNJ à portée de voix du héros contrôlé (bouton « Parler »).
        public Npc TalkTarget() { return NearestNpc(TalkRange); }

        // ------------------------------------------------------------------ combat

        /// Inflige « mult » x l'attaque de « src » à « tgt ». Renvoie les dégâts du coup s'il a porté, 0 s'il a été
        /// esquivé ou n'a pas eu lieu. « hitSfx » : bruitage sec de l'arme (celui de la classe) ; « quiet » :
        /// dégâts sur la durée (brûlure, sol brûlant) : pas de critique, pas de défense, ni son, ni arrêt sur
        /// image, ni recul. « kind » : nature du coup (Feel.Kind…), qui règle tout le ressenti de l'impact.
        public float Damage(Actor src, Actor tgt, float mult, string hitSfx = Database.SfxHit, bool quiet = false, int kind = Feel.KindNormal)
        {
            if (src == null || tgt == null || tgt.dead) return 0f;
            float a = src.atk * mult;
            if (Time.time < src.atkBuffUntil) a *= 1f + src.atkBuffK;          // Cri de guerre
            if (Time.time < src.dmgBuffUntil) a *= 1f + Database.BenedictionDmg;   // Bénédiction, palier 5
            bool colossus = Time.time < src.colossusUntil;
            if (colossus) a *= Database.ColosseDmg;
            float rage = src.cls != null ? src.RageBonus() : 0f;
            if (rage > 0f) a *= 1f + rage;
            bool crit = false;
            if (!quiet)
            {
                float cc = src.crit + (Time.time < src.critBuffUntil ? src.critBuffK : 0f);
                crit = src.nextCrit || Random.value < cc;
                src.nextCrit = false;
                if (crit) a *= Database.CritMult;
            }
            if (Time.time < tgt.vulnUntil) a *= 1f + tgt.vulnK;                // Faiblesse exposée
            a *= AspectDamage(src, tgt);                                       // gelé, ébranlé, Coup de grâce (Aspects.cs)
            if (tgt.mob != null && tgt.mob.resistAt > 0f) a *= 1f + Database.BrazierBonus * LitBraziers();   // Ancel : la lumière l'affaiblit
            float d = Mathf.Max(1f, a * Random.Range(0.9f, 1.1f) - (quiet ? 0f : tgt.def * 0.6f));
            // Sens du coup : de celui qui frappe vers la cible. La cible le retient avant d'encaisser : il sert
            // au chiffre de dégâts, à sa réaction et, si elle meurt, à sa façon de mourir.
            Vector2 dir = tgt.Pos - src.Pos;
            dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            bool lead = src == Leader;
            tgt.NoteHit(dir, kind, crit, lead);
            if (!tgt.TakeDamage(d, src, crit)) return 0f;       // esquivé : aucun effet d'impact
            AspectAfterHit(src, tgt, crit, kind);               // Grâce partagée, Mèche
            // Élite « Vampirique » : elle se soigne d'une part des dégâts qu'elle inflige.
            if (!quiet && src.elite && src.eliteTrait == Database.TraitVampire && !src.dead) src.Heal(d * Database.EliteVampShare);

            if (src.cls != null && !src.dead)
            {
                src.OnDealt(crit, rage > 0f);                   // passifs : XP, PM rendus par un critique
                // Colosse : chaque coup rend un peu de vie.
                if (colossus && !quiet) src.Heal(src.maxHp * Database.ColosseLeech, false);
            }
            if (quiet) return d;

            if (src.team == Team.Party && tgt.team == Team.Enemy)
            {
                // --- Le son du coup, en trois couches : l'arme (héros contrôlé), le corps frappé (sa matière),
                // et la queue du coup (critique, ou coup lourd). Un compagnon ne joue que le corps, moins fort.
                if (lead && hitSfx != Database.SfxHit) CombatSfx(hitSfx, null, src, Feel.LayerDry);
                int mat = tgt.mob != null ? Mathf.Clamp(tgt.mob.matter, 0, Feel.MatCount - 1) : 0;
                CombatSfx(Random.value < 0.5f ? Feel.MatSfxA[mat] : Feel.MatSfxB[mat], Database.SfxHit, src, Feel.LayerBody);
                if (lead)
                {
                    if (crit) CombatSfx(Database.SfxCrit, null, src, Feel.LayerTail);
                    else if (kind == Feel.KindHeavy) CombatSfx(Feel.SfxHeavyTail, null, src, Feel.LayerTail);
                    // --- Arrêt sur image et secousse dirigée : pour les coups du héros contrôlé seulement.
                    HitStop(Feel.Stop(kind, crit) + (tgt.dead ? Feel.StopKill : 0f));
                    if (kind == Feel.KindUlt) ShakeDir(dir, Feel.ShakeUltAmp, Feel.ShakeUltTime);
                    else if (crit) ShakeDir(dir, Feel.ShakeCritAmp, Feel.ShakeCritTime);
                    else if (kind == Feel.KindHeavy) ShakeDir(dir, Feel.ShakeHeavyAmp, Feel.ShakeHeavyTime);
                }
                else if (kind == Feel.KindUlt) ShakeDir(dir, Feel.ShakeUltAmp * Feel.ShakeAllyUlt, Feel.ShakeUltTime);
                // --- La cible accuse le coup : flash, écrasement, recul selon son poids, éclat, particules.
                tgt.React(dir, kind, crit, lead);
            }
            else if (src.team == Team.Enemy && tgt.team == Team.Party)
            {
                // --- Coup d'un monstre sur un héros : petit recul, jamais d'interruption. Seul un boss fige
                // l'image et secoue l'écran. Un gros coup sur le héros contrôlé rougit les bords de l'écran.
                bool bossHit = src.mob != null && src.mob.boss;
                CombatSfx(crit ? Database.SfxCrit : Feel.SfxHeroHit, Database.SfxHit, src);
                if (!tgt.dead && !tgt.Leaping) tgt.knock = dir * ((bossHit ? Feel.HeroKnockBoss : Feel.HeroKnock) * Feel.KnockDecay);
                if (tgt == Leader)
                {
                    if (bossHit)
                    {
                        HitStop(Feel.StopBossHit);
                        ShakeDir(dir, Feel.ShakeBossHitAmp, Feel.ShakeBossHitTime);
                    }
                    if (d >= tgt.maxHp * Feel.HurtEdgeAt) hurtAt = Time.unscaledTime;
                }
            }
            return d;
        }

        public static int XpNeed(int level)
        {
            return Mathf.RoundToInt(25f * Mathf.Pow(level, 1.6f));
        }

        void GainXp(Actor p, int amount)
        {
            if (p.dead) return;
            p.xp += amount;
            int before = p.level;
            // Bêta 0.15d : chiffres d'avant, pour montrer ce que la montée a donné (Hud.LevelUp, HudNiveau.cs).
            int hp0 = Mathf.RoundToInt(p.maxHp), atk0 = Mathf.RoundToInt(p.atk), def0 = Mathf.RoundToInt(p.def), mp0 = Mathf.RoundToInt(p.maxMp);
            while (p.xp >= XpNeed(p.level))
            {
                p.xp -= XpNeed(p.level);
                p.level++;
                p.Recompute(false);
                p.hp = p.maxHp;
                p.mp = p.maxMp;
                Fx.Text(p.Pos, "Niveau " + p.level + " !", new Color(1f, 0.9f, 0.4f), Feel.TextBig);
            }
            if (p.level == before) return;
            Fx.Ring(p.Pos, 1.4f, new Color(1f, 0.9f, 0.4f, 0.5f), 0.5f);
            Sfx(Database.SfxLevel);
            // Bêta 0.15d (retour iPhone, R2) : le bandeau dit ce que le niveau rapporte, au lieu de « X passe niveau N ».
            hud.LevelUp(p.displayName, p.level, Mathf.RoundToInt(p.maxHp) - hp0, Mathf.RoundToInt(p.atk) - atk0,
                Mathf.RoundToInt(p.def) - def0, Mathf.RoundToInt(p.maxMp) - mp0);
            if (flags.Add("vu_gains_niveau")) hud.Tip("Tes héros gagnent en force à chaque niveau. Dans le Sac, touche leurs chiffres pour le détail.");
            // Plus de point à répartir : un niveau peut débloquer des compétences (annoncées dans le même message).
            CheckUnlocks(p, before);
        }

        /// Compétences débloquées entre le niveau « fromLevel » (exclu) et le niveau actuel du héros : elles vont
        /// d'elles-mêmes dans un emplacement libre, un point doré clignote sur l'icône Compétences, et un message l'annonce.
        /// Renvoie vrai si quelque chose a été débloqué.
        bool CheckUnlocks(Actor p, int fromLevel)
        {
            var sk = p.cls.skills;
            bool any = false;
            for (int i = 0; i < sk.Length; i++)
            {
                var s = sk[i];
                if (s.unlock <= fromLevel || s.unlock > p.level) continue;
                any = true;
                p.skillSeen[i] = false;
                var displaced = p.AutoEquip(i);
                string who = p.displayName + " niveau " + p.level + " — ";
                if (s.cat == SkillCat.Ultime)
                {
                    hud.ToastGold(who + "Ultime débloqué : " + s.name + " !", UltToastTime);
                    // La compétence qui occupait l'emplacement doré n'est pas perdue : on le dit pour le héros du joueur.
                    if (displaced != null && p == Leader) hud.Toast(displaced.name + " reste dans tes compétences");
                }
                else hud.Toast(who + "nouvelle compétence : " + s.name);
            }
            if (any) Tip(Database.TipSkill);
            return any;
        }

        /// Une compétence vient de monter de niveau à l'usage (appelé par Actor.GainSkillXp).
        public void OnSkillLevel(Actor a, int i)
        {
            var s = a.cls.skills[i];
            int lv = a.skillLv[i];
            Fx.Text(a.Pos + Vector2.up * 0.4f, s.name + " niv " + lv, new Color(1f, 0.9f, 0.5f), Feel.TextSmall);
            SfxVol(Database.SfxLevel, Database.SkillUpVolume);
            if (lv == Database.SkillStep1 || lv == Database.SkillStep2)
            {
                // Palier : un nouvel effet arrive. Toujours annoncé, même en plein combat de boss.
                string effect = lv == Database.SkillStep1 ? s.p5 : s.p10;
                hud.ToastGold(s.name + " niveau " + lv + (effect.Length > 0 ? " : " + effect + " !" : " !"), StepToastTime);
                Fx.Ring(a.Pos, 1.6f, new Color(1f, 0.85f, 0.4f, 0.6f), 0.6f);
                return;
            }
            // Les autres montées sont regroupées : plusieurs en moins de 2 s ne font qu'un message.
            if (upCount == 0)
            {
                upFlushAt = Time.unscaledTime + Database.SkillUpGroup;
                upText = s.name;
            }
            else if (upCount < Database.SkillUpMaxNames)
            {
                // À partir de la 2e, on passe au format court : « Tourbillon niv 3 · Soin niv 4 ».
                if (upCount == 1) upText += " niv " + upFirstLv;
                upText += " · " + s.name + " niv " + lv;
            }
            if (upCount == 0) upFirstLv = lv;
            upCount++;
        }

        int upFirstLv;
        const float UltToastTime = 3f, StepToastTime = 3.5f;

        /// Annonce les montées de niveau en attente. Pendant un combat de boss, elles attendent la fin.
        void FlushSkillUps()
        {
            if (upCount == 0 || Time.unscaledTime < upFlushAt || bossActive != null) return;
            hud.Toast(upCount == 1 ? upText + " passe niveau " + upFirstLv : upText);
            upCount = 0;
            upText = "";
        }

        public void OnKill(Actor m)
        {
            var md = m.mob;
            if (m.summoned || m.noReward)
            {
                // Invoqué, ou follet qui a explosé : il s'éteint, sans XP, ni butin, ni compte de quête.
                CombatSfx(md.sfxDeath, Database.SfxKill, null);
                return;
            }
            kills++;
            EncKill(m);                     // encyclopédie : un de plus au compteur de ce monstre
            AspectOnKill(m);                // Plaie lente, Contagion
            // Première victoire sur ce boss ? À lire avant de l'ajouter à la liste : son butin en dépend.
            bool firstKill = md.boss && !bosses.Contains(md.id);
            // Chaque monstre a sa mort et son bruit (repli : le son de mort générique).
            CombatSfx(m.burst ? Feel.SfxBurst : md.sfxDeath, Database.SfxKill, null);
            if (m.elite) Sfx(Feel.SfxEliteDie, null);
            // Chaque ennemi tué par le groupe avance la recharge des ultimes d'une seconde.
            foreach (var p in party) p.UltKill(Database.UltKillCdr);
            int xpGain = md.xp * (m.elite ? Database.EliteXpMult : 1);
            foreach (var p in party) GainXp(p, xpGain);

            QuestDef finished = null;       // quête de chasse que ce monstre vient de finir (message plus bas)
            foreach (var q in Database.Quests)
            {
                if (St(q.id) != 1 || q.type != QuestType.Kill || q.target != md.id) continue;
                bool wasDone = Complete(q);
                int v = Mathf.Min(q.count, Prog(q.id) + 1);
                qProg[q.id] = v;
                hud.Toast(q.title + " : " + v + "/" + q.count);
                if (!wasDone && Complete(q)) finished = q;
            }

            // Objets de quête (chapeaux de champignon, leurres de falot) : ils vont tout droit dans le sac, pour ne
            // pas pouvoir être oubliés au sol.
            foreach (var q in Database.Quests)
            {
                if (q.type != QuestType.Collect || q.dropMob != md.id || St(q.id) != 1) continue;
                // Chapitre 1 : une élite nommée peut avoir sa propre chance (L'Œil-Sentinelle : 100 %).
                float chance = m.EliteName.Length > 0 && q.dropElite > 0f ? q.dropElite : q.dropChance;
                if (Count(q.target) >= q.count || Random.value >= chance) continue;
                AddItem(q.target, 1);
                var drop = Database.Item(q.target);
                string counter = (drop != null ? drop.name : q.target) + " : " + Count(q.target) + "/" + q.count;
                hud.Toast(Count(q.target) == 1 && q.dropMsg.Length > 0 ? q.dropMsg + " (" + counter + ")" : counter);
            }
            // Objet clé d'un boss (la Flamme mère) : droit dans le sac, lui aussi. Bêta 0.14 : le boss revient à
            // chaque retour sur sa carte, mais l'objet clé n'est plus redonné une fois sa quête rendue.
            if (md.keyItem.Length > 0 && Count(md.keyItem) <= 0 && !KeySpent(md.keyItem))
            {
                AddItem(md.keyItem, 1);
                if (md.keyMsg.Length > 0) hud.ToastGold(md.keyMsg, 4.5f);
            }
            StartCoroutine(DropLootLater(m, firstKill));    // le butin jaillit un instant après le début de la mort
            if (m.elite) hud.Toast(m.displayName + " est vaincu : regarde ce qu'il a laissé");
            if (md.boss)
            {
                bosses.Add(md.id);
                PlayJingle();
                // La mort d'un boss est un moment : l'image se fige, l'écran blanchit un instant et tremble.
                bool keepStop = Settings.hitStop;
                if (keepStop) freezeUntil = Mathf.Max(freezeUntil, Time.time + Feel.StopBossDeath);
                whiteAt = Time.unscaledTime;
                ShakeDir(m.HitDir, Feel.ShakeBossDeathAmp, Feel.ShakeBossDeathTime);
                hud.Toast("Victoire : " + md.name + " est vaincu !");
                // Chapitre 1 : la chute dite par l'histoire (la barque qui sombre), ou la fin d'un combat refait.
                if (!firstKill && md.refightEndMsg.Length > 0) hud.ToastGold(md.refightEndMsg, 4f);
                else if (md.deathMsg.Length > 0) hud.ToastGold(md.deathMsg, 4f);
                if (firstKill && md.firstKillMsg.Length > 0)
                {
                    // La lanterne brisée du Cerf : le premier glyphe du jeu s'inscrit au Carnet.
                    hud.ToastGold(md.firstKillMsg, 5f);
                    HearPhrase(Database.Phrase(md.firstKillPhrase));
                }
            }
            ChapterKill(m, firstKill);      // chapitre 1 : meutes de la nuit, Passeur, Ancel (GameChapitre1.cs)
            // Bêta 0.15c : une quête de chasse finie le dit tout de suite, et dit à qui la rendre (après les
            // messages du boss : c'est le plus récent, il reste à l'écran). Le suivi de quête le répète.
            if (finished != null)
            {
                string back = TurnInName(finished);
                if (back.Length > 0) hud.ToastGold("« " + finished.title + " » : objectif atteint. Retourne voir " + back + ".", Database.QuestDoneMsgLife);
            }
            RefreshMarkers();
            UpdateObjective();
        }

        /// Vrai si l'objet clé « id » a déjà servi : une quête terminée l'a repris (la Flamme mère rendue à Orso).
        bool KeySpent(string id)
        {
            foreach (var q in Database.Quests)
                if (q.takeItem == id && St(q.id) == 2) return true;
            return false;
        }

        // ------------------------------------------------------------------ butin au sol

        /// Butin d'un monstre vaincu : il tombe au sol autour de lui (voir GroundLoot). Un monstre ordinaire ne
        /// lâche le plus souvent rien, ou de l'or ; une élite et un boss lâchent toujours, plus et mieux.
        /// Tous les chiffres sont dans Loot.cs (Database.Drop…, Rarity…).
        /// Le butin attend la fin de l'arrêt sur image, puis un court instant : il jaillit pendant la mort du
        /// monstre, pas avant. Si le groupe a changé de carte entre-temps, il est perdu avec elle.
        IEnumerator DropLootLater(Actor m, bool firstKill)
        {
            int mySession = session;
            string map = mapId;
            Vector2 at = m.Pos;
            float waited = 0f;
            while (waited < Feel.LootDelay)
            {
                if (Time.time >= freezeUntil && !modal) waited += Time.deltaTime;
                yield return null;
            }
            if (mySession != session || map != mapId || m == null) yield break;
            DropLoot(m, at, firstKill);
        }

        /// « firstKill » : première victoire sur ce boss (son premier objet est alors un légendaire garanti).
        void DropLoot(Actor m, Vector2 at, bool firstKill)
        {
            var md = m.mob;
            bool boss = md.boss, elite = m.elite;

            // --- Or : un tas pour un monstre ordinaire, plusieurs pour une élite ou un boss.
            if (boss || elite || Random.value < Database.DropGoldChance)
            {
                int amount = Random.Range(md.goldMin, md.goldMax + 1);
                if (!boss) amount = Mathf.RoundToInt(amount * Database.DropGoldMult) * (elite ? Database.EliteGoldMult : 1);
                int piles = boss ? Database.BossGoldPiles : (elite ? Database.EliteGoldPiles : 1);
                piles = Mathf.Clamp(piles, 1, Mathf.Max(1, amount));
                int left = amount;
                for (int i = 0; i < piles && left > 0; i++)
                {
                    int part = i == piles - 1 ? left : Mathf.Min(left, Mathf.Max(1, amount / piles));
                    left -= part;
                    GroundLoot.Spawn(at, "", part);
                }
                if (amount > 0) Fx.Coins(at, Mathf.Clamp(2 + amount / 2, 3, boss ? 14 : 7));
            }

            // --- Butin fixe : chaque ligne de Database.Loot est tirée à part.
            var loot = Database.Loot;
            for (int i = 0; i < loot.Length; i++)
            {
                bool match = loot[i].mob.Length == 0 ? !md.boss : loot[i].mob == md.id;
                if (!match || Random.value >= loot[i].chance) continue;
                DropItem(at, Database.Item(loot[i].item));
            }
            if (elite && Random.value < Database.ElitePotion) DropItem(at, Database.Item("potion_soin"));

            // --- Équipement généré : niveau d'objet selon le monstre et la zone, rareté selon le rang du monstre.
            int count;
            if (boss) count = Database.BossItems;
            else if (elite) count = 1 + (Random.value < Database.EliteSecondItem ? 1 : 0);
            else count = Random.value < Database.DropItemChance ? 1 : 0;
            // Bêta 0.13 : les élites nommées (Grand Tourbier, Ancien Lanternier, Échassier-roi) ont la table des boss.
            float[] table = boss ? Database.RarityBoss : (elite ? (m.EliteName.Length > 0 ? Database.RarityNamedElite : Database.RarityElite) : Database.RarityNormal);
            int zone = World.map != null ? World.map.level : 1;
            int ilvl = Mathf.Max(md.level, zone) + (boss ? Database.BossLvBonus : (elite ? Database.EliteLvBonus : 0));
            // Bêta 0.11 : un rare tombe non identifié (à révéler chez Aubin ou avec un parchemin).
            // Bêta 0.13 : légendaires, garde-chance et premier objet garanti d'un boss (voir RollDrop, Aspects.cs).
            // Bêta 0.14 : légendaire propre au boss. Il peut être le légendaire garanti de la 1re victoire (voir
            // RollDrop) ; sinon il a sa chance à part, à chaque victoire, en plus des objets du boss.
            var sig = boss ? Database.SignatureOf(md) : null;
            bool sigDropped = false;
            for (int i = 0; i < count; i++)
            {
                var it = RollDrop(ilvl, table, boss || elite, boss, boss && firstKill && i == 0, sig);
                if (sig != null && ReferenceEquals(it, sig)) sigDropped = true;
                DropItem(at, it);
            }
            // Chapitre 1 : chance propre à chaque boss (Passeur 15 %, Ancel 18 %) et garde : la 8e victoire de suite
            // sans son légendaire propre le donne (chapitre1-equilibrage.md § 12).
            if (sig != null && !sigDropped && (Random.value < Database.SigChance(md) || SigMiss(md.id) + 1 >= Database.SignatureGuard))
            {
                legPity = 0;                // un légendaire vient de tomber : la garde-chance repart de zéro
                DropItem(at, sig);
                sigDropped = true;
            }
            if (sig != null) SigNote(md.id, sigDropped);
        }

        void DropItem(Vector2 at, ItemDef it)
        {
            if (it == null) return;
            if (GroundLoot.Spawn(at, it.id, 0) == null) return;
            Tip(Database.TipLoot);
            // Objet rare ou unique : un son à part (repli tant que le fichier manque : le son de quête).
            // Un légendaire a le sien, qui part quand l'objet se pose (voir GroundLoot et LegendLanded).
            if (it.rarity == Database.RarRare) SfxOnce(Database.SfxLootRare, "quete");
        }

        /// Un héros passe près d'un tas d'or : il est ramassé (appelé par GroundLoot).
        public void PickGold(GroundLoot l, Actor who)
        {
            if (l == null) return;
            gold += l.gold;
            Fx.Text(who.Pos + Vector2.up * 0.3f, "+" + l.gold + " or", new Color(1f, 0.85f, 0.3f, 0.9f), Feel.TextSmall);
            SfxOnce(Database.SfxGold, "ui");
            ground.Remove(l);
            Destroy(l.gameObject);
        }

        /// Le héros contrôlé ramasse un objet (bouton « Ramasser », voir TryPick) : il va dans le sac. Renvoie
        /// faux si le sac est plein (l'objet reste alors au sol).
        public bool PickItem(GroundLoot l)
        {
            if (l == null) return true;
            var d = Database.Item(l.itemId);
            if (d != null)
            {
                if (!CanTake(d.id))
                {
                    hud.Toast("Sac plein : " + d.name + " reste au sol");
                    return false;
                }
                AddItem(d.id, 1);
                if (d.rarity >= Database.RarRare) hud.ToastGold("Butin " + Database.RarityNames[Database.Rar(d)].ToLowerInvariant() + " : " + d.name + " !", Database.LootToast);
                else hud.Toast("Ramassé : " + d.name);
                // Premier objet non identifié de la partie : on dit quoi en faire.
                if (d.unid && flags.Add("vu_non_identifie")) hud.Tip(Database.TipUnid);
                Sfx(Feel.SfxPick, "ui");
            }
            ground.Remove(l);
            Destroy(l.gameObject);
            return true;
        }

        /// Oublie les objets générés que plus rien ne retient : ni le sac, ni le coffre, ni l'équipement, ni le
        /// butin encore au sol.
        void PurgeLoot()
        {
            keepIds.Clear();
            foreach (var kv in inv) keepIds.Add(kv.Key);
            foreach (var kv in stash) keepIds.Add(kv.Key);
            for (int i = 0; i < party.Count; i++)
            {
                var gear = party[i].gear;
                for (int k = 0; k < gear.Length; k++)
                    if (!string.IsNullOrEmpty(gear[k])) keepIds.Add(gear[k]);
            }
            for (int i = 0; i < ground.Count; i++)
                if (ground[i] != null && ground[i].itemId.Length > 0) keepIds.Add(ground[i].itemId);
            // Marchands : les vitrines de la carte en cours et le dernier objet vendu (rachat) existent encore.
            foreach (var kv in stock)
                for (int i = 0; i < kv.Value.Count; i++) keepIds.Add(kv.Value[i]);
            if (buybackId.Length > 0) keepIds.Add(buybackId);
            Database.PurgeGenerated(keepIds);
            keepIds.Clear();
        }

        public void OnPartyDeath()
        {
            if (wiping) return;
            bool anyAlive = false;
            foreach (var p in party) if (!p.dead) anyAlive = true;
            if (!anyAlive) { StartCoroutine(Wipe()); return; }
            if (Leader.dead) SwitchToNextAlive();
        }

        /// Défaite du groupe : message, fondu, retour au village. Les quêtes gardent leur progression.
        IEnumerator Wipe()
        {
            wiping = true;
            int mySession = session;
            hud.Toast("Le groupe est tombé…");
            yield return new WaitForSeconds(WipeDelay);
            while (busy) yield return null;          // un autre fondu est en cours : on attend son tour
            // Le joueur est revenu au titre entre-temps : cette défaite ne concerne plus la partie en cours.
            if (mySession != session || !started) yield break;
            busy = true;
            yield return hud.Fade(1f);
            gold = gold * 9 / 10;
            foreach (var p in party) p.Revive(0.5f);
            // Dans le donjon, si le feu de veille est allumé, le groupe se réveille près de lui ; sinon à l'auberge.
            MapDef here;
            bool atFire = Database.Maps.TryGetValue(mapId, out here) && here.restFlag.Length > 0 && flags.Contains(here.restFlag) && Database.Maps.ContainsKey(here.restMap);
            // Chapitre 1 : une défaite pendant un combat refait du Passeur ramène au village de jour.
            nightReplay = false;
            // Salle de l'Œil : on revient au feu de l'antichambre et seul le boss est relevé ; les meutes déjà
            // vaincues ne reviennent pas pour cet essai.
            if (atFire && here.keepCleared && here.restMap == mapId) NoteClearedPacks();
            if (atFire) World.Load(here.restMap, '<');
            else World.Load(Database.TownMap, '@');
            UpdateObjective();
            hud.EnterPlay();
            if (atFire) hud.Say("Feu de veille", new[] { "Vous rouvrez les yeux près des braises. La brume a pris un peu d'or au passage." }, null);
            else hud.Say("Corentin, aubergiste", new[] { "On vous a ramenés à moitié gelés. La brume s'est servie dans votre bourse, au passage." }, null);
            busy = false;
            wiping = false;
            yield return hud.Fade(0f);
        }

        // ------------------------------------------------------------------ objets

        public int Count(string id)
        {
            int c;
            return inv.TryGetValue(id, out c) ? c : 0;
        }

        public void AddItem(string id, int n)
        {
            inv[id] = Count(id) + n;
            EncItem(id);                    // encyclopédie : cet objet (sa base, sa rareté, son aspect) a été obtenu
        }

        /// Vrai si le sac peut recevoir cet objet : il y est déjà (il s'empile), ou il reste une case libre.
        public bool CanTake(string id) { return inv.ContainsKey(id) || inv.Count < Database.BagSize; }

        /// Donne un objet au groupe (récompense). Sac plein : il part au coffre de l'auberge ; coffre plein
        /// aussi : il entre quand même dans le sac, pour ne jamais perdre une récompense.
        public void GiveItem(string id, int n)
        {
            var d = Database.Item(id);
            if (CanTake(id) || d == null || d.kind == ItemKind.Quest || d.kind == ItemKind.Key
                || (!stash.ContainsKey(id) && stash.Count >= Database.StashSize))
            {
                AddItem(id, n);
                return;
            }
            stash[id] = StashCount(id) + n;
            EncItem(id);
            hud.Toast("Sac plein : " + d.name + " est au coffre de l'auberge");
        }

        public int StashCount(string id)
        {
            int c;
            return stash.TryGetValue(id, out c) ? c : 0;
        }

        /// Range au coffre tous les exemplaires d'un objet du sac.
        public bool ToStash(string id)
        {
            int n = Count(id);
            var d = Database.Item(id);
            if (n <= 0 || d == null) return false;
            if (d.kind == ItemKind.Quest || d.kind == ItemKind.Key) { hud.Toast(d.name + " reste dans le sac"); return false; }
            if (!stash.ContainsKey(id) && stash.Count >= Database.StashSize) { hud.Toast("Le coffre est plein"); return false; }
            inv.Remove(id);
            stash[id] = StashCount(id) + n;
            return true;
        }

        /// Reprend du coffre tous les exemplaires d'un objet.
        public bool FromStash(string id)
        {
            int n = StashCount(id);
            if (n <= 0) return false;
            if (!CanTake(id)) { hud.Toast("Le sac est plein"); return false; }
            stash.Remove(id);
            AddItem(id, n);
            return true;
        }

        /// Bouton « Trier » : par type, puis du plus rare au moins rare (voir Database.CompareItems).
        public void SortBag() { SortItems(inv); }

        public void SortStash() { SortItems(stash); }

        void SortItems(Dictionary<string, int> box)
        {
            sortIds.Clear();
            sortCounts.Clear();
            foreach (var kv in box) sortIds.Add(kv.Key);
            sortIds.Sort(Database.CompareItems);
            for (int i = 0; i < sortIds.Count; i++) sortCounts.Add(box[sortIds[i]]);
            // On vide puis on remplit dans le nouvel ordre : l'interface parcourt le sac dans l'ordre d'entrée.
            box.Clear();
            for (int i = 0; i < sortIds.Count; i++) box[sortIds[i]] = sortCounts[i];
        }

        /// Échoppe : vend d'un coup tout l'équipement commun du sac (jamais les potions ni les parchemins).
        /// Renvoie le nombre d'objets vendus.
        public int SellCommons()
        {
            sortIds.Clear();
            foreach (var kv in inv)
            {
                var d = Database.Item(kv.Key);
                if (d != null && Database.EquipSlot(d.kind) >= 0 && d.rarity <= Database.RarCommon && kv.Value > 0) sortIds.Add(kv.Key);
            }
            int total = 0, sold = 0;
            for (int i = 0; i < sortIds.Count; i++)
            {
                int n = Count(sortIds[i]);
                total += SellPrice(Database.Item(sortIds[i])) * n;
                sold += n;
                inv.Remove(sortIds[i]);
            }
            gold += total;
            hud.Toast(sold > 0 ? sold + (sold > 1 ? " objets communs vendus : +" : " objet commun vendu : +") + total + " or" : "Aucun équipement commun dans le sac");
            return sold;
        }

        public bool RemoveItem(string id, int n)
        {
            int c = Count(id);
            if (c < n) return false;
            if (c == n) inv.Remove(id);
            else inv[id] = c - n;
            return true;
        }

        /// Potions du sac, petites et grandes confondues (compteur du bouton). « mana » : les potions de mana.
        public int PotionCount(bool mana)
        {
            return mana ? Count("potion_mana") + Count("potion_mana_grande") : Count("potion_soin") + Count("potion_soin_grande");
        }

        /// Potion à boire pour rendre « missing » points : la grande s'il en manque assez pour ne pas la gâcher
        /// (ou s'il ne reste qu'elle), sinon la petite. "" : plus aucune.
        string PickPotion(string small, string big, float missing)
        {
            var bd = Database.Item(big);
            bool hasSmall = Count(small) > 0, hasBig = bd != null && Count(big) > 0;
            if (!hasSmall && !hasBig) return "";
            if (!hasBig) return small;
            if (!hasSmall) return big;
            float gives = Mathf.Max(bd.healHp, bd.healMp);
            return missing >= gives * BigPotionAt ? big : small;
        }

        const float BigPotionAt = 0.75f;    // la grande potion part quand il manque au moins 75 % de ce qu'elle rend

        public void UsePotion()
        {
            if (PotionCount(false) <= 0) { hud.Toast("Plus de potions de soin"); return; }
            var t = MostWounded();
            if (t == null) return;
            UseItemOn(PickPotion("potion_soin", "potion_soin_grande", t.maxHp - t.hp), t);
        }

        public void UseManaPotion()
        {
            if (PotionCount(true) <= 0) { hud.Toast("Plus de potions de mana"); return; }
            Actor best = null;
            float br = 1.01f;
            foreach (var p in party)
            {
                if (p.dead || p.maxMp <= 0) continue;
                float r = p.mp / p.maxMp;
                if (r < br) { br = r; best = p; }
            }
            if (best != null) UseItemOn(PickPotion("potion_mana", "potion_mana_grande", best.maxMp - best.mp), best);
        }

        /// Emplacement porté où irait l'objet « d » sur « h » (-1 si ce n'est pas un équipement). Un anneau va
        /// dans l'emplacement d'anneau libre ; si les deux sont pris, dans « prefer » (celui que le joueur a
        /// touché) ou, à défaut, dans le premier.
        public static int EquipTarget(Actor h, ItemDef d, int prefer = -1)
        {
            int type = d != null ? Database.EquipSlot(d.kind) : -1;
            if (type != Database.EqAnneau || h == null) return type;
            if (string.IsNullOrEmpty(h.gear[Database.EqAnneau])) return Database.EqAnneau;
            if (string.IsNullOrEmpty(h.gear[Database.EqAnneau2])) return Database.EqAnneau2;
            return prefer == Database.EqAnneau2 ? Database.EqAnneau2 : Database.EqAnneau;
        }

        /// Utilise l'objet « id » du sac sur « hero » : boire une potion, ou équiper. « wantSlot » : emplacement
        /// d'anneau à remplacer quand les deux sont pris (-1 = le premier).
        public bool UseItemOn(string id, Actor hero, int wantSlot = -1)
        {
            var d = Database.Item(id);
            if (d == null || hero == null || Count(id) <= 0) return false;
            if (d.kind == ItemKind.Potion)
            {
                if (hero.dead) { hud.Toast(hero.displayName + " est K.O."); return false; }
                RemoveItem(id, 1);
                if (d.healHp > 0)
                {
                    hero.hp = Mathf.Min(hero.maxHp, hero.hp + d.healHp);
                    Fx.Text(hero.Pos, "+" + d.healHp, new Color(0.5f, 1f, 0.6f));
                    AspectPotion(hero, d.healHp);       // Gourde partagée
                }
                if (d.healMp > 0) { hero.mp = Mathf.Min(hero.maxMp, hero.mp + d.healMp); Fx.Text(hero.Pos, "+" + d.healMp + " PM", new Color(0.5f, 0.7f, 1f)); }
                Sfx("soin");
                return true;
            }
            int slot = EquipTarget(hero, d, wantSlot);
            if (slot >= 0)
            {
                // Bêta 0.11 : un objet non identifié ne se porte pas, une arme de classe ne va qu'à sa classe.
                if (d.unid) { Sfx(Feel.SfxUiNo, null); hud.Toast("À identifier d'abord (Aubin, ou un parchemin d'identification)"); return false; }
                if (!Database.CanWear(d, hero.cls)) { Sfx(Feel.SfxUiNo, null); hud.Toast(d.name + " : réservé à la classe " + Database.Class(d.forCls).name); return false; }
                // L'objet prend sa place sur le héros ; celui qu'il remplace retourne dans le sac.
                // Sac plein : l'échange n'est possible que si l'objet équipé libère sa case (dernier exemplaire).
                // Bêta 0.13 : un seul légendaire par héros, l'ancien retourne au sac aussi (voir EquipFromBag, Aspects.cs).
                return EquipFromBag(id, d, hero, slot);
            }
            return false;
        }

        /// Retire l'objet de l'emplacement « slot » (Database.Eq…) et le remet dans le sac.
        public void Unequip(Actor hero, int slot)
        {
            if (hero == null || slot < 0 || slot >= hero.gear.Length) return;
            string id = hero.gear[slot];
            if (string.IsNullOrEmpty(id)) return;
            if (!CanTake(id)) { hud.Toast("Le sac est plein"); return; }
            AddItem(id, 1);
            hero.gear[slot] = "";
            hero.Recompute(false);
        }

        /// Jette un exemplaire d'un objet du sac (jamais un objet de quête ni un objet clé).
        public bool Drop(string id)
        {
            var d = Database.Item(id);
            if (d == null || d.kind == ItemKind.Quest || d.kind == ItemKind.Key) return false;
            if (!RemoveItem(id, 1)) return false;
            hud.Toast("Jeté : " + d.name);
            return true;
        }

        public void Buy(string id)
        {
            var d = Database.Item(id);
            if (d == null) return;
            if (gold < d.price) { Sfx(Feel.SfxUiNo, null); hud.Toast("Pas assez d'or"); return; }
            if (!CanTake(id)) { Sfx(Feel.SfxUiNo, null); hud.Toast("Le sac est plein"); return; }
            gold -= d.price;
            AddItem(id, 1);
            Sfx(Feel.SfxUiBuy, null);
            hud.Toast("Acheté : " + d.name);
        }

        public static int SellPrice(ItemDef d)
        {
            int p = d.price > 0 ? Mathf.Max(1, d.price / 2) : 20;
            // On ne sait pas ce qu'on vend : un objet non identifié part à bas prix.
            return d.unid ? Mathf.Max(1, Mathf.RoundToInt(p * Database.UnidSellShare)) : p;
        }

        public void Sell(string id)
        {
            var d = Database.Item(id);
            if (d == null || d.kind == ItemKind.Quest || d.kind == ItemKind.Key) return;
            if (!RemoveItem(id, 1)) return;
            int price = SellPrice(d);
            gold += price;
            // Vendu par erreur ? Le marchand le garde de côté : on peut le racheter au même prix.
            buybackId = id;
            buybackPrice = price;
            Sfx(Feel.SfxUiBuy, null);
            hud.Toast("Vendu : " + d.name + " (+" + price + " or)");
        }

        // ------------------------------------------------------------------ PNJ et quêtes

        public int St(string id)
        {
            int s;
            return qState.TryGetValue(id, out s) ? s : 0;
        }

        public int Prog(string id)
        {
            int p;
            return qProg.TryGetValue(id, out p) ? p : 0;
        }

        public bool Offerable(QuestDef q)
        {
            return St(q.id) == 0 && (string.IsNullOrEmpty(q.prereq) || St(q.prereq) == 2) && Cond(q.offerCond);
        }

        /// Chapitre 1 : vrai si la quête « q » peut être rendue maintenant (terminée, et sa condition de rendu remplie).
        public bool Turnable(QuestDef q)
        {
            return St(q.id) == 1 && Complete(q) && Cond(q.turnInCond);
        }

        /// Avancement d'une quête « à faire » : les événements comptés, ou (chapitre 1) le nombre des objets de
        /// « items » possédés (les pages d'Ancel : la page 3 a pu être ramassée avant que la quête existe).
        int DoProgress(QuestDef q)
        {
            if (q.items == null) return Prog(q.id);
            int n = 0;
            for (int i = 0; i < q.items.Length; i++) if (Count(q.items[i]) > 0) n++;
            return n;
        }

        public bool Complete(QuestDef q)
        {
            switch (q.type)
            {
                case QuestType.Talk: return true;
                // Un boss déjà vaincu avant de prendre la quête compte quand même (pas besoin de le refaire).
                case QuestType.Kill: return Prog(q.id) >= q.count || (q.count == 1 && bosses.Contains(q.target));
                case QuestType.Do: return DoProgress(q) >= q.count;
                default: return Count(q.target) >= q.count;
            }
        }

        public string Progress(QuestDef q)
        {
            switch (q.type)
            {
                case QuestType.Talk: return "";
                case QuestType.Kill: return " (" + Mathf.Min(q.count, Complete(q) ? q.count : Prog(q.id)) + "/" + q.count + ")";
                case QuestType.Do: return " (" + Mathf.Min(q.count, DoProgress(q)) + "/" + q.count + ")";
                default: return " (" + Mathf.Min(Count(q.target), q.count) + "/" + q.count + ")";
            }
        }

        /// Quête en cours dont l'objectif est rempli (monstre vaincu, objets réunis) mais pas encore rendue : nom
        /// du PNJ à qui la rendre, sinon "". Bêta 0.15c (retour iPhone : le Cerf vaincu, le joueur ne savait pas
        /// qu'il fallait revenir voir Maëlle pour que la brume de l'est se lève).
        public string TurnInName(QuestDef q)
        {
            if (q == null || q.type == QuestType.Talk || !Turnable(q)) return "";
            NpcDef who;
            return Database.Npcs.TryGetValue(q.turnIn, out who) ? who.name : "";
        }

        /// Ce qu'il manque pour ouvrir une sortie fermée par une quête (« quest:<id> ») : quête à rendre, à finir
        /// ou à demander. "" si la condition est d'une autre sorte (la brume dit alors seulement son message).
        public string GateHint(string cond)
        {
            if (string.IsNullOrEmpty(cond) || !cond.StartsWith("quest:") || cond.IndexOf('&') >= 0 || cond.IndexOf('|') >= 0) return "";
            var q = Database.Quest(cond.Substring(6));
            if (q == null || St(q.id) == 2) return "";
            NpcDef who;
            if (St(q.id) == 1)
            {
                string back = TurnInName(q);
                if (back.Length > 0) return "Va rendre « " + q.title + " » à " + back + ".";
                return "Il faut d'abord finir « " + q.title + " ».";
            }
            return Database.Npcs.TryGetValue(q.giver, out who) ? "Parle d'abord à " + who.name + "." : "";
        }

        /// Nombre de quêtes terminées (écran de fin de chapitre, onglet Quêtes).
        public int QuestsDone()
        {
            int n = 0;
            foreach (var q in Database.Quests) if (St(q.id) == 2) n++;
            return n;
        }

        /// Quête à afficher dans le suivi : la principale en cours, sinon la dernière acceptée, sinon une autre en cours.
        public QuestDef TrackedQuest()
        {
            QuestDef other = null;
            foreach (var q in Database.Quests)
            {
                if (St(q.id) != 1) continue;
                if (q.main) return q;
                if (other == null || q.id == lastQuestId) other = q;
            }
            return other;
        }

        /// Prochaine quête principale que l'on peut aller chercher (null s'il n'y en a pas).
        public QuestDef NextMainOffer()
        {
            foreach (var q in Database.Quests) if (q.main && Offerable(q)) return q;
            return null;
        }

        public void TryTalk()
        {
            var n = TalkTarget();
            if (n != null) Talk(n);
        }

        public void Talk(Npc n)
        {
            string id = n.def.id, who = n.def.name;
            flags.Add("pnj_vu_" + id);      // bêta 0.15e : le journal liste les quêtes des PNJ déjà rencontrés (GameQuetes.cs)

            foreach (var q in Database.Quests)
            {
                if (q.turnIn == id && Turnable(q))
                {
                    var qq = q;
                    hud.Say(who, q.done, () => FinishQuest(qq));
                    // Fin du chapitre : le phare passe au doré pendant la 2e ligne, la lumière du nord à la 5e.
                    if (q.id == Database.ChapterEndQuest) hud.SayHook = FinaleLine;
                    return;
                }
            }
            // Bêta 0.11 : un marchand (ou l'aubergiste) qui a aussi une quête à donner ou en cours laisse le choix.
            // Avant, sa quête passait toujours devant : impossible d'acheter chez Ysolde ou Oriane pendant leur quête.
            bool business = n.def.role == "shop" || n.def.role == "inn";
            if (business && HasQuestTalk(id))
            {
                hud.Choose(who, new[] { n.def.role == "shop" ? "Voir la boutique" : "L'auberge", "Parler" }, k =>
                {
                    if (k == 0) RoleAction(n);
                    else if (!QuestTalk(n)) SmallTalk(n);
                });
                return;
            }
            if (!QuestTalk(n)) SmallTalk(n);
        }

        /// Vrai si ce PNJ a une quête en cours à commenter ou une quête à proposer.
        bool HasQuestTalk(string id)
        {
            foreach (var q in Database.Quests)
            {
                if (St(q.id) == 1 && q.giver == id && q.progress != null) return true;
                if (q.giver == id && Offerable(q)) return true;
            }
            return false;
        }

        /// Quête que ce PNJ a à dire, dans l'ordre : le rappel d'une principale en cours, la proposition d'une
        /// principale, le rappel d'une secondaire en cours, la proposition d'une secondaire. (Chapitre 1 : Orso a
        /// des quêtes des deux sortes ; le journal d'Ancel en cours ne doit pas cacher « La nuit bleue ».)
        QuestDef QuestFor(string id, out bool offer)
        {
            offer = false;
            for (int pass = 0; pass < 4; pass++)
            {
                bool main = pass < 2, propose = pass == 1 || pass == 3;
                foreach (var q in Database.Quests)
                {
                    if (q.giver != id || q.main != main) continue;
                    if (propose ? Offerable(q) : (St(q.id) == 1 && q.progress != null))
                    {
                        offer = propose;
                        return q;
                    }
                }
            }
            return null;
        }

        /// Dialogue de quête du PNJ : rappel d'une quête en cours, sinon proposition d'une nouvelle. Renvoie faux
        /// s'il n'a rien à dire là-dessus.
        bool QuestTalk(Npc n)
        {
            string who = n.def.name;
            bool offer;
            var q = QuestFor(n.def.id, out offer);
            if (q == null) return false;
            if (!offer)
            {
                // Sibre : après son rappel, il ouvre ses portails (le chemin de la Galerie reste à portée de main).
                hud.Say(who, q.progress, n.def.role == "portal" ? (System.Action)(() => RoleAction(n)) : null);
                return true;
            }
            var qq = q;
            // Bêta 0.15e (R4, R6) : la fenêtre dit si la quête est principale ou secondaire, et ce qu'elle rapporte.
            string gains, objets;
            RewardLines(qq, out gains, out objets);
            hud.Say(who, q.offer, () => hud.ChooseQuest(qq.title, QuestKind(qq), qq.main, gains, objets, new[] { "Accepter", "Refuser" }, k =>
            {
                if (k != 0) return;
                qState[qq.id] = 1;
                qProg[qq.id] = 0;
                lastQuestId = qq.id;
                hud.Toast((qq.main ? "Nouvelle quête principale : " : "Nouvelle quête secondaire : ") + qq.title);
                var given = Database.Item(qq.giveItem);
                if (given != null && Count(given.id) <= 0)
                {
                    AddItem(given.id, 1);
                    hud.Toast("Reçu : " + given.name);
                }
                Sfx("quete");
                RefreshMarkers();
                UpdateObjective();
                QuestAccepted(qq);          // chapitre 1 : « La nuit bleue » fait tomber la nuit (GameChapitre1.cs)
            }));
            return true;
        }

        /// Hors quête : une réplique dite une seule fois si sa condition est remplie, sinon la phrase suivante du
        /// PNJ, puis ce qu'il fait (boutique, auberge).
        void SmallTalk(Npc n)
        {
            string id = n.def.id, who = n.def.name;
            // Réplique dite une seule fois, quand sa condition est remplie (Bram devant la page d'Ancel…).
            var extras = n.def.extras;
            if (extras != null)
            {
                for (int k = 0; k < extras.Length; k++)
                {
                    if (flags.Contains(extras[k].flag) || !Cond(extras[k].cond)) continue;
                    flags.Add(extras[k].flag);
                    // Chapitre 1 : un mot des Échos expliqué par le PNJ s'apprend à la fin de sa réplique.
                    string teach = extras[k].teachWord, from = "n:" + id;
                    hud.Say(who, extras[k].lines, teach.Length > 0 ? (System.Action)(() => LearnWords(teach, from)) : null);
                    return;
                }
            }

            int i;
            talkIdx.TryGetValue(id, out i);
            talkIdx[id] = i + 1;
            var line = n.def.lines[i % n.def.lines.Length];
            hud.Say(who, new[] { line }, () => RoleAction(n));
        }

        void FinishQuest(QuestDef q)
        {
            if (q.type == QuestType.Collect) RemoveItem(q.target, q.count);
            if (q.takeItem.Length > 0) RemoveItem(q.takeItem, 1);
            qState[q.id] = 2;
            gold += q.gold;
            foreach (var p in party) GainXp(p, q.xp);
            string msg = "Quête terminée : " + q.title + " (+" + q.xp + " XP, +" + q.gold + " or)";
            var r1 = Database.Item(q.rewardItem);
            if (r1 != null)
            {
                GiveItem(r1.id, Mathf.Max(1, q.rewardCount));
                msg += " — Reçu : " + r1.name;
            }
            // Chapitre 1 : seconde récompense, fragments, arme rare de la classe du héros contrôlé.
            var r2 = Database.Item(q.rewardItem2);
            if (r2 != null)
            {
                GiveItem(r2.id, Mathf.Max(1, q.rewardCount2));
                msg += (r1 != null ? ", " : " — Reçu : ") + r2.name;
            }
            if (q.rewardShards > 0)
            {
                shards += q.rewardShards;
                msg += ", " + q.rewardShards + " fragments";
            }
            if (q.rewardWeaponLv > 0)
            {
                var w = RewardWeapon(q.rewardWeaponLv);
                if (w != null)
                {
                    GiveItem(w.id, 1);
                    msg += ", " + w.name;
                }
            }
            hud.Toast(msg);
            Sfx("quete");
            if (q.teachWord.Length > 0) LearnWords(q.teachWord, "q:" + q.id);
            RefreshMarkers();
            UpdateObjective();
            if (q.readAfter != null && q.readAfter.Length > 0) hud.Say(q.readWho, q.readAfter, null);
            QuestFinished(q);               // chapitre 1 : phare bleu, fin du chapitre (GameChapitre1.cs)
        }

        void RoleAction(Npc n)
        {
            switch (n.def.role)
            {
                case "inn":
                    inInn = true;           // musique de l'auberge tant que le choix est ouvert
                    var opts = new List<string> { "Se reposer et sauvegarder", "Ouvrir le coffre" };
                    bool canHire = party.Count < 3;
                    if (canHire) opts.Add("Recruter un mercenaire (" + MercenaryPrice + " or)");
                    opts.Add("Partir");
                    hud.Choose("Auberge de Brumeval", opts.ToArray(), k =>
                    {
                        if (k == 0) Rest();
                        else if (k == 1) hud.OpenStash();
                        else if (canHire && k == 2) OfferMercenaries();
                    });
                    break;
                case "shop":
                    hud.OpenShop(n.def);
                    break;
                case "portal":
                    SibrePortal();          // chapitre 1 : le portail vers la Galerie, une fois « L'œil s'ouvre » acceptée
                    break;
            }
        }

        void Rest()
        {
            foreach (var p in party)
            {
                p.Revive(1f);
                p.hp = p.maxHp;
                p.mp = p.maxMp;
                p.ReadyAll();
            }
            Save();
            Sfx("soin");
            hud.Toast("Groupe reposé. Partie sauvegardée.");
        }

        void OfferMercenaries()
        {
            var list = new List<ClassDef>();
            foreach (var c in Database.Classes)
            {
                bool taken = false;
                foreach (var p in party) if (p.cls == c) taken = true;
                if (!taken) list.Add(c);
            }
            var labels = new List<string>();
            foreach (var c in list) labels.Add(c.name + " — " + c.role);
            labels.Add("Annuler");
            hud.Choose("Mercenaires disponibles", labels.ToArray(), k =>
            {
                if (k >= list.Count) return;
                if (gold < MercenaryPrice) { hud.Toast("Pas assez d'or"); return; }
                gold -= MercenaryPrice;
                var c = list[k];
                var a = AddHero(c, MercNames[Random.Range(0, MercNames.Length)], Leader != null ? Leader.level : 1);
                // Pour ne pas être en retard sur le groupe, il arrive avec les compétences de sa barre déjà montées :
                // niveau min(5, 1 + niveau du héros / 3).
                int mercLv = Mathf.Clamp(1 + a.level / Database.MercSkillEvery, 1, Database.MercSkillCap);
                for (int slot = 0; slot < a.bar.Length; slot++)
                    if (a.bar[slot] >= 0) a.skillLv[a.bar[slot]] = mercLv;
                a.ReadyAll();
                a.Recompute(true);
                a.transform.position = Leader != null ? Leader.Pos + new Vector2(0.7f, -0.6f) : Vector2.zero;
                hud.Toast(a.displayName + " (" + c.name + ") rejoint le groupe");
            });
        }

        // ------------------------------------------------------------------ objectif et astuces

        /// Cherche où se trouve le prochain objectif de la quête principale : PNJ à qui parler,
        /// monstre à vaincre, ou sortie qui mène à la bonne carte.
        public void UpdateObjective()
        {
            objValid = false;
            if (!started || World.map == null || Leader == null) return;

            QuestDef q = null;
            foreach (var x in Database.Quests)
                if (x.main && St(x.id) == 1) { q = x; break; }
            if (q == null)
            {
                q = NextMainOffer();
                if (q != null) PointNpc(q.giver);
                return;
            }
            if (q.type == QuestType.Talk || Complete(q)) PointNpc(q.turnIn);
            else if (PointStep(q)) return;
            else if (q.type == QuestType.Kill) PointMob(q.target);
            else if (q.type == QuestType.Do) PointUnlit(Database.FlagBeacons);
        }

        /// Chapitre 1 : objectif de l'étape en cours d'une quête à étapes, quand sa condition dit où aller : un
        /// objet à toucher (« flag:prop_<id> »), un groupe de lanternes, une carte à visiter (« flag:vu_<carte> »),
        /// une meute de la carte (les étapes de la nuit), un boss. Renvoie faux pour laisser la règle ordinaire.
        bool PointStep(QuestDef q)
        {
            if (q.stepConds == null) return false;
            string c = null;
            for (int i = 0; i < q.stepConds.Length; i++)
                if (!Cond(q.stepConds[i])) { c = q.stepConds[i]; break; }
            if (c == null || !c.StartsWith("flag:")) return c != null && c.StartsWith("boss:") && PointBoss(c.Substring(5));
            string f = c.Substring(5);
            if (Database.GroupNeed.ContainsKey(f)) { PointUnlit(f); return true; }
            if (f.StartsWith("prop_")) { PointProp(f.Substring(5)); return true; }
            if (f.StartsWith("vu_")) { PointExit(f.Substring(3)); return true; }
            // Étape « meute vaincue » (la nuit bleue) : le monstre de cette meute le plus proche.
            var map = World.map;
            if (map != null && map.packs != null)
                for (int k = 0; k < map.packs.Length; k++)
                    if (map.packs[k] != null && map.packs[k].clearFlag == f) { PointPack(k + 1); return true; }
            return false;
        }

        bool PointBoss(string id)
        {
            PointMob(id);
            return true;
        }

        /// Le monstre debout le plus proche de la meute numéro « pack » de la carte en cours.
        void PointPack(int pack)
        {
            Vector2 from = Leader.Pos;
            float bd = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m == null || m.dead || m.pack != pack) continue;
                float d = (m.Pos - from).sqrMagnitude;
                if (d < bd) { bd = d; objPos = m.Pos; objValid = true; }
            }
        }

        /// L'objet à toucher « id » sur cette carte ; sinon la sortie vers la carte où il est posé.
        void PointProp(string id)
        {
            for (int i = 0; i < props.Count; i++)
                if (props[i] != null && props[i].def.id == id) { objPos = props[i].Pos; objValid = true; return; }
            foreach (var kv in Database.Maps)
                if (kv.Value.props.ContainsValue(id) || kv.Value.propCells.ContainsValue(id)) { PointExit(kv.Key); return; }
        }

        /// Objectif d'une quête « à faire » : la balise (ou la lanterne) éteinte la plus proche du groupe « group » ;
        /// sur une autre carte, la sortie qui mène vers celle où il y en a.
        void PointUnlit(string group)
        {
            Vector2 from = Leader.Pos;
            float bd = float.MaxValue;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null || p.lit || p.def.kind != Database.PropBeacon || (p.def.group.Length > 0 ? p.def.group : Database.FlagBeacons) != group) continue;
                float d = (p.Pos - from).sqrMagnitude;
                if (d < bd) { bd = d; objPos = p.Pos; objValid = true; }
            }
            if (objValid) return;
            foreach (var kv in Database.Maps)
            {
                bool has = false;
                foreach (var pr in kv.Value.props)
                {
                    PropDef pd;
                    if (Database.Props.TryGetValue(pr.Value, out pd) && pd.kind == Database.PropBeacon && (pd.group.Length > 0 ? pd.group : Database.FlagBeacons) == group) has = true;
                }
                if (has) { PointExit(kv.Key); return; }
            }
        }

        void PointNpc(string id)
        {
            foreach (var n in npcs)
                if (n.def.id == id) { objPos = n.Pos; objValid = true; return; }
            foreach (var kv in Database.Maps)
                if (kv.Value.npcs.ContainsValue(id)) { PointExit(kv.Key); return; }
        }

        void PointMob(string id)
        {
            // Le plus proche encore debout. Bêta 0.14 : un monstre vaincu ne revient plus tout seul ; s'il n'en
            // reste aucun sur cette carte, pas de flèche (ils reviendront quand le groupe y reviendra).
            Vector2 from = Leader.Pos;
            Actor best = null;
            float bd = float.MaxValue;
            bool here = false;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m == null || m.mob == null || m.mob.id != id || m.summoned) continue;
                here = true;
                if (m.dead) continue;
                float d = (m.Pos - from).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            if (best != null) { objPos = best.Pos; objValid = true; return; }
            if (here) return;
            foreach (var kv in Database.Maps)
            {
                if (kv.Value.mobs.ContainsValue(id)) { PointExit(kv.Key); return; }
                // Monstre de meute (loups, slimes) : la carte où une meute de cette espèce est placée.
                var packs = kv.Value.packs;
                if (packs == null) continue;
                for (int k = 0; k < packs.Length; k++)
                    if (packs[k] != null && packs[k].mob == id) { PointExit(kv.Key); return; }
            }
        }

        void PointExit(string toMap)
        {
            Vector2 p;
            if (toMap == mapId) return;
            // Chapitre 1 : du village, le portail de Sibre mène tout droit à la Galerie (et donc à la Salle de l'Œil).
            if (mapId == Database.TownMap && St("q_oeil") >= 1 && (toMap == "galerie" || toMap == "oeil")) { PointNpc("portails"); return; }
            // La carte visée n'est pas toujours voisine (le village vu du Puits) : on montre la première sortie du chemin.
            string hop = NextHop(mapId, toMap);
            if (hop.Length > 0 && World.ExitTo(hop, out p)) { objPos = p; objValid = true; }
        }

        readonly List<string> hopQueue = new List<string>();
        readonly Dictionary<string, string> hopFirst = new Dictionary<string, string>();

        /// Carte voisine de « from » par laquelle passe le plus court chemin vers « to » ("" s'il n'y en a pas).
        string NextHop(string from, string to)
        {
            MapDef start;
            if (!Database.Maps.TryGetValue(from, out start)) return "";
            hopQueue.Clear();
            hopFirst.Clear();
            hopFirst[from] = "";
            hopQueue.Add(from);
            for (int head = 0; head < hopQueue.Count; head++)
            {
                string cur = hopQueue[head];
                MapDef md;
                if (!Database.Maps.TryGetValue(cur, out md)) continue;
                foreach (var kv in md.exits)
                {
                    string next = kv.Value.map;
                    if (hopFirst.ContainsKey(next)) continue;
                    // Première carte du chemin : la voisine de départ par laquelle on est passé.
                    hopFirst[next] = cur == from ? next : hopFirst[cur];
                    if (next == to) return hopFirst[next];
                    hopQueue.Add(next);
                }
            }
            return "";
        }

        void CheckTips()
        {
            var L = Leader;
            if (L == null || L.dead) return;
            if (!tipSeen[Database.TipAttack] && Nearest(L, 5f) != null) Tip(Database.TipAttack);
            if (!tipSeen[Database.TipTalk] && TalkTarget() != null) Tip(Database.TipTalk);
        }

        /// Astuce de première fois : affichée une seule fois, puis retenue dans les réglages.
        void Tip(int i)
        {
            if (i < 0 || i >= tipSeen.Length || tipSeen[i]) return;
            tipSeen[i] = true;
            Settings.SetTipSeen(Database.TipIds[i], true);
            PlayerPrefs.Save();
            hud.Tip(Application.isMobilePlatform ? Database.TipsTouch[i] : Database.TipsKeys[i]);
        }

        // ------------------------------------------------------------------ sauvegarde

        /// Écrit la partie dans son emplacement : la clé principale, puis une copie de secours. Appelée à la
        /// main (auberge, options) et toute seule : à chaque changement de carte, toutes les 60 s hors combat, et
        /// quand le jeu passe en arrière-plan.
        public void Save()
        {
            if (!started || party.Count == 0) return;
            nextAutoSave = Time.unscaledTime + Database.AutoSaveEvery;
            PurgeLoot();
            var s = new SaveData
            {
                gold = gold, playTime = playTime, kills = kills, fileVer = FileVersion,
                portalOpen = portalOpen, portalMap = portalMap ?? "",
                portalBackX = portalBack.x, portalBackY = portalBack.y, portalGateX = portalGate.x, portalGateY = portalGate.y,
                genNext = Database.GenNext, mapId = mapId ?? "", shards = shards
            };
            foreach (var p in party)
            {
                var h = new HeroSave
                {
                    cls = p.cls.id, name = p.displayName,
                    // « weapon » et « armor » restent écrits : une version précédente du jeu sait encore les lire.
                    weapon = p.gear[Database.EqArme] ?? "", armor = p.gear[Database.EqTorse] ?? "",
                    level = p.level, xp = p.xp, ver = SaveVersion, bar = new string[Database.BarSlots],
                    gear = new string[Database.EquipSlots]
                };
                for (int slot = 0; slot < h.gear.Length; slot++) h.gear[slot] = p.gear[slot] ?? "";
                // Les compétences sont retenues par leur id : l'ordre de la liste d'une classe peut changer.
                var sk = p.cls.skills;
                for (int i = 0; i < sk.Length; i++)
                {
                    if (p.skillLv[i] > 1 || p.skillXp[i] > 0)
                    {
                        h.skIds.Add(sk[i].id);
                        h.skLv.Add(p.skillLv[i]);
                        h.skXp.Add(p.skillXp[i]);
                    }
                    if (p.aiMode[i] != 0)
                    {
                        h.aiIds.Add(sk[i].id);
                        h.aiModes.Add(p.aiMode[i]);
                    }
                    if (p.skillSeen[i] && p.Unlocked(i)) h.skSeen.Add(sk[i].id);
                }
                for (int slot = 0; slot < h.bar.Length; slot++)
                    h.bar[slot] = p.bar[slot] >= 0 ? sk[p.bar[slot]].id : "";
                s.heroes.Add(h);
            }
            foreach (var kv in inv) { s.invIds.Add(kv.Key); s.invCounts.Add(kv.Value); }
            foreach (var kv in stash) { s.stashIds.Add(kv.Key); s.stashCounts.Add(kv.Value); }
            foreach (var kv in qState) { s.qIds.Add(kv.Key); s.qStates.Add(kv.Value); s.qProg.Add(Prog(kv.Key)); }
            s.bosses.AddRange(bosses);
            s.flags.AddRange(flags);
            SaveLegends(s);                 // bêta 0.13 : recueil des aspects, garde-chance
            EncSave(s);                     // bêta 0.13 : encyclopédie
            SaveLangue(s);                  // chapitre 1 : mots appris, phrases entendues et comprises
            SaveChapter(s);                 // chapitre 1 : gardes des légendaires propres
            // Objets générés : on écrit ceux du sac, du coffre et de l'équipement (le butin au sol n'est pas gardé).
            foreach (var kv in inv) SaveGenerated(s, kv.Key);
            foreach (var kv in stash) SaveGenerated(s, kv.Key);
            foreach (var p in party)
                for (int slot = 0; slot < p.gear.Length; slot++) SaveGenerated(s, p.gear[slot]);

            string json = JsonUtility.ToJson(s);
            saveSlot = Mathf.Clamp(saveSlot, 1, Database.SaveSlots);
            PlayerPrefs.SetString(SlotKey(saveSlot), json);
            PlayerPrefs.SetString(BackupKey(saveSlot), json);   // copie de secours, relue si la principale est illisible
            PlayerPrefs.SetInt(SlotPref, saveSlot);
            PlayerPrefs.Save();
        }

        static void SaveGenerated(SaveData s, string id)
        {
            var d = Database.Item(id);
            if (d != null && d.generated) s.gen.Add(Database.ToSave(d));
        }

        /// Lit un texte de sauvegarde. Null s'il est vide, abîmé ou sans héros.
        static SaveData Parse(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            SaveData s = null;
            try { s = JsonUtility.FromJson<SaveData>(json); }
            catch (System.Exception e) { Debug.LogWarning("Sauvegarde illisible : " + e.Message); }
            if (s == null || s.heroes == null || s.heroes.Count == 0) return null;
            return s;
        }

        /// Sauvegarde de l'emplacement « n » (1 à 3) : la clé principale, ou la copie de secours si la principale
        /// ne se lit pas (« fromBackup » vaut alors vrai). Null si l'emplacement est vide ou perdu.
        public SaveData ReadSlot(int n, out bool fromBackup)
        {
            fromBackup = false;
            var s = Parse(PlayerPrefs.GetString(SlotKey(n), ""));
            if (s != null) return s;
            s = Parse(PlayerPrefs.GetString(BackupKey(n), ""));
            fromBackup = s != null;
            return s;
        }

        /// Mise en arrière-plan (changement d'onglet, téléphone verrouillé, appli quittée) : on sauvegarde, car
        /// le navigateur peut ne jamais rendre la main.
        void OnApplicationPause(bool paused) { if (paused) FocusSave(); }

        void OnApplicationFocus(bool focused) { if (!focused) FocusSave(); }

        void FocusSave()
        {
            if (!started || busy || wiping || party.Count == 0) return;
            if (Time.unscaledTime - lastFocusSave < Database.FocusSaveGap) return;
            lastFocusSave = Time.unscaledTime;
            Save();
        }

        public bool LoadGame()
        {
            bool fromBackup;
            saveSlot = Mathf.Clamp(saveSlot, 1, Database.SaveSlots);
            SaveData s = ReadSlot(saveSlot, out fromBackup);
            if (s == null) return false;

            session++;
            ClearParty();
            // Les objets générés d'abord : l'équipement et le sac les retrouvent par leur identifiant.
            Database.ClearGenerated();
            Database.GenNext = Mathf.Max(1, s.genNext);
            if (s.gen != null)
                for (int i = 0; i < s.gen.Count; i++) Database.RestoreItem(s.gen[i]);
            ground.Clear();
            chest = null;
            inCombat = false;
            ResetShops();
            shards = Mathf.Max(0, s.shards);
            bool converted = false;
            strays.Clear();
            foreach (var h in s.heroes)
            {
                var a = Actor.CreateHero(Database.Class(h.cls), h.name);
                a.level = Mathf.Max(1, h.level);
                a.xp = Mathf.Max(0, h.xp);
                a.InitSkills();             // base : tout au niveau 1, barre conseillée pour ce niveau
                if (h.ver >= SaveVersion) ReadSkills(a, h);
                else { ConvertOldSkills(a, h); converted = true; }
                a.ReadyAll();
                ReadGear(a, h);
                a.Recompute(true);
                party.Add(a);
            }
            upCount = 0;
            gold = s.gold;
            inv.Clear();
            if (s.invIds != null && s.invCounts != null)
            {
                // Un objet qui n'existe plus (retiré du jeu, ou généré sur une base disparue) n'est pas repris :
                // il occuperait une case du sac sans jamais y apparaître.
                for (int i = 0; i < s.invIds.Count && i < s.invCounts.Count; i++)
                    if (Database.Item(s.invIds[i]) != null && s.invCounts[i] > 0) inv[s.invIds[i]] = s.invCounts[i];
            }
            for (int i = 0; i < strays.Count; i++) AddItem(strays[i], 1);
            strays.Clear();
            stash.Clear();
            if (s.stashIds != null && s.stashCounts != null)
            {
                for (int i = 0; i < s.stashIds.Count && i < s.stashCounts.Count; i++)
                    if (Database.Item(s.stashIds[i]) != null && s.stashCounts[i] > 0) stash[s.stashIds[i]] = s.stashCounts[i];
            }
            qState.Clear();
            qProg.Clear();
            if (s.qIds != null)
            {
                for (int i = 0; i < s.qIds.Count; i++)
                {
                    qState[s.qIds[i]] = s.qStates != null && i < s.qStates.Count ? s.qStates[i] : 0;
                    qProg[s.qIds[i]] = s.qProg != null && i < s.qProg.Count ? s.qProg[i] : 0;
                }
            }
            bosses.Clear();
            if (s.bosses != null) foreach (var b in s.bosses) bosses.Add(b);
            flags.Clear();
            if (s.flags != null) foreach (var f in s.flags) flags.Add(f);
            talkIdx.Clear();
            playTime = Mathf.Max(0f, s.playTime);
            kills = Mathf.Max(0, s.kills);
            lastQuestId = "";
            inInn = false;
            wiping = false;
            // Portail de ville : on ne le rouvre que s'il mène à une carte qui existe encore.
            portalCasting = false;
            portalMap = s.portalMap ?? "";
            portalOpen = s.portalOpen && portalMap != Database.TownMap && Database.Maps.ContainsKey(portalMap);
            if (!portalOpen) portalMap = "";
            portalBack = new Vector2(s.portalBackX, s.portalBackY);
            portalGate = new Vector2(s.portalGateX, s.portalGateY);
            // Sauvegarde d'avant la bêta 0.8 : elle reçoit ses parchemins de départ, une seule fois.
            bool oldFile = s.fileVer < ScrollFileVersion;
            if (oldFile) AddItem(Database.PortalScroll, Database.StartScrolls);
            // Bêta 0.13 : recueil et encyclopédie ; une sauvegarde plus ancienne est convertie une fois (un seul
            // légendaire par héros, cadeau si le Cerf est déjà vaincu, boss vaincus comptés dans le bestiaire).
            LoadLegends(s);
            EncLoad(s);
            if (s.fileVer < LegendFileVersion)
            {
                ConvertLegends();
                EncConvert();
            }
            // Bêta 0.14 : 8 emplacements. L'ancien bijou a été rangé par ReadGear ; on le dit une fois.
            bool newSlots = s.fileVer < SlotsFileVersion;
            // Chapitre 1 : langue des Échos et gardes des légendaires propres (listes absentes d'une sauvegarde plus
            // ancienne : rien n'est perdu, les mots déjà acquis sont rattrapés une fois).
            LoadLangue(s);
            LoadChapter(s);
            if (s.fileVer < LangueFileVersion) ConvertLangue();

            started = true;
            nextAutoSave = Time.unscaledTime + Database.AutoSaveEvery;
            // Bêta 0.9 : on reprend sur la carte de la sauvegarde, à son entrée (au village : sur la place).
            string map = s.mapId ?? "";
            if (map.Length == 0 || map == Database.TownMap || !Database.Maps.ContainsKey(map)) World.Load(Database.TownMap, '@');
            else World.Load(map, EntrySpawn(map));
            UpdateObjective();
            if (fromBackup) hud.Toast("Sauvegarde abîmée : la copie de secours a été chargée");
            if (converted) hud.Toast("Nouveau : tes compétences montent à l'usage. Regarde l'icône Compétences");
            if (oldFile) hud.Toast("Nouveau : " + Database.StartScrolls + " parchemins de portail dans ton sac");
            if (newSlots) hud.Toast("Nouveau : 2 anneaux et 1 amulette par héros. Les objets au sol se ramassent avec le bouton.");
            return true;
        }

        /// Équipement d'une sauvegarde. Bêta 0.14 : 8 emplacements. Bêta 0.8 à 0.13 : 6 emplacements, dans le
        /// même ordre pour les 6 premiers ; l'ancien bijou (numéro 4) reste à l'Amulette si c'en est une, et
        /// passe à l'Anneau 1 si c'est un anneau (PutGear le range selon son type). Avant la 0.8 : une arme et
        /// une armure. Un objet inconnu, ou qui n'a sa place nulle part, est rendu au sac plutôt que perdu (le
        /// sac est relu juste après, d'où la liste « strays »).
        void ReadGear(Actor a, HeroSave h)
        {
            for (int slot = 0; slot < a.gear.Length; slot++) a.gear[slot] = "";
            if (h.gear != null && h.gear.Length >= OldEquipSlots)
            {
                int n = Mathf.Min(a.gear.Length, h.gear.Length);
                for (int slot = 0; slot < n; slot++) PutGear(a, slot, h.gear[slot]);
                return;
            }
            PutGear(a, Database.EqArme, h.weapon);
            PutGear(a, Database.EqTorse, h.armor);
        }

        const int OldEquipSlots = 6;        // emplacements d'une sauvegarde des bêtas 0.8 à 0.13

        void PutGear(Actor a, int slot, string id)
        {
            var d = Database.Item(id);
            if (d == null) return;                  // vide, ou objet retiré du jeu depuis
            int fits = Database.EquipSlot(d.kind);
            if (fits < 0) { strays.Add(id); return; }
            if (Database.SlotTakes(slot, d.kind) && string.IsNullOrEmpty(a.gear[slot])) a.gear[slot] = id;
            else if (string.IsNullOrEmpty(a.gear[fits])) a.gear[fits] = id;                 // rangé au bon endroit
            else if (fits == Database.EqAnneau && string.IsNullOrEmpty(a.gear[Database.EqAnneau2])) a.gear[Database.EqAnneau2] = id;
            else strays.Add(id);                    // rendu au sac après la lecture de l'inventaire
        }

        readonly List<string> strays = new List<string>();

        /// Compétences d'une sauvegarde de la bêta 0.7 ou plus. Tout champ absent ou inconnu est ignoré :
        /// le héros garde alors la valeur de départ (niveau 1, barre conseillée).
        void ReadSkills(Actor a, HeroSave h)
        {
            var c = a.cls;
            if (h.skIds != null)
            {
                for (int k = 0; k < h.skIds.Count; k++)
                {
                    int i = c.Index(h.skIds[k]);
                    if (i < 0) continue;            // compétence retirée du jeu depuis
                    int lv = h.skLv != null && k < h.skLv.Count ? h.skLv[k] : 1;
                    a.skillLv[i] = Mathf.Clamp(lv, 1, Database.SkillMaxLv);
                    int x = h.skXp != null && k < h.skXp.Count ? h.skXp[k] : 0;
                    // XP dans le niveau en cours : jamais plus que ce qu'il faut pour le niveau suivant.
                    a.skillXp[i] = a.skillLv[i] >= Database.SkillMaxLv ? 0 : Mathf.Clamp(x, 0, Database.SkillXpCost[a.skillLv[i] - 1] - 1);
                }
            }
            if (h.aiIds != null)
            {
                for (int k = 0; k < h.aiIds.Count; k++)
                {
                    int i = c.Index(h.aiIds[k]);
                    if (i >= 0 && h.aiModes != null && k < h.aiModes.Count) a.aiMode[i] = Mathf.Clamp(h.aiModes[k], 0, 2);
                }
            }
            if (h.bar != null && h.bar.Length == Database.BarSlots)
            {
                int attack = a.bar[Database.SlotAttack];        // attaque de la barre conseillée, en secours
                for (int slot = 0; slot < a.bar.Length; slot++) a.bar[slot] = -1;
                for (int slot = 0; slot < a.bar.Length; slot++)
                {
                    int i = c.Index(h.bar[slot]);
                    // On ne garde que ce qui est encore valable : débloqué, bonne catégorie, pas en double.
                    if (i >= 0 && a.Accepts(slot, i) && a.SlotOf(i) < 0) a.bar[slot] = i;
                }
                if (a.bar[Database.SlotAttack] < 0) a.bar[Database.SlotAttack] = attack;    // jamais sans attaque de base
            }
            // Une compétence débloquée absente de la liste « vue » fait clignoter l'icône Compétences (par exemple une
            // compétence ajoutée au jeu depuis la sauvegarde).
            if (h.skSeen != null)
            {
                for (int i = 0; i < c.skills.Length; i++)
                    if (a.Unlocked(i)) a.skillSeen[i] = h.skSeen.Contains(c.skills[i].id);
            }
        }

        /// Ancienne sauvegarde (points à répartir, 3 compétences par classe). Les niveaux sont gardés (1 à 5),
        /// l'XP repart de zéro, la barre est la barre conseillée, et chaque point non dépensé donne un niveau,
        /// à tour de rôle, aux compétences de la barre (compétence 1, compétence 2, emplacement doré, passif).
        void ConvertOldSkills(Actor a, HeroSave h)
        {
            var c = a.cls;
            for (int k = 0; k < c.legacy.Length; k++)
            {
                int i = c.Index(c.legacy[k]);
                if (i < 0) continue;
                if (h.skillLv != null && k < h.skillLv.Length) a.skillLv[i] = Mathf.Clamp(h.skillLv[k], 1, Database.LegacyMaxLv);
                if (h.ai != null && k < h.ai.Length) a.aiMode[i] = Mathf.Clamp(h.ai[k], 0, 2);
            }
            int points = Mathf.Max(0, h.sp);
            bool given = true;
            while (points > 0 && given)
            {
                given = false;
                for (int slot = Database.SlotSkill1; slot <= Database.SlotPassive && points > 0; slot++)
                {
                    int i = a.bar[slot];
                    if (i < 0 || a.skillLv[i] >= Database.LegacyMaxLv) continue;
                    a.skillLv[i]++;
                    points--;
                    given = true;
                }
            }
        }

        // ------------------------------------------------------------------ musique et bruitages

        /// Les musiques se rangent dans Assets/Resources/Music/ (titre, village, auberge, lisiere, boss, mystere, victoire...).
        /// Le nouveau morceau monte pendant que l'ancien s'éteint (fondu enchaîné, voir FadeMusic).
        public void PlayMusic(string id) { PlayMusic(id, ""); }

        /// « alt » : morceau de repli si « id » n'existe pas encore dans le projet (le Marais joue « mystere »
        /// tant que sa musique n'est pas livrée).
        public void PlayMusic(string id, string alt)
        {
            if (id == curMusic) return;
            curMusic = id;
            var clip = Resources.Load<AudioClip>("Music/" + id);
            if (clip == null && !string.IsNullOrEmpty(alt)) clip = Resources.Load<AudioClip>("Music/" + alt);

            // La piste en cours devient celle qui s'éteint ; l'autre repart de zéro avec le nouveau morceau.
            var t = musicOld;
            musicOld = musicCur;
            musicCur = t;
            musicOldK = musicCurK;
            musicCurK = 0f;
            musicCur.Stop();
            musicCur.clip = clip;
            musicCur.volume = 0f;
            if (clip != null) musicCur.Play();
        }

        void FadeMusic()
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.1f) / MusicFade;
            float vol = MusicBase * Settings.music;
            musicCurK = Mathf.MoveTowards(musicCurK, 1f, step);
            musicCur.volume = musicCurK * vol;
            if (musicOldK > 0f)
            {
                musicOldK = Mathf.MoveTowards(musicOldK, 0f, step);
                musicOld.volume = musicOldK * vol;
                if (musicOldK <= 0f) musicOld.Stop();
            }
        }

        void PlayJingle()
        {
            var clip = Resources.Load<AudioClip>("Music/victoire");
            if (clip != null) sfx.PlayOneShot(clip, MusicBase * Settings.music);
        }

        /// Cherche un bruitage dans Assets/Resources/Sfx/<id>. Null s'il n'existe pas (ou si « id » est vide).
        /// On retient aussi les absents, pour ne pas chercher à chaque coup.
        AudioClip SfxClip(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            AudioClip clip;
            if (!sfxCache.TryGetValue(id, out clip))
            {
                clip = Resources.Load<AudioClip>("Sfx/" + id);
                sfxCache[id] = clip;
            }
            return clip;
        }

        /// Bruitage simple (interface, quête, niveau, boss) : joue Sfx/<id> s'il existe, ne fait rien sinon.
        /// Identifiants génériques : coup, critique, esquive, mort_monstre, soin, niveau, quete, ui, pietinement,
        /// charge, boss_phase. Sons par classe et par compétence : voir specs/sons-classes.md.
        public void Sfx(string id) { Sfx(id, null); }

        /// Même bruitage, joué à « k » fois le volume des effets (0 à 1).
        public void SfxVol(string id, float k)
        {
            if (Settings.sfx <= 0.001f || sfx == null) return;
            var clip = SfxClip(id);
            if (clip != null) sfx.PlayOneShot(clip, Settings.sfx * Mathf.Clamp01(k));
        }

        /// Même chose avec un son de repli : si Sfx/<id> n'existe pas encore, on joue Sfx/<fallback>.
        public void Sfx(string id, string fallback)
        {
            if (Settings.sfx <= 0.001f || sfx == null) return;
            var clip = SfxClip(id);
            if (clip == null) clip = SfxClip(fallback);
            if (clip != null) sfx.PlayOneShot(clip, Settings.sfx);
        }

        /// Bruitage avec repli, mais jamais deux fois dans le même instant (plusieurs tas d'or ramassés ensemble,
        /// plusieurs objets rares qui tombent d'un boss).
        public void SfxOnce(string id, string fallback)
        {
            string key = string.IsNullOrEmpty(id) ? "" : id;
            float now = Time.unscaledTime, last;
            if (sfxLast.TryGetValue(key, out last) && now - last < SfxRepeatGap) return;
            sfxLast[key] = now;
            Sfx(id, fallback);
        }

        /// Son de combat (attaque, impact, compétence) : comme Sfx avec repli, plus une légère variation de hauteur
        /// pour que deux coups de suite ne sonnent pas pareil. « src » = celui qui agit : un compagnon que l'on
        /// ne contrôle pas joue moins fort. Un même son ne repart pas deux fois dans le même instant
        /// (tourbillon sur cinq monstres = un seul impact, pas cinq empilés).
        public void CombatSfx(string id, string fallback, Actor src, float volume = 1f)
        {
            if (Settings.sfx <= 0.001f || combatSrc[0] == null) return;
            string played = id;
            var clip = SfxClip(id);
            if (clip == null)
            {
                played = fallback;
                clip = SfxClip(fallback);
            }
            if (clip == null) return;

            float now = Time.unscaledTime, last;
            if (sfxLast.TryGetValue(played, out last) && now - last < SfxRepeatGap) return;
            sfxLast[played] = now;

            float vol = Settings.sfx * Mathf.Clamp01(volume);
            if (src != null && src.team == Team.Party && src != Leader) vol *= CompanionSfx;
            // La hauteur se règle par piste : en changer sur une piste modifie aussi le son qu'elle joue encore.
            // Avec six pistes à tour de rôle, ce son-là est presque toujours terminé.
            var a = combatSrc[combatNext];
            combatNext = (combatNext + 1) % combatSrc.Length;
            a.pitch = Random.Range(PitchMin, PitchMax);
            a.PlayOneShot(clip, vol);
        }

        void UpdateMusic()
        {
            bossActive = null;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m.mob.boss && !m.dead && m.target != null) bossActive = m;
            }
            if (inInn && !hud.InDialogue) inInn = false;      // le choix de l'auberge est refermé

            // Chaque zone a son morceau (MapDef.music, par défaut l'id de la carte) et parfois une boucle d'ambiance.
            MapDef zone;
            Database.Maps.TryGetValue(mapId, out zone);
            // Chapitre 1 : un boss peut avoir sa musique (le Veilleur sans visage : « boss_final », repli « boss »).
            if (bossActive != null) PlayMusic(bossActive.mob.music.Length > 0 ? bossActive.mob.music : "boss", bossActive.mob.musicAlt.Length > 0 ? bossActive.mob.musicAlt : "boss");
            else if (hud.IntroPlaying || hud.CardShowing) PlayMusic("mystere");
            else if (inInn) PlayMusic("auberge");
            else if (zone != null) PlayMusic(zone.music.Length > 0 ? zone.music : mapId, zone.musicAlt);
            else PlayMusic(mapId);
            SetAmbience(zone != null ? zone.ambience : "");
        }

        /// Boucle d'ambiance de la zone (Assets/Resources/Sfx/<id>), jouée bas sous la musique. "" : silence.
        void SetAmbience(string id)
        {
            if (id == null) id = "";
            if (id != curAmbience)
            {
                curAmbience = id;
                var clip = id.Length > 0 ? Resources.Load<AudioClip>("Sfx/" + id) : null;
                ambience.Stop();
                ambience.clip = clip;
                if (clip != null) ambience.Play();
            }
            ambience.volume = Settings.sfx * Database.AmbienceVolume;
        }
    }
}

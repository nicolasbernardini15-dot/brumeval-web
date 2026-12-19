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
    }

    /// Réglages du joueur, enregistrés à part de la sauvegarde (ils survivent à une nouvelle partie).
    public static class Settings
    {
        public static float music = 0.8f, sfx = 0.8f;      // volumes de 0 à 1
        public static bool joyFixed;                       // manette fixe (sinon flottante)
        public static bool shake = true;                   // secousses d'écran

        const string Prefix = "brumeval_opt_";

        public static void Load()
        {
            music = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "musique", 0.8f));
            sfx = Mathf.Clamp01(PlayerPrefs.GetFloat(Prefix + "effets", 0.8f));
            joyFixed = PlayerPrefs.GetInt(Prefix + "manette_fixe", 0) == 1;
            shake = PlayerPrefs.GetInt(Prefix + "secousses", 1) == 1;
        }

        public static void Save()
        {
            PlayerPrefs.SetFloat(Prefix + "musique", music);
            PlayerPrefs.SetFloat(Prefix + "effets", sfx);
            PlayerPrefs.SetInt(Prefix + "manette_fixe", joyFixed ? 1 : 0);
            PlayerPrefs.SetInt(Prefix + "secousses", shake ? 1 : 0);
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
    public class Game : MonoBehaviour
    {
        public static Game I;

        public readonly List<Actor> party = new List<Actor>();
        public readonly List<Actor> mobs = new List<Actor>();
        public readonly List<Npc> npcs = new List<Npc>();
        public readonly Dictionary<string, int> inv = new Dictionary<string, int>();
        public readonly Dictionary<string, int> qState = new Dictionary<string, int>();   // 0 = non prise, 1 = en cours, 2 = terminée
        public readonly Dictionary<string, int> qProg = new Dictionary<string, int>();
        public readonly HashSet<string> bosses = new HashSet<string>();
        readonly Dictionary<string, int> talkIdx = new Dictionary<string, int>();

        public Hud hud;
        public bool started;
        public bool busy;                   // fondu en cours (changement de carte, chargement, défaite) : le jeu attend
        public float freezeUntil;
        float shake;
        public string mapId = "brumeval";
        public int gold;
        public int leaderIdx;

        // Statistiques de la partie (sauvegardées, affichées à la fin du chapitre)
        public float playTime;
        public int kills;

        // Boss en plein combat (null sinon) : barre de boss, musique, pas de retour des monstres ordinaires.
        public Actor bossActive;

        // Prochain objectif de la quête principale (flèche au bord de l'écran, point sur la mini-carte).
        public bool objValid;
        public Vector2 objPos;
        public string lastQuestId = "";     // dernière quête acceptée (suivi de quête)

        Camera cam;
        Transform vignette;
        AudioSource musicCur, musicOld, sfx;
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
        const int FileVersion = 3;          // version du fichier de sauvegarde (SaveData.fileVer)

        // --- Portail de ville. Ouvert, il relie le village à l'endroit où le parchemin a été lu, dans les deux
        // sens, jusqu'à ce qu'on le reprenne depuis le village.
        public bool portalOpen;
        public string portalMap = "";       // carte où il a été ouvert
        public Vector2 portalBack;          // où le groupe reparaît en revenant du village
        public Vector2 portalGate;          // où le portail se dresse sur cette carte
        public TownPortal portal;           // portail de la carte en cours (ouvert, ou arche éteinte du village), null sinon
        bool portalCasting;
        float portalCastT, portalCastStart;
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
        const float RareLootToast = 3.5f;

        const int MercenaryPrice = 60;
        static readonly string[] MercNames = { "Brenn", "Sora", "Talis", "Mirko", "Ivy", "Corwin" };

        // --- Réglages
        const float MusicBase = 0.6f;       // volume de la musique quand le réglage est à 100 %
        const float MusicFade = 1f;         // fondu enchaîné entre deux morceaux
        const float TalkRange = 1.7f;
        const float HitStop = 0.045f, HitStopCrit = 0.09f;
        const float CamOverLeft = 1.5f, CamOverRight = 3f, CamOverBottom = 2f;   // dépassement de la caméra, en cases
        const float WipeDelay = 1.4f;       // temps laissé au message de défaite avant le fondu
        const int CombatVoices = 3;         // pistes des sons de combat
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
        const string SaveKey = "brumeval_save_v1";
        public bool HasSave { get { return PlayerPrefs.HasKey(SaveKey); } }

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
            gold = 30;
            inv.Clear();
            inv["potion_soin"] = 3;
            inv[Database.PortalScroll] = Database.StartScrolls;
            portalOpen = false;
            portalMap = "";
            portalCasting = false;
            qState.Clear();
            qProg.Clear();
            bosses.Clear();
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
            else hud.Toast("Sauvegarde illisible");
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
            objValid = false;
            World.Unload();
            ClearParty();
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
            if (!started) { PlayMusic("titre"); return; }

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
            }
            if (modal || wasModal) return;

            var L = Leader;
            if (L == null) return;
            if (L.dead) { SwitchToNextAlive(); L = Leader; }

            if (InputBridge.Down(GKey.Switch)) CycleLeader();
            // Clavier : Espace attaque (voir Actor.LeaderThink), Maj mobilité, 1 et 2 compétences, 3 ultime.
            Vector2 aim = hud.joyAim + InputBridge.KeyboardMove();
            if (InputBridge.Down(GKey.Skill1)) L.UseSlot(Database.SlotSkill1, aim);
            if (InputBridge.Down(GKey.Skill2)) L.UseSlot(Database.SlotSkill2, aim);
            if (InputBridge.Down(GKey.Skill3)) L.UseSlot(Database.SlotUlt, aim);
            if (InputBridge.Down(GKey.Potion)) UsePotion();
            if (InputBridge.Down(GKey.Dodge)) DoMobility();
            // Près d'un PNJ, la touche d'attaque sert aussi à parler (comme le gros bouton) ; E parle toujours.
            if (InputBridge.Down(GKey.Interact) || (hud.TalkMode && InputBridge.Down(GKey.Attack))) TryTalk();
            if (InputBridge.Down(GKey.Menu)) hud.OpenMenu();
            if (InputBridge.Down(GKey.Bag)) hud.OpenMenu(Hud.TabBag);
            if (InputBridge.Down(GKey.Character)) hud.OpenMenu(Hud.TabChar);
            if (InputBridge.Down(GKey.SkillMenu)) hud.OpenMenu(Hud.TabSkills);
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
            busy = false;
            yield return hud.Fade(0f);
        }

        // ------------------------------------------------------------------ portail de ville

        /// Vrai pendant l'incantation du parchemin de portail.
        public bool PortalCasting { get { return portalCasting; } }

        /// Avancement de l'incantation, de 0 à 1.
        public float PortalCast01 { get { return portalCasting ? Mathf.Clamp01(portalCastT / Database.PortalCastTime) : 0f; } }

        /// Bouton « Portail » (ou touche T, ou parchemin utilisé depuis le sac) : commence l'incantation.
        public void TryPortal()
        {
            var L = Leader;
            if (!started || busy || wiping || L == null || L.dead || portalCasting) return;
            if (mapId == Database.TownMap)
            {
                hud.Toast(portalOpen ? "Le portail de retour t'attend près de l'arche" : "Tu es déjà au village");
                return;
            }
            if (bossActive != null) { hud.Toast(Database.PortalRefused); return; }
            if (Count(Database.PortalScroll) <= 0) { hud.Toast("Plus de parchemin de portail"); return; }
            portalCasting = true;
            portalCastT = 0f;
            portalCastStart = Time.time;
            portalCastPos = L.Pos;
            portalCaster = L;
            Sfx("ui");
            Fx.Ring(L.Pos, 0.9f, new Color(0.6f, 0.5f, 1f, 0.6f), 0.4f);
        }

        /// Incantation en cours (elle s'arrête si le héros bouge, change, tombe ou prend un coup), puis entrée
        /// dans le portail quand le héros contrôlé marche dedans.
        void TickPortal(Actor L)
        {
            if (portalCasting)
            {
                bool moved = (L.Pos - portalCastPos).sqrMagnitude > Database.PortalCastMove * Database.PortalCastMove;
                if (L != portalCaster || L.dead || moved || L.lastHurtAt > portalCastStart)
                {
                    portalCasting = false;
                    hud.Toast("Incantation interrompue");
                }
                else if (bossActive != null)
                {
                    portalCasting = false;
                    hud.Toast(Database.PortalRefused);
                }
                else
                {
                    portalCastT += Time.deltaTime;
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
        void OpenPortal(Actor L)
        {
            portalCasting = false;
            if (!RemoveItem(Database.PortalScroll, 1)) return;
            if (portal != null) Destroy(portal.gameObject);     // un seul portail à la fois : l'ancien se referme
            portalOpen = true;
            portalMap = mapId;
            portalBack = L.Pos;
            portalGate = FreeSpot(L.Pos, GateSpots, L.Pos, 0f, L.Pos);
            portal = TownPortal.Create(portalGate, true, Database.Maps[Database.TownMap].name);
            if (portal != null && World.Root != null) portal.transform.SetParent(World.Root, true);
            Sfx(Database.SfxPortal, "quete");
            Fx.Ring(portalGate, 1.4f, new Color(0.6f, 0.5f, 1f, 0.7f), 0.5f);
            hud.Toast("Le portail est ouvert : entre dedans pour rentrer à Brumeval");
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
            if (bossActive != null)
            {
                // Pas de fuite par un portail déjà ouvert pendant un combat de boss.
                portal.armed = false;
                hud.Toast(Database.PortalRefused);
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
            Sfx(Database.SfxPortal, "quete");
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
                    if (World.Walkable(back, 0.28f)) PlaceParty(back);
                }
                else World.Load(Database.TownMap, '@');      // carte inconnue (sauvegarde abîmée) : on reste au village
                hud.Toast(World.map.name);
            }
            UpdateObjective();
            busy = false;
            yield return hud.Fade(0f);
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
            L.UseSlot(Database.SlotMove, hud.joyAim + InputBridge.KeyboardMove());
        }

        /// Vrai si un ennemi debout se trouve à moins de « dist » cases du héros contrôlé.
        public bool FoeNear(float dist)
        {
            var L = Leader;
            return L != null && Nearest(L, dist) != null;
        }

        public void Shake(float amount)
        {
            if (!Settings.shake) return;
            shake = Mathf.Max(shake, amount);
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
                shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime * 0.9f);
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
        /// esquivé ou n'a pas eu lieu. « hitSfx » : bruitage de l'impact (par défaut le coup générique) ; un
        /// critique a toujours son propre son. « quiet » : dégâts sur la durée (brûlure, sol brûlant) : pas de
        /// critique, pas de défense, ni son, ni arrêt sur image, ni recul.
        public float Damage(Actor src, Actor tgt, float mult, string hitSfx = Database.SfxHit, bool quiet = false)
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
            float d = Mathf.Max(1f, a * Random.Range(0.9f, 1.1f) - (quiet ? 0f : tgt.def * 0.6f));
            if (!tgt.TakeDamage(d, src, crit)) return 0f;       // esquivé : aucun effet d'impact

            if (src.cls != null && !src.dead)
            {
                src.OnDealt(crit, rage > 0f);                   // passifs : XP, PM rendus par un critique
                // Colosse : chaque coup rend un peu de vie.
                if (colossus && !quiet) src.Heal(src.maxHp * Database.ColosseLeech, false);
            }
            if (quiet) return d;

            CombatSfx(crit ? Database.SfxCrit : hitSfx, Database.SfxHit, src);

            // Sensation d'impact : arrêt sur image et secousse pour les coups du héros contrôlé, recul des monstres.
            if (src.team == Team.Party)
            {
                if (src == Leader)
                {
                    freezeUntil = Time.time + (crit ? HitStopCrit : HitStop);
                    if (crit || mult >= 1.5f) Shake(crit ? 0.16f : 0.09f);
                }
                if (!tgt.dead && tgt.mob != null && !tgt.mob.boss)
                    tgt.knock = (tgt.Pos - src.Pos).normalized * (crit ? 7f : 4f);
            }
            else if (tgt == Leader) Shake(0.1f);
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
            while (p.xp >= XpNeed(p.level))
            {
                p.xp -= XpNeed(p.level);
                p.level++;
                p.Recompute(false);
                p.hp = p.maxHp;
                p.mp = p.maxMp;
                Fx.Text(p.Pos, "Niveau " + p.level + " !", new Color(1f, 0.9f, 0.4f), 0.45f);
            }
            if (p.level == before) return;
            Fx.Ring(p.Pos, 1.4f, new Color(1f, 0.9f, 0.4f, 0.5f), 0.5f);
            Sfx(Database.SfxLevel);
            // Plus de point à répartir : un niveau peut débloquer des compétences (annoncées dans le même message).
            if (!CheckUnlocks(p, before)) hud.Toast(p.displayName + " passe niveau " + p.level);
        }

        /// Compétences débloquées entre le niveau « fromLevel » (exclu) et le niveau actuel du héros : elles vont
        /// d'elles-mêmes dans un emplacement libre, le Menu clignote, et un message l'annonce.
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
                    if (displaced != null && p == Leader) hud.Toast(displaced.name + " reste dans tes compétences (Menu)");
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
            Fx.Text(a.Pos + Vector2.up * 0.4f, s.name + " niv " + lv, new Color(1f, 0.9f, 0.5f), 0.3f);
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
            kills++;
            CombatSfx(Database.SfxKill, null, null);
            int g = Random.Range(md.goldMin, md.goldMax + 1);
            gold += g;
            if (g > 0)
            {
                Fx.Text(m.Pos + Vector2.up * 0.3f, "+" + g + " or", new Color(1f, 0.85f, 0.3f), 0.3f);
                Fx.Coins(m.Pos, Mathf.Clamp(2 + g / 2, 3, md.boss ? 14 : 7));
            }
            // Chaque ennemi tué par le groupe avance la recharge des ultimes d'une seconde.
            foreach (var p in party) p.UltKill(Database.UltKillCdr);
            foreach (var p in party) GainXp(p, md.xp);

            foreach (var q in Database.Quests)
            {
                if (St(q.id) != 1 || q.type != QuestType.Kill || q.target != md.id) continue;
                int v = Mathf.Min(q.count, Prog(q.id) + 1);
                qProg[q.id] = v;
                hud.Toast(q.title + " : " + v + "/" + q.count);
            }

            if (md.id == "champignon" && St("q_remedes") == 1 && Count("chapeau") < 4 && Random.value < 0.65f)
            {
                AddItem("chapeau", 1);
                hud.Toast("Chapeau de champignon : " + Count("chapeau") + "/4");
            }
            // Butin : chaque ligne de Database.Loot est tirée à part.
            var loot = Database.Loot;
            for (int i = 0; i < loot.Length; i++)
            {
                bool match = loot[i].mob.Length == 0 ? !md.boss : loot[i].mob == md.id;
                if (!match || Random.value >= loot[i].chance) continue;
                var it = Database.Item(loot[i].item);
                if (it == null) continue;
                AddItem(it.id, 1);
                if (it.rarity >= 2) hud.ToastGold("Butin rare : " + it.name + " !", RareLootToast);
                else hud.Toast("Butin : " + it.name);
            }
            if (md.boss)
            {
                bosses.Add(md.id);
                PlayJingle();
                Shake(0.25f);
                hud.Toast("Victoire : " + md.name + " est vaincu !");
            }
            RefreshMarkers();
            UpdateObjective();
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
            World.Load("brumeval", '@');
            UpdateObjective();
            hud.EnterPlay();
            hud.Say("Corentin, aubergiste", new[] { "On vous a ramenés de la lisière, à moitié gelés. La brume vous a pris un peu d'or au passage." }, null);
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
        }

        public bool RemoveItem(string id, int n)
        {
            int c = Count(id);
            if (c < n) return false;
            if (c == n) inv.Remove(id);
            else inv[id] = c - n;
            return true;
        }

        public void UsePotion()
        {
            if (Count("potion_soin") <= 0) { hud.Toast("Plus de potions de soin"); return; }
            var t = MostWounded();
            if (t == null) return;
            UseItemOn("potion_soin", t);
        }

        public void UseManaPotion()
        {
            if (Count("potion_mana") <= 0) { hud.Toast("Plus de potions de mana"); return; }
            Actor best = null;
            float br = 1.01f;
            foreach (var p in party)
            {
                if (p.dead || p.maxMp <= 0) continue;
                float r = p.mp / p.maxMp;
                if (r < br) { br = r; best = p; }
            }
            if (best != null) UseItemOn("potion_mana", best);
        }

        public bool UseItemOn(string id, Actor hero)
        {
            var d = Database.Item(id);
            if (d == null || hero == null || Count(id) <= 0) return false;
            if (d.kind == ItemKind.Potion)
            {
                if (hero.dead) { hud.Toast(hero.displayName + " est K.O."); return false; }
                RemoveItem(id, 1);
                if (d.healHp > 0) { hero.hp = Mathf.Min(hero.maxHp, hero.hp + d.healHp); Fx.Text(hero.Pos, "+" + d.healHp, new Color(0.5f, 1f, 0.6f)); }
                if (d.healMp > 0) { hero.mp = Mathf.Min(hero.maxMp, hero.mp + d.healMp); Fx.Text(hero.Pos, "+" + d.healMp + " PM", new Color(0.5f, 0.7f, 1f)); }
                Sfx("soin");
                return true;
            }
            int slot = Database.EquipSlot(d.kind);
            if (slot >= 0)
            {
                // L'objet prend sa place sur le héros ; celui qu'il remplace retourne dans le sac.
                RemoveItem(id, 1);
                if (!string.IsNullOrEmpty(hero.gear[slot])) AddItem(hero.gear[slot], 1);
                hero.gear[slot] = id;
                hero.Recompute(false);
                hud.Toast(hero.displayName + " équipe " + d.name);
                return true;
            }
            return false;
        }

        /// Retire l'objet de l'emplacement « slot » (Database.Eq…) et le remet dans le sac.
        public void Unequip(Actor hero, int slot)
        {
            if (hero == null || slot < 0 || slot >= hero.gear.Length) return;
            string id = hero.gear[slot];
            if (string.IsNullOrEmpty(id)) return;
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
            if (gold < d.price) { hud.Toast("Pas assez d'or"); return; }
            gold -= d.price;
            AddItem(id, 1);
            hud.Toast("Acheté : " + d.name);
        }

        public static int SellPrice(ItemDef d)
        {
            return d.price > 0 ? Mathf.Max(1, d.price / 2) : 20;
        }

        public void Sell(string id)
        {
            var d = Database.Item(id);
            if (d == null || d.kind == ItemKind.Quest || d.kind == ItemKind.Key) return;
            if (!RemoveItem(id, 1)) return;
            gold += SellPrice(d);
            hud.Toast("Vendu : " + d.name);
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
            return St(q.id) == 0 && (string.IsNullOrEmpty(q.prereq) || St(q.prereq) == 2);
        }

        public bool Complete(QuestDef q)
        {
            switch (q.type)
            {
                case QuestType.Talk: return true;
                // Un boss déjà vaincu avant de prendre la quête compte quand même (il ne réapparaît pas).
                case QuestType.Kill: return Prog(q.id) >= q.count || (q.count == 1 && bosses.Contains(q.target));
                default: return Count(q.target) >= q.count;
            }
        }

        public string Progress(QuestDef q)
        {
            switch (q.type)
            {
                case QuestType.Talk: return "";
                case QuestType.Kill: return " (" + Mathf.Min(q.count, Complete(q) ? q.count : Prog(q.id)) + "/" + q.count + ")";
                default: return " (" + Mathf.Min(Count(q.target), q.count) + "/" + q.count + ")";
            }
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

            foreach (var q in Database.Quests)
            {
                if (St(q.id) == 1 && q.turnIn == id && Complete(q))
                {
                    var qq = q;
                    hud.Say(who, q.done, () => FinishQuest(qq));
                    return;
                }
            }
            foreach (var q in Database.Quests)
            {
                if (St(q.id) == 1 && q.giver == id && q.progress != null)
                {
                    hud.Say(who, q.progress, null);
                    return;
                }
            }
            foreach (var q in Database.Quests)
            {
                if (q.giver != id || !Offerable(q)) continue;
                var qq = q;
                hud.Say(who, q.offer, () => hud.Choose(qq.title, new[] { "Accepter", "Refuser" }, k =>
                {
                    if (k != 0) return;
                    qState[qq.id] = 1;
                    qProg[qq.id] = 0;
                    lastQuestId = qq.id;
                    hud.Toast("Nouvelle quête : " + qq.title);
                    Sfx("quete");
                    RefreshMarkers();
                    UpdateObjective();
                }));
                return;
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
            qState[q.id] = 2;
            gold += q.gold;
            foreach (var p in party) GainXp(p, q.xp);
            string msg = "Quête terminée : " + q.title + " (+" + q.xp + " XP, +" + q.gold + " or)";
            if (!string.IsNullOrEmpty(q.rewardItem))
            {
                AddItem(q.rewardItem, Mathf.Max(1, q.rewardCount));
                msg += " — Reçu : " + Database.Item(q.rewardItem).name;
            }
            hud.Toast(msg);
            Sfx("quete");
            RefreshMarkers();
            UpdateObjective();
            // Fin du chapitre : on sauvegarde d'abord, puis l'écran de fin.
            if (q.id == Database.ChapterEndQuest) { Save(); hud.ShowChapterEnd(); }
        }

        void RoleAction(Npc n)
        {
            switch (n.def.role)
            {
                case "inn":
                    inInn = true;           // musique de l'auberge tant que le choix est ouvert
                    var opts = new List<string> { "Se reposer et sauvegarder" };
                    bool canHire = party.Count < 3;
                    if (canHire) opts.Add("Recruter un mercenaire (" + MercenaryPrice + " or)");
                    opts.Add("Partir");
                    hud.Choose("Auberge de Brumeval", opts.ToArray(), k =>
                    {
                        if (k == 0) Rest();
                        else if (canHire && k == 1) OfferMercenaries();
                    });
                    break;
                case "shop":
                    hud.OpenShop();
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

        public void RefreshMarkers()
        {
            foreach (var n in npcs)
            {
                string id = n.def.id;
                bool turn = false, offer = false, gray = false;
                foreach (var q in Database.Quests)
                {
                    int s = St(q.id);
                    if (s == 1 && q.turnIn == id) { if (Complete(q)) turn = true; else gray = true; }
                    if (q.giver == id && Offerable(q)) offer = true;
                }
                if (turn) n.SetMarker("?", new Color(1f, 0.85f, 0.2f));
                else if (offer) n.SetMarker("!", new Color(1f, 0.85f, 0.2f));
                else if (gray) n.SetMarker("?", new Color(0.6f, 0.6f, 0.65f));
                else n.SetMarker("", Color.clear);
            }
        }

        // ------------------------------------------------------------------ objectif et astuces

        /// Cherche où se trouve le prochain objectif de la quête principale : PNJ à qui parler,
        /// monstre à vaincre, ou sortie qui mène à la bonne carte.
        void UpdateObjective()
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
            else if (q.type == QuestType.Kill) PointMob(q.target);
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
            // Le plus proche encore debout ; à défaut, l'endroit où le prochain va réapparaître.
            Vector2 from = Leader.Pos;
            Actor best = null;
            float bd = float.MaxValue;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m.mob.id != id) continue;
                float d = ((m.dead ? m.home : m.Pos) - from).sqrMagnitude + (m.dead ? 100000f : 0f);
                if (d < bd) { bd = d; best = m; }
            }
            if (best != null) { objPos = best.dead ? best.home : best.Pos; objValid = true; return; }
            foreach (var kv in Database.Maps)
                if (kv.Value.mobs.ContainsValue(id)) { PointExit(kv.Key); return; }
        }

        void PointExit(string toMap)
        {
            Vector2 p;
            if (toMap != mapId && World.ExitTo(toMap, out p)) { objPos = p; objValid = true; }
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

        public void Save()
        {
            var s = new SaveData
            {
                gold = gold, playTime = playTime, kills = kills, fileVer = FileVersion,
                portalOpen = portalOpen, portalMap = portalMap ?? "",
                portalBackX = portalBack.x, portalBackY = portalBack.y, portalGateX = portalGate.x, portalGateY = portalGate.y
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
            foreach (var kv in qState) { s.qIds.Add(kv.Key); s.qStates.Add(kv.Value); s.qProg.Add(Prog(kv.Key)); }
            s.bosses.AddRange(bosses);
            PlayerPrefs.SetString(SaveKey, JsonUtility.ToJson(s));
            PlayerPrefs.Save();
        }

        public bool LoadGame()
        {
            SaveData s;
            try { s = JsonUtility.FromJson<SaveData>(PlayerPrefs.GetString(SaveKey, "")); }
            catch (System.Exception e) { Debug.LogWarning("Chargement impossible : " + e.Message); return false; }
            if (s == null || s.heroes == null || s.heroes.Count == 0) return false;

            session++;
            ClearParty();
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
                for (int i = 0; i < s.invIds.Count && i < s.invCounts.Count; i++) inv[s.invIds[i]] = s.invCounts[i];
            for (int i = 0; i < strays.Count; i++) AddItem(strays[i], 1);
            strays.Clear();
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
            bool oldFile = s.fileVer < FileVersion;
            if (oldFile) AddItem(Database.PortalScroll, Database.StartScrolls);

            started = true;
            World.Load("brumeval", '@');
            UpdateObjective();
            if (converted) hud.Toast("Nouveau : tes compétences montent à l'usage. Regarde Menu > Compétences");
            if (oldFile) hud.Toast("Nouveau : " + Database.StartScrolls + " parchemins de portail dans ton sac");
            return true;
        }

        /// Équipement d'une sauvegarde. Bêta 0.8 : 6 emplacements. Avant : une arme et une armure, qui vont
        /// dans les emplacements Arme et Torse. Un objet inconnu, ou rangé dans le mauvais emplacement, est
        /// rendu au sac plutôt que perdu (le sac est relu juste après, d'où la liste « strays »).
        void ReadGear(Actor a, HeroSave h)
        {
            for (int slot = 0; slot < a.gear.Length; slot++) a.gear[slot] = "";
            if (h.gear != null && h.gear.Length == Database.EquipSlots)
            {
                for (int slot = 0; slot < a.gear.Length; slot++) PutGear(a, slot, h.gear[slot]);
                return;
            }
            PutGear(a, Database.EqArme, h.weapon);
            PutGear(a, Database.EqTorse, h.armor);
        }

        void PutGear(Actor a, int slot, string id)
        {
            var d = Database.Item(id);
            if (d == null) return;                  // vide, ou objet retiré du jeu depuis
            int fits = Database.EquipSlot(d.kind);
            if (fits == slot) a.gear[slot] = id;
            else if (fits >= 0 && string.IsNullOrEmpty(a.gear[fits])) a.gear[fits] = id;    // rangé au bon endroit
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
            // Une compétence débloquée absente de la liste « vue » fait clignoter le Menu (par exemple une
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
        public void PlayMusic(string id)
        {
            if (id == curMusic) return;
            curMusic = id;
            var clip = Resources.Load<AudioClip>("Music/" + id);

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

        /// Son de combat (attaque, impact, compétence) : comme Sfx avec repli, plus une légère variation de hauteur
        /// pour que deux coups de suite ne sonnent pas pareil. « src » = celui qui agit : un compagnon que l'on
        /// ne contrôle pas joue moins fort. Un même son ne repart pas deux fois dans le même instant
        /// (tourbillon sur cinq monstres = un seul impact, pas cinq empilés).
        public void CombatSfx(string id, string fallback, Actor src)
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

            float vol = Settings.sfx;
            if (src != null && src.team == Team.Party && src != Leader) vol *= CompanionSfx;
            // La hauteur se règle par piste : en changer sur une piste modifie aussi le son qu'elle joue encore.
            // Avec trois pistes à tour de rôle, ce son-là est presque toujours terminé.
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

            if (bossActive != null) PlayMusic("boss");
            else if (hud.IntroPlaying || hud.CardShowing) PlayMusic("mystere");
            else if (inInn) PlayMusic("auberge");
            else PlayMusic(mapId == "brumeval" ? "village" : mapId);
        }
    }
}

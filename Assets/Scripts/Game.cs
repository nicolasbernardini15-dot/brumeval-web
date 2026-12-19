using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    [System.Serializable]
    public class HeroSave
    {
        public string cls, name, weapon, armor;
        public int level, xp, sp;
        public int[] skillLv, ai;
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
            qState.Clear();
            qProg.Clear();
            bosses.Clear();
            talkIdx.Clear();
            playTime = 0f;
            kills = 0;
            lastQuestId = "";
            inInn = false;
            wiping = false;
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
            }
            if (modal || wasModal) return;

            var L = Leader;
            if (L == null) return;
            if (L.dead) { SwitchToNextAlive(); L = Leader; }

            if (InputBridge.Down(GKey.Switch)) CycleLeader();
            if (InputBridge.Down(GKey.Skill1)) L.UseSkill(0);
            if (InputBridge.Down(GKey.Skill2)) L.UseSkill(1);
            if (InputBridge.Down(GKey.Skill3)) L.UseSkill(2);
            if (InputBridge.Down(GKey.Potion)) UsePotion();
            if (InputBridge.Down(GKey.Dodge)) DoDodge();
            if (InputBridge.Down(GKey.Interact)) TryTalk();
            if (InputBridge.Down(GKey.Menu)) hud.OpenMenu();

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
            yield return hud.Fade(1f);
            World.Load(map, spawn);
            UpdateObjective();
            hud.Toast(World.map.name);
            busy = false;
            yield return hud.Fade(0f);
        }

        /// Bouton d'esquive du héros contrôlé, dans la direction de la manette (ou droit devant).
        /// Une classe qui a une compétence de mobilité (le Bond du Barbare) la lance à la place de l'esquive.
        public void DoDodge()
        {
            var L = Leader;
            if (L == null) return;
            Vector2 dir = hud.joy + InputBridge.KeyboardMove();
            if (L.cls != null && L.cls.mobility != null) L.Leap(dir);
            else L.Dodge(dir);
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

        /// « hitSfx » : bruitage de l'impact (par défaut le coup générique). Un critique a toujours son propre son.
        public void Damage(Actor src, Actor tgt, float mult, string hitSfx = Database.SfxHit)
        {
            if (src == null || tgt == null || tgt.dead) return;
            float a = src.atk * mult;
            if (Time.time < src.atkBuffUntil) a *= 1.25f;
            if (src.cls != null)
            {
                int r = src.SkillLevel("rage");
                if (r > 0 && src.hp < src.maxHp * 0.5f) a *= 1.1f + 0.05f * r;
            }
            float cc = src.crit + (Time.time < src.critBuffUntil ? 0.2f : 0f);
            bool crit = src.nextCrit || Random.value < cc;
            src.nextCrit = false;
            if (crit) a *= 1.8f;
            if (Time.time < tgt.vulnUntil) a *= 1.3f;
            float d = Mathf.Max(1f, a * Random.Range(0.9f, 1.1f) - tgt.def * 0.6f);
            if (!tgt.TakeDamage(d, src, crit)) return;          // esquivé : aucun effet d'impact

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
        }

        public static int XpNeed(int level)
        {
            return Mathf.RoundToInt(25f * Mathf.Pow(level, 1.6f));
        }

        void GainXp(Actor p, int amount)
        {
            if (p.dead) return;
            p.xp += amount;
            bool leveled = false;
            while (p.xp >= XpNeed(p.level))
            {
                p.xp -= XpNeed(p.level);
                p.level++;
                p.skillPoints++;
                p.Recompute(false);
                p.hp = p.maxHp;
                p.mp = p.maxMp;
                leveled = true;
                Fx.Text(p.Pos, "Niveau " + p.level + " !", new Color(1f, 0.9f, 0.4f), 0.45f);
                hud.Toast(p.displayName + " passe niveau " + p.level);
            }
            if (leveled)
            {
                Fx.Ring(p.Pos, 1.4f, new Color(1f, 0.9f, 0.4f, 0.5f), 0.5f);
                Sfx("niveau");
                Tip(Database.TipSkill);
            }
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
            if (Random.value < 0.08f)
            {
                AddItem("potion_soin", 1);
                hud.Toast("Butin : Potion de soin");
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
            if (d.kind == ItemKind.Weapon || d.kind == ItemKind.Armor)
            {
                RemoveItem(id, 1);
                if (d.kind == ItemKind.Weapon)
                {
                    if (!string.IsNullOrEmpty(hero.weaponId)) AddItem(hero.weaponId, 1);
                    hero.weaponId = id;
                }
                else
                {
                    if (!string.IsNullOrEmpty(hero.armorId)) AddItem(hero.armorId, 1);
                    hero.armorId = id;
                }
                hero.Recompute(false);
                hud.Toast(hero.displayName + " équipe " + d.name);
                return true;
            }
            return false;
        }

        public void Unequip(Actor hero, bool weapon)
        {
            string id = weapon ? hero.weaponId : hero.armorId;
            if (string.IsNullOrEmpty(id)) return;
            AddItem(id, 1);
            if (weapon) hero.weaponId = ""; else hero.armorId = "";
            hero.Recompute(false);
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
            var s = new SaveData { gold = gold, playTime = playTime, kills = kills };
            foreach (var p in party)
            {
                s.heroes.Add(new HeroSave
                {
                    cls = p.cls.id, name = p.displayName, weapon = p.weaponId, armor = p.armorId,
                    level = p.level, xp = p.xp, sp = p.skillPoints,
                    skillLv = (int[])p.skillLv.Clone(), ai = (int[])p.aiMode.Clone()
                });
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
            foreach (var h in s.heroes)
            {
                var a = Actor.CreateHero(Database.Class(h.cls), h.name);
                a.level = Mathf.Max(1, h.level);
                a.xp = h.xp;
                a.skillPoints = h.sp;
                if (h.skillLv != null && h.skillLv.Length == a.skillLv.Length) a.skillLv = h.skillLv;
                if (h.ai != null && h.ai.Length == a.aiMode.Length) a.aiMode = h.ai;
                a.weaponId = h.weapon ?? "";
                a.armorId = h.armor ?? "";
                a.Recompute(true);
                party.Add(a);
            }
            gold = s.gold;
            inv.Clear();
            if (s.invIds != null && s.invCounts != null)
                for (int i = 0; i < s.invIds.Count && i < s.invCounts.Count; i++) inv[s.invIds[i]] = s.invCounts[i];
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

            started = true;
            World.Load("brumeval", '@');
            UpdateObjective();
            return true;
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

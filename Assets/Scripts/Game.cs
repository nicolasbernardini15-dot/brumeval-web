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
        public bool modal, started;
        public string mapId = "brumeval";
        public int gold;
        public int leaderIdx;

        Camera cam;
        Transform vignette;
        AudioSource music, sfx;
        string curMusic;
        bool wiping, snapCam;
        float exitLock;

        const int MercenaryPrice = 60;
        static readonly string[] MercNames = { "Brenn", "Sora", "Talis", "Mirko", "Ivy", "Corwin" };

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

            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = 0.6f;
            sfx = gameObject.AddComponent<AudioSource>();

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

        public void NewGame(ClassDef heroClass)
        {
            ClearParty();
            gold = 30;
            inv.Clear();
            inv["potion_soin"] = 3;
            qState.Clear();
            qProg.Clear();
            bosses.Clear();
            talkIdx.Clear();

            AddHero(heroClass, "Ilan", 1);
            var companion = heroClass.id == "pretre" ? Database.Class("templier") : Database.Class("pretre");
            AddHero(companion, companion.id == "pretre" ? "Aela" : "Garen", 1);

            started = true;
            World.Load("brumeval", '@');
            hud.Intro();
        }

        // ------------------------------------------------------------------ boucle

        void Update()
        {
            InputBridge.Poll();
            hud.Tick();
            if (!started) return;
            UpdateMusic();
            if (modal) return;

            var L = Leader;
            if (L == null) return;
            if (L.dead) { SwitchToNextAlive(); L = Leader; }

            if (InputBridge.Down(GKey.Switch)) CycleLeader();
            if (InputBridge.Down(GKey.Skill1)) L.UseSkill(0);
            if (InputBridge.Down(GKey.Skill2)) L.UseSkill(1);
            if (InputBridge.Down(GKey.Skill3)) L.UseSkill(2);
            if (InputBridge.Down(GKey.Potion)) UsePotion();
            if (InputBridge.Down(GKey.Interact)) TryTalk();
            if (InputBridge.Down(GKey.Menu)) hud.OpenMenu();

            ExitDef ex;
            if (!L.dead && Time.time > exitLock && World.map != null && World.map.exits.TryGetValue(World.CellAt(L.Pos), out ex))
            {
                exitLock = Time.time + 1f;
                World.Load(ex.map, ex.spawn);
                hud.Toast(World.map.name);
            }
        }

        void LateUpdate()
        {
            float h = cam.orthographicSize, w = h * cam.aspect;
            vignette.localScale = new Vector3(w * 2.3f, h * 2.3f, 1f);
            var L = Leader;
            if (!started || L == null || World.map == null) return;

            Vector2 t = L.transform.position;
            float minX = w - 0.5f, maxX = World.W - 0.5f - w;
            float minY = h - 0.5f, maxY = World.H - 0.5f - h;
            float x = minX > maxX ? (World.W - 1) * 0.5f : Mathf.Clamp(t.x, minX, maxX);
            float y = minY > maxY ? (World.H - 1) * 0.5f : Mathf.Clamp(t.y, minY, maxY);
            var dest = new Vector3(x, y, -10f);
            cam.transform.position = snapCam ? dest : Vector3.Lerp(cam.transform.position, dest, 1f - Mathf.Exp(-10f * Time.deltaTime));
            snapCam = false;
        }

        public void PlaceParty(Vector2 pos)
        {
            for (int i = 0; i < party.Count; i++)
            {
                Vector2 p = pos;
                if (i == 1) p += new Vector2(-0.7f, -0.6f);
                if (i == 2) p += new Vector2(0.7f, -0.6f);
                if (!World.Walkable(p, 0.28f)) p = pos;
                party[i].transform.position = p;
                party[i].target = null;
            }
            snapCam = true;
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

        public List<Actor> Foes(Actor a)
        {
            var src = a.team == Team.Party ? mobs : party;
            var r = new List<Actor>();
            foreach (var x in src) if (x != null && !x.dead) r.Add(x);
            return r;
        }

        public Actor Nearest(Actor a, float range)
        {
            Actor best = null;
            float bd = range;
            foreach (var f in Foes(a))
            {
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

        // ------------------------------------------------------------------ combat

        public void Damage(Actor src, Actor tgt, float mult)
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
            tgt.TakeDamage(d, src, crit);
        }

        public static int XpNeed(int level)
        {
            return Mathf.RoundToInt(25f * Mathf.Pow(level, 1.6f));
        }

        void GainXp(Actor p, int amount)
        {
            if (p.dead) return;
            p.xp += amount;
            while (p.xp >= XpNeed(p.level))
            {
                p.xp -= XpNeed(p.level);
                p.level++;
                p.skillPoints++;
                p.Recompute(false);
                p.hp = p.maxHp;
                p.mp = p.maxMp;
                Fx.Text(p.Pos, "Niveau " + p.level + " !", new Color(1f, 0.9f, 0.4f), 0.45f);
                hud.Toast(p.displayName + " passe niveau " + p.level);
            }
        }

        public void OnKill(Actor m)
        {
            var md = m.mob;
            int g = Random.Range(md.goldMin, md.goldMax + 1);
            gold += g;
            Fx.Text(m.Pos + Vector2.up * 0.3f, "+" + g + " or", new Color(1f, 0.85f, 0.3f), 0.3f);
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
                hud.Toast("Victoire : " + md.name + " est vaincu !");
            }
            RefreshMarkers();
        }

        public void OnPartyDeath()
        {
            if (wiping) return;
            bool anyAlive = false;
            foreach (var p in party) if (!p.dead) anyAlive = true;
            if (!anyAlive) { StartCoroutine(Wipe()); return; }
            if (Leader.dead) SwitchToNextAlive();
        }

        IEnumerator Wipe()
        {
            wiping = true;
            hud.Toast("Le groupe est tombé...");
            yield return new WaitForSeconds(2.2f);
            gold = gold * 9 / 10;
            foreach (var p in party) p.Revive(0.5f);
            World.Load("brumeval", '@');
            hud.Say("Corentin, aubergiste", new[] { "On vous a ramenés de la lisière, à moitié gelés. La brume vous a pris un peu d'or au passage." }, null);
            wiping = false;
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
                case QuestType.Kill: return " (" + Prog(q.id) + "/" + q.count + ")";
                default: return " (" + Mathf.Min(Count(q.target), q.count) + "/" + q.count + ")";
            }
        }

        public void TryTalk()
        {
            var n = NearestNpc(1.7f);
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
                    hud.Toast("Nouvelle quête : " + qq.title);
                    RefreshMarkers();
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
            RefreshMarkers();
        }

        void RoleAction(Npc n)
        {
            switch (n.def.role)
            {
                case "inn":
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

        // ------------------------------------------------------------------ sauvegarde

        public void Save()
        {
            var s = new SaveData { gold = gold };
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
            for (int i = 0; i < s.invIds.Count && i < s.invCounts.Count; i++) inv[s.invIds[i]] = s.invCounts[i];
            qState.Clear();
            qProg.Clear();
            for (int i = 0; i < s.qIds.Count; i++)
            {
                qState[s.qIds[i]] = i < s.qStates.Count ? s.qStates[i] : 0;
                qProg[s.qIds[i]] = i < s.qProg.Count ? s.qProg[i] : 0;
            }
            bosses.Clear();
            foreach (var b in s.bosses) bosses.Add(b);
            talkIdx.Clear();

            started = true;
            World.Load("brumeval", '@');
            return true;
        }

        // ------------------------------------------------------------------ musique

        /// Les musiques se rangent dans Assets/Resources/Music/ (titre, village, lisiere, boss, mystere, victoire...).
        public void PlayMusic(string id)
        {
            if (id == curMusic) return;
            curMusic = id;
            var clip = Resources.Load<AudioClip>("Music/" + id);
            if (clip == null) { music.Stop(); return; }
            music.clip = clip;
            music.Play();
        }

        void PlayJingle()
        {
            var clip = Resources.Load<AudioClip>("Music/victoire");
            if (clip != null) sfx.PlayOneShot(clip);
        }

        void UpdateMusic()
        {
            bool bossFight = false;
            foreach (var m in mobs) if (m.mob.boss && !m.dead && m.target != null) bossFight = true;
            if (bossFight) PlayMusic("boss");
            else if (hud.IntroPlaying) PlayMusic("mystere");
            else PlayMusic(mapId == "brumeval" ? "village" : mapId);
        }
    }
}

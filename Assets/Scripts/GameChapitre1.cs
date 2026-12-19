using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Chapitre 1, acte III (specs/chapitre1.md, chapitre1-textes.md § 4 et 5, chapitre1-equilibrage.md § 5, 6, 12) :
    /// suite du chef d'orchestre. La nuit bleue (village de nuit, meutes, Passeur qui sort de l'étang, aube et
    /// berceuse), le combat refait du Passeur, le portail de Sibre, les brasiers de la Salle de l'Œil, la scène de
    /// la révélation, la fin du chapitre (phare doré, lumière au nord), la garde des légendaires propres aux boss.
    /// Game.cs n'y fait que des appels d'une ligne.
    public partial class Game
    {
        /// Combat refait du Passeur en cours (lanterne du Passeur) : le village est de nuit, sans meutes. Non sauvegardé.
        public bool nightReplay;
        readonly HashSet<int> skipPacks = new HashSet<int>();           // meutes à ne pas remettre au prochain chargement
        readonly HashSet<int> packSeen = new HashSet<int>(), packAlive = new HashSet<int>();
        readonly Dictionary<string, int> sigMiss = new Dictionary<string, int>();
        static readonly List<Actor> rewardParty = new List<Actor>();
        // Boss qui n'apparaît qu'une fois les meutes vaincues (le Passeur) : sa fiche, sa case, l'heure de sa sortie.
        MonsterDef wakeDef;
        Vector2 wakeAt;
        float wakeTime = -1f;
        float nextLanternMsg;
        const float StirDelay = 2f;             // l'étang bouillonne 2 s avant que la barque remonte
        const float DawnDelay = 2.5f;           // le Passeur a fini de sombrer avant l'aube
        const float RevealDelay = 2.2f;         // le Veilleur a fini de tomber avant la scène
        const float LanternMsgMin = 10f, LanternMsgMax = 16f;   // « Une lanterne s'éteint. » au plus une fois toutes les 10 s

        /// La nuit bleue est en cours : le village est remplacé par sa carte de nuit.
        public bool NightActive { get { return St("q_nuit") == 1 && !flags.Contains(Database.FlagDawn); } }

        void ResetChapter()
        {
            nightReplay = false;
            skipPacks.Clear();
            sigMiss.Clear();
            wakeDef = null;
            wakeTime = -1f;
        }

        // ------------------------------------------------------------------ cartes

        /// Carte réellement chargée (appelé par World.Load) : le village devient le village de nuit pendant la nuit
        /// bleue ou un combat refait, et la nuit arrive toujours à côté d'Orso ; une partie sauvegardée la nuit
        /// pendant un combat refait reprend au village de jour.
        public void ResolveMap(ref string id, ref char spawn)
        {
            if (id == Database.TownMap && (NightActive || nightReplay))
            {
                id = Database.NightMap;
                spawn = '>';
            }
            else if (id == Database.NightMap && !NightActive && !nightReplay)
            {
                id = Database.TownMap;
                spawn = '@';
            }
            else if (id == Database.NightMap) spawn = '>';
        }

        /// Vrai si la meute numéro « k » (à partir de 0) ne doit pas être posée à ce chargement : combat refait du
        /// Passeur (aucune meute), ou meute déjà vaincue avant une défaite dans la Salle de l'Œil.
        public bool PackSkipped(MapDef map, int k)
        {
            if (nightReplay && map.id == Database.NightMap) return true;
            return skipPacks.Contains(k + 1);
        }

        /// Fin d'un chargement de carte : on oublie les meutes à sauter (elles ne valent que pour un chargement).
        public void PacksPlaced() { skipPacks.Clear(); }

        /// Nouvelle carte : le boss retenu sur la carte précédente (le Passeur pas encore sorti) est oublié.
        public void HeldReset()
        {
            wakeDef = null;
            wakeTime = -1f;
        }

        /// Vrai si le boss « md » ne doit pas être posé maintenant. Le Passeur attend que les meutes tombent (on
        /// retient sa case) ; l'Avaleuse ne revient que si l'on arrive par l'escalier de la chapelle.
        public bool BossHeld(MonsterDef md, Vector2 at, char spawn)
        {
            if (md.onlyFrom != '\0' && spawn != md.onlyFrom) return true;
            if (!md.wakeOnClear) return false;
            wakeDef = md;
            wakeAt = at;
            wakeTime = -1f;
            return true;
        }

        /// Après une défaite au feu de la Salle de l'Œil : on note les meutes déjà vaincues, pour ne relever que le boss.
        void NoteClearedPacks()
        {
            skipPacks.Clear();
            packSeen.Clear();
            packAlive.Clear();
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m == null || m.pack <= 0 || m.summoned) continue;
                packSeen.Add(m.pack);
                if (!m.dead) packAlive.Add(m.pack);
            }
            foreach (int k in packSeen) if (!packAlive.Contains(k)) skipPacks.Add(k);
        }

        /// Vrai si tous les monstres de meute de la carte sont vaincus (ou s'il n'y en a aucun).
        bool PacksCleared()
        {
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m != null && m.pack > 0 && !m.summoned && !m.dead) return false;
            }
            return true;
        }

        /// Une carte vient d'être construite. Combat refait : le Passeur sort de l'étang 3 s après l'arrivée.
        void ChapterMapReady()
        {
            if (wakeDef != null && World.map != null && World.map.packs != null && PacksCleared())
                wakeTime = Time.time + (nightReplay ? Database.ReplayWake : StirDelay);
            nextLanternMsg = Time.unscaledTime + LanternMsgMin;
        }

        /// Quatre fois par seconde (Game.Update) : sortie du Passeur, lanternes du village mouchées la nuit.
        void ChapterTick()
        {
            if (wakeDef != null && wakeTime > 0f && Time.time >= wakeTime && !modal) WakeBoss();
            // La nuit : les Éteignoirs mouchent les lanternes de la rue (message seulement, au plus toutes les 10 s).
            if (mapId == Database.NightMap && inCombat && !nightReplay && Time.unscaledTime >= nextLanternMsg)
            {
                nextLanternMsg = Time.unscaledTime + Random.Range(LanternMsgMin, LanternMsgMax);
                for (int i = 0; i < mobs.Count; i++)
                    if (mobs[i] != null && !mobs[i].dead && mobs[i].mob.id == "eteignoir") { hud.Toast("Une lanterne s'éteint."); break; }
            }
        }

        /// Le boss retenu (le Passeur) sort de l'eau, à sa case, et se jette sur le groupe.
        void WakeBoss()
        {
            var md = wakeDef;
            wakeDef = null;
            wakeTime = -1f;
            if (md == null || World.Root == null) return;
            var b = Actor.CreateMob(md, wakeAt);
            b.transform.SetParent(World.Root, true);
            mobs.Add(b);
            Fx.Ring(wakeAt, 2.6f, new Color(0.5f, 0.8f, 1f, 0.7f), 0.8f);
            Fx.Burst(wakeAt, new Color(0.55f, 0.8f, 1f), 12, 3.5f, 0.16f, 0.5f, 6f);
            Shake(0.15f);
            Sfx(md.sfxWake, null);
            // Combat refait : c'est le message du combat refait (Actor.BossWoke) qui parle, pas celui de la 1re fois.
            if (md.wakeMsg.Length > 0 && !(bosses.Contains(md.id) && md.refightMsg.Length > 0)) hud.ToastGold(md.wakeMsg, 4f);
            b.target = Leader;              // son cri d'éveil part à son premier geste (Actor.BossWoke)
            RefreshMarkers();
            UpdateObjective();
        }

        /// Après chaque victoire (Game.OnKill) : meute vaincue (drapeau et message de la nuit), dernière meute (le
        /// Passeur va sortir), Passeur vaincu (l'aube, ou la fin du combat refait), Veilleur vaincu (la révélation).
        void ChapterKill(Actor m, bool firstKill)
        {
            var map = World.map;
            if (map != null && map.packs != null && m.pack > 0 && !m.summoned && m.pack <= map.packs.Length)
            {
                bool packDone = true;
                for (int i = 0; i < mobs.Count; i++)
                {
                    var o = mobs[i];
                    if (o != null && o != m && o.pack == m.pack && !o.summoned && !o.dead) { packDone = false; break; }
                }
                var pd = map.packs[m.pack - 1];
                if (packDone && pd != null && pd.clearFlag.Length > 0 && flags.Add(pd.clearFlag) && pd.clearMsg.Length > 0) hud.ToastGold(pd.clearMsg, 3.5f);
                if (packDone && wakeDef != null && wakeTime < 0f && PacksCleared())
                {
                    wakeTime = Time.time + StirDelay;
                    if (wakeDef.stirMsg.Length > 0) hud.ToastGold(wakeDef.stirMsg, 3f);
                    Fx.Ring(wakeAt, 2f, new Color(0.5f, 0.8f, 1f, 0.6f), StirDelay);
                }
            }
            if (m.mob.id == "passeur")
            {
                if (nightReplay) StartCoroutine(ReplayEnd());
                else if (NightActive) StartCoroutine(Dawn());
            }
            else if (m.mob.resistAt > 0f && !flags.Contains(Database.FlagReveal)) StartCoroutine(Revelation());
        }

        // ------------------------------------------------------------------ la nuit bleue

        /// Une quête vient d'être acceptée : « La nuit bleue » fait tomber la nuit sur le village.
        void QuestAccepted(QuestDef q)
        {
            if (q.id == "q_nuit") StartCoroutine(NightFalls());
        }

        IEnumerator NightFalls()
        {
            while (busy || hud.InDialogue) yield return null;
            busy = true;
            yield return hud.Fade(1f);
            World.Load(Database.TownMap, '>');      // devient le village de nuit (ResolveMap)
            UpdateObjective();
            hud.ToastGold("La nuit tombe d'un coup. Les volets claquent dans toute la rue.", 4.5f);
            Sfx(Database.SfxAlarm, "boss_phase");
            hud.ToastGold("La cloche d'alarme sonne.", 4f);
            Save();
            busy = false;
            yield return hud.Fade(0f);
        }

        /// Le Passeur a sombré : l'aube se lève, Maëlle chante la berceuse (le mot « oun »), puis le village
        /// redevient celui de jour, à côté d'Orso.
        IEnumerator Dawn()
        {
            int mySession = session;
            float t = 0f;
            while (t < DawnDelay) { if (!modal) t += Time.deltaTime; yield return null; }
            while (busy || wiping || hud.InDialogue) yield return null;
            if (mySession != session || !started) yield break;
            hud.ToastGold("L'aube se lève sur Brumeval.", 4f);
            hud.Say("Maëlle", new[]
            {
                "#Un volet s'entrouvre au nord-ouest de la place. Maëlle chante, tout bas.",
                "~Mour ven, ten aul. Hal ven, han kel.",
                "~Oun, oun, lenn-a. Oun ar mour.",
                "Ma grand-mère la chantait les nuits de brume. Je n'ai jamais su ce qu'elle disait.",
                "Sauf un mot : « oun ». Rentre. On le chantait pour ceux qui étaient restés dehors.",
                "#Sur la buée du carreau, elle trace un signe : une flèche qui revient sous une anse.",
                "Deux fois, c'est pour tout le monde. Va dormir, petit. Si tu peux."
            }, () =>
            {
                flags.Add(Database.FlagLullaby);
                flags.Add(Database.FlagDawn);
                LearnWords("oun", "s:aube");
                StartCoroutine(ToDay('>'));
            });
        }

        /// Retour au village de jour (après l'aube, ou après un combat refait), avec un fondu.
        IEnumerator ToDay(char spawn)
        {
            while (busy || hud.InDialogue) yield return null;
            busy = true;
            yield return hud.Fade(1f);
            World.Load(Database.TownMap, spawn);
            UpdateObjective();
            hud.Toast(World.map.name);
            Save();
            busy = false;
            yield return hud.Fade(0f);
        }

        /// La lanterne du Passeur : une question (« La nuit retombera… »), puis la nuit, sans les meutes.
        void AskReplay(Prop p)
        {
            var d = p.def;
            hud.Choose(d.confirm.Length > 0 ? d.confirm : d.name, new[] { "Allumer", "Laisser" }, k =>
            {
                if (k != 0 || !Database.Maps.ContainsKey(d.replayMap)) return;
                Sfx(d.sfx, "quete");
                hud.ToastGold("La mèche prend. L'étang se met à bouillonner.", 3.5f);
                nightReplay = true;
                exitLock = Time.time + 1.5f;
                StartCoroutine(ChangeMap(d.replayMap, '>'));
            });
        }

        IEnumerator ReplayEnd()
        {
            int mySession = session;
            float t = 0f;
            while (t < DawnDelay) { if (!modal) t += Time.deltaTime; yield return null; }
            while (busy || wiping) yield return null;
            if (mySession != session || !started || !nightReplay) yield break;
            nightReplay = false;
            yield return ToDay('@');
        }

        // ------------------------------------------------------------------ portail de Sibre

        /// Les portails de Sibre : une fois « L'œil s'ouvre » acceptée, un passage direct vers l'entrée de la Galerie
        /// des Veilleurs (ni Marais ni Puits à retraverser, ni Avaleuse sur le chemin).
        void SibrePortal()
        {
            if (St("q_oeil") < 1 || !Database.Maps.ContainsKey("galerie")) return;
            hud.Choose("Portails de Sibre", new[] { "Entrée de la Galerie des Veilleurs", "Rester au village" }, k =>
            {
                if (k != 0) return;
                hud.Toast("Le portail souffle. Il fait froid, de l'autre côté.");
                Sfx(Feel.SfxPortalPass, "quete");
                exitLock = Time.time + 1.5f;
                StartCoroutine(ChangeMap("galerie", '<'));
            });
        }

        // ------------------------------------------------------------------ brasiers de la Salle de l'Œil

        /// Brasiers allumés sur la carte en cours (chaque brasier allumé : +15 % de dégâts sur le Veilleur).
        public int LitBraziers()
        {
            int n = 0;
            for (int i = 0; i < props.Count; i++)
                if (props[i] != null && props[i].def.kind == Database.PropBrazier && props[i].lit) n++;
            return n;
        }

        /// Le brasier allumé le plus proche de « from » (le mouchage vise celui-là), ou null.
        public Prop NearestLitBrazier(Vector2 from)
        {
            Prop best = null;
            float bd = float.MaxValue;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null || p.def.kind != Database.PropBrazier || !p.lit) continue;
                float d = (p.Pos - from).sqrMagnitude;
                if (d < bd) { bd = d; best = p; }
            }
            return best;
        }

        /// Brasier éteint à portée du héros contrôlé, même en plein combat (le gros bouton devient « Allumer »).
        public Prop BrazierTarget()
        {
            var L = Leader;
            if (L == null || L.dead) return null;
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p != null && p.shown && p.def.kind == Database.PropBrazier && !p.lit && (p.Pos - L.Pos).sqrMagnitude <= Database.BrazierRange * Database.BrazierRange) return p;
            }
            return null;
        }

        /// Le mouchage d'Ancel : le brasier s'éteint, la salle s'assombrit d'un cran.
        public void SnuffBrazier(Prop p)
        {
            if (p == null || !p.lit) return;
            p.SetLit(false);
            Fx.Ring(p.Pos, 1.6f, new Color(0.45f, 0.6f, 1f, 0.6f), 0.5f);
            Sfx(Database.SfxBrazierOut, null);
        }

        /// La résistance d'Ancel : les quatre brasiers se rallument seuls.
        public void RelightBraziers()
        {
            for (int i = 0; i < props.Count; i++)
            {
                var p = props[i];
                if (p == null || p.def.kind != Database.PropBrazier || p.lit) continue;
                p.SetLit(true);
                Fx.Ring(p.Pos, 2.4f, new Color(1f, 0.8f, 0.4f, 0.6f), 0.6f);
            }
            Sfx(Database.SfxBeacon, null);
        }

        /// Le héros rallume un brasier éteint, avec la Braise de Veille. Instantané, sans soin : une seule règle.
        void LightBrazier(Prop p)
        {
            var d = p.def;
            if (p.lit) { hud.Toast("Le brasier brûle."); return; }
            if (d.need.Length > 0 && Count(d.need) <= 0) { hud.Toast(d.needMsg); return; }
            p.SetLit(true);
            Sfx(d.sfx, "quete");
            Fx.Ring(p.Pos, 2.4f, new Color(1f, 0.8f, 0.4f, 0.65f), 0.5f);
            hud.Toast("Le brasier reprend.");
        }

        // ------------------------------------------------------------------ la révélation

        /// Le Veilleur sans visage est vaincu pour la première fois : Ancel retrouve son visage et parle, donne sa
        /// lanterne, puis un portail s'ouvre pour rentrer (sans parchemin).
        IEnumerator Revelation()
        {
            int mySession = session;
            float t = 0f;
            while (t < RevealDelay) { if (!modal) t += Time.deltaTime; yield return null; }
            while (busy || wiping || hud.InDialogue) yield return null;
            if (mySession != session || !started || flags.Contains(Database.FlagReveal)) yield break;
            hud.Say("Ancel", new[]
            {
                "#Le Veilleur tombe à genoux. La brume quitte sa capuche, fil après fil. Dessous, il y a un visage.",
                "…Cette braise. C'est celle d'Oriane. Elle compte toujours ses balises ?",
                "Vingt ans que je tiens cette porte. La brume m'a pris le visage. Pas le reste.",
                "Je suis monté, quelquefois. Jusqu'au marais. Jusqu'à la petite. Personne ne m'entendait.",
                "Alors j'ai pendu ma lanterne aux bois du Cerf. Il fallait que quelqu'un descende.",
                "Quelqu'un est enfin descendu. Puis le phare s'est rallumé. En bleu.",
                "La flamme mère est passée par le ventre de la bête. Elle en est ressortie bleue. La couleur du Guetteur.",
                "Le Guetteur a vu le signal. L'œil s'est ouvert, et la brume m'a repris d'un coup.",
                "Il n'est pas sous Brumeval. Il est au nord. Il regarde à travers toute la brume.",
                "Les balises d'Oriane ne guidaient personne. C'était une ligne de garde, tournée vers le nord.",
                "#Il ouvre sa lanterne. Au fond, une braise dorée.",
                "La dernière de la vraie flamme. Je l'ai gardée au chaud vingt ans.",
                "Remonte. Je referme derrière toi. C'est ma Veille, pas la tienne.",
                "Dis à Orso que j'ai tenu ma Veille.",
                "#Ancel marche vers la brume du fond. Il ne se retourne pas.",
                "#Sa voix ne porte plus. Dans la brume, il ne reste que des lueurs.",
                "{e:ancel_fin}"
            }, () =>
            {
                flags.Add(Database.FlagReveal);
                if (Count("lanterne_ancel") <= 0 && !KeySpent("lanterne_ancel")) AddItem("lanterne_ancel", 1);
                hud.ToastGold("Lanterne d'Ancel", 4f);
                Sfx("quete");
                var L = Leader;
                if (L != null && !L.dead) OpenPortal(L, true);
                RefreshMarkers();
                UpdateObjective();
                Save();
            });
            // Son visage apparaît à la 2e ligne, quand il parle (image facultative : sans elle, le texte seul).
            hud.SayPicture(Art.Texture("pnj_ancel"), 1);
        }

        // ------------------------------------------------------------------ rendus de quête et fin du chapitre

        /// Une quête vient d'être rendue (Game.FinishQuest). « Ce que boit la brume » : le phare se rallume en bleu
        /// et ne s'éteint pas, puis Orso propose aussitôt « La nuit bleue ». « Rallumer la Veille » : fin du chapitre.
        void QuestFinished(QuestDef q)
        {
            if (q.id == "q_avaleuse")
            {
                flags.Add(Database.FlagBlueLight);
                World.Lighthouse(false);
                Sfx(Database.SfxBlueLight, Database.SfxBeacon);
                hud.ToastGold("Le phare se rallume. Sa flamme est bleue.", 4f);
                Save();
                for (int i = 0; i < npcs.Count; i++)
                    if (npcs[i].def.id == Database.LighthouseNpc) { QuestTalk(npcs[i]); break; }
                return;
            }
            if (q.id == Database.ChapterEndQuest)
            {
                World.Lighthouse(true);
                World.NorthLight();
                Save();
                hud.ShowChapterEnd();
            }
        }

        /// Pendant le rendu de « Rallumer la Veille » : le phare passe au doré (2e ligne), puis, très loin au nord,
        /// une lumière bleue lui répond (5e ligne).
        void FinaleLine(int line)
        {
            if (line == 1)
            {
                World.Lighthouse(true);
                Sfx(Database.SfxGoldLight, Database.SfxBeacon);
                Shake(0.08f);
            }
            else if (line == 4)
            {
                World.NorthLight();
                Sfx(Database.SfxBlueLight, null);
            }
        }

        /// Récompense de « Du fer de Veilleur » : une arme rare identifiée, de préférence celle de la classe du héros
        /// contrôlé (sinon une arme que tout le monde porte).
        ItemDef RewardWeapon(int ilvl)
        {
            var L = Leader;
            rewardParty.Clear();
            if (L != null) rewardParty.Add(L);
            ItemDef any = null;
            for (int tries = 0; tries < 10; tries++)
            {
                var it = Database.RollItem(ilvl, Database.RarRare, rewardParty, Database.EqArme, false, false);
                if (it == null) continue;
                if (L != null && it.forCls == L.cls.id) { rewardParty.Clear(); return it; }
                if (any == null) any = it;
            }
            rewardParty.Clear();
            return any;
        }

        /// Astuce de première fois, appelable depuis un acteur (l'astuce des brasiers à l'éveil du Veilleur).
        public void TipOnce(int i) { Tip(i); }

        // ------------------------------------------------------------------ légendaire propre : garde

        int SigMiss(string bossId)
        {
            int n;
            return sigMiss.TryGetValue(bossId, out n) ? n : 0;
        }

        /// Victoire sur un boss : son légendaire propre est-il tombé ? Sinon, une victoire de plus sans lui.
        void SigNote(string bossId, bool dropped)
        {
            sigMiss[bossId] = dropped ? 0 : SigMiss(bossId) + 1;
        }

        void SaveChapter(SaveData s)
        {
            foreach (var kv in sigMiss) { s.sigIds.Add(kv.Key); s.sigMiss.Add(kv.Value); }
        }

        void LoadChapter(SaveData s)
        {
            ResetChapter();
            if (s.sigIds == null) return;
            for (int i = 0; i < s.sigIds.Count; i++)
                sigMiss[s.sigIds[i]] = s.sigMiss != null && i < s.sigMiss.Count ? Mathf.Max(0, s.sigMiss[i]) : 0;
        }
    }
}

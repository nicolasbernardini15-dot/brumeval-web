using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.15e : suite de Game.cs pour la clarté des quêtes (specs/retours-0.15c.md, R4, R5, R6).
    /// « Il n'y a rien de pire dans un RPG que de ne pas savoir ce qu'on a à faire. »
    /// R4 : marqueurs au-dessus des PNJ, doré et grand pour la quête principale, bleu argenté et plus petit pour une
    ///      secondaire (« ! » à prendre, « ? » à rendre, « ? » gris en attente).
    /// R5 : de quoi bâtir le journal (Hud : HudQuetes.cs) : où se trouve un PNJ, prochaine étape, PNJ déjà rencontrés.
    /// R6 : le butin d'une quête en texte (XP, or, objets), avant de l'accepter et dans le journal.
    public partial class Game
    {
        // --- Couleurs et tailles des marqueurs (R4)
        public static readonly Color MarkMain = new Color(1f, 0.82f, 0.15f);       // principale : doré
        public static readonly Color MarkSide = new Color(0.62f, 0.8f, 1f);        // secondaire : bleu argenté
        public static readonly Color MarkWait = new Color(0.6f, 0.6f, 0.65f);      // quête en cours, pas encore à rendre
        const float MarkMainSize = 1.45f, MarkSideSize = 0.85f;

        // Priorité d'un marqueur quand un PNJ a plusieurs quêtes (Orso en a des deux sortes).
        const int PriWait = 1, PriSideOffer = 3, PriSideTurn = 4, PriMainOffer = 5, PriMainTurn = 6;

        public static string QuestKind(QuestDef q) { return q.main ? "Quête principale" : "Quête secondaire"; }

        /// R4 : refait les marqueurs de tous les PNJ de la carte (les mêmes que ceux de la grande carte).
        public void RefreshMarkers()
        {
            foreach (var n in npcs)
            {
                string text;
                Color col;
                float size;
                QuestDef q;
                NpcMark(n.def.id, out text, out col, out size, out q);
                n.SetMarker(text, col, size);
            }
        }

        /// Le marqueur d'un PNJ : « ! » (quête à prendre), « ? » (à rendre, ou en attente en gris), "" si rien.
        /// Un PNJ qui a plusieurs choses à dire montre la plus importante : principale à rendre, principale à
        /// prendre, secondaire à rendre, secondaire à prendre. « q » = la quête dont il s'agit (null si rien).
        public void NpcMark(string id, out string text, out Color col, out float size, out QuestDef quest)
        {
            int best = 0;
            text = "";
            col = Color.clear;
            size = 1f;
            quest = null;
            foreach (var q in Database.Quests)
            {
                int pri = 0;
                string t = "?";
                Color c = q.main ? MarkMain : MarkSide;
                if (St(q.id) == 1 && q.turnIn == id)
                {
                    if (Turnable(q)) pri = q.main ? PriMainTurn : PriSideTurn;
                    else { pri = PriWait; c = MarkWait; }
                }
                if (q.giver == id && Offerable(q))
                {
                    int p2 = q.main ? PriMainOffer : PriSideOffer;
                    if (p2 > pri) { pri = p2; t = "!"; c = q.main ? MarkMain : MarkSide; }
                }
                if (pri > best)
                {
                    best = pri;
                    text = t;
                    col = c;
                    quest = q;
                    size = q.main ? MarkMainSize : MarkSideSize;
                    if (pri == PriWait) size = q.main ? 1.1f : 0.8f;
                }
            }
        }

        // ------------------------------------------------------------------ où se trouve un PNJ (R5)

        /// Nom de la carte où vit ce PNJ (la version de jour d'abord), "" s'il n'est sur aucune.
        public string NpcMapName(string npcId)
        {
            foreach (var kv in Database.Maps)
            {
                if (kv.Key.EndsWith("_nuit")) continue;
                if (kv.Value.npcs.ContainsValue(npcId)) return kv.Value.name;
            }
            return "";
        }

        /// « Maëlle (Brumeval) », ou « Maëlle » si on ne sait pas où elle est.
        public string NpcWhere(string npcId)
        {
            NpcDef who;
            if (!Database.Npcs.TryGetValue(npcId, out who)) return "";
            string map = NpcMapName(npcId);
            return map.Length > 0 ? who.name + " (" + map + ")" : who.name;
        }

        /// Le joueur a déjà parlé à ce PNJ (sert à lister les quêtes secondaires « connues »).
        public bool Met(string npcId) { return flags.Contains("pnj_vu_" + npcId); }

        /// Une quête secondaire que le joueur connaît : en cours, ou proposée par un PNJ qu'il a déjà rencontré.
        public bool KnownOffer(QuestDef q) { return Offerable(q) && Met(q.giver); }

        // ------------------------------------------------------------------ le butin d'une quête (R6)

        /// Récompense d'une quête en deux lignes : « gains » (XP, or, fragments) et « objets » (noms, avec ×n et
        /// la rareté quand elle n'est pas « commun »). « objets » vaut "" si la quête ne donne aucun objet.
        public void RewardLines(QuestDef q, out string gains, out string objets)
        {
            var a = new List<string>();
            if (q.xp > 0) a.Add(q.xp + " XP");
            if (q.gold > 0) a.Add(q.gold + " or");
            if (q.rewardShards > 0) a.Add(q.rewardShards + " fragments");
            gains = string.Join(" · ", a.ToArray());
            var b = new List<string>();
            AddRewardItem(b, q.rewardItem, q.rewardCount);
            AddRewardItem(b, q.rewardItem2, q.rewardCount2);
            if (q.rewardWeaponLv > 0) b.Add("une arme rare de niveau " + q.rewardWeaponLv);
            objets = string.Join(" · ", b.ToArray());
        }

        static void AddRewardItem(List<string> into, string id, int count)
        {
            if (string.IsNullOrEmpty(id)) return;
            var d = Database.Item(id);
            if (d == null) return;
            string s = d.name;
            if (count > 1) s += " ×" + count;
            int r = Database.Rar(d);
            if (r > 0) s += " (" + Database.RarityNames[Mathf.Clamp(r, 0, Database.RarityNames.Length - 1)].ToLower() + ")";
            into.Add(s);
        }

        /// Les objets de récompense d'une quête (pour dessiner leurs icônes), dans l'ordre. Une arme rare au niveau
        /// n'a pas d'objet connu d'avance : elle n'est pas dans la liste (le texte la dit).
        public List<ItemDef> RewardItems(QuestDef q)
        {
            var l = new List<ItemDef>();
            var d1 = string.IsNullOrEmpty(q.rewardItem) ? null : Database.Item(q.rewardItem);
            var d2 = string.IsNullOrEmpty(q.rewardItem2) ? null : Database.Item(q.rewardItem2);
            if (d1 != null) l.Add(d1);
            if (d2 != null) l.Add(d2);
            return l;
        }

        // ------------------------------------------------------------------ la quête principale (R5)

        /// La quête principale en cours (null s'il n'y en a pas).
        public QuestDef MainInProgress()
        {
            foreach (var q in Database.Quests) if (q.main && St(q.id) == 1) return q;
            return null;
        }

        /// La phrase « que faire maintenant » d'une quête en cours : à qui la rendre quand c'est fait, sinon
        /// l'étape (ou le résumé) avec l'avancement.
        public string StepNow(QuestDef q)
        {
            if (q == null) return "";
            string back = TurnInName(q);
            if (back.Length > 0) return "Objectif atteint. Retourne voir " + NpcWhere(q.turnIn) + ".";
            if (q.type == QuestType.Talk && Turnable(q)) return "Va parler à " + NpcWhere(q.turnIn) + ".";
            return Summary(q) + Progress(q);
        }
    }
}

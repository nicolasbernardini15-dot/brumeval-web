using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.15e : suite de Hud.cs pour la clarté des quêtes (specs/retours-0.15c.md, R4, R5, R6).
    /// 1) La fenêtre de proposition d'une quête dit « Quête principale » (doré) ou « Quête secondaire » (bleu argenté)
    ///    et ce qu'elle rapporte avant qu'on l'accepte : XP, or, objets.
    /// 2) L'onglet Quêtes du menu a trois boutons : Principale, Secondaires, Carnet des Échos.
    ///    Principale : « que faire maintenant ? » en un coup d'oeil (quête en cours, prochaine étape, à qui la rendre,
    ///    étapes déjà faites) puis l'historique. Secondaires : en cours, disponibles (PNJ déjà rencontrés), terminées,
    ///    chacune avec son lieu, son donneur et son butin (icônes et noms des objets).
    public partial class Hud
    {
        // --- Fenêtre de proposition
        string choiceKind = "", choiceGain = "", choiceItems = "";
        bool choiceMain;
        const float ChoiceKindH = 14f, ChoiceLineH = 22f;

        // --- Journal
        int questSub;                               // 0 Principale, 1 Secondaires, 2 Carnet des Échos
        const float QPad = 12f, QIcon = 30f, QGap = 10f;
        static readonly GUIContent qTmp = new GUIContent();

        class QLine
        {
            public string t = "";
            public GUIStyle st;
            public Color c;
            public float x, h;
            public bool dia;                        // un losange devant la ligne
            public Color dc;
            public List<ItemDef> icons;             // ligne de butin : les icônes, puis le texte
        }
        QLine[] qPool = new QLine[96];
        int qN;
        float qW;                                   // largeur intérieure de la fiche en cours

        public void ChooseQuest(string title, string kind, bool main, string gains, string items, string[] opts, System.Action<int> cb)
        {
            Choose(title, opts, cb);
            choiceKind = kind;
            choiceMain = main;
            choiceGain = gains.Length > 0 ? "Récompense : " + gains : "";
            choiceItems = items.Length > 0 ? "Objets : " + items : "";
        }

        float ChoiceExtraH()
        {
            float h = 0f;
            if (choiceKind.Length > 0) h += ChoiceKindH;
            if (choiceGain.Length > 0) h += ChoiceLineH;
            if (choiceItems.Length > 0) h += ChoiceLineH;
            return h;
        }

        /// Étiquette, titre, puis le butin, en haut de la fenêtre à choix.
        void DrawChoiceHead(Rect r)
        {
            var old = GUI.color;
            var oldAlign = sTiny.alignment;
            sTiny.alignment = TextAnchor.MiddleCenter;
            bool kind = choiceKind.Length > 0;
            if (kind)
            {
                GUI.color = choiceMain ? Game.MarkMain : Game.MarkSide;
                GUI.Label(new Rect(r.x + 12, r.y + 6, r.width - 24, 22), choiceKind, sTiny);
            }
            GUI.color = old;
            GUI.Label(new Rect(r.x + 12, r.y + (kind ? 24f : 12f), r.width - 24, 44), choiceTitle, sCenter);
            float y = r.y + ChoiceHead + (kind ? ChoiceKindH : 0f) - 6f;
            if (choiceGain.Length > 0)
            {
                GUI.color = Cream;
                GUI.Label(new Rect(r.x + 12, y, r.width - 24, ChoiceLineH), choiceGain, sTiny);
                y += ChoiceLineH;
            }
            if (choiceItems.Length > 0)
            {
                GUI.color = Gold;
                GUI.Label(new Rect(r.x + 12, y, r.width - 24, ChoiceLineH), choiceItems, sTiny);
            }
            sTiny.alignment = oldAlign;
            GUI.color = old;
        }

        // ------------------------------------------------------------------ l'onglet Quêtes

        /// L'onglet Quêtes : trois boutons (Principale, Secondaires, Carnet des Échos), puis la liste choisie.
        /// Un mot appris depuis la dernière ouverture du Carnet : point doré sur son bouton (et sur l'icône Quêtes).
        void DrawQuests(Rect a)
        {
            const float gap = 8f;
            float bw = Mathf.Min(230f, (a.width - 2f * gap) / 3f);
            string[] names = { "Principale", "Secondaires", "Carnet des Échos" };
            for (int i = 0; i < 3; i++)
            {
                var r = new Rect(a.x + i * (bw + gap), a.y, bw, 38f);
                if (WBtn(r, names[i], questSub == i) && questSub != i) { questSub = i; ResetList(); }
                if (i == 2 && g.carnetNew && questSub != 2)
                {
                    var mark = new Rect(r.xMax - 18f, r.y - 4f, 18f, 18f);
                    Tint(texDisc, mark, new Color(0f, 0f, 0f, 0.7f));
                    Tint(texDisc, Scaled(mark, 0.78f), Gold);
                }
            }
            carnetOpen = questSub == 2;
            var body = new Rect(a.x, a.y + 46f, a.width, a.height - 46f);
            if (questSub == 2) { g.carnetNew = false; DrawCarnet(body); }
            else if (questSub == 1) DrawSideJournal(body);
            else DrawMainJournal(body);
        }

        // ------------------------------------------------------------------ petites briques

        float QH(string t, float w, GUIStyle st)
        {
            qTmp.text = t;
            return st.CalcHeight(qTmp, Mathf.Max(40f, w));
        }

        QLine QAdd(string t, GUIStyle st, Color c, float x = 0f)
        {
            if (qN == qPool.Length) System.Array.Resize(ref qPool, qN * 2);
            var l = qPool[qN];
            if (l == null) { l = new QLine(); qPool[qN] = l; }
            qN++;
            l.t = t; l.st = st; l.c = c; l.x = x; l.dia = false; l.icons = null;
            l.h = st == null ? 0f : QH(t, qW - x, st);
            return l;
        }

        void QSpace(float h)
        {
            var l = QAdd("", null, Color.clear);
            l.h = h;
        }

        void QDiamond(QLine l, Color c) { l.dia = true; l.dc = c; }

        /// Ligne de butin d'une quête (R6) : « Récompense : 40 XP · 15 or », puis les icônes des objets et leurs noms.
        void QReward(QuestDef q)
        {
            string gains, objets;
            g.RewardLines(q, out gains, out objets);
            if (gains.Length == 0 && objets.Length == 0) return;
            if (gains.Length > 0) QAdd("Récompense : " + gains, sWSmall, Cream);
            if (objets.Length == 0) return;
            var items = g.RewardItems(q);
            if (items.Count > 0)
            {
                var l = QAdd("", null, Color.clear);
                l.icons = items;
                l.t = objets;
                l.st = sWSmall;
                l.c = Gold;
                float tx = items.Count * (QIcon + 4f) + 6f;
                l.h = Mathf.Max(QIcon + 4f, QH(objets, qW - tx, sWSmall) + 8f);
            }
            else QAdd(objets, sWSmall, Gold);
        }

        /// Dessine la fiche (les lignes ajoutées depuis QBegin) à la hauteur « y » ; renvoie la hauteur suivante.
        float QCard(float y, float lw, bool gold, bool box = true)
        {
            float total = 2f * QPad;
            for (int i = 0; i < qN; i++) total += qPool[i].h;
            var card = new Rect(0f, y, lw, total);
            var old = GUI.color;
            if (box) Box(card, bxDark);
            if (gold) Box(card, bxGold);
            float cy = y + QPad;
            for (int i = 0; i < qN; i++)
            {
                var l = qPool[i];
                float x = card.x + QPad + l.x;
                if (l.dia) Tint(texDiamond, new Rect(x - 18f, cy + Mathf.Min(6f, l.h * 0.3f), 13f, 13f), l.dc);
                if (l.icons != null)
                {
                    float px = x;
                    for (int k = 0; k < l.icons.Count; k++)
                    {
                        var cell = new Rect(px, cy, QIcon + 4f, QIcon + 4f);
                        Box(cell, bxDark);
                        ItemIcon(cell, l.icons[k], 1f);
                        px += QIcon + 4f;
                    }
                    GUI.color = l.c;
                    GUI.Label(new Rect(px + 6f, cy + 4f, card.xMax - QPad - px - 6f, l.h - 4f), l.t, l.st);
                    GUI.color = old;
                }
                else if (l.st != null)
                {
                    GUI.color = l.c;
                    GUI.Label(new Rect(x, cy, qW - l.x, l.h), l.t, l.st);
                    GUI.color = old;
                }
                cy += l.h;
            }
            qN = 0;
            return y + total + QGap;
        }

        void QBegin(float lw) { qN = 0; qW = lw - 2f * QPad; }

        void QHead(ref float y, float lw, string t, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.Label(new Rect(0, y, lw, 28), t, sWName);
            GUI.color = old;
            y += 32f;
        }

        // ------------------------------------------------------------------ Principale (R5)

        void DrawMainJournal(Rect a)
        {
            BeginList(a);
            float lw = a.width - 8f;
            float y = 0f;
            var cur = g.MainInProgress();

            QHead(ref y, lw, "Maintenant", Gold);
            QBegin(lw);
            if (cur != null)
            {
                QAdd(cur.title, sWName, Gold);
                QAdd(Game.QuestKind(cur), sTiny, Game.MarkMain);
                QSpace(6f);
                QAdd("À faire", sTiny, Dim);
                bool ready = g.Turnable(cur);
                QAdd(g.StepNow(cur), sWSmall, ready ? Gold : Cream);
                // Étapes déjà faites de cette quête : on voit où on en est, sans rien révéler de la suite.
                if (cur.stepConds != null && cur.stepTexts != null)
                {
                    bool head = false;
                    for (int i = 0; i < cur.stepConds.Length && i < cur.stepTexts.Length; i++)
                    {
                        if (!g.Cond(cur.stepConds[i])) break;
                        if (!head) { QSpace(8f); QAdd("Déjà fait", sTiny, Dim); head = true; }
                        QDiamond(QAdd(cur.stepTexts[i], sWSmall, Dim, 22f), Dim);
                    }
                }
                if (!ready)
                {
                    QSpace(8f);
                    QAdd("À rendre à : " + g.NpcWhere(cur.turnIn), sWSmall, Dim);
                }
                QSpace(4f);
                QReward(cur);
            }
            else
            {
                var next = g.NextMainOffer();
                if (next != null)
                {
                    QAdd("Prochaine quête principale", sTiny, Game.MarkMain);
                    QAdd(next.title, sWName, Gold);
                    QSpace(4f);
                    QAdd("Va parler à " + g.NpcWhere(next.giver) + ".", sWSmall, Cream);
                    QSpace(4f);
                    QReward(next);
                }
                else QAdd("Rien à faire pour l'histoire pour l'instant. Explore, ou termine des quêtes secondaires.", sWSmall, Cream);
            }
            y = QCard(y, lw, true);
            // « Où aller ? » : la grande carte, avec l'objectif de cette quête (HudCarte.cs).
            if (WBtn(new Rect(0f, y, Mathf.Min(260f, lw), 44f), "Où aller ?")) OpenMap(true);
            y += 54f;

            int done = 0;
            foreach (var q in Database.Quests) if (q.main && g.St(q.id) == 2) done++;
            QHead(ref y, lw, "Déjà accompli (" + done + ")", Gold);
            if (done == 0)
            {
                var old = GUI.color;
                GUI.color = Dim;
                GUI.Label(new Rect(8, y, lw - 16, 24), "Rien encore.", sWSmall);
                GUI.color = old;
                y += 30f;
            }
            foreach (var q in Database.Quests)
            {
                if (!q.main || g.St(q.id) != 2) continue;
                Tint(texDiamond, new Rect(4, y + 7, 13, 13), Dim);
                var old = GUI.color;
                GUI.color = Dim;
                GUI.Label(new Rect(28, y, lw - 36, 26), q.title, sWRow);
                GUI.color = old;
                y += 30f;
            }
            EndList(y + 12f);
        }

        // ------------------------------------------------------------------ Secondaires (R5, R6)

        void DrawSideJournal(Rect a)
        {
            BeginList(a);
            float lw = a.width - 8f;
            float y = 0f;
            int n;

            // --- En cours
            n = 0;
            foreach (var q in Database.Quests) if (!q.main && g.St(q.id) == 1) n++;
            QHead(ref y, lw, "En cours (" + n + ")", Gold);
            if (n == 0) y = QNone(y, lw, "Aucune. Les PNJ marqués d'un « ! » bleu proposent une quête secondaire.");
            foreach (var q in Database.Quests)
            {
                if (q.main || g.St(q.id) != 1) continue;
                QBegin(lw);
                QDiamond(QAdd(q.title, sWRow, Cream, 22f), Game.MarkSide);
                bool ready = g.Turnable(q);
                QAdd(g.StepNow(q), sWSmall, ready ? Gold : Cream, 22f);
                if (!ready) QAdd("À rendre à : " + g.NpcWhere(q.turnIn), sWSmall, Dim, 22f);
                QSpace(2f);
                QReward(q);
                y = QCard(y, lw, ready);
            }

            // --- Disponibles : proposées par un PNJ déjà rencontré
            y += 6f;
            n = 0;
            foreach (var q in Database.Quests) if (!q.main && g.KnownOffer(q)) n++;
            QHead(ref y, lw, "Disponibles (" + n + ")", Gold);
            if (n == 0) y = QNone(y, lw, "Aucune pour l'instant. Parle aux villageois : certains ont besoin d'aide.");
            foreach (var q in Database.Quests)
            {
                if (q.main || !g.KnownOffer(q)) continue;
                QBegin(lw);
                QDiamond(QAdd(q.title, sWRow, Cream, 22f), Game.MarkSide);
                QAdd(q.summary, sWSmall, Dim, 22f);
                QAdd("À prendre chez : " + g.NpcWhere(q.giver), sWSmall, Cream, 22f);
                QSpace(2f);
                QReward(q);
                y = QCard(y, lw, false);
            }

            // --- Terminées
            y += 6f;
            n = 0;
            foreach (var q in Database.Quests) if (!q.main && g.St(q.id) == 2) n++;
            QHead(ref y, lw, "Terminées (" + n + ")", Gold);
            if (n == 0) y = QNone(y, lw, "Aucune pour l'instant.");
            foreach (var q in Database.Quests)
            {
                if (q.main || g.St(q.id) != 2) continue;
                Tint(texDiamond, new Rect(4, y + 7, 13, 13), Dim);
                var old = GUI.color;
                GUI.color = Dim;
                GUI.Label(new Rect(28, y, lw - 36, 26), q.title, sWRow);
                GUI.color = old;
                y += 30f;
            }
            EndList(y + 12f);
        }

        float QNone(float y, float lw, string text)
        {
            var old = GUI.color;
            GUI.color = Dim;
            GUI.Label(new Rect(8, y, lw - 16, 44), text, sWSmall);
            GUI.color = old;
            return y + 18f + QH(text, lw - 16f, sWSmall);
        }
    }
}

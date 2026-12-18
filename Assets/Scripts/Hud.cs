using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Interface : écran titre, choix de classe, croix tactile, boutons, portraits,
    /// dialogues, menus (statut, compétences, équipement, sac, quêtes), boutique.
    public class Hud : MonoBehaviour
    {
        public Vector2 joy;
        public bool attackHeld;

        enum Mode { Title, ClassPick, Play, Menu, Shop }
        Mode mode = Mode.Title;

        readonly Queue<string> lines = new Queue<string>();
        string speaker;
        System.Action onDialogueDone;
        string choiceTitle;
        string[] choiceOpts;
        System.Action<int> onChoice;
        bool introPlaying;
        int dialogueFrame;

        string toast;
        float toastUntil;

        const float VH = 720f;
        float s = 1f, vw = 1280f;
        int joyId = int.MinValue;
        Vector2 joyOrigin, joyPos;

        Rect rAttack, rPotion, rMana, rTalk, rMenu, rSwitch, rMini;
        Vector2 dpad;
        const float DpadR = 95f;
        readonly Rect[] rSkill = new Rect[3];
        readonly Rect[] rPortrait = new Rect[3];

        int menuHero, menuTab;
        Vector2 scroll;
        static readonly string[] Tabs = { "Statut", "Compétences", "Équipement", "Sac", "Quêtes", "Système" };
        static readonly string[] AiNames = { "Normal", "Élevé", "Off" };

        GUIStyle sTitle, sText, sSmall, sBtn, sCenter, sParch, sParchName;
        bool stylesReady;

        Game g { get { return Game.I; } }

        public bool InDialogue { get { return lines.Count > 0 || choiceOpts != null; } }
        public bool IntroPlaying { get { return introPlaying && InDialogue; } }

        void SyncModal()
        {
            if (g != null) g.modal = mode != Mode.Play || InDialogue;
        }

        // ------------------------------------------------------------------ API utilisée par le jeu

        public void Toast(string t)
        {
            toast = t;
            toastUntil = Time.time + 2.8f;
        }

        public void Say(string who, string[] ls, System.Action done)
        {
            speaker = who;
            dialogueFrame = Time.frameCount;
            lines.Clear();
            foreach (var l in ls) lines.Enqueue(l);
            onDialogueDone = done;
            SyncModal();
            if (lines.Count == 0) Advance();
        }

        public void Choose(string title, string[] opts, System.Action<int> cb)
        {
            choiceTitle = title;
            choiceOpts = opts;
            onChoice = cb;
            SyncModal();
        }

        public void Intro()
        {
            introPlaying = true;
            Say("Brumeval", new[]
            {
                "Au bord de la forêt des Saules, un village vit sous la brume depuis toujours.",
                "Chaque hiver, deux jeunes passent la Veille : une nuit de garde au phare-lanterne. Cette année, c'est votre tour.",
                "Mais ce matin, la lanterne s'est éteinte. Seule.",
                "Maëlle l'Ancienne vous attend au nord-ouest du village. Approchez-vous et touchez « Parler »."
            }, () => { introPlaying = false; g.RefreshMarkers(); });
        }

        public void OpenMenu()
        {
            mode = Mode.Menu;
            menuHero = Mathf.Clamp(g.leaderIdx, 0, g.party.Count - 1);
            scroll = Vector2.zero;
            SyncModal();
        }

        public void OpenShop()
        {
            mode = Mode.Shop;
            scroll = Vector2.zero;
            SyncModal();
        }

        void CloseOverlay()
        {
            mode = Mode.Play;
            SyncModal();
        }

        void Advance()
        {
            if (lines.Count > 0) lines.Dequeue();
            if (lines.Count > 0) return;
            var cb = onDialogueDone;
            onDialogueDone = null;
            SyncModal();
            if (cb != null) cb();
        }

        // ------------------------------------------------------------------ entrées (appelé par Game.Update)

        void Layout()
        {
            s = Screen.height / VH;
            vw = Screen.width / s;
            float R = vw - 20f;
            rAttack = new Rect(R - 130, VH - 150, 130, 130);
            rSkill[0] = new Rect(R - 250, VH - 110, 96, 96);
            rSkill[1] = new Rect(R - 235, VH - 230, 96, 96);
            rSkill[2] = new Rect(R - 115, VH - 268, 96, 96);
            rPotion = new Rect(vw * 0.5f - 92, VH - 90, 80, 80);
            rMana = new Rect(vw * 0.5f + 12, VH - 90, 80, 80);
            rTalk = new Rect(vw * 0.5f - 90, VH - 180, 180, 70);
            rMenu = new Rect(vw - 120, 12, 108, 54);
            rSwitch = new Rect(vw - 240, 12, 108, 54);
            rMini = new Rect(vw - 232, 76, 220, 150);
            dpad = new Vector2(30f + DpadR, VH - 30f - DpadR);
            for (int i = 0; i < 3; i++) rPortrait[i] = new Rect(12 + i * 196, 12, 186, 84);
        }

        Vector2 ToGui(Vector2 screen)
        {
            return new Vector2(screen.x / s, (Screen.height - screen.y) / s);
        }

        public void Tick()
        {
            Layout();
            joy = Vector2.zero;
            attackHeld = false;
            if (mode != Mode.Play || g == null || !g.started) { joyId = int.MinValue; return; }
            if (choiceOpts != null) { joyId = int.MinValue; return; }

            if (lines.Count > 0)
            {
                joyId = int.MinValue;
                // Le toucher qui a ouvert le dialogue ne doit pas faire passer la première phrase.
                if (Time.frameCount <= dialogueFrame + 1) return;
                bool tap = false;
                foreach (var p in InputBridge.Pointers) if (p.began) tap = true;
                if (tap || InputBridge.Down(GKey.Interact) || InputBridge.Down(GKey.Attack)) Advance();
                return;
            }

            bool joyAlive = false;
            var L = g.Leader;
            foreach (var p in InputBridge.Pointers)
            {
                Vector2 q = ToGui(p.pos);
                if (p.id == joyId)
                {
                    if (p.ended) joyId = int.MinValue;
                    else { joyPos = q; joyAlive = true; }
                    continue;
                }
                if (p.began)
                {
                    bool handled = false;
                    for (int i = 0; i < g.party.Count && i < 3; i++)
                        if (rPortrait[i].Contains(q)) { g.SetLeader(i); handled = true; }
                    if (handled) continue;
                    if (rMenu.Contains(q)) { OpenMenu(); return; }
                    if (rSwitch.Contains(q)) { g.CycleLeader(); continue; }
                    for (int i = 0; i < 3; i++)
                        if (rSkill[i].Contains(q) && L != null) { L.UseSkill(i); handled = true; }
                    if (handled) continue;
                    if (rPotion.Contains(q)) { g.UsePotion(); continue; }
                    if (rMana.Contains(q)) { g.UseManaPotion(); continue; }
                    if (rTalk.Contains(q) && g.NearestNpc(1.7f) != null) { g.TryTalk(); return; }
                    if ((q - dpad).magnitude < DpadR * 1.4f)
                    {
                        joyId = p.id;
                        joyOrigin = dpad;
                        joyPos = q;
                        joyAlive = true;
                        continue;
                    }
                }
                if (!p.ended && rAttack.Contains(q)) attackHeld = true;
            }
            if (!joyAlive) joyId = int.MinValue;
            if (joyId != int.MinValue)
            {
                Vector2 d = (joyPos - joyOrigin) / (DpadR * 0.6f);
                d.y = -d.y;
                joy = Vector2.ClampMagnitude(d, 1f);
                if (joy.magnitude < 0.15f) joy = Vector2.zero;
            }
        }

        // ------------------------------------------------------------------ dessin

        void BuildStyles()
        {
            sText = new GUIStyle(GUI.skin.label) { fontSize = 24, wordWrap = true };
            sText.normal.textColor = new Color(0.92f, 0.92f, 0.96f);
            sSmall = new GUIStyle(sText) { fontSize = 18 };
            sCenter = new GUIStyle(sText) { alignment = TextAnchor.MiddleCenter };
            sTitle = new GUIStyle(sText) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            sTitle.normal.textColor = new Color(0.95f, 0.82f, 0.5f);
            sBtn = new GUIStyle(GUI.skin.button) { fontSize = 24, wordWrap = true };
            sParch = new GUIStyle(sText);
            sParch.normal.textColor = new Color(0.22f, 0.14f, 0.08f);
            sParchName = new GUIStyle(sParch) { fontSize = 30, fontStyle = FontStyle.Bold };
            sParchName.normal.textColor = new Color(0.42f, 0.26f, 0.12f);
            stylesReady = true;
        }

        static void Panel(Rect r, Color c)
        {
            var old = GUI.color;
            GUI.color = c;
            GUI.DrawTexture(r, Texture2D.whiteTexture);
            GUI.color = old;
        }

        static void Bar(Rect r, float ratio, Color c)
        {
            Panel(r, new Color(0, 0, 0, 0.6f));
            Panel(new Rect(r.x, r.y, r.width * Mathf.Clamp01(ratio), r.height), c);
        }

        void OnGUI()
        {
            if (g == null) return;
            if (!stylesReady) BuildStyles();
            s = Screen.height / VH;
            vw = Screen.width / s;
            GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1f));

            switch (mode)
            {
                case Mode.Title: DrawTitle(); break;
                case Mode.ClassPick: DrawClassPick(); break;
                case Mode.Play: DrawHud(); break;
                case Mode.Menu: DrawMenu(); break;
                case Mode.Shop: DrawShop(); break;
            }
            if (InDialogue) DrawDialogue();

            if (!string.IsNullOrEmpty(toast) && Time.time < toastUntil)
            {
                var r = new Rect(vw * 0.5f - 380, 110, 760, 56);
                Panel(r, new Color(0.05f, 0.05f, 0.1f, 0.8f));
                GUI.Label(r, toast, sCenter);
            }
        }

        void DrawTitle()
        {
            Panel(new Rect(0, 0, vw, VH), new Color(0.03f, 0.04f, 0.07f, 0.92f));
            GUI.Label(new Rect(0, 150, vw, 90), "Les Veilleurs de Brumeval", sTitle);
            GUI.Label(new Rect(0, 240, vw, 40), "Quand la lanterne s'éteint, quelque chose remonte de la crypte.", sCenter);
            float x = vw * 0.5f - 170;
            float y = 340;
            if (g.HasSave)
            {
                if (GUI.Button(new Rect(x, y, 340, 70), "Continuer", sBtn) && g.LoadGame())
                {
                    mode = Mode.Play;
                    SyncModal();
                    Toast("Brumeval");
                }
                y += 90;
            }
            if (GUI.Button(new Rect(x, y, 340, 70), "Nouvelle partie", sBtn)) mode = Mode.ClassPick;
            GUI.Label(new Rect(0, VH - 60, vw, 40), "Mac : ZQSD ou flèches, Espace attaque, 1-2-3 compétences, R potion, E parler, Tab changer de héros, Échap menu", sSmall);
        }

        void DrawClassPick()
        {
            Panel(new Rect(0, 0, vw, VH), new Color(0.03f, 0.04f, 0.07f, 0.95f));
            GUI.Label(new Rect(0, 30, vw, 60), "Choisis la classe de ton héros", sTitle);
            float cw = 360, ch = 250, gap = 24;
            float x0 = vw * 0.5f - (cw * 3 + gap * 2) * 0.5f;
            for (int i = 0; i < Database.Classes.Count; i++)
            {
                var c = Database.Classes[i];
                var r = new Rect(x0 + (i % 3) * (cw + gap), 120 + (i / 3) * (ch + gap), cw, ch);
                Panel(r, new Color(c.color.r * 0.35f, c.color.g * 0.35f, c.color.b * 0.35f, 0.95f));
                Panel(new Rect(r.x, r.y, r.width, 8), c.color);
                GUI.Label(new Rect(r.x + 16, r.y + 18, r.width - 32, 36), c.name, sText);
                GUI.Label(new Rect(r.x + 16, r.y + 56, r.width - 32, 30), c.role, sSmall);
                string sk = "";
                foreach (var k in c.skills) sk += "• " + k.name + "\n";
                GUI.Label(new Rect(r.x + 16, r.y + 92, r.width - 32, 100), sk, sSmall);
                if (GUI.Button(new Rect(r.x + 16, r.y + ch - 62, r.width - 32, 48), "Choisir", sBtn))
                {
                    mode = Mode.Play;
                    g.NewGame(c);
                    SyncModal();
                }
            }
            if (GUI.Button(new Rect(20, VH - 80, 180, 60), "Retour", sBtn)) mode = Mode.Title;
        }

        void DrawButton(Rect r, string label, Color c, float cooldown01 = 0f, bool disabled = false)
        {
            Panel(r, disabled ? new Color(0.2f, 0.2f, 0.22f, 0.6f) : new Color(c.r * 0.5f, c.g * 0.5f, c.b * 0.5f, 0.75f));
            if (cooldown01 > 0f) Panel(new Rect(r.x, r.y, r.width, r.height * cooldown01), new Color(0, 0, 0, 0.55f));
            GUI.Label(r, label, sCenter);
        }

        void DrawHud()
        {
            if (!g.started) return;
            var L = g.Leader;

            for (int i = 0; i < g.party.Count && i < 3; i++)
            {
                var p = g.party[i];
                var r = rPortrait[i];
                Panel(r, i == g.leaderIdx ? new Color(0.35f, 0.3f, 0.15f, 0.85f) : new Color(0.05f, 0.06f, 0.1f, 0.75f));
                Panel(new Rect(r.x, r.y, 6, r.height), p.cls.color);
                GUI.Label(new Rect(r.x + 14, r.y + 4, r.width - 20, 26), p.displayName + "  Nv " + p.level, sSmall);
                Bar(new Rect(r.x + 14, r.y + 36, r.width - 26, 14), p.hp / p.maxHp, new Color(0.35f, 0.85f, 0.45f));
                Bar(new Rect(r.x + 14, r.y + 56, r.width - 26, 10), p.mp / Mathf.Max(1f, p.maxMp), new Color(0.35f, 0.55f, 0.95f));
                if (p.dead) GUI.Label(r, "K.O.", sCenter);
                if (p.skillPoints > 0 && Mathf.Repeat(Time.time, 1f) < 0.6f)
                    GUI.Label(new Rect(r.x + r.width - 90, r.y + 2, 90, 26), "SKILL +", sSmall);
            }

            // Suivi de la quête principale en cours
            float ty = 108;
            foreach (var q in Database.Quests)
            {
                if (g.St(q.id) != 1) continue;
                var r = new Rect(12, ty, 420, 52);
                Panel(r, new Color(0.03f, 0.04f, 0.08f, 0.6f));
                GUI.Label(new Rect(r.x + 10, r.y + 2, r.width - 20, 26), (q.main ? "★ " : "• ") + q.title + g.Progress(q), sSmall);
                GUI.Label(new Rect(r.x + 10, r.y + 26, r.width - 20, 26), q.summary, sSmall);
                ty += 58;
                if (ty > 300) break;
            }

            DrawButton(rMenu, "Menu", new Color(0.5f, 0.5f, 0.6f));
            DrawButton(rSwitch, "Héros", new Color(0.5f, 0.5f, 0.6f));
            GUI.Label(new Rect(vw - 232, 234, 220, 30), World.map != null ? World.map.name : "", sSmall);
            GUI.Label(new Rect(vw - 232, 260, 220, 30), g.gold + " or", sSmall);

            if (L != null)
            {
                for (int i = 0; i < 3 && i < L.cls.skills.Length; i++)
                {
                    var sk = L.cls.skills[i];
                    bool passive = sk.kind == SkillKind.Passive;
                    float left = L.cdReady[i] - Time.time;
                    float cd = passive || sk.cooldown <= 0f ? 0f : Mathf.Clamp01(left / sk.cooldown);
                    string label = sk.name + (passive ? "\n(passif)" : "\n" + sk.mp + " PM");
                    DrawButton(rSkill[i], label, L.cls.color, cd, passive || L.mp < sk.mp);
                }
            }
            DrawButton(rAttack, "Attaque", new Color(0.9f, 0.4f, 0.3f));
            DrawButton(rPotion, "Soin\nx" + g.Count("potion_soin"), new Color(0.9f, 0.3f, 0.3f), 0f, g.Count("potion_soin") == 0);
            DrawButton(rMana, "Mana\nx" + g.Count("potion_mana"), new Color(0.3f, 0.5f, 0.95f), 0f, g.Count("potion_mana") == 0);

            // Bandeau de la cible en haut au centre : nom, niveau, PV
            if (L != null && L.target != null && !L.target.dead && L.target.mob != null)
            {
                var t = L.target;
                var br = new Rect(vw * 0.5f - 230, 10, 460, 70);
                Panel(br, new Color(0.02f, 0.03f, 0.06f, 0.75f));
                GUI.Label(new Rect(br.x, br.y + 2, br.width, 34), t.mob.name, sCenter);
                GUI.Label(new Rect(br.x + 14, br.y + 38, 80, 26), "NV." + t.mob.level, sSmall);
                Bar(new Rect(br.x + 90, br.y + 44, br.width - 110, 14), t.hp / t.maxHp, new Color(0.35f, 0.85f, 0.45f));
            }

            // Mini-carte
            if (World.MiniMap != null)
            {
                Panel(new Rect(rMini.x - 4, rMini.y - 4, rMini.width + 8, rMini.height + 8), new Color(0, 0, 0, 0.6f));
                float sc = Mathf.Min(rMini.width / World.W, rMini.height / World.H);
                var mr = new Rect(rMini.x, rMini.y, World.W * sc, World.H * sc);
                GUI.DrawTexture(mr, World.MiniMap);
                foreach (var m in g.mobs)
                    if (!m.dead) Panel(new Rect(mr.x + m.Pos.x * sc - 2, mr.y + (World.H - 1 - m.Pos.y) * sc - 2, 4, 4), m.mob.boss ? new Color(1f, 0.3f, 0.9f) : new Color(1f, 0.3f, 0.3f));
                foreach (var n in g.npcs)
                    Panel(new Rect(mr.x + n.Pos.x * sc - 2, mr.y + (World.H - 1 - n.Pos.y) * sc - 2, 4, 4), new Color(1f, 0.85f, 0.2f));
                if (L != null) Panel(new Rect(mr.x + L.Pos.x * sc - 3, mr.y + (World.H - 1 - L.Pos.y) * sc - 3, 6, 6), Color.white);
            }

            // Croix directionnelle fixe
            Panel(new Rect(dpad.x - 34, dpad.y - DpadR, 68, DpadR * 2), new Color(1f, 1f, 1f, 0.10f));
            Panel(new Rect(dpad.x - DpadR, dpad.y - 34, DpadR * 2, 68), new Color(1f, 1f, 1f, 0.10f));
            GUI.Label(new Rect(dpad.x - 20, dpad.y - DpadR + 4, 40, 40), "▲", sCenter);
            GUI.Label(new Rect(dpad.x - 20, dpad.y + DpadR - 44, 40, 40), "▼", sCenter);
            GUI.Label(new Rect(dpad.x - DpadR + 4, dpad.y - 20, 40, 40), "◀", sCenter);
            GUI.Label(new Rect(dpad.x + DpadR - 44, dpad.y - 20, 40, 40), "▶", sCenter);
            if (g.NearestNpc(1.7f) != null) DrawButton(rTalk, "Parler", new Color(0.95f, 0.8f, 0.3f));

            if (joyId != int.MinValue)
            {
                Vector2 k = joyOrigin + Vector2.ClampMagnitude(joyPos - joyOrigin, DpadR * 0.6f);
                Panel(new Rect(k.x - 24, k.y - 24, 48, 48), new Color(0.6f, 1f, 1f, 0.35f));
            }
        }

        void DrawDialogue()
        {
            if (choiceOpts != null)
            {
                float h = 90 + choiceOpts.Length * 72;
                var r = new Rect(vw * 0.5f - 360, VH * 0.5f - h * 0.5f, 720, h);
                Panel(r, new Color(0.04f, 0.05f, 0.1f, 0.95f));
                GUI.Label(new Rect(r.x, r.y + 14, r.width, 40), choiceTitle, sCenter);
                for (int i = 0; i < choiceOpts.Length; i++)
                {
                    if (GUI.Button(new Rect(r.x + 40, r.y + 70 + i * 72, r.width - 80, 60), choiceOpts[i], sBtn))
                    {
                        var cb = onChoice;
                        choiceOpts = null;
                        onChoice = null;
                        SyncModal();
                        if (cb != null) cb(i);
                        return;
                    }
                }
                return;
            }
            if (lines.Count == 0) return;
            var box = new Rect(0, VH - 240, vw, 240);
            Panel(box, new Color(0.86f, 0.77f, 0.58f, 0.97f));
            Panel(new Rect(box.x, box.y, box.width, 6), new Color(0.55f, 0.40f, 0.22f));
            GUI.Label(new Rect(box.x + 40, box.y + 16, box.width - 80, 40), speaker, sParchName);
            Panel(new Rect(box.x + 40, box.y + 58, 420, 3), new Color(0.42f, 0.26f, 0.12f, 0.8f));
            GUI.Label(new Rect(box.x + 40, box.y + 72, box.width - 80, 130), lines.Peek(), sParch);
            GUI.Label(new Rect(box.x + box.width - 320, box.y + box.height - 38, 300, 30), "Touchez pour continuer ▸", sParch);
        }

        // ------------------------------------------------------------------ menus

        void DrawMenu()
        {
            Panel(new Rect(0, 0, vw, VH), new Color(0.02f, 0.03f, 0.06f, 0.96f));
            float tw = Mathf.Min(190f, (vw - 220f) / Tabs.Length);
            for (int i = 0; i < Tabs.Length; i++)
            {
                var r = new Rect(20 + i * (tw + 6), 16, tw, 54);
                if (i == menuTab) Panel(new Rect(r.x, r.y + r.height, r.width, 4), new Color(0.95f, 0.8f, 0.45f));
                if (GUI.Button(r, Tabs[i], sBtn)) { menuTab = i; scroll = Vector2.zero; }
            }
            if (GUI.Button(new Rect(vw - 180, 16, 160, 54), "Retour", sBtn)) { CloseOverlay(); return; }

            bool perHero = menuTab <= 2 || menuTab == 3;
            if (perHero)
            {
                for (int i = 0; i < g.party.Count; i++)
                {
                    var p = g.party[i];
                    var r = new Rect(20 + i * 220, 88, 210, 50);
                    if (i == menuHero) Panel(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), p.cls.color);
                    if (GUI.Button(r, p.displayName + (p.skillPoints > 0 ? " (+" + p.skillPoints + ")" : ""), sBtn)) menuHero = i;
                }
            }
            menuHero = Mathf.Clamp(menuHero, 0, g.party.Count - 1);
            var h = g.party[menuHero];
            var area = new Rect(20, 150, vw - 40, VH - 170);

            switch (menuTab)
            {
                case 0: DrawStatus(h, area); break;
                case 1: DrawSkills(h, area); break;
                case 2: DrawEquip(h, area); break;
                case 3: DrawBag(h, area); break;
                case 4: DrawQuests(area); break;
                case 5: DrawSystem(area); break;
            }
        }

        void DrawStatus(Actor h, Rect a)
        {
            string t = h.displayName + " — " + h.cls.name + " (" + h.cls.role + ")\n\n"
                + "Niveau " + h.level + "    XP " + h.xp + " / " + Game.XpNeed(h.level) + "\n"
                + "PV " + Mathf.CeilToInt(h.hp) + " / " + Mathf.RoundToInt(h.maxHp) + "    PM " + Mathf.FloorToInt(h.mp) + " / " + Mathf.RoundToInt(h.maxMp) + "\n"
                + "Attaque " + Mathf.RoundToInt(h.atk) + "    Défense " + Mathf.RoundToInt(h.def) + "    Critique " + Mathf.RoundToInt(h.crit * 100f) + " %\n"
                + "Points de compétence : " + h.skillPoints + "\n\n"
                + "Or du groupe : " + g.gold;
            GUI.Label(a, t, sText);
        }

        void DrawSkills(Actor h, Rect a)
        {
            GUI.Label(new Rect(a.x, a.y, a.width, 30), "Points à répartir : " + h.skillPoints + "   (niveau max 5 ; le réglage IA s'applique quand vous ne contrôlez pas ce héros)", sSmall);
            for (int i = 0; i < h.cls.skills.Length; i++)
            {
                var sk = h.cls.skills[i];
                var r = new Rect(a.x, a.y + 40 + i * 120, a.width, 110);
                Panel(r, new Color(0.08f, 0.09f, 0.14f, 0.9f));
                GUI.Label(new Rect(r.x + 16, r.y + 8, r.width - 460, 32), sk.name + "  —  niveau " + h.skillLv[i], sText);
                string info = sk.desc + (sk.kind == SkillKind.Passive ? "" : "   (" + sk.mp + " PM, recharge " + sk.cooldown + " s)");
                GUI.Label(new Rect(r.x + 16, r.y + 44, r.width - 460, 60), info, sSmall);
                if (h.skillPoints > 0 && h.skillLv[i] < 5)
                {
                    if (GUI.Button(new Rect(r.xMax - 430, r.y + 25, 170, 60), "Apprendre +", sBtn))
                    {
                        h.skillLv[i]++;
                        h.skillPoints--;
                        h.Recompute(false);
                    }
                }
                if (sk.kind != SkillKind.Passive)
                {
                    if (GUI.Button(new Rect(r.xMax - 240, r.y + 25, 220, 60), "IA : " + AiNames[h.aiMode[i]], sBtn))
                        h.aiMode[i] = (h.aiMode[i] + 1) % 3;
                }
            }
        }

        void DrawEquip(Actor h, Rect a)
        {
            var w = Database.Item(h.weaponId);
            var ar = Database.Item(h.armorId);
            GUI.Label(new Rect(a.x, a.y, 600, 34), "Arme : " + (w != null ? w.name + " (" + w.desc + ")" : "—"), sText);
            if (w != null && GUI.Button(new Rect(a.x + 640, a.y, 160, 44), "Retirer", sBtn)) g.Unequip(h, true);
            GUI.Label(new Rect(a.x, a.y + 56, 600, 34), "Armure : " + (ar != null ? ar.name + " (" + ar.desc + ")" : "—"), sText);
            if (ar != null && GUI.Button(new Rect(a.x + 640, a.y + 56, 160, 44), "Retirer", sBtn)) g.Unequip(h, false);

            GUI.Label(new Rect(a.x, a.y + 130, a.width, 30), "Dans le sac :", sSmall);
            float y = a.y + 166;
            bool any = false;
            foreach (var kv in new List<KeyValuePair<string, int>>(g.inv))
            {
                var d = Database.Item(kv.Key);
                if (d == null || (d.kind != ItemKind.Weapon && d.kind != ItemKind.Armor)) continue;
                any = true;
                GUI.Label(new Rect(a.x, y + 8, 620, 34), d.name + " x" + kv.Value + "  — " + d.desc, sText);
                if (GUI.Button(new Rect(a.x + 640, y, 160, 48), "Équiper", sBtn)) g.UseItemOn(kv.Key, h);
                y += 60;
            }
            if (!any) GUI.Label(new Rect(a.x, y, a.width, 34), "Aucun équipement de rechange.", sSmall);
        }

        void DrawBag(Actor h, Rect a)
        {
            GUI.Label(new Rect(a.x, a.y, a.width, 30), "Objets à utiliser sur " + h.displayName + "   —   " + g.gold + " or", sSmall);
            float y = a.y + 40;
            foreach (var kv in new List<KeyValuePair<string, int>>(g.inv))
            {
                var d = Database.Item(kv.Key);
                if (d == null) continue;
                GUI.Label(new Rect(a.x, y + 8, 760, 34), d.name + " x" + kv.Value + "  — " + d.desc, sText);
                if (d.kind == ItemKind.Potion && GUI.Button(new Rect(a.x + 780, y, 170, 48), "Utiliser", sBtn)) g.UseItemOn(kv.Key, h);
                y += 58;
            }
        }

        void DrawQuests(Rect a)
        {
            scroll = GUI.BeginScrollView(a, scroll, new Rect(0, 0, a.width - 30, 60 + Database.Quests.Count * 110));
            float y = 0;
            for (int pass = 1; pass <= 2; pass++)
            {
                GUI.Label(new Rect(0, y, 600, 34), pass == 1 ? "En cours" : "Terminées", sText);
                y += 40;
                foreach (var q in Database.Quests)
                {
                    if (g.St(q.id) != pass) continue;
                    GUI.Label(new Rect(16, y, a.width - 60, 30), (q.main ? "★ " : "• ") + q.title + (pass == 1 ? g.Progress(q) : ""), sText);
                    if (pass == 1) GUI.Label(new Rect(16, y + 32, a.width - 60, 30), q.summary, sSmall);
                    y += pass == 1 ? 70 : 40;
                }
                y += 20;
            }
            GUI.EndScrollView();
        }

        void DrawSystem(Rect a)
        {
            if (GUI.Button(new Rect(a.x, a.y, 340, 64), "Sauvegarder", sBtn))
            {
                g.Save();
                Toast("Partie sauvegardée");
            }
            GUI.Label(new Rect(a.x, a.y + 90, a.width, 120),
                "La partie se sauvegarde aussi quand vous vous reposez à l'auberge.\n"
                + "Version de travail : village de Brumeval et Lisière des Saules. Le Marais des Lanternes, la Crypte et le prologue arrivent dans les prochaines versions.", sSmall);
        }

        void DrawShop()
        {
            Panel(new Rect(0, 0, vw, VH), new Color(0.02f, 0.03f, 0.06f, 0.96f));
            GUI.Label(new Rect(20, 20, 700, 50), "Échoppe d'Ysolde   —   " + g.gold + " or", sText);
            if (GUI.Button(new Rect(vw - 180, 16, 160, 54), "Retour", sBtn)) { CloseOverlay(); return; }

            float colW = (vw - 60) * 0.5f;
            GUI.Label(new Rect(20, 90, colW, 34), "Acheter", sText);
            float y = 130;
            foreach (var id in Database.Shop)
            {
                var d = Database.Item(id);
                GUI.Label(new Rect(20, y + 8, colW - 190, 34), d.name + " — " + d.price + " or", sText);
                if (GUI.Button(new Rect(20 + colW - 170, y, 160, 48), "Acheter", sBtn)) g.Buy(id);
                y += 60;
            }

            float x2 = 40 + colW;
            GUI.Label(new Rect(x2, 90, colW, 34), "Vendre", sText);
            y = 130;
            foreach (var kv in new List<KeyValuePair<string, int>>(g.inv))
            {
                var d = Database.Item(kv.Key);
                if (d == null || d.kind == ItemKind.Quest || d.kind == ItemKind.Key) continue;
                GUI.Label(new Rect(x2, y + 8, colW - 190, 34), d.name + " x" + kv.Value + " — " + Game.SellPrice(d) + " or", sText);
                if (GUI.Button(new Rect(x2 + colW - 170, y, 160, 48), "Vendre", sBtn)) g.Sell(kv.Key);
                y += 60;
            }
        }
    }
}

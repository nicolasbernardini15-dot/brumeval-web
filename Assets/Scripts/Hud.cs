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
    public class Hud : MonoBehaviour
    {
        public Vector2 joy;
        // Dernière direction connue de la manette. Les boutons sont lus avant la manette dans Tick : au moment où un
        // bouton de mobilité est touché, « joy » de cette image n'est pas encore calculé, « joyAim » si.
        public Vector2 joyAim;
        public bool attackHeld;

        enum Mode { Title, ClassPick, Play, Menu, Shop, Options, ChapterEnd }
        Mode mode = Mode.Title;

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
        const int TabSkills = 1, TabQuests = 4;
        const float TalkFoeRange = 3f;         // un ennemi à moins de 3 cases : le bouton Attaque attaque, il ne parle pas
        // --- Menu Compétences
        const float SkRowH = 76f, SkCardH = 84f, SkBtnH = 64f;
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

        static readonly string[] Tabs = { "Statut", "Compétences", "Équipement", "Sac", "Quêtes", "Options" };
        // Partie de la feuille du héros montrée dans les portraits : tête et épaules de la pose de face (case haut-gauche).
        static readonly Rect FaceCrop = new Rect(0.11f, 0.71f, 0.28f, 0.28f);
        static readonly Rect FaceFull = new Rect(0f, 0.5f, 0.5f, 0.5f);
        static readonly Color Gold = new Color(0.96f, 0.82f, 0.45f);
        static readonly Color HpColor = new Color(0.35f, 0.85f, 0.45f);
        static readonly Color MpColor = new Color(0.35f, 0.55f, 0.95f);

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
        Rect rAttack, rDodge, rPotion, rMana, rMenu, rSwitch, rMini, rQuest;
        readonly Rect[] rSkill = new Rect[3];
        readonly Rect[] rPortrait = new Rect[3];
        float topY = 86f;               // hauteur du bandeau de cible / barre de boss
        float bandBottom = 86f;         // bas de ce bandeau quand il est affiché (les notifications se rangent dessous)
        bool pAttack, pDodge, pPotion, pMana, pMenu, pSwitch;
        readonly bool[] pSkill = new bool[3];
        bool npcNear, talkMode;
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
        readonly List<string> tmpKeys = new List<string>();
        // Menu Compétences : héros affiché, emplacement choisi, compétence montrée dans la fiche
        Actor skHero;
        int skSlot = Database.SlotSkill1, skSel = -1;
        // Textes de la fiche, refaits seulement quand ce qu'ils montrent change
        Actor fHero;
        int fIdx = -1, fLv, fXp, fAtk, fLevel;
        string fLevelText = "", fXpText = "", fBody = "", fCost = "", fNext = "", fP5 = "", fP10 = "";

        // Boutons de menu : ils suivent les mêmes touchers que le jeu (InputBridge), pas les clics simulés par Unity.
        // Un bouton se déclenche quand le doigt se pose ET se relève dessus, sur le même écran (« epoch » inchangé).
        int uiId = NoPointer;
        Vector2 uiStart, uiPos;
        bool uiDown, uiReleased, clickUsed;
        int epoch, pressEpoch = -1;
        Vector2 guiOffset;              // décalage des boutons dessinés dans une liste défilante
        bool clipOn;                    // dans une liste : seuls les boutons visibles répondent

        // Choix du héros
        int pickIdx, pickPrev = -1, pickDir = 1;    // héros montré, héros qui sort, sens du passage
        float pickT = 1f;                           // avancement du passage (0 à 1)
        float pickTime, pickPrevTime;               // temps écoulé depuis l'arrivée du héros (pivot, respiration, barres)
        float[] pickBar, pickMed;                   // barres de caractéristiques (classe x 4), taille des médaillons
        string[] pickNum;                           // valeurs affichées au bout des barres
        int[] pickNameSize;
        Texture2D[] pickTex;
        Texture texPickBg;                          // carte floutée (ou la carte d'origine)

        // Fondu, carton de chapitre, fin de chapitre
        float fadeA;
        string cardSmall = "", cardBig = "";
        float cardStart = -100f, cardDur = 1f;
        bool endPending;
        readonly string[] endValues = { "", "", "", "" };
        static readonly string[] EndLabels = { "Temps de jeu", "Niveau du héros", "Monstres vaincus", "Quêtes terminées" };

        // Textes mis en cache
        readonly Txt[] tName = { new Txt(), new Txt(), new Txt() };
        readonly Txt[] tHp = { new Txt(), new Txt(), new Txt() };
        readonly Txt[] tMp = { new Txt(), new Txt(), new Txt() };
        // Boutons de la barre de combat : compétence 1, compétence 2, emplacement doré, mobilité
        readonly Txt[] tCost = { new Txt(), new Txt(), new Txt(), new Txt() };
        readonly Txt[] tCd = { new Txt(), new Txt(), new Txt(), new Txt() };
        readonly Txt tPotion = new Txt(), tMana = new Txt(), tGold = new Txt(), tTarget = new Txt(), tBossHp = new Txt();
        readonly Txt tVolMusic = new Txt(), tVolSfx = new Txt();

        // Styles et textures
        GUIStyle sTitle, sText, sTextMid, sSmall, sTiny, sCenter, sCenterSmall, sBig, sBarNum, sDisc, sDiscBig, sLine, sSkill;
        GUIStyle sBtn, sBtnBig, sTab, sParch, sParchName, sBossName, sNote, sValue;
        GUIStyle sPickName, sPickSkill, sPickDesc, sPickNum;
        GUIStyle sSkName, sSkInfo, sSkTag, sSkLv;
        GUIStyle bxPanel, bxDark, bxGold, bxParch;
        Texture2D texDisc, texRing, texGlow, texDiamond, texTitle, texEnd;
        readonly Texture2D[] texArrows = new Texture2D[Art.ArrowSteps];
        bool stylesReady;

        Game g { get { return Game.I; } }

        public bool InDialogue { get { return lines.Count > 0 || choiceOpts != null; } }
        public bool IntroPlaying { get { return introPlaying && InDialogue; } }
        public bool CardShowing { get { return Time.unscaledTime < cardStart + cardDur; } }
        static bool IsPortrait { get { return Screen.height > Screen.width; } }

        /// Vrai quand le gros bouton Attaque sert à parler : un PNJ est à portée de voix et aucun ennemi n'est proche.
        public bool TalkMode { get { return talkMode; } }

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
        public void Tip(string t) { AddNote("Astuce — " + t, TipLife, true); }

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
                "Au bord de la forêt des Saules, un village vit sous la brume depuis toujours.",
                "Chaque hiver, deux jeunes passent la Veille : une nuit de garde au phare-lanterne. Cette année, c'est votre tour.",
                "Mais ce matin, la lanterne s'est éteinte. Seule.",
                "Maëlle l'Ancienne vous attend au nord-ouest du village. Suivez la flèche dorée et parlez-lui."
            }, () => { introPlaying = false; g.RefreshMarkers(); });
        }

        public void OpenMenu() { OpenMenu(-1); }

        public void OpenMenu(int tab)
        {
            if (Time.frameCount == menuClosedFrame) return;      // la touche qui vient de fermer le menu ne le rouvre pas
            SetMode(Mode.Menu);
            if (tab >= 0) menuTab = tab;
            menuHero = Mathf.Clamp(g.leaderIdx, 0, Mathf.Max(0, g.party.Count - 1));
            ResetList();
            joyId = NoPointer;
        }

        public void OpenShop()
        {
            SetMode(Mode.Shop);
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
            introPlaying = false;
            endPending = false;
            questLine = "";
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
            int total = Mathf.FloorToInt(g.playTime);
            int h = total / 3600, m = (total / 60) % 60, sec = total % 60;
            endValues[0] = h > 0 ? h + " h " + m.ToString("00") + " min" : m + " min " + sec.ToString("00") + " s";
            endValues[1] = g.party.Count > 0 ? g.party[0].level.ToString() : "-";
            endValues[2] = g.kills.ToString();
            endValues[3] = g.QuestsDone() + " / " + Database.Quests.Count;
            SetMode(Mode.ChapterEnd);
            endPending = false;
            yield return Fade(0f);
        }

        /// Change d'écran. Un toucher commencé sur l'écran précédent ne clique rien sur le nouveau.
        void SetMode(Mode m)
        {
            mode = m;
            epoch++;
        }

        void CloseOverlay()
        {
            SetMode(Mode.Play);
            menuClosedFrame = Time.frameCount;
            nextQuestRefresh = 0f;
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
            if (lines.Count > 0) lines.Dequeue();
            typed = 0f;
            epoch++;
            if (lines.Count > 0) return;
            var cb = onDialogueDone;
            onDialogueDone = null;
            if (cb != null) cb();
        }

        bool LineDone { get { return lines.Count == 0 || typed >= lines.Peek().Length; } }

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
            for (int i = 0; i < 3; i++) rPortrait[i] = new Rect(10 + i * 178, 8, 172, 72);
            rQuest = new Rect(10, 88, 360, 44);
            rMenu = new Rect(vw - 126, 8, 116, 60);
            rSwitch = new Rect(vw - 250, 8, 116, 60);
            rMini = new Rect(vw - 210, 76, 200, 112);

            // Pouce droit : l'attaque, la plus grosse, et autour d'elle la mobilité, les deux compétences et,
            // le plus loin du pouce (pas d'appui par erreur), l'emplacement doré de l'ultime.
            var a = new Vector2(vw - 108, VH - 132);
            rAttack = Around(a, 136);
            rDodge = Around(a + new Vector2(-141, 51), 84);
            rSkill[0] = Around(a + new Vector2(-158, -64), 92);
            rSkill[1] = Around(a + new Vector2(-85, -147), 92);
            rSkill[2] = Around(a + new Vector2(24, -168), 92);

            rPotion = new Rect(vw * 0.5f - 90, VH - 96, 82, 82);
            rMana = new Rect(vw * 0.5f + 8, VH - 96, 82, 82);
            joyHome = new Vector2(44 + JoyR, VH - 44 - JoyR);
            // Sur un écran étroit (4:3), le bandeau du haut passe sous le suivi de quête.
            topY = vw >= 1180f ? 86f : 140f;
        }

        int PortraitAt(Vector2 q)
        {
            for (int i = 0; i < g.party.Count && i < 3; i++)
                if (rPortrait[i].Contains(q)) return i;
            return -1;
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
            pAttack = pDodge = pPotion = pMana = pMenu = pSwitch = false;
            pSkill[0] = pSkill[1] = pSkill[2] = false;
            if (g == null) return;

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
            if (mode == Mode.Menu || mode == Mode.Shop || mode == Mode.Options)
            {
                joyId = NoPointer;
                TickScroll();
                if (InputBridge.Down(GKey.Menu))
                {
                    if (mode == Mode.Options) SetMode(Mode.Title);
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

            npcNear = g.TalkTarget() != null;
            // Près d'un PNJ, le bouton Attaque devient « Parler », sauf si un ennemi est tout près (priorité au combat).
            talkMode = npcNear && !g.FoeNear(TalkFoeRange);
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
                if (p.began)
                {
                    int hero = PortraitAt(q);
                    if (hero >= 0) { g.Sfx("ui"); g.SetLeader(hero); continue; }
                    if (Grow(rMenu, 6f).Contains(q)) { g.Sfx("ui"); OpenMenu(); return; }
                    if (Grow(rSwitch, 6f).Contains(q)) { g.Sfx("ui"); g.CycleLeader(); continue; }
                    if (questLine.Length > 0 && rQuest.Contains(q)) { g.Sfx("ui"); OpenMenu(TabQuests); return; }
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
                    // Le gros bouton parle quand un PNJ est à portée (voir talkMode) ; sinon il attaque (plus bas).
                    if (talkMode && InDisc(rAttack, q)) { g.Sfx("ui"); g.TryTalk(); joyId = NoPointer; return; }
                    // Tap très bref (posé et levé dans la même image, fréquent sur iPhone) : le coup part quand même.
                    if (InDisc(rAttack, q)) { attackHeld = true; pAttack = true; if (p.ended) continue; }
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
                if (p.ended) continue;
                // Doigt posé : on allume le bouton qu'il couvre ; l'attaque reste active tant qu'on la maintient.
                if (InDisc(rAttack, q)) { attackHeld = !talkMode; pAttack = true; }
                else if (InDisc(rDodge, q)) pDodge = true;
                else if (InDisc(rPotion, q)) pPotion = true;
                else if (InDisc(rMana, q)) pMana = true;
                else if (rMenu.Contains(q)) pMenu = true;
                else if (rSwitch.Contains(q)) pSwitch = true;
                else
                {
                    for (int i = 0; i < 3; i++) if (InDisc(rSkill[i], q)) pSkill[i] = true;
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
                questLine = q.title + g.Progress(q);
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
            texEnd = Art.Texture("carte_lisiere");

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
            sk.hudSize = longest <= perLine ? 15 : Mathf.Max(11, Mathf.FloorToInt(15f * perLine / longest));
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

            float bw = 360f, x = vw * 0.5f - bw * 0.5f, y = 310f;
            if (g.HasSave)
            {
                if (Btn(new Rect(x, y, bw, 72), "Continuer")) g.ContinueGame();
                y += 86f;
            }
            if (Btn(new Rect(x, y, bw, 72), "Nouvelle partie")) OpenClassPick();
            y += 86f;
            if (Btn(new Rect(x, y, bw, 72), "Options")) SetMode(Mode.Options);

            // L'aide clavier n'a de sens que sur ordinateur.
            if (!Application.isMobilePlatform)
                GUI.Label(new Rect(20, VH - 64, vw - 40, 28), "Clavier : ZQSD ou flèches · Espace attaque · Maj mobilité · 1-2 compétences · 3 ultime · R potion · E parler · Tab héros · Échap menu", sCenterSmall);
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
            else if (InputBridge.Down(GKey.Menu)) SetMode(Mode.Title);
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

            if (Btn(new Rect(16, 14, 150, 60), "Retour")) SetMode(Mode.Title);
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
                GUI.DrawTextureWithTexCoords(r, tex, PickCells[step % PickCells.Length]);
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
                Box(rQuest, bxPanel);
                Tint(texDiamond, new Rect(rQuest.x + 10, rQuest.y + 12, 20, 20), questMain ? Gold : new Color(0.7f, 0.75f, 0.85f));
                GUI.Label(new Rect(rQuest.x + 36, rQuest.y, rQuest.width - 44, rQuest.height), questLine, sLine);
            }

            DrawSmallButton(rMenu, "Menu", pMenu);
            // Une compétence débloquée pas encore regardée : le bouton Menu clignote en doré.
            if (AnyUnseen() && Mathf.Repeat(Time.unscaledTime, 1f) < 0.6f) Box(rMenu, bxGold);
            DrawSmallButton(rSwitch, "Héros", pSwitch);
            DrawMiniMap(L);
            bandBottom = topY;
            DrawTargetBar(L);

            // Pendant un dialogue ou un choix, les commandes sont rangées : rien ne transparaît sous le parchemin.
            if (InDialogue) return;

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
            // Gros bouton : « Attaque », ou « Parler » (doré) quand un PNJ est à portée et qu'aucun ennemi n'est proche.
            if (talkMode)
            {
                Disc(rAttack, Gold, pAttack, false, 0f);
                Tint(texRing, Scaled(rAttack, 1.06f + 0.03f * Mathf.Sin(Time.unscaledTime * 5f)), Gold);
                Shadow(rAttack, "Parler", sDiscBig);
            }
            else
            {
                Disc(rAttack, new Color(0.95f, 0.4f, 0.3f), pAttack, L != null && L.dead, 0f);
                Shadow(rAttack, "Attaque", sDiscBig);
            }

            // Potions
            int nSoin = g.Count("potion_soin"), nMana = g.Count("potion_mana");
            Disc(rPotion, new Color(0.9f, 0.3f, 0.35f), pPotion && nSoin > 0, nSoin == 0, 0f);
            Shadow(new Rect(rPotion.x, rPotion.y + 14, rPotion.width, 26), "Soin", sDisc);
            GUI.Label(new Rect(rPotion.x, rPotion.y + 42, rPotion.width, 22), tPotion.Of(null, nSoin, "", "x", ""), sBarNum);
            Disc(rMana, new Color(0.3f, 0.5f, 0.95f), pMana && nMana > 0, nMana == 0, 0f);
            Shadow(new Rect(rMana.x, rMana.y + 14, rMana.width, 26), "Mana", sDisc);
            GUI.Label(new Rect(rMana.x, rMana.y + 42, rMana.width, 22), tMana.Of(null, nMana, "", "x", ""), sBarNum);
        }

        bool AnyUnseen()
        {
            var party = g.party;
            for (int i = 0; i < party.Count; i++) if (party[i].HasUnseen) return true;
            return false;
        }

        /// Bouton rond d'un emplacement de la barre de combat. Recharge simple : remplissage sombre et secondes
        /// restantes. Plusieurs charges (Bond, Esquive au palier 5) : une pastille par charge et un anneau doré qui
        /// monte pendant qu'une charge revient. Ultime : contour doré, anneau de recharge doré, et le bouton pulse
        /// lentement quand il est prêt. « cache » : numéro des textes mis en cache pour ce bouton.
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
            Color col = slot == Database.SlotMove && sk.kind == SkillKind.Dodge ? new Color(0.55f, 0.8f, 0.95f) : L.cls.color;
            Disc(r, col, pressed && !disabled, disabled, empty ? 1f - prog : 0f);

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

            if (sk.hudLabel == null) SkillLabel(sk);
            sSkill.fontSize = sk.hudSize;
            Shadow(new Rect(r.x + 6, r.y + 12, r.width - 12, r.height - 36), sk.hudLabel, sSkill);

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

            // Sous le nom : le coût en PM, ou « Ultime ».
            var old = GUI.color;
            var line = new Rect(r.x, r.yMax - 30, r.width, 20);
            if (ult)
            {
                GUI.color = Gold;
                GUI.Label(line, "Ultime", sBarNum);
            }
            else if (cost > 0f)
            {
                GUI.color = new Color(0.65f, 0.8f, 1f);
                GUI.Label(line, tCost[cache].Of(sk, Mathf.RoundToInt(cost), "", "", " PM"), sBarNum);
            }
            GUI.color = old;
        }

        void DrawSmallButton(Rect r, string label, bool pressed)
        {
            if (pressed) r = Scaled(r, 0.94f);
            Box(r, bxPanel);
            if (pressed) Panel(new Rect(r.x + 6, r.y + 6, r.width - 12, r.height - 12), new Color(1f, 1f, 1f, 0.25f));
            GUI.Label(r, label, sCenter);
        }

        void DrawPortrait(int i, Actor p, Rect r)
        {
            Box(r, bxPanel);
            if (i == g.leaderIdx) Box(r, bxGold);              // contour doré : le héros que l'on contrôle
            Panel(new Rect(r.x + 7, r.y + 10, 4, r.height - 20), p.cls.color);

            var fr = new Rect(r.x + 15, r.y + 10, 52, 52);
            var old = GUI.color;
            if (p.face != null)
            {
                if (p.dead) GUI.color = new Color(0.45f, 0.45f, 0.5f, 0.9f);
                GUI.DrawTextureWithTexCoords(fr, p.face, FaceCrop);
                GUI.color = old;
            }
            else Tint(texDisc, fr, p.cls.color);
            if (p.dead) Shadow(fr, "K.O.", sBarNum);
            else if (p.HasUnseen && Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f)
            {
                // Nouvelle compétence à regarder dans le menu : pastille dorée qui clignote.
                var dot = new Rect(fr.xMax - 16, fr.y - 4, 22, 22);
                Tint(texDisc, dot, Gold);
                GUI.color = Color.black;
                GUI.Label(dot, "+", sBarNum);
                GUI.color = old;
            }

            float x = r.x + 73f, w = r.xMax - 8f - x;
            GUI.Label(new Rect(x, r.y + 5, w, 22), tName[i].Of(p, p.level, p.displayName, " Nv ", ""), sTiny);
            var hpR = new Rect(x, r.y + 29, w, 17);
            Bar(hpR, p.hp / Mathf.Max(1f, p.maxHp), HpColor);
            Shadow(hpR, tHp[i].Pair(Mathf.CeilToInt(Mathf.Max(0f, p.hp)), Mathf.RoundToInt(p.maxHp)), sBarNum);
            var mpR = new Rect(x, r.y + 49, w, 15);
            Bar(mpR, p.mp / Mathf.Max(1f, p.maxMp), MpColor);
            Shadow(mpR, tMp[i].Pair(Mathf.FloorToInt(p.mp), Mathf.RoundToInt(p.maxMp)), sBarNum);
        }

        void DrawMiniMap(Actor L)
        {
            if (World.MiniMap == null || World.map == null) return;
            Panel(Grow(rMini, 3f), new Color(0f, 0f, 0f, 0.6f));
            float sc = Mathf.Min(rMini.width / World.W, rMini.height / World.H);
            var mr = new Rect(rMini.x, rMini.y, World.W * sc, World.H * sc);
            GUI.DrawTexture(mr, World.MiniMap);
            var mobs = g.mobs;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (!m.dead) Panel(new Rect(mr.x + m.Pos.x * sc - 2, mr.y + (World.H - 1 - m.Pos.y) * sc - 2, 4, 4), m.mob.boss ? new Color(1f, 0.3f, 0.9f) : new Color(1f, 0.3f, 0.3f));
            }
            var npcs = g.npcs;
            for (int i = 0; i < npcs.Count; i++)
                Panel(new Rect(mr.x + npcs[i].Pos.x * sc - 2, mr.y + (World.H - 1 - npcs[i].Pos.y) * sc - 2, 4, 4), new Color(1f, 0.85f, 0.2f));
            if (g.objValid && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.5f)
                Tint(texDiamond, new Rect(mr.x + g.objPos.x * sc - 6, mr.y + (World.H - 1 - g.objPos.y) * sc - 6, 12, 12), Gold);
            if (L != null) Panel(new Rect(mr.x + L.Pos.x * sc - 3, mr.y + (World.H - 1 - L.Pos.y) * sc - 3, 6, 6), Color.white);

            Shadow(new Rect(rMini.x, rMini.yMax + 4, 130, 24), World.map.name, sTiny);
            var old = GUI.color;
            GUI.color = Gold;
            sTiny.alignment = TextAnchor.MiddleRight;
            Shadow(new Rect(rMini.xMax - 90, rMini.yMax + 4, 90, 24), tGold.Of(null, g.gold, "", "", " or"), sTiny);
            sTiny.alignment = TextAnchor.MiddleLeft;
            GUI.color = old;
        }

        /// Haut de l'écran, au centre : grande barre du boss pendant son combat, sinon bandeau de la cible.
        void DrawTargetBar(Actor L)
        {
            var boss = g.bossActive;
            if (boss != null && !boss.dead)
            {
                float w = Mathf.Min(520f, vw - 440f);
                var r = new Rect(vw * 0.5f - w * 0.5f, topY, w, 66);
                Box(r, bxPanel);
                Shadow(new Rect(r.x, r.y + 3, r.width, 30), boss.mob.name, sBossName);
                var br = new Rect(r.x + 14, r.y + 36, r.width - 28, 20);
                // Phase 2 : la barre vire à l'orange et pulse.
                Color c = new Color(0.85f, 0.22f, 0.25f);
                if (boss.phase2) c = Color.Lerp(new Color(1f, 0.45f, 0.1f), new Color(1f, 0.75f, 0.2f), 0.5f + 0.5f * Mathf.Sin(Time.time * 6f));
                Bar(br, boss.hp / Mathf.Max(1f, boss.maxHp), c);
                Shadow(br, tBossHp.Pair(Mathf.CeilToInt(Mathf.Max(0f, boss.hp)), Mathf.RoundToInt(boss.maxHp)), sBarNum);
                bandBottom = r.yMax + 8f;
                return;
            }
            if (L == null || L.target == null || L.target.dead || L.target.mob == null) return;
            var t = L.target;
            var b = new Rect(vw * 0.5f - 180, topY, 360, 52);
            Box(b, bxPanel);
            sTiny.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(b.x, b.y + 4, b.width, 24), tTarget.Of(t.mob, t.mob.level, t.mob.name, "  Nv ", ""), sTiny);
            sTiny.alignment = TextAnchor.MiddleLeft;
            Bar(new Rect(b.x + 14, b.y + 31, b.width - 28, 12), t.hp / Mathf.Max(1f, t.maxHp), HpColor);
            bandBottom = b.yMax + 8f;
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
            float y0 = rMini.yMax + 50f, y1 = rPotion.y - 30f;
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
                // En jeu : tout en haut, juste sous le bandeau de cible ou de boss, dans la bande libre entre
                // le suivi de quête (à gauche) et la mini-carte (à droite).
                float left = topY > 100f ? 20f : rQuest.xMax + 10f;
                float right = rMini.x - 12f;
                w = Mathf.Min(520f, right - left);
                x = Mathf.Clamp(vw * 0.5f - w * 0.5f, left, Mathf.Max(left, right - w));
                y = bandBottom;
            }
            else
            {
                // Dans les menus : en bas, pour ne pas couvrir les onglets.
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
                float h = 84 + choiceOpts.Length * 76;
                float w = Mathf.Min(720f, vw - 40f);
                var r = new Rect(vw * 0.5f - w * 0.5f, VH * 0.5f - h * 0.5f, w, h);
                Box(r, bxDark);
                GUI.Label(new Rect(r.x, r.y + 12, r.width, 44), choiceTitle, sCenter);
                int picked = -1;
                for (int i = 0; i < choiceOpts.Length; i++)
                    if (Btn(new Rect(r.x + 30, r.y + 68 + i * 76, r.width - 60, 64), choiceOpts[i])) picked = i;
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

            // Parchemin : nom du personnage, phrase qui s'écrit lettre par lettre, flèche qui pulse quand on peut continuer.
            var box = new Rect(14, VH - 214, vw - 28, 200);
            Box(box, bxParch);
            GUI.Label(new Rect(box.x + 28, box.y + 12, box.width - 56, 36), speaker, sParchName);
            Panel(new Rect(box.x + 28, box.y + 50, Mathf.Min(420f, box.width - 56), 2), new Color(0.42f, 0.26f, 0.12f, 0.7f));

            string line = lines.Peek();
            int n = Mathf.Min(line.Length, (int)typed);
            if (n != typedN || !ReferenceEquals(line, typedSrc))
            {
                typedSrc = line;
                typedN = n;
                // Le reste de la phrase est là mais invisible : les mots ne sautent pas d'une ligne à l'autre en s'écrivant.
                typedText = n >= line.Length ? line : line.Substring(0, n) + "<color=#00000000>" + line.Substring(n) + "</color>";
            }
            GUI.Label(new Rect(box.x + 28, box.y + 60, box.width - 90, 128), typedText, sParch);

            if (n >= line.Length)
            {
                float bob = 4f * Mathf.Sin(Time.unscaledTime * 6f);
                DrawArrow(new Vector2(box.xMax - 36, box.yMax - 34 + bob), 26f, new Vector2(0f, 1f), new Color(0.42f, 0.26f, 0.12f, 0.95f));
            }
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

        // ------------------------------------------------------------------ menus

        void DrawMenu()
        {
            Panel(full, new Color(0.02f, 0.03f, 0.06f, 0.96f));
            if (g.party.Count == 0) { CloseOverlay(); return; }

            float tw = Mathf.Min(190f, (vw - 24f - 150f - 6f * Tabs.Length) / Tabs.Length);
            for (int i = 0; i < Tabs.Length; i++)
            {
                var r = new Rect(12 + i * (tw + 6), 12, tw, 58);
                if (Btn(r, Tabs[i], sTab)) { menuTab = i; ResetList(); }
                if (i == menuTab) Panel(new Rect(r.x + 8, r.yMax + 2, r.width - 16, 4), Gold);
            }
            if (Btn(new Rect(vw - 152, 12, 140, 58), "Retour")) { CloseOverlay(); return; }

            bool perHero = menuTab <= 3;
            menuHero = Mathf.Clamp(menuHero, 0, g.party.Count - 1);
            float top = 86f;
            if (perHero)
            {
                for (int i = 0; i < g.party.Count; i++)
                {
                    var p = g.party[i];
                    var r = new Rect(12 + i * 216, top, 208, 52);
                    // « (nouveau) » : ce héros a une compétence débloquée pas encore regardée.
                    if (Btn(r, menuTab == TabSkills && p.HasUnseen ? p.displayName + " (nouveau)" : p.displayName, sTab)) { menuHero = i; ResetList(); }
                    if (i == menuHero) Box(r, bxGold);
                }
                top += 64f;
            }
            var h = g.party[menuHero];
            var area = new Rect(16, top, vw - 32, VH - top - 12);

            switch (menuTab)
            {
                case 0: DrawStatus(h, area); break;
                case 1: DrawSkills(h, area); break;
                case 2: DrawEquip(h, area); break;
                case 3: DrawBag(h, area); break;
                case 4: DrawQuests(area); break;
                default: DrawOptions(area, true); break;
            }
        }

        void DrawStatus(Actor h, Rect a)
        {
            float x = a.x;
            if (h.face != null)
            {
                var pr = new Rect(a.x, a.y, 230, 230);
                Box(pr, bxDark);
                GUI.DrawTextureWithTexCoords(new Rect(pr.x + 10, pr.y + 10, 210, 210), h.face, FaceFull);
                x += 250f;
            }
            float w = a.xMax - x;
            GUI.Label(new Rect(x, a.y, w, 34), h.displayName + " — " + h.cls.name, sText);
            var old = GUI.color;
            GUI.color = Gold;
            GUI.Label(new Rect(x, a.y + 36, w, 28), h.cls.role, sSmall);
            GUI.color = old;

            int need = Game.XpNeed(h.level);
            GUI.Label(new Rect(x, a.y + 74, w, 30), "Niveau " + h.level + "   —   XP " + h.xp + " / " + need, sText);
            Bar(new Rect(x, a.y + 108, Mathf.Min(420f, w), 10), need > 0 ? (float)h.xp / need : 0f, Gold);
            string t = "PV " + Mathf.CeilToInt(h.hp) + " / " + Mathf.RoundToInt(h.maxHp) + "     PM " + Mathf.FloorToInt(h.mp) + " / " + Mathf.RoundToInt(h.maxMp) + "\n"
                + "Attaque " + Mathf.RoundToInt(h.atk) + "     Défense " + Mathf.RoundToInt(h.def) + "     Critique " + Mathf.RoundToInt(h.crit * 100f) + " %\n"
                + "Or du groupe : " + g.gold;
            GUI.Label(new Rect(x, a.y + 130, w, 130), t, sText);
            // Raccourci vers la barre de combat du héros.
            if (Btn(new Rect(x, a.y + 270, Mathf.Min(360f, w), 64), "Compétences de " + h.displayName)) { menuTab = TabSkills; ResetList(); }
        }

        /// Menu Compétences : à gauche la barre du héros (6 emplacements), au milieu les compétences que
        /// l'emplacement choisi peut recevoir, à droite la fiche de la compétence choisie. Tout se fait en
        /// touchant : un emplacement, une compétence, puis « Équiper » (ou la compétence une 2e fois).
        /// Les compagnons se règlent de la même façon, par leur onglet.
        void DrawSkills(Actor h, Rect a)
        {
            if (!ReferenceEquals(h, skHero))
            {
                skHero = h;
                skSlot = Database.SlotSkill1;
                skSel = h.bar[skSlot];
            }
            skSlot = Mathf.Clamp(skSlot, 0, Database.BarSlots - 1);
            if (skSel >= h.cls.skills.Length) skSel = -1;

            const float gap = 10f;
            float wl = Mathf.Floor(a.width * 0.30f), wm = Mathf.Floor(a.width * 0.34f);
            float wr = a.width - wl - wm - gap * 2f;
            var cl = new Rect(a.x, a.y, wl, a.height);
            var cm = new Rect(cl.xMax + gap, a.y, wm, a.height);
            var cr = new Rect(cm.xMax + gap, a.y, wr, a.height);

            // --- Colonne de gauche : la barre du héros.
            float rowGap = 4f;
            float rowH = Mathf.Min(SkRowH, (cl.height - 58f - 8f - rowGap * 5f) / Database.BarSlots);
            for (int slot = 0; slot < Database.BarSlots; slot++)
            {
                var r = new Rect(cl.x, cl.y + slot * (rowH + rowGap), cl.width, rowH);
                int idx = h.bar[slot];
                var cat = Database.SlotCat(slot);
                Box(r, bxDark);
                if (slot == skSlot) Box(r, bxGold);
                float ic = Mathf.Min(52f, rowH - 16f);
                var icon = new Rect(r.x + 10f, r.center.y - ic * 0.5f, ic, ic);
                SkillIcon(icon, h, idx >= 0 ? h.cls.skills[idx].cat : cat, idx < 0);
                float tx = icon.xMax + 10f, twd = r.xMax - 8f - tx;
                var old = GUI.color;
                GUI.color = CatColors[(int)cat];
                GUI.Label(new Rect(tx, r.y + 6f, twd, 20f), Database.SlotNames[slot], sSkTag);
                GUI.color = old;
                if (idx >= 0)
                {
                    GUI.Label(new Rect(tx, r.y + 26f, twd - 66f, rowH - 32f), h.cls.skills[idx].name, sSkName);
                    GUI.Label(new Rect(r.xMax - 76f, r.y + 26f, 66f, rowH - 32f), LvText[Mathf.Clamp(h.skillLv[idx], 1, 10)], sSkLv);
                }
                else
                {
                    GUI.color = new Color(1f, 1f, 1f, 0.45f);
                    GUI.Label(new Rect(tx, r.y + 26f, twd, rowH - 32f), "vide", sSkName);
                    GUI.color = old;
                }
                // Pastille dorée : une compétence pas encore regardée attend dans cette catégorie.
                if (h.UnseenIn(slot) && Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f) Tint(texDisc, new Rect(r.xMax - 22f, r.y + 6f, 14f, 14f), Gold);
                if (Tap(r))
                {
                    skSlot = slot;
                    skSel = h.bar[slot];
                    scroll = Vector2.zero;
                }
            }
            if (Btn(new Rect(cl.x, cl.yMax - 58f, cl.width, 58f), "Barre conseillée", sTab))
            {
                h.ApplyRecommended();
                skSel = h.bar[skSlot];
            }

            // --- Colonne du milieu : les compétences de la catégorie de l'emplacement choisi.
            var slotCat = Database.SlotCat(skSlot);
            var oldc = GUI.color;
            GUI.color = CatColors[(int)slotCat];
            GUI.Label(new Rect(cm.x + 4f, cm.y, cm.width - 8f, 28f), Database.CatLists[(int)slotCat], sSkTag);
            GUI.color = oldc;
            var la = new Rect(cm.x, cm.y + 32f, cm.width, cm.height - 32f);
            BeginList(la);
            float lw = la.width - 8f, y = 0f;
            int equip = -1;
            for (int i = 0; i < h.cls.skills.Length; i++)
            {
                var sk = h.cls.skills[i];
                if (!h.AcceptsCat(skSlot, sk.cat)) continue;
                bool locked = !h.Unlocked(i);
                var r = new Rect(0f, y, lw, SkCardH);
                Box(r, bxDark);
                if (i == skSel) Box(r, bxGold);
                var icon = new Rect(r.x + 10f, r.y + 16f, 52f, 52f);
                SkillIcon(icon, h, sk.cat, locked);
                if (locked) DrawLock(new Rect(icon.center.x - 11f, icon.center.y - 13f, 22f, 26f));
                float tx = icon.xMax + 10f, twd = r.xMax - 10f - tx;
                var old = GUI.color;
                if (locked) GUI.color = new Color(1f, 1f, 1f, 0.55f);
                GUI.Label(new Rect(tx, r.y + 8f, twd - 70f, 28f), sk.name, sSkName);
                if (locked)
                {
                    // Bloquée : le nom reste lisible, avec le niveau qui l'ouvrira.
                    GUI.Label(new Rect(tx, r.y + 40f, twd, 34f), sk.lockText, sSkInfo);
                }
                else
                {
                    GUI.Label(new Rect(r.xMax - 80f, r.y + 8f, 70f, 28f), LvText[Mathf.Clamp(h.skillLv[i], 1, 10)], sSkLv);
                    int at = h.SlotOf(i);
                    if (at >= 0)
                    {
                        GUI.color = Gold;
                        GUI.Label(new Rect(tx, r.y + 44f, twd, 24f), "ÉQUIPÉE", sSkTag);
                    }
                    else if (!h.skillSeen[i])
                    {
                        GUI.color = new Color(0.6f, 1f, 0.6f);
                        GUI.Label(new Rect(tx, r.y + 44f, twd, 24f), "NOUVEAU", sSkTag);
                    }
                    else GUI.Label(new Rect(tx, r.y + 40f, twd, 34f), "Touche pour voir la fiche", sSkInfo);
                }
                GUI.color = old;
                if (Tap(r))
                {
                    // Toucher une 2e fois la compétence déjà choisie l'équipe directement.
                    if (i == skSel && !locked && h.bar[skSlot] != i) equip = i;
                    skSel = i;
                }
                y += SkCardH + 6f;
            }
            if (y < 1f)
            {
                GUI.Label(new Rect(4f, 0f, lw - 8f, 60f), "Aucune compétence de cette catégorie pour l'instant.", sSkInfo);
                y = 64f;
            }
            EndList(y);
            if (equip >= 0 && h.Equip(skSlot, equip)) Toast(h.cls.skills[equip].name + " équipée");

            // --- Colonne de droite : la fiche.
            Box(cr, bxDark);
            if (skSel < 0)
            {
                GUI.Label(new Rect(cr.x + 16f, cr.y + 16f, cr.width - 32f, 120f), "Touche un emplacement à gauche, puis une compétence au milieu pour voir sa fiche et l'équiper.", sSkInfo);
                return;
            }
            DrawSkillCard(h, skSel, cr);
        }

        /// Icône ronde d'une compétence : disque à la couleur de la classe, contour à la couleur de la catégorie.
        void SkillIcon(Rect r, Actor h, SkillCat cat, bool dim)
        {
            var c = h.cls.color;
            float k = dim ? 0.25f : 0.6f;
            Tint(texDisc, r, new Color(c.r * k, c.g * k, c.b * k, 0.95f));
            var e = CatColors[(int)cat];
            Tint(texRing, r, new Color(e.r, e.g, e.b, dim ? 0.45f : 1f));
        }

        /// Petit cadenas dessiné avec les formes de l'interface (anse en anneau, corps plein).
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
                    num = "Dégâts : " + power.ToString("0.00") + " x ATQ (environ " + Mathf.RoundToInt(h.atk * power) + "). +" + Mathf.RoundToInt(sk.pmHit) + " PM par coup qui touche.";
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

        /// Fiche d'une compétence : nom, catégorie, niveau, barre d'XP, effet chiffré, coût, paliers, et les deux
        /// gros boutons (Équiper ou Retirer, réglage de l'IA).
        void DrawSkillCard(Actor h, int i, Rect cr)
        {
            var sk = h.cls.skills[i];
            bool locked = !h.Unlocked(i);
            if (!locked) h.skillSeen[i] = true;        // montrée dans la fiche : elle n'est plus « nouvelle »
            BuildSkillCard(h, i);
            int lv = h.skillLv[i];
            float x = cr.x + 16f, w = cr.width - 32f, y = cr.y + 10f;
            var old = GUI.color;

            GUI.color = Gold;
            GUI.Label(new Rect(x, y, w, 32f), sk.name, sText);
            GUI.color = CatColors[(int)sk.cat];
            GUI.Label(new Rect(x, y + 32f, w * 0.5f, 22f), Database.CatNames[(int)sk.cat], sSkTag);
            GUI.color = old;
            if (locked)
            {
                GUI.Label(new Rect(x + w * 0.5f, y + 32f, w * 0.5f, 22f), sk.lockText, sSkLv);
            }
            else
            {
                GUI.Label(new Rect(x + w * 0.5f, y + 32f, w * 0.5f, 22f), fLevelText, sSkLv);
            }
            y += 60f;

            // Barre d'XP chiffrée.
            if (!locked)
            {
                float ratio = lv >= Database.SkillMaxLv ? 1f : (float)h.skillXp[i] / Database.SkillXpCost[lv - 1];
                var br = new Rect(x, y, w, 20f);
                Bar(br, ratio, Gold);
                Shadow(br, fXpText, sBarNum);
            }
            y += 28f;

            // Le texte occupe la place libre entre la barre d'XP et les boutons.
            float bottom = cr.yMax - 12f - SkBtnH - 10f;
            float stepH = 44f, lineH = 24f;
            float bodyH = Mathf.Max(60f, bottom - y - lineH * 2f - stepH * 2f - 8f);
            GUI.Label(new Rect(x, y, w, bodyH), fBody, sSkInfo);
            y += bodyH;
            GUI.color = new Color(0.65f, 0.8f, 1f);
            GUI.Label(new Rect(x, y, w, lineH), fCost, sSkTag);
            y += lineH;
            GUI.color = new Color(0.8f, 0.82f, 0.88f);
            GUI.Label(new Rect(x, y, w, lineH), fNext, sSkTag);
            y += lineH + 4f;
            // Paliers : gris tant qu'ils ne sont pas atteints, dorés une fois acquis.
            GUI.color = !locked && lv >= Database.SkillStep1 ? Gold : new Color(0.62f, 0.63f, 0.68f);
            GUI.Label(new Rect(x, y, w, stepH), fP5, sSkInfo);
            y += stepH;
            GUI.color = !locked && lv >= Database.SkillStep2 ? Gold : new Color(0.62f, 0.63f, 0.68f);
            GUI.Label(new Rect(x, y, w, stepH), fP10, sSkInfo);
            GUI.color = old;

            // Boutons : Équiper ou Retirer à gauche, réglage de l'IA à droite.
            float by = cr.yMax - 12f - SkBtnH, bw = (w - 10f) * 0.5f;
            var b1 = new Rect(x, by, bw, SkBtnH);
            var b2 = new Rect(x + bw + 10f, by, bw, SkBtnH);
            if (locked)
            {
                Box(b1, bxPanel);
                GUI.Label(b1, sk.lockText, sCenterSmall);
                return;
            }
            int at = h.SlotOf(i);
            if (h.bar[skSlot] == i)
            {
                // L'attaque de base ne se retire pas : on la remplace par une autre.
                if (skSlot != Database.SlotAttack)
                {
                    if (Btn(b1, "Retirer")) h.Unequip(skSlot);
                }
                else
                {
                    Box(b1, bxPanel);
                    GUI.Label(b1, "Équipée", sCenter);
                }
            }
            else if (h.Accepts(skSlot, i))
            {
                if (Btn(b1, "Équiper") && h.Equip(skSlot, i)) Toast(sk.name + " équipée");
            }
            // L'IA ne se règle que pour ce qu'un compagnon peut choisir de lancer.
            if (at >= 0 && sk.cat != SkillCat.Passif && sk.cat != SkillCat.Attaque)
            {
                if (Btn(b2, AiLabels[Mathf.Clamp(h.aiMode[i], 0, 2)])) h.aiMode[i] = (h.aiMode[i] + 1) % 3;
            }
        }

        void DrawEquip(Actor h, Rect a)
        {
            BeginList(a);
            float lw = a.width - 8f, bx = lw - 190f;
            float y = 0f;
            var w = Database.Item(h.weaponId);
            var ar = Database.Item(h.armorId);
            GUI.Label(new Rect(0, y, bx - 10, 64), "Arme : " + (w != null ? w.name + " (" + w.desc + ")" : "—"), sTextMid);
            if (w != null && Btn(new Rect(bx, y, 190, 64), "Retirer")) g.Unequip(h, true);
            y += 74f;
            GUI.Label(new Rect(0, y, bx - 10, 64), "Armure : " + (ar != null ? ar.name + " (" + ar.desc + ")" : "—"), sTextMid);
            if (ar != null && Btn(new Rect(bx, y, 190, 64), "Retirer")) g.Unequip(h, false);
            y += 84f;

            GUI.Label(new Rect(0, y, lw, 28), "Dans le sac :", sSmall);
            y += 34f;
            bool any = false;
            tmpKeys.Clear();
            tmpKeys.AddRange(g.inv.Keys);
            for (int i = 0; i < tmpKeys.Count; i++)
            {
                string id = tmpKeys[i];
                var d = Database.Item(id);
                int n = g.Count(id);
                if (d == null || n <= 0 || (d.kind != ItemKind.Weapon && d.kind != ItemKind.Armor)) continue;
                any = true;
                GUI.Label(new Rect(0, y, bx - 10, 64), d.name + " x" + n + "  — " + d.desc, sTextMid);
                if (Btn(new Rect(bx, y, 190, 64), "Équiper")) g.UseItemOn(id, h);
                y += 72f;
            }
            if (!any)
            {
                GUI.Label(new Rect(0, y, lw, 34), "Aucun équipement de rechange.", sSmall);
                y += 40f;
            }
            EndList(y);
        }

        void DrawBag(Actor h, Rect a)
        {
            GUI.Label(new Rect(a.x, a.y, a.width, 28), "Objets à utiliser sur " + h.displayName + "   —   " + g.gold + " or", sSmall);
            var la = new Rect(a.x, a.y + 34, a.width, a.height - 34);
            BeginList(la);
            float lw = la.width - 8f, bx = lw - 190f;
            float y = 0f;
            tmpKeys.Clear();
            tmpKeys.AddRange(g.inv.Keys);
            for (int i = 0; i < tmpKeys.Count; i++)
            {
                string id = tmpKeys[i];
                var d = Database.Item(id);
                int n = g.Count(id);
                if (d == null || n <= 0) continue;
                GUI.Label(new Rect(0, y, bx - 10, 64), d.name + " x" + n + "  — " + d.desc, sTextMid);
                if (d.kind == ItemKind.Potion && Btn(new Rect(bx, y, 190, 64), "Utiliser")) g.UseItemOn(id, h);
                y += 72f;
            }
            if (y < 1f)
            {
                GUI.Label(new Rect(0, 0, lw, 34), "Le sac est vide.", sSmall);
                y = 40f;
            }
            EndList(y);
        }

        void DrawQuests(Rect a)
        {
            BeginList(a);
            float lw = a.width - 8f;
            float y = 0f;
            for (int pass = 1; pass <= 2; pass++)
            {
                var old = GUI.color;
                GUI.color = Gold;
                GUI.Label(new Rect(0, y, lw, 34), pass == 1 ? "En cours" : "Terminées (" + g.QuestsDone() + " / " + Database.Quests.Count + ")", sText);
                GUI.color = old;
                y += 40f;
                bool any = false;
                foreach (var q in Database.Quests)
                {
                    if (g.St(q.id) != pass) continue;
                    any = true;
                    Tint(texDiamond, new Rect(4, y + 7, 18, 18), q.main ? Gold : new Color(0.7f, 0.75f, 0.85f));
                    GUI.Label(new Rect(32, y, lw - 40, 32), q.title + (pass == 1 ? g.Progress(q) : ""), sText);
                    if (pass == 1)
                    {
                        GUI.Label(new Rect(32, y + 34, lw - 40, 52), q.summary, sSmall);
                        y += 90f;
                    }
                    else y += 40f;
                }
                if (!any)
                {
                    GUI.Label(new Rect(32, y, lw - 40, 30), pass == 1 ? "Aucune quête en cours. Les villageois marqués d'un « ! » ont besoin d'aide." : "Aucune pour l'instant.", sSmall);
                    y += 36f;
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

        /// Réglages : volumes, manette, secousses. En jeu s'y ajoutent la sauvegarde et le retour à l'écran titre.
        void DrawOptions(Rect a, bool inGame)
        {
            const float rowH = 66f, gap = 12f;
            float y = a.y;
            float m = VolumeRow(new Rect(a.x, y, a.width, rowH), "Musique", Settings.music, tVolMusic);
            y += rowH + gap;
            float e = VolumeRow(new Rect(a.x, y, a.width, rowH), "Effets sonores", Settings.sfx, tVolSfx);
            y += rowH + gap;
            bool changed = !Mathf.Approximately(m, Settings.music) || !Mathf.Approximately(e, Settings.sfx);
            Settings.music = m;
            Settings.sfx = e;

            float half = (a.width - gap) * 0.5f;
            if (Btn(new Rect(a.x, y, half, rowH), Settings.joyFixed ? "Manette : fixe" : "Manette : flottante"))
            {
                Settings.joyFixed = !Settings.joyFixed;
                changed = true;
            }
            if (Btn(new Rect(a.x + half + gap, y, half, rowH), Settings.shake ? "Secousses d'écran : oui" : "Secousses d'écran : non"))
            {
                Settings.shake = !Settings.shake;
                changed = true;
            }
            y += rowH + gap;
            GUI.Label(new Rect(a.x, y, a.width, 30), Settings.joyFixed
                ? "Manette fixe : elle reste en bas à gauche."
                : "Manette flottante : elle apparaît là où tu poses le pouce, dans la moitié gauche de l'écran.", sSmall);
            y += 40f;
            if (changed) Settings.Save();

            if (!inGame) return;
            if (Btn(new Rect(a.x, y, half, rowH), "Sauvegarder"))
            {
                g.Save();
                Toast("Partie sauvegardée");
            }
            if (Btn(new Rect(a.x + half + gap, y, half, rowH), "Écran titre (sauvegarde)")) g.ToTitle();
            y += rowH + gap;
            GUI.Label(new Rect(a.x, y, a.width, 60), "La partie se sauvegarde aussi quand tu te reposes à l'auberge.   " + Database.Version + " — " + Database.ChapterLabel + " : " + Database.ChapterName, sSmall);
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

        // ------------------------------------------------------------------ boutique

        void DrawShop()
        {
            Panel(full, new Color(0.02f, 0.03f, 0.06f, 0.96f));
            GUI.Label(new Rect(16, 12, vw - 190, 58), "Échoppe d'Ysolde   —   " + g.gold + " or", sTextMid);
            if (Btn(new Rect(vw - 152, 12, 140, 58), "Retour")) { CloseOverlay(); return; }

            var a = new Rect(16, 84, vw - 32, VH - 96);
            BeginList(a);
            float lw = a.width - 8f, colW = (lw - 24f) * 0.5f, x2 = colW + 24f;
            var old = GUI.color;
            GUI.color = Gold;
            GUI.Label(new Rect(0, 0, colW, 34), "Acheter", sText);
            GUI.Label(new Rect(x2, 0, colW, 34), "Vendre", sText);
            GUI.color = old;

            float y1 = 42f;
            foreach (var id in Database.Shop)
            {
                var d = Database.Item(id);
                if (d == null) continue;
                GUI.Label(new Rect(0, y1, colW - 170, 64), d.name + " — " + d.price + " or", sTextMid);
                if (Btn(new Rect(colW - 160, y1, 160, 64), "Acheter")) g.Buy(id);
                y1 += 72f;
            }

            float y2 = 42f;
            tmpKeys.Clear();
            tmpKeys.AddRange(g.inv.Keys);
            for (int i = 0; i < tmpKeys.Count; i++)
            {
                string id = tmpKeys[i];
                var d = Database.Item(id);
                int n = g.Count(id);
                if (d == null || n <= 0 || d.kind == ItemKind.Quest || d.kind == ItemKind.Key) continue;
                GUI.Label(new Rect(x2, y2, colW - 170, 64), d.name + " x" + n + " — " + Game.SellPrice(d) + " or", sTextMid);
                if (Btn(new Rect(x2 + colW - 160, y2, 160, 64), "Vendre")) g.Sell(id);
                y2 += 72f;
            }
            EndList(Mathf.Max(y1, y2));
        }

        // ------------------------------------------------------------------ fin de chapitre

        void DrawChapterEnd()
        {
            DrawBackdrop(texEnd, 0.78f);
            Shadow(new Rect(0, 56, vw, 84), "Fin du " + Database.ChapterLabel.ToLowerInvariant(), sTitle);
            Shadow(new Rect(0, 140, vw, 40), Database.ChapterName, sCenter);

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

            Shadow(new Rect(40, 366, vw - 80, 80), Database.ChapterTeaser, sCenter);

            float bw1 = 360f, bw2 = 260f, bx = vw * 0.5f - (bw1 + bw2 + 20f) * 0.5f;
            if (Btn(new Rect(bx, 476, bw1, 76), "Continuer à explorer")) { SetMode(Mode.Play); nextQuestRefresh = 0f; }
            if (Btn(new Rect(bx + bw1 + 20f, 476, bw2, 76), "Écran titre")) g.ToTitle();
            GUI.Label(new Rect(20, VH - 46, vw - 40, 28), "Partie sauvegardée.   " + Database.Version, sCenterSmall);
        }
    }
}

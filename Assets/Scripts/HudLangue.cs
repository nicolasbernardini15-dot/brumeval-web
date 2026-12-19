using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Chapitre 1 : suite de Hud.cs pour la langue des Échos (specs/chapitre1-textes.md § 12, specs/langue-echos.md).
    /// Le dessin des glyphes (image de l'atlas UI/glyphes.png, ou Glyphes/glyphe_<id>.png, sinon le son en
    /// italique : jamais un dessin fait par le code), les lignes spéciales des dialogues (récit, chant, phrase en
    /// glyphes), l'image d'une scène, la bulle d'un Écho au-dessus de sa tête, et le Carnet des Échos de l'onglet
    /// Quêtes. Le Lexique de l'encyclopédie est dans HudEncyclopedie.cs.
    public partial class Hud
    {
        // --- Réglages d'affichage
        const float GlyphGapK = 0.12f, GroupGapK = 0.45f;  // écart entre deux glyphes, entre deux groupes (part du côté)
        const float BubbleGlyph = 26f;                      // côté d'un glyphe dans une bulle de combat
        const float BubbleLift = 0.35f;                     // la bulle flotte à cette hauteur au-dessus de la tête (cases)
        const float BubbleFade = 0.3f;
        const float DialogueGlyph = 46f;                    // côté d'un glyphe dans un dialogue
        const float CarnetGlyph = 40f, CarnetRow = 62f;
        const float ScenePicH = 330f;                       // image d'une scène (Ancel), au-dessus du parchemin
        static readonly Color EchoInk = new Color(0.72f, 0.86f, 1f);            // lueur bleutée des glyphes en combat
        static readonly Color ParchInk = new Color(0.22f, 0.14f, 0.08f);

        // --- Fenêtre de dialogue (bêta 0.15c, retour iPhone : le parchemin prenait toute la largeur de l'écran,
        // même pour un mot). Elle est centrée, posée en bas (les commandes sont rangées pendant un dialogue) et
        // n'est pas plus grande que son texte : l'action reste visible au-dessus.
        const float DlgWidthK = 0.6f;                       // largeur au plus : 60 % de l'écran...
        const float DlgWidthMin = 560f, DlgWidthMax = 980f; // ...bornée (sur un écran étroit : jamais plus que l'écran)
        const float DlgWidthFit = 420f;                     // une phrase courte : la fenêtre rétrécit jusque-là
        const float DlgHeightK = 0.4f;                      // hauteur au plus : 40 % de l'écran ; au-delà, des pages
        const float DlgMinH = 96f;                          // place de la flèche « continuer »
        const float DlgBottom = 16f;                        // écart avec le bas de l'écran
        const float DlgPadX = 28f, DlgPadTop = 12f, DlgPadBottom = 14f;
        const float DlgNameH = 48f;                         // nom du personnage et son trait, au-dessus du texte
        const float DlgStoryTop = 10f;                      // récit sans nom : petit écart au-dessus du texte
        const float DlgArrowRoom = 62f;                     // colonne de droite réservée à la flèche
        const float DlgEchoTop = 22f, DlgEchoTr = 34f;      // phrase en glyphes : écart du haut, ligne de traduction
        const float DlgSideMargin = 14f;                    // marge minimale de chaque côté de l'écran
        const float ChoiceHead = 66f, ChoiceRow = 74f, ChoiceBtnH = 64f, ChoicePadBottom = 12f;     // fenêtre à choix

        // Pages d'une ligne trop longue pour la fenêtre (calculées au premier dessin de la ligne).
        readonly List<string> dlgPages = new List<string>();
        readonly List<float> dlgPageH = new List<float>();
        int dlgPage;
        string dlgPagesSrc;
        float dlgPagesW = -1f, dlgPagesMax = -1f;
        // Largeur de la fenêtre pour tout le dialogue (mesurée une fois : elle ne change pas d'une ligne à l'autre).
        float dlgFitW = -1f, dlgFitFor = -1f;
        static readonly GUIContent dlgMeasure = new GUIContent();
        GUIStyle sParchMeasure;

        // --- Dialogues : lignes spéciales. « #… » ou « (…) » : récit, sans nom, en italique. « ~… » : chanté, en
        // italique. « {e:id} » seule sur sa ligne : une phrase des Échos, en glyphes, sans nom.
        const int DlgSpeech = 0, DlgStory = 1, DlgSung = 2, DlgEcho = 3;
        string dlgSrc;
        int dlgKind;
        string dlgText = "";
        PhraseDef dlgPhrase;
        /// Appelé à chaque nouvelle ligne d'un dialogue (son numéro, à partir de 1). À poser juste après Say ;
        /// oublié à la fin du dialogue (fin du chapitre : le phare passe au doré à la 2e ligne).
        public System.Action<int> SayHook;
        int sayLine;
        Texture2D scenePic;
        int scenePicFrom;
        /// Objet à toucher visé par le gros bouton quand il n'est pas celui de PropTarget (brasier en plein combat).
        public Prop ActionProp;

        // --- Images des glyphes (facultatives)
        static Texture2D glyphAtlas;
        static bool glyphAtlasTried;
        static readonly Dictionary<string, Texture2D> glyphFiles = new Dictionary<string, Texture2D>();
        GUIStyle sGlyphSound, sGlyphGloss, sEchoTr, sParchItalic, sCarnetTitle;

        // --- Carnet des Échos
        bool carnetOpen;
        readonly List<WordDef> carnetWords = new List<WordDef>();
        int carnetStamp = -1;
        readonly Txt tCarnetHead = new Txt();
        string carnetSuffix;
        string CarnetSuffix { get { return carnetSuffix ?? (carnetSuffix = " / " + Database.WordList.Count + " compris"); } }

        void LangueStyles()
        {
            if (sGlyphSound != null) return;
            sGlyphSound = TextStyle(20, TextAnchor.MiddleCenter, Color.white, false);
            sGlyphSound.fontStyle = FontStyle.Italic;
            sGlyphSound.clipping = TextClipping.Overflow;
            sGlyphGloss = TextStyle(13, TextAnchor.UpperCenter, Color.white, false);
            sGlyphGloss.clipping = TextClipping.Overflow;
            sEchoTr = TextStyle(15, TextAnchor.MiddleCenter, Color.white, false);
            sEchoTr.fontStyle = FontStyle.Italic;
            sEchoTr.clipping = TextClipping.Overflow;
            sParchItalic = new GUIStyle(sParch);
            sParchItalic.fontStyle = FontStyle.Italic;
            // Mesure de la largeur naturelle d'une phrase (sur une seule ligne) : même police, sans retour à la ligne.
            sParchMeasure = new GUIStyle(sParch);
            sParchMeasure.wordWrap = false;
            sParchMeasure.richText = false;
            sCarnetTitle = TextStyle(17, TextAnchor.UpperLeft, Color.white, true);
            sCarnetTitle.fontStyle = FontStyle.Bold;
        }

        // ------------------------------------------------------------------ glyphes

        /// Image du glyphe d'un mot : une case de l'atlas (8 x 8, rangée par rangée depuis le haut), ou son image
        /// seule. Faux si aucune des deux n'existe (on écrit alors le son).
        static bool GlyphImage(WordDef w, out Texture2D tex, out Rect uv)
        {
            if (!glyphAtlasTried)
            {
                glyphAtlasTried = true;
                glyphAtlas = Art.UiImage(Database.GlyphAtlas);
            }
            if (glyphAtlas != null)
            {
                float k = 1f / Database.GlyphCols;
                int col = w.glyph % Database.GlyphCols, row = w.glyph / Database.GlyphCols;
                uv = new Rect(col * k, 1f - (row + 1) * k, k, k);
                tex = glyphAtlas;
                return true;
            }
            uv = new Rect(0f, 0f, 1f, 1f);
            if (!glyphFiles.TryGetValue(w.id, out tex))
            {
                tex = Resources.Load<Texture2D>("Glyphes/glyphe_" + w.id);     // une fois par mot
                glyphFiles[w.id] = tex;
            }
            return tex != null;
        }

        /// Écart après le glyphe « i » de la phrase (plus large à la fin d'un groupe, où se pose un point médian).
        static float GlyphGapAfter(PhraseDef p, int i, float size)
        {
            if (i >= p.words.Length - 1) return 0f;
            return p.groupEnd[i] ? size * GroupGapK : size * GlyphGapK;
        }

        /// Largeur d'une phrase en glyphes de côté « size ».
        static float PhraseWidth(PhraseDef p, float size)
        {
            float w = 0f;
            for (int i = 0; i < p.words.Length; i++) w += size + GlyphGapAfter(p, i, size);
            return w;
        }

        /// Dessine la phrase « p » à partir de (x, y), glyphes de côté « size ». Glyphe brisé : pâli, il ne
        /// s'apprend pas. « lenn-a » : un point sous le glyphe. « gloss » : la glose dorée sous chaque mot connu.
        /// Renvoie la hauteur occupée.
        float DrawPhrase(float x, float y, PhraseDef p, float size, Color ink, bool gloss)
        {
            if (p == null) return 0f;
            LangueStyles();
            var old = GUI.color;
            float cx = x;
            sGlyphSound.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * 0.5f));
            sGlyphGloss.fontSize = Mathf.Max(11, Mathf.RoundToInt(size * 0.34f));
            for (int i = 0; i < p.words.Length; i++)
            {
                var w = Database.Word(p.words[i]);
                var r = new Rect(cx, y, size, size);
                bool broken = p.broken[i];
                var c = broken ? new Color(ink.r, ink.g, ink.b, ink.a * 0.35f) : ink;
                Texture2D tex;
                Rect uv;
                GUI.color = c;
                if (w != null && GlyphImage(w, out tex, out uv)) GUI.DrawTextureWithTexCoords(r, tex, uv);
                else GUI.Label(r, w != null ? w.sound : p.words[i], sGlyphSound);
                if (p.dotted[i]) Tint(texDisc, new Rect(r.center.x - size * 0.06f, r.yMax - size * 0.04f, size * 0.12f, size * 0.12f), c);
                if (gloss && !broken && w != null && g.Knows(w.id))
                {
                    GUI.color = new Color(Gold.r, Gold.g, Gold.b, ink.a);
                    GUI.Label(new Rect(r.x - size * 0.4f, r.yMax + size * 0.1f, size * 1.8f, size * 0.5f), w.gloss, sGlyphGloss);
                }
                float gap = GlyphGapAfter(p, i, size);
                if (p.groupEnd[i] && gap > 0f) Tint(texDisc, new Rect(r.xMax + gap * 0.5f - size * 0.05f, r.center.y - size * 0.05f, size * 0.1f, size * 0.1f), new Color(ink.r, ink.g, ink.b, ink.a * 0.7f));
                cx += size + gap;
            }
            GUI.color = old;
            return gloss ? size * 1.65f : size;
        }

        // ------------------------------------------------------------------ dialogues

        /// Lit la ligne en cours une fois (genre de ligne, texte à écrire, phrase en glyphes). Une phrase en glyphes
        /// montrée dans un dialogue s'inscrit au Carnet.
        void DlgParse()
        {
            string raw = lines.Count > 0 ? lines.Peek() : null;
            if (ReferenceEquals(raw, dlgSrc)) return;
            dlgSrc = raw;
            dlgPages.Clear();               // nouvelle ligne : ses pages seront mesurées au prochain dessin
            dlgPageH.Clear();
            dlgPagesSrc = null;
            dlgPage = 0;
            dlgPhrase = null;
            dlgKind = DlgSpeech;
            dlgText = raw ?? "";
            if (string.IsNullOrEmpty(raw)) return;
            if (raw.Length > 4 && raw.StartsWith("{e:", System.StringComparison.Ordinal) && raw[raw.Length - 1] == '}')
            {
                dlgPhrase = Database.Phrase(raw.Substring(3, raw.Length - 4));
                dlgKind = dlgPhrase != null ? DlgEcho : DlgStory;
                dlgText = dlgPhrase != null ? "" : "…";
                if (dlgPhrase != null && g != null) g.HearPhrase(dlgPhrase);
            }
            else if (raw[0] == '#') { dlgKind = DlgStory; dlgText = raw.Substring(1); }
            else if (raw[0] == '(') dlgKind = DlgStory;
            else if (raw[0] == '~') { dlgKind = DlgSung; dlgText = raw.Substring(1); }
        }

        /// Texte à écrire lettre par lettre pour la ligne en cours (sans ses marques) : la page affichée si la ligne
        /// est trop longue pour la fenêtre.
        string DlgText
        {
            get
            {
                DlgParse();
                if (dlgPages.Count > 0 && ReferenceEquals(dlgPagesSrc, dlgSrc)) return dlgPages[Mathf.Clamp(dlgPage, 0, dlgPages.Count - 1)];
                return dlgText;
            }
        }

        /// Ligne coupée en pages : passe à la page suivante (vrai), ou faux s'il n'y en a plus.
        bool DlgNextPage()
        {
            DlgParse();
            if (!ReferenceEquals(dlgPagesSrc, dlgSrc) || dlgPage >= dlgPages.Count - 1) return false;
            dlgPage++;
            return true;
        }

        /// La ligne en cours vient d'être retirée : on la relira entièrement (même si la suivante est le même texte).
        void DlgForgetLine() { dlgSrc = null; }

        /// Largeur maximale de la fenêtre de dialogue (et de la fenêtre à choix) : 60 % de l'écran, bornée.
        float DlgMaxWidth()
        {
            return Mathf.Clamp(vw * DlgWidthK, Mathf.Min(DlgWidthMin, vw - DlgSideMargin * 2f), DlgWidthMax);
        }

        /// Largeur naturelle (sur une ligne) d'une ligne de dialogue brute, marques comprises.
        float DlgNaturalWidth(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return 0f;
            if (raw.Length > 4 && raw.StartsWith("{e:", System.StringComparison.Ordinal) && raw[raw.Length - 1] == '}')
            {
                var p = Database.Phrase(raw.Substring(3, raw.Length - 4));
                if (p == null) return 0f;
                float w = PhraseWidth(p, DialogueGlyph);
                if (g != null && g.PhraseKnown(p) && p.trQuoted.Length > 0)
                {
                    sEchoTr.fontSize = 22;
                    dlgMeasure.text = p.trQuoted;
                    w = Mathf.Max(w, sEchoTr.CalcSize(dlgMeasure).x);
                }
                return w;
            }
            dlgMeasure.text = raw[0] == '#' || raw[0] == '~' ? raw.Substring(1) : raw;
            return sParchMeasure.CalcSize(dlgMeasure).x;
        }

        /// Largeur de la fenêtre pour tout le dialogue : la plus longue de ses lignes (et le nom) sur une seule
        /// ligne, entre DlgWidthFit et « wMax ». Mesurée une fois par dialogue (et si l'écran change de taille).
        float DlgFitWidth(float wMax)
        {
            if (dlgFitW > 0f && Mathf.Approximately(dlgFitFor, wMax)) return dlgFitW;
            float natural = 0f;
            foreach (var raw in lines) natural = Mathf.Max(natural, DlgNaturalWidth(raw));
            if (!string.IsNullOrEmpty(speaker))
            {
                dlgMeasure.text = speaker;
                natural = Mathf.Max(natural, sParchName.CalcSize(dlgMeasure).x);
            }
            dlgFitFor = wMax;
            dlgFitW = Mathf.Clamp(natural + DlgPadX + DlgArrowRoom, Mathf.Min(DlgWidthFit, wMax), wMax);
            return dlgFitW;
        }

        /// Coupe la ligne en cours en pages qui tiennent dans « maxTextH » (texte large de « textW »), au premier
        /// dessin de la ligne ou si l'écran change de taille. Une seule page dans presque tous les cas.
        void DlgPaginate(float textW, float maxTextH)
        {
            bool sameLine = ReferenceEquals(dlgPagesSrc, dlgSrc);
            if (sameLine && dlgPages.Count > 0 && Mathf.Approximately(dlgPagesW, textW) && Mathf.Approximately(dlgPagesMax, maxTextH)) return;
            dlgPagesSrc = dlgSrc;
            dlgPagesW = textW;
            dlgPagesMax = maxTextH;
            dlgPages.Clear();
            dlgPageH.Clear();
            var st = dlgKind == DlgSpeech ? sParch : sParchItalic;
            string text = dlgText ?? "";
            float h = DlgMeasure(st, text, textW);
            if (h <= maxTextH || text.IndexOf(' ') < 0)
            {
                dlgPages.Add(text);
                dlgPageH.Add(h);
            }
            else
            {
                // Mot à mot : on remplit chaque page tant qu'elle tient (une fois par ligne, pas à chaque image).
                string[] words = text.Split(' ');
                string page = words[0];
                for (int i = 1; i < words.Length; i++)
                {
                    string next = page + " " + words[i];
                    if (DlgMeasure(st, next, textW) > maxTextH)
                    {
                        dlgPages.Add(page);
                        dlgPageH.Add(DlgMeasure(st, page, textW));
                        page = words[i];
                    }
                    else page = next;
                }
                dlgPages.Add(page);
                dlgPageH.Add(DlgMeasure(st, page, textW));
            }
            if (!sameLine) dlgPage = 0;
            dlgPage = Mathf.Clamp(dlgPage, 0, dlgPages.Count - 1);
        }

        static float DlgMeasure(GUIStyle st, string text, float width)
        {
            dlgMeasure.text = text;
            return st.CalcHeight(dlgMeasure, width);
        }

        /// Fenêtre de la ligne en cours : centrée, en bas, aussi haute que son texte (40 % de l'écran au plus),
        /// aussi large que la plus longue ligne du dialogue (60 % de l'écran au plus).
        Rect DialogueBox()
        {
            LangueStyles();
            DlgParse();
            float wMax = DlgMaxWidth();
            float w = DlgFitWidth(wMax);
            float hMax = VH * DlgHeightK;
            float h;
            if (dlgKind == DlgEcho)
            {
                // Les glyphes ne se coupent pas : la fenêtre s'élargit s'il le faut (jamais plus que l'écran).
                w = Mathf.Min(Mathf.Max(w, PhraseWidth(dlgPhrase, DialogueGlyph) + DlgPadX * 2f), vw - DlgSideMargin * 2f);
                bool tr = g.PhraseKnown(dlgPhrase) && dlgPhrase.trQuoted.Length > 0;
                h = DlgEchoTop + DialogueGlyph * 1.65f + (tr ? DlgEchoTr : 0f) + DlgPadBottom;
            }
            else
            {
                bool named = dlgKind == DlgSpeech || dlgKind == DlgSung;
                float head = DlgPadTop + (named ? DlgNameH : DlgStoryTop);
                DlgPaginate(w - DlgPadX - DlgArrowRoom, hMax - head - DlgPadBottom);
                h = head + dlgPageH[Mathf.Clamp(dlgPage, 0, dlgPageH.Count - 1)] + DlgPadBottom;
            }
            h = Mathf.Clamp(h, DlgMinH, Mathf.Max(DlgMinH, hMax));
            return new Rect(vw * 0.5f - w * 0.5f, VH - DlgBottom - h, w, h);
        }

        /// Une image de scène (Ancel qui retrouve son visage) au-dessus du parchemin, à partir de la ligne « fromLine »
        /// (0 = la première). À appeler juste après Say ; elle disparaît à la fin du dialogue.
        public void SayPicture(Texture2D tex, int fromLine)
        {
            scenePic = tex;
            scenePicFrom = Mathf.Max(0, fromLine);
        }

        /// Nouveau dialogue : on oublie l'image et le crochet du précédent.
        void DlgReset()
        {
            sayLine = 0;
            scenePic = null;
            SayHook = null;
            dlgSrc = null;
            dlgFitW = -1f;                  // nouveau dialogue : sa largeur sera mesurée sur ses lignes
        }

        /// Une ligne vient de passer (Advance) : numéro suivant, crochet éventuel.
        void DlgNextLine()
        {
            sayLine++;
            var hook = SayHook;
            if (hook != null) hook(sayLine);
        }

        /// Dessine la ligne en cours dans le parchemin : nom (sauf récit et glyphes), texte, ou phrase en glyphes.
        void DrawDialogueLine(Rect box)
        {
            LangueStyles();
            DlgParse();
            if (scenePic != null && sayLine >= scenePicFrom)
            {
                float ph = Mathf.Min(ScenePicH, box.y - 20f);
                float pw = ph * scenePic.width / Mathf.Max(1f, scenePic.height);
                GUI.DrawTexture(new Rect(box.x + 30f, box.y - ph + 12f, pw, ph), scenePic);
            }
            bool named = dlgKind == DlgSpeech || dlgKind == DlgSung;
            if (named)
            {
                GUI.Label(new Rect(box.x + DlgPadX, box.y + DlgPadTop, box.width - DlgPadX * 2f, 36), speaker, sParchName);
                Panel(new Rect(box.x + DlgPadX, box.y + DlgPadTop + 38f, Mathf.Min(420f, box.width - DlgPadX * 2f), 2), new Color(0.42f, 0.26f, 0.12f, 0.7f));
            }
            if (dlgKind == DlgEcho)
            {
                // Les glyphes, centrés, avec la glose des mots connus ; la traduction si la phrase est comprise.
                float pw = PhraseWidth(dlgPhrase, DialogueGlyph);
                float px = box.center.x - pw * 0.5f;
                float used = DrawPhrase(px, box.y + DlgEchoTop, dlgPhrase, DialogueGlyph, ParchInk, true);
                if (g.PhraseKnown(dlgPhrase) && dlgPhrase.trQuoted.Length > 0)
                {
                    var old = GUI.color;
                    GUI.color = new Color(0.45f, 0.28f, 0.1f);
                    sEchoTr.fontSize = 22;
                    GUI.Label(new Rect(box.x + 20f, box.y + DlgEchoTop + used + 4f, box.width - 40f, 30f), dlgPhrase.trQuoted, sEchoTr);
                    GUI.color = old;
                }
            }
            else
            {
                string line = DlgText;      // la page en cours, si la ligne est trop longue pour la fenêtre
                int n = Mathf.Min(line.Length, (int)typed);
                if (n != typedN || !ReferenceEquals(line, typedSrc))
                {
                    typedSrc = line;
                    typedN = n;
                    // Le reste de la phrase est là mais invisible : les mots ne sautent pas d'une ligne à l'autre en s'écrivant.
                    typedText = n >= line.Length ? line : line.Substring(0, n) + "<color=#00000000>" + line.Substring(n) + "</color>";
                }
                // Même place et même largeur que pour la mesure (DialogueBox) : le texte tient tout juste.
                float ty = box.y + DlgPadTop + (named ? DlgNameH : DlgStoryTop);
                GUI.Label(new Rect(box.x + DlgPadX, ty, box.width - DlgPadX - DlgArrowRoom, box.yMax - ty), typedText, dlgKind == DlgSpeech ? sParch : sParchItalic);
            }
            if (LineDone)
            {
                float bob = 4f * Mathf.Sin(Time.unscaledTime * 6f);
                DrawArrow(new Vector2(box.xMax - 36, box.yMax - 34 + bob), 26f, new Vector2(0f, 1f), new Color(0.42f, 0.26f, 0.12f, 0.95f));
            }
        }

        // ------------------------------------------------------------------ bulle d'un Écho, en combat

        /// La bulle de l'Écho qui parle : petite, au-dessus de sa tête, une seule à la fois (règle de l'écran). Les
        /// glyphes et la glose des mots connus ; quand tous sont connus, la traduction en clair à la place.
        void DrawEchoBubble()
        {
            var who = g.echoWho;
            var p = g.echoPhrase;
            if (who == null || p == null) return;
            float now = Time.unscaledTime;
            if (now >= g.echoUntil || who.dead || !who.gameObject.activeInHierarchy) return;
            var cam = g.Cam;
            if (cam == null) return;
            LangueStyles();
            Vector3 sp = cam.WorldToScreenPoint(new Vector3(who.Pos.x, who.Pos.y + who.HeadHeight + BubbleLift, 0f));
            Vector2 c = ToGui(new Vector2(sp.x, sp.y));
            bool known = g.PhraseKnown(p) && p.trQuoted.Length > 0;
            float size = BubbleGlyph;
            float w = PhraseWidth(p, size) + 20f;
            if (known) w = Mathf.Max(w, Mathf.Min(360f, p.trQuoted.Length * 7.5f + 24f));
            float h = size * (known ? 1f : 1.65f) + 16f + (known ? 22f : 0f);
            float a = Mathf.Clamp01((g.echoUntil - now) / BubbleFade) * Mathf.Clamp01((now - g.echoStart) / 0.15f);
            var r = new Rect(c.x - w * 0.5f, c.y - h, w, h);
            r.x = Mathf.Clamp(r.x, full.x + 6f, full.xMax - r.width - 6f);
            r.y = Mathf.Clamp(r.y, full.y + bandBottom + 4f, full.yMax - r.height - 6f);
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, HudBackAlpha * a);
            Box(r, bxDark);
            GUI.color = old;
            DrawPhrase(r.center.x - PhraseWidth(p, size) * 0.5f, r.y + 8f, p, size, new Color(EchoInk.r, EchoInk.g, EchoInk.b, a), !known);
            if (known)
            {
                GUI.color = new Color(Gold.r, Gold.g, Gold.b, a);
                sEchoTr.fontSize = 15;
                GUI.Label(new Rect(r.x + 4f, r.y + size + 10f, r.width - 8f, 22f), p.trQuoted, sEchoTr);
                GUI.color = old;
            }
        }

        // ------------------------------------------------------------------ Carnet des Échos (onglet Quêtes)

        /// L'onglet Quêtes : deux boutons en haut (Quêtes, Carnet des Échos), puis la liste choisie. Un mot appris
        /// depuis la dernière ouverture du Carnet : point doré sur son bouton (et sur l'icône Quêtes du jeu).
        void DrawQuests(Rect a)
        {
            float bw = Mathf.Min(230f, (a.width - 8f) * 0.5f);
            var r1 = new Rect(a.x, a.y, bw, 38f);
            var r2 = new Rect(a.x + bw + 8f, a.y, bw, 38f);
            if (WBtn(r1, "Quêtes", !carnetOpen) && carnetOpen) { carnetOpen = false; ResetList(); }
            if (WBtn(r2, "Carnet des Échos", carnetOpen) && !carnetOpen) { carnetOpen = true; ResetList(); }
            if (g.carnetNew && !carnetOpen)
            {
                var mark = new Rect(r2.xMax - 18f, r2.y - 4f, 18f, 18f);
                Tint(texDisc, mark, new Color(0f, 0f, 0f, 0.7f));
                Tint(texDisc, Scaled(mark, 0.78f), Gold);
            }
            var body = new Rect(a.x, a.y + 46f, a.width, a.height - 46f);
            if (carnetOpen)
            {
                g.carnetNew = false;
                DrawCarnet(body);
            }
            else DrawQuestList(body);
        }

        /// Les mots à montrer : ceux qui sont compris, puis ceux qui ont été vus dans une phrase entendue, dans
        /// l'ordre de la bible. Refaite seulement quand un mot est appris ou une phrase entendue.
        void CarnetWordsRefresh()
        {
            if (carnetStamp == g.wordsStamp) return;
            carnetStamp = g.wordsStamp;
            carnetWords.Clear();
            for (int i = 0; i < Database.WordList.Count; i++)
            {
                var w = Database.WordList[i];
                if (g.Knows(w.id) || WordSeen(w.id)) carnetWords.Add(w);
            }
        }

        /// Vrai si le mot paraît (non brisé) dans une phrase déjà entendue.
        bool WordSeen(string id)
        {
            var heard = g.heardOrder;
            for (int i = 0; i < heard.Count; i++)
            {
                var p = Database.Phrase(heard[i]);
                if (p == null) continue;
                for (int k = 0; k < p.words.Length; k++)
                    if (!p.broken[k] && p.words[k] == id) return true;
            }
            return false;
        }

        /// Le Carnet : Mots, Phrases entendues, Textes (berceuse, Pierre d'Écho, dernière phrase d'Ancel).
        void DrawCarnet(Rect a)
        {
            LangueStyles();
            CarnetWordsRefresh();
            BeginList(a);
            float lw = a.width - 8f;
            float y = 0f;
            var old = GUI.color;
            var ink = new Color(Cream.r, Cream.g, Cream.b, 1f);

            // --- Mots
            GUI.color = Gold;
            GUI.Label(new Rect(0, y, lw, 28), tCarnetHead.Of(null, g.WordsKnown, "Mots : ", "", CarnetSuffix), sWName);
            GUI.color = old;
            y += 32f;
            if (carnetWords.Count == 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(8, y, lw - 16, 44), "Aucun glyphe encore. Les Échos parlent avec de la lumière : écoute-les.", sWSmall);
                GUI.color = old;
                y += 48f;
            }
            for (int i = 0; i < carnetWords.Count; i++)
            {
                var w = carnetWords[i];
                bool known = g.Knows(w.id);
                if (y + CarnetRow >= scroll.y && y <= scroll.y + a.height)
                {
                    Box(new Rect(0, y, lw, CarnetRow - 6f), bxDark);
                    DrawGlyphCell(new Rect(10f, y + (CarnetRow - 6f - CarnetGlyph) * 0.5f, CarnetGlyph, CarnetGlyph), w, ink);
                    float tx = CarnetGlyph + 24f;
                    if (known)
                    {
                        GUI.color = Gold;
                        GUI.Label(new Rect(tx, y + 4f, lw - tx - 8f, 22f), w.glossRead, sCarnetTitle);
                        GUI.color = Dim;
                        GUI.Label(new Rect(tx, y + 26f, lw - tx - 8f, 30f), w.meaning + "  —  " + g.WordSource(w.id), sWSmall);
                    }
                    else
                    {
                        GUI.color = Cream;
                        GUI.Label(new Rect(tx, y + 4f, lw - tx - 8f, 22f), "?", sCarnetTitle);
                        GUI.color = Dim;
                        GUI.Label(new Rect(tx, y + 26f, lw - tx - 8f, 30f), "Vu, pas encore compris.", sWSmall);
                    }
                    GUI.color = old;
                }
                y += CarnetRow;
            }
            y += 12f;

            // --- Phrases entendues
            GUI.color = Gold;
            GUI.Label(new Rect(0, y, lw, 28), "Phrases entendues", sWName);
            GUI.color = old;
            y += 32f;
            var heard = g.heardOrder;
            int shown = 0;
            for (int i = 0; i < heard.Count; i++)
            {
                var p = Database.Phrase(heard[i]);
                if (p == null || IsCarnetText(p.id)) continue;
                shown++;
                y = DrawCarnetPhrase(p, y, lw, a.height, ink, true);
            }
            if (shown == 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(8, y, lw - 16, 30), "Aucune pour l'instant.", sWSmall);
                GUI.color = old;
                y += 34f;
            }
            y += 12f;

            // --- Textes
            GUI.color = Gold;
            GUI.Label(new Rect(0, y, lw, 28), "Textes", sWName);
            GUI.color = old;
            y += 32f;
            int texts = 0;
            if (g.flags.Contains(Database.FlagLullaby))
            {
                texts++;
                y = CarnetTextTitle("Berceuse de Maëlle", y, lw);
                for (int k = 1; k <= 4; k++)
                {
                    var p = Database.Phrase(BerceuseIds[k - 1]);
                    if (p != null) y = DrawCarnetPhrase(p, y, lw, a.height, ink, false);
                }
            }
            if (g.Heard("pierre_galerie"))
            {
                texts++;
                y = CarnetTextTitle("Pierre d'Écho de la Galerie", y, lw);
                y = DrawCarnetPhrase(Database.Phrase("pierre_galerie"), y, lw, a.height, ink, false);
            }
            if (g.Heard("ancel_fin"))
            {
                texts++;
                y = CarnetTextTitle("Dernière phrase d'Ancel", y, lw);
                y = DrawCarnetPhrase(Database.Phrase("ancel_fin"), y, lw, a.height, ink, false);
            }
            if (texts == 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(8, y, lw - 16, 30), "Aucun pour l'instant.", sWSmall);
                GUI.color = old;
                y += 34f;
            }
            EndList(y + 16f);
        }

        static readonly string[] BerceuseIds = { "berceuse_1", "berceuse_2", "berceuse_3", "berceuse_4" };

        /// Phrases rangées dans « Textes » plutôt que dans « Phrases entendues ».
        static bool IsCarnetText(string id)
        {
            return id == "pierre_galerie" || id == "ancel_fin" || id.StartsWith("berceuse_", System.StringComparison.Ordinal);
        }

        float CarnetTextTitle(string title, float y, float lw)
        {
            var old = GUI.color;
            GUI.color = Cream;
            GUI.Label(new Rect(4f, y, lw - 8f, 24f), title, sCarnetTitle);
            GUI.color = old;
            return y + 26f;
        }

        /// Une phrase du Carnet : qui la dit, les glyphes et la glose des mots connus, puis la traduction en clair
        /// si elle est comprise, sinon « 2 mots sur 4 ». Seule une phrase visible est dessinée.
        float DrawCarnetPhrase(PhraseDef p, float y, float lw, float viewH, Color ink, bool speaker)
        {
            if (p == null) return y;
            const float size = 34f;
            float h = (speaker ? 22f : 0f) + size * 1.65f + 30f;
            if (y + h >= scroll.y && y <= scroll.y + viewH)
            {
                var old = GUI.color;
                Box(new Rect(0, y, lw, h - 6f), bxDark);
                float py = y + 6f;
                if (speaker && p.speaker.Length > 0)
                {
                    GUI.color = Dim;
                    GUI.Label(new Rect(10f, py, lw - 20f, 20f), p.speaker, sWSmall);
                    py += 22f;
                }
                float used = DrawPhrase(12f, py, p, size, ink, true);
                int known;
                int n = g.PhraseCount(p, out known);
                if (g.PhraseKnown(p) && p.trQuoted.Length > 0)
                {
                    GUI.color = Gold;
                    GUI.Label(new Rect(10f, py + used + 2f, lw - 20f, 24f), p.trQuoted, sWSmall);
                }
                else
                {
                    GUI.color = Dim;
                    GUI.Label(new Rect(10f, py + used + 2f, lw - 20f, 24f), n > 0 ? WordsOf(known, n) : "", sWSmall);
                }
                GUI.color = old;
            }
            return y + h;
        }

        /// « 2 mots sur 4 » (petit cache : ces textes reviennent à chaque image).
        static readonly Dictionary<int, string> wordsOfCache = new Dictionary<int, string>();
        static string WordsOf(int known, int n)
        {
            int key = known * 100 + n;
            string s;
            if (!wordsOfCache.TryGetValue(key, out s))
            {
                s = known + (known > 1 ? " mots sur " : " mot sur ") + n;
                wordsOfCache[key] = s;
            }
            return s;
        }

        /// Un glyphe seul dans une case (Carnet, Lexique) : son image, ou le son en italique.
        void DrawGlyphCell(Rect r, WordDef w, Color ink)
        {
            LangueStyles();
            Texture2D tex;
            Rect uv;
            var old = GUI.color;
            GUI.color = ink;
            if (GlyphImage(w, out tex, out uv)) GUI.DrawTextureWithTexCoords(r, tex, uv);
            else
            {
                sGlyphSound.fontSize = Mathf.Max(11, Mathf.RoundToInt(r.height * 0.45f));
                GUI.Label(r, w.sound, sGlyphSound);
            }
            GUI.color = old;
        }
    }
}

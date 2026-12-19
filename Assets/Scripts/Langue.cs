using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Un mot de la langue des Échos (specs/echos-bible.md § 5.4 : la bible fait foi sur les ids et les sens).
    /// NE JAMAIS RENOMMER UN « id » : les sauvegardes retiennent les mots appris par leur id.
    public class WordDef
    {
        public string id;                       // clé sans accent (« no » pour « nô »)
        public string sound = "";               // le son, à la française (« nô ») : repli du glyphe tant que l'image manque
        public string gloss = "";               // mot court affiché sous le glyphe quand il est connu (« rentrer »)
        public string meaning = "";             // sens complet (Lexique)
        public string shape = "";               // dessin du glyphe en une ligne (bible), montré sur la fiche du Lexique
        public int glyph;                       // case de l'atlas UI/glyphes.png (0 à 63, rangée par rangée depuis le haut)
        public string source = "";              // d'où il vient, au chapitre 1 (texte du Carnet et du Lexique)
        public bool learnable;                  // apprenable au chapitre 1 (les 6 mots)
        public int order;                       // rang dans le Lexique (ordre de la bible)
        public string glossRead = "";           // « oun, rentrer » : préparé une fois (notifications)
    }

    /// Une phrase des Échos : des mots dans l'ordre de leur langue, séparés en groupes par des points médians.
    public class PhraseDef
    {
        public string id, raw = "";             // « oun oun · ar · mour »
        public string[] words;                  // ids des mots, dans l'ordre
        public bool[] broken;                   // glyphe brisé (début de la Pierre d'Écho) : il ne s'apprend pas
        public bool[] dotted;                   // « lenn-a » : un point sous le glyphe (« mon petit »)
        public bool[] groupEnd;                 // un point médian suit ce mot
        public string tr = "";                  // traduction cachée, montrée en clair quand tous les mots sont connus
        public string trQuoted = "";            // « … » : la traduction entre guillemets, préparée une fois (bulles, Carnet)
        public string speaker = "";             // qui la dit (Carnet des Échos)
        public int order;
    }

    /// Chapitre 1 : la langue des Échos (specs/langue-echos.md pour le système ; ses ids d'exemple sont remplacés
    /// par ceux de specs/echos-bible.md et specs/chapitre1-textes.md § 10 à 12). Les 40 mots sont déclarés dès
    /// maintenant (« 6 / 40 » au Lexique) ; seuls 6 s'apprennent au chapitre 1. Les glyphes sont des images
    /// (UI/glyphes.png, 8 x 8 cases, ou Glyphes/glyphe_<id>.png), jamais dessinés par le code : tant qu'elles
    /// manquent, on écrit le son en italique (bible § 10).
    public static partial class Database
    {
        // --- Réglages (bulles de combat, apprentissage)
        public const string GlyphAtlas = "glyphes";         // Assets/Resources/UI/glyphes.png, facultatif
        public const int GlyphCols = 8;
        public const float EchoBarkGap = 8f;                // silence après une bulle d'Écho (sauf bulle de boss)
        public const float EchoBubbleTime = 1.6f, EchoBubbleKnown = 2.4f;   // durée d'une bulle ; si la phrase est comprise
        public const int PhraseXp = 25;                     // XP d'une phrase comprise, pour chaque héros
        public const float EchoAlertEvery = 3f;             // cri d'alerte : la 1re fois, puis une fois sur trois
        public const string SfxWord = "mot_appris", SfxPhrase = "phrase_comprise", SfxEcho = "echo_murmure";
        public const string WordsTitle = "La langue des Échos";

        public static readonly Dictionary<string, WordDef> Words = new Dictionary<string, WordDef>();
        public static readonly List<WordDef> WordList = new List<WordDef>();
        public static readonly Dictionary<string, PhraseDef> Phrases = new Dictionary<string, PhraseDef>();
        public static readonly List<PhraseDef> PhraseList = new List<PhraseDef>();
        static readonly List<string> tmpTokens = new List<string>();

        public static WordDef Word(string id)
        {
            WordDef w;
            return id != null && Words.TryGetValue(id, out w) ? w : null;
        }

        public static PhraseDef Phrase(string id)
        {
            PhraseDef p;
            return id != null && Phrases.TryGetValue(id, out p) ? p : null;
        }

        /// Clé d'un mot écrit avec ses accents (« nô » -> « no », « maël » -> « mael »).
        public static string WordKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace('ô', 'o').Replace('é', 'e').Replace('è', 'e').Replace('ë', 'e').Replace('ê', 'e').ToLowerInvariant();
        }

        static void W(string sound, string gloss, string meaning, string shape, string source = "")
        {
            var w = new WordDef { id = WordKey(sound), sound = sound, gloss = gloss, meaning = meaning, shape = shape, source = source, learnable = source.Length > 0 };
            w.glyph = WordList.Count;
            w.order = WordList.Count;
            w.glossRead = sound + ", " + gloss;
            WordList.Add(w);
            Words[w.id] = w;
        }

        /// Déclare une phrase. « raw » : mots séparés par des espaces, groupes par « · » ; « !mot » = glyphe brisé ;
        /// « mot-a » = glyphe avec un point dessous.
        static PhraseDef P(string id, string raw, string tr, string speaker)
        {
            tmpTokens.Clear();
            var groupEnds = new List<bool>();
            var groups = raw.Split('·');
            for (int gi = 0; gi < groups.Length; gi++)
            {
                var parts = groups[gi].Split(' ');
                int before = tmpTokens.Count;
                for (int k = 0; k < parts.Length; k++)
                {
                    string t = parts[k].Trim();
                    if (t.Length == 0) continue;
                    tmpTokens.Add(t);
                    groupEnds.Add(false);
                }
                if (tmpTokens.Count > before && gi < groups.Length - 1) groupEnds[groupEnds.Count - 1] = true;
            }
            int n = tmpTokens.Count;
            var p = new PhraseDef { id = id, raw = raw, tr = tr ?? "", speaker = speaker ?? "", words = new string[n], broken = new bool[n], dotted = new bool[n], groupEnd = new bool[n], order = PhraseList.Count };
            p.trQuoted = p.tr.Length > 0 ? "« " + p.tr + " »" : "";
            for (int i = 0; i < n; i++)
            {
                string t = tmpTokens[i];
                if (t.StartsWith("!")) { p.broken[i] = true; t = t.Substring(1); }
                if (t.EndsWith("-a")) { p.dotted[i] = true; t = t.Substring(0, t.Length - 2); }
                p.words[i] = WordKey(t);
                p.groupEnd[i] = groupEnds[i];
            }
            tmpTokens.Clear();
            Phrases[id] = p;
            PhraseList.Add(p);
            return p;
        }

        /// Phrase des glyphes gravés sur un objet (« item_<id> »), ou null s'il n'en porte pas.
        public static PhraseDef ItemGlyphs(ItemDef d)
        {
            return d != null && d.glyphs.Length > 0 ? Phrase("item_" + d.id) : null;
        }

        /// Les 40 mots (bible § 5.4, dans son ordre : c'est aussi l'ordre des cases de l'atlas), puis les phrases
        /// du chapitre 1 (chapitre1-textes.md § 10.3, berceuse et Pierre : bible § 5.5).
        static void BuildLangue()
        {
            W("aul", "flamme", "Flamme, lumière, chaleur ; allumer.", "Une goutte, pointe en haut (la Flamme).", "Pierre d'Écho de la Galerie des Veilleurs");
            W("ten", "tenir", "Lanterne ; tenir, garder.", "Un carré surmonté d'une anse (la Lanterne).", "Pierre d'Écho de la Galerie des Veilleurs");
            W("vi", "voir", "Œil ; voir, regarder.", "Une amande couchée, un point au centre (l'Œil).");
            W("hal", "brume", "Brume, souffle.", "Trois ondes empilées (la Vague).");
            W("nô", "non", "Non, ne… pas.", "Une flamme renversée, pointe en bas.");
            W("kel", "fermé", "Fermé ; fermer.", "Une barre épaisse, couchée (le trait du poinçon de Bram).", "Bram, le poinçon de son père");
            W("or", "tout", "Tout, tous, ensemble.", "Un cercle fermé.");
            W("vé", "partir", "Aller, partir ; va-t'en.", "Un chevron pointé vers la droite.");
            W("ar", "avant", "Avant.", "Un petit chevron pointé vers la gauche, posé sur un trait.");
            W("ul", "après", "Après, plus tard, derrière.", "Un petit chevron pointé vers la droite, posé sur un trait.");
            W("tô", "ici", "Ici.", "Un trait debout planté sur un point.");
            W("sé", "moi", "Moi, je.", "Un trait debout coiffé d'une petite flamme.");
            W("sa", "toi", "Toi, tu.", "Une petite flamme seule, penchée vers celui qui lit.");
            W("ané", "nous", "Nous, les nôtres.", "Deux petites flammes côte à côte dans un cercle.");
            W("lenn", "petit", "Petit, enfant ; « lenn-a » : mon petit.", "Une flamme minuscule sous une anse de lanterne.");
            W("vel", "Veilleur", "Veilleur ; veiller.", "Une lanterne avec un œil ouvert dedans (le sceau du Guetteur).");
            W("ilé", "nom", "Nom.", "Une petite lanterne vide dans un cercle.");
            W("mour", "nuit", "Nuit.", "Une lanterne vide posée sur une onde.");
            W("ven", "venir", "Venir ; viens.", "Un chevron pointé vers le bas, au-dessus d'une onde.");
            W("oun", "rentrer", "Revenir, rentrer chez soi.", "Un chevron recourbé qui revient sous l'anse d'une lanterne.", "Maëlle, à l'aube de la nuit bleue");
            W("han", "porte", "Porte, passage ; ouvrir.", "Deux traits debout sous une anse : une arche.", "Pierre d'Écho de la Galerie des Veilleurs");
            W("kor", "nord", "Nord.", "Un œil posé au sommet de trois ondes.");
            W("tenna", "maison", "Maison, foyer.", "Une lanterne avec un point au centre.");
            W("ilo", "eau", "Eau.", "Une seule onde, longue et basse.");
            W("iss", "froid", "Froid ; bleu (flamme sans chaleur).", "Une flamme creuse, contour seul.");
            W("ru", "vivant", "Vivant, chaud.", "Une flamme pleine, un point au cœur.");
            W("fen", "s'éteindre", "S'éteindre en paix ; mourir, dormir.", "Une flamme couchée sur le côté.");
            W("maël", "souvenir", "Souvenir ; se souvenir.", "Un œil fermé (un arc), un point dessous.");
            W("nia", "visage", "Visage.", "Un cercle avec deux points.");
            W("dar", "pierre", "Pierre.", "Un carré plein.");
            W("hou", "peur", "Peur.", "Une flamme traversée d'une onde.");
            W("lia", "chant", "Chant, berceuse ; chanter.", "Trois petites ondes qui montent d'une flamme.");
            W("tem", "attendre", "Attendre.", "Un œil sous une barre : un œil qui ne se ferme pas.");
            W("kar", "prendre", "Prendre (ce que fait la brume).", "Une onde enroulée autour d'une flamme.");
            W("ri", "rendre", "Rendre, donner.", "Une flamme posée dans un chevron ouvert vers le haut.");
            W("sil", "traverser", "Traverser, passer l'eau.", "Un chevron qui enjambe une onde.");
            W("an", "entendre", "Entendre, écouter.", "Un point entre deux ondes courbes.");
            W("ia", "un", "Un.", "Un point.");
            W("rhé", "deux", "Deux.", "Deux points côte à côte.");
            W("ess", "trois", "Trois.", "Trois points en triangle.", "Oriane, le compte des passeurs");

            // --- Ce que disent les Échos du chapitre 1 (traductions cachées : ne plus les changer, bible § 9).
            P("lanternier_cri", "nô · aul · iss", "N'allume pas le bleu.", "Lanternier noyé");
            P("lanternier_alerte", "ia · rhé · ess", "Un, deux, trois.", "Lanternier noyé");
            P("sonneur_cri", "oun oun · ar · mour", "Rentrez avant la nuit.", "Le Sonneur noyé");
            P("sonneur_alerte", "oun oun", "Rentrez !", "Le Sonneur noyé");
            P("sonneur_phase2", "mour · ven", "La nuit vient !", "Le Sonneur noyé");
            P("cirier_cri", "maël · ané", "Souvenez-vous de nous.", "Cirier pâle");
            P("cirier_alerte", "nô · tô", "Pas là !", "Cirier pâle");
            P("armure_cri", "ten · kel", "Tiens fermé.", "Armure en veille");
            P("armure_mort", "fen", "Enfin. Je m'éteins.", "Armure en veille");
            P("passeur_cri", "sé oun · ess mour", "Je reviens. Trois nuits.", "Le Passeur noyé");
            P("passeur_alerte", "sil", "Je traverse !", "Le Passeur noyé");
            P("passeur_phase2", "tem · sé", "Attends-moi.", "Le Passeur noyé");
            P("passeur_mort", "oun", "Je rentre.", "Le Passeur noyé");
            P("ancel_cri", "han kel · vé", "La porte est fermée. Va-t'en.", "Le Veilleur sans visage");
            P("ancel_alerte", "vé", "Écarte-toi !", "Le Veilleur sans visage");
            P("ancel_mouchage", "nô · nô", "Non… non…", "Le Veilleur sans visage");
            P("ancel_phase2", "vi · vi", "Il regarde. Il regarde.", "Le Veilleur sans visage");
            P("ancel_resiste", "ten · ten", "Tenir… tenir…", "Le Veilleur sans visage");
            P("ancel_fin", "oun lenn-a · ar · mour", "Rentre, mon petit. Avant la nuit.", "Dernière phrase d'Ancel");
            P("cerf_lanterne", "ven", "Viens.", "La lanterne brisée du Cerf");
            P("sceau", "vel", "Veilleur.", "Le sceau du Guetteur");
            P("socle", "vel", "Veilleur.", "Le socle sans statue");
            // Pierre d'Écho de la Galerie : les 3 premiers glyphes sont brisés et ne s'apprennent pas.
            P("pierre_galerie", "!vel !vel · !fen · tô · ten · aul · ten · han", "Ici dorment les Veilleurs. Ils ont tenu la flamme. Ils tiennent la porte.", "Pierre d'Écho de la Galerie");
            // La berceuse (Carnet) : Maëlle la chante sans glyphes ; le Carnet la montre vers par vers.
            P("berceuse_1", "mour ven · ten aul", "La nuit vient, garde la flamme.", "Berceuse de Maëlle");
            P("berceuse_2", "hal ven · han kel", "La brume vient, ferme la porte.", "Berceuse de Maëlle");
            P("berceuse_3", "oun · oun · lenn-a", "Reviens, reviens, mon petit,", "Berceuse de Maëlle");
            P("berceuse_4", "oun · ar · mour", "reviens avant la nuit.", "Berceuse de Maëlle");
            // Glyphes gravés sur des objets (fiche de l'objet).
            foreach (var kv in Items)
                if (kv.Value.glyphs.Length > 0) P("item_" + kv.Key, kv.Value.glyphs, "", kv.Value.name);
            CheckLangue();
        }

        /// Vérification au démarrage, dans l'éditeur seulement : chaque mot d'une phrase existe, chaque phrase d'un
        /// monstre existe, chaque mot appris par une quête, une réplique ou un objet à toucher existe.
        static void CheckLangue()
        {
#if UNITY_EDITOR
            foreach (var p in PhraseList)
                for (int i = 0; i < p.words.Length; i++)
                    if (Word(p.words[i]) == null) Debug.LogError("Langue : mot inconnu « " + p.words[i] + " » dans la phrase " + p.id);
            foreach (var kv in Monsters)
            {
                var m = kv.Value;
                foreach (var id in new[] { m.echoCry, m.echoAlert, m.echoPhase2, m.echoPhase3, m.echoDeath, m.echoSnuff, m.firstKillPhrase })
                    if (!string.IsNullOrEmpty(id) && Phrase(id) == null) Debug.LogError("Langue : phrase inconnue « " + id + " » (" + m.id + ")");
            }
            foreach (var q in Quests)
                if (q.teachWord.Length > 0 && Word(q.teachWord) == null) Debug.LogError("Langue : mot inconnu « " + q.teachWord + " » (quête " + q.id + ")");
            foreach (var kv in Props)
                foreach (var w in kv.Value.words.Split(' '))
                    if (w.Length > 0 && Word(w) == null) Debug.LogError("Langue : mot inconnu « " + w + " » (objet " + kv.Key + ")");
#endif
        }
    }

    /// Partie « langue des Échos » du chef d'orchestre : mots appris (avec leur source), phrases entendues et
    /// comprises, bulles de combat, conditions « mot: », « mots: », « phrase: », sauvegarde.
    public partial class Game
    {
        readonly HashSet<string> wordsKnown = new HashSet<string>();
        readonly List<string> wordOrder = new List<string>();           // ordre d'apprentissage (sauvegarde)
        readonly Dictionary<string, string> wordSrc = new Dictionary<string, string>();
        readonly HashSet<string> heard = new HashSet<string>();
        public readonly List<string> heardOrder = new List<string>();   // phrases entendues, dans l'ordre (Carnet)
        readonly HashSet<string> understood = new HashSet<string>();    // phrases comprises (l'XP n'est donnée qu'une fois)
        readonly HashSet<int> criedPacks = new HashSet<int>();          // meutes qui ont déjà crié pendant cette visite
        /// Change quand un mot est appris ou une phrase entendue : les affichages refont leur mise en page.
        public int wordsStamp;
        /// Un mot a été appris depuis la dernière ouverture du Carnet : point doré sur l'icône Quêtes (non sauvegardé).
        public bool carnetNew;
        // Bulle d'Écho en cours (une seule à l'écran).
        public Actor echoWho;
        public PhraseDef echoPhrase;
        public float echoStart, echoUntil;
        float echoQuietUntil;
        readonly List<string> learnTmp = new List<string>();

        public bool Knows(string wordId) { return wordId != null && wordsKnown.Contains(wordId); }
        public int WordsKnown { get { return wordsKnown.Count; } }
        public bool Heard(string phraseId) { return phraseId != null && heard.Contains(phraseId); }

        /// Vrai si tous les mots (non brisés) de la phrase sont connus.
        public bool PhraseKnown(PhraseDef p)
        {
            if (p == null) return false;
            for (int i = 0; i < p.words.Length; i++)
                if (!p.broken[i] && !wordsKnown.Contains(p.words[i])) return false;
            return true;
        }

        /// Nombre de mots (non brisés) de la phrase, et combien sont connus.
        public int PhraseCount(PhraseDef p, out int known)
        {
            known = 0;
            if (p == null) return 0;
            int n = 0;
            for (int i = 0; i < p.words.Length; i++)
            {
                if (p.broken[i]) continue;
                n++;
                if (wordsKnown.Contains(p.words[i])) known++;
            }
            return n;
        }

        /// Texte de la source d'un mot appris (« Oriane, le compte des passeurs »), refait à l'affichage.
        public string WordSource(string wordId)
        {
            var w = Database.Word(wordId);
            string key;
            if (!wordSrc.TryGetValue(wordId ?? "", out key) || key == "old") return w != null && w.source.Length > 0 ? w.source : "Compris avant cette version du jeu";
            return w != null && w.source.Length > 0 ? w.source : key;
        }

        /// Conditions de la langue (voir Cond) : « mot:id » ou « word:id », « mots:n », « phrase:id ».
        bool CondLangue(string c, out bool result)
        {
            result = false;
            if (c.StartsWith("mot:")) { result = Knows(Database.WordKey(c.Substring(4))); return true; }
            if (c.StartsWith("word:")) { result = Knows(Database.WordKey(c.Substring(5))); return true; }
            if (c.StartsWith("mots:"))
            {
                int n;
                result = int.TryParse(c.Substring(5), out n) && wordsKnown.Count >= n;
                return true;
            }
            if (c.StartsWith("phrase:")) { result = PhraseKnown(Database.Phrase(c.Substring(7))); return true; }
            return false;
        }

        /// Apprend les mots « ids » (séparés par des espaces). Tout passe par ici : quête, réplique, Pierre d'Écho,
        /// dialogue scripté. Un mot déjà connu ne fait rien. Une seule notification par appel, un seul son ; puis
        /// les phrases entendues qui deviennent comprises rapportent leur XP.
        public void LearnWords(string ids, string source, bool quiet = false)
        {
            if (string.IsNullOrEmpty(ids)) return;
            learnTmp.Clear();
            var parts = ids.Split(' ');
            for (int i = 0; i < parts.Length; i++)
            {
                string id = Database.WordKey(parts[i].Trim());
                if (id.Length == 0 || Database.Word(id) == null || wordsKnown.Contains(id)) continue;
                wordsKnown.Add(id);
                wordOrder.Add(id);
                wordSrc[id] = source ?? "";
                learnTmp.Add(id);
            }
            if (learnTmp.Count == 0) return;
            wordsStamp++;
            encStamp++;
            if (!quiet)
            {
                carnetNew = true;
                string msg;
                if (learnTmp.Count == 1) msg = "Mot appris : " + Database.Word(learnTmp[0]).glossRead;
                else
                {
                    msg = learnTmp.Count + " mots appris : ";
                    for (int i = 0; i < learnTmp.Count; i++) msg += (i > 0 ? " · " : "") + Database.Word(learnTmp[i]).glossRead;
                }
                hud.ToastGold(msg, 4.5f);
                Sfx3(Database.SfxWord, Database.SfxAspectNew, "quete");
                Tip(Database.TipWord);
            }
            learnTmp.Clear();
            CheckUnderstood(quiet);
            // En silence (rattrapage d'une ancienne sauvegarde, au chargement) : la carte n'est pas encore construite.
            if (quiet) return;
            RefreshMarkers();
            UpdateObjective();
        }

        /// Une phrase vient d'être montrée (bulle, dialogue, objet à toucher) : elle s'inscrit au Carnet.
        public void HearPhrase(PhraseDef p)
        {
            if (p == null || !heard.Add(p.id)) return;
            heardOrder.Add(p.id);
            wordsStamp++;
            Tip(Database.TipGlyph);
            CheckUnderstood(false);
        }

        /// Les phrases entendues dont tous les mots sont connus : « Phrase comprise », 25 XP chacune, une fois.
        void CheckUnderstood(bool quiet)
        {
            for (int i = 0; i < heardOrder.Count; i++)
            {
                var p = Database.Phrase(heardOrder[i]);
                if (p == null || understood.Contains(p.id) || !PhraseKnown(p)) continue;
                understood.Add(p.id);
                if (quiet) continue;
                foreach (var h in party) GainXp(h, Database.PhraseXp);
                if (p.tr.Length > 0) hud.ToastGold("Phrase comprise : « " + p.tr + " »", 4.5f);
                Sfx3(Database.SfxPhrase, "quete", null);
            }
        }

        // ------------------------------------------------------------------ bulles de combat

        /// Un Écho parle : sa bulle s'affiche au-dessus de sa tête (Hud.DrawEchoBubble). Une seule bulle à l'écran,
        /// et 8 s de silence après elle ; « force » (boss) passe toujours et remplace la bulle en cours. Le réglage
        /// « Paroles des Échos : non » coupe les bulles ordinaires, jamais celles des boss.
        public void EchoSay(Actor who, string phraseId, bool force)
        {
            var p = Database.Phrase(phraseId);
            if (p == null || who == null || who.dead || modal) return;
            float now = Time.unscaledTime;
            if (!force)
            {
                if (!Settings.echoBubbles || now < echoQuietUntil || (echoWho != null && now < echoUntil)) return;
            }
            echoWho = who;
            echoPhrase = p;
            echoStart = now;
            HearPhrase(p);
            echoUntil = now + (PhraseKnown(p) ? Database.EchoBubbleKnown : Database.EchoBubbleTime);
            echoQuietUntil = echoUntil + Database.EchoBarkGap;
            Sfx(Database.SfxEcho, null);
        }

        /// Cri d'engagement d'une meute d'Échos : seul le premier membre qui repère parle, une fois par visite.
        public void EchoPackCry(Actor m)
        {
            if (m == null || m.mob == null || m.mob.echoCry.Length == 0) return;
            if (m.pack > 0 && !criedPacks.Add(m.pack)) return;
            EchoSay(m, m.mob.echoCry, m.mob.boss);
        }

        /// Nouvelle carte : les meutes pourront de nouveau crier, la bulle en cours disparaît.
        void EchoNewMap()
        {
            criedPacks.Clear();
            echoWho = null;
            echoPhrase = null;
        }

        // ------------------------------------------------------------------ sauvegarde

        void ResetLangue()
        {
            wordsKnown.Clear();
            wordOrder.Clear();
            wordSrc.Clear();
            heard.Clear();
            heardOrder.Clear();
            understood.Clear();
            carnetNew = false;
            wordsStamp++;
            EchoNewMap();
        }

        void SaveLangue(SaveData s)
        {
            for (int i = 0; i < wordOrder.Count; i++)
            {
                string src;
                s.words.Add(wordOrder[i]);
                s.wordSrc.Add(wordSrc.TryGetValue(wordOrder[i], out src) ? src : "");
            }
            s.heard.AddRange(heardOrder);
            s.understood.AddRange(understood);
        }

        void LoadLangue(SaveData s)
        {
            ResetLangue();
            if (s.words != null)
                for (int i = 0; i < s.words.Count; i++)
                {
                    string id = s.words[i];
                    if (Database.Word(id) == null || !wordsKnown.Add(id)) continue;     // mot inconnu : ignoré
                    wordOrder.Add(id);
                    wordSrc[id] = s.wordSrc != null && i < s.wordSrc.Count ? s.wordSrc[i] : "old";
                }
            if (s.heard != null)
                for (int i = 0; i < s.heard.Count; i++)
                    if (Database.Phrase(s.heard[i]) != null && heard.Add(s.heard[i])) heardOrder.Add(s.heard[i]);
            if (s.understood != null)
                for (int i = 0; i < s.understood.Count; i++) understood.Add(s.understood[i]);
        }

        /// Sauvegarde d'avant le chapitre 1 (fichier < 8), une fois au chargement : on apprend, sans bruit, les mots
        /// dont la source est déjà passée (« Les balises éteintes » rendue : « ess » ; nuit bleue finie : « oun » et
        /// la berceuse). Une seule notification.
        void ConvertLangue()
        {
            int before = wordsKnown.Count;
            if (Cond("quest:q_balises")) LearnWords("ess", "q:q_balises", true);
            if (Cond("quest:q_nuit"))
            {
                LearnWords("oun", "s:aube", true);
                flags.Add(Database.FlagLullaby);
            }
            if (Cond("flag:prop_pierre_galerie")) LearnWords("aul ten han", "p:pierre_galerie", true);
            if (Cond("quest:q_fer")) LearnWords("kel", "q:q_fer", true);
            int got = wordsKnown.Count - before;
            if (got > 0) hud.Toast("Langue des Échos : " + got + (got > 1 ? " mots déjà compris" : " mot déjà compris"));
        }
    }
}

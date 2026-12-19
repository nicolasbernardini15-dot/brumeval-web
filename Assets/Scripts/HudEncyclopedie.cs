using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.13 : l'onglet Encyclopédie de la fenêtre (suite de Hud.cs), et les dessins communs des légendaires
    /// (liseré de rareté, étoile, lignes d'aspect d'une fiche d'objet). Même cadre, mêmes plaques, même parchemin
    /// que les fenêtres de la 0.12. Cinq sous-onglets : Bestiaire, Objets, Aspects (= le recueil), Compétences,
    /// Lieux. À gauche des pastilles de filtre et une grille de cases ; à droite la fiche, qui défile, avec des
    /// liens vers les autres fiches et « Retour ». Ce que le joueur a découvert est dans Encyclopedie.cs (Game) ;
    /// les fiches ne sont refaites que lorsqu'elles changent (fiche ouverte, héros comparé, niveau d'objet, découverte).
    public partial class Hud
    {
        const int EncBest = 0, EncObj = 1, EncAsp = 2, EncSkill = 3, EncPlace = 4, EncTabCount = 5;
        static readonly string[] EncTabNames = { "Bestiaire", "Objets", "Aspects", "Compétences", "Lieux" };
        static readonly string[] EncTabShort = { "Bestiaire", "Objets", "Aspects", "Compét.", "Lieux" };
        static readonly string[] EncPlateImages = { "plaque_bestiaire", "plaque_objets", "", "", "plaque_lieux" };
        static readonly string[] EncKinds = { "m", "i", "a", "s", "zn" };   // genres des fiches de chaque sous-onglet
        const float EncPlateH = 40f, EncHeadH = 24f, EncChipH = 34f, EncGap = 8f;
        const float EncCellMax = 96f, EncCellMin = 56f, EncNameH = 36f, EncCellGap = 8f;
        const float EncCardShare = 0.4f, EncCardMin = 300f;
        const float EncPicSize = 84f;
        // Pastilles de filtre : un code par pastille.
        const int ChipAround = 1, ChipPlain = 2, ChipElite = 3, ChipBoss = 4, ChipUnbeaten = 5, ChipConso = 10, ChipQuest = 11;
        const int ChipRar0 = 20, ChipGroup = 30, ChipCodex = 40, ChipSeen = 41, ChipUnknown = 42, ChipHero = 43;
        const int ChipZones = 50, ChipNpcs = 51, ChipShops = 52, ChipZone0 = 100, ChipSlot0 = 200, ChipCat0 = 300, ChipCls0 = 400, ChipSkillCat0 = 500;
        // Lignes d'une fiche.
        const int RowTitle = 0, RowSub = 1, RowText = 2, RowQuote = 3, RowHead = 4, RowLink = 5, RowGap = 6, RowButton = 7, RowDots = 8;
        const int ToneText = 0, ToneDim = 1, ToneTitle = 2, ToneGood = 3, ToneBad = 4, ToneLegend = 5, ToneMagic = 6;

        sealed class EncRow
        {
            public int kind, tone, mask;
            public string text = "", link = "";
            public float h, indent;
        }

        // --- État
        int encTab;
        string encSel = "";                             // fiche ouverte (« m:loup », « i:hache_fer »…), "" = aucune
        readonly List<string> encBack = new List<string>();     // fiches précédentes (bouton « Retour »)
        readonly int[] encFilter = { -1, -1, -1, -1, -1 };      // pastille choisie par sous-onglet (-1 = aucune)
        bool encGroupOnly = true;                       // Objets : « Pour mon groupe » (écarte les armes des classes absentes)
        int encIlvl;                                    // Objets : niveau d'objet des chiffres (0 = celui du héros contrôlé)
        int encSkillCls = -1;                           // Compétences : classe montrée (-1 = celle du héros choisi)
        bool encElite;                                  // Bestiaire : chiffres de la version élite
        readonly List<string> encAround = new List<string>();   // monstres présents à l'ouverture, en plein combat
        NpcDef encReturn;                               // encyclopédie ouverte depuis ce marchand : on y retourne en fermant
        int encRetTab, encRetSv;
        // Défilement : la grille, la fiche et la rangée de pastilles ont chacune le leur.
        float encGridScroll, encCardScroll, encChipScroll, encGridH, encCardH, encChipW;
        Rect encGridRect, encCardRect, encChipRect;
        int encDrag;                                    // zone que le doigt fait défiler : 1 grille, 2 fiche, 3 pastilles
        float encScrollTo = -1f;                        // « Que peut-il lâcher ? » : la fiche saute à cette hauteur
        // Liste de la grille, refaite quand le sous-onglet, le filtre, le héros ou les découvertes changent.
        readonly List<string> encKeys = new List<string>();
        readonly List<object> encObjs = new List<object>();
        readonly List<string> encNames = new List<string>();
        int lTab = -1, lFilter, lHero, lCls, lStamp = -1, lAround;
        bool lGroup;
        // Lignes de la fiche, refaites à son ouverture ou quand le héros comparé, le niveau d'objet ou une découverte change.
        readonly List<EncRow> encRows = new List<EncRow>();
        int encRowCount, rStamp = -1, rIlvl, rLevel;
        string rFor = "";
        Actor rHero;
        bool rElite;
        float rWidth;
        Texture encHeadPic;
        Rect encHeadUv = new Rect(0f, 0f, 1f, 1f);
        string encHeadTitle = "", encHeadSub = "", encHeadSub2 = "", encHeadRight = "";
        Color encHeadTint = Color.white, encHeadDisc = Color.gray;
        int encHeadTone, encHeadFrame = -1;
        AspectDef encHeadAspect;
        int encHeadAspectState;
        // Pastilles de chaque sous-onglet (préparées une fois).
        List<string>[] encChipText;
        List<int>[] encChipCode;
        // Compteurs des plaques, refaits quand une découverte arrive.
        readonly string[] encPlateText = new string[EncTabCount];
        string encPercentText = "";
        int cStamp = -1;
        // Images et styles propres à l'encyclopédie et aux légendaires.
        Texture2D uiStar, texStar;
        readonly Texture2D[] uiEncPlate = new Texture2D[EncTabCount];
        GUIStyle sEncQuote, sEncPlate;
        static readonly GUIContent encTmp = new GUIContent();
        // Petits caches de texte des fiches d'objet (aspect sans effet, légendaire remplacé).
        ItemDef aspNoteFor, legCmpFor;
        ClassDef aspNoteCls;
        string aspNote = "", legCmpWorn = "", legCmpSwap = "", legCmpOther = "", legCmpWornAsp = "";

        // ------------------------------------------------------------------ dessins communs des légendaires

        void EncPrepareUi()
        {
            uiStar = Art.UiImage("etoile_legendaire");
            texStar = Art.UiStar;
            for (int i = 0; i < EncTabCount; i++) uiEncPlate[i] = Art.UiImage(EncPlateImages[i]);
        }

        void EncStyles()
        {
            if (sEncQuote != null) return;
            sEncQuote = TextStyle(15, TextAnchor.UpperLeft, Color.white, true);
            sEncQuote.fontStyle = FontStyle.Italic;
            sEncQuote.clipping = TextClipping.Clip;
            sEncPlate = TextStyle(16, TextAnchor.MiddleCenter, Color.white, false);
            sEncPlate.fontStyle = FontStyle.Bold;
            sEncPlate.clipping = TextClipping.Clip;
        }

        /// Hauteur d'un texte qui passe à la ligne dans « w » de large.
        static float TextH(GUIStyle st, string text, float w)
        {
            if (string.IsNullOrEmpty(text)) return 0f;
            encTmp.text = text;
            float h = st.CalcHeight(encTmp, Mathf.Max(40f, w));
            // Repli si la mesure échoue : environ 7,6 points de large par lettre à cette taille.
            if (h < 4f) h = Mathf.Ceil(text.Length * 7.6f / Mathf.Max(60f, w)) * 19f + 4f;
            return h;
        }

        /// Cadre fait de quatre traits (liseré d'une case).
        static void FrameLines(Rect r, Color c, float w)
        {
            Panel(new Rect(r.x, r.y, r.width, w), c);
            Panel(new Rect(r.x, r.yMax - w, r.width, w), c);
            Panel(new Rect(r.x, r.y + w, w, r.height - 2f * w), c);
            Panel(new Rect(r.xMax - w, r.y + w, w, r.height - 2f * w), c);
        }

        /// Petite étoile des légendaires : l'image UI/etoile_legendaire si elle existe, sinon l'étoile dessinée
        /// par le code, teintée.
        void StarAt(Rect r, Color c)
        {
            if (uiStar != null) Tint(uiStar, r, new Color(1f, 1f, 1f, c.a));
            else if (texStar != null) Tint(texStar, r, c);
        }

        /// Liseré d'une case d'objet à la couleur de sa rareté : bleu et jaune (2 points), orange (3 points) avec
        /// une lueur qui respire et, si « star », une petite étoile dans le coin haut gauche (le coin haut droit
        /// est pris par la flèche de comparaison). Rien pour un objet commun.
        void RarityFrame(Rect r, int rarity, bool star)
        {
            rarity = Mathf.Clamp(rarity, 0, Database.RarityFrameWidth.Length - 1);
            int px = Database.RarityFrameWidth[rarity];
            if (px <= 0) return;
            var c = Database.RarityFrame[rarity];
            if (rarity >= Database.RarLegend)
            {
                float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2f * Mathf.PI / Database.LegendBreath);
                Tint(texGlow, Scaled(r, 1.12f), new Color(c.r, c.g, c.b, 0.22f + 0.22f * k));
            }
            FrameLines(new Rect(r.x + 3f, r.y + 3f, r.width - 6f, r.height - 6f), new Color(c.r, c.g, c.b, 0.9f), px);
            if (rarity >= Database.RarLegend && star)
            {
                float s2 = Mathf.Max(14f, r.width * 0.26f);
                StarAt(new Rect(r.x + 5f, r.y + 5f, s2, s2), c);
            }
        }

        /// Icône d'un aspect : l'image de sa catégorie (Icons/aspect_…), sinon un disque à la couleur de la
        /// catégorie avec l'étoile. « state » : 0 inconnu (sombre), 1 vu, 2 au recueil (plein, liseré orange).
        void AspectIcon(Rect r, AspectDef a, int state)
        {
            var c = Database.AspectCatColors[(int)a.cat];
            if (state <= 0)
            {
                Tint(texDisc, r, new Color(0.08f, 0.08f, 0.1f, 0.9f));
                Tint(texRing, r, new Color(c.r, c.g, c.b, 0.5f));
                return;
            }
            var pic = Art.Icon(a.icon);
            float k = state >= 2 ? 1f : 0.6f;
            if (pic != null) Tint(pic, r, new Color(1f, 1f, 1f, state >= 2 ? 1f : 0.7f));
            else
            {
                Tint(texDisc, r, new Color(c.r * k, c.g * k, c.b * k, 0.95f));
                StarAt(Scaled(r, 0.56f), new Color(1f, 1f, 1f, 0.9f));
            }
            Tint(texRing, r, state >= 2 ? Database.RarityFrame[Database.RarLegend] : new Color(c.r, c.g, c.b, 0.8f));
        }

        static string AspectOwner(AspectDef a)
        {
            return a.cls.Length == 0 ? "Toutes classes" : Database.Class(a.cls).name;
        }

        /// Lignes de l'aspect dans une fiche d'objet : l'étoile et son nom, son texte avec la valeur, puis la
        /// fourchette en gris. Tout en gris, avec « Sans effet pour… », si la classe de « h » ne s'en sert pas.
        /// Renvoie la hauteur atteinte.
        float AspectLines(float x, float y, float w, ItemDef d, Actor h)
        {
            var a = Database.Aspect(d.aspectId);
            if (a == null) return y;
            var old = GUI.color;
            bool serves = h == null || Database.AspectServes(a, h.cls);
            if (!ReferenceEquals(d, aspNoteFor) || !ReferenceEquals(h != null ? h.cls : null, aspNoteCls))
            {
                aspNoteFor = d;
                aspNoteCls = h != null ? h.cls : null;
                aspNote = serves ? d.aspectRange : "Sans effet pour la classe " + h.cls.name + " (aspect : " + AspectOwner(a) + ")";
            }
            Color c = serves ? kRarity[Database.RarLegend] : kDim;
            y += 2f;
            StarAt(new Rect(x, y + 2f, 16f, 16f), c);
            GUI.color = c;
            GUI.Label(new Rect(x + 20f, y, w - 20f, 20f), d.aspectName, sWLine);
            y += 21f;
            float th = TextH(sWSmall, d.aspectText, w);
            GUI.Label(new Rect(x, y, w, th), d.aspectText, sWSmall);
            y += th;
            GUI.color = kDim;
            float nh = serves ? 19f : TextH(sWSmall, aspNote, w);
            GUI.Label(new Rect(x, y, w, nh), aspNote, serves ? sWLine : sWSmall);
            GUI.color = old;
            return y + nh + 2f;
        }

        /// Dans la comparaison d'une fiche d'objet : l'aspect de l'objet porté au même emplacement (« Porté : … »),
        /// et, si « h » porte déjà un légendaire ailleurs, celui que cet objet remplacerait (un seul par héros).
        float LegendCompare(float x, float y, float w, float yMax, ItemDef d, Actor h)
        {
            int slot = Database.EquipSlot(d.kind);
            if (h == null || slot < 0 || d.aspectId.Length == 0) return y;
            var worn = Database.Item(h.gear[slot]);
            int other = Database.IsLegend(d) && Database.CanWear(d, h.cls) && !ReferenceEquals(worn, d) ? Game.OtherLegendSlot(h, slot) : -1;
            string otherId = other >= 0 ? h.gear[other] : "";
            string wornAsp = worn != null && !ReferenceEquals(worn, d) ? worn.aspectName : "";
            if (!ReferenceEquals(d, legCmpFor) || legCmpOther != otherId || legCmpWornAsp != wornAsp)
            {
                legCmpFor = d;
                legCmpOther = otherId;
                legCmpWornAsp = wornAsp;
                legCmpWorn = wornAsp.Length > 0 ? "Porté : " + wornAsp : "";
                var od = Database.Item(otherId);
                legCmpSwap = od != null ? "Remplacera " + od.name + " (" + Database.EquipNames[other] + ") : un seul légendaire par héros" : "";
            }
            var old = GUI.color;
            GUI.color = kRarity[Database.RarLegend];
            if (legCmpWorn.Length > 0 && y + 20f <= yMax)
            {
                GUI.Label(new Rect(x, y, w, 20f), legCmpWorn, sWLine);
                y += 21f;
            }
            if (legCmpSwap.Length > 0)
            {
                float sh = TextH(sWSmall, legCmpSwap, w);
                if (y + sh <= yMax)
                {
                    GUI.Label(new Rect(x, y, w, sh), legCmpSwap, sWSmall);
                    y += sh + 2f;
                }
            }
            GUI.color = old;
            return y;
        }

        /// Écran Sac, sous le héros : la ligne de l'aspect de son légendaire (gris s'il est sans effet pour sa
        /// classe). Vrai quand on la touche (la bulle du légendaire s'ouvre).
        bool DollAspect(Actor h, Rect r)
        {
            var d = h.aspSlot >= 0 ? Database.Item(h.gear[h.aspSlot]) : null;
            if (d == null || d.aspectName.Length == 0) return false;
            var old = GUI.color;
            Color c = h.aspect != null ? RarityColors[Database.RarLegend] : Dim;
            StarAt(new Rect(r.x + 4f, r.y + 3f, 18f, 18f), c);
            GUI.color = c;
            GUI.Label(new Rect(r.x + 26f, r.y, r.width - 30f, r.height), d.aspectName, sWLine);
            GUI.color = old;
            return Tap(r);
        }

        // ------------------------------------------------------------------ ouverture

        /// Ouvre la fenêtre sur l'encyclopédie, à la fiche « key » (« m:loup », « i:hache_fer », « a:asp_vertige »,
        /// « s:tourbillon », « z:marais », « n:forgeron »), ou seulement sur le bon sous-onglet (« a: »).
        public void OpenEnc(string key)
        {
            if (mode != Mode.Menu) OpenMenu(TabEnc);
            else if (menuTab != TabEnc)
            {
                menuTab = TabEnc;
                bagSel = "";
                bagWorn = -1;
                dropArmed = false;
                ResetList();
                g.Sfx(Feel.SfxUiTab, null);
            }
            if (mode != Mode.Menu || menuTab != TabEnc) return;     // la fenêtre vient d'être refermée dans cette image
            EncGo(key, false);
            encBack.Clear();
        }

        /// Depuis la fenêtre d'un marchand : l'encyclopédie s'ouvre, et on revient chez lui en la refermant.
        void OpenEncFromShop(string key)
        {
            var back = shopNpc;
            int tab = shopTab, sv = shopSv;
            ShopClosing();
            OpenEnc(key);
            if (mode != Mode.Menu) return;
            encReturn = back;
            encRetTab = tab;
            encRetSv = sv;
        }

        void EncAfterClose()
        {
            if (encReturn == null) return;
            var back = encReturn;
            encReturn = null;
            OpenShop(back);
            if (ShopHasTab(encRetTab)) shopTab = encRetTab;
            shopSv = encRetSv;
        }

        /// L'onglet Encyclopédie vient de s'afficher. En plein combat (un ennemi à moins de 8 cases, ou un boss
        /// qui se bat), on va droit au but : bestiaire, filtre « Autour de toi », fiche de la cible (le boss avant tout).
        void EncOnOpen()
        {
            encAround.Clear();
            encDrag = 0;
            var L = g.Leader;
            if (L == null || !g.started) return;
            var boss = g.BossFight() ? g.bossActive : null;
            if (boss != null && !boss.dead) EncAddAround(boss);
            if (L.target != null && !L.target.dead && (L.target.Pos - L.Pos).magnitude <= Database.EncFightRange) EncAddAround(L.target);
            var mobs = g.mobs;
            float r2 = Database.EncFightRange * Database.EncFightRange;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m != null && !m.dead && (m.Pos - L.Pos).sqrMagnitude <= r2) EncAddAround(m);
            }
            if (encAround.Count == 0)
            {
                if (encFilter[EncBest] == ChipAround) encFilter[EncBest] = -1;
                return;
            }
            encTab = EncBest;
            encFilter[EncBest] = ChipAround;
            encGridScroll = 0f;
            encBack.Clear();
            encSel = "";
            EncGo("m:" + encAround[0], false);
        }

        void EncAddAround(Actor m)
        {
            if (m.mob == null) return;
            // Une élite nommée d'abord (sa propre fiche), puis le monstre de base.
            if (m.EliteName.Length > 0)
            {
                string key = Database.EncMobKey(m.mob.id, m.EliteName);
                if (Database.EncMobOf(key) != null && !encAround.Contains(key))
                {
                    g.EncMeet(key);
                    encAround.Add(key);
                }
            }
            if (encAround.Contains(m.mob.id)) return;
            g.EncMeet(m.mob.id);
            encAround.Add(m.mob.id);
        }

        static int EncTabOf(char kind)
        {
            switch (kind)
            {
                case 'm': return EncBest;
                case 'i': return EncObj;
                case 'a': return EncAsp;
                case 's': return EncSkill;
                default: return EncPlace;
            }
        }

        /// Ouvre la fiche « key ». « push » : la fiche en cours va dans l'historique de « Retour ».
        void EncGo(string key, bool push)
        {
            if (string.IsNullOrEmpty(key)) return;
            int tab = EncTabOf(key[0]);
            if (tab != encTab)
            {
                encTab = tab;
                encGridScroll = 0f;
                encChipScroll = 0f;
            }
            if (key.Length <= 2)
            {
                // Seulement le sous-onglet (« a: » : le recueil des aspects).
                encSel = "";
                return;
            }
            if (EncResolve(key) == null) return;
            if (push && encSel.Length > 0 && encSel != key)
            {
                encBack.Add(encSel);
                if (encBack.Count > Database.EncHistory) encBack.RemoveAt(0);
            }
            encSel = key;
            encCardScroll = 0f;
            encScrollTo = -1f;
            rFor = "";
            g.EncLooked(key);
            if (key[0] == 's')
            {
                // Une compétence : on montre la classe qui la possède (l'Esquive : celle du héros choisi).
                var cur = EncSkillClass(g.party.Count > 0 ? g.party[Mathf.Clamp(menuHero, 0, g.party.Count - 1)] : null);
                if (cur == null || cur.Index(key.Substring(2)) < 0)
                {
                    var owner = Database.EncSkillOwner(key.Substring(2));
                    if (owner != null) encSkillCls = Database.Classes.IndexOf(owner);
                }
            }
            g.Sfx(Database.SfxPage, Feel.SfxUiTab);
        }

        /// Ce que désigne une clé de fiche : EncMob, ItemDef, AspectDef, SkillDef, MapDef ou NpcDef (null si rien).
        static object EncResolve(string key)
        {
            if (key == null || key.Length <= 2) return null;
            string id = key.Substring(2);
            switch (key[0])
            {
                case 'm': return Database.EncMobOf(id);
                case 'i':
                    var d = Database.Item(id);
                    return d != null && !d.generated ? d : null;
                case 'a': return Database.Aspect(id);
                case 's':
                    var c = Database.EncSkillOwner(id);
                    return c != null ? c.skills[c.Index(id)] : null;
                case 'z':
                    MapDef map;
                    return Database.Maps.TryGetValue(id, out map) ? map : null;
                case 'n':
                    NpcDef npc;
                    return Database.Npcs.TryGetValue(id, out npc) ? npc : null;
                default: return null;
            }
        }

        ClassDef EncSkillClass(Actor h)
        {
            if (encSkillCls >= 0 && encSkillCls < Database.Classes.Count) return Database.Classes[encSkillCls];
            return h != null ? h.cls : (Database.Classes.Count > 0 ? Database.Classes[0] : null);
        }

        int EncItemLevel()
        {
            if (encIlvl > 0) return Mathf.Clamp(encIlvl, 1, Database.MaxItemLv);
            var L = g.Leader;
            return Mathf.Clamp(L != null ? L.level : 1, 1, Database.MaxItemLv);
        }

        // ------------------------------------------------------------------ défilement au doigt

        /// Défilement de l'encyclopédie : la fiche, la grille ou la rangée de pastilles, selon l'endroit où le
        /// doigt s'est posé (appelé par Tick à la place de TickScroll).
        void EncTickScroll()
        {
            var ptrs = InputBridge.Pointers;
            for (int n = 0; n < ptrs.Count; n++)
            {
                var p = ptrs[n];
                Vector2 q = ToGui(p.pos);
                if (p.began)
                {
                    encDrag = encCardRect.Contains(q) ? 2 : (encGridRect.Contains(q) ? 1 : (encChipRect.Contains(q) ? 3 : 0));
                    dragId = encDrag != 0 ? p.id : NoPointer;
                    dragLast = q;
                    dragTotal = 0f;
                    dragMoved = false;
                    continue;
                }
                if (p.id != dragId) continue;
                Vector2 d = q - dragLast;
                dragLast = q;
                float move = encDrag == 3 ? d.x : d.y;
                dragTotal += Mathf.Abs(move);
                if (dragTotal > DragStart) dragMoved = true;
                if (dragMoved)
                {
                    if (encDrag == 1) encGridScroll -= d.y;
                    else if (encDrag == 2) encCardScroll -= d.y;
                    else if (encDrag == 3) encChipScroll -= d.x;
                }
                if (p.ended) dragId = NoPointer;
            }
        }

        /// Ouvre une zone qui défile verticalement (comme BeginList, mais avec sa propre position).
        void EncBeginScroll(Rect area, ref float pos, float contentH)
        {
            pos = Mathf.Clamp(pos, 0f, Mathf.Max(0f, contentH - area.height));
            var sc = GUI.BeginScrollView(area, new Vector2(0f, pos), new Rect(0f, 0f, area.width - 8f, Mathf.Max(contentH, area.height)), false, false, GUIStyle.none, GUIStyle.none);
            pos = sc.y;
            listRect = area;
            guiOffset = new Vector2(area.x, area.y - pos);
            clipOn = true;
        }

        void EncEndScroll(Rect area, float pos, float contentH)
        {
            GUI.EndScrollView();
            guiOffset = Vector2.zero;
            clipOn = false;
            if (contentH <= area.height + 1f) return;
            float k = area.height / contentH;
            Panel(new Rect(area.xMax - 5f, area.y + (pos / contentH) * area.height, 4f, area.height * k), new Color(1f, 1f, 1f, 0.4f));
        }

        // ------------------------------------------------------------------ l'onglet

        /// L'onglet Encyclopédie : plaques des sous-onglets (avec leurs compteurs), « Ton encyclopédie : 42 % »,
        /// puis à gauche les pastilles et la grille, à droite la fiche. Sur un écran étroit (4:3), la grille passe
        /// à 3 colonnes et la fiche s'ouvre par-dessus, avec « Liste » pour revenir.
        void DrawEncTab(Actor h, Rect a)
        {
            EncStyles();
            if (encChipText == null) EncBuildChips();
            EncCounters();
            var old = GUI.color;
            bool blink = Mathf.Repeat(Time.unscaledTime, 1f) < 0.65f;
            bool narrow = a.width < Database.EncNarrow;

            // --- Plaques des sous-onglets.
            float pw = (a.width - EncGap * (EncTabCount - 1)) / EncTabCount;
            int tabTap = -1;
            for (int i = 0; i < EncTabCount; i++)
            {
                var pr = new Rect(a.x + i * (pw + EncGap), a.y, pw, EncPlateH);
                bool on = i == encTab;
                bool held = Over(pr) && uiDown;
                if (uiButton == null)
                {
                    Box(pr, bxDark);
                    if (on) Box(pr, bxGold);
                }
                else if ((held || on) && uiButtonOn != null) Slice3(Stretch(pr, BtnOnW, BtnOnH), uiButtonOn);
                else Slice3(pr, uiButton);
                float tx = pr.x;
                if (uiEncPlate[i] != null && pw >= 150f)
                {
                    GUI.DrawTexture(new Rect(pr.x + 10f, pr.y + 6f, EncPlateH - 12f, EncPlateH - 12f), uiEncPlate[i]);
                    tx += EncPlateH - 8f;
                }
                sEncPlate.fontSize = pw < 150f ? 14 : 16;
                GUI.color = on ? Gold : (held ? Color.white : Cream);
                Shadow(new Rect(tx, pr.y, pr.xMax - tx, pr.height), encPlateText[i], sEncPlate);
                GUI.color = old;
                // Point doré : une entrée de ce sous-onglet n'a pas encore été regardée.
                if (blink && g.EncAnyNew(EncKinds[i])) Tint(texDisc, new Rect(pr.xMax - 14f, pr.y + 2f, 12f, 12f), Gold);
                if (Tap(pr)) tabTap = i;
            }

            // --- Ligne d'en-tête : la complétion, et à droite le niveau d'objet des chiffres (onglet Objets).
            float hy = a.y + EncPlateH + 4f;
            GUI.color = Dim;
            GUI.Label(new Rect(a.x + 2f, hy, a.width * 0.5f, EncHeadH), encPercentText, sWLine);
            GUI.color = old;
            if (encTab == EncObj) EncLevelStepper(new Rect(a.xMax - 230f, hy - 2f, 230f, EncHeadH + 4f));

            float top = hy + EncHeadH + 4f;
            var body = new Rect(a.x, top, a.width, a.yMax - top);
            bool showCard = encSel.Length > 0;
            Rect left, card;
            if (narrow)
            {
                left = body;
                card = body;
            }
            else
            {
                float cw = Mathf.Max(EncCardMin, Mathf.Floor(body.width * EncCardShare));
                left = new Rect(body.x, body.y, body.width - cw - 14f, body.height);
                card = new Rect(left.xMax + 14f, body.y, cw, body.height);
            }

            encGridRect = new Rect(0f, 0f, 0f, 0f);
            encChipRect = new Rect(0f, 0f, 0f, 0f);
            encCardRect = new Rect(0f, 0f, 0f, 0f);
            string tapped = null;
            if (!narrow || !showCard)
            {
                EncDrawChips(new Rect(left.x, left.y, left.width, EncChipH), h);
                tapped = EncDrawGrid(new Rect(left.x, left.y + EncChipH + 6f, left.width, left.height - EncChipH - 6f), h, narrow ? Database.EncColumnsNarrow : Database.EncColumns, blink);
            }
            string link = null;
            if (showCard) link = EncDrawCard(card, h, narrow);
            else if (!narrow)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 120f), "Touche une case pour ouvrir sa fiche. Les liens soulignés mènent aux autres fiches.", sWSmall);
                GUI.color = old;
            }
            GUI.color = old;

            // Les choix se règlent après le dessin : rien ne change sous les doigts au milieu d'une image.
            if (tabTap >= 0 && tabTap != encTab)
            {
                encTab = tabTap;
                encGridScroll = 0f;
                encChipScroll = 0f;
                encSel = "";
                encBack.Clear();
                g.Sfx(Feel.SfxUiTab, null);
            }
            else if (link != null) EncLink(link);
            else if (tapped != null) EncGo(tapped, false);
        }

        /// Compteurs des plaques et pourcentage total, refaits seulement quand une découverte arrive.
        void EncCounters()
        {
            if (cStamp == g.encStamp + g.codex.Count * 100000) return;
            cStamp = g.encStamp + g.codex.Count * 100000;
            for (int i = 0; i < EncTabCount; i++)
            {
                int have, total;
                g.EncCount(i, out have, out total);
                encPlateText[i] = total > 0 ? EncTabShort[i] + " " + have + "/" + total : EncTabNames[i];
            }
            int seen = g.EncAspectsSeenOnly();
            encPercentText = "Ton encyclopédie : " + g.EncPercent() + " %" + (seen > 0 ? "  ·  aspects vus : " + seen : "");
        }

        /// « Niveau d'objet  [<] 6 [>] » : le niveau auquel les chiffres des fiches d'objets sont calculés.
        void EncLevelStepper(Rect r)
        {
            var old = GUI.color;
            int lv = EncItemLevel();
            GUI.color = Dim;
            sWLine.alignment = TextAnchor.MiddleRight;
            GUI.Label(new Rect(r.x, r.y, r.width - 108f, r.height), "Niveau d'objet", sWLine);
            sWLine.alignment = TextAnchor.MiddleLeft;
            GUI.color = old;
            var bl = new Rect(r.xMax - 104f, r.y, 34f, r.height);
            var br = new Rect(r.xMax - 34f, r.y, 34f, r.height);
            Tint(texDisc, Scaled(bl, 0.9f), new Color(0.05f, 0.06f, 0.1f, 0.8f));
            Tint(texDisc, Scaled(br, 0.9f), new Color(0.05f, 0.06f, 0.1f, 0.8f));
            DrawArrow(bl.center, 18f, new Vector2(-1f, 0f), lv > 1 ? Gold : Dim);
            DrawArrow(br.center, 18f, new Vector2(1f, 0f), lv < Database.MaxItemLv ? Gold : Dim);
            GUI.color = Gold;
            sWRow.alignment = TextAnchor.MiddleCenter;
            GUI.Label(new Rect(bl.xMax, r.y, br.x - bl.xMax, r.height), Num[Mathf.Clamp(lv, 0, Num.Length - 1)], sWRow);
            sWRow.alignment = TextAnchor.MiddleLeft;
            GUI.color = old;
            if (Tap(Grow(bl, 4f)) && lv > 1) encIlvl = lv - 1;
            if (Tap(Grow(br, 4f)) && lv < Database.MaxItemLv) encIlvl = lv + 1;
        }

        // ------------------------------------------------------------------ pastilles de filtre

        void EncBuildChips()
        {
            encChipText = new List<string>[EncTabCount];
            encChipCode = new List<int>[EncTabCount];
            for (int i = 0; i < EncTabCount; i++)
            {
                encChipText[i] = new List<string>();
                encChipCode[i] = new List<int>();
            }
            // Bestiaire : autour de toi, les zones qui ont des monstres, puis le rang.
            EncChip(EncBest, "Autour de toi", ChipAround);
            for (int z = 0; z < Database.EncMaps.Count; z++)
            {
                bool any = false;
                for (int i = 0; i < Database.EncMobs.Count && !any; i++)
                    if (Database.EncMobs[i].zones.Contains(Database.EncMaps[z].id)) any = true;
                if (any) EncChip(EncBest, Database.EncMaps[z].name, ChipZone0 + z);
            }
            EncChip(EncBest, "Ordinaires", ChipPlain);
            EncChip(EncBest, "Élites", ChipElite);
            EncChip(EncBest, "Boss", ChipBoss);
            EncChip(EncBest, "Pas encore vaincus", ChipUnbeaten);
            // Objets.
            EncChip(EncObj, "Pour mon groupe", ChipGroup);
            for (int s2 = 0; s2 < Database.EquipSlots; s2++) EncChip(EncObj, Database.EquipNames[s2], ChipSlot0 + s2);
            EncChip(EncObj, "Consommables", ChipConso);
            EncChip(EncObj, "Quête", ChipQuest);
            for (int r = 0; r < Database.RarityNames.Length; r++) EncChip(EncObj, Database.RarityNames[r], ChipRar0 + r);
            // Aspects.
            EncChip(EncAsp, "Pour ce héros", ChipHero);
            for (int c = 0; c < Database.AspectCatNames.Length; c++) EncChip(EncAsp, Database.AspectCatNames[c], ChipCat0 + c);
            for (int c = 0; c < Database.Classes.Count; c++) EncChip(EncAsp, Database.Classes[c].name, ChipCls0 + c);
            EncChip(EncAsp, "Commun", ChipCls0 + Database.Classes.Count);
            EncChip(EncAsp, "Au recueil", ChipCodex);
            EncChip(EncAsp, "Vus", ChipSeen);
            EncChip(EncAsp, "Inconnus", ChipUnknown);
            // Compétences : la classe, puis la catégorie.
            for (int c = 0; c < Database.Classes.Count; c++) EncChip(EncSkill, Database.Classes[c].name, ChipCls0 + c);
            for (int c = 0; c < Database.CatNames.Length; c++) EncChip(EncSkill, Database.CatNames[c], ChipSkillCat0 + c);
            // Lieux.
            EncChip(EncPlace, "Zones", ChipZones);
            EncChip(EncPlace, "PNJ", ChipNpcs);
            EncChip(EncPlace, "Marchands", ChipShops);
        }

        void EncChip(int tab, string text, int code)
        {
            encChipText[tab].Add(text);
            encChipCode[tab].Add(code);
        }

        /// Rangée des pastilles du sous-onglet, sur une ligne qui défile de côté au doigt. Une pastille allumée
        /// filtre la grille ; la toucher de nouveau l'éteint.
        void EncDrawChips(Rect r, Actor h)
        {
            encChipRect = r;
            var texts = encChipText[encTab];
            var codes = encChipCode[encTab];
            encChipScroll = Mathf.Clamp(encChipScroll, 0f, Mathf.Max(0f, encChipW - r.width));
            var old = GUI.color;
            GUI.BeginGroup(r);
            listRect = r;
            guiOffset = new Vector2(r.x, r.y);
            clipOn = true;
            float x = -encChipScroll;
            int tap = -1;
            int heroCls = Database.Classes.IndexOf(EncSkillClass(h));
            for (int i = 0; i < texts.Count; i++)
            {
                int code = codes[i];
                if (code == ChipAround && encAround.Count == 0) continue;
                float w = texts[i].Length * 8.8f + 26f;
                var cr = new Rect(x, 1f, w, r.height - 2f);
                x += w + 6f;
                if (cr.xMax < 0f || cr.x > r.width) continue;
                bool lit = code == ChipGroup ? encGroupOnly
                    : (encTab == EncSkill && code >= ChipCls0 && code < ChipSkillCat0 ? code - ChipCls0 == heroCls : encFilter[encTab] == code);
                GUI.color = new Color(1f, 1f, 1f, lit ? 1f : 0.8f);
                Box(cr, bxDark);
                if (lit) Box(cr, bxGold);
                GUI.color = lit ? Gold : Cream;
                GUI.Label(cr, texts[i], sWSmallC);
                GUI.color = old;
                if (Tap(cr)) tap = code;
            }
            encChipW = x + encChipScroll;
            GUI.EndGroup();
            guiOffset = Vector2.zero;
            clipOn = false;
            // Un fondu à droite dit qu'il y en a d'autres plus loin.
            if (encChipW - encChipScroll > r.width + 4f) Panel(new Rect(r.xMax - 10f, r.y + 4f, 3f, r.height - 8f), new Color(Gold.r, Gold.g, Gold.b, 0.6f));
            if (tap < 0) return;
            if (tap == ChipGroup) encGroupOnly = !encGroupOnly;
            else if (encTab == EncSkill && tap >= ChipCls0 && tap < ChipSkillCat0) encSkillCls = tap - ChipCls0;
            else encFilter[encTab] = encFilter[encTab] == tap ? -1 : tap;
            encGridScroll = 0f;
        }

        // ------------------------------------------------------------------ la grille

        bool PartyHasClass(string clsId)
        {
            var party = g.party;
            for (int i = 0; i < party.Count; i++)
                if (party[i] != null && party[i].cls != null && party[i].cls.id == clsId) return true;
            return false;
        }

        /// Refait la liste des cases si le sous-onglet, le filtre, le héros choisi ou les découvertes ont changé.
        void EncBuildList(Actor h)
        {
            int f = encFilter[encTab];
            int cls = Database.Classes.IndexOf(EncSkillClass(h));
            if (lTab == encTab && lFilter == f && lHero == menuHero && lCls == cls && lStamp == g.encStamp + g.codex.Count * 100000
                && lGroup == encGroupOnly && lAround == encAround.Count) return;
            lTab = encTab; lFilter = f; lHero = menuHero; lCls = cls; lStamp = g.encStamp + g.codex.Count * 100000;
            lGroup = encGroupOnly; lAround = encAround.Count;
            encKeys.Clear();
            encObjs.Clear();
            encNames.Clear();
            switch (encTab)
            {
                case EncBest:
                    if (f == ChipAround)
                    {
                        // La cible et le boss d'abord : dans l'ordre où ils ont été relevés à l'ouverture.
                        for (int i = 0; i < encAround.Count; i++)
                        {
                            var e = Database.EncMobOf(encAround[i]);
                            if (e != null) EncAdd(e.link, e, g.EncKills(e.key) >= 0 ? e.name : "???");
                        }
                        break;
                    }
                    for (int i = 0; i < Database.EncMobs.Count; i++)
                    {
                        var e = Database.EncMobs[i];
                        int kills = g.EncKills(e.key);
                        bool ok = true;
                        if (f >= ChipZone0 && f < ChipSlot0) ok = e.zones.Contains(Database.EncMaps[Mathf.Clamp(f - ChipZone0, 0, Database.EncMaps.Count - 1)].id);
                        else if (f == ChipPlain) ok = !e.def.boss && !e.Named;
                        else if (f == ChipElite) ok = e.Named;
                        else if (f == ChipBoss) ok = e.def.boss;
                        else if (f == ChipUnbeaten) ok = kills < 1;
                        if (ok) EncAdd(e.link, e, kills >= 0 ? e.name : "???");
                    }
                    break;
                case EncObj:
                    for (int i = 0; i < Database.EncItems.Count; i++)
                    {
                        var d = Database.EncItems[i];
                        int mask = g.EncItemMask(d.id);
                        int slot = Database.EquipSlot(d.kind);
                        if (encGroupOnly && d.forCls.Length > 0 && !PartyHasClass(d.forCls)) continue;
                        bool ok = true;
                        if (f >= ChipSlot0 && f < ChipCat0) ok = slot == f - ChipSlot0;
                        else if (f == ChipConso) ok = d.kind == ItemKind.Potion || d.kind == ItemKind.Parchemin;
                        else if (f == ChipQuest) ok = d.kind == ItemKind.Quest || d.kind == ItemKind.Key;
                        else if (f >= ChipRar0 && f < ChipRar0 + 4)
                            ok = Database.EncIsBase(d) ? (mask & (1 << (f - ChipRar0))) != 0 : (mask != 0 && Database.Rar(d) == f - ChipRar0);
                        if (ok) EncAdd("i:" + d.id, d, mask != 0 ? d.name : "??? · " + d.typeName);
                    }
                    break;
                case EncAsp:
                    for (int i = 0; i < Database.Aspects.Count; i++)
                    {
                        var a = Database.Aspects[i];
                        int state = g.EncAspectState(a.id);
                        bool ok = true;
                        if (f >= ChipCat0 && f < ChipCls0) ok = (int)a.cat == f - ChipCat0;
                        else if (f >= ChipCls0 && f < ChipSkillCat0)
                            ok = f - ChipCls0 >= Database.Classes.Count ? a.cls.Length == 0 : a.cls == Database.Classes[f - ChipCls0].id;
                        else if (f == ChipCodex) ok = state == 2;
                        else if (f == ChipSeen) ok = state == 1;
                        else if (f == ChipUnknown) ok = state == 0;
                        else if (f == ChipHero) ok = Database.AspectServes(a, h.cls);
                        if (ok) EncAdd("a:" + a.id, a, state > 0 ? a.name : "??? · " + Database.AspectCatNames[(int)a.cat]);
                    }
                    break;
                case EncSkill:
                    var c = EncSkillClass(h);
                    if (c == null) break;
                    for (int i = 0; i < c.skills.Length; i++)
                    {
                        var sk = c.skills[i];
                        if (f >= ChipSkillCat0 && (int)sk.cat != f - ChipSkillCat0) continue;
                        EncAdd("s:" + sk.id, sk, sk.name);
                    }
                    break;
                default:
                    if (f != ChipNpcs && f != ChipShops)
                        for (int i = 0; i < Database.EncMaps.Count; i++)
                        {
                            var map = Database.EncMaps[i];
                            EncAdd("z:" + map.id, map, g.EncZoneSeen(map.id) ? map.name : "Lieu inconnu");
                        }
                    if (f != ChipZones)
                        for (int i = 0; i < Database.EncNpcs.Count; i++)
                        {
                            var n = Database.EncNpcs[i];
                            if (f == ChipShops && n.role != "shop") continue;
                            EncAdd("n:" + n.id, n, g.EncNpcMet(n.id) ? n.name : "???");
                        }
                    break;
            }
        }

        void EncAdd(string key, object obj, string name)
        {
            encKeys.Add(key);
            encObjs.Add(obj);
            encNames.Add(name);
        }

        /// La grille : une case par entrée (image dans la case, nom en petit dessous), en « cols » colonnes.
        /// Seules les rangées visibles sont dessinées. Renvoie la clé de la case touchée, ou null.
        string EncDrawGrid(Rect r, Actor h, int cols, bool blink)
        {
            EncBuildList(h);
            encGridRect = r;
            var old = GUI.color;
            float lw = r.width - 8f;
            float pitchX = lw / cols;
            float cell = Mathf.Clamp(Mathf.Floor(pitchX - EncCellGap), EncCellMin, EncCellMax);
            float pitchY = cell + EncNameH + 6f;
            int rows = (encKeys.Count + cols - 1) / cols;
            EncBeginScroll(r, ref encGridScroll, encGridH);
            string tapped = null;
            int first = Mathf.Max(0, Mathf.FloorToInt(encGridScroll / pitchY)), last = Mathf.Min(rows - 1, Mathf.FloorToInt((encGridScroll + r.height) / pitchY));
            for (int row = first; row <= last; row++)
            {
                for (int col = 0; col < cols; col++)
                {
                    int i = row * cols + col;
                    if (i >= encKeys.Count) break;
                    var cr = new Rect(col * pitchX + (pitchX - cell) * 0.5f, row * pitchY + 2f, cell, cell);
                    bool sel = encKeys[i] == encSel;
                    bool known = EncDrawCell(cr, encObjs[i], sel);
                    GUI.color = sel ? Gold : (known ? Cream : Dim);
                    GUI.Label(new Rect(col * pitchX + 1f, cr.yMax + 1f, pitchX - 2f, EncNameH), encNames[i], sCellName);
                    GUI.color = old;
                    if (blink && g.EncIsNew(encKeys[i])) Tint(texDisc, new Rect(cr.xMax - 13f, cr.y - 1f, 14f, 14f), Gold);
                    if (Tap(new Rect(col * pitchX, row * pitchY, pitchX, pitchY - 2f))) tapped = encKeys[i];
                }
            }
            if (encKeys.Count == 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(4f, 4f, lw - 8f, 60f), "Rien ne correspond à ce filtre pour l'instant.", sWSmall);
                GUI.color = old;
            }
            encGridH = Mathf.Max(70f, rows * pitchY + 4f);
            EncEndScroll(r, encGridScroll, encGridH);
            return tapped;
        }

        /// Image d'une texture carrée dans « r », ou un disque de couleur si elle manque.
        void EncPic(Rect r, Texture tex, Rect uv, Color disc)
        {
            if (tex != null) GUI.DrawTextureWithTexCoords(r, tex, uv);
            else Tint(texDisc, Scaled(r, 0.7f), disc);
        }

        /// Silhouette d'une entrée pas encore découverte : un disque sombre et un point d'interrogation.
        void EncUnknown(Rect r)
        {
            Tint(texDisc, Scaled(r, 0.7f), new Color(0.03f, 0.03f, 0.05f, 0.9f));
            var old = GUI.color;
            GUI.color = new Color(1f, 1f, 1f, 0.45f);
            GUI.Label(r, "?", sDiscBig);
            GUI.color = old;
        }

        /// Dessine la case d'une entrée. Renvoie vrai si elle est découverte. Les images ne sont chargées que
        /// pour les entrées découvertes (mémoire de l'iPhone) : une entrée inconnue montre une silhouette neutre.
        bool EncDrawCell(Rect cr, object obj, bool sel)
        {
            Cell(cr, sel ? 1 : 0);
            var inner = Scaled(cr, 0.8f);
            var mob = obj as EncMob;
            if (mob != null)
            {
                int kills = g.EncKills(mob.key);
                if (kills < 0) { EncUnknown(cr); return false; }
                EncPic(inner, Art.Texture(mob.pic), new Rect(0f, 0f, 1f, 1f), mob.def.color);
                // Élite nommée : liseré à la couleur de son trait. Monstre étudié : ruban doré.
                if (mob.Named) FrameLines(new Rect(cr.x + 3f, cr.y + 3f, cr.width - 6f, cr.height - 6f), Database.TraitColors[Mathf.Clamp(mob.trait, 0, Database.TraitMax)], 2f);
                if (g.EncStudied(mob))
                {
                    Panel(new Rect(cr.x + 4f, cr.yMax - 20f, cr.width - 8f, 16f), new Color(0.2f, 0.14f, 0.03f, 0.9f));
                    var old = GUI.color;
                    GUI.color = Gold;
                    GUI.Label(new Rect(cr.x + 4f, cr.yMax - 21f, cr.width - 8f, 18f), "Étudié", sWSmallC);
                    GUI.color = old;
                }
                return true;
            }
            var item = obj as ItemDef;
            if (item != null)
            {
                int mask = g.EncItemMask(item.id);
                if (mask == 0) { EncUnknown(cr); return false; }
                bool isBase = Database.EncIsBase(item);
                if (!isBase) RarityGlow(cr, item);
                ItemIcon(cr, item, 1f);
                if (isBase)
                {
                    // Une base existe dans les 4 raretés : une pastille par rareté déjà obtenue.
                    float dot = Mathf.Min(12f, (cr.width - 16f) / 4f - 2f), dx = cr.center.x - (dot * 4f + 6f) * 0.5f;
                    for (int b = 0; b < 4; b++)
                    {
                        var dr = new Rect(dx + b * (dot + 2f), cr.yMax - dot - 5f, dot, dot);
                        Tint(texDisc, dr, new Color(0f, 0f, 0f, 0.7f));
                        if ((mask & (1 << b)) != 0) Tint(texDisc, Scaled(dr, 0.78f), Database.RarityFrame[b]);
                    }
                }
                return true;
            }
            var asp = obj as AspectDef;
            if (asp != null)
            {
                int state = g.EncAspectState(asp.id);
                AspectIcon(Scaled(cr, 0.72f), asp, state);
                if (state >= 2) FrameLines(new Rect(cr.x + 3f, cr.y + 3f, cr.width - 6f, cr.height - 6f), Database.RarityFrame[Database.RarLegend], 2f);
                if (state <= 0)
                {
                    var old = GUI.color;
                    GUI.color = new Color(1f, 1f, 1f, 0.45f);
                    GUI.Label(cr, "?", sDiscBig);
                    GUI.color = old;
                }
                return state > 0;
            }
            var sk = obj as SkillDef;
            if (sk != null)
            {
                var pic = Art.Icon(sk.icon);
                if (pic != null) GUI.DrawTexture(inner, pic);
                else
                {
                    Tint(texDisc, inner, new Color(0.1f, 0.12f, 0.18f, 0.95f));
                    Tint(texRing, inner, CatColors[(int)sk.cat]);
                }
                return true;
            }
            var map = obj as MapDef;
            if (map != null)
            {
                if (!g.EncZoneSeen(map.id)) { EncUnknown(cr); return false; }
                var tex = Art.Texture(map.encPic);
                // Vignette de la carte peinte : un carré pris au milieu de l'image (elle est en 16:9).
                if (tex != null) GUI.DrawTextureWithTexCoords(inner, tex, new Rect(0.22f, 0f, 0.5625f, 1f));
                else Tint(texDiamond, Scaled(cr, 0.5f), Gold);
                return true;
            }
            var npc = obj as NpcDef;
            if (npc != null)
            {
                if (!g.EncNpcMet(npc.id)) { EncUnknown(cr); return false; }
                EncPic(inner, Art.Texture(npc.encPic), new Rect(0f, 0f, 1f, 1f), npc.color);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ la fiche : lignes

        EncRow Row(int kind, string text, int tone = ToneText, string link = "", float indent = 0f)
        {
            if (encRowCount >= encRows.Count) encRows.Add(new EncRow());
            var r = encRows[encRowCount++];
            r.kind = kind;
            r.text = text ?? "";
            r.tone = tone;
            r.link = link ?? "";
            r.indent = indent;
            r.h = 0f;
            r.mask = 0;
            return r;
        }

        void Head(string text) { Row(RowHead, text, ToneTitle); }

        void Gap(float h) { Row(RowGap, "").h = h; }

        Color ToneColor(int tone)
        {
            switch (tone)
            {
                case ToneDim: return kDim;
                case ToneTitle: return kTitle;
                case ToneGood: return kGood;
                case ToneBad: return kBad;
                case ToneLegend: return kRarity[Database.RarLegend];
                case ToneMagic: return kMagic;
                default: return kText;
            }
        }

        void EncHeader(Texture pic, Color disc, string title, int tone, string sub, string sub2, string right)
        {
            encHeadPic = pic;
            encHeadUv = new Rect(0f, 0f, 1f, 1f);
            encHeadDisc = disc;
            encHeadTint = Color.white;
            encHeadTitle = title ?? "";
            encHeadTone = tone;
            encHeadSub = sub ?? "";
            encHeadSub2 = sub2 ?? "";
            encHeadRight = right ?? "";
            encHeadFrame = -1;
            encHeadAspect = null;
        }

        /// Refait les lignes de la fiche ouverte si elle, le héros comparé, le niveau d'objet, la version élite
        /// ou les découvertes ont changé.
        void EncBuildRows(Actor h)
        {
            int lv = EncItemLevel();
            int stamp = g.encStamp + g.codex.Count * 100000 + g.kills * 7;
            if (rFor == encSel && ReferenceEquals(rHero, h) && rStamp == stamp && rIlvl == lv && rElite == encElite && rLevel == h.level * 1000 + Mathf.RoundToInt(h.atk + h.def)) return;
            rFor = encSel; rHero = h; rStamp = stamp; rIlvl = lv; rElite = encElite; rLevel = h.level * 1000 + Mathf.RoundToInt(h.atk + h.def);
            rWidth = -1f;
            encRowCount = 0;
            var obj = EncResolve(encSel);
            var mob = obj as EncMob;
            var item = obj as ItemDef;
            var asp = obj as AspectDef;
            var sk = obj as SkillDef;
            var map = obj as MapDef;
            var npc = obj as NpcDef;
            if (mob != null) EncRowsMob(mob, h);
            else if (item != null) EncRowsItem(item, h, lv);
            else if (asp != null) EncRowsAspect(asp, h);
            else if (sk != null) EncRowsSkill(sk, h);
            else if (map != null) EncRowsZone(map);
            else if (npc != null) EncRowsNpc(npc);
            else EncHeader(null, Color.gray, "Fiche introuvable", ToneDim, "", "", "");
        }

        static string ZoneNames(List<string> zones, Game game, bool seenOnly)
        {
            string s = "";
            for (int i = 0; i < zones.Count; i++)
            {
                MapDef m;
                if (!Database.Maps.TryGetValue(zones[i], out m) || (seenOnly && !game.EncZoneSeen(m.id))) continue;
                s += (s.Length > 0 ? ", " : "") + m.name;
            }
            return s;
        }

        static string Secs(float v)
        {
            int tenths = Mathf.RoundToInt(v * 10f);
            return (tenths % 10 == 0 ? (tenths / 10).ToString() : (tenths / 10) + "," + (tenths % 10)) + " s";
        }

        /// Nom des attaques annoncées d'un monstre, avec la durée de l'annonce.
        static string AttackNames(MonsterDef m)
        {
            string s = "";
            if (m.boss && m.skills == null && m.basicSkill == null)
                s = "Piétinement (annoncé " + Secs(m.slamDelay) + "), Charge (annoncée " + Secs(m.chargeDelay) + "), Second anneau sous " + Mathf.RoundToInt(m.phase2At * 100f) + " % de PV";
            if (m.skills != null)
                for (int i = 0; i < m.skills.Length; i++)
                {
                    var k = m.skills[i];
                    s += (s.Length > 0 ? ", " : "") + Database.EncSkillNames[Mathf.Clamp(k.kind, 0, Database.EncSkillNames.Length - 1)]
                        + (k.delay > 0f && k.kind != Database.SkSummon ? " (annoncé " + Secs(k.delay) + ")" : "");
                }
            string basic;
            if (m.ai == Database.AiKamikaze) basic = "Explosion (mèche " + Secs(m.fuseTime) + ")";
            else if (m.basicSkill != null) basic = Database.EncBasicNames[Database.BasicCone] + " (annoncé " + Secs(m.basicSkill.delay) + ")";
            else basic = Database.EncBasicNames[Mathf.Clamp(m.basic, 0, Database.EncBasicNames.Length - 1)] + (m.windup > 0f ? " (annoncé " + Secs(m.windup) + ")" : "");
            return s + (s.Length > 0 ? ", " : "") + basic;
        }

        void HurtLine(string name, float mobAtk, float mult, Actor h)
        {
            float dmg = Mathf.Max(1f, mobAtk * mult - h.def * 0.6f);
            Row(RowText, name + " : " + Mathf.RoundToInt(dmg) + " PV (" + Mathf.Max(1, Mathf.RoundToInt(dmg / Mathf.Max(1f, h.maxHp) * 100f)) + " % de tes PV)", ToneText, "", 12f);
        }

        void EncRowsMob(EncMob e, Actor h)
        {
            var m = e.def;
            int kills = g.EncKills(e.key);
            if (kills < 0)
            {
                // Pas encore rencontré : la zone seulement, si elle a déjà été visitée.
                string where = ZoneNames(e.zones, g, true);
                EncHeader(null, new Color(0.03f, 0.03f, 0.05f), "???", ToneDim, where.Length > 0 ? where : "Zone inconnue", "", "");
                Row(RowText, "Pas encore rencontré.", ToneDim);
                return;
            }
            bool elite = e.Named || (encElite && !m.boss);
            float hp = m.hp * (elite ? Database.EliteHp : 1f), atk = m.atk * (elite ? Database.EliteAtk : 1f);
            string rank = m.boss ? "Boss" : (e.Named ? "Élite nommée" : "Ordinaire");
            EncHeader(Art.Texture(e.pic), m.color, e.name, ToneTitle, rank + " · niveau " + m.level, ZoneNames(e.zones, g, false), kills > 0 ? "Vaincus : " + kills : "Rencontré");
            if (e.desc.Length > 0) Row(RowQuote, e.desc);
            if (kills == 0 && e.hint.Length > 0) Row(RowQuote, e.hint + (e.hintBy.Length > 0 ? "  (" + e.hintBy + ")" : ""), ToneDim);
            Row(RowText, "Attaques : " + AttackNames(m), ToneDim);
            if (e.Named)
            {
                Row(RowText, "Trait : " + Database.TraitNames[Mathf.Clamp(e.trait, 0, Database.TraitMax)] + ". " + TraitText(e.trait), ToneText);
                Row(RowLink, "Voir : " + m.name, ToneTitle, "m:" + m.id);
            }
            if (kills < 1)
            {
                Gap(6f);
                Row(RowText, "Vaincs-le une fois pour connaître ses chiffres et son butin.", ToneDim);
                return;
            }

            // --- Chiffres, lus dans les données du monstre.
            Gap(4f);
            string speed = m.speed < 2f ? "lente" : (m.speed < 3f ? "moyenne" : "rapide");
            Row(RowText, "PV " + Mathf.RoundToInt(hp) + " · Attaque " + Mathf.RoundToInt(atk) + " · Défense " + Mathf.RoundToInt(m.def) + " · Vitesse " + speed
                + " · XP " + m.xp * (elite ? Database.EliteXpMult : 1) + " · Or " + m.goldMin + " à " + m.goldMax);
            if (!m.boss && !e.Named) Row(RowButton, encElite ? "Version élite : oui" : "Version élite : non", ToneText, "!elite");

            // --- Pour toi : la formule des dégâts du jeu (sans critique), avec le héros choisi en haut.
            Head("Pour toi : " + h.displayName + ", " + h.cls.name + " niveau " + h.level);
            if (m.boss)
            {
                if (m.skills == null && m.basicSkill == null)
                {
                    HurtLine("Piétinement", atk, m.slamMult, h);
                    HurtLine("Charge", atk, m.chargeMult, h);
                    HurtLine("Second anneau", atk, m.ring2Mult, h);
                }
                if (m.skills != null)
                    for (int i = 0; i < m.skills.Length; i++)
                    {
                        var k = m.skills[i];
                        if (k.kind == Database.SkSummon || k.mult <= 0f) continue;
                        HurtLine(Database.EncSkillNames[Mathf.Clamp(k.kind, 0, Database.EncSkillNames.Length - 1)], atk, k.mult, h);
                    }
                HurtLine("Coup de base", atk, m.basicSkill != null ? m.basicSkill.mult : 1f, h);
            }
            else
            {
                float combo = 0f;
                for (int i = 0; i < h.cls.combo.Length; i++) combo += h.cls.combo[i].power;
                combo /= Mathf.Max(1, h.cls.combo.Length);
                int bi = h.bar != null ? h.bar[Database.SlotAttack] : -1;
                float perHit = Mathf.Max(1f, h.atk * combo * (bi >= 0 ? h.Power(bi) : 1f) - m.def * 0.6f);
                float taken = Mathf.Max(1f, atk - h.def * 0.6f);
                int n = Mathf.CeilToInt(hp / perHit);
                Row(RowText, "Environ " + n + (n > 1 ? " coups de base" : " coup de base") + " pour le vaincre ; il te retire " + Mathf.RoundToInt(taken) + " PV par coup ("
                    + Mathf.Max(1, Mathf.RoundToInt(taken / Mathf.Max(1f, h.maxHp) * 100f)) + " %).", ToneText, "", 12f);
                if (m.skills != null)
                    for (int i = 0; i < m.skills.Length; i++)
                    {
                        var k = m.skills[i];
                        if (k.kind == Database.SkSummon || k.mult <= 0f) continue;
                        HurtLine(Database.EncSkillNames[Mathf.Clamp(k.kind, 0, Database.EncSkillNames.Length - 1)], atk, k.mult, h);
                    }
            }

            // --- Butin : chances lues dans les vraies tables.
            Row(RowButton, "Que peut-il lâcher ?", ToneText, "!butin");
            Head("Butin");
            int zone = 1;
            MapDef zm;
            if (e.zones.Count > 0 && Database.Maps.TryGetValue(e.zones[0], out zm)) zone = zm.level;
            int ilvl = Mathf.Max(m.level, zone) + (m.boss ? Database.BossLvBonus : (elite ? Database.EliteLvBonus : 0));
            if (m.boss || elite) Row(RowText, "Or : toujours (" + m.goldMin + " à " + m.goldMax + (elite ? ", x " + Database.EliteGoldMult : "") + ")", ToneText, "", 12f);
            else Row(RowText, "Or : " + Mathf.RoundToInt(Database.DropGoldChance * 10f) + " fois sur 10", ToneText, "", 12f);
            float[] table = m.boss ? Database.RarityBoss : (elite ? (e.Named ? Database.RarityNamedElite : Database.RarityElite) : Database.RarityNormal);
            if (m.boss) Row(RowText, "Équipement : " + Database.BossItems + " objets", ToneText, "", 12f);
            else if (elite) Row(RowText, "Équipement : 1 objet, un 2e à " + Database.EncPct(Database.EliteSecondItem), ToneText, "", 12f);
            else Row(RowText, "Équipement : " + Database.EncPct(Database.DropItemChance), ToneText, "", 12f);
            Row(RowText, Database.EncRarityLine(table), ToneDim, "", 24f);
            Row(RowText, "Niveau d'objet " + ilvl + " ; pour ton groupe : " + Database.EncGroupBases(ilvl, g.party), ToneDim, "", 24f);
            if (m.boss && Database.BossFirstLegend)
                Row(RowText, "Première victoire : un légendaire garanti" + (g.bosses.Contains(m.id) ? " (déjà obtenu)" : ""), ToneLegend, "", 12f);
            var loot = Database.Loot;
            for (int i = 0; i < loot.Length; i++)
            {
                bool match = loot[i].mob.Length == 0 ? !m.boss : loot[i].mob == m.id;
                var ld = Database.Item(loot[i].item);
                if (match && ld != null) Row(RowLink, ld.name + " : " + Database.EncPct(loot[i].chance), ToneTitle, "i:" + ld.id, 12f);
            }
            if (elite && !m.boss) Row(RowText, "Potion de soin : " + Database.EncPct(Database.ElitePotion) + " en plus", ToneText, "", 12f);
            if (m.keyItem.Length > 0)
            {
                var kd = Database.Item(m.keyItem);
                if (kd != null) Row(RowLink, kd.name + " : toujours", ToneTitle, "i:" + kd.id, 12f);
            }
            // Butin de quête : seulement pendant la quête.
            for (int i = 0; i < Database.Quests.Count; i++)
            {
                var q = Database.Quests[i];
                var qd = Database.Item(q.target);
                if (q.type != QuestType.Collect || q.dropMob != m.id || g.St(q.id) != 1 || qd == null) continue;
                Row(RowLink, qd.name + " : " + Database.EncPct(q.dropChance) + " (quête en cours)", ToneTitle, "i:" + qd.id, 12f);
            }
            if (!m.boss && !elite)
                Row(RowText, "En élite : 1 équipement (un 2e à " + Database.EncPct(Database.EliteSecondItem) + "), légendaire " + Database.EncPct(Database.RarityElite[Database.RarLegend])
                    + ", potion " + Database.EncPct(Database.ElitePotion) + " en plus", ToneDim, "", 12f);

            // --- Ceux qu'il appelle, et ses élites nommées.
            if (m.skills != null)
                for (int i = 0; i < m.skills.Length; i++)
                {
                    MonsterDef sm;
                    if (m.skills[i].kind == Database.SkSummon && Database.Monsters.TryGetValue(m.skills[i].summon, out sm))
                        Row(RowLink, "Il appelle : " + sm.name + " (sans butin)", ToneTitle, "m:" + sm.id);
                }
            MonsterDef am;
            if (m.addsMob.Length > 0 && Database.Monsters.TryGetValue(m.addsMob, out am)) Row(RowLink, "Renforts : " + am.name, ToneTitle, "m:" + am.id);
            if (!e.Named)
                for (int i = 0; i < Database.EncMobs.Count; i++)
                {
                    var o = Database.EncMobs[i];
                    if (o.Named && ReferenceEquals(o.def, m) && g.EncKills(o.key) >= 0) Row(RowLink, "Élite nommée : " + o.name, ToneTitle, o.link);
                }

            // --- Notes de veille : une ligne d'histoire, et comment éviter chaque attaque.
            if (g.EncStudied(e))
            {
                Head("Notes de veille");
                if (e.lore.Length > 0) Row(RowQuote, e.lore);
                if (m.tips != null)
                    for (int i = 0; i < m.tips.Length; i++) Row(RowText, m.tips[i], ToneText, "", 12f);
            }
            else Row(RowText, "Encore " + (Database.EncStudyKills - kills) + " victoires pour l'étudier (notes de veille).", ToneDim);
        }

        static string TraitText(int trait)
        {
            switch (trait)
            {
                case Database.TraitFast: return "Il court et frappe plus vite.";
                case Database.TraitEnrage: return "Sous la moitié de ses PV, ses coups se rapprochent.";
                case Database.TraitShield: return "Protégé tant qu'un membre de sa meute vit.";
                case Database.TraitVampire: return "Il se soigne en frappant.";
                case Database.TraitRooted: return "Ni recul ni étourdissement ; une carapace de vase à chaque quart de PV perdu.";
                case Database.TraitElder: return "Il appelle plus de follets.";
                default: return "";
            }
        }

        void SourceRows(string itemId)
        {
            var src = Database.EncSourcesOf(itemId);
            if (src.Count == 0) return;
            Head("Où le trouver");
            for (int i = 0; i < src.Count; i++)
            {
                if (src[i].link.Length > 0) Row(RowLink, src[i].text, ToneTitle, src[i].link, 12f);
                else Row(RowText, src[i].text, ToneText, "", 12f);
            }
        }

        void EncRowsItem(ItemDef d, Actor h, int ilvl)
        {
            int mask = g.EncItemMask(d.id);
            string cls = d.forCls.Length > 0 ? " · " + Database.Class(d.forCls).name : "";
            if (mask == 0)
            {
                EncHeader(null, new Color(0.03f, 0.03f, 0.05f), "???", ToneDim, d.typeName + cls, "", "");
                Row(RowText, "Pas encore obtenu.", ToneDim);
                return;
            }
            bool isBase = Database.EncIsBase(d);
            int slot = Database.EquipSlot(d.kind);
            EncHeader(Art.Icon(d.icon), Database.RarityFrame[Database.Rar(d)], d.name, isBase ? ToneTitle : ToneText,
                d.typeName + cls, isBase ? "Base dès le niveau d'objet " + d.baseLv : (slot >= 0 ? Database.RarityNames[Database.Rar(d)] : ""), "");
            encHeadFrame = isBase ? -1 : Database.Rar(d);
            if (isBase) Row(RowDots, "Obtenus :").mask = mask;
            if (d.desc.Length > 0) Row(RowQuote, d.desc);
            if (isBase)
            {
                Head("Au niveau d'objet " + ilvl);
                if (ilvl < d.baseLv) Row(RowText, "Cette base n'apparaît qu'à partir du niveau d'objet " + d.baseLv + ".", ToneDim, "", 12f);
                Row(RowText, Database.EncBaseStats(d, Mathf.Max(ilvl, d.baseLv)), ToneText, "", 12f);
                var pool = Database.EncPropPool(slot);
                if (pool != null)
                {
                    string props = "";
                    for (int i = 0; i < pool.Length; i++) props += (props.Length > 0 ? " · " : "") + Database.EncPropRange(pool[i], ilvl);
                    Row(RowText, "Propriétés possibles (une seule fois chacune) :", ToneDim, "", 12f);
                    Row(RowText, props, ToneMagic, "", 24f);
                    Row(RowText, "Magique : " + Database.RarityPropMin[1] + " ou " + Database.RarityPropMax[1] + ", x " + Database.RarityPropMult[1].ToString("0.0").Replace('.', ',')
                        + " · rare : " + Database.RarityPropMin[2] + " ou " + Database.RarityPropMax[2]
                        + " · légendaire : " + Database.RarityPropMax[3] + ", x " + Database.RarityPropMult[3].ToString("0.0").Replace('.', ',') + " et un aspect", ToneDim, "", 24f);
                }
                string cats = "";
                for (int c = 0; c < Database.AspectCatNames.Length; c++)
                {
                    int n = Database.EncAspectCount(slot, (AspectCat)c);
                    if (n > 0) cats += (cats.Length > 0 ? ", " : "") + Database.AspectCatNames[c] + " (" + n + ")";
                }
                if (cats.Length > 0) Row(RowText, "Aspects possibles : " + cats, ToneLegend, "", 12f);
            }
            else
            {
                if (d.stats.Length > 0) Row(RowText, d.stats.Replace("\n", "  ·  "), ToneText, "", 12f);
                var a = Database.Aspect(d.aspectId);
                if (a != null)
                {
                    Row(RowText, d.aspectName, ToneLegend, "", 12f);
                    Row(RowText, d.aspectText + "  " + d.aspectRange, ToneLegend, "", 12f);
                    Row(RowLink, "Fiche de l'aspect", ToneTitle, "a:" + a.id, 12f);
                    Row(RowText, "Démonté chez Bram, son aspect entre au recueil à qualité " + d.aspectQ + ". Il ne se remplace pas chez Aubin.", ToneDim, "", 12f);
                }
            }
            SourceRows(d.id);
        }

        void EncRowsAspect(AspectDef a, Actor h)
        {
            int state = g.EncAspectState(a.id);
            string sub = Database.AspectCatNames[(int)a.cat] + " · " + AspectOwner(a);
            EncHeader(null, Database.AspectCatColors[(int)a.cat], state > 0 ? a.name : "???", state > 0 ? ToneLegend : ToneDim, sub, "Emplacements : " + Database.AspectSlotText[(int)a.cat], "");
            encHeadAspect = a;
            encHeadAspectState = state;
            if (state == 0)
            {
                Row(RowText, "Pas encore vu. Il apparaîtra quand tu obtiendras un objet qui le porte.", ToneDim);
                return;
            }
            // Le texte complet, avec la fourchette à la place de la valeur.
            string range = Database.AspectValueText(a, a.min).Replace(" %", "").Replace(" s", "").Replace(" PM", "").Replace(" cases", "").Replace(" case", "")
                + " à " + Database.AspectValueText(a, a.max);
            Row(RowText, a.text.Replace("{v}", range), ToneLegend);
            if (!Database.AspectServes(a, h.cls)) Row(RowText, "Sans effet pour la classe " + h.cls.name + ".", ToneDim);
            var owner = a.skill.Length > 0 ? Database.EncSkillOwner(a.skill) : null;
            if (owner != null) Row(RowLink, "Modifie : " + owner.skills[owner.Index(a.skill)].name, ToneTitle, "s:" + a.skill);
            Gap(4f);
            if (state == 1)
            {
                Row(RowText, "Vu sur un objet. Démonte chez Bram un objet qui le porte pour l'ajouter au recueil.", ToneDim);
                Row(RowLink, "Bram, forgeron", ToneTitle, "n:forgeron");
                return;
            }
            int q = g.CodexQ(a.id);
            int pq = Database.ImprintQuality(q);
            Head("Au recueil");
            Row(RowText, "Recueil : " + Database.AspectValueText(a, Database.AspectValue(a, q)) + " (qualité " + q + ")", ToneText, "", 12f);
            Row(RowText, "Imprimé : " + Database.AspectValueText(a, Database.AspectValue(a, pq)) + "  " + Database.AspectRangeText(a), ToneLegend, "", 12f);
            if (a.tip.Length > 0) Row(RowText, "Le bon moment : " + a.tip, ToneText, "", 12f);
            Row(RowLink, "Imprimer : chez Aubin, au village", ToneTitle, "n:joaillier", 12f);
        }

        void EncRowsSkill(SkillDef sk, Actor h)
        {
            var owner = EncSkillClass(h);
            if (owner == null || owner.Index(sk.id) < 0) owner = Database.EncSkillOwner(sk.id);
            EncHeader(Art.Icon(sk.icon), CatColors[(int)sk.cat], sk.name, ToneTitle, Database.CatNames[(int)sk.cat] + (owner != null ? " · " + owner.name : ""),
                "Débloquée au niveau " + sk.unlock, "");
            Row(RowText, sk.desc);
            string cost = sk.cat == SkillCat.Passif ? "Toujours actif quand il est équipé" : (sk.cat == SkillCat.Attaque ? "Sans PM, sans recharge" : (sk.mp > 0f ? Mathf.RoundToInt(sk.mp) + " PM" : "Sans PM"));
            if (sk.cat != SkillCat.Passif && sk.cat != SkillCat.Attaque)
            {
                if (sk.charges > 1) cost += " · " + sk.charges + " charges, une toutes les " + Secs(sk.cooldown);
                else if (sk.cooldown > 0f) cost += " · recharge " + Secs(sk.cooldown);
            }
            Row(RowText, cost, ToneTitle);
            if (sk.perLv.Length > 0) Row(RowText, "Par niveau : " + sk.perLv, ToneDim);
            if (sk.p5.Length > 0) Row(RowText, "Niv 5 : " + sk.p5, ToneText);
            if (sk.p10.Length > 0) Row(RowText, "Niv 10 : " + sk.p10, ToneText);
            // Niveau de la compétence chez les héros du groupe qui l'ont.
            for (int i = 0; i < g.party.Count; i++)
            {
                var p = g.party[i];
                int at = p.cls != null ? p.cls.Index(sk.id) : -1;
                if (at < 0 || at >= p.skillLv.Length) continue;
                Row(RowText, p.displayName + " : " + (p.Unlocked(at) ? "niveau " + p.skillLv[at] : "pas encore débloquée"), ToneGood);
            }
            var list = Database.EncAspectsOf(sk.id);
            if (list.Count == 0) return;
            Head("Aspects qui la modifient");
            for (int i = 0; i < list.Count; i++)
            {
                bool known = g.EncAspectState(list[i].id) > 0;
                Row(RowLink, known ? list[i].name : "??? (" + Database.AspectCatNames[(int)list[i].cat] + ")", known ? ToneLegend : ToneDim, "a:" + list[i].id, 12f);
            }
        }

        void EncRowsZone(MapDef map)
        {
            if (!g.EncZoneSeen(map.id))
            {
                EncHeader(null, new Color(0.03f, 0.03f, 0.05f), "Lieu inconnu", ToneDim, "", "", "");
                // La sortie qui y mène, si on la connaît.
                for (int i = 0; i < Database.EncMaps.Count; i++)
                {
                    var near = Database.EncMaps[i];
                    if (!g.EncZoneSeen(near.id)) continue;
                    foreach (var ex in near.exits)
                        if (ex.Value.map == map.id) Row(RowLink, "On y entre par : " + near.name, ToneTitle, "z:" + near.id);
                }
                if (encRowCount == 0) Row(RowText, "Aucun chemin connu n'y mène encore.", ToneDim);
                return;
            }
            EncHeader(Art.Texture(map.encPic), Gold, map.name, ToneTitle, "Niveau de zone " + map.level, "", "");
            encHeadUv = new Rect(0.22f, 0f, 0.5625f, 1f);
            if (map.desc.Length > 0) Row(RowQuote, map.desc);
            bool any = false;
            for (int i = 0; i < Database.EncMobs.Count; i++)
            {
                var e = Database.EncMobs[i];
                if (!e.zones.Contains(map.id)) continue;
                if (!any) Head("Monstres");
                any = true;
                bool met = g.EncKills(e.key) >= 0;
                Row(RowLink, met ? e.name : "???", met ? ToneTitle : ToneDim, e.link, 12f);
            }
            any = false;
            foreach (var kv in map.npcs)
            {
                NpcDef n;
                if (!Database.Npcs.TryGetValue(kv.Value, out n)) continue;
                if (!any) Head("Habitants");
                any = true;
                bool met = g.EncNpcMet(n.id);
                Row(RowLink, met ? n.name : "???", met ? ToneTitle : ToneDim, "n:" + n.id, 12f);
            }
            // Coffres ouverts, balises et feux allumés : comptés dans les objets à toucher de la carte.
            int chests = 0, chestsOpen = 0, fires = 0, firesLit = 0;
            foreach (var kv in map.props) CountProp(kv.Value, ref chests, ref chestsOpen, ref fires, ref firesLit);
            foreach (var kv in map.propCells) CountProp(kv.Value, ref chests, ref chestsOpen, ref fires, ref firesLit);
            if (chests + fires > 0)
            {
                Head("À trouver");
                if (chests > 0) Row(RowText, "Coffres ouverts : " + chestsOpen + " / " + chests, ToneText, "", 12f);
                if (fires > 0) Row(RowText, "Balises et feux allumés : " + firesLit + " / " + fires, ToneText, "", 12f);
            }
            Head("Sorties");
            foreach (var ex in map.exits)
            {
                MapDef to;
                if (!Database.Maps.TryGetValue(ex.Value.map, out to)) continue;
                Row(RowLink, "Vers : " + (g.EncZoneSeen(to.id) ? to.name : "lieu inconnu"), ToneTitle, "z:" + to.id, 12f);
            }
        }

        void CountProp(string propId, ref int chests, ref int chestsOpen, ref int fires, ref int firesLit)
        {
            PropDef pd;
            if (!Database.Props.TryGetValue(propId, out pd)) return;
            bool done = g.flags.Contains(pd.flag);
            if (pd.kind == Database.PropChest)
            {
                chests++;
                if (done) chestsOpen++;
            }
            else if (pd.kind == Database.PropBeacon || pd.kind == Database.PropFire)
            {
                fires++;
                if (done) firesLit++;
            }
        }

        void EncRowsNpc(NpcDef n)
        {
            string mapId = Database.EncNpcMap(n.id);
            MapDef map;
            Database.Maps.TryGetValue(mapId, out map);
            if (!g.EncNpcMet(n.id))
            {
                EncHeader(null, new Color(0.03f, 0.03f, 0.05f), "???", ToneDim, map != null && g.EncZoneSeen(map.id) ? map.name : "Lieu inconnu", "", "");
                Row(RowText, "Pas encore rencontré. Parle-lui une fois.", ToneDim);
                return;
            }
            EncHeader(Art.Texture(n.encPic), n.color, n.name, ToneTitle, n.title, map != null ? map.name : "", "");
            if (n.desc.Length > 0) Row(RowQuote, n.desc);
            if (n.lines != null && n.lines.Length > 0) Row(RowQuote, "« " + n.lines[0] + " »", ToneDim);
            if (map != null) Row(RowLink, "Où : " + map.name, ToneTitle, "z:" + map.id);
            if (n.shop != null && n.shop.Length > 0)
            {
                Head("Vend");
                for (int i = 0; i < n.shop.Length; i++)
                {
                    var d = Database.Item(n.shop[i]);
                    if (d != null) Row(RowLink, d.name + " : " + d.price + " or", ToneTitle, "i:" + d.id, 12f);
                }
                if (n.magicCount > 0) Row(RowText, "Et " + n.magicCount + " trouvailles magiques ou rares, qui changent à chaque retour.", ToneDim, "", 12f);
            }
            if (n.services != null && n.services.Length > 0)
            {
                Head("Services");
                for (int i = 0; i < n.services.Length; i++) Row(RowText, ServiceText(n.services[i]), ToneText, "", 12f);
            }
            bool any = false;
            for (int i = 0; i < Database.Quests.Count; i++)
            {
                var q = Database.Quests[i];
                if (q.giver != n.id && q.turnIn != n.id) continue;
                int st = g.St(q.id);
                // Une quête pas encore proposable reste secrète.
                if (st == 0 && !g.Offerable(q)) continue;
                if (!any) Head("Quêtes");
                any = true;
                Row(RowText, q.title + " : " + (st == 2 ? "terminée" : (st == 1 ? "en cours" : "à prendre")), st == 2 ? ToneDim : ToneText, "", 12f);
            }
        }

        static string ServiceText(int sv)
        {
            switch (sv)
            {
                case Database.SvUpgrade: return "Améliorer un objet porté, de +1 à +" + Database.MaxPlus + " : " + Database.UpgradeCost[0] + " à " + Database.UpgradeCost[Database.UpgradeCost.Length - 1] + " or (les fragments en paient une part).";
                case Database.SvSalvage: return "Démonter un objet contre des fragments (" + Database.SalvageShards[0] + " à " + Database.SalvageShards[Database.SalvageShards.Length - 1] + "). Un légendaire démonté laisse son aspect au recueil.";
                case Database.SvIdentify: return "Identifier un objet rare : " + Database.IdentifyBase + " or, plus " + Database.IdentifyPerLv + " par niveau d'objet.";
                case Database.SvEnchant: return "Enchanter : remplacer une propriété, à partir de " + (Database.EnchantBase + Database.EnchantPerLv) + " or.";
                case Database.SvGamble: return "Sacs fermés : un objet inconnu de l'emplacement choisi, à partir de " + (Database.GambleBase + Database.GamblePerLv) + " or.";
                case Database.SvImprint: return "Aspects : imprimer un aspect du recueil sur un objet rare (" + Database.ImprintGoldBase + " or, plus " + Database.ImprintGoldPerLv + " par niveau d'objet, et " + Database.ImprintShards + " fragments).";
                default: return "";
            }
        }

        // ------------------------------------------------------------------ la fiche : dessin

        float RowHeight(EncRow r, float w)
        {
            switch (r.kind)
            {
                case RowTitle: return 28f;
                case RowSub: return 21f;
                case RowHead: return 34f;
                case RowGap: return r.h;
                case RowButton: return 44f;
                case RowDots: return 24f;
                case RowLink: return Mathf.Max(30f, TextH(sWSmall, r.text, w - r.indent) + 8f);
                case RowQuote: return TextH(sEncQuote, r.text, w - r.indent) + 4f;
                default: return TextH(sWSmall, r.text, w - r.indent) + 2f;
            }
        }

        /// La fiche ouverte, sur le parchemin : « Retour » (ou « Liste » sur un écran étroit), l'image et le
        /// titre, puis les lignes, qui défilent au doigt. Renvoie le lien touché (une autre fiche, ou une action
        /// « !… »), ou null.
        string EncDrawCard(Rect card, Actor h, bool narrow)
        {
            if (narrow) Panel(card, new Color(0.01f, 0.02f, 0.04f, 0.85f));
            var inner = InfoBox(card);
            var old = GUI.color;
            EncBuildRows(h);
            string link = null;
            float top = inner.y;
            if (encBack.Count > 0 || narrow)
            {
                bool backBtn = encBack.Count > 0;
                var br = new Rect(inner.x, inner.y - 4f, 118f, 32f);
                if (WBtn(br, backBtn ? "Retour" : "Liste")) link = backBtn ? "!back" : "!list";
                if (narrow && backBtn && WBtn(new Rect(br.xMax + 8f, br.y, 96f, 32f), "Liste")) link = "!list";
                top += 34f;
            }
            var view = new Rect(inner.x, top, inner.width, inner.yMax - top);
            encCardRect = view;
            float w = view.width - 10f;
            if (!Mathf.Approximately(rWidth, w))
            {
                rWidth = w;
                for (int i = 0; i < encRowCount; i++) encRows[i].h = RowHeight(encRows[i], w);
            }
            if (encScrollTo >= 0f)
            {
                encCardScroll = encScrollTo;
                encScrollTo = -1f;
            }
            EncBeginScroll(view, ref encCardScroll, encCardH);

            // --- En-tête : image, nom, deux lignes de précision.
            float y = 0f;
            var pr = new Rect(0f, 0f, EncPicSize, EncPicSize);
            if (encHeadAspect != null) AspectIcon(Scaled(pr, 0.9f), encHeadAspect, encHeadAspectState);
            else if (encHeadPic != null)
            {
                GUI.color = encHeadTint;
                GUI.DrawTextureWithTexCoords(pr, encHeadPic, encHeadUv);
                GUI.color = old;
            }
            else Tint(texDisc, Scaled(pr, 0.8f), encHeadDisc);
            if (encHeadFrame >= 0) RarityFrame(pr, encHeadFrame, true);
            float tx = EncPicSize + 12f, tw = Mathf.Max(60f, w - tx);
            GUI.color = ToneColor(encHeadTone);
            float th = Mathf.Min(52f, TextH(sWText, encHeadTitle, tw));
            sWText.fontStyle = FontStyle.Bold;
            GUI.Label(new Rect(tx, 0f, tw, th), encHeadTitle, sWText);
            sWText.fontStyle = FontStyle.Normal;
            GUI.color = kDim;
            float sy = th + 2f;
            if (encHeadSub.Length > 0) { GUI.Label(new Rect(tx, sy, tw, 20f), encHeadSub, sWLine); sy += 20f; }
            if (encHeadSub2.Length > 0) { GUI.Label(new Rect(tx, sy, tw, 20f), encHeadSub2, sWLine); sy += 20f; }
            if (encHeadRight.Length > 0)
            {
                GUI.color = kTitle;
                GUI.Label(new Rect(tx, sy, tw, 20f), encHeadRight, sWLine);
                sy += 20f;
            }
            GUI.color = old;
            y = Mathf.Max(EncPicSize, sy) + 8f;

            // --- Lignes. Celles qui sont hors de la vue ne sont pas dessinées.
            float butinAt = -1f;
            for (int i = 0; i < encRowCount; i++)
            {
                var r = encRows[i];
                if (r.kind == RowHead && r.text == "Butin") butinAt = y;
                if (y + r.h >= encCardScroll && y <= encCardScroll + view.height)
                {
                    var rr = new Rect(r.indent, y, w - r.indent, r.h);
                    switch (r.kind)
                    {
                        case RowGap: break;
                        case RowHead:
                            Panel(new Rect(0f, y + 8f, w, 1f), new Color(kTitle.r, kTitle.g, kTitle.b, 0.45f));
                            GUI.color = kTitle;
                            GUI.Label(new Rect(0f, y + 10f, w, 24f), r.text, sWRow);
                            break;
                        case RowLink:
                            GUI.color = ToneColor(r.tone);
                            GUI.Label(new Rect(rr.x, y + 3f, rr.width, r.h - 6f), r.text, sWSmall);
                            // Souligné : c'est un lien vers une autre fiche.
                            Panel(new Rect(rr.x + 3f, y + r.h - 5f, Mathf.Min(rr.width - 6f, r.text.Length * 7.4f), 1f), new Color(GUI.color.r, GUI.color.g, GUI.color.b, 0.7f));
                            GUI.color = old;
                            if (Tap(rr)) link = r.link;
                            break;
                        case RowButton:
                            if (WBtn(new Rect(0f, y + 3f, Mathf.Min(w, 280f), 38f), r.text)) link = r.link;
                            break;
                        case RowDots:
                            GUI.color = kDim;
                            GUI.Label(new Rect(0f, y, 84f, 22f), r.text, sWLine);
                            GUI.color = old;
                            for (int b = 0; b < 4; b++)
                            {
                                var dr = new Rect(88f + b * 22f, y + 3f, 16f, 16f);
                                Tint(texDisc, dr, new Color(0f, 0f, 0f, 0.55f));
                                if ((r.mask & (1 << b)) != 0) Tint(texDisc, Scaled(dr, 0.78f), Database.RarityFrame[b]);
                            }
                            break;
                        case RowQuote:
                            GUI.color = ToneColor(r.tone);
                            GUI.Label(rr, r.text, sEncQuote);
                            break;
                        default:
                            GUI.color = ToneColor(r.tone);
                            GUI.Label(rr, r.text, sWSmall);
                            break;
                    }
                    GUI.color = old;
                }
                y += r.h;
            }
            encCardH = y + 12f;
            EncEndScroll(view, encCardScroll, encCardH);
            GUI.color = old;
            // « Que peut-il lâcher ? » : on saute à la section Butin à l'image suivante.
            if (link == "!butin")
            {
                if (butinAt >= 0f) encScrollTo = butinAt;
                return null;
            }
            return link;
        }

        /// Suit un lien touché dans la fiche : une autre fiche (elle entre dans l'historique), ou une action.
        void EncLink(string link)
        {
            if (string.IsNullOrEmpty(link)) return;
            if (link == "!back")
            {
                if (encBack.Count == 0) return;
                string prev = encBack[encBack.Count - 1];
                encBack.RemoveAt(encBack.Count - 1);
                EncGo(prev, false);
                return;
            }
            if (link == "!list")
            {
                encSel = "";
                encBack.Clear();
                return;
            }
            if (link == "!elite")
            {
                encElite = !encElite;
                return;
            }
            EncGo(link, true);
        }
    }
}

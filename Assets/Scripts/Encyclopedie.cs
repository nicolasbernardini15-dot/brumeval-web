using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Entrée du bestiaire : un monstre, ou une élite nommée (sa propre case, liée au monstre de base).
    public class EncMob
    {
        public string key = "";                 // « loup », ou « tourbier:Grand Tourbier » (clé de la sauvegarde)
        public MonsterDef def;
        public string eliteName = "";           // "" pour un monstre ordinaire
        public int trait;                       // trait réservé d'une élite nommée (Database.Trait…)
        public string name = "", desc = "", hint = "", hintBy = "", lore = "";
        public string pic = "";                 // « monstre_<id> » (Assets/Resources/Sprites)
        public string link = "";                // « m:<clé> », préparé une fois
        public readonly List<string> zones = new List<string>();    // cartes où on le rencontre (ids)
        public bool Named { get { return eliteName.Length > 0; } }
    }

    /// Ligne « où le trouver » d'un objet : un texte, et la fiche vers laquelle elle mène ("" = aucune).
    public class EncSource
    {
        public string text = "", link = "";
    }

    /// Bêta 0.13 « L'encyclopédie » (specs/encyclopedie-0.13.md) : les textes (une seule table, écrite par le
    /// narrative-designer : specs/encyclopedie-textes-0.13.md) et l'index calculé une fois au démarrage (zones de
    /// chaque monstre, sources de chaque objet, aspects de chaque compétence). Aucune chance ni aucun prix n'est
    /// écrit à la main : tout est lu dans les tables du jeu.
    public static partial class Database
    {
        // --- Réglages
        public const int EncStudyKills = 10;                // un monstre est « étudié » après 10 victoires (boss, élite nommée : 1)
        public const float EncMeetRange = 6f;               // un monstre à moins de 6 cases du héros contrôlé est « rencontré »
        public const float EncFightRange = 8f;              // fenêtre ouverte avec un ennemi à moins de 8 cases : « Autour de toi »
        public const float EncLongPress = 0.5f;             // appui long sur la barre de boss ou d'élite
        public const int EncHistory = 10;                   // fiches retenues par « Retour »
        public const int EncColumns = 5, EncColumnsNarrow = 3;
        public const float EncNarrow = 860f;                // largeur de fenêtre sous laquelle la fiche passe par-dessus la grille (4:3)
        public const string SfxPage = "ui_page";            // page qu'on tourne (repli : « ui_onglet »)
        // Nom des attaques annoncées, par forme (ordre de Database.Sk…) : cône, anneau, invocation, ruée, plongée, pluie.
        public static readonly string[] EncSkillNames = { "Coup en cône", "Onde en anneau", "Invocation", "Ruée en ligne", "Plongée", "Pluie de cercles" };
        public static readonly string[] EncBasicNames = { "Coup annoncé", "Coup en ligne", "Tir en cloche", "Tir lent", "Coup en cône" };

        public static readonly List<EncMob> EncMobs = new List<EncMob>();
        public static readonly List<ItemDef> EncItems = new List<ItemDef>();        // bases et objets fixes, dans l'ordre d'affichage
        public static readonly List<NpcDef> EncNpcs = new List<NpcDef>();
        public static readonly List<MapDef> EncMaps = new List<MapDef>();
        static readonly Dictionary<string, EncMob> encMobByKey = new Dictionary<string, EncMob>();
        static readonly Dictionary<string, List<EncSource>> encSources = new Dictionary<string, List<EncSource>>();
        static readonly Dictionary<string, List<AspectDef>> encSkillAspects = new Dictionary<string, List<AspectDef>>();
        static readonly Dictionary<string, string> encNpcMap = new Dictionary<string, string>();    // PNJ -> carte où il se tient
        static readonly Dictionary<string, string[]> encEliteTexts = new Dictionary<string, string[]>();
        static readonly List<EncSource> noSources = new List<EncSource>();
        static readonly List<AspectDef> noAspects = new List<AspectDef>();
        public static int EncItemDots;                      // total des pastilles d'objets (une base : 4, un objet fixe : 1)

        public static string EncMobKey(string mobId, string eliteName)
        {
            return string.IsNullOrEmpty(eliteName) ? mobId : mobId + ":" + eliteName;
        }

        public static EncMob EncMobOf(string key)
        {
            EncMob e;
            return key != null && encMobByKey.TryGetValue(key, out e) ? e : null;
        }

        /// Où trouver l'objet « id » (liste vide s'il n'a aucune source connue).
        public static List<EncSource> EncSourcesOf(string id)
        {
            List<EncSource> l;
            return id != null && encSources.TryGetValue(id, out l) ? l : noSources;
        }

        /// Aspects qui modifient la compétence « id ».
        public static List<AspectDef> EncAspectsOf(string skillId)
        {
            List<AspectDef> l;
            return skillId != null && encSkillAspects.TryGetValue(skillId, out l) ? l : noAspects;
        }

        /// Carte où se tient le PNJ « id » ("" s'il n'est placé nulle part).
        public static string EncNpcMap(string id)
        {
            string m;
            return id != null && encNpcMap.TryGetValue(id, out m) ? m : "";
        }

        /// Vrai si « d » est une base d'objets générés (elle existe dans les 4 raretés).
        public static bool EncIsBase(ItemDef d)
        {
            return d != null && d.baseLv > 0 && EquipSlot(d.kind) >= 0;
        }

        /// « 6 % », « 0,5 % » : une chance lue dans une table.
        public static string EncPct(float chance)
        {
            float p = chance * 100f;
            return (p < 1f && p > 0f ? Tenth(p) : Mathf.RoundToInt(p).ToString()) + " %";
        }

        /// Classe qui possède la compétence « id » (null si aucune ; l'Esquive commune : la première).
        public static ClassDef EncSkillOwner(string skillId)
        {
            for (int c = 0; c < Classes.Count; c++)
                if (Classes[c].Index(skillId) >= 0) return Classes[c];
            return null;
        }

        // ------------------------------------------------------------------ chiffres des fiches (lus dans les tables)

        /// Propriétés possibles à cet emplacement (ordre de ItemStatNames), ou null.
        public static int[] EncPropPool(int slot)
        {
            return slot >= 0 && slot < PropPools.Length ? PropPools[slot] : null;
        }

        /// Fourchette d'une propriété au niveau d'objet « ilvl », à la force d'un rare : « Attaque 4 à 8 ».
        public static string EncPropRange(int k, int ilvl)
        {
            k = Mathf.Clamp(k, 0, ItemStats - 1);
            float mid = PropBase[k] + PropPerLv[k] * Mathf.Clamp(ilvl, 1, MaxItemLv);
            float lo = mid * PropRollMin, hi = mid * PropRollMax;
            if (PropCap[k] > 0f)
            {
                lo = Mathf.Min(lo, PropCap[k]);
                hi = Mathf.Min(hi, PropCap[k]);
            }
            bool pct = StatPercent[k];
            int a = Mathf.Max(1, Mathf.RoundToInt(lo * (pct ? 100f : 1f))), b = Mathf.Max(1, Mathf.RoundToInt(hi * (pct ? 100f : 1f)));
            return ItemStatNames[k] + " " + (a == b ? a.ToString() : a + " à " + b) + (pct ? " %" : "");
        }

        /// Bonus de base de « b » au niveau d'objet « ilvl » (+12 % par niveau au-dessus de celui de la base), sur une ligne.
        public static string EncBaseStats(ItemDef b, int ilvl)
        {
            float scale = 1f + (b.baseLv > 0 ? BaseScalePerLv * Mathf.Max(0, ilvl - b.baseLv) : 0f);
            string s = "";
            for (int k = 0; k < ItemStats; k++)
            {
                float v = ItemStat(b, k);
                if (Mathf.Abs(v) < 0.0001f) continue;
                if (!StatPercent[k]) v = Mathf.Max(1f, Mathf.Round(v * scale));
                s += (s.Length > 0 ? "  ·  " : "") + StatText(k, v);
            }
            return s;
        }

        /// Bases que le groupe peut voir tomber au niveau d'objet « ilvl » : leurs noms courts, sans doublon.
        public static string EncGroupBases(int ilvl, List<Actor> party)
        {
            string s = "";
            int n = 0;
            for (int i = 0; i < genBases.Count; i++)
            {
                var b = genBases[i];
                if (b.baseLv > ilvl || !ClassOk(b, party)) continue;
                string noun = b.noun.Length > 0 ? b.noun : b.name;
                if (s.IndexOf(noun, System.StringComparison.Ordinal) >= 0) continue;
                n++;
                if (n > 9) { s += "…"; break; }
                s += (s.Length > 0 ? ", " : "") + noun;
            }
            return s;
        }

        /// Une table de raretés en clair : « commun 58 % · magique 32 % · rare 9 % · légendaire 1 % ».
        public static string EncRarityLine(float[] table)
        {
            string s = "";
            for (int r = 0; r < table.Length && r < RarityNames.Length; r++)
            {
                if (table[r] <= 0f) continue;
                s += (s.Length > 0 ? " · " : "") + RarityNames[r].ToLowerInvariant() + " " + EncPct(table[r]);
            }
            return s;
        }

        /// Nombre d'aspects d'une catégorie (0 si elle ne va pas sur cet emplacement).
        public static int EncAspectCount(int slot, AspectCat cat)
        {
            int n = 0;
            for (int i = 0; i < Aspects.Count; i++)
                if (Aspects[i].cat == cat && AspectFits(Aspects[i], slot)) n++;
            return n;
        }

        static void BuildEncyclopedia()
        {
            BuildEncTexts();
            BuildEncMobs();
            BuildEncItems();
            BuildEncSources();
            for (int i = 0; i < EncMobs.Count; i++)
            {
                EncMobs[i].pic = "monstre_" + EncMobs[i].def.id;
                EncMobs[i].link = "m:" + EncMobs[i].key;
            }
            foreach (var kv in Npcs)
            {
                kv.Value.encPic = "pnj_" + kv.Key;
                EncNpcs.Add(kv.Value);
            }
            foreach (var kv in Maps)
            {
                kv.Value.encPic = "carte_" + kv.Key;
                EncMaps.Add(kv.Value);
                foreach (var n in kv.Value.npcs)
                    if (!encNpcMap.ContainsKey(n.Value)) encNpcMap[n.Value] = kv.Key;
            }
            for (int i = 0; i < Aspects.Count; i++)
            {
                var a = Aspects[i];
                if (a.skill.Length == 0) continue;
                List<AspectDef> l;
                if (!encSkillAspects.TryGetValue(a.skill, out l))
                {
                    l = new List<AspectDef>();
                    encSkillAspects[a.skill] = l;
                }
                l.Add(a);
            }
        }

        // ------------------------------------------------------------------ textes (la seule table à retoucher)

        static void MobText(string id, string desc, string hint, string hintBy, string lore, params string[] tips)
        {
            MonsterDef m;
            if (!Monsters.TryGetValue(id, out m)) return;
            m.desc = desc;
            m.hint = hint;
            m.hintBy = hintBy;
            m.lore = lore;
            m.tips = tips;
        }

        static void EliteText(string key, string desc, string hint, string hintBy, string lore)
        {
            encEliteTexts[key] = new[] { desc, hint, hintBy, lore };
        }

        static void MapText(string id, string desc)
        {
            MapDef m;
            if (Maps.TryGetValue(id, out m)) m.desc = desc;
        }

        static void NpcText(string id, string title, string desc)
        {
            NpcDef n;
            if (!Npcs.TryGetValue(id, out n)) return;
            n.title = title;
            n.desc = desc;
        }

        /// Textes de l'encyclopédie, recopiés de specs/encyclopedie-textes-0.13.md. Monstre : description (dès la
        /// rencontre), indice et qui le dit (tant qu'il n'est pas vaincu), ligne d'histoire et astuces (une fois
        /// étudié ; une astuce par attaque annoncée dans l'ordre de « skills », le coup de base en dernier).
        static void BuildEncTexts()
        {
            MobText("champignon", "Un champignon qui marche, lentement, et se tasse avant de frapper. On le croirait inoffensif.",
                "« Son chapeau soigne la fièvre de brume. Encore faut-il qu'il te laisse le cueillir. »", "Ysolde",
                "Ils poussent là où la brume reste la nuit. Ysolde sait les cuisiner, et ne dit pas qui le lui a appris.",
                "Coup de base : « Quand il s'écrase sur lui-même, recule d'un pas : son coup ne porte pas loin. »");
            MobText("loup", "Maigre, gris, toujours en bande. Il mord quand on lui tourne le dos.",
                "« Ils sortent de la forêt depuis que la flamme est morte. Ne leur tourne jamais le dos. »", "Orso",
                "Tant que le phare brûlait, aucun loup ne passait la lisière. Ceux-là ne chassent pas : ils fuient quelque chose.",
                "Morsure : « Il recule et se ramasse avant de bondir : écarte-toi, il mord dans le vide. »");
            MobText("slime", "Une boule de mousse humide qui gonfle par à-coups avant de bondir.",
                "« Ça mange mon charbon et ça glisse sous la lame. Vise bien. »", "Bram",
                "Ils ne s'approchent que du fer rouillé. Depuis que la brume ronge le métal en une nuit, il y en a partout.",
                "Coup de base : « Deux gonflements, puis le bond : compte, et esquive au second. »");
            MobText("cerf", "Le gardien de la forêt des Saules, blanc comme la brume. Quelque chose pend à ses bois.",
                "« Quand il se cabre, écarte-toi. Quand le sol rougit, bouge. »", "Maëlle",
                "Il veillait sur les Saules bien avant la première Veille. La lanterne pendue à ses bois était celle du Veilleur qui n'est jamais remonté.",
                "Piétinement : « Le sol rougit autour de lui : sors du cercle avant qu'il retombe. »",
                "Charge : « Il baisse la tête et vise une ligne : pas de côté, jamais en arrière. »",
                "Second anneau (sous 50 %) : « Un cercle plus large suit le premier : ne t'arrête pas au bord. »",
                "Coup de bois : « Ses bois portent loin : reste sur son flanc plutôt que face à lui. »");
            MobText("echassier", "Un grand oiseau d'eau tout en os, les plumes collées par la vase. Il replie le cou avant de piquer.",
                "« Quand il replie le cou, fais un pas de côté. Son bec ne va que tout droit. »", "Oriane",
                "Les passeurs disaient qu'ils guettaient les voyageurs tombés des passerelles. Depuis que les balises sont mortes, ils n'attendent plus qu'on tombe.",
                "Coup de bec : « Une fine ligne rouge part de son bec : sors-en par le côté. »");
            MobText("crapaud", "Gros comme un chien, une petite lanterne de chair sur la tête. De loin, on le prend pour une balise.",
                "« Ils pêchent avec une lanterne sur la tête. Attention, ça crache. »", "Gaël",
                "Son leurre imite la flamme des balises. Les voyageurs perdus le suivaient en croyant rentrer chez eux.",
                "Crachat de vase : « Sors du cercle avant qu'il soit plein, et ne reste pas dans la flaque : elle ralentit. »",
                "Saut en arrière : « Il recule d'un bond quand on l'approche, puis doit attendre : frappe juste après. »");
            MobText("follet", "Une boule de feu froid née de la tourbe, avec deux yeux ronds. Il fonce, gonfle et éclate.",
                "« Si une petite flamme te fonce dessus, ne l'attends pas. Elle éclate. »", "Oriane",
                "Une miette de lumière que la tourbe a recrachée. Les follets n'ont pas de mémoire, seulement faim de chaleur.",
                "Embrasement : « Tue-le avant qu'il éclate ou sors de l'anneau. Mieux : laisse-le exploser au milieu des autres monstres. »");
            MobText("tourbier", "Un tas de tourbe et de racines qui marche, un vieux pieu planté dans le dos. Rien ne le fait reculer.",
                "« Quand il lève les deux bras, ne reste pas devant lui. »", "Oriane",
                "Le pieu dans son dos vient d'une balise. Personne ne sait s'il l'a arraché, ou si c'est la balise qui l'a fait naître.",
                "Écrasement : « Il lève les deux bras et un cône rouge s'étend devant lui : passe sur son flanc. »",
                "Poing de tourbe : « Son poing s'annonce à peine : un héros fragile reste à distance. »");
            MobText("lanternier", "Un ancien allumeur de lanternes, trempé, sa perche à la main. Sa lanterne brûle violet.",
                "« Vise celui qui porte la lanterne. Les petites flammes s'éteignent avec lui. »", "Oriane",
                "Ils allumaient les trente-deux balises du marais. Ils font encore leur tournée chaque nuit, sans voir que leur flamme a changé de couleur.",
                "Appel des follets : « Cercle violet à ses pieds : des follets arrivent. Abats-le, ils s'éteignent tous. »",
                "Lueur froide : « La lueur avance lentement : un pas de côté suffit. »");
            MobText("sonneur", "Un géant noyé qui traîne une cloche fêlée au bout d'une chaîne. Il s'en sert comme d'une masse.",
                "« On disait que sous la cloche, c'était le seul endroit où on n'entendait pas le glas. »", "Gaël",
                "Il sonnait la Veille du haut de la chapelle. Sa cloche s'est tue l'hiver où le dernier Veilleur est descendu ; elle ne sonne plus que pour ceux qui approchent de l'escalier.",
                "Glas (phase 1) : « Sa cloche s'allume au-dessus de sa tête : colle-toi à lui, dans le disque bleu. »",
                "Double glas (phase 2) : « Deux anneaux à la suite : le disque bleu à ses pieds reste sûr pour les deux. »",
                "Volée de cloche (coup de base) : « Il arme sa cloche, cône rouge devant lui : recule ou passe derrière. »",
                "Renforts : « Quand l'eau des canaux bouillonne, des échassiers remontent : tiens-toi loin des bords. »");
            MobText("avaleuse", "Une immense lamproie de brume, presque transparente. Dans son ventre flottent des flammes.",
                "« Ne te fie pas aux lumières, en bas. »", "Oriane",
                "Elle boit la lumière comme d'autres boivent l'eau. Son nid touche la porte du Guetteur : elle n'a pas trouvé la flamme mère toute seule.",
                "Plongée : « Le cercle te suit puis se fige : bouge à ce moment-là. »",
                "Pluie de lueurs : « Six cercles tombent autour du groupe : sors de celui qui est sous toi. »",
                "Lueurs perdues : « Fais exploser un follet contre elle : elle reste étourdie 2 s. »",
                "Souffle de brume : « Ne reste pas devant sa gueule : le souffle ralentit longtemps. »",
                "Gueule en avant : « Un long rectangle au sol : sors-en par le côté. »",
                "Morsure (coup de base) : « Elle mord de près : les tireurs gardent leurs distances. »");

            // Élites nommées (étudiées dès la 1re victoire ; leurs astuces sont celles du monstre de base).
            EliteText("tourbier:Grand Tourbier", "Plus vieux et plus large que les autres, il garde l'îlot est. Une croûte de vase le couvre quand on le blesse.",
                "« Quand la vase le recouvre, attends qu'elle tombe. Frapper la croûte, c'est frapper un mur. »", "Oriane",
                "Ses racines plongent jusque sous la balise de l'est. On dirait qu'il la protège autant qu'il l'empêche de brûler.");
            EliteText("lanternier:Ancien Lanternier", "Le plus vieux des allumeurs, sur l'îlot nord, là où plus rien ne brille. Il appelle plus de follets que les autres.",
                "« Sur la vieille passerelle, il y en a un qui tire trois lueurs à la fois. Ne reste pas en face. »", "Oriane",
                "Il tenait le registre des balises, autrefois. Il compte encore à voix basse, avant chaque appel.");
            EliteText("echassier:Échassier-roi", "Plus grand, plus rapide, et son bec pique deux fois à la fois. Les autres échassiers le suivent.",
                "« Deux lignes partent de son bec, pas une. Écarte-toi franchement. »", "",
                "Il est entré dans la chapelle avec l'eau et n'en est jamais ressorti. Les échassiers du marais semblent l'attendre.");

            MapText("brumeval", "Village sous la brume, au bord de la forêt des Saules. Le phare-lanterne y veille, ou devrait.");
            MapText("lisiere", "Sentier des saules, étang et cercle de pierres levées. Les loups en sortent depuis que la flamme est morte.");
            MapText("marais", "Eau noire, îlots de tourbe et passerelles pourries. Trente-deux balises le jalonnaient ; trois tiennent encore debout.");
            MapText("chapelle", "La chapelle de la Veille, à moitié sous l'eau. Sa cloche est tombée à travers le toit et bouche la nef.");
            MapText("crypte", "Une salle ronde sous l'autel, quatre bassins qui luisent. Dans le mur est, une porte scellée, tiède au toucher.");

            NpcText("maelle", "Doyenne du village", "La doyenne de Brumeval. Elle parle de la brume comme d'une voisine qu'on connaît trop bien.");
            NpcText("orso", "Gardien du phare", "Vingt ans qu'il garde le phare-lanterne, à la porte de l'est. Il n'avait jamais vu la flamme s'éteindre.");
            NpcText("forgeron", "Forgeron", "Il forge, améliore et démonte. Son père forgeait pour les Veilleurs, sans jamais dire contre quoi.");
            NpcText("marchande", "Bric-à-brac", "Elle rachète tout sans demander d'où ça vient. Certains objets, elle les range à part et ne les revend jamais.");
            NpcText("armuriere", "Armurière", "Armures, casques, gants et bottes. Sa mère cousait pour les Veilleurs : pour elle, une armure est une promesse de revenir.");
            NpcText("joaillier", "Joaillier", "Anneaux et amulettes ; il révèle ce que la brume a voilé. Certaines pierres, il refuse de les ouvrir.");
            NpcText("apothicaire", "Apothicaire", "Fioles et parchemins, au coin de la place près du puits. Elle a un remède pour chaque mal de la brume. Presque.");
            NpcText("colporteur", "Marchand de passage", "Il vend des sacs fermés dont il ignore le contenu. Il arrive quand la lanterne faiblit, et personne ne l'a vu venir.");
            NpcText("aubergiste", "Aubergiste", "Un lit, une soupe, un coffre pour tes affaires. Jamais de questions, ni posées, ni répondues.");
            NpcText("portails", "Maître des portails", "Il ramène ceux qui se sont trop éloignés. Il écoute les portails comme on écoute quelqu'un dormir.");
            NpcText("enfant", "Enfant du village", "Elle a vu quelqu'un sans visage dans le marais. Personne ne la croit, sauf les traces dans la boue.");
            NpcText("pecheur", "Pêcheur", "Il connaît les histoires qu'on ne raconte plus. Ses poissons restent au fond, tournés vers le nord.");
            NpcText("oriane", "Cueilleuse de joncs", "Elle vit sur pilotis à l'entrée du marais et compte tout : les planches, les balises, les jours. Elle a connu Ancel.");
        }

        // ------------------------------------------------------------------ index

        static int CompareEncMobs(EncMob a, EncMob b)
        {
            int c = a.def.level.CompareTo(b.def.level);
            if (c != 0) return c;
            c = a.def.boss.CompareTo(b.def.boss);
            if (c != 0) return c;
            c = string.CompareOrdinal(a.def.id, b.def.id);
            if (c != 0) return c;
            return a.Named.CompareTo(b.Named);
        }

        /// Les 11 monstres et les 3 élites nommées, par niveau, avec les zones où on les rencontre (meutes des
        /// cartes, boss des grilles).
        static void BuildEncMobs()
        {
            foreach (var kv in Monsters)
            {
                var m = kv.Value;
                var e = new EncMob { key = m.id, def = m, name = m.name, desc = m.desc, hint = m.hint, hintBy = m.hintBy, lore = m.lore };
                EncMobs.Add(e);
                encMobByKey[e.key] = e;
            }
            foreach (var kv in Maps)
            {
                var map = kv.Value;
                if (map.packs != null)
                {
                    for (int k = 0; k < map.packs.Length; k++)
                    {
                        var p = map.packs[k];
                        EncMob e;
                        if (p == null || !encMobByKey.TryGetValue(p.mob, out e)) continue;
                        if (!e.zones.Contains(map.id)) e.zones.Add(map.id);
                        if (p.eliteName.Length == 0) continue;
                        string key = EncMobKey(p.mob, p.eliteName);
                        if (encMobByKey.ContainsKey(key)) continue;
                        var el = new EncMob { key = key, def = e.def, eliteName = p.eliteName, trait = p.trait, name = p.eliteName };
                        string[] t;
                        if (encEliteTexts.TryGetValue(key, out t))
                        {
                            el.desc = t[0];
                            el.hint = t[1];
                            el.hintBy = t[2];
                            el.lore = t[3];
                        }
                        el.zones.Add(map.id);
                        EncMobs.Add(el);
                        encMobByKey[key] = el;
                    }
                }
                // Boss placés par une lettre de la grille (une carte à meutes n'y place plus que ses boss).
                foreach (var mk in map.mobs)
                {
                    EncMob e;
                    if (!encMobByKey.TryGetValue(mk.Value, out e)) continue;
                    if (map.packs != null && !e.def.boss) continue;
                    bool placed = false;
                    for (int r = 0; r < map.rows.Length && !placed; r++)
                        if (map.rows[r].IndexOf(mk.Key) >= 0) placed = true;
                    if (placed && !e.zones.Contains(map.id)) e.zones.Add(map.id);
                }
            }
            EncMobs.Sort(CompareEncMobs);
        }

        static int CompareEncItems(ItemDef a, ItemDef b)
        {
            int c = KindOrder(a.kind).CompareTo(KindOrder(b.kind));
            if (c != 0) return c;
            c = EncIsBase(b).CompareTo(EncIsBase(a));          // les bases d'abord
            if (c != 0) return c;
            c = a.rarity.CompareTo(b.rarity);
            if (c != 0) return c;
            c = a.price.CompareTo(b.price);
            if (c != 0) return c;
            return string.CompareOrdinal(a.id, b.id);
        }

        /// Une case par base et par objet fixe (à ce moment du démarrage, aucun exemplaire généré n'existe encore).
        static void BuildEncItems()
        {
            EncItemDots = 0;
            foreach (var kv in Items)
            {
                var d = kv.Value;
                if (d.generated) continue;
                EncItems.Add(d);
                EncItemDots += EncIsBase(d) ? 4 : 1;
            }
            EncItems.Sort(CompareEncItems);
        }

        static void Src(string itemId, string text, string link)
        {
            if (string.IsNullOrEmpty(itemId) || Item(itemId) == null) return;
            List<EncSource> l;
            if (!encSources.TryGetValue(itemId, out l))
            {
                l = new List<EncSource>();
                encSources[itemId] = l;
            }
            l.Add(new EncSource { text = text, link = link ?? "" });
        }

        static void SrcProp(MapDef map, string propId)
        {
            PropDef pd;
            if (!Props.TryGetValue(propId, out pd)) return;
            string where = (pd.name.Length > 0 ? pd.name : "Coffre") + ", " + map.name;
            Src(pd.item, where, "z:" + map.id);
            Src(pd.item2, where, "z:" + map.id);
        }

        /// Sources de chaque objet, lues dans les données : boutiques, butin fixe, récompenses et butins de
        /// quête, coffres, objets clés des boss, et pour une base : butin des monstres, sacs fermés, vitrines.
        /// Un objet ajouté plus tard aura ses sources tout seul.
        static void BuildEncSources()
        {
            foreach (var kv in Npcs)
            {
                var n = kv.Value;
                if (n.shop == null) continue;
                for (int i = 0; i < n.shop.Length; i++)
                {
                    var d = Item(n.shop[i]);
                    if (d != null) Src(d.id, n.name + " : " + d.price + " or", "n:" + n.id);
                }
            }
            for (int i = 0; i < Loot.Length; i++)
            {
                var l = Loot[i];
                MonsterDef m;
                if (l.mob.Length == 0) Src(l.item, "Tout monstre ordinaire : " + EncPct(l.chance), "");
                else if (Monsters.TryGetValue(l.mob, out m)) Src(l.item, m.name + " : " + EncPct(l.chance), "m:" + m.id);
            }
            Src("potion_soin", "Élites : " + EncPct(ElitePotion) + " en plus", "");
            for (int i = 0; i < Quests.Count; i++)
            {
                var q = Quests[i];
                NpcDef giver, turn;
                Npcs.TryGetValue(q.giver ?? "", out giver);
                Npcs.TryGetValue(q.turnIn ?? "", out turn);
                if (!string.IsNullOrEmpty(q.rewardItem))
                    Src(q.rewardItem, "Récompense : " + q.title + (turn != null ? " (" + turn.name + ")" : ""), turn != null ? "n:" + turn.id : "");
                if (q.giveItem.Length > 0)
                    Src(q.giveItem, "Confié pour la quête : " + q.title + (giver != null ? " (" + giver.name + ")" : ""), giver != null ? "n:" + giver.id : "");
                MonsterDef dm;
                if (q.type == QuestType.Collect && Monsters.TryGetValue(q.dropMob, out dm))
                    Src(q.target, dm.name + " : " + EncPct(q.dropChance) + ", pendant la quête " + q.title, "m:" + dm.id);
            }
            foreach (var kv in Maps)
            {
                foreach (var p in kv.Value.props) SrcProp(kv.Value, p.Value);
                foreach (var p in kv.Value.propCells) SrcProp(kv.Value, p.Value);
            }
            foreach (var kv in Monsters)
                if (kv.Value.keyItem.Length > 0) Src(kv.Value.keyItem, kv.Value.name + " : à chaque victoire, s'il manque", "m:" + kv.Key);
            // Légendaires nommés qui sortent des tirages.
            for (int i = 0; i < uniques.Count; i++)
                Src(uniques[i].id, "Tout butin légendaire : un légendaire sur " + Mathf.RoundToInt(1f / NamedLegendChance) + " est un objet nommé", "");
            // Bases : butin de tous les monstres, élites et boss, sacs du Colporteur, vitrines.
            for (int i = 0; i < genBases.Count; i++)
            {
                var b = genBases[i];
                int slot = EquipSlot(b.kind);
                Src(b.id, "Tout monstre, dès le niveau d'objet " + b.baseLv + " (équipement : " + EncPct(DropItemChance) + ")", "");
                Src(b.id, "Élites et boss : magique ou mieux", "");
                foreach (var kv in Npcs)
                {
                    var n = kv.Value;
                    if (n.services != null && System.Array.IndexOf(n.services, SvGamble) >= 0)
                        Src(b.id, "Sac fermé : " + n.name + ", emplacement " + EquipNames[slot], "n:" + n.id);
                    if (n.magicCount <= 0) continue;
                    if (n.magicSlots != null && n.magicSlots.Length > 0 && System.Array.IndexOf(n.magicSlots, slot) < 0) continue;
                    Src(b.id, "Vitrine de " + n.name + " (magique ou rare)", "n:" + n.id);
                }
            }
        }
    }

    /// Partie « encyclopédie » du chef d'orchestre : ce que le joueur a découvert (monstres, objets, aspects,
    /// PNJ), les points dorés des entrées pas encore regardées, la sauvegarde et la conversion des anciennes parties.
    public partial class Game
    {
        readonly Dictionary<string, int> encMobs = new Dictionary<string, int>();     // clé -> victoires (0 = rencontré seulement)
        readonly Dictionary<string, int> encItems = new Dictionary<string, int>();    // base ou objet fixe -> raretés obtenues (bits)
        readonly HashSet<string> encAspSeen = new HashSet<string>();
        readonly HashSet<string> encNpcs = new HashSet<string>();
        readonly HashSet<string> encNew = new HashSet<string>();                      // « m:loup », « i:hache_fer », « a:… », « n:… », « z:… »
        /// Change à chaque découverte : l'interface refait alors ses listes et ses fiches.
        public int encStamp;
        bool encMute;                       // chargement, conversion : on découvre sans poser de point doré

        /// Nouvelle partie : encyclopédie vide, sauf ce que le groupe a déjà en poche.
        void EncReset()
        {
            encMobs.Clear();
            encItems.Clear();
            encAspSeen.Clear();
            encNpcs.Clear();
            encNew.Clear();
            encMute = true;
            foreach (var kv in inv) EncItem(kv.Key);
            encMute = false;
            encStamp++;
        }

        /// Pose le point doré d'une entrée qui vient d'apparaître.
        void EncMark(string key)
        {
            if (!encMute) encNew.Add(key);
            encStamp++;
        }

        public bool EncIsNew(string key) { return encNew.Contains(key); }

        /// La fiche « key » vient d'être ouverte : son point doré s'éteint.
        public void EncLooked(string key)
        {
            if (encNew.Remove(key)) encStamp++;
        }

        /// Vrai s'il reste une entrée pas encore regardée d'un des genres donnés (« m », « i », « a », « n », « z »).
        public bool EncAnyNew(string kinds)
        {
            foreach (var k in encNew)
                if (k.Length > 0 && kinds.IndexOf(k[0]) >= 0) return true;
            return false;
        }

        /// 4 fois par seconde (Game.Update) : un monstre qui a pris une cible, ou qui passe à moins de 6 cases du
        /// héros contrôlé, est « rencontré ». Chaque monstre n'est signalé qu'une fois.
        void EncTick()
        {
            var L = Leader;
            if (L == null) return;
            float r2 = Database.EncMeetRange * Database.EncMeetRange;
            Vector2 at = L.Pos;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m == null || m.dead || m.encMet || m.mob == null) continue;
                if (m.target == null && (m.Pos - at).sqrMagnitude > r2) continue;
                m.encMet = true;
                EncMeet(m.mob.id);
                if (m.EliteName.Length > 0) EncMeet(Database.EncMobKey(m.mob.id, m.EliteName));
            }
        }

        public void EncMeet(string key)
        {
            if (encMobs.ContainsKey(key) || Database.EncMobOf(key) == null) return;
            encMobs[key] = 0;
            EncMark("m:" + key);
        }

        void EncKillKey(string key)
        {
            if (Database.EncMobOf(key) == null) return;
            int n;
            bool known = encMobs.TryGetValue(key, out n);
            encMobs[key] = n + 1;
            if (!known) EncMark("m:" + key);
            else encStamp++;
        }

        /// Un monstre vient d'être vaincu (là où le compteur de victoires augmente).
        public void EncKill(Actor m)
        {
            if (m == null || m.mob == null) return;
            EncKillKey(m.mob.id);
            if (m.EliteName.Length > 0) EncKillKey(Database.EncMobKey(m.mob.id, m.EliteName));
        }

        /// Victoires sur l'entrée « key » du bestiaire : -1 = jamais rencontré, 0 = rencontré seulement.
        public int EncKills(string key)
        {
            int n;
            return key != null && encMobs.TryGetValue(key, out n) ? n : -1;
        }

        /// Monstre « étudié » : vaincu 10 fois (un boss ou une élite nommée : 1 fois). Ses notes de veille s'ouvrent.
        public bool EncStudied(EncMob e)
        {
            if (e == null) return false;
            return EncKills(e.key) >= (e.def.boss || e.Named ? 1 : Database.EncStudyKills);
        }

        /// Un objet est entré dans le sac, le coffre ou l'équipement : sa base (ou l'objet fixe), sa rareté et
        /// son aspect sont découverts.
        public void EncItem(string id)
        {
            var d = Database.Item(id);
            if (d == null) return;
            string key = d.generated ? d.baseId : d.id;
            if (string.IsNullOrEmpty(key)) return;
            int bit = 1 << Database.Rar(d), mask;
            encItems.TryGetValue(key, out mask);
            if ((mask & bit) == 0)
            {
                encItems[key] = mask | bit;
                if (mask == 0) EncMark("i:" + key);
                else encStamp++;
            }
            if (d.aspectId.Length > 0) EncAspectSeen(d.aspectId);
        }

        /// Raretés obtenues de la base (ou de l'objet fixe) « key » : 1 commun, 2 magique, 4 rare, 8 légendaire.
        public int EncItemMask(string key)
        {
            int mask;
            return key != null && encItems.TryGetValue(key, out mask) ? mask : 0;
        }

        public void EncAspectSeen(string id)
        {
            if (Database.Aspect(id) == null || !encAspSeen.Add(id)) return;
            EncMark("a:" + id);
        }

        /// État d'un aspect : 0 inconnu, 1 vu (sur un objet obtenu), 2 au recueil (démonté chez Bram).
        public int EncAspectState(string id)
        {
            if (codex.ContainsKey(id)) return 2;
            return encAspSeen.Contains(id) ? 1 : 0;
        }

        public void EncNpc(string id)
        {
            if (string.IsNullOrEmpty(id) || !Database.Npcs.ContainsKey(id) || !encNpcs.Add(id)) return;
            EncMark("n:" + id);
        }

        public bool EncNpcMet(string id) { return encNpcs.Contains(id); }

        public bool EncZoneSeen(string mapId) { return flags.Contains("vu_" + mapId); }

        /// Compteur d'un sous-onglet : 0 bestiaire (vaincus / 14), 1 objets (pastilles), 2 aspects (au recueil / 32),
        /// 4 lieux (zones et PNJ). Les compétences (3) n'en ont pas.
        public void EncCount(int tab, out int have, out int total)
        {
            have = 0;
            total = 0;
            switch (tab)
            {
                case 0:
                    total = Database.EncMobs.Count;
                    foreach (var kv in encMobs) if (kv.Value > 0) have++;
                    break;
                case 1:
                    total = Database.EncItemDots;
                    foreach (var kv in encItems)
                    {
                        var d = Database.Item(kv.Key);
                        if (d == null || d.generated) continue;
                        if (!Database.EncIsBase(d)) { have++; continue; }
                        for (int b = 0; b < 4; b++) if ((kv.Value & (1 << b)) != 0) have++;
                    }
                    break;
                case 2:
                    total = Database.Aspects.Count;
                    have = codex.Count;
                    break;
                case 4:
                    total = Database.EncMaps.Count + Database.EncNpcs.Count;
                    for (int i = 0; i < Database.EncMaps.Count; i++) if (EncZoneSeen(Database.EncMaps[i].id)) have++;
                    have += encNpcs.Count;
                    break;
            }
        }

        /// Aspects vus mais pas encore au recueil (« + 4 vus »).
        public int EncAspectsSeenOnly()
        {
            int n = 0;
            foreach (var id in encAspSeen) if (!codex.ContainsKey(id)) n++;
            return n;
        }

        /// « Ton encyclopédie : 42 % » : moyenne des 4 compteurs.
        public int EncPercent()
        {
            float sum = 0f;
            int[] tabs = { 0, 1, 2, 4 };
            for (int i = 0; i < tabs.Length; i++)
            {
                int have, total;
                EncCount(tabs[i], out have, out total);
                if (total > 0) sum += (float)have / total;
            }
            return Mathf.RoundToInt(sum / tabs.Length * 100f);
        }

        // ------------------------------------------------------------------ sauvegarde

        void EncSave(SaveData s)
        {
            foreach (var kv in encMobs) { s.encMobIds.Add(kv.Key); s.encMobKills.Add(kv.Value); }
            foreach (var kv in encItems) { s.encItemIds.Add(kv.Key); s.encItemMask.Add(kv.Value); }
            s.encAspSeen.AddRange(encAspSeen);
            s.encNpcs.AddRange(encNpcs);
            s.encNew.AddRange(encNew);
        }

        void EncLoad(SaveData s)
        {
            encMobs.Clear();
            encItems.Clear();
            encAspSeen.Clear();
            encNpcs.Clear();
            encNew.Clear();
            if (s.encMobIds != null)
                for (int i = 0; i < s.encMobIds.Count; i++)
                    if (Database.EncMobOf(s.encMobIds[i]) != null)
                        encMobs[s.encMobIds[i]] = s.encMobKills != null && i < s.encMobKills.Count ? Mathf.Max(0, s.encMobKills[i]) : 0;
            if (s.encItemIds != null)
                for (int i = 0; i < s.encItemIds.Count; i++)
                    if (Database.Item(s.encItemIds[i]) != null)
                        encItems[s.encItemIds[i]] = s.encItemMask != null && i < s.encItemMask.Count ? s.encItemMask[i] & 15 : 0;
            if (s.encAspSeen != null)
                for (int i = 0; i < s.encAspSeen.Count; i++)
                    if (Database.Aspect(s.encAspSeen[i]) != null) encAspSeen.Add(s.encAspSeen[i]);
            if (s.encNpcs != null)
                for (int i = 0; i < s.encNpcs.Count; i++)
                    if (Database.Npcs.ContainsKey(s.encNpcs[i])) encNpcs.Add(s.encNpcs[i]);
            if (s.encNew != null)
                for (int i = 0; i < s.encNew.Count; i++) encNew.Add(s.encNew[i]);
            // Ce que le groupe possède est toujours connu (objets relus du sac, du coffre, de l'équipement).
            EncOwned();
            encStamp++;
        }

        /// Tout ce que le groupe possède est « obtenu » (sans point doré pendant un chargement).
        void EncOwned()
        {
            foreach (var kv in inv) EncItem(kv.Key);
            foreach (var kv in stash) EncItem(kv.Key);
            for (int i = 0; i < party.Count; i++)
            {
                var gear = party[i].gear;
                for (int k = 0; k < gear.Length; k++)
                    if (!string.IsNullOrEmpty(gear[k])) EncItem(gear[k]);
            }
        }

        /// Conversion d'une partie d'avant la bêta 0.13 : on remplit ce qu'on peut déduire, sans points dorés
        /// (sinon quarante d'un coup). Objets possédés : obtenus. Monstres des zones visitées : vaincus 1 fois
        /// (« étudié » se gagne à partir de maintenant) ; boss vaincus : 1 fois. PNJ des zones visitées : rencontrés.
        void EncConvert()
        {
            EncOwned();
            for (int i = 0; i < Database.EncMobs.Count; i++)
            {
                var e = Database.EncMobs[i];
                bool seen = false;
                for (int z = 0; z < e.zones.Count; z++) if (EncZoneSeen(e.zones[z])) seen = true;
                if (!seen) continue;
                // Un boss pas encore vaincu, une élite nommée : seulement rencontrés.
                int kills = e.def.boss ? (bosses.Contains(e.def.id) ? 1 : 0) : (e.Named ? 0 : 1);
                int had;
                if (!encMobs.TryGetValue(e.key, out had) || had < kills) encMobs[e.key] = kills;
            }
            foreach (var b in bosses)
                if (Database.EncMobOf(b) != null && EncKills(b) < 1) encMobs[b] = 1;
            for (int i = 0; i < Database.EncNpcs.Count; i++)
            {
                string id = Database.EncNpcs[i].id;
                string map = Database.EncNpcMap(id);
                if (map.Length > 0 && EncZoneSeen(map)) encNpcs.Add(id);
            }
            encStamp++;
        }
    }
}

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

    /// Ligne « où l'obtenir » d'un objet : un texte, et la fiche vers laquelle elle mène ("" = aucune).
    public class EncSource
    {
        public string text = "", link = "";
    }

    /// L'encyclopédie (bêta 0.13, refaite en bêta 0.14 : specs/encyclopedie-0.13.md, puis STUDIO.md). Depuis la
    /// 0.14 elle est complète dès le début, comme celle des vieux jeux de rôle en ligne : tout ce qui existe se
    /// consulte, avec où l'obtenir et avec quelle chance. Ici : les textes (une seule table, écrite par le
    /// narrative-designer : specs/encyclopedie-textes-0.13.md), l'index calculé une fois au démarrage (zones de
    /// chaque monstre, sources fixes de chaque objet, aspects de chaque compétence) et le calcul des chances.
    /// Aucune chance ni aucun prix n'est écrit à la main : tout est lu dans les tables du jeu (Loot.cs,
    /// Aspects.cs, Marchands.cs), et le tirage des aspects passe par la même liste que le vrai tirage (AspectPool).
    public static partial class Database
    {
        // --- Réglages
        public const float EncFightRange = 8f;              // fenêtre ouverte avec un ennemi à moins de 8 cases : « Autour de toi »
        public const float EncLongPress = 0.5f;             // appui long sur la barre de boss ou d'élite
        public const int EncHistory = 10;                   // fiches retenues par « Retour »
        public const int EncColumns = 5, EncColumnsNarrow = 3;
        public const float EncNarrow = 860f;                // largeur de fenêtre sous laquelle la fiche passe par-dessus la grille (4:3)
        public const string SfxPage = "ui_page";            // page qu'on tourne (repli : « ui_onglet »)
        // Rang d'un ennemi : il décide du nombre d'objets lâchés et de la table des raretés.
        public const int RankPlain = 0, RankElite = 1, RankNamed = 2, RankBoss = 3;
        public static readonly string[] RankNames = { "Monstre ordinaire", "Élite", "Élite nommée", "Boss" };
        // Nom des attaques annoncées, par forme (ordre de Database.Sk…) : cône, anneau, invocation, ruée, plongée, pluie.
        public static readonly string[] EncSkillNames = { "Coup en cône", "Onde en anneau", "Invocation", "Ruée en ligne", "Plongée", "Pluie de cercles", "Mouchage" };
        // Chapitre 1 : en-tête du filtre de famille du Bestiaire (chapitre1-textes.md § 7.1.3), dans l'ordre de FamilyNames.
        public static readonly string[] FamilyText =
        {
            "Les bêtes de la forêt et du marais. La brume les affole, mais elles ne parlent pas : elles fuient, ou elles mordent.",
            "Ce que la brume fait marcher. Des restes d'habits, un signe de lumière sur la poitrine, et des lueurs que personne ne lit. On dit qu'ils répètent nos mots sans les comprendre, comme un écho.",
            "Nées de la brume elle-même : follets, suie, yeux. Ni voix ni signe. Elles ont faim de lumière."
        };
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

        public static string EncMobKey(string mobId, string eliteName)
        {
            return string.IsNullOrEmpty(eliteName) ? mobId : mobId + ":" + eliteName;
        }

        public static EncMob EncMobOf(string key)
        {
            EncMob e;
            return key != null && encMobByKey.TryGetValue(key, out e) ? e : null;
        }

        /// Sources fixes de l'objet « id » : boutiques et prix, butin propre à un monstre, quêtes, coffres
        /// (liste vide s'il n'en a pas). Les chances qui dépendent du groupe et du niveau d'objet (butin
        /// généré, vitrines, sacs fermés) sont calculées à l'affichage, par les fonctions « Enc… » plus bas.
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

        /// Une chance en clair : « 38 % », « 6,5 % », « 0,58 % », « moins de 0,01 % ».
        public static string EncPct(float chance)
        {
            float p = chance * 100f;
            if (p <= 0f) return "0 %";
            if (p >= 9.95f) return Mathf.Min(100, Mathf.RoundToInt(p)) + " %";
            if (p >= 0.995f) return Tenth(p) + " %";
            if (p < 0.01f) return "moins de 0,01 %";
            int cents = Mathf.Max(1, Mathf.RoundToInt(p * 100f));      // centièmes de point
            return "0," + (cents < 10 ? "0" : "") + cents + " %";
        }

        /// Classe qui possède la compétence « id » (null si aucune ; l'Esquive commune : la première).
        public static ClassDef EncSkillOwner(string skillId)
        {
            for (int c = 0; c < Classes.Count; c++)
                if (Classes[c].Index(skillId) >= 0) return Classes[c];
            return null;
        }

        // ------------------------------------------------------------------ chiffres des fiches (lus dans les tables)

        /// Propriétés possibles pour ce type d'objet (ordre de ItemStatNames), ou null.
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

        /// Nombre d'aspects d'une catégorie (0 si elle ne va pas sur ce type d'objet).
        public static int EncAspectCount(int slot, AspectCat cat)
        {
            int n = 0;
            for (int i = 0; i < Aspects.Count; i++)
                if (Aspects[i].cat == cat && AspectFits(Aspects[i], slot)) n++;
            return n;
        }

        // ------------------------------------------------------------------ chances de butin (bêta 0.14)
        // Tout ce qui suit refait, sans hasard, le chemin du vrai tirage : Game.DropLoot (nombre d'objets),
        // RollRarity (table du rang), RollItem (une base au hasard parmi celles que le groupe peut voir tomber),
        // RollLegend (1 légendaire sur 5 est un objet nommé, sinon un aspect tiré au poids, un type d'objet
        // permis, une base). Deux choses ne sont pas comptées, et les fiches le disent : la garde-chance (le
        // 16e objet d'élite ou de boss sans légendaire est orange) et le légendaire garanti de la 1re victoire.

        /// Rang d'une entrée du bestiaire (« eliteVersion » : la version élite d'un monstre ordinaire).
        public static int EncRank(EncMob e, bool eliteVersion)
        {
            if (e.def.boss) return RankBoss;
            if (e.Named) return RankNamed;
            return eliteVersion ? RankElite : RankPlain;
        }

        /// Table des raretés d'un rang (la même que dans Game.DropLoot).
        public static float[] EncRarityTable(int rank)
        {
            switch (rank)
            {
                case RankBoss: return RarityBoss;
                case RankNamed: return RarityNamedElite;
                case RankElite: return RarityElite;
                default: return RarityNormal;
            }
        }

        /// Niveau des objets que lâche cette entrée du bestiaire : le plus haut de son niveau et de celui de sa
        /// zone, +1 pour une élite, +2 pour un boss (comme dans Game.DropLoot).
        public static int EncMobItemLevel(EncMob e, int rank)
        {
            int zone = 1;
            MapDef zm;
            if (e.zones.Count > 0 && Maps.TryGetValue(e.zones[0], out zm)) zone = zm.level;
            int bonus = rank == RankBoss ? BossLvBonus : (rank == RankPlain ? 0 : EliteLvBonus);
            return Mathf.Clamp(Mathf.Max(e.def.level, zone) + bonus, 1, MaxItemLv);
        }

        /// Chance, par victoire, qu'au moins un des objets lâchés soit celui qu'on cherche, quand chaque objet
        /// a la chance « p » de l'être. Ordinaire : 7 % de lâcher 1 objet. Élite : 1 objet, un 2e à 35 %. Boss : 3.
        public static float EncPerKill(int rank, float p)
        {
            p = Mathf.Clamp01(p);
            switch (rank)
            {
                case RankBoss: return 1f - Mathf.Pow(1f - p, BossItems);
                case RankPlain: return DropItemChance * p;
                default: return 1f - (1f - p) * (1f - EliteSecondItem * p);
            }
        }

        /// Nombre de bases que le groupe peut voir tomber au niveau d'objet « ilvl » (« slot » : type imposé,
        /// -1 = tous), et « mine » : vrai si « b » en fait partie. Même filtre que RollItem.
        static int EncBaseCount(ItemDef b, int ilvl, List<Actor> party, int slot, out bool mine)
        {
            int n = 0;
            mine = false;
            for (int i = 0; i < genBases.Count; i++)
            {
                var gb = genBases[i];
                if (gb.baseLv > ilvl || (slot >= 0 && EquipSlot(gb.kind) != slot) || !ClassOk(gb, party)) continue;
                n++;
                if (ReferenceEquals(gb, b)) mine = true;
            }
            return n;
        }

        /// Part des objets communs, magiques ou rares de niveau « ilvl » qui sortent sur la base « b » : une
        /// base au hasard parmi celles du groupe (0 si elle ne peut pas tomber).
        public static float EncBaseShare(ItemDef b, int ilvl, List<Actor> party, int slot)
        {
            bool mine;
            int n = EncBaseCount(b, ilvl, party, slot, out mine);
            return mine && n > 0 ? 1f / n : 0f;
        }

        /// Nombre de légendaires nommés qui sortent des tirages pour ce type d'objet (-1 = tous).
        public static int EncNamedCount(int slot)
        {
            int n = 0;
            for (int i = 0; i < uniques.Count; i++)
                if (slot < 0 || EquipSlot(uniques[i].kind) == slot) n++;
            return n;
        }

        /// Légendaires nommés qui sortent des tirages (les objets propres à un boss ou à un coffre n'y sont pas).
        public static List<ItemDef> EncNamedPool { get { return uniques; } }

        /// Part des légendaires tirés qui sont un objet nommé (0 s'il n'y en a aucun pour ce type d'objet).
        public static float EncNamedPart(int slot)
        {
            return EncNamedCount(slot) > 0 ? NamedLegendChance : 0f;
        }

        /// Part des légendaires tirés qui sont le légendaire nommé « d » (0 s'il ne sort pas des tirages).
        public static float EncNamedShare(ItemDef d, int slot)
        {
            if (d == null || !uniques.Contains(d) || (slot >= 0 && EquipSlot(d.kind) != slot)) return 0f;
            return NamedLegendChance / EncNamedCount(slot);
        }

        /// Part des légendaires générés qui portent l'aspect « a », pour ce groupe (0 si sa classe est absente
        /// du groupe ou si aucune base ne peut le porter). Même liste et mêmes poids que le vrai tirage.
        public static float EncAspectShare(AspectDef a, List<Actor> party, int slot, int ilvl)
        {
            float total = AspectPool(party, slot, null, Mathf.Clamp(ilvl, 1, MaxItemLv), null);
            if (a == null || total <= 0f || !tmpAspects.Contains(a)) return 0f;
            return (a.cls.Length > 0 ? ClassAspectWeight : GenericAspectWeight) / total;
        }

        /// Chance que le légendaire garanti d'une 1re victoire sur un boss porte l'aspect « a », quand il vise
        /// le héros « hero » : 3 fois sur 4 un aspect de sa classe, sinon un commun ; et 1 fois sur 4, à la
        /// place, le légendaire propre au boss.
        public static float EncGuaranteeShare(AspectDef a, Actor hero, List<Actor> party, int ilvl)
        {
            if (a == null || hero == null || hero.cls == null) return 0f;
            bool own = a.cls == hero.cls.id;
            if (!own && a.cls.Length > 0) return 0f;
            float total = AspectPool(party, -1, own ? hero.cls.id : "", Mathf.Clamp(ilvl, 1, MaxItemLv), hero);
            if (total <= 0f || !tmpAspects.Contains(a)) return 0f;
            float part = own ? GuaranteeClassAspect : 1f - GuaranteeClassAspect;
            return (1f - SignatureInGuarantee) * part * (own ? ClassAspectWeight : GenericAspectWeight) / total;
        }

        /// Part des légendaires générés qui sortent sur la base « b » : pour chaque aspect possible (au poids),
        /// un type d'objet permis au hasard, puis une base au hasard de ce type. Même chemin que RollLegend.
        public static float EncLegendBaseShare(ItemDef b, List<Actor> party, int slot, int ilvl)
        {
            ilvl = Mathf.Clamp(ilvl, 1, MaxItemLv);
            float total = AspectPool(party, slot, null, ilvl, null);
            if (b == null || total <= 0f) return 0f;
            int type = EquipSlot(b.kind);
            float sum = 0f;
            for (int i = 0; i < tmpAspects.Count; i++)
            {
                var a = tmpAspects[i];
                var slots = AspectSlots[(int)a.cat];
                int okSlots = 0, basesHere = 0;
                for (int k = 0; k < slots.Length; k++)
                {
                    if (slot >= 0 && slots[k] != slot) continue;
                    int n = LegendBases(a, slots[k], ilvl, party, null);
                    if (n <= 0) continue;
                    okSlots++;
                    if (slots[k] == type && tmpBases.Contains(b)) basesHere = n;
                }
                if (basesHere <= 0 || okSlots <= 0) continue;
                sum += (a.cls.Length > 0 ? ClassAspectWeight : GenericAspectWeight) / total / okSlots / basesHere;
            }
            return sum;
        }

        /// Chance qu'UN objet lâché par un ennemi de ce rang soit la base « b » dans la rareté « rarity »
        /// (0 commun à 3 légendaire ; -1 = toutes raretés confondues), au niveau d'objet « ilvl ».
        public static float EncBaseChance(ItemDef b, float[] table, int rarity, int ilvl, List<Actor> party, int slot)
        {
            if (b == null || table == null) return 0f;
            float plain = EncBaseShare(b, ilvl, party, slot);
            float legend = (1f - EncNamedPart(slot)) * EncLegendBaseShare(b, party, slot, ilvl);
            float sum = 0f;
            for (int r = 0; r < table.Length && r <= RarLegend; r++)
            {
                if (rarity >= 0 && r != rarity) continue;
                sum += table[r] * (r >= RarLegend ? legend : plain);
            }
            return sum;
        }

        /// Chance que la vitrine du marchand « n » montre au moins un objet de la base « b » dans la rareté
        /// « rarity » (-1 = magique ou rare) à une arrivée sur sa carte. « lv » : le plus haut du niveau de la
        /// zone et de celui du héros contrôlé (la vitrine est tirée à ce niveau, plus 0 ou 1). Même chemin que
        /// Game.RollStocks ; 0 s'il ne vend pas ce type d'objet.
        public static float EncStockChance(NpcDef n, ItemDef b, int lv, List<Actor> party, int rarity)
        {
            if (n == null || b == null || n.magicCount <= 0) return 0f;
            float rar = rarity < 0 ? 1f : (rarity < RarityShop.Length ? RarityShop[rarity] : 0f);
            if (rar <= 0f) return 0f;
            int type = EquipSlot(b.kind), slot = -1;
            float typePart = 1f;
            if (n.magicSlots != null && n.magicSlots.Length > 0)
            {
                // Un type au hasard parmi ceux du marchand, puis une base de ce type.
                int hits = 0;
                for (int i = 0; i < n.magicSlots.Length; i++) if (n.magicSlots[i] == type) hits++;
                if (hits == 0) return 0f;
                typePart = (float)hits / n.magicSlots.Length;
                slot = type;
            }
            float share = 0f;
            for (int s = 0; s <= ShopLvSpread; s++) share += EncBaseShare(b, Mathf.Clamp(lv + s, 1, MaxItemLv), party, slot);
            share /= ShopLvSpread + 1;
            return 1f - Mathf.Pow(1f - Mathf.Clamp01(rar * typePart * share), n.magicCount);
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

        /// Textes de l'encyclopédie, recopiés de specs/encyclopedie-textes-0.13.md. Monstre : description,
        /// indice et qui le dit, ligne d'histoire et astuces (une astuce par attaque annoncée dans l'ordre de
        /// « skills », le coup de base en dernier). Bêta 0.14 : tout est affiché dès le début.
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
            MobText("lanternier", "Un ancien allumeur, trempé, sa perche à la main. Sa lanterne brûle violet ; un signe luit sur sa poitrine.",
                "« Vise celui qui porte la lanterne. Les petites flammes s'éteignent avec lui. »", "Oriane",
                "Ils allumaient les trente-deux balises du marais. Ils font encore leur tournée chaque nuit, sans voir que leur flamme a changé de couleur.",
                "Appel des follets : « Cercle violet à ses pieds : des follets arrivent. Abats-le, ils s'éteignent tous. »",
                "Lueur froide : « La lueur avance lentement : un pas de côté suffit. »");
            MobText("sonneur", "Un géant noyé qui traîne une cloche fêlée au bout d'une chaîne. Un signe de lumière bat sur son torse.",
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

            // Élites nommées (leurs astuces sont celles du monstre de base).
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
            BuildEncTextsChapter1();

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
        /// Chapitre 1 (chapitre1-textes.md § 7) : 4 monstres, 2 boss, 2 élites, 3 lieux, Ancel. Les textes ne disent
        /// jamais que le Veilleur sans visage est Ancel, ni que le Passeur est Joris : c'est la version de Brumeval.
        static void BuildEncTextsChapter1()
        {
            MobText("eteignoir", "Une boule de suie aux ailes de phalène, une mèche tordue sur la tête. Il cherche les flammes pour les moucher.",
                "« Ils volent droit sur les lanternes. Mets-toi entre eux et la lumière. »", "Orso",
                "Les anciens disaient qu'ils naissent des mèches soufflées avec la bouche. On éteignait les lanternes avec deux doigts mouillés.",
                "Morsure (coup de base) : « Il recule d'un coup d'aile avant de mordre : un pas de côté, il mord le vide. »");
            MobText("armure_veille", "L'armure d'un ancien Veilleur, debout. De la brume sort du heaume, et un signe luit derrière la visière.",
                "« Mon père les forgeait. De face, elles encaissent tout. Prends-les de côté. »", "Bram",
                "Chaque Veilleur était couché dans la sienne, à la Galerie. Le poinçon sous l'épaule dit qui l'a forgée.",
                "Coup d'écu : « Il ramène l'écu contre lui, cône rouge devant : passe dans son dos. »",
                "Coup de base : « Son coup s'annonce longtemps : les héros fragiles ont le temps de reculer. »");
            MobText("cirier", "Une silhouette couverte de cire, un cierge bleu à la main. Sous les coulures, un signe de lumière.",
                "« La cire froide colle aux bottes. Ne reste pas dans les flaques. »", "Mahaut",
                "Ceux qui gardaient les cierges de la Galerie ne sont jamais partis. La cire a coulé sur eux, hiver après hiver.",
                "Jet de cire (coup de base) : « Sors du cercle avant qu'il soit plein ; la flaque ralentit 3 s. »",
                "En plus (saut en arrière) : « Il recule d'un bond quand on l'approche, puis doit attendre : frappe juste après. »");
            MobText("oeil_brume", "Un œil qui flotte dans un anneau de brume et de vieilles chaînes. Il ne bouge pas. Il regarde.",
                "« Une pierre qui regarde, j'en ai vu une, une fois. Ne te mets jamais dans l'axe. »", "Aubin",
                "Le sceau de la porte était gravé d'un œil. Ceux-là s'en sont détachés, et gardent les passages comme ils gardaient la porte.",
                "Rayon (coup de base) : « Une ligne rouge part de lui pendant presque une seconde : sors-en par le côté, puis frappe-le. »");
            MobText("passeur", "Un passeur trempé, debout sur une barque qui n'existe plus. Un signe de lumière bat sous sa cape.",
                "« Il a toujours fini ses traversées. Ne reste pas sur son chemin. »", "Gaël",
                "Il faisait traverser le marais aux Veilleurs, de nuit, sans rien demander. Un hiver, il est reparti seul chercher quelqu'un.",
                "La barque : « Il se ramasse, un long rectangle rougit : sors-en par le côté, il traverse toute la place. »",
                "Pluie de lanternes (phase 2) : « Six cercles tombent : sors de celui qui est sous toi. »",
                "Gaffe (coup de base) : « La gaffe balaie un cône devant lui et repousse : recule ou passe derrière. »",
                "En plus (renforts) : « Quand ses lanternes s'ouvrent, des Éteignoirs en sortent : protège ton soigneur. »");
            MobText("ancel", "Une silhouette en cape de Veilleur, une lanterne au bout d'une chaîne. Sous la capuche, rien que de la brume.",
                "« Ce qui vit dans la brume n'aime pas la lumière. Garde les feux allumés. »", "Maëlle",
                "La brume le tient comme on tient une marionnette. Mais ses coups hésitent, parfois, comme s'il retenait son bras.",
                "Mouchage : « Il se tourne vers le brasier le plus proche de lui et le souffle : rallume-le, chaque brasier allumé l'affaiblit. »",
                "Jaillissement (phase 2) : « Il se fond dans la brume ; le cercle te suit puis se fige : bouge à ce moment-là. »",
                "Pluie de cire froide (phase 2) : « Six cercles : sors de celui qui est sous toi. »",
                "Appel des gardiens (phase 2) : « Une armure se relève : qu'un héros l'occupe pendant que les autres frappent. »",
                "Course d'ombre : « Une ligne de 7 cases rougit : sors-en par le côté. »",
                "Fléau-lanterne (coup de base) : « Sa lanterne balaie un large cône devant lui : reste sur son flanc. »",
                "En plus : « Dans le noir complet, il frappe plus vite. Sous un quart de ses PV, il hésite parfois 2 s : tout donner. »",
                "En plus : « Seul avec un Templier et un Prêtre ? Engage une troisième lame à l'auberge. »");

            EliteText("armure_veille:Le Porte-Bannière", "Plus haute que les autres, elle tient encore la bannière à la lanterne. Elle garde la dernière statue.",
                "« Celui qui porte la bannière ne recule pour rien au monde. Ne compte pas le repousser. »", "Bram",
                "La bannière est celle de la première Veille. Il garde la statue dont le nom est le plus récent.");
            EliteText("oeil_brume:L'Œil-Sentinelle", "Plus grand, plus vieux que les autres yeux. Il regarde dans trois directions à la fois.",
                "« Trois rayons en éventail. Le plus sûr, c'est d'être collé à lui. »", "",
                "C'était la pupille du sceau. Même quand tu es devant lui, il regarde vers la porte.");

            MapText("brumeval_nuit", "Volets clos, lanternes soufflées. Seul le phare brûle, d'une lumière bleue qui attire la brume.");
            MapText("galerie", "L'ossuaire des anciens Veilleurs, derrière la porte du sceau. Des statues, des lanternes mortes, et une stèle gravée deux fois.");
            MapText("oeil", "Une salle ronde, quatre brasiers, un œil immense gravé au mur du fond. Au-delà, une brume qui vient du nord.");

            NpcText("ancel", "Veilleur disparu", "Le Veilleur descendu dans la crypte il y a vingt ans. Sa lanterne est revenue sans lui.");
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
            foreach (var kv in Items)
                if (!kv.Value.generated) EncItems.Add(kv.Value);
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
            string where = (pd.name.Length > 0 ? pd.name : "Coffre") + ", " + map.name + " : à coup sûr, une seule fois";
            Src(pd.item, where, "z:" + map.id);
            Src(pd.item2, where, "z:" + map.id);
        }

        /// Sources fixes de chaque objet, lues dans les données : boutiques et prix, butin propre à un monstre,
        /// récompenses et butins de quête, coffres, objets clés des boss. Un objet ajouté plus tard aura ses
        /// sources tout seul. (Butin généré, légendaires, vitrines et sacs fermés : calculés à l'affichage.)
        static void BuildEncSources()
        {
            foreach (var kv in Npcs)
            {
                var n = kv.Value;
                if (n.shop == null) continue;
                for (int i = 0; i < n.shop.Length; i++)
                {
                    var d = Item(n.shop[i]);
                    if (d != null) Src(d.id, "En vente chez " + n.name + " : " + d.price + " or", "n:" + n.id);
                }
            }
            for (int i = 0; i < Loot.Length; i++)
            {
                var l = Loot[i];
                MonsterDef m;
                if (l.mob.Length == 0) Src(l.item, "Tout monstre ordinaire ou d'élite : " + EncPct(l.chance) + " par victoire", "");
                else if (Monsters.TryGetValue(l.mob, out m)) Src(l.item, m.name + " : " + EncPct(l.chance) + " par victoire", "m:" + m.id);
            }
            Src("potion_soin", "Élites : " + EncPct(ElitePotion) + " en plus, par victoire", "");
            for (int i = 0; i < Quests.Count; i++)
            {
                var q = Quests[i];
                NpcDef giver, turn;
                Npcs.TryGetValue(q.giver ?? "", out giver);
                Npcs.TryGetValue(q.turnIn ?? "", out turn);
                if (!string.IsNullOrEmpty(q.rewardItem))
                    Src(q.rewardItem, "Récompense de la quête « " + q.title + " »" + (turn != null ? " (" + turn.name + ")" : "") + (q.rewardCount > 1 ? " : x " + q.rewardCount : ""), turn != null ? "n:" + turn.id : "");
                if (q.giveItem.Length > 0)
                    Src(q.giveItem, "Confié pour la quête « " + q.title + " »" + (giver != null ? " (" + giver.name + ")" : ""), giver != null ? "n:" + giver.id : "");
                MonsterDef dm;
                if (q.type == QuestType.Collect && Monsters.TryGetValue(q.dropMob ?? "", out dm))
                    Src(q.target, dm.name + " : " + EncPct(q.dropChance) + " par victoire, pendant la quête « " + q.title + " »", "m:" + dm.id);
            }
            foreach (var kv in Maps)
            {
                foreach (var p in kv.Value.props) SrcProp(kv.Value, p.Value);
                foreach (var p in kv.Value.propCells) SrcProp(kv.Value, p.Value);
            }
            foreach (var kv in Monsters)
                if (kv.Value.keyItem.Length > 0) Src(kv.Value.keyItem, kv.Value.name + " : à coup sûr, à la 1re victoire", "m:" + kv.Key);
        }
    }

    /// Partie « encyclopédie » du chef d'orchestre. Depuis la bêta 0.14 l'encyclopédie montre tout dès le
    /// début : il ne reste ici que deux compteurs donnés à titre d'information sur les fiches (« Vaincus : 12 »,
    /// « Déjà obtenu »), leur sauvegarde, et la lecture des parties plus anciennes.
    public partial class Game
    {
        readonly Dictionary<string, int> encMobs = new Dictionary<string, int>();     // clé du bestiaire -> victoires
        readonly Dictionary<string, int> encItems = new Dictionary<string, int>();    // base ou objet fixe -> raretés obtenues (bits)
        /// Change quand un compteur change : l'interface refait alors la fiche ouverte.
        public int encStamp;

        /// Nouvelle partie : compteurs à zéro, sauf ce que le groupe a déjà en poche.
        void EncReset()
        {
            encMobs.Clear();
            encItems.Clear();
            foreach (var kv in inv) EncItem(kv.Key);
            encStamp++;
        }

        void EncKillKey(string key)
        {
            if (Database.EncMobOf(key) == null) return;
            int n;
            encMobs.TryGetValue(key, out n);
            encMobs[key] = n + 1;
            encStamp++;
        }

        /// Un monstre vient d'être vaincu (là où le compteur de victoires augmente).
        public void EncKill(Actor m)
        {
            if (m == null || m.mob == null) return;
            EncKillKey(m.mob.id);
            if (m.EliteName.Length > 0) EncKillKey(Database.EncMobKey(m.mob.id, m.EliteName));
        }

        /// Victoires sur l'entrée « key » du bestiaire (0 = jamais vaincu).
        public int EncKills(string key)
        {
            int n;
            return key != null && encMobs.TryGetValue(key, out n) ? Mathf.Max(0, n) : 0;
        }

        /// Un objet est entré dans le sac, le coffre ou l'équipement : sa base (ou l'objet fixe) est notée
        /// « déjà obtenue » dans cette rareté.
        public void EncItem(string id)
        {
            var d = Database.Item(id);
            if (d == null) return;
            string key = d.generated ? d.baseId : d.id;
            if (string.IsNullOrEmpty(key)) return;
            int bit = 1 << Database.Rar(d), mask;
            encItems.TryGetValue(key, out mask);
            if ((mask & bit) != 0) return;
            encItems[key] = mask | bit;
            encStamp++;
        }

        /// Raretés déjà obtenues de la base (ou de l'objet fixe) « key » : 1 commun, 2 magique, 4 rare, 8 légendaire.
        public int EncItemMask(string key)
        {
            int mask;
            return key != null && encItems.TryGetValue(key, out mask) ? mask : 0;
        }

        // ------------------------------------------------------------------ sauvegarde

        void EncSave(SaveData s)
        {
            foreach (var kv in encMobs) { s.encMobIds.Add(kv.Key); s.encMobKills.Add(kv.Value); }
            foreach (var kv in encItems) { s.encItemIds.Add(kv.Key); s.encItemMask.Add(kv.Value); }
        }

        /// Relit les deux compteurs. Une sauvegarde de la bêta 0.13 notait aussi les monstres seulement
        /// rencontrés (0 victoire), les aspects vus, les PNJ rencontrés et les points dorés : tout cela est
        /// simplement ignoré, l'encyclopédie montre tout.
        void EncLoad(SaveData s)
        {
            encMobs.Clear();
            encItems.Clear();
            if (s.encMobIds != null)
                for (int i = 0; i < s.encMobIds.Count; i++)
                {
                    int kills = s.encMobKills != null && i < s.encMobKills.Count ? s.encMobKills[i] : 0;
                    if (kills > 0 && Database.EncMobOf(s.encMobIds[i]) != null) encMobs[s.encMobIds[i]] = kills;
                }
            if (s.encItemIds != null)
                for (int i = 0; i < s.encItemIds.Count; i++)
                    if (Database.Item(s.encItemIds[i]) != null)
                        encItems[s.encItemIds[i]] = s.encItemMask != null && i < s.encItemMask.Count ? s.encItemMask[i] & 15 : 0;
            // Ce que le groupe possède est toujours « déjà obtenu » (objets relus du sac, du coffre, de l'équipement).
            EncOwned();
            encStamp++;
        }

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

        /// Partie d'avant la bêta 0.13 (aucun compteur écrit) : les boss déjà vaincus comptent une victoire.
        void EncConvert()
        {
            EncOwned();
            foreach (var b in bosses)
                if (Database.EncMobOf(b) != null && EncKills(b) < 1) encMobs[b] = 1;
            encStamp++;
        }
    }
}

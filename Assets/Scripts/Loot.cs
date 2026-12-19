using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Objet généré, tel qu'il est écrit dans la sauvegarde : sa base, son niveau, sa rareté et ses propriétés.
    /// L'objet est refabriqué à partir de ces données au chargement (voir Database.RestoreItem).
    [System.Serializable]
    public class GenItemSave
    {
        public string uid = "";         // identifiant de l'exemplaire (« g12 ») : c'est lui que retiennent le sac, le coffre et l'équipement
        public string baseId = "";      // objet de base (Database.Items)
        public string name = "";        // nom tiré à la création
        public int ilvl, rarity;
        public int[] pk;                // propriétés : numéro (ordre de Database.ItemStatNames)…
        public float[] pv;              // …et valeur
        public string skill = "";       // compétence visée par la propriété « dégâts d'une compétence »
        // Ajoutés en bêta 0.11 (absents avant : 0 et faux, soit un objet ni amélioré, ni caché, ni ré-enchanté).
        public int plus;                // amélioration de Bram (0 à 5)
        public bool unid;               // pas encore identifié
        public int ench;                // numéro de la propriété ré-enchantée + 1 (0 = aucune)
        public int enchN;               // nombre de ré-enchantements déjà payés
        // Ajoutés en bêta 0.13 (absents avant : "" et 0, soit un objet sans aspect).
        public string asp = "";         // id de l'aspect d'un légendaire ("" = aucun)
        public int aspQ;                // qualité de l'aspect, 0 à 100
    }

    /// Bêta 0.9 « Le butin » : réglages du butin, des objets générés, des élites, du relèvement et du coffre.
    /// Tous les chiffres sont ici ; ils sont repris dans specs/butin-0.9.md.
    public static partial class Database
    {
        // --- Raretés
        public const int RarCommon = 0, RarMagic = 1, RarRare = 2, RarUnique = 3;      // bêta 0.13 : RarLegend (Aspects.cs) = RarUnique

        // --- Sac et coffre
        public const int BagSize = 32;                      // sortes d'objets dans le sac (8 x 4 cases)
        public const int StashSize = 40;                    // cases du coffre de l'auberge (8 x 5)
        public const string InnRole = "inn";                // le coffre se pose à côté du PNJ qui tient ce rôle
        public const float ChestRange = 1.5f;               // on ouvre le coffre à moins de 1,5 case
        // Cases essayées autour de l'aubergiste, de la préférée à la dernière (décalages en cases, y vers le haut).
        public static readonly Vector2[] ChestSpots =
        {
            new Vector2(1f, 0f), new Vector2(-1f, 0f), new Vector2(1f, -1f), new Vector2(-1f, -1f),
            new Vector2(2f, -1f), new Vector2(-2f, -1f), new Vector2(0f, -2f)
        };

        // --- Butin lâché par les monstres
        public const float DropGoldChance = 0.6f;           // un monstre ordinaire lâche de l'or 6 fois sur 10…
        public const float DropGoldMult = 1.65f;            // …mais 1,65 fois plus : l'or gagné par zone ne change pas
        public const float DropItemChance = 0.07f;          // équipement sur un monstre ordinaire
        public const int EliteGoldMult = 3, EliteXpMult = 3;
        public const float EliteSecondItem = 0.35f;         // une élite lâche 1 équipement, et un 2e 35 fois sur 100
        public const float ElitePotion = 0.3f;
        public const int BossItems = 3;                     // équipements lâchés par un boss
        public const int EliteGoldPiles = 2, BossGoldPiles = 4;
        // Chances de chaque rareté : commun, magique, rare, légendaire (bêta 0.13, specs/legendaires-0.13.md § 1.3).
        // Les élites nommées ont leur table dans Aspects.cs (RarityNamedElite).
        public static readonly float[] RarityNormal = { 0.58f, 0.32f, 0.09f, 0.01f };
        public static readonly float[] RarityElite = { 0f, 0.55f, 0.39f, 0.06f };
        public static readonly float[] RarityBoss = { 0f, 0.30f, 0.55f, 0.15f };
        public const int EliteLvBonus = 1, BossLvBonus = 2, MaxItemLv = 30;
        public const float GoldPickRange = 2f;              // l'or est ramassé par tout héros debout à moins de 2 cases
        // Bêta 0.14 : un objet ne se ramasse plus en marchant dessus. Hors combat, quand le héros contrôlé est à
        // moins de ItemPickRange d'un objet posé, le gros bouton devient « Ramasser ». « Hors combat » : aucun
        // ennemi debout à moins de PickFoeRange cases du héros contrôlé, et pas de combat de boss (Game.BossFight).
        public const float ItemPickRange = 1.2f;            // sur l'objet ou tout près
        public const float PickFoeRange = 4f;               // un ennemi à moins de 4 cases : le bouton reste « Attaque »
        public const float ItemRearm = 1.6f;                // sac plein : il faut s'écarter de 1,6 case avant de réessayer
        public const string SfxLootRare = "butin_rare", SfxGold = "or";     // bruitages attendus (replis : « quete », « ui »)
        public const float LootToast = 3.5f;

        // --- Objets générés
        public const float BaseScalePerLv = 0.12f;          // bonus de base : +12 % par niveau d'objet au-dessus du niveau de la base
        public const float PropRollMin = 0.7f, PropRollMax = 1.3f;
        public const float PricePerProp = 0.25f;            // +25 % de prix par propriété
        public const int DefaultBasePrice = 60;
        public const float PreferPartySkill = 0.7f;         // « dégâts d'une compétence » : 7 fois sur 10 une compétence du groupe
        public const float CdrCap = 0.4f;                   // réduction de recharge totale, au plus 40 %
        // Valeur d'une propriété = (base + parNiveau x niveau d'objet) x tirage entre 0,7 et 1,3, sans dépasser le
        // plafond (0 = pas de plafond). Ordre de ItemStatNames : attaque, défense, PV, PM, critique, déplacement,
        // vitesse d'attaque, PV par coup, PM par coup, dégâts d'une compétence, réduction de recharge.
        static readonly float[] PropBase = { 1f, 1f, 6f, 4f, 0.02f, 0.03f, 0.03f, 1f, 1f, 0.08f, 0.03f };
        static readonly float[] PropPerLv = { 0.8f, 0.6f, 4f, 2.5f, 0.004f, 0.004f, 0.005f, 0.3f, 0.15f, 0.015f, 0.004f };
        static readonly float[] PropCap = { 0f, 0f, 0f, 0f, 0.10f, 0.12f, 0.15f, 0f, 0f, 0.30f, 0.10f };
        // Propriétés possibles par type d'objet (ordre de Database.Eq… : tête, torse, mains, arme, amulette,
        // pieds, anneau). Bêta 0.14 : l'amulette garde la liste de l'ancien bijou ; l'anneau est tourné vers
        // l'attaque et la ressource (attaque, PV, critique, vitesse d'attaque, PV et PM par coup, recharge).
        static readonly int[][] PropPools =
        {
            new[] { 1, 2, 3, 4, 9, 10 },
            new[] { 1, 2, 3, 10 },
            new[] { 0, 1, 4, 6, 7 },
            new[] { 0, 4, 6, 7, 8, 9 },
            new[] { 0, 2, 3, 4, 5, 8, 9, 10 },
            new[] { 1, 2, 3, 5 },
            new[] { 0, 2, 4, 6, 7, 8, 10 }
        };
        // Noms : un adjectif (accordé avec la base) donné par la 1re propriété, un complément donné par la 2e.
        // Deux variantes par propriété, dans l'ordre de ItemStatNames.
        static readonly string[] AdjMasc =
        {
            "mordant", "féroce", "trempé", "robuste", "vivace", "vigoureux", "brumeux", "songeur", "perçant", "affûté",
            "leste", "vagabond", "vif", "fébrile", "avide", "tenace", "rêveur", "limpide", "savant", "érudit", "prompt", "alerte"
        };
        static readonly string[] AdjFem =
        {
            "mordante", "féroce", "trempée", "robuste", "vivace", "vigoureuse", "brumeuse", "songeuse", "perçante", "affûtée",
            "leste", "vagabonde", "vive", "fébrile", "avide", "tenace", "rêveuse", "limpide", "savante", "érudite", "prompte", "alerte"
        };
        static readonly string[] NameTails =
        {
            "de l'Assaut", "du Loup", "du Rempart", "de la Vieille Garde", "du Vieux Saule", "du Cerf", "des Lanternes", "de la Brume",
            "du Guetteur", "du Regard vif", "du Sentier", "du Colporteur", "de la Bourrasque", "du Pivert", "de la Sangsue", "du Marais",
            "de la Veille", "du Phare", "de l'Érudit", "du Grimoire", "de l'Aube", "du Sablier"
        };
        const int NameVariants = 2;

        // --- Monstres d'élite : environ une meute sur trois a un chef
        public const float EliteChance = 0.34f;
        public const int EliteMinLevel = 2;                 // pas d'élite tant que le héros contrôlé est de niveau 1
        public const float EliteScale = 1.3f, EliteHp = 3f, EliteAtk = 1.5f;
        public const int TraitNone = 0, TraitFast = 1, TraitEnrage = 2, TraitShield = 3, TraitVampire = 4, EliteTraitCount = 4;
        // Traits réservés aux élites placées par le level-designer (jamais tirés au hasard) : « Enraciné » (ni
        // recul ni étourdissement, carapace de vase), « Ancien » (appelle plus de follets). TraitMax = le dernier.
        public const int TraitRooted = 5, TraitElder = 6, TraitMax = 6;
        public const float EliteFastMove = 1.35f, EliteFastInterval = 0.75f;    // Rapide : court et frappe plus vite
        public const float EliteEnrageAt = 0.5f, EliteEnrageInterval = 0.6f;    // Enragé : sous 50 % de PV, coups 40 % plus rapprochés
        public const float EliteShieldGuard = 0.6f;         // Bouclier : -60 % de dégâts tant qu'un compagnon de meute vit
        public const float EliteVampShare = 0.5f;           // Vampirique : se soigne de la moitié des dégâts infligés
        public static readonly string[] TraitNames = { "", "Rapide", "Enragé", "Bouclier", "Vampirique", "Enraciné", "Ancien" };
        // Adjectif ajouté au nom du monstre (masculin, féminin).
        public static readonly string[] TraitAdjMasc = { "", "véloce", "enragé", "cuirassé", "assoiffé", "enraciné", "ancien" };
        public static readonly string[] TraitAdjFem = { "", "véloce", "enragée", "cuirassée", "assoiffée", "enracinée", "ancienne" };
        public static readonly Color[] TraitColors =
        {
            Color.white, new Color(0.75f, 1f, 0.45f), new Color(1f, 0.42f, 0.32f), new Color(0.5f, 0.72f, 1f), new Color(0.82f, 0.45f, 0.92f),
            new Color(0.72f, 0.55f, 0.35f), new Color(0.7f, 0.6f, 1f)
        };

        // --- Relever un héros K.O.
        public const float ReviveRange = 1.3f;              // un allié debout à moins de 1,3 case de la pierre tombale…
        public const float ReviveTime = 3f;                 // …pendant 3 s sans prendre de coup
        public const float ReviveHp = 0.3f;                 // relevé avec 30 % de ses PV
        public const float ReviveAlone = 20f;               // hors combat, il se relève seul au bout de 20 s
        public const float ReviveAiLeash = 5.5f;            // un compagnon ne va relever qu'à moins de 5,5 cases du héros contrôlé
        public const string SfxRevive = "relever";          // bruitage attendu (repli : « soin »)

        // --- Sauvegarde
        public const int SaveSlots = 3;
        public const float AutoSaveEvery = 60f;             // sauvegarde automatique hors combat
        public const float FocusSaveGap = 5f;               // mise en arrière-plan : pas plus d'une sauvegarde toutes les 5 s

        // --- Couleurs des raretés dans le monde (lueur au sol, nom) : blanc, bleu, jaune, orange
        public static readonly Color[] RarityGlow =
        {
            new Color(0.95f, 0.95f, 0.95f), new Color(0.4f, 0.62f, 1f), new Color(1f, 0.9f, 0.3f), new Color(1f, 0.55f, 0.15f)
        };

        // Listes préparées au démarrage (voir BuildLootData).
        static readonly List<ItemDef> genBases = new List<ItemDef>();       // bases d'objets générés
        static readonly List<ItemDef> uniques = new List<ItemDef>();        // objets uniques (fixes)
        static readonly List<SkillDef> damageSkills = new List<SkillDef>(); // compétences qui font des dégâts…
        static readonly List<ClassDef> damageOwners = new List<ClassDef>(); // …et la classe de chacune
        static readonly List<ItemDef> tmpBases = new List<ItemDef>();
        static readonly List<int> tmpPool = new List<int>();
        static readonly List<int> tmpSkills = new List<int>();
        static readonly List<string> tmpIds = new List<string>();

        /// Numéro du prochain exemplaire généré (sauvegardé, pour ne jamais donner deux fois le même identifiant).
        public static int GenNext = 1;

        static void BuildLootData()
        {
            foreach (var kv in Items)
            {
                var d = kv.Value;
                if (EquipSlot(d.kind) < 0) continue;
                if (d.baseLv > 0) genBases.Add(d);
                // Les objets d'un seul endroit (coffre secret, boss du Marais) ne sortent pas des tirages.
                if (d.rarity >= RarUnique && !d.fixedDrop) uniques.Add(d);
            }
            foreach (var c in Classes)
            {
                foreach (var s in c.skills)
                {
                    if (s.cat != SkillCat.Competence && s.cat != SkillCat.Ultime && s.cat != SkillCat.Mobilite) continue;
                    bool hurts = s.kind == SkillKind.MeleeSingle || s.kind == SkillKind.MeleeArea || s.kind == SkillKind.Projectile
                                 || s.kind == SkillKind.AreaAtTarget || s.kind == SkillKind.Whirl || s.kind == SkillKind.Leap
                                 || s.kind == SkillKind.Trap || s.kind == SkillKind.MultiStrike || s.kind == SkillKind.LineShot
                                 || s.kind == SkillKind.Meteor || s.kind == SkillKind.Dash;
                    if (!hurts || damageSkills.Contains(s)) continue;
                    damageSkills.Add(s);
                    damageOwners.Add(c);
                }
            }
        }

        /// Rareté d'un objet, ramenée entre commun et unique (pour lire les tableaux de couleurs et de noms).
        public static int Rar(ItemDef d) { return d == null ? 0 : Mathf.Clamp(d.rarity, RarCommon, RarUnique); }

        /// Tire une rareté dans un tableau de chances (commun, magique, rare, unique).
        public static int RollRarity(float[] table)
        {
            float r = Random.value, acc = 0f;
            for (int i = 0; i < table.Length; i++)
            {
                acc += table[i];
                if (r < acc) return i;
            }
            return table.Length - 1;
        }

        /// Ajoute « v » au bonus numéro « k » d'un objet (ordre de ItemStatNames).
        static void AddStat(ItemDef d, int k, float v)
        {
            switch (k)
            {
                case 0: d.atk += v; break;
                case 1: d.def += v; break;
                case 2: d.hp += v; break;
                case 3: d.mp += v; break;
                case 4: d.crit += v; break;
                case 5: d.move += v; break;
                case 6: d.aspd += v; break;
                case 7: d.lifeHit += v; break;
                case 8: d.manaHit += v; break;
                case 9: d.skillDmg += v; break;
                case 10: d.cdr += v; break;
            }
        }

        static string Plural(string word)
        {
            if (word.Length == 0) return word;
            char last = word[word.Length - 1];
            return last == 's' || last == 'x' ? word : word + "s";
        }

        /// Nom d'un objet généré : « Capuche brumeuse », « Gants perçants du Guetteur ». Commun : le nom de la base.
        static string GenName(ItemDef b, int rarity, int[] kinds)
        {
            if (rarity <= RarCommon || kinds == null || kinds.Length == 0) return b.name;
            int k0 = Mathf.Clamp(kinds[0], 0, ItemStats - 1);
            string adj = (b.fem ? AdjFem : AdjMasc)[k0 * NameVariants + Random.Range(0, NameVariants)];
            if (b.plural) adj = Plural(adj);
            string n = (b.noun.Length > 0 ? b.noun : b.name) + " " + adj;
            if (kinds.Length >= 2)
            {
                int k1 = Mathf.Clamp(kinds[1], 0, ItemStats - 1);
                n += " " + NameTails[k1 * NameVariants + Random.Range(0, NameVariants)];
            }
            return n;
        }

        /// Compétence visée par « dégâts d'une compétence » : le plus souvent une compétence d'une classe du groupe.
        static string PickDamageSkill(List<Actor> party)
        {
            if (damageSkills.Count == 0) return "";
            tmpSkills.Clear();
            if (party != null && Random.value < PreferPartySkill)
            {
                for (int i = 0; i < damageSkills.Count; i++)
                {
                    for (int p = 0; p < party.Count; p++)
                    {
                        if (party[p] == null || party[p].cls != damageOwners[i]) continue;
                        tmpSkills.Add(i);
                        break;
                    }
                }
            }
            if (tmpSkills.Count > 0) return damageSkills[tmpSkills[Random.Range(0, tmpSkills.Count)]].id;
            return damageSkills[Random.Range(0, damageSkills.Count)].id;
        }

        /// Nom et classe de la compétence « id » pour la fiche d'un objet (« Tourbillon (Barbare) »).
        static string DamageSkillLabel(string id)
        {
            for (int i = 0; i < damageSkills.Count; i++)
                if (damageSkills[i].id == id) return damageSkills[i].name + " (" + damageOwners[i].name + ")";
            return "";
        }

        /// Nom montré tant que l'objet n'est pas identifié : « Gants non identifiés », « Capuche non identifiée ».
        static string UnidName(ItemDef b)
        {
            string n = (b.noun.Length > 0 ? b.noun : b.name) + " non identifié";
            if (b.fem) n += "e";
            if (b.plural) n += "s";
            return n;
        }

        /// Vrai si quelqu'un du groupe peut porter cette base (une arme de classe ne tombe que pour une classe du
        /// groupe : le butin sert toujours à quelqu'un). Sans groupe connu : toujours vrai.
        static bool ClassOk(ItemDef b, List<Actor> party)
        {
            if (b.forCls.Length == 0 || party == null) return true;
            for (int p = 0; p < party.Count; p++)
                if (party[p] != null && party[p].cls != null && party[p].cls.id == b.forCls) return true;
            return false;
        }

        /// Valeur tirée d'une propriété numéro « k » pour un objet de niveau « ilvl » : chiffres ronds, plafonnés.
        /// « mult » : force de la rareté (magique x 1,2, légendaire x 1,1), qui vaut aussi pour le plafond.
        static float PropValue(int k, int ilvl, float mult = 1f)
        {
            float v = (PropBase[k] + PropPerLv[k] * ilvl) * Random.Range(PropRollMin, PropRollMax) * mult;
            if (PropCap[k] > 0f) v = Mathf.Min(v, PropCap[k] * mult);
            // Chiffres ronds : des points entiers, ou des pourcentages entiers.
            return StatPercent[k] ? Mathf.Max(0.01f, Mathf.Round(v * 100f) / 100f) : Mathf.Max(1f, Mathf.Round(v));
        }

        /// Texte d'une propriété tirée : « +5 Attaque », « +12 % dégâts : Tourbillon (Barbare) ».
        public static string PropLabel(int k, float v, string skillId)
        {
            k = Mathf.Clamp(k, 0, ItemStats - 1);
            if (k == StatSkill)
            {
                string label = DamageSkillLabel(skillId ?? "");
                if (label.Length > 0) return "+" + Mathf.RoundToInt(v * 100f) + " % dégâts : " + label;
            }
            return StatText(k, v);
        }

        static string NewUid()
        {
            string uid = "g" + GenNext;
            GenNext++;
            while (Items.ContainsKey(uid))
            {
                uid = "g" + GenNext;
                GenNext++;
            }
            return uid;
        }

        /// Tire un équipement de niveau « ilvl » et de rareté « rarity » et l'ajoute aux objets connus du jeu.
        /// Commun : aucune propriété. Magique : 1 ou 2 (x 1,2). Rare : 3 ou 4. Légendaire : 4 (x 1,1) et un aspect
        /// (voir RollLegend dans Aspects.cs ; une fois sur cinq, un légendaire nommé, objet fixe de Database
        /// renvoyé tel quel). « bossDrop » : butin de boss (aspect de meilleure qualité). « party » sert à viser de préférence
        /// les compétences du groupe et à écarter les armes d'une classe absente. « slot » (type Database.Eq…, -1 = tous)
        /// impose le type d'objet (vitrines des marchands, pari du Colporteur). « hidden » : un rare sort non
        /// identifié (butin des monstres). Renvoie null s'il n'existe aucune base pour ce niveau.
        public static ItemDef RollItem(int ilvl, int rarity, List<Actor> party, int slot = -1, bool hidden = false, bool bossDrop = false)
        {
            ilvl = Mathf.Clamp(ilvl, 1, MaxItemLv);
            if (rarity >= RarLegend)
            {
                var leg = RollLegend(ilvl, party, slot, bossDrop, null, false);
                if (leg != null) return leg;
                rarity = RarRare;                   // aucune base possible : un rare à la place
            }
            rarity = Mathf.Clamp(rarity, RarCommon, RarRare);
            tmpBases.Clear();
            for (int i = 0; i < genBases.Count; i++)
            {
                var gb = genBases[i];
                if (gb.baseLv > ilvl || (slot >= 0 && EquipSlot(gb.kind) != slot) || !ClassOk(gb, party)) continue;
                tmpBases.Add(gb);
            }
            if (tmpBases.Count == 0) return null;
            var b = tmpBases[Random.Range(0, tmpBases.Count)];
            int at0 = EquipSlot(b.kind);
            if (at0 < 0) return null;

            int want = Random.Range(RarityPropMin[rarity], RarityPropMax[rarity] + 1);
            float force = RarityPropMult[rarity];
            tmpPool.Clear();
            var pool = PropPools[at0];
            for (int i = 0; i < pool.Length; i++) tmpPool.Add(pool[i]);
            want = Mathf.Min(want, tmpPool.Count);
            var kinds = new int[want];
            var vals = new float[want];
            string skill = "";
            for (int n = 0; n < want; n++)
            {
                // Chaque propriété n'apparaît qu'une fois sur un objet.
                int at = Random.Range(0, tmpPool.Count);
                int k = tmpPool[at];
                tmpPool.RemoveAt(at);
                kinds[n] = k;
                vals[n] = PropValue(k, ilvl, force);
                if (k == StatSkill) skill = PickDamageSkill(party);
            }
            return MakeItem(NewUid(), b, ilvl, rarity, kinds, vals, skill, GenName(b, rarity, kinds), 0, hidden && rarity == RarRare, -1, 0);
        }

        /// Fabrique l'exemplaire « uid » : bonus de la base mis à l'échelle du niveau d'objet (et de son amélioration
        /// « plus »), plus les propriétés données. Les textes de la fiche sont préparés ici, une fois pour toutes.
        /// Refaire un objet sous le même « uid » le remplace : c'est ainsi qu'on l'améliore, l'identifie ou le
        /// ré-enchante, sans toucher au sac ni à l'équipement, qui ne retiennent que cet identifiant.
        /// Bêta 0.13 : « aspId » et « aspQ » = l'aspect d'un légendaire et sa qualité ("" = aucun).
        static ItemDef MakeItem(string uid, ItemDef b, int ilvl, int rarity, int[] kinds, float[] vals, string skill, string name,
            int plus, bool unid, int enchSlot, int enchCount, string aspId = "", int aspQ = 0)
        {
            // Un aspect fait un objet orange ; un objet orange sans aspect connu redevient un rare.
            var asp = Aspect(aspId);
            if (asp != null) { rarity = RarLegend; unid = false; }
            else if (rarity >= RarLegend) rarity = RarRare;
            int count = kinds != null && vals != null ? Mathf.Min(kinds.Length, vals.Length) : 0;
            // Un objet fixe passé chez Bram (Arme de Veilleur…) n'est pas une base : il ne grandit pas avec le niveau.
            float scale = 1f + (b.baseLv > 0 ? BaseScalePerLv * Mathf.Max(0, ilvl - b.baseLv) : 0f);
            plus = Mathf.Clamp(plus, 0, MaxPlus);
            string real = string.IsNullOrEmpty(name) ? b.name : name;
            var d = new ItemDef
            {
                id = uid, desc = b.desc, kind = b.kind,
                rarity = Mathf.Clamp(rarity, RarCommon, RarUnique), icon = b.icon, typeName = b.typeName,
                noun = b.noun, fem = b.fem, plural = b.plural, forCls = b.forCls,
                generated = true, baseId = b.id, ilvl = ilvl, skillId = skill ?? "",
                propKinds = new int[count], propVals = new float[count],
                plus = plus, unid = unid, trueName = real, enchCount = Mathf.Max(0, enchCount),
                enchSlot = enchSlot >= 0 && enchSlot < count ? enchSlot : -1
            };
            d.name = unid ? UnidName(b) : (plus > 0 ? real + " +" + plus : real);
            d.price = Mathf.RoundToInt((b.price > 0 ? b.price : DefaultBasePrice) * scale * (1f + PricePerProp * count) * (1f + PlusPrice * plus) * RarityPriceMult[d.rarity]);
            if (asp != null) SetAspect(d, asp, aspQ);
            // Bonus de la base (en clair sur la fiche). Les pourcentages ne grandissent pas avec le niveau.
            bool first = true;
            for (int k = 0; k < ItemStats; k++)
            {
                float v = ItemStat(b, k);
                if (Mathf.Abs(v) < 0.0001f) continue;
                if (!StatPercent[k])
                {
                    v = Mathf.Max(1f, Mathf.Round(v * scale));
                    // Amélioration : +12 % par cran ; le premier bonus (l'attaque d'une arme, la défense d'une armure)
                    // gagne au moins 1 point par cran, pour qu'un cran se voie toujours.
                    if (plus > 0)
                    {
                        float gain = Mathf.Round(v * UpgradePerPlus * plus);
                        v += first ? Mathf.Max(plus, gain) : gain;
                    }
                    first = false;
                }
                AddStat(d, k, v);
                string t = StatText(k, v);
                d.stats += (d.statCount > 0 ? "\n" : "") + t;
                d.statLine += (d.statLine.Length > 0 ? "  ·  " : "") + t;
                d.statCount++;
            }
            // Propriétés tirées (en bleu sur la fiche).
            for (int n = 0; n < count; n++)
            {
                int k = Mathf.Clamp(kinds[n], 0, ItemStats - 1);
                float v = vals[n];
                d.propKinds[n] = k;
                d.propVals[n] = v;
                AddStat(d, k, v);
                string t = PropLabel(k, v, d.skillId);
                d.propText += (d.propCount > 0 ? "\n" : "") + t;
                d.statLine += (d.statLine.Length > 0 ? "  ·  " : "") + t;
                d.propCount++;
            }
            Items[uid] = d;
            return d;
        }

        /// Refait l'objet généré « d » sous le même identifiant, avec d'autres propriétés ou un autre état.
        static ItemDef Remake(ItemDef d, int[] kinds, float[] vals, string skill, int plus, bool unid, int enchSlot, int enchCount)
        {
            var b = Item(d.baseId);
            if (b == null) return d;
            return MakeItem(d.id, b, d.ilvl, d.rarity, kinds, vals, skill, d.trueName, plus, unid, enchSlot, enchCount, d.aspectId, d.aspectQ);
        }

        /// Révèle un objet non identifié (joaillier, parchemin). Renvoie l'objet refait.
        public static ItemDef Identify(ItemDef d)
        {
            if (d == null || !d.generated || !d.unid) return d;
            return Remake(d, d.propKinds, d.propVals, d.skillId, d.plus, false, d.enchSlot, d.enchCount);
        }

        /// Amélioration de Bram : l'objet gagne un cran (« +1 » à « +5 »). Un objet fixe (récompense de quête,
        /// unique) devient d'abord un exemplaire à lui, sous un nouvel identifiant : renvoie l'objet à porter.
        public static ItemDef Upgraded(ItemDef d)
        {
            if (d == null || EquipSlot(d.kind) < 0 || d.plus >= MaxPlus) return d;
            if (!d.generated)
                // Un légendaire nommé garde son aspect et sa qualité en devenant un exemplaire à lui.
                return MakeItem(NewUid(), d, Mathf.Max(1, d.baseLv), d.rarity, new int[0], new float[0], "", d.name, 1, false, -1, 0, d.aspectId, d.aspectQ);
            return Remake(d, d.propKinds, d.propVals, d.skillId, d.plus + 1, d.unid, d.enchSlot, d.enchCount);
        }

        /// Ré-enchantement : tire une nouvelle propriété pour remplacer la numéro « idx » de « d » (jamais une que
        /// l'objet porte déjà ailleurs). Renvoie faux si rien n'est possible.
        public static bool RollEnchant(ItemDef d, int idx, List<Actor> party, out int kind, out float val, out string skill)
        {
            kind = 0; val = 0f; skill = "";
            int slot = d != null ? EquipSlot(d.kind) : -1;
            if (slot < 0 || !d.generated || d.propKinds == null || idx < 0 || idx >= d.propKinds.Length) return false;
            tmpPool.Clear();
            var pool = PropPools[slot];
            for (int i = 0; i < pool.Length; i++)
            {
                bool taken = false;
                for (int n = 0; n < d.propKinds.Length; n++)
                    if (n != idx && d.propKinds[n] == pool[i]) taken = true;
                if (!taken) tmpPool.Add(pool[i]);
            }
            if (tmpPool.Count == 0) return false;
            kind = tmpPool[Random.Range(0, tmpPool.Count)];
            // La nouvelle propriété a la force de la rareté de l'objet (magique x 1,2, légendaire x 1,1).
            val = PropValue(kind, d.ilvl, RarityPropMult[Rar(d)]);
            if (kind == StatSkill) skill = PickDamageSkill(party);
            return true;
        }

        /// Pose la propriété choisie à la place de la numéro « idx ». Cette propriété devient la seule que l'on
        /// pourra encore changer sur cet objet (comme chez la Mystique des jeux du genre). Renvoie l'objet refait.
        public static ItemDef Enchanted(ItemDef d, int idx, int kind, float val, string skill, bool replace)
        {
            if (d == null || !d.generated || d.propKinds == null || idx < 0 || idx >= d.propKinds.Length) return d;
            var kinds = (int[])d.propKinds.Clone();
            var vals = (float[])d.propVals.Clone();
            string sk = d.skillId;
            if (replace)
            {
                // La compétence visée suit la propriété « dégâts d'une compétence » (une seule par objet).
                if (kinds[idx] == StatSkill) sk = "";
                kinds[idx] = kind;
                vals[idx] = val;
                if (kind == StatSkill) sk = skill ?? "";
            }
            return Remake(d, kinds, vals, sk, d.plus, d.unid, idx, d.enchCount + 1);
        }

        /// Ce qu'il faut écrire dans la sauvegarde pour refaire cet objet généré.
        public static GenItemSave ToSave(ItemDef d)
        {
            return new GenItemSave
            {
                // Le vrai nom : sans « +2 », et même si l'objet n'est pas encore identifié.
                uid = d.id, baseId = d.baseId, name = d.trueName.Length > 0 ? d.trueName : d.name, ilvl = d.ilvl, rarity = d.rarity,
                pk = d.propKinds ?? new int[0], pv = d.propVals ?? new float[0], skill = d.skillId ?? "",
                plus = d.plus, unid = d.unid, ench = d.enchSlot + 1, enchN = d.enchCount,
                asp = d.aspectId ?? "", aspQ = d.aspectQ
            };
        }

        /// Refait un objet généré lu dans une sauvegarde. Renvoie null si sa base n'existe plus (l'objet est perdu)
        /// ou si la donnée est abîmée.
        public static ItemDef RestoreItem(GenItemSave s)
        {
            if (s == null || string.IsNullOrEmpty(s.uid) || Items.ContainsKey(s.uid)) return null;
            var b = Item(s.baseId);
            if (b == null || b.generated || EquipSlot(b.kind) < 0) return null;
            // Bêta 0.13. Ancien unique amélioré chez Bram (orange, sans aspect écrit) : il reprend l'aspect et la
            // qualité de sa base. Aspect inconnu (retiré du jeu un jour) : MakeItem en refait un rare, rien n'est perdu.
            string asp = s.asp ?? "";
            int aspQ = s.aspQ;
            if (asp.Length == 0 && s.rarity >= RarLegend && b.aspectId.Length > 0)
            {
                asp = b.aspectId;
                aspQ = b.aspectQ;
            }
            return MakeItem(s.uid, b, Mathf.Clamp(s.ilvl, 1, MaxItemLv), s.rarity, s.pk, s.pv, s.skill, s.name, s.plus, s.unid, s.ench - 1, s.enchN, asp, aspQ);
        }

        /// Oublie tous les objets générés (nouvelle partie, chargement, retour au titre).
        public static void ClearGenerated()
        {
            tmpIds.Clear();
            foreach (var kv in Items)
                if (kv.Value.generated) tmpIds.Add(kv.Key);
            for (int i = 0; i < tmpIds.Count; i++) Items.Remove(tmpIds[i]);
            tmpIds.Clear();
        }

        /// Oublie les objets générés que plus rien ne retient (vendus, jetés, laissés au sol sur une autre carte).
        public static void PurgeGenerated(HashSet<string> keep)
        {
            tmpIds.Clear();
            foreach (var kv in Items)
                if (kv.Value.generated && !keep.Contains(kv.Key)) tmpIds.Add(kv.Key);
            for (int i = 0; i < tmpIds.Count; i++) Items.Remove(tmpIds[i]);
            tmpIds.Clear();
        }

        /// Ordre de rangement d'un type d'objet (bouton « Trier ») : l'équipement d'abord, puis les consommables.
        static int KindOrder(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Arme: return 0;
                case ItemKind.Tete: return 1;
                case ItemKind.Torse: return 2;
                case ItemKind.Mains: return 3;
                case ItemKind.Pieds: return 4;
                case ItemKind.Amulette: return 5;
                case ItemKind.Anneau: return 6;
                case ItemKind.Potion: return 7;
                case ItemKind.Parchemin: return 8;
                case ItemKind.Quest: return 9;
                default: return 10;
            }
        }

        /// Comparaison de deux objets pour le tri : par type, puis du plus rare au moins rare, puis du plus haut
        /// niveau d'objet au plus bas, puis par nom.
        public static int CompareItems(string idA, string idB)
        {
            var a = Item(idA);
            var b = Item(idB);
            if (a == null || b == null) return a == null ? (b == null ? 0 : 1) : -1;
            int c = KindOrder(a.kind).CompareTo(KindOrder(b.kind));
            if (c != 0) return c;
            c = b.rarity.CompareTo(a.rarity);
            if (c != 0) return c;
            c = b.ilvl.CompareTo(a.ilvl);
            if (c != 0) return c;
            return string.CompareOrdinal(a.name, b.name);
        }
    }

    /// Butin posé au sol : un objet ou un tas d'or. Il jaillit du monstre, rebondit une fois et se pose, avec une
    /// lueur à la couleur de sa rareté (blanc, bleu, jaune, orange) et, pour un objet rare ou unique, un faisceau
    /// vertical. Le nom s'affiche quand le héros contrôlé approche. L'or est ramassé par tout héros debout à
    /// moins de 2 cases. Bêta 0.14 : un objet ne se ramasse plus tout seul ; le héros contrôlé le prend avec le
    /// bouton « Ramasser » (voir Game.PickTarget et Game.TryPick). Il disparaît avec la carte.
    public class GroundLoot : MonoBehaviour
    {
        const float HopTime = 0.42f, HopHeight = 0.9f;      // premier bond
        const float Hop2Time = 0.18f, Hop2Height = 0.16f;   // petit rebond
        const float IconSize = 0.62f, GoldSize = 0.36f;     // hauteur de l'image, en cases
        const float NameRange = 2.6f;                       // le nom apparaît à moins de 2,6 cases…
        const float NameSize = Feel.LabelSize, NameUp = 0.78f;      // …en petit, au-dessus de l'objet, et seulement pour un rare ou un unique
        const float BeamHeight = 3.4f, BeamWidth = 0.5f;    // rare ; légendaire : Database.LegendBeam…
        const float GlowSize = 1.3f, GlowSizeRare = 1.8f;
        const float FadeIn = 0.25f;
        const float SpotMin = 0.45f, SpotMax = 1f;          // le butin se pose à cette distance du monstre
        const int SpotTries = 8;
        const float SpotRadius = 0.2f;

        public string itemId = "";
        public int gold;
        int rarity;
        float nameRange = NameRange;
        Vector2 startPos, restPos;
        float t, landedT, phase;
        bool landed;
        bool armed = true;              // faux après un « sac plein » : on attend que le héros s'écarte
        Transform picT;
        SpriteRenderer pic, glow, beam;
        GameObject label;
        Color tone = Color.white;

        public Vector2 Pos { get { return restPos; } }

        /// Vrai si le bouton « Ramasser » peut le prendre : un objet (pas de l'or), posé, et pas mis de côté
        /// après un « sac plein ».
        public bool CanPick { get { return gold <= 0 && landed && armed; } }

        /// Sac plein : l'objet reste au sol et ne retient plus le bouton tant que le héros ne s'est pas écarté.
        public void SetAside() { armed = false; }

        /// Objet légendaire posé au sol : point orange sur la mini-carte tant qu'il n'est pas ramassé.
        public bool Legend { get { return gold <= 0 && rarity >= Database.RarLegend && landed; } }

        /// Fait jaillir un objet (« itemId ») ou un tas d'or (« gold » > 0) depuis « origin ».
        public static GroundLoot Spawn(Vector2 origin, string itemId, int gold)
        {
            var g = Game.I;
            var d = Database.Item(itemId);
            if (g == null || (d == null && gold <= 0)) return null;

            var go = new GameObject(d != null ? "butin " + d.name : "or");
            var l = go.AddComponent<GroundLoot>();
            l.itemId = d != null ? d.id : "";
            l.gold = d != null ? 0 : gold;
            l.rarity = Database.Rar(d);
            l.startPos = origin;
            l.restPos = Spot(origin);
            l.phase = Random.Range(0f, 6.28f);
            l.tone = d != null ? Database.RarityGlow[l.rarity] : new Color(1f, 0.82f, 0.3f);
            go.transform.position = l.restPos;
            if (World.Root != null) go.transform.SetParent(World.Root, true);

            // Lueur au sol (elle apparaît quand le butin se pose).
            var gl = new GameObject("lueur");
            gl.transform.SetParent(go.transform, false);
            bool legend = d != null && l.rarity >= Database.RarLegend;
            float gs = l.rarity >= Database.RarRare ? GlowSizeRare : (d != null ? GlowSize : GlowSize * 0.7f);
            gl.transform.localScale = new Vector3(gs, gs * 0.6f, 1f);
            l.glow = gl.AddComponent<SpriteRenderer>();
            l.glow.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            l.glow.sortingOrder = Fx.GroundOrder;
            l.glow.color = new Color(l.tone.r, l.tone.g, l.tone.b, 0f);

            // Faisceau vertical des objets rares et uniques : un halo très étiré vers le haut.
            if (d != null && l.rarity >= Database.RarRare)
            {
                var bm = new GameObject("faisceau");
                bm.transform.SetParent(go.transform, false);
                // Légendaire : faisceau deux fois plus haut, visible de tout l'écran.
                float bh = legend ? Database.LegendBeamHeight : BeamHeight, bw = legend ? Database.LegendBeamWidth : BeamWidth;
                bm.transform.localPosition = new Vector3(0f, bh * 0.42f, 0f);
                l.beam = bm.AddComponent<SpriteRenderer>();
                // Image facultative Sprites/fx_faisceau (blanche, à teinter) ; sinon le halo étiré.
                var beamArt = Art.Single("fx_faisceau", 1f);
                if (beamArt != null)
                {
                    l.beam.sprite = beamArt;
                    Vector2 bs = beamArt.bounds.size;
                    bm.transform.localScale = new Vector3(bw / Mathf.Max(0.01f, bs.x), bh / Mathf.Max(0.01f, bs.y), 1f);
                }
                else
                {
                    l.beam.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                    bm.transform.localScale = new Vector3(bw, bh, 1f);
                }
                l.beam.color = new Color(l.tone.r, l.tone.g, l.tone.b, 0f);
            }

            // L'image : l'icône de l'objet, ou la pièce d'or. Sans image : un losange (objet) ou un disque (or).
            var pg = new GameObject("image");
            pg.transform.SetParent(go.transform, false);
            l.picT = pg.transform;
            l.pic = pg.AddComponent<SpriteRenderer>();
            Sprite art = d != null ? Art.IconSprite(d.icon, IconSize) : Art.UiSprite("piece", GoldSize, 0.5f);
            if (art != null) l.pic.sprite = art;
            else if (d != null)
            {
                l.pic.sprite = Art.Get("fx_butin", Shape.Diamond, Color.white, false);
                l.pic.color = l.tone;
                pg.transform.localScale = Vector3.one * 0.4f;
            }
            else
            {
                l.pic.sprite = Art.Get("fx_piece", Shape.Disc, new Color(1f, 0.82f, 0.25f), false);
                pg.transform.localScale = Vector3.one * 0.26f;
            }
            l.pic.sortingOrder = 5600;                      // en l'air : au-dessus de tout

            // Bêta 0.11 : écran allégé. La lueur dit déjà la rareté ; seul un objet rare ou unique affiche son nom.
            if (d != null && l.rarity >= Database.RarRare)
            {
                l.label = Art.WorldText(go.transform, d.name, l.tone, NameSize, new Vector3(0f, NameUp, 0f)).gameObject;
                l.label.SetActive(false);
                if (legend) l.nameRange = Database.LegendNameRange;
            }
            l.Place(0f);
            g.ground.Add(l);
            return l;
        }

        /// Place libre près de « origin » où poser le butin : praticable et reliée à pied à l'endroit du monstre.
        static Vector2 Spot(Vector2 origin)
        {
            for (int i = 0; i < SpotTries; i++)
            {
                Vector2 p = origin + Random.insideUnitCircle.normalized * Random.Range(SpotMin, SpotMax);
                if (World.Walkable(p, SpotRadius) && World.SameArea(origin, p)) return p;
            }
            return origin;
        }

        /// Position de l'image pendant le bond : « k » va de 0 (départ) à 1 (posé).
        void Place(float k)
        {
            float total = HopTime + Hop2Time, at = k * total, up;
            if (at < HopTime) up = Mathf.Sin(at / HopTime * Mathf.PI) * HopHeight;
            else up = Mathf.Sin((at - HopTime) / Hop2Time * Mathf.PI) * Hop2Height;
            // Le déplacement au sol se fait pendant le premier bond ; le rebond est sur place.
            float along = Mathf.Clamp01(at / HopTime);
            Vector2 flat = Vector2.Lerp(startPos - restPos, Vector2.zero, along);
            picT.localPosition = new Vector3(flat.x, flat.y + up + 0.12f, 0f);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || !g.started) return;
            if (g.modal) return;                // en pause pendant un menu ou un dialogue
            float dt = Time.deltaTime;

            if (!landed)
            {
                t += dt;
                float k = Mathf.Clamp01(t / (HopTime + Hop2Time));
                Place(k);
                if (k < 1f) return;
                landed = true;
                picT.localPosition = new Vector3(0f, 0.12f, 0f);
                // Posé : même règle de profondeur que les personnages (un héros devant le cache).
                pic.sortingOrder = 2000 - Mathf.RoundToInt(restPos.y * 10f);
                if (beam != null) beam.sortingOrder = pic.sortingOrder - 1;
                Fx.Ring(restPos, 0.5f, new Color(tone.r, tone.g, tone.b, 0.5f), 0.25f);
                if (gold <= 0 && rarity >= Database.RarLegend)
                {
                    // Légendaire : le son part quand l'objet se pose (l'oreille suit l'œil), un anneau orange
                    // s'élargit, et une petite ligne le dit à gauche.
                    Fx.Wave(restPos, 3f, new Color(tone.r, tone.g, tone.b, 0.7f), 0.45f);
                    g.LegendLanded(Database.Item(itemId));
                }
                else if (gold <= 0) g.SfxOnce(Feel.SfxLootLand, null);      // un objet se pose (rien si le son manque)
                return;
            }

            // Lueur qui pulse doucement ; le faisceau respire.
            landedT += dt;
            float show = Mathf.Clamp01(landedT / FadeIn);
            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 3f + phase);
            bool orange = rarity >= Database.RarLegend && gold <= 0;
            // L'objet que le bouton « Ramasser » prendrait brille plus fort : on voit lequel c'est.
            bool aimed = ReferenceEquals(g.pickAim, this);
            glow.color = new Color(tone.r, tone.g, tone.b, show * (aimed ? 0.95f : (orange ? 0.5f + 0.4f * pulse : 0.45f + 0.25f * pulse)));
            if (beam != null)
                beam.color = new Color(tone.r, tone.g, tone.b, show * (orange ? Database.LegendBeamMin + (Database.LegendBeamMax - Database.LegendBeamMin) * pulse : 0.4f + 0.2f * pulse));

            if (gold > 0)
            {
                // L'or : ramassé par n'importe quel héros debout à moins de 2 cases.
                var party = g.party;
                for (int i = 0; i < party.Count; i++)
                {
                    var p = party[i];
                    if (p == null || p.dead) continue;
                    if ((p.Pos - restPos).sqrMagnitude > Database.GoldPickRange * Database.GoldPickRange) continue;
                    g.PickGold(this, p);
                    return;
                }
                return;
            }

            var L = g.Leader;
            if (L == null || L.dead) return;
            float d2 = (L.Pos - restPos).sqrMagnitude;
            bool near = d2 < nameRange * nameRange;
            if (label != null && label.activeSelf != near) label.SetActive(near);
            // Mis de côté après un « sac plein » : il redevient ramassable quand le héros s'est écarté.
            if (!armed && d2 > Database.ItemRearm * Database.ItemRearm) armed = true;
        }
    }

    /// Coffre de l'auberge : posé près de l'aubergiste, il garde 40 objets pour tout le groupe.
    /// Aucune image de coffre n'existe encore : on montre la case d'objet de l'interface (bois et fer), posée
    /// au sol ; sans elle, un bloc brun. Une lueur dorée pulse dessous et son nom s'affiche à l'approche.
    public class StashChest : MonoBehaviour
    {
        const float Size = 0.85f;           // hauteur de l'image, en cases
        const float ShowName = 2.5f;
        static readonly Color GlowColor = new Color(1f, 0.82f, 0.4f, 1f);

        SpriteRenderer glow;
        GameObject label;

        public Vector2 Pos { get { return transform.position; } }

        public static StashChest Create(Vector2 pos)
        {
            var go = new GameObject("coffre");
            go.transform.position = pos;
            var c = go.AddComponent<StashChest>();

            var gl = new GameObject("lueur");
            gl.transform.SetParent(go.transform, false);
            gl.transform.localScale = new Vector3(1.8f, 1.1f, 1f);
            c.glow = gl.AddComponent<SpriteRenderer>();
            c.glow.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            c.glow.sortingOrder = Fx.GroundOrder;

            var b = new GameObject("image");
            b.transform.SetParent(go.transform, false);
            var sr = b.AddComponent<SpriteRenderer>();
            // L'image du coffre fermé ; à défaut, la case d'objet de l'interface, posée au sol.
            var art = Art.UiSprite("coffre_ferme", Size, 0.3f);
            if (art == null) art = Art.UiSprite("case", Size, 0.3f);
            if (art != null) sr.sprite = art;
            else
            {
                sr.sprite = Art.Get("fx_coffre", Shape.Block, new Color(0.46f, 0.30f, 0.16f));
                b.transform.localScale = Vector3.one * 0.7f;
            }
            sr.sortingOrder = 2000 - Mathf.RoundToInt(pos.y * 10f);

            c.label = Art.WorldText(go.transform, "Coffre", new Color(1f, 0.9f, 0.6f, 0.9f), Feel.LabelSize, new Vector3(0f, Size * 0.7f + 0.3f, 0f)).gameObject;
            c.label.SetActive(false);
            return c;
        }

        void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 2.4f);
            glow.color = new Color(GlowColor.r, GlowColor.g, GlowColor.b, 0.25f + 0.2f * k);
            var L = Game.I != null ? Game.I.Leader : null;
            bool near = L != null && (Pos - L.Pos).sqrMagnitude < ShowName * ShowName;
            if (label.activeSelf != near) label.SetActive(near);
        }
    }
}

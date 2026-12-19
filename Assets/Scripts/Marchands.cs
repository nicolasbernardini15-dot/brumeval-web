using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.11 « Les marchands » : réglages des boutiques et de leurs services. Tous les prix sont ici ; le
    /// calcul de l'or gagné qui les justifie est dans specs/equilibrage-0.11.md.
    /// Chaque marchand a quelques objets de base fixes (NpcDef.shop) et une vitrine d'objets magiques tirés par
    /// le générateur de Loot.cs, refaite à chaque arrivée sur sa carte. On vend à tous, et on peut racheter le
    /// dernier objet vendu.
    public static partial class Database
    {
        // --- Services (NpcDef.services)
        public const int SvUpgrade = 0, SvSalvage = 1, SvIdentify = 2, SvEnchant = 3, SvGamble = 4, SvImprint = 5;
        public static readonly string[] ServiceNames = { "Améliorer", "Démonter", "Identifier", "Enchanter", "Sacs fermés", "Aspects" };

        // --- Achat et vente
        public const float ShopMagicMult = 2f;              // un objet magique en vitrine coûte 2 fois sa valeur (il se revend à la moitié de sa valeur)
        public const float UnidSellShare = 0.35f;           // un objet non identifié se revend mal : on ne sait pas ce qu'on vend
        public const int ShopLvSpread = 1;                  // niveau d'objet de la vitrine : celui du héros, plus 0 ou 1
        // Chances de chaque rareté (commun, magique, rare, unique) : vitrine d'un marchand, sac du Colporteur.
        public static readonly float[] RarityShop = { 0f, 0.75f, 0.25f, 0f };
        public static readonly float[] RarityGamble = { 0f, 0.60f, 0.33f, 0.07f };

        // --- Amélioration (Bram) : +1 à +5 sur les bonus de base de l'objet porté
        public const int MaxPlus = 5;
        public static readonly int[] UpgradeCost = { 40, 80, 140, 220, 320 };          // or, pour passer au cran 1, 2, 3, 4, 5
        public static readonly float[] UpgradeFail = { 0f, 0f, 0.15f, 0.25f, 0.35f };  // risque d'échec (l'objet et les fragments sont gardés)
        public const float UpgradeCostPerLv = 0.08f;        // +8 % de prix par niveau d'objet au-dessus du premier
        public const float UpgradePerPlus = 0.12f;          // +12 % sur les bonus de base par cran
        public const float PlusPrice = 0.15f;               // +15 % de valeur par cran
        // --- Récupération (Bram) : un objet démonté donne des fragments, qui paient une part des améliorations
        public static readonly int[] SalvageShards = { 2, 5, 12, 25 };                 // commun, magique, rare, légendaire
        public const int SalvagePerPlus = 2;                // fragments rendus par cran d'amélioration
        public const int ShardGold = 10;                    // un fragment retire 10 or du prix…
        public const float ShardMaxShare = 0.5f;            // …jusqu'à la moitié du prix

        // --- Identification (Aubin, ou parchemin)
        public const string IdScroll = "parchemin_identification";
        public const int IdentifyBase = 15, IdentifyPerLv = 3;

        // --- Ré-enchantement (Aubin) : on paie, puis on choisit entre l'ancienne propriété et 2 tirages
        public const int EnchantChoices = 2;
        public const int EnchantBase = 50, EnchantPerLv = 15;
        public const float EnchantGrow = 0.4f, EnchantMaxGrow = 4f;    // +40 % par ré-enchantement déjà fait sur l'objet, au plus x 4

        // --- Sacs fermés du Colporteur : un objet inconnu du type choisi (ordre de Database.Eq… : tête, torse,
        // mains, arme, amulette, pieds, anneau)
        public const int GambleBase = 120, GamblePerLv = 12, GambleLvBonus = 1;
        public static readonly float[] GambleSlotMult = { 1f, 1.1f, 1f, 1.3f, 1.2f, 1f, 1.2f };

        // Poids de chaque bonus pour comparer deux objets d'un coup d'œil (flèche verte ou rouge), dans l'ordre
        // de ItemStatNames. Les parts (critique, vitesse…) valent 0,01 par point de pourcentage.
        static readonly float[] ScoreWeight = { 3f, 2f, 0.3f, 0.3f, 150f, 100f, 150f, 3f, 2f, 50f, 150f };

        /// Note d'un objet pour la comparaison rapide : la somme pondérée de ses bonus.
        public static float ItemScore(ItemDef d)
        {
            if (d == null) return 0f;
            float sum = 0f;
            for (int k = 0; k < ItemStats; k++) sum += ItemStat(d, k) * ScoreWeight[k];
            return sum;
        }

        /// Vrai si la classe « c » peut porter cet objet (les armes de classe sont réservées).
        public static bool CanWear(ItemDef d, ClassDef c)
        {
            return d != null && (d.forCls.Length == 0 || (c != null && c.id == d.forCls));
        }

        /// Prix d'achat chez un marchand : le prix de l'objet, doublé pour un objet magique de la vitrine.
        public static int ShopPrice(ItemDef d)
        {
            if (d == null) return 0;
            return d.generated ? Mathf.RoundToInt(d.price * ShopMagicMult) : d.price;
        }

        /// Prix plein de la prochaine amélioration de « d » (avant la remise des fragments).
        public static int UpgradePrice(ItemDef d)
        {
            if (d == null) return 0;
            int step = Mathf.Clamp(d.plus, 0, UpgradeCost.Length - 1);
            return Mathf.RoundToInt(UpgradeCost[step] * (1f + UpgradeCostPerLv * Mathf.Max(0, d.ilvl - 1)));
        }

        public static int IdentifyPrice(ItemDef d)
        {
            return d == null ? 0 : IdentifyBase + IdentifyPerLv * Mathf.Max(1, d.ilvl);
        }

        public static int EnchantPrice(ItemDef d)
        {
            if (d == null) return 0;
            float grow = Mathf.Min(EnchantMaxGrow, 1f + EnchantGrow * d.enchCount);
            return Mathf.RoundToInt((EnchantBase + EnchantPerLv * Mathf.Max(1, d.ilvl)) * grow);
        }

        public static int GamblePrice(int slot, int heroLevel)
        {
            slot = Mathf.Clamp(slot, 0, EquipTypes - 1);
            return Mathf.RoundToInt((GambleBase + GamblePerLv * Mathf.Max(1, heroLevel)) * GambleSlotMult[slot]);
        }

        /// Fragments rendus par un objet démonté.
        public static int SalvageYield(ItemDef d)
        {
            return d == null ? 0 : SalvageShards[Rar(d)] + SalvagePerPlus * Mathf.Max(0, d.plus);
        }
    }

    /// Partie « marchands » du chef d'orchestre : vitrines, rachat, amélioration, récupération, identification,
    /// ré-enchantement, sacs fermés. L'interface est dans HudShop.cs.
    public partial class Game
    {
        /// Fragments de récupération (sauvegardés). Ils n'occupent pas de case du sac.
        public int shards;
        /// Vitrine d'objets magiques de chaque marchand de la carte en cours (id du PNJ -> identifiants d'objets).
        /// Elle n'est pas sauvegardée : elle se refait à chaque arrivée sur la carte.
        public readonly Dictionary<string, List<string>> stock = new Dictionary<string, List<string>>();
        /// Dernier objet vendu : on peut le racheter au même prix tant qu'on n'a pas changé de carte.
        public string buybackId = "";
        public int buybackPrice;
        // Ré-enchantement payé, en attente du choix du joueur : l'objet, la propriété, et les tirages proposés.
        public string enchItem = "";
        public int enchProp = -1;
        public readonly int[] enchKinds = new int[Database.EnchantChoices];
        public readonly float[] enchVals = new float[Database.EnchantChoices];
        public readonly string[] enchSkills = new string[Database.EnchantChoices];
        const int EnchantTries = 4;         // essais pour que les deux tirages ne soient pas le même

        public bool EnchantPending { get { return enchItem.Length > 0; } }

        /// Oublie tout ce qui dépend de la partie en cours (nouvelle partie, chargement, retour au titre).
        void ResetShops()
        {
            stock.Clear();
            buybackId = "";
            buybackPrice = 0;
            enchItem = "";
            enchProp = -1;
        }

        /// Refait la vitrine des marchands de la carte qui vient d'être chargée : quelques objets magiques du
        /// niveau du héros, dans les emplacements que vend chaque marchand. L'ancienne vitrine est oubliée (ses
        /// objets disparaissent au prochain ménage, voir PurgeLoot).
        void RollStocks()
        {
            stock.Clear();
            var L = Leader;
            int lv = L != null ? L.level : 1;
            int zone = World.map != null ? World.map.level : 1;
            for (int i = 0; i < npcs.Count; i++)
            {
                var def = npcs[i].def;
                if (def.magicCount <= 0) continue;
                var list = new List<string>();
                for (int k = 0; k < def.magicCount; k++)
                {
                    int slot = def.magicSlots != null && def.magicSlots.Length > 0 ? def.magicSlots[Random.Range(0, def.magicSlots.Length)] : -1;
                    int ilvl = Mathf.Max(zone, lv) + Random.Range(0, Database.ShopLvSpread + 1);
                    var it = Database.RollItem(ilvl, Database.RollRarity(Database.RarityShop), party, slot);
                    if (it != null && it.generated) list.Add(it.id);
                }
                stock[def.id] = list;
            }
        }

        /// Vitrine du marchand « npcId » (null s'il n'en a pas).
        public List<string> StockOf(string npcId)
        {
            List<string> list;
            return npcId != null && stock.TryGetValue(npcId, out list) ? list : null;
        }

        void Refuse(string msg)
        {
            Sfx(Feel.SfxUiNo, null);
            hud.Toast(msg);
        }

        /// Achète un objet magique de la vitrine de « npcId ». Il quitte la vitrine.
        public bool BuyStock(string npcId, string uid)
        {
            var list = StockOf(npcId);
            var d = Database.Item(uid);
            if (d == null || list == null || !list.Contains(uid)) return false;
            int price = Database.ShopPrice(d);
            if (gold < price) { Refuse("Pas assez d'or"); return false; }
            if (!CanTake(uid)) { Refuse("Le sac est plein"); return false; }
            gold -= price;
            list.Remove(uid);
            AddItem(uid, 1);
            Sfx(Feel.SfxUiBuy, null);
            hud.Toast("Acheté : " + d.name);
            return true;
        }

        /// Rachète le dernier objet vendu, au prix où il a été vendu.
        public bool Buyback()
        {
            var d = Database.Item(buybackId);
            if (d == null) { buybackId = ""; return false; }
            if (gold < buybackPrice) { Refuse("Pas assez d'or"); return false; }
            if (!CanTake(d.id)) { Refuse("Le sac est plein"); return false; }
            gold -= buybackPrice;
            AddItem(d.id, 1);
            buybackId = "";
            Sfx(Feel.SfxUiBuy, null);
            hud.Toast("Racheté : " + d.name);
            return true;
        }

        // ------------------------------------------------------------------ Bram : améliorer, démonter

        /// Ce que coûte la prochaine amélioration de « d » : l'or, et les fragments qui paient le reste (jusqu'à
        /// la moitié du prix). Faux si l'objet ne peut pas (ou plus) être amélioré.
        public bool UpgradeQuote(ItemDef d, out int goldCost, out int usedShards)
        {
            goldCost = 0;
            usedShards = 0;
            if (d == null || Database.EquipSlot(d.kind) < 0 || d.plus >= Database.MaxPlus || d.unid) return false;
            int full = Database.UpgradePrice(d);
            usedShards = Mathf.Min(shards, Mathf.FloorToInt(full * Database.ShardMaxShare / Database.ShardGold));
            goldCost = full - usedShards * Database.ShardGold;
            return true;
        }

        /// Améliore l'objet porté par « hero » à l'emplacement « slot ». Renvoie 0 (impossible), 1 (réussi) ou
        /// 2 (raté : l'or est dépensé, mais l'objet reste intact et les fragments sont gardés).
        public int Upgrade(Actor hero, int slot)
        {
            if (hero == null || slot < 0 || slot >= hero.gear.Length) return 0;
            var d = Database.Item(hero.gear[slot]);
            int cost, used;
            if (!UpgradeQuote(d, out cost, out used)) return 0;
            if (gold < cost) { Refuse("Pas assez d'or"); return 0; }
            gold -= cost;
            float fail = Database.UpgradeFail[Mathf.Clamp(d.plus, 0, Database.UpgradeFail.Length - 1)];
            if (Random.value < fail)
            {
                Sfx(Feel.SfxUiNo, null);
                hud.Toast("Le métal n'a pas pris. " + d.name + " est intact.");
                return 2;
            }
            shards -= used;
            var up = Database.Upgraded(d);
            hero.gear[slot] = up.id;
            hero.Recompute(false);
            Sfx(Feel.SfxUiEquip, "quete");
            hud.Toast("Amélioré : " + up.name);
            return 1;
        }

        /// Démonte un objet d'équipement du sac : il disparaît et rend des fragments.
        public bool Salvage(string id)
        {
            var d = Database.Item(id);
            if (d == null || Database.EquipSlot(d.kind) < 0) return false;
            if (!RemoveItem(id, 1)) return false;
            int n = Database.SalvageYield(d);
            shards += n;
            Sfx(Feel.SfxUiBuy, null);
            SalvageAspect(d);               // bêta 0.13 : l'aspect d'un légendaire entre au recueil
            hud.Toast("Démonté : " + d.name + " (+" + n + (n > 1 ? " fragments)" : " fragment)"));
            return true;
        }

        // ------------------------------------------------------------------ Aubin : identifier, ré-enchanter

        /// Premier objet non identifié du sac ("" s'il n'y en a pas).
        public string FirstUnid()
        {
            foreach (var kv in inv)
            {
                var d = Database.Item(kv.Key);
                if (d != null && d.unid && kv.Value > 0) return kv.Key;
            }
            return "";
        }

        /// Révèle l'objet « id » du sac. « withScroll » : avec un parchemin d'identification (consommé) ;
        /// sinon chez le joaillier, contre de l'or.
        public bool IdentifyItem(string id, bool withScroll)
        {
            var d = Database.Item(id);
            if (d == null || !d.unid || Count(id) <= 0) return false;
            if (withScroll)
            {
                if (!RemoveItem(Database.IdScroll, 1)) { Refuse("Il faut un parchemin d'identification (Aubin ou Mahaut en vendent)"); return false; }
            }
            else
            {
                int price = Database.IdentifyPrice(d);
                if (gold < price) { Refuse("Pas assez d'or"); return false; }
                gold -= price;
            }
            var shown = Database.Identify(d);
            Sfx(Database.SfxLootRare, "quete");
            hud.ToastGold("Identifié : " + shown.name, Database.LootToast);
            return true;
        }

        /// Prix pour faire identifier d'un coup tous les objets cachés du sac.
        public int IdentifyAllPrice()
        {
            int total = 0;
            foreach (var kv in inv)
            {
                var d = Database.Item(kv.Key);
                if (d != null && d.unid && kv.Value > 0) total += Database.IdentifyPrice(d);
            }
            return total;
        }

        /// Fait identifier tous les objets cachés du sac chez le joaillier. Renvoie leur nombre.
        public int IdentifyAll()
        {
            int total = IdentifyAllPrice();
            if (total <= 0) return 0;
            if (gold < total) { Refuse("Pas assez d'or"); return 0; }
            sortIds.Clear();
            foreach (var kv in inv)
            {
                var d = Database.Item(kv.Key);
                if (d != null && d.unid && kv.Value > 0) sortIds.Add(kv.Key);
            }
            for (int i = 0; i < sortIds.Count; i++) Database.Identify(Database.Item(sortIds[i]));
            gold -= total;
            Sfx(Database.SfxLootRare, "quete");
            hud.ToastGold(sortIds.Count + (sortIds.Count > 1 ? " objets identifiés" : " objet identifié"), Database.LootToast);
            return sortIds.Count;
        }

        /// Paie le ré-enchantement de la propriété numéro « prop » de l'objet « id » et tire les propositions.
        /// Le joueur choisit ensuite (EnchantPick). Une fois une propriété ré-enchantée, c'est la seule de
        /// l'objet que l'on peut encore changer.
        public bool EnchantStart(string id, int prop)
        {
            var d = Database.Item(id);
            if (EnchantPending || d == null || !d.generated || d.unid || prop < 0 || prop >= d.propCount) return false;
            if (d.enchSlot >= 0 && d.enchSlot != prop) { Refuse("Sur cet objet, seule la propriété déjà ré-enchantée peut encore changer"); return false; }
            int price = Database.EnchantPrice(d);
            if (gold < price) { Refuse("Pas assez d'or"); return false; }
            for (int i = 0; i < Database.EnchantChoices; i++)
            {
                for (int t = 0; t < EnchantTries; t++)
                {
                    if (!Database.RollEnchant(d, prop, party, out enchKinds[i], out enchVals[i], out enchSkills[i])) return false;
                    // Pas deux fois la même proposition, ni la propriété qu'on veut justement remplacer.
                    bool same = enchKinds[i] == d.propKinds[prop] && Mathf.Approximately(enchVals[i], d.propVals[prop]);
                    for (int o = 0; o < i; o++)
                        if (enchKinds[o] == enchKinds[i] && Mathf.Approximately(enchVals[o], enchVals[i])) same = true;
                    if (!same) break;
                }
            }
            gold -= price;
            enchItem = id;
            enchProp = prop;
            Sfx(Feel.SfxUiBuy, null);
            return true;
        }

        /// Choix du joueur après un ré-enchantement payé : « choice » = 0 ou 1 pour une des propositions, -1 pour
        /// garder l'ancienne propriété.
        public void EnchantPick(int choice)
        {
            var d = Database.Item(enchItem);
            if (d != null && enchProp >= 0)
            {
                bool swap = choice >= 0 && choice < Database.EnchantChoices;
                var done = Database.Enchanted(d, enchProp, swap ? enchKinds[choice] : 0, swap ? enchVals[choice] : 0f, swap ? enchSkills[choice] : "", swap);
                // L'objet est peut-être porté : les chiffres des héros sont refaits.
                for (int i = 0; i < party.Count; i++) party[i].Recompute(false);
                if (swap)
                {
                    Sfx(Feel.SfxUiEquip, "quete");
                    hud.Toast("Ré-enchanté : " + done.name);
                }
            }
            enchItem = "";
            enchProp = -1;
        }

        // ------------------------------------------------------------------ le Colporteur : sacs fermés

        /// Achète un sac fermé : un objet inconnu du type « slot » (Database.Eq…), magique le plus souvent, rare une
        /// fois sur trois, parfois légendaire (60 %, 33 %, 7 %). Renvoie l'objet obtenu, ou null si l'achat n'a pas eu lieu.
        public ItemDef Gamble(int slot)
        {
            var L = Leader;
            int lv = L != null ? L.level : 1;
            if (slot < 0 || slot >= Database.EquipTypes) return null;
            int price = Database.GamblePrice(slot, lv);
            if (gold < price) { Refuse("Pas assez d'or"); return null; }
            if (inv.Count >= Database.BagSize) { Refuse("Le sac est plein"); return null; }
            var it = Database.RollItem(lv + Database.GambleLvBonus, Database.RollRarity(Database.RarityGamble), party, slot);
            if (it == null) { Refuse("Le Colporteur fouille… et ne trouve rien pour toi"); return null; }
            gold -= price;
            AddItem(it.id, 1);
            if (Database.IsLegend(it)) legPity = 0;     // garde-chance : un légendaire obtenu la remet à zéro
            if (it.rarity >= Database.RarRare) Sfx(Database.SfxLootRare, "quete");
            else Sfx(Feel.SfxUiBuy, null);
            return it;
        }
    }
}

using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.11 : fenêtre des marchands (suite de Hud.cs). Même cadre que le menu, même principe que le Sac :
    /// des cases à gauche (images, prix dessous, rien d'autre), la fiche de l'objet touché à droite avec son
    /// bouton. Onglets Acheter, Vendre et Services selon le marchand. La logique est dans Marchands.cs.
    public partial class Hud
    {
        const int ShopBuy = 0, ShopSell = 1, ShopServices = 2;
        static readonly string[] ShopTabs = { "Acheter", "Vendre", "Services" };
        const float ShopCell = 78f;            // côté visé d'une case d'objet à vendre
        const float ShopPriceH = 20f;          // ligne du prix sous la case
        const float ShopFootH = 46f;           // boutons du bas (vendre les communs, racheter, tout identifier)
        const float ShopCardFoot = 104f;       // bas d'une fiche : deux lignes (prix, précision) et le bouton
        const float PropRowH = 30f;            // ligne d'une propriété (ré-enchantement)
        // Ce que la grille du sac laisse toucher selon l'usage : vendre, démonter, identifier, ré-enchanter.
        const int FilterSell = 0, FilterEquip = 1, FilterUnid = 2, FilterEnchant = 3, FilterImprint = 4;
        const float AspRowH = 44f;             // ligne d'un aspect du recueil (service « Aspects » d'Aubin)
        const float MarkDisc = 20f, MarkArrow = 16f;       // flèche de comparaison dans le coin d'une case

        NpcDef shopNpc;
        int shopTab, shopSv;                // onglet ouvert ; service choisi (rang dans shopNpc.services)
        int shopHero;                       // héros dont on compare, améliore ou ré-enchante l'équipement
        string shopSel = "";                // objet choisi (achat, vente, service)
        bool shopSelStock;                  // …il vient de la vitrine des objets magiques
        int shopSlot = -1;                  // emplacement choisi (amélioration : case portée ; Colporteur : type de sac)
        int shopProp = -1;                  // propriété choisie (ré-enchantement)
        bool shopArmed;                     // une confirmation est attendue (vendre les communs, démonter un objet de valeur)
        string shopNote = "";               // résultat de la dernière action
        bool shopNoteGood;
        string shopGot = "";                // objet sorti du dernier sac fermé
        string shopAsp = "";                // aspect du recueil choisi (service « Aspects »)
        bool shopLegArmed;                  // vendre un légendaire attend une confirmation
        // Textes des propriétés de l'objet à ré-enchanter, refaits seulement quand l'objet change
        ItemDef propFor;
        readonly string[] propText = new string[8];
        readonly string[] pickText = new string[Database.EnchantChoices];
        readonly Txt tShards = new Txt();
        readonly Dictionary<int, string> priceTexts = new Dictionary<int, string>();

        // ------------------------------------------------------------------ ouverture, outils communs

        public void OpenShop(NpcDef seller)
        {
            if (seller == null) return;
            shopNpc = seller;
            SetMode(Mode.Shop);
            g.Sfx(Feel.SfxUiOpen, "ui");
            shopTab = Mathf.Clamp(seller.openTab, ShopBuy, ShopServices);
            if (!ShopHasTab(shopTab)) shopTab = ShopHasTab(ShopBuy) ? ShopBuy : ShopSell;
            shopSv = 0;
            shopHero = Mathf.Clamp(g.leaderIdx, 0, Mathf.Max(0, g.party.Count - 1));
            ShopClear();
            ResetList();
            joyId = NoPointer;
        }

        /// Vrai si ce marchand a cet onglet : « Acheter » s'il vend quelque chose, « Services » s'il en propose.
        bool ShopHasTab(int tab)
        {
            if (shopNpc == null) return tab == ShopSell;
            if (tab == ShopBuy)
            {
                var st = g.StockOf(shopNpc.id);
                return (shopNpc.shop != null && shopNpc.shop.Length > 0) || (st != null && st.Count > 0);
            }
            if (tab == ShopServices) return shopNpc.services != null && shopNpc.services.Length > 0;
            return true;
        }

        /// Oublie le choix en cours (changement d'onglet, de service, de héros).
        void ShopClear()
        {
            shopSel = "";
            shopSelStock = false;
            shopSlot = -1;
            shopProp = -1;
            shopArmed = false;
            shopNote = "";
            shopGot = "";
            shopAsp = "";
            shopLegArmed = false;
            ShopClosing();
        }

        /// Un ré-enchantement payé dont on n'a pas choisi le résultat garde l'ancienne propriété.
        void ShopClosing()
        {
            if (g != null && g.EnchantPending) g.EnchantPick(-1);
        }

        /// « 90 or », sans refaire la chaîne à chaque image.
        string PriceText(int price)
        {
            string t;
            if (!priceTexts.TryGetValue(price, out t))
            {
                t = price + " or";
                priceTexts[price] = t;
            }
            return t;
        }

        /// Résumé d'un objet sur une ligne : ses bonus, sa description, ou rien tant qu'il n'est pas identifié.
        static string ItemLine(ItemDef d)
        {
            if (d.unid) return "Propriétés inconnues";
            return d.statLine.Length > 0 ? d.statLine : d.desc;
        }

        /// Comparaison rapide avec ce que « h » porte au même emplacement : 1 = mieux, -1 = moins bien,
        /// 0 = pareil, rien à comparer, ou objet que ce héros ne peut pas porter.
        static int CompareMark(ItemDef d, Actor h)
        {
            // Un anneau se compare à celui de l'emplacement où il irait (le libre, sinon le premier).
            int slot = d != null ? Game.EquipTarget(h, d) : -1;
            if (slot < 0 || h == null || d.unid || !Database.CanWear(d, h.cls)) return 0;
            var worn = Database.Item(h.gear[slot]);
            if (ReferenceEquals(worn, d)) return 0;
            float delta = Database.ItemScore(d) - Database.ItemScore(worn);
            return delta > 0.5f ? 1 : (delta < -0.5f ? -1 : 0);
        }

        /// Flèche verte (vers le haut) ou rouge (vers le bas) dans le coin haut-droit d'une case.
        void DrawMark(Rect cell, int mark)
        {
            if (mark == 0) return;
            var c = new Vector2(cell.xMax - MarkDisc * 0.6f, cell.y + MarkDisc * 0.6f);
            Tint(texDisc, Around(c, MarkDisc), new Color(0f, 0f, 0f, 0.72f));
            // À l'écran, y descend : « vers le haut » se note (0, -1).
            DrawArrow(c, MarkArrow, new Vector2(0f, mark > 0 ? -1f : 1f), mark > 0 ? Good : Bad);
        }

        /// Sépare la fenêtre en deux : les cases à gauche, la fiche à droite.
        static void ShopSplit(Rect body, out Rect left, out Rect card)
        {
            float cw = Mathf.Clamp(body.width * 0.4f, 290f, 440f);
            left = new Rect(body.x, body.y, body.width - cw - 16f, body.height);
            card = new Rect(left.xMax + 16f, body.y, cw, body.height);
        }

        /// Consigne courte à la place de la fiche, tant que rien n'est choisi.
        void ShopHint(Rect card, string text)
        {
            var old = GUI.color;
            GUI.color = Dim;
            GUI.Label(new Rect(card.x + 8f, card.y + 8f, card.width - 16f, 140f), text, sWSmall);
            GUI.color = old;
        }

        /// Fiche de l'objet « d » sur le parchemin, avec en bas le prix (« line1 », rouge si on ne peut pas payer),
        /// une précision (« line2 ») et le bouton « action » (pas de bouton si le texte est vide). Renvoie vrai
        /// quand le bouton est touché.
        bool ShopCard(Rect card, ItemDef d, Actor h, bool compare, string line1, string line2, bool canPay, string action, bool armed = false)
        {
            var inner = InfoBox(card);
            ItemCard(new Rect(inner.x, inner.y, inner.width, inner.height - ShopCardFoot), d, h, compare, FicheBtnW + 6f, false);
            // Bêta 0.13 : petit bouton « Fiche » (la base de l'objet dans l'encyclopédie ; on revient ici en la refermant).
            if (WBtn(new Rect(inner.xMax - FicheBtnW, inner.y - 2f, FicheBtnW, FicheBtnH), "Fiche"))
            {
                OpenEncFromShop("i:" + (d.generated ? d.baseId : d.id));
                return false;
            }
            var old = GUI.color;
            float y = inner.yMax - ShopCardFoot + 6f;
            GUI.color = canPay ? kTitle : kBad;
            GUI.Label(new Rect(inner.x, y, inner.width, 24f), line1, sWRow);
            GUI.color = kDim;
            GUI.Label(new Rect(inner.x, y + 24f, inner.width, 20f), line2, sWLine);
            GUI.color = old;
            if (action.Length == 0) return false;
            return WBtn(new Rect(inner.x, inner.yMax - 48f, inner.width, 48f), action, armed);
        }

        /// Case d'un objet à vendre : image (grisée si ce héros ne peut pas le porter), flèche de comparaison,
        /// prix dessous (rouge si l'or manque). Renvoie vrai quand on la touche.
        bool ShopCellDraw(Rect cr, ItemDef d, Actor h, int price, bool selected)
        {
            Cell(cr, CellState(d, selected, false));
            RarityGlow(cr, d);
            bool wearable = Database.EquipSlot(d.kind) < 0 || Database.CanWear(d, h.cls);
            ItemIcon(cr, d, wearable ? 1f : 0.4f);
            DrawMark(cr, CompareMark(d, h));
            var old = GUI.color;
            GUI.color = g.gold >= price ? Gold : Bad;
            GUI.Label(new Rect(cr.x - 4f, cr.yMax, cr.width + 8f, ShopPriceH), PriceText(price), sWSmallC);
            GUI.color = old;
            return Tap(new Rect(cr.x, cr.y, cr.width, cr.height + ShopPriceH));
        }

        static bool BagUsable(ItemDef d, int filter)
        {
            switch (filter)
            {
                case FilterEquip: return Database.EquipSlot(d.kind) >= 0;
                case FilterUnid: return d.unid;
                case FilterEnchant: return d.generated && !d.unid && d.propCount > 0;
                case FilterImprint: return Database.CanImprint(d);
                default: return d.kind != ItemKind.Quest && d.kind != ItemKind.Key;
            }
        }

        /// Grille du sac (8 x 4 cases) dans « area ». Les objets que « filter » n'accepte pas sont grisés et ne
        /// répondent pas. Renvoie l'identifiant de l'objet touché, ou "".
        string BagGrid(Rect area, int filter, string selected, Actor h)
        {
            bagIds.Clear();
            foreach (var kv in g.inv)
                if (kv.Value > 0 && Database.Item(kv.Key) != null) bagIds.Add(kv.Key);
            float cell = Mathf.Floor(Mathf.Min((area.width - BagGap * (BagCols - 1)) / BagCols, (area.height - BagGap * (BagRows - 1)) / BagRows));
            cell = Mathf.Clamp(cell, 36f, 92f);
            string tapped = "";
            for (int i = 0; i < BagCols * BagRows; i++)
            {
                var cr = new Rect(area.x + (i % BagCols) * (cell + BagGap), area.y + (i / BagCols) * (cell + BagGap), cell, cell);
                if (i >= bagIds.Count)
                {
                    Cell(cr, 0);
                    continue;
                }
                var d = Database.Item(bagIds[i]);
                bool ok = BagUsable(d, filter);
                Cell(cr, CellState(ok ? d : null, ok && bagIds[i] == selected, false));
                if (ok) RarityGlow(cr, d);
                ItemIcon(cr, d, ok ? 1f : 0.3f);
                if (ok && filter == FilterSell) DrawMark(cr, CompareMark(d, h));
                int n = g.Count(bagIds[i]);
                if (n > 1) Shadow(new Rect(cr.x, cr.y, cr.width - 7f, cr.height - 5f), Qty[Mathf.Min(n, Qty.Length - 1)], sQty);
                if (ok && Tap(cr)) tapped = bagIds[i];
            }
            return tapped;
        }

        /// Fragments de récupération du groupe : un losange et le compte.
        void ShardLine(Rect r)
        {
            Tint(texDiamond, new Rect(r.x + 2f, r.center.y - 8f, 16f, 16f), new Color(0.75f, 0.85f, 1f));
            var old = GUI.color;
            GUI.color = Cream;
            GUI.Label(new Rect(r.x + 24f, r.y, r.width - 24f, r.height), tShards.Of(null, g.shards, "Fragments : ", "", ""), sWLine);
            GUI.color = old;
        }

        // ------------------------------------------------------------------ la fenêtre

        void DrawShop()
        {
            if (shopNpc == null || g.party.Count == 0) { CloseOverlay(); return; }
            Panel(full, new Color(0.01f, 0.02f, 0.04f, MenuDark));
            Rect a = Frame(new Rect(6f, 4f, vw - 12f, VH - 8f));
            var old = GUI.color;
            shopHero = Mathf.Clamp(shopHero, 0, g.party.Count - 1);
            if (!ShopHasTab(shopTab)) shopTab = ShopSell;      // la vitrine vient d'être vidée : il reste la vente
            bool close = CloseBtn(new Rect(a.xMax - 48f, a.y, 48f, 48f));

            // --- À droite : l'or du groupe, puis les médaillons (le héros choisi sert aux comparaisons et aux services).
            float right = a.xMax - 58f;
            GoldLine(new Rect(right - 118f, a.y + 10f, 118f, 28f));
            right -= 126f;
            int n = Mathf.Min(3, g.party.Count);
            right -= n * 50f;
            for (int i = 0; i < n; i++)
            {
                var p = g.party[i];
                var mr = new Rect(right + i * 50f, a.y - 2f, 46f, 46f * MedalAspect);
                Medal(mr, p, i == shopHero, p.dead);
                if (Tap(mr) && i != shopHero)
                {
                    // Un autre héros : son équipement n'est pas le même, on repart de zéro dans les services.
                    shopHero = i;
                    if (shopTab == ShopServices) ShopClear();
                }
            }
            right -= 8f;

            // --- Onglets, puis le nom de la boutique s'il reste de la place.
            float tw = Mathf.Min(150f, (right - a.x) / 3f - 4f);
            sWTab.fontSize = tw < 132f ? 14 : 17;
            float tx = a.x;
            for (int i = 0; i < ShopTabs.Length; i++)
            {
                if (!ShopHasTab(i)) continue;
                var tr = new Rect(tx, a.y + 2f, tw, TopRowH - 6f);
                if (TabBtn(tr, ShopTabs[i], i == shopTab) && i != shopTab)
                {
                    shopTab = i;
                    g.Sfx(Feel.SfxUiTab, null);
                    ShopClear();
                    ResetList();
                }
                tx += tw + 4f;
            }
            float room = right - tx - 12f;
            if (room > 170f)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(tx + 12f, a.y + 8f, room, 28f), shopNpc.shopTitle, sWLine);
                GUI.color = old;
            }
            Rule(new Rect(a.x, a.y + TopRowH, a.width, 10f), false);

            var body = new Rect(a.x, a.y + TopRowH + 12f, a.width, a.height - TopRowH - 12f);
            if (!close)
            {
                switch (shopTab)
                {
                    case ShopBuy: DrawShopBuy(body); break;
                    case ShopServices: DrawShopServices(body); break;
                    default: DrawShopSell(body); break;
                }
            }
            GUI.color = old;
            if (close) CloseOverlay();
        }

        // ------------------------------------------------------------------ acheter

        /// Onglet Acheter : les objets de base du marchand, puis ses trouvailles magiques (elles changent à chaque
        /// retour). Une case = une image et un prix ; tout le détail est dans la fiche de l'objet touché.
        void DrawShopBuy(Rect body)
        {
            Rect left, card;
            ShopSplit(body, out left, out card);
            var h = g.party[shopHero];
            var old = GUI.color;
            var stockList = g.StockOf(shopNpc.id);

            BeginList(left);
            float lw = left.width - 8f;
            int cols = Mathf.Max(3, Mathf.FloorToInt((lw + BagGap) / (ShopCell + BagGap)));
            float cell = Mathf.Clamp(Mathf.Floor((lw - BagGap * (cols - 1)) / cols), 44f, 96f);
            float pitchY = cell + ShopPriceH + 8f;
            float y = 0f;
            string tapped = "";
            bool tappedStock = false;

            int shown = 0;
            var basics = shopNpc.shop;
            if (basics != null)
            {
                for (int i = 0; i < basics.Length; i++)
                {
                    var d = Database.Item(basics[i]);
                    if (d == null) continue;
                    var cr = new Rect((shown % cols) * (cell + BagGap), y + (shown / cols) * pitchY, cell, cell);
                    if (ShopCellDraw(cr, d, h, d.price, !shopSelStock && shopSel == d.id))
                    {
                        tapped = d.id;
                        tappedStock = false;
                    }
                    shown++;
                }
            }
            if (shown > 0) y += ((shown + cols - 1) / cols) * pitchY;

            if (stockList != null && stockList.Count > 0)
            {
                GUI.color = Dim;
                GUI.Label(new Rect(2f, y, lw - 4f, 22f), "Trouvailles (elles changent à chaque retour)", sWLine);
                GUI.color = old;
                y += 28f;
                int m = 0;
                for (int i = 0; i < stockList.Count; i++)
                {
                    var d = Database.Item(stockList[i]);
                    if (d == null) continue;
                    var cr = new Rect((m % cols) * (cell + BagGap), y + (m / cols) * pitchY, cell, cell);
                    if (ShopCellDraw(cr, d, h, Database.ShopPrice(d), shopSelStock && shopSel == d.id))
                    {
                        tapped = d.id;
                        tappedStock = true;
                    }
                    m++;
                }
                y += ((m + cols - 1) / cols) * pitchY;
            }
            EndList(y);
            if (tapped.Length > 0)
            {
                shopSel = tapped;
                shopSelStock = tappedStock;
            }

            // --- La fiche de l'objet choisi, et le bouton d'achat.
            var sel = Database.Item(shopSel);
            if (sel != null && shopSelStock && (stockList == null || !stockList.Contains(shopSel))) sel = null;
            if (sel == null)
            {
                shopSel = "";
                ShopHint(card, "Touche un objet pour voir sa fiche. La flèche verte ou rouge le compare à ce que porte le héros choisi en haut.");
                return;
            }
            int price = shopSelStock ? Database.ShopPrice(sel) : sel.price;
            int owned = sel.generated ? 0 : g.Count(sel.id);
            string more = owned > 0 ? "Dans le sac : " + owned : "";
            if (ShopCard(card, sel, h, true, PriceText(price), more, g.gold >= price, "Acheter"))
            {
                if (!shopSelStock) g.Buy(sel.id);
                else if (g.BuyStock(shopNpc.id, sel.id)) shopSel = "";
            }
        }

        // ------------------------------------------------------------------ vendre

        /// Onglet Vendre (chez tous les marchands) : le sac à gauche, la fiche et le bouton à droite. En bas :
        /// vendre d'un coup l'équipement commun (deux touchers), et racheter le dernier objet vendu.
        void DrawShopSell(Rect body)
        {
            Rect left, card;
            ShopSplit(body, out left, out card);
            var h = g.party[shopHero];
            string tapped = BagGrid(new Rect(left.x, left.y, left.width, left.height - ShopFootH - 10f), FilterSell, shopSel, h);
            if (tapped.Length > 0)
            {
                shopSel = tapped;
                shopArmed = false;
                shopLegArmed = false;
            }

            float bw = (left.width - 10f) * 0.5f;
            var b1 = new Rect(left.x, left.yMax - ShopFootH, bw, ShopFootH);
            var b2 = new Rect(b1.xMax + 10f, b1.y, bw, ShopFootH);
            if (WBtn(b1, shopArmed ? "Confirmer ?" : "Vendre les communs", shopArmed))
            {
                if (shopArmed) g.SellCommons();
                shopArmed = !shopArmed;
            }
            var back = Database.Item(g.buybackId);
            if (back != null && WBtn(b2, "Racheter"))
            {
                g.Buyback();
                shopArmed = false;
            }

            if (shopSel.Length > 0 && g.Count(shopSel) <= 0) shopSel = "";
            var sel = Database.Item(shopSel);
            if (sel == null)
            {
                ShopHint(card, back != null
                    ? "Dernier objet vendu : " + back.name + ". « Racheter » te le rend pour " + g.buybackPrice + " or."
                    : "Touche un objet du sac pour le vendre.");
                return;
            }
            int price = Game.SellPrice(sel);
            int count = g.Count(sel.id);
            // Bêta 0.13 : vendre un légendaire demande un 2e toucher (le démonter chez Bram garde son aspect).
            bool legend = Database.IsLegend(sel);
            string more = legend ? (shopLegArmed ? "Démonte-le chez Bram pour garder son aspect." : "Légendaire : le vendre perd son aspect.")
                : (count > 1 ? "Un à la fois (il en reste " + count + ")" : "");
            if (ShopCard(card, sel, h, true, "Vente : " + PriceText(price), more, true, legend && shopLegArmed ? "Vendre un légendaire ?" : "Vendre", legend && shopLegArmed))
            {
                if (legend && !shopLegArmed) shopLegArmed = true;
                else
                {
                    g.Sell(sel.id);
                    shopLegArmed = false;
                }
                shopArmed = false;
            }
        }

        // ------------------------------------------------------------------ services

        void DrawShopServices(Rect body)
        {
            var sv = shopNpc.services;
            if (sv == null || sv.Length == 0) return;
            shopSv = Mathf.Clamp(shopSv, 0, sv.Length - 1);
            float top = 0f;
            if (sv.Length > 1)
            {
                // Plusieurs services chez le même marchand : un bouton par service, celui qui est ouvert reste allumé.
                for (int i = 0; i < sv.Length; i++)
                {
                    var r = new Rect(body.x + i * 176f, body.y, 168f, 40f);
                    if (WBtn(r, Database.ServiceNames[Mathf.Clamp(sv[i], 0, Database.ServiceNames.Length - 1)], i == shopSv) && i != shopSv)
                    {
                        shopSv = i;
                        ShopClear();
                    }
                }
                top = 50f;
            }
            var area = new Rect(body.x, body.y + top, body.width, body.height - top);
            switch (sv[shopSv])
            {
                case Database.SvUpgrade: DrawSvUpgrade(area); break;
                case Database.SvSalvage: DrawSvSalvage(area); break;
                case Database.SvIdentify: DrawSvIdentify(area); break;
                case Database.SvEnchant: DrawSvEnchant(area); break;
                case Database.SvImprint: DrawSvImprint(area); break;
                default: DrawSvGamble(area); break;
            }
        }

        /// Rangée des emplacements portés par « h » (8 depuis la bêta 0.14). Renvoie l'emplacement touché (s'il porte quelque chose), ou -1.
        int WornRow(Rect row, Actor h, int selected, out float cell)
        {
            cell = Mathf.Clamp((row.width - BagGap * (Database.EquipSlots - 1)) / Database.EquipSlots, 40f, 88f);
            int tapped = -1;
            for (int slot = 0; slot < Database.EquipSlots; slot++)
            {
                var er = new Rect(row.x + slot * (cell + BagGap), row.y, cell, cell);
                EquipCell(er, h, slot, slot == selected);
                if (Tap(er) && !string.IsNullOrEmpty(h.gear[slot])) tapped = slot;
            }
            return tapped;
        }

        /// Bram, « Améliorer » : on touche un objet porté ; la fiche dit le cran suivant, le prix (les fragments
        /// en paient une part) et le risque. Un échec coûte l'or, jamais l'objet.
        void DrawSvUpgrade(Rect area)
        {
            Rect left, card;
            ShopSplit(area, out left, out card);
            var h = g.party[shopHero];
            var old = GUI.color;
            BuildCharTexts(h);
            GUI.color = Dim;
            GUI.Label(new Rect(left.x, left.y, left.width * 0.6f, 24f), chWorn, sWLine);
            GUI.color = old;
            ShardLine(new Rect(left.x + left.width * 0.6f, left.y, left.width * 0.4f, 24f));
            float cell;
            int tapped = WornRow(new Rect(left.x, left.y + 32f, left.width, 90f), h, shopSlot, out cell);
            if (tapped >= 0)
            {
                shopSlot = tapped;
                shopNote = "";
            }
            if (shopNote.Length > 0)
            {
                GUI.color = shopNoteGood ? Good : Bad;
                GUI.Label(new Rect(left.x, left.y + 44f + cell, left.width, 26f), shopNote, sWRow);
                GUI.color = old;
            }

            var d = shopSlot >= 0 && shopSlot < h.gear.Length ? Database.Item(h.gear[shopSlot]) : null;
            if (d == null)
            {
                shopSlot = -1;
                ShopHint(card, "Touche un objet porté. Bram renforce ses bonus de base, jusqu'à +5. À partir de +3, la trempe peut rater : l'or est perdu, pas l'objet.");
                return;
            }
            int cost, used;
            if (!g.UpgradeQuote(d, out cost, out used))
            {
                ShopCard(card, d, h, false, "Déjà au plus haut (+" + Database.MaxPlus + ")", "", true, "");
                return;
            }
            float fail = Database.UpgradeFail[Mathf.Clamp(d.plus, 0, Database.UpgradeFail.Length - 1)];
            string line1 = PriceText(cost) + (used > 0 ? " et " + used + (used > 1 ? " fragments" : " fragment") : "");
            string line2 = "Passe à +" + (d.plus + 1) + (fail > 0f ? " · réussite " + Mathf.RoundToInt((1f - fail) * 100f) + " %" : " · réussite assurée");
            if (ShopCard(card, d, h, false, line1, line2, g.gold >= cost, "Améliorer"))
            {
                int res = g.Upgrade(h, shopSlot);
                shopNoteGood = res == 1;
                shopNote = res == 1 ? "Réussi." : (res == 2 ? "Raté : l'objet est intact." : "");
            }
        }

        /// Bram, « Démonter » : un objet d'équipement du sac disparaît et rend des fragments. Un objet magique
        /// ou mieux (ou déjà amélioré) demande un second toucher.
        void DrawSvSalvage(Rect area)
        {
            Rect left, card;
            ShopSplit(area, out left, out card);
            var h = g.party[shopHero];
            ShardLine(new Rect(left.x, left.y, left.width, 24f));
            string tapped = BagGrid(new Rect(left.x, left.y + 30f, left.width, left.height - 30f), FilterEquip, shopSel, h);
            if (tapped.Length > 0)
            {
                shopSel = tapped;
                shopArmed = false;
            }
            if (shopSel.Length > 0 && g.Count(shopSel) <= 0) shopSel = "";
            var sel = Database.Item(shopSel);
            if (sel == null || Database.EquipSlot(sel.kind) < 0)
            {
                ShopHint(card, "Touche un objet d'équipement du sac. Démonté, il rend des fragments ; chacun retire " + Database.ShardGold + " or du prix d'une amélioration.");
                return;
            }
            int n = Database.SalvageYield(sel);
            bool precious = sel.rarity > Database.RarCommon || sel.plus > 0;
            // Bêta 0.13 : un légendaire démonté laisse son aspect au recueil.
            string after = Database.IsLegend(sel) ? "L'objet est détruit. Son aspect entre au recueil." : "L'objet est détruit.";
            if (ShopCard(card, sel, h, false, "+" + n + (n > 1 ? " fragments" : " fragment"), after, true, shopArmed ? "Confirmer ?" : "Démonter", shopArmed))
            {
                if (precious && !shopArmed) shopArmed = true;
                else
                {
                    g.Salvage(sel.id);
                    shopArmed = false;
                }
            }
        }

        /// Aubin, « Identifier » : les objets cachés du sac, un par un ou tous d'un coup.
        void DrawSvIdentify(Rect area)
        {
            Rect left, card;
            ShopSplit(area, out left, out card);
            var h = g.party[shopHero];
            string tapped = BagGrid(new Rect(left.x, left.y, left.width, left.height - ShopFootH - 10f), FilterUnid, shopSel, h);
            if (tapped.Length > 0) shopSel = tapped;
            int all = g.IdentifyAllPrice();
            if (all > 0 && WBtn(new Rect(left.x, left.yMax - ShopFootH, Mathf.Min(360f, left.width), ShopFootH), "Tout identifier (" + all + " or)"))
            {
                g.IdentifyAll();
                return;
            }
            if (shopSel.Length > 0 && g.Count(shopSel) <= 0) shopSel = "";
            var sel = Database.Item(shopSel);
            if (sel == null)
            {
                ShopHint(card, all > 0 ? "Touche un objet non identifié : Aubin révèle ses propriétés." : "Rien à identifier dans le sac. Les objets rares tombent non identifiés.");
                return;
            }
            if (!sel.unid)
            {
                // Il vient d'être révélé : on le laisse à l'écran, pour lire ce qu'on a gagné.
                ShopCard(card, sel, h, true, "Identifié", "", true, "");
                return;
            }
            int price = Database.IdentifyPrice(sel);
            if (ShopCard(card, sel, h, false, PriceText(price), "Aubin révèle ses propriétés.", g.gold >= price, "Identifier"))
                g.IdentifyItem(sel.id, false);
        }

        /// Aubin, « Enchanter » : on touche un objet magique ou rare (porté ou dans le sac), puis la propriété à
        /// remplacer. On paie, et on choisit entre l'ancienne propriété et deux tirages. Ensuite, sur cet objet,
        /// seule cette propriété peut encore changer.
        void DrawSvEnchant(Rect area)
        {
            Rect left, card;
            ShopSplit(area, out left, out card);
            var h = g.party[shopHero];
            var old = GUI.color;
            bool pending = g.EnchantPending;
            float cell;
            int worn = WornRow(new Rect(left.x, left.y, left.width, 90f), h, -1, out cell);
            string tapped = BagGrid(new Rect(left.x, left.y + cell + 14f, left.width, left.height - cell - 14f), FilterEnchant, shopSel, h);
            // Tant qu'un choix est attendu, on ne change pas d'objet.
            if (!pending)
            {
                if (worn >= 0) tapped = h.gear[worn];
                if (tapped.Length > 0 && tapped != shopSel)
                {
                    shopSel = tapped;
                    shopProp = -1;
                    shopNote = "";
                }
            }

            var d = Database.Item(shopSel);
            if (d != null && !Holds(shopSel)) d = null;
            if (d == null)
            {
                shopSel = "";
                ShopHint(card, "Touche un objet magique ou rare, porté ou dans le sac. Aubin remplace une de ses propriétés : tu choisis entre l'ancienne et deux nouvelles.");
                return;
            }
            var inner = InfoBox(card);
            float x = inner.x, w = inner.width, y = inner.y;
            GUI.color = kRarity[Database.Rar(d)];
            GUI.Label(new Rect(x, y, w, 26f), d.name, sWName);
            y += 28f;
            if (!d.generated || d.unid || d.propCount == 0)
            {
                GUI.color = kDim;
                GUI.Label(new Rect(x, y, w, 60f), d.unid ? "À identifier d'abord." : "Cet objet n'a aucune propriété magique à remplacer.", sWSmall);
                GUI.color = old;
                return;
            }

            // Textes des propriétés, refaits seulement quand l'objet change (il est refait à chaque enchantement).
            if (!ReferenceEquals(d, propFor))
            {
                propFor = d;
                for (int k = 0; k < propText.Length; k++)
                    propText[k] = k < d.propCount ? Database.PropLabel(d.propKinds[k], d.propVals[k], d.skillId) : "";
            }
            int count = Mathf.Min(d.propCount, propText.Length);
            if (shopProp >= count) shopProp = -1;
            if (pending) shopProp = g.enchProp;
            for (int k = 0; k < count; k++)
            {
                var row = new Rect(x, y, w, PropRowH - 2f);
                bool locked = d.enchSlot >= 0 && d.enchSlot != k;
                if (k == shopProp) Panel(row, new Color(kTitle.r, kTitle.g, kTitle.b, 0.2f));
                Tint(texDiamond, new Rect(x + 4f, row.center.y - 6f, 12f, 12f), locked ? kDim : kMagic);
                GUI.color = locked ? kDim : kMagic;
                GUI.Label(new Rect(x + 22f, y, w - 22f, PropRowH - 2f), propText[k], sWLine);
                GUI.color = old;
                if (!pending && !locked && Tap(row)) shopProp = k;
                y += PropRowH;
            }
            y += 4f;

            if (pending)
            {
                // Le prix est payé : on choisit. Garder l'ancienne est toujours possible.
                GUI.color = kTitle;
                GUI.Label(new Rect(x, y, w, 22f), "Choisis ce que l'objet garde :", sWLine);
                GUI.color = old;
                y += 24f;
                int pick = -2;
                if (WBtn(new Rect(x, y, w, 40f), "Garder l'ancienne")) pick = -1;
                y += 44f;
                for (int i = 0; i < Database.EnchantChoices; i++)
                {
                    if (WBtn(new Rect(x, y, w, 40f), pickText[i])) pick = i;
                    y += 44f;
                }
                if (pick >= -1)
                {
                    g.EnchantPick(pick);
                    shopProp = -1;
                }
                return;
            }

            int price = Database.EnchantPrice(d);
            float by = inner.yMax - 48f;
            GUI.color = g.gold >= price ? kTitle : kBad;
            GUI.Label(new Rect(x, by - 46f, w, 24f), PriceText(price), sWRow);
            GUI.color = kDim;
            GUI.Label(new Rect(x, by - 24f, w, 20f), d.enchSlot >= 0 ? "Seule cette propriété peut encore changer." : (shopProp >= 0 ? "Ensuite, elle seule pourra changer." : "Touche la propriété à remplacer."), sWLine);
            GUI.color = old;
            if (shopProp < 0 && d.enchSlot >= 0) shopProp = d.enchSlot;
            if (shopProp >= 0 && WBtn(new Rect(x, by, w, 48f), "Ré-enchanter") && g.EnchantStart(d.id, shopProp))
            {
                for (int i = 0; i < Database.EnchantChoices; i++)
                    pickText[i] = Database.PropLabel(g.enchKinds[i], g.enchVals[i], g.enchSkills[i]);
            }
        }

        /// « 60 % magique, 33 % rare, 7 % légendaire » : lu dans la table du Colporteur, une fois.
        static string gambleOdds;
        static string GambleOdds
        {
            get
            {
                if (gambleOdds == null)
                {
                    var t = Database.RarityGamble;
                    gambleOdds = Database.EncPct(t[Database.RarMagic]) + " magique, " + Database.EncPct(t[Database.RarRare]) + " rare, " + Database.EncPct(t[Database.RarLegend]) + " légendaire";
                }
                return gambleOdds;
            }
        }

        /// Aubin, « Aspects » (bêta 0.13) : on touche un objet rare identifié ou un légendaire généré (porté ou
        /// dans le sac), puis un aspect du recueil qui va sur cet emplacement. La copie est imprimée à 85 % de
        /// la qualité du recueil, contre de l'or et 10 fragments ; l'objet devient orange et prend le nom
        /// « base + suffixe ». Le recueil lui-même se consulte dans l'encyclopédie (bouton « Recueil »).
        void DrawSvImprint(Rect area)
        {
            Rect left, card;
            ShopSplit(area, out left, out card);
            var h = g.party[shopHero];
            var old = GUI.color;
            ShardLine(new Rect(left.x, left.y, left.width * 0.5f, 24f));
            if (WBtn(new Rect(left.xMax - 150f, left.y - 4f, 150f, 32f), "Recueil"))
            {
                OpenEncFromShop("a:");
                return;
            }
            float cell;
            int worn = WornRow(new Rect(left.x, left.y + 34f, left.width, 90f), h, -1, out cell);
            string tapped = BagGrid(new Rect(left.x, left.y + 34f + cell + 14f, left.width, left.height - cell - 48f), FilterImprint, shopSel, h);
            if (worn >= 0) tapped = h.gear[worn];
            if (tapped.Length > 0 && tapped != shopSel)
            {
                shopSel = tapped;
                shopAsp = "";
            }

            var d = Database.Item(shopSel);
            if (d != null && !Holds(shopSel)) d = null;
            if (d == null)
            {
                shopSel = "";
                ShopHint(card, g.codex.Count == 0
                    ? "Le recueil est vide. Démonte un légendaire chez Bram : son aspect y entre, et Aubin pourra le recopier."
                    : "Touche un objet rare ou légendaire, porté ou dans le sac. Aubin y imprime un aspect du recueil (" + Mathf.RoundToInt(Database.ImprintShare * 100f) + " % de sa qualité) : l'objet devient légendaire.");
                return;
            }
            var inner = InfoBox(card);
            float x = inner.x, w = inner.width, y = inner.y;
            int slot = Database.EquipSlot(d.kind);
            GUI.color = kRarity[Database.Rar(d)];
            GUI.Label(new Rect(x, y, w, 26f), d.name, sWName);
            y += 26f;
            GUI.color = kDim;
            GUI.Label(new Rect(x, y, w, 20f), d.aspectName.Length > 0 ? "Porte : " + d.aspectName : d.typeName + " · niv. " + Mathf.Max(1, d.ilvl), sWLine);
            y += 24f;
            GUI.color = old;
            if (!Database.CanImprint(d))
            {
                // L'objet lui-même ne convient pas (objet nommé, pas identifié, simple magique…).
                GUI.color = kBad;
                GUI.Label(new Rect(x, y, w, 60f), g.ImprintRefusal(d, null), sWSmall);
                GUI.color = old;
                return;
            }

            // --- Le recueil : les aspects qui vont sur cet emplacement se touchent, les autres sont grisés avec la raison.
            const float foot = 108f;
            var la = new Rect(x, y, w, Mathf.Max(AspRowH, inner.yMax - foot - y));
            BeginList(la);
            float lw = la.width - 8f, ly = 0f;
            string pick = "";
            int shown = 0;
            for (int i = 0; i < Database.Aspects.Count; i++)
            {
                var a = Database.Aspects[i];
                int q = g.CodexQ(a.id);
                if (q < 0) continue;
                shown++;
                bool fits = Database.AspectFits(a, slot) && d.aspectId != a.id;
                var row = new Rect(0f, ly, lw, AspRowH - 4f);
                if (a.id == shopAsp) Panel(row, new Color(kTitle.r, kTitle.g, kTitle.b, 0.2f));
                AspectIcon(new Rect(4f, ly + 4f, 32f, 32f), a, fits ? 2 : 1);
                GUI.color = fits ? kRarity[Database.RarLegend] : kDim;
                GUI.Label(new Rect(42f, ly, lw - 46f, 20f), a.name, sWLine);
                GUI.color = kDim;
                string sub = fits
                    ? AspectOwner(a) + " · imprimé : " + Database.AspectValueText(a, Database.AspectValue(a, Database.ImprintQuality(q)))
                    : (d.aspectId == a.id ? "Déjà sur cet objet" : Database.AspectCatNames[(int)a.cat] + " : seulement " + Database.AspectSlotText[(int)a.cat]);
                GUI.Label(new Rect(42f, ly + 19f, lw - 46f, 20f), sub, sWLine);
                GUI.color = old;
                if (fits && Tap(row)) pick = a.id;
                ly += AspRowH;
            }
            if (shown == 0)
            {
                GUI.color = kDim;
                GUI.Label(new Rect(2f, 0f, lw - 4f, 80f), "Le recueil est vide. Démonte un légendaire chez Bram pour y ajouter son aspect.", sWSmall);
                GUI.color = old;
                ly = 84f;
            }
            EndList(ly);
            if (pick.Length > 0) shopAsp = pick;

            // --- Aperçu et bouton.
            var chosen = Database.Aspect(shopAsp);
            if (chosen != null && (g.CodexQ(chosen.id) < 0 || !Database.AspectFits(chosen, slot))) chosen = null;
            float by = inner.yMax - 48f;
            if (chosen == null)
            {
                shopAsp = "";
                GUI.color = kDim;
                GUI.Label(new Rect(x, by - 50f, w, 44f), shown > 0 ? "Touche l'aspect à imprimer sur cet objet." : "", sWSmall);
                GUI.color = old;
                return;
            }
            var baseDef = Database.Item(d.baseId);
            int printQ = Database.ImprintQuality(g.CodexQ(chosen.id));
            int price = Database.ImprintPrice(d);
            string no = g.ImprintRefusal(d, chosen);
            GUI.color = no.Length > 0 ? kBad : kRarity[Database.RarLegend];
            GUI.Label(new Rect(x, by - 54f, w, 48f), no.Length > 0 ? no
                : (baseDef != null ? Database.LegendName(baseDef, chosen) : d.name) + " : " + Database.AspectValueText(chosen, Database.AspectValue(chosen, printQ)) + " (qualité " + printQ + ")", sWSmall);
            GUI.color = old;
            // Chapitre 1 : avec le Jeton d'Aubin, l'impression est offerte.
            string label = g.FreeImprint ? "Imprimer (offert : Jeton d'Aubin)" : "Imprimer (" + price + " or · " + Database.ImprintShards + " fragments)";
            if (no.Length == 0 && WBtn(new Rect(x, by, w, 48f), label))
            {
                if (g.Imprint(d.id, chosen.id)) shopAsp = "";
            }
        }

        /// Vrai si l'objet « id » est dans le sac ou porté par un héros du groupe.
        bool Holds(string id)
        {
            if (g.Count(id) > 0) return true;
            var party = g.party;
            for (int i = 0; i < party.Count; i++)
            {
                var gear = party[i].gear;
                for (int k = 0; k < gear.Length; k++)
                    if (gear[k] == id) return true;
            }
            return false;
        }

        /// Le Colporteur, « Sacs fermés » : on choisit un emplacement, on paie, et le sac s'ouvre sur un objet
        /// qu'on ne connaît pas (magique le plus souvent, rare une fois sur trois, parfois unique).
        void DrawSvGamble(Rect area)
        {
            Rect left, card;
            ShopSplit(area, out left, out card);
            var h = g.party[shopHero];
            var old = GUI.color;
            var lead = g.Leader;
            int lv = lead != null ? lead.level : 1;
            const int cols = 4;                 // 7 types de sac (bêta 0.14 : amulette et anneau) : 4 + 3
            const float nameH = 20f;
            float cell = Mathf.Clamp(Mathf.Min((left.width - BagGap * 2f * (cols - 1)) / cols, (left.height - 2f * (nameH + ShopPriceH + 14f)) / 2f), 52f, 124f);
            float pitchX = cell + BagGap * 2f, pitchY = cell + nameH + ShopPriceH + 14f;
            for (int slot = 0; slot < Database.EquipTypes; slot++)
            {
                var cr = new Rect(left.x + (slot % cols) * pitchX, left.y + (slot / cols) * pitchY, cell, cell);
                int price = Database.GamblePrice(slot, lv);
                Cell(cr, slot == shopSlot ? 1 : 0);
                if (uiSil[slot] != null) Tint(uiSil[slot], Scaled(cr, 0.6f), new Color(1f, 1f, 1f, 0.8f));
                // Le point d'interrogation dit l'essentiel : on ne sait pas ce qu'il y a dedans.
                Shadow(new Rect(cr.xMax - 30f, cr.y + 2f, 28f, 28f), "?", sDiscBig);
                GUI.color = slot == shopSlot ? Gold : Cream;
                GUI.Label(new Rect(cr.x - 8f, cr.yMax + 2f, cr.width + 16f, nameH), Database.EquipTypeNames[slot], sWSmallC);
                GUI.color = g.gold >= price ? Gold : Bad;
                GUI.Label(new Rect(cr.x - 8f, cr.yMax + 2f + nameH, cr.width + 16f, ShopPriceH), PriceText(price), sWSmallC);
                GUI.color = old;
                if (Tap(new Rect(cr.x, cr.y, cr.width, cr.height + nameH + ShopPriceH)))
                {
                    shopSlot = slot;
                    shopGot = "";
                }
            }

            if (shopSlot < 0 || shopSlot >= Database.EquipTypes)
            {
                shopSlot = -1;
                ShopHint(card, "Choisis un sac. Le Colporteur ne sait pas ce qu'il contient : " + GambleOdds + ".");
                return;
            }
            int cost = Database.GamblePrice(shopSlot, lv);
            var got = Database.Item(shopGot);
            bool open;
            if (got != null)
                open = ShopCard(card, got, h, true, PriceText(cost), "Il est dans ton sac.", g.gold >= cost, "Ouvrir un autre sac");
            else
            {
                var inner = InfoBox(card);
                GUI.color = kTitle;
                GUI.Label(new Rect(inner.x, inner.y, inner.width, 26f), "Sac fermé : " + Database.EquipTypeNames[shopSlot], sWName);
                GUI.color = kText;
                GUI.Label(new Rect(inner.x, inner.y + 34f, inner.width, 90f), "« Je ne l'ai pas ouvert. Toi non plus, tant que tu n'as pas payé. »", sWSmall);
                GUI.color = g.gold >= cost ? kTitle : kBad;
                GUI.Label(new Rect(inner.x, inner.yMax - ShopCardFoot + 6f, inner.width, 24f), PriceText(cost), sWRow);
                GUI.color = old;
                open = WBtn(new Rect(inner.x, inner.yMax - 48f, inner.width, 48f), "Ouvrir le sac");
            }
            if (open)
            {
                var it = g.Gamble(shopSlot);
                if (it != null)
                {
                    shopGot = it.id;
                    if (it.rarity >= Database.RarRare) ToastGold("Dans le sac : " + it.name + " !", Database.LootToast);
                    else Toast("Dans le sac : " + it.name);
                }
            }
        }
    }
}

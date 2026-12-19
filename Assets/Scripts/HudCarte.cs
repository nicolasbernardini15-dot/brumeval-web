using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Bêta 0.15f : la grande carte (specs/retours-0.15c.md, R3, et le bouton « Où aller ? » de R5).
    /// Toucher la mini-carte (en haut à droite), appuyer sur M, ou toucher « Où aller ? » dans le journal de la quête
    /// principale ouvre la carte de la zone en grand : la carte peinte, avec des icônes faciles à lire, une légende
    /// et, au toucher d'une icône, une fiche (qui c'est, ce que la quête rapporte, où mène la sortie).
    /// Ce qu'elle montre : les PNJ de la zone (marchands, auberge et coffre, portails, donneurs de quêtes avec les
    /// marqueurs de la 0.15e), les sorties (avec le nom de la carte où elles mènent), les objets à toucher, les
    /// boss et les élites (comme la mini-carte), le groupe, et l'objectif de la quête principale (losange doré).
    /// Le centre de l'écran appartient à l'action : la carte est une fenêtre à part, qui met le jeu en pause.
    public partial class Hud
    {
        // --- Réglages
        const float MapPinR = 11f;                  // rayon d'une icône de PNJ ou de sortie
        const float MapTapR = 24f;                  // zone de toucher autour d'une icône (au doigt)
        const float MapLegendMinW = 190f, MapLegendMaxW = 250f;
        const float MapRow = 25f;                   // une ligne de légende
        static readonly Color MapExit = new Color(0.4f, 1f, 0.5f);
        static readonly Color MapShop = new Color(0.55f, 0.85f, 0.5f);
        static readonly Color MapInn = new Color(1f, 0.62f, 0.3f);
        static readonly Color MapPortal = new Color(0.72f, 0.55f, 1f);
        static readonly Color MapBoss = new Color(1f, 0.3f, 0.9f);
        static readonly Color MapFolk = new Color(0.78f, 0.82f, 0.95f);
        static readonly Color MapInk = new Color(0.1f, 0.08f, 0.05f);

        // Sortes d'icônes touchables
        const int PkNpc = 0, PkExit = 1, PkMob = 2, PkProp = 3, PkChest = 4, PkGoal = 5;

        struct MapPinInfo
        {
            public Vector2 c;                       // centre, en pixels
            public int kind;
            public string key;                      // PNJ : son id ; sortie : la carte visée ; monstre : son nom ; objet : son id
            public int idx;                         // monstre : numéro dans Game.mobs
        }
        readonly List<MapPinInfo> mapPins = new List<MapPinInfo>();
        int mapSelKind = -1;
        string mapSelKey = "";
        bool mapFromQuest;                          // ouverte par « Où aller ? »

        // Sorties de la carte en cours : refaites quand la carte change.
        struct MapExitPin { public Vector2 pos; public string label; public ExitDef def; }
        readonly List<MapExitPin> mapExits = new List<MapExitPin>();
        MapDef mapExitsOf;

        /// Ouvre la grande carte. « fromQuest » : ouverte par « Où aller ? » (la fiche dit l'objectif).
        public void OpenMap(bool fromQuest)
        {
            if (!g.started || World.map == null || mode != Mode.Play && mode != Mode.Menu) return;
            if (mode == Mode.Play && (InDialogue || Time.frameCount == menuClosedFrame)) return;
            g.UpdateObjective();
            mapFromQuest = fromQuest;
            mapSelKind = fromQuest && g.objValid ? PkGoal : -1;
            mapSelKey = "";
            SetMode(Mode.Map);
            g.Sfx(Feel.SfxUiOpen, "ui");
        }

        void BuildMapExits()
        {
            mapExits.Clear();
            mapExitsOf = World.map;
            var m = World.map;
            var sum = new Dictionary<char, Vector3>();
            for (int row = 0; row < m.rows.Length; row++)
            {
                string line = m.rows[row];
                for (int x = 0; x < line.Length; x++)
                {
                    char c = line[x];
                    if (!m.exits.ContainsKey(c)) continue;
                    Vector3 v;
                    sum.TryGetValue(c, out v);
                    sum[c] = new Vector3(v.x + x, v.y + (World.H - 1 - row), v.z + 1f);
                }
            }
            foreach (var kv in sum)
            {
                MapDef to;
                var def = m.exits[kv.Key];
                if (!Database.Maps.TryGetValue(def.map, out to)) continue;
                mapExits.Add(new MapExitPin { pos = new Vector2(kv.Value.x / kv.Value.z, kv.Value.y / kv.Value.z), label = to.name, def = def });
            }
        }

        static Vector2 MapPt(Rect mr, float sc, Vector2 p)
        {
            return new Vector2(mr.x + (p.x + 0.5f) * sc, mr.y + (World.H - 1 - p.y + 0.5f) * sc);
        }

        /// Une icône ronde : un disque de couleur cerclé de noir, avec un signe dedans.
        void MapDisc(Vector2 c, float r, Color fill, string glyph)
        {
            Tint(texDisc, new Rect(c.x - r - 1.5f, c.y - r - 1.5f, 2f * r + 3f, 2f * r + 3f), new Color(0f, 0f, 0f, 0.85f));
            Tint(texDisc, new Rect(c.x - r, c.y - r, 2f * r, 2f * r), fill);
            if (glyph.Length == 0) return;
            var old = GUI.color;
            var oldAlign = sTiny.alignment;
            sTiny.alignment = TextAnchor.MiddleCenter;
            GUI.color = MapInk;
            GUI.Label(new Rect(c.x - r * 1.6f, c.y - r, r * 3.2f, 2f * r), glyph, sTiny);
            sTiny.alignment = oldAlign;
            GUI.color = old;
        }

        void MapExitIcon(Vector2 c, float r, bool open)
        {
            Tint(texDiamond, new Rect(c.x - r - 2f, c.y - r - 2f, 2f * r + 4f, 2f * r + 4f), new Color(0f, 0f, 0f, 0.85f));
            Tint(texDiamond, new Rect(c.x - r, c.y - r, 2f * r, 2f * r), open ? MapExit : new Color(0.55f, 0.58f, 0.62f));
        }

        /// Icône d'un PNJ selon ce qu'il est : quête (marqueur de la 0.15e), sinon son métier.
        void MapNpcIcon(Vector2 c, NpcDef d, string mark, Color markCol, float size)
        {
            if (mark.Length > 0) { MapDisc(c, MapPinR * Mathf.Clamp(0.8f + (size - 0.85f) * 0.5f, 0.8f, 1.15f), markCol, mark); return; }
            if (d.role == "shop") MapDisc(c, MapPinR * 0.85f, MapShop, "M");
            else if (d.role == "inn") MapDisc(c, MapPinR * 0.85f, MapInn, "A");
            else if (d.role == "portal") MapDisc(c, MapPinR * 0.85f, MapPortal, "P");
            else MapDisc(c, MapPinR * 0.55f, MapFolk, "");
        }

        // ------------------------------------------------------------------ la fenêtre

        void DrawBigMap()
        {
            if (World.map == null) { CloseOverlay(); return; }
            if (!ReferenceEquals(mapExitsOf, World.map)) BuildMapExits();
            Panel(full, new Color(0.01f, 0.02f, 0.04f, MenuDark));
            Rect a = Frame(new Rect(6f, 4f, vw - 12f, VH - 8f));
            var old = GUI.color;
            GUI.color = Gold;
            Shadow(new Rect(a.x, a.y, Mathf.Max(60f, a.width - 120f), 44f), World.map.name, sWName);
            GUI.color = old;
            if (CloseBtn(new Rect(a.xMax - 48f, a.y, 48f, 48f))) { CloseOverlay(); return; }
            Rule(new Rect(a.x, a.y + TopRowH, a.width, 10f), true);

            var body = new Rect(a.x, a.y + TopRowH + 14f, a.width, a.height - TopRowH - 14f);
            float legendW = Mathf.Clamp(body.width * 0.24f, MapLegendMinW, MapLegendMaxW);
            var area = new Rect(body.x, body.y, body.width - legendW - 12f, body.height);
            float sc = Mathf.Min(area.width / World.W, area.height / World.H);
            var mr = new Rect(area.x + (area.width - World.W * sc) * 0.5f, area.y + (area.height - World.H * sc) * 0.5f, World.W * sc, World.H * sc);

            // --- La carte : l'image peinte de la zone (déjà en mémoire, c'est celle du jeu), sinon la mini-carte.
            Panel(Grow(mr, 3f), new Color(0f, 0f, 0f, 0.7f));
            var paint = Art.Texture("carte_" + World.map.id);
            GUI.DrawTexture(mr, paint != null ? paint : World.MiniMap);
            Panel(mr, new Color(0f, 0f, 0f, 0.12f));       // un voile léger : les icônes ressortent

            mapPins.Clear();
            var props = g.props;
            for (int i = 0; i < props.Count; i++)
            {
                var pr = props[i];
                if (pr == null || !pr.shown || pr.def == null) continue;
                var c = MapPt(mr, sc, pr.Pos);
                Tint(texDisc, new Rect(c.x - 5f, c.y - 5f, 10f, 10f), new Color(0f, 0f, 0f, 0.8f));
                Tint(texDisc, new Rect(c.x - 3.5f, c.y - 3.5f, 7f, 7f), pr.lit ? new Color(1f, 0.8f, 0.4f) : new Color(0.6f, 0.85f, 1f));
                if (pr.def.name.Length > 0) mapPins.Add(new MapPinInfo { c = c, kind = PkProp, key = pr.def.id });
            }
            if (g.chest != null)
            {
                var c = MapPt(mr, sc, g.chest.Pos);
                MapDisc(c, MapPinR * 0.85f, MapInn, "C");
                mapPins.Add(new MapPinInfo { c = c, kind = PkChest, key = "coffre" });
            }
            var mobs = g.mobs;
            for (int i = 0; i < mobs.Count; i++)
            {
                var m = mobs[i];
                if (m == null || m.dead || m.mob == null) continue;
                var c = MapPt(mr, sc, m.Pos);
                if (m.mob.boss)
                {
                    MapDisc(c, MapPinR * 0.9f, MapBoss, "B");
                    mapPins.Add(new MapPinInfo { c = c, kind = PkMob, key = m.mob.name, idx = i });
                }
                else if (m.elite)
                {
                    Tint(texDisc, new Rect(c.x - 5f, c.y - 5f, 10f, 10f), new Color(1f, 0.65f, 0.15f));
                    mapPins.Add(new MapPinInfo { c = c, kind = PkMob, key = m.mob.name, idx = i });
                }
                else Tint(texDisc, new Rect(c.x - 2.5f, c.y - 2.5f, 5f, 5f), new Color(1f, 0.3f, 0.3f, 0.9f));
            }
            for (int i = 0; i < mapExits.Count; i++)
            {
                var e = mapExits[i];
                var c = MapPt(mr, sc, e.pos);
                bool open = string.IsNullOrEmpty(e.def.cond) || g.Cond(e.def.cond);
                MapExitIcon(c, MapPinR * 0.8f, open);
                // Le nom de la carte où mène la sortie, du côté où il y a de la place.
                bool right = c.x < mr.center.x;
                var old2 = GUI.color;
                var oldAlign = sTiny.alignment;
                sTiny.alignment = right ? TextAnchor.MiddleLeft : TextAnchor.MiddleRight;
                GUI.color = open ? Color.white : new Color(1f, 1f, 1f, 0.65f);
                Shadow(right ? new Rect(c.x + MapPinR + 2f, c.y - 11f, 190f, 22f) : new Rect(c.x - MapPinR - 192f, c.y - 11f, 190f, 22f), e.label, sTiny);
                sTiny.alignment = oldAlign;
                GUI.color = old2;
                mapPins.Add(new MapPinInfo { c = c, kind = PkExit, key = e.def.map });
            }
            var npcs = g.npcs;
            for (int i = 0; i < npcs.Count; i++)
            {
                var n = npcs[i];
                string mark;
                Color col;
                float size;
                QuestDef q;
                g.NpcMark(n.def.id, out mark, out col, out size, out q);
                var c = MapPt(mr, sc, n.Pos);
                MapNpcIcon(c, n.def, mark, col, size);
                mapPins.Add(new MapPinInfo { c = c, kind = PkNpc, key = n.def.id });
            }
            var party = g.party;
            for (int i = 0; i < party.Count; i++)
            {
                var h = party[i];
                if (h == null || h.dead || ReferenceEquals(h, g.Leader)) continue;
                var c = MapPt(mr, sc, h.Pos);
                Tint(texDisc, new Rect(c.x - 5.5f, c.y - 5.5f, 11f, 11f), new Color(0f, 0f, 0f, 0.85f));
                Tint(texDisc, new Rect(c.x - 4f, c.y - 4f, 8f, 8f), new Color(0.6f, 0.85f, 1f));
            }
            var L = g.Leader;
            if (L != null)
            {
                var c = MapPt(mr, sc, L.Pos);
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 4f);
                Tint(texRing, new Rect(c.x - 12f - pulse * 3f, c.y - 12f - pulse * 3f, 24f + pulse * 6f, 24f + pulse * 6f), new Color(Gold.r, Gold.g, Gold.b, 0.9f));
                Tint(texDisc, new Rect(c.x - 6.5f, c.y - 6.5f, 13f, 13f), new Color(0f, 0f, 0f, 0.9f));
                Tint(texDisc, new Rect(c.x - 5f, c.y - 5f, 10f, 10f), Color.white);
            }
            // Objectif de la quête principale : un losange doré qui bat (comme sur la mini-carte, en plus grand).
            if (g.objValid)
            {
                var c = MapPt(mr, sc, g.objPos);
                float s = 22f + 5f * Mathf.Sin(Time.unscaledTime * 5f);
                Tint(texDiamond, new Rect(c.x - s * 0.5f - 2f, c.y - s * 0.5f - 2f, s + 4f, s + 4f), new Color(0f, 0f, 0f, 0.85f));
                Tint(texDiamond, new Rect(c.x - s * 0.5f, c.y - s * 0.5f, s, s), Gold);
                mapPins.Add(new MapPinInfo { c = c, kind = PkGoal, key = "objectif" });
            }
            // Sélection : un anneau autour de l'icône touchée.
            for (int i = 0; i < mapPins.Count; i++)
            {
                var p = mapPins[i];
                if (p.kind != mapSelKind || p.key != mapSelKey && mapSelKind != PkGoal) continue;
                Tint(texRing, new Rect(p.c.x - 19f, p.c.y - 19f, 38f, 38f), Color.white);
            }

            // --- Toucher : l'icône du dessus gagne (les dernières dessinées sont les plus visibles).
            for (int i = mapPins.Count - 1; i >= 0; i--)
            {
                var p = mapPins[i];
                if (Tap(new Rect(p.c.x - MapTapR, p.c.y - MapTapR, 2f * MapTapR, 2f * MapTapR)))
                {
                    mapSelKind = p.kind;
                    mapSelKey = p.key;
                    break;
                }
            }

            // --- Colonne de droite : la légende, puis la fiche de ce qu'on a touché.
            var col2 = new Rect(body.xMax - legendW, body.y, legendW, body.height);
            float y = col2.y;
            y = MapLegend(col2, y);
            var info = new Rect(col2.x, y + 6f, col2.width, col2.yMax - y - 6f);
            MapInfo(info);
        }

        float MapLegend(Rect col, float y)
        {
            var old = GUI.color;
            GUI.color = Gold;
            GUI.Label(new Rect(col.x, y, col.width, 26f), "Légende", sWName);
            GUI.color = old;
            y += 30f;
            string[] names = { "Ton groupe", "Marchand", "Auberge, coffre", "Portails", "Quête principale", "Quête secondaire", "Quête à rendre", "Sortie (la carte visée)", "Boss", "Objectif" };
            for (int k = 0; k < names.Length; k++)
            {
                var c = new Vector2(col.x + 14f, y + MapRow * 0.5f);
                switch (k)
                {
                    case 0:
                        Tint(texDisc, new Rect(c.x - 6.5f, c.y - 6.5f, 13f, 13f), new Color(0f, 0f, 0f, 0.9f));
                        Tint(texDisc, new Rect(c.x - 5f, c.y - 5f, 10f, 10f), Color.white);
                        break;
                    case 1: MapDisc(c, 9f, MapShop, "M"); break;
                    case 2: MapDisc(c, 9f, MapInn, "A"); break;
                    case 3: MapDisc(c, 9f, MapPortal, "P"); break;
                    case 4: MapDisc(c, 10f, Game.MarkMain, "!"); break;
                    case 5: MapDisc(c, 8.5f, Game.MarkSide, "!"); break;
                    case 6: MapDisc(c, 9f, Game.MarkMain, "?"); break;
                    case 7: MapExitIcon(c, 8f, true); break;
                    case 8: MapDisc(c, 9f, MapBoss, "B"); break;
                    default:
                        Tint(texDiamond, new Rect(c.x - 9f, c.y - 9f, 18f, 18f), new Color(0f, 0f, 0f, 0.85f));
                        Tint(texDiamond, new Rect(c.x - 7.5f, c.y - 7.5f, 15f, 15f), Gold);
                        break;
                }
                GUI.color = Cream;
                GUI.Label(new Rect(col.x + 32f, y, col.width - 32f, MapRow), names[k], sTiny);
                GUI.color = old;
                y += MapRow;
            }
            return y;
        }

        // ------------------------------------------------------------------ la fiche d'une icône touchée

        static string RoleLine(NpcDef d)
        {
            if (d.role == "shop") return "Boutique : acheter, vendre.";
            if (d.role == "inn") return "Auberge : mercenaires et coffre.";
            if (d.role == "portal") return "Maître des portails.";
            return "Habitant de la zone.";
        }

        void MapInfo(Rect r)
        {
            Box(r, bxDark);
            GUI.BeginGroup(r);
            QBegin(r.width);
            bool gold = false;
            switch (mapSelKind)
            {
                case PkNpc:
                {
                    Npc npc = null;
                    for (int i = 0; i < g.npcs.Count; i++) if (g.npcs[i].def.id == mapSelKey) { npc = g.npcs[i]; break; }
                    if (npc == null) { QAdd("Touche une icône pour en savoir plus.", sWSmall, Dim); break; }
                    QAdd(npc.def.name, sWName, Gold);
                    QAdd(RoleLine(npc.def), sWSmall, Dim);
                    string mark; Color col; float size; QuestDef q;
                    g.NpcMark(npc.def.id, out mark, out col, out size, out q);
                    if (q != null)
                    {
                        QSpace(6f);
                        QAdd(Game.QuestKind(q), sTiny, q.main ? Game.MarkMain : Game.MarkSide);
                        QAdd(q.title, sWRow, Cream);
                        bool offer = mark == "!";
                        bool ready = !offer && g.Turnable(q);
                        QAdd(offer ? "À prendre ici." : (ready ? "À rendre ici." : "En cours : " + g.StepNow(q)), sWSmall, ready ? Gold : Cream);
                        QSpace(4f);
                        if (offer || ready) QReward(q);
                        gold = q.main;
                    }
                    break;
                }
                case PkExit:
                {
                    MapDef to;
                    MapExitPin pin = default(MapExitPin);
                    bool found = false;
                    for (int i = 0; i < mapExits.Count; i++) if (mapExits[i].def.map == mapSelKey) { pin = mapExits[i]; found = true; break; }
                    if (!found || !Database.Maps.TryGetValue(mapSelKey, out to)) { QAdd("Touche une icône pour en savoir plus.", sWSmall, Dim); break; }
                    QAdd(to.name, sWName, Gold);
                    QAdd("Sortie vers cette zone.", sWSmall, Dim);
                    QAdd("Niveau de la zone : " + to.level, sWSmall, Cream);
                    bool open = string.IsNullOrEmpty(pin.def.cond) || g.Cond(pin.def.cond);
                    if (!open)
                    {
                        QSpace(6f);
                        string hint = g.GateHint(pin.def.cond);
                        QAdd("Fermée. " + (hint.Length > 0 ? hint : pin.def.lockMsg), sWSmall, Gold);
                    }
                    break;
                }
                case PkMob:
                {
                    Actor m = null;
                    for (int i = 0; i < g.mobs.Count; i++) if (g.mobs[i] != null && g.mobs[i].mob != null && g.mobs[i].mob.name == mapSelKey && !g.mobs[i].dead) { m = g.mobs[i]; break; }
                    if (m == null) { QAdd("Touche une icône pour en savoir plus.", sWSmall, Dim); break; }
                    QAdd(m.mob.name, sWName, m.mob.boss ? MapBoss : Gold);
                    QAdd(m.mob.boss ? "Boss." : "Monstre d'élite.", sWSmall, Dim);
                    break;
                }
                case PkProp:
                {
                    Prop pr = null;
                    for (int i = 0; i < g.props.Count; i++) if (g.props[i] != null && g.props[i].def != null && g.props[i].def.id == mapSelKey) { pr = g.props[i]; break; }
                    if (pr == null) { QAdd("Touche une icône pour en savoir plus.", sWSmall, Dim); break; }
                    QAdd(pr.def.name, sWName, Gold);
                    QAdd(pr.lit ? "Déjà fait." : "À toucher.", sWSmall, Dim);
                    break;
                }
                case PkChest:
                    QAdd("Coffre de l'auberge", sWName, Gold);
                    QAdd("Garde tes objets au chaud. Tu le retrouves à chaque visite.", sWSmall, Dim);
                    break;
                case PkGoal:
                {
                    var cur = g.MainInProgress();
                    QAdd("Objectif", sWName, Gold);
                    if (cur != null)
                    {
                        QAdd(cur.title, sWRow, Cream);
                        QAdd(g.StepNow(cur), sWSmall, Cream);
                    }
                    else
                    {
                        var next = g.NextMainOffer();
                        QAdd(next != null ? "Va parler à " + g.NpcWhere(next.giver) + "." : "Rien à faire pour l'histoire pour l'instant.", sWSmall, Cream);
                    }
                    gold = true;
                    break;
                }
                default:
                {
                    var cur = g.MainInProgress();
                    if (mapFromQuest)
                    {
                        QAdd("Où aller ?", sWName, Gold);
                        if (cur != null) QAdd(g.StepNow(cur), sWSmall, Cream);
                        if (!g.objValid) QAdd("Ton objectif n'est pas sur cette carte : prends la sortie qui t'y mène.", sWSmall, Dim);
                    }
                    else QAdd("Touche une icône pour en savoir plus : marchand, quête, sortie.", sWSmall, Dim);
                    break;
                }
            }
            QCard(0f, r.width, gold, false);
            GUI.EndGroup();
        }
    }
}

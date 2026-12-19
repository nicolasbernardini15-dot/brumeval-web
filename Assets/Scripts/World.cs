using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Construit une carte à partir de sa grille de caractères et répond aux questions de collision.
    public static class World
    {
        public static MapDef map;
        /// Mini-carte de la zone (1 pixel par case), affichée en haut à droite.
        public static Texture2D MiniMap;
        public static int W, H;
        static bool[,] blocked;
        static char[,] cells;
        static int[,] area;             // numéro de la partie de carte de chaque case (voir BuildAreas)
        static readonly int[] AreaDx = { 1, -1, 0, 0 };
        static readonly int[] AreaDy = { 0, 0, 1, -1 };
        static GameObject root;
        /// Parent des objets de la carte en cours : tout ce qu'on y accroche disparaît avec elle.
        public static Transform Root { get { return root != null ? root.transform : null; } }
        // Sorties de la carte en cours : carte de destination -> (somme x, somme y, nombre de cases).
        static readonly Dictionary<string, Vector3> exitAcc = new Dictionary<string, Vector3>();
        // Centre de chaque case de sortie : sert à aider le héros à entrer dans le couloir (voir ExitNear).
        static readonly List<Vector2> exitCells = new List<Vector2>();

        const string Blocking = "#~THDFLS";

        public static Vector2 CellPos(int x, int row)
        {
            return new Vector2(x, H - 1 - row);
        }

        public static char CellAt(Vector2 p)
        {
            int x = Mathf.RoundToInt(p.x), row = H - 1 - Mathf.RoundToInt(p.y);
            if (cells == null || x < 0 || x >= W || row < 0 || row >= H) return '#';
            return cells[x, row];
        }

        static bool BlockedAt(float px, float py)
        {
            int x = Mathf.RoundToInt(px), row = H - 1 - Mathf.RoundToInt(py);
            if (blocked == null || x < 0 || x >= W || row < 0 || row >= H) return true;
            return blocked[x, row];
        }

        /// Vrai si la case qui contient « p » est praticable (sans tenir compte du rayon du corps).
        public static bool Open(Vector2 p)
        {
            return !BlockedAt(p.x, p.y);
        }

        public static bool Walkable(Vector2 p, float r)
        {
            return !BlockedAt(p.x - r, p.y - r) && !BlockedAt(p.x + r, p.y - r)
                && !BlockedAt(p.x - r, p.y + r) && !BlockedAt(p.x + r, p.y + r);
        }

        /// Vrai si « a » et « b » sont dans la même partie de la carte, c'est-à-dire reliées à pied. Un saut passe
        /// par-dessus les obstacles : sans ce test, il pourrait poser le héros dans une clairière fermée (un morceau
        /// de décor entouré d'arbres) dont il ne sortirait plus.
        public static bool SameArea(Vector2 a, Vector2 b)
        {
            int ra = AreaAt(a), rb = AreaAt(b);
            return ra > 0 && ra == rb;
        }

        static int AreaAt(Vector2 p)
        {
            int x = Mathf.RoundToInt(p.x), row = H - 1 - Mathf.RoundToInt(p.y);
            if (area == null || x < 0 || x >= W || row < 0 || row >= H) return 0;
            return area[x, row];
        }

        /// Numérote les parties de la carte reliées à pied (0 = case bloquée). Fait une fois au chargement.
        static void BuildAreas()
        {
            area = new int[W, H];
            var todo = new Queue<Vector2Int>();
            int next = 0;
            for (int row = 0; row < H; row++)
            {
                for (int x = 0; x < W; x++)
                {
                    if (blocked[x, row] || area[x, row] != 0) continue;
                    next++;
                    area[x, row] = next;
                    todo.Enqueue(new Vector2Int(x, row));
                    while (todo.Count > 0)
                    {
                        var c = todo.Dequeue();
                        for (int k = 0; k < 4; k++)
                        {
                            int nx = c.x + AreaDx[k], ny = c.y + AreaDy[k];
                            if (nx < 0 || nx >= W || ny < 0 || ny >= H || blocked[nx, ny] || area[nx, ny] != 0) continue;
                            area[nx, ny] = next;
                            todo.Enqueue(new Vector2Int(nx, ny));
                        }
                    }
                }
            }
        }

        /// Ferme ou rouvre une case (brume devant une sortie). Appeler RebuildAreas ensuite.
        public static void SetBlocked(int x, int row, bool closed)
        {
            if (blocked == null || x < 0 || x >= W || row < 0 || row >= H) return;
            blocked[x, row] = closed;
        }

        /// Refait le découpage de la carte en parties reliées à pied (après l'ouverture d'un passage).
        public static void RebuildAreas()
        {
            if (blocked != null) BuildAreas();
        }

        /// Position (centre des cases) de la sortie qui mène à la carte « toMap ». Sert à la flèche d'objectif.
        public static bool ExitTo(string toMap, out Vector2 pos)
        {
            Vector3 v;
            if (toMap != null && exitAcc.TryGetValue(toMap, out v) && v.z > 0f)
            {
                pos = new Vector2(v.x / v.z, v.y / v.z);
                return true;
            }
            pos = Vector2.zero;
            return false;
        }

        /// Case de sortie la plus proche de « p », à « maxDist » au plus. Sert à faire glisser le héros dans un
        /// couloir de sortie étroit quand la manette pousse vers lui.
        public static bool ExitNear(Vector2 p, float maxDist, out Vector2 cell)
        {
            cell = Vector2.zero;
            float best = maxDist * maxDist;
            bool found = false;
            for (int i = 0; i < exitCells.Count; i++)
            {
                float d = (exitCells[i] - p).sqrMagnitude;
                if (d > best) continue;
                best = d;
                cell = exitCells[i];
                found = true;
            }
            return found;
        }

        /// Retire la carte en cours (retour à l'écran titre).
        public static void Unload()
        {
            var g = Game.I;
            if (root != null) Object.Destroy(root);
            root = null;
            map = null;
            exitAcc.Clear();
            exitCells.Clear();
            g.mobs.Clear();
            g.npcs.Clear();
            g.props.Clear();
            g.ground.Clear();           // le butin au sol disparaît avec la carte
            g.chest = null;
        }

        public static void Load(string id, char spawn)
        {
            var g = Game.I;
            // Chapitre 1 : pendant la nuit bleue (ou un combat refait du Passeur), le village est sa carte de nuit.
            g.ResolveMap(ref id, ref spawn);
            g.HeldReset();
            if (root != null) Object.Destroy(root);
            g.mobs.Clear();
            g.npcs.Clear();
            g.props.Clear();
            g.ground.Clear();           // le butin au sol disparaît avec la carte
            g.chest = null;
            exitAcc.Clear();
            exitCells.Clear();

            map = Database.Maps[id];
            H = map.rows.Length;
            W = map.rows[0].Length;
            blocked = new bool[W, H];
            cells = new char[W, H];
            root = new GameObject("Carte " + map.name);
            var background = Art.MapBackground("carte_" + id, W);
            if (background != null)
            {
                var bg = new GameObject("carte peinte");
                bg.transform.SetParent(root.transform, false);
                bg.transform.position = new Vector3((W - 1) * 0.5f, (H - 1) * 0.5f, 0f);
                var bsr = bg.AddComponent<SpriteRenderer>();
                bsr.sprite = background;
                // On étire l'image exactement sur la grille (W x H cases). Sans cela, si Unity a changé ses
                // proportions à l'import (hauteur ramenée à une puissance de 2), il reste une bande vide en haut et en bas.
                Vector2 size = background.bounds.size;
                if (size.x > 0.001f && size.y > 0.001f) bg.transform.localScale = new Vector3(W / size.x, H / size.y, 1f);
                bsr.sortingOrder = -10;
            }
            Vector2 spawnPos = new Vector2(W / 2, H / 2);
            bool spawnFound = false;

            for (int row = 0; row < H; row++)
            {
                for (int x = 0; x < W; x++)
                {
                    char c = x < map.rows[row].Length ? map.rows[row][x] : '#';
                    cells[x, row] = c;
                    blocked[x, row] = Blocking.IndexOf(c) >= 0;
                    Vector2 p = CellPos(x, row);
                    float shade = 0.9f + ((x * 7 + row * 13) % 5) * 0.035f;

                    if (background == null) switch (c)
                    {
                        case '#':
                            Tile("herbe", new Color(0.13f, 0.22f, 0.16f), p, shade, Shape.Tile, 0);
                            Tile("arbre", new Color(0.06f, 0.14f, 0.10f), p, shade, Shape.Disc, 3, 1.25f);
                            break;
                        case '~': Tile("eau", new Color(0.08f, 0.15f, 0.27f), p, shade, Shape.Tile, 0); break;
                        case 'T': Tile("toit", new Color(0.30f, 0.14f, 0.20f), p, 1f, Shape.Block, 0); break;
                        case 'H': Tile("mur", new Color(0.26f, 0.21f, 0.20f), p, 1f, Shape.Block, 0); break;
                        case 'D': Tile("porte", new Color(0.46f, 0.32f, 0.18f), p, 1f, Shape.Block, 0); break;
                        case 'F': Tile("cloture", new Color(0.24f, 0.18f, 0.12f), p, 1f, Shape.Block, 0); break;
                        case 'S':
                            Tile("herbe", new Color(0.13f, 0.22f, 0.16f), p, shade, Shape.Tile, 0);
                            Tile("rocher", new Color(0.30f, 0.31f, 0.36f), p, shade, Shape.Disc, 3, 0.95f);
                            break;
                        case 'L':
                            Tile("herbe", new Color(0.13f, 0.22f, 0.16f), p, shade, Shape.Tile, 0);
                            Tile("lanterne", new Color(0.95f, 0.75f, 0.35f), p, 1f, Shape.Diamond, 3, 0.6f);
                            Tile("halo", new Color(1f, 0.75f, 0.35f, 0.35f), p, 1f, Shape.Glow, 4, 6f);
                            break;
                        case ',': Tile("chemin", new Color(0.30f, 0.25f, 0.20f), p, shade, Shape.Tile, 0); break;
                        case ':': Tile("hautes_herbes", new Color(0.09f, 0.18f, 0.14f), p, shade, Shape.Tile, 0); break;
                        default:
                            if (map.exits.ContainsKey(c))
                            {
                                Tile("chemin", new Color(0.30f, 0.25f, 0.20f), p, shade, Shape.Tile, 0);
                                Tile("halo_sortie", new Color(0.6f, 0.8f, 1f, 0.30f), p, 1f, Shape.Glow, 4, 2.2f);
                            }
                            else if (c == '@' || c == '<' || c == '>' || map.npcs.ContainsKey(c))
                                Tile("chemin", new Color(0.30f, 0.25f, 0.20f), p, shade, Shape.Tile, 0);
                            else
                                Tile("herbe", new Color(0.13f, 0.22f, 0.16f), p, shade, Shape.Tile, 0);
                            break;
                    }

                    if (c == spawn && !spawnFound) { spawnPos = p; spawnFound = true; }

                    ExitDef exit;
                    if (map.exits.TryGetValue(c, out exit))
                    {
                        Vector3 acc;
                        exitAcc.TryGetValue(exit.map, out acc);
                        exitAcc[exit.map] = acc + new Vector3(p.x, p.y, 1f);
                        exitCells.Add(p);
                    }

                    // Objet à toucher : désigné par sa case, sinon par sa lettre.
                    string pid;
                    PropDef pd;
                    if ((map.propCells.TryGetValue(MapDef.CellKey(x, row), out pid) || map.props.TryGetValue(c, out pid)) && Database.Props.TryGetValue(pid, out pd))
                    {
                        // Un brasier (Salle de l'Œil) est allumé à chaque chargement : son état n'est jamais sauvegardé.
                        var prop = Prop.Create(pd, p, pd.kind == Database.PropBrazier || g.flags.Contains(pd.flag));
                        prop.transform.SetParent(root.transform, true);
                        g.props.Add(prop);
                    }

                    string eid;
                    if (map.npcs.TryGetValue(c, out eid))
                    {
                        var n = Npc.Create(Database.Npcs[eid], p);
                        n.transform.SetParent(root.transform, true);
                        g.npcs.Add(n);
                    }
                    else if (map.mobs.TryGetValue(c, out eid)
                             && (map.packs == null || Database.Monsters[eid].boss)
                             && !(Database.Monsters[eid].boss && g.BossHeld(Database.Monsters[eid], p, spawn)))
                    {
                        // Chapitre 1 : un boss peut attendre (le Passeur sort de l'étang quand les meutes tombent ;
                        // l'Avaleuse ne revient que si l'on arrive par l'escalier de la chapelle) : voir Game.BossHeld.
                        // Carte à meutes : la grille ne place plus que les boss (voir plus bas).
                        // Bêta 0.14 : un boss déjà vaincu revient lui aussi à chaque retour sur sa carte, pour
                        // qu'on puisse le refaire. L'histoire ne regarde que la liste « bosses » (Game.Cond) :
                        // sorties ouvertes, coffres et quêtes ne bougent pas quand il est de nouveau debout.
                        var m = Actor.CreateMob(Database.Monsters[eid], p);
                        m.transform.SetParent(root.transform, true);
                        g.mobs.Add(m);
                    }
                }
            }

            // Meutes : chaque membre retient le numéro de sa meute (à partir de 1) pour donner l'alerte aux autres.
            if (map.packs != null)
            {
                for (int k = 0; k < map.packs.Length; k++)
                {
                    var pack = map.packs[k];
                    MonsterDef md;
                    if (pack == null || pack.cells == null || !Database.Monsters.TryGetValue(pack.mob, out md)) continue;
                    // Chapitre 1 : pas de meute pendant un combat refait du Passeur, ni celles déjà vaincues avant une
                    // défaite dans la Salle de l'Œil.
                    if (g.PackSkipped(map, k)) continue;
                    // Bêta 0.9 : environ une meute sur trois a un chef d'élite (le premier membre placé), avec un
                    // trait tiré au hasard. Pas d'élite tant que le héros contrôlé est de niveau 1.
                    var lead = g.Leader;
                    bool wantElite = !md.boss && lead != null && lead.level >= Database.EliteMinLevel && Random.value < Database.EliteChance;
                    // Élite placée par le level-designer : toujours là, avec son trait et son nom.
                    if (pack.elite && !md.boss) wantElite = true;
                    for (int j = 0; j + 1 < pack.cells.Length; j += 2)
                    {
                        int x = pack.cells[j], row = pack.cells[j + 1];
                        if (x < 0 || x >= W || row < 0 || row >= H || blocked[x, row])
                        {
                            Debug.LogWarning("Meute " + pack.mob + " : case " + x + "," + row + " impraticable sur " + map.id);
                            continue;
                        }
                        var m = Actor.CreateMob(md, CellPos(x, row));
                        m.pack = k + 1;
                        m.transform.SetParent(root.transform, true);
                        g.mobs.Add(m);
                        if (wantElite)
                        {
                            wantElite = false;
                            if (pack.elite) m.MakeElite(pack.trait > 0 ? pack.trait : Random.Range(Database.TraitFast, Database.EliteTraitCount + 1), pack.eliteName);
                            else m.MakeElite(Random.Range(Database.TraitFast, Database.EliteTraitCount + 1), "");
                        }
                    }
                }
            }

            g.PacksPlaced();
            // Repère visible sur chaque sortie : flèche lumineuse au sol, et nom de la destination quand on approche.
            foreach (var kv in exitAcc)
            {
                MapDef to;
                if (kv.Value.z <= 0f || !Database.Maps.TryGetValue(kv.Key, out to)) continue;
                var m = ExitMarker.Create(new Vector2(kv.Value.x / kv.Value.z, kv.Value.y / kv.Value.z), to.name);
                m.transform.SetParent(root.transform, true);
            }

            // Sorties fermées sous condition (brume de la Lisière, porte de la chapelle, escalier du Sonneur) : leurs
            // cases, et les cases « gate », se comportent comme un mur tant que la condition n'est pas remplie.
            foreach (var kv in map.exits)
            {
                var ex = kv.Value;
                if (string.IsNullOrEmpty(ex.cond) || g.Cond(ex.cond)) continue;
                var gate = ExitGate.Create(ex);
                gate.transform.SetParent(root.transform, true);
                for (int row = 0; row < H; row++)
                    for (int x = 0; x < W; x++)
                        if (cells[x, row] == kv.Key) gate.Close(x, row);
                if (ex.gate != null)
                    for (int j = 0; j + 1 < ex.gate.Length; j += 2) gate.Close(ex.gate[j], ex.gate[j + 1]);
            }

            BuildAreas();
            BuildMiniMap();
            g.mapId = id;
            // Le phare rallumé : sa flamme bleue (flamme mère rapportée), puis dorée (fin du chapitre) brille au-dessus
            // d'Orso ; à la fin du chapitre, une lumière bleue lui répond au nord.
            lighthouse = null;
            northLight = null;
            if (g.Cond("quest:q_avaleuse")) Lighthouse(g.Cond("quest:" + Database.ChapterEndQuest));
            if (g.Cond("quest:" + Database.ChapterEndQuest)) NorthLight();
            PlaceChest();
            g.PlaceParty(spawnPos);
            g.RefreshMarkers();
            g.OnMapReady();             // portail de ville : il se redresse là où il doit être sur cette carte
        }

        // Flamme du phare au-dessus du gardien (chapitre 1 : bleue, puis dorée) et lumière qui répond au nord.
        static SpriteRenderer lighthouse, lighthouseHalo, northLight;
        static readonly Color BlueFlame = new Color(0.45f, 0.7f, 1f, 1f), BlueHalo = new Color(0.35f, 0.6f, 1f, 0.55f);
        static readonly Color GoldFlame = new Color(1f, 0.82f, 0.45f, 1f), GoldHalo = new Color(1f, 0.75f, 0.35f, 0.6f);
        const float NorthUp = 0.6f, NorthLeft = 5f;     // la lumière du nord : en haut de la carte, un peu à gauche du phare

        /// Flamme du phare rallumé, au-dessus du gardien. Bleue : elle brûle, mais elle ne chauffe pas. Dorée : la
        /// braise d'Ancel l'a remplacée. Sur une carte sans gardien, rien.
        public static void Lighthouse(bool gold)
        {
            if (root == null) return;
            var g = Game.I;
            Npc keeper = null;
            for (int i = 0; i < g.npcs.Count; i++)
                if (g.npcs[i].def.id == Database.LighthouseNpc) { keeper = g.npcs[i]; break; }
            if (keeper == null) return;
            if (lighthouse == null)
            {
                var go = new GameObject("phare");
                go.transform.SetParent(root.transform, true);
                go.transform.position = new Vector3(keeper.Pos.x, keeper.Pos.y + 2.1f, 0f);
                var halo = new GameObject("lueur");
                halo.transform.SetParent(go.transform, false);
                halo.transform.localScale = new Vector3(5f, 5f, 1f);
                lighthouseHalo = halo.AddComponent<SpriteRenderer>();
                lighthouseHalo.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                lighthouseHalo.sortingOrder = 5400;
                lighthouse = go.AddComponent<SpriteRenderer>();
                var art = Art.Single("flamme_balise", 1.3f);
                lighthouse.sprite = art != null ? art : Art.Get("fx_flamme", Shape.Diamond, Color.white, false);
                lighthouse.sortingOrder = 5401;
            }
            lighthouse.color = gold ? GoldFlame : BlueFlame;
            lighthouseHalo.color = gold ? GoldHalo : BlueHalo;
            Fx.Ring(lighthouse.transform.position, 6f, gold ? new Color(1f, 0.8f, 0.4f, 0.6f) : new Color(0.4f, 0.65f, 1f, 0.6f), 1.5f);
        }

        /// Très loin au nord, au-dessus de la brume, une lumière bleue répond au phare (fin du chapitre 1).
        public static void NorthLight()
        {
            if (root == null || northLight != null || lighthouse == null) return;
            Vector3 at = lighthouse.transform.position;
            var go = new GameObject("lumiere du nord");
            go.transform.SetParent(root.transform, true);
            go.transform.position = new Vector3(Mathf.Max(1f, at.x - NorthLeft), H - 1 + NorthUp, 0f);
            go.transform.localScale = new Vector3(1.6f, 1.6f, 1f);
            northLight = go.AddComponent<SpriteRenderer>();
            northLight.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            northLight.color = new Color(0.4f, 0.65f, 1f, 0.85f);
            northLight.sortingOrder = 5402;
            Fx.Ring(go.transform.position, 2.5f, new Color(0.5f, 0.75f, 1f, 0.7f), 1.2f);
        }

        /// Image facultative posée sur la carte à une case (l'œil du mur qui s'ouvre, phase 2 du Veilleur). Sans
        /// l'image : un halo violet.
        public static void PlaceFx(string sprite, int x, int row, float size)
        {
            if (root == null) return;
            var go = new GameObject("decor " + sprite);
            go.transform.SetParent(root.transform, true);
            go.transform.position = CellPos(x, row) + new Vector2(0f, 0.5f);
            var sr = go.AddComponent<SpriteRenderer>();
            var art = Art.Single(sprite, size);
            if (art != null) sr.sprite = art;
            else
            {
                sr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                sr.color = new Color(0.7f, 0.4f, 1f, 0.75f);
                go.transform.localScale = new Vector3(size * 1.4f, size * 1.8f, 1f);
            }
            sr.sortingOrder = Fx.GroundOrder + 2;
            Fx.Ring(go.transform.position, size, new Color(0.75f, 0.45f, 1f, 0.6f), 0.8f);
        }

        /// Coffre de l'auberge : posé sur la première case libre près de l'aubergiste (Database.ChestSpots), sans
        /// toucher à la grille : la case reste praticable, le coffre ne bloque aucun passage.
        static void PlaceChest()
        {
            var g = Game.I;
            for (int i = 0; i < g.npcs.Count; i++)
            {
                var n = g.npcs[i];
                if (n.def.role != Database.InnRole) continue;
                var spots = Database.ChestSpots;
                for (int k = 0; k < spots.Length; k++)
                {
                    Vector2 p = n.Pos + spots[k];
                    if (!Open(p) || !SameArea(n.Pos, p) || map.exits.ContainsKey(CellAt(p)) || map.npcs.ContainsKey(CellAt(p))) continue;
                    g.chest = StashChest.Create(p);
                    g.chest.transform.SetParent(root.transform, true);
                    return;
                }
                return;
            }
        }

        static void BuildMiniMap()
        {
            if (MiniMap != null) Object.Destroy(MiniMap);
            MiniMap = new Texture2D(W, H, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            for (int row = 0; row < H; row++)
            {
                for (int x = 0; x < W; x++)
                {
                    char c = cells[x, row];
                    Color col;
                    if (c == '#') col = new Color(0.08f, 0.14f, 0.10f);
                    else if (c == '~') col = new Color(0.15f, 0.30f, 0.55f);
                    else if ("THDF".IndexOf(c) >= 0) col = new Color(0.45f, 0.30f, 0.30f);
                    else if (c == ',' || c == '@' || c == '<' || c == '>') col = new Color(0.55f, 0.48f, 0.36f);
                    else if (map.exits.ContainsKey(c)) col = new Color(0.4f, 1f, 0.5f);
                    else col = new Color(0.25f, 0.40f, 0.28f);
                    MiniMap.SetPixel(x, H - 1 - row, col);
                }
            }
            MiniMap.Apply();
        }

        static void Tile(string id, Color color, Vector2 pos, float shade, Shape shape, int order, float scale = 1f)
        {
            var go = new GameObject(id);
            go.transform.SetParent(root.transform, false);
            go.transform.position = pos;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("tuile_" + id, shape, color);
            sr.color = new Color(shade, shade, shade, 1f);
            sr.sortingOrder = order;
        }
    }

    /// Repère d'une sortie de carte : halo et chevron lumineux qui pulsent au sol, pointés vers le bord de la
    /// carte, et nom de la destination affiché quand le héros contrôlé approche.
    public class ExitMarker : MonoBehaviour
    {
        const float ShowName = Feel.LabelRange;     // le nom n'apparaît que de près, en petit
        const float Inset = 0.9f;           // le repère est dessiné un peu en retrait du bord, pour rester à l'écran
        static readonly Color Light = new Color(0.6f, 0.9f, 1f, 1f);
        static readonly Color NameTone = new Color(0.75f, 0.92f, 1f, 0.8f);

        SpriteRenderer glow, barA, barB;
        GameObject label;

        public static ExitMarker Create(Vector2 center, string destination)
        {
            // Sens de la flèche : vers le bord de carte le plus proche.
            Vector2 d = Vector2.left;
            float best = center.x;
            if (World.W - 1 - center.x < best) { best = World.W - 1 - center.x; d = Vector2.right; }
            if (center.y < best) { best = center.y; d = Vector2.down; }
            if (World.H - 1 - center.y < best) d = Vector2.up;

            var go = new GameObject("sortie " + destination);
            go.transform.position = center - d * Inset;
            var m = go.AddComponent<ExitMarker>();

            var gl = new GameObject("halo");
            gl.transform.SetParent(go.transform, false);
            gl.transform.localScale = new Vector3(2.4f, 2.4f, 1f);
            m.glow = gl.AddComponent<SpriteRenderer>();
            m.glow.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            m.glow.sortingOrder = Fx.GroundOrder;

            // Chevron : deux traits inclinés qui se rejoignent à la pointe.
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            m.barA = Bar(go.transform, ang + 38f, d);
            m.barB = Bar(go.transform, ang - 38f, d);

            m.label = Art.WorldText(go.transform, destination, NameTone, Feel.LabelSize, new Vector3(0f, 0.7f, 0f)).gameObject;
            m.label.SetActive(false);
            return m;
        }

        static SpriteRenderer Bar(Transform parent, float angle, Vector2 d)
        {
            var b = new GameObject("trait");
            b.transform.SetParent(parent, false);
            float rad = angle * Mathf.Deg2Rad;
            // Le trait part de la pointe (devant) et recule en biais.
            Vector2 tip = d * 0.3f;
            Vector2 back = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad)) * 0.25f;
            b.transform.localPosition = tip - back;
            b.transform.localRotation = Quaternion.Euler(0f, 0f, angle);
            b.transform.localScale = new Vector3(0.5f, 0.1f, 1f);
            var sr = b.AddComponent<SpriteRenderer>();
            sr.sprite = Art.White;
            sr.sortingOrder = Fx.GroundOrder + 1;
            return sr;
        }

        void Update()
        {
            float k = 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 3f);
            glow.color = new Color(Light.r, Light.g, Light.b, 0.18f + 0.14f * k);
            var c = new Color(Light.r, Light.g, Light.b, 0.55f + 0.4f * k);
            barA.color = c;
            barB.color = c;
            var L = Game.I != null ? Game.I.Leader : null;
            bool near = L != null && ((Vector2)transform.position - L.Pos).sqrMagnitude < ShowName * ShowName;
            if (label.activeSelf != near) label.SetActive(near);
        }
    }

    /// Portail de ville : un ovale lumineux qui pulse, avec un tourbillon intérieur qui tourne lentement, une
    /// lueur au sol et des étincelles qui montent. Fermé, c'est une arche éteinte, sans animation.
    /// Images : UI/portail et UI/portail_ferme (fond transparent). Sans elles : un halo violet pour le portail
    /// ouvert, rien du tout pour le portail fermé.
    public class TownPortal : MonoBehaviour
    {
        const float Height = 2.2f;          // hauteur de l'image, en cases
        const float PivotY = 0.12f;         // le pied du portail est posé un peu au-dessus du bas de l'image
        const float OpenTime = 0.35f;       // il s'ouvre en grandissant
        const float PulseAmount = 0.04f, PulseSpeed = 2.6f;
        // Tourbillon : le cœur de l'image, découpé en rond, tourne sur lui-même par-dessus le portail.
        // Centre et rayon en parts de l'image (384 x 384) : le rond tient dans l'ovale, à l'intérieur du cadre de pierre.
        const float SwirlX = 0.5f, SwirlY = 0.49f, SwirlRadius = 0.2f, SwirlFeather = 0.05f;
        const float SwirlSpeed = 40f;       // degrés par seconde
        const float SwirlAlpha = 0.7f;
        const float MoteEvery = 0.12f;      // une étincelle toutes les 0,12 s
        const float ShowName = Feel.LabelRange;     // le nom de la destination n'apparaît que de près
        static readonly Color Glow = new Color(0.55f, 0.45f, 1f, 1f);
        static readonly Color Mote = new Color(0.72f, 0.62f, 1f, 0.7f);

        public bool open;
        public bool armed;                  // le héros s'en est éloigné une fois : y entrer le fait voyager
        SpriteRenderer body, swirl, halo;
        GameObject label;
        float born, nextMote;
        static Sprite swirlSprite;

        public Vector2 Pos { get { return transform.position; } }

        /// « isOpen » : portail actif (sinon arche éteinte). « destination » : nom affiché à l'approche ("" = aucun).
        /// Renvoie null pour un portail fermé dont l'image n'existe pas (rien à montrer).
        public static TownPortal Create(Vector2 pos, bool isOpen, string destination)
        {
            var art = Art.UiSprite(isOpen ? "portail" : "portail_ferme", Height, PivotY);
            if (!isOpen && art == null) return null;

            var go = new GameObject(isOpen ? "portail" : "portail fermé");
            go.transform.position = pos;
            var p = go.AddComponent<TownPortal>();
            p.open = isOpen;
            p.born = Time.unscaledTime;
            int order = 2000 - Mathf.RoundToInt(pos.y * 10f);      // même règle de profondeur que les personnages

            var b = new GameObject("image");
            b.transform.SetParent(go.transform, false);
            p.body = b.AddComponent<SpriteRenderer>();
            p.body.sortingOrder = order;
            if (art != null) p.body.sprite = art;
            else
            {
                // Image absente : un halo violet, étiré en hauteur, tient lieu de portail.
                p.body.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
                p.body.color = new Color(Glow.r, Glow.g, Glow.b, 0.95f);
                b.transform.localPosition = new Vector3(0f, Height * 0.4f, 0f);
                b.transform.localScale = new Vector3(Height * 0.6f, Height * 0.95f, 1f);
            }
            if (!isOpen) return p;

            var h = new GameObject("lueur");
            h.transform.SetParent(go.transform, false);
            h.transform.localScale = new Vector3(3f, 1.5f, 1f);
            p.halo = h.AddComponent<SpriteRenderer>();
            p.halo.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            p.halo.sortingOrder = Fx.GroundOrder;

            var core = Art.Masked(Art.UiImage("portail"), "ui_portail_coeur", SwirlX, SwirlY, SwirlRadius, SwirlFeather, true);
            if (core != null)
            {
                if (swirlSprite == null)
                    swirlSprite = Sprite.Create(core, new Rect(0, 0, core.width, core.height), new Vector2(SwirlX, 1f - SwirlY), core.height / Height);
                var w = new GameObject("tourbillon");
                w.transform.SetParent(go.transform, false);
                // Le pivot de cette image est le centre du tourbillon : on la pose exactement sur celui du portail.
                w.transform.localPosition = new Vector3(0f, Height * (1f - SwirlY - PivotY), 0f);
                p.swirl = w.AddComponent<SpriteRenderer>();
                p.swirl.sprite = swirlSprite;
                p.swirl.color = new Color(1f, 1f, 1f, SwirlAlpha);
                p.swirl.sortingOrder = order + 1;
            }

            if (!string.IsNullOrEmpty(destination))
            {
                p.label = Art.WorldText(go.transform, destination, new Color(0.8f, 0.75f, 1f, 0.9f), Feel.LabelSize, new Vector3(0f, Height + 0.1f, 0f)).gameObject;
                p.label.SetActive(false);
            }
            return p;
        }

        void Update()
        {
            if (!open) return;
            float t = Time.unscaledTime;
            // Ouverture : le portail grandit, puis il pulse doucement.
            float grow = Mathf.Clamp01((t - born) / OpenTime);
            float pulse = 1f + PulseAmount * Mathf.Sin(t * PulseSpeed);
            transform.localScale = new Vector3(grow * (2f - pulse), grow * pulse, 1f);
            if (swirl != null) swirl.transform.localRotation = Quaternion.Euler(0f, 0f, -t * SwirlSpeed);
            if (halo != null) halo.color = new Color(Glow.r, Glow.g, Glow.b, 0.35f + 0.15f * Mathf.Sin(t * PulseSpeed));

            var g = Game.I;
            if (g == null) return;
            var L = g.Leader;
            bool near = L != null && (Pos - L.Pos).sqrMagnitude < ShowName * ShowName;
            if (label != null && label.activeSelf != near) label.SetActive(near);
            if (g.modal || t < nextMote) return;
            // Étincelles qui montent le long du portail.
            nextMote = t + MoteEvery;
            Vector2 at = Pos + new Vector2(Random.Range(-0.45f, 0.45f), Random.Range(0.1f, Height * 0.7f));
            Fx.Dust(at, new Vector2(Random.Range(-0.3f, 0.3f), Random.Range(0.8f, 1.6f)), Mote);
        }
    }

    /// Brume (ou obstacle) qui ferme une sortie tant qu'une condition n'est pas remplie. Elle bloque ses cases,
    /// les couvre d'un voile qui ondule, dit pourquoi quand le héros bute dessus, et se lève toute seule dès que
    /// la condition est remplie (quête rendue, balises allumées, boss vaincu).
    public class ExitGate : MonoBehaviour
    {
        const float CheckEvery = 0.4f;
        const float MsgRange = 1.5f, MsgEvery = 4f;
        const float LiftTime = 1.2f;
        static readonly Color Mist = new Color(0.72f, 0.7f, 0.86f, 0.85f);

        ExitDef def;
        readonly List<Vector2Int> closed = new List<Vector2Int>();
        readonly List<SpriteRenderer> veils = new List<SpriteRenderer>();
        float nextCheck, nextMsg, liftT = -1f;

        public static ExitGate Create(ExitDef d)
        {
            var go = new GameObject("brume");
            var gate = go.AddComponent<ExitGate>();
            gate.def = d;
            return gate;
        }

        /// Ferme la case (colonne, ligne) et la couvre de brume.
        public void Close(int x, int row)
        {
            World.SetBlocked(x, row, true);
            closed.Add(new Vector2Int(x, row));
            var v = new GameObject("voile");
            v.transform.SetParent(transform, false);
            v.transform.position = World.CellPos(x, row);
            v.transform.localScale = new Vector3(2.1f, 2.1f, 1f);
            var sr = v.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            sr.color = Mist;
            sr.sortingOrder = 5300;         // devant les personnages : on ne voit pas à travers
            veils.Add(sr);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || !g.started) return;
            float now = Time.unscaledTime;
            if (liftT >= 0f)
            {
                // La brume se lève : le voile s'efface, puis l'objet disparaît.
                liftT += Time.deltaTime;
                float a = Mist.a * Mathf.Clamp01(1f - liftT / LiftTime);
                for (int i = 0; i < veils.Count; i++) veils[i].color = new Color(Mist.r, Mist.g, Mist.b, a);
                if (liftT >= LiftTime) Destroy(gameObject);
                return;
            }
            // Le voile ondule doucement.
            for (int i = 0; i < veils.Count; i++)
                veils[i].color = new Color(Mist.r, Mist.g, Mist.b, Mist.a * (0.82f + 0.18f * Mathf.Sin(now * 1.7f + i * 1.3f)));
            if (now < nextCheck || g.modal) return;
            nextCheck = now + CheckEvery;
            if (g.Cond(def.cond))
            {
                for (int i = 0; i < closed.Count; i++) World.SetBlocked(closed[i].x, closed[i].y, false);
                World.RebuildAreas();
                liftT = 0f;
                g.Sfx(Database.SfxMistLift, "quete");
                if (def.openMsg.Length > 0) g.hud.ToastGold(def.openMsg, 3.5f);
                return;
            }
            // Le héros bute dessus : on lui dit pourquoi c'est fermé (pas plus d'une fois toutes les 4 s).
            var L = g.Leader;
            if (L == null || L.dead || now < nextMsg || def.lockMsg.Length == 0) return;
            for (int i = 0; i < closed.Count; i++)
            {
                if ((World.CellPos(closed[i].x, closed[i].y) - L.Pos).sqrMagnitude > MsgRange * MsgRange) continue;
                nextMsg = now + MsgEvery;
                g.hud.Toast(def.lockMsg);
                // Bêta 0.15c : et ce qu'il manque pour passer (« Va rendre « Le Cerf blanc » à Maëlle. »).
                string hint = g.GateHint(def.cond);
                if (hint.Length > 0) g.hud.ToastGold(hint, Database.GateHintLife);
                break;
            }
        }
    }

    /// Objet à toucher posé sur la carte : balise ou feu de veille (une flamme s'allume dessus), coffre (fermé
    /// puis ouvert), page ou gravure à lire. Rien n'est peint pour lui sur la carte, sauf les balises éteintes :
    /// c'est lui qui pose la flamme, le coffre et le repère lumineux. Son nom s'affiche quand le héros approche.
    public class Prop : MonoBehaviour
    {
        const float ShowName = Feel.LabelRange;
        const float FlameSize = 0.95f, ChestSize = 0.9f;
        const float CheckEvery = 0.5f;
        static readonly Color Warm = new Color(1f, 0.8f, 0.4f, 1f);
        static readonly Color Cold = new Color(0.45f, 0.7f, 1f, 1f);
        static readonly Color Hint = new Color(0.75f, 0.85f, 1f, 1f);

        public PropDef def;
        public bool lit;                // balise ou feu allumé, coffre ouvert, page lue
        public bool used;               // a déjà soigné le groupe pendant cette visite
        public bool shown = true;       // faux tant que sa condition d'apparition n'est pas remplie
        SpriteRenderer body, glow;
        GameObject label;
        float nextCheck, phase;

        public Vector2 Pos { get { return transform.position; } }

        bool IsFlame { get { return def.kind == Database.PropBeacon || def.kind == Database.PropFire || def.kind == Database.PropBrazier; } }

        public static Prop Create(PropDef d, Vector2 pos, bool isLit)
        {
            var go = new GameObject("objet " + d.id);
            go.transform.position = pos;
            var p = go.AddComponent<Prop>();
            p.def = d;
            p.phase = pos.x * 0.7f + pos.y;

            var gl = new GameObject("lueur");
            gl.transform.SetParent(go.transform, false);
            p.glow = gl.AddComponent<SpriteRenderer>();
            p.glow.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            p.glow.sortingOrder = Fx.GroundOrder;

            var b = new GameObject("image");
            b.transform.SetParent(go.transform, false);
            p.body = b.AddComponent<SpriteRenderer>();
            p.body.sortingOrder = 2000 - Mathf.RoundToInt(pos.y * 10f);

            p.label = Art.WorldText(go.transform, d.name, new Color(1f, 0.92f, 0.7f, 0.9f), Feel.LabelSize, new Vector3(0f, 1.25f, 0f)).gameObject;
            p.label.SetActive(false);
            p.lit = isLit;
            p.Dress();
            // Un coffre de boss n'apparaît qu'une fois le boss vaincu.
            if (d.cond.Length > 0 && !Game.I.Cond(d.cond)) p.Show(false);
            return p;
        }

        void Show(bool on)
        {
            shown = on;
            body.enabled = on;
            glow.enabled = on;
            if (!on) label.SetActive(false);
        }

        /// Allume la balise, ouvre le coffre, marque la page comme lue.
        public void SetLit(bool on)
        {
            lit = on;
            Dress();
        }

        /// Met l'image qui correspond à l'état : flamme (ou rien si éteint), coffre fermé ou ouvert.
        void Dress()
        {
            var tr = body.transform;
            tr.localScale = Vector3.one;
            tr.localPosition = Vector3.zero;
            body.color = Color.white;
            if (IsFlame)
            {
                // La pierre de la balise est peinte sur la carte : on ne pose que la flamme, quand elle brûle.
                var flame = Art.Single("flamme_balise", FlameSize);
                if (flame != null) body.sprite = flame;
                else
                {
                    body.sprite = Art.Get("fx_flamme", Shape.Diamond, Color.white, false);
                    body.color = Warm;
                    tr.localScale = Vector3.one * 0.45f;
                }
                tr.localPosition = new Vector3(0f, 0.55f, 0f);
                body.enabled = lit && shown;
                glow.transform.localScale = lit ? new Vector3(4.2f, 4.2f, 1f) : new Vector3(1.6f, 1.6f, 1f);
            }
            else if (def.kind == Database.PropChest)
            {
                var art = Art.UiSprite(lit ? "coffre_ouvert" : "coffre_ferme", ChestSize, 0.3f);
                if (art != null) body.sprite = art;
                else
                {
                    body.sprite = Art.Get("fx_coffre", Shape.Block, new Color(0.46f, 0.30f, 0.16f));
                    tr.localScale = Vector3.one * 0.7f;
                    if (lit) body.color = new Color(0.6f, 0.6f, 0.6f, 1f);
                }
                glow.transform.localScale = new Vector3(1.9f, 1.2f, 1f);
            }
            else
            {
                // Page, gravure : rien à poser (le lutrin et la porte sont peints), seulement le repère lumineux.
                body.sprite = null;
                glow.transform.localScale = new Vector3(1.5f, 1.5f, 1f);
            }
        }

        void Update()
        {
            var g = Game.I;
            if (g == null) return;
            float now = Time.unscaledTime;
            if (!shown)
            {
                if (now < nextCheck) return;
                nextCheck = now + CheckEvery;
                if (!g.Cond(def.cond)) return;
                // Il apparaît (coffre du boss) : une onde dorée pour qu'on le remarque.
                Show(true);
                Dress();
                Fx.Ring(Pos, 1.6f, new Color(1f, 0.85f, 0.4f, 0.7f), 0.6f);
                return;
            }
            float beat = 0.5f + 0.5f * Mathf.Sin(now * 2.6f + phase);
            Color tone = def.blue ? Cold : Warm;
            if (IsFlame)
            {
                // Allumée : grande lueur chaude qui vacille. Éteinte : petit repère pâle, pour qu'on voie où toucher.
                if (lit) glow.color = new Color(tone.r, tone.g, tone.b, 0.4f + 0.12f * beat);
                else glow.color = new Color(Hint.r, Hint.g, Hint.b, 0.2f + 0.2f * beat);
                if (lit) body.transform.localScale = new Vector3(1f + 0.05f * beat, 1f + 0.1f * (1f - beat), 1f);
            }
            else if (def.kind == Database.PropChest) glow.color = new Color(tone.r, tone.g, tone.b, lit ? 0.12f : 0.3f + 0.25f * beat);
            // Pierre d'Écho : lueur bleue avant la lecture, ambrée après (les mots ont été reliés).
            else if (def.kind == Database.PropEcho) glow.color = lit ? new Color(Warm.r, Warm.g, Warm.b, 0.22f + 0.1f * beat) : new Color(Cold.r, Cold.g, Cold.b, 0.35f + 0.3f * beat);
            else glow.color = new Color(Hint.r, Hint.g, Hint.b, lit ? 0.15f : 0.25f + 0.25f * beat);

            var L = g.Leader;
            bool near = L != null && (Pos - L.Pos).sqrMagnitude < ShowName * ShowName;
            if (label.activeSelf != near) label.SetActive(near);
        }
    }

    /// Personnage non joueur : marqueur de quête ( ! ou ? ) toujours visible, nom au-dessus de la tête seulement
    /// quand le héros contrôlé est tout près (bêta 0.11 : huit noms affichés en permanence chargeaient le village).
    public class Npc : MonoBehaviour
    {
        public NpcDef def;
        TextMesh marker;
        float markerY;                  // hauteur de base du marqueur au-dessus du PNJ
        GameObject label;

        public Vector2 Pos { get { return transform.position; } }

        public static Npc Create(NpcDef d, Vector2 pos)
        {
            var go = new GameObject("PNJ " + d.name);
            go.transform.position = pos;
            var n = go.AddComponent<Npc>();
            n.def = d;
            var sr = go.AddComponent<SpriteRenderer>();
            var art = Art.Single("pnj_" + d.id, 2.1f);
            float top = 0.45f;
            if (art != null) { sr.sprite = art; top = 0.95f; }
            else { sr.sprite = Art.Get("pnj_" + d.id, Shape.Disc, d.color); go.transform.localScale = Vector3.one * 0.9f; }
            sr.sortingOrder = 2000 - Mathf.RoundToInt(pos.y * 10f);
            Rig.Attach(sr, RigProfils.NomPour("pnj_" + d.id));      // squelette : le PNJ respire (specs/squelettes.md)
            n.label = Art.WorldText(go.transform, d.name, new Color(0.85f, 0.88f, 1f, 0.9f), Feel.LabelSize, new Vector3(0, top + 0.18f, 0)).gameObject;
            n.label.SetActive(false);
            n.markerY = top + 0.6f;
            n.marker = Art.WorldText(go.transform, "", Color.yellow, 0.5f, new Vector3(0, n.markerY, 0));
            return n;
        }

        void Update()
        {
            var L = Game.I != null ? Game.I.Leader : null;
            bool near = L != null && (Pos - L.Pos).sqrMagnitude < Feel.LabelRange * Feel.LabelRange;
            if (label.activeSelf != near) label.SetActive(near);
        }

        /// « size » : 1 = normal. Bêta 0.15e : la quête principale a un grand marqueur doré, une secondaire un petit
        /// marqueur bleu argenté (Game.RefreshMarkers).
        public void SetMarker(string s, Color c, float size = 1f)
        {
            marker.text = s;
            marker.color = c;
            marker.transform.localScale = Vector3.one * size;
            marker.transform.localPosition = new Vector3(0f, markerY + (size - 1f) * 0.25f, 0f);     // un grand marqueur monte un peu
        }
    }
}

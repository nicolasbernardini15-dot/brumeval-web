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
        static GameObject root;
        // Sorties de la carte en cours : carte de destination -> (somme x, somme y, nombre de cases).
        static readonly Dictionary<string, Vector3> exitAcc = new Dictionary<string, Vector3>();

        const string Blocking = "#~THDFLS";
        const char Water = '~';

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

        public static bool Walkable(Vector2 p, float r)
        {
            return !BlockedAt(p.x - r, p.y - r) && !BlockedAt(p.x + r, p.y - r)
                && !BlockedAt(p.x - r, p.y + r) && !BlockedAt(p.x + r, p.y + r);
        }

        static bool SolidAt(float px, float py)
        {
            int x = Mathf.RoundToInt(px), row = H - 1 - Mathf.RoundToInt(py);
            if (blocked == null || x < 0 || x >= W || row < 0 || row >= H) return true;
            return blocked[x, row] && cells[x, row] != Water;
        }

        /// Vrai si un mur (tout obstacle sauf l'eau, ou le bord de la carte) touche le carré de demi-côté « r »
        /// autour de « p ». Un bond s'arrête devant un mur, alors qu'il peut survoler un coin d'étang.
        public static bool Solid(Vector2 p, float r)
        {
            return SolidAt(p.x - r, p.y - r) || SolidAt(p.x + r, p.y - r)
                || SolidAt(p.x - r, p.y + r) || SolidAt(p.x + r, p.y + r);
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

        /// Retire la carte en cours (retour à l'écran titre).
        public static void Unload()
        {
            var g = Game.I;
            if (root != null) Object.Destroy(root);
            root = null;
            map = null;
            exitAcc.Clear();
            g.mobs.Clear();
            g.npcs.Clear();
        }

        public static void Load(string id, char spawn)
        {
            var g = Game.I;
            if (root != null) Object.Destroy(root);
            g.mobs.Clear();
            g.npcs.Clear();
            exitAcc.Clear();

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
                    }

                    string eid;
                    if (map.npcs.TryGetValue(c, out eid))
                    {
                        var n = Npc.Create(Database.Npcs[eid], p);
                        n.transform.SetParent(root.transform, true);
                        g.npcs.Add(n);
                    }
                    else if (map.mobs.TryGetValue(c, out eid) && !g.bosses.Contains(eid)
                             && (map.packs == null || Database.Monsters[eid].boss))
                    {
                        // Carte à meutes : la grille ne place plus que les boss (voir plus bas).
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
                    }
                }
            }

            BuildMiniMap();
            g.mapId = id;
            g.PlaceParty(spawnPos);
            g.RefreshMarkers();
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

    /// Personnage non joueur : nom au-dessus de la tête, marqueur de quête ( ! ou ? ).
    public class Npc : MonoBehaviour
    {
        public NpcDef def;
        TextMesh marker;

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
            Art.WorldText(go.transform, d.name, new Color(0.85f, 0.88f, 1f), 0.26f, new Vector3(0, top + 0.2f, 0));
            n.marker = Art.WorldText(go.transform, "", Color.yellow, 0.6f, new Vector3(0, top + 0.7f, 0));
            return n;
        }

        public void SetMarker(string s, Color c)
        {
            marker.text = s;
            marker.color = c;
        }
    }
}

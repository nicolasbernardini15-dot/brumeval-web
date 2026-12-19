using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    public enum Shape { Tile, Block, Disc, Diamond, Glow, Vignette, Ring }

    /// Fournit les sprites. Si une image existe dans Assets/Resources/Sprites/<id>.png, elle est utilisée ;
    /// sinon une forme provisoire est générée, en attendant les vraies illustrations.
    public static class Art
    {
        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Font font;

        public static Font Font
        {
            get
            {
                if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                return font;
            }
        }

        public static Sprite White
        {
            get { return Get("_white", Shape.Tile, Color.white, false); }
        }

        public static Sprite Get(string id, Shape shape, Color color, bool noise = true)
        {
            Sprite s;
            if (cache.TryGetValue(id, out s) && s != null) return s;
            var real = Tex(id);
            if (real != null)
            {
                s = Sprite.Create(real, new Rect(0, 0, real.width, real.height), new Vector2(0.5f, 0.5f), real.height);
                cache[id] = s;
                return s;
            }
            s = Generate(id, shape, color, noise);
            cache[id] = s;
            return s;
        }

        static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                return ((h ^ (h >> 16)) & 0xffff) / 65535f;
            }
        }

        static Sprite Generate(string id, Shape shape, Color color, bool noise)
        {
            int n = (shape == Shape.Glow || shape == Shape.Vignette || shape == Shape.Ring) ? 64 : 32;
            var px = new Color32[n * n];
            float c = (n - 1) * 0.5f;
            int seed = id.GetHashCode();
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = color.a;
                    float k = noise ? 1f + (Hash(x, y, seed) - 0.5f) * 0.14f : 1f;
                    switch (shape)
                    {
                        case Shape.Block:
                            if (x < 2 || y < 2 || x >= n - 2 || y >= n - 2) k *= 0.6f;
                            else if (y > n - 7) k *= 1.25f;
                            break;
                        case Shape.Disc:
                            if (d > 0.92f) a = 0f;
                            else if (d > 0.76f) k *= 0.55f;
                            else if (dx < -0.1f && dy > 0.15f && d < 0.6f) k *= 1.25f;
                            break;
                        case Shape.Diamond:
                            float md = Mathf.Abs(dx) + Mathf.Abs(dy);
                            if (md > 0.95f) a = 0f;
                            else if (md > 0.75f) k *= 0.55f;
                            break;
                        case Shape.Glow:
                            a = color.a * Mathf.Clamp01(1f - d) * Mathf.Clamp01(1f - d);
                            k = 1f;
                            break;
                        case Shape.Vignette:
                            a = color.a * Mathf.Clamp01((d - 0.55f) / 0.85f);
                            k = 1f;
                            break;
                        case Shape.Ring:
                            // Anneau au sol (sélection du héros, cible) : bord net, centre vide.
                            a = color.a * Mathf.Clamp01(1f - Mathf.Abs(d - 0.8f) / 0.12f);
                            k = 1f;
                            break;
                    }
                    px[y * n + x] = new Color(color.r * k, color.g * k, color.b * k, a);
                }
            }
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = (shape == Shape.Glow || shape == Shape.Vignette || shape == Shape.Ring) ? FilterMode.Bilinear : FilterMode.Point;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply();
            var sp = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            sp.name = id;
            return sp;
        }

        static readonly Dictionary<string, Sprite[]> sheets = new Dictionary<string, Sprite[]>();
        static readonly Dictionary<string, Texture2D> textures = new Dictionary<string, Texture2D>();

        public static Texture2D Texture(string id) { return Tex(id); }

        // --- Vignettes de l'encyclopédie (bêta 0.14). L'encyclopédie montre tout dès le début : 11 monstres,
        // 13 PNJ et 5 cartes peintes, soit plus de 100 Mo d'images si on les chargeait en grand (Safari sur iPhone
        // recharge la page quand la mémoire grimpe). On en garde donc une petite copie (192 points de large,
        // environ 150 Ko) et la grande image est aussitôt rendue, sauf si le jeu s'en sert déjà.
        const int ThumbSize = 192;
        static readonly Dictionary<string, Texture2D> thumbs = new Dictionary<string, Texture2D>();
        static readonly List<string> thumbQueue = new List<string>();

        /// Vignette de l'image Sprites/<id>. Null tant qu'elle n'est pas prête (elle est fabriquée par ThumbStep,
        /// une par image, hors du dessin de l'interface) ou si l'image n'existe pas : l'appelant a son repli.
        public static Texture2D Thumb(string id)
        {
            Texture2D t;
            if (string.IsNullOrEmpty(id)) return null;
            if (thumbs.TryGetValue(id, out t)) return t;
            thumbs[id] = null;
            thumbQueue.Add(id);
            return null;
        }

        /// Fabrique la prochaine vignette demandée (une seule par appel). À appeler depuis Update, pas depuis
        /// OnGUI : on change de cible de rendu le temps de la copie.
        public static void ThumbStep()
        {
            if (thumbQueue.Count == 0) return;
            string id = thumbQueue[0];
            thumbQueue.RemoveAt(0);
            Texture2D src;
            // « borrowed » : le jeu a déjà cette image en mémoire (monstre de la carte, PNJ du village) : on s'en
            // sert sans la rendre. Sinon on la charge juste le temps de la copie.
            bool borrowed = textures.TryGetValue(id, out src) && src != null;
            if (!borrowed) src = Resources.Load<Texture2D>("Sprites/" + id);
            if (src == null) return;
            int w = ThumbSize, h = Mathf.Max(1, Mathf.RoundToInt(ThumbSize * (float)src.height / Mathf.Max(1, src.width)));
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            var before = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            var thumb = new Texture2D(w, h, TextureFormat.RGBA32, false);
            thumb.ReadPixels(new Rect(0f, 0f, w, h), 0, 0);
            thumb.Apply(false, true);
            thumb.wrapMode = TextureWrapMode.Clamp;
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);
            thumbs[id] = thumb;
            if (!borrowed) Resources.UnloadAsset(src);
        }

        static Texture2D Tex(string id)
        {
            Texture2D t;
            if (textures.TryGetValue(id, out t)) return t;
            t = Resources.Load<Texture2D>("Sprites/" + id);
            textures[id] = t;
            return t;
        }

        /// Feuille de personnage 2x2 (haut-gauche : face, haut-droite : dos, bas-gauche : gauche, bas-droite : droite).
        /// Renvoie [bas, haut, gauche, droite] ou null si l'image n'existe pas. « units » = taille d'une case de la feuille.
        public static Sprite[] Sheet(string id, float units)
        {
            Sprite[] s;
            if (sheets.TryGetValue(id, out s)) return s;
            var t = Tex(id);
            if (t != null)
            {
                float w = t.width * 0.5f, h = t.height * 0.5f, ppu = h / units;
                var piv = new Vector2(0.5f, 0.42f);
                s = new[]
                {
                    Sprite.Create(t, new Rect(0, h, w, h), piv, ppu),
                    Sprite.Create(t, new Rect(w, h, w, h), piv, ppu),
                    Sprite.Create(t, new Rect(0, 0, w, h), piv, ppu),
                    Sprite.Create(t, new Rect(w, 0, w, h), piv, ppu)
                };
            }
            sheets[id] = s;
            return s;
        }

        /// Feuille de profils immobiles, facultative (heros_<classe>_profil.png, 1024 x 512) : deux cases côte à
        /// côte, profil gauche puis profil droit, pieds joints. Même échelle et même point d'ancrage que les cases
        /// de la feuille de repos. Renvoie [gauche, droite], ou null si l'image n'existe pas.
        public static Sprite[] SideSheet(string id, float units)
        {
            string key = id + "@profils";
            Sprite[] s;
            if (sheets.TryGetValue(key, out s)) return s;
            var t = Tex(id);
            if (t != null)
            {
                float w = t.width * 0.5f, h = t.height, ppu = h / units;
                var piv = new Vector2(0.5f, 0.42f);
                s = new[]
                {
                    Sprite.Create(t, new Rect(0, 0, w, h), piv, ppu),
                    Sprite.Create(t, new Rect(w, 0, w, h), piv, ppu)
                };
            }
            sheets[key] = s;
            return s;
        }

        /// Planche d'effets 2x2 (fx_coups : croissant fin, grand croissant, éclat en étoile, onde ronde), dans
        /// l'ordre haut-gauche, haut-droite, bas-gauche, bas-droite. Chaque case fait 1 unité de haut, pivot au
        /// centre : on la met à l'échelle au moment de l'utiliser. Null si l'image n'existe pas.
        public static Sprite[] Quad(string id)
        {
            string key = id + "@quad";
            Sprite[] q;
            if (sheets.TryGetValue(key, out q)) return q;
            var t = Tex(id);
            if (t != null)
            {
                float w = t.width * 0.5f, h = t.height * 0.5f;
                var piv = new Vector2(0.5f, 0.5f);
                q = new[]
                {
                    Sprite.Create(t, new Rect(0, h, w, h), piv, h),
                    Sprite.Create(t, new Rect(w, h, w, h), piv, h),
                    Sprite.Create(t, new Rect(0, 0, w, h), piv, h),
                    Sprite.Create(t, new Rect(w, 0, w, h), piv, h)
                };
            }
            sheets[key] = q;
            return q;
        }

        /// Secteur de disque blanc (annonce d'une attaque en cône), ouvert de « angleDeg » degrés autour de la
        /// droite de l'image. 1 unité de côté, pivot au centre (la pointe du cône) : on le tourne et on l'étire
        /// (rayon x 2) au moment de l'utiliser. Fabriqué une fois par angle.
        public static Sprite Sector(int angleDeg)
        {
            string key = "fx_secteur_" + angleDeg;
            Sprite sp;
            if (cache.TryGetValue(key, out sp) && sp != null) return sp;
            const int n = 128;
            float c = (n - 1) * 0.5f, half = angleDeg * 0.5f;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float off = Mathf.Abs(Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
                    // Bord adouci sur le rayon et sur les deux côtés du cône.
                    float a = Mathf.Clamp01((1f - d) * 24f) * Mathf.Clamp01((half - off) * 0.5f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            }
            sp = MakeSprite(key, px, n);
            cache[key] = sp;
            return sp;
        }

        /// Anneau plein blanc (annonce d'une attaque en anneau) : plein entre « inner01 » x le rayon et le bord,
        /// vide au centre (la zone sûre). 1 unité de côté, pivot au centre.
        public static Sprite Annulus(float inner01)
        {
            int step = Mathf.Clamp(Mathf.RoundToInt(inner01 * 20f), 0, 19);     // un anneau par vingtième : peu d'images
            string key = "fx_couronne_" + step;
            Sprite sp;
            if (cache.TryGetValue(key, out sp) && sp != null) return sp;
            const int n = 128;
            float c = (n - 1) * 0.5f, inner = step / 20f;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++)
                {
                    float dx = (x - c) / c, dy = (y - c) / c;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) * 24f) * Mathf.Clamp01((d - inner) * 24f);
                    px[y * n + x] = new Color(1f, 1f, 1f, a);
                }
            }
            sp = MakeSprite(key, px, n);
            cache[key] = sp;
            return sp;
        }

        static Sprite MakeSprite(string name, Color32[] px, int n)
        {
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.SetPixels32(px);
            tex.Apply();
            var made = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), n);
            made.name = name;
            return made;
        }

        /// Image unique (PNJ, monstre) ramenée à « units » unités de haut. Null si absente.
        public static Sprite Single(string id, float units)
        {
            string key = id + "@" + units;
            Sprite sp;
            if (cache.TryGetValue(key, out sp)) return sp;
            var t = Tex(id);
            if (t != null) sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.42f), t.height / units);
            cache[key] = sp;
            return sp;
        }

        /// Carte peinte étirée sur la grille de la zone (largeur = W cases). Null si absente.
        public static Sprite MapBackground(string id, int widthInCells)
        {
            string key = id + "@map";
            Sprite sp;
            if (cache.TryGetValue(key, out sp)) return sp;
            var t = Tex(id);
            if (t != null) sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.width / (float)widthInCells);
            cache[key] = sp;
            return sp;
        }

        // ------------------------------------------------------------------ images d'interface (bêta 0.8)
        // Cadres, cases, boutons et silhouettes dans Assets/Resources/UI ; icônes de compétences (comp_<id>) et
        // d'objets (obj_<id>) dans Assets/Resources/Icons. Chaque image est cherchée une seule fois ; une image
        // absente est retenue comme telle (null) et l'interface garde alors son dessin de secours.

        static readonly Dictionary<string, Texture2D> uiImages = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Texture2D> icons = new Dictionary<string, Texture2D>();
        static int[] frameMargins;

        /// Image d'interface Assets/Resources/UI/<name>. Null si elle n'existe pas.
        public static Texture2D UiImage(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Texture2D t;
            if (uiImages.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("UI/" + name);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;      // pas de liseré du bord opposé sur une tranche
            uiImages[name] = t;
            return t;
        }

        /// Icône Assets/Resources/Icons/<name> (« comp_tourbillon », « obj_potion_soin »…). Null si elle n'existe pas.
        public static Texture2D Icon(string name)
        {
            if (string.IsNullOrEmpty(name)) return null;
            Texture2D t;
            if (icons.TryGetValue(name, out t)) return t;
            t = Resources.Load<Texture2D>("Icons/" + name);
            if (t != null) t.wrapMode = TextureWrapMode.Clamp;
            icons[name] = t;
            return t;
        }

        /// Image d'interface posée dans le monde (portail). « units » = hauteur en cases, « pivotY » = hauteur du
        /// point d'ancrage (0 = bas de l'image, 0,5 = centre). Null si l'image n'existe pas.
        public static Sprite UiSprite(string name, float units, float pivotY)
        {
            string key = "ui:" + name + "@" + units + "@" + pivotY;
            Sprite sp;
            if (cache.TryGetValue(key, out sp)) return sp;
            var t = UiImage(name);
            if (t != null) sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, pivotY), t.height / units);
            cache[key] = sp;
            return sp;
        }

        /// Icône (Assets/Resources/Icons) posée dans le monde : butin au sol. « units » = hauteur en cases.
        /// Null si l'image n'existe pas.
        public static Sprite IconSprite(string name, float units)
        {
            if (string.IsNullOrEmpty(name)) return null;
            string key = "icone:" + name + "@" + units;
            Sprite sp;
            if (cache.TryGetValue(key, out sp)) return sp;
            var t = Icon(name);
            if (t != null) sp = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.5f), t.height / units);
            cache[key] = sp;
            return sp;
        }

        /// Copie d'une image d'interface avec un rond découpé : « keepInside » garde seulement l'intérieur du rond
        /// (tourbillon du portail), sinon le rond devient un trou (cadre de portrait : le visage se voit à travers).
        /// Centre « cx, cy » en parts de l'image, depuis le coin haut-gauche ; « radius » et « feather » (bord
        /// adouci) en parts de la largeur. Faite une fois par « key », hors du dessin de l'interface : l'image
        /// d'origine n'est pas lisible depuis le code, on la recopie donc en passant par la carte graphique.
        /// Null si l'image d'origine manque.
        public static Texture2D Masked(Texture2D src, string key, float cx, float cy, float radius, float feather, bool keepInside)
        {
            if (src == null) return null;
            Texture2D t;
            if (ui.TryGetValue(key, out t) && t != null) return t;
            int w = src.width, h = src.height;
            var before = RenderTexture.active;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            t = new Texture2D(w, h, TextureFormat.RGBA32, false);
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = before;
            RenderTexture.ReleaseTemporary(rt);

            var px = t.GetPixels32();
            // Dans une texture, la ligne 0 est en bas : « cy » est compté depuis le haut.
            float pcx = cx * w, pcy = (1f - cy) * h, r = radius * w, f = Mathf.Max(1f, feather * w);
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float dx = x + 0.5f - pcx, dy = y + 0.5f - pcy;
                    float inside = Mathf.Clamp01((r - Mathf.Sqrt(dx * dx + dy * dy)) / f);
                    int i = y * w + x;
                    px[i].a = (byte)(px[i].a * (keepInside ? inside : 1f - inside));
                }
            }
            t.SetPixels32(px);
            t.Apply();
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.name = key;
            ui[key] = t;
            return t;
        }

        public const int FrameMarginDefault = 120;

        /// Marges du cadre de fenêtre (UI/cadre) pour le dessin en 9 tranches : gauche, haut, droite, bas, en pixels
        /// de l'image. Lues dans UI/cadre_marges.txt (« gauche haut droite bas ») ; 120 partout si le fichier manque
        /// ou se lit mal. Deux nombres de plus, facultatifs : largeur et hauteur de l'image d'origine. S'ils sont
        /// là et qu'Unity a changé la taille de l'image à l'import, les marges sont remises à l'échelle.
        public static int[] FrameMargins
        {
            get
            {
                if (frameMargins != null) return frameMargins;
                var m = new[] { FrameMarginDefault, FrameMarginDefault, FrameMarginDefault, FrameMarginDefault };
                var file = Resources.Load<TextAsset>("UI/cadre_marges");
                if (file != null && !string.IsNullOrEmpty(file.text))
                {
                    string[] parts = file.text.Split(new[] { ' ', '\t', '\n', '\r', ',', ';' }, System.StringSplitOptions.RemoveEmptyEntries);
                    var read = new int[6];
                    int n = 0;
                    for (int i = 0; i < parts.Length && n < read.Length; i++)
                    {
                        int v;
                        if (int.TryParse(parts[i], out v) && v >= 0) read[n++] = v;
                    }
                    if (n >= 4)
                    {
                        for (int i = 0; i < 4; i++) m[i] = read[i];
                        var tex = UiImage("cadre");
                        if (n >= 6 && tex != null && read[4] > 0 && read[5] > 0)
                        {
                            float kx = tex.width / (float)read[4], ky = tex.height / (float)read[5];
                            m[0] = Mathf.RoundToInt(m[0] * kx);
                            m[2] = Mathf.RoundToInt(m[2] * kx);
                            m[1] = Mathf.RoundToInt(m[1] * ky);
                            m[3] = Mathf.RoundToInt(m[3] * ky);
                        }
                    }
                }
                frameMargins = m;
                return frameMargins;
            }
        }

        // ------------------------------------------------------------------ formes d'interface
        // Formes simples générées une seule fois (disque, anneau, flèche, cadre arrondi). Ce ne sont pas des
        // illustrations : elles sont blanches et teintées au moment du dessin, sauf les cadres (couleurs fixes).

        static readonly Dictionary<string, Texture2D> ui = new Dictionary<string, Texture2D>();

        static Texture2D UiTex(string key, int n, System.Func<float, float, Color> pixel)
        {
            Texture2D t;
            if (ui.TryGetValue(key, out t) && t != null) return t;
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    px[y * n + x] = pixel(x + 0.5f, y + 0.5f);
            t = new Texture2D(n, n, TextureFormat.RGBA32, false);
            t.filterMode = FilterMode.Bilinear;
            t.wrapMode = TextureWrapMode.Clamp;
            t.SetPixels32(px);
            t.Apply();
            t.name = key;
            ui[key] = t;
            return t;
        }

        /// Disque plein blanc aux bords adoucis (fond des boutons ronds, manette).
        public static Texture2D UiDisc
        {
            get
            {
                return UiTex("ui_disque", 128, (x, y) =>
                {
                    float d = Mathf.Sqrt((x - 64f) * (x - 64f) + (y - 64f) * (y - 64f));
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((62f - d) / 1.5f));
                });
            }
        }

        /// Contour de disque blanc (bord des boutons ronds).
        public static Texture2D UiRing
        {
            get
            {
                return UiTex("ui_anneau", 128, (x, y) =>
                {
                    float d = Mathf.Sqrt((x - 64f) * (x - 64f) + (y - 64f) * (y - 64f));
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((3.2f - Mathf.Abs(d - 59f)) / 1.5f));
                });
            }
        }

        /// Halo blanc très doux, plein au centre et transparent au bord (lueur derrière un héros, ombre au sol,
        /// éclat d'un médaillon). On le teinte et on l'étire au moment du dessin.
        public static Texture2D UiGlow
        {
            get
            {
                return UiTex("ui_halo", 128, (x, y) =>
                {
                    float d = Mathf.Sqrt((x - 64f) * (x - 64f) + (y - 64f) * (y - 64f)) / 64f;
                    float a = Mathf.Clamp01(1f - d);
                    return new Color(1f, 1f, 1f, a * a);
                });
            }
        }

        /// Voile blanc transparent au centre et plein sur les bords (bords de l'écran rougis quand le héros
        /// prend un gros coup). On le teinte et on l'étire sur tout l'écran.
        public static Texture2D UiVignette
        {
            get
            {
                return UiTex("ui_vignette", 64, (x, y) =>
                {
                    float dx = (x - 32f) / 32f, dy = (y - 32f) / 32f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((d - 0.6f) / 0.6f));
                });
            }
        }

        // ------------------------------------------------------------------ fond flouté
        // Copie floue d'une image (carte peinte derrière le choix du héros). L'image est réduite par étapes
        // jusqu'à une toute petite taille ; l'écran l'agrandit ensuite en la lissant, ce qui donne le flou.
        // Fait une seule fois par image, hors du dessin de l'interface (voir Hud.Tick).

        const int BlurW = 192, BlurH = 108;
        static readonly Dictionary<string, RenderTexture> blurs = new Dictionary<string, RenderTexture>();

        /// Version floue de l'image « id ». Renvoie l'image d'origine si le flou n'a pas pu être fabriqué,
        /// et null si l'image n'existe pas.
        public static Texture Blurred(string id)
        {
            var src = Tex(id);
            if (src == null) return null;
            RenderTexture rt;
            blurs.TryGetValue(id, out rt);
            if (rt != null && rt.IsCreated()) return rt;

            if (rt == null)
            {
                rt = new RenderTexture(BlurW, BlurH, 0);
                rt.filterMode = FilterMode.Bilinear;
                rt.wrapMode = TextureWrapMode.Clamp;
                rt.name = id + "_flou";
                blurs[id] = rt;
            }
            // Le navigateur peut vider cette image (onglet en arrière-plan) : on la refabrique alors ici.
            if (!rt.Create()) return src;

            var before = RenderTexture.active;
            var a = RenderTexture.GetTemporary(BlurW * 4, BlurH * 4, 0);
            var b = RenderTexture.GetTemporary(BlurW * 2, BlurH * 2, 0);
            a.filterMode = FilterMode.Bilinear;
            b.filterMode = FilterMode.Bilinear;
            Graphics.Blit(src, a);
            Graphics.Blit(a, b);
            Graphics.Blit(b, rt);
            RenderTexture.ReleaseTemporary(a);
            RenderTexture.ReleaseTemporary(b);
            RenderTexture.active = before;
            return rt;
        }

        public const int ArrowSteps = 24;       // une flèche tous les 15 degrés

        /// Triangle blanc déjà tourné (flèche d'objectif, flèche de dialogue). « step » va de 0 à ArrowSteps - 1 :
        /// 0 pointe vers la droite, puis on tourne vers le HAUT de l'écran (sens inverse des aiguilles d'une montre).
        /// Les flèches sont dessinées dans le bon sens dès la création : aucune rotation au moment de l'affichage.
        public static Texture2D UiArrow(int step)
        {
            step = ((step % ArrowSteps) + ArrowSteps) % ArrowSteps;
            float ang = step * (2f * Mathf.PI / ArrowSteps);
            float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
            return UiTex("ui_fleche_" + step, 64, (x, y) =>
            {
                // Dans une texture, la ligne 0 est en bas : y monte vers le haut de l'écran.
                float px = x - 32f, py = y - 32f;
                float u = px * ca + py * sa;            // le long de la flèche
                float v = -px * sa + py * ca;           // en travers
                float back = u + 20f;
                float side = (24f - u) * 0.55f - Mathf.Abs(v);
                return new Color(1f, 1f, 1f, Mathf.Clamp01(Mathf.Min(back, side) / 1.5f));
            });
        }

        /// Petit losange blanc (repère de quête principale).
        public static Texture2D UiDiamond
        {
            get
            {
                return UiTex("ui_losange", 32, (x, y) =>
                {
                    float d = Mathf.Abs(x - 16f) + Mathf.Abs(y - 16f);
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((14f - d) / 1.5f));
                });
            }
        }

        /// Petite étoile blanche à cinq branches, pointe en haut (marque des légendaires, bêta 0.13), à teinter.
        /// Dessinée par le code : le caractère « étoile » n'existe pas dans la police de la version web.
        public static Texture2D UiStar
        {
            get
            {
                return UiTex("ui_etoile", 64, (x, y) =>
                {
                    const float step = 2f * Mathf.PI / 5f, half = Mathf.PI / 5f, outer = 30f, inner = 13f;
                    float dx = x - 32f, dy = y - 32f;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    // Angle depuis la pointe la plus proche (0) jusqu'au creux voisin (un dixième de tour).
                    float phi = Mathf.Abs(Mathf.Repeat(Mathf.Atan2(dy, dx) - Mathf.PI * 0.5f + half, step) - half);
                    float edge = outer * inner * Mathf.Sin(half) / (outer * Mathf.Sin(phi) + inner * Mathf.Sin(half - phi));
                    return new Color(1f, 1f, 1f, Mathf.Clamp01((edge - r) / 1.5f));
                });
            }
        }

        /// Cadre aux coins arrondis (48 px, coins de 12 px : à étirer avec une bordure de 14).
        public static Texture2D UiBox(string key, Color fill, Color border)
        {
            return UiTex("ui_cadre_" + key, 48, (x, y) =>
            {
                // Distance signée au bord d'un rectangle arrondi (négative à l'intérieur).
                float qx = Mathf.Abs(x - 24f) - 12f, qy = Mathf.Abs(y - 24f) - 12f;
                float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
                float d = Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - 12f;
                Color c = Color.Lerp(fill, border, Mathf.Clamp01(d + 3.5f));
                c.a *= Mathf.Clamp01(0.5f - d);
                return c;
            });
        }

        static Material flashMat;
        static bool flashTried;

        /// Matériau « silhouette unie » pour le flash blanc des monstres touchés : on réutilise le shader des
        /// textes (il ne garde que la transparence de l'image), donc rien à ajouter au projet. Null si indisponible.
        public static Material FlashMaterial
        {
            get
            {
                if (!flashTried)
                {
                    flashTried = true;
                    var fm = Font != null ? Font.material : null;
                    if (fm != null && fm.shader != null) flashMat = new Material(fm.shader);
                }
                return flashMat;
            }
        }

        /// Texte dans le monde (noms, dégâts, marqueurs de quête). « size » = hauteur approximative en unités.
        public static TextMesh WorldText(Transform parent, string s, Color color, float size, Vector3 localPos)
        {
            var go = new GameObject("txt");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            var tm = go.AddComponent<TextMesh>();
            tm.font = Font;
            tm.fontSize = 64;
            tm.characterSize = size * 10f / 64f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.text = s;
            var mr = go.GetComponent<MeshRenderer>();
            mr.sharedMaterial = Font.material;
            mr.sortingOrder = 6000;
            return tm;
        }
    }
}

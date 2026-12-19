using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Petits effets : textes flottants, chiffres de dégâts, ondes de choc, traces de lame, particules,
    /// annonces d'attaque au sol, pièces, projectiles, pièges.
    /// Bêta 0.10 : les effets courts (ondes, traits, poussières, particules, éclats) et les chiffres de dégâts
    /// passent par une réserve d'objets réutilisés : rien n'est créé ni détruit à chaque coup (version web sur
    /// iPhone). Les particules ont un plafond (Feel.FxBudget) ; les traces, éclats, chiffres et annonces
    /// passent toujours.
    public static class Fx
    {
        public const int GroundOrder = 5;   // au-dessus de la carte peinte, sous les personnages
        const int TelegraphOrder = 7;       // les annonces au sol passent devant les particules de sol
        const int AirOrder = 5500;          // au-dessus des personnages
        // Couleurs des annonces des sorts du groupe (les annonces rouges sont celles des monstres).
        static readonly Color AllyEdge = new Color(1f, 0.85f, 0.4f, 0.9f);
        static readonly Color AllyFill = new Color(1f, 0.8f, 0.35f, 0.4f);
        const int SlashSegs = 11;           // petits traits du croissant d'un coup de mêlée (sans la planche d'effets)
        const float SlashLife = 0.22f;
        const string SheetId = "fx_coups";  // planche d'effets peinte : croissant, grand croissant, étoile, onde

        static readonly Stack<FxBit> pool = new Stack<FxBit>();
        static readonly Stack<DmgNumber> numPool = new Stack<DmgNumber>();
        static readonly List<DmgNumber> numLive = new List<DmgNumber>();
        static readonly string[] ints = new string[1000];
        static int particles;               // particules comptées dans le budget, en ce moment à l'écran

        // ------------------------------------------------------------------ réserve d'objets

        /// Sort un objet d'effet de la réserve (ou en fabrique un), prêt à être réglé puis lancé par Play.
        static FxBit Bit(Sprite sprite, Vector2 pos, Color c, int order)
        {
            FxBit b = null;
            // Un objet détruit entre-temps (cas rare) est simplement ignoré.
            while (pool.Count > 0 && b == null) b = pool.Pop();
            if (b == null)
            {
                var go = new GameObject("fx");
                b = go.AddComponent<FxBit>();
                b.sr = go.AddComponent<SpriteRenderer>();
            }
            else b.gameObject.SetActive(true);
            var tr = b.transform;
            tr.position = new Vector3(pos.x, pos.y, 0f);
            tr.rotation = Quaternion.identity;
            tr.localScale = Vector3.one;
            b.sr.sprite = sprite;
            b.sr.color = c;
            b.sr.sortingOrder = order;
            b.sr.flipX = false;
            b.sr.flipY = false;
            b.counted = false;
            return b;
        }

        /// Rend un objet d'effet à la réserve (appelé par FxBit à la fin de sa vie).
        public static void Release(FxBit b)
        {
            if (b == null) return;
            if (b.counted)
            {
                b.counted = false;
                particles = Mathf.Max(0, particles - 1);
            }
            b.gameObject.SetActive(false);
            pool.Push(b);
        }

        /// Vrai s'il reste de la place pour une particule de plus (budget d'effets, réduit par l'option Effets).
        static bool Room()
        {
            return particles < (Settings.fxLow ? Feel.FxBudgetLow : Feel.FxBudget);
        }

        static Sprite Halo { get { return Art.Get("fx_halo", Shape.Glow, Color.white); } }

        // ------------------------------------------------------------------ textes et chiffres

        public static void Text(Vector2 pos, string s, Color c, float size = Feel.TextNote)
        {
            var tm = Art.WorldText(null, s, c, size, new Vector3(pos.x + Random.Range(-0.2f, 0.2f), pos.y + 0.6f, 0));
            tm.gameObject.AddComponent<Floater>();
        }

        /// Nombre entier en texte, sans rien fabriquer pour les valeurs courantes.
        static string IntText(int n)
        {
            if (n < 0 || n >= ints.Length) return n.ToString();
            if (ints[n] == null) ints[n] = n.ToString();
            return ints[n];
        }

        /// Chiffre de dégâts sur « tgt ». « style » : Feel.NumLead, NumHeavy, NumCrit, NumAlly ou NumHurt (dégâts
        /// reçus par un héros). « away » : direction opposée à celui qui frappe (le chiffre part un peu de ce
        /// côté). Plusieurs coups sur la même cible en moins de 0,25 s ne font qu'un chiffre, qui grossit.
        public static void Number(Actor tgt, float dmg, int style, Vector2 away)
        {
            if (tgt == null) return;
            var cur = tgt.dmgNum;
            if (cur != null && cur.isActiveAndEnabled && ReferenceEquals(cur.owner, tgt) && style != Feel.NumHurt
                && cur.style != Feel.NumHurt && Time.time - cur.lastAdd < Feel.NumMerge)
            {
                cur.Add(dmg, style);
                return;
            }
            // Plafond : on retire d'abord le plus ancien chiffre d'un compagnon, sinon le plus ancien tout court.
            if (numLive.Count >= Feel.MaxNumbers)
            {
                int drop = 0;
                for (int i = 0; i < numLive.Count; i++)
                    if (numLive[i].style == Feel.NumAlly) { drop = i; break; }
                Release(numLive[drop]);
            }
            DmgNumber n = null;
            while (numPool.Count > 0 && n == null) n = numPool.Pop();
            if (n == null)
            {
                var tm = Art.WorldText(null, "", Color.white, 0.4f, Vector3.zero);
                n = tm.gameObject.AddComponent<DmgNumber>();
                n.main = tm;
                // Ombre sombre décalée : c'est elle qui rend les chiffres lisibles sur la carte peinte.
                n.shade = Art.WorldText(tm.transform, "", Color.black, 0.4f, new Vector3(Feel.NumShadow, -Feel.NumShadow, 0f));
                var mr = n.shade.GetComponent<MeshRenderer>();
                if (mr != null) mr.sortingOrder = 5999;
            }
            else n.gameObject.SetActive(true);
            numLive.Add(n);
            tgt.dmgNum = n;
            n.Show(tgt, dmg, style, away);
        }

        /// Rend un chiffre à la réserve (fin de vie, ou plafond atteint).
        public static void Release(DmgNumber n)
        {
            if (n == null) return;
            numLive.Remove(n);
            if (n.owner != null && ReferenceEquals(n.owner.dmgNum, n)) n.owner.dmgNum = null;
            n.owner = null;
            n.gameObject.SetActive(false);
            numPool.Push(n);
        }

        /// Texte d'un total de dégâts (appelé par DmgNumber).
        public static string DamageText(float total) { return IntText(Mathf.Max(1, Mathf.RoundToInt(total))); }

        // ------------------------------------------------------------------ ondes, traits, éclats

        public static void Ring(Vector2 pos, float radius, Color c, float life)
        {
            var b = Bit(Halo, pos, c, GroundOrder);
            b.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            b.Play(life, Vector2.zero, 0f, false, 1f);
        }

        /// Tache au sol aplatie qui s'efface (flaque d'un slime, lueur d'une lanterne), sous les annonces.
        public static void Puddle(Vector2 pos, float width, float height, Color c, float life)
        {
            var b = Bit(Halo, pos, c, GroundOrder - 1);
            b.transform.localScale = new Vector3(width, height, 1f);
            b.Play(life, Vector2.zero, 0f, false, 1f);
        }

        /// Annonce d'une attaque de zone : contour à la taille réelle du coup, qui se remplit depuis le centre
        /// pendant « life » secondes. Le coup tombe quand la zone est pleine. Rouge pour un monstre (danger) ;
        /// « ally » : doré, pour un sort du groupe (le joueur ne doit pas le prendre pour une attaque à fuir).
        public static void Zone(Vector2 pos, float radius, float life, bool ally = false)
        {
            var go = new GameObject("annonce zone");
            go.transform.position = pos;

            var edge = new GameObject("contour");
            edge.transform.SetParent(go.transform, false);
            // Dans l'image d'anneau, le trait est à 0,4 unité du centre.
            edge.transform.localScale = Vector3.one * (radius / 0.4f);
            var er = edge.AddComponent<SpriteRenderer>();
            er.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            er.color = ally ? AllyEdge : new Color(1f, 0.25f, 0.15f, 0.9f);
            er.sortingOrder = TelegraphOrder + 1;

            var fill = new GameObject("remplissage");
            fill.transform.SetParent(go.transform, false);
            var fr = fill.AddComponent<SpriteRenderer>();
            fr.sprite = Halo;
            fr.color = ally ? AllyFill : new Color(1f, 0.2f, 0.1f, 0.6f);
            fr.sortingOrder = TelegraphOrder;

            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.grow = fill.transform;
            t.growSize = radius * 2f;
        }

        /// Annonce ronde d'une autre couleur que le rouge (cercle violet d'une invocation, eau qui bouillonne,
        /// disque bleu de la zone sûre). Renvoie l'objet : on peut le déplacer tant qu'il vit (cercle d'une
        /// plongée, qui suit le héros puis se fige).
        public static Transform ZoneColor(Vector2 pos, float radius, float life, Color edge, Color fill, bool grows)
        {
            var go = new GameObject("annonce zone");
            go.transform.position = pos;
            var eg = new GameObject("contour");
            eg.transform.SetParent(go.transform, false);
            eg.transform.localScale = Vector3.one * (radius / 0.4f);
            var er = eg.AddComponent<SpriteRenderer>();
            er.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            er.color = edge;
            er.sortingOrder = TelegraphOrder + 1;
            var fl = new GameObject("remplissage");
            fl.transform.SetParent(go.transform, false);
            fl.transform.localScale = Vector3.one * (radius * 2f);
            var fr = fl.AddComponent<SpriteRenderer>();
            fr.sprite = Halo;
            fr.color = fill;
            fr.sortingOrder = TelegraphOrder;
            var t = go.AddComponent<Telegraph>();
            t.life = life;
            if (grows)
            {
                t.grow = fl.transform;
                t.growSize = radius * 2f;
            }
            return go.transform;
        }

        /// Cercle rouge d'une attaque qui suit sa cible (plongée) : renvoie l'objet à déplacer.
        public static Transform ZoneMoving(Vector2 pos, float radius, float life)
        {
            return ZoneColor(pos, radius, life, new Color(1f, 0.25f, 0.15f, 0.9f), new Color(1f, 0.2f, 0.1f, 0.6f), true);
        }

        /// Annonce d'une attaque en cône : un secteur rouge à la taille réelle du coup, dont l'intérieur se
        /// remplit depuis la pointe pendant « life » secondes.
        public static void Cone(Vector2 pos, Vector2 dir, float radius, float angleDeg, float life)
        {
            var go = new GameObject("annonce cone");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg);
            var sector = Art.Sector(Mathf.RoundToInt(angleDeg));
            var eg = new GameObject("contour");
            eg.transform.SetParent(go.transform, false);
            eg.transform.localScale = Vector3.one * (radius * 2f);
            var er = eg.AddComponent<SpriteRenderer>();
            er.sprite = sector;
            er.color = new Color(1f, 0.25f, 0.15f, 0.3f);
            er.sortingOrder = TelegraphOrder;
            var fl = new GameObject("remplissage");
            fl.transform.SetParent(go.transform, false);
            var fr = fl.AddComponent<SpriteRenderer>();
            fr.sprite = sector;
            fr.color = new Color(1f, 0.2f, 0.1f, 0.5f);
            fr.sortingOrder = TelegraphOrder + 1;
            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.grow = fl.transform;
            t.growSize = radius * 2f;
        }

        /// Annonce d'une attaque en anneau : couronne rouge de « inner » à « outer » cases, de plus en plus vive.
        /// Le centre reste vide : c'est la zone sûre (voir Safe).
        public static void Donut(Vector2 pos, float inner, float outer, float life)
        {
            if (outer <= 0.01f) return;
            var go = new GameObject("annonce anneau");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * (outer * 2f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Annulus(inner / outer);
            sr.color = new Color(1f, 0.2f, 0.12f, 0.55f);
            sr.sortingOrder = TelegraphOrder;
            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.pulse = sr;
        }

        /// Disque bleu de la zone sûre au pied d'un boss pendant son attaque en anneau : « colle-toi à lui ».
        public static void Safe(Vector2 pos, float radius, float life)
        {
            ZoneColor(pos, radius, life, new Color(0.45f, 0.75f, 1f, 0.95f), new Color(0.3f, 0.6f, 1f, 0.35f), false);
        }

        /// Annonce d'une charge ou d'un tir en ligne : bande au sol entre deux points, de plus en plus vive.
        /// Rouge pour un monstre, dorée (« ally ») pour un sort du groupe.
        public static void Line(Vector2 from, Vector2 to, float width, float life, bool ally = false)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.0001f) return;
            var go = new GameObject("annonce ligne");
            go.transform.position = (from + to) * 0.5f;
            go.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            go.transform.localScale = new Vector3(d.magnitude, width, 1f);
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.White;
            sr.color = ally ? AllyFill : new Color(1f, 0.2f, 0.12f, 0.55f);
            sr.sortingOrder = TelegraphOrder;
            var t = go.AddComponent<Telegraph>();
            t.life = life;
            t.pulse = sr;
        }

        /// Éclair d'un tir en ligne : bande claire qui s'efface en « life » secondes.
        public static void Beam(Vector2 from, Vector2 to, float width, Color c, float life)
        {
            Vector2 d = to - from;
            if (d.sqrMagnitude < 0.0001f) return;
            var b = Bit(Art.White, (from + to) * 0.5f, c, AirOrder);
            b.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            b.transform.localScale = new Vector3(d.magnitude, width, 1f);
            b.Play(life, Vector2.zero, 0f, false, 1f);
        }

        /// Image fantôme d'une lame : une barre fine, tournée de « angle » degrés, qui s'efface en « life » secondes.
        public static void Ghost(Vector2 pos, float angle, float length, float width, Color c, float life, int order)
        {
            var b = Bit(Art.White, pos, c, order);
            b.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            b.transform.localScale = new Vector3(length, width, 1f);
            b.Play(life, Vector2.zero, 0f, false, 1f);
        }

        /// Trace d'un coup de mêlée, version de secours (sans la planche d'effets) : un croissant lumineux sur
        /// l'arc du coup, fait de petits traits tangents. Le début de l'arc s'efface plus vite que la fin, ce qui
        /// donne l'impression d'un balayage rapide de la lame.
        public static void Slash(Vector2 pos, Vector2 dir, float reach, float arcDeg, Color c)
        {
            float mid = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float r = reach * 0.78f;
            float segLen = r * arcDeg * Mathf.Deg2Rad / (SlashSegs - 1) * 1.35f;
            for (int i = 0; i < SlashSegs; i++)
            {
                float k = i / (float)(SlashSegs - 1);                       // 0 = début du coup, 1 = fin
                float ang = mid + (k - 0.5f) * arcDeg;
                float rad = ang * Mathf.Deg2Rad;
                Vector2 o = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                float bell = 1f - Mathf.Abs(k - 0.5f) * 2f;                 // plus épais au milieu du croissant
                float width = 0.07f + 0.13f * bell;
                float life = SlashLife * (0.55f + 0.9f * k);
                // Halo de la couleur de la classe, puis cœur blanc plus fin par-dessus.
                Ghost(pos + o * r, ang + 90f, segLen, width * 1.9f, new Color(c.r, c.g, c.b, (0.45f + 0.3f * bell) * c.a), life, AirOrder);
                Ghost(pos + o * r, ang + 90f, segLen, width, new Color(1f, 1f, 1f, (0.7f + 0.3f * bell) * c.a), life, AirOrder + 1);
            }
        }

        /// Trace d'un coup de mêlée : le croissant peint de la planche d'effets (fin pour les coups 1 et 2, grand
        /// et épais pour le coup 3), teinté, posé sur l'arc du coup, plus une lame lumineuse qui balaie l'arc en
        /// laissant quelques images fantômes. « reverse » : balayage dans l'autre sens (coup 2). « order » :
        /// ordre de dessin (derrière le héros pour un coup vers le haut). « alpha » et « scale » : atténuation
        /// pour un compagnon. Sans la planche : la trace faite de petits traits.
        public static void SlashArc(Vector2 pos, Vector2 dir, float reach, float arcDeg, Color c, bool heavy, bool reverse, int order, float alpha, float scale)
        {
            float mid = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            float r = reach * 0.78f * scale;
            var sheet = Art.Quad(SheetId);
            if (sheet != null)
            {
                // Le croissant couvre la corde de l'arc ; au-delà de 180°, il ne s'élargit plus.
                float chord = 2f * r * Mathf.Sin(Mathf.Min(arcDeg, 180f) * 0.5f * Mathf.Deg2Rad);
                var b = Bit(sheet[heavy ? 1 : 0], pos + dir * (r * 0.72f), new Color(c.r, c.g, c.b, alpha), order);
                b.transform.rotation = Quaternion.Euler(0f, 0f, mid + Feel.SlashArtAngle);
                float size = Mathf.Max(0.6f, chord * Feel.SlashFill);
                b.transform.localScale = new Vector3(size, size, 1f);
                b.sr.flipY = reverse;
                b.Play(Feel.SlashLife * (heavy ? 1.3f : 1f), Vector2.zero, 0f, false, 1.12f);
            }
            else Slash(pos, dir, reach * scale, arcDeg, new Color(c.r, c.g, c.b, alpha));

            // Lame lumineuse : quelques barres du centre du héros jusqu'à la portée, réparties sur l'arc ; celles
            // de la fin du balayage durent plus longtemps, ce qui donne le sens du coup.
            float sweep = heavy ? Feel.BladeSweepHeavy : Feel.BladeSweep;
            float len = reach * scale;
            for (int i = 0; i < Feel.BladeGhosts; i++)
            {
                float k = i / (float)(Feel.BladeGhosts - 1);
                float ang = mid + (reverse ? 0.5f - k : k - 0.5f) * arcDeg;
                float rad = ang * Mathf.Deg2Rad;
                Vector2 o = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
                Ghost(pos + o * (len * 0.5f), ang, len, Feel.BladeWidth * (heavy ? 1.5f : 1f),
                    new Color(1f, 0.97f, 0.85f, (0.25f + 0.5f * k) * alpha), sweep + 0.08f * k, order);
            }
        }

        /// Éclat au point de contact d'un coup qui porte : l'étoile de la planche d'effets, ou un halo.
        public static void Spark(Vector2 at, float size, Color c, float life)
        {
            var sheet = Art.Quad(SheetId);
            var b = Bit(sheet != null ? sheet[2] : Halo, at, c, AirOrder + 2);
            b.transform.rotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
            b.transform.localScale = new Vector3(size, size, 1f);
            b.Play(life, Vector2.zero, 0f, false, 1.3f);
        }

        /// Onde de choc ronde (coup 3, mort par éclatement) : l'onde de la planche d'effets, ou un halo.
        public static void Wave(Vector2 at, float size, Color c, float life)
        {
            var sheet = Art.Quad(SheetId);
            var b = Bit(sheet != null ? sheet[3] : Halo, at, c, GroundOrder + 1);
            b.transform.localScale = new Vector3(size * 0.5f, size * 0.5f, 1f);
            b.Play(life, Vector2.zero, 0f, false, 2f);
        }

        /// Grain de poussière projeté : il file dans la direction « vel » en ralentissant et s'efface.
        public static void Dust(Vector2 pos, Vector2 vel, Color c)
        {
            if (!Room()) return;
            var b = Bit(Halo, pos, c, GroundOrder + 1);
            b.transform.localScale = Vector3.one * 0.22f;
            b.counted = true;
            particles++;
            b.Play(0.3f, vel, 0f, true, 1f);
        }

        /// Une particule : petit point de couleur lancé à la vitesse « vel », soumis à la gravité « gravity ».
        public static void Particle(Vector2 pos, Vector2 vel, Color c, float size, float life, float gravity)
        {
            if (!Room()) return;
            var b = Bit(Halo, pos, c, AirOrder - 1);
            b.transform.localScale = Vector3.one * size;
            b.counted = true;
            particles++;
            b.Play(life, vel, gravity, false, 1f);
        }

        /// Particules de matière au contact d'un coup (rien de gore : de petites gouttes sombres, des éclats,
        /// des gouttelettes, des spores). « dir » : sens du coup. Avec l'option Effets réduits : moitié moins.
        public static void Matter(int mat, Vector2 at, Vector2 dir, int count)
        {
            if (count <= 0) return;
            if (Settings.fxLow) count = (count + 1) / 2;
            mat = Mathf.Clamp(mat, 0, Feel.MatCount - 1);
            Color c = Feel.MatColor[mat];
            for (int i = 0; i < count; i++)
            {
                Vector2 jitter = Random.insideUnitCircle;
                switch (mat)
                {
                    case Feel.MatGelee:
                        // Gouttelettes : elles jaillissent vers le haut et retombent.
                        Particle(at, new Vector2(jitter.x * 1.4f + dir.x, Random.Range(2.4f, 4f)), c, 0.16f, 0.4f, 12f);
                        break;
                    case Feel.MatChampignon:
                    case Feel.MatBrume:
                        // Spores, volutes : elles montent lentement en flottant.
                        Particle(at + jitter * 0.2f, new Vector2(jitter.x * 0.5f, Random.Range(0.5f, 1.1f)), i % 2 == 0 ? c : Color.white, 0.14f, 0.6f, 0f);
                        break;
                    case Feel.MatChair:
                        // Petites gouttes sombres et touffes de poils, projetées dans le sens du coup.
                        Particle(at, dir * Random.Range(1.6f, 3f) + jitter * 1.1f + Vector2.up * 1.2f, i % 2 == 0 ? c : Feel.FurColor, 0.12f, 0.3f, 9f);
                        break;
                    default:
                        // Éclats (os, tourbe) : projetés, ils retombent.
                        Particle(at, dir * Random.Range(1.8f, 3.2f) + jitter * 1.2f + Vector2.up * 1.5f, c, 0.13f, 0.3f, 10f);
                        break;
                }
            }
        }

        /// Éclats projetés en étoile (mort par éclatement, tombe d'un monstre projeté).
        public static void Burst(Vector2 at, Color c, int count, float speed, float size, float life, float gravity)
        {
            if (Settings.fxLow) count = (count + 1) / 2;
            for (int i = 0; i < count; i++)
            {
                float ang = (i + Random.value) * (2f * Mathf.PI / Mathf.Max(1, count));
                Vector2 o = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Particle(at + o * 0.1f, o * speed * Random.Range(0.7f, 1.2f), c, size, life, gravity);
            }
        }

        /// Vrai si « p » est sur la bande qui part de « from » dans la direction « dir » (normalisée), longue de
        /// « length » et large de 2 x « halfWidth ».
        public static bool OnLine(Vector2 from, Vector2 dir, float length, Vector2 p, float halfWidth)
        {
            Vector2 rel = p - from;
            float along = Vector2.Dot(rel, dir);
            if (along < 0f || along > length) return false;
            return (rel - dir * along).sqrMagnitude <= halfWidth * halfWidth;
        }

        /// Petite pluie de pièces dorées quand un monstre lâche de l'or.
        public static void Coins(Vector2 pos, int count)
        {
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject("piece");
                go.transform.position = pos + Random.insideUnitCircle * 0.15f;
                go.transform.localScale = Vector3.one * 0.17f;
                var sr = go.AddComponent<SpriteRenderer>();
                sr.sprite = Art.Get("fx_piece", Shape.Disc, new Color(1f, 0.82f, 0.25f), false);
                sr.sortingOrder = 5600;
                go.AddComponent<Coin>().vel = new Vector2(Random.Range(-1.6f, 1.6f), Random.Range(2.6f, 4.6f));
            }
        }
    }

    /// Objet d'effet réutilisé : une image qui s'efface en « life » secondes, en se déplaçant (vitesse,
    /// gravité, ralentissement) et en changeant de taille. À la fin, il retourne dans la réserve de Fx.
    public class FxBit : MonoBehaviour
    {
        public SpriteRenderer sr;
        public bool counted;            // particule comptée dans le budget d'effets
        float life = 0.3f, t, a0, gravity, growTo = 1f;
        bool slowing;                   // la vitesse s'éteint avec la vie (poussière)
        Vector2 vel;
        Vector3 scale0;

        /// Lance l'effet. À appeler après avoir réglé la position, l'échelle et la couleur de départ.
        public void Play(float lifeTime, Vector2 velocity, float grav, bool slowDown, float growEnd)
        {
            life = Mathf.Max(0.01f, lifeTime);
            t = 0f;
            vel = velocity;
            gravity = grav;
            slowing = slowDown;
            growTo = growEnd;
            a0 = sr.color.a;
            scale0 = transform.localScale;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            t += dt;
            float k = Mathf.Clamp01(t / life);
            if (gravity != 0f) vel.y -= gravity * dt;
            if (vel.x != 0f || vel.y != 0f)
                transform.position += new Vector3(vel.x, vel.y, 0f) * (slowing ? dt * (1f - k) : dt);
            if (growTo != 1f) transform.localScale = scale0 * Mathf.Lerp(1f, growTo, k);
            var c = sr.color;
            c.a = a0 * (1f - k);
            sr.color = c;
            if (t >= life) Fx.Release(this);
        }
    }

    /// Chiffre de dégâts réutilisé : il apparaît en grossissant, monte en ralentissant (ou descend, pour les
    /// dégâts reçus par un héros), part un peu du côté opposé à celui qui frappe, et s'efface. Plusieurs coups
    /// rapprochés sur la même cible s'additionnent dans le même chiffre.
    public class DmgNumber : MonoBehaviour
    {
        public TextMesh main, shade;
        public Actor owner;             // celui sur qui le chiffre est posé (pour le cumul)
        public int style;
        public float lastAdd;
        float t, life, total, bump, side;
        Vector3 origin;
        Color color;

        public void Show(Actor tgt, float dmg, int numStyle, Vector2 away)
        {
            owner = tgt;
            style = Mathf.Clamp(numStyle, 0, Feel.NumSize.Length - 1);
            total = dmg;
            bump = 1f;
            t = 0f;
            lastAdd = Time.time;
            side = away.x > 0.1f ? 1f : (away.x < -0.1f ? -1f : Random.Range(-1f, 1f));
            Vector2 p = tgt.Pos;
            origin = new Vector3(p.x + Random.Range(-0.12f, 0.12f), p.y + 0.6f, 0f);
            Dress();
            Place();
        }

        /// Un autre coup sur la même cible, juste après : le chiffre s'additionne et grossit de 10 %.
        public void Add(float dmg, int numStyle)
        {
            total += dmg;
            lastAdd = Time.time;
            bump = Mathf.Min(Feel.NumMergeMax, bump + Feel.NumMergeGrow);
            // Un critique dans le lot passe tout le chiffre en or ; un coup appuyé l'emporte sur un coup ordinaire.
            if (numStyle == Feel.NumCrit || (numStyle == Feel.NumHeavy && style == Feel.NumLead)) style = numStyle;
            t = Mathf.Min(t, Feel.NumPopTime);
            Dress();
        }

        void Dress()
        {
            color = Feel.NumColor[style];
            life = Feel.NumLife + (style == Feel.NumCrit ? Feel.NumCritHold : 0f);
            string s = Fx.DamageText(total);
            float size = Feel.NumSize[style] * bump * 10f / 64f;
            main.text = s;
            main.characterSize = size;
            shade.text = s;
            shade.characterSize = size;
        }

        void Place()
        {
            float k = Mathf.Clamp01(t / life);
            float ease = 1f - (1f - k) * (1f - k);          // départ rapide, arrivée douce
            float pop = 1f;
            if (style == Feel.NumCrit) pop = Mathf.Lerp(Feel.NumCritPop, 1f, Mathf.Clamp01(t / Feel.NumCritPopTime));
            else if (style != Feel.NumAlly && style != Feel.NumHurt) pop = Mathf.Lerp(Feel.NumPop, 1f, Mathf.Clamp01(t / Feel.NumPopTime));
            Vector3 p = origin;
            if (style == Feel.NumHurt) p.y -= Feel.NumDown * ease;
            else
            {
                p.y += Feel.NumRise * ease;
                p.x += side * Feel.NumSide * ease;
            }
            // Critique : petit tremblement au tout début.
            if (style == Feel.NumCrit && t < Feel.NumCritPopTime)
                p += new Vector3(Random.Range(-Feel.NumShake, Feel.NumShake), Random.Range(-Feel.NumShake, Feel.NumShake), 0f);
            transform.position = p;
            transform.localScale = new Vector3(pop, pop, 1f);
            float a = color.a * Mathf.Clamp01((1f - k) / 0.3f);
            main.color = new Color(color.r, color.g, color.b, a);
            shade.color = new Color(0f, 0f, 0f, a * Feel.NumShadowAlpha);
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= life) { Fx.Release(this); return; }
            Place();
        }
    }

    public class Floater : MonoBehaviour
    {
        float t;
        TextMesh tm;

        void Awake() { tm = GetComponent<TextMesh>(); }

        void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * Time.deltaTime * 1.2f;
            var c = tm.color;
            c.a = Mathf.Clamp01(1.6f - t * 2f);
            tm.color = c;
            if (t > 0.8f) Destroy(gameObject);
        }
    }

    /// Annonce au sol : dure « life » secondes puis disparaît. Le temps ne s'écoule pas pendant un menu
    /// ou un dialogue, pour rester calé sur l'attaque du monstre.
    public class Telegraph : MonoBehaviour
    {
        public float life = 0.9f;
        public Transform grow;          // remplissage qui grandit jusqu'à growSize
        public float growSize = 1f;
        public SpriteRenderer pulse;    // bande dont l'opacité monte
        float t, a0 = -1f;

        void Update()
        {
            var g = Game.I;
            if (g == null || !g.modal) t += Time.deltaTime;
            float k = Mathf.Clamp01(t / life);
            if (grow != null) grow.localScale = Vector3.one * Mathf.Lerp(growSize * 0.15f, growSize, k);
            if (pulse != null)
            {
                if (a0 < 0f) a0 = pulse.color.a;
                var c = pulse.color;
                c.a = a0 * Mathf.Lerp(0.45f, 1f, k);
                pulse.color = c;
            }
            if (t >= life) Destroy(gameObject);
        }
    }

    /// Pièce qui saute et retombe (décor seulement : l'or est déjà compté).
    public class Coin : MonoBehaviour
    {
        public Vector2 vel;
        const float Life = 0.55f, Gravity = 13f;
        float t;
        SpriteRenderer sr;

        void Awake() { sr = GetComponent<SpriteRenderer>(); }

        void Update()
        {
            t += Time.deltaTime;
            vel.y -= Gravity * Time.deltaTime;
            transform.position += new Vector3(vel.x, vel.y, 0f) * Time.deltaTime;
            if (sr != null)
            {
                var c = sr.color;
                c.a = Mathf.Clamp01((Life - t) / 0.2f);
                sr.color = c;
            }
            if (t >= Life) Destroy(gameObject);
        }
    }

    public class Projectile : MonoBehaviour
    {
        Actor src, tgt;
        float mult, explode, slow;
        string hitSfx;                  // bruitage de l'impact (celui de la classe du tireur)
        int skill = -1;                 // compétence du tireur qui a lancé ce tir (-1 : aucune), pour ses PM et son XP
        int pierce;                     // nombre d'ennemis touchés en plus, sur la ligne derrière la cible
        Vector2 from;
        // Tir sans cible (coup de base tiré dans le vide) : il file tout droit sur « reach » cases et touche le
        // premier ennemi qu'il croise.
        bool free;
        Vector2 dir;
        float reach;
        Actor ignore;                   // tir libre : ennemi qu'il ne touche pas (éclats du Carreau fendu)
        bool comet;                     // aspect de la Comète : la Boule de feu laisse une traînée de feu
        float cometT;
        const float Speed = 11f, FreeHit = 0.45f;
        static readonly Color CometFire = new Color(1f, 0.45f, 0.15f, 0.32f);

        public static Projectile Spawn(Actor src, Actor tgt, float mult, Color color, float explode = 0f, float slow = 0f, string hitSfx = Database.SfxHit, int skill = -1, int pierce = 0)
        {
            var go = new GameObject("projectile");
            go.transform.position = src.Pos;
            go.transform.localScale = Vector3.one * 0.35f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_projectile", Shape.Disc, Color.white, false);
            sr.color = color;
            sr.sortingOrder = 5500;
            var p = go.AddComponent<Projectile>();
            p.src = src; p.tgt = tgt; p.mult = mult; p.explode = explode; p.slow = slow; p.hitSfx = hitSfx;
            p.skill = skill; p.pierce = pierce; p.from = src.Pos;
            p.comet = skill >= 0 && src.cls != null && skill < src.cls.skills.Length && src.cls.skills[skill].id == "boule_feu" && src.Asp("asp_comete");
            return p;
        }

        /// Tir libre qui part de « origin » (et non du tireur) et ne touche pas « ignore » : éclats du Carreau
        /// fendu, dagues de l'Éventail (bêta 0.13).
        public static void SpawnFreeAt(Actor src, Vector2 origin, Vector2 dir, float reach, float mult, Color color, string hitSfx, int skill, int pierce, Actor ignore)
        {
            var p = Spawn(src, null, mult, color, 0f, 0f, hitSfx, skill, pierce);
            p.transform.position = origin;
            p.from = origin;
            p.free = true;
            p.dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            p.reach = reach;
            p.ignore = ignore;
        }

        /// Tir dans une direction, sans cible : il part quand même (le joueur voit son coup), et touche le premier
        /// ennemi sur sa route.
        public static void SpawnFree(Actor src, Vector2 dir, float reach, float mult, Color color, string hitSfx, int skill, int pierce)
        {
            var p = Spawn(src, null, mult, color, 0f, 0f, hitSfx, skill, pierce);
            p.free = true;
            p.dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            p.reach = reach;
        }

        void Update()
        {
            var g = Game.I;
            if (free && tgt == null)
            {
                if (src == null || g == null) { Destroy(gameObject); return; }
                if (g.modal) return;
                Vector2 at = transform.position;
                at += dir * (Speed * Time.deltaTime);
                transform.position = at;
                // Premier ennemi croisé : il devient la cible, et le tir se termine comme un tir normal.
                var all = g.Foes(src);
                for (int i = 0; i < all.Count; i++)
                {
                    var f = all[i];
                    if (f != null && !f.dead && f != ignore && (f.Pos - at).sqrMagnitude <= FreeHit * FreeHit) { tgt = f; break; }
                }
                // Rien touché : le tir s'arrête au bout de sa portée, ou contre les arbres du bord de carte.
                if (tgt == null && ((at - from).magnitude >= reach || World.CellAt(at) == '#')) Destroy(gameObject);
                return;
            }
            if (src == null || tgt == null || tgt.dead) { Destroy(gameObject); return; }
            if (g == null || g.modal) return;           // en pause pendant un menu ou un dialogue
            Vector2 pos = transform.position;
            Vector2 to = tgt.Pos - pos;
            float step = Speed * Time.deltaTime;
            if (to.magnitude <= step + 0.2f)
            {
                Vector2 hit = tgt.Pos;
                float dealt = g.Damage(src, tgt, mult, hitSfx, false, Feel.KindShot);
                int hits = dealt > 0f ? 1 : 0;
                if (slow > 0f) tgt.Slow(slow);
                if (explode > 0f || pierce > 0)
                {
                    // Tir qui traverse : les ennemis sur la ligne, derrière la cible, prennent le coup entier.
                    // Explosion : les voisins prennent 70 %. Un même ennemi ne prend pas les deux.
                    Vector2 dir = hit - from;
                    if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
                    dir.Normalize();
                    int left = pierce;
                    var foes = g.Foes(src);
                    for (int i = 0; i < foes.Count; i++)
                    {
                        var f = foes[i];
                        if (f == null || f == tgt || f.dead) continue;
                        if (left > 0 && Fx.OnLine(hit, dir, Database.PierceLength, f.Pos, Database.PierceHalfWidth))
                        {
                            left--;
                            if (g.Damage(src, f, mult) > 0f) hits++;
                        }
                        else if (explode > 0f && (f.Pos - hit).magnitude <= explode)
                        {
                            if (g.Damage(src, f, mult * Database.SplashMult) > 0f) hits++;
                        }
                    }
                    if (explode > 0f) Fx.Ring(hit, explode, new Color(1f, 0.6f, 0.3f, 0.5f), 0.3f);
                    if (pierce > 0) Fx.Beam(hit, hit + dir * Database.PierceLength, 0.12f, new Color(1f, 1f, 0.85f, 0.7f), 0.18f);
                }
                if (skill >= 0) src.ProjectileLanded(skill, tgt, hit, dealt, hits);
                Destroy(gameObject);
                return;
            }
            transform.position = pos + to.normalized * step;
            if (!comet) return;
            // Comète : une petite zone de feu tous les 0,15 s de vol, qui brûle 2 s.
            cometT += Time.deltaTime;
            if (cometT < Database.CometeEvery) return;
            cometT = 0f;
            GroundArea.Spawn(src, pos, Database.CometeRadius, Database.CometeTime, CometFire, src.aspV);
        }
    }

    /// Projectile lent d'un monstre (lueur froide du Lanternier) : il file tout droit et touche le premier héros
    /// sur sa route. Assez lent pour qu'un pas de côté l'évite. L'eau ne l'arrête pas ; les murs, si.
    public class MobShot : MonoBehaviour
    {
        const float HitRadius = 0.45f;
        Actor src;
        Vector2 dir, from;
        float speed, reach, mult;
        string map;

        public static void Spawn(Actor src, Vector2 pos, Vector2 dir, float speed, float reach, float mult, Color color)
        {
            var go = new GameObject("tir de monstre");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.42f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_projectile", Shape.Disc, Color.white, false);
            sr.color = color;
            sr.sortingOrder = 5500;
            var p = go.AddComponent<MobShot>();
            p.src = src;
            p.dir = dir.sqrMagnitude > 0.0001f ? dir.normalized : Vector2.down;
            p.from = pos;
            p.speed = speed;
            p.reach = reach;
            p.mult = mult;
            p.map = Game.I.mapId;
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal || Time.time < g.freezeUntil) return;
            Vector2 at = transform.position;
            at += dir * (speed * Time.deltaTime);
            transform.position = at;
            var heroes = g.party;
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                if (h == null || h.dead || (h.Pos - at).sqrMagnitude > HitRadius * HitRadius) continue;
                g.Damage(src, h, mult);
                Fx.Ring(at, 0.6f, new Color(0.75f, 0.65f, 1f, 0.6f), 0.2f);
                Destroy(gameObject);
                return;
            }
            if ((at - from).magnitude >= reach || World.CellAt(at) == '#') Destroy(gameObject);
        }
    }

    /// Tir lobé d'un monstre (crachat de vase du Crapaud-falot) : un cercle rouge marque l'endroit visé et se
    /// remplit pendant le vol ; à l'arrivée, les héros restés dedans prennent le coup et sont ralentis, et une
    /// flaque reste un moment au sol, qui ralentit aussi.
    public class LobShot : MonoBehaviour
    {
        const float ArcHeight = 1.6f;
        static readonly Color Mud = new Color(0.42f, 0.36f, 0.2f, 1f);
        Actor src;
        Vector2 from, to;
        float delay, radius, mult, slowTime, slowK, puddle, t;
        string sfx, map;

        public static void Spawn(Actor src, Vector2 from, Vector2 to, float delay, float radius, float mult, float slowTime, float slowK, float puddle, string sfx)
        {
            var go = new GameObject("tir lobe");
            go.transform.position = from;
            go.transform.localScale = Vector3.one * 0.4f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_projectile", Shape.Disc, Color.white, false);
            sr.color = Mud;
            sr.sortingOrder = 5500;
            var p = go.AddComponent<LobShot>();
            p.src = src; p.from = from; p.to = to; p.delay = Mathf.Max(0.1f, delay); p.radius = radius; p.mult = mult;
            p.slowTime = slowTime; p.slowK = slowK; p.puddle = puddle; p.sfx = sfx;
            p.map = Game.I.mapId;
            Fx.Zone(to, radius, p.delay);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal || Time.time < g.freezeUntil) return;
            t += Time.deltaTime;
            float k = Mathf.Clamp01(t / delay);
            Vector2 flat = Vector2.Lerp(from, to, k);
            transform.position = new Vector3(flat.x, flat.y + Mathf.Sin(k * Mathf.PI) * ArcHeight, 0f);
            if (k < 1f) return;

            g.CombatSfx(sfx, Database.SfxHit, null);
            var heroes = g.party;
            for (int i = 0; i < heroes.Count; i++)
            {
                var h = heroes[i];
                if (h == null || h.dead || (h.Pos - to).magnitude > radius) continue;
                if (g.Damage(src, h, mult) > 0f && !h.dead && slowTime > 0f) h.Slow(slowTime, slowK);
            }
            Fx.Ring(to, radius, new Color(Mud.r, Mud.g, Mud.b, 0.6f), 0.3f);
            Fx.Burst(to, Mud, 6, 2.2f, 0.14f, 0.35f, 9f);
            // La flaque : elle ralentit les héros qui la traversent (le lanceur est un monstre : ses « ennemis » sont le groupe).
            if (puddle > 0f) GroundArea.Spawn(src, to, radius, puddle, new Color(Mud.r, Mud.g, Mud.b, 0.4f), 0f, 0f, slowK);
            Destroy(gameObject);
        }
    }

    public class Trap : MonoBehaviour
    {
        Actor src;
        float mult, radius, stun, dieAt;
        int skill = -1;                 // compétence qui a posé le piège, pour son XP
        string map;
        // Bêta 0.13, aspect du Collet de brume : une fois déclenché, le piège reste et explose plusieurs fois.
        int bursts = 1, done, hitsTotal;
        float every, wait;
        bool sprung;

        public static void Spawn(Actor src, Vector2 pos, float mult, float radius, float stun, int skill)
        {
            var go = new GameObject("piege");
            go.transform.position = pos;
            go.transform.localScale = Vector3.one * 0.6f;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Art.Get("fx_piege", Shape.Diamond, new Color(0.8f, 0.7f, 0.3f));
            sr.sortingOrder = 6;
            var t = go.AddComponent<Trap>();
            t.src = src; t.mult = mult; t.radius = radius; t.stun = stun; t.dieAt = Time.time + 20f;
            t.skill = skill; t.map = Game.I.mapId;
            if (src != null && src.Asp("asp_collet"))
            {
                // 3 explosions au lieu d'une, chacune à une part des dégâts, avec un étourdissement plus court.
                t.bursts = Database.ColletBursts;
                t.every = Database.ColletEvery;
                t.mult = mult * src.aspV;
                t.stun = Database.ColletStun;
            }
        }

        void Update()
        {
            var g = Game.I;
            // Un piège ne suit pas le groupe sur une autre carte.
            if (src == null || g == null || g.mapId != map || (!sprung && Time.time > dieAt)) { Destroy(gameObject); return; }
            Vector2 pos = transform.position;
            var foes = g.Foes(src);
            if (!sprung)
            {
                bool triggered = false;
                for (int i = 0; i < foes.Count; i++)
                    if (!foes[i].dead && (foes[i].Pos - pos).magnitude <= 0.9f) { triggered = true; break; }
                if (!triggered) return;
                sprung = true;
            }
            else
            {
                // Entre deux explosions : le temps ne s'écoule pas pendant un menu.
                if (g.modal) return;
                wait -= Time.deltaTime;
                if (wait > 0f) return;
            }
            g.CombatSfx(Database.SfxTrapBoom, null, src);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f.dead || (f.Pos - pos).magnitude > radius) continue;
                if (g.Damage(src, f, mult) > 0f) hitsTotal++;
                // L'étourdissement passe par Control : la Brume collante l'allonge ; avec le Collet (un aspect),
                // un boss est ébranlé au lieu d'être étourdi.
                f.Control(src, Actor.CtlStun, stun, 0.5f, bursts > 1);
            }
            Fx.Ring(pos, radius, new Color(1f, 0.8f, 0.3f, 0.5f), 0.35f);
            done++;
            if (done < bursts)
            {
                wait = every;
                return;
            }
            // XP donnée une fois, à la dernière explosion.
            if (skill >= 0) src.AwardUse(skill, hitsTotal, false);
            Destroy(gameObject);
        }
    }

    /// Zone au sol qui dure : sol brûlant (blesse les ennemis), dôme (protège et soigne le groupe, ralentit les
    /// ennemis). Elle agit toutes les « ZoneTick » secondes ; le temps ne s'écoule pas pendant un menu.
    public class GroundArea : MonoBehaviour
    {
        const float FadeOut = 0.4f;

        Actor src;
        float radius, life, t, tickT;
        float dmg;          // dégâts par seconde, en x l'attaque du lanceur
        float healPct;      // soin des alliés par seconde, en part de leurs PV max
        float slowK = 1f;   // vitesse des ennemis dans la zone (1 = pas de ralentissement)
        float guard;        // part des dégâts évitée par les alliés dans la zone
        string map;
        SpriteRenderer fill, edge;
        float fillA, edgeA;

        public static void Spawn(Actor src, Vector2 pos, float radius, float life, Color color, float dmgPerSec, float healPctPerSec = 0f, float slowFactor = 1f, float guard = 0f)
        {
            var go = new GameObject("zone au sol");
            go.transform.position = pos;
            var a = go.AddComponent<GroundArea>();
            a.src = src; a.radius = radius; a.life = Mathf.Max(0.1f, life);
            a.dmg = dmgPerSec; a.healPct = healPctPerSec; a.slowK = slowFactor; a.guard = guard;
            a.map = Game.I.mapId;

            var f = new GameObject("fond");
            f.transform.SetParent(go.transform, false);
            f.transform.localScale = new Vector3(radius * 2f, radius * 2f, 1f);
            a.fill = f.AddComponent<SpriteRenderer>();
            a.fill.sprite = Art.Get("fx_halo", Shape.Glow, Color.white);
            a.fill.color = color;
            a.fill.sortingOrder = Fx.GroundOrder;
            a.fillA = color.a;

            var e = new GameObject("contour");
            e.transform.SetParent(go.transform, false);
            e.transform.localScale = Vector3.one * (radius / 0.4f);     // trait de l'anneau à 0,4 unité du centre
            a.edge = e.AddComponent<SpriteRenderer>();
            a.edge.sprite = Art.Get("fx_anneau", Shape.Ring, Color.white);
            a.edgeA = Mathf.Min(1f, color.a * 1.6f);
            a.edge.color = new Color(color.r, color.g, color.b, a.edgeA);
            a.edge.sortingOrder = Fx.GroundOrder + 1;
        }

        void Update()
        {
            var g = Game.I;
            // Le lanceur n'existe plus (nouvelle partie, retour au titre) ou le groupe a changé de carte.
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal) return;
            t += Time.deltaTime;
            tickT += Time.deltaTime;
            if (tickT >= Database.ZoneTick)
            {
                tickT -= Database.ZoneTick;
                Pulse(g);
            }
            float k = Mathf.Clamp01((life - t) / FadeOut);
            var c = fill.color; c.a = fillA * k; fill.color = c;
            c = edge.color; c.a = edgeA * k; edge.color = c;
            if (t >= life) Destroy(gameObject);
        }

        void Pulse(Game g)
        {
            Vector2 pos = transform.position;
            float r2 = radius * radius, step = Database.ZoneTick;
            var foes = g.Foes(src);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead || (f.Pos - pos).sqrMagnitude > r2) continue;
                if (dmg > 0f) g.Damage(src, f, dmg * step, Database.SfxHit, true);
                if (slowK < 1f) f.Slow(step + 0.2f, slowK);
            }
            if (healPct <= 0f && guard <= 0f) return;
            var allies = g.party;
            for (int i = 0; i < allies.Count; i++)
            {
                var p = allies[i];
                if (p == null || p.dead || (p.Pos - pos).sqrMagnitude > r2) continue;
                if (healPct > 0f) p.Heal(p.maxHp * healPct * step, false);
                if (guard > 0f) p.Guard(step + 0.2f, guard);
            }
        }
    }

    /// Impact de zone annoncé (Chute d'étoile) : un cercle doré se remplit pendant « delay » secondes, puis tout
    /// ennemi resté dedans prend le coup. Peut laisser un sol brûlant.
    public class DelayedBlast : MonoBehaviour
    {
        Actor src;
        int skill;
        float radius, delay, power, burn, burnTime, t;
        string map;

        public static void Spawn(Actor src, int skill, Vector2 pos, float radius, float delay, float power, float burn, float burnTime)
        {
            var go = new GameObject("impact annonce");
            go.transform.position = pos;
            var b = go.AddComponent<DelayedBlast>();
            b.src = src; b.skill = skill; b.radius = radius; b.delay = delay; b.power = power; b.burn = burn; b.burnTime = burnTime;
            b.map = Game.I.mapId;
            Fx.Zone(pos, radius, delay, true);
        }

        void Update()
        {
            var g = Game.I;
            if (g == null || src == null || !g.started || g.mapId != map) { Destroy(gameObject); return; }
            if (g.modal) return;
            t += Time.deltaTime;
            if (t < delay) return;

            Vector2 pos = transform.position;
            int hits = 0;
            var foes = g.Foes(src);
            for (int i = 0; i < foes.Count; i++)
            {
                var f = foes[i];
                if (f == null || f.dead || (f.Pos - pos).magnitude > radius) continue;
                if (g.Damage(src, f, power, Database.SfxHit, false, Feel.KindUlt) > 0f) hits++;
            }
            // Son de l'impact (« comp_chute_etoile_impact ») ; repli : le son marqué des critiques.
            if (skill >= 0 && src.cls != null && skill < src.cls.skills.Length) g.CombatSfx(src.cls.skills[skill].sfx + "_impact", Database.SfxCrit, src);
            Fx.Ring(pos, radius, new Color(1f, 0.85f, 0.5f, 0.7f), 0.45f);
            Fx.Ring(pos, radius * 0.5f, new Color(1f, 1f, 1f, 0.8f), 0.2f);
            g.Shake(0.22f);
            if (burn > 0f && burnTime > 0f) GroundArea.Spawn(src, pos, radius, burnTime, new Color(1f, 0.45f, 0.15f, 0.35f), burn);
            if (skill >= 0) src.AwardUse(skill, hits, false);
            Destroy(gameObject);
        }
    }
}

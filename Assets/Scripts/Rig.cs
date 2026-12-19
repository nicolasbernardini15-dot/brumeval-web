using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// États d'animation d'un Rig. Repos et Marche sont le même état « libre » : la marche se voit toute seule
    /// à la vitesse. Frappe et Touche sont des à-coups qui retombent d'eux-mêmes.
    public enum RigEtat { Repos, Marche, Arme, Frappe, Incantation, Touche, Mort }

    /// Grille de déformation d'UNE image pour UN profil : positions de repos, coordonnées de texture, poids des
    /// os et points fixes. Calculée une seule fois par image puis partagée (tous les loups ont la même).
    public class RigGeo
    {
        public const int Cols = 6, Lignes = 9;                      // 6 x 9 carreaux
        public const int NbSommets = (Cols + 1) * (Lignes + 1);     // 70 sommets
        public const int Liens = 4;                                 // os qui comptent par sommet, au plus
        const float MargeZone = 0.02f;      // marge autour de la zone opaque, en part de la case
        const float ZoneMin = 0.05f;        // zone opaque plus petite que cela : mesure douteuse, on prend toute la case
        const float PiedFixe = 0.06f;       // part du mouvement gardée tout en bas (les pieds ne glissent pas)
        const float AncreForce = 0.94f;     // un point d'ancrage retire jusqu'à 94 % du mouvement

        public Texture2D texture;
        public float signe = 1f;            // -1 pour une vue en miroir (dos, profil droit)
        public float hauteur;               // hauteur de la case en unités du monde
        public float pivX, pivY;            // pivot de l'image, en unités, depuis le coin bas-gauche de la case
        public float[] rx, ry;              // repos, en parts de la HAUTEUR de la case (x et y à la même échelle)
        public float[] ancre;               // 0 = fixe, 1 = libre
        public int[] liens;                 // NbSommets x Liens numéros d'os
        public float[] poids;               // NbSommets x Liens poids, du plus fort au plus faible, somme 1
        public float[] teteX, teteY, queueX, queueY;    // os au repos, même échelle que rx, ry
        public Vector2[] uv;

        static int[] triangles;

        /// Triangles de la grille : les mêmes pour toutes les images.
        public static int[] Triangles
        {
            get
            {
                if (triangles != null) return triangles;
                triangles = new int[Cols * Lignes * 6];
                int k = 0;
                for (int y = 0; y < Lignes; y++)
                {
                    for (int x = 0; x < Cols; x++)
                    {
                        int a = y * (Cols + 1) + x, b = a + 1, c = a + Cols + 1, d = c + 1;
                        triangles[k++] = a; triangles[k++] = c; triangles[k++] = b;
                        triangles[k++] = b; triangles[k++] = c; triangles[k++] = d;
                    }
                }
                return triangles;
            }
        }

        public static RigGeo Construire(Sprite s, RigProfil p, RigOs[] os, bool miroir)
        {
            var g = new RigGeo();
            Rect r = s.rect;
            float ppu = Mathf.Max(0.0001f, s.pixelsPerUnit);
            Vector2 piv = s.pivot;
            float rw = Mathf.Max(1f, r.width), rh = Mathf.Max(1f, r.height);
            float aspect = rw / rh;
            g.texture = s.texture;
            g.signe = miroir ? -1f : 1f;
            g.hauteur = rh / ppu;
            g.pivX = piv.x / ppu;
            g.pivY = piv.y / ppu;

            // Zone opaque : la texture n'est pas lisible depuis le code, mais Unity a déjà détouré l'image pour
            // l'afficher. On resserre la grille sur ce contour ; s'il manque, on prend toute la case.
            float u0 = 0f, v0 = 0f, u1 = 1f, v1 = 1f;
            Vector2[] contour = s.vertices;
            if (contour != null && contour.Length >= 3)
            {
                float a0 = 1f, b0 = 1f, a1 = 0f, b1 = 0f;
                for (int i = 0; i < contour.Length; i++)
                {
                    float u = (contour[i].x * ppu + piv.x) / rw, v = (contour[i].y * ppu + piv.y) / rh;
                    if (u < a0) a0 = u;
                    if (u > a1) a1 = u;
                    if (v < b0) b0 = v;
                    if (v > b1) b1 = v;
                }
                a0 = Mathf.Clamp01(a0 - MargeZone); b0 = Mathf.Clamp01(b0 - MargeZone);
                a1 = Mathf.Clamp01(a1 + MargeZone); b1 = Mathf.Clamp01(b1 + MargeZone);
                if (a1 - a0 > ZoneMin && b1 - b0 > ZoneMin) { u0 = a0; v0 = b0; u1 = a1; v1 = b1; }
            }

            // Os au repos (retournés pour une vue en miroir).
            int nb = os.Length;
            g.teteX = new float[nb]; g.teteY = new float[nb];
            g.queueX = new float[nb]; g.queueY = new float[nb];
            for (int o = 0; o < nb; o++)
            {
                g.teteX[o] = (miroir ? 1f - os[o].x0 : os[o].x0) * aspect;
                g.teteY[o] = os[o].y0;
                g.queueX[o] = (miroir ? 1f - os[o].x1 : os[o].x1) * aspect;
                g.queueY[o] = os[o].y1;
            }

            float tw = g.texture != null ? Mathf.Max(1, g.texture.width) : rw;
            float th = g.texture != null ? Mathf.Max(1, g.texture.height) : rh;
            g.rx = new float[NbSommets]; g.ry = new float[NbSommets];
            g.ancre = new float[NbSommets];
            g.uv = new Vector2[NbSommets];
            g.liens = new int[NbSommets * Liens];
            g.poids = new float[NbSommets * Liens];
            var w = new float[nb];
            for (int iy = 0; iy <= Lignes; iy++)
            {
                for (int ix = 0; ix <= Cols; ix++)
                {
                    int i = iy * (Cols + 1) + ix;
                    float u = Mathf.Lerp(u0, u1, ix / (float)Cols), v = Mathf.Lerp(v0, v1, iy / (float)Lignes);
                    float x = u * aspect, y = v;
                    g.rx[i] = x;
                    g.ry[i] = y;
                    g.uv[i] = new Vector2((r.x + u * rw) / tw, (r.y + v * rh) / th);

                    // Poids : plus le sommet est près du segment de l'os, plus l'os compte. L'atténuation est
                    // douce et ne tombe jamais à zéro, donc aucune cassure entre deux zones.
                    for (int o = 0; o < nb; o++)
                    {
                        float d = DistSegment(x, y, g.teteX[o], g.teteY[o], g.queueX[o], g.queueY[o]) / os[o].rayon;
                        float q = 1f / (1f + d * d);
                        w[o] = os[o].force * q * q;
                    }
                    // On garde les 4 os les plus forts, puis on ramène leur somme à 1.
                    float total = 0f;
                    for (int k = 0; k < Liens; k++)
                    {
                        int best = -1;
                        float bw = 0f;
                        for (int o = 0; o < nb; o++)
                            if (w[o] > bw) { bw = w[o]; best = o; }
                        g.liens[i * Liens + k] = best < 0 ? 0 : best;
                        g.poids[i * Liens + k] = bw;
                        total += bw;
                        if (best >= 0) w[best] = 0f;
                    }
                    if (total <= 0f) { g.poids[i * Liens] = 1f; total = 1f; }
                    for (int k = 0; k < Liens; k++) g.poids[i * Liens + k] /= total;

                    // Points fixes : le bas de l'image (rampe douce entre pied0 et pied1), puis les ancrages.
                    float libre = 1f;
                    if (p.pied1 > p.pied0)
                    {
                        float k01 = Mathf.Clamp01((v - p.pied0) / (p.pied1 - p.pied0));
                        libre = Mathf.Lerp(PiedFixe, 1f, k01 * k01 * (3f - 2f * k01));
                    }
                    if (p.ancres != null)
                    {
                        for (int a = 0; a + 2 < p.ancres.Length; a += 3)
                        {
                            float ax = (miroir ? 1f - p.ancres[a] : p.ancres[a]) * aspect, ay = p.ancres[a + 1];
                            float ar = Mathf.Max(0.01f, p.ancres[a + 2]);
                            float d2 = ((x - ax) * (x - ax) + (y - ay) * (y - ay)) / (ar * ar);
                            libre *= 1f - AncreForce * Mathf.Exp(-d2);
                        }
                    }
                    g.ancre[i] = libre;
                }
            }
            return g;
        }

        static float DistSegment(float px, float py, float ax, float ay, float bx, float by)
        {
            float dx = bx - ax, dy = by - ay;
            float l2 = dx * dx + dy * dy;
            float t = l2 > 0.000001f ? Mathf.Clamp01(((px - ax) * dx + (py - ay) * dy) / l2) : 0f;
            float cx = ax + dx * t - px, cy = ay + dy * t - py;
            return Mathf.Sqrt(cx * cx + cy * cy);
        }
    }

    /// Squelette virtuel posé sur une image peinte d'un seul bloc : l'image n'est pas découpée, elle est
    /// dessinée sur une grille de 70 sommets que des os déforment (respiration, marche, coups, recul).
    /// Le SpriteRenderer d'origine reste en place et reste le « maître » : le reste du jeu continue d'y écrire
    /// image, miroir, couleur, ordre d'affichage et « enabled » ; le Rig recopie tout à chaque image et
    /// affiche à sa place. Il passe après tous les autres scripts (ordre 1000) pour lire leurs valeurs du jour.
    [DefaultExecutionOrder(1000)]
    public class Rig : MonoBehaviour
    {
        /// Option « Animations détaillées ». Faux : retour immédiat à l'affichage normal de l'image.
        public static bool Actif = true;
        /// Dans l'éditeur : dessine les os (traits jaunes, têtes rouges) dans la vue Scène.
        public static bool Debug;

        const float DtMax = 0.05f;          // image très longue (onglet revenu au premier plan) : pas de bond des ressorts
        const float PasTour = Mathf.PI * 2f * 64f;      // remise à zéro du cycle de marche, sans saut visible
        const float FlashMin = 0.004f;      // en dessous de cette opacité, le flash est éteint

        static readonly int IdTex = Shader.PropertyToID("_MainTex");
        static readonly int IdCouleur = Shader.PropertyToID("_Color");
        static readonly int IdCouleurRendu = Shader.PropertyToID("_RendererColor");
        static readonly int IdMiroir = Shader.PropertyToID("_Flip");
        static Color32[] blancs;
        static Material matSecours;

        // --- Signaux lus par les animations (RigProfils). Repère de l'image d'origine, non retournée.
        public RigProfil profil;
        public float t;                     // temps propre à cet acteur (décalé et un peu plus ou moins rapide)
        public float pas;                   // cycle de marche, en radians (un tour = 2 pas)
        public float marche;                // 0 = à l'arrêt, 1 = en marche
        public float arme, frappe, incant, touche, mort;    // 0 à 1
        public float force = 1f;            // intensité du coup en cours (coup lourd = plus ample)
        public float penche;                // vitesse lissée, de gauche à droite (-1 à 1 à vitesse normale)
        public float monte;                 // vitesse lissée, de bas en haut
        public float traine;                // angle de la traîne : cape, queue, lanterne (radians)
        public float reculX, reculY;        // recul amorti, en parts de la hauteur de la case
        public float avantX;                // où est « devant » : -1 pour une image regard à gauche, sinon la visée
        public float visY;                  // visée, de bas en haut
        public bool deFace;                 // vue de face ou de dos (les deux pans de cape sont de chaque côté)
        /// Posé par le jeu : les jambes sont dessinées image par image (héros avec marche1/marche2). Le squelette
        /// ne rajoute alors pas sa propre marche (roulis du bassin, rebond) : elle n'était pas calée sur les
        /// images et, les pieds étant fixés, elle tordait les hanches de côté (effet « canard » vu de dos).
        public bool marcheDessinee;
        // Bêta 0.15d : vue choisie par Actor pour un héros (0 face, 1 dos, 2 gauche, 3 droite ; -1 = la déduire de la
        // direction). Actor garde une marge autour des diagonales (Actor.DirKeep) : le squelette doit prendre la
        // même vue que l'image affichée, sinon il déformerait un profil avec les os de face.
        public int vue = -1;
        /// Vrai pendant un arrêt sur image ou un menu : l'animation se fige, l'affichage continue de suivre.
        public bool fige;

        SpriteRenderer sr;
        MeshRenderer mr, flashMr;
        Mesh mesh;
        MaterialPropertyBlock bloc, blocFlash;
        Vector3[] sommets;
        RigGeo geo;
        Sprite imageVue;
        int varianteVue = -1;
        bool affiche, flipVu, couleurPosee;
        Color couleurVue, flashCouleur;
        // Pose de chaque os : angle, déplacement, échelle ; puis sa transformation (matrice 2 x 3).
        float[] pAng, pDx, pDy, pSx, pSy;
        float[] ma, mb, mc, md, mx, my;
        int nbOs;

        RigEtat etat = RigEtat.Repos;
        float frappeT, toucheT, rythme = 1f;
        Vector2 direction = Vector2.down, vitesseMonde, vitesseLisse, dernierePos, reculM, reculV, elan;
        bool vitesseDonnee, posConnue;
        float traineM, traineV;

        /// Vrai quand c'est le Rig qui dessine le personnage (faux : option coupée, image absente).
        public bool Affiche { get { return affiche; } }

        // ------------------------------------------------------------------ création

        /// Pose un squelette sur l'image de « sr ». « profil » = nom d'un profil de RigProfils (voir
        /// RigProfils.NomPour pour le trouver d'après le nom de l'image). Sans risque si l'image manque ou change.
        public static Rig Attach(SpriteRenderer sr, string profil)
        {
            if (sr == null) return null;
            // Déjà équipé : on garde le même squelette (pas de double affichage).
            for (int i = 0; i < sr.transform.childCount; i++)
            {
                var deja = sr.transform.GetChild(i).GetComponent<Rig>();
                if (deja != null) return deja;
            }
            var go = new GameObject("rig");
            go.transform.SetParent(sr.transform, false);
            go.layer = sr.gameObject.layer;
            var r = go.AddComponent<Rig>();
            r.Init(sr, RigProfils.Get(profil));
            return r;
        }

        void Init(SpriteRenderer source, RigProfil p)
        {
            sr = source;
            profil = p;
            nbOs = p.NbOs;
            pAng = new float[nbOs]; pDx = new float[nbOs]; pDy = new float[nbOs]; pSx = new float[nbOs]; pSy = new float[nbOs];
            ma = new float[nbOs]; mb = new float[nbOs]; mc = new float[nbOs]; md = new float[nbOs]; mx = new float[nbOs]; my = new float[nbOs];
            sommets = new Vector3[RigGeo.NbSommets];
            if (blancs == null)
            {
                blancs = new Color32[RigGeo.NbSommets];
                for (int i = 0; i < blancs.Length; i++) blancs[i] = new Color32(255, 255, 255, 255);
            }

            mesh = new Mesh();
            mesh.name = "rig";
            mesh.MarkDynamic();             // les sommets changent à chaque image
            mesh.SetVertices(sommets);
            mesh.uv = new Vector2[RigGeo.NbSommets];
            mesh.colors32 = blancs;         // la teinte passe par le matériau, pas par les sommets
            mesh.triangles = RigGeo.Triangles;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;

            mr = gameObject.AddComponent<MeshRenderer>();
            mr.sharedMaterial = MateriauDe(sr);
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            mr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            mr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            mr.enabled = false;             // il prend la main à la première image (voir LateUpdate)
            bloc = new MaterialPropertyBlock();

            // Chaque acteur a son décalage et son rythme : ils ne respirent pas tous en même temps.
            t = Random.value * 20f;
            rythme = Random.Range(0.92f, 1.08f);
        }

        /// Matériau des images du jeu (celui du SpriteRenderer) : le maillage se dessine exactement pareil.
        static Material MateriauDe(SpriteRenderer source)
        {
            if (source.sharedMaterial != null) return source.sharedMaterial;
            if (matSecours == null)
            {
                var sh = Shader.Find("Sprites/Default");
                if (sh != null) matSecours = new Material(sh);
            }
            return matSecours;
        }

        void OnDisable()
        {
            // Le Rig s'éteint (objet désactivé ou détruit) : l'image d'origine redevient visible.
            if (affiche) Cacher();
        }

        void OnDestroy()
        {
            if (mesh != null) Destroy(mesh);    // sinon un maillage resterait en mémoire à chaque monstre détruit
        }

        // ------------------------------------------------------------------ commandes

        /// État d'animation. On peut l'appeler à chaque image avec l'état du moment : seul un CHANGEMENT
        /// déclenche quelque chose. Frappe = élan qui retombe seul ; Touche = écrasement bref, redéclenché à
        /// chaque appel, sans changer l'état en cours. « intensite » : 1 = coup normal, plus = coup lourd.
        public void Etat(RigEtat e, float intensite = 1f)
        {
            if (e == RigEtat.Touche)
            {
                toucheT = 1f;
                return;
            }
            if (e == RigEtat.Marche) e = RigEtat.Repos;
            if (e == etat) return;
            if (e == RigEtat.Arme || e == RigEtat.Frappe) force = Mathf.Clamp(intensite, RigProfils.ForceMin, RigProfils.ForceMax);
            if (e == RigEtat.Frappe)
            {
                frappeT = 1f;
                // Coup de fouet de la cape : elle part dans le sens du coup, puis revient.
                traineV += direction.x * RigProfils.FouetCape * force;
            }
            if (etat == RigEtat.Mort) mort = 0f;        // relevé ou réapparu : il se redresse d'un coup
            etat = e;
        }

        /// Vitesse de déplacement, en cases par seconde. Facultatif : sans appel, le Rig la mesure lui-même sur
        /// la position. À appeler à chaque image tant qu'on veut imposer la sienne (zéro pendant un bond).
        public void Vitesse(Vector2 v)
        {
            vitesseMonde = v;
            vitesseDonnee = true;
        }

        /// Direction du regard ou de la visée (repère du monde). Choisit aussi la vue pour une feuille de héros.
        public void Direction(Vector2 d)
        {
            if (d.sqrMagnitude > 0.0001f) direction = d.normalized;
        }

        /// Recul amorti : le haut du corps part dans le sens « dir » puis revient. « puissance » : 1 = coup normal.
        public void Impulsion(Vector2 dir, float puissance)
        {
            if (dir.sqrMagnitude < 0.0001f || puissance <= 0f) return;
            elan += dir.normalized * puissance;
        }

        /// Silhouette unie par-dessus le personnage, déformée comme lui (flash d'un coup reçu). Opacité 0 = éteint.
        /// À rappeler à chaque image tant que le flash dure, puis une fois avec une couleur transparente.
        public void Flash(Color c) { flashCouleur = c; }

        /// Écrit la pose d'un os (appelé par les animations de RigProfils). Angle en radians, déplacement en
        /// parts de la hauteur de la case, échelle autour de la tête de l'os.
        public void Os(int i, float angle, float dx, float dy, float sx, float sy)
        {
            if (i < 0 || i >= nbOs) return;
            pAng[i] = angle; pDx[i] = dx; pDy[i] = dy; pSx[i] = sx; pSy[i] = sy;
        }

        // ------------------------------------------------------------------ boucle

        void LateUpdate()
        {
            if (sr == null) return;
            Sprite image = sr.sprite;
            if (!Actif || image == null || mr.sharedMaterial == null)
            {
                if (affiche) Cacher();
                return;
            }
            if (!affiche) Montrer();

            // « enabled » du SpriteRenderer reste l'interrupteur du jeu (héros K.O., monstre mort) : on le suit.
            bool visible = sr.enabled;
            if (mr.enabled != visible) mr.enabled = visible;
            if (!visible)
            {
                if (flashMr != null && flashMr.enabled) flashMr.enabled = false;
                posConnue = false;
                return;
            }

            // Vue : une feuille de héros a 4 vues (face, dos = face en miroir, profil gauche, profil droit = en miroir).
            bool flip = sr.flipX;
            float fl = flip ? -1f : 1f;
            int variante = 0;
            if (profil.quatreVues && profil.osProfil != null)
            {
                int v = vue;
                if (v < 0) v = Mathf.Abs(direction.x) > Mathf.Abs(direction.y) ? (direction.x < 0f ? 2 : 3) : (direction.y > 0f ? 1 : 0);
                if (v >= 2) variante = (v == 2 ? -fl : fl) < 0f ? 2 : 3;
                else variante = v;
            }
            bool neuf = image != imageVue || variante != varianteVue;
            if (neuf) ChangerImage(image, variante);
            if (geo == null) { Cacher(); return; }

            Color c = sr.color;
            if (!couleurPosee || c != couleurVue || neuf)
            {
                couleurPosee = true;
                couleurVue = c;
                bloc.SetTexture(IdTex, geo.texture);
                bloc.SetColor(IdCouleur, c);
                bloc.SetColor(IdCouleurRendu, Color.white);
                bloc.SetVector(IdMiroir, Vector4.one);
                mr.SetPropertyBlock(bloc);
            }
            if (mr.sortingLayerID != sr.sortingLayerID) mr.sortingLayerID = sr.sortingLayerID;
            if (mr.sortingOrder != sr.sortingOrder) mr.sortingOrder = sr.sortingOrder;

            float sg = geo.signe;
            Signaux(fl * sg, variante);

            // Hors de l'écran : inutile de déformer (les signaux, eux, ont continué). On redessine toujours
            // quand l'image ou le sens vient de changer, pour ne jamais montrer une vieille forme.
            if (neuf || flip != flipVu || mr.isVisible)
            {
                flipVu = flip;
                for (int i = 0; i < nbOs; i++) { pAng[i] = 0f; pDx[i] = 0f; pDy[i] = 0f; pSx[i] = 1f; pSy[i] = 1f; }
                if (profil.pose != null) profil.pose(this);
                Matrices(variante < 2 ? profil.os : profil.osProfil, sg);
                Deformer(fl);
                mesh.SetVertices(sommets);
            }

            Flasher();
#if UNITY_EDITOR
            if (Debug) DessinerOs(variante < 2 ? profil.os : profil.osProfil, fl);
#endif
        }

        void Montrer()
        {
            affiche = true;
            sr.forceRenderingOff = true;    // l'image d'origine n'est plus dessinée, mais garde tous ses réglages
            imageVue = null;
            varianteVue = -1;
            couleurPosee = false;
            posConnue = false;
        }

        void Cacher()
        {
            affiche = false;
            if (sr != null) sr.forceRenderingOff = false;
            if (mr != null) mr.enabled = false;
            if (flashMr != null) flashMr.enabled = false;
        }

        void ChangerImage(Sprite image, int variante)
        {
            imageVue = image;
            varianteVue = variante;
            RigOs[] os = variante < 2 ? profil.os : profil.osProfil;
            bool miroir = variante == 1 || variante == 3;
            RigGeo g;
            var cache = profil.geos[variante];
            if (!cache.TryGetValue(image, out g))
            {
                g = os != null && os.Length > 0 ? RigGeo.Construire(image, profil, os, miroir) : null;
                cache[image] = g;
            }
            geo = g;
            if (geo != null) mesh.SetUVs(0, geo.uv);
        }

        /// Met à jour les signaux d'animation. « k » convertit un sens du monde (gauche-droite) vers le repère
        /// de l'image d'origine : -1 si l'image est retournée (flipX) ou si la vue est un miroir, mais pas les deux.
        void Signaux(float k, int variante)
        {
            float reel = Time.deltaTime;
            float dt = fige ? 0f : Mathf.Min(reel, DtMax);

            // Vitesse : donnée par le jeu, sinon mesurée sur la position de l'acteur.
            Vector2 pos = sr.transform.position;
            Vector2 v = Vector2.zero;
            if (vitesseDonnee) v = vitesseMonde;
            else if (posConnue && reel > 0.0001f) v = (pos - dernierePos) / reel;
            vitesseDonnee = false;
            dernierePos = pos;
            posConnue = true;
            v /= RigProfils.VitesseRef;
            float allure = v.magnitude;
            if (allure > RigProfils.VitesseMax) { v *= RigProfils.VitesseMax / allure; allure = RigProfils.VitesseMax; }

            bool libre = etat != RigEtat.Mort;
            if (dt > 0f)
            {
                t += dt * rythme;
                marche = Mathf.MoveTowards(marche, libre && allure > RigProfils.SeuilMarche ? 1f : 0f, dt * RigProfils.MarcheVite);
                pas += dt * Mathf.PI * 2f * RigProfils.CadenceMarche * Mathf.Clamp(allure, 0.6f, 1.5f) * marche;
                if (pas > PasTour) pas -= PasTour;
                vitesseLisse = Vector2.Lerp(vitesseLisse, v, 1f - Mathf.Exp(-RigProfils.LissageVitesse * dt));

                // Élan reçu (Impulsion) : il lance le ressort du recul et fait sursauter la traîne.
                if (elan.sqrMagnitude > 0f)
                {
                    reculV += elan * RigProfils.ReculElan;
                    traineV -= elan.x * RigProfils.FouetRecul;
                    elan = Vector2.zero;
                }
                // Recul : ressort amorti qui ramène le corps à sa place.
                reculV += (-RigProfils.ReculRaideur * reculM - RigProfils.ReculAmorti * reculV) * dt;
                reculM += reculV * dt;
                float rm = reculM.magnitude;
                if (rm > RigProfils.ReculMax) reculM *= RigProfils.ReculMax / rm;
                // Traîne : la cape vise un angle opposé au déplacement, avec du retard et un petit dépassement.
                float cible = -vitesseLisse.x * RigProfils.TraineVitesse;
                traineV += (RigProfils.TraineRaideur * (cible - traineM) - RigProfils.TraineAmorti * traineV) * dt;
                traineM = Mathf.Clamp(traineM + traineV * dt, -RigProfils.TraineMax, RigProfils.TraineMax);

                arme = Mathf.MoveTowards(arme, etat == RigEtat.Arme ? 1f : 0f, dt / RigProfils.DureeArme);
                incant = Mathf.MoveTowards(incant, etat == RigEtat.Incantation ? 1f : 0f, dt / RigProfils.DureeIncant);
                frappeT = Mathf.MoveTowards(frappeT, 0f, dt / RigProfils.DureeFrappe);
                toucheT = Mathf.MoveTowards(toucheT, 0f, dt / RigProfils.DureeTouche);
                mort = etat == RigEtat.Mort ? Mathf.MoveTowards(mort, 1f, dt / RigProfils.DureeMort) : 0f;
            }
            // Départ vif, retour doux.
            frappe = frappeT * frappeT;
            touche = toucheT * toucheT;

            // Passage au repère de l'image d'origine.
            penche = vitesseLisse.x * k;
            monte = vitesseLisse.y;
            traine = traineM * k;
            reculX = reculM.x * k;
            reculY = reculM.y;
            visY = direction.y;
            deFace = variante < 2 && !profil.regardeAGauche;
            avantX = deFace ? direction.x * k : -1f;
        }

        /// Transformation de chaque os à partir de sa pose et de celle de son parent (les parents passent avant).
        void Matrices(RigOs[] os, float sg)
        {
            int n = Mathf.Min(nbOs, os.Length);
            for (int i = 0; i < n; i++)
            {
                float hx = geo.teteX[i], hy = geo.teteY[i];
                float ang = pAng[i] * sg;
                float cs = Mathf.Cos(ang), sn = Mathf.Sin(ang);
                // Échelle puis rotation autour de la tête de l'os, puis déplacement.
                float a = cs * pSx[i], b = -sn * pSy[i], c = sn * pSx[i], d = cs * pSy[i];
                float tx = hx + pDx[i] * sg - (a * hx + b * hy);
                float ty = hy + pDy[i] - (c * hx + d * hy);
                int p = os[i].parent;
                if (p >= 0 && p < i)
                {
                    ma[i] = ma[p] * a + mb[p] * c;
                    mb[i] = ma[p] * b + mb[p] * d;
                    mc[i] = mc[p] * a + md[p] * c;
                    md[i] = mc[p] * b + md[p] * d;
                    mx[i] = ma[p] * tx + mb[p] * ty + mx[p];
                    my[i] = mc[p] * tx + md[p] * ty + my[p];
                }
                else
                {
                    ma[i] = a; mb[i] = b; mc[i] = c; md[i] = d; mx[i] = tx; my[i] = ty;
                }
            }
            // Os en trop (ne devrait pas arriver) : ils ne bougent pas.
            for (int i = n; i < nbOs; i++) { ma[i] = 1f; mb[i] = 0f; mc[i] = 0f; md[i] = 1f; mx[i] = 0f; my[i] = 0f; }
        }

        /// Déplace les 70 sommets : mélange des os qui comptent pour chacun, points fixes, puis limite douce
        /// (un sommet ne s'éloigne jamais de plus de « maxDep » de sa place : l'image ne se déchire pas).
        void Deformer(float fl)
        {
            float[] rx = geo.rx, ry = geo.ry, anc = geo.ancre, poids = geo.poids;
            int[] liens = geo.liens;
            float h = geo.hauteur, pivX = geo.pivX, pivY = geo.pivY;
            float max = Mathf.Max(0.001f, profil.maxDep), max2 = max * max;
            int dernier = nbOs - 1;
            for (int i = 0; i < RigGeo.NbSommets; i++)
            {
                float x = rx[i], y = ry[i], px = 0f, py = 0f;
                int b = i * RigGeo.Liens;
                for (int k = 0; k < RigGeo.Liens; k++)
                {
                    float w = poids[b + k];
                    if (w <= 0f) break;
                    int o = liens[b + k];
                    if (o > dernier) o = dernier;
                    px += w * (ma[o] * x + mb[o] * y + mx[o]);
                    py += w * (mc[o] * x + md[o] * y + my[o]);
                }
                float dx = (px - x) * anc[i], dy = (py - y) * anc[i];
                float d2 = dx * dx + dy * dy;
                if (d2 > 0.0000001f)
                {
                    float s = max / Mathf.Sqrt(max2 + d2);
                    dx *= s;
                    dy *= s;
                }
                // Miroir (flipX) autour du pivot, comme le fait un SpriteRenderer.
                sommets[i].x = fl * ((x + dx) * h - pivX);
                sommets[i].y = (y + dy) * h - pivY;
                sommets[i].z = 0f;
            }
        }

        /// Flash : un second affichage du MÊME maillage déformé, en silhouette unie, juste au-dessus.
        void Flasher()
        {
            bool on = flashCouleur.a > FlashMin && Art.FlashMaterial != null;
            if (on && flashMr == null)
            {
                var go = new GameObject("rig_flash");
                go.transform.SetParent(transform, false);
                go.layer = gameObject.layer;
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                flashMr = go.AddComponent<MeshRenderer>();
                flashMr.sharedMaterial = Art.FlashMaterial;
                flashMr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                flashMr.receiveShadows = false;
                flashMr.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
                flashMr.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
                blocFlash = new MaterialPropertyBlock();
            }
            if (flashMr == null) return;
            if (flashMr.enabled != on) flashMr.enabled = on;
            if (!on) return;
            blocFlash.SetTexture(IdTex, geo.texture);
            blocFlash.SetColor(IdCouleur, flashCouleur);
            flashMr.SetPropertyBlock(blocFlash);
            flashMr.sortingLayerID = sr.sortingLayerID;
            flashMr.sortingOrder = sr.sortingOrder + 1;
        }

#if UNITY_EDITOR
        void DessinerOs(RigOs[] os, float fl)
        {
            int n = Mathf.Min(nbOs, os.Length);
            for (int i = 0; i < n; i++)
            {
                Vector3 a = PointOs(i, geo.teteX[i], geo.teteY[i], fl), b = PointOs(i, geo.queueX[i], geo.queueY[i], fl);
                UnityEngine.Debug.DrawLine(a, b, Color.yellow);
                UnityEngine.Debug.DrawLine(a + Vector3.left * 0.03f, a + Vector3.right * 0.03f, Color.red);
                UnityEngine.Debug.DrawLine(a + Vector3.down * 0.03f, a + Vector3.up * 0.03f, Color.red);
            }
        }

        Vector3 PointOs(int o, float x, float y, float fl)
        {
            float px = ma[o] * x + mb[o] * y + mx[o], py = mc[o] * x + md[o] * y + my[o];
            return transform.TransformPoint(new Vector3(fl * (px * geo.hauteur - geo.pivX), py * geo.hauteur - geo.pivY, 0f));
        }
#endif
    }
}

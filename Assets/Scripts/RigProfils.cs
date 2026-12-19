using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Fonction d'animation d'un profil : elle lit les signaux du Rig (temps, marche, armé, frappe, recul…)
    /// et écrit la pose de chaque os avec r.Os(...). Aucune image clé : tout est calculé à partir du temps.
    public delegate void RigPose(Rig r);

    /// Un os virtuel posé sur l'image. Coordonnées en parts de la case (0 à 1), x vers la droite, y vers le HAUT
    /// (0 = bas de la case). « rayon » = distance à laquelle son influence est divisée par 4 ; « force » = poids
    /// de départ (un os de corps pèse plus qu'un bout de cape).
    public class RigOs
    {
        public string nom;
        public int parent;                  // numéro de l'os parent (toujours plus petit que le sien), -1 = aucun
        public float x0, y0, x1, y1;        // tête (point d'attache, centre des rotations) et queue
        public float rayon, force;
        public float dirX, dirY;            // direction tête → queue, normalisée

        public RigOs(string nom, int parent, float x0, float y0, float x1, float y1, float rayon, float force = 1f)
        {
            this.nom = nom;
            this.parent = parent;
            this.x0 = x0; this.y0 = y0; this.x1 = x1; this.y1 = y1;
            this.rayon = Mathf.Max(0.01f, rayon);
            this.force = force;
            float dx = x1 - x0, dy = y1 - y0, d = Mathf.Sqrt(dx * dx + dy * dy);
            if (d > 0.0001f) { dirX = dx / d; dirY = dy / d; }
            else { dirX = 0f; dirY = 1f; }
        }
    }

    /// Un squelette type : ses os, ses points fixes au sol, sa limite de déformation et sa fonction d'animation.
    public class RigProfil
    {
        public string nom;
        public RigOs[] os;                  // os de l'image unique (monstre, PNJ) ou des vues de face et de dos
        public RigOs[] osProfil;            // héros : os de la vue de profil, dessinée regard à GAUCHE (même nombre d'os)
        public bool quatreVues;             // feuille 2x2 de héros : face, dos (= face en miroir), gauche, droite (= gauche en miroir)
        public bool regardeAGauche;         // image unique dessinée regard à gauche (monstres) : « devant » = vers la gauche
        public float pied0 = -1f, pied1 = -1f;   // sous pied0 l'image ne bouge presque pas, au-dessus de pied1 elle est libre
        public float[] ancres;              // points fixes en plus (pattes en hauteur) : x, y, rayon, à la suite
        public float maxDep = 0.08f;        // déplacement maximal d'un sommet, en part de la hauteur de la case
        public RigPose pose;
        // Géométries déjà calculées, par image, pour les 4 variantes (face, dos, profil gauche, profil droit).
        public readonly Dictionary<Sprite, RigGeo>[] geos =
        {
            new Dictionary<Sprite, RigGeo>(), new Dictionary<Sprite, RigGeo>(),
            new Dictionary<Sprite, RigGeo>(), new Dictionary<Sprite, RigGeo>()
        };

        public int NbOs
        {
            get
            {
                int n = os != null ? os.Length : 0;
                if (osProfil != null && osProfil.Length > n) n = osProfil.Length;
                return n;
            }
        }
    }

    /// Tous les squelettes du jeu et la table « image → squelette ». Ajouter un monstre = une ligne dans ParImage
    /// (et, si sa silhouette est nouvelle, un profil de plus dans Construire).
    public static class RigProfils
    {
        // ------------------------------------------------------------------ réglages communs (signaux du Rig)
        public const float VitesseRef = 3.6f;       // vitesse de marche normale (cases par seconde) : donne « marche = 1 »
        public const float VitesseMax = 1.6f;       // au-delà de 1,6 fois cette vitesse, plus d'effet (roulade, bond)
        public const float SeuilMarche = 0.12f;     // en dessous de 12 % de la vitesse normale : à l'arrêt
        public const float CadenceMarche = 2f;      // cycles de marche par seconde (2 pas par cycle, comme les images de marche à 8 i/s)
        public const float MarcheVite = 8f;         // passage repos ↔ marche en 1/8 s
        public const float LissageVitesse = 10f;    // lissage de la vitesse (inclinaison sans à-coup)
        public const float DureeArme = 0.07f;       // temps pour prendre la pose « armé »
        public const float DureeFrappe = 0.22f;     // durée de l'élan de frappe (il retombe tout seul)
        public const float DureeIncant = 0.15f;
        public const float DureeTouche = 0.25f;     // durée de l'écrasement d'un coup reçu
        public const float DureeMort = 0.35f;       // durée de l'affaissement
        public const float ForceMin = 0.5f, ForceMax = 1.6f;     // bornes de l'intensité donnée à Etat()
        // Traîne (cape, queue, lanterne, bas de manteau) : un ressort qui suit le mouvement avec du retard.
        public const float TraineVitesse = 0.30f;   // angle visé (radians) à la vitesse de marche normale
        public const float TraineRaideur = 90f, TraineAmorti = 9f;
        public const float TraineMax = 0.55f;       // radians
        public const float FouetCape = 6f;          // coup de fouet de la cape au moment de la frappe (radians par seconde)
        public const float FouetRecul = 4f;         // la traîne sursaute aussi quand on prend un coup
        // Recul amorti (Impulsion) : un ressort qui ramène le haut du corps à sa place.
        public const float ReculRaideur = 180f, ReculAmorti = 16f;
        public const float ReculElan = 0.9f;        // vitesse de départ pour une force de 1 (parts de case par seconde)
        public const float ReculMax = 0.06f;        // jamais plus de 6 % de la hauteur de la case

        const float D = Mathf.Deg2Rad;
        const float Tour = Mathf.PI * 2f;

        // ------------------------------------------------------------------ réglages des humanoïdes (héros, PNJ, Oriane)
        const float HumRespHz = 0.45f, HumResp = 0.015f;            // respiration du buste : 1,5 %
        const float HumHocheHz = 0.31f, HumHoche = 1.5f;            // hochement de tête (degrés)
        const float HumRebond = 0.014f;                             // rebond de marche, 2 temps par cycle
        const float HumRoulis = 1.5f;                               // balancement du bassin en marchant (degrés)
        const float HumPenche = 6f;                                 // buste penché dans le sens de la marche (degrés)
        const float HumCapeHz = 0.8f, HumCape1 = 3f, HumCape2 = 5f; // ondulation de la cape (degrés)
        const float HumCapeEcart = 4f, HumCapeFouet = 6f;           // vues de face : la cape s'écarte en marchant, claque à la frappe
        const float HumArmeArriere = 7f, HumArmeTorsion = 0.05f, HumArmeBas = 0.012f;
        const float HumBrasArme = 16f, HumBrasFrappe = 22f, HumBrasIncant = 10f;
        const float HumFrappeAvant = 10f, HumFrappeElan = 0.03f, HumFrappeEtire = 0.06f;
        const float HumIncantHaut = 0.03f;
        const float HumToucheEcrase = 0.06f, HumToucheTete = 2f;    // la tête part en arrière : 2 radians par part de case de recul
        const float HumMortBas = 0.10f, HumMortEcrase = 0.25f, HumMortPenche = 8f;

        // ------------------------------------------------------------------ réglages des monstres
        const float QuadTrot = 0.012f, QuadRoulis = 2f, QuadResp = 0.015f;
        const float QuadRamasse = 0.02f, QuadBond = 0.04f;
        const float QuadTeteHz = 0.7f, QuadTete = 2f, QuadTeteMarche = 3f, QuadTeteArme = 8f, QuadTetePlonge = 14f;
        const float QuadQueueHz = 1.1f, QuadQueue1 = 5f, QuadQueue2 = 8f;

        const float GelResp = 0.03f, GelRespHz = 0.8f, GelSaut = 0.06f;
        const float GelArme = 0.10f, GelFrappe = 0.12f, GelTouche = 0.10f, GelMort = 0.35f;

        const float FlamFlotte = 0.02f, FlamFlotteHz = 0.6f, FlamDanse = 6f, FlamPalpite = 0.06f;

        const float PlanteDandine = 4f, PlanteChapeau = 1.5f, PlanteBord = 3f, PlanteBordMarche = 4f;
        const float PlanteArme = 0.08f, PlanteFrappe = 0.08f;

        const float OisCou = 2.5f, OisCouMarche = 4f, OisCouArme1 = 12f, OisCouArme2 = 8f;
        const float OisBec1 = 16f, OisBec2 = 10f, OisBecTete = 8f, OisBecElan = 0.03f;

        const float CrapResp = 0.02f, CrapSaut = 0.07f;
        const float CrapGorgeRepos = 0.04f, CrapGorgeArme = 0.30f, CrapGorgeHz = 0.9f;
        const float CrapLanterne1 = 4f, CrapLanterne2 = 6f;

        const float SerpHz = 0.55f, SerpAmp = 0.022f, SerpPas = 0.9f, SerpMarche = 0.6f;
        const float SerpRecule = 0.04f, SerpMord = 0.07f, SerpGueule = 0.12f;

        const float ColRespHz = 0.35f, ColResp = 0.02f;
        const float ColRoulis = 3f, ColPas = 0.015f, ColEpaule = 2f, ColEpauleMarche = 5f;
        const float ColChargeHz = 0.45f, ColCharge = 6f, ColChargeArme = 25f, ColChargeFrappe = 30f;
        const float ColArmeArriere = 5f, ColFrappeAvant = 8f;

        const float SpecFlotteHz = 0.5f, SpecFlotte = 0.02f, SpecPenche = 5f;
        const float SpecBasHz = 0.9f, SpecBas1 = 5f, SpecBas2 = 9f;
        const float SpecLanterne = 4f, SpecLanterneArme = 20f, SpecLanterneFrappe = 15f;

        static readonly Dictionary<string, RigProfil> profils = new Dictionary<string, RigProfil>();
        static readonly Dictionary<string, string> parImage = new Dictionary<string, string>();
        static RigProfil defaut;

        static RigProfils() { Construire(); }

        /// Profil nommé « nom » ; le profil par défaut (sûr pour n'importe quelle image) s'il n'existe pas.
        public static RigProfil Get(string nom)
        {
            RigProfil p;
            if (!string.IsNullOrEmpty(nom) && profils.TryGetValue(nom, out p)) return p;
            return defaut;
        }

        /// Nom du profil à donner à une image (« heros_barbare », « monstre_loup », « pnj_maelle »…).
        public static string NomPour(string image)
        {
            if (string.IsNullOrEmpty(image)) return "defaut";
            string nom;
            if (parImage.TryGetValue(image, out nom)) return nom;
            if (image.StartsWith("heros_")) return "humanoide";
            if (image.StartsWith("pnj_")) return "pnj";
            return "defaut";
        }

        static RigProfil Ajoute(RigProfil p)
        {
            profils[p.nom] = p;
            return p;
        }

        static void Construire()
        {
            // --- Table image → profil. Les héros (« heros_ ») et les PNJ (« pnj_ ») sont reconnus par leur préfixe.
            parImage["monstre_loup"] = "quadrupede";
            parImage["monstre_cerf"] = "cerf";
            parImage["monstre_slime"] = "gelee";
            parImage["monstre_champignon"] = "plante";
            // Marais (images pas encore livrées : os posés d'après la description, à recaler en les voyant).
            parImage["monstre_echassier"] = "oiseau";
            parImage["monstre_crapaud"] = "crapaud";
            parImage["monstre_follet"] = "flamme";
            parImage["monstre_tourbier"] = "colosse";
            parImage["monstre_lanternier"] = "spectre";
            parImage["monstre_sonneur"] = "colosse";
            parImage["monstre_avaleuse"] = "serpent";
            parImage["oriane"] = "pnj";
            parImage["pnj_oriane"] = "pnj";

            // --- Défaut : deux os, pour une image inconnue ou une forme provisoire. Respire et accuse les coups.
            defaut = Ajoute(new RigProfil
            {
                nom = "defaut",
                os = new[]
                {
                    new RigOs("base", -1, 0.50f, 0.10f, 0.50f, 0.50f, 0.35f),
                    new RigOs("haut", 0, 0.50f, 0.50f, 0.50f, 0.90f, 0.30f)
                },
                pied0 = 0.05f, pied1 = 0.25f, maxDep = 0.06f, pose = PoseDefaut
            });

            // --- Humanoïde. Personnages « chibi » : jambes de 0,07 à 0,30, buste de 0,30 à 0,60, grosse tête au-dessus.
            // Vue de face : l'arme est à gauche de l'image, les deux pans de cape pendent de chaque côté.
            RigOs[] face =
            {
                new RigOs("bassin", -1, 0.50f, 0.28f, 0.50f, 0.42f, 0.24f, 1.2f),
                new RigOs("buste", 0, 0.50f, 0.42f, 0.50f, 0.60f, 0.20f),
                new RigOs("tete", 1, 0.50f, 0.60f, 0.50f, 0.86f, 0.22f, 1.2f),
                new RigOs("cape1", 1, 0.30f, 0.50f, 0.24f, 0.26f, 0.10f, 0.8f),
                new RigOs("cape2", 1, 0.70f, 0.50f, 0.76f, 0.26f, 0.10f, 0.8f),
                new RigOs("bras", 1, 0.38f, 0.48f, 0.20f, 0.30f, 0.10f, 0.9f)
            };
            // Vue de profil, regard à gauche : la cape (ou la capuche, la fourrure) traîne derrière, à droite ;
            // l'arme est devant. Ici la cape est une chaîne de 2 os.
            RigOs[] profil =
            {
                new RigOs("bassin", -1, 0.50f, 0.28f, 0.50f, 0.42f, 0.24f, 1.2f),
                new RigOs("buste", 0, 0.50f, 0.42f, 0.50f, 0.60f, 0.20f),
                new RigOs("tete", 1, 0.50f, 0.60f, 0.48f, 0.86f, 0.22f, 1.2f),
                new RigOs("cape1", 1, 0.62f, 0.56f, 0.68f, 0.38f, 0.10f, 0.8f),
                new RigOs("cape2", 3, 0.68f, 0.38f, 0.72f, 0.20f, 0.10f, 0.8f),
                new RigOs("bras", 1, 0.45f, 0.48f, 0.25f, 0.36f, 0.10f, 0.9f)
            };
            Ajoute(new RigProfil
            {
                nom = "humanoide", os = face, osProfil = profil, quatreVues = true,
                pied0 = 0.07f, pied1 = 0.26f, maxDep = 0.09f, pose = PoseHumanoide
            });
            // PNJ et Oriane : une seule image, de face. Mêmes os, même animation (ils ne font que respirer).
            Ajoute(new RigProfil
            {
                nom = "pnj", os = face,
                pied0 = 0.04f, pied1 = 0.24f, maxDep = 0.07f, pose = PoseHumanoide
            });

            // --- Quadrupède (Loup gris) : vu de trois quarts, tête en bas à gauche, queue en haut à droite.
            // Ses pattes arrière sont dessinées plus haut que ses pattes avant : on les fixe par des points d'ancrage.
            Ajoute(new RigProfil
            {
                nom = "quadrupede", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("corps", -1, 0.62f, 0.55f, 0.40f, 0.52f, 0.26f, 1.2f),
                    new RigOs("tete", 0, 0.36f, 0.48f, 0.18f, 0.36f, 0.16f),
                    new RigOs("queue1", 0, 0.70f, 0.62f, 0.80f, 0.74f, 0.10f, 0.9f),
                    new RigOs("queue2", 2, 0.80f, 0.74f, 0.88f, 0.86f, 0.10f, 0.9f),
                    new RigOs("echine", 0, 0.55f, 0.62f, 0.45f, 0.72f, 0.10f, 0.6f)
                },
                pied0 = 0.07f, pied1 = 0.24f,
                ancres = new[] { 0.28f, 0.12f, 0.12f, 0.50f, 0.29f, 0.08f, 0.72f, 0.40f, 0.08f },
                maxDep = 0.07f, pose = PoseQuadrupede
            });
            // --- Grand Cerf blanc : même animation, autres mesures. Les bois (et la lanterne qui y pend) suivent la tête.
            Ajoute(new RigProfil
            {
                nom = "cerf", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("corps", -1, 0.72f, 0.52f, 0.45f, 0.52f, 0.28f, 1.2f),
                    new RigOs("tete", 0, 0.42f, 0.56f, 0.30f, 0.46f, 0.14f),
                    new RigOs("queue1", 0, 0.88f, 0.58f, 0.94f, 0.62f, 0.08f, 0.9f),
                    new RigOs("queue2", 2, 0.94f, 0.62f, 0.99f, 0.66f, 0.08f, 0.9f),
                    new RigOs("bois", 1, 0.36f, 0.62f, 0.40f, 0.90f, 0.26f, 1.1f)
                },
                pied0 = 0.02f, pied1 = 0.18f,
                ancres = new[] { 0.12f, 0.20f, 0.08f, 0.34f, 0.07f, 0.10f, 0.62f, 0.25f, 0.08f, 0.93f, 0.22f, 0.07f },
                maxDep = 0.06f, pose = PoseQuadrupede
            });

            // --- Gelée (Slime de mousse) : une base posée au sol et un dôme qui tremble.
            Ajoute(new RigProfil
            {
                nom = "gelee",
                os = new[]
                {
                    new RigOs("base", -1, 0.50f, 0.20f, 0.50f, 0.45f, 0.36f),
                    new RigOs("dome", 0, 0.50f, 0.45f, 0.50f, 0.80f, 0.30f)
                },
                pied0 = 0.16f, pied1 = 0.26f, maxDep = 0.09f, pose = PoseGelee
            });
            // --- Flamme (Follet) : boule de flamme qui flotte. Rien n'est fixé au sol.
            Ajoute(new RigProfil
            {
                nom = "flamme",
                os = new[]
                {
                    new RigOs("coeur", -1, 0.50f, 0.35f, 0.50f, 0.55f, 0.32f),
                    new RigOs("pointe", 0, 0.50f, 0.55f, 0.50f, 0.88f, 0.26f)
                },
                maxDep = 0.09f, pose = PoseFlamme
            });

            // --- Plante (Champignon rôdeur) : un pied à petites pattes, un large chapeau, deux bords qui battent.
            Ajoute(new RigProfil
            {
                nom = "plante",
                os = new[]
                {
                    new RigOs("pied", -1, 0.50f, 0.20f, 0.50f, 0.42f, 0.22f, 1.1f),
                    new RigOs("chapeau", 0, 0.50f, 0.45f, 0.50f, 0.80f, 0.28f, 1.1f),
                    new RigOs("bordG", 1, 0.30f, 0.55f, 0.14f, 0.50f, 0.12f, 0.9f),
                    new RigOs("bordD", 1, 0.70f, 0.55f, 0.86f, 0.50f, 0.12f, 0.9f)
                },
                pied0 = 0.15f, pied1 = 0.28f, maxDep = 0.07f, pose = PosePlante
            });

            // --- Oiseau (Échassier) : grand oiseau debout sur de longues pattes, long cou, long bec vers la gauche.
            Ajoute(new RigProfil
            {
                nom = "oiseau", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("corps", -1, 0.56f, 0.40f, 0.50f, 0.58f, 0.22f, 1.2f),
                    new RigOs("cou1", 0, 0.48f, 0.58f, 0.42f, 0.74f, 0.11f),
                    new RigOs("cou2", 1, 0.42f, 0.74f, 0.38f, 0.86f, 0.10f),
                    new RigOs("bec", 2, 0.38f, 0.86f, 0.15f, 0.80f, 0.10f),
                    new RigOs("queue", 0, 0.62f, 0.50f, 0.80f, 0.45f, 0.12f, 0.8f)
                },
                pied0 = 0.04f, pied1 = 0.32f, maxDep = 0.08f, pose = PoseOiseau
            });

            // --- Crapaud : trapu, gorge qui gonfle, lanterne au bout d'une tige au-dessus de la tête.
            Ajoute(new RigProfil
            {
                nom = "crapaud", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("corps", -1, 0.50f, 0.15f, 0.50f, 0.45f, 0.36f, 1.2f),
                    new RigOs("gorge", 0, 0.40f, 0.33f, 0.34f, 0.28f, 0.13f, 1.3f),
                    new RigOs("tete", 0, 0.46f, 0.45f, 0.40f, 0.62f, 0.18f),
                    new RigOs("tige", 2, 0.46f, 0.66f, 0.45f, 0.80f, 0.08f, 0.9f),
                    new RigOs("lanterne", 3, 0.45f, 0.80f, 0.42f, 0.93f, 0.10f, 0.9f)
                },
                pied0 = 0.06f, pied1 = 0.20f, maxDep = 0.08f, pose = PoseCrapaud
            });

            // --- Serpent (Avaleuse) : corps enroulé en S, de la queue (en bas à droite) à la gueule (en haut à gauche).
            // Les os ne sont pas enchaînés : chacun glisse de côté avec un retard sur le précédent, c'est l'ondulation.
            Ajoute(new RigProfil
            {
                nom = "serpent", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("queue", -1, 0.70f, 0.12f, 0.35f, 0.25f, 0.14f),
                    new RigOs("anneau1", -1, 0.35f, 0.25f, 0.65f, 0.42f, 0.14f),
                    new RigOs("anneau2", -1, 0.65f, 0.42f, 0.38f, 0.58f, 0.14f),
                    new RigOs("cou", -1, 0.38f, 0.58f, 0.55f, 0.74f, 0.14f),
                    new RigOs("gueule", -1, 0.55f, 0.74f, 0.30f, 0.86f, 0.16f, 1.1f)
                },
                pied0 = 0.04f, pied1 = 0.16f, maxDep = 0.07f, pose = PoseSerpent
            });

            // --- Colosse (Tourbier, Sonneur) : masse lourde, épaules larges, un bras ou une cloche qui pend à gauche.
            Ajoute(new RigProfil
            {
                nom = "colosse", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("bassin", -1, 0.50f, 0.15f, 0.50f, 0.40f, 0.32f, 1.2f),
                    new RigOs("torse", 0, 0.50f, 0.40f, 0.50f, 0.66f, 0.28f, 1.1f),
                    new RigOs("tete", 1, 0.50f, 0.66f, 0.50f, 0.84f, 0.14f),
                    new RigOs("epauleG", 1, 0.38f, 0.62f, 0.20f, 0.50f, 0.15f),
                    new RigOs("epauleD", 1, 0.62f, 0.62f, 0.80f, 0.50f, 0.15f),
                    new RigOs("charge", 3, 0.24f, 0.48f, 0.22f, 0.24f, 0.13f)
                },
                pied0 = 0.04f, pied1 = 0.20f, maxDep = 0.07f, pose = PoseColosse
            });

            // --- Spectre (Lanternier) : il flotte, rien n'est fixé au sol ; le bas du manteau est une chaîne de 2 os.
            Ajoute(new RigProfil
            {
                nom = "spectre", regardeAGauche = true,
                os = new[]
                {
                    new RigOs("corps", -1, 0.50f, 0.45f, 0.50f, 0.68f, 0.26f, 1.2f),
                    new RigOs("tete", 0, 0.50f, 0.68f, 0.50f, 0.88f, 0.16f),
                    new RigOs("bas1", 0, 0.50f, 0.45f, 0.50f, 0.25f, 0.20f),
                    new RigOs("bas2", 2, 0.50f, 0.25f, 0.50f, 0.08f, 0.20f),
                    new RigOs("lanterne", 0, 0.38f, 0.55f, 0.22f, 0.40f, 0.12f, 0.9f),
                    new RigOs("baton", 0, 0.64f, 0.55f, 0.72f, 0.30f, 0.10f, 0.8f)
                },
                maxDep = 0.09f, pose = PoseSpectre
            });
        }

        // ------------------------------------------------------------------ animations
        // Repère des poses : celui de l'image d'origine (non retournée). Un angle positif tourne dans le sens
        // inverse des aiguilles d'une montre : le haut d'un os vertical part vers la GAUCHE. Les déplacements
        // sont en parts de la hauteur de la case. Le Rig retourne lui-même le tout pour les vues en miroir.

        static float Onde(float t, float hz, float retard = 0f) { return Mathf.Sin(t * hz * Tour - retard); }

        static void PoseDefaut(Rig r)
        {
            float resp = Onde(r.t, 0.5f);
            float sy = (1f + 0.015f * resp) * (1f - 0.06f * r.touche) * (1f - 0.25f * r.mort);
            r.Os(0, 0f, r.reculX * 0.5f, 0f, 1f + 0.04f * r.touche, sy);
            r.Os(1, -r.penche * 4f * D * r.marche + r.avantX * 4f * D * r.arme - r.avantX * 6f * D * r.frappe,
                r.reculX * 0.5f, r.reculY * 0.5f - 0.04f * r.mort, 1f, 1f + 0.04f * r.frappe);
        }

        static void PoseHumanoide(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, HumRespHz);
            float pasS = Mathf.Sin(r.pas);
            // Marche faite par le squelette : seulement quand les jambes ne sont pas dessinées (PNJ, héros sans
            // images de marche). Sinon elle se superposait aux images, hors cadence.
            float pasM = r.marcheDessinee ? 0f : r.marche;
            float rebond = (Mathf.Abs(pasS) - 0.5f) * HumRebond * pasM;

            // Bassin : rebond en 2 temps, léger roulis, moitié du recul ; il s'écrase sous un coup et à la mort.
            r.Os(0, pasS * HumRoulis * D * pasM - r.avantX * HumMortPenche * D * r.mort,
                r.reculX * 0.4f, rebond + r.reculY * 0.4f - HumMortBas * r.mort,
                1f + 0.04f * r.touche,
                (1f - HumToucheEcrase * r.touche) * (1f - HumMortEcrase * r.mort));

            // Buste : respire ; penché dans le sens de la marche ; vers l'arrière et tordu quand il arme ;
            // projeté vers la cible et étiré quand il frappe ; se dresse pendant une incantation.
            float buste = -r.penche * HumPenche * D * r.marche
                + r.avantX * HumArmeArriere * D * r.arme * f
                - r.avantX * HumFrappeAvant * D * r.frappe * f;
            float busteSx = 1f - HumArmeTorsion * r.arme * f;
            float busteSy = (1f + HumResp * resp * (1f - 0.5f * r.marche))
                * (1f + HumFrappeEtire * r.frappe * f)
                * (1f + HumIncantHaut * r.incant + 0.008f * r.incant * Onde(r.t, 4f));
            r.Os(1, buste,
                r.reculX * 0.6f + r.avantX * HumFrappeElan * r.frappe * f,
                r.reculY * 0.6f - HumArmeBas * r.arme * f + r.visY * 0.02f * r.frappe * f,
                busteSx, busteSy);

            // Tête : hoche doucement, rattrape le buste avec un temps de retard, part en arrière sous un coup.
            r.Os(2, Onde(r.t, HumHocheHz) * HumHoche * D * (1f - r.marche) - buste * 0.4f - r.reculX * HumToucheTete,
                0f, Mathf.Abs(Mathf.Sin(r.pas - 0.6f)) * HumRebond * 0.3f * pasM, 1f, 1f);

            // Cape et cheveux : ondulent au repos, traînent derrière en marchant, claquent à la frappe. Avec des
            // jambes dessinées, l'ondulation ne double plus en marchant : les pans descendent jusqu'aux hanches et
            // tout le bas du corps se balançait de gauche à droite, vu de dos.
            float c1 = Onde(r.t, HumCapeHz) * HumCape1 * D * (1f + pasM);
            float c2 = Onde(r.t, HumCapeHz, 1.1f) * HumCape2 * D * (1f + pasM);
            if (r.deFace)
            {
                // De face ou de dos : un pan de chaque côté, qui s'écartent en marchant et à la frappe. Avec des
                // jambes dessinées, ils ne s'écartent plus en marchant (les hanches s'élargissaient pendant toute
                // la marche vers le haut ou vers le bas).
                float ecart = (HumCapeEcart * pasM * Mathf.Abs(r.monte) + HumCapeFouet * r.frappe) * D;
                r.Os(3, c1 + r.traine * 0.8f - ecart, 0f, 0f, 1f, 1f);
                r.Os(4, c2 + r.traine * 0.8f + ecart, 0f, 0f, 1f, 1f);
            }
            else
            {
                r.Os(3, c1 + r.traine, 0f, 0f, 1f, 1f);
                r.Os(4, c2 + r.traine * 0.8f, 0f, 0f, 1f, 1f);
            }

            // Bras côté arme : se lève en armant, s'abat à la frappe, se lève pendant une incantation.
            r.Os(5, Onde(r.t, HumRespHz, 0.8f) * 1f * D
                - HumBrasArme * D * r.arme * f + HumBrasFrappe * D * r.frappe * f
                - (HumBrasIncant + 2f * Onde(r.t, 3f)) * D * r.incant,
                0f, 0f, 1f, 1f);
        }

        static void PoseQuadrupede(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, 0.6f);
            // Corps : trot, respiration ; il se ramasse vers l'arrière avant de mordre, puis se jette en avant.
            r.Os(0, Mathf.Sin(r.pas) * QuadRoulis * D * r.marche + 6f * D * r.mort,
                r.reculX + QuadRamasse * r.arme * f - QuadBond * r.frappe * f,
                Mathf.Sin(r.pas * 2f) * QuadTrot * r.marche + r.reculY * 0.5f - 0.06f * r.mort,
                1f + 0.05f * r.frappe * f,
                (1f + QuadResp * resp) * (1f - 0.05f * r.arme * f) * (1f - 0.06f * r.touche) * (1f - 0.2f * r.mort));
            // Tête : se balance, hoche au trot, se relève en armant, plonge à l'attaque.
            float tete = Onde(r.t, QuadTeteHz) * QuadTete * D
                + Mathf.Sin(r.pas * 2f + 0.8f) * QuadTeteMarche * D * r.marche
                - QuadTeteArme * D * r.arme * f + QuadTetePlonge * D * r.frappe * f + 10f * D * r.mort;
            r.Os(1, tete, -0.02f * r.frappe * f, 0f, 1f, 1f);
            // Queue : bat doucement, suit le mouvement avec du retard.
            r.Os(2, Onde(r.t, QuadQueueHz) * QuadQueue1 * D + r.traine * 0.6f, 0f, 0f, 1f, 1f);
            r.Os(3, Onde(r.t, QuadQueueHz, 0.9f) * QuadQueue2 * D + r.traine * 0.5f, 0f, 0f, 1f, 1f);
            // Échine (Loup) ou bois (Cerf) : un léger contre-mouvement, en retard sur la tête.
            r.Os(4, Onde(r.t, QuadTeteHz, 0.7f) * 1.5f * D - tete * 0.2f, 0f, 0f, 1f, 1f);
        }

        static void PoseGelee(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, GelRespHz);
            float saut = Mathf.Sin(r.pas * 2f) * GelSaut * r.marche;
            // Écrasement-étirement : ce que la gelée gagne en hauteur, elle le perd en largeur.
            float sy = (1f + GelResp * resp + saut) * (1f - GelArme * r.arme * f) * (1f + GelFrappe * r.frappe * f)
                * (1f - GelTouche * r.touche) * (1f - GelMort * r.mort);
            float sx = (1f - GelResp * 0.6f * resp - saut * 0.6f) * (1f + GelArme * 0.8f * r.arme * f)
                * (1f - GelFrappe * 0.6f * r.frappe * f) * (1f + GelTouche * 0.7f * r.touche) * (1f + GelMort * 0.5f * r.mort);
            r.Os(0, 0f, r.reculX * 0.5f + r.avantX * 0.02f * r.frappe * f, 0f, sx, sy);
            // Le dôme tremble : il suit avec du retard et dépasse un peu.
            r.Os(1, r.traine * 0.6f, r.reculX + Onde(r.t, 1.3f) * 0.006f, r.reculY * 0.5f, 1f, 1f);
        }

        static void PoseFlamme(Rig r)
        {
            float f = r.force;
            float gonfle = (1f - 0.10f * r.arme * f) * (1f + 0.12f * r.frappe * f) * (1f - 0.5f * r.mort) * (1f - 0.08f * r.touche);
            r.Os(0, -r.penche * 5f * D * r.marche,
                r.reculX, Onde(r.t, FlamFlotteHz) * FlamFlotte + r.reculY - 0.05f * r.mort, gonfle, gonfle);
            // La pointe danse et palpite ; elle se couche vers l'arrière quand le follet avance.
            r.Os(1, Onde(r.t, 2.3f) * FlamDanse * D + r.traine,
                0f, 0f, 1f, 1f + FlamPalpite * Onde(r.t, 3.1f) + 0.10f * r.frappe * f);
        }

        static void PosePlante(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, 0.6f);
            float pied = Mathf.Sin(r.pas) * PlanteDandine * D * r.marche;
            r.Os(0, pied, r.reculX * 0.5f, Mathf.Abs(Mathf.Sin(r.pas)) * 0.01f * r.marche,
                1f + 0.04f * r.touche, (1f + 0.015f * resp) * (1f - 0.06f * r.touche) * (1f - 0.2f * r.mort));
            // Chapeau : garde l'équilibre, rebondit en marchant, se tasse avant le coup puis se détend.
            r.Os(1, -pied * 0.5f + resp * PlanteChapeau * D + r.traine * 0.5f,
                r.reculX * 0.5f, r.reculY * 0.5f - 0.015f * r.arme * f + 0.02f * r.frappe * f - 0.08f * r.mort,
                1f + 0.05f * r.arme * f,
                (1f + 0.03f * r.marche * Mathf.Sin(r.pas * 2f + 1f)) * (1f - PlanteArme * r.arme * f)
                * (1f + PlanteFrappe * r.frappe * f) * (1f - 0.3f * r.mort));
            // Bords du chapeau : ils battent, tombent en armant, se relèvent d'un coup à la frappe.
            float bat = (Onde(r.t, 0.6f, 0.8f) * PlanteBord + Mathf.Sin(r.pas * 2f) * PlanteBordMarche * r.marche
                + 6f * r.arme * f - 8f * r.frappe * f) * D;
            r.Os(2, bat, 0f, 0f, 1f, 1f);
            r.Os(3, -bat, 0f, 0f, 1f, 1f);
        }

        static void PoseOiseau(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, 0.5f);
            r.Os(0, Mathf.Sin(r.pas) * 2f * D * r.marche + 4f * D * r.mort,
                r.reculX * 0.6f, Mathf.Abs(Mathf.Sin(r.pas)) * 0.012f * r.marche + r.reculY * 0.5f - 0.10f * r.mort,
                1f, (1f + 0.012f * resp) * (1f - 0.05f * r.touche) * (1f - 0.15f * r.mort));
            // Cou : se balance, avance et recule à chaque pas ; il se replie en armant puis se détend d'un coup.
            r.Os(1, resp * OisCou * D + Mathf.Sin(r.pas * 2f) * OisCouMarche * D * r.marche
                - OisCouArme1 * D * r.arme * f + OisBec1 * D * r.frappe * f + 25f * D * r.mort - r.reculX * 1.5f,
                0f, 0f, 1f, 1f);
            r.Os(2, Onde(r.t, 0.5f, 0.8f) * OisCou * D - OisCouArme2 * D * r.arme * f + OisBec2 * D * r.frappe * f + 20f * D * r.mort,
                0f, 0f, 1f, 1f);
            // Tête et bec : le coup de bec part vers l'avant et vers le bas.
            r.Os(3, Onde(r.t, 0.5f, 1.4f) * 2f * D + OisBecTete * D * r.frappe * f, -OisBecElan * r.frappe * f, 0f, 1f, 1f);
            r.Os(4, Onde(r.t, 0.7f) * 3f * D + r.traine * 0.5f, 0f, 0f, 1f, 1f);
        }

        static void PoseCrapaud(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, 0.5f);
            float saut = Mathf.Sin(r.pas * 2f) * CrapSaut * r.marche;
            r.Os(0, 0f, r.reculX * 0.5f - 0.03f * r.frappe * f, 0f,
                (1f - CrapResp * 0.5f * resp - saut * 0.6f) * (1f + 0.06f * r.arme * f) * (1f + 0.05f * r.touche) * (1f + 0.15f * r.mort),
                (1f + CrapResp * resp + saut) * (1f - 0.06f * r.arme * f) * (1f + 0.06f * r.frappe * f)
                * (1f - 0.08f * r.touche) * (1f - 0.3f * r.mort));
            // Gorge : bat doucement au repos, gonfle fort pendant qu'il prépare son coup, se vide à la frappe.
            float gorge = 1f + CrapGorgeRepos * Mathf.Max(0f, Onde(r.t, CrapGorgeHz)) + CrapGorgeArme * r.arme * f - 0.10f * r.frappe * f;
            r.Os(1, 0f, 0f, 0f, gorge, gorge);
            r.Os(2, Onde(r.t, 0.4f) * 1.5f * D - 5f * D * r.arme * f + 8f * D * r.frappe * f, -0.02f * r.frappe * f, r.reculY * 0.5f, 1f, 1f);
            // Lanterne au bout de sa tige : elle se balance et suit le mouvement avec du retard.
            r.Os(3, r.traine * 0.8f + Onde(r.t, 0.8f) * CrapLanterne1 * D, 0f, 0f, 1f, 1f);
            r.Os(4, r.traine * 0.6f + Onde(r.t, 0.8f, 1.1f) * CrapLanterne2 * D, 0f, 0f, 1f, 1f);
        }

        static void PoseSerpent(Rig r)
        {
            float f = r.force;
            var os = r.profil.os;
            int n = os.Length;
            for (int i = 0; i < n; i++)
            {
                float k = n > 1 ? i / (float)(n - 1) : 1f;      // 0 = queue, 1 = gueule
                // Onde qui remonte de la queue vers la gueule : chaque anneau glisse de côté, en travers de son os.
                float phase = r.t * SerpHz * Tour + r.pas * SerpMarche - i * SerpPas;
                float cote = Mathf.Sin(phase) * SerpAmp * (0.4f + 0.6f * k) * (1f + 0.5f * r.marche);
                float dx = -os[i].dirY * cote + r.reculX * k;
                float dy = os[i].dirX * cote + r.reculY * k - 0.05f * r.mort * k;
                float s = (1f + 0.02f * Mathf.Sin(phase + 1f)) * (1f - 0.15f * r.mort);
                if (i >= n - 2)
                {
                    // Cou et gueule : ils reculent en armant, puis la gueule s'ouvre et se jette en avant.
                    float part = i == n - 1 ? 1f : 0.45f;
                    float elan = (SerpMord * r.frappe - SerpRecule * r.arme) * f * part;
                    dx += os[i].dirX * elan;
                    dy += os[i].dirY * elan;
                    if (i == n - 1) s *= 1f + SerpGueule * r.arme * f + 0.10f * r.frappe * f;
                }
                r.Os(i, 0f, dx, dy, s, s);
            }
        }

        static void PoseColosse(Rig r)
        {
            float f = r.force;
            float resp = Onde(r.t, ColRespHz);
            // Pas lourds : un cycle de marche sur deux, et le corps retombe à chaque pas.
            float pasL = r.pas * 0.5f;
            r.Os(0, Mathf.Sin(pasL) * ColRoulis * D * r.marche,
                r.reculX * 0.4f, -Mathf.Abs(Mathf.Sin(pasL)) * ColPas * r.marche + r.reculY * 0.3f - 0.08f * r.mort,
                1f + 0.03f * r.touche, (1f - 0.04f * r.touche) * (1f - 0.15f * r.mort));
            float torse = Mathf.Sin(pasL - 0.5f) * ColRoulis * D * r.marche - r.penche * 4f * D * r.marche
                + r.avantX * ColArmeArriere * D * r.arme * f - r.avantX * ColFrappeAvant * D * r.frappe * f
                - r.avantX * 10f * D * r.mort;
            r.Os(1, torse, r.reculX * 0.6f + r.avantX * 0.03f * r.frappe * f, r.reculY * 0.4f, 1f, 1f + ColResp * resp);
            r.Os(2, -torse * 0.4f + Onde(r.t, 0.25f) * 1f * D, 0f, 0f, 1f, 1f);
            // Épaules : montent avec le souffle, roulent en marchant ; celle de la charge se lève en armant.
            float roule = Mathf.Sin(pasL) * ColEpauleMarche * D * r.marche;
            r.Os(3, -resp * ColEpaule * D + roule - 10f * D * r.arme * f + 12f * D * r.frappe * f, 0f, 0f, 1f, 1f);
            r.Os(4, resp * ColEpaule * D + roule, 0f, 0f, 1f, 1f);
            // Cloche ou bras : pend et se balance, se lève en armant, s'abat à la frappe.
            r.Os(5, r.traine * 1.2f + Onde(r.t, ColChargeHz) * ColCharge * D
                - ColChargeArme * D * r.arme * f + ColChargeFrappe * D * r.frappe * f, 0f, 0f, 1f, 1f);
        }

        static void PoseSpectre(Rig r)
        {
            float f = r.force;
            float retrecit = 1f - 0.2f * r.mort;
            // Il flotte : tout le corps monte et descend, penche dans le sens du déplacement.
            r.Os(0, -r.penche * SpecPenche * D * r.marche + Onde(r.t, 0.37f) * 1.5f * D
                + r.avantX * 4f * D * r.arme * f - r.avantX * 6f * D * r.frappe * f,
                r.reculX * 1.2f + r.avantX * 0.02f * r.frappe * f,
                Onde(r.t, SpecFlotteHz) * SpecFlotte + r.reculY - 0.04f * r.mort,
                retrecit * (1f + 0.04f * r.touche), retrecit * (1f - 0.05f * r.touche));
            r.Os(1, Onde(r.t, SpecFlotteHz, 1f) * 2f * D, 0f, 0f, 1f, 1f);
            // Bas du manteau : deux os en chaîne qui ondulent et traînent derrière lui.
            r.Os(2, r.traine * 0.9f + Onde(r.t, SpecBasHz) * SpecBas1 * D, 0f, 0f, 1f - 0.2f * r.mort, 1f);
            r.Os(3, r.traine * 0.7f + Onde(r.t, SpecBasHz, 1.2f) * SpecBas2 * D, 0f, 0f,
                1f + 0.05f * Onde(r.t, 1.7f) - 0.2f * r.mort, 1f);
            // Lanterne : se balance, se lève pour menacer (ou incanter), s'abat à la frappe.
            r.Os(4, r.traine * 0.5f + Onde(r.t, 0.6f) * SpecLanterne * D
                - SpecLanterneArme * D * Mathf.Max(r.arme * f, r.incant) + SpecLanterneFrappe * D * r.frappe * f, 0f, 0f, 1f, 1f);
            r.Os(5, Onde(r.t, 0.5f, 2f) * 1.5f * D + 10f * D * r.arme * f - 14f * D * r.frappe * f, 0f, 0f, 1f, 1f);
        }
    }
}

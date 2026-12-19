using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    /// Catégorie d'un aspect : elle décide des emplacements d'équipement qui peuvent le porter.
    public enum AspectCat { Offensif, Defensif, Utilitaire, Ressource, Mobilite }

    /// Unité de la valeur d'un aspect : pourcentage (écrit en part, 0,2 = 20 %), secondes, cases, PM.
    public enum AspectUnit { Pct, Sec, Cases, Pm }

    /// Pouvoir d'un objet légendaire (bêta 0.13, specs/legendaires-0.13.md § 3). Un seul par objet, un seul
    /// objet légendaire actif par héros. NE JAMAIS RENOMMER UN « id » : les sauvegardes et le recueil les retiennent.
    public class AspectDef
    {
        public string id, name, suffix;
        public AspectCat cat;
        public string cls = "";                 // classe qui peut s'en servir ("" = toutes)
        public string skill = "";               // compétence modifiée ("" = aucune en particulier)
        public float min, max;
        public AspectUnit unit;
        public string text = "";                // texte affiché, « {v} » = la valeur
        public string tip = "";                 // « le bon moment » (fiche du recueil)
        public string icon = "";                // « aspect_offensif »… (Assets/Resources/Icons), facultative
        public int order;                       // rang dans le catalogue
        // Chapitre 1 : aspect de boss. Il ne tombe que sur son légendaire nommé (Obole du Passeur, Fléau des Vingt
        // Hivers), jamais dans un tirage ordinaire ; une fois démonté, il s'imprime comme les autres.
        public bool bossOnly;
    }

    /// Bêta 0.13 « Les légendaires » : raretés, catalogue des 32 aspects, générateur de légendaires, qualité,
    /// impression chez Aubin. Tous les chiffres sont ici ; ils sont repris dans specs/legendaires-0.13.md § 7.
    public static partial class Database
    {
        // --- Raretés
        public const int RarLegend = RarUnique;             // l'orange n'est plus « unique » mais « légendaire »
        public static readonly int[] RarityPropMin = { 0, 1, 3, 4 }, RarityPropMax = { 0, 2, 4, 4 };
        public static readonly float[] RarityPropMult = { 0f, 1.2f, 1f, 1.1f };     // force d'une propriété (et de son plafond)
        public static readonly float[] RarityPriceMult = { 1f, 1f, 1f, 1.5f };
        // Élites nommées (PackDef.eliteName non vide) : la table des boss.
        public static readonly float[] RarityNamedElite = { 0f, 0.30f, 0.55f, 0.15f };
        public static readonly bool BossFirstLegend = true; // 1re victoire sur un boss : son 1er objet est légendaire
        public const int LegendPity = 15;                   // objets d'élite ou de boss sans légendaire avant d'en garantir un
        public const float NamedLegendChance = 0.2f;        // part des légendaires tirés qui sont des légendaires nommés
        // Bêta 0.14 : chaque boss a un légendaire nommé qu'on ne trouve que sur lui (MonsterDef.signature, posé
        // par Signature plus bas). Chance à chaque victoire, en plus de ses 3 objets : 12 %. À la 1re victoire,
        // le légendaire garanti est ce légendaire-là 1 fois sur 4, si le héros visé peut le porter.
        public const float BossSignatureChance = 0.12f;
        public const float SignatureInGuarantee = 0.25f;
        public const float ClassAspectWeight = 2f, GenericAspectWeight = 1f;
        public const float GuaranteeClassAspect = 0.75f;    // légendaire garanti : 3 fois sur 4 un aspect de la classe du héros visé
        // Qualité d'un aspect tombé : 100 x (0,6 x hasard + 0,4 x (niveau d'objet - 1) / 9), +10 sur un boss.
        public const float AspectQRand = 0.6f, AspectQLevel = 0.4f, AspectQLevels = 9f, AspectQBoss = 10f;
        public const int VeilleurQ = 50;                    // Arme de Veilleur : arme fatiguée (80 % de sa force)
        public const float ImprintShare = 0.85f;            // une copie est imprimée à 85 % de la qualité du recueil
        public const int ImprintGoldBase = 60, ImprintGoldPerLv = 20, ImprintShards = 10;
        public const float FreezeVuln = 0.2f, ShakenVuln = 0.1f;    // dégâts subis en plus : gelé, ébranlé
        // Ordre de priorité des emplacements : le premier légendaire trouvé dans cet ordre donne son aspect.
        public static readonly int[] LegendOrder = { EqArme, EqAmulette, EqAnneau, EqAnneau2, EqTorse, EqTete, EqMains, EqPieds };

        // --- Affichage
        public static readonly Color[] RarityFrame =
        {
            new Color(0.95f, 0.95f, 0.95f), new Color(0.4f, 0.62f, 1f), new Color(1f, 0.9f, 0.3f), new Color(1f, 0.55f, 0.15f)
        };
        public static readonly int[] RarityFrameWidth = { 0, 2, 2, 3 };
        public const float LegendBreath = 2.4f;             // la lueur d'une case légendaire respire à ce rythme (secondes)
        public const float LegendBeamHeight = 6f, LegendBeamWidth = 0.7f, LegendNameRange = 4.5f;
        public const float LegendBeamMin = 0.55f, LegendBeamMax = 0.8f;
        public const float LegendSwapConfirm = 2f;          // « Échanger le légendaire » : 2 s pour confirmer
        public const string SfxLootLegend = "butin_legendaire", SfxAspectNew = "aspect_recueil", SfxImprint = "aspect_imprime";
        public const string SfxFreeze = "gel", SfxStun = "etourdi";
        public static readonly string[] AspectCatNames = { "Offensif", "Défensif", "Utilitaire", "Ressource", "Mobilité" };
        public static readonly string[] AspectCatIcons = { "aspect_offensif", "aspect_defensif", "aspect_utilitaire", "aspect_ressource", "aspect_mobilite" };
        // Couleur de l'icône par catégorie : rouge, acier, violet, bleu, vert.
        public static readonly Color[] AspectCatColors =
        {
            new Color(0.9f, 0.32f, 0.28f), new Color(0.66f, 0.72f, 0.8f), new Color(0.68f, 0.45f, 0.92f),
            new Color(0.36f, 0.58f, 1f), new Color(0.42f, 0.82f, 0.45f)
        };
        // Types d'objet permis par catégorie. Bêta 0.14, répartition proche de Diablo 4 : l'Amulette prend tout
        // (comme l'ancien Bijou), l'Anneau seulement l'offensif et la ressource, les Pieds seulement la mobilité.
        static readonly int[][] AspectSlots =
        {
            new[] { EqArme, EqMains, EqAmulette, EqAnneau },
            new[] { EqTorse, EqTete, EqAmulette },
            new[] { EqTete, EqTorse, EqMains, EqAmulette },
            new[] { EqMains, EqAmulette, EqAnneau },
            new[] { EqPieds, EqAmulette }
        };
        public static readonly string[] AspectSlotText =
        {
            "Arme, Mains, Amulette ou Anneau", "Torse, Tête ou Amulette", "Tête, Torse, Mains ou Amulette", "Mains, Amulette ou Anneau", "Pieds ou Amulette"
        };

        // --- Réglages des aspects (specs/legendaires-0.13.md § 3.3). La valeur {v} de chacun est dans le catalogue.
        public const float GrappinStun = 0.5f, GrappinGap = 1f;         // étourdit 0,5 s, amène à 1 case devant le Templier
        public const float VoixFerTime = 10f;
        public const float CiergesRadius = 2f, CiergesTime = 4f;
        public const int EcuHits = 3;
        public const float EcuRange = 4f, EcuSlow = 1.5f;
        public const float PlaieTime = 3f;
        public const int OmbreJumps = 2;
        public const float OmbreRange = 4f, OmbreGap = 0.12f;
        public const float EventailSpread = 15f, EventailRange = 4f;
        public const float BrumeAt = 0.3f, BrumeTime = 1.5f, BrumeDist = 3f, BrumeCd = 40f;
        public const float FenduSpread = 20f, FenduRange = 4f, FenduAhead = 0.7f;
        public const int ColletBursts = 3;
        public const float ColletEvery = 0.8f, ColletStun = 0.6f;
        public const float ContagionRange = 4f;
        public const int ContagionJumps = 3;
        public const int RepliShots = 3;
        public const float RepliTime = 3f, RepliSpread = 10f;
        public const float CoupeTime = 6f;
        public const int PrismeHits = 2;
        public const float PrismeRange = 4f;
        public const float GraceCap = 4f;                   // PM rendus au Prêtre par seconde, au plus
        public const float SillageRadius = 0.8f, SillageTime = 3f, SillageCd = 6f;
        public const float CometeRadius = 0.6f, CometeTime = 2f, CometeEvery = 0.15f;
        public const int TempeteHits = 4;
        public const float TempeteEvery = 0.75f, TempeteSlowK = 0.5f, TempeteSlowTime = 1f;
        public const float MiroirRadius = 2f, MiroirDist = 3f;
        public const int EncrierEvery = 4;
        public const float EncrierRadius = 1f, EncrierShare = 0.5f;
        public const float MecheRadius = 1.5f;
        public const float EcorceAt = 0.12f, EcorceTime = 3f, EcorceCd = 10f;
        public const float VentTime = 2f, VentBasic = 0.5f;
        public const float BraisesRadius = 0.6f, BraisesTime = 2f, BraisesStep = 0.8f;
        public const int BraisesMax = 6;
        public const int RicochetCount = 2;
        public const float RicochetMin = 0.8f, RicochetMax = 3.5f, RicochetAir = 0.22f;
        public const float ChainSpeed = 14f;                // vitesse d'un tir qui rebondit (écu, Prisme), en cases par seconde
        // Chapitre 1 (specs/chapitre1-equilibrage.md § 11) : aspects de boss.
        public const float PassageRange = 6f, PassageCd = 90f, PassageGuard = 1f;  // Dernier passage : 6 cases, une fois / 90 s pour le groupe, intouchable 1 s
        public const float LanterneEvery = 6f, LanterneRadius = 2f, LanterneShake = 2f;    // Lanterne sourde : toutes les 6 s, onde de 2 cases, ébranlés 2 s
        public const string SfxPassage = "relever", SfxLanterne = "lanterne_sourde";
        public const string ImprintToken = "jeton_aubin";   // Jeton d'Aubin : une impression offerte (or et fragments), repris à la première impression

        // --- Catalogue
        public static readonly List<AspectDef> Aspects = new List<AspectDef>();
        static readonly Dictionary<string, AspectDef> aspectById = new Dictionary<string, AspectDef>();
        static readonly List<AspectDef> tmpAspects = new List<AspectDef>();
        static readonly List<int> tmpSlots = new List<int>();

        public static AspectDef Aspect(string id)
        {
            AspectDef a;
            if (string.IsNullOrEmpty(id)) return null;
            return aspectById.TryGetValue(id, out a) ? a : null;
        }

        static void A(string id, string name, string suffix, AspectCat cat, string cls, string skill, float min, float max, AspectUnit unit, string text, string tip, bool bossOnly = false)
        {
            var a = new AspectDef
            {
                id = id, name = name, suffix = suffix, cat = cat, cls = cls, skill = skill, min = min, max = max, unit = unit,
                text = text, tip = tip, icon = AspectCatIcons[(int)cat], order = Aspects.Count, bossOnly = bossOnly
            };
            Aspects.Add(a);
            aspectById[id] = a;
        }

        /// Le catalogue : 24 aspects de classe (4 par classe) et 8 communs. Les pourcentages sont écrits en parts.
        static void BuildAspects()
        {
            // --- Barbare
            A("asp_vertige", "Aspect du Vertige", "du Vertige", AspectCat.Offensif, "barbare", "tourbillon", 0.8f, 1.4f, AspectUnit.Sec,
                "Le dernier coup du Tourbillon étourdit les ennemis touchés {v}.", "Meutes en terrain ouvert : toute la meute étourdie en même temps.");
            A("asp_ronde_gelee", "Aspect de la Ronde gelée", "de la Ronde gelée", AspectCat.Offensif, "barbare", "tourbillon", 1.0f, 1.6f, AspectUnit.Sec,
                "Un ennemi touché 2 fois par le même Tourbillon gèle {v}.", "Meutes serrées et élites : gel plus long, et +20 % de dégâts sur un ennemi gelé.");
            A("asp_ricochets", "Aspect des Ricochets", "des Ricochets", AspectCat.Mobilite, "barbare", "bond", 0.5f, 0.8f, AspectUnit.Pct,
                "Après le Bond, le Barbare rebondit seul 2 fois vers l'ennemi le plus proche ; chaque rebond fait {v} des dégâts du Bond.", "Nettoyer vite une zone éparpillée.");
            A("asp_voix_fer", "Aspect de la Voix de fer", "de la Voix de fer", AspectCat.Defensif, "barbare", "cri_guerre", 0.08f, 0.14f, AspectUnit.Pct,
                "Le Cri de guerre protège aussi le groupe : un bouclier de {v} des PV max, 10 s.", "Duo sans Templier, juste avant une attaque de boss annoncée.");
            // --- Templier
            A("asp_grappin", "Aspect du Grappin de veille", "du Grappin", AspectCat.Utilitaire, "templier", "coup_justice", 2.5f, 3.5f, AspectUnit.Cases,
                "Le Coup de justice attire d'abord vers le Templier les ennemis à {v} de la cible, puis les étourdit 0,5 s.", "Regrouper une meute pour le Tourbillon ou la Pluie de givre d'un allié.");
            A("asp_ronces", "Aspect des Ronces de fer", "des Ronces", AspectCat.Defensif, "templier", "provocation", 0.3f, 0.5f, AspectUnit.Pct,
                "Pendant la Provocation, chaque coup reçu renvoie {v} de l'attaque de l'ennemi.", "Encaisser une meute entière.");
            A("asp_cierges", "Aspect du Cercle de cierges", "des Cierges", AspectCat.Defensif, "templier", "priere_lumiere", 0.025f, 0.04f, AspectUnit.Pct,
                "La Prière de lumière laisse sous l'allié soigné un cercle de 2 cases, 4 s, qui soigne de {v} des PV max par seconde.", "Groupe au contact d'un boss.");
            A("asp_ecu_vagabond", "Aspect de l'Écu vagabond", "de l'Écu vagabond", AspectCat.Offensif, "templier", "coup_ecu", 0.5f, 0.8f, AspectUnit.Pct,
                "Le 3e coup du combo lance l'écu : il rebondit sur 3 ennemis à 4 cases, à {v} des dégâts du coup, et les ralentit 1,5 s.", "Templier seul ou en duo, qui doit faire des dégâts.");
            // --- Voleur
            A("asp_plaie", "Aspect de la Plaie lente", "de la Plaie lente", AspectCat.Offensif, "voleur", "double_frappe", 0.6f, 1.0f, AspectUnit.Pct,
                "Double frappe fait saigner : {v} de l'attaque en 3 s. Si la cible meurt en saignant, Double frappe est aussitôt prête.", "Enchaîner les cibles moyennes.");
            A("asp_ombre_chainee", "Aspect de l'Ombre chaînée", "de l'Ombre chaînée", AspectCat.Mobilite, "voleur", "pas_ombre", 0.6f, 0.9f, AspectUnit.Pct,
                "Si le Pas de l'ombre touche, il rebondit sur 2 autres ennemis à 4 cases : un coup chacun à {v}.", "Meutes éparpillées.");
            A("asp_eventail", "Aspect de l'Éventail", "de l'Éventail", AspectCat.Offensif, "voleur", "lames_jumelles", 0.25f, 0.4f, AspectUnit.Pct,
                "Le 3e coup des Lames jumelles lance 3 dagues en éventail qui traversent sur 4 cases, à {v} des dégâts.", "Meutes serrées et boss : une ou deux dagues touchent.");
            A("asp_derniere_brume", "Aspect de la Dernière brume", "de la Dernière brume", AspectCat.Defensif, "voleur", "", 0.1f, 0.2f, AspectUnit.Pct,
                "Quand un coup ferait passer le Voleur sous 30 % de ses PV, il devient brume 1,5 s, s'écarte de 3 cases et regagne {v} de ses PV. Une fois toutes les 40 s.", "Voleur contrôlé qui se fait encercler.");
            // --- Chasseur de l'ombre
            A("asp_carreau_fendu", "Aspect du Carreau fendu", "du Carreau fendu", AspectCat.Offensif, "chasseur", "tir_perforant", 0.4f, 0.65f, AspectUnit.Pct,
                "À l'impact, le Tir perforant éclate en 3 éclats en éventail qui volent 4 cases, à {v} des dégâts.", "Meutes en file.");
            A("asp_collet", "Aspect du Collet de brume", "du Collet", AspectCat.Utilitaire, "chasseur", "piege", 0.45f, 0.65f, AspectUnit.Pct,
                "Le Piège explose 3 fois (toutes les 0,8 s) au lieu d'une ; chaque explosion fait {v} des dégâts et étourdit 0,6 s.", "Tenir une meute sur place pendant que le groupe frappe.");
            A("asp_contagion", "Aspect de la Contagion", "de la Contagion", AspectCat.Utilitaire, "chasseur", "faiblesse", 5f, 8f, AspectUnit.Sec,
                "Quand une cible exposée meurt, la Faiblesse saute sur l'ennemi le plus proche (4 cases) pour {v}. 3 sauts au plus.", "Nettoyer une meute entière avec une seule Faiblesse.");
            A("asp_repli", "Aspect du Repli de chasse", "du Repli", AspectCat.Mobilite, "chasseur", "esquive", 0.5f, 0.7f, AspectUnit.Pct,
                "Après une Esquive, les 3 carreaux suivants partent par trois (éventail de 20°), à {v} des dégâts chacun.", "Jouer à distance : rouler, tirer.");
            // --- Prêtre
            A("asp_coupe_pleine", "Aspect de la Coupe pleine", "de la Coupe pleine", AspectCat.Defensif, "pretre", "soin", 0.15f, 0.25f, AspectUnit.Pct,
                "Le soin du Soin qui dépasse les PV max devient un bouclier (au plus {v} des PV max de l'allié), 6 s.", "Avant une attaque annoncée de boss, groupe déjà soigné.");
            A("asp_prisme", "Aspect du Prisme", "du Prisme", AspectCat.Offensif, "pretre", "lumiere_sacree", 0.6f, 0.85f, AspectUnit.Pct,
                "La Lumière sacrée rebondit sur 2 autres ennemis à 4 cases, à {v} des dégâts.", "Prêtre en duo qui doit aider à tuer les meutes.");
            A("asp_grace", "Aspect de la Grâce partagée", "de la Grâce", AspectCat.Ressource, "pretre", "benediction", 1f, 2f, AspectUnit.Pm,
                "Pendant la Bénédiction, chaque critique d'un héros du groupe rend {v} au Prêtre (4 PM par seconde au plus).", "Longs combats de boss : le Prêtre ne tombe plus à court de PM.");
            A("asp_sillage", "Aspect du Sillage de cierge", "du Sillage", AspectCat.Mobilite, "pretre", "esquive", 0.04f, 0.07f, AspectUnit.Pct,
                "L'Esquive laisse une traînée de lumière, 3 s : les alliés dedans sont soignés de {v} de leurs PV max par seconde. Une traînée toutes les 6 s au plus.", "Groupe au contact, Prêtre qui roule entre eux.");
            // --- Archimage
            A("asp_comete", "Aspect de la Comète", "de la Comète", AspectCat.Offensif, "archimage", "boule_feu", 0.25f, 0.4f, AspectUnit.Pct,
                "La Boule de feu laisse sur son trajet une traînée de feu de 2 s : {v} de l'attaque par seconde.", "Couloirs, meutes qui foncent sur l'Archimage.");
            A("asp_tempete", "Aspect de la Tempête blanche", "de la Tempête blanche", AspectCat.Utilitaire, "archimage", "pluie_givre", 0.25f, 0.4f, AspectUnit.Pct,
                "La Pluie de givre reste 3 s : elle frappe toutes les 0,75 s à {v} et les ennemis dedans perdent la moitié de leur vitesse.", "Tenir une meute loin.");
            A("asp_miroir", "Aspect du Miroir de givre", "du Miroir de givre", AspectCat.Defensif, "archimage", "bouclier_mana", 1.0f, 1.6f, AspectUnit.Sec,
                "Quand le Bouclier de mana casse, les ennemis à 2 cases gèlent {v} et l'Archimage recule de 3 cases.", "Archimage contrôlé qui se fait rattraper.");
            A("asp_encrier", "Aspect de l'Encrier sans fond", "de l'Encrier", AspectCat.Ressource, "archimage", "etincelle", 4f, 7f, AspectUnit.Pm,
                "Une Étincelle sur 4 rend {v} et éclate sur 1 case (50 % des dégâts aux voisins).", "Longs combats, Pluie de givre en boucle.");
            // --- Communs à toutes les classes
            A("asp_coup_grace", "Aspect du Coup de grâce", "du Coup de grâce", AspectCat.Offensif, "", "", 0.15f, 0.25f, AspectUnit.Pct,
                "+{v} de dégâts contre un ennemi étourdi, gelé, ralenti ou ébranlé.", "Groupe avec beaucoup de contrôle.");
            A("asp_meche", "Aspect de la Mèche", "de la Mèche", AspectCat.Offensif, "", "", 0.6f, 1.0f, AspectUnit.Pct,
                "Un ennemi tué par le porteur explose : {v} de l'attaque aux ennemis à 1,5 case.", "Meutes de petits monstres.");
            A("asp_ecorce", "Aspect de l'Écorce", "de l'Écorce", AspectCat.Defensif, "", "", 0.25f, 0.4f, AspectUnit.Pct,
                "Un coup qui retire au moins 12 % des PV max durcit la peau : -{v} de dégâts subis pendant 3 s. Une fois toutes les 10 s.", "Boss qui frappe fort.");
            A("asp_gourde", "Aspect de la Gourde partagée", "de la Gourde", AspectCat.Defensif, "", "", 0.4f, 0.7f, AspectUnit.Pct,
                "Quand un héros du groupe boit une potion de soin, les autres reçoivent {v} du même soin.", "Boss longs où les potions sont obligées.");
            A("asp_brume_collante", "Aspect de la Brume collante", "de la Brume collante", AspectCat.Utilitaire, "", "", 0.25f, 0.45f, AspectUnit.Pct,
                "Les étourdissements, gels et ralentissements du porteur durent {v} de plus.", "Héros qui contrôle.");
            A("asp_econome", "Aspect de l'Économe", "de l'Économe", AspectCat.Ressource, "", "", 0.15f, 0.3f, AspectUnit.Pct,
                "Chaque compétence lancée rend {v} de son coût en PM.", "Archimage et Prêtre.");
            A("asp_vent_lande", "Aspect du Vent de lande", "du Vent de lande", AspectCat.Mobilite, "", "", 0.25f, 0.4f, AspectUnit.Pct,
                "Après une mobilité, +{v} de vitesse de déplacement pendant 2 s, et le coup de base suivant fait +50 % de dégâts.", "Héros de mêlée qui entre et sort.");
            A("asp_braises", "Aspect des Braises de sentier", "des Braises", AspectCat.Mobilite, "", "", 0.3f, 0.5f, AspectUnit.Pct,
                "Une mobilité laisse une traînée de braises de 2 s : {v} de l'attaque par seconde aux ennemis dessus.", "Barbare et ses 3 Bonds, Voleur.");
            // --- Chapitre 1 : aspects de boss (seulement sur l'Obole du Passeur et le Fléau des Vingt Hivers)
            A("asp_dernier_passage", "Aspect du Dernier passage", "du Dernier passage", AspectCat.Defensif, "", "", 0.25f, 0.40f, AspectUnit.Pct,
                "Quand un héros du groupe tombe à moins de 6 cases du porteur (le porteur compris), il se relève aussitôt avec {v} de ses PV. Une fois toutes les 90 s pour tout le groupe.",
                "Boss longs, groupe dont le soigneur tombe souvent.", true);
            A("asp_lanterne_sourde", "Aspect de la Lanterne sourde", "de la Lanterne sourde", AspectCat.Offensif, "", "", 0.8f, 1.2f, AspectUnit.Pct,
                "Toutes les 6 s, le coup de base suivant libère une onde de lumière là où il touche : {v} de l'attaque aux ennemis à 2 cases, ébranlés 2 s.",
                "Meutes serrées et boss : l'ébranlement fait frapper tout le groupe plus fort.", true);

            // --- Les anciens uniques deviennent des légendaires nommés : aspect fixe, même id, mêmes chiffres.
            Named("arme_veilleur", "asp_meche", VeilleurQ);
            Named("cotte_veilleur", "asp_ecorce", 100);
            Named("heaume_veille", "asp_brume_collante", 100);
            Named("poigne_bram", "asp_econome", 100);
            Named("semelles_brume", "asp_vent_lande", 100);
            Named("amulette_brume", "asp_gourde", 100);
            Named("croc_avaleuse", "asp_coup_grace", 100);
            // Bêta 0.14 : deux légendaires nommés de plus, et le légendaire propre à chaque boss.
            Named("chainon_sonneur", "asp_coup_grace", 100);
            Named("lueur_avalee", "asp_braises", 100);
            Signature("cerf", "amulette_brume");
            Signature("sonneur", "chainon_sonneur");
            Signature("avaleuse", "lueur_avalee");
            // Chapitre 1 : les deux boss du chapitre et leur légendaire propre.
            Named("obole_passeur", "asp_dernier_passage", 100);
            Named("fleau_ancel", "asp_lanterne_sourde", 100);
            Signature("passeur", "obole_passeur");
            Signature("ancel", "fleau_ancel");
        }

        /// Chance du légendaire propre d'un boss à chaque victoire : la sienne (Passeur 15 %, Veilleur 18 %), sinon
        /// la chance commune. Lue par le butin et par l'encyclopédie.
        public static float SigChance(MonsterDef m)
        {
            if (m == null) return 0f;
            return m.signatureChance > 0f ? m.signatureChance : BossSignatureChance;
        }

        /// Le légendaire nommé « itemId » ne se trouve que sur le boss « mobId » (chance : BossSignatureChance).
        static void Signature(string mobId, string itemId)
        {
            MonsterDef m;
            var d = Item(itemId);
            if (d == null || !Monsters.TryGetValue(mobId, out m)) return;
            m.signature = itemId;
            d.bossId = mobId;
            d.fixedDrop = true;             // jamais dans les tirages ordinaires (voir BuildLootData)
        }

        /// Légendaire propre au boss « m » (null s'il n'en a pas).
        public static ItemDef SignatureOf(MonsterDef m)
        {
            return m != null && m.signature.Length > 0 ? Item(m.signature) : null;
        }

        static void Named(string itemId, string aspId, int q)
        {
            var d = Item(itemId);
            var a = Aspect(aspId);
            if (d == null || a == null) return;
            d.rarity = RarLegend;
            SetAspect(d, a, q);
        }

        // ------------------------------------------------------------------ valeur et textes

        /// Valeur d'un aspect à la qualité « q » (0 à 100), arrondie : secondes et cases au dixième, parts au
        /// centième (pourcentage entier), PM à l'unité.
        public static float AspectValue(AspectDef a, int q)
        {
            if (a == null) return 0f;
            float v = a.min + (a.max - a.min) * Mathf.Clamp(q, 0, 100) / 100f;
            switch (a.unit)
            {
                // Petits pourcentages (soins par seconde, 2,5 à 7 %) : au dixième de point.
                case AspectUnit.Pct: return a.max < 0.1f ? Mathf.Round(v * 1000f) / 1000f : Mathf.Round(v * 100f) / 100f;
                case AspectUnit.Pm: return Mathf.Round(v);
                default: return Mathf.Round(v * 10f) / 10f;
            }
        }

        /// « 1,2 » : un chiffre après la virgule, à la française (rien après la virgule si le nombre est rond).
        static string Tenth(float v)
        {
            int whole = Mathf.RoundToInt(v * 10f);
            return whole % 10 == 0 ? (whole / 10).ToString() : (whole / 10) + "," + Mathf.Abs(whole % 10);
        }

        static string AspectNumber(AspectDef a, float v)
        {
            switch (a.unit)
            {
                case AspectUnit.Pct: return Tenth(v * 100f);
                case AspectUnit.Pm: return Mathf.RoundToInt(v).ToString();
                default: return Tenth(v);
            }
        }

        static string AspectUnitText(AspectDef a, float v)
        {
            switch (a.unit)
            {
                case AspectUnit.Pct: return " %";
                case AspectUnit.Pm: return " PM";
                case AspectUnit.Sec: return " s";
                default: return v > 1.95f ? " cases" : " case";
            }
        }

        /// Valeur en clair : « 1,2 s », « 65 % », « 3 cases », « 5 PM ».
        public static string AspectValueText(AspectDef a, float v)
        {
            return a == null ? "" : AspectNumber(a, v) + AspectUnitText(a, v);
        }

        /// Fourchette en clair : « [0,8 – 1,4] ».
        public static string AspectRangeText(AspectDef a)
        {
            return a == null ? "" : "[" + AspectNumber(a, a.min) + " – " + AspectNumber(a, a.max) + "]";
        }

        /// Texte d'un aspect à la qualité « q », valeur comprise.
        public static string AspectText(AspectDef a, int q)
        {
            return a == null ? "" : a.text.Replace("{v}", AspectValueText(a, AspectValue(a, q)));
        }

        /// Pose l'aspect « a » à la qualité « q » sur l'objet « d » et prépare ses textes.
        static void SetAspect(ItemDef d, AspectDef a, int q)
        {
            q = Mathf.Clamp(q, 0, 100);
            d.aspectId = a.id;
            d.aspectQ = q;
            d.aspectVal = AspectValue(a, q);
            d.aspectName = a.name;
            d.aspectText = AspectText(a, q);
            d.aspectRange = AspectRangeText(a);
        }

        /// Vrai si l'aspect peut aller sur ce type d'objet (Database.Eq…, de 0 à EquipTypes - 1).
        public static bool AspectFits(AspectDef a, int slot)
        {
            if (a == null || slot < 0) return false;
            var slots = AspectSlots[(int)a.cat];
            for (int i = 0; i < slots.Length; i++) if (slots[i] == slot) return true;
            return false;
        }

        /// Vrai si la classe « c » peut se servir de l'aspect (les aspects communs servent à tous).
        public static bool AspectServes(AspectDef a, ClassDef c)
        {
            return a != null && (a.cls.Length == 0 || (c != null && c.id == a.cls));
        }

        /// Vrai si « d » est un objet légendaire (orange, avec un aspect).
        public static bool IsLegend(ItemDef d)
        {
            return d != null && d.rarity >= RarLegend && d.aspectId.Length > 0;
        }

        /// Vrai pour un légendaire nommé (objet fixe), ou son exemplaire amélioré chez Bram : son aspect est son
        /// identité, il ne se remplace pas.
        public static bool IsNamedLegend(ItemDef d)
        {
            if (!IsLegend(d)) return false;
            if (!d.generated) return true;
            var b = Item(d.baseId);
            return b != null && b.aspectId.Length > 0;
        }

        static bool PartyHas(List<Actor> party, string clsId)
        {
            if (party == null) return true;
            for (int p = 0; p < party.Count; p++)
                if (party[p] != null && party[p].cls != null && party[p].cls.id == clsId) return true;
            return false;
        }

        // ------------------------------------------------------------------ générateur de légendaires

        /// Qualité (0 à 100) d'un aspect tombé au niveau d'objet « ilvl » : meilleure plus on avance, +10 sur un boss.
        public static int RollAspectQuality(int ilvl, bool bossDrop)
        {
            float t = Mathf.Clamp01((ilvl - 1) / AspectQLevels);
            float q = 100f * (AspectQRand * Random.value + AspectQLevel * t) + (bossDrop ? AspectQBoss : 0f);
            return Mathf.Clamp(Mathf.RoundToInt(q), 0, 100);
        }

        /// Bases (dans tmpBases) qui peuvent porter l'aspect « a » à l'emplacement « slot » : une arme de classe
        /// doit être celle de la classe de l'aspect (ou du héros visé, ou d'une classe du groupe).
        static int LegendBases(AspectDef a, int slot, int ilvl, List<Actor> party, Actor hero)
        {
            tmpBases.Clear();
            string owner = a.cls.Length > 0 ? a.cls : (hero != null && hero.cls != null ? hero.cls.id : "");
            for (int i = 0; i < genBases.Count; i++)
            {
                var gb = genBases[i];
                if (gb.baseLv > ilvl || EquipSlot(gb.kind) != slot) continue;
                if (gb.forCls.Length > 0)
                {
                    if (owner.Length > 0 ? gb.forCls != owner : !ClassOk(gb, party)) continue;
                }
                tmpBases.Add(gb);
            }
            return tmpBases.Count;
        }

        /// Aspects qui peuvent tomber (rangés dans tmpAspects) et somme de leurs poids : ceux d'une classe du
        /// groupe pèsent 2, les communs 1 ; un aspect d'une classe absente ne tombe pas (le butin sert toujours
        /// à quelqu'un). « wantCls » : null = libre, "" = commun, sinon la classe. Sert au tirage (PickAspect)
        /// et aux chances affichées dans l'encyclopédie (Encyclopedie.cs) : les deux lisent donc la même liste.
        static float AspectPool(List<Actor> party, int slot, string wantCls, int ilvl, Actor hero)
        {
            tmpAspects.Clear();
            float total = 0f;
            for (int i = 0; i < Aspects.Count; i++)
            {
                var a = Aspects[i];
                if (a.bossOnly) continue;       // aspect de boss : seulement sur son légendaire nommé
                if (wantCls != null ? a.cls != wantCls : (a.cls.Length > 0 && !PartyHas(party, a.cls))) continue;
                bool room = false;
                var slots = AspectSlots[(int)a.cat];
                for (int k = 0; k < slots.Length && !room; k++)
                    if ((slot < 0 || slots[k] == slot) && LegendBases(a, slots[k], ilvl, party, hero) > 0) room = true;
                if (!room) continue;
                tmpAspects.Add(a);
                total += a.cls.Length > 0 ? ClassAspectWeight : GenericAspectWeight;
            }
            return total;
        }

        /// Tire un aspect parmi ceux d'AspectPool, selon leur poids.
        static AspectDef PickAspect(List<Actor> party, int slot, string wantCls, int ilvl, Actor hero)
        {
            float total = AspectPool(party, slot, wantCls, ilvl, hero);
            if (tmpAspects.Count == 0) return null;
            float r = Random.value * total;
            for (int i = 0; i < tmpAspects.Count; i++)
            {
                r -= tmpAspects[i].cls.Length > 0 ? ClassAspectWeight : GenericAspectWeight;
                if (r <= 0f) return tmpAspects[i];
            }
            return tmpAspects[tmpAspects.Count - 1];
        }

        /// Nom d'un légendaire généré : nom court de la base + suffixe de l'aspect (« Hache du Vertige »).
        public static string LegendName(ItemDef b, AspectDef a)
        {
            return (b.noun.Length > 0 ? b.noun : b.name) + " " + a.suffix;
        }

        /// Tire un légendaire de niveau « ilvl » : l'aspect d'abord, puis un emplacement permis, puis une base
        /// portable, puis 4 propriétés x 1,1. « slot » impose l'emplacement (-1 = libre). « bossDrop » : +10 de
        /// qualité. « hero » : légendaire garanti pour ce héros (3 fois sur 4 un aspect de sa classe, base qu'il
        /// peut porter). « guaranteed » faux : une fois sur cinq, un légendaire nommé (objet fixe) à la place.
        /// Renvoie null si rien n'est possible (l'appelant tire alors un rare).
        public static ItemDef RollLegend(int ilvl, List<Actor> party, int slot, bool bossDrop, Actor hero, bool guaranteed)
        {
            ilvl = Mathf.Clamp(ilvl, 1, MaxItemLv);
            if (!guaranteed && Random.value < NamedLegendChance)
            {
                tmpBases.Clear();
                for (int i = 0; i < uniques.Count; i++)
                    if (slot < 0 || EquipSlot(uniques[i].kind) == slot) tmpBases.Add(uniques[i]);
                if (tmpBases.Count > 0) return tmpBases[Random.Range(0, tmpBases.Count)];
            }
            string wantCls = null;
            if (hero != null && hero.cls != null) wantCls = Random.value < GuaranteeClassAspect ? hero.cls.id : "";
            AspectDef a = PickAspect(party, slot, wantCls, ilvl, hero);
            // Rien pour ce héros dans cette famille : on essaie l'autre (commun ou classe), puis sans contrainte.
            if (a == null && wantCls != null) a = PickAspect(party, slot, wantCls.Length > 0 ? "" : hero.cls.id, ilvl, hero);
            if (a == null && wantCls != null) a = PickAspect(party, slot, null, ilvl, null);
            if (a == null) return null;

            // Emplacement : un de ceux de la catégorie pour lesquels une base existe.
            tmpSlots.Clear();
            var slots = AspectSlots[(int)a.cat];
            for (int k = 0; k < slots.Length; k++)
                if ((slot < 0 || slots[k] == slot) && LegendBases(a, slots[k], ilvl, party, hero) > 0) tmpSlots.Add(slots[k]);
            if (tmpSlots.Count == 0)
            {
                // Le héros visé ne peut porter aucune base : on retombe sur les bases du groupe.
                hero = null;
                for (int k = 0; k < slots.Length; k++)
                    if ((slot < 0 || slots[k] == slot) && LegendBases(a, slots[k], ilvl, party, null) > 0) tmpSlots.Add(slots[k]);
            }
            if (tmpSlots.Count == 0) return null;
            int at = tmpSlots[Random.Range(0, tmpSlots.Count)];
            if (LegendBases(a, at, ilvl, party, hero) == 0) return null;
            var b = tmpBases[Random.Range(0, tmpBases.Count)];

            // 4 propriétés (chacune une seule fois), à la force des légendaires.
            tmpPool.Clear();
            var pool = PropPools[at];
            for (int i = 0; i < pool.Length; i++) tmpPool.Add(pool[i]);
            int want = Mathf.Min(RarityPropMax[RarLegend], tmpPool.Count);
            var kinds = new int[want];
            var vals = new float[want];
            string skill = "";
            for (int n = 0; n < want; n++)
            {
                int pick = Random.Range(0, tmpPool.Count);
                int k = tmpPool[pick];
                tmpPool.RemoveAt(pick);
                kinds[n] = k;
                vals[n] = PropValue(k, ilvl, RarityPropMult[RarLegend]);
                if (k == StatSkill) skill = PickDamageSkill(party);
            }
            return MakeItem(NewUid(), b, ilvl, RarLegend, kinds, vals, skill, LegendName(b, a), 0, false, -1, 0, a.id, RollAspectQuality(ilvl, bossDrop));
        }

        // ------------------------------------------------------------------ impression chez Aubin

        public static int ImprintPrice(ItemDef d)
        {
            return d == null ? 0 : ImprintGoldBase + ImprintGoldPerLv * Mathf.Max(1, d.ilvl);
        }

        /// Qualité d'une copie imprimée depuis le recueil (85 % de la qualité enregistrée).
        public static int ImprintQuality(int codexQ)
        {
            return Mathf.Clamp(Mathf.RoundToInt(codexQ * ImprintShare), 0, 100);
        }

        /// Vrai si « d » peut recevoir un aspect chez Aubin : un rare identifié, ou un légendaire généré.
        public static bool CanImprint(ItemDef d)
        {
            return d != null && d.generated && !d.unid && d.rarity >= RarRare && EquipSlot(d.kind) >= 0 && !IsNamedLegend(d);
        }

        /// Refait l'objet « d » avec l'aspect « a » à la qualité « q » : il devient (ou reste) légendaire et prend
        /// le nom « base + suffixe ». Ses propriétés, son amélioration et son ré-enchantement ne bougent pas.
        public static ItemDef Imprinted(ItemDef d, AspectDef a, int q)
        {
            var b = d != null ? Item(d.baseId) : null;
            if (b == null || a == null) return d;
            return MakeItem(d.id, b, d.ilvl, RarLegend, d.propKinds, d.propVals, d.skillId, LegendName(b, a), d.plus, false, d.enchSlot, d.enchCount, a.id, q);
        }
    }

    /// Partie « légendaires » du chef d'orchestre : recueil des aspects, garde-chance, règle « un seul légendaire
    /// par héros », impression chez Aubin, effets des aspects qui passent par Game (dégâts, morts, potions),
    /// conversion des anciennes sauvegardes.
    public partial class Game
    {
        /// Recueil des aspects : pour chaque aspect démonté, la meilleure qualité (sauvegardé, commun à la partie).
        public readonly Dictionary<string, int> codex = new Dictionary<string, int>();
        /// Garde-chance (« la lueur patiente ») : objets d'élite ou de boss tombés depuis le dernier légendaire.
        public int legPity;
        float graceAt = -10f, graceGiven;           // Grâce partagée : PM rendus dans la seconde en cours
        float passageReadyAt;                       // Dernier passage : recharge commune au groupe (temps de jeu, non sauvegardé)

        /// Oublie le recueil et la garde-chance (nouvelle partie).
        void ResetLegends()
        {
            codex.Clear();
            legPity = 0;
            graceAt = -10f;
            graceGiven = 0f;
            passageReadyAt = 0f;
        }

        /// Qualité de l'aspect « id » au recueil, ou -1 s'il n'y est pas.
        public int CodexQ(string id)
        {
            int q;
            return id != null && codex.TryGetValue(id, out q) ? q : -1;
        }

        /// Ajoute un aspect au recueil (on garde la meilleure qualité) et l'annonce.
        public void CodexAdd(AspectDef a, int q)
        {
            if (a == null) return;
            q = Mathf.Clamp(q, 0, 100);
            int had = CodexQ(a.id);
            if (had < 0)
            {
                codex[a.id] = q;
                Sfx(Database.SfxAspectNew, "quete");
                hud.ToastGold("Nouvel aspect au recueil : " + a.name + " (" + codex.Count + " / " + Database.Aspects.Count + ")", Database.LootToast);
            }
            else if (q > had)
            {
                codex[a.id] = q;
                hud.Toast(a.name + " : meilleure qualité enregistrée");
            }
            else hud.Toast(a.name + " : déjà connu, en mieux");
        }

        /// Emplacement du légendaire actif de « h » (le premier dans l'ordre de priorité), ou -1.
        public static int LegendSlot(Actor h)
        {
            if (h == null) return -1;
            var order = Database.LegendOrder;
            for (int i = 0; i < order.Length; i++)
                if (Database.IsLegend(Database.Item(h.gear[order[i]]))) return order[i];
            return -1;
        }

        /// Emplacement d'un légendaire que « h » porte ailleurs qu'en « slot » (celui qu'un nouvel objet orange
        /// posé en « slot » remplacerait), ou -1.
        public static int OtherLegendSlot(Actor h, int slot)
        {
            if (h == null) return -1;
            var order = Database.LegendOrder;
            for (int i = 0; i < order.Length; i++)
                if (order[i] != slot && Database.IsLegend(Database.Item(h.gear[order[i]]))) return order[i];
            return -1;
        }

        /// Héros visé par un légendaire garanti : d'abord un héros qui n'en porte pas (le héros contrôlé en premier).
        Actor LegendTarget()
        {
            var L = Leader;
            if (L != null && LegendSlot(L) < 0) return L;
            for (int i = 0; i < party.Count; i++)
                if (party[i] != null && LegendSlot(party[i]) < 0) return party[i];
            return L;
        }

        /// Son à trois replis (le fichier voulu, puis deux remplaçants).
        void Sfx3(string id, string fallback, string fallback2)
        {
            if (Settings.sfx <= 0.001f || sfx == null) return;
            var clip = SfxClip(id);
            if (clip == null) clip = SfxClip(fallback);
            if (clip == null) clip = SfxClip(fallback2);
            if (clip != null) sfx.PlayOneShot(clip, Settings.sfx);
        }

        /// Un objet légendaire vient de se poser au sol (appelé par GroundLoot) : son de cloche, petite ligne à gauche.
        public void LegendLanded(ItemDef d)
        {
            Sfx3(Database.SfxLootLegend, Database.SfxLootRare, "quete");
            if (d != null) hud.ToastGold("Légendaire : " + d.name, Database.LootToast);
        }

        /// Tire un des objets du butin d'un monstre. Garde-chance : chaque objet d'élite ou de boss qui n'est pas
        /// légendaire compte ; au 15e, le suivant l'est. « firstBoss » : premier objet de la première victoire
        /// sur un boss, toujours légendaire, pour un héros qui n'en porte pas encore. Bêta 0.14 : ce légendaire
        /// garanti est, 1 fois sur 4, le légendaire propre au boss (« signature »), si le héros visé peut le porter.
        ItemDef RollDrop(int ilvl, float[] table, bool ranked, bool boss, bool firstBoss, ItemDef signature = null)
        {
            ItemDef it = null;
            if (firstBoss && Database.BossFirstLegend)
            {
                var who = LegendTarget();
                if (signature != null && who != null && Database.CanWear(signature, who.cls) && Random.value < Database.SignatureInGuarantee) it = signature;
                else it = Database.RollLegend(ilvl, party, -1, true, who, true);
            }
            if (it == null)
            {
                int rar = Database.RollRarity(table);
                if (ranked && legPity >= Database.LegendPity) rar = Database.RarLegend;
                // Un rare tombe non identifié (bêta 0.11) ; un légendaire, jamais.
                it = Database.RollItem(ilvl, rar, party, -1, true, boss);
            }
            bool legend = Database.IsLegend(it);
            if (legend) legPity = 0;
            else if (ranked) legPity++;
            return it;
        }

        // ------------------------------------------------------------------ équiper : un seul légendaire par héros

        /// Équipe l'objet « id » du sac sur « hero ». Si c'est un légendaire et que le héros en porte déjà un à un
        /// autre emplacement, l'ancien retourne au sac avec l'objet qui occupait l'emplacement visé. Refus si le
        /// sac n'a pas la place pour ce qui revient. (L'interface demande la confirmation avant d'appeler.)
        bool EquipFromBag(string id, ItemDef d, Actor hero, int slot)
        {
            string old = hero.gear[slot];
            int otherSlot = Database.IsLegend(d) ? OtherLegendSlot(hero, slot) : -1;
            string other = otherSlot >= 0 ? hero.gear[otherSlot] : "";
            // Place dans le sac : l'objet équipé libère sa case s'il n'en reste pas d'autre exemplaire ; chaque
            // objet qui revient en demande une, sauf s'il s'empile sur un exemplaire déjà dans le sac.
            int free = Database.BagSize - inv.Count + (Count(id) == 1 ? 1 : 0);
            int need = 0;
            if (!string.IsNullOrEmpty(old) && (!inv.ContainsKey(old) || (old == id && Count(id) == 1))) need++;
            if (other.Length > 0 && other != old && !inv.ContainsKey(other)) need++;
            if (need > free)
            {
                Sfx(Feel.SfxUiNo, null);
                hud.Toast("Le sac est plein");
                return false;
            }
            RemoveItem(id, 1);
            if (!string.IsNullOrEmpty(old)) AddItem(old, 1);
            if (other.Length > 0)
            {
                AddItem(other, 1);
                hero.gear[otherSlot] = "";
            }
            hero.gear[slot] = id;
            hero.Recompute(false);
            Sfx(Feel.SfxUiEquip, null);
            var put = other.Length > 0 ? Database.Item(other) : null;
            hud.Toast(hero.displayName + " équipe " + d.name + (put != null ? " — " + put.name + " rangé dans le sac" : ""));
            return true;
        }

        // ------------------------------------------------------------------ Bram et Aubin

        /// Démonter un légendaire chez Bram : son aspect entre au recueil.
        void SalvageAspect(ItemDef d)
        {
            if (Database.IsLegend(d)) CodexAdd(Database.Aspect(d.aspectId), d.aspectQ);
        }

        /// Héros qui porte l'objet « id » (null s'il est dans le sac), et son emplacement.
        Actor Wearer(string id, out int slot)
        {
            slot = -1;
            for (int i = 0; i < party.Count; i++)
            {
                var gear = party[i].gear;
                for (int k = 0; k < gear.Length; k++)
                    if (gear[k] == id) { slot = k; return party[i]; }
            }
            return null;
        }

        /// Pourquoi l'aspect « a » ne peut pas être imprimé sur « d » ("" : c'est possible, au prix près).
        public string ImprintRefusal(ItemDef d, AspectDef a)
        {
            if (d == null) return "Choisis un objet";
            if (Database.IsNamedLegend(d)) return "Objet nommé : son aspect ne se remplace pas";
            if (!Database.CanImprint(d)) return d.unid ? "À identifier d'abord" : "Il faut un objet rare ou un légendaire";
            if (a == null) return "Choisis un aspect du recueil";
            int slot = Database.EquipSlot(d.kind);
            if (!Database.AspectFits(a, slot)) return Database.AspectCatNames[(int)a.cat] + " : seulement " + Database.AspectSlotText[(int)a.cat];
            if (d.aspectId == a.id) return "Cet objet porte déjà cet aspect";
            int at;
            var who = Wearer(d.id, out at);
            if (who != null && !Database.IsLegend(d) && OtherLegendSlot(who, at) >= 0)
                return who.displayName + " porte déjà un légendaire : choisis un objet du sac, ou retire-le";
            return "";
        }

        /// Imprime l'aspect « aspId » du recueil sur l'objet « itemId » (sac ou équipement) : or et fragments.
        public bool Imprint(string itemId, string aspId)
        {
            var d = Database.Item(itemId);
            var a = Database.Aspect(aspId);
            int q = CodexQ(aspId);
            if (q < 0) a = null;
            string no = ImprintRefusal(d, a);
            if (no.Length > 0) { Refuse(no); return false; }
            if (FreeImprint)
            {
                // Jeton d'Aubin (« Ce que voit la pierre ») : or et fragments offerts, le jeton est repris.
                RemoveItem(Database.ImprintToken, 1);
                hud.Toast("Aubin reprend son jeton.");
            }
            else
            {
                if (shards < Database.ImprintShards) { Refuse("Il faut " + Database.ImprintShards + " fragments (démonte un objet chez Bram)"); return false; }
                int price = Database.ImprintPrice(d);
                if (gold < price) { Refuse("Pas assez d'or"); return false; }
                gold -= price;
                shards -= Database.ImprintShards;
            }
            // L'aspect remplacé n'est jamais perdu : il entre au recueil.
            if (Database.IsLegend(d)) CodexAdd(Database.Aspect(d.aspectId), d.aspectQ);
            var done = Database.Imprinted(d, a, Database.ImprintQuality(q));
            for (int i = 0; i < party.Count; i++) party[i].Recompute(false);
            EncItem(done.id);
            Sfx3(Database.SfxImprint, Database.SfxLootRare, "quete");
            hud.ToastGold("Imprimé : " + done.name, Database.LootToast);
            return true;
        }

        /// Le groupe a un Jeton d'Aubin : la prochaine impression est offerte.
        public bool FreeImprint { get { return Count(Database.ImprintToken) > 0; } }

        // ------------------------------------------------------------------ aspects qui passent par Game

        /// Dernier passage : « h » allait tomber. Un héros debout (ou « h » lui-même) qui porte l'aspect à 6 cases
        /// au plus le relève aussitôt (la plus forte valeur s'ils sont deux). Recharge commune au groupe : 90 s.
        /// Vrai si le héros reste debout (le coup est encaissé, pas de pierre tombale).
        public bool AspPassage(Actor h)
        {
            if (h == null || h.cls == null || Time.time < passageReadyAt) return false;
            Actor best = null;
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (p == null || !p.Asp("asp_dernier_passage")) continue;
                if (p != h && p.dead) continue;
                if ((p.Pos - h.Pos).sqrMagnitude > Database.PassageRange * Database.PassageRange) continue;
                if (best == null || p.aspV > best.aspV) best = p;
            }
            if (best == null) return false;
            passageReadyAt = Time.time + Database.PassageCd;
            h.hp = Mathf.Max(1f, h.maxHp * best.aspV);
            h.mistUntil = Mathf.Max(h.mistUntil, Time.time + Database.PassageGuard);     // intouchable 1 s (à demi transparent)
            Fx.Ring(h.Pos, 1.2f, new Color(0.55f, 0.75f, 1f, 0.75f), 0.5f);
            Fx.Ring(h.Pos, 0.8f, new Color(1f, 0.85f, 0.45f, 0.75f), 0.4f);
            Fx.Text(h.Pos + Vector2.up * 0.6f, "Dernier passage", new Color(1f, 0.9f, 0.6f), Feel.TextSmall);
            CombatSfx(Database.SfxPassage, "soin", h);
            return true;
        }

        /// Multiplicateur de dégâts dû aux aspects : cible gelée (+20 %) ou ébranlée (+10 %), Coup de grâce de la
        /// source contre un ennemi sous contrôle.
        static float AspectDamage(Actor src, Actor tgt)
        {
            float k = 1f;
            float now = Time.time;
            if (now < tgt.frozenUntil) k *= 1f + Database.FreezeVuln;
            else if (now < tgt.shakenUntil) k *= 1f + Database.ShakenVuln;
            if (src.aspect != null && src.Asp("asp_coup_grace")
                && (now < tgt.stunUntil || now < tgt.frozenUntil || now < tgt.slowUntil || now < tgt.shakenUntil)) k *= 1f + src.aspV;
            return k;
        }

        /// Après un coup qui a porté : Grâce partagée (critique sous Bénédiction), Mèche (la cible vient de mourir).
        void AspectAfterHit(Actor src, Actor tgt, bool crit, int kind)
        {
            if (crit && src.cls != null && Time.time < src.critBuffUntil)
            {
                // Le Prêtre qui porte l'aspect (le plus fort s'ils sont deux) reprend des PM, 4 par seconde au plus.
                Actor priest = null;
                for (int i = 0; i < party.Count; i++)
                {
                    var p = party[i];
                    if (p != null && !p.dead && p.Asp("asp_grace") && (priest == null || p.aspV > priest.aspV)) priest = p;
                }
                if (priest != null)
                {
                    if (Time.time - graceAt >= 1f) { graceAt = Time.time; graceGiven = 0f; }
                    float give = Mathf.Min(priest.aspV, Database.GraceCap - graceGiven);
                    if (give > 0f)
                    {
                        graceGiven += give;
                        priest.mp = Mathf.Min(priest.maxMp, priest.mp + give);
                    }
                }
            }
            // Mèche : un ennemi tué par le porteur explose. Une explosion n'en déclenche pas d'autre.
            if (tgt.dead && tgt.team == Team.Enemy && kind != Feel.KindBlast && src.aspect != null && !src.dead && src.Asp("asp_meche"))
            {
                Vector2 at = tgt.Pos;
                float r2 = Database.MecheRadius * Database.MecheRadius;
                for (int i = 0; i < mobs.Count; i++)
                {
                    var f = mobs[i];
                    if (f == null || f.dead || f == tgt || (f.Pos - at).sqrMagnitude > r2) continue;
                    Damage(src, f, src.aspV, Database.SfxHit, false, Feel.KindBlast);
                }
                Fx.Ring(at, Database.MecheRadius, new Color(1f, 0.55f, 0.15f, src == Leader ? 0.65f : 0.4f), 0.3f);
                SfxOnce(Feel.SfxBurst, null);
            }
        }

        /// Mort d'un monstre : Plaie lente (Double frappe aussitôt prête), Contagion (la Faiblesse saute).
        void AspectOnKill(Actor m)
        {
            float now = Time.time;
            if (now < m.plaieUntil && m.plaieSrc != null && !m.plaieSrc.dead && m.plaieSrc.Asp("asp_plaie"))
                m.plaieSrc.SkillReady("double_frappe");
            var from = m.vulnSrc;
            if (now < m.vulnUntil && from != null && from.Asp("asp_contagion") && m.vulnJumps < Database.ContagionJumps)
            {
                Actor best = null;
                float bd = Database.ContagionRange;
                for (int i = 0; i < mobs.Count; i++)
                {
                    var f = mobs[i];
                    if (f == null || f.dead || f == m || now < f.vulnUntil) continue;
                    float d = (f.Pos - m.Pos).magnitude;
                    if (d <= bd) { bd = d; best = f; }
                }
                if (best != null)
                {
                    best.vulnUntil = now + from.aspV;
                    best.vulnK = m.vulnK;
                    best.vulnSrc = from;
                    best.vulnJumps = m.vulnJumps + 1;
                    Fx.Beam(m.Pos, best.Pos, 0.08f, new Color(0.75f, 0.45f, 1f, 0.8f), 0.3f);
                    Fx.Text(best.Pos, "Exposé", new Color(0.8f, 0.5f, 1f), Feel.TextSmall);
                }
            }
            m.vulnSrc = null;
            m.plaieSrc = null;
        }

        /// Gourde partagée : un héros boit une potion de soin, les autres en reçoivent une part (le plus fort
        /// porteur compte, pas de cumul).
        void AspectPotion(Actor drinker, float healHp)
        {
            float best = 0f;
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (p != null && !p.dead && p.Asp("asp_gourde") && p.aspV > best) best = p.aspV;
            }
            if (best <= 0f) return;
            for (int i = 0; i < party.Count; i++)
            {
                var p = party[i];
                if (p != null && p != drinker && !p.dead) p.Heal(healHp * best);
            }
        }

        // ------------------------------------------------------------------ sauvegarde

        void SaveLegends(SaveData s)
        {
            foreach (var kv in codex) { s.codexIds.Add(kv.Key); s.codexQ.Add(kv.Value); }
            s.legPity = legPity;
        }

        void LoadLegends(SaveData s)
        {
            ResetLegends();
            legPity = Mathf.Max(0, s.legPity);
            if (s.codexIds == null) return;
            for (int i = 0; i < s.codexIds.Count; i++)
            {
                // Un aspect retiré du jeu depuis est simplement oublié.
                if (Database.Aspect(s.codexIds[i]) == null) continue;
                codex[s.codexIds[i]] = s.codexQ != null && i < s.codexQ.Count ? Mathf.Clamp(s.codexQ[i], 0, 100) : 0;
            }
        }

        /// Un seul légendaire par héros (specs/legendaires-0.13.md § 2.4) : on garde celui de l'emplacement
        /// prioritaire, les autres vont au sac, sinon au coffre. Ni l'un ni l'autre n'a de place : l'objet reste
        /// porté, son aspect est simplement inactif (Recompute ne lit que le premier).
        void OneLegendPerHero()
        {
            for (int i = 0; i < party.Count; i++)
            {
                var h = party[i];
                int keep = LegendSlot(h);
                if (keep < 0) continue;
                bool moved = false;
                for (int slot = 0; slot < h.gear.Length; slot++)
                {
                    var d = Database.Item(h.gear[slot]);
                    if (slot == keep || !Database.IsLegend(d)) continue;
                    if (CanTake(d.id))
                    {
                        AddItem(d.id, 1);
                        hud.Toast("Un seul légendaire par héros : " + d.name + " rangé dans le sac");
                    }
                    else if (stash.ContainsKey(d.id) || stash.Count < Database.StashSize)
                    {
                        stash[d.id] = StashCount(d.id) + 1;
                        hud.Toast("Un seul légendaire par héros : " + d.name + " rangé au coffre");
                    }
                    else continue;
                    h.gear[slot] = "";
                    moved = true;
                }
                if (moved) h.Recompute(true);
            }
        }

        /// Conversion d'une sauvegarde d'avant la bêta 0.13, une seule fois. Les anciens uniques sont devenus des
        /// légendaires nommés sans rien faire (leur aspect est dans les données de l'objet) ; reste la règle
        /// « un seul par héros », et le cadeau pour qui a déjà vaincu le Cerf (sa garantie est passée).
        void ConvertLegends()
        {
            OneLegendPerHero();
            if (!bosses.Contains("cerf")) return;
            MonsterDef cerf;
            int ilvl = Database.Monsters.TryGetValue("cerf", out cerf) ? cerf.level + Database.BossLvBonus : 5;
            var L = Leader;
            if (L != null) ilvl = Mathf.Max(ilvl, L.level);
            var gift = Database.RollLegend(ilvl, party, -1, true, L, true);
            if (gift == null) return;
            GiveItem(gift.id, 1);
            hud.ToastGold("Nouveauté : les légendaires. Un cadeau t'attend dans le sac.", 6f);
        }
    }
}

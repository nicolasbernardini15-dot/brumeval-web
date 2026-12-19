using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    // Whirl = toupie (plusieurs coups autour de soi en se déplaçant), Leap = bond de mobilité à charges.
    public enum SkillKind { MeleeSingle, MeleeArea, Projectile, AreaAtTarget, Heal, BuffAtk, BuffCrit, Taunt, Dash, Debuff, Trap, Shield, Passive, Whirl, Leap }
    public enum ItemKind { Potion, Weapon, Armor, Quest, Key }
    public enum QuestType { Talk, Kill, Collect }

    public class SkillDef
    {
        public string id, name, desc;
        public SkillKind kind;
        public float mp, cooldown, power = 1f, range, radius, duration, stun, slow;
        // --- Toupie (Whirl) : « hits » coups espacés de « hitEvery » secondes pendant « duration », chacun à
        // « hitMult » x la puissance ; le héros garde « moveMult » x sa vitesse pendant la rotation.
        public int hits = 1;
        public float hitEvery, hitMult = 1f, moveMult = 1f;
        // --- Bond (Leap) : « charges » bonds en réserve, une charge revient toutes les « cooldown » secondes.
        // « range » = distance maximale, « duration » = temps en l'air, « radius » = onde de choc à l'atterrissage,
        // « slow » = durée du ralentissement, « knockback » = recul des ennemis (en cases).
        // Visée assistée : parmi les ennemis entre « aimMin » et « aimRange » cases, dans un cône de « aimCone »
        // degrés autour de la direction demandée, on vise celui dont l'atterrissage (à « landGap » case de lui)
        // touche le plus d'ennemis. Le bond fait toujours au moins « minRange » cases.
        public int charges;
        public float aimMin, aimRange, aimCone, landGap, minRange, knockback;
        // Nom mis en forme pour le bouton rond (coupé aux espaces) et taille de police : calculés par l'interface.
        public string hudLabel;
        public int hudSize;
        // Bruitage joué au lancement : « comp_<id> » (Assets/Resources/Sfx). Préparé une fois, pour ne pas
        // refabriquer le nom à chaque utilisation.
        public string sfx;
    }

    public class ClassDef
    {
        public string id, name, role;
        public string pitch = "";              // phrase de rôle affichée au choix de classe
        public Color color;
        public float hp, mp, atk, def, hpLv, mpLv, atkLv, defLv, range, interval, speed = 3.6f, crit;
        public bool ranged;
        public bool support;                   // soigneur du groupe : les monstres lui préfèrent une autre cible
        public SkillDef[] skills;
        // Compétence de mobilité : elle prend la place du bouton Esquive (null = la classe garde l'esquive).
        // Elle reste hors de « skills » : pas de niveau ni de réglage d'IA, donc rien à ajouter aux sauvegardes.
        public SkillDef mobility;
        // Bruitages de l'attaque de base : « attaque_<id> » au départ du coup ou du tir,
        // « impact_<id> » quand un projectile touche. Remplis au démarrage (voir BuildClasses).
        public string sfxAttack, sfxImpact;
    }

    public class MonsterDef
    {
        public string id, name;
        public Color color;
        public float hp, atk, def, speed, range = 1f, interval = 1.2f, aggro = 4f, scale = 0.9f;
        public int level = 1, xp, goldMin, goldMax;
        public bool boss;

        // Annonce avant l'attaque de base : le monstre recule pendant « windup » secondes puis bondit (0 = coup direct).
        public float windup;

        // --- Réglages des boss (ignorés pour les monstres ordinaires)
        public float slamRadius = 2.4f, slamDelay = 0.9f, slamMult = 1.7f;                              // piétinement
        public float ring2Radius = 3.6f, ring2Delay = 0.6f, ring2Mult = 1.2f;                           // 2e anneau (phase 2)
        public float chargeDelay = 0.8f, chargeMult = 1.5f, chargeSpeed = 15f, chargeLength = 8f, chargeWidth = 1f;   // charge
        public float specialEvery = 6f, specialEveryP2 = 3.8f;                                          // rythme des attaques spéciales
        public float phase2At = 0.5f, phase2Speed = 1.2f;                                               // phase 2 sous ce ratio de PV
        public string phase2Msg = "";
    }

    public class ItemDef
    {
        public string id, name, desc;
        public ItemKind kind;
        public int price;
        public float atk, def, healHp, healMp;
    }

    public class QuestDef
    {
        public string id, title, giver, turnIn, prereq, target, summary, rewardItem;
        public bool main;
        public QuestType type;
        public int count, xp, gold, rewardCount;
        public string[] offer, progress, done;
    }

    public class NpcDef
    {
        public string id, name, role = "";
        public Color color;
        public string[] lines;
    }

    public class ExitDef
    {
        public string map;
        public char spawn;
    }

    /// Meute : des monstres du même type placés tout près les uns des autres. Ils passent à l'attaque ensemble.
    public class PackDef
    {
        public string mob;
        public int[] cells;         // cases des membres, par paires : colonne, ligne (ligne 0 = haut de la grille)
    }

    public class MapDef
    {
        public string id, name;
        public string[] rows;
        public char floor = '.';
        public Dictionary<char, ExitDef> exits = new Dictionary<char, ExitDef>();
        public Dictionary<char, string> npcs = new Dictionary<char, string>();
        public Dictionary<char, string> mobs = new Dictionary<char, string>();
        // Meutes de la zone. Quand il y en a, ce sont elles qui placent les monstres ordinaires : les lettres de
        // monstres de la grille ne servent plus qu'aux boss (la grille est générée, on n'y touche pas).
        public PackDef[] packs;
    }

    /// Tout le contenu du jeu (classes, monstres, objets, quêtes, PNJ, cartes).
    /// Univers original : « Les Veilleurs de Brumeval ».
    public static partial class Database
    {
        public static readonly List<ClassDef> Classes = new List<ClassDef>();
        public static readonly Dictionary<string, MonsterDef> Monsters = new Dictionary<string, MonsterDef>();
        public static readonly Dictionary<string, ItemDef> Items = new Dictionary<string, ItemDef>();
        public static readonly List<QuestDef> Quests = new List<QuestDef>();
        public static readonly Dictionary<string, NpcDef> Npcs = new Dictionary<string, NpcDef>();
        public static readonly Dictionary<string, MapDef> Maps = new Dictionary<string, MapDef>();
        public static readonly string[] Shop = { "potion_soin", "potion_mana", "arme_fer", "armure_cuir" };

        // --- Chapitre en cours et textes d'habillage
        public const string Version = "Bêta 0.6";
        public const string GameTitle = "Les Veilleurs de Brumeval";
        public const string GameSubtitle = "Quand la lanterne s'éteint, quelque chose remonte de la crypte.";
        public const string ChapterLabel = "Chapitre 1";
        public const string ChapterName = "La lanterne éteinte";
        public const string ChapterEndQuest = "q_cerf";
        public const string ChapterTeaser = "Le Marais des Lanternes vous attend… (chapitre 2 en préparation)";
        public const float ChapterCardTime = 2.5f;

        // --- Bruitages génériques (fichiers dans Assets/Resources/Sfx). Liste des sons par classe : specs/sons-classes.md
        public const string SfxHit = "coup", SfxCrit = "critique", SfxHeal = "soin", SfxKill = "mort_monstre";
        public const string SfxTrapBoom = "comp_piege_explosion";

        // --- Astuces de première fois (une seule fois chacune). Même ordre dans les trois tableaux.
        public const int TipAttack = 0, TipSkill = 1, TipTalk = 2;
        public static readonly string[] TipIds = { "attaque", "competence", "parler" };
        public static readonly string[] TipsTouch =
        {
            "Maintiens Attaque : ton héros va au contact",
            "Point de compétence gagné : Menu > Compétences",
            "Touche Parler pour discuter"
        };
        public static readonly string[] TipsKeys =
        {
            "Maintiens Espace : ton héros va au contact",
            "Point de compétence gagné : Échap > Compétences",
            "Appuie sur E pour parler"
        };

        public static ClassDef Class(string id)
        {
            foreach (var c in Classes) if (c.id == id) return c;
            return Classes[0];
        }

        public static ItemDef Item(string id)
        {
            ItemDef d;
            if (string.IsNullOrEmpty(id)) return null;
            return Items.TryGetValue(id, out d) ? d : null;
        }

        public static QuestDef Quest(string id)
        {
            foreach (var q in Quests) if (q.id == id) return q;
            return null;
        }

        static SkillDef S(string id, string name, SkillKind kind, float mp, float cd, float power, string desc)
        {
            return new SkillDef { id = id, name = name, kind = kind, mp = mp, cooldown = cd, power = power, desc = desc, sfx = "comp_" + id };
        }

        static Database()
        {
            BuildClasses();
            BuildMonsters();
            BuildItems();
            BuildNpcs();
            BuildQuests();
            BuildMaps();
        }

        static void BuildClasses()
        {
            // --- Barbare
            // Toupie : 0,9 s de rotation, 3 coups (un toutes les 0,3 s) à 0,6 x la puissance, en se déplaçant à 80 %.
            var tourbillon = S("tourbillon", "Tourbillon", SkillKind.Whirl, 8, 5, 1.4f, "Tourne sur lui-même en avançant : 3 coups sur tous les ennemis autour.");
            tourbillon.radius = 1.4f; tourbillon.duration = 0.9f;
            tourbillon.hits = 3; tourbillon.hitEvery = 0.3f; tourbillon.hitMult = 0.6f; tourbillon.moveMult = 0.8f;
            var cri = S("cri_guerre", "Cri de guerre", SkillKind.BuffAtk, 10, 18, 1f, "+25 % d'attaque pour le groupe pendant 10 s.");
            cri.duration = 10f;
            var rage = S("rage", "Rage", SkillKind.Passive, 0, 0, 1f, "Passif : frappe plus fort sous 50 % de PV.");
            // Bond : 3 charges (une toutes les 2,5 s), sans PM. 3,5 cases au plus, 0,3 s en l'air, puis onde de choc
            // de 1,6 case : 0,8 x l'attaque, ralentissement de 2 s, recul de 0,6 case.
            var bond = S("bond", "Bond", SkillKind.Leap, 0, 2.5f, 0.8f, "Bondit au cœur de la mêlée, 3 fois d'affilée. L'atterrissage blesse et ralentit les ennemis autour.");
            bond.charges = 3; bond.range = 3.5f; bond.duration = 0.3f; bond.radius = 1.6f; bond.slow = 2f; bond.knockback = 0.6f;
            bond.aimMin = 1.5f; bond.aimRange = 4f; bond.aimCone = 50f; bond.landGap = 0.7f; bond.minRange = 2f;
            Classes.Add(new ClassDef
            {
                id = "barbare", name = "Barbare", role = "Dégâts de zone, résistant", pitch = "Fonce dans la mêlée et frappe tout ce qui l'entoure. Simple et solide.", color = new Color(0.78f, 0.36f, 0.24f),
                hp = 130, mp = 30, atk = 13, def = 5, hpLv = 16, mpLv = 3, atkLv = 2.6f, defLv = 1.0f,
                range = 1.2f, interval = 1.0f, crit = 0.08f, skills = new[] { tourbillon, cri, rage }, mobility = bond
            });

            // --- Templier
            var justice = S("coup_justice", "Coup de justice", SkillKind.MeleeSingle, 8, 6, 1.8f, "Coup puissant qui étourdit la cible.");
            justice.range = 1.5f; justice.stun = 1.5f;
            var provoc = S("provocation", "Provocation", SkillKind.Taunt, 8, 12, 1f, "Force les ennemis proches à vous attaquer pendant 5 s.");
            provoc.radius = 4f; provoc.duration = 5f;
            var priere = S("priere_lumiere", "Prière de lumière", SkillKind.Heal, 12, 9, 1.2f, "Soigne l'allié le plus blessé.");
            Classes.Add(new ClassDef
            {
                id = "templier", name = "Templier", role = "Tank, protège le groupe", pitch = "Encaisse à la place des autres, étourdit, et soigne quand ça tourne mal.", color = new Color(0.86f, 0.78f, 0.45f),
                hp = 150, mp = 40, atk = 10, def = 8, hpLv = 18, mpLv = 4, atkLv = 2.0f, defLv = 1.5f,
                range = 1.1f, interval = 1.1f, crit = 0.05f, skills = new[] { justice, provoc, priere }
            });

            // --- Voleur
            var doubleFrappe = S("double_frappe", "Double frappe", SkillKind.MeleeSingle, 7, 4, 2.2f, "Deux coups de dague en un instant.");
            doubleFrappe.range = 1.4f;
            var pasOmbre = S("pas_ombre", "Pas de l'ombre", SkillKind.Dash, 9, 8, 1.5f, "Surgit dans le dos de la cible ; le coup suivant est critique.");
            pasOmbre.range = 6f;
            var critiques = S("coups_critiques", "Coups critiques", SkillKind.Passive, 0, 0, 1f, "Passif : augmente les chances de critique.");
            Classes.Add(new ClassDef
            {
                id = "voleur", name = "Voleur", role = "Gros dégâts sur une cible", pitch = "Rapide mais fragile. Surgit dans le dos de l'ennemi et frappe fort.", color = new Color(0.55f, 0.42f, 0.72f),
                hp = 95, mp = 35, atk = 14, def = 4, hpLv = 11, mpLv = 3, atkLv = 3.0f, defLv = 0.8f,
                range = 1.0f, interval = 0.7f, crit = 0.15f, skills = new[] { doubleFrappe, pasOmbre, critiques }
            });

            // --- Chasseur de l'ombre
            var tir = S("tir_perforant", "Tir perforant", SkillKind.Projectile, 7, 4, 1.6f, "Carreau qui blesse la cible et ses voisins.");
            tir.range = 6f; tir.radius = 1.0f;
            var faiblesse = S("faiblesse", "Faiblesse exposée", SkillKind.Debuff, 9, 12, 1f, "La cible subit +30 % de dégâts pendant 8 s.");
            faiblesse.range = 6f; faiblesse.duration = 8f;
            var piege = S("piege", "Piège", SkillKind.Trap, 10, 10, 1.6f, "Pose un piège qui explose et étourdit.");
            piege.radius = 1.8f; piege.stun = 1.5f;
            Classes.Add(new ClassDef
            {
                id = "chasseur", name = "Chasseur de l'ombre", role = "Distance, affaiblit l'ennemi", pitch = "Tire de loin, pose des pièges et rend sa proie vulnérable.", color = new Color(0.30f, 0.62f, 0.50f),
                hp = 100, mp = 40, atk = 12, def = 4, hpLv = 12, mpLv = 4, atkLv = 2.6f, defLv = 0.8f,
                range = 5f, interval = 1.1f, crit = 0.10f, ranged = true, skills = new[] { tir, faiblesse, piege }
            });

            // --- Prêtre
            var soin = S("soin", "Soin", SkillKind.Heal, 10, 5, 1.6f, "Soigne l'allié le plus blessé.");
            var benediction = S("benediction", "Bénédiction", SkillKind.BuffCrit, 12, 20, 1f, "+20 % de critique pour le groupe pendant 15 s.");
            benediction.duration = 15f;
            var lumiere = S("lumiere_sacree", "Lumière sacrée", SkillKind.Projectile, 8, 5, 1.6f, "Trait de lumière sur la cible.");
            lumiere.range = 6f;
            Classes.Add(new ClassDef
            {
                id = "pretre", name = "Prêtre", role = "Soins et bénédictions", pitch = "Garde le groupe debout : soins, bénédictions et traits de lumière.", color = new Color(0.85f, 0.85f, 0.95f),
                hp = 90, mp = 70, atk = 9, def = 3, hpLv = 10, mpLv = 7, atkLv = 1.8f, defLv = 0.7f,
                range = 4.5f, interval = 1.3f, crit = 0.05f, ranged = true, support = true, skills = new[] { soin, benediction, lumiere }
            });

            // --- Archimage
            var feu = S("boule_feu", "Boule de feu", SkillKind.Projectile, 9, 4, 1.8f, "Explose à l'impact.");
            feu.range = 6f; feu.radius = 1.5f;
            var givre = S("pluie_givre", "Pluie de givre", SkillKind.AreaAtTarget, 14, 9, 1.2f, "Zone de givre qui blesse et ralentit.");
            givre.range = 6f; givre.radius = 2.2f; givre.slow = 3f;
            var bouclier = S("bouclier_mana", "Bouclier de mana", SkillKind.Shield, 12, 14, 1.5f, "Absorbe les prochains dégâts.");
            Classes.Add(new ClassDef
            {
                id = "archimage", name = "Archimage", role = "Magie de zone", pitch = "Feu et givre sur toute une zone. Dévastateur, mais à protéger.", color = new Color(0.30f, 0.50f, 0.90f),
                hp = 80, mp = 80, atk = 13, def = 2, hpLv = 9, mpLv = 8, atkLv = 2.8f, defLv = 0.6f,
                range = 5f, interval = 1.3f, crit = 0.06f, ranged = true, skills = new[] { feu, givre, bouclier }
            });

            // Noms des bruitages d'attaque, préparés une fois pour toutes.
            foreach (var c in Classes)
            {
                c.sfxAttack = "attaque_" + c.id;
                c.sfxImpact = "impact_" + c.id;
            }
        }

        static void BuildMonsters()
        {
            // Bêta 0.6 : les monstres ordinaires vivent en meutes (voir BuildMaps). Pour compenser le nombre :
            // PV -30 %, attaque -20 % (avant : loup 42 / 9, champignon 30 / 7, slime 55 / 8), et XP et or par tête
            // réduits pour garder le même total sur la zone (avant : XP 12 / 9 / 14, 18 monstres ; maintenant 23).
            Monsters["loup"] = new MonsterDef { id = "loup", level = 2, name = "Loup gris", color = new Color(0.50f, 0.52f, 0.58f), hp = 29, atk = 7.2f, def = 2, speed = 3.0f, aggro = 4.5f, xp = 9, goldMin = 1, goldMax = 4, windup = 0.25f };
            Monsters["champignon"] = new MonsterDef { id = "champignon", level = 1, name = "Champignon rôdeur", color = new Color(0.72f, 0.30f, 0.42f), hp = 21, atk = 5.6f, def = 1, speed = 1.8f, aggro = 3.5f, xp = 9, goldMin = 1, goldMax = 3, scale = 0.8f };
            Monsters["slime"] = new MonsterDef { id = "slime", level = 3, name = "Slime de mousse", color = new Color(0.36f, 0.66f, 0.30f), hp = 38, atk = 6.4f, def = 4, speed = 1.6f, aggro = 3.5f, xp = 10, goldMin = 1, goldMax = 5 };
            Monsters["cerf"] = new MonsterDef { id = "cerf", level = 6, name = "Grand Cerf blanc", color = new Color(0.92f, 0.93f, 0.98f), hp = 520, atk = 20, def = 6, speed = 3.2f, range = 1.5f, interval = 1.4f, aggro = 6f, xp = 220, goldMin = 60, goldMax = 90, boss = true, scale = 1.6f, phase2Msg = "Le Cerf se cabre !" };
        }

        static void BuildItems()
        {
            Items["potion_soin"] = new ItemDef { id = "potion_soin", name = "Potion de soin", desc = "Rend 60 PV.", kind = ItemKind.Potion, price = 15, healHp = 60 };
            Items["potion_mana"] = new ItemDef { id = "potion_mana", name = "Potion de mana", desc = "Rend 40 PM.", kind = ItemKind.Potion, price = 20, healMp = 40 };
            Items["arme_fer"] = new ItemDef { id = "arme_fer", name = "Arme de fer", desc = "+5 ATQ.", kind = ItemKind.Weapon, price = 90, atk = 5 };
            Items["arme_veilleur"] = new ItemDef { id = "arme_veilleur", name = "Arme de Veilleur", desc = "+9 ATQ. Gravée d'une lanterne.", kind = ItemKind.Weapon, price = 0, atk = 9 };
            Items["armure_cuir"] = new ItemDef { id = "armure_cuir", name = "Armure de cuir", desc = "+4 DEF.", kind = ItemKind.Armor, price = 70, def = 4 };
            Items["armure_ecailles"] = new ItemDef { id = "armure_ecailles", name = "Cotte d'écailles", desc = "+7 DEF.", kind = ItemKind.Armor, price = 0, def = 7 };
            Items["chapeau"] = new ItemDef { id = "chapeau", name = "Chapeau de champignon", desc = "Ingrédient pour Ysolde.", kind = ItemKind.Quest };
            Items["embleme"] = new ItemDef { id = "embleme", name = "Emblème d'éveil", desc = "Éveillera une compétence cachée (prochaine version).", kind = ItemKind.Key };
        }

        static void BuildNpcs()
        {
            Npcs["maelle"] = new NpcDef { id = "maelle", name = "Maëlle l'Ancienne", color = new Color(0.75f, 0.70f, 0.85f), lines = new[] { "La brume a une mémoire, petit. Elle rend toujours ce qu'on lui confie.", "Ne traverse pas la lisière après la tombée du jour." } };
            Npcs["aubergiste"] = new NpcDef { id = "aubergiste", name = "Corentin, aubergiste", role = "inn", color = new Color(0.80f, 0.55f, 0.35f), lines = new[] { "Un lit, une soupe, et on ne pose pas de questions. Reposez-vous." } };
            Npcs["marchande"] = new NpcDef { id = "marchande", name = "Ysolde, marchande", role = "shop", color = new Color(0.45f, 0.70f, 0.60f), lines = new[] { "Tout ce que la brume n'a pas encore pris est à vendre." } };
            Npcs["forgeron"] = new NpcDef { id = "forgeron", name = "Bram, forgeron", color = new Color(0.60f, 0.45f, 0.40f), lines = new[] { "Le fer rouille plus vite depuis que la lanterne faiblit. Ce n'est pas normal.", "Mon père forgeait pour les Veilleurs. Il n'a jamais voulu me dire contre quoi." } };
            Npcs["portails"] = new NpcDef { id = "portails", name = "Sibre, Maître des portails", role = "portal", color = new Color(0.50f, 0.40f, 0.80f), lines = new[] { "Les portails dorment. Quelque chose, de l'autre côté, retient son souffle.", "Reviens quand tu auras vu la crypte. Alors nous parlerons." } };
            Npcs["orso"] = new NpcDef { id = "orso", name = "Orso, gardien du phare", color = new Color(0.85f, 0.65f, 0.30f), lines = new[] { "La porte de l'est donne sur la Lisière des Saules. Garde ta lame à portée de main.", "Vingt ans que je monte la garde. La flamme ne s'était jamais éteinte." } };
            Npcs["enfant"] = new NpcDef { id = "enfant", name = "Lison", color = new Color(0.90f, 0.75f, 0.70f), lines = new[] { "Cette nuit, j'ai vu quelqu'un dans le marais. Il n'avait pas de visage.", "Maman dit que j'ai rêvé. Mais les rêves, ça ne laisse pas de traces dans la boue." } };
            Npcs["pecheur"] = new NpcDef { id = "pecheur", name = "Vieux Gaël", color = new Color(0.45f, 0.55f, 0.70f), lines = new[] { "Les poissons ne mordent plus. Ils restent au fond, tournés vers le nord.", "Il y a vingt ans, un Veilleur est descendu dans la crypte. Personne n'en parle." } };
        }

        static void BuildQuests()
        {
            Quests.Add(new QuestDef
            {
                id = "q_veille", title = "La nuit de la Veille", main = true, type = QuestType.Talk,
                giver = "maelle", turnIn = "orso", xp = 20, gold = 10, rewardItem = "potion_soin", rewardCount = 2,
                summary = "Parler à Orso, près de la porte de l'est.",
                offer = new[] { "Te voilà. Ce soir, c'est ta Veille : une nuit de garde au phare, comme tous ceux du village avant toi.", "Mais la lanterne s'est éteinte à l'aube. Seule. Sans un souffle de vent.", "Va voir Orso à la porte de l'est. Il te dira ce qu'il a vu... s'il l'ose." },
                done = new[] { "C'est Maëlle qui t'envoie ? Alors elle a peur, elle aussi.", "J'ai vu une silhouette traverser la brume. Elle marchait sans bruit, et elle n'avait pas de visage.", "Tiens, prends ça. Si tu veux être Veilleur, il va falloir tenir debout." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_loups", title = "Des hurlements à la lisière", main = true, type = QuestType.Kill, target = "loup", count = 5,
                giver = "orso", turnIn = "orso", prereq = "q_veille", xp = 60, gold = 25, rewardItem = "arme_veilleur", rewardCount = 1,
                summary = "Chasser 5 loups gris à la Lisière des Saules.",
                offer = new[] { "Depuis que la flamme est morte, les loups sortent de la forêt. Ils fuient quelque chose.", "Chasse-en cinq à la Lisière, avant qu'ils n'atteignent les maisons." },
                progress = new[] { "Les loups rôdent toujours. Cinq, pas un de moins." },
                done = new[] { "Bien. Tu as vu leurs yeux ? Ils n'avaient pas faim. Ils avaient peur.", "Cette arme appartenait à un Veilleur. Elle est à toi, maintenant. Retourne voir Maëlle." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_remedes", title = "Remèdes de brume", type = QuestType.Collect, target = "chapeau", count = 4,
                giver = "marchande", turnIn = "marchande", xp = 40, gold = 20, rewardItem = "potion_mana", rewardCount = 2,
                summary = "Rapporter 4 chapeaux de champignon rôdeur à Ysolde.",
                offer = new[] { "Les champignons rôdeurs de la Lisière ont des chapeaux qui calment la fièvre de brume.", "Rapporte-m'en quatre. Je te paierai, et je te garderai mes meilleures fioles." },
                progress = new[] { "Quatre chapeaux. Ils se promènent près des hautes herbes." },
                done = new[] { "Parfaits. Ils sentent la pluie d'avant... tu ne trouves pas ? Tiens, voilà pour toi." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_mousse", title = "La mousse qui rampe", type = QuestType.Kill, target = "slime", count = 6,
                giver = "forgeron", turnIn = "forgeron", xp = 55, gold = 20, rewardItem = "armure_ecailles", rewardCount = 1,
                summary = "Éliminer 6 slimes de mousse à l'est de la Lisière.",
                offer = new[] { "Des slimes de mousse rongent mes réserves de charbon, à l'est de la Lisière.", "Écrases-en six et je te donne une cotte que je gardais pour quelqu'un qui ne reviendra pas." },
                progress = new[] { "Six slimes. Vise bien, ça glisse." },
                done = new[] { "Du bon travail. Cette cotte attendait depuis vingt ans. Porte-la mieux que lui." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_cerf", title = "Le Cerf blanc", main = true, type = QuestType.Kill, target = "cerf", count = 1,
                giver = "maelle", turnIn = "maelle", prereq = "q_loups", xp = 150, gold = 60, rewardItem = "embleme", rewardCount = 1,
                summary = "Vaincre le Grand Cerf blanc, au sud-est de la Lisière.",
                offer = new[] { "Les loups fuyaient le Grand Cerf blanc. Autrefois il gardait la forêt. Quelque chose l'a rendu fou.", "Il se tient au bout du sentier, au sud-est. Quand il se cabre, écarte-toi.", "Libère-le. Et regarde bien ce qu'il porte autour du cou." },
                progress = new[] { "Le Cerf t'attend au bout du sentier. Écarte-toi quand le sol rougit." },
                done = new[] { "Une lanterne brisée, pendue à ses bois... Celle du Veilleur disparu.", "Alors c'est vrai. Ce qui est descendu dans la crypte il y a vingt ans est en train d'en remonter.", "Prends cet emblème. Le chemin du marais s'ouvrira bientôt. Repose-toi : la suite sera plus sombre." }
            });
        }

        static void BuildMaps()
        {
            var v = new MapDef { id = "brumeval", name = "Brumeval", rows = MapBrumeval };
            v.exits['1'] = new ExitDef { map = "lisiere", spawn = '<' };
            v.npcs['a'] = "maelle"; v.npcs['i'] = "aubergiste"; v.npcs['m'] = "marchande"; v.npcs['b'] = "forgeron";
            v.npcs['p'] = "portails"; v.npcs['o'] = "orso"; v.npcs['e'] = "enfant"; v.npcs['f'] = "pecheur";
            Maps[v.id] = v;

            var l = new MapDef { id = "lisiere", name = "Lisière des Saules", rows = MapLisiere };
            l.exits['1'] = new ExitDef { map = "brumeval", spawn = '>' };
            l.mobs['w'] = "loup"; l.mobs['c'] = "champignon"; l.mobs['s'] = "slime"; l.mobs['x'] = "cerf";
            // Meutes de 3 à 5 (23 monstres : 8 loups, 6 champignons, 9 slimes). Cases vérifiées praticables sur
            // la grille. Aucune à moins de 7 cases de l'arrivée ; les deux premières du chemin (centre-ouest et
            // sud-ouest) sont des trios de champignons, les loups et les meutes de 5 viennent plus loin.
            // Le Cerf repère à 6 cases : seule la meute de slimes du sud (5 cases) est à sa portée.
            l.packs = new[]
            {
                new PackDef { mob = "champignon", cells = new[] { 8, 7, 9, 7, 9, 8 } },
                new PackDef { mob = "champignon", cells = new[] { 3, 12, 2, 13, 4, 13 } },
                new PackDef { mob = "loup", cells = new[] { 13, 2, 14, 2, 13, 3, 14, 3 } },
                new PackDef { mob = "loup", cells = new[] { 18, 8, 19, 8, 18, 9, 19, 9 } },
                new PackDef { mob = "slime", cells = new[] { 13, 11, 13, 12, 14, 12, 13, 13, 14, 13 } },
                new PackDef { mob = "slime", cells = new[] { 19, 14, 20, 14, 21, 14, 22, 14 } }
            };
            Maps[l.id] = l;
        }
    }
}

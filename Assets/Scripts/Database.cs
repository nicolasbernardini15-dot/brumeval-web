using System.Collections.Generic;
using UnityEngine;

namespace Brumeval
{
    // Whirl = toupie (plusieurs coups autour de soi en se déplaçant), Leap = bond de mobilité à charges.
    // Basic = attaque de base, Dodge = roulade, SelfBuff = bonus sur soi (Colosse), Dome = zone posée (Rempart),
    // MultiStrike = frappes en série (Mille entailles), LineShot = tir en ligne (Tir de lanterne),
    // HealAll = soin de tout le groupe (Aube), Meteor = impact de zone annoncé (Chute d'étoile).
    public enum SkillKind
    {
        MeleeSingle, MeleeArea, Projectile, AreaAtTarget, Heal, BuffAtk, BuffCrit, Taunt, Dash, Debuff, Trap, Shield, Passive, Whirl, Leap,
        Basic, Dodge, SelfBuff, Dome, MultiStrike, LineShot, HealAll, Meteor
    }
    /// Catégorie d'une compétence : elle décide de l'emplacement de la barre de combat qui l'accepte.
    public enum SkillCat { Attaque, Mobilite, Competence, Ultime, Passif }
    // Bêta 0.8 : équipement à 6 emplacements. Arme = ancien « Weapon », Torse = ancien « Armor ». Les sauvegardes
    // retiennent l'id des objets, jamais ce type : la liste peut changer sans rien casser.
    public enum ItemKind { Potion, Arme, Torse, Quest, Key, Tete, Mains, Pieds, Bijou, Parchemin }
    public enum QuestType { Talk, Kill, Collect }
    /// Façon de mourir d'un monstre (bêta 0.10) : fondu simple, projeté sur le flanc, aplati, éclaboussure,
    /// dissolution (boss), éclatement (coup énorme, élites).
    public enum DeathStyle { Fondu, Projete, Pouf, Eclabousse, Dissolution, Eclatement }

    public class SkillDef
    {
        public string id, name, desc;
        public SkillKind kind;
        public SkillCat cat = SkillCat.Competence;
        public int unlock = 1;                  // niveau du héros qui débloque la compétence
        public float mp, cooldown, power = 1f, range, radius, duration, stun, slow;
        public float pmHit;                     // attaque de base : PM rendus par coup qui touche
        // Dégâts sur la durée : « dot » x l'attaque par seconde pendant « dotTime » secondes (sol brûlant…).
        public float dot, dotTime;
        public float delay;                     // temps d'annonce avant l'effet (Chute d'étoile, Tir de lanterne)
        public float width;                     // largeur d'un tir en ligne, en cases
        public float power2;                    // puissance sur les cibles suivantes d'un tir en ligne
        // Paliers : texte de l'effet gagné aux niveaux 5 et 10 de la compétence. L'effet lui-même est codé
        // par « id » dans Actor (lot 1 : paliers 5 seulement).
        public string p5 = "", p10 = "";
        public string perLv = "";               // ce que donne chaque niveau (fiche du menu)
        public string lockText = "";            // « Niveau 5 requis », préparé une fois
        // --- Toupie (Whirl) : « hits » coups espacés de « hitEvery » secondes pendant « duration », chacun à
        // « hitMult » x la puissance ; le héros garde « moveMult » x sa vitesse pendant la rotation.
        // MultiStrike : « hits » frappes réparties sur « duration » secondes.
        public int hits = 1;
        public float hitEvery, hitMult = 1f, moveMult = 1f;
        // --- Charges : « charges » utilisations en réserve (0 ou 1 = recharge simple), une charge revient toutes
        // les « cooldown » secondes.
        // --- Bond (Leap) : « range » = distance maximale, « duration » = temps en l'air, « radius » = onde de choc
        // à l'atterrissage, « slow » = durée du ralentissement, « knockback » = recul des ennemis (en cases).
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
        // Image de la compétence : « comp_<id> » (Assets/Resources/Icons). Préparé une fois.
        public string icon;
    }

    /// Un coup de l'attaque de base d'une classe (bêta 0.10, specs/coups-0.10.md § 3). En mêlée ils vont par
    /// trois (deux coups vifs, puis un troisième plus lent, plus large, qui repousse) ; un tireur n'en a qu'un.
    public class HitDef
    {
        public float windup;                    // préparation : pose « armé », héros immobile
        public float recover;                   // récupération : délai avant le coup suivant
        public float power = 1f;                // part de la puissance de l'attaque de base
        public float arc = 100f;                // arc frontal touché, en degrés (mêlée)
        public float reachBonus;                // portée en plus, en cases
        public float lunge;                     // élan réel vers l'avant au contact, en cases
        public float moveCancel = 0.12f;        // après ce délai, pousser la manette coupe la récupération
        public bool heavy;                      // coup 3 : recul, secousse, grande trace
    }

    public class ClassDef
    {
        public string id, name, role;
        public string pitch = "";              // phrase de rôle affichée au choix de classe
        public Color color;
        public float hp, mp, atk, def, hpLv, mpLv, atkLv, defLv, range, interval, speed = 3.6f, crit;
        public bool ranged;
        public bool support;                   // soigneur du groupe : les monstres lui préfèrent une autre cible
        // Toutes les compétences de la classe, toutes catégories confondues (l'Esquive commune comprise).
        // L'ordre ne compte pas pour les sauvegardes : elles retiennent les « id ».
        public SkillDef[] skills;
        // Les 3 compétences d'avant la bêta 0.7, dans leur ancien ordre : sert à lire les anciennes sauvegardes.
        public string[] legacy;
        // Barre de départ : attaque, mobilité, compétence 1, compétence 2, emplacement doré, passif ("" = vide).
        public string[] defaultBar;
        // Les 3 compétences montrées à l'écran de choix du héros (calculées dans BuildClasses).
        public SkillDef[] showcase;
        // Bruitages de l'attaque de base : « attaque_<id> » au départ du coup ou du tir,
        // « impact_<id> » quand un projectile touche. Remplis au démarrage (voir BuildClasses).
        public string sfxAttack, sfxImpact;
        // Bêta 0.10 : les coups de l'attaque de base (3 en mêlée, 1 pour un tireur), et le son du départ de
        // chacun (« attaque_<id> », « attaque_<id>_2 », « attaque_<id>_3 » ; repli sur le premier).
        public HitDef[] combo;
        public string[] sfxSwing;
        public float comboTime = 1f;            // durée moyenne d'un coup (vitesse d'attaque affichée)

        public int Index(string skillId)
        {
            if (string.IsNullOrEmpty(skillId)) return -1;
            for (int i = 0; i < skills.Length; i++)
                if (skills[i].id == skillId) return i;
            return -1;
        }
    }

    public class MonsterDef
    {
        public string id, name;
        public Color color;
        public float hp, atk, def, speed, range = 1f, interval = 1.2f, aggro = 4f, scale = 0.9f;
        public int level = 1, xp, goldMin, goldMax;
        public bool boss;
        public bool fem;                        // nom féminin : accord de l'adjectif d'une élite (« enragée »)

        // Annonce avant l'attaque de base : le monstre se ramasse pendant « windup » secondes puis bondit
        // (0 = coup direct). « windBack » : vitesse du recul pendant l'annonce ; « lunge » : longueur du bond ;
        // « windSx, windSy » : déformation pendant l'annonce ; « windPulses » : gonflements par à-coups (slime).
        public float windup;
        public float windBack, lunge = 0.9f, windSx = 1f, windSy = 1f;
        public int windPulses;
        // --- Réactions aux coups (bêta 0.10, specs/coups-0.10.md § 2)
        public float weight = 1f;               // poids : le recul est divisé par lui (0 = jamais repoussé)
        public int matter;                      // matière (Feel.Mat…) : son d'impact et particules
        public float squash = 1f;               // force de l'écrasement à l'impact
        public Color flash = Color.white;       // couleur du flash (rouge pâle sur le Cerf, qui est blanc)
        public float flashAlpha = 1f;
        public DeathStyle death = DeathStyle.Fondu;
        public string sfxDeath, sfxAnnounce;    // « mort_<id> », « annonce_<id> » (préparés dans BuildMonsters)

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
        // Bêta 0.8 : autres bonus d'équipement. « crit » et « move » sont des parts (0,05 = +5 %).
        public float hp, mp, crit, move;
        // Bêta 0.9 : « aspd » (vitesse d'attaque), « skillDmg » (dégâts de la compétence « skillId ») et « cdr »
        // (réduction de recharge) sont des parts ; « lifeHit » et « manaHit » sont des PV et des PM rendus par
        // coup de base qui touche.
        public float aspd, lifeHit, manaHit, skillDmg, cdr;
        public string skillId = "";
        public int rarity;                      // 0 commun, 1 magique, 2 rare, 3 unique : couleur du nom
        // --- Objets générés (bêta 0.9)
        public int baseLv;                      // > 0 : cet objet sert de base aux objets générés, à partir de ce niveau d'objet
        public string noun = "";                // nom court de la base pour les noms générés (« Capuche », « Gants »)
        public bool fem, plural;                // accord de l'adjectif (« brumeuse », « perçants »)
        public string iconId = "";              // image d'un autre objet, quand celui-ci n'a pas la sienne
        public bool generated;                  // exemplaire généré (identifiant « g12 »), jamais empilé
        public string baseId = "";              // sa base
        public int ilvl;                        // son niveau d'objet
        public int[] propKinds;                 // ses propriétés tirées : numéro (ordre de ItemStatNames)…
        public float[] propVals;                // …et valeur
        public string propText = "";            // les mêmes, une par ligne (en bleu sur la fiche)
        public int propCount;
        // Préparés une fois au démarrage (voir BuildItems), pour ne rien refabriquer à l'affichage.
        public string icon;                     // « obj_<id> » (Assets/Resources/Icons)
        public string typeName = "";            // « Tête », « Arme », « Consommable »…
        public string stats = "";               // bonus, un par ligne (fiche de l'objet)
        public string statLine = "";            // les mêmes sur une ligne (boutique)
        public int statCount;                   // nombre de bonus
    }

    /// Butin : « chance » (0 à 1) de lâcher « item » à la mort du monstre « mob ».
    /// « mob » vide = n'importe quel monstre ordinaire (jamais un boss).
    public class LootDef
    {
        public string mob = "", item;
        public float chance;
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
        public int level = 1;                   // niveau de la zone : niveau minimal des objets qui y tombent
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
        // Échoppe d'Ysolde : consommables, puis les pièces de cuir et de fer des 6 emplacements, et l'amulette.
        public static readonly string[] Shop =
        {
            "potion_soin", "potion_mana", "parchemin_portail", "arme_fer", "armure_cuir", "capuche_cuir", "casque_fer",
            "gants_cuir", "gantelets_fer", "bottes_cuir", "bottes_ferrees", "amulette_brume"
        };
        // Butin fixe des monstres : consommables et butin propre à un monstre. Chaque ligne est tirée à part, et
        // l'objet tombe au sol. L'équipement, lui, est généré (bêta 0.9 : voir Loot.cs, DropItemChance et RollItem).
        // L'amulette est le butin du Cerf (sinon : 250 or à l'échoppe).
        public static readonly LootDef[] Loot =
        {
            new LootDef { item = "potion_soin", chance = 0.06f },
            new LootDef { item = "parchemin_portail", chance = 0.03f },
            new LootDef { mob = "cerf", item = "amulette_brume", chance = 0.4f }
        };

        // --- Équipement : 6 emplacements par héros, dans l'ordre de l'écran Personnage
        // (à gauche du héros : tête, torse, mains ; à droite : arme, bijou, pieds).
        public const int EqTete = 0, EqTorse = 1, EqMains = 2, EqArme = 3, EqBijou = 4, EqPieds = 5, EquipSlots = 6;
        public static readonly string[] EquipNames = { "Tête", "Torse", "Mains", "Arme", "Bijou", "Pieds" };
        // Silhouettes des cases vides (Assets/Resources/UI), même ordre.
        public static readonly string[] EquipSil = { "sil_tete", "sil_torse", "sil_mains", "sil_arme", "sil_bijou", "sil_pieds" };
        public static readonly string[] RarityNames = { "Commun", "Magique", "Rare", "Unique" };
        // Bonus d'un objet, dans l'ordre de ItemStat. Bêta 0.9 : 5 bonus de plus (numéros 6 à 10).
        public const int ItemStats = 11;
        public const int StatSkill = 9;         // « dégâts d'une compétence » : le bonus qui vise une compétence précise
        public static readonly string[] ItemStatNames =
        {
            "Attaque", "Défense", "PV", "PM", "critique", "déplacement",
            "vitesse d'attaque", "PV par coup", "PM par coup", "dégâts d'une compétence", "réduction de recharge"
        };
        // Vrai : le bonus est une part, affichée en pourcentage.
        public static readonly bool[] StatPercent = { false, false, false, false, true, true, true, false, false, true, true };

        // --- Portail de retour au village
        public const string TownMap = "brumeval";
        public const string PortalScroll = "parchemin_portail";
        public const int StartScrolls = 3;                  // parchemins au début d'une partie (et offerts à une ancienne sauvegarde)
        public const float PortalCastTime = 1.5f;           // incantation, interrompue par un coup reçu ou un déplacement
        public const float PortalCastMove = 0.2f;           // déplacement toléré pendant l'incantation, en cases
        public const float PortalEnter = 0.6f;              // on entre dans le portail en marchant à moins de 0,6 case
        public const float PortalArm = 0.9f;                // …après s'en être éloigné d'au moins 0,9 case une première fois
        public const float PortalTouch = 3f;                // ou en le touchant, à moins de 3 cases
        public const string SfxPortal = "portail";          // bruitage attendu (repli : « quete »)
        public const string PortalRefused = "Le portail refuse de s'ouvrir ici";

        // --- Chapitre en cours et textes d'habillage
        public const string Version = "Bêta 0.10";
        public const string GameTitle = "Les Veilleurs de Brumeval";
        public const string GameSubtitle = "Quand la lanterne s'éteint, quelque chose remonte de la crypte.";
        public const string ChapterLabel = "Chapitre 1";
        public const string ChapterName = "La lanterne éteinte";
        public const string ChapterEndQuest = "q_cerf";
        public const string ChapterTeaser = "Le Marais des Lanternes vous attend… (chapitre 2 en préparation)";
        public const float ChapterCardTime = 2.5f;

        // --- Bruitages génériques (fichiers dans Assets/Resources/Sfx). Liste des sons par classe : specs/sons-classes.md
        public const string SfxHit = "coup", SfxCrit = "critique", SfxHeal = "soin", SfxKill = "mort_monstre";
        public const string SfxTrapBoom = "comp_piege_explosion", SfxDodge = "esquive", SfxLevel = "niveau";
        public const float SkillUpVolume = 0.5f;            // le son « niveau » joue moins fort pour une compétence

        // --- Barre de combat : 6 emplacements par héros (specs/menu-competences.md).
        public const int SlotAttack = 0, SlotMove = 1, SlotSkill1 = 2, SlotSkill2 = 3, SlotUlt = 4, SlotPassive = 5, BarSlots = 6;
        public static readonly string[] SlotNames = { "Attaque", "Mobilité", "Compétence 1", "Compétence 2", "Ultime", "Passif" };
        public static readonly string[] CatNames = { "Attaque de base", "Mobilité", "Compétence", "Ultime", "Passif" };
        public static readonly string[] CatLists = { "Attaques de base", "Mobilités", "Compétences", "Ultimes", "Passifs" };

        // --- Progression à l'usage : XP pour passer du niveau N au niveau N + 1 (N = 1 à 9), gains par niveau.
        public static readonly int[] SkillXpCost = { 90, 220, 380, 560, 760, 980, 1220, 1480, 1760 };
        public const int SkillMaxLv = 10, SkillStep1 = 5, SkillStep2 = 10;
        public const float SkillDmgPerLv = 0.05f, SkillCdPerLv = 0.02f;
        public const float MultiTargetXp = 0.2f, MultiTargetXpMax = 0.6f;   // +20 % d'XP par ennemi en plus, au plus +60 %
        public const float MinSkillXp = 4f;                 // une compétence rapporte sa recharge en XP, au moins 4
        public const int UltXp = 45, MobXp = 3, BaseXp = 1, PassiveXp = 1;
        public const float BuffXpRange = 8f;                // un bonus ne rapporte de l'XP que lancé près d'un ennemi
        public const float MobXpRange = 3f;                 // une mobilité « utile » finit à moins de 3 cases d'un ennemi
        public const float UltKillCdr = 1f;                 // secondes de recharge d'ultime rendues par ennemi tué
        public const float SwapCdRange = 12f;               // équiper près d'un monstre : la compétence part en recharge
        public const float SkillUpGroup = 2f;               // les montées de niveau de moins de 2 s font un seul message
        public const int SkillUpMaxNames = 4;
        public const int LegacyMaxLv = 5;                   // niveau maximal de l'ancien système (points à répartir)
        public const int MercSkillCap = 5, MercSkillEvery = 3;   // mercenaire : compétences au niveau min(5, 1 + niveau / 3)

        // --- Passifs
        public const float RageAt = 0.5f, RageAtP5 = 0.6f, RageBase = 0.15f, RagePerLv = 0.02f;
        public const float CritBase = 0.08f, CritPerLv = 0.01f, CritPmP5 = 1f;
        // --- Effets de base des bonus (+5 % par niveau de la compétence)
        public const float CriAtk = 0.25f, BenedictionCrit = 0.2f, FaiblesseVuln = 0.3f;
        // --- Paliers 5 des compétences du lot 1 (l'effet est codé par id dans Actor)
        // Bêta 0.10 : Taille et Coup d'écu agissent sur le 3e coup du combo (arc et portée : Feel.TailleArcP5).
        public const float EcuStun = 0.5f;                  // Coup d'écu : le 3e coup étourdit
        public const float LamesDoubleChance = 0.1f;        // Lames jumelles : chance de frapper 2 fois
        public const int CarreauPierceEvery = 4;            // Carreau : 1 tir sur 4 traverse
        public const float TraitHealShare = 0.2f;           // Trait lumineux : soin = 20 % des dégâts
        public const float EtincelleBurnChance = 0.15f, EtincelleBurn = 0.3f, EtincelleBurnTime = 3f;
        public const float BondStun = 0.5f;
        public const int TourbillonExtraHits = 1;
        public const float CriPushRange = 3f, CriPush = 1f, CriInterrupt = 0.2f;
        public const float JusticeSplashRange = 1.5f, JusticeSplashStun = 0.8f;
        public const float ProvocGuard = 0.2f;
        public const float PriereSecondShare = 0.5f;
        public const float DoubleFrappeThird = 0.6f;
        public const float FaiblesseSpread = 2f;
        public const int FaiblesseExtra = 2;
        public const float PiegeSecondGap = 1.2f;
        public const float SoinCostP5 = 7f;
        public const float BenedictionDmg = 0.1f;
        public const float BouleBurn = 0.3f, BouleBurnTime = 2f;
        public const float GivreFreeze = 1f, GivreMemory = 25f;     // gelé si touché par deux Pluies de givre en moins de 25 s
        public const float BouclierBurst = 1f, BouclierBurstRadius = 2f, BouclierPush = 1f;
        public const float PierceLength = 6f, PierceHalfWidth = 0.6f;       // tir qui traverse : ligne derrière la cible
        public const int PierceAll = 99;
        public const float SplashMult = 0.7f;               // dégâts des voisins d'un projectile qui explose
        public const int ExtraChargeP5 = 1;                 // Esquive et Pas de l'ombre : 2 charges au palier 5
        // --- Ultimes
        public const float ColosseDmg = 1.5f, ColosseHaste = 1.25f, ColosseLeech = 0.015f, ColosseTimeP5 = 15f;
        public const float RempartGuard = 0.5f, RempartHeal = 0.02f, RempartSlow = 0.7f, RempartTimeP5 = 10f;
        public const int EntaillesP5 = 8;
        public const float EntaillesGap = 0.8f;             // le Voleur surgit à cette distance de chaque victime
        public const float LanterneWidthP5 = 2f, LanternePush = 1.5f;
        public const float AubeRevive = 0.4f, AubeGuard = 0.3f, AubeGuardTime = 5f;
        public const float EtoileRadiusP5 = 4.5f;
        public const float DashFree = 4f;                   // Pas de l'ombre sans cible : saut de 4 cases
        public const float ZoneTick = 0.5f;                 // rythme des zones au sol (brûlure, dôme)
        public const float CritMult = 1.8f;

        // --- Astuces de première fois (une seule fois chacune). Même ordre dans les trois tableaux.
        public const int TipAttack = 0, TipSkill = 1, TipTalk = 2, TipLoot = 3;
        public static readonly string[] TipIds = { "attaque", "competence", "parler", "butin" };
        public static readonly string[] TipsTouch =
        {
            "Maintiens Attaque : ton héros va au contact",
            "Nouvelle compétence : Menu > Compétences",
            "Touche Parler pour discuter",
            "Marche sur un objet tombé au sol pour le ramasser"
        };
        public static readonly string[] TipsKeys =
        {
            "Maintiens Espace : ton héros va au contact",
            "Nouvelle compétence : Échap > Compétences",
            "Appuie sur E pour parler",
            "Marche sur un objet tombé au sol pour le ramasser"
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

        /// Emplacement d'équipement qui reçoit ce type d'objet, ou -1 si ce n'est pas un équipement.
        public static int EquipSlot(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Tete: return EqTete;
                case ItemKind.Torse: return EqTorse;
                case ItemKind.Mains: return EqMains;
                case ItemKind.Arme: return EqArme;
                case ItemKind.Bijou: return EqBijou;
                case ItemKind.Pieds: return EqPieds;
                default: return -1;
            }
        }

        /// Bonus numéro « k » d'un objet (ordre de ItemStatNames) : attaque, défense, PV, PM, critique, déplacement,
        /// vitesse d'attaque, PV par coup, PM par coup, dégâts d'une compétence, réduction de recharge.
        public static float ItemStat(ItemDef d, int k)
        {
            if (d == null) return 0f;
            switch (k)
            {
                case 0: return d.atk;
                case 1: return d.def;
                case 2: return d.hp;
                case 3: return d.mp;
                case 4: return d.crit;
                case 5: return d.move;
                case 6: return d.aspd;
                case 7: return d.lifeHit;
                case 8: return d.manaHit;
                case 9: return d.skillDmg;
                case 10: return d.cdr;
                default: return 0f;
            }
        }

        /// Texte d'un bonus (ou d'un écart entre deux objets) : « +5 Attaque », « -2 Défense », « +3 % critique ».
        /// Les bonus marqués dans StatPercent sont des parts, affichées en pourcentage.
        public static string StatText(int k, float v)
        {
            k = Mathf.Clamp(k, 0, ItemStats - 1);
            string sign = v >= 0f ? "+" : "-";
            bool pct = StatPercent[k];
            int n = Mathf.RoundToInt(Mathf.Abs(v) * (pct ? 100f : 1f));
            return sign + n + (pct ? " % " : " ") + ItemStatNames[k];
        }

        public static QuestDef Quest(string id)
        {
            foreach (var q in Quests) if (q.id == id) return q;
            return null;
        }

        /// Catégorie normale d'un emplacement de la barre. L'emplacement doré accepte en plus une compétence
        /// ordinaire tant que le héros n'a aucun ultime (voir Actor.Accepts).
        public static SkillCat SlotCat(int slot)
        {
            switch (slot)
            {
                case SlotAttack: return SkillCat.Attaque;
                case SlotMove: return SkillCat.Mobilite;
                case SlotUlt: return SkillCat.Ultime;
                case SlotPassive: return SkillCat.Passif;
                default: return SkillCat.Competence;
            }
        }

        static SkillDef S(string id, string name, SkillCat cat, SkillKind kind, float mp, float cd, float power, string desc, string p5 = "", string p10 = "")
        {
            var s = new SkillDef { id = id, name = name, cat = cat, kind = kind, mp = mp, cooldown = cd, power = power, desc = desc, p5 = p5, p10 = p10, sfx = "comp_" + id, icon = "comp_" + id };
            switch (cat)
            {
                case SkillCat.Attaque: s.perLv = "+5 % de dégâts"; break;
                case SkillCat.Passif: s.perLv = ""; break;
                default: s.perLv = cd > 0f ? "+5 % d'effet, -2 % de recharge" : "+5 % d'effet"; break;
            }
            return s;
        }

        /// Attaque de base d'une classe : le coup (ou le tir) de toujours, qui rend maintenant des PM quand il touche.
        static SkillDef Basic(string id, string name, float pmHit, string desc, string p5, string p10)
        {
            var s = S(id, name, SkillCat.Attaque, SkillKind.Basic, 0, 0, 1f, desc, p5, p10);
            s.pmHit = pmHit;
            return s;
        }

        static SkillDef Ultimate(string id, string name, SkillKind kind, float cd, float power, string desc, string p5, string p10)
        {
            var s = S(id, name, SkillCat.Ultime, kind, 0, cd, power, desc, p5, p10);
            s.unlock = 5;
            return s;
        }

        /// Combo de mêlée : deux coups identiques (préparation, récupération, puissance, arc, élan) puis un
        /// troisième coup appuyé (les mêmes réglages, plus sa portée en plus). « cancel » : délai avant que la
        /// manette puisse couper la récupération.
        static HitDef[] Combo(float windup, float recover, float power, float arc, float lunge,
            float windup3, float recover3, float power3, float arc3, float reach3, float lunge3, float cancel)
        {
            return new[]
            {
                new HitDef { windup = windup, recover = recover, power = power, arc = arc, lunge = lunge, moveCancel = cancel },
                new HitDef { windup = windup, recover = recover, power = power, arc = arc, lunge = lunge, moveCancel = cancel },
                new HitDef { windup = windup3, recover = recover3, power = power3, arc = arc3, reachBonus = reach3, lunge = lunge3, moveCancel = cancel, heavy = true }
            };
        }

        /// Tir d'un tireur : un seul coup, sans combo. Il marche librement dès que le tir est parti.
        static HitDef[] Shot(float windup, float recover, float power)
        {
            return new[] { new HitDef { windup = windup, recover = recover, power = power, moveCancel = 0f } };
        }

        static Database()
        {
            BuildClasses();
            BuildMonsters();
            BuildItems();
            BuildNpcs();
            BuildQuests();
            BuildMaps();
            BuildLootData();            // bases d'objets générés, uniques, compétences à dégâts (Loot.cs)
        }

        static void BuildClasses()
        {
            // Esquive : la mobilité commune aux 6 classes. Roulade de 0,2 s pendant laquelle on ne prend aucun coup.
            var esquive = S("esquive", "Esquive", SkillCat.Mobilite, SkillKind.Dodge, 0, 1.6f, 1f,
                "Roulade rapide dans la direction de la manette : aucun coup ne porte pendant la roulade.",
                "2 charges", "+30 % de vitesse pendant 1 s après la roulade");
            esquive.duration = 0.2f;
            esquive.sfx = SfxDodge;

            // --- Barbare
            var taille = Basic("taille", "Taille", 3, "Coups de hache par trois : deux vifs, puis un grand coup qui repousse. Chaque coup qui touche rend des PM.",
                "Le 3e coup frappe sur 220° et 0,5 case plus loin", "+1 PM par coup");
            // Toupie : 0,9 s de rotation, 3 coups (un toutes les 0,3 s) à 0,6 x la puissance, en se déplaçant à 80 %.
            var tourbillon = S("tourbillon", "Tourbillon", SkillCat.Competence, SkillKind.Whirl, 8, 5, 1.4f,
                "Tourne sur lui-même en avançant : 3 coups sur tous les ennemis autour.",
                "4 coups au lieu de 3", "Aspire les ennemis à 3 cases au début");
            tourbillon.radius = 1.4f; tourbillon.duration = 0.9f;
            tourbillon.hits = 3; tourbillon.hitEvery = 0.3f; tourbillon.hitMult = 0.6f; tourbillon.moveMult = 0.8f;
            var cri = S("cri_guerre", "Cri de guerre", SkillCat.Competence, SkillKind.BuffAtk, 10, 18, 1f,
                "+25 % d'attaque pour le groupe pendant 10 s.",
                "Les ennemis à 3 cases reculent et leur attaque annoncée est annulée", "+15 % de vitesse au groupe pendant la durée");
            cri.duration = 10f;
            var rage = S("rage", "Rage", SkillCat.Passif, SkillKind.Passive, 0, 0, 1f,
                "Sous 50 % des PV : +15 % de dégâts.",
                "Seuil à 60 % des PV", "Sous le seuil, +15 % de vitesse d'attaque");
            rage.perLv = "+2 % de dégâts";
            // Bond : 3 charges (une toutes les 2,5 s), sans PM. 3,5 cases au plus, 0,3 s en l'air, puis onde de choc
            // de 1,6 case : 0,8 x l'attaque, ralentissement de 2 s, recul de 0,6 case.
            var bond = S("bond", "Bond", SkillCat.Mobilite, SkillKind.Leap, 0, 2.5f, 0.8f,
                "Bondit au cœur de la mêlée, 3 fois d'affilée, par-dessus les obstacles. L'atterrissage blesse et ralentit les ennemis autour.",
                "L'atterrissage étourdit 0,5 s", "4 charges");
            bond.charges = 3; bond.range = 3.5f; bond.duration = 0.3f; bond.radius = 1.6f; bond.slow = 2f; bond.knockback = 0.6f;
            bond.aimMin = 1.5f; bond.aimRange = 4f; bond.aimCone = 50f; bond.landGap = 0.7f; bond.minRange = 2f;
            // Colosse : 12 s de fureur. Les chiffres du bonus sont dans les constantes « Colosse… » plus haut.
            var colosse = Ultimate("colosse", "Colosse", SkillKind.SelfBuff, 75, 1f,
                "12 s de fureur : +50 % de dégâts, +25 % de vitesse d'attaque, et chaque coup rend 1,5 % des PV.",
                "Dure 15 s", "Au lancement, onde de choc qui étourdit 1 s");
            colosse.duration = 12f;
            Classes.Add(new ClassDef
            {
                id = "barbare", name = "Barbare", role = "Dégâts de zone, résistant", pitch = "Fonce dans la mêlée et frappe tout ce qui l'entoure. Simple et solide.", color = new Color(0.78f, 0.36f, 0.24f),
                hp = 130, mp = 30, atk = 13, def = 5, hpLv = 16, mpLv = 3, atkLv = 2.6f, defLv = 1.0f,
                range = 1.2f, interval = 1.0f, crit = 0.08f,
                combo = Combo(0.08f, 0.52f, 0.6f, 100f, 0.15f, 0.16f, 0.69f, 0.95f, 170f, 0.4f, 0.35f, 0.12f),
                skills = new[] { taille, bond, esquive, tourbillon, cri, colosse, rage },
                legacy = new[] { "tourbillon", "cri_guerre", "rage" },
                defaultBar = new[] { "taille", "bond", "tourbillon", "cri_guerre", "", "rage" }
            });

            // --- Templier
            var coupEcu = Basic("coup_ecu", "Coup d'écu", 2, "Deux coups d'épée, puis un coup d'écu qui repousse. Chaque coup qui touche rend des PM.",
                "Le 3e coup étourdit 0,5 s", "+1 PM par coup");
            var justice = S("coup_justice", "Coup de justice", SkillCat.Competence, SkillKind.MeleeSingle, 8, 6, 1.8f,
                "Coup puissant qui étourdit la cible.",
                "Étourdit aussi les ennemis à 1,5 case (0,8 s)", "+6 PM si la cible préparait une attaque");
            justice.range = 1.5f; justice.stun = 1.5f;
            var provoc = S("provocation", "Provocation", SkillCat.Competence, SkillKind.Taunt, 8, 12, 1f,
                "Force les ennemis proches à vous attaquer pendant 5 s.",
                "-20 % de dégâts subis pendant la durée", "Rayon de 6 cases");
            provoc.radius = 4f; provoc.duration = 5f;
            var priere = S("priere_lumiere", "Prière de lumière", SkillCat.Competence, SkillKind.Heal, 12, 9, 1.2f,
                "Soigne l'allié le plus blessé.",
                "Soigne aussi un 2e allié (50 %)", "Retire étourdissement et ralentissement");
            // Rempart : dôme posé autour du Templier. Chiffres dans les constantes « Rempart… ».
            var rempart = Ultimate("rempart_lumiere", "Rempart de lumière", SkillKind.Dome, 80, 1f,
                "Dôme de 3 cases pendant 8 s : les alliés dedans subissent -50 % de dégâts et sont soignés, les ennemis sont ralentis.",
                "Dure 10 s", "Au lancement, provoque tous les ennemis du dôme");
            rempart.radius = 3f; rempart.duration = 8f;
            Classes.Add(new ClassDef
            {
                id = "templier", name = "Templier", role = "Tank, protège le groupe", pitch = "Encaisse à la place des autres, étourdit, et soigne quand ça tourne mal.", color = new Color(0.86f, 0.78f, 0.45f),
                hp = 150, mp = 40, atk = 10, def = 8, hpLv = 18, mpLv = 4, atkLv = 2.0f, defLv = 1.5f,
                range = 1.1f, interval = 1.1f, crit = 0.05f,
                combo = Combo(0.09f, 0.56f, 0.6f, 100f, 0.15f, 0.18f, 0.72f, 0.9f, 150f, 0.3f, 0.35f, 0.12f),
                skills = new[] { coupEcu, esquive, justice, provoc, priere, rempart },
                legacy = new[] { "coup_justice", "provocation", "priere_lumiere" },
                defaultBar = new[] { "coup_ecu", "esquive", "coup_justice", "provocation", "priere_lumiere", "" }
            });

            // --- Voleur
            var lames = Basic("lames_jumelles", "Lames jumelles", 2, "Deux coups de dague éclair, puis une entaille appuyée. Chaque coup qui touche rend des PM.",
                "10 % de chances de frapper 2 fois", "+1 PM par coup");
            var doubleFrappe = S("double_frappe", "Double frappe", SkillCat.Competence, SkillKind.MeleeSingle, 7, 4, 2.2f,
                "Deux coups de dague en un instant.",
                "3e coup à 0,6 x l'attaque", "Un critique remet la recharge à zéro");
            doubleFrappe.range = 1.4f;
            // Pas de l'ombre : passé en mobilité en bêta 0.7 (avant : 9 PM, recharge 8 s).
            var pasOmbre = S("pas_ombre", "Pas de l'ombre", SkillCat.Mobilite, SkillKind.Dash, 5, 6, 1.5f,
                "Surgit dans le dos de la cible ; le coup suivant est critique. Sans cible : saut de 4 cases.",
                "2 charges", "Les monstres perdent la cible 1,5 s");
            pasOmbre.range = 6f;
            var critiques = S("coups_critiques", "Coups critiques", SkillCat.Passif, SkillKind.Passive, 0, 0, 1f,
                "+8 % de chances de critique.",
                "Chaque critique rend 1 PM", "Critique x2,0 au lieu de x1,8");
            critiques.perLv = "+1 % de critique";
            // Mille entailles : 3 s intouchable, 6 frappes critiques réparties sur les ennemis à 6 cases.
            var entailles = Ultimate("mille_entailles", "Mille entailles", SkillKind.MultiStrike, 70, 1.2f,
                "3 s intouchable : 6 frappes, toutes critiques, réparties sur les ennemis proches (la cible d'abord).",
                "8 frappes", "Recharge de 55 s");
            entailles.range = 6f; entailles.duration = 3f; entailles.hits = 6;
            Classes.Add(new ClassDef
            {
                id = "voleur", name = "Voleur", role = "Gros dégâts sur une cible", pitch = "Rapide mais fragile. Surgit dans le dos de l'ennemi et frappe fort.", color = new Color(0.55f, 0.42f, 0.72f),
                hp = 95, mp = 35, atk = 14, def = 4, hpLv = 11, mpLv = 3, atkLv = 3.0f, defLv = 0.8f,
                range = 1.0f, interval = 0.7f, crit = 0.15f,
                combo = Combo(0.05f, 0.35f, 0.6f, 90f, 0.10f, 0.10f, 0.50f, 0.9f, 140f, 0.3f, 0.40f, 0.08f),
                skills = new[] { lames, pasOmbre, esquive, doubleFrappe, entailles, critiques },
                legacy = new[] { "double_frappe", "pas_ombre", "coups_critiques" },
                defaultBar = new[] { "lames_jumelles", "pas_ombre", "double_frappe", "", "", "coups_critiques" }
            });

            // --- Chasseur de l'ombre
            var carreau = Basic("carreau", "Carreau", 2, "Tir d'arbalète. Chaque tir qui touche rend 2 PM.",
                "1 tir sur 4 traverse la cible", "+1 PM par tir");
            var tir = S("tir_perforant", "Tir perforant", SkillCat.Competence, SkillKind.Projectile, 7, 4, 1.6f,
                "Carreau qui blesse la cible et ses voisins.",
                "Traverse toute la ligne", "Ralentit 40 % pendant 1,5 s");
            tir.range = 6f; tir.radius = 1.0f;
            var faiblesse = S("faiblesse", "Faiblesse exposée", SkillCat.Competence, SkillKind.Debuff, 9, 12, 1f,
                "La cible subit +30 % de dégâts pendant 8 s.",
                "Touche aussi 2 voisins (2 cases)", "+40 % de dégâts subis");
            faiblesse.range = 6f; faiblesse.duration = 8f;
            var piege = S("piege", "Piège", SkillCat.Competence, SkillKind.Trap, 10, 10, 1.6f,
                "Pose un piège qui explose et étourdit.",
                "2 pièges posés en même temps", "Attire les ennemis à 3 cases avant d'exploser");
            piege.radius = 1.8f; piege.stun = 1.5f;
            // Tir de lanterne : 0,8 s de visée, puis un rayon de 12 cases. 9 x sur le premier ennemi, 5 x sur les suivants.
            var lanterne = Ultimate("tir_lanterne", "Tir de lanterne", SkillKind.LineShot, 70, 9f,
                "Vise 0,8 s puis tire un rayon de 12 cases : énormes dégâts sur le premier ennemi, gros dégâts et recul sur les suivants.",
                "Rayon 2 fois plus large", "Recharge de 55 s");
            lanterne.range = 12f; lanterne.width = 1f; lanterne.delay = 0.8f; lanterne.power2 = 5f;
            Classes.Add(new ClassDef
            {
                id = "chasseur", name = "Chasseur de l'ombre", role = "Distance, affaiblit l'ennemi", pitch = "Tire de loin, pose des pièges et rend sa proie vulnérable.", color = new Color(0.30f, 0.62f, 0.50f),
                hp = 100, mp = 40, atk = 12, def = 4, hpLv = 12, mpLv = 4, atkLv = 2.6f, defLv = 0.8f,
                range = 5f, interval = 1.1f, crit = 0.10f, ranged = true,
                combo = Shot(0.08f, 0.82f, 0.82f),
                skills = new[] { carreau, esquive, tir, piege, faiblesse, lanterne },
                legacy = new[] { "tir_perforant", "faiblesse", "piege" },
                defaultBar = new[] { "carreau", "esquive", "tir_perforant", "piege", "faiblesse", "" }
            });

            // --- Prêtre
            var trait = Basic("trait_lumineux", "Trait lumineux", 2, "Trait de lumière. Chaque tir qui touche rend 2 PM.",
                "Chaque tir soigne l'allié le plus blessé (20 % des dégâts)", "+1 PM par tir");
            var soin = S("soin", "Soin", SkillCat.Competence, SkillKind.Heal, 10, 5, 1.6f,
                "Soigne l'allié le plus blessé.",
                "Coûte 7 PM", "Soigne 2 alliés");
            var benediction = S("benediction", "Bénédiction", SkillCat.Competence, SkillKind.BuffCrit, 12, 20, 1f,
                "+20 % de critique pour le groupe pendant 15 s.",
                "+10 % de dégâts en plus", "Dure 20 s");
            benediction.duration = 15f;
            var lumiere = S("lumiere_sacree", "Lumière sacrée", SkillCat.Competence, SkillKind.Projectile, 8, 5, 1.6f,
                "Trait de lumière sur la cible.",
                "Traverse et touche 2 ennemis en ligne", "Soigne l'allié le plus blessé (30 % des dégâts)");
            lumiere.range = 6f;
            // Aube : tout le groupe à 100 % de PV, un héros tombé se relève avec 40 % de ses PV.
            var aube = Ultimate("aube", "Aube", SkillKind.HealAll, 90, 1f,
                "Soigne tout le groupe à 100 %, retire étourdissement et ralentissement, et relève un héros tombé (40 % de ses PV).",
                "Le groupe subit -30 % de dégâts pendant 5 s", "Recharge de 70 s");
            Classes.Add(new ClassDef
            {
                id = "pretre", name = "Prêtre", role = "Soins et bénédictions", pitch = "Garde le groupe debout : soins, bénédictions et traits de lumière.", color = new Color(0.85f, 0.85f, 0.95f),
                hp = 90, mp = 70, atk = 9, def = 3, hpLv = 10, mpLv = 7, atkLv = 1.8f, defLv = 0.7f,
                range = 4.5f, interval = 1.3f, crit = 0.05f, ranged = true, support = true,
                combo = Shot(0.12f, 0.98f, 0.85f),
                skills = new[] { trait, esquive, soin, lumiere, benediction, aube },
                legacy = new[] { "soin", "benediction", "lumiere_sacree" },
                defaultBar = new[] { "trait_lumineux", "esquive", "soin", "lumiere_sacree", "benediction", "" }
            });

            // --- Archimage
            var etincelle = Basic("etincelle", "Étincelle", 2, "Éclat de magie. Chaque tir qui touche rend 2 PM.",
                "15 % de chances de brûler la cible 3 s", "+1 PM par tir");
            var feu = S("boule_feu", "Boule de feu", SkillCat.Competence, SkillKind.Projectile, 9, 4, 1.8f,
                "Explose à l'impact.",
                "Laisse un sol brûlant pendant 2 s", "Rayon de 2,2 cases");
            feu.range = 6f; feu.radius = 1.5f;
            var givre = S("pluie_givre", "Pluie de givre", SkillCat.Competence, SkillKind.AreaAtTarget, 14, 9, 1.2f,
                "Zone de givre qui blesse et ralentit.",
                "Gèle 1 s les ennemis touchés 2 fois de suite", "Rayon de 3 cases");
            givre.range = 6f; givre.radius = 2.2f; givre.slow = 3f;
            var bouclier = S("bouclier_mana", "Bouclier de mana", SkillCat.Competence, SkillKind.Shield, 12, 14, 1.5f,
                "Absorbe les prochains dégâts.",
                "Quand il casse : onde qui blesse et repousse", "Protège aussi l'allié le plus proche (50 %)");
            // Chute d'étoile : cercle annoncé 1 s, impact de 10 x sur 3,5 cases, puis sol brûlant 4 s (0,5 x par seconde).
            var etoile = Ultimate("chute_etoile", "Chute d'étoile", SkillKind.Meteor, 75, 10f,
                "Une étoile tombe sur la cible après 1 s : énormes dégâts sur 3,5 cases, puis le sol brûle 4 s.",
                "Rayon de 4,5 cases", "Recharge de 60 s");
            etoile.range = 7f; etoile.radius = 3.5f; etoile.delay = 1f; etoile.dot = 0.5f; etoile.dotTime = 4f;
            Classes.Add(new ClassDef
            {
                id = "archimage", name = "Archimage", role = "Magie de zone", pitch = "Feu et givre sur toute une zone. Dévastateur, mais à protéger.", color = new Color(0.30f, 0.50f, 0.90f),
                hp = 80, mp = 80, atk = 13, def = 2, hpLv = 9, mpLv = 8, atkLv = 2.8f, defLv = 0.6f,
                range = 5f, interval = 1.3f, crit = 0.06f, ranged = true,
                combo = Shot(0.12f, 0.98f, 0.85f),
                skills = new[] { etincelle, esquive, feu, givre, bouclier, etoile },
                legacy = new[] { "boule_feu", "pluie_givre", "bouclier_mana" },
                defaultBar = new[] { "etincelle", "esquive", "boule_feu", "pluie_givre", "bouclier_mana", "" }
            });

            foreach (var c in Classes)
            {
                // Noms des bruitages d'attaque, préparés une fois pour toutes.
                c.sfxAttack = "attaque_" + c.id;
                c.sfxImpact = "impact_" + c.id;
                // Un son de départ par coup du combo, et la durée moyenne d'un coup (vitesse d'attaque affichée).
                if (c.combo == null || c.combo.Length == 0) c.combo = Shot(0.1f, Mathf.Max(0.1f, c.interval - 0.1f), 1f);
                c.sfxSwing = new string[c.combo.Length];
                float comboSum = 0f;
                for (int n = 0; n < c.combo.Length; n++)
                {
                    c.sfxSwing[n] = n == 0 ? c.sfxAttack : c.sfxAttack + "_" + (n + 1);
                    comboSum += c.combo[n].windup + c.combo[n].recover;
                }
                c.comboTime = comboSum / c.combo.Length;
                foreach (var s in c.skills) s.lockText = "Niveau " + s.unlock + " requis";
                // Choix du héros : 3 compétences à montrer. D'abord celles de la barre de départ, puis la mobilité
                // si elle est propre à la classe (le Bond, le Pas de l'ombre), puis le passif.
                var show = new List<SkillDef>();
                int[] order = { SlotSkill1, SlotSkill2, SlotUlt, SlotMove, SlotPassive };
                foreach (int slot in order)
                {
                    int i = c.Index(c.defaultBar[slot]);
                    if (i < 0 || show.Count >= 3) continue;
                    if (slot == SlotMove && c.skills[i].kind == SkillKind.Dodge) continue;
                    show.Add(c.skills[i]);
                }
                c.showcase = show.ToArray();
            }
        }

        static void BuildMonsters()
        {
            // Bêta 0.6 : les monstres ordinaires vivent en meutes (voir BuildMaps). Pour compenser le nombre :
            // PV -30 %, attaque -20 % (avant : loup 42 / 9, champignon 30 / 7, slime 55 / 8), et XP et or par tête
            // réduits pour garder le même total sur la zone (avant : XP 12 / 9 / 14, 18 monstres ; maintenant 23).
            Monsters["loup"] = new MonsterDef { id = "loup", level = 2, name = "Loup gris", color = new Color(0.50f, 0.52f, 0.58f), hp = 29, atk = 7.2f, def = 2, speed = 3.0f, aggro = 4.5f, xp = 9, goldMin = 1, goldMax = 4, windup = 0.3f, windBack = 1.6f, lunge = 0.9f, windSx = 1.08f, windSy = 0.92f, weight = 1f, matter = Feel.MatChair, death = DeathStyle.Projete };
            Monsters["champignon"] = new MonsterDef { id = "champignon", level = 1, name = "Champignon rôdeur", color = new Color(0.72f, 0.30f, 0.42f), hp = 21, atk = 5.6f, def = 1, speed = 1.8f, aggro = 3.5f, xp = 9, goldMin = 1, goldMax = 3, scale = 0.8f, windup = 0.35f, lunge = 0.3f, windSx = 1.1f, windSy = 0.85f, weight = 0.7f, matter = Feel.MatChampignon, squash = 1.2f, death = DeathStyle.Pouf };
            Monsters["slime"] = new MonsterDef { id = "slime", level = 3, name = "Slime de mousse", color = new Color(0.36f, 0.66f, 0.30f), hp = 38, atk = 6.4f, def = 4, speed = 1.6f, aggro = 3.5f, xp = 10, goldMin = 1, goldMax = 5, windup = 0.4f, lunge = 0.4f, windSx = 1.12f, windSy = 1.12f, windPulses = 2, weight = 1.4f, matter = Feel.MatGelee, squash = 1.6f, death = DeathStyle.Eclabousse };
            // Bêta 0.7 : 520 -> 8 000 PV. Avec les PM rendus par l'attaque de base, les compétences qui montent et
            // les ultimes, un groupe de 3 de niveau 6 fait environ 125 à 155 dégâts par seconde (70 % du temps passé
            // à frapper, calcul dans STUDIO.md) : le combat dure à peu près 55 à 65 s sur le papier, un peu plus avec
            // des compagnons qui ne lancent pas tout dès que c'est prêt. À 520 PV, il tombait en 5 s.
            Monsters["cerf"] = new MonsterDef { id = "cerf", level = 6, name = "Grand Cerf blanc", color = new Color(0.92f, 0.93f, 0.98f), hp = 8000, atk = 20, def = 6, speed = 3.2f, range = 1.5f, interval = 1.4f, aggro = 6f, xp = 220, goldMin = 60, goldMax = 90, boss = true, scale = 1.6f, phase2Msg = "Le Cerf se cabre !", weight = 0f, matter = Feel.MatOs, squash = 0.4f, flash = new Color(1f, 0.6f, 0.6f), flashAlpha = 0.7f, death = DeathStyle.Dissolution };
            // Noms des bruitages de chaque monstre, préparés une fois (replis dans Game : « mort_monstre », rien).
            foreach (var kv in Monsters)
            {
                kv.Value.sfxDeath = "mort_" + kv.Key;
                kv.Value.sfxAnnounce = "annonce_" + kv.Key;
            }
        }

        static void BuildItems()
        {
            Items["potion_soin"] = new ItemDef { id = "potion_soin", name = "Potion de soin", desc = "Rend 60 PV.", kind = ItemKind.Potion, price = 15, healHp = 60 };
            Items["potion_mana"] = new ItemDef { id = "potion_mana", name = "Potion de mana", desc = "Rend 40 PM.", kind = ItemKind.Potion, price = 20, healMp = 40 };
            Items["parchemin_portail"] = new ItemDef { id = "parchemin_portail", name = "Parchemin de portail", desc = "Ouvre un portail vers Brumeval. Le portail du village ramène ensuite là où tu l'as ouvert.", kind = ItemKind.Parchemin, price = 25 };
            // Bêta 0.9 : « baseLv » fait d'un objet une base d'objets générés (à partir de ce niveau d'objet), avec
            // « noun », « fem » et « plural » pour accorder les noms tirés. Les objets vendus à l'échoppe sont tous
            // communs ; le magique et le rare ne viennent que du butin. Rareté 3 = unique (objet fixe).
            // --- Arme
            Items["arme_fer"] = new ItemDef { id = "arme_fer", name = "Arme de fer", desc = "Simple et bien équilibrée.", kind = ItemKind.Arme, price = 90, atk = 5, baseLv = 1, noun = "Arme", fem = true };
            Items["arme_veilleur"] = new ItemDef { id = "arme_veilleur", name = "Arme de Veilleur", desc = "Gravée d'une lanterne.", kind = ItemKind.Arme, price = 0, atk = 9, rarity = 3 };
            // --- Torse
            Items["armure_cuir"] = new ItemDef { id = "armure_cuir", name = "Armure de cuir", desc = "Souple, cousue à Brumeval.", kind = ItemKind.Torse, price = 70, def = 4, baseLv = 1, noun = "Armure", fem = true };
            Items["armure_ecailles"] = new ItemDef { id = "armure_ecailles", name = "Cotte d'écailles", desc = "Forgée par Bram pour quelqu'un qui n'est jamais revenu.", kind = ItemKind.Torse, price = 0, def = 7, rarity = 1, baseLv = 4, noun = "Cotte", fem = true };
            Items["cotte_veilleur"] = new ItemDef { id = "cotte_veilleur", name = "Cotte du Dernier Veilleur", desc = "Les mailles sont froides, comme si la brume y dormait encore.", kind = ItemKind.Torse, price = 200, def = 10, hp = 30, mp = 10, rarity = 3, iconId = "armure_ecailles" };
            // --- Tête
            Items["capuche_cuir"] = new ItemDef { id = "capuche_cuir", name = "Capuche de cuir", desc = "Garde la brume hors des oreilles.", kind = ItemKind.Tete, price = 40, def = 2, baseLv = 1, noun = "Capuche", fem = true };
            Items["casque_fer"] = new ItemDef { id = "casque_fer", name = "Casque de fer", desc = "Lourd, mais il a déjà sauvé des têtes.", kind = ItemKind.Tete, price = 110, def = 4, hp = 10, baseLv = 3, noun = "Casque" };
            Items["heaume_veille"] = new ItemDef { id = "heaume_veille", name = "Heaume de la Longue Veille", desc = "Celui qui le porte ne cligne plus des yeux.", kind = ItemKind.Tete, price = 200, def = 6, hp = 25, cdr = 0.08f, rarity = 3, iconId = "casque_fer" };
            // --- Mains
            Items["gants_cuir"] = new ItemDef { id = "gants_cuir", name = "Gants de cuir", desc = "Une prise sûre, même sous la pluie.", kind = ItemKind.Mains, price = 35, def = 1, crit = 0.03f, baseLv = 1, noun = "Gants", plural = true };
            Items["gantelets_fer"] = new ItemDef { id = "gantelets_fer", name = "Gantelets de fer", desc = "Chaque coup pèse plus lourd.", kind = ItemKind.Mains, price = 100, def = 3, atk = 2, baseLv = 3, noun = "Gantelets", plural = true };
            Items["poigne_bram"] = new ItemDef { id = "poigne_bram", name = "Poigne de Bram", desc = "Bram jure qu'il ne l'a jamais forgée.", kind = ItemKind.Mains, price = 200, atk = 4, def = 3, aspd = 0.10f, rarity = 3, iconId = "gantelets_fer" };
            // --- Pieds
            Items["bottes_cuir"] = new ItemDef { id = "bottes_cuir", name = "Bottes de cuir", desc = "Légères : on marche plus vite.", kind = ItemKind.Pieds, price = 35, def = 1, move = 0.05f, baseLv = 1, noun = "Bottes", fem = true, plural = true };
            Items["bottes_ferrees"] = new ItemDef { id = "bottes_ferrees", name = "Bottes ferrées", desc = "Semelles cloutées, pour tenir bon.", kind = ItemKind.Pieds, price = 90, def = 3, baseLv = 3, noun = "Bottes ferrées", fem = true, plural = true };
            Items["semelles_brume"] = new ItemDef { id = "semelles_brume", name = "Semelles de brume", desc = "On n'entend plus ses propres pas.", kind = ItemKind.Pieds, price = 200, def = 3, move = 0.12f, cdr = 0.05f, rarity = 3, iconId = "bottes_cuir" };
            // --- Bijou
            Items["amulette_verre"] = new ItemDef { id = "amulette_verre", name = "Amulette de verre", desc = "Une perle soufflée à Brumeval, tiède au creux de la main.", kind = ItemKind.Bijou, price = 60, mp = 8, baseLv = 1, noun = "Amulette", fem = true, iconId = "amulette_brume" };
            Items["amulette_brume"] = new ItemDef { id = "amulette_brume", name = "Amulette de brume", desc = "Une goutte de brume prise dans le verre.", kind = ItemKind.Bijou, price = 250, mp = 20, crit = 0.05f, rarity = 3 };
            // --- Quête et objets clés
            Items["chapeau"] = new ItemDef { id = "chapeau", name = "Chapeau de champignon", desc = "Ingrédient pour Ysolde.", kind = ItemKind.Quest };
            Items["embleme"] = new ItemDef { id = "embleme", name = "Emblème d'éveil", desc = "Éveillera une compétence cachée (prochaine version).", kind = ItemKind.Key };

            // Textes et noms d'image préparés une fois pour toutes.
            foreach (var kv in Items)
            {
                var d = kv.Value;
                // Pas d'image à lui : il emprunte celle d'un autre objet (« iconId »).
                d.icon = "obj_" + (d.iconId.Length > 0 ? d.iconId : d.id);
                int slot = EquipSlot(d.kind);
                if (slot >= 0) d.typeName = EquipNames[slot];
                else if (d.kind == ItemKind.Quest) d.typeName = "Objet de quête";
                else if (d.kind == ItemKind.Key) d.typeName = "Objet clé";
                else d.typeName = "Consommable";
                for (int k = 0; k < ItemStats; k++)
                {
                    float v = ItemStat(d, k);
                    if (Mathf.Abs(v) < 0.0001f) continue;
                    string t = StatText(k, v);
                    d.stats += (d.statCount > 0 ? "\n" : "") + t;
                    d.statLine += (d.statCount > 0 ? "  ·  " : "") + t;
                    d.statCount++;
                }
            }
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
            var v = new MapDef { id = "brumeval", name = "Brumeval", level = 1, rows = MapBrumeval };
            v.exits['1'] = new ExitDef { map = "lisiere", spawn = '<' };
            v.npcs['a'] = "maelle"; v.npcs['i'] = "aubergiste"; v.npcs['m'] = "marchande"; v.npcs['b'] = "forgeron";
            v.npcs['p'] = "portails"; v.npcs['o'] = "orso"; v.npcs['e'] = "enfant"; v.npcs['f'] = "pecheur";
            Maps[v.id] = v;

            var l = new MapDef { id = "lisiere", name = "Lisière des Saules", level = 2, rows = MapLisiere };
            l.exits['1'] = new ExitDef { map = "brumeval", spawn = '>' };
            l.mobs['w'] = "loup"; l.mobs['c'] = "champignon"; l.mobs['s'] = "slime"; l.mobs['x'] = "cerf";
            // Meutes de 3 à 5 (23 monstres : 8 loups, 6 champignons, 9 slimes). Cases vérifiées praticables et
            // atteignables par tools/maps.py. Aucune à moins de 7 cases de l'arrivée ; les deux premières (coude
            // ouest du sentier, puis devant le tronc couché au nord) sont des trios de champignons, puis les loups
            // sur le sentier (sous la 2e lanterne, puis avant l'arène), les slimes à l'écart (pré de l'étang, sud
            // de l'arène). Le Cerf repère à 6 cases : seule la meute de slimes du sud est presque à sa portée.
            // Grilles recalées sur la peinture (19 déc.) : la 2e meute était dans les buissons du sud-ouest, la 3e
            // sur le tronc couché et le sapin, la 4e dans la falaise ; elles ont été replacées sur le sol peint.
            l.packs = new[]
            {
                new PackDef { mob = "champignon", cells = new[] { 8, 7, 9, 7, 9, 8 } },
                new PackDef { mob = "champignon", cells = new[] { 12, 4, 13, 4, 13, 3 } },
                new PackDef { mob = "loup", cells = new[] { 14, 7, 15, 7, 14, 8, 15, 8 } },
                new PackDef { mob = "loup", cells = new[] { 19, 9, 20, 9, 21, 9, 20, 10 } },
                new PackDef { mob = "slime", cells = new[] { 13, 11, 13, 12, 14, 12, 13, 13, 14, 13 } },
                new PackDef { mob = "slime", cells = new[] { 19, 14, 20, 14, 21, 14, 22, 14 } }
            };
            Maps[l.id] = l;
        }
    }
}

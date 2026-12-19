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
    // Bêta 0.14 : l'ancien « Bijou » se sépare en Amulette (1 emplacement) et Anneau (2 emplacements).
    public enum ItemKind { Potion, Arme, Torse, Quest, Key, Tete, Mains, Pieds, Amulette, Parchemin, Anneau }
    // « Do » : une action à répéter (rallumer 3 balises), comptée par Game.QuestEvent.
    public enum QuestType { Talk, Kill, Collect, Do }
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
        // Bêta 0.15d : de profil, le « passage » du cycle de marche est le profil immobile pieds joints
        // (heros_<classe>_profil.png) au lieu de la case de repos d'origine. Pour une classe dont la case de repos
        // de profil a déjà les jambes écartées (Barbare : 217 px entre les pieds, contre 90 pieds joints) : sinon
        // ses 4 temps sont 3 enjambées presque pareilles et il glisse. Il faut que le profil immobile tienne
        // l'arme comme les images de marche (vérifié pour le Barbare : hache à l'horizontale, fer devant).
        public bool profilPassage;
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

        // --- Marais (specs/marais.md § 9) : façon de se battre et attaques annoncées
        public int ai;                          // Database.AiMelee (défaut), AiRanged (tire de loin), AiKamikaze (fonce et explose)
        public int basic;                       // forme du coup de base : Database.Basic… (bond, ligne, tir lobé, projectile lent, cône)
        // Bêta 0.13 : textes de l'encyclopédie (remplis par BuildEncTexts, Encyclopedie.cs). « desc » : dès la
        // rencontre ; « hint » : indice tant qu'il n'est pas vaincu (« hintBy » : qui le dit) ; « lore » et
        // « tips » (une ligne par attaque) : notes de veille, une fois le monstre étudié.
        public string desc = "", hint = "", hintBy = "", lore = "";
        public string[] tips;
        public float keep;                      // tireur : distance à laquelle il se tient de sa cible (0 = il ne recule pas)
        public float shotLen = 2f;              // coup en ligne : longueur de la ligne
        public float shotDelay = 0.8f, shotRadius = 1.1f;      // tir lobé : temps de vol, rayon du cercle
        public float shotSpeed = 6f;            // projectile lent : cases par seconde
        public float slowTime, slowK = 0.7f, puddleTime;        // ralentissement à l'impact, flaque qui reste et ralentit
        public float hopAt, hopDist = 2f, hopEvery = 5f;        // saut en arrière quand un héros approche
        public float fuseTime = 1f, fuseRadius = 1.8f, fuseAllies = 0.5f;   // kamikaze : mèche, rayon, part des dégâts sur les autres monstres
        public float fuseStun;                  // durée de l'étourdissement de CE monstre quand un follet explose contre lui
        public int eliteShots = 1;              // nombre de lignes ou de projectiles quand le monstre est une élite
        public float eliteSpread = 20f;         // écart entre eux, en degrés
        public MobSkill basicSkill;             // coup de base en cône (Sonneur)
        public MobSkill[] skills;               // attaques spéciales, de la plus prioritaire à la moins prioritaire
        public int wakeX;                       // boss : il ne s'éveille que quand un héros passe cette colonne (0 = repérage normal)
        public float[] addsAt;                  // renforts : parts de PV sous lesquelles ils arrivent
        public string addsMob = "";
        public int addsCount = 2;
        public int[] addsCells;                 // cases d'arrivée (colonne, ligne)
        public string addsMsg = "";
        public float enrageAt, enrageSpeed = 1.2f;              // boss : enragé sous cette part de PV
        public string enrageMsg = "";
        public string sfxBasic = "", sfxImpact = "", sfxPhase2 = "", sfxWake = "";
        public string keyItem = "";             // objet clé donné à sa mort
        public string keyMsg = "";
        // Bêta 0.14 : boss seulement. Légendaire nommé qu'on ne trouve que sur lui (id d'objet, posé par
        // Database.Signature dans Aspects.cs) ; sa chance par victoire est Database.BossSignatureChance.
        public string signature = "";
        // --- Chapitre 1 (specs/chapitre1-equilibrage.md, chapitre1-textes.md § 10). Tous facultatifs : la valeur
        // par défaut ne change rien aux monstres d'avant.
        public int family;                      // famille du bestiaire : Database.FamFaune (0), FamEcho (1), FamChose (2)
        // Phrases des Échos (ids de Database.Phrases) : cri d'engagement, cri d'alerte, phase 2, résistance, chute, mouchage.
        public string echoCry = "", echoAlert = "", echoPhase2 = "", echoPhase3 = "", echoDeath = "", echoSnuff = "";
        public bool alertBasic;                 // le cri d'alerte part avant le coup de base (Cirier) ; sinon avant les attaques « alert »
        public bool wakeOnClear;                // boss absent de la carte tant que toutes ses meutes ne sont pas vaincues (Passeur)
        public char onlyFrom;                   // boss qui ne revient que si l'on arrive par cette case ('\0' = toujours) : l'Avaleuse
        public float resistAt, resistTime;      // résistance (Ancel) : sous cette part de PV, ou au bout de ce temps de combat
        public float signatureChance;           // chance de son légendaire propre (0 = Database.BossSignatureChance)
        public string crustText = "Carapace de vase";   // texte de la garde d'une élite « Enracinée »
        public string music = "", musicAlt = "";        // musique de son combat ("" = « boss ») et repli
        public string wakeMsg = "", deathMsg = "";      // messages à l'éveil et à la chute (boss)
        public string stirMsg = "";             // boss « wakeOnClear » : message quand la dernière meute tombe (l'étang bouillonne)
        public string refightMsg = "", refightEndMsg = ""; // combat refait (règle de la 0.14) : début et fin
        public string firstKillMsg = "", firstKillPhrase = "";  // première victoire seulement (lanterne du Cerf)
        public string phase2Fx = "";            // image posée sur la carte à la phase 2 (l'œil du mur), facultative
        public int[] phase2FxCell;              // sa case (colonne, ligne)

        // --- Réglages des boss (ignorés pour les monstres ordinaires)
        public float slamRadius = 2.4f, slamDelay = 0.9f, slamMult = 1.7f;                              // piétinement
        public float ring2Radius = 3.6f, ring2Delay = 0.6f, ring2Mult = 1.2f;                           // 2e anneau (phase 2)
        public float chargeDelay = 0.8f, chargeMult = 1.5f, chargeSpeed = 15f, chargeLength = 8f, chargeWidth = 1f;   // charge
        public float specialEvery = 6f, specialEveryP2 = 3.8f;                                          // rythme des attaques spéciales
        public float phase2At = 0.5f, phase2Speed = 1.2f;                                               // phase 2 sous ce ratio de PV
        public string phase2Msg = "";
    }

    /// Attaque spéciale annoncée d'un monstre du Marais : une zone rouge se remplit au sol pendant « delay »
    /// secondes, puis le coup tombe. Les formes : cône, anneau (avec un disque sûr au centre), invocation,
    /// ruée en ligne, plongée (un cercle suit le héros puis se fige), pluie de petits cercles.
    public class MobSkill
    {
        public int kind;                        // Database.Sk…
        public float every = 8f, everyP2;       // rythme (et rythme en phase 2, 0 = le même)
        public float first = 3f;                // délai avant la première fois, à partir de l'engagement
        public float delay = 1f;                // durée de l'annonce
        public float mult = 1f;                 // dégâts, en x l'attaque du monstre
        public float radius = 2f, inner;        // rayon (extérieur) ; rayon intérieur d'un anneau
        public float radius2, inner2, gap;      // second anneau, « gap » secondes après le premier (0 = pas de second)
        public float angle = 120f;              // ouverture d'un cône, en degrés
        public float length = 6f, width = 1.2f; // ruée en ligne
        public float reach, minReach;           // lancée seulement si la cible est entre ces distances (0 = toujours)
        public float stun, slow, slowK = 0.6f, knock;           // suites du coup sur un héros touché
        public int phase;                       // 0 = toujours, 1 = phase 1 seulement, 2 = phase 2 seulement
        public bool background;                 // se fait sans interrompre le monstre (lueurs relâchées par les bassins)
        public string summon = "";              // invocation : monstre appelé
        public int count = 2, max = 3;          // nombre par appel, nombre vivant au plus
        public int[] cells;                     // cases d'apparition (sinon : autour du monstre)
        public string sfx = "";
        public bool alert;                      // chapitre 1 : un Écho lance son cri d'alerte avant cette attaque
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
        public int rarity;                      // 0 commun, 1 magique, 2 rare, 3 légendaire (orange) : couleur du nom
        public bool fixedDrop;                  // butin d'un seul endroit (coffre, boss) : jamais tiré au hasard
        public string bossId = "";              // bêta 0.14 : légendaire propre à ce boss ("" = aucun), posé par Database.Signature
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
        // --- Bêta 0.11 : marchands (specs/equilibrage-0.11.md, Marchands.cs)
        public string forCls = "";              // arme réservée à une classe (id de ClassDef), "" = tout le monde
        public int plus;                        // amélioration de Bram : +1 à +5 sur les bonus de base
        public bool unid;                       // objet rare pas encore identifié : propriétés cachées, impossible à équiper
        public string trueName = "";            // objet généré : son vrai nom, sans le « +2 » ni le « non identifié »
        public int enchSlot = -1;               // numéro de la seule propriété qu'on peut encore ré-enchanter (-1 = aucune encore)
        public int enchCount;                   // nombre de ré-enchantements déjà payés (le prix monte)
        // Préparés une fois au démarrage (voir BuildItems), pour ne rien refabriquer à l'affichage.
        public string icon;                     // « obj_<id> » (Assets/Resources/Icons)
        public string typeName = "";            // « Tête », « Arme », « Consommable »…
        public string stats = "";               // bonus, un par ligne (fiche de l'objet)
        public string statLine = "";            // les mêmes sur une ligne (boutique)
        public int statCount;                   // nombre de bonus
        // --- Bêta 0.13 : légendaires (Aspects.cs). Un objet orange porte un aspect ; on retient sa qualité
        // (0 à 100), pas sa valeur : si un minimum ou un maximum change un jour, l'objet suit.
        public string aspectId = "";            // "" = aucun aspect
        public int aspectQ;                     // qualité de l'aspect, 0 à 100
        public float aspectVal;                 // valeur à cette qualité (préparée à la fabrication)
        public string aspectName = "";          // « Aspect du Vertige »
        public string aspectText = "";          // texte de l'aspect, valeur comprise
        public string aspectRange = "";         // fourchette « [0,8 – 1,4] »
        // Chapitre 1 : glyphes des Échos gravés sur l'objet (« ten kel »), montrés sur sa fiche avec leur sens s'il est connu.
        public string glyphs = "";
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
        // Marais : objet clé donné en acceptant, objet repris en rendant la quête.
        public string giveItem = "", takeItem = "";
        // Collecte : l'objet « target » tombe du monstre « dropMob » avec cette chance, droit dans le sac.
        public string dropMob = "";
        public float dropChance;
        // Étapes affichées dans le suivi : le texte de la première condition pas encore remplie (voir Game.Cond).
        public string[] stepConds, stepTexts;
        // --- Chapitre 1 (specs/chapitre1-textes.md § 5 et § 9)
        public string rewardItem2 = "";         // seconde récompense (la page 1 de Lison, l'Anneau de tourbe)
        public int rewardCount2 = 1;
        public string offerCond = "";           // proposée seulement si cette condition est remplie (Game.Cond)
        public string turnInCond = "";          // rendue seulement si cette condition est remplie
        public string dropMsg = "";             // collecte : message au premier objet tombé (sinon le compteur)
        public float dropElite;                 // collecte : chance quand le monstre tué est une élite nommée (0 = dropChance)
        public string teachWord = "";           // mot des Échos appris au rendu
        public string[] items;                  // « à faire » : progression = nombre de ces objets possédés (les pages d'Ancel)
        public int rewardWeaponLv;              // une arme rare identifiée de ce niveau, pour la classe du héros contrôlé (0 = non)
        public int rewardShards;                // fragments de récupération donnés au rendu
        public string[] readAfter;              // texte lu juste après le rendu (la page 1 du journal)
        public string readWho = "";
    }

    /// Réplique d'un PNJ dite une seule fois, quand une condition est remplie (« item:page_ancel »…).
    public class NpcTalk
    {
        public string cond = "", flag = "";
        public string[] lines;
        public string teachWord = "";           // chapitre 1 : mot des Échos appris à la fin de la réplique (s'il ne l'est pas déjà)
    }

    public class NpcDef
    {
        public string id, name, role = "";
        public Color color;
        public string[] lines;
        public string[] shop;                   // rôle « shop » : ce qu'il vend (ids d'objets)
        public string shopTitle = "";
        public NpcTalk[] extras;                // répliques dites une fois, sous condition
        // --- Bêta 0.11 : marchands
        public int[] services;                  // services proposés (Database.Sv…), null = aucun
        public int magicCount;                  // objets magiques en vitrine, retirés à chaque arrivée sur sa carte
        public int[] magicSlots;                // types de ces objets (Database.Eq…, de 0 à EquipTypes - 1), null = tous
        public int openTab;                     // onglet ouvert d'abord : 0 Acheter, 1 Vendre, 2 Services
        // Bêta 0.13 : encyclopédie. « title » : son métier en deux mots (« role » sert déjà au code), « desc » : une phrase.
        public string title = "", desc = "";
        public string encPic = "";              // « pnj_<id> », préparé une fois
    }

    public class ExitDef
    {
        public string map;
        public char spawn;
        // Sortie fermée tant que « cond » n'est pas remplie (voir Game.Cond) : ses cases et les cases « gate »
        // (colonne, ligne, par paires) se comportent comme un mur, couvert de brume. « lockMsg » s'affiche quand
        // le héros bute dessus, « openMsg » quand elle s'ouvre.
        public string cond = "", lockMsg = "", openMsg = "";
        public int[] gate;
    }

    /// Objet à toucher posé sur une carte (même bouton et même portée que « Parler ») : balise ou feu de veille
    /// à rallumer, coffre, page ou gravure à lire. Son état (allumé, ouvert, lu) est sauvegardé par un drapeau.
    public class PropDef
    {
        public string id, name = "", verb = "Examiner";
        public int kind;                        // Database.Prop…
        public string[] lines;                  // texte lu en le touchant
        public string item = "", item2 = "";    // contenu d'un coffre, objet ramassé avec une page
        public int count = 1, count2 = 1, gold;
        public string cond = "";                // n'apparaît que si la condition est remplie (coffre d'un boss)
        public string need = "", needMsg = "";  // objet qu'il faut avoir pour s'en servir
        public float heal;                      // part des PV et PM rendue au groupe
        public string quest = "";               // événement de quête déclenché (Game.QuestEvent)
        public string sfx = "";
        public bool blue;                       // lueur bleue (la lanterne du secret)
        public string flag = "";                // « prop_<id> », préparé une fois
        // --- Chapitre 1
        public string group = "";               // balise ou lanterne : groupe à rallumer en entier (Database.GroupNeed)
        public string altCond = "";             // texte en deux états : si cette condition est remplie, on lit « altLines »
        public string[] altLines;
        public string[] lines2;                 // relecture (déjà lu) : ces lignes à la place de « lines »
        public string words = "";               // mots des Échos appris à la première lecture (Pierre d'Écho), séparés par des espaces
        public string replayMap = "";           // lanterne qui fait refaire un combat : carte chargée après confirmation
        public string confirm = "";             // question posée avant (« Allumer la lanterne du Passeur ? … »)
    }

    /// Meute : des monstres du même type placés tout près les uns des autres. Ils passent à l'attaque ensemble.
    public class PackDef
    {
        public string mob;
        public int[] cells;         // cases des membres, par paires : colonne, ligne (ligne 0 = haut de la grille)
        // Chef d'élite fixé par le level-designer (le premier membre) : toujours là, avec ce trait et ce nom.
        public bool elite;
        public int trait;           // Database.Trait… (0 = tiré au hasard)
        public string eliteName = "";
        // Chapitre 1 : drapeau levé et message quand toute la meute est vaincue (la nuit bleue : « La place est dégagée. »).
        public string clearFlag = "", clearMsg = "";
    }

    public class MapDef
    {
        public string id, name;
        public string desc = "";                // une phrase pour l'encyclopédie (bêta 0.13)
        public string encPic = "";              // « carte_<id> », préparé une fois
        public int level = 1;                   // niveau de la zone : niveau minimal des objets qui y tombent
        public string[] rows;
        public char floor = '.';
        public Dictionary<char, ExitDef> exits = new Dictionary<char, ExitDef>();
        public Dictionary<char, string> npcs = new Dictionary<char, string>();
        public Dictionary<char, string> mobs = new Dictionary<char, string>();
        // Meutes de la zone. Quand il y en a, ce sont elles qui placent les monstres ordinaires : les lettres de
        // monstres de la grille ne servent plus qu'aux boss (la grille est générée, on n'y touche pas).
        public PackDef[] packs;
        // Objets à toucher : par lettre de la grille, ou par case quand deux objets partagent la même lettre.
        public Dictionary<char, string> props = new Dictionary<char, string>();
        public Dictionary<int, string> propCells = new Dictionary<int, string>();
        public string music = "", musicAlt = "";    // morceau de la zone ("" = l'id de la carte) et repli s'il manque
        public string ambience = "";                // boucle d'ambiance (Assets/Resources/Sfx)
        // Donjon : après une défaite, le groupe revient sur « restMap » si le drapeau « restFlag » est levé (feu de veille).
        public string restFlag = "", restMap = "";
        // Chapitre 1 : message à la première visite ; après une défaite au feu de cette même carte, les meutes déjà
        // vaincues ne reviennent pas (Salle de l'Œil : on ne relève que le boss).
        public string enterMsg = "";
        public bool keepCleared;

        public static int CellKey(int x, int row) { return x + row * 1000; }

        /// Pose l'objet « prop » sur la case (colonne, ligne), quelle que soit sa lettre dans la grille.
        public void PropAt(int x, int row, string prop) { propCells[CellKey(x, row)] = prop; }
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
        public static readonly Dictionary<string, PropDef> Props = new Dictionary<string, PropDef>();
        // Cabane d'Oriane, à l'entrée du Marais : de quoi tenir avant le donjon.
        public static readonly string[] ShopOriane = { "potion_soin", "potion_soin_grande", "potion_mana", "potion_mana_grande", "parchemin_portail", "parchemin_identification" };

        // --- Marais : façons de se battre, formes du coup de base, attaques spéciales, objets à toucher
        public const int AiMelee = 0, AiRanged = 1, AiKamikaze = 2;
        public const int BasicBite = 0, BasicLine = 1, BasicLob = 2, BasicBolt = 3, BasicCone = 4;
        // Chapitre 1 : SkSnuff = mouchage d'Ancel (il souffle le brasier allumé le plus proche de lui).
        public const int SkCone = 0, SkRing = 1, SkSummon = 2, SkRush = 3, SkDive = 4, SkRain = 5, SkSnuff = 6;
        // Chapitre 1 : PropBrazier = brasier de la Salle de l'Œil (allumé à chaque chargement, jamais sauvegardé),
        // PropEcho = Pierre d'Écho (apprend des mots), PropReplay = lanterne qui fait refaire un combat (Passeur).
        public const int PropBeacon = 0, PropFire = 1, PropChest = 2, PropNote = 3, PropBrazier = 4, PropEcho = 5, PropReplay = 6;
        public const string FlagBeacons = "balises";        // les 3 balises du Marais sont allumées
        public const int BeaconsNeeded = 3;
        // Groupes de balises et de lanternes à rallumer en entier (PropDef.group) : drapeau levé -> nombre voulu.
        public const string FlagLanterns = "lanternes_galerie";     // les 4 lanternes de Veilleurs de la Galerie
        public static readonly Dictionary<string, int> GroupNeed = new Dictionary<string, int> { { FlagBeacons, BeaconsNeeded }, { FlagLanterns, 4 } };
        // --- Chapitre 1 : réglages des combats (specs/chapitre1-equilibrage.md § 6 et § 12)
        public const int FamFaune = 0, FamEcho = 1, FamChose = 2;
        public static readonly string[] FamilyNames = { "Faune troublée", "Écho", "Chose de brume" };
        public static readonly string[] FamilyPlural = { "Faune troublée", "Échos", "Choses de brume" };
        public const float BrazierBonus = 0.15f;            // Ancel subit +15 % de dégâts par brasier allumé
        public const float DarkHaste = 1.25f;               // noir complet : ses attaques reviennent 25 % plus vite
        public const float ResistHesitate = 2f;             // résistance : il hésite 2 s…
        public const int ResistEvery = 3;                   // …une attaque spéciale sur trois
        public const float BrazierRange = 1.2f;             // en plein combat, le gros bouton devient « Allumer » à 1,2 case d'un brasier éteint
        public const int SignatureGuard = 8;                // la 8e victoire de suite sans son légendaire propre le donne
        public const float ReplayWake = 3f;                 // combat refait : le Passeur sort de l'étang 3 s après l'arrivée
        public const string ResistMsg = "Le Veilleur résiste !";            // phase 3 (décision : nom affiché du boss)
        public const string RelightMsg = "Les brasiers se rallument seuls.";
        public const string SfxResist = "ancel_phase3";
        public const string NightMap = "brumeval_nuit";     // le village pendant la nuit bleue
        public const string FlagBlueLight = "phare_bleu";   // la flamme mère est revenue bleue (rendu de « Ce que boit la brume »)
        public const string FlagDawn = "aube_nuit";         // la nuit bleue est finie (Passeur vaincu, berceuse chantée)
        public const string FlagLullaby = "berceuse";       // la berceuse de Maëlle a été entendue (Carnet des Échos)
        public const string FlagReveal = "revelation";      // la scène d'Ancel a été jouée (Carnet, lanterne d'Ancel)
        public const string SfxAlarm = "alarme_village", SfxBrazierOut = "brasier_eteint", SfxSealDoor = "porte_sceau";
        public const string SfxBlueLight = "phare_bleu", SfxGoldLight = "phare_dore", SfxPagePick = "page_ramassee";
        public const float CrustTime = 3f, CrustGuard = 0.5f;       // Grand Tourbier : carapace de vase à chaque quart de PV perdu
        public const float SkillGap = 1.4f;                 // un monstre laisse ce temps entre deux attaques spéciales
        public const float AddsBubble = 1.5f;               // l'eau bouillonne avant l'arrivée des renforts
        public const float DiveSink = 0.3f;                 // plongée : temps pour s'enfoncer avant que le cercle apparaisse
        public const float TooHeavy = 2.5f;                 // à partir de ce poids, le Bond ne repousse plus
        public const float AmbienceVolume = 0.35f;
        public const string LighthouseNpc = "orso";         // le phare se rallume au-dessus de lui à la fin de la démo
        public const string SfxMistLift = "brume_levee", SfxChest = "coffre", SfxBeacon = "balise_allumee";
        // Bêta 0.11 : un marchand par métier, comme dans les jeux du genre. Ysolde garde le bric-à-brac (et rachète
        // tout) ; les armes sont chez Bram, les armures chez Solenn, les bijoux chez Aubin, les fioles et les
        // parchemins chez Mahaut. Le Colporteur ne vend que des sacs fermés (voir Marchands.cs).
        public static readonly string[] Shop = { "potion_soin", "arme_fer" };
        public static readonly string[] ShopBram = { "hache_fer", "epee_fer", "dagues_fer", "arbalete_fer", "baton_frene", "baguette_sorbier" };
        public static readonly string[] ShopArmure = { "armure_cuir", "capuche_cuir", "casque_fer", "gants_cuir", "gantelets_fer", "bottes_cuir", "bottes_ferrees" };
        public static readonly string[] ShopJoaillier = { "anneau_cuivre", "amulette_verre", "parchemin_identification" };
        public static readonly string[] ShopApothicaire = { "potion_soin", "potion_soin_grande", "potion_mana", "potion_mana_grande", "parchemin_portail", "parchemin_identification" };
        public static readonly string[] ShopNone = { };
        // Butin fixe des monstres : consommables et butin propre à un monstre. Chaque ligne est tirée à part, et
        // l'objet tombe au sol. L'équipement, lui, est généré (bêta 0.9 : voir Loot.cs, DropItemChance et RollItem).
        // Bêta 0.14 : l'Amulette de brume n'est plus ici. C'est le légendaire propre au Cerf (MonsterDef.signature,
        // chance Database.BossSignatureChance, voir Aspects.cs).
        public static readonly LootDef[] Loot =
        {
            new LootDef { item = "potion_soin", chance = 0.06f },
            new LootDef { item = "parchemin_portail", chance = 0.03f },
            new LootDef { mob = "sonneur", item = "battant_sonneur", chance = 0.5f }
        };

        // --- Équipement. Bêta 0.14 : 8 emplacements par héros (2 anneaux et 1 amulette à la place du « Bijou »).
        // Les 6 premiers numéros n'ont pas bougé (les anciennes sauvegardes les retiennent dans cet ordre) :
        // l'ancien Bijou (4) est l'Amulette, les deux Anneaux sont ajoutés à la fin.
        // Deux notions à ne pas confondre :
        //  - le TYPE d'un objet (EquipSlot(kind), de 0 à EquipTypes - 1) : tête… pieds, anneau. C'est lui qui
        //    range les tables par type (propriétés, aspects, sacs du Colporteur, vitrines) ;
        //  - l'EMPLACEMENT porté (de 0 à EquipSlots - 1) : un anneau (type EqAnneau) va en EqAnneau ou en EqAnneau2.
        public const int EqTete = 0, EqTorse = 1, EqMains = 2, EqArme = 3, EqAmulette = 4, EqPieds = 5, EqAnneau = 6, EqAnneau2 = 7;
        public const int EquipSlots = 8, EquipTypes = 7;
        public static readonly string[] EquipNames = { "Tête", "Torse", "Mains", "Arme", "Amulette", "Pieds", "Anneau 1", "Anneau 2" };
        public static readonly string[] EquipTypeNames = { "Tête", "Torse", "Mains", "Arme", "Amulette", "Pieds", "Anneau" };
        // Silhouettes des cases vides (Assets/Resources/UI), par emplacement. « sil_amulette » et « sil_anneau »
        // sont facultatives : tant qu'elles manquent, l'ancienne « sil_bijou » sert pour les trois (voir EquipSilAlt).
        public static readonly string[] EquipSil = { "sil_tete", "sil_torse", "sil_mains", "sil_arme", "sil_amulette", "sil_pieds", "sil_anneau", "sil_anneau" };
        public const string EquipSilAlt = "sil_bijou";
        public static readonly string[] RarityNames = { "Commun", "Magique", "Rare", "Légendaire" };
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
        public const float PortalCastTime = 1.5f;           // incantation : le héros reste sur place, un coup reçu l'interrompt
        // Bêta 0.11 : la manette qui dérive n'annule plus rien. Le héros est retenu sur place pendant l'incantation ;
        // il faut pousser franchement la manette (à plus de la moitié) pendant un court instant pour l'annuler.
        public const float PortalCastMove = 0.8f;           // déplacement subi toléré (recul d'un coup esquivé, poussée), en cases
        public const float PortalCancelPush = 0.5f;         // poussée de la manette qui compte comme « je veux partir »
        public const float PortalCancelHold = 0.3f;         // …si elle dure au moins ce temps
        public const float PortalFxEvery = 0.3f;            // une onde violette au sol à ce rythme pendant l'incantation
        // Un boss n'empêche le portail que s'il se bat vraiment : à moins de 9 cases du héros contrôlé, ou touché
        // il y a moins de 8 s. (Avant : dès qu'il avait une cible, même à l'autre bout de la carte.)
        public const float BossFightRange = 9f, BossFightMemory = 8f;
        public const string SfxPortalCast = "portail_incantation";      // bruitage attendu (repli : « ui »)
        public const float PortalEnter = 0.6f;              // on entre dans le portail en marchant à moins de 0,6 case
        public const float PortalArm = 0.9f;                // …après s'en être éloigné d'au moins 0,9 case une première fois
        public const float PortalTouch = 3f;                // ou en le touchant, à moins de 3 cases
        public const string SfxPortal = "portail";          // bruitage attendu (repli : « quete »)
        public const string PortalRefused = "Impossible pendant un combat de boss";
        // Bêta 0.14 : une carte se repeuple quand on y revient. En revenant par le portail, on reparaît là où on
        // l'avait ouvert, souvent au milieu d'une meute qu'on venait de vaincre (ou devant le boss) : les
        // monstres placés à moins de 7 cases de ce point ne reviennent pas pour cette visite.
        public const float PortalSafeRange = 7f;

        // --- Chapitre en cours et textes d'habillage
        public const string Version = "Bêta 0.15f";
        public const string GameTitle = "Les Veilleurs de Brumeval";
        public const string GameSubtitle = "Quand la lanterne s'éteint, quelque chose remonte de la crypte.";
        public const string ChapterLabel = "Chapitre 1";
        public const string ChapterName = "La lanterne éteinte";
        // Chapitre 1 complet : la fin est « Rallumer la Veille » (le phare redevient doré, une lumière bleue répond
        // au nord). « Ce que boit la brume » ne finit plus le jeu : elle lève le drapeau du phare bleu.
        public const string ChapterEndQuest = "q_rallumer";
        public const string EndTitle = "Fin du chapitre 1";
        public const string EndCardBig = "La lanterne éteinte";
        public const string EndCard2Small = "À suivre", EndCard2Big = "Chapitre 2 : Les Feux du Nord";
        public const string ChapterTeaser = "Le phare de Brumeval brûle de nouveau, doré et chaud.\nTrès loin au nord, une autre lumière lui a répondu. Bleue.";
        public const string EndPicture = "fin_chapitre1";   // illustration de l'écran de fin (Sprites), facultative
        public const float EndCardTime = 4f;
        public const float ChapterCardTime = 1.8f;            // carton bref : on veut jouer
        // Bêta 0.15c : quête de chasse finie (« Retourne voir Maëlle »), et rappel quand on bute sur une sortie
        // fermée par une quête (brume de la Lisière) : ce qu'il manque pour passer.
        public const float QuestDoneMsgLife = 6f;
        public const float GateHintLife = 5f;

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
        // Chapitre 1 : premier glyphe vu, premier mot appris, première Pierre d'Écho, premier combat contre le Veilleur.
        public const int TipAttack = 0, TipSkill = 1, TipTalk = 2, TipLoot = 3, TipGlyph = 4, TipWord = 5, TipStone = 6, TipBrazier = 7;
        public const string TipUnid = "Objet non identifié : Aubin le joaillier le révèle, ou un parchemin d'identification";
        public static readonly string[] TipIds = { "attaque", "competence", "parler", "butin", "glyphe", "mot", "pierre_echo", "brasiers" };
        public static readonly string[] TipsTouch =
        {
            "Maintiens Attaque : ton héros va au contact",
            "Nouvelle compétence : icône Compétences, en haut à droite",
            "Touche Parler pour discuter",
            "Objet au sol : hors combat, le bouton Attaque devient Ramasser. L'or se ramasse tout seul",
            "Les Échos parlent en signes de lumière. Chaque mot appris s'affichera sous son signe.",
            "Mot appris. Retrouve-le dans le Carnet des Échos, onglet Quêtes.",
            "Une Pierre d'Écho : le même texte, en signes et en lettres. Il y en a d'autres.",
            "Chaque brasier allumé l'affaiblit. Rallume ceux qu'il souffle : le bouton devient « Allumer » tout près."
        };
        public static readonly string[] TipsKeys =
        {
            "Maintiens Espace : ton héros va au contact",
            "Nouvelle compétence : touche K",
            "Appuie sur E pour parler",
            "Objet au sol : appuie sur E (ou Espace hors combat) pour le ramasser. L'or se ramasse tout seul",
            "Les Échos parlent en signes de lumière. Chaque mot appris s'affichera sous son signe.",
            "Mot appris. Retrouve-le dans le Carnet des Échos, onglet Quêtes.",
            "Une Pierre d'Écho : le même texte, en signes et en lettres. Il y en a d'autres.",
            "Chaque brasier allumé l'affaiblit. Rallume ceux qu'il souffle : E (ou Espace) tout près d'un brasier éteint."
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

        /// Type d'équipement de cet objet (de 0 à EquipTypes - 1), ou -1 si ce n'est pas un équipement. C'est
        /// aussi son premier emplacement porté : un anneau renvoie EqAnneau, et peut aller en plus en EqAnneau2
        /// (voir SlotTakes, et Game.EquipTarget pour choisir entre les deux).
        public static int EquipSlot(ItemKind k)
        {
            switch (k)
            {
                case ItemKind.Tete: return EqTete;
                case ItemKind.Torse: return EqTorse;
                case ItemKind.Mains: return EqMains;
                case ItemKind.Arme: return EqArme;
                case ItemKind.Amulette: return EqAmulette;
                case ItemKind.Pieds: return EqPieds;
                case ItemKind.Anneau: return EqAnneau;
                default: return -1;
            }
        }

        /// Vrai si l'emplacement porté « slot » accepte un objet de ce type (les deux emplacements d'anneau
        /// acceptent tous les deux un anneau).
        public static bool SlotTakes(int slot, ItemKind k)
        {
            int type = EquipSlot(k);
            if (type < 0) return false;
            return slot == type || (type == EqAnneau && slot == EqAnneau2);
        }

        /// Type d'objet que reçoit l'emplacement porté « slot » (EqAnneau pour les deux anneaux).
        public static int SlotType(int slot)
        {
            return slot == EqAnneau2 ? EqAnneau : slot;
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
            BuildProps();
            BuildMaps();
            BuildLootData();            // bases d'objets générés, uniques, compétences à dégâts (Loot.cs)
            BuildAspects();             // bêta 0.13 : les 32 aspects, légendaires nommés (Aspects.cs) ; chapitre 1 : 34
            BuildLangue();              // chapitre 1 : les 40 mots et les phrases des Échos (Langue.cs)
            BuildEncyclopedia();        // bêta 0.13 : textes et index de l'encyclopédie (Encyclopedie.cs)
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
                range = 1.2f, interval = 1.0f, crit = 0.08f, profilPassage = true,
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
                range = 5f, interval = 1.3f, crit = 0.06f, ranged = true, profilPassage = true,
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
            // Bêta 0.11 (retour iPhone : « le boss est trop dur pour un début ») : 8 000 -> 3 200 PV, attaque 20 -> 16,
            // niveau 6 -> 5. Visé : un groupe de 2 héros de niveau 4-5 équipé chez les marchands, 60 à 90 s de combat.
            // Ses coups de base grignotent ; ce sont les attaques annoncées qui tuent si on reste dedans
            // (piétinement et charge x 2,2, second anneau x 1,6). Calculs : specs/equilibrage-0.11.md.
            Monsters["cerf"] = new MonsterDef
            {
                id = "cerf", level = 5, name = "Grand Cerf blanc", color = new Color(0.92f, 0.93f, 0.98f), hp = 3200, atk = 16, def = 5, speed = 3.2f, range = 1.5f, interval = 1.4f, aggro = 6f, xp = 220, goldMin = 60, goldMax = 90, boss = true, scale = 1.6f,
                slamMult = 2.2f, chargeMult = 2.2f, ring2Mult = 1.6f,
                phase2Msg = "Le Cerf se cabre !", weight = 0f, matter = Feel.MatOs, squash = 0.4f, flash = new Color(1f, 0.6f, 0.6f), flashAlpha = 0.7f, death = DeathStyle.Dissolution
            };
            // --- Marais des Lanternes (specs/marais.md § 9). Héros attendus : niveaux 6 à 8.
            // Bêta 0.11 : attaques relevées (échassier 13 -> 22, crapaud 12 -> 20, follet 30 -> 42, tourbier 18 -> 28,
            // lanternier 11 -> 19, Sonneur 22 -> 30, Avaleuse 26 -> 34). Avec la défense d'un héros équipé (0,6 point
            // de dégât retiré par point de défense), les anciens chiffres ne faisaient plus que 1 ou 2 dégâts par coup.
            // L'Avaleuse passe de 11 000 à 8 500 PV (environ 100 s à deux héros, 70 s à trois).
            // Échassier pâle : mêlée rapide. Il replie le cou (fine ligne rouge de 2 cases), puis pique en ligne.
            Monsters["echassier"] = new MonsterDef
            {
                id = "echassier", level = 6, name = "Échassier pâle", color = new Color(0.78f, 0.80f, 0.84f), hp = 95, atk = 22, def = 4, speed = 3.4f, range = 1.6f, interval = 1.3f, aggro = 4.5f, xp = 22, goldMin = 3, goldMax = 7, scale = 1f,
                basic = BasicLine, windup = 0.45f, shotLen = 2f, lunge = 0.8f, windSx = 0.94f, windSy = 1.08f, eliteShots = 2, eliteSpread = 20f,
                weight = 0.9f, matter = Feel.MatOs, death = DeathStyle.Projete, sfxBasic = "echassier_bec"
            };
            // Crapaud-falot : tireur. Il crache une boule de vase en cloche (cercle rouge), qui ralentit et laisse
            // une flaque ; il bondit en arrière quand on l'approche.
            Monsters["crapaud"] = new MonsterDef
            {
                id = "crapaud", level = 6, name = "Crapaud-falot", color = new Color(0.45f, 0.50f, 0.30f), hp = 75, atk = 20, def = 3, speed = 1.4f, range = 5.5f, interval = 2.2f, aggro = 6f, xp = 24, goldMin = 3, goldMax = 8, scale = 0.9f,
                ai = AiRanged, basic = BasicLob, windup = 0.6f, shotDelay = 0.8f, shotRadius = 1.1f, slowTime = 2f, slowK = 0.7f, puddleTime = 3f,
                hopAt = 2f, hopDist = 2f, hopEvery = 5f, windSx = 1.15f, windSy = 1.1f,
                weight = 1.2f, matter = Feel.MatGelee, squash = 1.3f, death = DeathStyle.Eclabousse, sfxBasic = "crapaud_crachat", sfxImpact = "crapaud_impact"
            };
            // Follet de tourbe : kamikaze. À 1,2 case il s'arrête, gonfle 1 s (anneau rouge de 1,8 case) et explose :
            // dégâts aux héros, et la moitié aux autres monstres. Tué avant : il s'éteint sans exploser.
            Monsters["follet"] = new MonsterDef
            {
                id = "follet", level = 6, name = "Follet de tourbe", color = new Color(0.45f, 0.95f, 0.85f), hp = 24, atk = 42, def = 0, speed = 3.9f, range = 1.2f, aggro = 5.5f, xp = 8, goldMin = 0, goldMax = 2, scale = 0.7f,
                ai = AiKamikaze, fuseTime = 1f, fuseRadius = 1.8f, fuseAllies = 0.5f,
                weight = 0.6f, matter = Feel.MatBrume, death = DeathStyle.Pouf, sfxBasic = "follet_gonfle", sfxImpact = "follet_explosion"
            };
            // Tourbier : tank lent. Poing annoncé, et toutes les 7 s un écrasement en cône qui repousse.
            Monsters["tourbier"] = new MonsterDef
            {
                id = "tourbier", level = 7, name = "Tourbier", color = new Color(0.36f, 0.28f, 0.20f), hp = 320, atk = 28, def = 9, speed = 1.3f, range = 1.4f, interval = 1.6f, aggro = 4f, xp = 55, goldMin = 8, goldMax = 15, scale = 1.25f,
                windup = 0.4f, lunge = 0.25f, windSx = 1.08f, windSy = 0.92f,
                skills = new[] { new MobSkill { kind = SkCone, every = 7f, first = 3f, delay = 1f, radius = 2.6f, angle = 120f, mult = 1.8f, knock = 1.5f, reach = 2.3f, sfx = "tourbier_ecrasement" } },
                weight = 3f, matter = Feel.MatTourbe, squash = 0.6f, death = DeathStyle.Pouf
            };
            // Lanternier noyé : invocateur. Il reste à 4 cases, tire une lueur lente qu'on peut éviter, et appelle
            // des follets toutes les 10 s (cercle violet). Ses follets s'éteignent quand il meurt.
            Monsters["lanternier"] = new MonsterDef
            {
                id = "lanternier", level = 7, name = "Lanternier noyé", color = new Color(0.55f, 0.45f, 0.75f), hp = 130, atk = 19, def = 4, speed = 2f, range = 5f, interval = 2.4f, aggro = 6f, xp = 40, goldMin = 6, goldMax = 12, scale = 1.05f,
                ai = AiRanged, keep = 4f, basic = BasicBolt, windup = 0.5f, shotSpeed = 6f, eliteShots = 3, eliteSpread = 18f, windSx = 1.05f, windSy = 0.96f,
                skills = new[] { new MobSkill { kind = SkSummon, every = 10f, first = 4f, delay = 1.2f, summon = "follet", count = 2, max = 3, sfx = "lanternier_invocation" } },
                weight = 1.1f, matter = Feel.MatOs, death = DeathStyle.Fondu
            };
            // Le Sonneur noyé (mini-boss de la chapelle) : volée de cloche en cône, glas en anneau dont on se
            // protège en se collant à lui (disque bleu). Sous 50 % : double glas, et des noyés remontent des canaux.
            Monsters["sonneur"] = new MonsterDef
            {
                id = "sonneur", level = 8, name = "Le Sonneur noyé", color = new Color(0.50f, 0.60f, 0.70f), hp = 5200, atk = 30, def = 7, speed = 2.3f, range = 1.8f, interval = 2.6f, aggro = 6f, xp = 260, goldMin = 70, goldMax = 100, boss = true, scale = 1.7f,
                basic = BasicCone,
                basicSkill = new MobSkill { kind = SkCone, delay = 0.8f, radius = 2.8f, angle = 140f, mult = 1.6f, knock = 1f, sfx = "sonneur_volee" },
                skills = new[]
                {
                    new MobSkill { kind = SkRing, phase = 1, every = 9f, first = 5f, delay = 1.2f, inner = 1.8f, radius = 5.5f, mult = 1.4f, stun = 1f, sfx = "sonneur_glas" },
                    new MobSkill { kind = SkRing, phase = 2, every = 9f, first = 2f, delay = 1.2f, inner = 1.8f, radius = 4f, inner2 = 4f, radius2 = 7f, gap = 0.8f, mult = 1.4f, stun = 1f, sfx = "sonneur_glas" }
                },
                phase2At = 0.5f, phase2Speed = 1.25f, phase2Msg = "La cloche se fend !", sfxPhase2 = "sonneur_cloche_brisee",
                addsAt = new[] { 0.5f, 0.25f }, addsMob = "echassier", addsCount = 2, addsCells = new[] { 3, 5, 28, 5 }, addsMsg = "Les noyés remontent des canaux !",
                weight = 0f, matter = Feel.MatChair, squash = 0.4f, death = DeathStyle.Dissolution
            };
            // L'Avaleuse de lueurs (boss du Puits) : morsure, ruée en ligne, souffle en cône qui ralentit, plongée
            // (un cercle suit le héros contrôlé puis se fige : il suffit de bouger après). Sous 50 % : pluie de
            // lueurs, follets relâchés par les bassins (en faire exploser un contre elle l'étourdit), puis enragée.
            Monsters["avaleuse"] = new MonsterDef
            {
                id = "avaleuse", level = 9, name = "L'Avaleuse de lueurs", fem = true, color = new Color(0.85f, 0.88f, 0.98f), hp = 8500, atk = 34, def = 8, speed = 2.8f, range = 2f, interval = 1.5f, aggro = 20f, xp = 450, goldMin = 120, goldMax = 160, boss = true, scale = 1.9f,
                windup = 0.5f, lunge = 0.6f, windSx = 1.06f, windSy = 0.94f, wakeX = 14, fuseStun = 2f,
                skills = new[]
                {
                    new MobSkill { kind = SkDive, every = 14f, everyP2 = 10f, first = 8f, delay = 1.2f, radius = 2f, mult = 1.8f, sfx = "avaleuse_plongee" },
                    new MobSkill { kind = SkRain, phase = 2, every = 7f, first = 2f, delay = 0.9f, radius = 1f, count = 6, mult = 1f, sfx = "avaleuse_pluie" },
                    new MobSkill { kind = SkSummon, phase = 2, background = true, every = 12f, first = 3f, summon = "follet", count = 4, max = 4, cells = new[] { 16, 4, 26, 4, 16, 13, 26, 13 } },
                    new MobSkill { kind = SkCone, every = 8f, first = 4f, delay = 1f, radius = 4f, angle = 90f, mult = 1f, slow = 3f, slowK = 0.6f, reach = 3.6f, sfx = "avaleuse_souffle" },
                    new MobSkill { kind = SkRush, every = 6f, first = 2f, delay = 0.9f, length = 6f, width = 1.2f, mult = 1.6f, minReach = 2.2f, reach = 6.5f }
                },
                phase2At = 0.5f, phase2Speed = 1f, phase2Msg = "Elle recrache les lueurs !", sfxPhase2 = "avaleuse_cri", sfxWake = "avaleuse_cri",
                enrageAt = 0.2f, enrageSpeed = 1.2f, enrageMsg = "Enragée !",
                keyItem = "flamme_mere", keyMsg = "Une flamme dorée tombe au sol : la Flamme mère.",
                weight = 0f, matter = Feel.MatBrume, squash = 0.4f, flash = new Color(1f, 0.6f, 0.6f), flashAlpha = 0.7f, death = DeathStyle.Dissolution
            };
            BuildMonstersChapter1();
            // Noms des bruitages de chaque monstre, préparés une fois (replis dans Game : « mort_monstre », rien).
            foreach (var kv in Monsters)
            {
                kv.Value.sfxDeath = "mort_" + kv.Key;
                if (kv.Value.sfxAnnounce == null) kv.Value.sfxAnnounce = "annonce_" + kv.Key;
            }
        }

        /// Chapitre 1 (specs/chapitre1-equilibrage.md § 2, 5, 6 ; chapitre1-textes.md § 10) : familles et voix des
        /// monstres existants, puis les 4 monstres de l'acte III, le Passeur noyé et le Veilleur sans visage.
        static void BuildMonstersChapter1()
        {
            // --- Familles (bestiaire) et voix des Échos déjà là. La faune et les choses de brume ne parlent pas.
            Monsters["follet"].family = FamChose;
            Monsters["avaleuse"].family = FamChose;
            Monsters["avaleuse"].onlyFrom = '<';        // elle ne revient que si l'on arrive par l'escalier de la chapelle
            var lan = Monsters["lanternier"];
            lan.family = FamEcho; lan.echoCry = "lanternier_cri"; lan.echoAlert = "lanternier_alerte";
            lan.skills[0].alert = true;                 // il compte avant d'appeler ses follets
            var son = Monsters["sonneur"];
            son.family = FamEcho; son.echoCry = "sonneur_cri"; son.echoAlert = "sonneur_alerte"; son.echoPhase2 = "sonneur_phase2";
            son.skills[0].alert = true;
            son.skills[1].alert = true;                 // « Oun oun ! » avant le glas : l'abri est sous la cloche
            // Première victoire sur le Cerf : le premier glyphe du jeu, sur sa lanterne brisée.
            Monsters["cerf"].firstKillMsg = "Sur la lanterne brisée, un signe de lumière tremble, puis s'éteint.";
            Monsters["cerf"].firstKillPhrase = "cerf_lanterne";

            // --- Éteignoir : essaim rapide de la nuit et de la Galerie (meutes de 4 ou 5).
            Monsters["eteignoir"] = new MonsterDef
            {
                id = "eteignoir", level = 10, name = "Éteignoir", color = new Color(0.22f, 0.20f, 0.24f), hp = 120, atk = 34, def = 2, speed = 3.8f, range = 1f, interval = 1f, aggro = 5f, xp = 16, goldMin = 2, goldMax = 5, scale = 0.7f,
                windup = 0.25f, windBack = 1.2f, lunge = 1f, windSx = 1.1f, windSy = 0.9f,
                weight = 0.5f, matter = Feel.MatBrume, death = DeathStyle.Pouf, family = FamChose, sfxAnnounce = "eteignoir_attaque"
            };
            // --- Armure en veille : tank à bouclier, coup d'écu en cône toutes les 7 s. Elle crie le poinçon de Bram.
            Monsters["armure_veille"] = new MonsterDef
            {
                id = "armure_veille", level = 10, name = "Armure en veille", fem = true, color = new Color(0.55f, 0.58f, 0.65f), hp = 520, atk = 40, def = 14, speed = 1.5f, range = 1.5f, interval = 1.6f, aggro = 4f, xp = 70, goldMin = 10, goldMax = 18, scale = 1.2f,
                windup = 0.45f, lunge = 0.3f, windSx = 1.08f, windSy = 0.92f,
                skills = new[] { new MobSkill { kind = SkCone, every = 7f, first = 3f, delay = 1f, radius = 2.2f, angle = 100f, mult = 1.6f, knock = 1.2f, reach = 2f, sfx = "armure_ecu" } },
                weight = 3f, matter = Feel.MatOs, death = DeathStyle.Pouf, family = FamEcho, echoCry = "armure_cri", echoDeath = "armure_mort",
                crustText = "Garde de fer"
            };
            // --- Cirier pâle : tireur, jet de cire en cloche qui ralentit, saut en arrière.
            Monsters["cirier"] = new MonsterDef
            {
                id = "cirier", level = 11, name = "Cirier pâle", color = new Color(0.90f, 0.88f, 0.82f), hp = 200, atk = 38, def = 4, speed = 1.6f, range = 5.5f, interval = 2.2f, aggro = 6f, xp = 40, goldMin = 5, goldMax = 11, scale = 0.95f,
                ai = AiRanged, basic = BasicLob, windup = 0.6f, shotDelay = 0.8f, shotRadius = 1.1f, slowTime = 2f, slowK = 0.6f, puddleTime = 3f,
                hopAt = 2f, hopDist = 2f, hopEvery = 5f, windSx = 1.08f, windSy = 1.1f,
                weight = 1f, matter = Feel.MatGelee, death = DeathStyle.Fondu, sfxBasic = "cirier_jet", sfxImpact = "cirier_impact",
                family = FamEcho, echoCry = "cirier_cri", echoAlert = "cirier_alerte", alertBasic = true
            };
            // --- Œil de brume : sentinelle immobile (vitesse 0, poids 0), rayon annoncé 0,9 s sur 6 cases.
            Monsters["oeil_brume"] = new MonsterDef
            {
                id = "oeil_brume", level = 11, name = "Œil de brume", color = new Color(0.62f, 0.45f, 0.85f), hp = 260, atk = 46, def = 6, speed = 0f, range = 6f, interval = 2.6f, aggro = 6f, xp = 45, goldMin = 6, goldMax = 12, scale = 0.9f,
                ai = AiRanged, basic = BasicLine, windup = 0.9f, shotLen = 6f, lunge = 0f, eliteShots = 3, eliteSpread = 25f, windSx = 1.1f, windSy = 1.1f,
                weight = 0f, matter = Feel.MatBrume, death = DeathStyle.Fondu, sfxBasic = "oeil_rayon", sfxAnnounce = "oeil_charge", family = FamChose
            };
            // --- Le Passeur noyé (mini-boss du village de nuit) : il sort de l'étang quand les 3 meutes sont vaincues.
            // Gaffe en cône, traversée en barque (ruée), sous 50 % pluie de lanternes de noyés et Éteignoirs.
            Monsters["passeur"] = new MonsterDef
            {
                id = "passeur", level = 10, name = "Le Passeur noyé", color = new Color(0.40f, 0.52f, 0.60f), hp = 9000, atk = 42, def = 9, speed = 2.4f, range = 2f, interval = 2.4f, aggro = 8f, xp = 420, goldMin = 120, goldMax = 160, boss = true, scale = 1.8f,
                basic = BasicCone,
                basicSkill = new MobSkill { kind = SkCone, delay = 0.8f, radius = 2.4f, angle = 100f, mult = 1.4f, knock = 1f, sfx = "passeur_gaffe" },
                skills = new[]
                {
                    new MobSkill { kind = SkRush, every = 9f, everyP2 = 7f, first = 4f, delay = 0.9f, length = 8f, width = 1.4f, mult = 1.8f, minReach = 2.5f, reach = 9f, sfx = "passeur_barque", alert = true },
                    new MobSkill { kind = SkRain, phase = 2, every = 8f, first = 2f, delay = 1f, radius = 1.1f, count = 6, mult = 1f, sfx = "avaleuse_pluie" }
                },
                phase2At = 0.5f, phase2Speed = 1.15f, phase2Msg = "Ses lanternes de noyés s'ouvrent !", sfxPhase2 = "passeur_phase2", sfxWake = "passeur_eveil",
                addsAt = new[] { 0.5f, 0.25f }, addsMob = "eteignoir", addsCount = 3, addsCells = new[] { 21, 9, 23, 10, 25, 11 }, addsMsg = "Des Éteignoirs s'échappent de ses lanternes !",
                weight = 0f, matter = Feel.MatChair, squash = 0.4f, death = DeathStyle.Dissolution, wakeOnClear = true, signatureChance = 0.15f,
                family = FamEcho, echoCry = "passeur_cri", echoAlert = "passeur_alerte", echoPhase2 = "passeur_phase2", echoDeath = "passeur_mort",
                stirMsg = "L'étang de Gaël bouillonne.",
                wakeMsg = "Une barque remonte du fond. Quelqu'un est debout à la proue.",
                deathMsg = "La barque sombre. Sa lanterne roule sur les pavés et s'éteint.",
                refightEndMsg = "La barque sombre. L'aube revient, comme si de rien n'était.",
                music = "boss"
            };
            // --- Le Veilleur sans visage (Ancel), boss final de la Salle de l'Œil. La lumière l'affaiblit : chaque
            // brasier allumé +15 % de dégâts subis (Game.Damage) ; il en souffle un régulièrement (mouchage) ; dans le
            // noir complet il s'emballe ; sous 25 % ou au bout de 100 s, il résiste (une attaque sur trois annulée).
            Monsters["ancel"] = new MonsterDef
            {
                id = "ancel", level = 12, name = "Le Veilleur sans visage", color = new Color(0.45f, 0.55f, 0.75f), hp = 21000, atk = 46, def = 11, speed = 2.9f, range = 2.4f, interval = 2.2f, aggro = 20f, xp = 800, goldMin = 250, goldMax = 350, boss = true, scale = 1.8f,
                basic = BasicCone, wakeX = 16,
                basicSkill = new MobSkill { kind = SkCone, delay = 0.8f, radius = 2.6f, angle = 120f, mult = 1.5f, knock = 0.8f, sfx = "ancel_fleau" },
                skills = new[]
                {
                    new MobSkill { kind = SkSnuff, every = 10f, everyP2 = 8f, first = 6f, delay = 1.2f, sfx = "ancel_mouchage" },
                    new MobSkill { kind = SkDive, phase = 2, every = 12f, first = 3f, delay = 1.2f, radius = 2f, mult = 1.9f, sfx = "ancel_plongee" },
                    new MobSkill { kind = SkRain, phase = 2, every = 9f, first = 5f, delay = 1f, radius = 1f, count = 6, mult = 1f, sfx = "avaleuse_pluie" },
                    new MobSkill { kind = SkSummon, phase = 2, every = 20f, first = 2f, delay = 1.2f, summon = "armure_veille", count = 1, max = 2, cells = new[] { 17, 4, 27, 4, 17, 13, 27, 13 }, sfx = "lanternier_invocation" },
                    new MobSkill { kind = SkRush, every = 7f, everyP2 = 9f, first = 3f, delay = 0.9f, length = 7f, width = 1.3f, mult = 1.8f, minReach = 2.4f, reach = 7.5f, sfx = "ancel_fleau", alert = true }
                },
                phase2At = 0.6f, phase2Speed = 1.1f, phase2Msg = "L'œil s'ouvre !", sfxPhase2 = "ancel_phase2", sfxWake = "ancel_eveil",
                phase2Fx = "fx_oeil_ouvert", phase2FxCell = new[] { 30, 8 },
                resistAt = 0.25f, resistTime = 100f, signatureChance = 0.18f,
                weight = 0f, matter = Feel.MatOs, squash = 0.4f, death = DeathStyle.Dissolution,
                family = FamEcho, echoCry = "ancel_cri", echoAlert = "ancel_alerte", echoPhase2 = "ancel_phase2", echoPhase3 = "ancel_resiste", echoSnuff = "ancel_mouchage",
                wakeMsg = "La silhouette lève sa lanterne. Sous la capuche, rien que de la brume.",
                refightMsg = "La brume reforme le Veilleur…", refightEndMsg = "La brume relâche le Veilleur… pour cette nuit.",
                music = "boss_final", musicAlt = "boss"
            };
        }

        static void BuildItems()
        {
            Items["potion_soin"] = new ItemDef { id = "potion_soin", name = "Potion de soin", desc = "Rend 60 PV.", kind = ItemKind.Potion, price = 15, healHp = 60 };
            Items["potion_mana"] = new ItemDef { id = "potion_mana", name = "Potion de mana", desc = "Rend 40 PM.", kind = ItemKind.Potion, price = 20, healMp = 40 };
            Items["parchemin_portail"] = new ItemDef { id = "parchemin_portail", name = "Parchemin de portail", desc = "Ouvre un portail vers Brumeval. Le portail du village ramène ensuite là où tu l'as ouvert.", kind = ItemKind.Parchemin, price = 25 };
            // Bêta 0.11 : grandes fioles, parchemin d'identification (images empruntées tant qu'ils n'ont pas la leur).
            Items["potion_soin_grande"] = new ItemDef { id = "potion_soin_grande", name = "Grande potion de soin", desc = "Rend 150 PV.", kind = ItemKind.Potion, price = 40, healHp = 150 };
            Items["potion_mana_grande"] = new ItemDef { id = "potion_mana_grande", name = "Grande potion de mana", desc = "Rend 100 PM.", kind = ItemKind.Potion, price = 45, healMp = 100 };
            Items["parchemin_identification"] = new ItemDef { id = "parchemin_identification", name = "Parchemin d'identification", desc = "Révèle les propriétés d'un objet non identifié.", kind = ItemKind.Parchemin, price = 25 };
            // Bêta 0.9 : « baseLv » fait d'un objet une base d'objets générés (à partir de ce niveau d'objet), avec
            // « noun », « fem » et « plural » pour accorder les noms tirés. Les objets vendus à l'échoppe sont tous
            // communs ; le magique et le rare ne viennent que du butin. Rareté 3 = unique (objet fixe).
            // --- Arme
            Items["arme_fer"] = new ItemDef { id = "arme_fer", name = "Arme de fer", desc = "Simple et bien équilibrée.", kind = ItemKind.Arme, price = 90, atk = 5, baseLv = 1, noun = "Arme", fem = true };
            // Bêta 0.11 : une arme par classe, vendue par Bram (« forCls » : la classe qui peut la porter). Elles servent
            // aussi de bases aux armes générées. L'Arme de fer reste l'arme de tout le monde.
            Items["hache_fer"] = new ItemDef { id = "hache_fer", name = "Hache de fer", desc = "Lourde en tête. Elle finit ce qu'elle commence.", kind = ItemKind.Arme, price = 90, atk = 6, baseLv = 1, noun = "Hache", fem = true, forCls = "barbare" };
            Items["epee_fer"] = new ItemDef { id = "epee_fer", name = "Épée de fer", desc = "Garde large : elle pare autant qu'elle frappe.", kind = ItemKind.Arme, price = 90, atk = 4, def = 2, baseLv = 1, noun = "Épée", fem = true, forCls = "templier" };
            Items["dagues_fer"] = new ItemDef { id = "dagues_fer", name = "Dagues de fer", desc = "Deux lames courtes, pour deux mains pressées.", kind = ItemKind.Arme, price = 90, atk = 4, crit = 0.04f, baseLv = 1, noun = "Dagues", fem = true, plural = true, forCls = "voleur" };
            Items["arbalete_fer"] = new ItemDef { id = "arbalete_fer", name = "Arbalète de chasse", desc = "La corde ne chante pas : elle claque.", kind = ItemKind.Arme, price = 90, atk = 5, crit = 0.02f, baseLv = 1, noun = "Arbalète", fem = true, forCls = "chasseur" };
            Items["baton_frene"] = new ItemDef { id = "baton_frene", name = "Bâton de frêne", desc = "Taillé dans un arbre du parvis. Il tient chaud à la main.", kind = ItemKind.Arme, price = 90, atk = 3, mp = 15, baseLv = 1, noun = "Bâton", forCls = "pretre" };
            Items["baguette_sorbier"] = new ItemDef { id = "baguette_sorbier", name = "Baguette de sorbier", desc = "Le sorbier, dit-on, n'aime pas la brume.", kind = ItemKind.Arme, price = 90, atk = 5, mp = 8, baseLv = 1, noun = "Baguette", fem = true, forCls = "archimage" };
            Items["arme_veilleur"] = new ItemDef { id = "arme_veilleur", name = "Arme de Veilleur", desc = "Gravée d'une lanterne.", kind = ItemKind.Arme, price = 0, atk = 9, rarity = 3 };
            // --- Torse
            Items["armure_cuir"] = new ItemDef { id = "armure_cuir", name = "Armure de cuir", desc = "Souple, cousue à Brumeval.", kind = ItemKind.Torse, price = 70, def = 4, baseLv = 1, noun = "Armure", fem = true };
            Items["armure_ecailles"] = new ItemDef { id = "armure_ecailles", name = "Cotte d'écailles", desc = "Forgée par Bram pour quelqu'un qui n'est jamais revenu.", kind = ItemKind.Torse, price = 0, def = 7, rarity = 1, baseLv = 4, noun = "Cotte", fem = true };
            Items["cotte_veilleur"] = new ItemDef { id = "cotte_veilleur", name = "Cotte du Dernier Veilleur", desc = "Les mailles sont froides, comme si la brume y dormait encore.", kind = ItemKind.Torse, price = 200, def = 10, hp = 30, mp = 10, rarity = 3 };
            // --- Tête
            Items["capuche_cuir"] = new ItemDef { id = "capuche_cuir", name = "Capuche de cuir", desc = "Garde la brume hors des oreilles.", kind = ItemKind.Tete, price = 40, def = 2, baseLv = 1, noun = "Capuche", fem = true };
            Items["casque_fer"] = new ItemDef { id = "casque_fer", name = "Casque de fer", desc = "Lourd, mais il a déjà sauvé des têtes.", kind = ItemKind.Tete, price = 110, def = 4, hp = 10, baseLv = 3, noun = "Casque" };
            Items["heaume_veille"] = new ItemDef { id = "heaume_veille", name = "Heaume de la Longue Veille", desc = "Celui qui le porte ne cligne plus des yeux.", kind = ItemKind.Tete, price = 200, def = 6, hp = 25, cdr = 0.08f, rarity = 3 };
            // --- Mains
            Items["gants_cuir"] = new ItemDef { id = "gants_cuir", name = "Gants de cuir", desc = "Une prise sûre, même sous la pluie.", kind = ItemKind.Mains, price = 35, def = 1, crit = 0.03f, baseLv = 1, noun = "Gants", plural = true };
            Items["gantelets_fer"] = new ItemDef { id = "gantelets_fer", name = "Gantelets de fer", desc = "Chaque coup pèse plus lourd.", kind = ItemKind.Mains, price = 100, def = 3, atk = 2, baseLv = 3, noun = "Gantelets", plural = true };
            Items["poigne_bram"] = new ItemDef { id = "poigne_bram", name = "Poigne de Bram", desc = "Bram jure qu'il ne l'a jamais forgée.", kind = ItemKind.Mains, price = 200, atk = 4, def = 3, aspd = 0.10f, rarity = 3 };
            // --- Pieds
            Items["bottes_cuir"] = new ItemDef { id = "bottes_cuir", name = "Bottes de cuir", desc = "Légères : on marche plus vite.", kind = ItemKind.Pieds, price = 35, def = 1, move = 0.05f, baseLv = 1, noun = "Bottes", fem = true, plural = true };
            Items["bottes_ferrees"] = new ItemDef { id = "bottes_ferrees", name = "Bottes ferrées", desc = "Semelles cloutées, pour tenir bon.", kind = ItemKind.Pieds, price = 90, def = 3, baseLv = 3, noun = "Bottes ferrées", fem = true, plural = true };
            Items["semelles_brume"] = new ItemDef { id = "semelles_brume", name = "Semelles de brume", desc = "On n'entend plus ses propres pas.", kind = ItemKind.Pieds, price = 200, def = 3, move = 0.12f, cdr = 0.05f, rarity = 3 };
            // --- Amulettes et anneaux (bêta 0.14 : l'ancien « Bijou »). Un héros porte 1 amulette et 2 anneaux.
            Items["amulette_verre"] = new ItemDef { id = "amulette_verre", name = "Amulette de verre", desc = "Une perle soufflée à Brumeval, tiède au creux de la main.", kind = ItemKind.Amulette, price = 60, mp = 8, baseLv = 1, noun = "Amulette", fem = true };
            Items["anneau_cuivre"] = new ItemDef { id = "anneau_cuivre", name = "Anneau de cuivre", desc = "Il verdit au doigt de ceux qui ont peur.", kind = ItemKind.Anneau, price = 60, hp = 10, baseLv = 1, noun = "Anneau" };
            // Légendaire propre au Grand Cerf blanc (bêta 0.14 : « fixedDrop », il ne sort plus des tirages).
            Items["amulette_brume"] = new ItemDef { id = "amulette_brume", name = "Amulette de brume", desc = "Une goutte de brume prise dans le verre.", kind = ItemKind.Amulette, price = 250, mp = 20, crit = 0.05f, rarity = 3, fixedDrop = true };
            // Légendaires propres au Sonneur noyé et à l'Avaleuse de lueurs (bêta 0.14). Pas encore d'image à
            // eux : ils empruntent celle de leur base (« iconId »).
            Items["chainon_sonneur"] = new ItemDef { id = "chainon_sonneur", name = "Chaînon du Sonneur", desc = "Un maillon de sa chaîne, passé au doigt. Il tinte quand quelqu'un chancelle.", kind = ItemKind.Anneau, price = 260, hp = 30, crit = 0.04f, rarity = 3, fixedDrop = true, iconId = "anneau_cuivre" };
            Items["lueur_avalee"] = new ItemDef { id = "lueur_avalee", name = "Lueur avalée", desc = "Une flamme qu'elle n'a pas eu le temps de digérer. Elle laisse des braises où tu passes.", kind = ItemKind.Amulette, price = 320, mp = 25, move = 0.06f, cdr = 0.05f, rarity = 3, fixedDrop = true, iconId = "amulette_verre" };
            // --- Quête et objets clés
            Items["chapeau"] = new ItemDef { id = "chapeau", name = "Chapeau de champignon", desc = "Ingrédient pour Ysolde.", kind = ItemKind.Quest };
            Items["embleme"] = new ItemDef { id = "embleme", name = "Emblème d'éveil", desc = "Éveillera une compétence cachée (prochaine version).", kind = ItemKind.Key };
            // --- Marais des Lanternes
            Items["leurre_falot"] = new ItemDef { id = "leurre_falot", name = "Leurre de falot", desc = "Une petite lanterne de chair, encore tiède. Pour Gaël.", kind = ItemKind.Quest };
            Items["braise_veille"] = new ItemDef { id = "braise_veille", name = "Braise de Veille", desc = "Elle ne s'éteint pas dans la main. Elle rallume les balises du marais.", kind = ItemKind.Key };
            Items["page_ancel"] = new ItemDef { id = "page_ancel", name = "Page du journal d'Ancel", desc = "« Ce n'est pas la brume qui nous prend. Quelqu'un, derrière, attend qu'on éteigne tout. »", kind = ItemKind.Key };
            Items["flamme_mere"] = new ItemDef { id = "flamme_mere", name = "Flamme mère", desc = "La flamme où les Veilleurs allumaient leurs lanternes. À rapporter à Orso.", kind = ItemKind.Key };
            Items["bottes_echassier"] = new ItemDef { id = "bottes_echassier", name = "Bottes d'échassier", desc = "Hautes et légères : la vase ne les retient pas.", kind = ItemKind.Pieds, price = 160, def = 4, move = 0.08f, rarity = 1, fixedDrop = true };
            Items["medaillon_passeur"] = new ItemDef { id = "medaillon_passeur", name = "Médaillon de passeur", desc = "Les passeurs le serraient en traversant de nuit.", kind = ItemKind.Amulette, price = 180, mp = 15, crit = 0.03f, rarity = 1, fixedDrop = true };
            Items["battant_sonneur"] = new ItemDef { id = "battant_sonneur", name = "Battant du Sonneur", desc = "Il résonne encore quand on le pose.", kind = ItemKind.Arme, price = 220, atk = 11, rarity = 1, fixedDrop = true };
            Items["croc_avaleuse"] = new ItemDef { id = "croc_avaleuse", name = "Croc de l'Avaleuse", desc = "Pâle, presque transparent. Une lueur y tourne encore.", kind = ItemKind.Arme, price = 300, atk = 14, crit = 0.05f, rarity = 3, fixedDrop = true };
            // --- Chapitre 1 (specs/chapitre1-equilibrage.md § 10, textes : chapitre1-textes.md § 7.5). La page de la
            // chapelle garde son id « page_ancel » (sauvegardes) : c'est la page 3.
            Items["page_ancel"].name = "Journal d'Ancel, page 3";
            Items["arme_veilleur"].glyphs = "ten";
            Items["embleme"].desc = "Un signe y est gravé. Il éveillera une compétence cachée.";
            Items["embleme"].glyphs = "ile";
            Items["lanterne_papier"] = new ItemDef { id = "lanterne_papier", name = "Lanterne de papier", desc = "La lanterne de Lison. Quelqu'un l'a recollée avec soin, avec une page écrite.", kind = ItemKind.Quest };
            Items["ruban_lison"] = new ItemDef { id = "ruban_lison", name = "Ruban de Lison", desc = "Un ruban rouge noué en anneau. Il porte chance, mais seulement si on revient.", kind = ItemKind.Anneau, price = 120, hp = 25, crit = 0.04f, rarity = 1, fixedDrop = true };
            Items["coeur_tourbe"] = new ItemDef { id = "coeur_tourbe", name = "Cœur de tourbe", desc = "Un nœud de racines qui bat encore, lentement. Pour Mahaut.", kind = ItemKind.Quest };
            Items["anneau_tourbe"] = new ItemDef { id = "anneau_tourbe", name = "Anneau de tourbe", desc = "Une racine durcie, polie par Mahaut. On ne fait plus de mauvais rêves. Presque.", kind = ItemKind.Anneau, price = 200, hp = 45, atk = 5, lifeHit = 4, rarity = 1, fixedDrop = true };
            Items["fer_veille"] = new ItemDef { id = "fer_veille", name = "Fer de veille", desc = "Un morceau d'armure de Veilleur. Sous l'épaule, le poinçon : une lanterne et un trait.", kind = ItemKind.Quest, glyphs = "ten kel" };
            Items["eclat_sceau"] = new ItemDef { id = "eclat_sceau", name = "Éclat de sceau", desc = "Un éclat de pierre violette. L'iris gravé dessus bouge quand on ne le regarde pas.", kind = ItemKind.Quest, glyphs = "vi" };
            Items["insigne_veille"] = new ItemDef { id = "insigne_veille", name = "Insigne de la Veille", desc = "Une lanterne de fer sur un cordon usé. Vingt ans sur la rambarde du phare. Un signe au dos.", kind = ItemKind.Amulette, price = 300, hp = 60, def = 6, mp = 20, cdr = 0.06f, rarity = 1, fixedDrop = true, glyphs = "oun" };
            // Légendaires propres au Passeur noyé et au Veilleur sans visage (aspects inédits, Aspects.cs). Le nom du
            // fléau ne dit pas « Ancel » : sa fiche dit où il tombe, elle révélerait la fin dès le début.
            Items["obole_passeur"] = new ItemDef { id = "obole_passeur", name = "Obole du Passeur", desc = "Une pièce percée, usée par les doigts des passeurs. On la donnait pour traverser ; on la gardait pour revenir.", kind = ItemKind.Amulette, price = 340, hp = 45, def = 4, mp = 20, rarity = 3, fixedDrop = true, glyphs = "sil" };
            Items["fleau_ancel"] = new ItemDef { id = "fleau_ancel", name = "Fléau des Vingt Hivers", desc = "Une lanterne de Veilleur au bout d'une chaîne. Elle éclaire par à-coups, comme un cœur qui bat.", kind = ItemKind.Arme, price = 420, atk = 20, crit = 0.04f, aspd = 0.06f, rarity = 3, fixedDrop = true, glyphs = "aul" };
            Items["lanterne_ancel"] = new ItemDef { id = "lanterne_ancel", name = "Lanterne d'Ancel", desc = "Une lanterne de Veilleur cabossée. Au fond dort une braise dorée, chaude comme au premier soir.", kind = ItemKind.Key };
            Items["jeton_aubin"] = new ItemDef { id = "jeton_aubin", name = "Jeton d'Aubin", desc = "Un jeton de laiton. Aubin imprime un pouvoir, une fois, à qui le lui rend.", kind = ItemKind.Key, glyphs = "mael", iconId = "obole_passeur" };
            Items["page_ancel_1"] = new ItemDef { id = "page_ancel_1", name = "Journal d'Ancel, page 1", desc = "« La flamme penche vers le nord. Pas un souffle de vent… Je descends demain. Seul : il faut quelqu'un en haut. »", kind = ItemKind.Key, iconId = "page_ancel" };
            Items["page_ancel_2"] = new ItemDef { id = "page_ancel_2", name = "Journal d'Ancel, page 2", desc = "« Joris reviendra me chercher dans trois nuits. Il a promis. Je n'aurais pas dû le laisser promettre. »", kind = ItemKind.Key, iconId = "page_ancel" };
            Items["page_ancel_4"] = new ItemDef { id = "page_ancel_4", name = "Journal d'Ancel, page 4", desc = "Encre fraîche. « Il ne vit pas en bas. Il attend un signal. Si quelqu'un lit ceci : n'allume rien de bleu. »", kind = ItemKind.Key, iconId = "page_ancel" };

            // Textes et noms d'image préparés une fois pour toutes.
            foreach (var kv in Items)
            {
                var d = kv.Value;
                // Pas d'image à lui : il emprunte celle d'un autre objet (« iconId »).
                d.icon = "obj_" + (d.iconId.Length > 0 ? d.iconId : d.id);
                int slot = EquipSlot(d.kind);
                if (slot >= 0) d.typeName = EquipTypeNames[slot];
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
            Npcs["maelle"] = new NpcDef { id = "maelle", name = "Maëlle l'Ancienne", color = new Color(0.75f, 0.70f, 0.85f), lines = new[] { "La brume rend toujours ce qu'on lui confie, petit. Toujours.", "Rentre avant la nuit. La lisière n'aime pas les curieux." } };
            Npcs["aubergiste"] = new NpcDef { id = "aubergiste", name = "Corentin, aubergiste", role = "inn", color = new Color(0.80f, 0.55f, 0.35f), lines = new[] { "Un lit, une soupe, pas de questions. Entrez." } };
            // Bêta 0.11 : Ysolde tient le bric-à-brac et rachète tout le butin (sa fenêtre s'ouvre sur « Vendre »).
            Npcs["marchande"] = new NpcDef
            {
                id = "marchande", name = "Ysolde, marchande", role = "shop", shop = Shop, shopTitle = "Bric-à-brac d'Ysolde", color = new Color(0.45f, 0.70f, 0.60f),
                magicCount = 4, openTab = 1,
                lines = new[] { "Tout ce que la brume n'a pas pris est à vendre. Le reste, je te le rachète.", "Vide ton sac ici. Je ne demande pas d'où ça vient." }
            };
            Npcs["forgeron"] = new NpcDef
            {
                id = "forgeron", name = "Bram, forgeron", color = new Color(0.60f, 0.45f, 0.40f),
                // Bêta 0.11 : il vend les armes, améliore l'équipement porté et démonte ce qui ne sert plus.
                role = "shop", shop = ShopBram, shopTitle = "Forge de Bram", services = new[] { SvUpgrade, SvSalvage },
                magicCount = 3, magicSlots = new[] { EqArme },
                lines = new[] { "Le fer rouille en une nuit, maintenant. Ça, ce n'est pas normal.", "Mon père forgeait pour les Veilleurs. Contre quoi ? Il ne l'a jamais dit." },
                extras = new[] { new NpcTalk { cond = "item:page_ancel", flag = "vu_page_bram", lines = new[] { "Montre… C'est l'écriture d'Ancel.", "La cotte que je t'ai donnée… c'était pour lui." } } }
            };
            Npcs["portails"] = new NpcDef { id = "portails", name = "Sibre, Maître des portails", role = "portal", color = new Color(0.50f, 0.40f, 0.80f), lines = new[] { "Les portails dorment. De l'autre côté, quelque chose retient son souffle.", "Reviens quand tu auras vu la crypte. On causera." } };
            Npcs["orso"] = new NpcDef { id = "orso", name = "Orso, gardien du phare", color = new Color(0.85f, 0.65f, 0.30f), lines = new[] { "Par là, c'est la Lisière. Garde ta lame à la main.", "Vingt ans de garde. La flamme ne s'était jamais éteinte. Jamais." } };
            Npcs["enfant"] = new NpcDef
            {
                id = "enfant", name = "Lison", color = new Color(0.90f, 0.75f, 0.70f),
                lines = new[] { "J'ai vu quelqu'un dans le marais, cette nuit. Il n'avait pas de visage.", "Maman dit que j'ai rêvé. Les rêves, ça ne laisse pas de traces dans la boue." },
                extras = new[] { new NpcTalk { cond = "quest:q_balises", flag = "vu_lison_marais", lines = new[] { "Tu reviens du marais ! Tu l'as vu, toi aussi ?", "Celui qui n'a pas de visage ?" } } }
            };
            Npcs["pecheur"] = new NpcDef { id = "pecheur", name = "Vieux Gaël", color = new Color(0.45f, 0.55f, 0.70f), lines = new[] { "Ça ne mord plus. Les poissons restent au fond, tournés vers le nord.", "Il y a vingt ans, un Veilleur est descendu dans la crypte. Chut. On n'en parle pas." } };
            // Marais : Oriane compte tout (les planches, les lanternes, les jours). Elle a connu Ancel.
            // --- Bêta 0.11 : quatre marchands de plus au village. Dialogues courts : ils en savent plus qu'ils n'en disent.
            Npcs["armuriere"] = new NpcDef
            {
                id = "armuriere", name = "Solenn, armurière", role = "shop", shop = ShopArmure, shopTitle = "Armurerie de Solenn", color = new Color(0.62f, 0.50f, 0.36f),
                magicCount = 4, magicSlots = new[] { EqTete, EqTorse, EqMains, EqPieds },
                lines = new[] { "Le cuir tient mieux que le fer, ces temps-ci. Le fer, la brume le mange.", "Ma mère cousait pour les Veilleurs. Une armure, disait-elle, c'est une promesse de revenir." }
            };
            Npcs["joaillier"] = new NpcDef
            {
                id = "joaillier", name = "Aubin, joaillier", role = "shop", shop = ShopJoaillier, shopTitle = "Établi d'Aubin", color = new Color(0.50f, 0.66f, 0.85f),
                services = new[] { SvIdentify, SvEnchant, SvImprint }, magicCount = 3, magicSlots = new[] { EqAmulette, EqAnneau },
                lines = new[] { "Une pierre garde ce qu'on y enferme. Certaines, il vaut mieux ne pas les ouvrir.", "Montre ce que tu as trouvé. La brume signe toujours son travail.", "Une lueur, ça se recopie. Jamais aussi bien que l'original, mais ça se recopie." }
            };
            Npcs["apothicaire"] = new NpcDef
            {
                id = "apothicaire", name = "Mahaut, apothicaire", role = "shop", shop = ShopApothicaire, shopTitle = "Fioles de Mahaut", color = new Color(0.55f, 0.75f, 0.50f),
                lines = new[] { "Fièvre de brume, engelures, mauvais rêves. J'ai une fiole pour chaque. Presque.", "Bois avant d'avoir mal. Après, c'est déjà tard." }
            };
            Npcs["colporteur"] = new NpcDef
            {
                id = "colporteur", name = "Le Colporteur", role = "shop", shop = ShopNone, shopTitle = "Sacs du Colporteur", color = new Color(0.45f, 0.40f, 0.55f),
                services = new[] { SvGamble }, openTab = 2,
                lines = new[] { "Je ne sais pas ce qu'il y a dans mes sacs. C'est ce qui fait leur prix.", "Je passe quand la lanterne faiblit. Ne me demande pas par où." }
            };
            Npcs["oriane"] = new NpcDef { id = "oriane", name = "Oriane, cueilleuse de joncs", role = "shop", shop = ShopOriane, shopTitle = "Cabane d'Oriane", color = new Color(0.50f, 0.62f, 0.45f), lines = new[] { "Trente-deux balises, autrefois. Il en reste trois debout. Je les compte chaque soir.", "Ne marche jamais là où la lumière ne va pas." } };
            // Chapitre 1 : Ancel n'est placé sur aucune carte (il apparaît dans la scène de la révélation) ; sa fiche
            // d'encyclopédie existe dès le début.
            Npcs["ancel"] = new NpcDef { id = "ancel", name = "Ancel", color = new Color(0.62f, 0.58f, 0.50f), lines = new[] { "…" } };
            BuildNpcTalksChapter1();
        }

        static NpcTalk T(string cond, string flag, params string[] lines) { return new NpcTalk { cond = cond, flag = flag, lines = lines }; }

        /// Répliques dites une fois (chapitre1-textes.md § 3, § 4.2, § 4.7). Dans chaque liste, la première dont la
        /// condition est remplie et pas encore dite passe : le matin de la nuit bleue avant l'épilogue.
        static void BuildNpcTalksChapter1()
        {
            Npcs["orso"].extras = new[]
            {
                T("quest:q_cerf", "vu_orso_binome", "Maëlle m'a parlé de la lanterne, aux bois du Cerf.", "On avait la même, Ancel et moi. Cet hiver-là, c'est avec lui que j'ai fait ma Veille.", "Il est descendu. Moi, je suis resté là-haut. Il me l'avait demandé."),
                T("encours:q_oeil", "vu_orso_oeil", "Sibre t'ouvre le chemin. Moi, je garde la flamme. Même bleue."),
                T("quest:q_rallumer", "fin_orso", "Elle chauffe. Vingt ans que je n'avais pas eu chaud aux mains.")
            };
            Npcs["enfant"].extras = new[]
            {
                T("quest:q_balises", "vu_lison_marais", "Tu reviens du marais ! Tu l'as vu, toi aussi ?", "Celui qui n'a pas de visage ?"),
                T("quest:q_nuit&quest:q_lison", "matin_lison", "Les bêtes de suie ont soufflé toutes les lanternes de la rue. Pas la mienne. Elle était sous mon lit."),
                T("quest:q_nuit", "matin_lison", "Les bêtes de suie ont soufflé toutes les lanternes de la rue. Toutes."),
                T("quest:q_oeil", "fin_lison", "Il avait un visage, alors ? …Il était gentil, son visage ?")
            };
            Npcs["oriane"].extras = new[]
            {
                T("item:page_ancel_2", "vu_oriane_joris", "Joris ? Il faisait traverser les Veilleurs. Il n'a jamais refusé personne.", "La troisième nuit, il est reparti chercher Ancel. Je compte tout. Sa barque, je ne l'ai jamais recomptée."),
                T("quest:q_oeil", "fin_oriane", "Trente-deux. Je les comptais pour lui. Pour qu'il les retrouve en remontant.")
            };
            var gaelMatin = T("quest:q_nuit", "matin_gael", "C'était Joris, sur la barque. Je l'ai reconnu à sa façon de pousser la gaffe.", "Et il criait « ess ». Trois. Le compte des passeurs.", "Il a toujours fini ses traversées. Même celle-là.");
            gaelMatin.teachWord = "ess";            // repli : « ess » s'il n'a pas été appris chez Oriane
            Npcs["pecheur"].extras = new[]
            {
                T("item:page_ancel_2", "vu_gael_joris", "Joris… Ne dis pas ce nom au bord de l'eau, petit. Elle écoute."),
                T("quest:q_balises", "vu_gael_mour", "Tu les as entendus, au marais ? Ils soufflent tous le même mot. « Mour ».", "Mourir, petit. Pas besoin de savoir lire pour comprendre ça."),
                gaelMatin,
                T("quest:q_oeil", "fin_gael", "Les balises gardaient le nord. Et mes poissons montaient la garde avec.", "Ce soir, je pêche. Pour Joris.")
            };
            Npcs["portails"].extras = new[]
            {
                T("boss:avaleuse", "vu_sibre_crypte", "Tu as vu la crypte. Pas ce qu'il y a derrière. Pas encore."),
                T("word:han", "vu_sibre_han", "Tu regardes mes arches ? Ce signe, en haut… tu sais le lire, toi ?", "« Porte ». Évidemment. Elles ont toujours su ce qu'elles étaient."),
                T("quest:q_oeil", "fin_sibre", "Au fond de cette salle, il y a un portail que je n'entends pas respirer. Celui-là retient son souffle.")
            };
            Npcs["maelle"].extras = new[]
            {
                T("quest:q_nuit", "matin_maelle", "La brume a frappé aux volets, cette nuit. Elle n'avait jamais osé.", "Sibre te cherche. Lui non plus n'a pas dormi."),
                T("quest:q_oeil", "fin_maelle", "Ancel… C'est moi qui l'avais choisi pour la Veille, cet hiver-là.", "Cette année, c'est toi que j'ai choisi. Je ne choisis jamais au hasard, petit.", "Il t'a laissé des mots, en partant ? Garde-les. Un jour, tu les liras.", "Garde l'emblème. Au nord, il servira."),
                T("quest:q_oeil&flag:prop_pierre_galerie", "vu_maelle_pierre", "Tu as lu une pierre, en bas ? Alors tu en sais plus que moi sur ma propre berceuse.")
            };
            Npcs["forgeron"].extras = new[]
            {
                T("item:page_ancel", "vu_page_bram", "Montre… C'est l'écriture d'Ancel.", "La cotte que je t'ai donnée… c'était pour lui."),
                T("quest:q_fer&phrase:armure_cri", "vu_bram_kel", "Elles le disent, en bas ? « Tiens fermé » ?", "Mon père le gravait sur chacune. Je ne savais pas qu'on pouvait le dire."),
                T("quest:q_oeil", "fin_bram", "Il est vivant ? Alors prends soin de sa cotte. Il voudra peut-être la récupérer.")
            };
            Npcs["joaillier"].extras = new[]
            {
                T("flag:prop_pierre_galerie", "vu_aubin_pierre", "Une pierre d'Écho ? On les appelle comme ça parce que tout y est dit deux fois.", "Ma grand-mère disait qu'on les gravait pour parler à la brume. Pour qu'elle nous laisse.", "Moi, je me demande pourquoi la brume aurait besoin qu'on lui traduise.")
            };
            Npcs["marchande"].extras = new[] { T("quest:q_nuit", "matin_ysolde", "Un de ces machins de suie m'a volé un bougeoir. Un bougeoir ! Qu'est-ce qu'il veut en faire ?") };
            Npcs["apothicaire"].extras = new[] { T("quest:q_nuit", "matin_mahaut", "J'ai vendu toutes mes fioles de sommeil hier soir. Personne n'a dormi quand même.") };
            Npcs["armuriere"].extras = new[] { T("quest:q_nuit", "matin_solenn", "Les armures de la Galerie, ma mère en doublait l'intérieur. Du lin, pour qu'elles ne grincent pas la nuit.") };
            Npcs["aubergiste"].extras = new[] { T("quest:q_nuit", "matin_corentin", "Pas de questions, j'ai dit. Mais le lit est gratuit, ce matin.") };
            Npcs["colporteur"].extras = new[] { T("quest:q_nuit", "matin_colporteur", "Je passe quand la lanterne faiblit. Elle n'avait jamais autant faibli.") };
        }

        static void BuildQuests()
        {
            Quests.Add(new QuestDef
            {
                id = "q_veille", title = "La nuit de la Veille", main = true, type = QuestType.Talk,
                giver = "maelle", turnIn = "orso", xp = 20, gold = 10, rewardItem = "potion_soin", rewardCount = 2,
                summary = "Parler à Orso, près de la porte de l'est.",
                offer = new[] { "Te voilà. Ce soir, c'est ta Veille : une nuit de garde au phare.", "Sauf que la lanterne s'est éteinte à l'aube. Seule. Sans un souffle de vent.", "Va voir Orso, à la porte de l'est. Il a vu quelque chose." },
                done = new[] { "Maëlle t'envoie ? Alors elle a peur, elle aussi.", "J'ai vu une silhouette dans la brume. Pas un bruit. Pas de visage.", "Tiens. Un Veilleur, ça tient debout." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_loups", title = "Des hurlements à la lisière", main = true, type = QuestType.Kill, target = "loup", count = 5,
                giver = "orso", turnIn = "orso", prereq = "q_veille", xp = 60, gold = 25, rewardItem = "arme_veilleur", rewardCount = 1,
                summary = "Chasser 5 loups gris à la Lisière des Saules.",
                offer = new[] { "Depuis que la flamme est morte, les loups sortent de la forêt.", "Chasse-en cinq avant qu'ils n'arrivent aux maisons." },
                progress = new[] { "Cinq loups. Pas un de moins." },
                done = new[] { "Tu as vu leurs yeux ? Ils n'avaient pas faim. Ils avaient peur.", "Cette arme était à un Veilleur. Elle est à toi. Retourne voir Maëlle." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_remedes", title = "Remèdes de brume", type = QuestType.Collect, target = "chapeau", count = 4,
                giver = "marchande", turnIn = "marchande", xp = 40, gold = 20, rewardItem = "potion_mana", rewardCount = 2,
                dropMob = "champignon", dropChance = 0.65f,
                summary = "Rapporter 4 chapeaux de champignon rôdeur à Ysolde.",
                offer = new[] { "Les chapeaux des champignons rôdeurs calment la fièvre de brume.", "Rapporte-m'en quatre. Je paie, et je te garde mes meilleures fioles." },
                progress = new[] { "Quatre chapeaux. Ils traînent près des hautes herbes." },
                done = new[] { "Parfaits. Ça sent la pluie d'avant… Tiens, c'est pour toi." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_mousse", title = "La mousse qui rampe", type = QuestType.Kill, target = "slime", count = 6,
                giver = "forgeron", turnIn = "forgeron", xp = 55, gold = 20, rewardItem = "armure_ecailles", rewardCount = 1,
                summary = "Éliminer 6 slimes de mousse à l'est de la Lisière.",
                offer = new[] { "Des slimes de mousse bouffent mon charbon, à l'est de la Lisière.", "Écrases-en six. J'ai une cotte qui attend quelqu'un depuis trop longtemps." },
                progress = new[] { "Six slimes. Vise bien, ça glisse." },
                done = new[] { "Beau travail. Cette cotte attendait depuis vingt ans. Porte-la mieux que lui." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_cerf", title = "Le Cerf blanc", main = true, type = QuestType.Kill, target = "cerf", count = 1,
                giver = "maelle", turnIn = "maelle", prereq = "q_loups", xp = 150, gold = 60, rewardItem = "embleme", rewardCount = 1,
                summary = "Vaincre le Grand Cerf blanc, au sud-est de la Lisière.",
                offer = new[] { "Les loups fuyaient le Grand Cerf blanc. Il gardait la forêt. Quelque chose l'a rendu fou.", "Il est au bout du sentier, au sud-est. Quand il se cabre, écarte-toi.", "Libère-le. Et regarde ce qu'il porte dans ses bois." },
                progress = new[] { "Le Cerf t'attend au bout du sentier. Quand le sol rougit, bouge." },
                done = new[] { "Une lanterne brisée, pendue à ses bois… Celle du Veilleur disparu.", "Alors c'est vrai. Ce qui est descendu il y a vingt ans est en train de remonter.", "Prends cet emblème. Et reviens me voir : la brume vient de bouger, à l'est." }
            });
            // --- Marais des Lanternes
            Quests.Add(new QuestDef
            {
                id = "q_chemin", title = "Le chemin du marais", main = true, type = QuestType.Talk,
                giver = "maelle", turnIn = "oriane", prereq = "q_cerf", xp = 40, gold = 0,
                summary = "Sortir de la Lisière par l'est et trouver Oriane, à l'entrée du Marais des Lanternes.",
                offer = new[] { "La brume s'est retirée de l'est de la Lisière. Elle n'a jamais fait ça.", "Au bout du sentier, il y a le marais. Et une femme qui y vit encore.", "Dis-lui que c'est moi qui t'envoie." },
                done = new[] { "Maëlle ? Vingt ans qu'elle attend pour envoyer quelqu'un.", "Tu as vu les lanternes, en venant ? Les mortes, je veux dire." }
            });
            Quests.Add(new QuestDef
            {
                id = "q_balises", title = "Les balises éteintes", main = true, type = QuestType.Do, target = "balise", count = 3,
                giver = "oriane", turnIn = "oriane", prereq = "q_chemin", xp = 180, gold = 60, rewardItem = "potion_soin", rewardCount = 2,
                giveItem = "braise_veille", teachWord = "ess",
                summary = "Rallumer les 3 balises du Marais avec la Braise de Veille (îlot sud, îlot est, îlot nord).",
                offer = new[]
                {
                    "Trois balises tiennent encore debout. Sud, est, nord.",
                    "Prends cette braise. Rallume-les, et la porte de la chapelle te laissera passer.",
                    "Une balise allumée, c'est un endroit sûr. Souffle là, pas ailleurs.",
                    "Si une lueur te parle, ne réponds pas. Les Échos répètent tout ce qu'on dit."
                },
                progress = new[] { "Trois balises. Je les compte chaque soir, je saurai." },
                done = new[]
                {
                    "Trois. « Ess », comme comptaient les passeurs.",
                    "(Du bout de sa perche, elle trace trois points dans la vase.)",
                    "Tu l'as entendue ? Il n'y a plus de cloche là-haut depuis vingt ans.",
                    "Quelque chose t'attend là-dedans. Et il veut que tu le saches."
                }
            });
            Quests.Add(new QuestDef
            {
                id = "q_avaleuse", title = "Ce que boit la brume", main = true, type = QuestType.Kill, target = "avaleuse", count = 1,
                giver = "oriane", turnIn = "orso", prereq = "q_balises", xp = 400, gold = 120, takeItem = "flamme_mere",
                summary = "Descendre sous la Chapelle engloutie et rapporter la flamme mère.",
                stepConds = new[] { "flag:vu_chapelle", "boss:sonneur", "boss:avaleuse" },
                stepTexts = new[] { "Entrer dans la Chapelle engloutie, au nord-est du Marais.", "Vaincre le Sonneur noyé, dans le chœur de la chapelle.", "Descendre sous la chapelle, derrière l'autel.", "Rapporter la flamme mère à Orso, au village." },
                offer = new[] { "La flamme mère brûlait sous la chapelle. Ancel y descendait chaque hiver.", "Si elle est éteinte, ton phare ne se rallumera jamais.", "Descends. Et ne te fie pas aux lumières, en bas." },
                progress = new[] { "Sous la chapelle. Derrière l'autel. Vas-y avant que je change d'avis." },
                // Chapitre 1 : le rendu ne finit plus le jeu. Le phare se rallume en bleu, puis Orso propose « La nuit bleue ».
                done = new[]
                {
                    "C'est elle. Je reconnaîtrais cette flamme entre mille.",
                    "Regarde… le phare se rallume.",
                    "…Elle est bleue. Elle brûle, mais elle ne chauffe pas.",
                    "(Orso souffle sur la flamme. Une fois. Deux fois. Elle ne bouge pas.)",
                    "Elle ne s'éteint pas. Une flamme, ça s'éteint toujours. Toujours."
                }
            });
            Quests.Add(new QuestDef
            {
                id = "q_leurres", title = "Des leurres pour Gaël", type = QuestType.Collect, target = "leurre_falot", count = 4,
                giver = "pecheur", turnIn = "pecheur", prereq = "q_chemin", xp = 90, gold = 40, rewardItem = "parchemin_portail", rewardCount = 3,
                dropMob = "crapaud", dropChance = 0.6f,
                summary = "Rapporter à Gaël 4 leurres de crapaud-falot (Marais des Lanternes).",
                offer = new[] { "Les crapauds du marais pêchent avec une lanterne sur la tête.", "Rapporte-m'en quatre. Je veux voir ce que mes poissons regardent." },
                progress = new[] { "Quatre leurres. Attention, ça crache." },
                done = new[] { "Pose-les là… Tiens. Ils se tournent tout seuls. Vers le nord.", "…Comme mes poissons. Garde tes parchemins, petit. Moi, je ne pêche pas ce soir." }
            });
            BuildQuestsChapter1();
        }

        /// Chapitre 1 : 3 quêtes principales de l'acte III et 5 secondaires (chapitre1-textes.md § 5 ; chiffres :
        /// chapitre1-equilibrage.md § 8). Une ligne qui commence par « ( » ou « # » se lit sans nom (récit) ;
        /// « {e:id} » est une phrase des Échos, en glyphes (Langue.cs).
        static void BuildQuestsChapter1()
        {
            Quests.Add(new QuestDef
            {
                id = "q_lison", title = "La lanterne de papier", type = QuestType.Collect, target = "lanterne_papier", count = 1,
                giver = "enfant", turnIn = "enfant", prereq = "q_cerf", xp = 40, gold = 15, rewardItem = "ruban_lison", rewardCount = 1,
                rewardItem2 = "page_ancel_1",
                summary = "Retrouver la lanterne de papier de Lison, près des pierres levées de la Lisière.",
                offer = new[]
                {
                    "Le vent a pris ma lanterne de papier, hier soir. Jusqu'aux grosses pierres de la forêt.",
                    "Maman veut pas que j'y aille. Toi, t'as le droit.",
                    "Une fois, je l'avais déjà perdue. C'est l'homme sans visage qui me l'a rendue."
                },
                progress = new[] { "Près des grosses pierres. Elle est rouge, avec un chat dessus." },
                done = new[]
                {
                    "Ma lanterne ! …Hé. C'est pas mon papier. Mon chat a disparu.",
                    "Il l'a encore réparée. Tu vois que j'ai pas rêvé.",
                    "Garde la feuille écrite, moi je redessinerai un chat. Et prends mon ruban.",
                    "Il porte chance. Mais seulement si on revient."
                },
                readWho = "Journal d'Ancel, page 1",
                readAfter = new[] { "« La flamme penche vers le nord. Pas un souffle de vent. Orso dit que c'est la fatigue. »", "« Je descends demain. Seul : il faut quelqu'un en haut. — A. »" }
            });
            Quests.Add(new QuestDef
            {
                id = "q_tourbe", title = "Cœurs de tourbe", type = QuestType.Collect, target = "coeur_tourbe", count = 3,
                giver = "apothicaire", turnIn = "apothicaire", prereq = "q_chemin", xp = 100, gold = 50,
                rewardItem = "potion_soin_grande", rewardCount = 3, rewardItem2 = "anneau_tourbe",
                dropMob = "tourbier", dropChance = 0.75f, dropMsg = "Le cœur de tourbe bat encore dans ta main.",
                summary = "Rapporter à Mahaut 3 cœurs de tourbe, pris sur les tourbiers.",
                offer = new[]
                {
                    "J'ai une fiole pour chaque mal. Presque. Il me manque celle des mauvais rêves.",
                    "Depuis que la lanterne est morte, la moitié du village fait le même. Moi comprise.",
                    "Il me faut des cœurs de tourbe. Pris sur un tourbier, et qui battent encore."
                },
                progress = new[] { "Trois cœurs. Ils le portent à gauche, comme nous." },
                done = new[]
                {
                    "Pose-les là. …Tu entends ? Ils battent ensemble.",
                    "Pas au rythme de ton cœur. À un autre, plus lent. Plus loin.",
                    "Le rêve, c'est une lumière au nord. Elle attend qu'on lui réponde.",
                    "Tiens, tes fioles. Le remède, je le garde pour moi."
                }
            });
            // Le journal : proposé par Orso dès qu'on a une page, rendu seulement après « L'œil s'ouvre ». La
            // progression se compte sur les pages possédées (la page 3 a pu être ramassée avant la quête).
            Quests.Add(new QuestDef
            {
                id = "q_pages", title = "Le journal d'Ancel", type = QuestType.Do, target = "page", count = 4,
                items = new[] { "page_ancel_1", "page_ancel_2", "page_ancel", "page_ancel_4" },
                giver = "orso", turnIn = "orso", xp = 200, gold = 0, rewardItem = "insigne_veille", rewardCount = 1,
                offerCond = "item:page_ancel_1|item:page_ancel_2|item:page_ancel|item:page_ancel_4", turnInCond = "quest:q_oeil",
                summary = "Retrouver les 4 pages du journal d'Ancel et les rapporter à Orso.",
                offer = new[]
                {
                    "Montre. …C'est son écriture. Il écrivait petit, pour ne pas gâcher le papier.",
                    "Il avait un carnet entier, cet hiver-là. Ramène-moi les pages que tu trouves.",
                    "Toutes. Même celles que je n'aurai pas envie de lire."
                },
                progress = new[] { "Il écrivait partout. Dans les doublures, sous les pierres. Cherche." },
                done = new[]
                {
                    "Quatre pages. La dernière, l'encre est encore fraîche.",
                    "Cette nuit-là, on était deux là-haut. Il m'a laissé la lanterne du phare et il a pris la sienne.",
                    "J'avais dix-sept ans. J'ai attendu trois nuits, comme Joris. Puis plus personne n'a attendu.",
                    "Celui qui ne remonte pas, on l'appelle le Veilleur disparu. Celui qui reste en haut, on ne l'appelle pas.",
                    "Son insigne. Il l'avait posé sur la rambarde. Je n'ai jamais osé le porter. Toi, tu peux."
                }
            });
            // La nuit bleue : acceptée, elle fait tomber la nuit (Game.NightFalls) ; les étapes sont les meutes du
            // village de nuit (PackDef.clearFlag), puis le Passeur.
            Quests.Add(new QuestDef
            {
                id = "q_nuit", title = "La nuit bleue", main = true, type = QuestType.Kill, target = "passeur", count = 1,
                giver = "orso", turnIn = "orso", prereq = "q_avaleuse", xp = 200, gold = 100,
                rewardItem = "potion_soin_grande", rewardCount = 2,
                summary = "Tenir Brumeval jusqu'à l'aube.",
                stepConds = new[] { "flag:nuit_place", "flag:nuit_forge", "flag:nuit_auberge", "boss:passeur" },
                stepTexts = new[] { "Chasser les Éteignoirs de la place.", "Dégager la forge de Bram.", "Dégager le seuil de l'auberge.", "Vaincre ce qui sort de l'étang de Gaël.", "Retrouver Orso à la porte de l'est." },
                offer = new[]
                {
                    "Tu entends ? Plus un chien n'aboie.",
                    "La brume monte du marais. Elle vient droit sur la lumière.",
                    "Les volets se ferment. Toi, reste dehors avec moi."
                },
                progress = new[] { "Ils soufflent les lanternes une à une. Ne leur laisse pas la rue." },
                done = new[]
                {
                    "L'aube. Elle a pris son temps.",
                    "Ce passeur… C'est lui qui a fait traverser Ancel, cet hiver-là.",
                    "Sibre a frappé chez moi avant le jour. Il ne frappe jamais. Va le voir."
                }
            });
            Quests.Add(new QuestDef
            {
                id = "q_oeil", title = "L'œil s'ouvre", main = true, type = QuestType.Kill, target = "ancel", count = 1,
                giver = "portails", turnIn = "orso", prereq = "q_nuit", xp = 450, gold = 150,
                giveItem = "braise_veille",         // redonnée seulement si le groupe ne l'a plus (vieille sauvegarde)
                summary = "Franchir la porte du Guetteur, sous la chapelle.",
                stepConds = new[] { "flag:vu_galerie", "flag:prop_pierre_galerie", "flag:" + FlagLanterns, "boss:ancel" },
                stepTexts = new[] { "Passer le portail de Sibre, vers la Galerie des Veilleurs.", "Déchiffrer la Pierre d'Écho de la Galerie.", "Rallumer les 4 lanternes de la Galerie des Veilleurs.", "Affronter le Veilleur sans visage, dans la Salle de l'Œil.", "Rapporter la lanterne d'Ancel à Orso." },
                offer = new[]
                {
                    "Tu as vu la crypte. Je t'avais dit qu'on causerait.",
                    "Cette nuit, tous mes portails se sont réveillés. La lumière bleue leur parle.",
                    "Un nouveau respire sous la chapelle, derrière la pierre tiède. Je t'ouvre le chemin jusqu'à la porte.",
                    "Après, c'est la porte du Guetteur. Elle est ouverte."
                },
                progress = new[] { "Le portail respire encore. Il te mènera à la porte du sceau." },
                done = new[]
                {
                    "Cette lanterne… Je l'ai vue partir, il y a vingt ans.",
                    "Il est vivant ? Il t'a dit quelque chose ? Pour moi ?",
                    "…Il a tenu sa Veille. Évidemment. C'est tout lui.",
                    "En partant, il m'avait dit : « Si un jour elle brûle bleu, souffle-la. »",
                    "J'ai soufflé. Elle n'a pas voulu. Vingt ans à attendre, et je n'ai pas su faire ça."
                }
            });
            Quests.Add(new QuestDef
            {
                id = "q_fer", title = "Du fer de Veilleur", type = QuestType.Collect, target = "fer_veille", count = 3,
                giver = "forgeron", turnIn = "forgeron", prereq = "q_nuit", xp = 150, gold = 60,
                dropMob = "armure_veille", dropChance = 0.75f, teachWord = "kel", rewardShards = 30, rewardWeaponLv = 12,
                summary = "Rapporter à Bram 3 fers de veille, pris sur les armures de la Galerie.",
                offer = new[]
                {
                    "Les armures de la Galerie… C'est mon père qui les forgeait. Une par Veilleur, pour la tombe.",
                    "Sibre dit qu'elles marchent. Rapporte-moi leur fer. Trois morceaux.",
                    "Je veux voir son poinçon. Savoir ce qu'il forgeait vraiment."
                },
                progress = new[] { "Trois fers. Il signait sous l'épaule gauche, toujours." },
                done = new[]
                {
                    "C'est bien sa marque. Une lanterne, et un trait dessous.",
                    "Ce trait, les vieux l'appelaient « kel ». Fermé. Forgé pour tenir fermé.",
                    "Pas pour protéger celui qui est dedans. Pour garder dedans ce qu'il portait.",
                    "Les Veilleurs prenaient la brume sur eux, toute une vie. Il leur forgeait de quoi la garder.",
                    "Tiens. Je l'ai forgée cette nuit. Sans trait dessous."
                }
            });
            Quests.Add(new QuestDef
            {
                id = "q_sceau", title = "Ce que voit la pierre", type = QuestType.Collect, target = "eclat_sceau", count = 3,
                giver = "joaillier", turnIn = "joaillier", prereq = "q_nuit", xp = 150, gold = 80, rewardItem = "jeton_aubin", rewardCount = 1,
                dropMob = "oeil_brume", dropChance = 0.6f, dropElite = 1f, offerCond = "flag:prop_sceau_guetteur",
                summary = "Rapporter à Aubin 3 éclats de sceau, pris sur les yeux de brume de la Galerie.",
                offer = new[]
                {
                    "Tu as posé la main sur le sceau du Guetteur. Je le vois à tes ongles.",
                    "Toute ma vie, j'ai refusé d'ouvrir certaines pierres. Celle-là, je veux l'ouvrir.",
                    "Les yeux qui gardent la Galerie en sont taillés. Rapporte-m'en trois éclats."
                },
                progress = new[] { "Trois éclats. Ne les regarde pas trop longtemps. Eux, si." },
                done = new[]
                {
                    "Pose-les sur le velours. Ne les retourne pas.",
                    "…On voit à travers. Pas mon établi. De la neige, très loin. Et des feux sur des tours.",
                    "Je les enferme. Personne n'ouvrira cette boîte. Pas même moi.",
                    "Pour la peine, je t'imprime un pouvoir. Gratuitement. Une fois."
                }
            });
            // Fin du chapitre (ChapterEndQuest) : rendue à la conversation suivante. Pendant le rendu, le phare passe
            // au doré (2e ligne) et une lumière bleue s'allume au nord (5e ligne) : voir Game.FinaleLine.
            Quests.Add(new QuestDef
            {
                id = "q_rallumer", title = "Rallumer la Veille", main = true, type = QuestType.Talk,
                giver = "orso", turnIn = "orso", prereq = "q_oeil", xp = 300, gold = 200, takeItem = "lanterne_ancel",
                summary = "Rallumer le phare avec Orso, avec la braise d'Ancel.",
                offer = new[]
                {
                    "La braise est chaude. Vingt ans dans une lanterne, et elle est chaude.",
                    "On va remplacer le bleu. Toi et moi, comme une vraie Veille.",
                    "Va voir qui tu veux voir avant. Je t'attends ici."
                },
                progress = new[] { "Quand tu veux. La flamme bleue ne bougera pas d'ici." },
                done = new[]
                {
                    "Tiens la lanterne droite. Doucement.",
                    "(La braise touche la mèche. Le bleu recule, se tord, puis s'éteint d'un coup.)",
                    "…Elle chauffe. Tu sens ? Elle chauffe.",
                    "Attends. Là-bas, au nord. Tu le vois, toi aussi ?",
                    "(Très loin, au-dessus de la brume, une lumière bleue vient de s'allumer.)",
                    "Quelqu'un nous répond.",
                    "(Au pied du phare, dans la brume, des lueurs s'allument une à une.)",
                    "{e:ancel_fin}"
                }
            });
        }

        static void AddProp(PropDef d)
        {
            d.flag = "prop_" + d.id;
            Props[d.id] = d;
        }

        /// Objets à toucher du Marais et du donjon. Les textes sont courts : on les lit en plein danger.
        static void BuildProps()
        {
            string cold = "La balise est froide et éteinte. Il faudrait une flamme pour la rallumer.";
            AddProp(new PropDef { id = "balise_sud", name = "Balise du sud", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, quest = "balise", sfx = "balise_allumee", group = FlagBeacons });
            AddProp(new PropDef { id = "balise_est", name = "Balise de l'est", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, quest = "balise", sfx = "balise_allumee", group = FlagBeacons });
            AddProp(new PropDef { id = "balise_nord", name = "Balise du nord", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, quest = "balise", sfx = "balise_allumee", group = FlagBeacons });
            AddProp(new PropDef { id = "coffre_nord", name = "Coffre", verb = "Ouvrir", kind = PropChest, item = "bottes_echassier", gold = 40, sfx = "coffre" });
            AddProp(new PropDef { id = "coffre_secret", name = "Coffre du passeur", verb = "Ouvrir", kind = PropChest, item = "medaillon_passeur", item2 = "parchemin_portail", count2 = 2, sfx = "coffre", blue = true });
            AddProp(new PropDef { id = "coffre_chapelle", name = "Coffre", verb = "Ouvrir", kind = PropChest, item = "potion_soin", count = 3, item2 = "potion_mana", count2 = 1, gold = 60, sfx = "coffre" });
            AddProp(new PropDef
            {
                id = "page_ancel", name = "Lutrin de l'ossuaire", verb = "Lire", kind = PropNote, item = "page_ancel",
                lines = new[] { "Une page arrachée, d'une écriture serrée.", "« Ce n'est pas la brume qui nous prend. Quelqu'un, derrière, attend qu'on éteigne tout. — Ancel »" }
            });
            AddProp(new PropDef { id = "feu_veille", name = "Feu de veille", verb = "Allumer", kind = PropFire, heal = 1f, sfx = "balise_allumee" });
            AddProp(new PropDef
            {
                id = "sceau_guetteur", name = "Porte scellée", verb = "Examiner", kind = PropNote,
                lines = new[] { "Un œil gravé dans une lanterne.", "La pierre est tiède… comme si quelqu'un, derrière, venait d'y poser la main." },
                // Chapitre 1 : une fois la nuit bleue finie, la porte est entrouverte (sortie 2 du Puits).
                altCond = "quest:q_nuit",
                altLines = new[] { "L'œil gravé est ouvert.", "La pierre est froide, maintenant.", "{e:sceau}" }
            });
            AddProp(new PropDef { id = "coffre_boss", name = "Coffre de l'Avaleuse", verb = "Ouvrir", kind = PropChest, cond = "boss:avaleuse", item = "croc_avaleuse", gold = 150, sfx = "coffre" });
            BuildPropsChapter1();
        }

        /// Chapitre 1 : objets à toucher de la Lisière, du Marais, du village, de la Galerie et de la Salle de l'Œil
        /// (chapitre1-textes.md § 3, § 4, § 6 ; cases : chapitre1-cartes.md et tools/maps.py).
        static void BuildPropsChapter1()
        {
            // --- Lisière : la lanterne de Lison, seulement pendant sa quête.
            AddProp(new PropDef
            {
                id = "lanterne_lison", name = "Lanterne de papier", verb = "Ramasser", kind = PropNote, item = "lanterne_papier", cond = "encours:q_lison",
                lines = new[] { "Une lanterne de papier, coincée entre deux pierres levées. Elle n'a pas pris l'eau.", "Le papier déchiré a été remplacé par une page pliée, couverte d'une écriture serrée.", "On y lit le mot « nord ». Le reste est trop serré pour le lire ici." }
            });
            // --- Marais : la cape de l'îlot secret et la page 2.
            AddProp(new PropDef
            {
                id = "cape_ilot", name = "Cape de Veilleur", verb = "Examiner", kind = PropNote, item = "page_ancel_2", sfx = SfxPagePick,
                lines = new[]
                {
                    "Une vieille cape de Veilleur, pliée sur la pierre. Elle est sèche, au milieu de l'eau.",
                    "Une page est glissée dans la doublure.",
                    "« Joris m'a fait traverser sans un mot. Il reviendra me chercher dans trois nuits. »",
                    "« Il a compté sur ses doigts, à la façon des passeurs : ess. »",
                    "« Il a promis. Je n'aurais pas dû le laisser promettre. — A. »"
                }
            });
            // --- Village : la lanterne du Passeur (refaire le combat de la nuit), une fois la nuit bleue finie.
            AddProp(new PropDef
            {
                id = "lanterne_passeur", name = "Lanterne du Passeur", verb = "Allumer", kind = PropReplay, cond = "quest:q_nuit", replayMap = NightMap,
                confirm = "Allumer la lanterne du Passeur ? La nuit retombera sur Brumeval.", sfx = "balise_allumee"
            });
            // --- Galerie des Veilleurs : 4 lanternes de Veilleurs (comme les balises), la Pierre d'Écho, le socle
            // effacé, la page 4, le coffre. La 1re lanterne (Aude, au vestibule) sert de feu de veille.
            string cold = "La lanterne est froide. Il faudrait une flamme.";
            AddProp(new PropDef { id = "statue_aude", name = "Lanterne de Veilleur", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, sfx = "balise_allumee", group = FlagLanterns,
                lines = new[] { "Sur le socle : « Aude. La première Veille. Elle a allumé la flamme mère. »" } });
            AddProp(new PropDef { id = "statue_mathurin", name = "Lanterne de Veilleur", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, sfx = "balise_allumee", group = FlagLanterns,
                lines = new[] { "Sur le socle : « Mathurin. Onze hivers sans dormir. »" } });
            AddProp(new PropDef { id = "statue_helis", name = "Lanterne de Veilleur", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, sfx = "balise_allumee", group = FlagLanterns,
                lines = new[] { "Sur le socle : « Hélis. Elle a planté les trente-deux balises. »" } });
            AddProp(new PropDef { id = "statue_ancel", name = "Lanterne de Veilleur", verb = "Allumer", kind = PropBeacon, need = "braise_veille", needMsg = cold, heal = 0.5f, sfx = "balise_allumee", group = FlagLanterns,
                lines = new[] { "Sur le socle : « Ancel. » Pas de nombre d'hivers. Le nom est gratté au couteau, récemment." } });
            AddProp(new PropDef
            {
                id = "pierre_galerie", name = "Pierre d'Écho", verb = "Déchiffrer", kind = PropEcho, words = "aul ten han", sfx = "pierre_echo",
                lines = new[]
                {
                    "Une stèle fendue. En haut, des signes de lumière. En bas, des lettres anciennes, rongées par l'eau.",
                    "Les lettres disent : « …ci dorment les Veil… Ils ont tenu la flamme. Ils gardent la porte. »",
                    "Le même texte, deux fois. Sous chaque mot lisible, un signe lui répond.",
                    "{e:pierre_galerie}",
                    "Trois signes se laissent relier. Le début est brisé.",
                    "Sur la tranche, une flèche gravée pointe vers le nord."
                },
                lines2 = new[]
                {
                    "Les lettres disent : « …ci dorment les Veil… Ils ont tenu la flamme. Ils gardent la porte. »",
                    "{e:pierre_galerie}",
                    "Sur la tranche, une flèche gravée pointe vers le nord."
                }
            });
            AddProp(new PropDef
            {
                id = "socle_efface", name = "Socle sans statue", verb = "Examiner", kind = PropNote,
                lines = new[] { "À côté de la statue d'Aude, un socle vide. Le nom a été effacé au burin.", "Il reste un signe, que le burin n'a pas pu entamer.", "{e:socle}", "Le même œil que sur la porte du Puits." }
            });
            AddProp(new PropDef
            {
                id = "page_galerie", name = "Main de statue", verb = "Lire", kind = PropNote, item = "page_ancel_4", sfx = SfxPagePick,
                lines = new[]
                {
                    "Une page glissée entre des doigts de pierre. L'encre est fraîche. Les lettres tremblent.",
                    "« Je ne sais plus compter les hivers. Je pousse, la porte tient. »",
                    "« Ils écrivent avec de la lumière. Ces mots-là, je les ai déjà entendus. Enfant. »",
                    "« Il ne vit pas en bas. Il regarde de très loin, et il attend un signal. »",
                    "« Si quelqu'un lit ceci : n'allume rien de bleu. — A. »"
                }
            });
            AddProp(new PropDef { id = "coffre_galerie", name = "Coffre de la Galerie", verb = "Ouvrir", kind = PropChest, item = "potion_soin_grande", count = 2, item2 = "parchemin_portail", count2 = 1, gold = 120, sfx = "coffre" });
            // --- Salle de l'Œil : feu de l'antichambre (point de retour), mur gravé, 4 brasiers (jamais sauvegardés :
            // tous allumés à chaque chargement de la carte).
            AddProp(new PropDef { id = "feu_oeil", name = "Feu de veille", verb = "Allumer", kind = PropFire, heal = 1f, sfx = "balise_allumee" });
            AddProp(new PropDef
            {
                id = "mur_compte", name = "Mur gravé", verb = "Examiner", kind = PropNote,
                lines = new[] { "Des traits gravés par paquets de cinq. Des centaines. Des milliers.", "Les derniers paquets ne sont pas finis. Quelqu'un a cessé de compter." }
            });
            foreach (var b in new[] { "brasier_no", "brasier_ne", "brasier_so", "brasier_se" })
                AddProp(new PropDef { id = b, name = "Brasier", verb = "Allumer", kind = PropBrazier, need = "braise_veille", needMsg = "Il faut la Braise de Veille.", sfx = "balise_allumee" });
        }

        static void BuildMaps()
        {
            var v = new MapDef { id = "brumeval", name = "Brumeval", level = 1, rows = MapBrumeval, music = "village" };
            v.exits['1'] = new ExitDef { map = "lisiere", spawn = '<' };
            v.npcs['a'] = "maelle"; v.npcs['i'] = "aubergiste"; v.npcs['m'] = "marchande"; v.npcs['b'] = "forgeron";
            v.npcs['p'] = "portails"; v.npcs['o'] = "orso"; v.npcs['e'] = "enfant"; v.npcs['f'] = "pecheur";
            // Bêta 0.11 : Solenn devant la maison de l'ouest (voisine de la forge), Aubin sur l'herbe en face de la
            // maison de l'est, Mahaut au coin de la place près du puits, le Colporteur sous la lanterne du carrefour sud.
            v.npcs['u'] = "armuriere"; v.npcs['k'] = "joaillier"; v.npcs['h'] = "apothicaire"; v.npcs['v'] = "colporteur";
            // Chapitre 1 : la lanterne du Passeur, sur la rive sud de l'étang, une fois la nuit bleue finie.
            v.PropAt(21, 15, "lanterne_passeur");
            Maps[v.id] = v;

            var l = new MapDef { id = "lisiere", name = "Lisière des Saules", level = 2, rows = MapLisiere };
            l.exits['1'] = new ExitDef { map = "brumeval", spawn = '>' };
            // Sortie est vers le Marais : fermée par la brume tant que « Le Cerf blanc » n'est pas rendue (l'arène
            // reste donc fermée pendant le combat). La brume couvre les cases 29-30, lignes 9 à 12.
            l.exits['2'] = new ExitDef
            {
                map = "marais", spawn = '<', cond = "quest:q_cerf",
                lockMsg = "Une brume épaisse barre le passage vers l'est.",
                openMsg = "La brume s'est retirée : un sentier part vers l'est.",
                gate = new[] { 29, 9, 29, 10, 30, 10, 29, 11, 30, 11, 29, 12 }
            };
            l.mobs['w'] = "loup"; l.mobs['c'] = "champignon"; l.mobs['s'] = "slime"; l.mobs['x'] = "cerf";
            // Meutes de 3 à 5 (23 monstres : 8 loups, 6 champignons, 9 slimes). Cases vérifiées praticables et
            // atteignables par tools/maps.py. Aucune à moins de 7 cases de l'arrivée ; les deux premières (coude
            // ouest du sentier, puis devant le tronc couché au nord) sont des trios de champignons, puis les loups
            // sur le sentier (sous la 2e lanterne, puis avant l'arène), les slimes à l'écart (pré de l'étang, sud
            // de l'arène). Le Cerf repère à 6 cases : seule la meute de slimes du sud est presque à sa portée.
            l.packs = new[]
            {
                new PackDef { mob = "champignon", cells = new[] { 8, 7, 9, 7, 9, 8 } },
                new PackDef { mob = "champignon", cells = new[] { 12, 4, 13, 4, 13, 3 } },
                new PackDef { mob = "loup", cells = new[] { 14, 7, 15, 7, 14, 8, 15, 8 } },
                new PackDef { mob = "loup", cells = new[] { 19, 9, 20, 9, 21, 9, 20, 10 } },
                new PackDef { mob = "slime", cells = new[] { 13, 11, 13, 12, 14, 12, 13, 13, 14, 13 } },
                new PackDef { mob = "slime", cells = new[] { 19, 14, 20, 14, 21, 14, 22, 14 } }
            };
            // Chapitre 1 : la lanterne de papier de Lison, au pied de la pierre levée du sud-est (pendant sa quête).
            l.PropAt(26, 13, "lanterne_lison");
            Maps[l.id] = l;

            // --- Marais des Lanternes (specs/marais.md § 3). Route éclairée par le sud (échassiers, crapauds qui
            // tirent sur la passerelle, puis le Grand Tourbier et ses follets), vieille passerelle sombre par le
            // nord (Ancien Lanternier, échassiers). Les 3 balises ouvrent la porte de la chapelle.
            var m = new MapDef { id = "marais", name = "Marais des Lanternes", level = 6, rows = MapMarais, musicAlt = "mystere", ambience = "ambiance_marais" };
            m.exits['1'] = new ExitDef { map = "lisiere", spawn = '>' };
            m.exits['2'] = new ExitDef
            {
                map = "chapelle", spawn = '<', cond = "flag:" + FlagBeacons,
                lockMsg = "La porte est prise dans une brume froide. Il faut rallumer les trois balises.",
                openMsg = "La brume se lève devant la porte de la chapelle."
            };
            m.npcs['n'] = "oriane";
            m.props['y'] = "balise_sud"; m.props['q'] = "balise_est"; m.props['j'] = "balise_nord";
            m.PropAt(9, 2, "coffre_nord");
            m.PropAt(17, 8, "coffre_secret");
            m.PropAt(15, 8, "cape_ilot");       // chapitre 1 : la cape de Veilleur et la page 2, à côté du coffre du passeur
            m.packs = new[]
            {
                new PackDef { mob = "echassier", cells = new[] { 9, 12, 10, 13, 9, 14 } },
                new PackDef { mob = "crapaud", cells = new[] { 19, 12, 20, 14, 18, 14 } },
                new PackDef { mob = "tourbier", cells = new[] { 28, 11 }, elite = true, trait = TraitRooted, eliteName = "Grand Tourbier" },
                new PackDef { mob = "follet", cells = new[] { 26, 12, 27, 13, 29, 13 } },
                new PackDef { mob = "echassier", cells = new[] { 17, 4, 18, 5, 18, 4 } },
                new PackDef { mob = "lanternier", cells = new[] { 11, 2 }, elite = true, trait = TraitElder, eliteName = "Ancien Lanternier" }
            };
            Maps[m.id] = m;

            // --- Chapelle engloutie (donjon, étage 1). La cloche tombée bouche la nef : on la contourne par un
            // bas-côté (crapauds à l'ouest, lanterniers à l'est) jusqu'au chœur, où attend le Sonneur noyé.
            var c = new MapDef { id = "chapelle", name = "Chapelle engloutie", level = 7, rows = MapChapelle, music = "crypte", ambience = "ambiance_crypte", restFlag = "prop_feu_veille", restMap = "crypte" };
            c.exits['1'] = new ExitDef { map = "marais", spawn = '>' };
            c.exits['2'] = new ExitDef
            {
                map = "crypte", spawn = '<', cond = "boss:sonneur",
                lockMsg = "La cloche du Sonneur barre l'escalier.",
                openMsg = "La cloche roule sur le côté : l'escalier est dégagé."
            };
            c.mobs['r'] = "sonneur";
            c.props['z'] = "coffre_chapelle"; c.props['g'] = "page_ancel";
            c.packs = new[]
            {
                new PackDef { mob = "echassier", cells = new[] { 8, 14 }, elite = true, trait = TraitFast, eliteName = "Échassier-roi" },
                new PackDef { mob = "echassier", cells = new[] { 7, 13, 7, 15 } },
                new PackDef { mob = "tourbier", cells = new[] { 23, 14, 24, 13 } },
                new PackDef { mob = "crapaud", cells = new[] { 4, 6, 6, 7, 5, 8 } },
                new PackDef { mob = "lanternier", cells = new[] { 25, 6, 27, 7 } }
            };
            Maps[c.id] = c;

            // --- Puits des Lueurs (donjon, étage 2). Une galerie à colonnes (un tourbier devant, deux lanterniers
            // derrière), puis la salle ronde de l'Avaleuse, qui ne s'éveille que quand un héros y entre.
            var k = new MapDef { id = "crypte", name = "Puits des Lueurs", level = 8, rows = MapCrypte, music = "crypte", ambience = "ambiance_crypte", restFlag = "prop_feu_veille", restMap = "crypte" };
            k.exits['1'] = new ExitDef { map = "chapelle", spawn = '>' };
            // Chapitre 1 : la porte du sceau (mur est), entrouverte une fois la nuit bleue finie.
            k.exits['2'] = new ExitDef
            {
                map = "galerie", spawn = '<', cond = "quest:q_nuit",
                lockMsg = "La porte scellée ne bouge pas. Elle est tiède.",
                openMsg = "Le sceau s'est fendu : la porte est entrouverte."
            };
            k.mobs['x'] = "avaleuse";
            k.props['j'] = "feu_veille"; k.props['g'] = "sceau_guetteur"; k.props['z'] = "coffre_boss";
            k.packs = new[]
            {
                new PackDef { mob = "tourbier", cells = new[] { 10, 9 } },
                new PackDef { mob = "lanternier", cells = new[] { 12, 8, 13, 10 } }
            };
            Maps[k.id] = k;

            // --- Brumeval de nuit (acte III). Même image que le village, de nuit ; même grille (MapBrumevalNuit est
            // fabriquée à partir de MapBrumeval par tools/maps.py). Choisie à la place du village tant que « La nuit
            // bleue » est en cours (Game.ResolveMap), et pour refaire le Passeur (lanterne du Passeur). Les meutes
            // s'enchaînent en s'éloignant d'Orso ; le Passeur sort de l'étang quand elles sont toutes vaincues.
            var vn = new MapDef { id = "brumeval_nuit", name = "Brumeval, la nuit", level = 10, rows = MapBrumevalNuit, music = "nuit_bleue", musicAlt = "mystere", ambience = "ambiance_nuit" };
            vn.exits['1'] = new ExitDef
            {
                map = "lisiere", spawn = '<', cond = "quest:q_nuit",
                lockMsg = "La brume a pris la route de la Lisière. Pas cette nuit."
            };
            vn.npcs['o'] = "orso";
            vn.mobs['x'] = "passeur";
            vn.packs = new[]
            {
                new PackDef { mob = "eteignoir", cells = new[] { 21, 8, 22, 8, 22, 9, 23, 9, 23, 10 }, clearFlag = "nuit_place", clearMsg = "La place est dégagée." },
                new PackDef { mob = "eteignoir", cells = new[] { 11, 5, 12, 5, 13, 6, 14, 5, 15, 6 }, clearFlag = "nuit_auberge", clearMsg = "Le seuil de l'auberge est dégagé." },
                new PackDef { mob = "cirier", cells = new[] { 7, 9, 4, 10, 10, 10 }, clearFlag = "nuit_forge", clearMsg = "La forge est dégagée." }
            };
            Maps[vn.id] = vn;

            // --- Galerie des Veilleurs (acte III). Trois lacets : allée basse de l'ossuaire, nef des statues, allée des
            // bannières. 4 lanternes de Veilleurs à rallumer avec la Braise de Veille ; elles lèvent la grille du fond.
            // La 1re lanterne (Aude, au vestibule) est le point de retour après une défaite.
            var gv = new MapDef { id = "galerie", name = "Galerie des Veilleurs", level = 10, rows = MapGalerie, music = "galerie", musicAlt = "crypte", ambience = "ambiance_crypte", restFlag = "prop_statue_aude", restMap = "galerie",
                enterMsg = "Des statues, alignées dans le noir. Chacune tient une lanterne morte." };
            gv.exits['1'] = new ExitDef { map = "crypte", spawn = '>' };
            gv.exits['2'] = new ExitDef
            {
                map = "oeil", spawn = '<', cond = "flag:" + FlagLanterns,
                lockMsg = "Une grille de fer ferme le fond. Quatre lanternes éteintes la regardent.",
                openMsg = "La grille remonte dans un grincement de chaînes."
            };
            gv.props['j'] = "statue_aude"; gv.props['q'] = "statue_mathurin"; gv.props['y'] = "statue_helis"; gv.props['n'] = "statue_ancel";
            gv.props['g'] = "page_galerie"; gv.props['z'] = "coffre_galerie";
            gv.PropAt(3, 15, "pierre_galerie");
            gv.PropAt(2, 12, "socle_efface");
            gv.packs = new[]
            {
                new PackDef { mob = "eteignoir", cells = new[] { 9, 13, 10, 14, 9, 15, 11, 13 } },
                new PackDef { mob = "armure_veille", cells = new[] { 16, 13, 17, 15 } },
                new PackDef { mob = "oeil_brume", cells = new[] { 25, 15, 27, 13 } },
                new PackDef { mob = "cirier", cells = new[] { 17, 8, 16, 10, 18, 10 } },
                new PackDef { mob = "eteignoir", cells = new[] { 8, 8, 9, 9, 7, 10, 9, 10 } },
                new PackDef { mob = "armure_veille", cells = new[] { 13, 3 } },
                new PackDef { mob = "oeil_brume", cells = new[] { 2, 2 }, elite = true, trait = TraitElder, eliteName = "L'Œil-Sentinelle" },
                new PackDef { mob = "armure_veille", cells = new[] { 19, 3 }, elite = true, trait = TraitRooted, eliteName = "Le Porte-Bannière" },
                new PackDef { mob = "cirier", cells = new[] { 22, 2, 22, 4 } }
            };
            Maps[gv.id] = gv;

            // --- Salle de l'Œil (arène finale). Antichambre et feu de veille à l'ouest, arène ronde à l'est (entrée par
            // l'ouest seulement, Ancel s'éveille à la colonne 16), 4 brasiers dans les pans coupés, l'œil au mur du
            // fond, passage du nord fermé (chapitre 2 : la carte « nord » n'existe pas encore, aucun repère n'est posé).
            // Après une défaite, on revient au feu et seul le boss est relevé (keepCleared).
            var so = new MapDef { id = "oeil", name = "Salle de l'Œil", level = 11, rows = MapOeil, music = "galerie", musicAlt = "crypte", ambience = "ambiance_crypte", restFlag = "prop_feu_oeil", restMap = "oeil", keepCleared = true };
            so.exits['1'] = new ExitDef { map = "galerie", spawn = '>' };
            so.exits['2'] = new ExitDef
            {
                map = "nord", spawn = '<', cond = "flag:chapitre2",
                lockMsg = "Une brume froide, qui sent la neige. Pas encore."
            };
            so.mobs['x'] = "ancel";
            so.props['j'] = "feu_oeil";
            so.props['a'] = "brasier_no"; so.props['b'] = "brasier_ne"; so.props['c'] = "brasier_so"; so.props['d'] = "brasier_se";
            so.PropAt(1, 11, "mur_compte");
            so.packs = new[]
            {
                new PackDef { mob = "eteignoir", cells = new[] { 9, 8, 10, 9, 9, 10, 11, 8, 11, 10 } }
            };
            Maps[so.id] = so;
        }
    }
}

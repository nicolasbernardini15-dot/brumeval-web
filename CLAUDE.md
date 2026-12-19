# Les Veilleurs de Brumeval — consignes du projet

RPG 2D vu de dessus (Unity 6.7, 6000.7.1f1), projet perso de Nicolas. Il retrouve les sensations des action-RPG mobiles des années 2010 (groupe de 3, villages, quêtes, donjons, boss), mais c'est un **jeu original** : monde, noms, histoire, personnages, images et musiques à nous. Ne jamais copier un jeu existant (noms, personnages, cartes, textes, visuels).

Bêta web : https://nicolasbernardini15-dot.github.io/brumeval-web/ (jouée sur iPhone 16e, Safari, à l'horizontale).

## Avec Nicolas
- Français, tutoiement, direct et concis (il lit sur téléphone). Pas de jargon.
- Rien d'envoyé, publié, acheté ou supprimé sans son accord explicite.
- Avant toute génération IA (image, musique, voix) : demander la qualité si elle manque, chiffrer tous les modèles, attendre son accord.
- Corriger soi-même les défauts repérés avant de livrer.
- Le code du jeu s'écrit avec le modèle Fable.

## Architecture
- `Assets/Scripts` : tout le jeu. Il se construit seul au lancement (`Game.Boot`), aucune scène à préparer.
  - `Database.cs` : tout le contenu (classes, compétences, monstres, objets, quêtes, PNJ, cartes). Ajouter du contenu = ajouter des données ici.
  - `MapData.cs` : grilles de collision 32 x 18, **générées** par `tools/maps.py` (ne pas modifier à la main).
  - `MapData.cs` se régénère par `python3 tools/maps.py` (5 cartes : brumeval, lisiere, marais, chapelle, crypte). Le script vérifie, carte par carte, PNJ, objets à toucher, sorties, meutes et boss.
  - `World.cs` (cartes, PNJ, objets à toucher `Prop`, brume des sorties fermées `ExitGate`), `Actor.cs` (héros, monstres, IA, compétences, coup de base en 3 temps, attaques annoncées des monstres), `Game.cs` (groupe, quêtes, objets, drapeaux, sauvegarde PlayerPrefs, musique), `Hud.cs` (interface IMGUI tactile), `Art.cs` (images), `Fx.cs` (effets en réserve d'objets, chiffres de dégâts, annonces au sol, tirs), `InputBridge.cs` (tactile + clavier).
  - `Loot.cs` : butin (réglages, générateur d'objets à propriétés, butin au sol `GroundLoot`, coffre de l'auberge), élites, relèvement, emplacements de sauvegarde. Partie de `Database` (classe partielle).
  - `Aspects.cs` (bêta 0.13) : légendaires. Partie de `Database` (raretés, catalogue des 32 aspects, générateur de légendaires, qualité, impression : tous les réglages sont en tête du fichier) et partie de `Game` (recueil des aspects, garde-chance, un seul légendaire par héros, conversion des anciennes sauvegardes). Ne jamais renommer un id d'aspect. `specs/legendaires-0.13.md`.
  - `ActorAspects.cs` : suite d'`Actor` (classe partielle). L'aspect actif du héros (`aspect`, `aspV`, `Asp(id)`), les contrôles (`Control` : étourdi, gelé, ralenti ; ébranlé pour les boss), et le code de chaque aspect. `Actor.cs` n'y fait que des appels d'une ligne (« Asp… »).
  - `Encyclopedie.cs` : encyclopédie. Partie de `Database` (textes des fiches dans `BuildEncTexts`, la seule table à retoucher ; index calculé au démarrage) et partie de `Game` (découvertes, points dorés, sauvegarde). `HudEncyclopedie.cs` (suite de `Hud`) : l'onglet, et les dessins communs des légendaires (liseré de rareté, étoile, lignes d'aspect). `specs/encyclopedie-0.13.md`.
  - `Feel.cs` : toutes les valeurs du ressenti des combats (arrêt sur image, secousses, recul, flash, chiffres, poses, morts). Régler ici, pas dans `Actor`.
  - `Marchands.cs` (suite de `Game`) : boutiques, vitrines magiques, rachat, amélioration, récupération, identification, ré-enchantement, sacs fermés. `HudShop.cs` (suite de `Hud`) : la fenêtre des marchands.
  - `Rig.cs` / `RigProfils.cs` : squelettes d'animation (maillage déformé par des os, par profil de silhouette), option « Animations détaillées ». `specs/squelettes.md`.
  - `DebugCheats.cs` : raccourcis de test, éditeur seulement (F5 XP, F6 Marais, F7 Chapelle, F8 Puits, F9 Lisière, F10 un légendaire, F11 recueil complet).
- Fenêtre de menu : 5 onglets (Sac, Compétences, Quêtes, Encyclopédie, Réglages). En jeu, 4 icônes rondes en haut à droite (Sac, Compétences, Quêtes, Réglages) ; l'Encyclopédie n'a pas d'icône : l'icône Sac la rouvre quand c'est le dernier onglet consulté. L'écran Sac réunit l'inventaire et l'équipement (le héros et ses 6 emplacements à gauche, la grille à droite, une bulle à côté de l'objet touché).
- Touches : I ou C = Sac, K = Compétences, L = Encyclopédie, Échap = Réglages, T = portail, Tab = changer de héros, Espace = attaque, Maj = mobilité, 1 2 3 = compétences, R = potion, E = parler.
- Sauvegarde : `SaveData.fileVer` vaut 6 depuis la bêta 0.13 (une sauvegarde plus ancienne est convertie une fois au chargement).
- Écran de jeu : le centre appartient à l'action. Notifications en petit à gauche sous la quête, barre de boss fine en haut, noms affichés seulement de près. Garder cette règle pour tout ajout.
- Tout fichier de `Assets/Resources` est facultatif : le code a un repli quand une image ou un son manque. Garder cette règle.
- `Assets/Resources/Sprites` : `heros_<classe>.png` (feuille 2x2 : face, dos, gauche, droite), `heros_<classe>_profil.png` (facultative, 1024 x 512 : profil gauche, profil droit, immobiles, pieds joints), `fx_faisceau.png` (facultative : faisceau blanc à teinter du butin rare et légendaire), `heros_<classe>_marche1/2.png`, `heros_<classe>_attaque.png` (2x2 : armé de face, frappe de face, armé de profil droit, frappe de profil droit), `monstre_<id>.png`, `pnj_<id>.png` (dont armuriere, joaillier, apothicaire, colporteur), `carte_<zone>.png` (carte peinte d'un seul tenant, 16:9), `fx_coups.png` (2x2 blanc à teinter), `flamme_balise.png`.
- `Assets/Resources/UI` (cadres, cases, `coffre_ferme`, `coffre_ouvert`, `icone_sac`, `icone_competences`, `icone_quetes`, `icone_reglages`, et facultatives : `etoile_legendaire`, `plaque_bestiaire`, `plaque_objets`, `plaque_lieux`), `Assets/Resources/Icons` (`comp_<id>`, `obj_<id>`, `aspect_<categorie>`), `Assets/Resources/Sfx/<nom>.ogg`.
- `Assets/Resources/Music/<nom>.ogg` : titre, village, auberge, lisiere, marais, mystere, crypte (chapelle et puits), boss, victoire.
- `docs/` : version web compilée, publiée par GitHub Pages.

## Publier une version
1. Compiler sur le Mac de Nicolas : Unity > menu **Brumeval > Construire la version web** (sortie `build/WebGL/brumeval`).
2. Copier ce dossier dans `docs/`, envoyer sur `main` : GitHub Actions publie.
3. Tester le lien en ligne avant d'annoncer que c'est prêt.

## Le studio
Les métiers sont dans `.claude/agents/`. Chaîne normale d'une nouveauté :
`producteur` (découpe) → `game-designer` / `combat-designer` / `level-designer` / `narrative-designer` (conception) → `directeur-artistique` et `sound-designer` (ressources, avec chiffrage) → `programmeur-unity` (code) → `ux-mobile` (ergonomie tactile) → `testeur-qa` (vérification) → publication.
Feuille de route : `STUDIO.md`.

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
  - `World.cs` (cartes, PNJ), `Actor.cs` (héros, monstres, IA, compétences), `Game.cs` (groupe, quêtes, objets, sauvegarde PlayerPrefs, musique), `Hud.cs` (interface IMGUI tactile), `Art.cs` (images), `Fx.cs` (effets), `InputBridge.cs` (tactile + clavier).
- `Assets/Resources/Sprites` : `heros_<classe>.png` (feuille 2x2 : face, dos, gauche, droite), `monstre_<id>.png`, `pnj_<id>.png`, `carte_<zone>.png` (carte peinte d'un seul tenant, 16:9).
- `Assets/Resources/Music/<nom>.ogg` : titre, village, auberge, lisiere, mystere, crypte, boss, victoire.
- `docs/` : version web compilée, publiée par GitHub Pages.

## Publier une version
1. Compiler sur le Mac de Nicolas : Unity > menu **Brumeval > Construire la version web** (sortie `build/WebGL/brumeval`).
2. Copier ce dossier dans `docs/`, envoyer sur `main` : GitHub Actions publie.
3. Tester le lien en ligne avant d'annoncer que c'est prêt.

## Le studio
Les métiers sont dans `.claude/agents/`. Chaîne normale d'une nouveauté :
`producteur` (découpe) → `game-designer` / `combat-designer` / `level-designer` / `narrative-designer` (conception) → `directeur-artistique` et `sound-designer` (ressources, avec chiffrage) → `programmeur-unity` (code) → `ux-mobile` (ergonomie tactile) → `testeur-qa` (vérification) → publication.
Feuille de route : `STUDIO.md`.

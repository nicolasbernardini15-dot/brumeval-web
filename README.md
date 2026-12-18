# Les Veilleurs de Brumeval

RPG 2D vu de dessus (Unity), version bêta jouable dans le navigateur, iPhone compris.

**Jouer :** https://nicolasbernardini15-dot.github.io/brumeval-web/ (tourner l'iPhone à l'horizontale).

## Commandes
- iPhone : croix à gauche, attaque et compétences à droite, potions en bas, toucher un portrait pour changer de héros.
- Ordinateur : ZQSD/flèches, Espace attaque, 1-2-3 compétences, R potion, E parler, Tab héros, Échap menu.

## Contenu de la bêta
6 classes, groupe de 3 (mercenaire à l'auberge), village de Brumeval, Lisière des Saules, boss du Grand Cerf blanc, 5 quêtes, compétences et réglage IA, équipement, boutique, sauvegarde.

## Construction
1. Ouvrir le projet dans Unity 6.7 (6000.7.1f1).
2. Menu **Brumeval > Construire la version web** : la version web est créée dans `build/WebGL/brumeval`.
3. Copier ce dossier dans `docs/` et l'envoyer sur `main` : GitHub Actions la publie sur GitHub Pages.

## Arborescence
- `Assets/Scripts` : le jeu (se construit tout seul au lancement, aucune scène à préparer).
- `Assets/Resources/Sprites` : illustrations (héros en feuilles 2x2 face/dos/gauche/droite, monstres, PNJ, cartes peintes).
- `Assets/Resources/Music` : musiques.
- `tools/maps.py` : génère les grilles de collision calées sur les cartes peintes.

# Bêta 0.4 — Chapitre 1 « La lanterne éteinte », finition

Demande de Nicolas (18 déc. 2026) : « code-le pour qu'il soit comme une vraie bêta proche de la publication en finition, mais dans 1 chapitre. Le jeu test c'est nul. » Orientation : **horizontale** (confirmée). Cible : iPhone 16e, Safari, à l'horizontale ; doit aussi marcher au clavier sur Mac.

Le contenu du chapitre existe déjà (village, Lisière, 5 quêtes, boss Grand Cerf blanc). Cette version ne rajoute pas de zone : elle fait passer ce contenu de « prototype » à « jeu fini ». Aucune nouvelle image ni son généré (ils passeront par le chiffrage) : uniquement du code et des données.

## 1. Démarrage et fin (impression de vrai jeu)
- Écran titre : la carte peinte `carte_brumeval` en fond (assombrie, léger zoom lent), titre, sous-titre, boutons Continuer / Nouvelle partie / Options. Plus d'aide clavier en gros : une ligne discrète seulement sur ordinateur (pas sur mobile).
- Choix de classe : cartes lisibles en 16:9 et en 19,5:9, avec l'illustration de face du héros (case haut-gauche de `heros_<classe>.png`) et une phrase de rôle.
- Carton de chapitre au lancement d'une nouvelle partie : fondu noir → « Chapitre 1 — La lanterne éteinte » 2,5 s → intro.
- Fondu au noir (0,35 s) à chaque changement de carte, au chargement, et à la défaite du groupe.
- Fin de chapitre (après avoir rendu « Le Cerf blanc » à Maëlle) : `Hud.ShowChapterEnd()` déjà appelé dans `Game.FinishQuest`. Écran « Fin du chapitre 1 » avec temps de jeu, niveau du héros, monstres vaincus, quêtes terminées / 5 ; texte « Le Marais des Lanternes vous attend… (chapitre 2 en préparation) » ; boutons « Continuer à explorer » et « Écran titre ». Sauvegarde faite avant.
- Temps de jeu et monstres vaincus : à compter et à sauvegarder (ajouter des champs à `SaveData` sans casser les anciennes sauvegardes).

## 2. Interface horizontale propre
- Respecter `Screen.safeArea` (encoche et barre d'accueil de l'iPhone) : tout l'IMGUI se place dans la zone sûre, convertie en unités virtuelles (hauteur 720).
- Boutons ronds (attaque, compétences, esquive, potions) dessinés avec une texture de disque générée une fois (forme d'interface, pas une illustration), contour clair, état enfoncé visible (plus clair + légèrement réduit), recharge en arc ou en remplissage, coût en PM en petit.
- Nouveau bouton **Esquive** près de l'attaque (code déjà prêt : `Actor.Dodge`, `GKey.Dodge`). Recharge visible (1,6 s).
- Croix directionnelle → **manette** : par défaut flottante dans la moitié gauche basse de l'écran (le centre se pose là où le pouce touche), option « fixe » dans les options. Zone morte 15 %.
- Barre de boss : quand un boss a une cible, grande barre en haut au centre (nom, PV, couleur qui change en phase 2) à la place du bandeau de cible.
- Portraits du groupe : un peu plus compacts, PV/PM avec chiffres, icône de couronne ou contour pour le héros contrôlé.
- Suivi de quête : une seule ligne (quête principale en cours, sinon la plus récente), touchable pour ouvrir l'onglet Quêtes.
- **Flèche d'objectif** : petite flèche au bord de l'écran qui pointe vers le prochain objectif de la quête principale (PNJ à qui parler, sortie vers la Lisière, zone des loups, le Cerf). Disparaît quand l'objectif est à l'écran.
- Notifications : file de 3 messages max qui s'empilent et s'effacent en fondu, au lieu d'un seul toast qui se remplace.
- Dialogue : parchemin avec texte qui s'affiche lettre par lettre (un toucher = afficher tout, deuxième toucher = suivant), nom du PNJ, petite flèche qui pulse.
- Menus (Statut, Compétences, Équipement, Sac, Quêtes, Options) : mise en page qui tient dans 16:9 et 19,5:9, gros boutons, défilement au doigt quand la liste dépasse.
- Message « Tourne ton téléphone » si l'écran est en portrait (dans le jeu, et aussi en CSS dans `docs/index.html` n'est pas à faire ici : le build écrase `docs/`).

## 3. Combat plus vivant (sans nouvelles images)
- Flash **blanc** (pas rouge) sur la cible touchée ; teinte rouge courte seulement sur les héros.
- Mort des monstres : fondu + léger rétrécissement sur 0,4 s au lieu de disparaître d'un coup ; petite pluie de pièces dorées (particules simples) quand ils lâchent de l'or.
- Loups : petite **annonce** avant la morsure (recul de 0,25 s puis bond), pour que l'esquive serve.
- **Grand Cerf blanc** : 3 attaques distinctes + phase 2 sous 50 % PV.
  1. Coup de bois (corps à corps normal).
  2. Piétinement (existant : sol rouge 0,9 s, rayon 2,4).
  3. Charge : une ligne rouge s'affiche au sol vers la cible 0,8 s, puis le cerf fonce en ligne droite (s'arrête aux murs), dégâts 1,5x à tout ce qu'il traverse.
  Phase 2 : message « Le Cerf se cabre ! », teinte légèrement rouge, déplacement +20 %, attaques spéciales plus fréquentes, et le piétinement laisse 2 anneaux successifs.
  Les monstres ordinaires ne réapparaissent pas pendant le combat de boss.
- Petite secousse et arrêt sur image déjà codés (`Game.Damage`) : ajouter une option pour couper la secousse.

## 4. Confort et finition
- Options (onglet Système → « Options ») : volume musique, volume effets, manette flottante/fixe, secousses oui/non, sauvegarder, retour à l'écran titre. Réglages enregistrés dans `PlayerPrefs` séparément de la sauvegarde.
- Musique : fondu enchaîné 1 s entre deux morceaux ; la musique « auberge » pendant le choix de l'auberge.
- Astuces de première fois (une seule fois chacune, enregistrées) : premier monstre proche → « Maintiens Attaque : ton héros va au contact » ; premier point de compétence → « Menu > Compétences » ; premier PNJ à côté → « Touche Parler ».
- Défaite : fondu, message, retour au village (existant) sans perdre la progression des quêtes.
- Version affichée en bas de l'écran titre : « Bêta 0.4 ».

## Contraintes
- Unity 6000.7.1f1, tout par code, IMGUI, pas de paquet externe. Respecter l'architecture décrite dans `CLAUDE.md`.
- Ne pas casser les sauvegardes existantes (`brumeval_save_v1`).
- Performances web iPhone : pas d'allocation lourde par image, pas de `GetComponentsInChildren` par image.
- Compilation propre : aucune erreur, idéalement aucun avertissement.

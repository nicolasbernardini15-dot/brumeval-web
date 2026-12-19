# PRD — Boucle de jeu de Brumeval (3 chantiers)

Contexte : « Les Veilleurs de Brumeval », RPG Unity 2D illustré sombre, vue de dessus, orientation horizontale, mix Inotia 3 / Diablo 3, bêta web jouée sur iPhone (écran d'accueil, plein écran), sortie Steam visée.

Objectif : donner au joueur une raison de revenir (investissement + objectif proche + collection), sans timers payants ni pay-to-skip.

Règles générales :
- Lire d'abord le code existant et s'adapter à l'architecture en place (ne pas tout réécrire).
- Ne pas casser ce qui marche (combats de groupe, compétences, raretés, squelettes).
- Tout doit rester jouable au tactile sur iPhone en horizontal.
- Aucune monnaie premium, aucun timer d'attente.
- Fournir les fichiers modifiés en entier.

---

## 1. Hub évolutif (village central)

But : un lieu de retour qui se transforme avec la progression de l'histoire.

À faire :
- Un hub unique (village) avec des PNJ et des bâtiments : forge, auberge, marchand, bibliothèque (encyclopédie).
- Chaque bâtiment est verrouillé au départ et se débloque via une quête ou un jalon d'histoire (pas via de l'argent ou du temps d'attente).
- Chaque déblocage donne un bénéfice concret : forge = amélioration d'objets, auberge = changer de héros ou de groupe, marchand = stock plus large, bibliothèque = encyclopédie.
- Changement visuel visible à chaque déblocage (bâtiment réparé, lumière, nouveau PNJ).
- Les PNJ du hub ont de nouveaux dialogues après chaque jalon.
- État du hub sauvegardé.

Critère de réussite : après un donjon, le joueur revient au hub et voit au moins une nouveauté ou un objectif clair.

---

## 2. Donjon rejouable avec butin aléatoire

But : une boucle de 5 à 10 minutes, rejouable, qui fait chasser le prochain objet.

À faire :
- Un donjon généré ou assemblé à partir de salles, avec des combats de groupe, un mini-boss et un boss final.
- Butin aléatoire à 4 raretés colorées : blanc, bleu, jaune, orange. Chaque objet existe dans toutes les raretés.
- Légendaires (orange) avec un aspect qui change le gameplay (style Diablo 4). Un seul légendaire équipé par héros. Pas de bonus de panoplie.
- Difficulté par paliers : finir un palier débloque le suivant, avec un meilleur butin.
- Récompense de fin de donjon claire (écran de butin) et retour au hub.
- Les compétences montent de niveau à l'usage, avec un retour visible pendant et après le donjon.

Critère de réussite : le joueur peut enchaîner plusieurs donjons et avoir à chaque fois une chance réelle de trouver un nouvel objet qui change sa façon de jouer.

---

## 3. Collection / encyclopédie qui se remplit

But : donner un objectif à 1 ou 2 étapes en permanence, inspiré de l'encyclopédie de Dofus Rétro.

À faire :
- Une encyclopédie accessible depuis le hub (et via une icône dédiée, pas un bouton Menu).
- Sections : monstres, objets (dont légendaires), lieux, personnages, mots de la langue inconnue.
- Une entrée est grisée tant qu'elle n'a pas été rencontrée ou obtenue, puis se remplit (image, description, où la trouver).
- Compteur de complétion par section et global.
- Lien avec l'intrigue : des mots de la langue des créatures se débloquent via les quêtes, rencontres et objets anciens, et les dialogues des créatures deviennent peu à peu lisibles.
- Petite récompense à certains paliers de complétion (ex. cosmétique, objet, titre), jamais indispensable.

Critère de réussite : à tout moment, le joueur voit ce qui lui manque (une entrée grisée, un mot non traduit) et sait où aller le chercher.

---

## Ordre de travail proposé

1. Donjon rejouable avec butin (cœur de la boucle).
2. Encyclopédie (collection, objectif permanent).
3. Hub évolutif (met tout en valeur).

À la fin de chaque chantier : tester sur iPhone en horizontal, puis résumer ce qui a été fait et ce qui reste.

---

## Notes d'adaptation (ajoutées au moment de l'intégration, pas dans le PRD d'origine)

Ce qui existe déjà dans le code (bêta 0.15) et qu'il faut réutiliser, pas refaire :
- Raretés et légendaires : `Aspects.cs`, 4 raretés, 34 aspects, un seul légendaire par héros, aucun bonus de panoplie.
- Butin : `Loot.cs` (générateur d'objets à propriétés, butin au sol, coffre de l'auberge).
- Encyclopédie : `Encyclopedie.cs` et `HudEncyclopedie.cs`. Depuis la 0.14 elle est complète dès le début (choix de Nicolas : on voit les % de butin). Le PRD demande des entrées grisées jusqu'à la rencontre : c'est une décision à reprendre avec Nicolas. Seul le Lexique (langue des Échos, `Langue.cs`) est à découverte progressive aujourd'hui.
- Marchands, amélioration d'objets, ré-enchantement, identification : `Marchands.cs`, `HudShop.cs`.
- Le village existe (carte « brumeval », et sa version de nuit) ; pas encore de bâtiments verrouillés qui se débloquent.
- Pas de donjon généré : les 8 cartes sont fixes (grilles de `tools/maps.py`). Le donjon rejouable est un nouveau système.
- Les monstres et boss reviennent quand on quitte et revient sur une carte (0.14).

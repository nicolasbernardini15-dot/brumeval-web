# Studio Brumeval — feuille de route

## L'équipe (`.claude/agents/`)
| Métier | Rôle |
|---|---|
| producteur | Découpe les versions, tient cette feuille, protège le périmètre |
| game-designer | Progression, classes, objets, économie, équilibrage chiffré |
| combat-designer | Ressenti des combats, monstres et boss, refonte hack'n'slash |
| level-designer | Zones, grilles de collision, placement, arènes |
| narrative-designer | Histoire, quêtes, dialogues, continuité du mystère |
| directeur-artistique | Images (style validé), formats, intégration |
| sound-designer | Musiques Suno, bruitages ElevenLabs, intégration audio |
| programmeur-unity | Code C#, version web, performances (modèle Fable) |
| ux-mobile | Commandes tactiles, interface, lisibilité iPhone |
| testeur-qa | Tests avant publication, rapports de bugs |

## Fait — bêta 0.6 « Bond et meutes » (19 déc. 2026) — première version compilée (0 erreur) et testée une fois ; corrections du 1er test écrites, à recompiler
Demande de Nicolas : des combats plus dynamiques, façon hack'n'slash, au lieu du 1 contre 1. Réglages chiffrés : `specs/bond-et-meutes.md`. Uniquement du code et des données ; aucune image ni son généré ici.
- **Bond du Barbare** : à la place du bouton Esquive (même endroit, touche Maj), pour le Barbare seulement. 3 charges qui reviennent une à une en 2,5 s, sans PM. Saut de 3,5 cases au plus, 0,3 s en l'air (image qui monte, ombre au sol), intouchable pendant le saut. Direction de la manette, ou droit devant ; il fait toujours au moins 2 cases, ignore les ennemis collés au héros (moins de 1,5 case) et vise, dans un cône de 50°, l'atterrissage qui touche le plus d'ennemis. À l'atterrissage : onde de choc (dégâts, ralentissement, recul), secousse, poussière. Le bond s'arrête devant un mur et peut survoler un coin d'étang. Bouton avec 3 pastilles et un anneau de recharge. Son attendu : `comp_bond.ogg` (repli sur `coup`).
- **Tourbillon** : vraie toupie de 0,9 s, 3 coups sur tout ce qui entoure le Barbare, qui peut se déplacer pendant la rotation. Image qui tourne sur ses 4 directions et lame qui tourne autour de lui. Son attendu : `comp_tourbillon.ogg`.
- **Meutes** : la Lisière passe de 18 monstres isolés à 23 monstres en 6 meutes de 3 à 5. Aucune meute à moins de 7 cases de l'arrivée ; les deux premières sont des trios de champignons. Monstres ordinaires moins solides (PV -30 %, attaque -20 %), XP et or par tête réduits pour garder le même total sur la zone. Les meutes sont décrites dans `Database.cs` (`MapDef.packs`) ; la grille générée ne place plus que le boss.
- **Aggro de meute** : un monstre qui repère un héros ou prend un coup entraîne toute sa meute (5 cases).
- **Jetons d'attaque** : au plus 2 attaques de monstres ordinaires par tranche de 1,5 s sur un même héros ; les autres monstres tournent autour en attendant leur tour.
- **Cible des monstres** : le héros contrôlé en priorité tant qu'il est de niveau 1 à 3, et toujours plutôt que le soigneur (Prêtre) ; un monstre se retourne contre le héros contrôlé qui le frappe.
- **Encerclement** : plusieurs monstres sur la même cible se répartissent en anneau autour d'elle ; le premier arrive tout droit, les suivants se placent de part et d'autre.
- **Compagnons** : distancés de plus de 6 cases, ils courent deux fois plus vite jusqu'à revenir à 3 cases ; au-delà de 12 cases (ou coincés plus de 2,5 s), ils réapparaissent près du héros.
- Le Grand Cerf blanc n'a pas changé (il n'est ni ralenti ni repoussé par le Bond).

## Fait — bêta 0.5 « Héros, marche, sons par classe » (19 déc. 2026) — code écrit, à compiler et tester sur le Mac
Retours de Nicolas sur la 0.4. Uniquement du code : aucune image ni son généré, le jeu marche avec ou sans les nouveaux fichiers.
- **Choix du héros** : vrai écran de jeu à la place de la grille de cartes. Carte peinte floutée et assombrie, héros en grand (60 % de la hauteur) qui respire et pivote tout seul toutes les 2 s, halo à la couleur de la classe, socle, rangée de 6 médaillons (le choisi plus grand et doré), flèches de chaque côté, glissement du doigt, clavier (flèches, Entrée, Échap). Panneau à droite : nom, rôle, accroche, 4 barres animées (Vie, Attaque, Défense, Magie, comparées entre les 6 classes), 3 compétences, bouton « Commencer l'aventure ». Passage d'un héros à l'autre en 0,25 s.
- **Marche** : le code lit des feuilles optionnelles `heros_<classe>_marche1.png` et `heros_<classe>_marche2.png` (même format, même échelle et même cadrage que `heros_<classe>.png`). Cycle repos → marche1 → repos → marche2, environ 8 images par seconde selon la vitesse. Une seule feuille : repos ↔ marche. Aucune : rebond comme avant. Les 12 feuilles de marche sont arrivées dans `Assets/Resources/Sprites` le 19 déc. (1024 px, cadrage vérifié par mesure : têtes alignées à 2 px près sur les feuilles de repos) ; à valider à l'écran.
- **Sons par classe** : `attaque_<classe>` au départ du coup ou du tir, `impact_<classe>` quand un projectile touche, `comp_<compétence>` au lancement, `comp_piege_explosion`. Repli sur les sons génériques tant qu'un fichier manque. Légère variation de hauteur sur les sons de combat, compagnons à 55 % du volume, un même son ne s'empile plus plusieurs fois dans le même instant. Liste des 26 fichiers à produire : `specs/sons-classes.md`.

## Fait — bêta 0.4 « Chapitre 1, finition » (18 déc. 2026) — code écrit, à compiler et tester sur le Mac
Spécification : `specs/chapitre1-finition.md`. Aucune nouvelle image ni son : uniquement du code et des données.
- **Démarrage et fin** : écran titre sur la carte peinte (Continuer / Nouvelle partie / Options, « Bêta 0.4 »), choix de classe en cartes avec illustration et phrase de rôle, carton « Chapitre 1 — La lanterne éteinte », fondus au noir (carte, chargement, défaite), écran de fin de chapitre avec temps de jeu, niveau, monstres vaincus et quêtes. Temps de jeu et monstres vaincus sauvegardés (anciennes sauvegardes compatibles).
- **Interface horizontale** : tout dans la zone sûre de l'écran, boutons ronds (état enfoncé, recharge, coût en PM), bouton Esquive, manette flottante ou fixe, barre de boss, portraits compacts avec chiffres, suivi de quête sur une ligne (touchable), flèche d'objectif, 3 notifications empilées, dialogue lettre par lettre, menus à gros boutons avec défilement au doigt, message « Tourne ton téléphone ».
- **Boutons de menu** : ils lisent les mêmes touchers que le jeu (plus de clics simulés par Unity), pour marcher pareil au doigt et à la souris.
- **Combat** : flash blanc sur les monstres touchés, mort en fondu avec pluie de pièces, morsure des loups annoncée, Grand Cerf blanc à 3 attaques (coup de bois, piétinement, charge en ligne) et phase 2 sous 50 % de PV, pas de retour des monstres pendant le boss, secousses désactivables.
- **Confort** : options (volumes, manette, secousses, sauvegarde, écran titre) gardées à part de la sauvegarde, fondu enchaîné des musiques, musique de l'auberge, 3 astuces de première fois.
- **Bruitages** : point d'entrée prêt (`Game.Sfx(id)` lit `Assets/Resources/Sfx/<id>`). Il suffira de déposer les fichiers : coup, critique, esquive, mort_monstre, soin, niveau, quete, ui, pietinement, charge, boss_phase.

## Fait — bêta 0.3 (18 déc. 2026)
- 6 classes, groupe de 3, mercenaire à l'auberge, réglage IA par compétence.
- Village de Brumeval (8 PNJ), Lisière des Saules, boss Grand Cerf blanc, 5 quêtes.
- Équipement, sac, boutique, auberge, sauvegarde, mini-carte, bandeau de cible.
- Images définitives (héros 4 directions, monstres, PNJ, 2 cartes peintes), 8 musiques.
- Version web en ligne, testée au démarrage sur ordinateur.

## Problèmes connus
- Bêta 0.4 : compile sur le Mac (0 erreur) et premier test dans l'éditeur fait. Corrections du 1er retour écrites mais pas encore revues à l'écran : texte des dialogues au survol, place des notifications, caméra qui dépasse le bord de carte, carte peinte recalée sur la grille, flèche d'objectif hors des commandes.
- Cartes peintes : `Assets/Editor/CarteImport.cs` garde leur taille d'origine à l'import. À faire une fois sur le Mac : menu **Brumeval > Réimporter les cartes peintes**.
- Jamais testé au doigt sur un vrai iPhone (manette, boutons, zone sûre, mémoire, son).
- Combats et boss jamais joués de bout en bout : les réglages du Cerf (charge, 2e anneau, rythme en phase 2) et des loups sont des premières valeurs, à équilibrer (`MonsterDef` dans `Database.cs`).
- Flash blanc des monstres : il réutilise le shader des textes. À vérifier à l'écran ; si un rectangle blanc apparaît autour du monstre, le remplacer.
- Zone sûre : dans Safari, Unity peut ne pas signaler l'encoche ; la page web actuelle laisse déjà les marges, à confirmer sur l'iPhone.
- Bêta 0.5 : écrite sans compilateur, pas encore compilée ni vue à l'écran. À regarder en premier : l'écran de choix du héros en 16:9, 19,5:9 et 4:3 (visages dans les médaillons, texte du panneau, fond flouté), et le volume des combats à trois.
- Sons par classe : les 26 fichiers manquent (le code est prêt, repli sur les 11 sons génériques).
- Animation de marche : jamais vue à l'écran (rythme, saut d'image entre repos et marche). Chaque feuille de 1024 px pèse environ 4 Mo en mémoire sur l'iPhone ; seules celles des héros du groupe sont chargées (6 feuilles de plus pour un groupe de 3). Si Safari recharge la page, les réduire à 512 px.
- Bêta 0.6 : les corrections du 1er test (visée du Bond, placement des meutes, jetons, cibles, anneau) sont écrites sans compilateur, pas encore compilées ni jouées. À regarder en premier : la cloche du Bond et son ombre, le bouton Bond (pastilles, anneau), la toupie (lame, rythme des 3 coups), l'encerclement (monstres qui tournent autour de la cible sans trembler).
- Équilibrage des meutes : au 1er test, le groupe de niveau 1 tombait en 15 s à l'entrée. Corrigé par le placement, les jetons d'attaque et le choix de la cible, mais pas rejoué. Un héros contrôlé fragile (Archimage, Prêtre) reçoit maintenant tous les coups jusqu'au niveau 3 : à vérifier. Le Tourbillon (2,5 x l'attaque en tout) peut au contraire vider une meute d'un coup. Valeurs dans `Database.cs` et en tête de `Actor.cs`.
- Quête des chapeaux : 6 champignons seulement (65 % de chance chacun), il faut souvent attendre leur retour (25 s).
- Deux meutes voisines peuvent s'enchaîner (les loups du centre-est sont à 5 cases des deux meutes de slimes) : la carte est petite.
- La meute de slimes du sud est à 5 cases du Cerf (repérage à 6) : s'y battre côté est peut attirer le boss.
- Sons `comp_bond` et `comp_tourbillon` : fichiers absents à l'écriture du code (repli : `coup` pour le Bond, rien pour le départ du Tourbillon).
- Le Bond n'a pas de niveau, et un Barbare compagnon (non contrôlé) ne bondit pas : il suit en courant.
- Interface dessinée par code (formes simples) : pas encore de cadres illustrés.
- Le boss peut être attiré loin de son coin : il abandonne alors le combat et se soigne (comportement de la 0.3, non revu).
- Une sauvegarde faite hors de l'auberge reprend toujours au centre du village.
- Version web lourde (environ 80 Mo) : chargement long.
- La musique de la crypte n'est pas encore utilisée.
- Emblème d'éveil sans effet.
- Pas de message « Tourne ton téléphone » pendant le chargement de la page (à faire dans le modèle de page web, car le build écrase `docs/`).

## Prochaine étape proposée — valider la 0.6
1. Compiler sur le Mac, corriger les erreurs éventuelles, puis jouer la Lisière avec le Barbare (testeur-qa) : Bond, Tourbillon, meutes.
2. Déposer `comp_bond.ogg` et `comp_tourbillon.ogg` dans `Assets/Resources/Sfx` (sound-designer, après accord).
3. Équilibrage chiffré des meutes, classe par classe, puis du Cerf (game-designer, combat-designer).
4. Première partie de Nicolas sur iPhone : manette, bouton Bond, lisibilité des mêlées (ux-mobile).
5. Une compétence de mobilité pour les cinq autres classes, si le Bond plaît (combat-designer).
6. Alléger la version web (programmeur-unity).

## Plus tard
- Suite de la refonte hack'n'slash : combos, annonces pour tous les monstres, rôles variés, meutes mixtes et chefs de meute (combat-designer).
- Marais des Lanternes, Crypte du Guetteur (3 étages), boss final, prologue.
- Animations d'attaque.
- Emblèmes d'éveil, fusion à la forge, portails.
- Interface illustrée.
- Version iPhone native.

## Bruitages (19 déc. 2026)
11 bruitages générés avec ElevenLabs Sound Effects v3 (environ 27 crédits ElevenLabs) : coup, critique, esquive, mort_monstre, soin, niveau, quete, ui, pietinement, charge, boss_phase. Mono, OGG, normalisés au pic (clic d'interface et esquive plus discrets). Dans `Assets/Resources/Sfx`. À valider à l'oreille par Nicolas.

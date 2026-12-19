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

## Fait — grilles de collision recalées sur les cartes peintes (19 déc. 2026) — données seulement, à tester sur l'iPhone
Retour de Nicolas sur la 0.7 : « En bas à gauche dans le village, je ne peux pas aller parler au forgeron. Les chemins sont mal faits. » Les deux grilles 32 x 18 ont été redessinées case par case sur `carte_brumeval.png` et `carte_lisiere.png` (`tools/maps.py`, `MapData.cs` régénéré). Images de contrôle avant/après (cases bloquées en rouge) : `/mnt/user-data/outputs/grilles/`.
- **Ce qui était faux** : l'ancienne grille était décalée d'une demi-case à une case sur la peinture. Au village, on marchait dans le bas des maisons et dans les clôtures (lignes 4 et 8), l'herbe devant la forge était bloquée, et Bram (7,13) n'était joignable que par un couloir d'une case qui traversait les bougies, le pilier du portail et la clôture. À la Lisière, la falaise, le plateau, les buissons du sud-ouest et les pierres levées ne correspondaient pas à l'image ; trois meutes étaient posées dans des buissons, sur le tronc couché ou dans la falaise.
- **Village** : Bram est sur l'herbe à côté de sa forge (10,11), juste sous le grand chemin, on lui parle depuis le chemin. Maëlle attend devant son portillon (9,6), on lui parle depuis la place. Gaël au bord de l'étang (19,14), Orso à la sortie est (29,7), Ysolde sur son seuil (24,4). Les lanternes ne bloquent plus (poteaux fins). Quelques cases de clôture ou de pierre restent ouvertes exprès pour que le grand chemin fasse partout au moins 2 cases (détail dans les commentaires de `tools/maps.py`).
- **Lisière** : sentier, pré de l'étang et cercle de pierres calés sur l'image ; plateau du grand saule fermé (on n'y monterait que par un couloir d'une case) ; recoins d'une case entre les pierres levées fermés (le Cerf ne coince personne). Meutes déplacées sur le sol peint (`Database.cs`, `l.packs`) : 2e trio de champignons devant le tronc couché (12-13, 3-4), loups sous la 2e lanterne (14-15, 7-8) puis avant l'arène (19-21, 9-10). Les deux meutes de slimes et la 1re meute n'ont pas bougé.
- **Vérification** : `python3 tools/maps.py` parcourt maintenant la carte avec le vrai rayon du corps (0,28 case, `Actor.BodyRadius`) et la vraie portée de dialogue (1,7 case, `Game.TalkRange`) : les 8 PNJ, les 3 sorties, les 6 meutes et le Cerf sont atteints, aucune poche fermée. Le script liste aussi les passages d'une seule case.

## Fait — bêta 0.7 « Barre de combat et compétences à l'usage » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Spécification : `specs/menu-competences.md` (lot 1), plus les retours du test de la 0.6 sur iPhone. Uniquement du code et des données ; aucune image ni son généré.
- **Barre de combat** : Attaque, Mobilité (à la place d'Esquive), Compétence 1, Compétence 2, emplacement doré (Ultime ; avant le niveau 5 il reçoit une 3e compétence, contour gris), et un passif sans bouton. Clavier : Espace, Maj, 1, 2, 3. Un emplacement vide n'est pas dessiné. L'ultime prêt pulse en doré ; en recharge, son anneau doré se remplit.
- **Menu Compétences** (onglet du Menu, aussi par le bouton « Compétences de … » de l'onglet Statut) : à gauche les 6 emplacements, au milieu les compétences de la catégorie (bloquées : cadenas et « Niveau N requis »), à droite la fiche (niveau, barre d'XP, chiffres réels, coût, paliers 5 et 10, Équiper ou Retirer, IA). Toucher deux fois une compétence l'équipe. Bouton « Barre conseillée ». Même écran pour les compagnons. Le bouton Menu et le portrait clignotent tant qu'une nouvelle compétence n'a pas été regardée.
- **Progression à l'usage** : plus de points à répartir. Chaque compétence équipée gagne de l'XP quand elle sert (règles du §4 de la spec), niveaux 1 à 10, +5 % d'effet et -2 % de recharge par niveau. Messages : « Nouvelle compétence », « Ultime débloqué » (doré), « X passe niveau N » (regroupés, retenus pendant un boss), palier 5 en doré.
- **Attaque de base** : elle rend des PM quand elle touche (Barbare 3, les autres 2).
- **Contenu** : les compétences existantes, l'Esquive commune aux 6 classes, le Bond et le Pas de l'ombre en mobilité (Pas de l'ombre : 5 PM, 6 s, saut de 4 cases sans cible), une attaque de base par classe, et 6 ultimes au niveau 5 : Colosse, Rempart de lumière, Mille entailles, Tir de lanterne, Aube, Chute d'étoile. Paliers 5 codés pour toutes ces compétences (ultimes compris). Les paliers 10 sont affichés mais pas codés (lot 3).
- **Sauvegarde** : nouveaux champs (version 2). Une ancienne sauvegarde est convertie au chargement : niveaux gardés (1 à 5), points non dépensés distribués, barre conseillée, message d'information.
- **Bouton Attaque** (retour iPhone) : chaque appui donne toujours un coup visible, même sans cible (trace de lame, son de la classe). Mêlée : tous les ennemis dans un arc de 100° devant. Distance : le tir part dans la direction visée. Le héros ne s'approche tout seul que manette au repos, ennemi à moins de 4 cases.
- **Parler** (retour iPhone) : près d'un PNJ, le gros bouton devient « Parler » (doré) ; le petit bouton du milieu est supprimé. Un ennemi à moins de 3 cases : le bouton attaque. Touche E inchangée.
- **Sortie de la Lisière** (retour iPhone) : couloir élargi à 3 cases de haut (`tools/maps.py`, `MapData.cs` régénéré), aide qui fait glisser le héros dans une sortie quand la manette pousse vers elle, repère lumineux au sol sur chaque sortie avec le nom de la destination à l'approche.
- **Tourbillon** (retour iPhone) : image qui change de direction 12 fois par seconde avec un léger flou, lame rapide avec images fantômes, anneau de sillage, poussière projetée, éclat blanc sur chaque ennemi touché.
- **Bond** : c'est un vrai saut, il passe au-dessus des rochers, des murs et de l'eau. Il se pose au point visé, sinon sur la première place libre en reculant ; jamais hors carte, dans l'eau, dans un mur, ni dans une clairière fermée du décor.
- **Grand Cerf blanc** : 520 → 8 000 PV. Calcul (`niveau 6, compétences niveau 3, 70 % du temps à frapper`) : Barbare + Prêtre + Chasseur 141 dégâts/s, Barbare + Prêtre + Archimage 127, Voleur + Prêtre + Templier 130, Chasseur + Prêtre + Voleur 156, Barbare + Prêtre seuls 84. Soit 51 à 63 s à trois sur le papier (les compagnons lancent moins souvent que le calcul : viser 60 à 75 s en jeu), environ 95 s à deux.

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
- Bêta 0.7 : écrite sans compilateur, jamais compilée ni jouée. À regarder en premier : le menu Compétences en 16:9, 19,5:9 et 4:3 (textes coupés ?), le bouton doré, la trace du coup de base, le Tourbillon, la sortie de la Lisière, une ancienne sauvegarde.
- Bêta 0.7 : la sortie élargie de la Lisière déborde un peu sur le pied de l'arbre (ligne 3) et sur un buisson (ligne 5) de la carte peinte.
- Grilles (19 déc.) : l'entrée de la petite place du portail de Sibre (12-14, 15) ne fait qu'une case de haut, car la peinture n'a pas d'ouverture (clôture à droite, buissons en bas). Si le portail de ville ramène le groupe devant Sibre, on passera par là à chaque retour. Correctifs possibles : retoucher l'image (ouvrir la clôture droite en 14,13-14) au directeur-artistique, ou une aide générale au programmeur (le héros glisse vers l'ouverture quand il bute dans le coin d'un passage d'une case, comme pour les sorties).
- Grilles (19 déc.) : arène du Cerf = environ 7 x 6 cases dans le cercle de pierres, mais seulement 5 x 5 sans aucune pierre (les pierres peintes empiètent). À vérifier en jouant la charge du Cerf.
- Grilles (19 déc.) : jamais testées au doigt. À regarder en premier : parler à Bram, Maëlle et Ysolde, aller-retour village ↔ Lisière, entrée de la place du portail.
- Bêta 0.7 : sons des 6 ultimes absents (`comp_colosse`, `comp_rempart_lumiere`, `comp_mille_entailles`, `comp_tir_lanterne`, `comp_aube`, `comp_chute_etoile`) : repli sur `critique` (ou `soin` pour Aube). À commander au sound-designer, avec chiffrage.
- Bêta 0.7 : le Cerf à 8 000 PV n'a jamais été joué ; le combat dure 10 fois plus longtemps qu'avant, donc ses dégâts pèsent beaucoup plus. À rejouer avec 2 puis 3 héros (`MonsterDef` du cerf dans `Database.cs`).
- Bêta 0.7 : lot 2 (2e attaques, mobilités de classe, nouvelles compétences et passifs) et lot 3 (ultimes du niveau 10, paliers 10) pas commencés. Templier, Chasseur, Prêtre et Archimage n'ont pas encore de passif.
- Bêta 0.7 : au niveau 5, l'ultime prend l'emplacement doré ; le Templier perd donc sa Prière de lumière de la barre (elle reste dans la liste) tant que le joueur ne la remet pas.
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
- Interface dessinée par code (formes simples) : pas encore de cadres illustrés.
- Le boss peut être attiré loin de son coin : il abandonne alors le combat et se soigne (comportement de la 0.3, non revu).
- Une sauvegarde faite hors de l'auberge reprend toujours au centre du village.
- Version web lourde (environ 80 Mo) : chargement long.
- La musique de la crypte n'est pas encore utilisée.
- Emblème d'éveil sans effet.
- Pas de message « Tourne ton téléphone » pendant le chargement de la page (à faire dans le modèle de page web, car le build écrase `docs/`).

## Prochaine étape proposée — valider la 0.7
1. Compiler sur le Mac, corriger les erreurs éventuelles, puis jouer (testeur-qa) : bouton Attaque, Parler, sortie de la Lisière, Bond par-dessus un rocher, Tourbillon, menu Compétences, montée d'une compétence, ultime au niveau 5, chargement d'une ancienne sauvegarde.
2. Relecture tactile du menu Compétences et du bouton doré sur iPhone (ux-mobile).
3. Rejouer le Cerf à 8 000 PV et régler ses dégâts (combat-designer).
4. Sons des 6 ultimes et de la montée de compétence (sound-designer, après chiffrage et accord).
5. Lot 2 de `specs/menu-competences.md`.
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

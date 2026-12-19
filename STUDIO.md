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

## En cours
- **Bêta 0.14** (programmeur-unity) : monstres qui reviennent au changement de carte, boss refaisables, ramassage au bouton, 2 anneaux et une amulette, encyclopédie complète dès le début.
- **Chapitre 1 complet** (producteur, 19 déc. 2026) : spec `specs/chapitre1.md`. Objectif : de « Nouvelle partie » à « Fin du chapitre 1 » en 60 à 80 min pour un joueur qui découvre (aujourd'hui environ 40 min sur le papier, jamais chronométré). Acte III nouveau : la nuit bleue au village (mini-boss le Passeur noyé), la Galerie des Veilleurs, la Salle de l'Œil (boss final Ancel, le Veilleur sans visage), révélation, phare rallumé doré, ouverture vers le chapitre 2. 3 cartes nouvelles, 4 monstres, 2 boss, 3 quêtes principales, 5 secondaires.
  - Conception faite (textes V2, cartes, équilibrage, bible et langue des Échos). **Code écrit (bêta 0.15), sans compilateur** : à compiler et tester sur le Mac, puis ux-mobile, testeur-qa, publication. Détail ci-dessous.

## Plan validé par Nicolas (19 déc. 2026)
0.15d jambes du Barbare + gains de niveau (R1, R2) · 0.15e quêtes claires (R4, R5, R6) · 0.15f grande carte (R3) + allègement de `brumeval.data` · 0.16 donjon rejouable · 0.17 encyclopédie qui se remplit · 0.18 village qui évolue. Encyclopédie : monstres, lieux, personnages grisés jusqu'à la découverte, % de butin d'un monstre visibles une fois rencontré (décision du 19 déc., remplace le « tout visible » de la 0.14).

## Fait — bêtas 0.15e « Quêtes claires » et 0.15f « Grande carte » (19 déc. 2026) — compilées par le compilateur d'Unity (voir plus bas), à tester sur iPhone
- **R4, marqueurs** (`GameQuetes.cs`, `World.cs`) : principale = « ! » / « ? » doré et grand, secondaire = bleu argenté et plus petit, « ? » gris = en attente. Un PNJ qui a plusieurs quêtes montre la plus importante (`Game.NpcMark`). La fenêtre de proposition dit « Quête principale » ou « Quête secondaire » (`Hud.ChooseQuest`).
- **R6, butin visible** : la fenêtre de proposition montre XP, or et objets avant d'accepter ; même ligne dans le journal et, au toucher d'un PNJ, sur la grande carte (`Game.RewardLines`, `HudQuetes.QReward`, icônes des objets). Une arme rare de quête s'écrit « une arme rare de niveau N ».
- **R5, journal** (`HudQuetes.cs`) : l'onglet Quêtes a trois boutons, Principale, Secondaires, Carnet des Échos. Principale : quête en cours, « À faire » (à qui la rendre, avec la carte), étapes déjà faites, butin, bouton « Où aller ? » (ouvre la grande carte sur l'objectif), puis l'historique. Secondaires : en cours, disponibles (seulement les PNJ déjà rencontrés : drapeau `pnj_vu_<id>`, posé dans `Game.Talk`), terminées, avec lieu, donneur et butin. Le suivi en haut à gauche ouvre le bon sous-onglet.
- **R3, grande carte** (`HudCarte.cs`, `Mode.Map`) : toucher la mini-carte, touche M, ou « Où aller ? ». Carte peinte de la zone, icônes : M marchand, A auberge, C coffre, P portails, « ! » et « ? » des quêtes, sorties avec le nom de la carte visée (grises si fermées), boss (B) et élites comme sur la mini-carte, objets à toucher, groupe, objectif (losange doré). Légende à droite et fiche de l'icône touchée (PNJ : métier, quête, butin ; sortie : niveau de la zone, ce qui la ferme). Choix de conception : boss et élites visibles comme sur la mini-carte existante ; PNJ de la zone courante seulement.
- À tester sur iPhone : marqueurs au village (Orso a des quêtes des deux sortes), fenêtre de proposition, journal des deux sortes, toucher de la mini-carte, lisibilité des icônes, « Où aller ? » dans une autre zone que l'objectif.

## Fait — bêta 0.15d « Jambes du Barbare, gains de niveau » (19 déc. 2026) — code écrit sans Unity (vérifié par Roslyn hors Unity), à compiler et tester sur le Mac
- **R1, marche du héros dirigé** (`Actor.cs`, `Rig.cs`, `Database.cs`) : 4 causes. (1) Près d'une diagonale, la croix faisait basculer face/profil presque à chaque image : marge `DirKeep` (`Actor.ShownDir`), et le squelette prend la même vue (`Rig.vue`). (2) Le héros dirigé regardait l'ennemi proche même en marchant à l'opposé (marche à l'envers) : il regarde où il va tant que la croix pousse (`SteerHold`). (3) La case de repos de profil du Barbare a les jambes écartées (217 px entre les pieds contre 90 au profil immobile) : `ClassDef.profilPassage`, le passage de profil devient le profil pieds joints. (4) Croix à demi poussée : cycle trop rapide pour la vitesse, plancher `WalkRateMin` 0,6 → 0,3. À noter : l'Archimage a aussi un profil de repos écarté (184 px) ; `profilPassage` non mis faute de test.
- **R2, montée en puissance** (`HudNiveau.cs` nouveau, `Game.GainXp`, `Hud.cs`) : bandeau en haut au centre « Plus fort ! » avec, par héros, Vie/Attaque/Défense/Magie gagnées (attend la fin d'un dialogue) ; astuce unique (drapeau `vu_gains_niveau`) ; écran Sac : toucher les chiffres ouvre un tableau base / niveau / équipement / total et le gain par niveau de la classe.
- Archimage : `profilPassage` aussi (profil de repos écarté, 184 px ; pose de profil vérifiée à l'image).
- À tester sur iPhone : Barbare de profil gauche et droite, de dos, de face, en tournant la croix, croix à demi poussée, en marchant près d'un ennemi ; bandeau après une quête rendue ; tableau du Sac en 16:9.

## Fait — bêta 0.15 « Chapitre 1 complet » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Rien n'est publié : commits locaux. Tout fichier d'image ou de son nouveau est facultatif (replis en place).
- **Cartes** : 8 cartes (`tools/maps.py` -> `MapData.cs`) : village de nuit (`brumeval_nuit`), Galerie des Veilleurs (`galerie`), Salle de l'Œil (`oeil`), porte du sceau du Puits.
- **La nuit bleue** (`GameChapitre1.cs`) : acceptée chez Orso, le village devient sa carte de nuit (arrivée près d'Orso), 3 meutes (place, forge, auberge) ; la dernière tombée, l'étang bouillonne et le Passeur noyé sort (2 s). Aube, berceuse de Maëlle (mot « oun »), retour au village de jour. Combat refait par la lanterne du Passeur (ponton de Gaël) : nuit sans meutes, le Passeur sort 3 s après l'arrivée.
- **Galerie et Salle de l'Œil** : portail de Sibre vers l'entrée de la Galerie ; 4 lanternes de Veilleurs (statues) ouvrent la grille ; Pierre d'Écho (mots aul, ten, han). Le Veilleur sans visage : brasiers (+15 % de dégâts par brasier allumé, bouton « Allumer » même en plein combat), mouchage, noir complet (attaques 25 % plus rapides), phase 2 « L'œil s'ouvre ! », résistance sous 25 % de PV ou à 100 s (« Le Veilleur résiste ! », brasiers rallumés, une attaque spéciale sur trois annulée). Défaite : retour au feu de l'antichambre, seul le boss revient. Victoire : scène d'Ancel, lanterne d'Ancel, portail offert.
- **Fin du chapitre** : « Rallumer la Veille » chez Orso : phare doré à la 2e ligne, lumière bleue au nord à la 5e, cartons « Fin du chapitre 1 / La lanterne éteinte » puis « À suivre / Chapitre 2 : Les Feux du Nord », image `fin_chapitre1` (repli : Marais).
- **Contenu** : 4 monstres (Éteignoir, Armure en veille, Cirier pâle, Œil de brume), 2 élites nommées, 3 quêtes principales et 5 secondaires (`q_lison`, `q_tourbe`, `q_pages`, `q_fer`, `q_sceau`), objets et pages du journal, 2 aspects de boss (Dernier passage, Lanterne sourde : 34 aspects), légendaires propres du Passeur (15 %) et du Veilleur (18 %) avec garde (8e victoire de suite), Jeton d'Aubin (une impression offerte). Encyclopédie : textes, familles du Bestiaire, « Ce qu'il dit ».
- **Langue des Échos** (`Langue.cs`, `HudLangue.cs`) : 40 mots, 6 apprenables au chapitre 1, phrases en glyphes (atlas `UI/glyphes.png` ou `Glyphes/glyphe_<id>.png`, repli : le son en italique), bulles de combat rares (réglage « Paroles des Échos »), Carnet des Échos (onglet Quêtes, point doré), Lexique (6e sous-onglet de l'encyclopédie, seul à découverte progressive), 25 XP par phrase comprise.
- **Sauvegarde** : `fileVer` 8 ; une sauvegarde 7 se lit telle quelle (mots déjà acquis rattrapés une fois).
- **À tester d'abord** : compilation (`error CS`), nuit bleue de bout en bout, combat du Veilleur (bouton Allumer, résistance), dialogue en glyphes, ancienne sauvegarde 0.14.

## Fait — bêta 0.14 « Retours de jeu » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Retours de Nicolas après avoir joué la 0.13. Uniquement du code ; aucune image ni aucun son nouveau n'est nécessaire (replis en place). Rien n'est publié : commit local.

**1. Monstres : plus de réapparition par minuterie** (`Actor.cs`, `World.cs`)
- Un monstre vaincu ne revient plus au bout de 25 s. Une carte se repeuple quand on la quitte et qu'on y revient (elle est reconstruite au chargement), **boss compris** : on peut refaire le Cerf, le Sonneur et l'Avaleuse.
- Ce qui ne se rejoue pas : le légendaire garanti (1re victoire seulement), les quêtes, les sorties ouvertes, les coffres, les dialogues. L'histoire ne lit que la liste des boss vaincus (`Game.bosses`), jamais « le boss est-il debout ». La Flamme mère n'est plus redonnée une fois rendue à Orso.
- Musique de boss, barre de boss, « Victoire », XP et or : à chaque combat.
- Retour par le portail de ville : la carte est repeuplée, mais les monstres placés à moins de 7 cases du point d'arrivée ne reviennent pas pour cette visite (`PortalSafeRange`), pour ne pas reparaître au milieu d'une meute ou devant le boss.
- La règle « pas de retour de monstre près d'une balise allumée » n'a plus d'objet (retirée).

**2. Un légendaire propre à chaque boss** (`Aspects.cs`, `Database.cs`)
- Grand Cerf blanc : **Amulette de brume** (existante). Sonneur noyé : **Chaînon du Sonneur** (anneau, Coup de grâce). Avaleuse de lueurs : **Lueur avalée** (amulette, Braises de sentier). On ne les trouve que sur leur boss.
- 12 % à chaque victoire (`BossSignatureChance`), en plus des 3 objets ; et le légendaire garanti de la 1re victoire est celui-là 1 fois sur 4 (`SignatureInGuarantee`) si le héros visé peut le porter.
- Affiché dans l'encyclopédie, sur la fiche du boss et sur celle de l'objet, avec sa chance.

**3. Ramasser avec le bouton** (`Loot.cs`, `Game.cs`, `Hud.cs`)
- Les objets ne se ramassent plus en marchant dessus. À moins de 1,2 case d'un objet posé, **hors combat**, le gros bouton devient « Ramasser » (vert, image de l'objet en fond). Clavier : E, ou Espace quand le bouton le propose.
- « Hors combat » = aucun ennemi debout à moins de 4 cases du héros contrôlé, et pas de combat de boss (`PickFoeRange`, `Game.BossFight`). Sinon le bouton reste « Attaque » (E ramasse quand même).
- L'or se ramasse toujours tout seul (tout héros à moins de 2 cases). Les compagnons ne ramassent pas d'objets. Sac plein : message, l'objet reste au sol et le bouton redevient « Attaque » jusqu'à ce qu'on s'écarte.
- Objets de quête et objets clés : inchangés, ils vont droit dans le sac à la mort du monstre (jamais au sol).
- L'objet visé brille plus fort. Le doigt (ou la touche) qui vient de ramasser ne donne pas un coup dans le vide tant qu'il reste posé.

**4. Deux anneaux et une amulette** (`Database.cs`, `Loot.cs`, `Aspects.cs`, `Marchands.cs`, `Game.cs`, `Hud.cs`, `HudShop.cs`)
- 8 emplacements : Tête, Torse, Mains, Pieds à gauche du héros ; Arme, Amulette, Anneau 1, Anneau 2 à droite (4 cases de chaque côté dans l'écran Sac).
- Équiper un anneau : il va dans l'emplacement libre ; si les deux sont pris, il remplace le premier, ou celui qu'on touche sur le héros pendant que la bulle est ouverte (l'emplacement allumé suit, le bouton dit « Remplacer »).
- Aspects (proche de Diablo 4) : l'Amulette prend tout ; l'Anneau, l'offensif et la ressource. Tableau dans `specs/legendaires-0.13.md` § 3.1. « Un seul légendaire par héros » inchangé.
- Butin, vitrine d'Aubin (amulettes et anneaux), sacs du Colporteur (7 types, grille 4 + 3), amélioration chez Bram (rangée de 8), encyclopédie : tout suit. Images facultatives `UI/sil_amulette` et `UI/sil_anneau` (repli : `sil_bijou`).
- Sauvegarde : `fileVer` 7. Une sauvegarde à 6 emplacements se lit telle quelle : l'ancien bijou va à l'Amulette ou à l'Anneau 1 selon son type. Rien n'est perdu.

**5. Encyclopédie complète dès le début** (`Encyclopedie.cs`, `HudEncyclopedie.cs`)
- Plus de découverte progressive : plus de « ??? », plus de compteurs, plus de paliers rencontré / vaincu / étudié, plus de points dorés. Tout se consulte : monstres, élites nommées, boss, toutes les bases (4 raretés), légendaires nommés, 32 aspects, compétences, lieux, PNJ.
- Fiche d'objet : « Où l'obtenir » avec la chance par victoire sur chaque monstre (et sa version élite), les boss, les marchands et leurs prix, les vitrines, les sacs du Colporteur, les coffres, les quêtes. Pour une base : bouton « Rareté » (toutes, commun, magique, rare, légendaire).
- Fiche d'aspect : chance par victoire sur un monstre ordinaire, une élite, une élite nommée, un boss (chance de légendaire x tirage d'aspect), légendaire garanti, sacs fermés, légendaires nommés qui le portent, puis le recueil.
- Fiche de monstre : tout ce qu'il peut lâcher avec les %, base par base, les légendaires nommés un par un, les aspects par famille.
- Tous les chiffres sont calculés depuis les tables du jeu ; le tirage des aspects affiché passe par la même liste que le vrai tirage (`AspectPool`). Non comptés, et dit sur les fiches : la garde-chance et le légendaire garanti.
- Restent comme simple information : « Vaincus : n », « Déjà obtenu », « Au recueil ».
- Sauvegarde : les champs `encAspSeen`, `encNpcs`, `encNew` ne sont plus écrits ni lus (ignorés au chargement).

**Écarts avec la demande**
- L'Amulette de brume passe de 40 % (ancienne ligne de butin du Cerf) à 12 % par victoire, comme les deux autres ; en échange le Cerf se refait.
- Potions et parchemins tombés au sol se ramassent eux aussi avec le bouton (seul l'or est automatique).
- Images de l'encyclopédie : comme tout est visible dès le début (11 monstres, 13 PNJ, 5 cartes peintes), elle n'affiche plus les grandes images mais des vignettes de 192 points fabriquées à la demande (`Art.Thumb` / `Art.ThumbStep`), la grande image étant aussitôt rendue si le jeu ne s'en sert pas. Sans cela, feuilleter le Bestiaire et les Lieux chargeait plus de 100 Mo d'images (Safari sur iPhone recharge la page quand la mémoire grimpe). Un disque de couleur s'affiche une fraction de seconde en attendant la vignette.
- Le filtre « Pour mon groupe » de l'onglet Objets est éteint au départ (tout se consulte).
- Une seule base d'anneau pour l'instant (Anneau de cuivre) : tous les anneaux générés en partent.

## Fait — bêta 0.13 « Légendaires et encyclopédie » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Specs : `specs/legendaires-0.13.md`, `specs/encyclopedie-0.13.md`, textes : `specs/encyclopedie-textes-0.13.md`. Uniquement du code ; toutes les images et tous les sons attendus sont facultatifs (repli en place).

**Fichiers nouveaux** : `Aspects.cs` (réglages, catalogue des 32 aspects, générateur de légendaires, recueil, impression, conversion), `ActorAspects.cs` (suite d'`Actor`, devenu partiel : aspect actif, contrôles, code de chaque aspect), `Encyclopedie.cs` (textes, index, découvertes, sauvegarde), `HudEncyclopedie.cs` (onglet Encyclopédie, liseré et étoile des légendaires).

**Légendaires**
- Raretés blanc, bleu, jaune, orange. Magique : 1 ou 2 propriétés x 1,2 ; rare : 3 ou 4 ; légendaire : 4 x 1,1 et un aspect. Toute base existe dans les 4 raretés ; nom « base + suffixe » (« Hache du Vertige »).
- Chances : monstre 1 %, élite 6 %, élite nommée et boss 15 %, sac du Colporteur 7 %, vitrines 0. Première victoire sur un boss : 1er objet légendaire, pour un héros qui n'en porte pas. Garde-chance : 15 objets d'élite ou de boss sans légendaire, le suivant l'est.
- Un seul légendaire actif par héros (ordre Arme, Bijou, Torse, Tête, Mains, Pieds). Équiper un 2e : ligne orange dans la bulle, emplacement qui clignote, bouton « Échanger » à confirmer en 2 s ; l'ancien retourne au sac.
- 32 aspects (4 par classe, 8 communs), valeur selon la qualité (0 à 100, on sauvegarde la qualité). Boss et élites « Enraciné » : jamais étourdis ni gelés par un aspect, mais ébranlés (+10 % de dégâts subis). Gelé : +20 %.
- Les 7 anciens uniques sont des légendaires nommés (aspect fixe, mêmes chiffres, même id). Arme de Veilleur : Mèche à qualité 50 (80 %). L'Amulette de brume n'est plus vendue chez Aubin.
- Bram : démonter un légendaire met son aspect au recueil. Aubin : service « Aspects » (imprimer un aspect du recueil sur un rare ou un légendaire généré, 85 % de la qualité, `60 + 20 x niveau` or et 10 fragments).
- Au sol : faisceau orange de 6 cases, son à la pose (`butin_legendaire`, replis `butin_rare` puis `quete`), point orange sur la mini-carte, ligne à gauche. Cases : liseré de rareté, lueur qui respire et étoile pour l'orange.

**Encyclopédie** (onglet de la fenêtre, entre Quêtes et Réglages ; touche L)
- 5 sous-onglets : Bestiaire, Objets, Aspects (= le recueil), Compétences, Lieux (zones et PNJ). Pastilles de filtre, grille, fiche sur parchemin avec liens et « Retour ».
- Découverte progressive : monstre rencontré (il engage ou passe à 6 cases), vaincu (chiffres, butin, « Pour toi »), étudié (10 victoires, 1 pour un boss ou une élite nommée : notes de veille). Objet obtenu, aspect vu ou au recueil, PNJ à qui on a parlé, zone visitée. Points dorés sur ce qui n'a pas été regardé.
- Chances de butin, prix et fourchettes lus dans les tables du jeu. Sources de chaque objet calculées au démarrage.
- Ouvertures directes : en plein combat (bestiaire « Autour de toi », fiche de la cible), appui long de 0,5 s sur la barre de boss ou d'élite, bouton « Fiche » des bulles d'objet (Sac, marchands), bouton « Aspects » d'une fiche de compétence, bouton « Recueil » chez Aubin (on revient chez lui en refermant).
- L'icône Sac rouvre l'Encyclopédie quand c'est le dernier onglet consulté (elle n'a pas d'icône à elle).

**Sauvegarde** : champs en plus seulement (aspect et qualité de chaque objet généré, recueil, garde-chance, découvertes). `fileVer` passe à 6 (la 0.11 était déjà à 5, la spec disait 4). Une sauvegarde plus ancienne est convertie une fois : un seul légendaire par héros (les autres au sac, sinon au coffre), un légendaire en cadeau si le Cerf est déjà vaincu, encyclopédie remplie de ce qu'on peut déduire, sans points dorés.

**Écarts avec les specs**
- Pas de caractères étoile, flèches ou coches dans les textes : la police de la version web ne les a pas. L'étoile est dessinée par le code (`Art.UiStar`), les liens sont soulignés.
- Une entrée pas encore découverte montre une silhouette neutre (disque sombre, « ? »), pas l'image teintée de noir : on ne charge pas d'image de 4 Mo pour une case inconnue (mémoire de l'iPhone).
- L'étoile d'une case légendaire est en haut à gauche (le coin haut droit est pris par la flèche de comparaison). Pas d'étoile « nouveau pouvoir possible » à côté de la flèche.
- Le niveau d'objet des fiches se règle dans la ligne d'en-tête de l'onglet Objets, pas dans la rangée des pastilles.
- « Vu sur : nom de l'objet » n'est pas retenu pour un aspect vu (il aurait fallu un champ de sauvegarde de plus).
- Le gel du palier 5 de la Pluie de givre devient un vrai gel (teinte bleue, +20 % de dégâts subis).
- Pas d'icône sur l'onglet Encyclopédie (`UI/icone_encyclopedie` n'est pas utilisée pour l'instant).

**Ressources attendues, toutes facultatives** : `Icons/aspect_offensif`, `aspect_defensif`, `aspect_utilitaire`, `aspect_ressource`, `aspect_mobilite` ; `UI/etoile_legendaire`, `UI/plaque_bestiaire`, `plaque_objets`, `plaque_lieux` ; `Sprites/fx_faisceau` ; `Sfx/butin_legendaire`, `aspect_recueil`, `aspect_imprime`, `gel`, `etourdi`, `ui_page`.

## Fait — bêta 0.12 « Icônes et Sac » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Retours de Nicolas après la 0.11 jouée en plein écran sur l'iPhone. Uniquement du code ; toutes les images attendues sont facultatives (repli en place).

**Icônes à la place du bouton « Menu »** (`Hud.cs`)
- Quatre icônes rondes en haut à droite, 66 points virtuels, 12 d'écart : Sac, Compétences, Quêtes, Réglages. Chacune ouvre directement sa fenêtre. La mini-carte est juste dessous, l'or sous la mini-carte.
- Images attendues : `UI/icone_sac`, `UI/icone_competences`, `UI/icone_quetes`, `UI/icone_reglages` (icône ronde qui remplit son carré, coins transparents, 256 px). Tant qu'elles manquent : disque sombre, liseré doré, initiale (S, C, Q, R).
- Le point doré « compétence pas encore regardée » clignote sur l'icône Compétences.
- La barre de boss se place entre les portraits et les icônes (centrée sur l'écran en 16:9 et plus large, resserrée en 4:3).
- Clavier : I ou C = Sac, K = Compétences, Échap = Réglages (écran titre et astuces mis à jour).

**Fenêtre** : onglets Sac, Compétences, Quêtes, Réglages en haut (on passe de l'un à l'autre sans refermer). L'onglet Personnage a disparu : il est dans le Sac.

**Écran Sac** (inventaire et équipement réunis, comme dans les jeux du genre)
- À gauche : le héros en pied (image de face), ses 6 emplacements autour (tête, torse, mains à gauche ; arme, bijou, pieds à droite ; silhouette si vide), puis Vie, Attaque, Défense, Magie, Critique en petit avec le bonus d'équipement en vert, et le niveau sur la jauge d'expérience. À droite : la grille 8 x 4, « Sac 12/32 », l'or, « Trier ».
- Toucher un objet du sac : sa bulle s'ouvre à côté de lui (fiche, comparaison avec l'objet porté, Équiper / Utiliser / Identifier, Jeter avec confirmation) et l'emplacement où il irait s'allume en doré. Toucher un emplacement porté : bulle avec Retirer. Toucher le même objet ou ailleurs referme la bulle. À la souris : fiche au survol, sans boutons.
- Les médaillons en haut changent de héros (la bulle reste ouverte : on compare avec l'autre héros).
- Réglages de mise en page en tête de `Hud.cs` (`Doll…`, `Bubble…`, `Icon…`).

**Héros immobile de profil** (`Actor.cs`, `Art.cs`)
- Vérifié : à l'arrêt, c'est bien la case de profil de la feuille de repos qui est affichée (0,08 s après le dernier pas). Mais le cycle de marche repassait par cette image entre marche1 et marche2. Maintenant la marche n'alterne plus que marche1 et marche2 (même rythme de pas) ; l'image de repos ne sert qu'à l'arrêt. Retour à l'ancien cycle : `Actor.WalkRestBetween`.
- Feuille facultative `Sprites/heros_<classe>_profil.png` (1024 x 512, 2 cases : profil gauche, profil droit, pieds joints) : si elle existe, elle remplace les cases gauche et droite de la feuille de repos (en jeu et sur l'écran de choix du héros). Sinon rien ne change.

**Écarts avec la demande**
- Pas de glisser-déposer (le toucher suffit, comme convenu).
- Pas de bouton « Vendre » dans le Sac : on vend dans la fenêtre du marchand (onglet Vendre, inchangé).
- En 4:3, pour les colonnes 3 à 6 de la grille, la bulle passe devant le héros (pas la place à côté).
- Rien de touché dans `Rig.cs` ni `RigProfils.cs`.

## Fait — bêta 0.11 « Les marchands, l'écran allégé » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Retours de Nicolas après la 0.10 sur iPhone. Chiffres et calculs : `specs/equilibrage-0.11.md`. Nouveaux fichiers : `Assets/Scripts/Marchands.cs` (réglages et logique) et `Assets/Scripts/HudShop.cs` (fenêtre). Images attendues, toutes facultatives : `Sprites/pnj_armuriere.png`, `pnj_joaillier.png`, `pnj_apothicaire.png`, `pnj_colporteur.png` (repli : un disque de couleur).

**Fichiers** : `Marchands.cs` = partie de `Database` (tous les prix et réglages : vitrines, amélioration, fragments, identification, ré-enchantement, sacs fermés) et partie de `Game` (achat, rachat, services). `HudShop.cs` = suite de `Hud` (fenêtre des marchands). `Game` et `Hud` sont donc des classes partielles. Qui vend quoi : `NpcDef.shop`, `services`, `magicCount`, `magicSlots` dans `Database.cs`. Un objet généré se refait sous le même identifiant (`MakeItem` dans `Loot.cs`) : c'est ainsi qu'on l'améliore, l'identifie ou le ré-enchante.

**Écran allégé** — la règle : le centre de l'écran appartient à l'action, rien de gros ni de permanent dessus ; textes petits (jamais sous 14 points virtuels) sur fonds sombres à demi transparents ; on n'affiche que ce qui sert à l'instant ; dans les fenêtres, des images dans des cases et le détail dans la fiche de l'objet touché.
- Monde : nom des PNJ, des sorties, des balises, des coffres et du portail seulement à moins de 3 cases, en petit ; nom d'un butin au sol seulement s'il est rare ou unique ; chiffres de dégâts réduits d'un quart, cumulés plus longtemps, 10 à l'écran au plus ; « +7 or » et autres textes flottants plus petits (`Feel.TextSmall`, `TextNote`, `TextBig`).
- Écran de jeu : suivi de quête sur une ligne fine, bouton Menu, mini-carte, médaillons et boutons de potion réduits ; plus de nom de carte permanent sous la mini-carte (l'or seul) ; carton de chapitre plus bref.
- Menus : fenêtre des marchands refaite (voir plus bas) ; Sac avec flèche verte ou rouge sur chaque objet (mieux ou moins bien que l'objet porté) ; consignes permanentes retirées ou raccourcies ; onglet Quêtes en plus petit.

**Boss et courbe**
- Grand Cerf blanc : 8 000 → 3 200 PV, attaque 20 → 16, piétinement et charge x 2,2, niveau 5. Calculé pour 2 héros de niveau 4-5 : 60 à 95 s selon les classes.
- Marais : les monstres ne faisaient plus que 1 dégât à un héros équipé (la défense retire 0,6 par point). Attaques relevées (échassier 22, crapaud 20, follet 42, tourbier 28, lanternier 19, Sonneur 30, Avaleuse 34). Avaleuse : 11 000 → 8 500 PV.

**Parchemin de portail**
- Cause du « ne fonctionne pas » : le portail était refusé dès qu'un boss avait une cible, même semé à l'autre bout de la carte ; et l'incantation s'arrêtait au moindre déplacement de 0,2 case (pouce resté sur la manette).
- Maintenant : refus seulement si le boss est à moins de 9 cases ou touché depuis moins de 8 s (« Impossible pendant un combat de boss ») ; pendant l'incantation le héros reste planté, la manette ne l'annule que par une poussée franche et nouvelle (plus de la moitié, 0,3 s) ; un coup reçu l'interrompt toujours. Retours : cadre « Portail… reste sur place » avec la barre au-dessus du héros, ondes violettes au sol, son `portail_incantation` (repli `ui`), « Interrompu ! » en rouge avec le son de refus, « Portail ouvert » à l'ouverture.

**Marchands** (12 PNJ au village ; les 4 nouveaux placés par `tools/maps.py`)
- **Bram** : une arme par classe (hache, épée, dagues, arbalète, bâton, baguette ; réservées à leur classe) ; **Améliorer** un objet porté de +1 à +5 (prix croissant, risque d'échec à partir de +3 : l'or est perdu, pas l'objet) ; **Démonter** un objet du sac contre des fragments, qui paient jusqu'à la moitié d'une amélioration.
- **Solenn, armurière** (devant la maison de l'ouest) : armures, casques, gants, bottes.
- **Aubin, joaillier** (en face de la maison de l'est) : anneau, amulettes ; **Identifier** (un objet rare tombe maintenant non identifié : propriétés cachées, impossible à porter) ; **Enchanter** : on remplace une propriété, on choisit entre l'ancienne et 2 tirages ; ensuite seule cette propriété peut encore changer sur l'objet.
- **Mahaut, apothicaire** (près du puits) : potions de soin et de mana, petites et grandes, parchemins de portail et d'identification. Le bouton de potion boit la grande quand il manque assez de PV.
- **Le Colporteur** (sous la lanterne du carrefour sud) : sacs fermés. On choisit l'emplacement, on paie, l'objet est tiré (62 % magique, 33 % rare, 5 % unique).
- **Ysolde** : bric-à-brac, et sa fenêtre s'ouvre sur « Vendre ».
- Partout : 3 ou 4 objets magiques en vitrine, refaits à chaque arrivée sur la carte (Oriane n'en a pas) ; on vend à tous ; « Racheter » rend le dernier objet vendu ; « Vendre les communs » en deux touchers.
- Fenêtre : onglets Acheter / Vendre / Services, cases avec image et prix, flèche de comparaison, fiche à droite avec le bouton ; les médaillons en haut choisissent le héros comparé (et celui dont on améliore l'équipement).
- **Correction** : un marchand qui avait une quête à donner ou en cours ne laissait plus acheter (Ysolde pendant « Remèdes de brume », Oriane pendant « Les balises éteintes »). Il propose maintenant « Voir la boutique » ou « Parler ».
- **Sauvegarde** : champs en plus seulement (fragments ; amélioration, identification et ré-enchantement de chaque objet généré). Les anciennes sauvegardes se chargent telles quelles. Les vitrines et le rachat ne sont pas sauvegardés.

**Écarts avec la demande**
- Pas de catégorie « bouclier » : un 7e emplacement touchait l'écran Personnage, le Sac, le générateur et la lecture des sauvegardes (qui attend 6 emplacements). Les 6 emplacements sont gardés.
- Mahaut et le Colporteur n'ont pas de vitrine d'objets magiques (elle vend des consommables, lui des sacs fermés).
- L'amélioration ne se fait que sur un objet porté (comme demandé) ; un objet fixe amélioré (Arme de Veilleur, unique) devient un exemplaire à part.

## Fait — bêta 0.10 « Les coups » et Marais des Lanternes (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Spécifications : `specs/coups-0.10.md` (lots A et B) et `specs/marais.md`. Deux commits : les coups, puis le Marais. Toutes les images et tous les sons sont facultatifs (repli en place).

**Les coups** (réglages : `Assets/Scripts/Feel.cs`, combos dans `Database.cs`)
- **Coup de base en 3 temps** : préparation (pose « armé » dès l'appui, héros immobile 0,05 à 0,18 s), contact (pose « frappe », élan réel vers l'avant, dégâts, trace), récupération. Feuilles `heros_<classe>_attaque.png` lues si elles existent (profil gauche en miroir, de dos : image de repos) ; sinon les mêmes déformations sur l'image de repos.
- **Combo de mêlée** 1-2-3 (Barbare, Templier, Voleur) : deux coups vifs à 0,6, puis un coup appuyé (0,95 ou 0,9) plus large, plus long, qui repousse. Maintenir le bouton enchaîne ; le combo ne repart du coup 1 qu'après 0,45 s sans frapper. Tireurs : un tir plus vif, à dégâts par seconde inchangés ; ils marchent dès que le tir est parti. Pousser la manette coupe la récupération (sans frapper plus vite). Mobilité et compétences coupent le coup. PM et XP de l'attaque de base à la mesure de la puissance du coup.
- **Paliers 5** : Taille = le 3e coup frappe sur 220° et 0,5 case plus loin ; Coup d'écu = le 3e coup étourdit 0,5 s.
- **Impact** : arrêt sur image par nature de coup (0,05 à 0,13 s, jamais additionné, espacé de 0,08 s), recul après l'arrêt et selon le poids du monstre, secousse dirigée dans le sens du coup, flash plein puis fondu (rouge pâle sur le Cerf), écrasement et inclinaison, éclat au point de contact, particules de matière. Compagnons en retrait (pas d'arrêt, pas de secousse, petits éclats).
- **Chiffres de dégâts** : gros et chauds pour le héros contrôlé, orange au coup 3, or et tremblés en critique, petits et pâles pour les compagnons, rouges et descendants pour les dégâts reçus ; ombre, cumul en 0,25 s, 14 à l'écran au plus.
- **Morts** : loup projeté sur le flanc, champignon aplati, slime en éclaboussure avec flaque, Cerf en dissolution (image figée, écran blanchi, lueurs), éclatement pour un coup énorme ou une élite. Le butin jaillit 0,2 s après.
- **Annonces** : champignon (0,35 s, se tasse), slime (0,4 s, gonfle par à-coups), loup (0,3 s), Cerf qui se cabre ou baisse la tête. Un coup 3 ou un critique du héros contrôlé interrompt un monstre ordinaire (puis 2 s d'immunité).
- **Sons** : 6 pistes de combat, coup en trois couches (arme, matière du monstre, queue du coup), morts par monstre, annonces, ultimes, interface, portail. Tout a un repli.
- **Options** : Secousses (non, douces, normales), Arrêt sur image, Effets (complets, réduits), Chiffres de dégâts (tous, les miens, aucun). Bords de l'écran rougis sur un gros coup reçu.
- **Technique** : effets courts et chiffres pris dans une réserve d'objets réutilisés, plafond de 60 particules (30 en effets réduits).

**Le Marais**
- **3 cartes** (`tools/maps.py`, `MapData.cs`) : Marais des Lanternes, Chapelle engloutie, Puits des Lueurs. La Lisière a sa sortie est (lignes 10-11), fermée par la brume tant que « Le Cerf blanc » n'est pas rendue. Le script vérifie chaque carte avec ses propres meutes, PNJ, objets et boss.
- **5 monstres** à attaques annoncées : Échassier pâle (coup de bec en ligne), Crapaud-falot (crachat lobé qui ralentit, flaque, saut en arrière), Follet de tourbe (fonce et explose, blesse aussi les monstres), Tourbier (écrasement en cône qui repousse), Lanternier noyé (lueur lente, appelle des follets qui s'éteignent à sa mort). **3 élites fixes** : Grand Tourbier (enraciné, carapace de vase), Ancien Lanternier (3 lueurs, plus de follets), Échassier-roi (rapide, double bec).
- **Mini-boss Sonneur noyé** : volée en cône, glas en anneau avec disque bleu sûr à ses pieds ; sous 50 % double glas et noyés qui remontent des canaux (à 50 % et 25 %). **Boss Avaleuse de lueurs** : ne s'éveille que quand on entre dans la salle ; morsure, ruée en ligne, souffle en cône, plongée (cercle qui suit puis se fige) ; sous 50 % pluie de lueurs et follets des bassins (en faire exploser un contre elle l'étourdit 2 s), enragée sous 20 %.
- **Objets à toucher** (même bouton que Parler : Allumer, Ouvrir, Lire) : 3 balises à rallumer avec la Braise de Veille (soin de 50 %, plus de retour de monstres à 4 cases, la 3e lève la brume de la chapelle), 4 coffres dont un secret sur l'îlot du milieu et celui du boss, page du journal d'Ancel, sceau du Guetteur, feu de veille (soin complet, point de retour après une défaite dans le donjon).
- **Oriane** à l'entrée du marais (potions, parchemins). **Quêtes** : Le chemin du marais (Maëlle → Oriane), Les balises éteintes, Ce que boit la brume (étapes affichées), Des leurres pour Gaël. 8 objets nouveaux. Bram et Lison ont une réplique de plus.
- **Musique** : `marais` (repli `mystere` tant qu'elle manque), `crypte` pour la chapelle et le puits, `boss` pour les deux boss ; boucles d'ambiance `ambiance_marais` et `ambiance_crypte`.
- **Fin de la démo** : la flamme mère rapportée à Orso, le phare se rallume en bleu, carton « Fin de la démo — Chapitre 2 : la Crypte du Guetteur », puis l'écran de fin. Rendre « Le Cerf blanc » n'affiche plus d'écran de fin.
- **Dialogues** réécrits plus courts (village, quêtes, introduction).
- **Sauvegarde** : un champ de plus (`flags` : balises, coffres, cartes visitées, répliques dites). Les anciennes sauvegardes se chargent telles quelles.

## Fait — bêta 0.9 « Le butin » (19 déc. 2026) — compile sans erreur sur le Mac (commit 14f257d), pas encore jouée
Spécification et tous les chiffres : `specs/butin-0.9.md`. Nouveau fichier `Assets/Scripts/Loot.cs` (réglages, générateur d'objets, butin au sol, coffre). Aucune image ni aucun son nouveau : uniquement les images existantes, avec des replis notés plus bas.
- **Butin au sol** : les monstres lâchent l'or et les objets par terre. L'image bondit, rebondit et se pose, avec une lueur à la couleur de la rareté (blanc, bleu, jaune, orange) et un faisceau vertical pour le rare et l'unique. Nom affiché à l'approche. Le héros contrôlé ramasse un objet en marchant dessus ; l'or est ramassé par tout héros à moins de 2 cases. Le butin reste jusqu'au changement de carte. Message si le sac (32 cases) est plein.
- **Objets générés** : niveau d'objet selon le monstre et la zone, 4 raretés (commun 0 propriété, magique 1 ou 2, rare 3 ou 4, unique = objet fixe), 11 propriétés (attaque, défense, PV, PM, critique, vitesse d'attaque, déplacement, PV par coup, PM par coup, dégâts d'une compétence, réduction de recharge), noms tirés (« Gants perçants du Guetteur »). 4 nouveaux uniques et une base de bijou (Amulette de verre). Fiche d'objet : propriétés en bleu, comparaison sur deux colonnes.
- **Taux de chute** : un monstre ordinaire ne lâche rien 1 fois sur 3, de l'or seul 1 fois sur 2, un équipement 7 fois sur 100. Une élite lâche toujours 1 ou 2 équipements magiques ou mieux, le Cerf 3.
- **Monstres d'élite** : environ 1 meute sur 3 a un chef (pas tant que le héros est de niveau 1) : x 1,3 en taille, teinte et halo, nom complété (« Loup gris enragé »), x 3 PV, x 1,5 dégâts, un trait parmi Rapide, Enragé, Bouclier, Vampirique. Grande barre en haut de l'écran quand il est la cible.
- **Relever un K.O.** : pierre tombale lumineuse ; un allié qui reste 3 s à côté sans prendre de coup le relève à 30 % (jauge de 12 points autour de la tombe, gros bouton « Relever »). Le compagnon y va de lui-même quand il n'y a pas d'ennemi proche. Hors combat, un K.O. se relève seul en 20 s. Le médaillon montre « K.O. » et le compte à rebours.
- **Coffre de l'auberge** : à droite de Corentin (case 17, 4 ; la grille n'a pas changé). Fenêtre à deux grilles, Coffre de 40 cases et Sac, dans le cadre du menu ; toucher un objet le transfère. Bouton « Trier » (Sac et Coffre), bouton « Vendre les objets communs » à l'échoppe.
- **Sauvegarde** : 3 emplacements (écran « Choisir une partie » : héros, niveau, temps de jeu, lieu, Continuer, Nouvelle partie), l'ancienne sauvegarde est l'emplacement 1. Copie de secours relue si la principale est illisible. Sauvegarde automatique à chaque changement de carte, toutes les 60 s hors combat et à la mise en arrière-plan. On reprend sur la carte de la sauvegarde, à son entrée.
- **Sons** : `portail`, `butin_rare`, `or`, `relever` sont joués s'ils existent (replis : `quete`, `quete`, `ui`, `soin`).
- **Titre** : « Bêta 0.9 », bouton « Jouer ».

## Fait — bêta 0.8 « Menus, portraits d'équipe, portail de retour » (19 déc. 2026) — code écrit sans compilateur, à compiler et tester sur le Mac
Spécification : `specs/menus-0.8.md`. Images dans `Assets/Resources/UI` et `Assets/Resources/Icons` (déjà commitées). Chaque image a un dessin de secours si elle manque.
- **Fenêtre de menu** : cadre de bois et de fer en 9 tranches (les coins gardent leurs proportions sur tous les écrans), onglets Personnage, Sac, Compétences, Quêtes, Options, médaillons des héros et bouton fermer en haut à droite, ouverture en 0,15 s (léger zoom, sortie du noir). Les fiches (objet, compétence) sont sur le parchemin clair, texte à l'encre.
- **Personnage** : le héros en grand sur son socle, 6 cases d'équipement autour (tête, torse, mains à gauche ; arme, bijou, pieds à droite ; silhouette grise si la case est vide), attributs avec le bonus d'équipement en vert, niveau, barre d'XP, or. Toucher une case : fiche de l'objet et bouton Retirer.
- **Sac** : grille de 8 x 4 cases avec images et quantités, rappel des 6 emplacements portés, fiche de l'objet (nom à la couleur de la rareté, bonus, comparaison verte ou rouge avec l'objet porté, prix de revente), boutons Équiper, Utiliser, Jeter (avec confirmation). À la souris : fiche au survol.
- **Compétences** : la barre en 6 socles avec les icônes, grille d'icônes de la catégorie choisie (bloquées : assombries, cadenas, niveau requis), fiche à droite avec grande icône. Mêmes règles que la 0.7 (2e toucher = équiper, Barre conseillée, réglage d'IA).
- **Échoppe** : même cadre, images des objets, 12 articles.
- **Portraits d'équipe** en haut à gauche, à la place du bouton « Héros » : un médaillon par héros dans le cadre de portrait (le héros contrôlé plus grand, liseré doré ; K.O. : grisé), niveau, jauge de PV rouge et de PM bleue. Toucher un médaillon prend le contrôle du héros. Tab change toujours de héros.
- **Barre de combat** : les boutons ronds montrent l'icône de la compétence, la recharge (voile qui se retire et secondes), le coût en PM en petit ; l'icône de l'attaque de base est en fond du gros bouton. Potions avec leur image.
- **Équipement à 6 emplacements** : tête, torse, mains, pieds, arme, bijou. 7 nouveaux objets (capuche et casque, gants et gantelets, bottes de cuir et ferrées, Amulette de brume) ; nouveaux bonus : PV, PM, critique, vitesse de déplacement. Rareté commun / magique / unique. Butin décrit dans `Database.Loot` (pièces de cuir à 1,2 % par monstre, amulette à 40 % sur le Cerf, sinon 250 or).
- **Portail de retour** : objet Parchemin de portail (25 or, 3 au départ, butin à 4 %), bouton rond près des potions, touche T. Hors du village : 1,5 s d'incantation (barre au-dessus du héros, interrompue par un coup reçu ou un déplacement), puis le portail s'ouvre à côté du héros ; y marcher ou le toucher ramène tout le groupe devant le Maître des portails. Au village, le portail de retour reste ouvert à côté de lui et ramène à l'endroit exact ; ensuite il se referme (arche éteinte). Refusé pendant un combat de boss. Sauvegardé.
- **Passages d'une case** : quand le héros contrôlé bute contre un coin de mur et que la manette pousse vers un passage tout proche, il glisse jusqu'en face (comme pour les sorties).
- **Clavier** : I sac, C personnage, K compétences, T portail (J, K, L ne doublent plus 1, 2, 3).
- **Sauvegarde** : nouveaux champs seulement. Une ancienne sauvegarde garde son arme et son armure (emplacements Arme et Torse) et reçoit 3 parchemins.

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
- Marais, Chapelle et Puits n'ont toujours aucune image ni aucun son à eux : pas de carte peinte (formes provisoires), 7 monstres et Oriane sans image, 4 marchands du village sans image, 8 icônes d'objets, musique `marais`, 2 ambiances et 17 bruitages manquants. Prompts prêts dans `specs/marais.md` ; liste complète dans `specs/chapitre1.md` § 4 A.
- Temps de jeu du chapitre jamais mesuré : environ 40 min estimées sur le papier (`specs/chapitre1.md` § 1.6). Personne n'a encore joué le Marais de bout en bout.
- Bêta 0.12 : écrite sans compilateur, jamais compilée ni jouée. À regarder en premier sur l'iPhone : les 4 icônes (taille au pouce, rien sur la mini-carte ni sur les portraits, barre de boss entre les deux), l'écran Sac (le héros ne doit pas passer sous ses cases, les 3 lignes de chiffres lisibles), la bulle (à droite de l'objet pour les colonnes 1 à 4, à gauche ensuite ; boutons ; fermeture en touchant ailleurs).
- Bêta 0.12 : 4 icônes à générer (`UI/icone_sac`, `icone_competences`, `icone_quetes`, `icone_reglages`) et les profils immobiles des 6 héros (cases gauche et droite de `heros_<classe>.png`, ou feuille `heros_<classe>_profil.png`). Chiffrage d'abord.
- Bêta 0.12 : marche en 2 images seulement (marche1, marche2). Si elle paraît saccadée, repasser `Actor.WalkRestBetween` à vrai une fois les profils pieds joints livrés.
- Bêta 0.12 : avec les « Animations détaillées », le squelette anime aussi les jambes de profil à partir de l'image affichée ; à regarder avec les nouveaux profils (non touché).
- Bêta 0.12 : les feuilles `_profil` des 6 classes sont chargées sur l'écran de choix du héros si elles existent (environ 2 Mo de mémoire chacune) ; à surveiller si Safari recharge la page.
- Bêta 0.12 : l'onglet Réglages garde les boutons simples de la 0.11 (pas les plaques de bois).
- Bêta 0.11 : écrite sans compilateur, jamais compilée ni jouée. À regarder en premier : la fenêtre d'un marchand en 16:9, 19,5:9 et 4:3 (rangée du haut : onglets, médaillons, or), la fiche d'un objet rare en vitrine (rien ne doit passer sous le bouton), le ré-enchantement d'un objet à 4 propriétés (les 3 boutons de choix doivent tenir), le parchemin de portail manette tenue puis relâchée.
- Bêta 0.11 : aucun prix n'a été joué (vitrines à 2 fois la valeur, sacs du Colporteur, amélioration, fragments). Les objets en vitrine sont du niveau du héros : au début ils sont meilleurs que le butin de la Lisière (niveau d'objet 2 ou 3), c'est voulu mais à surveiller.
- Bêta 0.11 : les armes de classe, l'anneau, les grandes potions et le parchemin d'identification empruntent l'image d'un autre objet (Arme de fer, Amulette de brume, petites potions, parchemin de portail). 4 images de PNJ et 10 icônes à commander au directeur-artistique, avec chiffrage. Sons attendus sans fichier : `portail_incantation` (repli `ui`).
- Bêta 0.11 : le bouton de potion choisit seul entre petite et grande (la grande s'il manque au moins 75 % de ce qu'elle rend). Pas de bouton séparé.
- Bêta 0.11 : quitter la fenêtre d'Aubin après avoir payé un ré-enchantement sans choisir garde l'ancienne propriété (l'or est dépensé, et cette propriété devient la seule modifiable).
- Bêta 0.11 : le duo Templier + Prêtre met environ 2 minutes sur le Cerf (deux héros qui frappent peu). Le Sonneur tombe en 45 s environ à trois héros : à juger en jeu.
- Bêta 0.11 : un coup reçu interrompt toujours l'incantation du portail (règle de la 0.8 gardée) : au milieu d'une meute, il faut d'abord s'écarter.
- Bêta 0.10 et Marais : écrits sans compilateur (un vérificateur maison contrôle seulement accolades, noms et variables en double). Jamais joués : tous les chiffres (durées du combo, poids, PV et dégâts du Marais, rythme des boss) sont des premières valeurs.
- Bêta 0.10 : pas de décalage de l'image seule (recul de 0,04 case en préparation, recul du tireur) : l'image est posée sur le héros lui-même. Double frappe reste un seul coup. La manette ne tourne pas le héros pendant le début de la récupération.
- Bêta 0.10 : sens du croissant de `fx_coups.png` réglé à l'aveugle (`Feel.SlashArtAngle = -135`, bosse en haut à gauche dans l'image) ; à vérifier à l'écran, comme le balayage inversé du 2e coup.
- Bêta 0.10 : « coup énorme » = 60 % des PV du monstre : à haut niveau, presque tous les monstres de la Lisière éclatent (voulu par la spec, à juger en jeu).
- Marais : les élites gardent les chiffres de la 0.9 (PV x 3, dégâts x 1,5 ; la spec du Marais disait x 1,3). Le Grand Tourbier a donc 960 PV.
- Marais : pas d'image pour la cloche qui barre l'escalier de la chapelle ni pour la brume (un voile clair fait de halos). La silhouette sans visage du coffre secret n'est pas faite.
- Marais : la flèche d'objectif montre la balise éteinte la plus proche, puis la porte de la chapelle ; dans le donjon elle montre la sortie vers la carte suivante.
- Marais : un follet qui explose ne donne ni XP ni butin ; les follets et noyés invoqués non plus.
- Marais : après une défaite dans le donjon avec le feu de veille allumé, on revient à l'entrée du Puits (à côté du feu), pas au feu exactement.
- Bêta 0.9 : écrite sans compilateur, jamais compilée ni jouée. À regarder en premier : l'écran « Choisir une partie » avec une sauvegarde de la 0.8 (elle doit apparaître en Partie 1), le butin qui tombe (bond, lueur, faisceau, nom), le ramassage, la fiche d'un objet rare dans le Sac (rien ne doit déborder sur les boutons), une élite de chaque trait, relever un compagnon, la fenêtre du coffre en 16:9, 19,5:9 et 4:3.
- Bêta 0.9 : images qui manquent, remplacées par un repli. Coffre : la case d'objet de l'interface posée au sol. Pierre tombale : une pierre grise dessinée par le code. Amulette de verre et 4 uniques (Cotte du Dernier Veilleur, Heaume de la Longue Veille, Poigne de Bram, Semelles de brume) : l'image d'un autre objet. À commander au directeur-artistique, avec chiffrage.
- Bêta 0.9 : sons qui manquent (repli en place) : `portail`, `butin_rare`, `or`, `relever`. À commander au sound-designer, avec chiffrage.
- Bêta 0.9 : aucun chiffre du butin n'a été joué (taux de chute, valeurs des propriétés, prix de revente, force des élites). Un rare se revend environ 40 à 50 or : surveiller l'or gagné par tour de Lisière. Une élite « Bouclier » avec x 3 PV peut être longue à tuer pour un groupe de niveau 2.
- Bêta 0.9 : la jauge de relèvement est faite de 12 points (pas un vrai anneau qui se remplit). Le bouton « Relever » ne se maintient pas : il suffit de rester à côté (il montre seulement l'avancement).
- Bêta 0.9 : le butin au sol n'est pas sauvegardé et disparaît au changement de carte, y compris un objet unique laissé par terre. L'or d'un monstre tué loin du groupe (piège, brûlure) reste au sol tant que personne ne passe à 2 cases.
- Bêta 0.9 : reprendre une partie soigne tout le groupe (les PV ne sont pas sauvegardés) et replace les monstres. Avec la sauvegarde automatique, quitter et revenir remet donc le groupe à neuf.
- Bêta 0.9 : « Nouvelle partie » sur un emplacement occupé ne remplace l'ancienne partie qu'à la première sauvegarde (au plus tard 60 s après, ou au premier changement de carte). Pas de bouton pour effacer un emplacement.
- Bêta 0.9 : dans le navigateur, la sauvegarde à la mise en arrière-plan dépend de ce que Safari laisse faire au moment où l'onglet se ferme ; à vérifier sur l'iPhone (jouer, fermer l'onglet, revenir).
- Bêta 0.9 : la fenêtre du coffre n'a pas de fiche d'objet au doigt (le nom et les bonus ne s'affichent qu'au survol de la souris) ; pour lire un objet, passer par le Sac.
- Bêta 0.9 : objets cassables (prévus au cahier des charges pour la 0.9) pas faits. Les uniques ne donnent que des chiffres.
- Bêta 0.8 : écrite sans compilateur, jamais compilée ni jouée. À regarder en premier : les trois onglets en 16:9, 19,5:9 et 4:3 (textes coupés, fiche du Sac quand la comparaison a 3 lignes), les médaillons (visage bien dans le rond), le portail (taille, tourbillon qui tourne, entrée et retour), les icônes sur les boutons de combat.
- Bêta 0.8 : le cadre de portrait troué et le tourbillon du portail sont fabriqués au lancement en recopiant l'image par la carte graphique. Si les couleurs de ces deux images paraissent délavées ou trop sombres, c'est là qu'il faut regarder (`Art.Masked`).
- Bêta 0.8 : le cadre de fenêtre fait 1008 px de large pour un écran de 2 500 : il sera un peu flou sur l'iPhone. Une version 2K le corrigerait.
- Bêta 0.8 : pas de son de portail (`Sfx/portail` attendu, repli sur `quete`). Les jauges des portraits et la barre de boss n'utilisent pas `UI/barre_vie` (trop ornée pour une jauge de 10 px).
- Bêta 0.8 : revenir par le portail recharge la carte : les monstres sont de nouveau tous là, on peut reparaître au milieu d'une meute.
- Bêta 0.8 : les nouveaux objets ne sont pas équilibrés en jeu (prix et bonus de la spec).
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
- Le boss peut être attiré loin de son coin : il abandonne alors le combat et se soigne (comportement de la 0.3, non revu).
- Une partie reprise repart de l'entrée de la carte où elle a été sauvegardée (au village : la place), pas de l'endroit exact.
- Version web lourde (environ 80 Mo) : chargement long.
- Emblème d'éveil sans effet.
- Pas de message « Tourne ton téléphone » pendant le chargement de la page (à faire dans le modèle de page web, car le build écrase `docs/`).

## Prochaine étape proposée — valider la bêta 0.13
1. Compiler sur le Mac (`Logs/Editor.log`, chercher `error CS`), corriger. Fichiers nouveaux : `Aspects.cs`, `ActorAspects.cs`, `Encyclopedie.cs`, `HudEncyclopedie.cs`. Modifiés : `Actor.cs` (classe partielle, appels « Asp… »), `Game.cs`, `Loot.cs`, `Fx.cs`, `Hud.cs`, `HudShop.cs`, `Marchands.cs`, `Database.cs`, `Feel.cs`, `Art.cs`, `InputBridge.cs`.
2. Jouer (testeur-qa) : les 6 points de `specs/legendaires-0.13.md` § 10 et les 6 de `specs/encyclopedie-0.13.md` § 8, en commençant par une sauvegarde de la 0.12.
3. Équilibrer (combat-designer) : `specs/legendaires-0.13.md` § 6.6. Tous les chiffres sont en tête d'`Aspects.cs`.
4. Générer les images et les sons (chiffrage d'abord).

## Restait à faire pour valider la bêta 0.12
1. Compiler sur le Mac (`Logs/Editor.log`, chercher `error CS`), corriger. Fichiers modifiés : `Hud.cs` (icônes, fenêtre, écran Sac), `Actor.cs` et `Art.cs` (profils, marche), `Game.cs` (touches), `Database.cs` (version, astuces), `InputBridge.cs` (commentaire).
2. Jouer (testeur-qa) : les 4 icônes au pouce, I / C / K / Échap, équiper et retirer dans les 6 emplacements depuis le Sac, potion et parchemins depuis la bulle, Jeter, Trier, changement de héros bulle ouverte, sac plein, héros K.O., groupe de 1, une sauvegarde de la 0.11.
3. Générer les 4 icônes et les profils immobiles (chiffrage d'abord), puis vérifier la marche et l'arrêt de profil.

## Restait à faire pour valider la bêta 0.11
1. Compiler sur le Mac (`Logs/Editor.log`, chercher `error CS`), corriger. Fichiers nouveaux : `Marchands.cs`, `HudShop.cs` ; `Game` et `Hud` sont devenus des classes partielles.
2. Jouer (testeur-qa) : portail (manette tenue, coup reçu, boss loin, aller et retour), les 6 marchands (acheter, vendre, racheter, chaque service), une sauvegarde de la 0.10, le Cerf à 2 héros de niveau 4.
3. Générer les 4 images de PNJ, puis les 10 icônes d'objets (chiffrage d'abord).

## Restait à faire pour valider la bêta 0.10 complète (0.9 + coups + Marais)
1. Compiler sur le Mac (`Logs/Editor.log`, chercher `error CS`), corriger.
2. Jouer (testeur-qa) : les 9 points de `specs/coups-0.10.md` § 9, puis le Marais de bout en bout (Maëlle → Oriane → 3 balises → chapelle → Sonneur → puits → Avaleuse → Orso), avec une sauvegarde de la 0.9 où « Le Cerf blanc » est déjà rendue.
3. Équilibrer : `Feel.cs`, les `combo` des classes et les monstres du Marais dans `Database.cs`.

## Restait à faire pour valider la 0.9
1. Compiler sur le Mac (`Logs/Editor.log`, chercher `error CS`), corriger, puis jouer (testeur-qa) : une sauvegarde de la 0.8 en Partie 1, un tour de Lisière complet (butin, élites, relèvement), coffre, tri, vente des communs, quitter et revenir (sauvegarde automatique), copie de secours (abîmer la clé principale à la main).
2. Équilibrer les chiffres du butin après ce premier tour (game-designer) : `Assets/Scripts/Loot.cs`.
3. Commander les images et les sons qui manquent (chiffrage d'abord) : coffre, pierre tombale, 5 objets ; `portail`, `butin_rare`, `or`, `relever`.

### Restait à faire pour valider la 0.8
1. Compiler sur le Mac, corriger les erreurs éventuelles, puis jouer (testeur-qa) : les trois onglets, équiper et retirer dans les 6 emplacements, acheter à l'échoppe, portraits, portail aller et retour, sortie de la place du portail, chargement d'une sauvegarde de la 0.7.
2. Relecture tactile des menus sur iPhone (ux-mobile) : taille des cases du Sac, boutons des fiches, médaillons.
3. Ce qui restait de la 0.7 : rejouer le Cerf à 8 000 PV, sons des ultimes, lot 2 des compétences, alléger la version web (48 icônes et 27 images de plus : surveiller le poids de `docs/Build`).

## Plus tard
- Suite de la refonte hack'n'slash : combos, annonces pour tous les monstres, rôles variés, meutes mixtes et chefs de meute (combat-designer).
- Prologue jouable. (La porte du Guetteur, deux salles derrière elle et le boss final passent dans le chapitre 1 : `specs/chapitre1.md`.)
- Chapitre 2 « Les Feux du Nord » (proposé) : le Guetteur au nord, les 31 autres balises, la lumière qui a répondu au phare, l'Emblème d'éveil.
- Réécriture des dialogues (Nicolas les trouve « bateau », 19 déc.) : après le chapitre 1 complet.
- Si le chapitre 1 déborde : apparitions furtives de la silhouette sans visage, quêtes `q_sceau` et `q_fer`, illustration de fin, musiques facultatives, Éteignoirs qui éteignent les lanternes.
- Emblèmes d'éveil, fusion à la forge, portails entre zones.
- Version iPhone native.

## Bruitages (19 déc. 2026)
11 bruitages générés avec ElevenLabs Sound Effects v3 (environ 27 crédits ElevenLabs) : coup, critique, esquive, mort_monstre, soin, niveau, quete, ui, pietinement, charge, boss_phase. Mono, OGG, normalisés au pic (clic d'interface et esquive plus discrets). Dans `Assets/Resources/Sfx`. À valider à l'oreille par Nicolas.

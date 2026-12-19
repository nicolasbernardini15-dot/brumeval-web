# Chapitre 1 complet — « La lanterne éteinte », du début à la fin

Rédigé par le producteur le 19 déc. 2026. Demande de Nicolas : « générer la suite, par exemple le chapitre 1 entièrement, du début à la fin, pour avoir une version de jeu, de quoi pouvoir jouer au moins une petite heure. » Les dialogues sont jugés « bateau » : on les affinera plus tard. Ici, on veut un vrai début, un vrai milieu et une vraie fin.

Aucune ligne de code n'est touchée par ce document. La bêta 0.14 (réapparition des monstres au changement de carte, boss refaisables, ramassage au bouton, 2 anneaux et une amulette, encyclopédie complète dès le début) est en cours chez le programmeur : tout le code du chapitre passe **après** elle.

**Objectif en une phrase** : le joueur part de Brumeval au soir de sa Veille et termine le chapitre 1 face au Veilleur disparu, avec une révélation et une ouverture vers le chapitre 2, en 60 à 80 minutes pour quelqu'un qui découvre le jeu.

---

## 1. État actuel (bêta 0.13 + 0.14 en cours)

### 1.1 Les 5 cartes
| Carte | id | Niveau de zone | Contenu | Image peinte |
|---|---|---|---|---|
| Brumeval (village) | `brumeval` | 1 | 12 PNJ (dont 7 marchands ou services), auberge, coffre, portail de Sibre | Oui |
| Lisière des Saules | `lisiere` | 2 | 6 meutes, 23 monstres (8 loups, 6 champignons, 9 slimes), boss Grand Cerf blanc ; sortie est fermée jusqu'au Cerf | Oui (retouchée pour la sortie est) |
| Marais des Lanternes | `marais` | 6 | Oriane (boutique), 6 meutes dont 2 élites nommées (14 monstres), 3 balises, 2 coffres dont 1 secret | **Non** (formes provisoires) |
| Chapelle engloutie | `chapelle` | 7 | 5 meutes dont 1 élite nommée (10 monstres), coffre, page du journal d'Ancel, mini-boss Sonneur noyé | **Non** |
| Puits des Lueurs | `crypte` | 8 | 2 meutes (3 monstres), feu de veille, sceau du Guetteur (porte scellée), boss Avaleuse de lueurs, coffre du boss | **Non** |

### 1.2 Quêtes (9 : 6 principales, 3 secondaires, 1 035 XP au total)
| Quête | Type | Donneur → rendu | XP |
|---|---|---|---|
| La nuit de la Veille | principale, parler | Maëlle → Orso | 20 |
| Des hurlements à la lisière | principale, 5 loups | Orso | 60 (+ Arme de Veilleur, légendaire) |
| Remèdes de brume | secondaire, 4 chapeaux (65 % sur 6 champignons) | Ysolde | 40 |
| La mousse qui rampe | secondaire, 6 slimes | Bram | 55 |
| Le Cerf blanc | principale, boss | Maëlle | 150 |
| Le chemin du marais | principale, parler | Maëlle → Oriane | 40 |
| Les balises éteintes | principale, 3 balises | Oriane | 180 |
| Ce que boit la brume | principale, 3 étapes (chapelle, Sonneur, Avaleuse) | Oriane → Orso | 400 |
| Des leurres pour Gaël | secondaire, 4 leurres (60 % sur 6 crapauds) | Gaël | 90 |

### 1.3 Boss
| Boss | Niveau | PV | Durée calculée (`equilibrage-0.11.md`) |
|---|---|---|---|
| Grand Cerf blanc | 5 | 3 200 | 60 à 95 s à 2 héros de niveau 4-5 |
| Le Sonneur noyé (mini-boss) | 8 | 5 200 | 43 s à 3, 65 s à 2 |
| L'Avaleuse de lueurs | 9 | 8 500 | 62 s à 3, 93 s à 2 |

### 1.4 PNJ (13)
Maëlle, Corentin (auberge), Ysolde, Bram, Sibre (portails), Orso, Lison, Gaël, Solenn, Aubin, Mahaut, le Colporteur, Oriane. Sans image : Solenn, Aubin, Mahaut, le Colporteur, Oriane.

### 1.5 Histoire telle qu'elle est
La lanterne du phare s'éteint seule le soir de la Veille du héros. Orso a vu une silhouette sans visage. Les loups fuient ; le Grand Cerf blanc, devenu fou, porte à ses bois la lanterne brisée du Veilleur disparu il y a vingt ans (Ancel). La brume s'ouvre vers le Marais ; Oriane donne la Braise de Veille ; 3 balises rallumées ouvrent la chapelle ; le Sonneur tombe ; sous la chapelle, l'Avaleuse avait bu la flamme mère. Rapportée à Orso, la flamme rallume le phare… en bleu, sans chaleur. Carton « Fin de la démo — Chapitre 2 : la Crypte du Guetteur ».
Fils laissés ouverts : la silhouette sans visage, la page d'Ancel (« Quelqu'un, derrière, attend qu'on éteigne tout »), la porte scellée tiède, les poissons et les leurres tournés vers le nord, les 32 balises d'Oriane, Sibre (« Reviens quand tu auras vu la crypte »), l'Emblème d'éveil sans effet.

### 1.6 Temps de jeu actuel, du début à la fin (estimation sur le papier)
Personne n'a encore joué le chapitre de bout en bout (STUDIO.md : le Marais n'a jamais été joué en entier). Ce calcul est donc une estimation, pas une mesure.

Hypothèses :
- Héros à 3,6 cases/s ; avec les virages, les arrêts et le ramassage, environ 2,5 cases/s. Une carte de 32 x 18 se traverse en 12 à 16 s, plus 1 à 2 s de fondu à chaque changement de carte.
- Combats de meute : 10 à 15 s à la Lisière (`equilibrage-0.11.md` § 4), 15 à 30 s au Marais (échassier 2-3 s, tourbier 8 s), élites 30 à 45 s.
- Boss : durées du § 1.3 ; un joueur qui découvre perd environ une fois contre le Cerf et une fois contre un boss du Marais (2 à 3 min de retour à chaque fois).
- Dialogues : environ 45 bulles de quête à 3 s = un peu plus de 2 min.
- Niveaux (`equilibrage-0.11.md` § 2) : il faut un tour et demi de Lisière pour arriver niveau 4-5 devant le Cerf. Avec la 0.14, les monstres reviennent en changeant de carte : le second tour impose un aller-retour, et retraverser la Lisière pour aller au Marais redonne des combats.
- Collectes : 4 chapeaux sur 6 champignons à 65 % réussit en un tour 65 fois sur 100 ; 4 leurres sur 6 crapauds à 60 %, 54 fois sur 100. Sinon, un passage de plus.

| Moment | Calcul | Temps |
|---|---|---|
| Titre, choix du héros, carton, introduction, Maëlle puis Orso | 2 dialogues, 22 cases de marche | 3 min |
| Lisière, 1er tour | 6 meutes x 15 s + 50 cases de marche + butin | 3 min |
| Retour au village : Orso, Bram, Ysolde, Maëlle, achats (environ 200 or) | 3 rendus de quête, 2 marchands | 3 min |
| Lisière, 2e tour (niveau 4 → 5), chapeaux manquants | 6 meutes plus rapides | 3 min |
| Grand Cerf blanc | 60-95 s, 1 défaite probable | 2 à 5 min |
| Retour à Maëlle, puis retraversée de la Lisière (monstres revenus) | 2 cartes + quelques combats | 2,5 min |
| Marais : Oriane, 6 meutes dont 2 élites, 3 balises, 2 coffres | 14 monstres, environ 70 cases | 6 à 8 min |
| Chapelle : 5 meutes dont 1 élite, coffre, page, Sonneur | 10 monstres + 45-65 s, défaite possible | 4 à 7 min |
| Puits : 2 meutes, feu de veille, Avaleuse | 3 monstres + 60-95 s, défaite possible | 2,5 à 5 min |
| Portail, Orso, fin ; leurres de Gaël | 2 rendus, parfois un passage de plus | 1,5 à 3 min |
| Menus (Sac, légendaires, encyclopédie, marchands) sur toute la partie | | 3 à 5 min |
| **Total** | | **34 à 50 min, environ 40 min pour un joueur qui découvre** |

Nicolas, qui connaît déjà le chemin jusqu'au Marais, le refait en 25 à 30 min. **Il manque donc 20 à 30 minutes et une vraie fin** : aujourd'hui le chapitre s'arrête sur un carton « Fin de la démo » sans boss final ni réponse.

---

## 2. Ce qui manque pour un chapitre 1 d'environ une heure

### 2.1 Le déroulé complet en trois actes
Les actes I et II existent déjà ; l'acte III est nouveau. Les noms de quêtes, de lieux et de créatures sont des propositions : le `narrative-designer` peut les changer, pas la structure.

**Acte I — La lanterne éteinte** (village, Lisière ; existe)
La Veille, les loups, le Cerf blanc, la lanterne brisée d'Ancel. Ajouts : une réplique d'Orso qui dit qu'il était le binôme de Veille d'Ancel il y a vingt ans (il est resté au phare, Ancel est descendu) ; la quête de Lison (§ 2.3) ; la 1re page d'Ancel.

**Acte II — Les balises** (Marais, Chapelle, Puits ; existe)
Inchangé, sauf : la fin. Rendre « Ce que boit la brume » ne finit plus le jeu. Orso rallume le phare : bleu. Il essaie de l'éteindre : impossible, la flamme ne se laisse pas souffler. 2e page d'Ancel sur l'îlot secret (la vieille cape posée sur la pierre), 3e page à l'ossuaire de la chapelle (existe).

**Acte III — La flamme bleue** (nouveau, 25 à 30 min)
1. **La nuit bleue** (village de nuit). Le phare bleu appelle la brume. La nuit tombe sur Brumeval, les villageois se barricadent. Des Éteignoirs mouchent les lanternes du village une à une, des noyés montent du Marais. Le groupe nettoie 3 meutes sur la place, à la forge et devant l'auberge. Quand la dernière tombe, l'étang de Gaël bouillonne : **le Passeur noyé** en sort, debout sur une barque fantôme (mini-boss). C'est lui qui faisait traverser le marais aux Veilleurs, autrefois. Vaincu, il laisse tomber une lanterne de passeur éteinte ; l'aube se lève.
2. **L'œil s'ouvre**. Au matin, Sibre : les portails se sont réveillés sous la lumière bleue, et il en sent un qui donne sous la chapelle, là où la pierre était tiède. Le sceau du Guetteur s'est ouvert. Il ouvre un passage direct vers le feu de veille du Puits (pas besoin de retraverser le Marais).
3. **La Galerie des Veilleurs** (nouvelle carte). Derrière la porte scellée : l'ossuaire des anciens Veilleurs, des statues portant chacune une lanterne morte. Il faut rallumer 4 lanternes de Veilleurs avec la Braise de Veille pour lever la grille du fond. Monstres nouveaux, 2 élites nommées, 4e page d'Ancel, coffre.
4. **Le Veilleur sans visage** (nouvelle carte, Salle de l'Œil). Une salle ronde, un œil immense gravé au mur du fond, quatre brasiers. Au centre, la silhouette sans visage : **Ancel**. Le Guetteur le tient. Boss final (§ 2.5).
5. **La révélation** (scène après le boss, Ancel retrouve son visage) :
   - La silhouette sans visage, c'était lui. Il n'a pas disparu : depuis vingt ans, il tenait la porte fermée de l'intérieur. La brume lui a pris le visage, pas la volonté.
   - C'est lui qui a accroché sa lanterne brisée aux bois du Cerf : il ne pouvait plus parler, c'était son seul moyen de prévenir.
   - La flamme mère est passée par le ventre de l'Avaleuse : elle en est ressortie bleue, la couleur du Guetteur. En la rallumant au phare, le héros a allumé un signal. C'est ce signal qui a ouvert l'œil du sceau : le héros a fait, sans le savoir, ce que le Guetteur attendait.
   - Le Guetteur ne vit pas sous Brumeval. Il regarde depuis le nord, à travers toute la brume. Les 32 balises d'Oriane n'étaient pas un chemin pour les passeurs : c'était une ligne de garde, tournée vers le nord (les poissons et les leurres de Gaël le disaient déjà).
   - Ancel ouvre sa lanterne : il y a gardé vingt ans une braise dorée, la dernière de la vraie flamme mère. Il la donne, et reste derrière pour refermer la porte. « Dis à Orso que j'ai tenu ma Veille. »
6. **Rallumer la Veille**. Retour au village. Orso et le héros remplacent la flamme bleue par la braise dorée : le phare redevient chaud et doré. Puis, très loin au nord, au-dessus de la brume, une lumière bleue s'allume en réponse. Carton « Fin du chapitre 1 — La lanterne éteinte », puis « Chapitre 2 : Les Feux du Nord », puis l'écran de fin (temps de jeu, niveau, monstres vaincus, quêtes).

Ce qui reste ouvert pour le chapitre 2 : le Guetteur et le nord, les 31 autres balises, la lumière qui a répondu, l'Emblème d'éveil (Maëlle sait ce qu'il éveille).

### 2.2 Quêtes principales
| id proposé | Titre | Type | Donneur → rendu | Étapes | XP / or (premières valeurs) |
|---|---|---|---|---|---|
| `q_avaleuse` (modifiée) | Ce que boit la brume | inchangée | Oriane → Orso | texte de rendu changé : la flamme bleue ne s'éteint pas | 400 / 120 |
| `q_nuit` | La nuit bleue | tuer | Orso → Orso | 3 meutes du village de nuit, puis le Passeur noyé | 200 / 100 |
| `q_oeil` | L'œil s'ouvre | étapes | Sibre → Orso | 1. Passer le portail de Sibre ; 2. Rallumer les 4 lanternes de la Galerie ; 3. Vaincre le Veilleur sans visage | 450 / 150 |
| `q_rallumer` | Rallumer la Veille | parler | Orso | Rapporter la lanterne d'Ancel ; fin du chapitre | 300 / 200 |

`Database.ChapterEndQuest` passe de `q_avaleuse` à `q_rallumer`.

### 2.3 Quêtes secondaires (5)
| id proposé | Titre | Acte | Donneur | Objectif | Récompense (premières valeurs) | Rôle |
|---|---|---|---|---|---|---|
| `q_lison` | La lanterne de papier | I (après le Cerf) | Lison | Retrouver sa lanterne de papier près des pierres levées de la Lisière (objet à toucher) ; elle dit que « l'homme sans visage » la lui avait rendue une fois | 40 XP, Ruban de Lison (anneau magique fixe) | Annonce Ancel ; utilise les 2 anneaux de la 0.14 |
| `q_tourbe` | Cœurs de tourbe | II | Mahaut | 3 Cœurs de tourbe (Tourbiers, 70 % ; 5 tourbiers sur le Marais, la Chapelle et le Puits) | 120 XP, 3 grandes potions de soin, Anneau de tourbe (anneau magique fixe) | Donne une raison de battre les tourbiers |
| `q_pages` | Le journal d'Ancel | I à III | Orso (dès la 1re page ramassée) | 4 pages : Lisière, îlot secret du Marais, ossuaire de la Chapelle (existe), Galerie | 200 XP, Insigne de la Veille (amulette magique fixe) ; Orso raconte la nuit d'il y a vingt ans | Fil rouge de l'histoire, rendu juste avant la fin |
| `q_fer` | Du fer de Veilleur | III | Bram | 4 Fers de veille (Armures en veille, 60 %) | 150 XP, 40 fragments, une arme rare générée pour la classe du héros (niveau d'objet 11) | Prépare le boss final |
| `q_sceau` | L'œil dans la pierre | III | Aubin (après avoir examiné le sceau) | 3 Éclats de sceau (Œils de brume 40 %, L'Œil-Sentinelle 100 %) | 150 XP, une impression d'aspect gratuite chez lui | Fait servir le recueil des aspects de la 0.13 |

Chances de réussite : 3 cœurs sur 5 tourbiers à 70 % = 84 % en un passage ; 4 fers sur environ 8 armures à 60 % = 83 % ; 3 éclats = presque toujours (l'élite en donne un).

### 2.4 Nouvelles zones (3 cartes, dont une variante du village)
| Carte | id proposé | Niveau de zone | Rôle | Contenu |
|---|---|---|---|---|
| Brumeval de nuit | `brumeval_nuit` | 10 | Le village attaqué : faire peur là où on se sentait à l'abri | Même grille que le village (copie), même cadrage peint, de nuit. PNJ rentrés chez eux sauf Orso. 3 meutes (place, forge, auberge), le Passeur noyé qui sort de l'étang quand les 3 meutes sont vaincues. Sortie vers la Lisière fermée par la brume pendant la nuit. |
| Galerie des Veilleurs | `galerie` | 10 | Le donjon de l'acte III : comprendre qui étaient les Veilleurs | Entrée à l'ouest (depuis la porte du Puits). Long couloir en lacets, alcôves de statues. 6 meutes, 2 élites nommées, 4 lanternes de Veilleurs à rallumer (comme les balises), page 4, coffre. Sortie est vers la Salle de l'Œil, fermée tant que les 4 lanternes ne sont pas rallumées. Environ 50 cases de parcours, aucun passage d'une case. |
| Salle de l'Œil | `oeil` | 11 | L'arène finale | Antichambre à l'ouest avec un feu de veille (point de retour après une défaite) et 1 meute. Arène ronde à l'est, au moins 13 x 10 cases libres, 4 brasiers dans les coins (objets à toucher pendant le combat), Ancel au centre, éveil quand on passe la colonne d'entrée (`wakeX`, comme l'Avaleuse : entrée par l'ouest obligatoire). Au fond, un passage fermé par une brume « vers le nord » (chapitre 2). |

Et une modification : **Puits des Lueurs**, nouvelle sortie `2` dans le mur est (porte du sceau) vers la Galerie, fermée tant que la nuit bleue n'est pas finie. La carte peinte `carte_crypte`, pas encore faite, doit montrer cette porte de façon à ce qu'elle puisse s'ouvrir (§ 4).

### 2.5 Nouveaux monstres, élites et boss (premières valeurs, à recalculer par le game-designer)
Tous réutilisent des façons de se battre déjà codées au Marais (coup en ligne, tir lobé, cône, invocation, ruée, plongée, pluie), pour limiter le code.

Repère pour les chiffres : un Barbare de niveau 11 équipé a environ 330 PV et 30 de défense (18 dégâts retirés par coup) ; un Prêtre environ 220 PV et 22 de défense. Les attaques ci-dessous font 6 à 11 % de PV par coup ordinaire, comme au Marais.

| id | Nom | Rôle | Niv. | PV | Att. | Déf. | Vit. | Portée | XP | Or | Façon de se battre |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `eteignoir` | Éteignoir | essaim rapide | 10 | 70 | 30 | 3 | 3,8 | 1,0 | 18 | 2-6 | petite créature de suie aux ailes de phalène ; morsure vive annoncée 0,25 s ; meutes de 5 ; au village, éteint les lanternes |
| `armure_veille` | Armure en veille | tank à bouclier | 10 | 460 | 38 | 13 | 1,5 | 1,5 | 70 | 10-18 | armure vide d'un ancien Veilleur, brume dedans ; coup annoncé 0,45 s ; coup d'écu en cône (100°, 2,2 cases, x 1,6, recul) toutes les 7 s ; poids 3 ; butin : Fer de veille |
| `cirier` | Cirier pâle | tireur | 11 | 160 | 34 | 5 | 1,6 | 5,5 | 45 | 6-12 | silhouette de cire fondue au cierge bleu ; jet de cire lobé (cercle rouge), flaque qui ralentit 3 s ; saut en arrière |
| `oeil_brume` | Œil de brume | sentinelle immobile | 11 | 220 | 44 | 6 | 0 | 6 | 50 | 6-14 | œil flottant entouré de brume ; rayon annoncé 0,9 s (ligne rouge de 6 cases) ; placé aux passages ; butin : Éclat de sceau |

Élites nommées (Galerie) : **Le Porte-Bannière** (Armure en veille, trait Enraciné, garde la 4e lanterne) et **L'Œil-Sentinelle** (Œil de brume, 3 rayons en éventail).

**Mini-boss : Le Passeur noyé** (`passeur`, village de nuit) — niveau 10, 7 000 PV, attaque 40, défense 9, vitesse 2,4, 450 XP, 120-160 or.
- Gaffe : cône de 100° sur 2,4 cases, x 1,4, recul (coup de base annoncé, comme la volée du Sonneur).
- La barque : il se ramasse 0,9 s, rectangle rouge de 8 cases, il traverse la place sur sa barque fantôme (ruée, x 1,8).
- Sous 50 % : « Les noyés le suivent ! », 2 Échassiers pâles sortent de l'étang (à 50 % et 25 %) ; pluie de lanternes de noyés (6 cercles).
- Durée visée : environ 47 s à 3 héros de niveau 10 (150 dégâts/s), 70 s à 2.

**Boss final : Ancel, le Veilleur sans visage** (`ancel`, Salle de l'Œil) — niveau 12, 18 000 PV, attaque 46, défense 11, vitesse 2,9, 800 XP, 250-350 or. Insensible au recul (poids 0), ébranlé par les aspects comme tous les boss.
- **Règle de la salle, lisible en une phrase : la lumière l'affaiblit.** Les 4 brasiers sont allumés au début. Chaque brasier allumé lui fait subir +10 % de dégâts (+40 % au plus). On rallume un brasier éteint en le touchant (bouton contextuel, § 3 ux-mobile), avec la Braise de Veille.
- Phase 1 (100 à 60 %) : fléau-lanterne (cône de 120° sur 2,6 cases, x 1,5) ; course d'ombre (ruée de 7 cases) ; **mouchage** toutes les 12 s : il éteint le brasier le plus proche d'un héros (la salle s'assombrit d'un cran).
- Phase 2 (60 à 25 %) : « L'œil s'ouvre ! » ; l'œil du mur s'allume ; il se fond dans la brume et jaillit sous le héros contrôlé (plongée : cercle qui suit puis se fige) ; pluie de cire froide (6 cercles) ; appelle 2 Armures en veille (2 au plus) ; mouchage toutes les 9 s.
- Phase 3 (sous 25 %) : « Ancel résiste ! » ; une attaque spéciale sur trois est annulée (il hésite 2 s, ébranlé). À zéro PV il ne meurt pas : il tombe à genoux, la brume le quitte, scène de la révélation (§ 2.1).
- Durée visée : un groupe de 3 de niveau 12 fait environ 190 dégâts/s (attaque +30 % entre le niveau 9 et le niveau 12, arme de niveau 10-11, même méthode que `equilibrage-0.11.md` § 1) : 95 s en frappant tout le temps, **environ 2 min** avec les brasiers, les esquives et la phase 3 ; environ 2 min 30 à 2 héros.
- Refaisable (règle de la 0.14) : la brume reforme la silhouette (« La brume reforme le Veilleur… »), même combat, pas de scène.

### 2.6 Nouveaux PNJ
Aucun PNJ nouveau à demeure. Ancel apparaît dans la scène de fin avec son visage (image `pnj_ancel`). Facultatif : la silhouette sans visage aperçue de loin deux fois (Lisière après le Cerf, îlot secret du Marais), qui s'efface quand on approche (réutilise l'image du boss, aucun dialogue).

### 2.7 Progression de niveau visée
Courbe existante : XP pour passer un niveau = 25 x niveau^1,6 ; cumul : niveau 10 à 3 342, niveau 11 à 4 337, niveau 12 à 5 500, niveau 13 à 6 836.

| Zone | Niveau de zone (objets) | Héros à l'entrée → à la sortie | XP de la zone (environ) |
|---|---|---|---|
| Brumeval | 1 | 1 | |
| Lisière (un tour et demi) + Cerf | 2 | 1 → 5-6 | 920 |
| Marais | 6 | 6 → 7-8 | 730 |
| Chapelle + Sonneur | 7 | 8 | 630 |
| Puits + Avaleuse + rendu | 8 | 9 → 10 | 1 080 |
| Brumeval de nuit + Passeur + `q_nuit` | 10 | 10 → 11 | 950 |
| Galerie (environ 800) + `q_fer` et `q_sceau` | 10 | 11 → 12 | 1 100 |
| Salle de l'Œil + Ancel, puis rendus `q_oeil`, `q_pages`, `q_rallumer` | 11 | 12 → 13 | 1 900 |

Attention : les quêtes secondaires nouvelles des actes I et II (Lison, Mahaut) ajoutent environ 160 XP avant le Marais. Le game-designer vérifie que le Marais ne devient pas trop facile (au besoin, il baisse leur XP).

### 2.8 Butin et légendaires des nouveaux boss
Règles de la 0.13 inchangées : boss et élites nommées à 15 % de légendaire, premier légendaire garanti à la première victoire sur un boss pour un héros qui n'en porte pas, garde-chance de 15. Avec la 0.14, chaque boss se refait pour son légendaire propre.

| Objet | Type | Où | Chance | Pouvoir (aspect fixe, qualité 100) |
|---|---|---|---|---|
| Anneau du Passeur | anneau, légendaire nommé | Passeur noyé | 35 % | proposé : **Dernier passage** (nouveau) : « Quand un allié tombe K.O. à moins de 6 cases, il est relevé aussitôt avec {v} de ses PV. Une fois toutes les 90 s. » (25 – 40 %). Sinon : Braises de sentier (existe). |
| Fléau-lanterne d'Ancel | arme de toutes les classes, légendaire nommé | Ancel | 30 % | proposé : **Lanterne sourde** (nouveau) : « Toutes les 6 s, le coup de base suivant libère une onde de lumière : {v} de l'attaque aux ennemis à 2 cases, ébranlés 2 s. » (120 – 180 %). Sinon : Mèche (existe). |
| Lanterne d'Ancel | objet clé | scène de fin | 100 % | — |
| Ruban de Lison, Anneau de tourbe | anneaux magiques fixes | quêtes | 100 % | — |
| Insigne de la Veille | amulette magique fixe | quête des pages | 100 % | — |
| Fer de veille, Éclat de sceau, Cœur de tourbe, Lanterne de papier | objets de quête | monstres, Lisière | voir § 2.3 | — |
| Pages d'Ancel 1, 2 et 4 | objets clés (la 3 existe) | Lisière, Marais, Galerie | 100 % | — |

### 2.9 Temps de jeu visé avec le chapitre complet
| Moment nouveau | Temps |
|---|---|
| Rendu de la flamme, phare bleu, nuit qui tombe | 2 min |
| Nuit bleue : 3 meutes (environ 13 monstres) + Passeur (défaite possible) | 4 à 6 min |
| Matin : Sibre, Orso, marchands (niveau 10, 2 anneaux) | 2 min |
| Galerie : 6 meutes (environ 20 monstres), 2 élites, 4 lanternes, coffre, page | 8 à 10 min |
| Salle de l'Œil : antichambre, Ancel (environ 2 min, 1 défaite probable) | 4 à 7 min |
| Révélation, retour, phare doré, fin | 2 à 3 min |
| 5 quêtes secondaires (dont la moitié sur l'acte III) | 8 min |
| Allers-retours de plus dus à la 0.14 | 2 min |
| **Ajout** | **32 à 40 min** |
| **Chapitre complet, joueur qui découvre** | **environ 60 à 80 min (milieu : 70 min)** |
| **Nicolas (actes I-II connus)** | **environ 55 à 65 min** |

---

## 3. Découpage en lots de travail

Ordre normal : conception → ressources → code → ergonomie → tests → publication. Le code attend la fin de la 0.14 (mêmes fichiers : `Database.cs`, `Game.cs`, `Hud.cs`).

| Lot | Métier | Contenu | C'est fini quand… | En parallèle de |
|---|---|---|---|---|
| 0 | `programmeur-unity` | Bêta 0.14 en cours | elle est compilée sur le Mac et jouée par le `testeur-qa` | lots 1 à 5 |
| A | `directeur-artistique`, `sound-designer` | **Rattrapage** : images et sons du Marais, de la Chapelle et du Puits jamais générés (§ 4 A) ; prompts déjà écrits dans `specs/marais.md` § 6, 9, 10, 11 | les fichiers sont dans `Assets/Resources`, regardés (images) et validés à l'oreille par Nicolas (sons) ; les 3 grilles recalées sur les cartes peintes par le `level-designer` | tout de suite, après chiffrage et accord |
| 1 | `narrative-designer` | Textes de l'acte III (scènes, quêtes, 4 pages, révélation, cartons de fin), répliques à ajouter aux actes I-II (Orso binôme d'Ancel, Lison, phare bleu qui ne s'éteint pas), fiches d'encyclopédie de tout le nouveau (encyclopédie complète dès le début avec la 0.14 : chaque entrée doit avoir ses textes) | `specs/chapitre1-textes.md` relu par le producteur, aucun nom copié d'un jeu existant | lots 2 et 3 dès que le § 2.1 est validé par Nicolas |
| 2 | `level-designer` | Grilles `VILLAGE_NUIT`, `GALERIE`, `OEIL` et la sortie est du Puits dans `tools/maps.py` (vérifiées par le script) ; meutes, objets à toucher (lanternes, brasiers, pages, lanterne de Lison), images de disposition 2048 x 1152 pour les prompts ; prompts des 3 cartes et de la retouche du village | les grilles passent la vérification de `tools/maps.py` (le script réécrit `MapData.cs` quand tout passe : avant la fin de la 0.14, vérifier sur une copie hors d'`Assets/Scripts`) ; dispositions et prompts livrés au directeur artistique | lot 3 |
| 3 | `game-designer` + `combat-designer` | Chiffres des 4 monstres, des 2 boss, des élites ; courbe de niveaux du § 2.7 ; récompenses, prix, butin ; règle des brasiers ; durée des boss recalculée (méthode `equilibrage-0.11.md`) ; les 2 aspects nouveaux si Nicolas dit oui | `specs/chapitre1-equilibrage.md` avec les calculs ; aucun boss sous 40 s ni au-dessus de 3 min à 2 héros | lot 2 |
| 4 | `directeur-artistique` | Images nouvelles (§ 4 B) : prompts, chiffrage par le coordinateur, génération après l'accord de Nicolas ; cartes rendues au `level-designer` pour le recalage | images dans `Assets/Resources`, regardées une par une (transparence, regard vers la gauche pour les monstres, pas de texte) | lot 5 ; les cartes attendent les dispositions du lot 2 |
| 5 | `sound-designer` | Musiques et bruitages nouveaux (§ 4 C) | fichiers OGG en place, choisis par Nicolas en QCM | lot 4 |
| 6 | `programmeur-unity` | Code (liste ci-dessous), modèle Fable | compile sans erreur sur le Mac ; partie complète jouable de « Nouvelle partie » à l'écran de fin dans l'éditeur | après la 0.14 et les lots 1 à 3 ; les images et sons peuvent arriver après (replis) |
| 7 | `ux-mobile` | Bouton contextuel des brasiers en plein combat (avec la 0.14, le gros bouton sert à attaquer en combat et à ramasser hors combat : il faut une règle claire pour « Allumer » sous la pression), lisibilité de la nuit (contraste, cercles rouges sur fond sombre), scène de fin | relecture sur iPhone en 16:9 et 19,5:9, corrections faites | après le lot 6 |
| 8 | `testeur-qa` | Une partie complète sur l'iPhone, chronométrée acte par acte ; sauvegarde et reprise à chaque acte ; boss refaits ; défaite dans la Salle de l'Œil (retour au feu) ; sauvegarde de la 0.14 où le chapitre était « fini » | rapport avec les temps réels ; partie complète d'au moins 55 min pour un rythme normal ; aucun blocage | après le lot 7, sur la version en ligne |
| 9 | Nicolas | Publication | accord explicite de Nicolas | — |

Code du lot 6 (pour le `programmeur-unity`) :
1. Fin déplacée : `ChapterEndQuest = "q_rallumer"`, textes de fin (« Fin du chapitre 1 », « Chapitre 2 : Les Feux du Nord »). Le rendu de `q_avaleuse` lève un drapeau « phare bleu » au lieu de finir le jeu.
2. Village de nuit : une `MapDef` de plus sur une copie de la grille, choisie à la place du village tant que `q_nuit` est en cours ; musique et ambiance à elle ; PNJ cachés sauf Orso ; boss qui s'éveille quand les meutes de la carte sont vaincues (nouvelle condition d'éveil).
3. Sortie est du Puits (condition : `q_nuit` rendue), cartes `galerie` et `oeil`. Les balises du Marais sont codées pour une seule carte (`FlagBeacons`, `BeaconsNeeded = 3`) : en faire un groupe de lanternes par carte (Galerie : 4).
4. Portail de Sibre vers le feu de veille du Puits, une fois `q_oeil` donnée.
5. 4 monstres (formes de coups existantes ; l'Œil de brume a une vitesse de 0), le Passeur (attaques existantes), Ancel : brasiers utilisables pendant le combat, bonus de dégâts par brasier allumé, attaque nouvelle « mouchage », phase 3 (attaque annulée une fois sur trois), fin sans mort suivie de la scène, musique de boss propre à un monstre.
6. Données : 3 quêtes principales, 5 secondaires, objets et légendaires nommés du § 2.8, les 2 aspects nouveaux si Nicolas dit oui (`Aspects.cs` / `ActorAspects.cs`, sans renommer aucun id existant).
7. Scène de fin : phare qui redevient doré au-dessus d'Orso, lumière bleue au nord, cartons, écran de fin (illustration facultative).
8. Encyclopédie : textes de tout le nouveau dans `BuildEncTexts`.
9. Sauvegarde : seulement des drapeaux et des champs en plus ; les parties de la 0.14 se chargent telles quelles (une partie déjà « finie » reprend au phare bleu, `q_nuit` à prendre auprès d'Orso).
10. Raccourcis de test éditeur pour la nuit, la Galerie et la Salle de l'Œil.

**Si le temps manque, dans cet ordre, vers « Plus tard »** : apparitions furtives de la silhouette, quêtes `q_sceau` puis `q_fer`, illustration de fin, musiques facultatives, Éteignoirs qui éteignent les lanternes. Le cœur du chapitre (nuit bleue, Galerie, Ancel, fin) ne se coupe pas.

---

## 4. Ressources IA à générer (liste complète, sans chiffrage)

Formats repris des fichiers déjà validés : cartes 2048 x 1152 RGB (16:9, un seul tenant, sans personnage ni texte), monstres et PNJ 1024 x 1024 RGBA fond transparent (monstres regard vers la gauche, PNJ de face), icônes 256 x 256 RGBA (découpées dans des planches de 4 x 2 par `tools/ui_slice.py`). Modèle d'image validé : GPT Image 2.6, qualité haute (`directeur-artistique.md`). Musiques : Suno v6.1, une génération = 2 versions. Bruitages : ElevenLabs, mono, OGG, normalisés. Toujours joindre en référence une image validée du même type.

Le code a un repli pour tout fichier absent : rien de ce qui suit ne bloque le jeu. « Obligatoire » veut dire : sans lui, le chapitre a l'air inachevé.

### A. Rattrapage : contenu déjà codé, jamais illustré ni sonorisé (prompts existants)

> **Correction (19 déc. 2026)** : tout le lot A existe déjà sur le Mac de Nicolas (cartes, monstres, Oriane, marchands, coffre, flamme, icônes, musique du marais, ambiances, bruitages). Il manquait seulement dans le dépôt ; il y est recopié depuis (sauf les musiques). Reste du lot A : **la retouche de `carte_crypte.png`** pour la porte du sceau (A3), 1 image.

| # | Fichier | Contenu | Format | Variantes | Statut |
|---|---|---|---|---|---|
| A1 | `Sprites/carte_marais.png` | Marais des Lanternes (`marais.md` § 6.1 + `specs/marais/carte_marais_disposition.png`) | 2048 x 1152 | 2 | obligatoire |
| A2 | `Sprites/carte_chapelle.png` | Chapelle engloutie (§ 6.2) | 2048 x 1152 | 2 | obligatoire |
| A3 | `Sprites/carte_crypte.png` | Puits des Lueurs (§ 6.3) **modifié** : la porte du mur est peinte entrouverte sur un passage sombre (chaînes brisées pendantes), le passage praticable sur les cases de la nouvelle sortie ; fermée, c'est la brume du code qui la couvre. Disposition à refaire par le `level-designer` avant génération | 2048 x 1152 | 2 | obligatoire |
| A4-A10 | `Sprites/monstre_echassier`, `monstre_crapaud`, `monstre_follet`, `monstre_tourbier`, `monstre_lanternier`, `monstre_sonneur`, `monstre_avaleuse` (.png) | § 9.1 à 9.7 | 1024 x 1024, transparent | 2 chacun (7 images) | obligatoire |
| A11 | `Sprites/pnj_oriane.png` | § 10 | 1024 x 1024, transparent | 2 | obligatoire |
| A12-A15 | `Sprites/pnj_armuriere`, `pnj_joaillier`, `pnj_apothicaire`, `pnj_colporteur` (.png) | Solenn, Aubin, Mahaut, le Colporteur (prompts à écrire d'après leurs répliques dans `Database.cs`) | 1024 x 1024, transparent | 2 chacun (4 images) | obligatoire |
| A16 | `UI/coffre_ferme.png` et `UI/coffre_ouvert.png` | Planche de 2 états (fermé ; ouvert avec lueur dorée), vue 3/4 de dessus | planche 2048 x 1024, découpée en 2 images de 512 x 512 | 2 | obligatoire |
| A17 | `Sprites/flamme_balise.png` | Flamme dorée posée sur les balises, lanternes, brasiers et feux de veille | 512 x 512, transparent | 2 | obligatoire |
| A18 | Planche d'icônes 1 : `obj_leurre_falot`, `obj_braise_veille`, `obj_page_ancel` (sert aux 4 pages), `obj_flamme_mere`, `obj_bottes_echassier`, `obj_medaillon_passeur`, `obj_battant_sonneur`, `obj_croc_avaleuse` | 8 icônes d'objets | planche 2048 x 1024 (4 x 2), découpée en 256 x 256 | 1 planche (+1 reprise au besoin) | obligatoire |
| A19 | `Music/marais.ogg` | Boucle 2 à 3 min : mystère, eau, harpe et cordes graves, cloche lointaine | Suno, OGG q5 | 1 génération (2 versions) | obligatoire |
| A20-A21 | `Sfx/ambiance_marais.ogg`, `Sfx/ambiance_crypte.ogg` | Boucles de 30 s (`marais.md` § 11) | mono, OGG | 1 chacune | obligatoire |
| A22-A38 | `Sfx/echassier_bec`, `crapaud_crachat`, `crapaud_impact`, `follet_gonfle`, `follet_explosion`, `tourbier_ecrasement`, `lanternier_invocation`, `sonneur_glas`, `sonneur_volee`, `sonneur_cloche_brisee`, `avaleuse_cri`, `avaleuse_plongee`, `avaleuse_souffle`, `avaleuse_pluie`, `balise_allumee`, `brume_levee`, `coffre` (.ogg) | 17 bruitages (`marais.md` § 11) | mono, OGG | 1 chacun ; 2 variantes gardées pour `echassier_bec` et `crapaud_crachat` (répétés souvent) | obligatoire |

### B. Images nouvelles du chapitre
| # | Fichier | Contenu | Format | Variantes | Statut |
|---|---|---|---|---|---|
| B1 | `Sprites/carte_brumeval_nuit.png` | **Retouche** de `carte_brumeval.png` (même cadrage au pixel près) : nuit, lune voilée, brume au sol, fenêtres éclairées derrière des volets clos, lanternes de la place éteintes, lumière bleue froide qui tombe du phare à l'est, étang plus sombre avec des remous | 2048 x 1152 | 2 | obligatoire |
| B2 | `Sprites/carte_galerie.png` | Galerie des Veilleurs : ossuaire souterrain en lacets, alcôves de statues de Veilleurs encapuchonnés tenant chacune une lanterne éteinte (4 statues aux cases du `level-designer`), niches à crânes, bannières déchirées à la lanterne, grille de fer au fond, brume violette au sol ; disposition du lot 2 | 2048 x 1152 | 2 | obligatoire |
| B3 | `Sprites/carte_oeil.png` | Salle de l'Œil : antichambre à l'ouest (feu de veille éteint), arène ronde à l'est au sol dégagé gravé de cercles, 4 brasiers de fer dans les coins (éteints), un œil immense gravé dans une lanterne sur le mur du fond (fermé), passage au fond noyé de brume ; disposition du lot 2 | 2048 x 1152 | 2 | obligatoire |
| B4 | `Sprites/monstre_eteignoir.png` | Petite créature de suie ronde aux ailes de phalène, yeux de braise froide, mèche de chandelle tordue sur la tête | 1024 x 1024, transparent, regard à gauche | 2 | obligatoire |
| B5 | `Sprites/monstre_armure_veille.png` | Armure de Veilleur vide, brume qui sort des jointures et du heaume, écu à la lanterne gravée, pas de corps | idem | 2 | obligatoire |
| B6 | `Sprites/monstre_cirier.png` | Silhouette de cire blanche à moitié fondue, coulures, tient un cierge à flamme bleue | idem | 2 | obligatoire |
| B7 | `Sprites/monstre_oeil_brume.png` | Œil flottant dans un anneau de brume et de vieilles chaînes, iris violet | idem | 2 | obligatoire |
| B8 | `Sprites/monstre_passeur.png` | Mini-boss : grand passeur noyé, cape trempée, chapeau de passeur, longue gaffe à crochet, debout sur l'avant d'une barque fantôme translucide, lanternes de noyés pendues à la barque | idem, remplit 85 % du cadre | 2 | obligatoire |
| B9 | `Sprites/monstre_ancel.png` | Boss final : Veilleur en armure et cape usées, capuche, **pas de visage** (un vide de brume), lanterne-fléau au bout d'une chaîne, brume bleue qui le tient comme des fils | idem, remplit 85 % du cadre | 2 | obligatoire |
| B10 | `Sprites/pnj_ancel.png` | Ancel délivré pour la scène de fin : même tenue, visage retrouvé (homme d'environ 45 ans, traits creusés, regard doux), lanterne ouverte avec une braise dorée | 1024 x 1024, transparent, de face | 2 | obligatoire (c'est le moment de la révélation) |
| B11 | Planche d'icônes 2 : `obj_lanterne_papier`, `obj_ruban_lison`, `obj_coeur_tourbe`, `obj_anneau_tourbe`, `obj_fer_veille`, `obj_eclat_sceau`, `obj_insigne_veille`, `obj_lanterne_ancel` | 8 icônes | planche 2048 x 1024 (4 x 2) → 256 x 256 | 1 (+1 reprise) | obligatoire |
| B12 | Planche d'icônes 3 : `obj_anneau_passeur`, `obj_fleau_ancel` (obligatoires) + `aspect_offensif`, `aspect_defensif`, `aspect_utilitaire`, `aspect_ressource`, `aspect_mobilite`, `UI/icone_encyclopedie` (facultatifs, attendus depuis la 0.13) | 8 icônes | planche 2048 x 1024 (4 x 2) → 256 x 256 | 1 | 2 obligatoires, 6 facultatives |
| B13 | `Sprites/fx_oeil_ouvert.png` | L'œil du mur qui s'ouvre (phase 2 d'Ancel), posé par le code sur la carte | 512 x 512, transparent | 2 | facultatif (repli : halo violet du code) |
| B14 | `Sprites/fin_chapitre1.png` | Illustration de l'écran de fin : le phare de Brumeval qui brûle doré, et très loin au nord, au-dessus de la brume, une lumière bleue | 2048 x 1152 | 2 | facultatif, recommandé |

Le Passeur et Ancel réutilisent leur image pour les élites, les apparitions furtives et les refaits : aucune image en plus. Les lanternes de la Galerie et les brasiers sont peints dans la carte et reçoivent `flamme_balise.png` (A17) quand ils sont allumés.

### C. Sons nouveaux du chapitre
| # | Fichier | Contenu | Format | Variantes | Statut (repli) |
|---|---|---|---|---|---|
| C1 | `Music/nuit_bleue.ogg` | Village attaqué la nuit : thème inquiet, percussions sourdes, cordes tendues, cloche d'alarme lointaine ; boucle 2 min | Suno, OGG q5 | 1 génération | recommandé (repli `mystere`) |
| C2 | `Music/galerie.ogg` | Galerie et antichambre : lent, sacré et triste, harpe, chœur sans paroles, bourdon grave ; boucle 2 min | idem | 1 | facultatif (repli `crypte`) |
| C3 | `Music/boss_final.ogg` | Combat contre Ancel : plus ample que `boss`, thème du village joué en mineur au milieu ; boucle 2 min | idem | 1 | recommandé (repli `boss`) |
| C4 | `Music/fin_chapitre.ogg` | Scène du phare doré et écran de fin : chaleureux puis suspendu sur une note froide ; 1 min 30 | idem | 1 | facultatif (repli `victoire`) |
| C5 | `Sfx/ambiance_nuit.ogg` | Boucle 30 s : vent, volets qui battent, chien lointain, brume | mono, OGG | 1 | facultatif |
| C6-C7 | `Sfx/eteignoir_attaque`, `Sfx/mort_eteignoir` | Battement d'ailes sec et morsure ; bouffée de suie | mono, OGG | 2 variantes pour l'attaque | recommandé |
| C8-C9 | `Sfx/armure_ecu`, `Sfx/mort_armure_veille` | Coup d'écu métallique lourd ; armure vide qui s'effondre en tas | idem | 2 pour `armure_ecu` | recommandé |
| C10-C11 | `Sfx/cirier_jet`, `Sfx/cirier_impact` | Jet de cire ; éclaboussure qui grésille | idem | 1 | recommandé |
| C12-C13 | `Sfx/oeil_charge`, `Sfx/oeil_rayon` | Bourdonnement qui monte (0,9 s) ; rayon bref | idem | 1 | recommandé |
| C14-C18 | `Sfx/passeur_eveil`, `passeur_gaffe`, `passeur_barque`, `passeur_phase2`, `mort_passeur` | Eau qui jaillit et rame qui grince ; gaffe qui fouette ; barque qui fend l'eau ; appel grave ; barque qui sombre | idem | 1 chacun | recommandé |
| C19-C25 | `Sfx/ancel_eveil`, `ancel_fleau`, `ancel_mouchage`, `ancel_plongee`, `ancel_phase2`, `ancel_phase3`, `ancel_defaite` | Lanterne qui grince et murmure sans mots ; chaîne et coup de lanterne ; flamme soufflée ; fondu dans la brume puis jaillissement ; œil qui s'ouvre (résonance grave) ; souffle et battement de cœur ; lanterne posée au sol, carillon doux | idem | 1 chacun | recommandé |
| C26 | `Sfx/brasier_eteint` | Flamme étouffée, sifflement de braise | idem | 1 | recommandé (`balise_allumee` sert à rallumer) |
| C27 | `Sfx/porte_sceau` | Grande porte de pierre qui s'ouvre, chaînes qui tombent | idem | 1 | recommandé (repli `brume_levee`) |
| C28-C29 | `Sfx/phare_bleu`, `Sfx/phare_dore` | Souffle froid et carillon ; montée chaude (fin) | idem | 1 chacun | recommandé |
| C30 | `Sfx/alarme_village` | Cloche d'alarme du village au début de la nuit | idem | 1 | recommandé |
| C31 | `Sfx/page_ramassee` | Papier froissé | idem | 1 | facultatif (repli `quete`) |

### D. Voix
Aucune voix recommandée pour ce chapitre : les dialogues seront réécrits plus tard, une voix enregistrée maintenant serait à refaire. Facultatif si Nicolas y tient : la dernière réplique d'Ancel (une phrase), avec ElevenLabs.

### E. Facultatifs déjà attendus par le code (repli en place, listés pour être complet)
- Sons : `mort_<monstre>` et `annonce_<monstre>` pour chaque monstre ; `or`, `ramassage`, `butin_tombe`, `butin_rare`, `butin_legendaire`, `portail`, `portail_incantation`, `portail_passage`, `relever`, `heros_ko`, `heros_touche`, `impact_lourd`, `mort_eclatement`, `elite_apparition`, `elite_mort`, `etourdi`, `gel`, `ultime_pret`, `aspect_recueil`, `aspect_imprime`, `ui_achat`, `ui_equiper`, `ui_fermer`, `ui_onglet`, `ui_ouvrir`, `ui_page`, `ui_refus` ; les 6 ultimes (`comp_colosse`, `comp_rempart_lumiere`, `comp_mille_entailles`, `comp_tir_lanterne`, `comp_aube`, `comp_chute_etoile`).
- Images : `UI/etoile_legendaire`, `UI/plaque_bestiaire`, `UI/plaque_objets`, `UI/plaque_lieux`, `Sprites/fx_faisceau`, `Sprites/fx_coups`, pierre tombale.

### Récapitulatif
| Lot | Images | Musiques | Bruitages |
|---|---|---|---|
| A, rattrapage (obligatoire) | 3 cartes, 7 monstres, 5 PNJ, coffre (2 états), flamme, 8 icônes | 1 | 19 (dont 2 ambiances) |
| B et C, nouveau (obligatoire ou recommandé) | 3 cartes, 6 monstres et boss, 1 PNJ, 10 icônes | 2 recommandées | 25 recommandés |
| Facultatif | œil ouvert, illustration de fin, 6 icônes | 2 | 2 + liste E |

---

## 5. À trancher par Nicolas (3 questions)

1. **La fin du chapitre** : le boss final est Ancel, le Veilleur disparu, tenu par le Guetteur. Vaincu, il retrouve son visage, révèle que le phare bleu était un signal et que le Guetteur regarde depuis le nord, puis reste derrière pour refermer la porte. Le chapitre 2 s'appellerait « Les Feux du Nord ».
   *Recommandation : oui.* Tous les fils déjà posés trouvent une réponse (silhouette sans visage, lanterne aux bois du Cerf, page, porte tiède, poissons tournés vers le nord). Autre choix : un boss final créature du Guetteur, et garder Ancel pour plus tard (fin plus faible).
2. **La taille** : 3 cartes nouvelles (la nuit au village, la Galerie, la Salle de l'Œil) pour environ 70 min de jeu ; ou une version courte sans la nuit au village (une carte, un mini-boss et environ 6 min de moins, soit environ 60 min).
   *Recommandation : les 3.* La nuit au village est le moment le plus fort du chapitre et ne demande qu'une retouche d'image (même grille que le village).
3. **Les légendaires des 2 nouveaux boss** : 2 pouvoirs inédits (« Dernier passage » : relève un allié tombé ; « Lanterne sourde » : onde de lumière toutes les 6 s), un peu de code en plus ; ou des pouvoirs déjà existants (Braises, Mèche), sans code.
   *Recommandation : les 2 pouvoirs inédits.* Ils donnent une vraie raison de refaire ces boss, ce que tu as demandé pour la 0.14.

Le lot A est déjà fait (voir la correction au § 4 A) ; seule la retouche du Puits (porte du sceau) reste à générer.

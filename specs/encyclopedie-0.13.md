# Bêta 0.13 — L'encyclopédie

Demande de Nicolas : une encyclopédie en jeu pour tout consulter facilement, sur le modèle de celle qu'Ankama a
ajoutée à Dofus Rétro (mise à jour 1.49). Ce qu'on reprend, c'est l'**idée** : une encyclopédie qui se remplit
avec ce que **toi** tu as vu (« pas une encyclopédie : ton encyclopédie »), des fiches reliées entre elles, des
chances de butin chiffrées et calculées pour ton groupe, et une ouverture qui montre d'elle-même ce qui sert à
l'instant. Rien d'autre : pas de panoplies, pas de recettes (le jeu n'en a pas), aucun nom ni visuel repris.

Va avec `specs/legendaires-0.13.md` : l'onglet Aspects de l'encyclopédie **est** le recueil des aspects.
Style : celui des fenêtres de la 0.12 (cadre de bois et de fer, onglets en haut, images dans des cases, fiche sur
parchemin, textes jamais sous 14 points). Aucun fichier de code n'est touché par ce document.

---

## 0. Ce que le joueur doit ressentir

| Moment | Ressenti voulu | Ce qui le produit |
|---|---|---|
| Un nouveau monstre surgit | « C'est quoi, ce truc ? » | Il ouvre l'encyclopédie en plein combat : la fiche du monstre à l'écran est déjà là, avec ce qu'il te retire par coup |
| Il cherche un objet précis | « Où je trouve ça ? » | La fiche de l'objet dit qui le lâche, avec quelle chance, et qui le vend ; un toucher mène à la fiche du monstre |
| Il feuillette | « Il me manque encore des trucs. » | Silhouettes « ??? », compteurs (Bestiaire 9 / 14, Aspects 13 / 32) |
| Il bat 10 fois le même monstre | « Je le connais par cœur. » | La fiche s'enrichit : « Notes de veille », une ligne d'histoire et comment éviter chaque attaque |

---

## 1. Où et comment on l'ouvre

### 1.1 Choix tranché : un onglet, pas une 5e icône
La fenêtre de la 0.12 a 4 onglets (Sac, Compétences, Quêtes, Réglages) et l'écran de jeu 4 icônes en haut à
droite (66 points chacune). Une 5e icône rétrécirait la barre de boss et chargerait le haut de l'écran : contraire à
la règle de l'écran allégé. Donc :
- **5e onglet de la fenêtre, « Encyclopédie »**, entre Quêtes et Réglages (Sac, Compétences, Quêtes,
  Encyclopédie, Réglages). Icône : un livre (`UI/icone_encyclopedie`).
- La fenêtre se rouvre sur **le dernier onglet utilisé** : quelqu'un qui consulte souvent l'encyclopédie y
  revient en un seul toucher (icône Sac).
- Clavier : **L** (« livre »), libre depuis la 0.8.
- Comme toute fenêtre, elle met le jeu en pause.

### 1.2 Ouvertures qui vont droit au but (le jeu devine ce que tu cherches)
| D'où | Ce qui s'ouvre |
|---|---|
| Fenêtre ouverte **pendant un combat** (un ennemi à moins de 8 cases, ou un boss qui se bat) | Bestiaire, filtre « Autour de toi » : les monstres présents, la cible en premier, le boss avant tout ; fiche de la cible ouverte |
| **Appui long (0,5 s)** sur la barre de boss ou la barre d'élite en haut de l'écran | La fiche de ce monstre (appui long : un toucher maladroit en plein combat ne met pas en pause) |
| Bouton livre **« Fiche »** dans la bulle d'un objet (Sac, coffre, marchands) | La fiche de sa base (ou de l'objet nommé) |
| Fiche d'une compétence (onglet Compétences) | Lien « Aspects qui la modifient » vers l'onglet Aspects filtré |
| Service « Aspects » d'Aubin | Lien vers l'onglet Aspects (et retour) |

---

## 2. Disposition (16:9 et 19,5:9 ; 4:3 en § 2.3)

```
┌ Sac │ Compétences │ Quêtes │ ENCYCLOPÉDIE │ Réglages ─────────────── [x] ┐
│ [Bestiaire 9/14] [Objets 31/80] [Aspects 13/32] [Compétences] [Lieux 4/5] │
│ Ton encyclopédie : 42 %                                                   │
│ ┌ filtres (pastilles) ───────────────┐ ┌ fiche (parchemin) ─────────────┐ │
│ │ (Autour de toi) (Lisière) (Marais)  │ │ ◀ Retour                       │ │
│ │ ┌──┐┌──┐┌──┐┌──┐┌──┐               │ │ [image]  Loup gris             │ │
│ │ │  ││  ││??││  ││??│  cases avec   │ │ Ordinaire · niveau 2 · Lisière │ │
│ │ └──┘└──┘└──┘└──┘└──┘  image, nom    │ │ …                              │ │
│ │ ┌──┐┌──┐┌──┐ …        dessous       │ │ Butin  › Potion de soin 6 %   │ │
│ └─────────────────────────────────────┘ └────────────────────────────────┘ │
└───────────────────────────────────────────────────────────────────────────┘
```
- **Rangée des sous-onglets** : 5 plaques (icône + mot + compteur). Point doré sur une plaque qui a du nouveau.
- **Gauche (60 %)** : pastilles de filtre sur une ligne (défilement au doigt si trop), puis la grille de cases (5
  colonnes ; image dans la case, nom en petit dessous, cadre à la couleur de la rareté pour les objets). Point doré
  sur une case pas encore regardée.
- **Droite (40 %)** : la fiche, sur parchemin, qui défile au doigt. Les liens sont en or souligné ; les toucher
  ouvre l'autre fiche. **« ◀ Retour »** remonte l'historique (10 fiches au plus).
- Toucher une case = sa fiche à droite (pas de bulle : il faut de la place).

### 2.2 Pas de saisie de texte
La recherche se fait par **pastilles de filtre** et par les liens entre fiches. Pas de champ de recherche : le
clavier de Safari dans une page Unity est peu fiable, et le contenu tient en quelques écrans (14 monstres, une
quarantaine d'objets, 32 aspects). Une recherche au clavier pourra venir pour l'ordinateur.

### 2.3 En 4:3
Grille en 3 colonnes ; la fiche prend toute la largeur par-dessus la grille, avec « ◀ Liste » en haut.

---

## 3. Découverte progressive (« ton encyclopédie »)

> **Remplacé en bêta 0.14 (retour de Nicolas).** Plus de découverte progressive : l'encyclopédie est complète
> dès le début, comme celle des vieux jeux de rôle en ligne. Plus de « ??? », plus de compteurs de
> complétion, plus de paliers rencontré / vaincu / étudié, plus de points dorés. Tout ce qui existe se
> consulte : monstres, élites nommées et boss, toutes les bases (dans les 4 raretés), tous les légendaires
> nommés, les 32 aspects, compétences, lieux, PNJ. Chaque fiche d'objet, de légendaire et d'aspect dit **où
> l'obtenir et avec quelle chance** (monstres avec le % par victoire, boss, marchands et prix, vitrines, sacs
> du Colporteur, coffres, quêtes), calculé depuis les vraies tables (`Encyclopedie.cs` : `EncPerKill`,
> `EncBaseChance`, `EncAspectShare`, `EncNamedShare`, `EncStockChance`…). Restent, à titre d'information :
> « Vaincus : n » sur un monstre, « Déjà obtenu » sur un objet, « Au recueil » sur un aspect. Les §§ 3.1 à
> 3.3 ci-dessous et les champs `encAspSeen`, `encNpcs`, `encNew` du § 6 ne s'appliquent plus.

### 3.1 Ce qui fait apparaître une entrée
| Entrée | Apparaît quand… | Avant : |
|---|---|---|
| Monstre | il **engage** le groupe ou passe à moins de 6 cases du héros contrôlé | silhouette noire de son image + « ??? » ; la zone est écrite si elle a déjà été visitée |
| Objet (base ou objet fixe) | il entre une fois dans le sac, le coffre ou l'équipement (butin, achat, récompense) | silhouette + « ??? » + l'emplacement |
| Rareté d'une base | un exemplaire de cette rareté a été obtenu | pastille de couleur vide |
| Aspect | **vu** : un objet qui le porte a été obtenu ; **au recueil** : démonté chez Bram | silhouette + catégorie + classe |
| Zone | on y est entré (drapeau `vu_<carte>`, déjà dans le jeu) | « Lieu inconnu » |
| PNJ | on lui a parlé une fois (ou ouvert sa boutique) | silhouette + « ??? » + la zone |
| Compétence | **toujours visible** (les 6 classes), pour aider à composer son groupe (pilier 1) | — |

### 3.2 Fiches qui s'enrichissent
| État d'un monstre | La fiche montre |
|---|---|
| Rencontré | nom, image, rang (ordinaire, élite, boss), niveau, zones, une phrase de description, le nom de ses attaques annoncées |
| Vaincu une fois | + PV, attaque, défense, vitesse, XP, or ; tout le butin avec les chances (§ 4.1) ; la ligne « Pour toi » |
| **Étudié** : vaincu 10 fois (boss et élite nommée : 1 fois) | + « Notes de veille » : une ligne d'histoire, et pour chaque attaque annoncée comment l'éviter. Ruban doré « Étudié » sur la case |

Un objet obtenu montre tout de suite tout (chiffres, sources) : on l'a eu en main.

### 3.3 Compteurs
- Par sous-onglet : Bestiaire = vaincus / 14 (11 monstres + 3 élites nommées) ; Objets = pastilles obtenues /
  total (chaque base compte pour 4 raretés, chaque objet fixe pour 1) ; Aspects = au recueil / 32 (les « vus » en
  plus, en gris : « + 4 vus ») ; Lieux = zones / 5 et PNJ / 13 ; Compétences : pas de compteur.
- En tête : **« Ton encyclopédie : 42 % »** = moyenne des 4 compteurs.
- Pas de récompense de complétion dans cette version (idée pour plus tard : un titre, une teinte de lanterne).
- Rien ne s'affiche dans l'écran de jeu quand une entrée apparaît (règle de l'écran allégé) : seulement le point
  doré sur l'onglet, la plaque et la case. Exception déjà prévue : « Nouvel aspect au recueil » (spec des
  légendaires).

---

## 4. Les onglets

### 4.1 Bestiaire
Pastilles : **Autour de toi** (visible seulement en combat) · Lisière · Marais · Chapelle · Puits · Ordinaires ·
Élites · Boss · Pas encore vaincus. Ordre : par niveau.

Fiche d'un monstre (exemple, Loup gris vaincu) :
```
[image]  Loup gris                         Vaincus : 37
Ordinaire · niveau 2 · Lisière des Saules
« Il chasse en meute et mord quand on lui tourne le dos. »
PV 29 · Attaque 7 · Défense 2 · Vitesse rapide · XP 9 · Or 2 à 7
Attaques : Morsure (annoncée 0,3 s)
Pour toi — Maëlys, Barbare niveau 4 :
   environ 2 coups de base ; il te retire 2 PV par coup (1 %)
Butin
   Or ............................ 6 fois sur 10
   Équipement .................... 7 %
      commun 58 % · magique 32 % · rare 9 % · légendaire 1 %
      niveau d'objet 2 ; pour ton groupe : Hache, Bâton, armures de cuir… ›
   Potion de soin ................ 6 % ›
   Parchemin de portail .......... 3 % ›
   En élite : 1 équipement (un 2e à 35 %), légendaire 6 %, potion +30 %
Élites rencontrées : véloce, cuirassé ›   (le trait expliqué au toucher)
```
- **« Pour toi »** (l'équivalent des chances recalculées selon le personnage) : calculé avec le héros contrôlé,
  par la formule du jeu (`Game.Damage`, sans critique) :
  - coups pour le vaincre = PV du monstre / (attaque x puissance moyenne du combo x niveau de l'attaque de base -
    0,6 x défense du monstre), arrondi au-dessus ;
  - ce qu'il te retire = attaque du monstre - 0,6 x ta défense (au moins 1), et la part de tes PV.
  - Pour un boss : une ligne par attaque annoncée (« Piétinement : 27 PV, 15 % de tes PV ») au lieu du nombre de
    coups. Interrupteur **« Version élite »** sur un monstre ordinaire (x 3 PV, x 1,5 attaque).
  - Changer de héros avec les médaillons refait le calcul.
- **Chances de butin adaptées à ta partie** :
  - chiffres lus dans les vraies tables (`Database.Loot`, `DropItemChance`, tables de rareté) : aucune valeur
    écrite à la main ;
  - un butin de quête (chapeau du champignon, leurre du crapaud) n'apparaît que pendant la quête, avec sa chance ;
  - « Pour ton groupe » ne liste que les bases portables par le groupe (une hache ne tombe que s'il y a un
    Barbare : c'est la règle du butin) ;
  - boss : « Première victoire : un légendaire garanti » avec ✓ une fois fait ; objets propres avec leur chance
    (Grand Cerf : Amulette de brume 40 %) ;
  - la garde-chance des légendaires reste cachée (pas affichée).
- Chaque ligne de butin est un lien vers la fiche de l'objet. Sur un monstre, un bouton **« Que peut-il
  lâcher ? »** remonte d'un coup à la section Butin (la fiche est longue sur un boss).
- Élites nommées (Grand Tourbier, Ancien Lanternier, Échassier-roi) : leur propre case, liée à la fiche du monstre
  de base, avec leur trait réservé expliqué (Enraciné, Ancien, Rapide).
- Invocations sans butin (follets d'un Lanternier, noyés du Sonneur) : mentionnées dans la fiche de celui qui les
  appelle, pas de case à part.

### 4.2 Objets
Pastilles : 6 emplacements (icônes des silhouettes de la 0.8) · Consommables · Quête · 4 pastilles de rareté
(montrent les bases déjà obtenues dans cette rareté) · **Pour mon groupe** (allumée par défaut : écarte les armes
des classes absentes) · niveau d'objet **◀ 6 ▶**.

- **Le niveau d'objet se cale par défaut sur le niveau du héros contrôlé** : les chiffres de toutes les fiches
  sont recalculés à ce niveau (bonus de base +12 % par niveau, fourchettes des propriétés). Les flèches le
  changent (1 à 30).
- Une case par **base** (Hache de fer, Capuche de cuir…), une par **objet fixe** (légendaires nommés, objets
  magiques fixes, consommables, objets de quête). Les exemplaires générés ne sont pas listés un par un.

Fiche d'une base (exemple) :
```
[image]  Hache de fer                       Obtenus : ● ● ● ○
Arme · Barbare · base dès le niveau d'objet 1
Au niveau d'objet 6 :  +10 Attaque
Propriétés possibles (une seule fois chacune) :
   Attaque 4 à 8 · critique 3 à 6 % · vitesse d'attaque 4 à 8 %
   PV par coup 2 à 4 · PM par coup 1 à 2 · dégâts d'une compétence 12 à 22 %
   magique : 1 ou 2, x 1,2 · rare : 3 ou 4 · légendaire : 4, x 1,1 + un aspect
Aspects possibles sur une arme : Offensifs (10) ›
Où la trouver
   Bram, forgeron — 90 or (commune) ›
   Tout monstre de la Lisière, du Marais, de la Chapelle et du Puits (équipement 7 %) ›
   Élites et boss : magique ou mieux ›
   Sac fermé du Colporteur, emplacement Arme ›
```
- Objet fixe : ses chiffres exacts, et **où le trouver** avec la chance : « Grand Cerf blanc : 40 % »,
  « Récompense : Des hurlements à la lisière (Orso) », « Coffre du passeur, Marais des Lanternes ».
- Légendaire nommé : son aspect fixe en orange avec l'étoile, et la mention « démonté, il entre au recueil à
  qualité 100 » (50 pour l'Arme de Veilleur).
- Sources calculées au démarrage depuis les données (boutiques des PNJ, `Database.Loot`, récompenses de quêtes,
  contenu des coffres, objets clés des boss, butins de quête), jamais écrites à la main : un objet ajouté plus tard
  a ses sources tout seul.

### 4.3 Aspects (= le recueil des aspects)
Pastilles : 5 catégories (couleurs de la spec des légendaires) · 6 classes + Commun · Au recueil · Vus ·
Inconnus · **Pour ce héros** (classe du héros choisi + communs).

| État | Case | Fiche |
|---|---|---|
| Inconnu | silhouette, couleur de catégorie, icône de classe | « ??? — Mobilité · Barbare » ; emplacements permis |
| Vu | icône de catégorie, nom | texte complet avec la fourchette, « Vu sur : Hache du Vertige » ; « Démonte un objet qui le porte chez Bram pour l'ajouter au recueil » |
| Au recueil | icône pleine, liseré orange | texte, **qualité du recueil** et **valeur imprimée** (85 %) : « Recueil : 1,3 s · imprimé : 1,2 s [0,8 – 1,4] » ; compétence modifiée (lien) ; « Le bon moment » (la phrase de la spec des légendaires) ; bouton **« Imprimer »** chez Aubin, sinon « Chez Aubin, au village » (lien vers sa fiche) |

C'est la même liste que dans le service « Aspects » d'Aubin : un seul écran à apprendre.

### 4.4 Compétences
Pastilles : 6 portraits de classe (la classe du héros choisi allumée par défaut) · Attaque · Mobilité ·
Compétence · Ultime · Passif.
- Fiche : la même que celle du menu Compétences (coût, recharge, effet, paliers 5 et 10), plus :
  - pour une classe du groupe : le niveau de la compétence chez ce héros ;
  - **« Aspects qui la modifient »** : liens (ou « ??? » s'ils sont inconnus) ;
  - le niveau qui la débloque.
- Pas de découverte : tout est visible, pour choisir qui recruter et quoi viser.

### 4.5 Lieux (zones et PNJ)
Pastilles : Zones · PNJ · Marchands.
- **Fiche d'une zone visitée** : vignette de la carte peinte (`carte_<zone>.png`, réduite), niveau, monstres
  (liens), PNJ (liens), coffres ouverts 2 / 4, balises 3 / 3, sorties (vers quelle zone). Une zone pas encore
  visitée : « Lieu inconnu », avec seulement la sortie qui y mène si on la connaît.
- **Fiche d'un PNJ rencontré** : portrait (`pnj_<id>.png`, repli : disque de couleur), nom, rôle, où il se tient,
  une réplique déjà dite, ce qu'il vend (liens, prix), ses services et leurs prix (identifier, améliorer…), ses
  quêtes (à faire, en cours, rendue).
- Pas d'onglet Quêtes dans l'encyclopédie (choix tranché) : l'onglet Quêtes de la fenêtre existe déjà ; les quêtes
  apparaissent dans la fiche de leur PNJ, et l'onglet Quêtes gagne une section repliée « Terminées » (résumé,
  récompense) s'il ne l'a pas.

---

## 5. Ce qu'il faut coder

Deux nouveaux fichiers, pour ne pas gêner les fenêtres existantes :
- **`Assets/Scripts/Encyclopedie.cs`** : partie de `Database` (l'index calculé une fois au démarrage : zones de
  chaque monstre depuis `MapDef.packs` et les boss des grilles, butin de chaque monstre, sources de chaque objet,
  aspects qui touchent chaque compétence) et partie de `Game` (ce que le joueur a découvert, sauvegarde,
  conversion des anciennes parties).
- **`Assets/Scripts/HudEncyclopedie.cs`** : suite de `Hud`, la fenêtre (même cadre, mêmes plaques, même parchemin
  que la 0.12).

Points d'accroche (appels d'une ligne) :
| Où | Appel |
|---|---|
| Un monstre engage le groupe (il prend une cible) ou passe à 6 cases du héros contrôlé | `Game.EncMeet(mob.id)` |
| Mort d'un monstre (là où `kills` augmente) | `Game.EncKill(mob.id, nomD'élite)` |
| `AddItem`, équipement reçu, récompense, achat | `Game.EncItem(id)` : base (ou objet fixe) + rareté |
| Objet légendaire obtenu | `Game.EncAspectSeen(aspectId)` |
| Premier dialogue ou boutique d'un PNJ | `Game.EncNpc(npc.id)` |
| Barre de boss ou d'élite (`Hud`) | appui long 0,5 s → ouvrir la fiche du monstre |
| Bulle d'objet (`Hud`, `HudShop`) | bouton livre → ouvrir la fiche de la base |

Données à ajouter dans `Database.cs` (le `narrative-designer` écrit les textes) :
- `MonsterDef.desc` (une phrase), `lore` (une ligne d'histoire), `tips` (une phrase par attaque annoncée, même
  ordre que `skills`, plus une pour le coup de base) : 11 monstres.
- `MapDef.desc` (une phrase par zone, 5) et `NpcDef.desc` (une phrase de rôle, 13) : facultatifs, sinon la fiche
  montre la première réplique du PNJ.
- Réglages : `EncStudyKills = 10`, `EncMeetRange = 6`, `EncHistory = 10`, `EncFightRange = 8`,
  `EncLongPress = 0,5`, `EncColumns = 5` (3 en 4:3).

Temps de calcul : l'index est fait une fois au démarrage (quelques centaines d'entrées) ; la fenêtre ne refait les
textes d'une fiche qu'à son ouverture ou quand le héros comparé ou le niveau d'objet change. Images : celles qui
existent déjà (`monstre_<id>`, `pnj_<id>`, `obj_<id>`, `comp_<id>`, `carte_<zone>`), chargées à l'affichage de la
case ; silhouette = la même image teintée de noir.

---

## 6. Sauvegarde (champs en plus seulement)

| Champ de `SaveData` | Contenu | Absent d'une ancienne sauvegarde |
|---|---|---|
| `encMobIds` | monstres (et élites nommées, `id:nom`) rencontrés | liste vide |
| `encMobKills` | vaincus, même ordre (0 = rencontré seulement) | liste vide |
| `encItemIds` | bases et objets fixes obtenus | liste vide |
| `encItemMask` | raretés obtenues par base : 1 commun, 2 magique, 4 rare, 8 légendaire | liste vide |
| `encAspSeen` | aspects vus (le recueil, lui, est dans `codexIds`) | liste vide |
| `encNpcs` | PNJ rencontrés | liste vide |
| `encNew` | entrées pas encore regardées (`m:loup`, `i:hache_fer`, `a:asp_vertige`, `n:joaillier`, `z:marais`) | liste vide |

Les zones visitées sont déjà sauvegardées (drapeaux `vu_<carte>`). Le compteur total `kills` ne change pas.

Conversion d'une ancienne partie (`fileVer < 4`, même passage que pour les légendaires) : on remplit ce qu'on peut
déduire, sans points dorés (sinon 40 d'un coup) :
1. Objets du sac, du coffre et de l'équipement : obtenus, avec leur rareté.
2. Monstres des zones visitées : vaincus 1 fois (leurs chiffres sont visibles ; « Étudié » se gagne à partir de
   maintenant). Boss de la liste `bosses` : vaincus 1 fois (étudiés).
3. PNJ des zones visitées : rencontrés.
4. Aspects : ceux des légendaires possédés, vus.

---

## 7. Ressources à produire (toutes facultatives)

| Fichier | Contenu | Repli | Outil indicatif |
|---|---|---|---|
| `UI/icone_encyclopedie.png` | livre fermé avec une lanterne gravée, 256 px, rond (même style que les 4 icônes de la 0.12) | disque sombre, liseré doré, « E » | ChatGPT (compris dans l'abonnement) |
| `UI/plaque_bestiaire.png`, `plaque_objets.png`, `plaque_lieux.png` | 3 petites icônes des sous-onglets (patte, sac, carte), 128 px | le mot seul | ChatGPT |
| (aucune pour Aspects et Compétences) | Aspects reprend `UI/etoile_legendaire`, Compétences reprend `UI/icone_competences` | | |
| `Sfx/ui_page.ogg` | page qu'on tourne (ouverture d'une fiche) | `ui_onglet` | ElevenLabs, environ 2,5 crédits par essai |

Textes : environ 50 lignes à écrire par le `narrative-designer` (§ 5). Règle du projet inchangée : chiffrage de
tous les modèles et accord de Nicolas avant de générer.

---

## 8. À tester en premier (`testeur-qa`)
1. Ouvrir la fenêtre au milieu d'une meute de loups : Bestiaire « Autour de toi », fiche du loup ciblé, ligne
   « Pour toi » ; changer de héros par les médaillons : le calcul change.
2. Appui long sur la barre du Cerf : sa fiche ; un toucher bref ne met pas en pause.
3. Bulle d'un objet du Sac → « Fiche » → lien vers un monstre → « ◀ Retour » deux fois.
4. Une sauvegarde de la 0.12 : compteurs remplis, aucun point doré.
5. Onglet Objets au niveau du héros, puis ◀ ▶ : les chiffres suivent.
6. Les 5 sous-onglets en 16:9, 19,5:9 et 4:3 : rien de coupé, textes à 14 points au moins, défilement au doigt.

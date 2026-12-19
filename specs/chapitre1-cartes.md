# Chapitre 1 — les cartes de l'acte III (lot 2, level-designer)

Rédigé le 19 déc. 2026. Plan validé : `specs/chapitre1.md` § 2.1, 2.4, 2.5. Grilles dans `tools/maps.py` (VILLAGE_NUIT, GALERIE, OEIL, CRYPTE modifiée), vérifiées par le script. Images de disposition dans `specs/chapitre1/`.

**`Assets/Scripts/MapData.cs` n'a pas été réécrit** (le programmeur travaille dans `Assets/Scripts`). Le script a été lancé vers une copie :

```
python3 tools/maps.py --out /tmp/MapData.cs     # vérifie et écrit une copie
python3 tools/maps.py --check                   # vérifie seulement
python3 tools/maps.py                           # le jour du code : vérifie et réécrit Assets/Scripts/MapData.cs
```

Le vrai fichier se régénère avec la 3e commande, au moment de coder le chapitre (lot 6). Il ajoute `MapBrumevalNuit`, `MapGalerie`, `MapOeil` et change 2 lignes de `MapCrypte` (porte du sceau). Sans rien changer d'autre dans `Database.cs`, ça compile et le jeu ne change pas : la porte « 2 » du Puits n'est pas déclarée, donc la case est un sol ordinaire au ras du mur (on ne peut pas sortir de la carte).

Nouveautés du script : `--out` et `--check` ; identifiant de carte tiré du nom (`BrumevalNuit` → `brumeval_nuit`) ; table `PLANNED` (PNJ, objets, meutes, boss et sorties prévus mais pas encore dans `Database.cs`, vérifiés comme les autres, avec la liste « À reporter dans Database.cs » en fin de sortie) ; vérification que chaque sortie mène à une case d'arrivée qui existe sur la carte d'en face ; arènes libres (`ARENAS`) ; entrée obligatoire d'une salle de boss (`ENTRIES`) ; plus grand rectangle libre affiché sur les cartes à boss.

---

## 1. Brumeval de nuit (`brumeval_nuit`)

**Intention**
- Ambiance : le village où l'on se sentait à l'abri, de nuit, volets clos, lanternes mouchées une à une, lumière bleue et froide qui tombe du phare.
- Ce que le joueur apprend : l'Éteignoir (essaim rapide, nouveau monstre de l'acte III) sur un terrain qu'il connaît par cœur.
- Moment fort : quand la dernière meute tombe, l'étang bouillonne et le Passeur noyé monte sur la rive nord, debout sur sa barque.

**Grille** : fabriquée par le script à partir de `VILLAGE` (fonction `_night`), jamais recopiée : même image recadrée au pixel près, donc mêmes collisions. Les lettres de PNJ redeviennent du sol sauf Orso (`o`, 29,7) ; le Passeur `x` est en 22,10 (rive nord de l'étang, au bout du grand chemin).

**Parcours** : la nuit commence à côté d'Orso (arrivée `>` 30,8). Les meutes s'enchaînent en s'éloignant de lui, de la plus facile à la plus dure, au moins 5 cases entre deux meutes.

| # | Lieu | Meute | Cases | Distance d'Orso |
|---|---|---|---|---|
| 1 | Place du puits | 5 Éteignoirs | 21,8 · 22,8 · 22,9 · 23,9 · 23,10 | 7 |
| 2 | Devant l'auberge | 3 Éteignoirs + 2 Échassiers pâles (les noyés) | 11,5 · 12,5 · 13,6 + 14,5 · 15,6 | 15 |
| 3 | La forge | 1 Tourbier + 2 Crapauds-falots | 7,9 + 4,10 · 10,10 | 20 à 26 |
| — | Rive nord de l'étang | **Le Passeur noyé** | `x` 22,10 | 8 |

13 monstres. Jamais deux fois le même groupe d'affilée : essaim, puis essaim mêlé de noyés, puis un tank avec deux tireurs.

**Écart assumé** : l'arène du Passeur ne fait pas 8 x 6 cases d'un seul bloc (le plus grand rectangle libre du village est 9 x 4, en 10-18, 7-10). C'est la grille du village, imposée par l'image validée. Le combat se tient sur la place et le grand chemin, en croix : 72 cases libres dans un cadre de 14 x 6 (10-23, 5-10), sans recoin d'une case autour de la rive. La ruée en barque (rectangle de 8 cases) a la longueur du grand chemin (lignes 8-9, colonnes 10-22) : le combat-designer peut l'orienter de préférence est-ouest.

**Code proposé pour `BuildMaps`** (textes provisoires, le narrative-designer les remplace) :
```csharp
// --- Brumeval de nuit (acte III). Même image que le village, de nuit ; même grille (MapBrumevalNuit est fabriquée
// à partir de MapBrumeval par tools/maps.py). Choisie à la place du village tant que « La nuit bleue » est en cours.
var vn = new MapDef { id = "brumeval_nuit", name = "Brumeval", level = 10, rows = MapBrumevalNuit, music = "nuit_bleue", musicAlt = "mystere", ambience = "ambiance_nuit" };
vn.exits['1'] = new ExitDef
{
    map = "lisiere", spawn = '<', cond = "quest:q_nuit",
    lockMsg = "La brume a mangé le chemin. Pas cette nuit."
};
vn.npcs['o'] = "orso";
vn.mobs['x'] = "passeur";       // s'éveille quand les meutes de la carte sont vaincues (condition d'éveil nouvelle)
vn.packs = new[]
{
    new PackDef { mob = "eteignoir", cells = new[] { 21, 8, 22, 8, 22, 9, 23, 9, 23, 10 } },
    new PackDef { mob = "eteignoir", cells = new[] { 11, 5, 12, 5, 13, 6 } },
    new PackDef { mob = "echassier", cells = new[] { 14, 5, 15, 6 } },
    new PackDef { mob = "tourbier", cells = new[] { 7, 9 } },
    new PackDef { mob = "crapaud", cells = new[] { 4, 10, 10, 10 } }
};
Maps[vn.id] = vn;
```
Image attendue : `carte_brumeval_nuit.png` (`Art.MapBackground("carte_" + id)`, repli : l'image de jour, ou les formes du code).

---

## 2. Galerie des Veilleurs (`galerie`)

**Intention**
- Ambiance : l'ossuaire des anciens Veilleurs, statues encapuchonnées qui tendent chacune une lanterne morte, bannières déchirées, brume violette au sol. Sacré et triste.
- Ce que le joueur apprend : l'Armure en veille (frapper après le coup d'écu), l'Œil de brume (sentinelle immobile : sortir de la ligne rouge, la contourner), le Cirier (tireur qui recule) ; rallumer une lanterne soigne et fait avancer, comme les balises.
- Moment fort : la 4e lanterne, gardée par le Porte-Bannière au milieu de l'allée des bannières ; allumée, elle lève la grille de fer du fond, qu'on voyait depuis le haut de l'escalier.

**Grille** (`tools/maps.py`) :
```
     00000000001111111111222222222233
     01234567890123456789012345678901
 0   ################################
 1   ################################
 2   ##..................n........###
 3   ##..........................>2##
 4   ##g..........................2##
 5   ######...#######################
 6   ######...#######################
 7   ######.....#....y...#.....######
 8   ######....................######
 9   ######....................######
10   ######....................######
11   ######################...#######
12   #...j.################...#######
13   1.<..........................###
14   1...........................z###
15   #............q...............###
16   ################################
17   ################################
```

**Parcours** : trois lacets superposés, sans retour en arrière sur le chemin principal (environ 70 cases ; la spec disait « environ 50 » : il en faut plus pour espacer 9 groupes d'au moins 5 cases). Tous les passages font 3 cases de large, aucune case d'une seule largeur.
1. Entrée à l'ouest (sortie `1` 0,13-14, arrivée `<` 2,13), vestibule (1-5, 12-15), **1re lanterne** `j` (4,12) : on la rallume tout de suite, elle apprend la règle et devient le point de retour (voir § 6).
2. Allée basse de l'ossuaire (6-28, 13-15) vers l'est : Éteignoirs, **2e lanterne** `q` (13,15), Armures. Au pied de la montée, deux Œils de brume gardent la montée et le **coffre** `z` du bout de l'allée (28,14), visible depuis toute l'allée (détour de 4 cases).
3. Montée est (22-24, 11-12), nef des statues (6-25, 7-10) vers l'ouest : Ciriers, **3e lanterne** `y` (16,7) entre les deux piliers-statues, Éteignoirs sous la montée ouest.
4. Montée ouest (6-8, 5-6), allée haute des bannières (2-28, 2-4). Détour à gauche : la salle du lutrin, **page 4** `g` (2,4), gardée par l'Œil-Sentinelle. À droite : une Armure, puis le Porte-Bannière devant la **4e lanterne** `n` (20,2), deux Ciriers derrière lui. Au bout, la grille (sortie `2` 29,3-4) ; arrivée `>` 28,3 en revenant de la Salle de l'Œil (6 cases des derniers monstres).

| # | Meute | Cases | Rôle |
|---|---|---|---|
| 1 | 4 Éteignoirs | 9,13 · 10,14 · 9,15 · 11,13 | ouverture, 7 cases de l'arrivée |
| 2 | 2 Armures en veille | 16,13 · 17,15 | apprendre l'armure, après la 2e lanterne |
| 3 | 2 Œils de brume | 25,15 · 27,13 | sentinelles de la montée et du coffre |
| 4 | 3 Ciriers pâles | 17,8 · 16,10 · 18,10 | nef, autour de la 3e lanterne |
| 5 | 4 Éteignoirs | 8,8 · 9,9 · 7,10 · 9,10 | nef, sous la montée ouest |
| 6 | 1 Armure en veille | 13,3 | allée haute |
| 7 | **L'Œil-Sentinelle** (élite, 3 rayons en éventail) | 2,2 | détour du lutrin, garde la page |
| 8 | **Le Porte-Bannière** (élite, Enraciné) | 19,3 | garde la 4e lanterne |
| 9 | 2 Ciriers pâles | 22,2 · 22,4 | derrière le Porte-Bannière |

20 monstres. Rythme : essaim, tanks, sentinelles, tireurs, essaim, tank, puis les deux élites ; jamais trois groupes identiques d'affilée. Respiration à chaque lanterne (soin de 50 %, comme les balises).

L'Œil-Sentinelle (2,2) est à 6,4 cases de la nef : son rayon (6 cases) ne la traverse pas par le mur. Si le code des rayons ne regarde pas les murs, ne pas le rapprocher.

**Code proposé** :
```csharp
// --- Galerie des Veilleurs (acte III). Trois lacets : allée basse de l'ossuaire, nef des statues, allée des
// bannières. 4 lanternes de Veilleurs à rallumer avec la Braise de Veille ; la 4e lève la grille du fond.
var gv = new MapDef { id = "galerie", name = "Galerie des Veilleurs", level = 10, rows = MapGalerie, music = "galerie", musicAlt = "crypte", ambience = "ambiance_crypte", restFlag = "prop_lanterne_vestibule", restMap = "galerie" };
gv.exits['1'] = new ExitDef { map = "crypte", spawn = '>' };
gv.exits['2'] = new ExitDef
{
    map = "oeil", spawn = '<', cond = "flag:lanternes_galerie",     // groupe de 4 lanternes (voir chapitre1.md § 3, code 3)
    lockMsg = "Une grille de fer ferme l'arche. Les statues attendent leur lumière.",
    openMsg = "La grille se lève dans un long grincement."
};
gv.props['j'] = "lanterne_vestibule"; gv.props['q'] = "lanterne_ossuaire"; gv.props['y'] = "lanterne_nef"; gv.props['n'] = "lanterne_bannieres";
gv.props['g'] = "page_ancel_4"; gv.props['z'] = "coffre_galerie";
gv.packs = new[]
{
    new PackDef { mob = "eteignoir", cells = new[] { 9, 13, 10, 14, 9, 15, 11, 13 } },
    new PackDef { mob = "armure_veille", cells = new[] { 16, 13, 17, 15 } },
    new PackDef { mob = "oeil_brume", cells = new[] { 25, 15, 27, 13 } },
    new PackDef { mob = "cirier", cells = new[] { 17, 8, 16, 10, 18, 10 } },
    new PackDef { mob = "eteignoir", cells = new[] { 8, 8, 9, 9, 7, 10, 9, 10 } },
    new PackDef { mob = "armure_veille", cells = new[] { 13, 3 } },
    new PackDef { mob = "oeil_brume", cells = new[] { 2, 2 }, elite = true, trait = TraitElder, eliteName = "L'Œil-Sentinelle" },
    new PackDef { mob = "armure_veille", cells = new[] { 19, 3 }, elite = true, trait = TraitRooted, eliteName = "Le Porte-Bannière" },
    new PackDef { mob = "cirier", cells = new[] { 22, 2, 22, 4 } }
};
Maps[gv.id] = gv;
```
Objets (`BuildProps`) : 4 lanternes `kind = PropBeacon`, `need = "braise_veille"`, `heal = 0.5f`, `sfx = "balise_allumee"`, avec leur propre groupe (`lanternes_galerie`, 4) ; `page_ancel_4` (`PropNote`, lutrin, `item = "page_ancel_4"`) ; `coffre_galerie` (`PropChest`). Le trait de l'Œil-Sentinelle (3 rayons) est à choisir par le combat-designer (`TraitElder` donne déjà « plus de tirs » au Lanternier).

---

## 3. Salle de l'Œil (`oeil`)

**Intention**
- Ambiance : une salle ronde sous la Galerie, un œil immense gravé dans une lanterne sur le mur du fond, quatre brasiers de fer, une brume qui monte vers le nord.
- Ce que le joueur apprend : la lumière affaiblit Ancel ; on rallume les brasiers qu'il mouche, en plein combat.
- Moment fort : Ancel à genoux au centre de la salle, la brume qui le quitte, son visage.

**Grille** :
```
     00000000001111111111222222222233
     01234567890123456789012345678901
 0   ################################
 1   #####################222########
 2   ###################.......######
 3   ################a...........b###
 4   ###############...............##
 5   ###############...............##
 6   #....#..#...###...............##
 7   #...........###...............##
 8   1.<...................x.......##
 9   1.............................##
10   #..j........###...............##
11   #....#..#...###...............##
12   ###############...............##
13   ###############...............##
14   ################c...........d###
15   ###################.......######
16   ################################
17   ################################
```

- **Antichambre** (1-11, 6-11), quatre colonnes engagées dans les murs (5,6 · 8,6 · 5,11 · 8,11). **Feu de veille** `j` (3,10) : point de retour après une défaite (arrivée `<` 2,8). Une meute : 5 Éteignoirs devant la porte (9,8 · 10,9 · 9,10 · 11,8 · 11,10), à 7 cases de l'arrivée. Un essaim plutôt qu'un tank : on le bat vite, et on le refait après chaque défaite si la carte se repeuple (§ 6).
- **Porte** (12-14, 8-9) : seul accès à l'arène (vérifié par `ENTRIES`). Ancel s'éveille quand un héros passe la colonne 16 : `wakeX = 16`.
- **Arène** octogonale (15-29, 2-15) : **15 x 10 cases libres** (15-29, 4-13), plus que les 13 x 10 demandés. Ancel `x` au centre (22,8).
- **4 brasiers** dans les pans coupés : `a` 16,3 · `b` 28,3 · `c` 16,14 · `d` 28,14. Hors du rectangle libre (on ne s'y coince pas), touchables depuis l'arène, à 12 cases l'un de l'autre à l'horizontale et 11 à la verticale : rallumer un brasier oblige à quitter le centre.
- **L'œil** gravé sur le mur du fond (colonne 30, lignes 7-10) : c'est là que se pose `fx_oeil_ouvert` en phase 2.
- **Passage du nord** (sortie `2` 21-23,1), noyé de brume, fermé pendant tout le chapitre 1 (carte `nord` à venir au chapitre 2 ; aucune flèche ni nom tant qu'elle n'existe pas, `World` ne pose le repère que si la carte existe).

**Code proposé** :
```csharp
// --- Salle de l'Œil (arène finale). Antichambre et feu de veille à l'ouest, arène ronde à l'est (entrée par
// l'ouest seulement), 4 brasiers dans les pans coupés, l'œil au mur du fond, passage du nord fermé (chapitre 2).
var so = new MapDef { id = "oeil", name = "Salle de l'Œil", level = 11, rows = MapOeil, music = "galerie", musicAlt = "crypte", ambience = "ambiance_crypte", restFlag = "prop_feu_oeil", restMap = "oeil" };
so.exits['1'] = new ExitDef { map = "galerie", spawn = '>' };
so.exits['2'] = new ExitDef
{
    map = "nord", spawn = '<', cond = "flag:chapitre2",
    lockMsg = "Une brume froide monte du passage. Elle vient de très loin, au nord."
};
so.mobs['x'] = "ancel";         // MonsterDef.wakeX = 16 ; musique boss_final (repli boss)
so.props['j'] = "feu_oeil";
so.props['a'] = "brasier_no"; so.props['b'] = "brasier_ne"; so.props['c'] = "brasier_so"; so.props['d'] = "brasier_se";
so.packs = new[]
{
    new PackDef { mob = "eteignoir", cells = new[] { 9, 8, 10, 9, 9, 10, 11, 8, 11, 10 } }
};
Maps[so.id] = so;
```
Objets : `feu_oeil` (`PropFire`, `heal = 1f`, comme `feu_veille` mais son propre drapeau) ; 4 brasiers (nouvelle sorte d'objet : allumés au début du combat, éteints par le mouchage d'Ancel, rallumés en les touchant avec la Braise de Veille ; leur état ne se sauvegarde pas).

---

## 4. Puits des Lueurs : la porte du sceau

Deux lignes de la grille changent :
```
 8   1.<..................x.....>.2##      sortie 2 en 29,8 ; arrivée > en 27,8
 9   #...........................g2##      sortie 2 en 29,9 ; le sceau g reste en 28,9
```
La sortie est **sur le seuil de la porte peinte** (colonne 29), pas au fond d'un renfoncement : fermée, ses cases font mur au ras du mur peint, la brume du code les couvre. L'arène de l'Avaleuse reste libre (13 x 10) et l'on y entre toujours par la galerie à colonnes (lignes 7-10 à la colonne 14).

```csharp
k.exits['2'] = new ExitDef
{
    map = "galerie", spawn = '<', cond = "quest:q_nuit",
    lockMsg = "Le sceau tient la porte fermée. La pierre est tiède.",
    openMsg = "Le sceau s'est ouvert : la porte est entrebâillée."
};
```
Le sceau (`sceau_guetteur`, 28,9) : une fois la porte ouverte, lui donner une autre réplique (ou le cacher par une condition).

## 5. Lisière et Marais : pages et lanterne de Lison (aucune case ne change)

| Carte | Objet | Case | Pourquoi là |
|---|---|---|---|
| Lisière | `page_ancel_1` (page 1) | 14,3 | Au bout du tronc couché du nord, derrière le trio de champignons (meute 2) : un petit détour qui se paie. |
| Lisière | `lanterne_lison` (quête de Lison) | 26,13 | Au pied de la pierre levée du sud-est, dans le cercle du Cerf : visible dès qu'on entre dans l'arène. N'apparaît qu'avec la quête en cours (il faut une condition « quête en cours » : `Game.Cond` ne connaît que « rendue »). |
| Marais | `page_ancel_2` (page 2) | 15,8 | Sur l'îlot secret, sous la vieille cape posée sur la pierre (elle est peinte exactement là), à 2 cases du coffre du passeur. |

```csharp
l.PropAt(14, 3, "page_ancel_1");
l.PropAt(26, 13, "lanterne_lison");
m.PropAt(15, 8, "page_ancel_2");
```
La page de la chapelle (`page_ancel`, lettre `g`) reste la page 3 : ne pas renommer son id (sauvegardes).

---

## 6. Points à trancher dans le code (pas des cases, mais ils décident si les cartes se jouent bien)

1. **L'Avaleuse sur le chemin de la Galerie.** Avec la 0.14, la carte se repeuple boss compris : à chaque passage par le Puits pour aller à la Galerie (et à chaque retour de la Galerie, arrivée `>` 27,8, dans l'arène), l'Avaleuse est debout et s'éveille. Proposition : elle ne se relève que quand on arrive par l'escalier de la chapelle (`<`), pas par la porte du sceau ni par le portail de Sibre.
2. **Le portail de Sibre** (`chapitre1.md` § 3, code 4) mène au feu de veille du Puits (3,10), de l'autre côté de l'arène : même problème. Plus simple : le portail mène directement à l'entrée de la Galerie (`<` 2,13).
3. **Point de retour de la Galerie** : `restFlag = "prop_lanterne_vestibule"`, `restMap = "galerie"`. La 1re lanterne, juste à l'entrée, sert de feu de veille : après une défaite on revient à l'entrée de la Galerie, pas dans le Puits (qui ferait retraverser l'Avaleuse).
4. **Défaite contre Ancel** : on revient au feu de l'antichambre ; si la carte se repeuple, les 5 Éteignoirs sont à refaire à chaque essai (environ 15 s). Mieux : après une défaite, ne relever que le boss.
5. **Début de la nuit** : charger `brumeval_nuit` avec l'arrivée `>` (30,8), à côté d'Orso. `@` (16,8) tombe entre la place et l'auberge, à 4 cases de la meute 2.
6. **Les brasiers et les lanternes ne bloquent pas** (comme les balises) : le héros passe devant. Ils sont peints petits pour que ça se voie peu.

---

## 7. Prompts de peinture

Modèle validé : GPT Image 2.6, qualité haute (chiffrage et accord de Nicolas avant génération). Format des cartes : 16:9 d'un seul tenant, 2048 x 1152 (les cartes du Marais livrées sont en 3840 x 2160 : même cadrage, toutes les coordonnées x 1,875). Joindre en référence : `carte_crypte.png` et `carte_chapelle.png` (style des donjons), plus l'image de disposition de la carte. Après réception : superposer une grille 32 x 18 et recaler la collision case par case.

### 7.1 `carte_galerie.png` (disposition : `specs/chapitre1/carte_galerie_disposition.png`)

```
Top-down 3/4 view hand-painted fantasy RPG dungeon map, 16:9, 2048x1152, in exactly the same painterly style, palette and lighting mood as the attached reference dungeon maps (the round crypt and the drowned chapel): soft detailed brushwork, dark slate and violet stone, cold blue and violet light, a few small warm candle lights, mist at floor level. Subject: "the Gallery of the Watchers", an underground ossuary where an ancient order of lantern-bearing watchmen was laid to rest. No characters, no creatures, no text, no UI, no treasure chests.

LAYOUT: follow the attached color layout image exactly. It is a 32 x 18 grid of 64 px cells; cell (col, row) covers x = col*64 to col*64+64, y = row*64 to row*64+64. Layout colors: dark green = solid walls and masonry (impassable), grey-violet = walkable stone floor, bright green = exits, yellow = an unlit lantern held out over the floor (floor stays walkable), brown = a stone statue built into the wall (impassable), lilac = a lectern, white = small empty spot to keep empty. Every border between floor and wall must stay exactly where the layout puts it.

Zones, cell by cell:
1. Walls: everything dark green. Thick carved stone walls of an ossuary, lined with rows of small niches holding skulls and neatly stacked bones, carved reliefs of hooded figures holding lanterns, moss and a few roots. The walls between the three corridors are 2 cells thick and read clearly as walls.
2. Entrance on the left edge, rows 13-14 (x 0-64, y 832-960): a low stone archway opening from the left edge, broken chains and fragments of a shattered stone seal on the threshold.
3. Vestibule, cols 1-5, rows 12-15 (x 64-384, y 768-1024): a small square hall of worn flagstones. In the north wall at col 4 row 11 (x 256-320, y 704-768), a life-size statue of a hooded watchman stands in a niche and holds forward an UNLIT iron cage lantern, which hangs above the floor of col 4 row 12 (x 256-320, y 768-832). Nothing stands on that floor cell.
4. Lower ossuary walk, cols 6-28, rows 13-15 (x 384-1856, y 832-1024): a long corridor 3 cells tall running east, floor of flagstones dusted with bone powder, a shallow gutter along the south wall. Second statue in the south wall at col 13 row 16 (x 832-896, y 1024-1088), holding its UNLIT lantern above the floor of col 13 row 15 (x 832-896, y 960-1024). The east end, cols 25-28 (x 1600-1856), is a small bay with a cracked stone sarcophagus built into the east wall; keep col 28 row 14 (x 1792-1856, y 896-960) empty.
5. East stairs, cols 22-24, rows 11-12 (x 1408-1600, y 704-832): wide stone stairs, 3 cells wide, climbing north from the lower walk up into the nave.
6. Nave of statues, cols 6-25, rows 7-10 (x 384-1664, y 448-704): a wide hall, the floor engraved with a long processional line of small lantern symbols. Two massive pillar-statues of hooded watchmen are part of the north wall at col 11 row 7 (x 704-768, y 448-512) and col 20 row 7 (x 1280-1344, y 448-512). Third statue in a niche of the north wall at col 16 row 6 (x 1024-1088, y 384-448), holding its UNLIT lantern above the floor of col 16 row 7 (x 1024-1088, y 448-512). Torn banners with a lantern emblem hang flat against the north wall.
7. West stairs, cols 6-8, rows 5-6 (x 384-576, y 320-448): wide stone stairs, 3 cells wide, climbing north from the nave to the upper walk.
8. Upper walk of banners, cols 2-28, rows 2-4 (x 128-1856, y 128-320): a long gallery 3 cells tall, tattered banners hanging flat on the north wall, unlit iron candle stands set into the walls (never on the floor). The fourth statue is larger, a watchman holding a banner pole and a lantern, in the north wall at col 20 row 1 (x 1280-1344, y 64-128), its UNLIT lantern above the floor of col 20 row 2 (x 1280-1344, y 128-192).
9. Lectern room, the west end of the upper walk, cols 2-5, rows 2-4 (x 128-384, y 128-320): a small reading alcove, a wooden lectern with an open book at col 2 row 4 (x 128-192, y 256-320), a few loose pages on the floor.
10. Iron portcullis in the east wall at col 29, rows 3-4 (x 1856-1920, y 192-320): a tall black iron grille closing a dark archway, heavy chains and counterweights on both sides, a faint violet light far behind it. The floor in front of it (col 28, rows 3-4) is clear.
11. Violet mist lies thicker in the lower walk and thinner in the upper walk; it never hides the edges between floor and wall.

Lighting: dark and cold, violet and blue. The only warm lights are a few small votive candles in the wall niches near each statue. The four lanterns are identical, unlit, clearly visible iron cage lanterns: they must read as "to be lit".
```

Cases à faire coïncider : entrée 0,13-14 ; vestibule 1-5, 12-15 ; montée est 22-24, 11-12 ; montée ouest 6-8, 5-6 ; piliers-statues 11,7 et 20,7 ; statues 4,11 · 13,16 · 16,6 · 20,1 et leurs lanternes 4,12 · 13,15 · 16,7 · 20,2 ; lutrin 2,4 ; coffre 28,14 (vide) ; grille 29,3-4 ; murs de 2 cases aux lignes 5-6 et 11-12.

### 7.2 `carte_oeil.png` (disposition : `specs/chapitre1/carte_oeil_disposition.png`)

```
Top-down 3/4 view hand-painted fantasy RPG dungeon map, 16:9, 2048x1152, in exactly the same painterly style, palette and lighting mood as the attached reference dungeon maps (the round crypt and the drowned chapel), deep underground: "the Hall of the Eye", the final chamber beneath an ossuary. Black rock and dark violet stone, cold blue light, violet mist, a single cold glow from a carved eye. No characters, no creatures, no text, no UI, no treasure chests.

LAYOUT: follow the attached color layout image exactly (32 x 18 grid of 64 px cells; cell (col, row) covers x = col*64.., y = row*64..). Dark green = solid rock and masonry (impassable), grey-violet = walkable stone floor, bright green = exit, brown = square stone pillar built into the wall (impassable), orange = an unlit fire basket (floor), yellow = an unlit iron brazier (floor), red = where the boss stands (floor, keep it clear), lilac = a giant carving in the wall, pale grey-green = an opening filled with thick mist.

Zones, cell by cell:
1. Rock: everything dark green, raw black rock and massive old masonry.
2. Entrance on the left edge, rows 8-9 (x 0-64, y 512-640): a stone archway coming from the gallery.
3. Antechamber, cols 1-11, rows 6-11 (x 64-768, y 384-768): a rectangular hall of worn flagstones, four square pillars engaged in the walls at (5,6), (8,6), (5,11), (8,11), stone benches against the walls, old hooded cloaks hanging on iron hooks. A round iron fire basket, UNLIT, on a low ring of stones at col 3 row 10 (x 192-256, y 640-704), small enough to fit in that one cell.
4. Door passage, cols 12-14, rows 8-9 (x 768-960, y 512-640): a short passage 2 cells tall through a very thick wall, a huge broken door leaf leaning against the wall beside it, not on the floor.
5. Arena, cols 15-29, rows 2-15 (x 960-1920, y 128-1024): a large octagonal hall with cut corners (the corners follow the layout exactly). Perfectly clear floor of dark flagstones engraved with concentric circles, runes and a large eye-shaped rune at the very center, col 22 row 8 (x 1408-1472, y 512-576). Nothing stands on this floor.
6. Four iron braziers on short tripods, UNLIT with cold grey coals, each fitting inside one cell, in the four cut corners: col 16 row 3 (x 1024-1088, y 192-256), col 28 row 3 (x 1792-1856, y 192-256), col 16 row 14 (x 1024-1088, y 896-960), col 28 row 14 (x 1792-1856, y 896-960).
7. The Eye, on the east wall at col 30, rows 7-10 (x 1920-1984, y 448-704): an immense eye carved inside the outline of a lantern, eyelid closed, thin cracks glowing faint violet. It is carved into the wall surface and does not stick out onto the floor.
8. North passage, cols 21-23, row 1 (x 1344-1536, y 64-128): an opening in the north wall of the arena filled with thick pale blue-grey mist and a cold light, as if a long passage led very far north.

Lighting: cold and dim, the arena slightly brighter than the antechamber, a soft violet glow from the carved eye, pale light from the mist of the north passage. The four braziers and the fire basket are clearly visible and unlit.
```

Cases à faire coïncider : entrée 0,8-9 ; antichambre 1-11, 6-11 et ses colonnes 5,6 · 8,6 · 5,11 · 8,11 ; feu 3,10 ; porte 12-14, 8-9 ; pans coupés de l'arène (ligne 2 : 19-25, ligne 3 : 16-28, lignes 4-13 : 15-29, ligne 14 : 16-28, ligne 15 : 19-25) ; brasiers 16,3 · 28,3 · 16,14 · 28,14 ; centre 22,8 ; œil 30, 7-10 ; passage du nord 21-23,1.

### 7.3 Retouche de nuit de `carte_brumeval.png` → `carte_brumeval_nuit.png` (édition de l'image existante)

Joindre seulement `carte_brumeval.png` (l'image à éditer). Pas de disposition : la grille est celle du village.

```
Edit this exact image. Keep the exact same framing, pixel for pixel: every house, roof, door, window, fence, tree, bush, rock, path, paving stone, lantern post, the well, the forge, the stone portal arch and the outline of the pond stay exactly where they are, at exactly the same size. Do not add, remove or move any object. Change only the time of day, the lighting and the atmosphere.

Make it a deep blue night under a veiled moon. Low ground mist drifts over the paths and the grass, thin enough that every path edge, fence and wall stays readable. The windows of the houses still glow warm, but their shutters are closed: only thin warm slits of light. The four street lanterns of the central square (around x 880-940, y 320-420; x 1150-1210, y 360-470; x 840-900, y 540-660; x 1140-1200, y 580-700) are extinguished: dark glass, a thin wisp of smoke. The forge fire (around x 440-500, y 780-860) is out, a few red embers only. The portal arch keeps a dim violet swirl.

A cold blue light comes from beyond the top-right corner of the image, like a distant lighthouse burning blue: it rims the roofs and trees on their right side with pale blue and throws long soft blue-black shadows toward the left. The pond (x 1200-1700, y 690-950) is darker, almost black, with slow ripples; along its north bank, around x 1380-1500, y 640-720, the water bubbles faintly with a pale blue glow under the surface, as if something were about to rise.

No characters, no creatures, no text.
```

Cases à faire coïncider : **toutes** (même grille que le village). À vérifier en priorité en superposant les deux images : les bords de l'étang (19-25, 11-14), la rive nord où sort le Passeur (22,10), la place et le grand chemin (10-23, 5-10, l'arène du Passeur), la forge (4-10, 9-13), Orso et la sortie est (29-31, 7-8). Si un seul bâtiment a bougé, refaire la retouche plutôt que de recaler la grille (le village de jour et de nuit doivent garder la même).

### 7.4 Retouche de `carte_crypte.png` : la porte du sceau entrouverte (édition de l'image existante)

Joindre `carte_crypte.png` (à éditer) et `specs/chapitre1/carte_crypte_retouche_disposition.png` (vert = le seuil praticable, noir = l'ouverture sombre, lilas = le cadre de la porte et le sceau). L'image livrée fait 3840 x 2160 : les coordonnées sont données pour 3840 x 2160, puis entre parenthèses pour 2048 x 1152.

```
Edit this exact image. Keep everything identical (style, lighting, colors, the round hall, the engraved floor, the four glowing basins, the pillared gallery, the stairs, the brazier, the rock and the roots) except the huge sealed door on the right wall, around x 3360-3730, y 680-1350 (x 1790-1990, y 360-720 at 2048x1152).

The door now stands ajar. Its two tall stone leaves, still carved with the eye inside a lantern, are swung slightly inward and apart, revealing a dark passage exactly between x 3480 and 3720, y 960 and 1200 (x 1856-1984, y 512-640 at 2048x1152): deep darkness with a faint violet glow far inside and the first worn floor slabs of a corridor going east. The chains that crossed the door are broken: their ends hang from the door frame and lie in loose coils along the edges of the threshold, never in the middle of it. The floor of the hall continues into the opening at x 3480-3600, y 960-1200 (x 1856-1920, y 512-640) with no step, no rubble and no chain on it. The violet glow in the cracks of the door frame is brighter, as if the seal had just released.

Do not move anything else.
```

Cases à faire coïncider : seuil praticable 29,8-9 (sortie `2`) ; ouverture sombre 30,8-9 (mur dans la grille, juste peinte) ; cadre de la porte 29,6-7 et 29,10-11 ; sceau 28,9 (sol, devant la porte) ; tout le reste inchangé.

---

## 8. Vérification faite (`python3 tools/maps.py --out /tmp/lvl/MapData.cs`, 19 déc. 2026)

Rayon du corps 0,28 case, portée de dialogue 1,7 case. « Aucun problème » sur les 8 cartes.

| Carte | Poches fermées | Sorties et arrivées | PNJ, objets, boss | Meutes | Cases d'une seule largeur | Arène |
|---|---|---|---|---|---|---|
| Brumeval de nuit | 0 | `1` vers `<` de la Lisière ; `@` et `>` atteints | `o`, Passeur `x` atteints | 5 PackDef, 13 monstres, toutes atteintes | les mêmes que le village (grille identique) | 9 x 4 d'un bloc (écart assumé, § 1) |
| Galerie | 0 | `1` vers `>` du Puits, `2` vers `<` de l'Œil ; `<` et `>` atteints | 4 lanternes, page, coffre à portée | 9 PackDef, 20 monstres | **0** | — |
| Salle de l'Œil | 0 | `1` vers `>` de la Galerie ; `2` vers le nord (fermée) | feu, 4 brasiers à portée ; Ancel atteint | 1 PackDef, 5 monstres | **0** | **15 x 10** libre ; entrée seulement par la porte ouest (lignes 8-9) |
| Puits modifié | 0 | `2` (29,8-9) vers `<` de la Galerie ; `>` (27,8) atteint | inchangé | inchangées | 0 | 13 x 10 libre ; entrée lignes 7-10 |
| Lisière, Marais | 0 | inchangées | page 1 (14,3), lanterne de Lison (26,13), page 2 (15,8) à portée | inchangées | inchangées | — |

Allers-retours vérifiés : Puits `2` ↔ Galerie `1`, Galerie `2` ↔ Œil `1`. Aucune sortie ne mène dans un mur.

**À signaler** : le fichier `Assets/Resources/Sprites/carte_lisiere.png` du dépôt montre encore les pierres levées sur le bord droit (colonnes 29-30, lignes 9-13), là où la grille a la sortie vers le Marais (31,10-11) : ce n'est pas la version retouchée (`marais.md` § 6.4). Vérifier sur le Mac de Nicolas quelle image est la bonne avant la prochaine publication.

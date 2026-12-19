# Marais des Lanternes et Chapelle engloutie — spécification de zone

Rédigé par le level-designer le 19 déc. 2026. Objectif : la démo de 45 à 60 min (village + Lisière + Marais + donjon court). Le Marais et son donjon visent 20 à 25 min de jeu pour un groupe arrivé au niveau 6 après le Cerf, et en ressortir niveau 8 environ.

Aucune ligne de code, ni `tools/maps.py`, ni `Database.cs` n'a été modifiée. Les grilles ci-dessous sont prêtes à coller dans `tools/maps.py` ; elles ont été vérifiées par un script à part (même calcul que `tools/maps.py`, voir §8).

Images de disposition (une par carte, à joindre au prompt de peinture comme image de référence) et versions avec grille numérotée pour vérifier : `/mnt/user-data/outputs/marais/` (`carte_<id>_disposition.png`, `carte_<id>_grille.png`, 2048 x 1152, une case = 64 px).

---

## 0. L'histoire du Marais (brouillon, à reprendre par le narrative-designer)

Aucune spec du narrative-designer n'existe encore sur le Marais ; je pars de ce que disent déjà les PNJ (lanterne éteinte seule, silhouette sans visage vue par Lison « dans le marais », Veilleur descendu dans la crypte il y a vingt ans, lanterne brisée pendue aux bois du Cerf, Maëlle : « Le chemin du marais s'ouvrira bientôt »).

- **Ce qu'était le Marais** : jadis, les Veilleurs balisaient le marais de grandes lanternes de pierre (les **balises**) pour guider les passeurs jusqu'à la **Chapelle de la Veille**. Dans sa crypte brûlait la **flamme mère** : chaque hiver, les deux jeunes de la Veille y allumaient leur lanterne avant de monter au phare. Depuis la disparition du Veilleur (proposition de nom : **Ancel**), plus personne n'y va ; la chapelle s'est enfoncée dans l'eau.
- **Ce qui s'est passé** : sous la chapelle vit l'**Avaleuse de lueurs**, une créature de brume qui boit la lumière. Cette année, elle a avalé la flamme mère : voilà pourquoi la lanterne du phare s'est éteinte seule (réponse à la question du chapitre 1). Les lanterniers noyés d'autrefois sont remontés de la vase, les balises sont mortes.
- **La nouvelle question** : dans la crypte, une immense porte scellée porte le sceau du **Guetteur** (un œil dans une lanterne). Une page du journal d'Ancel dit : « Ce n'est pas la brume qui nous prend. Quelqu'un, derrière, attend qu'on éteigne tout. » Quand la flamme mère revient au phare, elle brûle… mais en bleu, et elle ne chauffe pas.
- **Fin de la démo** : Orso rallume le phare avec la flamme mère : elle est bleue. Carton « Fin de la démo — Chapitre 2 : la Crypte du Guetteur ».

## 1. Plan des zones et liaisons

```
 Brumeval ──1──> Lisière des Saules ──2 (ouvert après le Cerf)──> Marais des Lanternes ──2 (ouvert : 3 balises)──> Chapelle engloutie ──2 (ouvert : Sonneur vaincu)──> Puits des Lueurs
 (village)  <1──  (ouest → est)      <──1───────────────────────   (ouest → nord-est)    <──1──────────────────────   (nef, sud → nord)   <──1──────────────────────────  (salle du boss)
```

| Carte | id proposé | Taille | Entrée (arrivée) | Sorties |
|---|---|---|---|---|
| Lisière des Saules (modifiée) | `lisiere` | 32 x 18 | `<` (1,4) depuis le village, **`>` (28,10) depuis le Marais (nouveau)** | `1` ouest → village `>` ; **`2` est (31,10-11) → Marais `<` (nouveau)** |
| Marais des Lanternes | `marais` | 32 x 18 | `<` (2,9) depuis la Lisière ; `>` (24,5) en ressortant de la chapelle | `1` ouest (0,8-10) → Lisière `>` ; `2` porte de la chapelle (24-25,3) → Chapelle `<` |
| Chapelle engloutie (donjon, étage 1, mini-boss) | `chapelle` | 32 x 18 | `<` (15,15) ; `>` (16,3) en remontant de la crypte | `1` sud (15-16,17) → Marais `>` ; `2` escalier derrière l'autel (15-16,1) → Puits `<` |
| Puits des Lueurs (donjon, étage 2, boss) | `crypte` | 32 x 18 | `<` (2,8) | `1` escalier ouest (0,7-8) → Chapelle `>` |

**Conditions d'ouverture** (le code ne sait pas encore le faire, voir §7) :
- Lisière `2` : fermée par un mur de brume tant que « Le Cerf blanc » n'est pas rendue (les 4 cases 29-30, 10-11 se comportent comme un mur ; message au contact : « Une brume épaisse barre le passage vers l'est. »). Ainsi la sortie n'existe pas pendant le combat du Cerf et l'arène reste fermée.
- Marais `2` : la porte de la chapelle reste close tant que les 3 balises ne sont pas allumées (« La porte est prise dans une brume froide. Il faut rallumer les balises. »).
- Chapelle `2` : la cloche tombée du Sonneur couvre l'escalier tant qu'il n'est pas vaincu.
- On peut toujours revenir en arrière : toutes les sorties `1` sont ouvertes en permanence, et chaque `<` / `>` est sur une case atteinte (vérifié).

Musique : le jeu joue `Music/<id de carte>`. `marais` demande un nouveau morceau. `chapelle` et `crypte` doivent jouer `crypte.ogg` (déjà livré, jamais utilisé) : il faut une petite table de correspondance dans `Game.UpdateMusic` (`chapelle` → `crypte`). Les deux boss utilisent `boss.ogg`.

---

## 2. Lisière des Saules : ouverture vers le Marais

Seules les lignes 10 et 11 changent. Les 3 cases ouvertes (29-30, 10-11 et la sortie en 31) sont aujourd'hui une pierre levée et des sapins sur la peinture : il faut **retoucher** `carte_lisiere.png` (prompt en §3.5). Aucune nouvelle case d'une seule largeur (même liste qu'avant).

```
    "#########.##.........#...x..>..2",  # 10   (avant : "#########.##.........#...x...###")
    "######~~~~~#..##.....#.........2",  # 11   (avant : "######~~~~~#..##.....#.......###")
```

`>` (28,10) : arrivée en revenant du Marais, dans l'arène du Cerf (vaincu à ce moment-là : il ne revient pas). Les meutes de la Lisière ne bougent pas ; la plus proche de cette arrivée (loups 19-21, 9-10) est à 8 cases.

---

## 3. Marais des Lanternes (`marais`)

### 3.1 Intention
- **Ambiance** : eau noire, îlots de tourbe, vieilles passerelles de planches, brume violette au ras de l'eau ; au loin en haut à droite, une chapelle à demi engloutie et son clocher brisé.
- **Ce que le joueur apprend** : l'eau sépare mais n'arrête pas les tirs (crapauds qui crachent par-dessus les canaux), tuer d'abord l'invocateur, s'écarter des cercles rouges (follets qui explosent). Rallumer une balise = lieu sûr où souffler.
- **Moment fort** : la 3e balise allumée, toutes les lanternes du marais se rallument l'une après l'autre jusqu'à la chapelle, la brume de la porte se lève et la cloche sonne seule (alors qu'il n'y a plus de cloche dans le clocher).

### 3.2 Parcours
1. **Arrivée** par l'ouest (`<` 2,9) sur la **rive** (1-6, 6-13), grande zone sans monstre : Oriane devant sa cabane sur pilotis.
2. **Route des lanternes (sud, conseillée, éclairée)** : passerelle → **îlot sud-ouest** (échassiers, facile) → passerelle → **îlot sud** (crapauds qui tirent sur la passerelle, puis **balise 1** `y`) → passerelle → **îlot est** (rencontre d'élite : Grand Tourbier + follets, **balise 2** `q`) → chaussée → **parvis de la chapelle**.
3. **Vieille passerelle (nord, sombre, plus dure)** : depuis la rive ou depuis le parvis, passerelle sans lumière → **îlot nord** (élite Ancien Lanternier, **balise 3** `j`, coffre caché derrière lui). La zone fait une boucle : on peut finir par le nord ou par le sud.
4. **Secret** : depuis l'îlot sud-ouest, des pierres plates affleurent (11-14, 9-10) jusqu'à l'**îlot du milieu** où brille, seule, une lanterne bleue visible de partout : coffre.

### 3.3 Grille de collision (à coller dans `tools/maps.py`)
Légende de `tools/maps.py` : `#` obstacle, `~` eau, `.` sol, `1` `2` sorties, `<` `>` arrivées, lettres = PNJ et objets posés. Lettres nouvelles (toutes praticables, non bloquantes) : `n` Oriane ; `j` `q` `y` balises (objets à toucher, comme un PNJ) ; `z` coffre. Pas de boss sur cette carte : les meutes et élites sont dans `Database.cs` (`MapDef.packs`), comme à la Lisière.

```python
MARAIS = [
    "################################",  # 0
    "################################",  # 1
    "#####~~~~z.....~~~~#############",  # 2
    "#####..........~~~~#####22######",  # 3
    "#####.....j...................##",  # 4
    "#####..~~...............>.....##",  # 5
    "##..n..~~~~~~~~~~~~~~.........##",  # 6
    "#......~~~~~~~~....~~~~~~~~..###",  # 7
    "1......~~~~~~~~..z.~~~~~~......#",  # 8
    "1.<....~~~~........~~~~~~....q.#",  # 9
    "1......~~~~....~~~~~~~~~~......#",  # 10
    "#............~~~.......~~......#",  # 11
    "#....................y.........#",  # 12
    "###....~.......................#",  # 13
    "########.....~~~.......~~......#",  # 14
    "########.....~~~.......~~~~~~###",  # 15
    "########~~~~~~~~~~~~~~~~~~~~####",  # 16
    "################################",  # 17
]
```

Repères : cabane d'Oriane 1-4, 2-5 ; rive 1-6, 6-13 ; passerelle nord 5-8, 3-4 et 5-6, 5 ; îlot nord 9-14, 2-5 ; passerelle îlot nord → parvis 15-18, 4-5 ; chapelle 19-30, 0-3 (porte 24-25, 3) ; parvis 19-29, 4-5 et 21-29, 6 ; chaussée 27-28, 7 ; îlot est 25-30, 8-14 ; îlot du milieu (secret) 15-18, 7-9 ; pierres plates 11-14, 9-10 ; passerelle rive → îlot sud-ouest 7, 11-12 ; îlot sud-ouest 8-12, 11-15 ; passerelle 13-15, 12-13 ; îlot sud 16-22, 11-15 ; passerelle 23-24, 12-13.

### 3.4 Monstres, élites, secrets, PNJ

Plan annoté (lecture seulement, **ne pas coller** : `e` échassier, `k` crapaud, `f` follet, `*` élite) :
```
     00000000001111111111222222222233
     01234567890123456789012345678901
 0   ################################
 1   ################################
 2   #####~~~~z.*...~~~~#############
 3   #####..........~~~~#####22######
 4   #####.....j......ee...........##
 5   #####..~~.........e.....>.....##
 6   ##..n..~~~~~~~~~~~~~~.........##
 7   #......~~~~~~~~....~~~~~~~~..###
 8   1......~~~~~~~~..z.~~~~~~......#
 9   1.<....~~~~........~~~~~~....q.#
10   1......~~~~....~~~~~~~~~~......#
11   #............~~~.......~~...*..#
12   #........e.........k.y....f....#
13   ###....~..e................f.f.#
14   ########.e...~~~..k.k..~~......#
15   ########.....~~~.......~~~~~~###
16   ########~~~~~~~~~~~~~~~~~~~~####
17   ################################
```

| # | Meute | Cases (col, ligne) | Distance à `<` / `>` | Rôle dans le parcours |
|---|---|---|---|---|
| 1 | 3 Échassiers pâles | 9,12 · 10,13 · 9,14 | 8,4 / 16,7 | 1er combat, facile, au débouché de la passerelle |
| 2 | 3 Crapauds-falots | 19,12 · 20,14 · 18,14 | 17,5 / 9,7 | Tirent sur la passerelle 13-15 : on traverse sous le feu, puis on les rattrape |
| 3 | **Grand Tourbier (élite)** | 28,11 | 26,1 / 7,2 | Garde la balise 2 ; combat avec la meute 4 (voulu) |
| 4 | 3 Follets de tourbe | 26,12 · 27,13 · 29,13 | 25,6 / 8,4 | Escorte du Grand Tourbier : les faire exploser sur lui |
| 5 | 3 Échassiers pâles | 17,4 · 18,5 · 18,4 | 16,3 / 6,4 | Sur la passerelle nord, entre l'îlot nord et le parvis |
| 6 | **Ancien Lanternier (élite)** | 11,2 | 11,4 / 13,3 | Garde la balise 3 et le coffre ; invoque des follets |

```csharp
m.packs = new[]
{
    new PackDef { mob = "echassier",  cells = new[] { 9, 12, 10, 13, 9, 14 } },
    new PackDef { mob = "crapaud",    cells = new[] { 19, 12, 20, 14, 18, 14 } },
    new PackDef { mob = "tourbier",   cells = new[] { 28, 11 }, elite = true },
    new PackDef { mob = "follet",     cells = new[] { 26, 12, 27, 13, 29, 13 } },
    new PackDef { mob = "echassier",  cells = new[] { 17, 4, 18, 5, 18, 4 } },
    new PackDef { mob = "lanternier", cells = new[] { 11, 2 }, elite = true }
};
```
(`elite` n'existe pas encore dans `PackDef` : voir §7.)

Règles respectées (vérifiées par script) : aucune meute à moins de 7 cases de l'arrivée `<`, ni à moins de 6 de `>` ; entre deux meutes différentes, au moins 7 cases, sauf la rencontre d'élite 3 + 4, voulue (1,8 case). Ordre : échassiers → crapauds → élite + follets au sud ; élite → échassiers au nord : jamais trois fois le même monstre d'affilée. 14 monstres + 2 élites (+ follets invoqués) : moins qu'à la Lisière (23), mais chacun pèse plus lourd.

**Balises** (objets à toucher, portée de dialogue 1,7 case, toutes à portée) :
- `y` (21,12), balise 1, îlot sud, juste après les crapauds.
- `q` (29,9), balise 2, îlot est, derrière le Grand Tourbier.
- `j` (10,4), balise 3, îlot nord, à côté de l'Ancien Lanternier.
- Effet proposé : la flamme s'allume (image de flamme + halo), soigne le groupe hors combat (50 % des PV et PM, une fois par visite), et les monstres ne reviennent pas à moins de 4 cases d'une balise allumée. Lieu sûr = respiration entre deux combats.

**Coffres** (`z`, rien de peint sur la carte : le code pose l'image du coffre) :
- (9,2) îlot nord, derrière l'Ancien Lanternier : **Bottes d'échassier** (pieds, magique) + 40 or.
- (17,8) îlot du milieu (secret) : **Médaillon de passeur** (bijou, magique) + 2 Parchemins de portail. Visible de loin grâce à la lanterne bleue ; on y va par les pierres plates.

**PNJ** : `n` Oriane (4,6), au pied de l'échelle de sa cabane, à 3,6 cases de l'arrivée : on la voit en entrant. Elle donne les quêtes du Marais et vend potions et parchemins (service à l'entrée, avant le donjon).

**Lanternes peintes (non bloquantes, poteaux fins comme au village)** : allumées le long de la route du sud (portique d'entrée 1,8 ; 7,11 ; 12,11 ; 16,11 ; 24,12 ; parvis 20,4 et 28,4) ; éteintes sur la route du nord. Les trois balises sont peintes éteintes : le code ajoute la flamme.

**Option** (code, si le temps le permet) : en ouvrant le coffre secret, une silhouette sans visage apparaît 2 s sur le parvis, de l'autre côté de l'eau, puis se dissout dans la brume.

---

## 4. Chapelle engloutie (`chapelle`) — donjon, étage 1, mini-boss

### 4.1 Intention
- **Ambiance** : nef de pierre inondée, bancs renversés, la grande cloche tombée à travers le toit au milieu de la nef, rayon de lune par le trou du toit, chœur au fond.
- **Ce que le joueur apprend** : un vrai donjon (pas de retour facile, deux bas-côtés au choix), un mini-boss à attaque en anneau qu'on évite en se collant à lui.
- **Moment fort** : le Sonneur noyé, géant qui se sert d'une cloche fêlée comme d'une masse, dans le chœur.

### 4.2 Parcours
Entrée par le bas (`<` 15,15) dans le **narthex** (3-28, 13-15). La cloche tombée et les gravats (8-23, 9-12) bouchent la nef : on la contourne par le **bas-côté ouest** (crapauds) ou **est** (lanterniers). Les deux remontent au **transept** (3-28, 4-5) qui ouvre sur le **chœur-arène** (11-20, 2-8). Détours : chapelle latérale ouest (coffre, 3-6, 2-3) et ossuaire est (page du journal, 24-28, 2-3). Canaux d'eau le long des murs (colonnes 2 et 29).

### 4.3 Grille de collision
Lettres : `r` mini-boss (le Sonneur noyé, placé par la grille comme le Cerf), `z` coffre, `g` page du journal (objet à toucher).

```python
CHAPELLE = [
    "################################",  # 0
    "###############22###############",  # 1
    "###z...####..........####...g###",  # 2
    "###.....###.....>....###.....###",  # 3
    "##~..........................~##",  # 4
    "##~............r.............~##",  # 5
    "##~.....###..........###.....~##",  # 6
    "##~.....###..........###.....~##",  # 7
    "##~.....###..........###.....~##",  # 8
    "##~.....################.....~##",  # 9
    "##~.....################.....~##",  # 10
    "##~.....################.....~##",  # 11
    "##~.....################.....~##",  # 12
    "##~..........................~##",  # 13
    "##~..........................~##",  # 14
    "##~............<.............~##",  # 15
    "###############..###############",  # 16
    "###############11###############",  # 17
]
```

**Arène du Sonneur** : rectangle libre de 10 x 7 cases (11-20, 2-8), sans aucun obstacle, ouvert sur les deux côtés par le transept (lignes 4-5) : aucun recoin. L'escalier `2` (15-16, 1) est au fond, sous la cloche du Sonneur ; `>` (16,3) est l'arrivée en remontant de la crypte (le Sonneur est alors vaincu).

### 4.4 Monstres, secrets
Plan annoté (`e` échassier, `k` crapaud, `t` tourbier, `l` lanternier, `*` élite, `r` mini-boss) :
```
     00000000001111111111222222222233
     01234567890123456789012345678901
 0   ################################
 1   ###############22###############
 2   ###z...####..........####...g###
 3   ###.....###.....>....###.....###
 4   ##~..........................~##
 5   ##~............r.............~##
 6   ##~.k...###..........###.l...~##
 7   ##~...k.###..........###...l.~##
 8   ##~..k..###..........###.....~##
 9   ##~.....################.....~##
10   ##~.....################.....~##
11   ##~.....################.....~##
12   ##~.....################.....~##
13   ##~....e................t....~##
14   ##~.....*..............t.....~##
15   ##~....e.......<.............~##
16   ###############..###############
17   ###############11###############
```

| # | Meute | Cases | Distance à `<` | Note |
|---|---|---|---|---|
| 1 | **Échassier-roi (élite)** | 8,14 | 7,1 | Narthex ouest, avec la meute 2 (voulu) |
| 2 | 2 Échassiers pâles | 7,13 · 7,15 | 8,1 | Escorte de l'élite |
| 3 | 2 Tourbiers | 23,14 · 24,13 | 8,6 | Narthex est : on choisit son côté selon son groupe |
| 4 | 3 Crapauds-falots | 4,6 · 6,7 · 5,8 | 12,8 | Haut du bas-côté ouest, tirent dans l'allée |
| 5 | 2 Lanterniers noyés | 25,6 · 27,7 | 13,9 | Haut du bas-côté est, invoquent des follets |
| — | **Le Sonneur noyé** (mini-boss) | `r` 15,5 | 10,0 | Toutes les meutes sont à plus de 10 cases de lui (repérage 6) |

```csharp
c.packs = new[]
{
    new PackDef { mob = "echassier",  cells = new[] { 8, 14 }, elite = true },
    new PackDef { mob = "echassier",  cells = new[] { 7, 13, 7, 15 } },
    new PackDef { mob = "tourbier",   cells = new[] { 23, 14, 24, 13 } },
    new PackDef { mob = "crapaud",    cells = new[] { 4, 6, 6, 7, 5, 8 } },
    new PackDef { mob = "lanternier", cells = new[] { 25, 6, 27, 7 } }
};
c.mobs['r'] = "sonneur";
```

- **Coffre** (3,2), chapelle latérale ouest, derrière les crapauds : 3 Potions de soin, 1 Potion de mana, 60 or.
- **Page du journal d'Ancel** `g` (28,2), sur un lutrin de l'ossuaire est : objet clé « Page du journal d'Ancel » ; la montrer à Bram au village déclenche une réplique (il reconnaît l'écriture : la cotte d'écailles était pour Ancel).

---

## 5. Puits des Lueurs (`crypte`) — donjon, étage 2, boss

### 5.1 Intention
- **Ambiance** : salle ronde creusée sous la chapelle, sol de dalles gravées de cercles, quatre bassins d'eau qui luisent d'un bleu pâle dans les angles, une porte immense scellée dans le mur est.
- **Ce que le joueur apprend** : un boss à deux phases qui change l'espace (plongée sous le groupe, pluie de lueurs, follets à faire exploser contre lui).
- **Moment fort** : l'Avaleuse de lueurs surgit des bassins ; à sa mort, les flammes qu'elle avait bues s'échappent et remontent ; une seule, dorée, reste : la flamme mère.

### 5.2 Grille de collision
Lettres : `x` boss, `j` feu de veille (point de repos avant le boss, comme une balise), `g` sceau du Guetteur (objet à toucher : une ligne de texte), `z` coffre du boss (apparaît après sa mort).

```python
CRYPTE = [
    "################################",  # 0
    "################################",  # 1
    "#################....z....######",  # 2
    "###############~~.........~~####",  # 3
    "##############~.............~###",  # 4
    "##############...............###",  # 5
    "#.....########...............###",  # 6
    "1.......#..#.................###",  # 7
    "1.<..................x.......###",  # 8
    "#...........................g###",  # 9
    "#..j....#..#.................###",  # 10
    "#.....########...............###",  # 11
    "##############...............###",  # 12
    "##############~.............~###",  # 13
    "###############~~.........~~####",  # 14
    "#################.........######",  # 15
    "################################",  # 16
    "################################",  # 17
]
```

Repères : palier de l'escalier 1-5, 6-11 (feu de veille en 3,10) ; galerie à colonnes 6-13, 7-10 (piliers 8,7 · 11,7 · 8,10 · 11,10) ; salle ronde 14-28, 2-15 ; bassins aux 4 angles (15-16,3 · 14,4 · 26-27,3 · 28,4 et symétriques en bas) ; porte scellée dans le mur est (colonne 29, lignes 6-11), sceau touchable depuis 28,9.

**Arène** : rectangle libre de 13 x 10 cases (15-27, 4-13). Les bassins sont dans les angles de l'octogone, collés au mur : aucun recoin d'une case.

### 5.3 Monstres, secrets
Plan annoté (`t` tourbier, `l` lanternier) :
```
     00000000001111111111222222222233
     01234567890123456789012345678901
 6   #.....########...............###
 7   1.......#..#.................###
 8   1.<.........l........x.......###
 9   #.........t.................g###
10   #..j....#..#.l...............###
11   #.....########...............###
```

| # | Meute | Cases | Distance à `<` / au boss |
|---|---|---|---|
| 1 | 1 Tourbier | 10,9 | 8,1 / 11,0 |
| 2 | 2 Lanterniers noyés | 12,8 · 13,10 | 10,5 / 8,6 |
| — | **L'Avaleuse de lueurs** (boss) | `x` 21,8 | 19 du `<` |

Dernier combat avant le boss = le plus dur de la zone (tank devant, deux invocateurs derrière, dans une galerie à colonnes). Le boss ne doit s'éveiller que quand un héros entre dans la salle (colonne 14 ou plus), pas sur son seul repérage.

```csharp
k.packs = new[]
{
    new PackDef { mob = "tourbier",   cells = new[] { 10, 9 } },
    new PackDef { mob = "lanternier", cells = new[] { 12, 8, 13, 10 } }
};
k.mobs['x'] = "avaleuse";
```

- **Feu de veille** `j` (3,10) : on l'allume en le touchant ; il soigne tout le groupe (100 % PV et PM) et devient le point de retour en cas de défaite dans le donjon.
- **Coffre du boss** `z` (21,2) : apparaît à la mort de l'Avaleuse. **Croc de l'Avaleuse** (arme, unique) + 150 or.
- **Sceau du Guetteur** `g` (28,9) : « Un œil gravé dans une lanterne. La pierre est tiède… comme si quelqu'un, derrière, venait d'y poser la main. »

---

## 6. Prompts de peinture (GPT Image 2.6, haute, 2048 x 1152)

Pour chaque carte, joindre **trois images de référence** : `carte_lisiere.png` et `carte_brumeval.png` (style) et l'image de disposition `/mnt/user-data/outputs/marais/carte_<id>_disposition.png` (où va quoi). Après réception : superposer `carte_<id>_grille.png` (ou une grille 32 x 18) et recaler la collision case par case (méthode du 19 déc.).

### 6.1 `carte_marais.png`

```
Top-down 3/4 view hand-painted fantasy RPG map, 16:9, 2048x1152, in exactly the same style as the two attached reference maps (the forest edge with the stone circle, and the village): painterly, soft detailed brushwork, dark twilight palette of teal, moss green and violet, drifting purple-grey mist, warm amber lantern light, a few fireflies. Subject: "the Marsh of Lanterns", a drowned marsh of black water, peat islets and old plank boardwalks, with a half-sunken stone chapel in the top-right corner. No characters, no creatures, no text, no UI, no treasure chests.

LAYOUT: follow the attached color layout image exactly. It is a 32 x 18 grid of 64 px cells; cell (col, row) covers x = col*64 to col*64+64, y = row*64 to row*64+64. Layout colors: dark green = impassable (dense dead trees, reeds, roots, rocks), blue = open water, brown = walkable peat ground, tan = wooden boardwalk, light grey = flat stepping stones, grey-violet = stone flagstones, purple = buildings, bright green = exits, yellow = stone lantern shrines, white = small empty clearing to keep empty. Every border between ground, water and obstacles must stay exactly where the layout puts it.

Zones, cell by cell:
1. Frame: rows 0-1 across the full width, column 31, row 17, and the bottom-left block (cols 0-7, rows 14-16): dense marsh woodland of gnarled dead willows and swamp cypresses with hanging grey moss, tall reeds, dark roots, thick mist. Nothing walkable.
2. Entrance on the left edge, rows 8-10 (x 0-64, y 512-704): a muddy path enters from the left edge between two wooden posts with one lit hanging lantern, like a small gate.
3. West bank, cols 1-6, rows 6-13 (x 64-448, y 384-896): firm dark peat ground with sparse grass, coiled ropes, bundles of drying reeds, wicker baskets; a small smoking fire pit at col 1 row 6.
4. Stilt hut, cols 1-4, rows 2-5 (x 64-320, y 128-384): a small hut of planks and reed thatch on wooden stilts, one warm lit window, a ladder coming down to the bank at col 4 row 6.
5. North walkway, cols 5-8 rows 3-4 and cols 5-6 row 5: an old dark plank boardwalk, unlit, a few planks missing but continuous, 2 cells wide.
6. North islet, cols 9-14, rows 2-5 (x 576-960, y 128-384): dark unlit islet, fallen dead lantern posts in the mud; a tall stone lantern shrine, UNLIT (iron cage on a carved stone pillar, cold and dark) at col 10 row 4 (x 640-704, y 256-320).
7. Boardwalk to the chapel, cols 15-18, rows 4-5 (x 960-1216, y 256-384): planks over the water, 2 cells wide, unlit.
8. Sunken chapel, cols 19-30, rows 0-3 (x 1216-1984, y 0-256): small grey stone chapel half sunk in the marsh, mossy slate roof, broken bell tower on its right side (cols 27-30) with an EMPTY belfry, cracked stained-glass windows glowing faint cold blue. Arched double door exactly at cols 24-25, row 3 (x 1536-1664, y 192-256), closed, facing the viewer, veiled by a faint pale fog.
9. Chapel courtyard, cols 19-29 rows 4-5 and cols 21-29 row 6 (x 1216-1920, y 256-448): worn stone flagstones partly flooded with puddles, broken stone benches along the edges, two tall iron lantern posts lit warm at col 20 row 4 and col 28 row 4.
10. Causeway, cols 27-28, row 7: short stone causeway from the courtyard down to the east islet.
11. East islet, cols 25-30, rows 8-14 (x 1600-1984, y 512-960): peat ground, twisted roots at the edges, the rotting ribs of an old boat on the shore; a tall stone lantern shrine, UNLIT, at col 29 row 9 (x 1856-1920, y 576-640).
12. Central lagoon, roughly cols 7-24, rows 6-10, and all the blue channels: still black-teal water with lily pads, floating leaves, soft ripples and reflections of lanterns. Mist lies over the water but never hides the walkable ground.
13. Secret islet, cols 15-18, rows 7-9 (x 960-1216, y 448-640): a tiny islet in the middle of the lagoon with ONE lantern glowing cold pale blue on a crooked post at col 16 row 7, an old hooded cloak lying on a rock; keep col 17 row 8 empty. It must catch the eye from anywhere on the map.
14. Stepping stones, cols 11-14, rows 9-10 (x 704-960, y 576-704): flat mossy stones just above the water, set close together, forming a 2-cell-wide crossing.
15. Short plank bridge, col 7, rows 11-12 (x 448-512, y 704-832), from the bank to the south-west islet.
16. South-west islet, cols 8-12, rows 11-15 (x 512-832, y 704-1024): peat ground, a lit lantern post at col 12 row 11.
17. Boardwalk, cols 13-15, rows 12-13 (x 832-1024, y 768-896).
18. South islet, cols 16-22, rows 11-15 (x 1024-1472, y 704-1024): peat ground with reeds along the shore, a lit lantern post at col 16 row 11; a tall stone lantern shrine, UNLIT, at col 21 row 12 (x 1344-1408, y 768-832).
19. Boardwalk, cols 23-24, rows 12-13 (x 1472-1600, y 768-896), with a lit lantern at col 24 row 12.
20. Water channels between the islets: cols 13-15 rows 11 and 14-15; cols 23-24 rows 11 and 14-15; row 16 cols 8-27; col 7 row 13.

Lighting: the route from the entrance along the south (bank, south-west islet, south islet, east islet, courtyard) is lined with warm lit lanterns that lead the eye to the chapel; the north walkway and the north islet are dark and unlit. The three stone lantern shrines look identical and are all unlit.
```

### 6.2 `carte_chapelle.png`

```
Top-down 3/4 view hand-painted fantasy RPG dungeon map, 16:9, 2048x1152, in exactly the same painterly style, palette and lighting mood as the two attached reference maps, but indoors: the interior of a drowned stone chapel at night. Dark slate and violet stone, cold blue moonlight, warm candle light in a few places, mist at floor level. No characters, no creatures, no text, no UI, no treasure chests.

LAYOUT: follow the attached color layout image exactly (32 x 18 grid of 64 px cells; cell (col, row) covers x = col*64.., y = row*64..). Dark green = thick stone walls and impassable masonry, grey-violet = walkable stone floor, blue = flooded channels of dark water, dark brown = collapsed rubble (impassable), bright green = exits, white = small empty spot to keep empty, red = where the giant boss stands (floor), lilac = a lectern.

Zones, cell by cell:
1. Outer walls: everything dark green — thick mossy stone walls, broken columns embedded in them, cracked stained-glass windows high on the walls letting in cold blue light.
2. Entrance, cols 15-16, rows 16-17 (x 960-1088, y 1024-1152): a broken double door at the bottom center, opening to the marsh, water and mist seeping in.
3. Narthex, cols 3-28, rows 13-15 (x 192-1856, y 832-1024): wide stone hall, overturned pews pushed against the walls, puddles, scattered hymn books.
4. Fallen bell and rubble, cols 8-23, rows 9-12 (x 512-1536, y 576-832): the chapel's huge bronze bell has crashed through the roof into the middle of the nave, cracked, half buried in broken pews, beams and roof slates; a shaft of pale moonlight falls on it from a hole in the roof. Completely impassable, it blocks the nave.
5. West aisle, cols 3-7, rows 4-15 (x 192-512, y 256-1024): side aisle with rows of half-flooded pews along the outer wall, a few candles.
6. East aisle, cols 24-28, rows 4-15 (x 1536-1856, y 256-1024): mirror of the west aisle, with fallen statues of hooded lantern-bearers.
7. Flooded channels, col 2 and col 29, rows 4-15: narrow strips of dark water along the outer walls.
8. Transept, cols 3-28, rows 4-5 (x 192-1856, y 256-384): a wide stone crossing joining both aisles to the choir.
9. Choir and arena, cols 11-20, rows 2-8 (x 704-1344, y 128-576): a large, perfectly clear stone floor with a carved circular pattern, no furniture, no pillars inside it; thick wall pillars at cols 8-10 and 21-23, rows 6-8 frame it.
10. Altar and stairs, cols 15-16, row 1 (x 960-1088, y 64-128): a stone altar pushed aside revealing the top of a narrow stairway going down into darkness.
11. West side chapel, cols 3-7, rows 2-3 (x 192-512, y 128-256): small alcove with melted candles and a wall niche; keep col 3 row 2 empty.
12. East ossuary, cols 24-28, rows 2-3 (x 1536-1856, y 128-256): wall niches with skulls and old lanterns, a wooden lectern with an open book at col 28 row 2.
Keep every wall, rubble and water edge exactly where the layout puts it.
```

### 6.3 `carte_crypte.png`

```
Top-down 3/4 view hand-painted fantasy RPG dungeon map, 16:9, 2048x1152, in exactly the same painterly style and palette as the attached reference maps, indoors and underground: "the Well of Glimmers", a round crypt carved under a chapel. Dark stone, glowing pale-blue water, violet mist, one warm brazier. No characters, no creatures, no text, no UI, no treasure chests.

LAYOUT: follow the attached color layout image exactly (32 x 18 grid of 64 px cells; cell (col, row) covers x = col*64.., y = row*64..). Dark green = solid rock and masonry, grey-violet = walkable stone floor, blue = water basins, bright green = exit stairs, yellow = brazier, red = boss spot (floor), lilac = sealed door seal, white = empty spot.

Zones, cell by cell:
1. Rock: everything dark green, raw dark rock and old masonry with roots coming through the ceiling edges.
2. Stair landing, cols 1-5, rows 6-11 (x 64-384, y 384-768): stone stairs going up out of the left edge at rows 7-8 (x 0-64, y 448-576); an unlit iron brazier on a stone base at col 3 row 10.
3. Pillared gallery, cols 6-13, rows 7-10 (x 384-896, y 448-704): a corridor with four square stone pillars at (8,7), (11,7), (8,10), (11,10), old carved lantern reliefs on the walls.
4. Round chamber, cols 14-28, rows 2-15 (x 896-1856, y 128-1024): a large octagonal hall with a perfectly clear floor of flagstones engraved with concentric circles and runes, nothing standing on it.
5. Four water basins in the four diagonal corners of the hall (cols 15-16 row 3 and col 14 row 4; cols 26-27 row 3 and col 28 row 4; and the same at the bottom, rows 13-14): small pools of water glowing pale cold blue, light reflecting on the ceiling, filled with tiny drifting motes of light.
6. Sealed door on the right wall, column 29, rows 6-11 (x 1856-1920, y 384-768): a huge stone door, taller than everything else, carved with an eye inside a lantern, chained, with a faint violet glow in the cracks.
7. Keep col 21 row 2 empty (a chest will appear there).
Keep every wall and basin edge exactly where the layout puts it.
```

### 6.4 Retouche de `carte_lisiere.png` (édition de l'image existante, même modèle)

```
Edit this exact image. Keep everything identical (style, lighting, colors, every tree, stone, path and lantern) except one small area on the right edge: between x 1856 and 2048 and y 640 and 768, remove the standing stone (around x 1890-1940, y 660-760) and the trees, and paint a muddy trail with a few old planks leaving the stone circle toward the right edge, 128 px tall (y 640-768), disappearing into thick pale mist, with one dead unlit lantern post at its mouth. Do not move anything else.
```

---

## 7. Ce que le code devra savoir faire (pour le programmeur, pas fait ici)

1. **`tools/maps.py`** : ajouter `MARAIS`, `CHAPELLE`, `CRYPTE` et les deux lignes de la Lisière ; vérifier les meutes **carte par carte** (aujourd'hui l'expression régulière lit toutes les `PackDef` de `Database.cs` et les teste toutes sur la Lisière : avec les nouvelles meutes, le script échouera) ; tester la portée de toutes les lettres de PNJ et d'objets sur toutes les cartes (aujourd'hui seulement au village) ; accepter `r` comme boss.
2. **Sorties fermées sous condition** : `ExitDef` avec une condition (quête rendue, drapeau « 3 balises », boss vaincu) ; fermée = mur + message.
3. **Objets à toucher** (balises, feu de veille, page, sceau) : comme un PNJ (même bouton Parler, même portée), avec un état sauvegardé.
4. **Coffres** : image fermée / ouverte, contenu fixe, état sauvegardé.
5. **Élites** : `PackDef.elite` ; PV x3, attaque x1,3, nom en doré, pouvoirs du §9, butin garanti.
6. **Monstres** : tir lobé avec cercle au sol, explosion avec anneau, invocation, coup en ligne, cône, anneau à zone sûre au centre, plongée qui suit le héros puis se fige.
7. **Musique** : `chapelle` → `crypte.ogg`.

## 8. Vérification faite

Script à part (copie du calcul de `tools/maps.py`, aucun fichier du projet modifié) : rayon du corps 0,28 case, pas de 0,1 case, portée de dialogue 1,7 case.

| Carte | Poches fermées | Sorties, arrivées, coffres, boss | PNJ et objets à toucher | Cases d'une seule largeur | Arène libre |
|---|---|---|---|---|---|
| Lisière modifiée | 0 | tous atteints (dont `2` 31,10-11 et `>` 28,10) | — | 11, les mêmes qu'avant (aucune nouvelle) | inchangée |
| Marais | 0 | tous atteints | `n` `j` `q` `y` à portée | **0** | — |
| Chapelle | 0 | tous atteints | `g` à portée | **0** | 10 x 7 (11-20, 2-8) |
| Crypte | 0 | tous atteints | `j` `g` à portée | **0** | 13 x 10 (15-27, 4-13) |

Toutes les cases de meute sont praticables et atteintes. Tous les passages font au moins 2 cases.

---

## 9. Monstres

Repère : **Loup gris** (niv. 2) = 29 PV, 7,2 attaque, 2 défense, vitesse 3,0, repérage 4,5, 9 XP, 1-4 or. Le Marais vise des héros de niveau 6 à 8 : chiffres de départ, à équilibrer par le game-designer et le combat-designer.

| id | Nom | Rôle | Niv. | PV (x loup) | Attaque (x loup) | Déf. | Vitesse | Portée | Repérage | XP | Or |
|---|---|---|---|---|---|---|---|---|---|---|---|
| `echassier` | Échassier pâle | Mêlée rapide | 6 | 95 (x3,3) | 13 (x1,8) | 4 | 3,4 | 1,6 | 4,5 | 22 | 3-7 |
| `crapaud` | Crapaud-falot | Distance | 6 | 75 (x2,6) | 12 (x1,7) | 3 | 1,4 | 5,5 | 6 | 24 | 3-8 |
| `follet` | Follet de tourbe | Kamikaze | 6 | 24 (x0,8) | 30 à l'explosion (x4,2) | 0 | 3,9 | 1,2 | 5,5 | 8 | 0-2 |
| `tourbier` | Tourbier | Tank | 7 | 320 (x11) | 18 (x2,5) | 9 | 1,3 | 1,4 | 4 | 55 | 8-15 |
| `lanternier` | Lanternier noyé | Invocateur | 7 | 130 (x4,5) | 11 (x1,5) | 4 | 2,0 | 5 | 6 | 40 | 6-12 |
| `sonneur` | Le Sonneur noyé | Mini-boss | 8 | 5 200 (x180) | 22 (x3,1) | 7 | 2,3 | 1,8 | 6 | 260 | 70-100 |
| `avaleuse` | L'Avaleuse de lueurs | Boss | 9 | 11 000 (x380) | 26 (x3,6) | 8 | 2,8 | 2,0 | salle | 450 | 120-160 |

(Pour comparer : Grand Cerf blanc 8 000 PV, 20 attaque, 6 défense. Le Sonneur vise 35-45 s à trois, l'Avaleuse 70-85 s.)

Toutes les annonces suivent la même grammaire, lisible sur un écran de téléphone : **zone rouge au sol qui se remplit** pendant l'annonce, **teinte du monstre** (comme la morsure des loups), jamais plus de 2 annonces à la fois hors boss.

### 9.1 Échassier pâle — mêlée rapide
Grand oiseau d'eau squelettique, plumes grises collées par la vase. Il arrive en meute, encercle et pique.
- **Coup de bec** (attaque normale) : il replie le cou en arrière 0,45 s, une **fine ligne rouge** de 2 cases part de son bec, puis il pique en ligne. Un pas de côté suffit.
- Élite **Échassier-roi** (chapelle) : *Rapide* (+30 % de vitesse), *Double bec* (deux lignes à 20° l'une de l'autre).
- Sprite :
```
Single monster sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites (grey wolf, mushroom creature): bold dark outline, soft painterly shading, slightly cute but menacing proportions, glowing pale cyan eyes, 3/4 top-down view, body facing down-left, full body centered and filling about 75% of the square frame, soft pale rim light, transparent background, 1024x1024, no text, no ground shadow. Creature: a tall gaunt marsh heron made of pale grey feathers and visible bone, long spear-like beak, thin stilt legs caked with black mud, strands of wet reeds and duckweed hanging from its wings, faint purple corrupted veins on its neck, poised to strike.
```

### 9.2 Crapaud-falot — distance
Crapaud gros comme un chien, avec sur la tête un leurre lumineux en forme de petite lanterne : de loin on croit voir une lanterne du marais.
- **Crachat de vase** : sa gorge gonfle et son leurre vire à l'orange (0,6 s), il crache une boule de vase en cloche ; un **cercle rouge** (rayon 1,1) marque l'endroit visé et se remplit pendant 0,8 s. Touché : dégâts et ralenti 30 % pendant 2 s ; la flaque reste 3 s et ralentit.
- **Saut en arrière** : si un héros est à moins de 2 cases, il bondit de 2 cases en arrière (toutes les 5 s au plus).
- Butin : **Leurre de falot** (quête de Gaël), 60 %.
- Sprite :
```
Single monster sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites: bold dark outline, soft painterly shading, glowing eyes, 3/4 top-down view, facing down-left, full body centered, filling about 75% of the frame, soft pale rim light, transparent background, 1024x1024, no text, no ground shadow. Creature: a fat warty marsh toad the size of a dog, dark olive and violet skin, wide grumpy mouth, throat pouch slightly puffed, and on top of its head a fleshy stalk ending in a glowing lure shaped like a tiny old lantern with a warm amber light, moss and tiny lily pads on its back.
```

### 9.3 Follet de tourbe — kamikaze
Petite boule de feu froid née de la tourbe, avec deux yeux. Fonce sur le héros le plus proche et éclate.
- **Embrasement** : à 1,2 case de sa cible il s'arrête, gonfle et vire au rouge 1,0 s ; un **anneau rouge** de 1,8 case se remplit autour de lui, puis il explose (dégâts à tous les héros dans l'anneau, **et 50 % aux autres monstres**). Tué avant la fin : il s'éteint sans exploser.
- Intérêt : le faire exploser contre le Grand Tourbier ou l'Avaleuse.
- Invoqués par le Lanternier : ni XP ni or.
- Sprite :
```
Single monster sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites: bold dark outline, soft painterly shading, 3/4 top-down view, full body centered, filling about 55% of the frame, transparent background, 1024x1024, no text. Creature: a small floating will-o'-the-wisp born from peat, a round flickering flame of cold green-blue fire with a darker smoky core, two big glowing white eyes and a mischievous grin, little clumps of burning peat and ash orbiting it, wisps of smoke trailing behind.
```

### 9.4 Tourbier — tank
Tas de tourbe, de racines et de vase qui marche, avec un vieux pieu de balise planté dans le dos. Lent, très solide.
- **Poing de tourbe** (attaque normale) : annonce 0,4 s.
- **Écrasement** (toutes les 7 s) : il lève les deux bras 1,0 s, **cône rouge** de 120° sur 2,6 cases ; dégâts x1,8 et recul de 1,5 case.
- Insensible au recul du Bond.
- Élite **Grand Tourbier** (Marais) : *Enraciné* (ni recul ni étourdissement) ; *Carapace de vase* : à chaque quart de PV perdu, une croûte brune le couvre 3 s (-50 % de dégâts reçus, bien visible).
- Sprite :
```
Single monster sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites: bold dark outline, soft painterly shading, glowing pale cyan eyes, 3/4 top-down view, facing down-left, full body centered, filling about 80% of the frame, soft pale rim light, transparent background, 1024x1024, no text, no ground shadow. Creature: a hulking squat golem made of dark peat, tangled roots, dripping mud and clumps of moss, huge heavy fists, small glowing eyes deep in its head, an old broken wooden lantern post stuck in its back like a spine, small mushrooms and reeds growing on its shoulders, faint purple corrupted veins in the mud.
```

### 9.5 Lanternier noyé — invocateur
Ancien allumeur de lanternes des Veilleurs, mort noyé, qui porte toujours sa perche et une lanterne qui brûle violet. Il reste à 4 cases et appelle des follets.
- **Lueur froide** : il pointe sa perche, une petite boule lente (6 cases/s) part vers le héros : on peut l'éviter.
- **Appel des follets** (toutes les 10 s) : sa lanterne brille violet 1,2 s avec un **cercle violet** à ses pieds, puis 2 follets sortent de l'eau (3 au plus par Lanternier). **Ses follets s'éteignent quand il meurt** : c'est lui qu'il faut viser.
- Élite **Ancien Lanternier** (Marais) : 3 follets par appel ; *Lueur froide* en éventail de 3.
- Sprite :
```
Single monster sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites: bold dark outline, soft painterly shading, 3/4 top-down view, facing down-left, full body centered, filling about 75% of the frame, soft pale rim light, transparent background, 1024x1024, no text, no ground shadow. Creature: a drowned undead lamplighter, a thin hunched figure in a soaked hooded coat of an old watch order, face hidden in shadow with two small glowing violet eyes, pale bony hands, water weeds tangled around it, holding a long wooden pole with an old iron lantern hanging from it, the lantern burning with a violet flame.
```

### 9.6 Mini-boss : Le Sonneur noyé
Le géant qui sonnait la cloche de la chapelle, noyé avec elle. Il traîne une cloche de bronze fêlée au bout d'une chaîne et s'en sert comme d'une masse.

**Phase 1 (100 à 50 % des PV)**
- **Volée de cloche** : il arme la cloche 0,8 s, **cône rouge** de 140° sur 2,8 cases ; dégâts x1,6 et recul.
- **Glas** (toutes les 9 s) : il lève la cloche au-dessus de sa tête 1,2 s (la cloche s'illumine) ; au sol, un **anneau rouge** de 1,8 à 5,5 cases se remplit, et un **disque bleu** de 1,8 case reste à ses pieds. Touché : dégâts x1,4 et étourdi 1 s. Règle simple : **colle-toi à lui** (ou esquive au bon moment, ou sors de la salle par le transept).

**Phase 2 (sous 50 %)** — message « La cloche se fend ! », secousse, son de cloche brisée.
- +25 % de vitesse.
- **Double glas** : deux anneaux à la suite (1,8 à 4 cases, puis 0,8 s après de 4 à 7 cases). Le disque bleu à ses pieds reste sûr pour les deux.
- **Les noyés remontent** : à 50 % et à 25 %, 2 Échassiers pâles sortent des canaux (colonnes 2 et 29) ; l'eau bouillonne 1,5 s avant, bien visible.
- À sa mort : la cloche roule et dégage l'escalier.

Sprite :
```
Single boss sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites (especially the large white stag boss): bold dark outline, soft painterly shading, 3/4 top-down view, facing down-left, full body centered, filling about 85% of the frame, soft pale rim light, transparent background, 1024x1024, no text, no ground shadow. Creature: a huge drowned bell-ringer giant, bloated grey-blue skin, broad hunched shoulders, tattered monk-like robe dripping water, rusted chains wrapped around his arms, his face hidden under a heavy hood with two glowing pale cyan eyes, dragging behind him by a thick chain a cracked bronze church bell almost as big as himself, green verdigris on the bell, faint purple corrupted veins.
```

### 9.7 Boss : L'Avaleuse de lueurs
Immense lamproie de brume, pâle et à moitié transparente. Dans son ventre on voit flotter des dizaines de petites flammes qu'elle a bues, dont une plus grosse, dorée. Elle ondule, plonge dans le sol comme dans de l'eau et ressort ailleurs.

**Phase 1 (100 à 50 %)**
- **Morsure** (attaque normale) : annonce 0,5 s.
- **Gueule en avant** : elle se ramasse 0,9 s, **rectangle rouge** de 6 cases sur 1,2 ; elle fonce dedans, dégâts x1,6.
- **Souffle de brume** (toutes les 8 s) : **cône rouge** de 90° sur 4 cases, 1,0 s ; dégâts et ralenti 40 % pendant 3 s.
- **Plongée** (toutes les 14 s) : elle s'enfonce (intouchable 1,5 s, son ombre glisse au sol) ; un **cercle rouge bouillonnant** de 2 cases suit le héros contrôlé 0,6 s puis se fige 0,6 s ; elle jaillit : dégâts x1,8. Il suffit de bouger après que le cercle s'est figé.

**Phase 2 (sous 50 %)** — message « Elle recrache les lueurs ! », son ventre s'allume.
- **Pluie de lueurs** (toutes les 7 s) : 6 petits **cercles rouges** (rayon 1) autour des héros, 0,9 s, puis des flammes tombent dedans.
- **Lueurs perdues** : chaque bassin d'angle relâche un Follet de tourbe toutes les 12 s (4 au plus). **Un follet qui explose contre l'Avaleuse l'étourdit 2 s** (texte « Étourdie ! ») : la bonne réponse se lit toute seule.
- **Plongée** toutes les 10 s.
- Sous 20 % : **enragée** (+20 % de vitesse, lueur rouge).
- À sa mort : les flammes s'échappent vers le plafond ; une seule, dorée, tombe au sol : **Flamme mère** (objet clé). Le coffre apparaît.

Sprite :
```
Single boss sprite for a 2D top-down action RPG, hand-painted chibi fantasy style matching the attached reference sprites (especially the large white stag boss): bold dark outline, soft painterly shading, 3/4 top-down view, full body coiled in an S shape and centered, filling about 90% of the frame, soft pale rim light, transparent background, 1024x1024, no text, no ground shadow. Creature: a colossal pale lamprey-like serpent made of thick mist and translucent milky flesh, round mouth ringed with rows of small pale teeth, no eyes but a faint violet glow along its head, long trailing fins like torn veils; inside its translucent belly dozens of small stolen flames float like fireflies, one bigger golden flame in the middle; wisps of purple fog peel off its body.
```

---

## 10. Quêtes et PNJ (brouillon pour le narrative-designer)

### PNJ : Oriane, cueilleuse de joncs (`oriane`, lettre `n`, rôle boutique)
Vit seule dans sa cabane sur pilotis à l'entrée du marais. Elle compte tout (les planches, les lanternes, les jours) ; superstitieuse avec la lumière ; a connu Ancel et ne le dit pas tout de suite.
- Répliques : « Trente-deux balises, autrefois. Il en reste trois debout. Je les compte chaque soir. » / « Ne marche jamais là où la lumière ne va pas. »
- Boutique : Potion de soin, Potion de mana, Parchemin de portail (mêmes prix qu'Ysolde).
- Sprite :
```
Single NPC sprite for a 2D top-down RPG, hand-painted chibi fantasy style matching the attached reference character (the old fisherman): bold dark outline, soft painterly shading, cute big-head proportions, full body standing, front 3/4 view, centered, transparent background, 1024x1024, no text. Character: a wiry woman in her fifties who gathers reeds in the marsh, weathered tanned face, sharp grey eyes, long grey braid, oilskin hooded cape over a patched dark green dress, tall mud-stained waders, a bundle of reeds on her back, holding a small unlit lantern with a counting cord of knots hanging from it.
```

### Liaison : « Le chemin du marais » (principale, Parler)
- Donneuse : Maëlle (après « Le Cerf blanc »). Rendu : Oriane. 40 XP.
- Offre : « La brume s'est retirée de l'est de la Lisière. Elle n'a jamais fait ça. » / « Au bout du sentier, il y a le marais, et une femme qui y vit encore. Dis-lui que c'est moi qui t'envoie. »
- Rendu : « Maëlle ? Elle a mis vingt ans à envoyer quelqu'un. » / « Tu as vu les lanternes en venant ? Les mortes, je veux dire. »

### Quête 1 : « Les balises éteintes » (principale, 3 balises à allumer)
- Donneuse et rendu : Oriane. Prérequis : « Le chemin du marais ». Récompense : 180 XP, 60 or, 2 Potions de soin. Elle donne l'objet clé **Braise de Veille** au départ.
- Accroche : « Trois balises tiennent encore debout. Rallume-les avec cette braise, et la porte de la chapelle te laissera passer. »
- Complication : à la 3e balise, toutes les lanternes du marais se rallument jusqu'à la chapelle… et la cloche sonne, alors que le clocher est vide.
- Rendu : « Tu l'as entendue ? Il n'y a plus de cloche là-haut depuis vingt ans. » / « Quelque chose t'attend là-dedans, et il veut que tu le saches. »

### Quête 2 : « Ce que boit la brume » (principale, vaincre l'Avaleuse)
- Donneuse : Oriane. Rendu : **Orso**, au village (il rallume le phare). Prérequis : « Les balises éteintes ». Récompense : 400 XP, 120 or, Croc de l'Avaleuse (coffre du boss).
- Étapes affichées : « Entrer dans la chapelle », « Vaincre le Sonneur noyé », « Descendre sous la chapelle », « Rapporter la flamme à Orso ».
- Accroche : « La flamme mère brûlait sous la chapelle. Si elle est éteinte, ton phare ne se rallumera jamais. Descends. »
- Complication : la page du journal d'Ancel (ossuaire), puis le sceau du Guetteur derrière le boss.
- Rendu (Orso) : « C'est elle. Je reconnaîtrais cette flamme entre mille. » / (le phare se rallume, en bleu) « …Elle brûle. Mais elle ne chauffe pas. » → carton de fin de démo.

### Quête 3 : « Des leurres pour Gaël » (secondaire, collecte)
- Donneur et rendu : Vieux Gaël (étang du village). Prérequis : « Le chemin du marais ». Collecter 4 **Leurres de falot** (Crapauds-falots, 60 %). Récompense : 90 XP, 40 or, 3 Parchemins de portail.
- Accroche : « Les crapauds du marais pêchent avec une lanterne sur la tête. Rapporte-m'en quatre : je veux voir ce que mes poissons regardent. »
- Complication / rendu : posés sur la table, les quatre leurres se tournent tout seuls vers le nord. « …Comme mes poissons. Garde tes parchemins, petit. Moi, je ne retourne pas pêcher ce soir. »

### Petites traces dans le monde
- Bram, s'il a la Page du journal : « C'est l'écriture d'Ancel. La cotte que je t'ai donnée… c'était pour lui. »
- Lison, après « Les balises éteintes » : « Tu l'as vu, toi aussi ? Celui qui n'a pas de visage ? »

### Nouveaux objets (proposition, chiffres au game-designer)
| id | Nom | Type | Bonus proposés | Où |
|---|---|---|---|---|
| `leurre_falot` | Leurre de falot | Quête | — | Crapauds-falots |
| `braise_veille` | Braise de Veille | Clé | — | Oriane |
| `page_ancel` | Page du journal d'Ancel | Clé | — | Chapelle, ossuaire |
| `flamme_mere` | Flamme mère | Clé | — | Avaleuse |
| `bottes_echassier` | Bottes d'échassier | Pieds, magique | Déf. +4, vitesse +8 % | Coffre îlot nord |
| `medaillon_passeur` | Médaillon de passeur | Bijou, magique | PM +15, critique +3 % | Coffre secret |
| `battant_sonneur` | Battant du Sonneur | Arme, magique | Attaque +11 | Sonneur (50 %) |
| `croc_avaleuse` | Croc de l'Avaleuse | Arme, unique | Attaque +14, critique +5 % | Coffre du boss |

---

## 11. Images et sons à générer

### Images : 15
| # | Fichier | Contenu | Format |
|---|---|---|---|
| 1 | `Sprites/carte_marais.png` | Carte peinte (§6.1) | 2048 x 1152 |
| 2 | `Sprites/carte_chapelle.png` | Carte peinte (§6.2) | 2048 x 1152 |
| 3 | `Sprites/carte_crypte.png` | Carte peinte (§6.3) | 2048 x 1152 |
| 4 | `Sprites/carte_lisiere.png` | **Retouche** de la carte existante (§6.4) | 2048 x 1152 |
| 5 | `Sprites/monstre_echassier.png` | §9.1 | 1024 x 1024, fond transparent |
| 6 | `Sprites/monstre_crapaud.png` | §9.2 | idem |
| 7 | `Sprites/monstre_follet.png` | §9.3 | idem |
| 8 | `Sprites/monstre_tourbier.png` | §9.4 | idem |
| 9 | `Sprites/monstre_lanternier.png` | §9.5 | idem |
| 10 | `Sprites/monstre_sonneur.png` | §9.6 (mini-boss) | idem |
| 11 | `Sprites/monstre_avaleuse.png` | §9.7 (boss) | idem |
| 12 | `Sprites/pnj_oriane.png` | §10 | idem |
| 13 | `Sprites/flamme_balise.png` | Flamme allumée posée sur les balises et le feu de veille : « a single warm golden lantern flame with a soft round glow, hand-painted, same style, transparent background, 512x512 » | 512 x 512 |
| 14 | `UI/coffre.png` | Planche de 2 états côte à côte : coffre de bois et de fer fermé, puis ouvert avec une lueur dorée ; vue 3/4 de dessus, même style que les cartes | 2048 x 1024, fond transparent |
| 15 | `Icons/` (planche) | 8 icônes du §10 (leurre, braise, page, flamme mère, bottes, médaillon, battant, croc), même style que les icônes `obj_*`, découpées par `tools/ui_slice.py` | planche 4 x 2 |

Les élites réutilisent l'image de leur espèce (plus grands, liseré doré) : aucune image en plus.

### Sons : 20 (1 musique + 19 bruitages)
| # | Fichier | Description |
|---|---|---|
| 1 | `Music/marais.ogg` | Boucle de 2-3 min : mystère, eau, harpe et cordes graves, une cloche lointaine de temps en temps |
| 2 | `Sfx/echassier_bec.ogg` | Claquement sec de bec, léger cri d'oiseau rauque |
| 3 | `Sfx/crapaud_crachat.ogg` | Gorge qui gonfle puis crachat visqueux |
| 4 | `Sfx/crapaud_impact.ogg` | Gros « splotch » de vase qui tombe |
| 5 | `Sfx/follet_gonfle.ogg` | Sifflement de flamme qui monte (1 s) |
| 6 | `Sfx/follet_explosion.ogg` | Petite explosion de feu froid, pétillement |
| 7 | `Sfx/tourbier_ecrasement.ogg` | Choc lourd et mouillé dans la boue |
| 8 | `Sfx/lanternier_invocation.ogg` | Lanterne qui grince, souffle fantomatique, bulles |
| 9 | `Sfx/sonneur_glas.ogg` | Coup de cloche grave, fêlé, qui résonne |
| 10 | `Sfx/sonneur_volee.ogg` | Chaîne qui fouette et cloche qui frappe le sol |
| 11 | `Sfx/sonneur_cloche_brisee.ogg` | Cloche qui se fend (passage en phase 2) |
| 12 | `Sfx/avaleuse_cri.ogg` | Cri aspiré, comme une bouche qui inspire sous l'eau (apparition, phase 2) |
| 13 | `Sfx/avaleuse_plongee.ogg` | Plongée et jaillissement dans un bruit d'eau et de pierre |
| 14 | `Sfx/avaleuse_souffle.ogg` | Long souffle de brume |
| 15 | `Sfx/avaleuse_pluie.ogg` | Petites flammes qui tombent en sifflant |
| 16 | `Sfx/balise_allumee.ogg` | Flamme qui prend, petit carillon chaud |
| 17 | `Sfx/brume_levee.ogg` | Brume qui se dissipe, porte de pierre qui s'ouvre |
| 18 | `Sfx/coffre.ogg` | Coffre de bois qui s'ouvre, tintement de pièces |
| 19 | `Sfx/ambiance_marais.ogg` | Boucle 30 s : grenouilles, insectes, clapotis, vent dans les joncs |
| 20 | `Sfx/ambiance_crypte.ogg` | Boucle 30 s : gouttes, écho, souffle grave |

Musiques déjà là et réutilisées : `crypte.ogg` (chapelle et puits), `boss.ogg` (Sonneur et Avaleuse), `victoire.ogg`. En option (non compté) : une musique propre au boss final de la démo.

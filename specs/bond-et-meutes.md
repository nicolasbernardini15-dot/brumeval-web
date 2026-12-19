# Bêta 0.6 — Bond du Barbare et combats en meute (réglages chiffrés)

Demande de Nicolas (19 déc. 2026) : un combat plus dynamique, façon hack'n'slash. Le défaut à corriger : des combats toujours à 1 contre 1, un peu plats. Deux chantiers : un sort de mobilité pour le Barbare (le « Bond », dans l'esprit des sauts de barbare des hack'n'slash, avec un nom et des réglages à nous) et des combats contre des groupes.

Écrit sans compilateur : rien n'a encore été compilé ni joué. Toutes les valeurs sont des premières valeurs, à équilibrer manette en main.

## 1. Bond (Barbare)

Où : `Database.cs` (`bond`, rangé dans `ClassDef.mobility`), `Actor.Leap`, `Actor.LeapRoutine`, `Actor.LeapLand`, `Hud.DrawLeapButton`.

Le Bond n'est pas dans la liste `skills` du Barbare : il n'a ni niveau ni réglage d'IA, donc **rien ne change dans les sauvegardes**.

| Réglage | Valeur | Champ |
|---|---|---|
| Bouton | à la place d'Esquive (`rDodge`), libellé « Bond », touche Maj (ou X) | — |
| Classes | Barbare seulement ; les autres gardent l'Esquive | `ClassDef.mobility` |
| Charges | 3 | `charges` |
| Retour d'une charge | 2,5 s, une à la fois | `cooldown` |
| Coût | 0 PM | `mp` |
| Distance maximale | 3,5 cases | `range` |
| Temps en l'air | 0,3 s | `duration` |
| Visée assistée | ennemi vivant le plus proche à moins de 4 cases, dans un cône de 35° de chaque côté de la direction | `aimRange`, `aimCone` |
| Atterrissage visé | à 0,7 case de l'ennemi (collé à lui : saut sur place) | `landGap` |
| Onde de choc | rayon 1,6 case | `radius` |
| Dégâts | 0,8 × l'attaque, à tous les ennemis touchés (critique, Rage et Cri de guerre comptent) | `power` |
| Ralentissement | 50 % pendant 2 s | `slow` |
| Recul | 0,6 case, arrêté par les murs | `knockback` |
| Hauteur du saut | 1,1 case au sommet, image agrandie de 15 % | `Actor.LeapHeight`, `LeapGrow` |
| Secousse d'écran | 0,12 | `Actor.LeapLand` |

Règles :
- **Direction** : celle de la manette ou du clavier ; sans direction, droit devant. Si un ennemi est dans le cône, on vise sa position.
- **Trajet** : vérifié tous les quarts de case. Le bond **s'arrête devant un mur** (forêt, rocher, maison, bord de carte) et se pose sur le dernier point praticable. Il peut **survoler de l'eau** s'il y a du sol de l'autre côté (un coin d'étang : les étangs font 8 cases de large). Jamais dans un mur, jamais hors carte, jamais dans l'eau.
- **En l'air** : intouchable (les coups affichent « Esquive »), aucune autre action (déplacement, attaque, compétence). Les potions restent utilisables.
- **Sortie de carte** : survoler une sortie ne change pas de carte, il faut s'y poser.
- **Charges vides** : le bouton est grisé et affiche « Pas encore prêt ».
- **Boss** : le Cerf prend les dégâts de l'onde de choc mais n'est ni ralenti ni repoussé (son combat ne change pas).
- **Pendant un Tourbillon** : le Bond reste possible (toupie puis saut dans la meute suivante).
- **Compagnon Barbare** (non contrôlé) : il ne bondit pas.

Bouton : disque à la couleur de la classe, 3 pastilles dorées en bas (une par charge, celle qui revient grossit), anneau doré qui monte autour du bouton pendant le retour d'une charge.

Son : `comp_bond.ogg` joué **à l'atterrissage**. Tant que le fichier manque, c'est `coup` qui joue (une seule fois, même si plusieurs monstres sont touchés). Pas de son au décollage.

Texte (choix du héros et menu Compétences) : « Bondit au cœur de la mêlée, 3 fois d'affilée. L'atterrissage blesse et ralentit les ennemis autour. » Au choix du héros, la liste est limitée à 3 lignes : le Bond y remplace le passif « Rage » (qui existe toujours).

## 2. Tourbillon (Barbare)

Où : `Database.cs` (`tourbillon`, type `Whirl`), `Actor.WhirlRoutine`, `Actor.WhirlHit`.

| Réglage | Avant | Maintenant | Champ |
|---|---|---|---|
| Forme | un seul coup | toupie de 0,9 s | `duration` |
| Coups | 1 | 3, à 0 s, 0,3 s et 0,6 s | `hits`, `hitEvery` |
| Puissance par coup | 1,4 | 0,6 × 1,4 = 0,84 (× 1,15 par niveau au-delà du premier) | `hitMult`, `power` |
| Total si les 3 coups portent | 1,4 | 2,52 | — |
| Rayon | 1,7 case | 1,4 case | `radius` |
| Déplacement pendant la rotation | — | 80 % de la vitesse | `moveMult` |
| Coût et recharge | 8 PM, 5 s | inchangés | `mp`, `cooldown` |

Pendant la rotation : pas de coup de base ni d'autre compétence (le Bond excepté). L'image du héros passe par ses 4 directions (un tour en 0,3 s, soit un tour par coup) et une lame claire tourne autour de lui. Son `comp_tourbillon.ogg` au départ (fichier attendu, pas de repli : l'impact `coup` se joue quand un coup porte).

## 3. Meutes de la Lisière

Où : `Database.cs` (`MapDef.packs`, `BuildMaps`). `MapData.cs` n'est pas modifié : sur une carte qui a des meutes, les lettres de monstres de la grille ne servent plus qu'au boss.

Cases données en colonne, ligne (ligne 0 en haut de la grille). Toutes vérifiées praticables.

| Meute | Monstre | Nombre | Cases | Endroit |
|---|---|---|---|---|
| 1 | Loup gris | 4 | 6,2 · 7,2 · 6,3 · 7,3 | nord-ouest |
| 2 | Loup gris | 4 | 10,7 · 11,7 · 10,8 · 11,8 | centre |
| 3 | Champignon rôdeur | 4 | 3,8 · 4,8 · 3,9 · 4,9 | ouest |
| 4 | Champignon rôdeur | 3 | 3,13 · 2,14 · 4,14 | sud-ouest |
| 5 | Slime de mousse | 5 | 17,8 · 18,8 · 19,8 · 18,9 · 19,9 | centre-est |
| 6 | Slime de mousse | 4 | 20,13 · 21,13 · 20,14 · 21,14 | sud |

Distances utiles : entrée de la zone à 4,5 cases des champignons de l'ouest (repérage 3,5) et à 5,1 cases des loups du nord-ouest (repérage 4,5). Cerf à 6,1 cases de la meute 5 et à 5 cases de la meute 6 (repérage du Cerf : 6). Meutes les plus proches entre elles : 3 et 4 (4 cases), 5 et 6 (4,1 cases), 1 et 2 (5 cases).

### Monstres ordinaires

| Monstre | PV | Attaque | XP | Or | Nombre |
|---|---|---|---|---|---|
| Loup gris | 42 → 29 | 9 → 7,2 | 12 → 9 | 2-5 → 1-4 | 6 → 8 |
| Champignon rôdeur | 30 → 21 | 7 → 5,6 | 9 → 7 | 1-4 → 1-3 | 5 → 7 |
| Slime de mousse | 55 → 38 | 8 → 6,4 | 14 → 10 | 2-6 → 1-5 | 7 → 9 |

- PV -30 %, attaque -20 %. Défense, vitesse et repérage inchangés.
- XP de la zone (hors boss) : 215 avant, 211 maintenant. Or moyen : 61,5 avant, 61 maintenant.
- Quêtes inchangées : 5 loups (8 présents), 4 chapeaux de champignon (7 champignons, 65 % de chance chacun), 6 slimes (9 présents). Retour d'un monstre vaincu : 25 s, comme avant.
- Grand Cerf blanc : inchangé.

## 4. Aggro de meute et encerclement

Où : `Actor.AlertPack`, `Actor.EnemyThink`.

| Réglage | Valeur | Constante |
|---|---|---|
| Rayon d'alerte de la meute | 5 cases autour du monstre qui repère ou qui est frappé | `PackAlertRange` |
| Séparation entre monstres | en dessous de 0,6 case, ils s'écartent (poussée 0,5) | `SeparationDist`, `SeparationPush` |
| Rayon de l'anneau | 85 % de la portée du monstre (0,85 case pour une portée de 1) | `RingRadius` |
| Tolérance de placement | 0,25 case | `RingSlack` |
| Vitesse de replacement entre deux coups | 60 % | `RingShuffle` |
| Décalage d'angle entre meutes | 1,3 radian par numéro de meute | `RingPhase` |

- **Alerte** : seuls les membres de la même meute encore sans cible passent à l'attaque. Un monstre solitaire (le boss) n'alerte personne.
- **Encerclement** : dès que plusieurs monstres visent le même héros, chacun vise une place sur un anneau autour de lui, à l'angle (rang ÷ nombre) × 360°. Le rang est l'ordre des monstres dans la liste de la carte. Si la place tombe dans un mur, le monstre va droit sur la cible. Le monstre attaque dès qu'il est à portée, et rejoint sa place entre deux coups. Le boss ne suit pas cette règle.

## 5. Compagnons

Où : `Actor.FollowerThink`, `Actor.JoinLeader`.

| Réglage | Valeur | Constante |
|---|---|---|
| Début du rattrapage | plus de 6 cases du héros contrôlé | `FollowRush` |
| Vitesse de rattrapage | × 2 | `FollowRushMult` |
| Fin du rattrapage | revenu à 3 cases | `FollowRushStop` |
| Réapparition | plus de 12 cases (avant : 9), ou rattrapage qui dure plus de 2,5 s (coincé derrière un obstacle) | `FollowTeleport`, `FollowRushMax` |

Pendant le rattrapage, le compagnon lâche son combat. À la réapparition : petit anneau à la couleur de sa classe.

## À tester en premier
1. Compilation (voir les points à risque dans le compte rendu du programmeur).
2. Bond : direction à la manette, visée assistée, mur, coin d'étang, 3 bonds d'affilée puis retour des charges, bond au-dessus d'une sortie de carte.
3. Tourbillon : les 3 coups, le déplacement, l'image qui tourne.
4. Meutes : toute la meute réagit, les monstres se répartissent autour du héros, la difficulté au niveau 1 avec chaque classe.
5. Compagnons : ils suivent trois bonds d'affilée sans rester en arrière.

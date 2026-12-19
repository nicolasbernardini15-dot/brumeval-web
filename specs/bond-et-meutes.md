# Bêta 0.6 — Bond du Barbare et combats en meute (réglages chiffrés)

Demande de Nicolas (19 déc. 2026) : un combat plus dynamique, façon hack'n'slash. Le défaut à corriger : des combats toujours à 1 contre 1, un peu plats. Deux chantiers : un sort de mobilité pour le Barbare (le « Bond », dans l'esprit des sauts de barbare des hack'n'slash, avec un nom et des réglages à nous) et des combats contre des groupes.

La première version compile sur le Mac (0 erreur) et a été jouée une fois avec le Barbare. Ce document tient compte des corrections de ce premier test (visée du Bond, placement des meutes, jetons d'attaque, choix de la cible, anneau) ; ces corrections, elles, ne sont pas encore compilées ni jouées. Toutes les valeurs restent à équilibrer manette en main.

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
| Distance minimale | 2 cases, s'il y a du sol praticable | `minRange` |
| Visée assistée | ennemis entre 1,5 et 4 cases, dans un cône de 50° de chaque côté de la direction ; on choisit l'atterrissage qui touche le plus d'ennemis dans l'onde de choc (à égalité, l'ennemi le plus proche) | `aimMin`, `aimRange`, `aimCone` |
| Atterrissage visé | à 0,7 case de l'ennemi choisi, mais jamais à moins de 2 cases du départ | `landGap` |
| Onde de choc | rayon 1,6 case | `radius` |
| Dégâts | 0,8 × l'attaque, à tous les ennemis touchés (critique, Rage et Cri de guerre comptent) | `power` |
| Ralentissement | 50 % pendant 2 s | `slow` |
| Recul | 0,6 case, arrêté par les murs | `knockback` |
| Hauteur du saut | 1,1 case au sommet, image agrandie de 15 % | `Actor.LeapHeight`, `LeapGrow` |
| Secousse d'écran | 0,12 | `Actor.LeapLand` |

Règles :
- **Direction** : celle de la manette ou du clavier ; sans direction, droit devant. Les ennemis collés au héros (moins de 1,5 case) sont ignorés, pour que le Bond déplace toujours le héros. Aucun ennemi dans le cône : saut à pleine distance (3,5 cases).
- **Monstres** : ils ne bloquent jamais le trajet, le héros passe au-dessus.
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

| Meute | Monstre | Nombre | Cases | Endroit | Distance de l'arrivée |
|---|---|---|---|---|---|
| 1 | Champignon rôdeur | 3 | 8,7 · 9,7 · 9,8 | centre-ouest, première du chemin | 7,6 |
| 2 | Champignon rôdeur | 3 | 3,12 · 2,13 · 4,13 | sud-ouest | 8,2 |
| 3 | Loup gris | 4 | 13,2 · 14,2 · 13,3 · 14,3 | nord | 12 |
| 4 | Loup gris | 4 | 18,8 · 19,8 · 18,9 · 19,9 | centre-est | 17,5 |
| 5 | Slime de mousse | 5 | 13,11 · 13,12 · 14,12 · 13,13 · 14,13 | à l'est de l'étang | 13,9 |
| 6 | Slime de mousse | 4 | 19,14 · 20,14 · 21,14 · 22,14 | sud-est | 20,6 |

Règles de placement : aucune meute à moins de 7 cases de l'arrivée ; les deux meutes les plus proches sont des trios de champignons (les monstres les plus lents et les moins forts) ; les loups et la meute de 5 viennent plus loin. Cerf à 6,1 cases de la meute 4 et à 5 cases de la meute 6 (repérage du Cerf : 6). Meutes les plus proches entre elles : 4 et 5 (5 cases), 4 et 6 (5 cases), 1 et 5 (5 cases).

### Monstres ordinaires

| Monstre | PV | Attaque | XP | Or | Nombre |
|---|---|---|---|---|---|
| Loup gris | 42 → 29 | 9 → 7,2 | 12 → 9 | 2-5 → 1-4 | 6 → 8 |
| Champignon rôdeur | 30 → 21 | 7 → 5,6 | 9 (inchangé) | 1-4 → 1-3 | 5 → 6 |
| Slime de mousse | 55 → 38 | 8 → 6,4 | 14 → 10 | 2-6 → 1-5 | 7 → 9 |

- PV -30 %, attaque -20 %. Défense, vitesse et repérage inchangés.
- 18 monstres avant, 23 maintenant. XP de la zone (hors boss) : 215 avant, 216 maintenant. Or moyen : 61,5 avant, 59 maintenant.
- Quêtes inchangées : 5 loups (8 présents), 4 chapeaux de champignon (6 champignons, 65 % de chance chacun : il faut souvent attendre un retour), 6 slimes (9 présents). Retour d'un monstre vaincu : 25 s, comme avant.
- Grand Cerf blanc : inchangé.

## 4. Aggro de meute, cible, jetons d'attaque et encerclement

Où : `Actor.AlertPack`, `Actor.Preferred`, `Actor.TakeAttackToken`, `Actor.EnemyThink`, `Actor.TakeDamage`. Rien de tout cela ne concerne le boss.

| Réglage | Valeur | Constante |
|---|---|---|
| Rayon d'alerte de la meute | 5 cases autour du monstre qui repère ou qui est frappé | `PackAlertRange` |
| Jetons d'attaque par cible | 2 | `AttackTokens` |
| Durée d'un jeton | 1,5 s | `TokenTime` |
| Attrait du héros contrôlé | jusqu'à repérage du monstre + 2 cases | `LeaderPull` |
| Priorité absolue au héros contrôlé | tant qu'il est de niveau 1 à 3 | `LeaderFocusLevel` |
| Soigneur du groupe | Prêtre | `ClassDef.support` |
| Séparation entre monstres | en dessous de 0,8 case, ils s'écartent (poussée 0,5) | `SeparationDist`, `SeparationPush` |
| Rayon de l'anneau | 85 % de la portée du monstre (0,85 case pour une portée de 1) | `RingRadius` |
| Tolérance de placement | 0,15 case | `RingSlack` |
| Vitesse de replacement et d'attente | 60 % | `RingShuffle` |
| Pas de l'attente en cercle | 0,6 radian d'avance sur l'anneau | `OrbitStep` |

- **Alerte** : seuls les membres de la même meute encore sans cible passent à l'attaque.
- **Cible** : un monstre vise le héros le plus proche, sauf si le héros contrôlé est à sa portée et que (a) celui-ci est de niveau 1 à 3, ou (b) le plus proche est le soigneur : il vise alors le héros contrôlé. Frappé par le héros contrôlé, il se retourne contre lui. S'il visait le soigneur, il le lâche pour quiconque le frappe. La Provocation du Templier passe avant tout.
- **Jetons** : une cible ne reçoit pas plus de 2 attaques de monstres ordinaires par tranche de 1,5 s. Un monstre prêt à frapper prend un jeton ; le jeton redevient libre 1,5 s après avoir été pris. Sans jeton, le monstre tourne autour de la cible sur l'anneau en attendant son tour. (Rendre le jeton dès la fin du coup ne limitait rien : une morsure dure 0,4 s, quatre loups se relayaient sans attendre.) Résultat : au plus 1,3 attaque par seconde sur un héros, quel que soit le nombre de monstres.
- **Encerclement** : dès que plusieurs monstres visent le même héros, chacun vise une place sur un anneau autour de lui. L'angle de départ est la direction cible → premier monstre (il arrive donc tout droit) ; les suivants se placent tour à tour d'un côté et de l'autre, à 360° ÷ nombre les uns des autres, jusqu'à fermer l'anneau. Le rang est l'ordre des monstres dans la liste de la carte. Si la place tombe dans un mur, le monstre va droit sur la cible. Première version : angles fixes (0°, 90°…), les monstres devaient traverser le héros et finissaient en colonne.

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

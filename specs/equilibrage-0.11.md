# Équilibrage de la bêta 0.11 — boss, Marais, or et prix des marchands

Retour de Nicolas sur la 0.10 (iPhone) : « le boss est trop dur pour un début ». Ce document donne les calculs
derrière les chiffres changés dans `Database.cs` (monstres) et `Marchands.cs` (prix). Rien n'a été joué : ce
sont des valeurs calculées, à rejouer.

## 1. Comment les dégâts sont calculés dans le jeu
- Un coup = `attaque x puissance x (0,9 à 1,1) - 0,6 x défense de la cible`, au moins 1 (`Game.Damage`).
- Critique : x 1,8. Attaque d'un héros = base + gain par niveau + équipement (`Actor.Recompute`).
- Coup de base : les coups du combo de la classe (`ClassDef.combo` : préparation + récupération, puissance).
- Modèle utilisé : le héros contrôlé frappe 70 % du temps (le reste, il esquive les attaques annoncées) ; un
  compagnon vaut 80 % de ce que ferait un joueur ; compétences au niveau 1 contre le Cerf, niveau 4 (+15 %)
  au Marais ; l'ultime (niveau 5) une fois par combat ; Cri de guerre + 14 % en moyenne, Bénédiction + 9 %,
  Faiblesse exposée + 20 %.

## 2. Niveau attendu devant chaque boss
XP pour passer un niveau = `25 x niveau^1,6` : 25, 76, 145, 230, 328, 440, 562, 696 (cumul : niveau 5 à 476,
niveau 6 à 804, niveau 7 à 1 244, niveau 8 à 1 806, niveau 9 à 2 502).

| Moment | XP gagnée jusque-là | Niveau |
|---|---|---|
| Lisière, un tour et demi (23 monstres : 216 XP le tour, + élites) et les 4 quêtes d'avant le Cerf (175) | environ 550 | 5 (4 si on fonce) |
| Après le Cerf (220) et sa quête (150) | environ 920 | 6 |
| Marais nettoyé (513) + « Les balises éteintes » (180) | environ 1 650 | 7, presque 8 |
| Chapelle (372) + Sonneur (260) | environ 2 290 | 8 |
| Puits (135) + « Des leurres pour Gaël » (90) | environ 2 510 | 9 tout juste, devant l'Avaleuse |

## 3. Grand Cerf blanc
Avant : 8 000 PV, attaque 20, niveau 6 — réglé en 0.7 pour un groupe de 3 de niveau 6. Nicolas y arrive à 2,
niveaux 2 à 4.

Dégâts par seconde d'un groupe de 2 (arme de Bram, défense du Cerf 5) et durée du combat :

| Groupe | Niveau 4 | Niveau 5 | 8 000 PV | 3 200 PV |
|---|---|---|---|---|
| Barbare + Prêtre | 42 | 52 | 155 à 191 s | **62 à 77 s** |
| Chasseur + Prêtre | 42 | 51 | 157 à 192 s | **63 à 77 s** |
| Archimage + Prêtre | 34 | 43 | 187 à 238 s | **75 à 95 s** |
| Voleur + Prêtre | 56 | 69 | 116 à 143 s | 47 à 57 s |
| Templier + Prêtre | 25 | 28 | 285 à 320 s | 114 à 128 s |
| Prêtre + Templier | 24 | 27 | 293 à 329 s | 117 à 132 s |

À 8 000 PV le combat durait 2 à 5 minutes : c'est l'usure qui tuait. **3 200 PV** met les trois groupes les
plus courants entre 60 et 95 s. Le Voleur va plus vite (c'est son rôle), le duo Templier + Prêtre reste long
(deux héros qui frappent peu : c'est la classe, pas le boss ; un mercenaire à 60 or règle la question).

Ses coups, sur un héros de niveau 4 en armure et capuche de cuir :

| Héros | PV | Coup de base (avant → après) | Piétinement ou charge (avant → après) | 2e anneau |
|---|---|---|---|---|
| Barbare | 178 | 11,6 → 7,6 (4 %) | 25,6 → 26,8 (15 %) | 17,2 |
| Templier | 204 | 7,7 → 3,7 (2 %) | 21,7 → 22,9 (11 %) | 13,3 |
| Voleur | 128 | 12,6 → 8,6 (7 %) | 26,6 → 27,8 (22 %) | 18,2 |
| Prêtre | 120 | 13,3 → 9,3 (8 %) | 27,3 → 28,5 (24 %) | 18,9 |
| Archimage | 107 | 14,1 → 10,1 (9 %) | 28,1 → 29,3 (27 %) | 19,7 |

**Attaque 20 → 16, piétinement et charge x 1,7 et x 1,5 → x 2,2, second anneau x 1,2 → x 1,6, défense 6 → 5,
niveau 6 → 5.** Le coup de base, qu'on ne peut pas éviter, fait un tiers de moins ; les attaques annoncées
font autant qu'avant. Le Soin du Prêtre de niveau 4 rend environ 54 PV toutes les 5 s (11 par seconde) :
- en esquivant tout : 5 à 7 dégâts par seconde, le soin suffit ;
- en restant dans tout, phase 2 (une attaque toutes les 3,8 s) : 17 à 20 par seconde ; un Barbare tombe en
  une demi-minute, un Archimage en 12 s.

## 4. Lisière : monstres ordinaires et élites
Pas de changement. Un Barbare de niveau 1 fait environ 12 dégâts par seconde, une meute de 4 loups (116 PV)
tombe en une dizaine de secondes avec le compagnon ; un loup fait 4 dégâts par coup, deux attaques au plus
par tranche de 1,5 s (jetons). Élite : x 3 PV, x 1,5 dégâts (loup : 87 PV, 11 d'attaque), jamais au niveau 1.

## 5. Marais, Sonneur, Avaleuse
Problème trouvé en faisant le calcul : la défense retire 0,6 dégât par point. Un héros de niveau 7 équipé
(défense 20 à 24) retire 12 à 14 dégâts par coup : l'échassier (attaque 13), le crapaud (12) et le lanternier
(11) ne faisaient plus que **1 dégât**.

| Monstre | Attaque | Sur un Barbare niv 7 (246 PV) | Sur un Prêtre niv 7 (170 PV) |
|---|---|---|---|
| Échassier pâle | 13 → **22** | 1 → 7,6 (3 %) | 1 → 9,9 (6 %) |
| Crapaud-falot | 12 → **20** | 1 → 5,6 | 1 → 7,9 (5 %) |
| Follet de tourbe (explosion) | 30 → **42** | 15,6 → 27,6 (11 %) | 17,9 → 29,9 (18 %) |
| Tourbier | 18 → **28** | 3,6 → 13,6 (6 %) ; écrasement x 1,8 : 36 | 5,9 → 15,9 (9 %) |
| Lanternier noyé | 11 → **19** | 1 → 4,6 | 1 → 6,9 (4 %) |
| Sonneur, volée x 1,6 | 22 → **30** | 20,8 → 33,6 (14 %) | 23,1 → 35,9 (21 %) |
| Sonneur, glas x 1,4 | | 16,4 → 27,6 (11 %) | 18,7 → 29,9 (18 %) |
| Avaleuse, morsure | 26 → **34** | 8,6 → 16,6 (niv 9, 288 PV) | |
| Avaleuse, ruée x 1,6 / plongée x 1,8 | | 24 → 37 / 29 → 44 (15 %) | |

Durée des boss (niveau 8 puis 9, arme magique, compétences niveau 4) :

| Boss | À 2 héros | À 3 héros |
|---|---|---|
| Sonneur noyé, 5 200 PV (inchangé) | 80 dégâts/s, 65 s | 120 dégâts/s, 43 s |
| Avaleuse, 11 000 PV (avant) | 91 dégâts/s, 121 s | 137 dégâts/s, 80 s |
| Avaleuse, **8 500 PV** | 93 s | 62 s |

Les PV des monstres ordinaires du Marais ne changent pas (échassier 95 : 2 à 3 s ; tourbier 320 : 8 s).

## 6. Or gagné et prix
Or par monstre ordinaire : 6 fois sur 10, x 1,65, soit en moyenne sa valeur de base.
- Un tour de Lisière : 8 loups (2,5), 6 champignons (2), 9 slimes (3) = **environ 60 or**, + 10 avec les élites.
- Équipement d'un tour : 1,6 objet sur les monstres ordinaires (7 %), 2 à 3 sur les deux élites :
  **environ 180 or à la revente** (un objet se revend la moitié de sa valeur).
- Quêtes d'avant le Cerf : 75 or. Départ : 30 or.
- Devant le Cerf (un tour et demi) : **environ 200 or en poche, 450 à 470 en vendant tout.**
- Le Cerf : 60 à 90 or, 3 objets (magiques ou mieux), + 60 or de quête.
- Marais : 3 à 15 or par monstre, coffres 40 + 60 + 150.

| Chose | Prix | Pourquoi |
|---|---|---|
| Arme de classe (Bram), pièces de cuir et de fer (Solenn) | 35 à 110 | inchangé : arme + armure pour deux héros = 320 or, à portée avant le Cerf |
| Anneau de cuivre, Amulette de verre (Aubin) | 60 | |
| Objet magique en vitrine | 2 x sa valeur, soit 130 à 320 or au niveau 5 | un par passage en ville, pas plus |
| Revente | valeur / 2 (non identifié : 35 % de ça) | acheter puis revendre perd toujours la moitié |
| Potion de soin 60 PV / grande 150 PV | 15 / 40 | |
| Potion de mana 40 PM / grande 100 PM | 20 / 45 | |
| Parchemin de portail, d'identification | 25 | |
| Identification chez Aubin | 15 + 3 x niveau d'objet (30 or au niveau 5) | |
| Ré-enchantement | 50 + 15 x niveau d'objet (125 au niveau 5), + 40 % à chaque fois, au plus x 4 | gouffre à or voulu |
| Sac fermé du Colporteur | (120 + 12 x niveau du héros) x 1 à 1,3 selon l'emplacement (180 à 234 au niveau 5) | 62 % magique, 33 % rare, 5 % unique ; le butin ordinaire : 32 %, 7,5 %, 0,5 % |
| Amélioration +1 à +5 | 40, 80, 140, 220, 320 or (+ 8 % par niveau d'objet) | 800 or pour +5 : objectif de fin de démo |
| Risque d'échec | 0, 0, 15, 25, 35 % | l'or est perdu ; l'objet et les fragments sont gardés |
| Effet d'un cran | + 12 % sur les bonus de base, au moins + 1 par cran sur le premier | arme de 5 d'attaque : 10 à +5 |
| Fragments d'un objet démonté | 2 commun, 5 magique, 12 rare, 25 unique (+ 2 par cran) | |
| Valeur d'un fragment | 10 or de remise, jusqu'à la moitié du prix | démonter rapporte à peu près autant que vendre |

## 7. À rejouer en premier
1. Le Cerf à 2 héros de niveau 4, sans rien acheter, puis avec arme et armure : durée, nombre de potions.
2. Un échassier et un tourbier contre un héros équipé : les coups doivent se sentir sans faire peur.
3. L'or en poche en sortant de la Lisière, et ce qu'on peut s'offrir chez les marchands.

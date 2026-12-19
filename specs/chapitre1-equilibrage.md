# Chapitre 1 complet — équilibrage (lot 3 : game-designer + combat-designer)

Rédigé le 19 déc. 2026, d'après `specs/chapitre1.md` (plan validé par Nicolas : fin avec Ancel, 3 cartes nouvelles, 2 pouvoirs légendaires inédits). Aucune ligne de code touchée.

- Calculs : `tools/sim_chapitre1.py` (lancer `python3 tools/sim_chapitre1.py`). Tous les tableaux ci-dessous en sortent.
- Méthode : celle de `specs/equilibrage-0.11.md` (formule de `Game.Damage`, héros contrôlé qui frappe 70 % du temps, compagnon plus faible qu'un joueur). Le modèle est d'abord **recalé sur les durées publiées en 0.11** (Sonneur et Avaleuse, à 2 et 3 héros : écart de 1 à 7 %), puis appliqué aux nouveaux monstres. Incertitude donnée : ± 15 %.
- Rien n'a été joué : ce sont des valeurs calculées, à rejouer (§ 16).

---

## 0. Ce que le joueur doit ressentir

| Moment | Ressenti voulu | Ce qui le produit |
|---|---|---|
| Nuit bleue, sur la place | « Mon village n'est plus sûr. » | Essaims d'Éteignoirs rapides qui arrivent à 5 ; les monstres du Marais auraient fait 1 à 4 dégâts au niveau 10 (§ 2.3), d'où des monstres nouveaux |
| Le Passeur sort de l'étang | « Un vrai combat, chez moi. » | Mini-boss de 50 à 100 s à 2 héros, barque qui traverse la place, vagues d'Éteignoirs |
| Galerie | « Les anciens Veilleurs sont devenus des gardiens. » | Armures qui encaissent (chiffres de dégâts plus petits : défense 14), Œils qui tiennent les passages, Ciriers qui ralentissent |
| Ancel | « La lumière est mon arme. » | Une règle en une phrase : chaque brasier allumé l'affaiblit (+15 %) ; dans le noir complet, il s'emballe |
| Sous 25 % | « Il se bat avec moi. » | « Ancel résiste ! » : les 4 brasiers se rallument seuls, il hésite une attaque sur trois |
| Après la fin | « Je reviens pour son fléau. » | Légendaire propre à chaque boss, avec une garde (jamais plus de 8 victoires) |

---

## 1. Repères

### 1.1 Héros de référence (équipement supposé)
Arme rare au niveau du héros - 1, armure un cran en retard (le butin a toujours un temps de retard), un peu de PV sur les bijoux.

| Niveau | Barbare | Templier | Voleur | Chasseur | Prêtre | Archimage |
|---|---|---|---|---|---|---|
| 10 | 299 PV, att 57, déf 33 | 337, 44, 41 | 219, 57, 31 | 233, 54, 31 | 205, 39, 29 | 186, 56, 27 |
| 11 | 316, 61, 36 | 356, 48, 44 | 231, 62, 33 | 246, 58, 33 | 216, 42, 31 | 196, 61, 29 |
| 12 | 334, 65, 38 | 376, 51, 46 | 244, 66, 34 | 260, 62, 34 | 228, 45, 32 | 207, 65, 30 |

La défense retire 0,6 dégât par point : de 16 (Archimage niveau 10) à 27 (Templier niveau 12) par coup.

### 1.2 Cibles
- Monstre ordinaire : 3 à 5 coups de base (essaim : 2 à 3, tank : 10 à 15).
- Coup ordinaire d'un monstre : 5 à 12 % des PV d'un héros fragile, soit 8 à 12 coups pour le tuer ; attaque annoncée : 15 à 30 %.
- Mini-boss : 45 à 100 s à 2 héros ; boss final : 70 à 160 s à 2 héros ; **aucun boss sous 40 s ni au-dessus de 3 min à 2 héros** (sauf le duo Templier + Prêtre, § 6.6).

---

## 2. Les 4 monstres nouveaux

### 2.1 Fiches (valeurs définitives, à poser dans `BuildMonsters`)

| id | Nom | Niv. | PV | Att. | Déf. | Vit. | Portée | Rythme (`interval`) | Repère (`aggro`) | XP | Or | Poids |
|---|---|---|---|---|---|---|---|---|---|---|---|---|
| `eteignoir` | Éteignoir | 10 | 120 | 34 | 2 | 3,8 | 1,0 | 1,0 s | 5 | 16 | 2-5 | 0,5 |
| `armure_veille` | Armure en veille | 10 | 520 | 40 | 14 | 1,5 | 1,5 | 1,6 s | 4 | 70 | 10-18 | 3 |
| `cirier` | Cirier pâle | 11 | 200 | 38 | 4 | 1,6 | 5,5 | 2,2 s | 6 | 40 | 5-11 | 1 |
| `oeil_brume` | Œil de brume | 11 | 260 | 46 | 6 | 0 | 6 | 2,6 s | 6 | 45 | 6-12 | 0 |

Façon de se battre (formes déjà codées au Marais) :

| id | IA, coup de base | Annonce | Attaque spéciale | Réglages | Matière, mort, taille |
|---|---|---|---|---|---|
| `eteignoir` | `AiMelee`, `BasicBite` (morsure) | 0,25 s (`windBack` 1,2, `lunge` 1,0, `windSx` 1,1, `windSy` 0,9) | — | Meutes de 4 ou 5. Au village : éteint les lanternes de décor (facultatif, coupable) | `MatBrume`, `Pouf`, `scale` 0,7 |
| `armure_veille` | `AiMelee`, `BasicBite` | 0,45 s (`lunge` 0,3, `windSx` 1,08, `windSy` 0,92) | Coup d'écu : `SkCone`, toutes les 7 s, 1re à 3 s, annonce 1 s, rayon 2,2, 100°, x 1,6, recul 1,2, `reach` 2,0, son `armure_ecu` | Poids 3 : le Bond ne la repousse pas (`TooHeavy` 2,5) | `MatOs`, `Pouf` (s'effondre), `scale` 1,2 |
| `cirier` | `AiRanged`, `BasicLob` (jet de cire en cloche, cercle rouge) | 0,6 s | — | `shotDelay` 0,8, `shotRadius` 1,1, ralentit 2 s (`slowK` 0,6), flaque 3 s ; saut en arrière `hopAt` 2, `hopDist` 2, `hopEvery` 5 ; sons `cirier_jet`, `cirier_impact` | `MatGelee`, `Fondu`, `scale` 0,95 |
| `oeil_brume` | `AiRanged`, `BasicLine` (rayon) | 0,9 s, ligne rouge de 6 cases (`shotLen` 6, `lunge` 0) | — | Immobile (vitesse 0, poids 0). Élite : 3 rayons (`eliteShots` 3, `eliteSpread` 25) ; sons `oeil_charge`, `oeil_rayon` | `MatBrume`, `Fondu`, `scale` 0,9 |

Le bon moment de chacun : l'Éteignoir punit le héros fragile laissé seul (il arrive vite, à 5) ; l'Armure apprend à tourner autour d'un ennemi lent ; le Cirier oblige à foncer sur lui (il recule et ralentit) ; l'Œil oblige à traverser son rayon au bon moment.

### 2.2 Coups pour tuer, coups encaissés (niveau 10-11, compétences niveau 6)

| Monstre | Coups de base pour le tuer | Son coup ordinaire | Son attaque annoncée |
|---|---|---|---|
| Éteignoir (120 PV) | 2 à 3 (Templier 3,2) | Barbare 13 (4 %), Prêtre 16 (8 %), Archimage 17 (9 %) | — |
| Armure en veille (520 PV) | 9 à 15 | Barbare 18 (5 %), Prêtre 21 (9 %), Archimage 22 (11 %) | Coup d'écu : Barbare 42 (13 %), Prêtre 45 (20 %), Archimage 46 (23 %) |
| Cirier pâle (200 PV) | 3 à 5 | Barbare 16 (5 %), Prêtre 19 (8 %), Archimage 20 (10 %) + ralenti | — |
| Œil de brume (260 PV) | 4 à 7 | Barbare 24 (7 %), Prêtre 27 (12 %), Archimage 28 (14 %) | — (son rayon est déjà annoncé 0,9 s) |

Un essaim de 5 Éteignoirs sur un Prêtre seul : 2 morsures au plus par 1,5 s (jetons d'attaque), soit 21 dégâts par seconde : il tombe en 10 s si personne n'aide. C'est la menace voulue de la nuit.

### 2.3 Pourquoi pas les monstres du Marais la nuit
Au niveau 10, un coup ordinaire d'Échassier pâle fait 1 dégât au Barbare et 4 au Prêtre, un Lanternier noyé 1 et 1, un Tourbier 7 et 10. La nuit ferait rire. Les « noyés » de la nuit deviennent donc des Éteignoirs (sortis des lanternes de noyés du Passeur) et des Ciriers. Les monstres du Marais gardent leur rôle : quand on retraverse le Marais au niveau 10, on sent qu'on a grandi (pilier 3).

---

## 3. Élites nommées (Galerie)

Élite = x 3 PV, x 1,5 attaque, niveau d'objet + 1, XP et or x 3, table de butin des boss (`RarityNamedElite`).

| Élite | Base | Trait | Meute | PV, att. | Durée (meute entière) | Le bon moment |
|---|---|---|---|---|---|---|
| **Le Porte-Bannière** | `armure_veille` | Enraciné (`TraitRooted` : ni recul ni étourdissement, garde à chaque quart de PV perdu) | lui + 2 Armures en veille, devant la 4e lanterne | 1 560 PV, att. 60 ; coup d'écu : Barbare 74 (22 %), Prêtre 77 (34 %) | 15 s à 2 héros, 11 s à 3 | Combat d'usure : sortir du cône, tourner autour |
| **L'Œil-Sentinelle** | `oeil_brume` | Bouclier (`TraitShield` : -60 % de dégâts tant qu'un Œil de sa meute vit) | elle + 2 Œils de brume, dans une salle large (au moins 7 x 5 cases, les trois Œils à 3 cases ou plus l'un de l'autre) | 780 PV, att. 69 ; 3 rayons en éventail | 8 s à 2 héros, 5 s à 3 (après les 2 petits) | Lire les rayons qui se croisent ; tuer les petits d'abord |

Le texte de la garde du trait Enraciné dit aujourd'hui « Carapace de vase » (fait pour le Grand Tourbier). Pour le Porte-Bannière : « Garde de fer » (champ `crustText` à ajouter, § 13).

---

## 4. Meutes proposées (au `level-designer` de placer)

Une meute = un seul type de monstre (règle de `PackDef`).

| Carte | Meute | Monstres | XP |
|---|---|---|---|
| Brumeval de nuit | Place | 5 Éteignoirs | 80 |
| | Forge | 3 Ciriers pâles | 120 |
| | Auberge | 5 Éteignoirs | 80 |
| | Étang | le Passeur noyé (s'éveille quand les 3 meutes sont vaincues) | 420 |
| Galerie | 1. Entrée | 2 Armures en veille | 140 |
| | 2. | 3 Ciriers pâles | 120 |
| | 3. Passage | 2 Œils de brume | 90 |
| | 4. | 5 Éteignoirs | 80 |
| | 5. 4e lanterne | Le Porte-Bannière + 2 Armures | 350 |
| | 6. Salle large | L'Œil-Sentinelle + 2 Œils | 225 |
| Salle de l'Œil | Antichambre | 4 Éteignoirs, **entre l'entrée ouest et le feu de veille** (après une défaite, on revient au feu sans les retraverser) | 64 |

Élites tirées au hasard en plus (règle existante, une meute sur trois) : environ 50 XP de plus par carte.

---

## 5. Le Passeur noyé (`passeur`, mini-boss du village de nuit)

### 5.1 Fiche
| Réglage | Valeur |
|---|---|
| Niveau, PV, att., déf. | 10, **9 000**, 42, 9 |
| Vitesse, portée, rythme | 2,4 ; 2,0 ; 2,4 s |
| Repère | 8 (il s'éveille de toute façon par la règle ci-dessous) |
| XP, or | 420 ; 120-160 |
| Taille, poids, matière, mort | `scale` 1,8 ; 0 ; `MatChair` ; `Dissolution` |
| Éveil | **nouveau** : quand toutes les meutes de la carte sont vaincues (`wakeOnClear`). Message « L'étang bouillonne… », son `passeur_eveil` |
| Légendaire propre | Obole du Passeur (§ 10.2), **15 %** par victoire |

### 5.2 Attaques
| Attaque | Forme | Rythme | Annonce | Dégâts | Effet | Son |
|---|---|---|---|---|---|---|
| Gaffe (coup de base) | `BasicCone` + `basicSkill` `SkCone` : rayon 2,4, 100° | toutes les 2,4 s | 0,8 s | x 1,4 : Barbare 38 (12 %), Prêtre 41 (20 %) | recul 1 | `passeur_gaffe` |
| La barque | `SkRush` : longueur 8, largeur 1,4, `minReach` 2,5, `reach` 9 | toutes les 9 s (7 s en phase 2), 1re à 4 s | 0,9 s | x 1,8 : Barbare 55 (18 %), Prêtre 58 (28 %) | — | `passeur_barque` |
| Pluie de lanternes de noyés | `SkRain`, phase 2 : 6 cercles de rayon 1,1 | toutes les 8 s, 1re à 2 s | 1,0 s | x 1,0 : Barbare 21 (7 %), Prêtre 24 (11 %) | — | `avaleuse_pluie` (repli) |

Phase 2 sous 50 % : vitesse x 1,15, message « Ses lanternes de noyés s'ouvrent ! », son `passeur_phase2`. Renforts à 50 % et 25 % : 3 Éteignoirs (`addsMob` `eteignoir`, `addsCount` 3, cases au bord de l'étang), message « Des Éteignoirs s'échappent de ses lanternes ! ».

### 5.3 Durée (héros niveau 10 → 11, compétences niveau 6, 2 vagues d'Éteignoirs comprises)
| Groupe | Dégâts/s | Durée (± 15 %) |
|---|---|---|
| Barbare + Prêtre | 140 | 69 → 64 s |
| Chasseur + Prêtre | 122 | 79 → 73 s |
| Archimage + Prêtre | 95 | 102 → 94 s |
| Voleur + Prêtre | 196 | 49 → 45 s (au plus vite : 39 s au niveau 11) |
| Templier + Prêtre | 65 | 149 → 137 s (au plus long : 171 s) |
| Barbare + Prêtre + Chasseur | 220 | 44 → 41 s |
| Archimage + Prêtre + Templier | 114 | 85 → 78 s |
| Voleur + Prêtre + Barbare | 276 | 35 → 32 s |

7 000 PV (première valeur) donnait 36 s au duo Voleur + Prêtre : sous la limite. 9 000 PV met tous les duos entre 45 et 150 s.

---

## 6. Ancel, le Veilleur sans visage (`ancel`, boss final)

### 6.1 Fiche
| Réglage | Valeur |
|---|---|
| Niveau, PV, att., déf. | 12, **21 000**, 46, 11 |
| Vitesse, portée, rythme | 2,9 ; 2,4 ; 2,2 s |
| Repère | 20, éveil à la colonne d'entrée de l'arène (`wakeX`, au `level-designer`) |
| XP, or | 800 ; 250-350 |
| Taille, poids, matière | `scale` 1,8 ; 0 (jamais repoussé) ; `MatOs` |
| Mort | il ne meurt pas : à 1 PV il tombe à genoux (§ 6.5) |
| Légendaire propre | Fléau-lanterne d'Ancel (§ 10.2), **18 %** par victoire |
| Objet clé | `lanterne_ancel` (« Lanterne d'Ancel »), donné à la scène, une seule fois |

### 6.2 La règle des brasiers — « La lumière l'affaiblit ; dans le noir complet, il s'emballe. »
- 4 brasiers aux coins de l'arène, **allumés quand le combat commence**.
- **Chaque brasier allumé : Ancel subit +15 % de dégâts** (+60 % avec les 4). Ne vaut que pour lui (pas pour ses Armures).
- **Mouchage** (attaque nouvelle) : toutes les 10 s en phase 1, 8 s en phase 2, 1re à 6 s. Il se tourne vers le brasier allumé **le plus proche de lui**, une ligne bleue relie sa lanterne au brasier pendant 1,2 s (il ne bouge pas : fenêtre pour frapper), puis le brasier s'éteint. Son `ancel_mouchage`, puis `brasier_eteint`. S'il n'y a plus de brasier allumé, il fait une autre attaque.
- **Rallumer** : toucher un brasier éteint (bouton contextuel « Allumer », portée de « Parler »), avec la Braise de Veille. Instantané. Pas de soin (une seule règle). Son `balise_allumee`. Les compagnons ne rallument pas : c'est le geste du joueur.
- **Noir complet** (0 brasier allumé, hors résistance) : ses attaques spéciales reviennent 25 % plus vite et son coup de base aussi (rythme x 0,8). Message une fois par combat : « Dans le noir, il s'emballe ! ».
- Combien ça pèse (calcul) : un joueur attentif garde en moyenne 3,5 brasiers allumés et perd 1 s de frappe à chaque rallumage ; un joueur qui les ignore se retrouve dans le noir en 40 s. Écart : **12 à 15 % de temps de combat** (Barbare + Prêtre : 97 s contre 110 s), et un combat plus dangereux. Avec +10 % par brasier (première valeur), rallumer ne rapportait presque rien : la règle ne se sentait pas.

### 6.3 Phases et attaques
Ordre de priorité des attaques spéciales : de haut en bas.

| Attaque | Phase | Forme | Rythme | Annonce | Dégâts (Barbare / Prêtre / Archimage, niveau 12) | Son |
|---|---|---|---|---|---|---|
| Fléau-lanterne (coup de base) | toutes | `BasicCone` + `basicSkill` `SkCone` : rayon 2,6, 120°, recul 0,8 | 2,2 s | 0,8 s | x 1,5 : 46 (13 %) / 49 (21 %) / 50 (24 %) | `ancel_fleau` |
| Mouchage | 1 et 2 | nouvelle (`SkSnuff`) | 10 s (8 s en phase 2), 1re à 6 s | 1,2 s | aucun | `ancel_mouchage` |
| Jaillissement | 2 | `SkDive` : rayon 2,0, suit le héros contrôlé puis se fige | 12 s, 1re à 3 s | 1,2 s | x 1,9 : 64 (19 %) / 67 (29 %) / 68 (33 %) | `ancel_plongee` |
| Pluie de cire froide | 2 | `SkRain` : 6 cercles de rayon 1,0 | 9 s, 1re à 5 s | 1,0 s | x 1,0 : 23 (6 %) / 26 (11 %) / 27 (13 %) | `avaleuse_pluie` (repli) |
| Appel des gardiens | 2 | `SkSummon` : 1 Armure en veille, 2 vivantes au plus, cases aux coins libres (au `level-designer`) | 20 s, 1re à 2 s | 1,2 s | — | `lanternier_invocation` (repli) |
| Course d'ombre | toutes | `SkRush` : longueur 7, largeur 1,3, `minReach` 2,4, `reach` 7,5 | 7 s (9 s en phase 2), 1re à 3 s | 0,9 s | x 1,8 : 59 (17 %) / 63 (27 %) / 64 (31 %) | `ancel_fleau` |

- **Phase 1** (100 à 60 %) : fléau, course d'ombre, mouchage.
- **Phase 2** (sous 60 %, `phase2At` 0,6) : « L'œil s'ouvre ! » (l'œil du mur s'allume, `fx_oeil_ouvert` facultatif), vitesse x 1,1, son `ancel_phase2` ; s'ajoutent jaillissement, pluie, gardiens ; mouchage toutes les 8 s.
- **Phase 3, « Ancel résiste ! »** (nouvelle) : sous 25 % des PV **ou au bout de 100 s de combat**, ce qui vient d'abord. Les 4 brasiers se rallument seuls, plus de mouchage. Une attaque spéciale sur trois est annulée : il s'arrête 2 s, ébranlé (+10 %), texte « Il hésite… ». Les attaques de sa phase continuent (si la résistance arrive par le temps en phase 1, la phase 2 se déclenche quand même à 60 %). Son `ancel_phase3`. Le déclenchement au bout de 100 s aide les groupes lents sans changer le combat des autres.

### 6.4 Durée (héros niveau 12, compétences niveau 6, 1,5 Armure abattue en phase 2)
| Groupe | Dégâts/s | Joueur attentif (± 15 %) | Brasiers ignorés |
|---|---|---|---|
| Barbare + Prêtre | 159 | 97 s (83-112) | 110 s |
| Chasseur + Prêtre | 140 | 110 s (94-127) | 125 s |
| Archimage + Prêtre | 109 | 140 s (119-161) | 153 s (176 au plus long) |
| Voleur + Prêtre | 225 | 69 s (59-79) | 75 s |
| Templier + Prêtre | 74 | 198 s (168-227) | 215 s |
| Barbare + Prêtre + Chasseur | 251 | 61 s | 66 s |
| Archimage + Prêtre + Templier | 131 | 117 s | 132 s |
| Voleur + Prêtre + Barbare | 315 | 49 s | 50 s |
| Templier + Prêtre + Voleur | 150 | 99 s | 117 s |

- Repère du même modèle : l'Avaleuse fait 100 s à Barbare + Prêtre. Ancel dure autant pour ce duo, mais avec trois phases, des renforts et une règle à tenir : c'est la difficulté qui monte, pas la longueur.
- 18 000 PV (première valeur) passait sous la minute pour plusieurs groupes de 3 ; 22 000 mettait Archimage + Prêtre au-delà de 3 min s'il ignore les brasiers. **21 000** est le plafond qui tient la limite pour tous les duos courants.
- Un légendaire par héros raccourcit encore de 4 à 10 % (`legendaires-0.13.md` § 6.3) ; un niveau de plus (13) : -6 %.

### 6.5 Fin du combat
- À 1 PV : il ne peut pas descendre plus bas. Le chemin normal d'un boss vaincu s'exécute quand même (XP, butin, quête, `bosses.Add("ancel")`), puis : 1re victoire = scène de la révélation et `lanterne_ancel` ; victoires suivantes = « La brume relâche le Veilleur… pour cette nuit. », mort en `Dissolution`, pas de scène.
- Les Armures appelées disparaissent à la fin (comme les follets d'un Lanternier).

### 6.6 Le duo Templier + Prêtre
Seule exception à la limite des 3 min (comme pour le Cerf en 0.11) : deux héros qui frappent peu. Passeur 137 à 149 s ; Ancel 198 s, environ 180 s avec l'Écu vagabond. Le mercenaire de l'auberge (60 or) règle la question. Une phrase de l'encyclopédie (fiche d'Ancel, conseil) peut le dire : « Seul avec un Templier et un Prêtre ? Engage une troisième lame à l'auberge. »

### 6.7 Potions : le boss oblige à s'en servir
Joueur qui évite 70 % des attaques annoncées : environ 11 dégâts par seconde sur un héros fragile. Sur 2 min à 2 héros, environ 2 600 dégâts reçus ; le Soin du Prêtre niveau 12 (91 PV toutes les 5 s) en rend environ 2 200 sur une seule cible à la fois. Il faut **3 à 5 grandes potions** sur le combat. Sans Prêtre, le double.

---

## 7. Courbe de niveaux par zone

XP pour passer un niveau = 25 x niveau^1,6. Cumul : niveau 10 à 3 343, 11 à 4 338, 12 à 5 497, 13 à 6 829, 14 à 8 343.

| Moment | XP gagnée | Cumul | Niveau |
|---|---|---|---|
| Lisière 1,5 tour + 4 quêtes | 550 | 550 | 5,2 |
| Grand Cerf + sa quête | 370 | 920 | 6,3 |
| Lison (nouvelle) | 40 | 960 | 6,4 |
| Retraversée de la Lisière (monstres revenus, 0.14) | 110 | 1 070 | 6,6 |
| Marais + Les balises éteintes | 693 | 1 763 | 7,9 |
| Chapelle + Sonneur | 632 | 2 395 | 8,8 |
| Puits + Gaël | 225 | 2 620 | 9,1 |
| Avaleuse | 450 | 3 070 | 9,7 |
| Ce que boit la brume + Cœurs de tourbe | 500 | 3 570 | **10,2** (entrée de la nuit) |
| Nuit : 3 meutes | 331 | 3 901 | 10,6 (devant le Passeur) |
| Passeur + La nuit bleue | 620 | 4 521 | **11,2** |
| Galerie (6 meutes, 2 élites nommées) | 1 127 | 5 648 | 12,1 |
| Du fer de Veilleur + L'œil dans la pierre | 300 | 5 948 | **12,3** (devant Ancel) |
| Antichambre + Ancel | 864 | 6 812 | 13,0 |
| L'œil s'ouvre + Le journal d'Ancel + Rallumer la Veille | 950 | 7 762 | **13,6** (fin) |

- Les quêtes nouvelles des actes I et II ne rendent pas le Marais trop facile : Lison (+40) avance de 0,1 niveau avant le Marais ; Cœurs de tourbe (100, et non 120) est rendue en général après l'Avaleuse.
- Acte III : 3,4 niveaux en environ 32 min, un niveau toutes les 9 à 10 min (le rythme ralentit en fin de chapitre, c'est voulu).

---

## 8. Quêtes : XP, or, récompenses

| id | Titre | XP | Or | Récompense | Utile au moment où on la reçoit ? |
|---|---|---|---|---|---|
| `q_avaleuse` (modifiée) | Ce que boit la brume | 400 | 120 | — (texte de rendu : flamme bleue) | lance l'acte III |
| `q_lison` | La lanterne de papier | 40 | 15 | Ruban de Lison (anneau) | oui : le 2e anneau de la 0.14 est vide au niveau 6 |
| `q_tourbe` | Cœurs de tourbe | 100 | 50 | 3 grandes potions de soin + Anneau de tourbe | oui : arrive devant l'Avaleuse ou la nuit |
| `q_nuit` | La nuit bleue | 200 | 100 | 2 grandes potions de soin | oui : pour la Galerie |
| `q_fer` | Du fer de Veilleur | 150 | 60 | 30 fragments + une arme rare identifiée de la classe du héros contrôlé, niveau d'objet 12 | oui, si rendue avant Ancel (le portail de Sibre rend l'aller-retour court) |
| `q_sceau` | L'œil dans la pierre | 150 | 80 | Jeton d'Aubin (une impression gratuite : or et fragments offerts, soit 280 or + 10 fragments au niveau 11) | oui : premier ou deuxième aspect imprimé |
| `q_pages` | Le journal d'Ancel | 200 | 0 | Insigne de la Veille (amulette) | oui, **si rendue avant Ancel** : la 4e page est dans la Galerie ; le texte de suivi pousse à passer voir Orso avant la salle du fond |
| `q_oeil` | L'œil s'ouvre | 450 | 150 | — | pour la suite : refaire les boss, améliorer chez Bram |
| `q_rallumer` | Rallumer la Veille | 300 | 200 | — (fin du chapitre) | idem |

Chances des collectes (en un passage) :

| Quête | Objet | Source | Chance | Réussite en un passage |
|---|---|---|---|---|
| `q_tourbe` | 3 Cœurs de tourbe | Tourbiers | **75 %** (au lieu de 70) | 74 % sur 4 tourbiers, 90 % sur 5 |
| `q_fer` | **3** Fers de veille (au lieu de 4) | Armures en veille | **75 %** (au lieu de 60) | 90 % sur les 5 Armures de la Galerie (4 à 60 % : 34 % seulement) |
| `q_sceau` | 3 Éclats de sceau | Œils de brume **60 %** (au lieu de 40), L'Œil-Sentinelle 100 % | | 82 % (à 40 % : 52 %) |

Les Armures appelées par Ancel ne lâchent rien (règle des invoqués).

---

## 9. Butin, niveaux d'objet, or et prix

### 9.1 Niveaux d'objet (règle existante : max(niveau du monstre, niveau de la zone), + 1 élite, + 2 boss)
| Source | Niveau d'objet | Qualité d'aspect |
|---|---|---|
| Nuit (zone 10) : Éteignoirs / Ciriers | 10 / 11 | 40 à 100 |
| Passeur | 12 | 50 à 100 |
| Galerie (zone 10) : monstres / élites | 10-11 / 11-12 | 40 à 100 |
| Salle de l'Œil (zone 11) : Ancel | 14 | 50 à 100 |

### 9.2 Or de l'acte III
| Source | Or |
|---|---|
| Nuit : monstres + Passeur + quête | environ 300 |
| Galerie : monstres + coffre (120) + quêtes (`q_fer` 60, `q_sceau` 80) | environ 460 |
| Ancel + rendus de fin | 300 + 350 |
| Revente de l'équipement (environ 14 objets ; un objet de niveau 11 vaut environ 290 or, se revend 145, 51 non identifié) | environ 1 600 |
| **Total** | **environ 3 000** |

Ce que ça achète (prix existants, rien à changer) : amélioration d'une arme de niveau 11 de +1 à +5 = 75, 150, 263, 414, 602 or (1 504 au total) ; impression d'un aspect 280 or + 10 fragments ; sac du Colporteur 252 à 327 or ; grande potion 40 or (il en faut 3 à 5 par boss) ; mercenaire 60 or. Un joueur peut s'offrir +3 sur son arme, deux sacs ou impressions et ses potions : des choix, pas tout.

### 9.3 Coffre de la Galerie
120 or, 2 grandes potions de soin, 1 parchemin de portail.

### 9.4 Lanternes de la Galerie et feu de l'antichambre
Lanterne de Veilleur rallumée : soigne le groupe de 50 % (comme les balises du Marais). Feu de veille de l'antichambre : 100 %, point de retour après une défaite.

---

## 10. Objets fixes

### 10.1 Trois bijoux magiques (récompenses de quête, `rarity` 1, `fixedDrop`)
| id | Nom | Type | Bonus | Prix (revente : moitié) | Comparé à… |
|---|---|---|---|---|---|
| `ruban_lison` | Ruban de Lison | Anneau | +25 PV, +4 % critique | 120 | anneau magique de niveau 6 : une propriété à 36 PV ou 5 % de critique. Le Ruban en donne deux, un peu moins fortes |
| `anneau_tourbe` | Anneau de tourbe | Anneau | +45 PV, +5 Attaque, +4 PV par coup | 200 | anneau magique de niveau 9 : 1 ou 2 propriétés à 50 PV, 10 attaque, 4 PV par coup. Trois bonus : meilleur qu'un magique, moins bon qu'un bon rare |
| `insigne_veille` | Insigne de la Veille | Amulette | +60 PV, +6 Défense, +20 PM, +6 % réduction de recharge | 300 | rare de niveau 12 : comparable ; taillé pour Ancel (tenir les coups, plus de Soins) |

Descriptions (au `narrative-designer` de reprendre) : Ruban de Lison « Un ruban bleu noué en anneau. Elle dit qu'il porte chance aux gens qui n'ont pas de visage. » ; Anneau de tourbe « De la tourbe durcie au feu. Elle garde la chaleur des cœurs qu'elle a pris. » ; Insigne de la Veille « La lanterne gravée des Veilleurs. Orso l'a gardée vingt ans dans sa poche. »

### 10.2 Deux légendaires nommés (propres à un boss, `rarity` 3, `fixedDrop`, posés par `Signature(...)`)
| id | Nom | Type | Bonus | Aspect fixe | Qualité | Prix | Boss, chance |
|---|---|---|---|---|---|---|---|
| `obole_passeur` | Obole du Passeur | **Amulette** | +45 PV, +4 Défense, +20 PM | Dernier passage | 100 (40 %) | 340 | Passeur noyé, 15 % |
| `fleau_ancel` | Fléau-lanterne d'Ancel | Arme (toutes les classes) | +20 Attaque, +4 % critique, +6 % vitesse d'attaque | Lanterne sourde | 100 (120 %) | 420 | Ancel, 18 % |

- **L'objet du Passeur devient une amulette** (le plan disait « anneau ») : depuis la 0.14, un anneau ne porte que l'offensif et la ressource ; Dernier passage est défensif (Torse, Tête ou Amulette). L'icône prévue `obj_anneau_passeur` devient **`obj_obole_passeur`** (à dire au `directeur-artistique`, planche B12). En attendant : `iconId = "amulette_verre"`.
- Fléau : `iconId = "arme_fer"` en attendant `obj_fleau_ancel`.
- Le Fléau ne grandit pas avec le niveau (objet fixe) : au niveau 12, il vaut une bonne arme rare de niveau 12 (Hache : 14 de base + environ 6 de propriétés) avec du critique et de la vitesse en plus. Arme de fin de chapitre, dépassée au chapitre 2.
- Descriptions : Obole « Une pièce percée, usée par les doigts des passeurs. On la donnait pour traverser ; on la gardait pour revenir. » ; Fléau « La lanterne d'Ancel au bout de sa chaîne. Elle éclaire sans brûler, et elle frappe comme une cloche. »

### 10.3 Objets de quête et objets clés
| id | Nom | Type | Source |
|---|---|---|---|
| `lanterne_papier` | Lanterne de papier | Quest | objet à toucher près des pierres levées de la Lisière |
| `coeur_tourbe` | Cœur de tourbe | Quest | Tourbiers, 75 % (quête en cours) |
| `fer_veille` | Fer de veille | Quest | Armures en veille, 75 % |
| `eclat_sceau` | Éclat de sceau | Quest | Œils de brume 60 %, L'Œil-Sentinelle 100 % |
| `page_ancel_1`, `page_ancel_2`, `page_ancel_4` | Page du journal d'Ancel (1, 2, 4) | Key | Lisière, îlot secret du Marais, Galerie. **`page_ancel` (page 3) garde son id** |
| `jeton_aubin` | Jeton d'Aubin | Key | `q_sceau` ; repris par la première impression |
| `lanterne_ancel` | Lanterne d'Ancel | Key | Ancel (scène), reprise par `q_rallumer` |

---

## 11. Les 2 aspects inédits (format de `legendaires-0.13.md` § 3.3)

Règles propres à ces deux-là (« aspects de boss ») :
- **Jamais tirés au hasard** : nouveau champ `AspectDef.bossOnly = true`, exclu d'`AspectPool` (donc ni butin, ni Colporteur, ni chances affichées au hasard). On ne les trouve que sur leur légendaire nommé.
- Comme tout aspect : démonter le légendaire chez Bram le met au recueil ; Aubin peut alors l'imprimer (85 %) sur un rare d'un emplacement permis. Le légendaire nommé lui-même garde son aspect (règle 0.13).
- Le catalogue passe de 32 à **34** (le recueil affiche « / 34 »). Ajoutés à la fin (`order` 32 et 33) : aucun id existant ne bouge.
- Fiche de l'encyclopédie : « Où l'obtenir : Obole du Passeur — Le Passeur noyé, 15 % par victoire » (au lieu des chances au hasard).

| id | Nom (suffixe) | Cat. | Classe | Emplacements | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|---|---|
| `asp_dernier_passage` | Aspect du Dernier passage (« du Dernier passage ») | Défensif | toutes | Torse, Tête, Amulette | « Quand un héros du groupe tombe à moins de 6 cases du porteur (le porteur compris), il se relève aussitôt avec {v} de ses PV. Une fois toutes les 90 s pour tout le groupe. » | 25 – 40 % | Dans `TakeDamage` d'un héros, là où il passerait K.O. : appel `Game.AspPassage(héros)`. Cherche un héros debout (ou ce héros lui-même) qui porte l'aspect, à 6 cases au plus ; si plusieurs, la plus forte valeur. Si `Game.passageReadyAt` est passé : le coup est encaissé mais le héros reste debout, `hp = maxHp x v`, intouchable 1 s (`dodgeUntil`), `passageReadyAt = maintenant + 90`. Recharge **commune au groupe** (deux porteurs ne doublent pas l'effet). Effet : anneau bleu et or de 1,2 case, petite barque de lumière qui passe (facultatif), texte « Dernier passage » (`TextSmall`), son `relever` (repli `soin`). Pas sauvegardé (temps de jeu). |
| `asp_lanterne_sourde` | Aspect de la Lanterne sourde (« de la Lanterne sourde ») | Offensif | toutes | Arme, Mains, Amulette, Anneau | « Toutes les 6 s, le coup de base suivant libère une onde de lumière là où il touche : {v} de l'attaque aux ennemis à 2 cases, ébranlés 2 s. » | 80 – 120 % | Champ `lanternReadyAt`. Dans `SwingContact` (mêlée) et `BasicLanded` (tireurs), quand le coup de base **touche** et que `maintenant ≥ lanternReadyAt` : `lanternReadyAt = maintenant + 6` ; pour chaque ennemi à 2 cases du point d'impact (la cible comprise) : `Damage(this, f, v, kind: Feel.KindBlast)` puis ébranlé 2 s (`Unsettle(2)`, aussi sur les monstres ordinaires ; pas d'étourdissement). Un coup raté garde la charge. Effet : onde dorée de 2 cases (`Fx.Wave`), lueur sur l'arme quand la charge est prête (héros contrôlé), son `lanterne_sourde` (facultatif, repli `mort_eclatement`). Compagnon : effets à 60 %. |

Le bon moment :
- **Dernier passage** : duo, ou groupe dont le Prêtre tombe souvent ; boss longs (Ancel, Avaleuse refaite). Il ne remplace pas le Prêtre : une fois toutes les 90 s, c'est une seconde chance, pas une armure.
- **Lanterne sourde** : toutes les classes, tous les combats ; meutes serrées (onde de 2 cases) et boss (l'ébranlement +10 % profite à tout le groupe 2 s sur 6).

Chiffres de contrôle (calcul) :
- Lanterne sourde à 120 % sur Ancel (onde de 71 à 72 dégâts pour une attaque de 65) : **+9 %** de dégâts pour un Barbare, +6 % Voleur, +11 % Archimage, +14 % Templier, +15 % Prêtre, et +3 % pour tout le groupe (ébranlé 2 s sur 6). Elle aide surtout ceux qui frappent peu : c'est voulu pour un aspect commun. Sous l'Écu vagabond (+19 %), au niveau de l'Éventail (+11,5 %). À 120-180 % (première valeur), un Prêtre ou un Templier y gagnait 20 à 22 %, plus que n'importe quel aspect de sa classe : trop pour un pouvoir commun.
- Contre une meute : une onde de 77 fait les deux tiers d'un Éteignoir (120 PV) et un bon tiers d'un Cirier (200). Comparable à une explosion de Mèche toutes les 6 s.
- Dernier passage à 40 % : un Prêtre niveau 12 relevé à 91 PV, un Barbare à 133. Sur un combat de 2 min contre Ancel : au plus 2 relèvements, l'équivalent d'environ deux Aubes de relève, sans soin de groupe.

---

## 12. Légendaire propre : chances, garde, refaire le Passeur

### 12.1 Chance par boss
La 0.14 donne 12 % à tous les boss (`BossSignatureChance`). Les deux nouveaux sont plus longs à refaire : chance propre à chaque boss (champ `MonsterDef.signatureChance`, 0 = la valeur commune).

| Boss | Chance | Victoires en moyenne (1re victoire comprise : le légendaire garanti est le sien 1 fois sur 4) | Temps en moyenne |
|---|---|---|---|
| Grand Cerf, Sonneur, Avaleuse | 12 % (inchangé) | 4,2 | environ 12 min (Cerf) |
| Passeur noyé | 15 % | 3,9 | environ 12 min |
| Ancel | 18 % | 3,5 | environ 14 min |

### 12.2 Garde du légendaire propre (recommandée, petit code)
Au plus 7 victoires de suite sans lui : **la 8e le donne**. Compteur par boss, remis à 0 quand il tombe (sauvegarde : deux listes `sigIds`, `sigMiss`, absentes d'une ancienne sauvegarde = 0). Invisible pour le joueur. Sans elle, 1 joueur sur 7 doit battre le Cerf plus de 15 fois.

### 12.3 Refaire le Passeur
La carte de nuit n'existe que pendant `q_nuit` : sans règle, le Passeur ne se refait jamais. Proposition (au `level-designer` et au producteur) : une fois `q_nuit` rendue, la **lanterne du Passeur** pend au ponton de Gaël (objet à toucher, verbe « Allumer », message « Allumer la lanterne du Passeur ? La nuit retombera sur Brumeval. », 2e toucher pour confirmer). Elle charge `brumeval_nuit` **sans les 3 meutes** : le Passeur sort de l'étang 3 s après l'arrivée. La sortie vers la Lisière et le portail ramènent au village de jour. Environ 3 min par essai.

---

## 13. Ce qu'il faut ajouter dans le code

### 13.1 `Database.cs`
- `BuildMonsters` : les 6 fiches des § 2.1, 5 et 6 (`eteignoir`, `armure_veille`, `cirier`, `oeil_brume`, `passeur`, `ancel`).
- `MonsterDef`, champs nouveaux : `wakeOnClear` (Passeur), `resistAt` = 0,25 et `resistTime` = 100 (Ancel), `signatureChance` (0 = commune), `crustText` (« Garde de fer » ; défaut « Carapace de vase »).
- `MobSkill` : forme nouvelle `SkSnuff = 6` (mouchage : cible = brasier allumé le plus proche du monstre, ligne bleue pendant `delay`, puis éteint ; ne se lance pas s'il n'y a pas de brasier allumé ni pendant la résistance).
- Réglages : `BrazierBonus = 0.15f`, `DarkHaste = 1.25f` (attaques spéciales 25 % plus tôt, rythme du coup de base / 1,25), `ResistHesitate = 2f`, `ResistEvery = 3` (une attaque sur trois annulée).
- `BuildItems` : les objets du § 10 (3 bijoux, 2 légendaires nommés, 9 objets de quête et clés). `page_ancel` ne change pas.
- `BuildQuests` : chiffres du § 8 ; `ChapterEndQuest = "q_rallumer"` ; `q_oeil` donne la Braise de Veille si le groupe ne l'a plus (`giveItem`, seulement si absente).
- `BuildProps` : 4 brasiers (`PropBrazier` nouveau : verbe « Allumer », besoin `braise_veille`, pas de soin, état **non sauvegardé**, tous allumés à chaque chargement de la carte) ; 4 lanternes de Veilleur (comme les balises, soin 0,5) ; coffre de la Galerie (§ 9.3) ; feu de veille de l'antichambre ; lanterne de papier ; pages 1, 2 et 4 ; lanterne du Passeur (§ 12.3).
- `BuildMaps` : meutes du § 4, élites nommées : `new PackDef { mob = "armure_veille", elite = true, trait = TraitRooted, eliteName = "Le Porte-Bannière", … }` et `new PackDef { mob = "oeil_brume", elite = true, trait = TraitShield, eliteName = "L'Œil-Sentinelle", … }`. Niveaux de zone : `brumeval_nuit` 10, `galerie` 10, `oeil` 11.
- `Loot` : rien de nouveau (les objets de quête passent par `dropMob` / `dropChance` des quêtes). `L'Œil-Sentinelle` 100 % : la quête lit la chance du monstre ; pour une élite nommée, il faut une ligne de plus (proposé : `QuestDef.dropElite = 1f`, chance quand le monstre tué est l'élite nommée de ce type).

### 13.2 `Aspects.cs`
- `AspectDef.bossOnly` ; `AspectPool` saute les aspects `bossOnly`.
- `A("asp_dernier_passage", …)` et `A("asp_lanterne_sourde", …)` à la fin de `BuildAspects` (§ 11).
- `Named("obole_passeur", "asp_dernier_passage", 100)`, `Named("fleau_ancel", "asp_lanterne_sourde", 100)`, `Signature("passeur", "obole_passeur")`, `Signature("ancel", "fleau_ancel")`.
- `DropLoot` : lire `md.signatureChance > 0 ? md.signatureChance : BossSignatureChance` ; garde du § 12.2. Même lecture dans l'encyclopédie (`EncPerKill`).
- `Game.passageReadyAt`, `Game.AspPassage(Actor)`.

### 13.3 `ActorAspects.cs` / `Actor.cs`
- Lanterne sourde (§ 11), appels d'une ligne dans `SwingContact` et `BasicLanded`.
- Ancel : bonus de dégâts par brasier dans `Game.Damage` (cible = monstre qui a `resistAt > 0` : `a x (1 + BrazierBonus x brasiers allumés)`), noir complet, résistance, fin sans mort (§ 6.5), musique `boss_final` (repli `boss`).
- Passeur : éveil `wakeOnClear`.

### 13.4 Sauvegarde
Seulement des champs en plus : `sigIds` / `sigMiss` (garde, facultative), drapeaux des quêtes et des objets à toucher (déjà le système existant). Les brasiers ne sont pas sauvegardés.

---

## 14. Cas limites

- **Brasiers** : le joueur n'a plus la Braise de Veille (vieille sauvegarde) : refus « Il faut la Braise de Veille », et `q_oeil` la redonne. Toucher un brasier allumé : rien (le bouton ne le propose pas). Défaite : la carte se recharge, 4 brasiers allumés, Ancel plein. Refaire Ancel : même règle.
- **Bouton « Allumer » en plein combat** : la 0.14 réserve le gros bouton à l'attaque en combat. Il faut une exception pour les brasiers (au `ux-mobile`, lot 7). Proposition : à 1,2 case d'un brasier éteint, le gros bouton devient « Allumer » pendant que le héros ne frappe pas ; un toucher allume, le suivant refrappe.
- **Résistance par le temps** à plus de 60 % des PV : la phase 2 arrive quand même à 60 % ; la résistance ne se redéclenche pas.
- **Ancel à 1 PV** avec un dégât sur la durée en cours : le dégât ne peut pas le tuer ; la fin se déclenche une seule fois.
- **Passeur** : si le joueur meurt pendant la nuit, la carte se recharge avec ses meutes (le Passeur dort de nouveau). En mode « refait » (§ 12.3), pas de meutes, pas de `q_nuit` à recompter.
- **Dernier passage** : héros qui tombe pendant que le porteur est lui-même K.O. : rien. Les deux tombent du même coup : seul le premier traité se relève. Ne marche jamais sur un monstre. Le K.O. évité ne compte pas comme une mort (pas de pierre tombale).
- **Lanterne sourde** : un coup de base qui ne touche personne garde la charge. Ne déclenche pas la Mèche (nature `KindBlast` ; et un héros ne porte qu'un légendaire). Ébranlé ne s'additionne pas avec un autre ébranlement (règle existante).
- **Aspects de boss au recueil** : on peut en imprimer plusieurs copies (règle 0.13), mais Dernier passage a une recharge commune au groupe : deux copies n'en font pas deux.
- **Collectes** : `q_fer` et `q_sceau` ne comptent que quête en cours (règle existante). Si le joueur a déjà nettoyé la Galerie avant de prendre `q_fer`, les Armures reviennent en changeant de carte (0.14).
- **`q_pages`** : la page 3 (`page_ancel`) a pu être ramassée avant que la quête existe. La progression se **calcule** sur les 4 pages possédées (pas un compteur d'événements).

---

## 15. Pour le `combat-designer` : ce qui touche le rythme des combats

1. Quatre monstres nouveaux (§ 2) : essaim rapide à 2-3 coups, tank à défense 14 (chiffres de dégâts visiblement plus petits sur lui), tireur qui ralentit, sentinelle immobile à rayon.
2. Passeur 9 000 PV (au lieu de 7 000) ; Ancel 21 000 (au lieu de 18 000).
3. Brasiers +15 % chacun (au lieu de +10 %), mouchage toutes les 10 / 8 s (au lieu de 12 / 9), mouchage du brasier le plus proche **d'Ancel** (au lieu du plus proche d'un héros), noir complet qui accélère ses attaques.
4. Résistance au bout de 100 s même au-dessus de 25 % ; brasiers rallumés seuls en résistance.
5. Lanterne sourde 80-120 % (au lieu de 120-180 %) ; Dernier passage 25-40 %, recharge commune au groupe.
6. Monstres du Marais au niveau 10 : 1 à 10 dégâts par coup. Voulu : la retraversée montre la progression.
7. À vérifier en jeu : lisibilité des cercles rouges et des lignes bleues du mouchage sur la carte de nuit et dans la Salle de l'Œil (fonds sombres).

---

## 16. À rejouer en premier (`testeur-qa`)
1. Ancel à 2 héros de niveau 12, une fois en rallumant les brasiers, une fois sans : durée, nombre de grandes potions, moment de la résistance.
2. Le Passeur au niveau 10 avec le duo le plus rapide (Voleur + Prêtre) : au moins 40 s ?
3. Une meute de 5 Éteignoirs sur le Prêtre contrôlé seul : il doit avoir peur, pas mourir sans comprendre.
4. L'Œil-Sentinelle et ses 2 Œils : les rayons qui se croisent se lisent-ils sur iPhone ?
5. Le temps d'un essai pour le légendaire propre d'Ancel (depuis le portail de Sibre) : on vise 4 min.

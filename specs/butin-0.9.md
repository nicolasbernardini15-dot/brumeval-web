# Bêta 0.9 — « Le butin »

Objectif (cahier des charges, version 0.9) : un tour de la Lisière donne envie d'en refaire un pour le butin.
Inspiration : les jeux de butin à la Diablo. Tout est à nous : noms, objets, traits, textes.

Code : `Assets/Scripts/Loot.cs` (nouveau : tous les réglages, le générateur d'objets, le butin au sol, le coffre), plus `Database.cs`, `Game.cs`, `Actor.cs`, `World.cs`, `Hud.cs`, `Art.cs`.
Écrit sans compilateur : rien n'a été compilé ni joué. Aucune image ni aucun son nouveau.

## 1. Butin au sol
- Un monstre vaincu lâche son butin **par terre** : l'image bondit (0,42 s, 0,9 case de haut), rebondit une fois (0,18 s) et se pose à 0,45 – 1 case du monstre, sur une place praticable.
- Lueur au sol à la couleur de la rareté : **blanc** commun, **bleu** magique, **jaune** rare, **orange** unique. L'or a une lueur dorée.
- **Faisceau vertical** (3,4 cases) pour les objets rares et uniques.
- **Nom** de l'objet au-dessus, à la couleur de la rareté, quand le héros contrôlé est à moins de 2,6 cases.
- **Ramassage** : le héros contrôlé marche dessus (0,6 case). **L'or** est ramassé tout seul par n'importe quel héros debout à moins de **2 cases**.
- Le butin reste au sol **jusqu'au changement de carte** (il disparaît avec elle). Il n'est pas sauvegardé.
- **Sac plein** (32 sortes d'objets) : message « Sac plein : … reste au sol ». On ne redemande pas tant que le héros ne s'est pas écarté de 1,1 case.
- L'objet de quête (chapeau de champignon) va toujours directement dans le sac.
- Astuce de première fois : « Marche sur un objet tombé au sol pour le ramasser ».

### Ce que lâchent les monstres
| | Monstre ordinaire | Élite | Boss |
|---|---|---|---|
| Or | 60 % de chances, montant x 1,65 (même total par zone qu'avant) | toujours, x 1,65 x 3, en 2 tas | toujours, montant de la fiche, en 4 tas |
| Équipement généré | 7 % | 1, et un 2e à 35 % | 3 |
| Potion de soin | 6 % | 6 % + 30 % | — |
| Parchemin de portail | 3 % | 3 % | — |
| Butin propre | — | — | Cerf : Amulette de brume à 40 % |
| XP | fiche | x 3 | fiche |

Rareté de l'équipement :
| | Commun | Magique | Rare | Unique |
|---|---|---|---|---|
| Monstre ordinaire | 60 % | 32 % | 7,5 % | 0,5 % |
| Élite | 0 | 60 % | 35 % | 5 % |
| Boss | 0 | 35 % | 50 % | 15 % |

Sur un tour complet de la Lisière (23 monstres, environ 2 élites) : à peu près 4 équipements, dont 2 ou 3 magiques ou mieux. Un monstre ordinaire ne lâche rien 1 fois sur 3, de l'or seul 1 fois sur 2.

## 2. Objets générés
- **Niveau d'objet** = le plus grand du niveau du monstre et du niveau de la zone (Brumeval 1, Lisière 2), +1 pour une élite, +2 pour un boss. À la Lisière : 2 ou 3, 3 ou 4 sur une élite, 8 sur le Cerf.
- **Base** : un objet de `Database` marqué `baseLv` (niveau d'objet minimal). Cuir et Arme de fer : 1. Casque, gantelets, bottes ferrées : 3. Cotte d'écailles : 4. Nouvelle base de bijou : Amulette de verre (+8 PM).
- **Bonus de la base** : ceux de l'objet, +12 % par niveau d'objet au-dessus du niveau de la base (les pourcentages ne bougent pas).
- **Propriétés** : commun 0, magique 1 ou 2, rare 3 ou 4. Jamais deux fois la même sur un objet.
- **Unique** : un objet fixe de `Database`, tel quel.

Valeur d'une propriété = (base + par niveau x niveau d'objet) x tirage entre 0,7 et 1,3, arrondie :
| Propriété | Base | Par niveau | Plafond | Niveau 3 (environ) |
|---|---|---|---|---|
| +Attaque | 1 | 0,8 | — | 2 à 4 |
| +Défense | 1 | 0,6 | — | 2 à 4 |
| +PV | 6 | 4 | — | 13 à 23 |
| +PM | 4 | 2,5 | — | 8 à 15 |
| % critique | 2 % | 0,4 % | 10 % | 2 à 4 % |
| % déplacement | 3 % | 0,4 % | 12 % | 3 à 5 % |
| % vitesse d'attaque | 3 % | 0,5 % | 15 % | 3 à 6 % |
| PV par coup (coup de base qui touche) | 1 | 0,3 | — | 1 à 2 |
| PM par coup (coup de base qui touche) | 1 | 0,15 | — | 1 à 2 |
| % dégâts d'une compétence | 8 % | 1,5 % | 30 % | 9 à 16 % |
| % réduction de recharge | 3 % | 0,4 % | 10 % par objet, 40 % au total | 3 à 5 % |

Propriétés possibles par emplacement :
- Tête : défense, PV, PM, critique, dégâts d'une compétence, recharge.
- Torse : défense, PV, PM, recharge.
- Mains : attaque, défense, critique, vitesse d'attaque, PV par coup.
- Arme : attaque, critique, vitesse d'attaque, PV par coup, PM par coup, dégâts d'une compétence.
- Bijou : attaque, PV, PM, critique, déplacement, PM par coup, dégâts d'une compétence, recharge.
- Pieds : défense, PV, PM, déplacement.

« Dégâts d'une compétence » vise une compétence précise qui fait des dégâts (7 fois sur 10 une compétence d'une classe du groupe). La fiche dit laquelle : « +12 % dégâts : Tourbillon (Barbare) ». Sans effet sur un héros qui n'a pas cette compétence.

**Prix** : prix de la base (60 si elle n'en a pas) x l'échelle de niveau x (1 + 0,25 par propriété). Revente à moitié prix, comme le reste.

### Noms
Nom court de la base + adjectif (donné par la 1re propriété, accordé) + complément (donné par la 2e propriété). Deux variantes chacun. Exemples : « Capuche brumeuse », « Gants perçants du Guetteur », « Bottes ferrées lestes du Sentier ». Un objet commun garde le nom de sa base.

| Propriété | Adjectifs | Compléments |
|---|---|---|
| Attaque | mordant, féroce | de l'Assaut, du Loup |
| Défense | trempé, robuste | du Rempart, de la Vieille Garde |
| PV | vivace, vigoureux | du Vieux Saule, du Cerf |
| PM | brumeux, songeur | des Lanternes, de la Brume |
| Critique | perçant, affûté | du Guetteur, du Regard vif |
| Déplacement | leste, vagabond | du Sentier, du Colporteur |
| Vitesse d'attaque | vif, fébrile | de la Bourrasque, du Pivert |
| PV par coup | avide, tenace | de la Sangsue, du Marais |
| PM par coup | rêveur, limpide | de la Veille, du Phare |
| Dégâts d'une compétence | savant, érudit | de l'Érudit, du Grimoire |
| Recharge | prompt, alerte | de l'Aube, du Sablier |

### Objets uniques (fixes)
| Objet | Emplacement | Bonus | Image |
|---|---|---|---|
| Arme de Veilleur | Arme | +9 Attaque | la sienne |
| Amulette de brume | Bijou | +20 PM, +5 % critique | la sienne |
| Cotte du Dernier Veilleur | Torse | +10 Défense, +30 PV, +10 PM | celle de la Cotte d'écailles |
| Heaume de la Longue Veille | Tête | +6 Défense, +25 PV, +8 % réduction de recharge | celle du Casque de fer |
| Poigne de Bram | Mains | +4 Attaque, +3 Défense, +10 % vitesse d'attaque | celle des Gantelets de fer |
| Semelles de brume | Pieds | +3 Défense, +12 % déplacement, +5 % réduction de recharge | celle des Bottes de cuir |

L'Amulette de verre emprunte l'image de l'Amulette de brume. Ces 5 images sont à commander.

### Fiche d'objet (Sac, Personnage)
Nom à la couleur de la rareté, type · rareté · niveau d'objet, bonus de la base, **propriétés en bleu**, puis la comparaison avec l'objet porté (vert : mieux, rouge : moins bien) sur deux colonnes, et le prix de revente. Un objet à propriétés n'affiche pas sa phrase de description (pas la place).
Les objets vendus à l'échoppe sont tous communs (Casque et Gantelets de fer n'ont plus l'étiquette « magique »).

### Sauvegarde des objets générés
Chaque exemplaire a un identifiant (« g12 ») : c'est lui que retiennent le sac, le coffre et l'équipement. La sauvegarde écrit pour chacun : identifiant, base, nom, niveau d'objet, rareté, liste des propriétés (numéro et valeur), compétence visée. Un objet dont la base n'existe plus est abandonné au chargement.

## 3. Monstres d'élite
- Environ **1 meute sur 3** (34 %) a un chef d'élite : le premier membre placé. Tiré à chaque chargement de la carte. **Aucune élite tant que le héros contrôlé est de niveau 1.**
- Taille x 1,3, teinte et halo au sol à la couleur du trait, nom au-dessus, **x 3 PV, x 1,5 dégâts**, XP x 3, or x 3.
- Nom : nom du monstre + adjectif du trait (« Loup gris enragé »).
- **Grande barre en haut de l'écran** (celle du boss) quand il est la cible, avec son trait. Point orange sur la mini-carte.
- Vaincu, il revient 25 s plus tard en **monstre ordinaire** (pas d'élite à la chaîne).

| Trait | Adjectif | Couleur | Effet |
|---|---|---|---|
| Rapide | véloce | vert-jaune | déplacement x 1,35, temps entre deux coups x 0,75 |
| Enragé | enragé | rouge | sous 50 % de PV : temps entre deux coups x 0,6, il rougit, « Enragé ! » |
| Bouclier | cuirassé | bleu | -60 % de dégâts tant qu'un compagnon de sa meute est debout |
| Vampirique | assoiffé | violet | se soigne de 50 % des dégâts qu'il inflige |

## 4. Relever un héros K.O.
- Un héros K.O. disparaît et laisse une **pierre tombale** avec une lueur bleutée (dessinée par le code : pas d'image).
- Un allié debout qui reste **3 s** à moins de **1,3 case**, **sans prendre de coup**, le relève à **30 % de ses PV** (et de ses PM). Un coup reçu remet la jauge à zéro. S'il y a deux alliés à côté, on suit celui qui a été frappé le moins récemment.
- **Jauge circulaire** : 12 points qui s'allument autour de la tombe, secondes restantes au centre.
- Le gros bouton devient **« Relever »** (bleu pâle, il se remplit) quand le héros contrôlé est à côté et qu'aucun ennemi n'est à moins de 3 cases. Il n'y a rien à maintenir : il suffit de rester.
- **Compagnon** : sans ennemi à moins de 6 cases, il va se tenir à côté d'un allié tombé (si la tombe est à moins de 5,5 cases du héros contrôlé).
- **Hors combat** (aucun monstre debout n'a de cible), un K.O. se relève **seul au bout de 20 s** passées à terre hors combat.
- **Médaillon d'équipe** : « K.O. » et le compte à rebours (3 s en bleu pendant un relèvement, 20 s en blanc hors combat ; rien en plein combat sans allié à côté).
- Tout le groupe K.O. : défaite, comme avant.

## 5. Coffre de l'auberge
- Posé à côté de Corentin, case **(17, 4)** : la case libre à sa droite, dans le renfoncement devant l'auberge. Le code cherche la première case libre autour de l'aubergiste ; la grille n'est pas modifiée et le coffre ne bloque pas le passage.
- On l'ouvre par le gros bouton (« Coffre », à moins de 1,5 case, quand le coffre est plus près que le PNJ), en le touchant à l'écran, par la touche E, ou par le choix « Ouvrir le coffre » de l'auberge.
- Fenêtre dans le cadre du menu 0.8 : **Coffre, 40 cases** (8 x 5) à gauche, **Sac, 32 cases** à droite. Toucher un objet le fait passer de l'un à l'autre (toute la pile). Les objets de quête et les objets clés restent dans le sac.
- Le coffre est commun à tout le groupe et sauvegardé.
- Bouton **« Trier »** dans le Sac (onglet du menu) et dans les deux grilles du coffre : par type (arme, tête, torse, mains, pieds, bijou, potions, parchemins, quête, clés), puis du plus rare au moins rare, puis par niveau d'objet, puis par nom.
- Échoppe : bouton **« Vendre les objets communs »** (deux touchers : le second confirme). Il vend tout l'équipement commun du sac, jamais les potions ni les parchemins.
- Sac plein : achat, « Retirer » et reprise au coffre refusés avec un message. Une récompense de quête part au coffre.

## 6. Sauvegarde
- **3 emplacements**. Titre : « Jouer » ouvre **« Choisir une partie »** : pour chaque emplacement, le héros, sa classe, son niveau, le temps de jeu, le lieu, et les boutons **Continuer** et **Nouvelle partie** (sur un emplacement occupé : second toucher pour confirmer ; l'ancienne partie n'est remplacée qu'à la première sauvegarde).
- **L'ancienne sauvegarde devient l'emplacement 1** (même clé `brumeval_save_v1`). Emplacements 2 et 3 : `brumeval_save_e2`, `brumeval_save_e3`.
- **Copie de secours** : chaque sauvegarde est écrite deux fois (clé + `_secours`). Si la principale ne se lit pas, la copie est chargée, avec un message.
- **Sauvegarde automatique** : à chaque changement de carte (sortie ou portail), toutes les **60 s hors combat**, et quand le jeu passe en arrière-plan (au plus une fois toutes les 5 s).
- On reprend sur la **carte de la sauvegarde**, à son entrée (au village : sur la place).
- Champs ajoutés seulement : objets générés, coffre, carte, numéro du prochain objet. Une sauvegarde de la 0.8 se charge telle quelle.

## 7. Sons
Le code joue le fichier s'il existe, sinon un repli :
| Son attendu | Moment | Repli |
|---|---|---|
| `portail` | ouverture et traversée du portail | `quete` |
| `butin_rare` | un objet rare ou unique tombe | `quete` |
| `or` | de l'or est ramassé | `ui` |
| `relever` | un héros se relève | `soin` |

## Ce qui n'est pas fait
- Objets cassables (prévus dans le cahier des charges pour la 0.9, pas dans cette demande).
- Effets spéciaux des uniques (ils ne donnent que des chiffres).
- Images : coffre, pierre tombale, 5 objets (voir plus haut).
- Équilibrage : tous les chiffres sont des premières valeurs.

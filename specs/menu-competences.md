# Menu Compétences, barre de combat et progression à l'usage

Demande de Nicolas (19 déc. 2026) : « il faut un menu de compétences avec plusieurs compétences qu'on peut choisir. Pour choisir son set d'attaque, il faudrait une solution de mobilité, une solution d'attaque de base, une solution de ce qu'on appelle un ultimate, donc une grosse attaque avec un gros cooldown. Que les attaques, plus on s'en sert, plus elles montent de niveau et deviennent puissantes. […] Mon jeu de rêve serait un mixte entre Inotia 3 et Diablo 3. »

Ce qu'on garde de chaque modèle, adapté à notre jeu :
- **Du hack'n'slash de référence** : une barre de combat où chaque emplacement a un rôle (attaque, mobilité, compétences, ultime) ; on choisit librement dans une liste qui grandit avec le niveau du héros ; on peut changer de barre à tout moment.
- **Du RPG mobile de 2010** : le groupe de 3, chaque compagnon a sa propre barre et son réglage d'IA ; tout se règle dans le menu du héros.
- **Notre idée à nous** : pas de points à répartir. Une compétence monte de niveau **en servant** (chaque utilisation qui touche ou qui soigne donne de l'expérience à la compétence). Ce qu'on utilise devient fort.

Ce document est une proposition. Les 4 décisions à valider par Nicolas sont à la fin. Aucun nom n'est repris d'un jeu existant (voir « Noms » au §8).

Repères chiffrés utilisés (scripts de simulation lancés le 19 déc., chiffres de `Database.cs` bêta 0.6 avec meutes) :
- XP de héros (`Game.XpNeed` = 25 x niv^1,6) : niv 5 = 476 XP cumulés, niv 7 = 1 244, niv 8 = 1 806, niv 10 = 3 343.
- Parcours type du chapitre 1 : niv 3 vers 5 min, niv 5 vers 15 min, niv 7 vers 35-40 min, **fin du chapitre au niv 7-8** (environ 50-60 min). Le Cerf (niv 6) arrive vers 40 min.
- Donc : **chapitre 1 = déblocages des niveaux 1 à 8**, le 2e ultime (niv 10) est la récompense du début du chapitre 2.

---

## 1. La barre de combat sur l'écran

But : le joueur doit sentir qu'il a **un kit à lui** — une attaque qu'il martèle, un moyen de bouger, deux outils, et un gros bouton doré qu'il garde pour le bon moment. Sans ajouter un seul bouton à l'écran actuel.

| Emplacement | Accepte | Place à l'écran (repère : centre de l'Attaque `a`, unités virtuelles 720 de haut) | Taille |
|---|---|---|---|
| Attaque de base | catégorie Attaque | inchangée : `a` = (bord droit - 108, bas - 132) | 136 |
| Mobilité | catégorie Mobilité | à la place d'Esquive : `a + (-141, +51)` ; pastilles de charges comme le Bond actuel | 84 |
| Compétence 1 | catégorie Compétence | `a + (-158, -64)` (place de l'actuel bouton 1) | 92 |
| Compétence 2 | catégorie Compétence | `a + (-85, -147)` (place de l'actuel bouton 2) | 92 |
| Ultime | catégorie Ultime | `a + (24, -168)` (place de l'actuel bouton 3) : contour doré, anneau de recharge doré, pulsation lente quand il est prêt | 92 |
| Passif | catégorie Passif | **pas de bouton** : petit texte au-dessus du héros quand il se déclenche (« Rage ! »), et visible dans le menu | — |

- Même nombre de boutons qu'aujourd'hui (Attaque + 4 ronds) : rien de plus à viser au pouce. L'Ultime est le plus loin du pouce : c'est voulu (bouton rare, pas d'appui par erreur).
- Clavier : Espace attaque, Maj mobilité, 1 et 2 compétences, 3 ultime.
- **Avant le niveau 5** (pas encore d'ultime), l'emplacement doré accepte une compétence normale (contour gris). Ainsi les classes qui ont 3 compétences aujourd'hui gardent leurs 3 boutons jusqu'au niv 5. Au premier ultime débloqué, il prend la place automatiquement ; la compétence qui y était retourne dans la liste (message, voir §5).
- Un emplacement vide (ex. Voleur niv 1 : une seule compétence) n'est pas dessiné.

## 2. Règles communes

### Catégories
- **Attaque de base** : 0 PM, pas de recharge (cadence = intervalle d'attaque de la classe). **Chaque coup qui touche rend des PM** (2 ou 3 selon le choix). C'est le moteur : on frappe pour pouvoir lancer ses compétences.
- **Mobilité** : peu ou pas de PM, recharge courte ou charges. Sert à entrer, sortir, traverser une meute.
- **Compétence** : coût en PM, recharge de 4 à 16 s.
- **Ultime** : **0 PM**, recharge de 70 à 90 s, **réduite de 1 s par ennemi tué par le groupe**. Contre un boss (aucun « tué »), on l'a 1 à 2 fois par combat.
- **Passif** : toujours actif, monte de niveau quand il se déclenche.

### Économie de PM (simulation au niv 5, 2 compétences lancées dès qu'elles sont prêtes)
| Classe | PM max | Dépense PM/s | Rendu PM/s (régén 1,2 %/s + coups de base) | Couvert | Tenue à plein régime |
|---|---|---|---|---|---|
| Barbare (Taille +3) | 42 | 2,77 | 1,76 | 64 % | 42 s |
| Templier | 56 | 2,00 | 1,44 | 72 % | 99 s |
| Voleur | 47 | 3,08 | 1,76 | 57 % | 36 s |
| Chasseur | 56 | 2,75 | 1,44 | 52 % | 43 s |
| Prêtre | 98 | 3,14 | 1,82 | 58 % | 74 s |
| Archimage | 112 | 3,81 | 1,99 | 52 % | 62 s |

Lecture : une meute (15-20 s) se fait sans jamais manquer de PM ; un boss de 60-90 s oblige à alterner attaque de base et compétences, ou à boire une potion de mana. Sans PM rendus par l'attaque de base (règle actuelle), le Barbare tient 18 s : trop court.

### Valeur des ultimes (héros niv 6 + Arme de Veilleur)
Un ultime vaut environ **5 à 6 % des PV d'un boss réglé à 75 s**, et efface une meute de 3 monstres d'un coup. Sur un combat de boss : 3 héros x 1-2 ultimes = 20 à 30 % des PV du boss. Assez pour être le moment fort, pas assez pour remplacer le combat.

> **Alerte à transmettre au combat-designer** : avec les chiffres actuels, un groupe niv 6 fait environ 100 dégâts/s ; le Cerf (520 PV) tombe en **5 s**. Pour 75 s, il lui faudrait environ **7 000 PV** (ou baisser les dégâts des héros). Sans ce réglage, l'ultime n'a pas de « bon moment » contre le boss.

## 3. Les compétences des 6 classes

Lecture des colonnes : **Niv** = niveau du héros qui la débloque. **Puiss.** = dégâts en x attaque. **PM / Rech.** = coût et recharge (s). **Zone** en cases. **Type** : `existant` = un `SkillKind` qui existe déjà, `nouveau` = à coder. Les paliers **P5** et **P10** sont les effets ajoutés quand la compétence atteint le niveau 5 et 10 (§4).

Ce qui existe garde son `id` (sauvegardes). Chiffres des compétences existantes inchangés sauf mention.

Calendrier commun (chaque niveau du chapitre 1 apporte quelque chose) :
niv 1 kit de départ · niv 2 1re nouveauté · niv 3 2e attaque de base · niv 4 2e mobilité · **niv 5 1er ultime (avant le Cerf)** · niv 6 et 7 nouveautés · niv 8 dernière du chapitre 1 · niv 10 2e ultime (chapitre 2).

La mobilité **Esquive** (`esquive`) est commune aux 6 classes, débloquée au niv 1 : roulade de 0,2 s, invulnérable, recharge 1,6 s, 0 PM (réglages actuels `Actor.Dodge`). P5 : 2 charges. P10 : +30 % de vitesse pendant 1 s après la roulade.

### 3.1 Barbare — encaisse et frappe dans la masse

| Cat. | id | Nom | Niv | Effet et chiffres | Le bon choix quand… | Type | P5 / P10 |
|---|---|---|---|---|---|---|---|
| Attaque | `taille` | Taille | 1 | 1,0x, **+3 PM** par coup qui touche | combat long, on veut lancer beaucoup de compétences | existant (attaque actuelle) | P5 : 1 coup sur 3 frappe en arc (toutes les cibles à 1,4 case devant) · P10 : +1 PM par coup |
| Attaque | `fracas` | Fracas | 3 | 1,35x en arc de 120° (1,6 case), cadence x1,35 plus lente, +2 PM | meutes collées au héros | nouveau (arc) | P5 : ralentit 30 % 1 s · P10 : 15 % de chances d'étourdir 0,6 s |
| Mobilité | `bond` | Bond | 1 | réglages actuels : 3 charges (1 toutes les 2,5 s), 3,5 cases, atterrissage 0,8x zone 1,6, ralentit 2 s | partout : entrer dans la meute, aller plus vite | existant (`Leap`) | P5 : l'atterrissage étourdit 0,5 s · P10 : 4 charges |
| Mobilité | `esquive` | Esquive | 1 | commune (ci-dessus) | boss : passer à travers le piétinement | existant | voir ci-dessus |
| Mobilité | `percee` | Percée | 4 | course de 6 cases en 0,3 s ; 1,2x et renverse tout ce qu'elle traverse, +2 PM par ennemi traversé ; 0 PM, rech. 7 | sortir d'un encerclement en faisant mal | nouveau (course en ligne) | P5 : ennemis traversés étourdis 0,8 s · P10 : 2 charges |
| Compétence | `tourbillon` | Tourbillon | 1 | réglages actuels (toupie 0,9 s, 3 coups de 0,6 x 1,4, rayon 1,4) ; 8 PM, rech. 5 | au milieu d'une meute | existant (`Whirl`) | P5 : 4 coups au lieu de 3 · P10 : aspire les ennemis à 3 cases vers le héros au début |
| Compétence | `cri_guerre` | Cri de guerre | 1 | +25 % d'attaque au groupe 10 s ; 10 PM, rech. 18 | ouverture d'un boss, gros paquet de monstres | existant | P5 : les ennemis à 3 cases reculent et leur attaque annoncée est annulée · P10 : +15 % de vitesse de déplacement au groupe pendant la durée |
| Compétence | `entaille` | Entaille | 2 | 1 cible 1,8x + saignement 0,2x/s pendant 5 s (2,8x au total) ; portée 1,5 ; 7 PM, rech. 6 | une cible solide : le Cerf, un futur chef de meute | nouveau (dégâts sur la durée) | P5 : le saignement se propage à 1 voisin · P10 : si la cible meurt en saignant, +5 PM |
| Compétence | `onde_choc` | Onde de choc | 6 | cône 90° de 4 cases, 1,5x, repousse de 2 cases, **annule les attaques annoncées** des monstres normaux (boss : ralenti 50 % 2 s) ; 10 PM, rech. 9 | une meute fonce sur le Prêtre | nouveau (cône) | P5 : repousse de 3 cases + ralentit 1,5 s · P10 : 2e onde 0,5 s plus tard (0,8x) |
| Ultime | `colosse` | Colosse | 5 | 12 s : +50 % dégâts, +25 % vitesse d'attaque, insensible aux étourdissements et au recul, chaque coup rend 1,5 % des PV max ; rech. 75 | boss, ou meute avec Fracas ou Tourbillon | nouveau (bonus sur soi) | P5 : dure 15 s · P10 : au lancement, onde 2,0x rayon 2,5 qui étourdit 1 s |
| Ultime | `faille` | Faille | 10 | saut sur place, impact rayon 3,5 : 8x + étourdit 2 s ; rech. 70 | grosse meute, ou couper une attaque du boss | nouveau (impact de zone) | P5 : la faille reste 4 s (0,5x/s) · P10 : rech. 55 |
| Passif | `rage` | Rage | 1 | sous 50 % des PV : +15 % dégâts (+2 %/niv) | combattre au contact sans reculer | existant (formule changée) | P5 : seuil 60 % · P10 : sous le seuil, +15 % de vitesse d'attaque |
| Passif | `cuir_epais` | Cuir épais | 7 | -8 % de dégâts subis (+1 %/niv) | quand le Barbare tient le rôle de tank | nouveau | P5 : chaque coup reçu rend 1 PM · P10 : insensible au recul |

Niv 8 : rien de neuf pour le Barbare (il a déjà sa mobilité de classe dès le niv 1 avec le Bond).

### 3.2 Templier — protège le groupe

| Cat. | id | Nom | Niv | Effet et chiffres | Le bon choix quand… | Type | P5 / P10 |
|---|---|---|---|---|---|---|---|
| Attaque | `coup_ecu` | Coup d'écu | 1 | 1,0x, +2 PM | par défaut | existant | P5 : 1 coup sur 4 étourdit 0,5 s · P10 : +1 PM |
| Attaque | `masse_veille` | Masse de veille | 3 | 0,9x, +1 PM, soigne l'allié le plus blessé de 15 % des dégâts faits (au moins 2 PV) | groupe sans Prêtre | nouveau (coup qui soigne) | P5 : 25 % · P10 : soigne aussi le Templier |
| Mobilité | `esquive` | Esquive | 1 | commune | | existant | |
| Mobilité | `elan_rempart` | Élan du rempart | 4 | fonce 5 cases vers un allié (lui donne un bouclier de 10 % des PV max du Templier, 4 s) ou vers un ennemi (1,0x + provoque 3 s) ; 4 PM, rech. 8 | aller sauver le Prêtre ou l'Archimage | nouveau (course vers une cible) | P5 : bouclier 15 % · P10 : 2 charges |
| Mobilité | `pas_sacre` | Pas sacré | 8 | glissade de 3 cases, laisse une trace de lumière 3 s qui ralentit de 40 % ; 2 charges (1 toutes les 5 s), 0 PM | faire barrage entre la meute et le groupe | nouveau | P5 : la trace dure 5 s · P10 : la trace soigne les alliés (2 % PV max/s) |
| Compétence | `coup_justice` | Coup de justice | 1 | actuel : 1,8x + étourdit 1,5 s ; 8 PM, rech. 6 | couper l'élan d'un monstre dangereux | existant | P5 : étourdit aussi les ennemis à 1,5 case (0,8 s) · P10 : +6 PM si la cible préparait une attaque |
| Compétence | `provocation` | Provocation | 1 | actuel : force les ennemis à 4 cases à l'attaquer 5 s ; 8 PM, rech. 12 | une meute s'en prend aux fragiles | existant | P5 : -20 % de dégâts subis pendant la durée · P10 : rayon 6 |
| Compétence | `priere_lumiere` | Prière de lumière | 1 | actuel : soigne l'allié le plus blessé ; 12 PM, rech. 9 | pas de Prêtre dans le groupe | existant | P5 : soigne aussi un 2e allié (50 %) · P10 : retire étourdissement et ralentissement |
| Compétence | `tenir_bon` | Tenir bon | 6 | 6 s : -40 % de dégâts subis, renvoie 30 % des dégâts reçus au contact ; 10 PM, rech. 16 | encaisser le piétinement et la charge du Cerf | nouveau (bonus sur soi) | P5 : -50 % · P10 : les alliés à 3 cases ont -20 % |
| Ultime | `rempart_lumiere` | Rempart de lumière | 5 | dôme de 3 cases autour du Templier, 8 s : alliés dedans -50 % de dégâts et soignés de 2 % PV max/s ; ennemis dedans ralentis de 30 % ; rech. 80 | phase 2 du boss, groupe débordé | nouveau (zone posée) | P5 : 10 s · P10 : au lancement, provoque tous les ennemis du dôme |
| Ultime | `sentence` | Sentence de lumière | 10 | marteau de lumière : 6x sur la cible + 3x rayon 2,5, étourdit 2,5 s ; rech. 70 | ouvrir une fenêtre sur un boss | nouveau (impact de zone) | P5 : soigne le groupe de 10 % des dégâts faits · P10 : rech. 55 |
| Passif | `aura_garde` | Aura de garde | 2 | alliés à 4 cases : -6 % de dégâts subis (+1 %/niv) | toujours utile en groupe serré | nouveau | P5 : +10 % de PV max au Templier · P10 : rayon 6 |
| Passif | `foi_tenace` | Foi tenace | 7 | sous 30 % des PV, soin immédiat de 25 % des PV max (une fois toutes les 60 s) (+1,5 %/niv) | jouer le Templier seul en tête | nouveau | P5 : retire les effets négatifs au déclenchement · P10 : une fois toutes les 45 s |

### 3.3 Voleur — gros dégâts sur une cible

| Cat. | id | Nom | Niv | Effet et chiffres | Le bon choix quand… | Type | P5 / P10 |
|---|---|---|---|---|---|---|---|
| Attaque | `lames_jumelles` | Lames jumelles | 1 | 1,0x (cadence rapide 0,7 s), +2 PM | par défaut | existant | P5 : 10 % de chances de frapper 2 fois · P10 : +1 PM |
| Attaque | `lame_poison` | Lame empoisonnée | 3 | 0,85x + poison 0,1x/s pendant 4 s, cumulable 3 fois ; +2 PM | frapper puis s'écarter (le poison continue) | nouveau (dégâts sur la durée) | P5 : le poison ralentit de 15 % · P10 : cumulable 5 fois |
| Mobilité | `pas_ombre` | Pas de l'ombre | 1 | **passe en mobilité** : surgit dans le dos de la cible (6 cases), 1,5x, le coup suivant est critique ; sans cible, saut de 4 cases vers la manette ; **5 PM, rech. 6** (avant 9 PM, rech. 8) | engager une cible précise | existant (`Dash`) | P5 : 2 charges · P10 : les monstres perdent la cible 1,5 s |
| Mobilité | `esquive` | Esquive | 1 | commune | | existant | |
| Mobilité | `nuage_suie` | Nuage de suie | 4 | saut en arrière de 4 cases, laisse un nuage (rayon 2, 4 s) : les ennemis dedans ratent 50 % de leurs coups ; 6 PM, rech. 10 | décrocher quand la meute encercle | nouveau | P5 : le nuage ralentit de 30 % · P10 : 2 charges |
| Compétence | `double_frappe` | Double frappe | 1 | actuel : 2,2x ; 7 PM, rech. 4 | cible unique | existant | P5 : 3e coup à 0,6x · P10 : un critique remet la recharge à zéro (1 fois / 8 s) |
| Compétence | `gerbe_dagues` | Gerbe de dagues | 2 | 5 dagues en cône de 60°, portée 5, 0,9x chacune (1 dague par cible) ; 8 PM, rech. 6 | le Voleur face à une meute | nouveau (cône) | P5 : 7 dagues · P10 : les dagues traversent |
| Compétence | `coup_fatal` | Coup fatal | 6 | 2,5x ; x2 si la cible a moins de 30 % de PV ; 12 PM, rech. 12 | finir un boss ou un gros monstre | existant (`MeleeSingle` + condition) | P5 : si la cible meurt, recharge remise à zéro · P10 : seuil 40 % |
| Compétence | `ronde_acier` | Ronde d'acier | 8 | 2 s : 6 coups de 0,5x autour de soi (rayon 1,5), 30 % d'esquive pendant | encerclé sans issue | nouveau | P5 : 8 coups · P10 : on peut se déplacer pendant |
| Ultime | `mille_entailles` | Mille entailles | 5 | 3 s intouchable : 6 frappes de 1,2x, **toutes critiques**, réparties sur les ennemis à 6 cases (la cible d'abord) ; rech. 70 | boss seul (tout sur lui) ou meute (tout le monde y passe) | nouveau | P5 : 8 frappes · P10 : rech. 55 |
| Ultime | `voile_nuit` | Voile de nuit | 10 | 10 s : tous les coups sont critiques, +30 % de vitesse d'attaque ; les monstres perdent la cible au lancement ; rech. 75 | long combat de boss | nouveau (bonus sur soi) | P5 : 12 s · P10 : chaque critique rend 1 % des PV max |
| Passif | `coups_critiques` | Coups critiques | 1 | +8 % de critique (+1 %/niv) | par défaut | existant (formule changée) | P5 : chaque critique rend 1 PM · P10 : critique x2,0 au lieu de x1,8 |
| Passif | `opportuniste` | Opportuniste | 7 | +20 % de dégâts contre un ennemi qui attaque un autre héros (+2 %/niv) | quand le Templier ou le Barbare tient les monstres | nouveau | P5 : +10 % de vitesse de déplacement · P10 : marche aussi sur les ennemis étourdis ou ralentis |

### 3.4 Chasseur de l'ombre — distance, affaiblit

| Cat. | id | Nom | Niv | Effet et chiffres | Le bon choix quand… | Type | P5 / P10 |
|---|---|---|---|---|---|---|---|
| Attaque | `carreau` | Carreau | 1 | tir 1,0x, +2 PM | par défaut | existant | P5 : 1 tir sur 4 traverse · P10 : +1 PM |
| Attaque | `tir_eventail` | Tir en éventail | 3 | 3 carreaux en éventail de 30°, 0,5x chacun (1,5x si tout touche la même cible proche), cadence x1,2 plus lente, +2 PM | meutes à distance | nouveau | P5 : 4 carreaux · P10 : ralentit 20 % 1 s |
| Mobilité | `esquive` | Esquive | 1 | commune | | existant | |
| Mobilité | `repli` | Repli | 4 | saut de 4 cases à l'opposé de la cible ; le tir suivant fait +50 % ; 2 charges (1 toutes les 5 s), 0 PM | un loup arrive au contact | nouveau (saut dirigé) | P5 : laisse une mine 1,0x à l'endroit quitté · P10 : 3 charges |
| Mobilité | `grappin` | Grappin | 8 | se tire jusqu'à un point à 6 cases ; sur un ennemi, atterrit à côté et l'étourdit 0,5 s ; rech. 9, 0 PM | traverser vite une zone, rejoindre le groupe | nouveau | P5 : étourdit 1 s · P10 : 2 charges |
| Compétence | `tir_perforant` | Tir perforant | 1 | actuel : 1,6x, blesse aussi les voisins (rayon 1) ; 7 PM, rech. 4 | par défaut | existant | P5 : traverse toute la ligne · P10 : ralentit 40 % 1,5 s |
| Compétence | `faiblesse` | Faiblesse exposée | 1 | actuel : +30 % de dégâts subis 8 s ; 9 PM, rech. 12 | boss : tout le groupe en profite | existant | P5 : touche aussi 2 voisins (rayon 2) · P10 : +40 % |
| Compétence | `piege` | Piège | 1 | actuel : 1,6x rayon 1,8, étourdit 1,5 s ; 10 PM, rech. 10 | préparer l'arrivée d'une meute | existant | P5 : 2 pièges posés en même temps · P10 : attire les ennemis à 3 cases avant d'exploser |
| Compétence | `volee` | Volée de carreaux | 6 | zone rayon 2,5 à 7 cases, 5 vagues de 0,5x en 2 s (2,5x), ralentit 30 % ; 12 PM, rech. 10 | une meute groupée par le Templier | existant (`AreaAtTarget` répété) | P5 : 7 vagues · P10 : rayon 3,5 |
| Ultime | `tir_lanterne` | Tir de lanterne | 5 | charge 0,8 s puis rayon en ligne (12 cases, 1 de large) : 9x à la 1re cible, 5x aux suivantes, repousse 1,5 case ; rech. 70 | meute alignée dans un couloir, ouverture du boss | nouveau (tir en ligne) | P5 : 2 de large · P10 : rech. 55 |
| Ultime | `champ_pieges` | Champ de pièges | 10 | 6 pièges en cercle (3 cases) autour de soi, 2,5x rayon 1,5, étourdit 1,5 s, durent 20 s ; rech. 75 | défendre une position, protéger les fragiles | existant (`Trap` x6) | P5 : 8 pièges · P10 : rech. 60 |
| Passif | `oeil_percant` | Œil perçant | 2 | +8 % de dégâts sur les cibles à plus de 4 cases (+1 %/niv) | jouer loin | nouveau | P5 : +1 case de portée · P10 : +10 % de critique au-delà de 4 cases |
| Passif | `marque_proie` | Marque de proie | 7 | le dernier ennemi touché par une compétence du Chasseur subit +8 % des dégâts du groupe pendant 4 s (+1 %/niv) | boss, jeu en groupe | nouveau | P5 : 6 s · P10 : marque 2 ennemis |

### 3.5 Prêtre — soins et bénédictions

| Cat. | id | Nom | Niv | Effet et chiffres | Le bon choix quand… | Type | P5 / P10 |
|---|---|---|---|---|---|---|---|
| Attaque | `trait_lumineux` | Trait lumineux | 1 | tir 1,0x, +2 PM | par défaut | existant | P5 : chaque tir soigne l'allié le plus blessé de 20 % des dégâts · P10 : +1 PM |
| Attaque | `echo_sacre` | Écho sacré | 3 | tir 0,8x qui rebondit sur 2 autres ennemis à 3 cases (0,5x) ; +2 PM | meutes | nouveau (rebond) | P5 : 3 rebonds · P10 : chaque rebond rend 1 PM |
| Mobilité | `esquive` | Esquive | 1 | commune | | existant | |
| Mobilité | `pas_lumiere` | Pas de lumière | 4 | téléportation de 4 cases vers la manette ; laisse un cercle (rayon 1,5, 3 s) qui soigne de 3 % PV max/s ; 6 PM, rech. 8 | fuir sans abandonner le groupe | nouveau (téléportation) | P5 : 2 charges · P10 : retire le ralentissement au départ |
| Mobilité | `envol` | Envol | 8 | glissade de 6 cases ; les alliés traversés gagnent +30 % de vitesse 3 s ; rech. 10, 0 PM | regrouper le groupe, traverser une zone | nouveau | P5 : +30 % de vitesse d'attaque aussi · P10 : rech. 6 |
| Compétence | `soin` | Soin | 1 | actuel ; 10 PM, rech. 5 | toujours | existant | P5 : coûte 7 PM · P10 : soigne 2 alliés |
| Compétence | `benediction` | Bénédiction | 1 | actuel : +20 % de critique au groupe 15 s ; 12 PM, rech. 20 | boss | existant | P5 : +10 % de dégâts en plus · P10 : dure 20 s |
| Compétence | `lumiere_sacree` | Lumière sacrée | 1 | actuel : 1,6x ; 8 PM, rech. 5 | le groupe va bien, on aide à frapper | existant | P5 : traverse, touche 2 ennemis en ligne · P10 : soigne l'allié le plus blessé de 30 % des dégâts |
| Compétence | `sanctuaire` | Sanctuaire de brume | 2 | zone rayon 2,5 posée sous le Prêtre, 6 s : soigne (6 + 0,5 x ATQ) PV/s chaque allié dedans ; 16 PM, rech. 14 | meute : tout le monde prend en même temps | nouveau (zone de soin) | P5 : ralentit aussi les ennemis dedans de 30 % · P10 : la zone suit le Prêtre |
| Ultime | `aube` | Aube | 5 | soigne tout le groupe à 100 %, retire étourdissement et ralentissement, **relève un héros tombé** avec 40 % de ses PV ; rech. 90 | le combat de boss tourne mal | nouveau | P5 : +5 s de -30 % de dégâts subis pour le groupe · P10 : rech. 70 |
| Ultime | `colonne_aurore` | Colonne d'aurore | 10 | colonne de lumière (rayon 2) sur la cible pendant 3 s : 1,5x toutes les 0,5 s (9x), les ennemis dedans ratent 50 % de leurs coups ; rech. 75 | Prêtre en appui offensif | nouveau | P5 : rayon 3 · P10 : la colonne suit la cible |
| Passif | `ferveur` | Ferveur | 6 | les soins en trop deviennent un bouclier (jusqu'à 10 % des PV max, +1 %/niv) | groupe qui encaisse beaucoup | nouveau | P5 : le bouclier dure 8 s au lieu de 5 · P10 : jusqu'à 25 % |
| Passif | `source_vive` | Source vive | 7 | +15 % de régénération de PM pour tout le groupe (+2 %/niv) | combats longs, boss | nouveau | P5 : +5 PM à chaque héros quand un ultime est lancé · P10 : +35 % |

### 3.6 Archimage — magie de zone

| Cat. | id | Nom | Niv | Effet et chiffres | Le bon choix quand… | Type | P5 / P10 |
|---|---|---|---|---|---|---|---|
| Attaque | `etincelle` | Étincelle | 1 | tir 1,0x, +2 PM | par défaut | existant | P5 : 15 % de chances de brûler (0,3x sur 3 s) · P10 : +1 PM |
| Attaque | `aiguille_givre` | Aiguille de givre | 3 | tir 0,85x, ralentit 25 % 1,5 s ; +2 PM | garder les monstres à distance | existant (`Projectile` + ralenti) | P5 : 3 tirs sur la même cible la gèlent 1 s · P10 : traverse |
| Mobilité | `esquive` | Esquive | 1 | commune | | existant | |
| Mobilité | `translation` | Translation | 4 | téléportation de 5 cases vers la manette ; 2 charges (1 toutes les 6 s), 5 PM | se replacer loin de la meute | nouveau (téléportation) | P5 : laisse une image qui attire les monstres 2 s · P10 : 3 charges |
| Mobilité | `ruee_flammes` | Ruée de flammes | 8 | course de 5 cases qui laisse une traînée de feu 3 s (0,4x/s) ; 6 PM, rech. 8 | traverser une meute en la brûlant | nouveau | P5 : traînée 5 s · P10 : 2 charges |
| Compétence | `boule_feu` | Boule de feu | 1 | actuel : 1,8x, explose rayon 1,5 ; 9 PM, rech. 4 | par défaut | existant | P5 : sol brûlant 2 s (0,3x/s) · P10 : rayon 2,2 |
| Compétence | `pluie_givre` | Pluie de givre | 1 | actuel : 1,2x rayon 2,2, ralentit 3 s ; 14 PM, rech. 9 | meute qui arrive | existant | P5 : gèle 1 s les ennemis touchés 2 fois de suite · P10 : rayon 3 |
| Compétence | `bouclier_mana` | Bouclier de mana | 1 | actuel ; 12 PM, rech. 14 | l'Archimage est visé | existant | P5 : quand il casse, onde 1,0x rayon 2 qui repousse · P10 : protège aussi l'allié le plus proche (50 %) |
| Compétence | `arc_foudre` | Arc foudroyant | 2 | éclair qui saute sur 4 ennemis à 3 cases les uns des autres (1,4x, -15 % à chaque saut) ; portée 6 ; 10 PM, rech. 6 | meute éparpillée | nouveau (rebond) | P5 : 6 sauts · P10 : étourdit 0,3 s |
| Ultime | `chute_etoile` | Chute d'étoile | 5 | annonce 1 s (cercle au sol), impact rayon 3,5 : 10x, puis sol brûlant 4 s (0,5x/s) ; rech. 75 | grosse meute, ouverture du boss | existant (`AreaAtTarget` + délai) | P5 : rayon 4,5 · P10 : rech. 60 |
| Ultime | `tempete_givre` | Tempête de givre | 10 | 6 s autour de soi (rayon 4) : 1,0x/s, ralentit 60 %, gèle 1,5 s à la fin ; rech. 80 | tenir une position encerclé | nouveau | P5 : 8 s · P10 : la tempête suit l'Archimage |
| Passif | `alternance` | Alternance | 6 | lancer un sort d'un autre élément que le précédent (feu / givre / foudre) : +15 % de dégâts (+1,5 %/niv) | varier ses sorts | nouveau | P5 : +3 PM au déclenchement · P10 : +30 % |
| Passif | `concentration` | Concentration | 7 | 1,5 s sans être touché : le sort suivant fait +25 % (+2 %/niv) | quand le Templier protège bien | nouveau | P5 : 1 s suffit · P10 : le sort suivant ne coûte pas de PM |

### Barres de départ (et « Barre conseillée »)
| Classe | Attaque | Mobilité | Comp. 1 | Comp. 2 | Doré (avant niv 5 : 3e comp.) | Passif |
|---|---|---|---|---|---|---|
| Barbare | taille | bond | tourbillon | cri_guerre | vide puis colosse | rage |
| Templier | coup_ecu | esquive | coup_justice | provocation | priere_lumiere puis rempart_lumiere | vide puis aura_garde (niv 2) |
| Voleur | lames_jumelles | pas_ombre | double_frappe | vide puis gerbe_dagues (niv 2) | vide puis mille_entailles | coups_critiques |
| Chasseur | carreau | esquive | tir_perforant | piege | faiblesse puis tir_lanterne | vide puis oeil_percant (niv 2) |
| Prêtre | trait_lumineux | esquive | soin | lumiere_sacree | benediction puis aube | vide puis ferveur (niv 6) |
| Archimage | etincelle | esquive | boule_feu | pluie_givre | bouclier_mana puis chute_etoile | vide puis alternance (niv 6) |

Une compétence débloquée va **toute seule dans un emplacement vide** de sa catégorie. Sinon elle attend dans la liste.

## 4. Progression à l'usage

But : « j'ai tellement utilisé mon Tourbillon qu'il est devenu monstrueux ». Le joueur voit sa compétence préférée grandir, et un nouvel effet arrive aux niveaux 5 et 10.

### XP gagnée par la compétence
| Ce qui se passe | XP |
|---|---|
| Attaque de base : un coup qui touche | 1 |
| Compétence : une utilisation qui touche au moins un ennemi | = sa recharge en secondes (au moins 4) |
| … qui touche plusieurs ennemis | +20 % par ennemi en plus, au plus +60 % (4 ennemis) |
| Soin : une utilisation qui rend au moins 1 PV | = sa recharge (au moins 4) |
| Bonus, provocation, bouclier : lancé avec un ennemi à moins de 8 cases | = sa recharge (au moins 4) |
| Ultime : une utilisation qui touche, soigne ou relève | 45 (bonus de plusieurs ennemis compris) |
| Mobilité : une utilisation « utile » (touche un ennemi, évite un coup, ou se termine à moins de 3 cases d'un ennemi) | 3 |
| Passif : à chaque déclenchement (un coup sous le seuil de Rage, un critique, un coup reçu dans l'aura…) | 1 |

Pourquoi « XP = recharge » : une compétence à 5 s et une à 12 s montent à la même vitesse si on les utilise autant. Aucune ne monte en se déplaçant au village (XP seulement si l'action est utile en combat).

### Paliers (XP pour passer au niveau suivant)
| Niveau | 1→2 | 2→3 | 3→4 | 4→5 | 5→6 | 6→7 | 7→8 | 8→9 | 9→10 |
|---|---|---|---|---|---|---|---|---|---|
| XP | 90 | 220 | 380 | 560 | 760 | 980 | 1 220 | 1 480 | 1 760 |
| Cumul | 90 | 310 | 690 | **1 250** | 2 010 | 2 990 | 4 210 | 5 690 | **7 450** |

### Ce que donne chaque niveau
- **Dégâts et soins : +5 % par niveau** (niv 10 = +45 %). Pour un bonus, un bouclier ou une provocation : +5 % de l'effet principal par niveau.
- **Recharge : -2 % par niveau** (niv 10 = -18 %). Attaque de base : pas de recharge, seulement les dégâts.
- Coût en PM : inchangé.
- **Niveau 5 et niveau 10** : l'effet « P5 » puis « P10 » du tableau s'ajoute (comme une variante qui se débloque toute seule).
- Gain réel de dégâts par seconde : niv 3 x1,15 · niv 5 **x1,30** · niv 7 x1,48 · niv 10 **x1,77**, plus l'effet des paliers.

### Vitesse simulée (moitié du temps de jeu en combat)
| Compétence | Utilisée souvent (70 % des fois où elle est prête) | Utilisée de temps en temps (40 %) |
|---|---|---|
| Attaque de base | niv 3 à 30 min, **niv 5 en 1 h**, niv 10 en 6 h | niv 5 en 1 h 45 |
| Compétence à 5 s (en meute) | niv 4 à 30 min, **niv 5 en 50 min**, niv 10 en 5 h | niv 5 en 1 h 30 |
| Compétence à 12 s | **niv 5 en 1 h**, niv 10 en 6 h | niv 5 en 1 h 45 |
| Ultime | niv 5 en 1 h, niv 10 en 5 h | niv 5 en 1 h 45 |
| Bond | niv 5 en 1 h 20 | niv 5 en 2 h 30 |

Le 1er niveau (90 XP) tombe en 3 à 4 minutes de combat : le joueur découvre la règle tout de suite. À la fin du chapitre 1, ses 2 ou 3 compétences préférées sont niv 4-5 et il voit son 1er palier.

### Passifs : gain par niveau
Chaque passif a sa propre valeur par niveau (indiquée dans les tableaux, ex. Rage +2 %/niv). Rage et Coups critiques changent de formule :
- `rage` : avant 1,1 + 0,05 x niv (max niv 5) → maintenant **+15 % + 2 % par niveau au-dessus de 1** (niv 10 = +33 %).
- `coups_critiques` : avant 0,07 + 0,03 x niv → maintenant **+8 % + 1 % par niveau au-dessus de 1** (niv 10 = +17 %).

### Compagnons
Les compagnons gagnent l'XP de compétence **de la même façon**, quand leur IA lance la compétence. Un héros tombé ne gagne rien.

### Cas limites
- Niveau 10 : la barre affiche « Max », l'XP n'est plus comptée.
- Une compétence non équipée ne gagne rien (elle ne peut pas être lancée).
- Bonus de plusieurs ennemis : on compte les ennemis différents touchés par une même utilisation (Tourbillon : par activation, pas par coup ; Volée : par lancement).
- Ultime et monstres qui réapparaissent (25 s) : la réduction de 1 s par ennemi tué permet de « farmer » un peu l'ultime. Acceptable (le joueur joue, il ne triche pas).
- Mercenaire de l'auberge : il arrive avec ses compétences au niveau min(5, 1 + niveau du héros / 3) pour ne pas être en retard.

## 5. Le menu Compétences

### Ouverture
- C'est l'onglet **« Compétences »** qui existe déjà dans le Menu (`Hud.DrawSkills`), refait. Pas de nouveau bouton sur l'écran de jeu.
- Le bouton **Menu** clignote quand un héros a une compétence débloquée pas encore vue (comme aujourd'hui avec les points de compétence). L'onglet du héros affiche « Barbare (nouveau) ».
- Le jeu est en pause dans le menu (comme aujourd'hui).

### Écran (horizontal, 1280 x 720 virtuel ; mêmes proportions de 960 à 1560 de large)
En haut : les onglets du menu et les onglets des 3 héros (existants).

```
┌──────────── Ta barre ───────────┬─────── Liste : Compétences ───────────┬──────────── Fiche ─────────────┐
│ [●] Attaque    Taille     niv 4 │  [●] Tourbillon    niv 3  ÉQUIPÉE       │ TOURBILLON          niv 3 / 10 │
│ [●] Mobilité   Bond       niv 2 │  [●] Entaille      niv 1  ÉQUIPÉE       │ ▮▮▮▮▮▮▱▱▱  250 / 380 XP        │
│ [●] Comp. 1    Tourbillon niv 3 │  [●] Cri de guerre niv 2                │ 3 coups de 0,6 x 1,54 ATQ…     │
│ [●] Comp. 2    Entaille   niv 1 │  [x] (gris) Onde de choc, niveau 6 requis│ 8 PM · recharge 4,8 s         │
│ [◆] Ultime     Colosse    niv 1 │                                         │ Niveau suivant : +5 % dégâts,  │
│ [○] Passif     Rage       niv 2 │                                         │ -2 % recharge                  │
│                                 │                                         │ Niv 5 : 4 coups au lieu de 3   │
│ [ Barre conseillée ]            │                                         │ Niv 10 : aspire les ennemis    │
│                                 │                                         │ [ ÉQUIPER ]   [ IA : Normal ]  │
└─────────────────────────────────┴─────────────────────────────────────────┴────────────────────────────────┘
```
- **Colonne gauche (environ 30 %)** : les 6 emplacements du héros, lignes de 76 de haut (icône ronde à la couleur de la classe, contour de la couleur de catégorie, nom, niveau). Toucher une ligne = choisir l'emplacement ; la liste du milieu montre alors sa catégorie. Bouton « Barre conseillée » en bas (remet la barre de départ à jour avec les compétences débloquées).
- **Colonne du milieu (environ 35 %)** : les compétences de la catégorie, cartes de 84 de haut, défilement au doigt (comme les autres listes). Équipée : badge « Équipée ». Bloquée : grisée avec cadenas et « Niveau 6 requis », mais le nom et une ligne de description restent lisibles (le joueur voit ce qui l'attend).
- **Colonne droite (environ 35 %)** : la fiche. Nom, catégorie, niveau / 10, barre d'XP chiffrée, effet **avec les vrais chiffres au niveau actuel**, coût et recharge, ce que donne le niveau suivant, les paliers 5 et 10 (gris tant que pas atteints, dorés une fois acquis). Gros boutons de 64 de haut : **Équiper** et **IA : Normal / Élevé / Off**.

### Équiper
- **Toucher puis toucher** : toucher un emplacement, toucher une compétence, toucher « Équiper ». Raccourci : toucher deux fois une carte l'équipe directement. **Pas de glisser-déposer** (au doigt, il se confond avec le défilement de la liste).
- Équiper une compétence déjà placée dans l'autre emplacement Compétence : les deux échangent leur place.
- Changer de barre est possible **à tout moment**. Si un monstre est à moins de 12 cases, la compétence qu'on vient d'équiper démarre **avec sa recharge pleine** (on ne peut pas relancer un ultime en le retirant puis le remettant). Au calme, elle est prête tout de suite.
- Un emplacement peut être laissé vide (bouton « Retirer » sur la fiche), sauf l'Attaque de base.

### Compagnons
- Même écran : on touche l'onglet du compagnon, on règle sa barre exactement de la même façon.
- L'IA n'utilise que la barre équipée. Le réglage **IA : Normal / Élevé / Off** se fait sur la fiche de chaque compétence équipée (il suit la compétence, pas l'emplacement).
- Règles d'IA pour les nouvelles catégories :
  - **Ultime**, Normal : contre un boss, ou quand 3 ennemis sont à moins de 4 cases ; les ultimes de soin (Aube) quand un allié est tombé ou sous 35 % des PV. Élevé : dès qu'un ennemi est à portée. Off : jamais.
  - **Mobilité**, Normal : seulement pour rejoindre le meneur s'il est à plus de 7 cases (les tireurs s'en servent aussi pour s'écarter d'un ennemi au contact). Élevé : aussi pour engager. Off : jamais.
  - **Attaque de base** : pas de réglage (toujours utilisée).

## 6. Notifications

Elles passent par la file de 3 messages existante (`hud.Toast`).
| Moment | Message | Habillage |
|---|---|---|
| Le héros monte de niveau et débloque une compétence | « Nouvelle compétence : Entaille » (compagnon : « Prêtre : nouvelle compétence Sanctuaire de brume ») | + clignotement du bouton Menu ; 1re fois seulement, astuce : « Équipe-la dans Menu > Compétences » |
| Un ultime se débloque et prend l'emplacement doré | « Ultime débloqué : Colosse ! » puis, si besoin, « Prière de lumière reste dans tes compétences (Menu) » | texte doré, 3 s |
| Une compétence monte de niveau | « Tourbillon passe niveau 3 » | petit texte au-dessus du héros « Tourbillon niv 3 » |
| Palier 5 ou 10 atteint | « Tourbillon niveau 5 : 4 coups au lieu de 3 ! » | texte doré, 3,5 s, anneau doré autour du héros |
| Ultime prêt | aucun message | le bouton doré pulse |

Anti-avalanche :
- Pendant un combat de boss, seuls les paliers 5 et 10 s'affichent ; les autres montées de niveau attendent la fin du combat.
- Plusieurs montées en moins de 2 s : un seul message (« Tourbillon niv 3 · Soin niv 4 »).
- Son : réutiliser `niveau` à 50 % du volume pour une montée de compétence. Un son propre (`comp_niveau`) pourra être commandé au sound-designer plus tard, avec chiffrage.

Textes de `Database` à changer : l'astuce `TipSkill` (« Point de compétence gagné : Menu > Compétences ») devient « Nouvelle compétence : Menu > Compétences » (et « Échap > Compétences » au clavier).

## 7. Sauvegarde

À ajouter dans `HeroSave` (tout est optionnel : un champ absent d'une ancienne sauvegarde vaut vide ou 0) :
```csharp
public int ver;                        // 2 = nouveau système (absent = ancienne sauvegarde)
public List<string> skIds = new List<string>();   // compétences avec niveau > 1 ou XP > 0
public List<int> skLv = new List<int>();          // même ordre que skIds
public List<int> skXp = new List<int>();          // XP dans le niveau en cours
public string[] bar;                   // 6 id : attaque, mobilité, comp 1, comp 2, doré, passif ("" = vide)
public List<string> aiIds = new List<string>();   // réglage IA par compétence (0 Normal, 1 Élevé, 2 Off)
public List<int> aiModes = new List<int>();
public List<string> skSeen = new List<string>();  // compétences débloquées déjà vues (clignotement du Menu)
```
Les recharges en cours ne sont pas sauvegardées (tout est prêt au chargement, comme aujourd'hui).

**Lecture d'une ancienne sauvegarde** (`ver` absent) :
1. `skillLv[i]` et `ai[i]` correspondent aux 3 compétences de l'ancien ordre de la classe. Cet ordre doit rester écrit quelque part dans `Database` (`ClassDef.legacy`), car la liste des compétences va changer :
   Barbare `tourbillon, cri_guerre, rage` · Templier `coup_justice, provocation, priere_lumiere` · Voleur `double_frappe, pas_ombre, coups_critiques` · Chasseur `tir_perforant, faiblesse, piege` · Prêtre `soin, benediction, lumiere_sacree` · Archimage `boule_feu, pluie_givre, bouclier_mana`.
2. Le niveau (1 à 5) est gardé, XP à 0.
3. Points non dépensés (`sp`) : chacun donne +1 niveau, à tour de rôle, aux compétences de la barre (comp 1, comp 2, doré, passif), sans dépasser 5.
4. La barre est la « Barre conseillée » au niveau du héros.
5. Les champs `sp`, `skillLv` et `ai` ne sont plus écrits ensuite.

Attention : un ancien niveau 5 valait +60 % (ancienne formule +15 %/niv) ; il vaut maintenant +20 % plus le palier 5. C'est une baisse voulue (l'ancienne valeur était trop forte) ; on est en bêta.

## 8. Ce qu'il faut ajouter dans `Database.cs`

- `public enum SkillCat { Attaque, Mobilite, Competence, Ultime, Passif }`.
- Dans `SkillDef` : `cat` (SkillCat), `unlock` (niveau du héros), `pmHit` (PM rendus par coup, attaques de base), `dot` et `dotTime` (dégâts sur la durée), `p5` et `p10` (textes des paliers ; leur effet est codé par `id` dans `Actor`, en testant le niveau de la compétence).
- Dans `ClassDef` : `skills` devient la liste complète de la classe (environ 13 compétences, l'Esquive commune comprise) ; `legacy` = les 3 anciens id dans l'ancien ordre ; `defaultBar` = les 6 id de départ ; `mobility` (ajouté pour le Bond) devient inutile : le Bond est une compétence de catégorie Mobilité comme les autres.
- Constantes : `SkillXpCost = { 90, 220, 380, 560, 760, 980, 1220, 1480, 1760 }`, `SkillDmgPerLv = 0.05f`, `SkillCdPerLv = 0.02f`, `MultiTargetXp = 0.2f` (max `0.6f`), `UltXp = 45`, `MobXp = 3`, `BaseXp = 1`, `UltKillCdr = 1f`, `SwapCdRange = 12f`.
- `Game.GainXp` : ne donne plus de point de compétence ; à la place, vérifie les déblocages du nouveau niveau.
- `Actor.UseSkill(i)` travaille aujourd'hui par numéro (0 à 2) : il faudra l'appeler par emplacement de la barre. `Game.Damage` lit `SkillLevel("rage")` et `Actor.Recompute` lit `SkillLevel("coups_critiques")` : nouvelles formules (§4).
- Nouveaux comportements à coder (`SkillKind`) : arc, cône, course en ligne, saut dirigé, téléportation, rebond, dégâts sur la durée, zone de soin, bonus sur soi, dôme, frappes multiples, relever un héros, tir en ligne, délai d'impact.

### Découpage conseillé
- **Lot 1** (le système) : barre à 6 emplacements, menu, XP de compétence et paliers, notifications, sauvegarde et lecture des anciennes. Contenu : toutes les compétences existantes, l'Esquive commune, une attaque de base par classe (l'attaque actuelle + PM rendus) et **le 1er ultime de chaque classe** (niv 5, pour le Cerf). Effets P5 des compétences existantes.
- **Lot 2** : les 2e attaques, les mobilités de classe, les nouvelles compétences et passifs du chapitre 1 (niv 2 à 8), et tous les P5.
- **Lot 3** (avec le chapitre 2) : les ultimes du niv 10 et les P10.

### Noms
Tous les nouveaux noms sont à nous. Trois noms existants (« Tourbillon », « Cri de guerre », « Bond ») sont des mots courants qu'on retrouve dans beaucoup de jeux ; leurs `id` restent, mais leur nom affiché peut changer sans casser les sauvegardes si Nicolas veut plus d'originalité (exemples : « Toupie d'acier », « Hurlement du clan », « Saut du loup »). « Pas de l'ombre » est dans le même cas.

## 9. Pour plus tard
- **Variantes à choisir** : aux niveaux 5 et 10, choisir entre 2 effets au lieu d'un effet fixe (et pouvoir changer au village).
- **Emblème d'éveil** (récompense du Cerf, sans effet aujourd'hui) : il pourrait débloquer la 1re variante à choisir, ou éveiller tout de suite le palier 5 d'une compétence. À décider avec le narrative-designer pour qu'il serve dès qu'on le reçoit.
- Objets qui changent une compétence (« Bottes du sauteur : Bond +1 charge »).
- 2e emplacement de passif au niv 15.
- « Mode libre » (mettre n'importe quelle compétence n'importe où), pour les joueurs confirmés.
- Combinaisons entre héros (une compétence qui fait plus mal sur un ennemi provoqué, gelé…), sons propres pour la montée de niveau et les ultimes.

## 10. À signaler au combat-designer (rythme des combats)
- L'attaque de base rend 2 ou 3 PM par coup : les compétences reviennent beaucoup plus souvent qu'aujourd'hui.
- Les ultimes (5 à 10x en zone) et la réduction de recharge par ennemi tué.
- Dégâts des compétences +5 %/niv et recharge -2 %/niv, jusqu'à x1,77 au niv 10.
- Nouvelles mobilités pour toutes les classes (avant : seulement Esquive et Bond).
- **Le Cerf meurt en 5 s contre un groupe niv 6** (520 PV) ; il en faudrait environ 7 000 pour 75 s.

## Décisions validées par Nicolas (19 déc. 2026)
- 2 compétences + 1 Ultime (5 boutons ronds).
- Ultime : temps de recharge (70-90 s), 1 s de moins par ennemi tué.
- Progression seulement à l'usage, anciens points convertis.
- L'attaque de base rend 2-3 PM par coup.
- Le jeu doit pouvoir sortir sur Steam à terme : tout reste original, et les commandes doivent marcher aussi au clavier/souris (et plus tard à la manette).

## Décisions proposées (archives)
1. **Combien de boutons ?** 2 compétences + 1 Ultime (5 boutons ronds comme aujourd'hui ; le bouton doré sert de 3e compétence jusqu'au niv 5), ou 3 compétences + 1 Ultime (un 6e bouton plus loin du pouce). **Recommandé : 2 + Ultime** : le choix dans le menu compte vraiment, et l'écran ne se charge pas.
2. **L'ultime se recharge comment ?** Gros temps de recharge (70-90 s) raccourci de 1 s par ennemi tué, ou une jauge qui se remplit en frappant. **Recommandé : le temps de recharge raccourci par les ennemis tués** : simple à lire, et les meutes le rechargent plus vite.
3. **On supprime les points de compétence ?** Tout monte à l'usage (les anciens points sont convertis), ou on garde aussi des points. **Recommandé : tout à l'usage**, c'est ta demande, et deux systèmes en même temps embrouilleraient.
4. **L'attaque de base rend des PM** (2 ou 3 par coup) pour qu'on puisse enchaîner les compétences en meute. **Recommandé : oui.** Ça change le rythme, donc à régler avec le combat-designer en même temps que les PV du Cerf.

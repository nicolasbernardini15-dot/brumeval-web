# Cahier des charges — ce qu'un action-RPG doit avoir, et où en est Brumeval

Demande de Nicolas (19 déc. 2026) : « fais une recherche d'un cahier des charges complet pour ce type de jeu sur GitHub, pour voir si on oublie des features ».

Rédigé par le producteur. État de Brumeval relevé dans `STUDIO.md`, les specs et le code (`Assets/Scripts`) à la date de la **bêta 0.8**.

## Comment ce document a été fait (à lire)
- **Recherche** : depuis cet environnement, seule la recherche de dépôts GitHub a répondu. L'intérieur des dépôts, Wikipédia, la doc Steamworks et les guides d'accessibilité étaient **bloqués par le réseau**. J'ai donc trouvé et listé les sources (en bas), mais **je n'ai pas pu les lire aujourd'hui**. La liste ci-dessous vient surtout de ma connaissance du genre (Diablo 2 et 3, Path of Exile, Torchlight, Grim Dawn, Inotia 3, Hades pour la finition) et des exigences de Steam que je connais. On s'inspire de ces jeux, on ne copie rien.
- **Colonne « Brumeval »** : Oui = existe dans le code. Partiel = existe en partie. Non = absent. Attention, les bêtas 0.6 à 0.8 n'ont jamais été compilées ni jouées : un « Oui » veut dire « écrit », pas « vérifié ».
- **Colonne « Pour nous »** : Indispensable = à avoir avant de sortir sur Steam. Utile = un vrai plus, pas bloquant. Plus tard = après la sortie ou après la démo. Inutile = ne colle pas à ce jeu.

---

## 1. Combat

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Attaque de base en mêlée et à distance, avec visée | Oui | Indispensable | Arc de 100° en mêlée, tir dans la direction visée (0.7) |
| Esquive / mobilité avec moment d'invulnérabilité | Oui | Indispensable | Esquive, Bond, Pas de l'ombre |
| Compétences avec recharge et coût | Oui | Indispensable | |
| Ultimes | Oui | Indispensable | 6 ultimes au niveau 5 ; ceux du niveau 10 pas codés |
| Ressource propre à chaque classe (rage, foi, énergie…) | Non | Utile | Toutes les classes utilisent des PM ; une ressource par classe les distingue beaucoup |
| Effets d'état (brûlure, gel, étourdi, ralenti, affaibli) | Partiel | Utile | Pas de poison ni de saignement |
| Dégâts par élément et résistances | Non | Utile | Nécessaire pour donner du sens aux objets à propriétés |
| Attaques ennemies annoncées (zone rouge au sol, recul avant le coup) | Partiel | Indispensable | Seulement le Cerf et les loups |
| Monstres variés : tireurs, lanceurs de sorts, invocateurs, soigneurs, explosifs | Partiel | Indispensable | 4 monstres seulement, presque tous au contact |
| **Monstres d'élite** (plus forts, nom en couleur, 1 à 3 pouvoirs : rapide, enragé, bouclier, gel…) | Non | Indispensable | Cœur du plaisir Diablo : un combat qui sort de la routine, avec un meilleur butin |
| Chef de meute | Non | Utile | Déjà noté « Plus tard » par le combat-designer |
| Mini-boss par zone | Non | Utile | |
| Boss à phases | Oui | Indispensable | Le Cerf (2 phases), jamais joué à 8 000 PV |
| Objets cassables (tonneaux, caisses, urnes) | Non | Utile | Peu cher, beaucoup de plaisir, petite source de butin |
| Pièges du décor | Non | Plus tard | |
| Combos / enchaînements | Non | Plus tard | Déjà dans « Plus tard » |
| Choisir sa cible à la main | Partiel | Utile | Ciblage automatique + bandeau ; utile surtout au boss |

## 2. Progression

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Niveaux et XP du héros | Oui | Indispensable | |
| Attributs qui montent avec le niveau | Oui | Indispensable | |
| Compétences débloquées par niveau | Oui | Indispensable | |
| Compétences qui progressent à l'usage | Oui | Indispensable | Choix propre à Brumeval (0.7) |
| Variantes d'une compétence (modifier son effet) | Partiel | Utile | Paliers 5 codés, paliers 10 non |
| Passifs | Partiel | Utile | Templier, Chasseur, Prêtre, Archimage sans passif |
| Changer de build librement | Oui | Indispensable | Barre modifiable, pas de points à répartir |
| Courbe d'XP et niveau maximum pensés pour tout le jeu | Partiel | Indispensable | Réglée pour le chapitre 1 seulement |
| Progression après le niveau maximum | Non | Plus tard | |
| Emblèmes d'éveil | Partiel | Utile | L'objet existe mais n'a aucun effet |

## 3. Butin et objets

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| **Butin qui tombe au sol**, visible, à ramasser (lueur, son, nom au sol) | Non | Indispensable | Aujourd'hui le butin va directement dans le sac : on ne le voit pas tomber |
| Raretés lisibles (commun, magique, rare, unique) | Partiel | Indispensable | 3 raretés, 16 objets |
| **Propriétés tirées au hasard** sur les objets | Non | Indispensable | La boucle « encore un monstre pour un meilleur objet » n'existe pas sans ça |
| Niveau d'objet (les objets suivent la zone) | Non | Indispensable | |
| Objets uniques avec un effet spécial qui change la façon de jouer | Non | Utile | Les deux objets uniques ne donnent que des chiffres |
| Ensembles d'objets | Non | Plus tard | |
| 6 emplacements d'équipement | Oui | Indispensable | 0.8 |
| Comparaison avec l'objet porté | Oui | Indispensable | |
| Équipement des compagnons | Oui | Indispensable | |
| Consommables (potions, parchemin de portail) | Oui | Indispensable | |
| Marchand (achat, revente) | Oui | Indispensable | |
| Coffre de stockage au village | Non | Utile | Indispensable dès qu'il y aura des propriétés aléatoires |
| Tri du sac, objet verrouillé, « vendre tout le gris » | Non | Utile | |
| Forge : améliorer, recycler, retoucher une propriété | Non | Utile | « Fusion à la forge » déjà prévue |
| Pierres à sertir | Non | Plus tard | |
| Coffres dans le décor, coffre du boss | Non | Utile | |
| Apparence de l'équipement visible sur le héros | Non | Plus tard | Très cher en images (4 directions x marche) |
| Filtre de butin | Non | Plus tard | |

## 4. Monde

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Village central avec services (forge, marchand, auberge, portails) | Oui | Indispensable | |
| Zones extérieures | Partiel | Indispensable | Une seule : la Lisière |
| Donjon intérieur à plusieurs étages | Non | Indispensable | Crypte du Guetteur prévue |
| Cartes générées au hasard | Non | Plus tard | Nos cartes sont peintes d'un seul tenant ; possible plus tard avec des salles assemblées |
| Mini-carte | Oui | Indispensable | |
| Grande carte du monde | Non | Indispensable | À partir de 3 zones |
| Téléportation entre zones (points de passage) | Non | Indispensable | « Portails entre zones » déjà prévus |
| Portail de retour en ville | Oui | Indispensable | 0.8 |
| Recoins secrets, coffres cachés | Non | Utile | |
| Événements surprises dans une zone | Non | Plus tard | |
| Ambiance du décor (brume, lumières, particules) | Partiel | Utile | Le thème « brume et lanternes » s'y prête |
| Cycle jour / nuit, météo | Non | Plus tard | |

## 5. Quêtes et histoire

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Quête principale par chapitre | Oui | Indispensable | Chapitre 1 |
| Quêtes secondaires | Oui | Indispensable | 5 quêtes en tout |
| Journal des quêtes, suivi à l'écran, flèche d'objectif | Oui | Indispensable | |
| Dialogues avec les PNJ | Oui | Indispensable | |
| **Prologue jouable qui apprend à jouer** | Non | Indispensable | Prévu ; aujourd'hui seulement 3 astuces |
| Petites scènes de récit (carton, caméra, boss qui parle) | Partiel | Utile | Carton de chapitre et intro |
| Types de quêtes variés (escorte, défense, énigme) | Partiel | Utile | Tuer, ramasser, parler |
| Textes à trouver dans le monde (notes, livres, journal) | Non | Utile | Bon marché, renforce le mystère |
| Quêtes à refaire / primes | Non | Plus tard | |
| Choix dans les dialogues | Non | Inutile | Pas l'esprit du jeu |
| Boss final et vraie fin | Non | Indispensable | Pour le jeu complet, pas pour la démo |

## 6. Groupe et IA

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Groupe de 3, on dirige un héros, changement en jeu | Oui | Indispensable | |
| Portraits touchables pour changer de héros | Oui | Indispensable | 0.8 |
| IA des compagnons réglable par compétence | Oui | Indispensable | |
| Compagnons qui rattrapent le héros | Oui | Indispensable | |
| Recrutement (mercenaire à l'auberge) | Oui | Utile | |
| **Relever un héros K.O. pendant le combat** | Non | Indispensable | Un K.O. reste à terre jusqu'à l'auberge, Aube ou la défaite |
| Ordres simples au groupe (suivre, attaquer ma cible, rester en retrait) | Non | Utile | |
| Compagnons qui sortent des zones rouges | Non | Utile | Indispensable pour le boss si les compagnons meurent trop |
| Effets combinés entre classes | Non | Plus tard | |
| Petites répliques entre héros | Non | Utile | Texte seulement, donne de la personnalité |

## 7. Interface

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Écran de combat tactile (manette, boutons, recharges) | Oui | Indispensable | |
| Barre du boss, bandeau de cible, chiffres de dégâts | Oui | Indispensable | |
| Menus Personnage, Sac, Compétences illustrés | Oui | Indispensable | 0.8, jamais vus à l'écran |
| Fiches d'objet et de compétence | Oui | Indispensable | |
| Notifications, astuces | Oui | Indispensable | |
| Écran titre, choix du héros, fin de chapitre | Oui | Indispensable | |
| **Vraie pause** (menu Échap qui arrête le jeu) | Partiel | Indispensable | Le jeu s'arrête dans les menus, pas de menu pause dédié |
| Feuille de caractéristiques détaillée (résistances, dégâts par seconde) | Partiel | Utile | |
| **Tous les menus jouables à la manette** | Non | Indispensable | Menus pensés doigt et souris |
| Taille de l'interface réglable | Non | Utile | |
| Bestiaire / encyclopédie | Non | Plus tard | |

## 8. Son

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Musiques par lieu, fondu entre morceaux | Oui | Indispensable | 8 musiques ; celle de la crypte pas encore utilisée |
| Bruitages de combat génériques | Oui | Indispensable | 11 sons |
| Sons par classe (attaques, impacts, compétences) | Oui | Indispensable | Les fichiers sont dans `Sfx` (la note « manquent » de `STUDIO.md` est périmée) |
| Sons des 6 ultimes et du portail | Non | Indispensable | Repli sur d'autres sons |
| Sons des monstres (cri, coup, mort par espèce) | Non | Indispensable | Un seul son de mort pour tous |
| Sons d'interface variés (ouvrir, équiper, acheter, butin rare) | Partiel | Utile | Un seul clic |
| Ambiances (vent, oiseaux, foule du village) | Non | Utile | |
| Musique qui change quand le combat commence | Non | Utile | |
| Voix (cris de combat, quelques phrases) | Non | Plus tard | |

## 9. Sauvegarde

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Sauvegarde à la main et compatibilité des anciennes | Oui | Indispensable | |
| Sauvegarde automatique | Partiel | Indispensable | Auberge, fin de chapitre, retour au titre ; pas à chaque changement de zone |
| **Fichier de sauvegarde solide** (avec copie de secours) | Non | Indispensable | Tout est dans PlayerPrefs ; sur le web, Safari peut effacer ce stockage |
| Plusieurs emplacements / plusieurs groupes | Non | Indispensable | Steam : chacun veut essayer une autre classe sans perdre sa partie |
| Reprise à l'endroit exact | Non | Utile | Reprend au centre du village |
| Sauvegarde dans le nuage (Steam Cloud) | Non | Indispensable | |

## 10. Réglages et accessibilité

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Volumes musique et effets | Oui | Indispensable | |
| Secousses on / off, manette fixe ou flottante | Oui | Indispensable | |
| Affichage PC : résolution, plein écran / fenêtre, synchro, images par seconde | Non | Indispensable | |
| Qualité graphique | Non | Utile | Jeu 2D léger, un réglage simple suffit |
| **Touches réattribuables** (clavier et manette) | Non | Indispensable | Attendu sur Steam ; aujourd'hui touches figées (et clavier AZERTY + QWERTY mélangés) |
| Langue : **anglais** au minimum | Non | Indispensable | Tous les textes sont écrits en dur dans le code |
| Taille du texte | Non | Utile | |
| Couleurs adaptées au daltonisme (zones ennemies, raretés) | Non | Utile | |
| Réduire les flashs et effets | Partiel | Utile | Seulement les secousses |
| Niveau de difficulté | Non | Utile | |
| Aide à la visée réglable | Partiel | Utile | |

## 11. Mobile

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Horizontale, zone sûre, message « Tourne ton téléphone » | Oui | Indispensable | Jamais testé au doigt sur l'iPhone |
| Manette virtuelle, gros boutons, bouton Attaque qui devient Parler | Oui | Indispensable | |
| **Poids et temps de chargement** | Partiel | Indispensable | Environ 80 Mo, plus les images de la 0.8 |
| Mémoire maîtrisée sur iPhone | Partiel | Indispensable | Feuilles de 1024 px chargées à la demande |
| Pause et son coupés quand on quitte l'onglet ou l'appli | Partiel | Utile | Le temps de jeu s'arrête, le reste à vérifier |
| Limite d'images par seconde pour la batterie | Partiel | Utile | |
| Vibrations | Non | Plus tard | Safari sur iPhone ne les permet pas ; version native seulement |
| Application iPhone native | Non | Plus tard | Déjà dans « Plus tard » |
| Partie partagée entre téléphone et PC | Non | Plus tard | |

## 12. Steam

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| **Version Windows et Mac** (pas seulement web) | Non | Indispensable | Seule la version web est construite |
| Intégration Steamworks (lancement, surimpression Steam) | Non | Indispensable | |
| Steam Cloud | Non | Indispensable | Voir Sauvegarde |
| Manette (Steam Input) et Steam Deck (texte lisible en 1280 x 800, pas de clavier exigé) | Non | Indispensable | Notre interface pensée pour l'iPhone est un bon départ |
| Succès Steam | Non | Utile | Très attendus des joueurs, pas obligatoires |
| Page du magasin : images de couverture, captures, bande-annonce, textes en anglais | Non | Indispensable | |
| Déclaration de l'usage d'IA générative (images, sons, musiques) | Non | Indispensable | Steam la demande ; nos images, sons et musiques sont générés |
| Questionnaire de contenu / âge, crédits et mentions légales dans le jeu | Non | Indispensable | |
| Démo séparée (Steam Next Fest) | Non | Utile | La démo est le meilleur moyen de se faire remarquer |
| Cartes à collectionner | Non | Plus tard | |
| Classements, multijoueur en ligne | Non | Inutile | Hors du périmètre d'un jeu solo à groupe |

## 13. Finition (« game feel »)

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Arrêt sur image à l'impact, secousse, flash blanc | Oui | Indispensable | |
| Traces de lame, poussière, éclats | Oui | Indispensable | |
| **Animations d'attaque des héros** | Non | Indispensable | Le héros ne bouge pas quand il frappe ; c'est ce que Nicolas a senti sur le Tourbillon |
| Animations des monstres (attaque, coup reçu, mort) | Partiel | Indispensable | Flash et fondu seulement |
| Animation de marche | Oui | Indispensable | À valider à l'écran |
| Recul des ennemis touchés | Partiel | Utile | Bond seulement |
| Mort spectaculaire (projeté, éclaté) | Partiel | Utile | |
| Butin qui jaillit du monstre | Partiel | Utile | Pièces seulement ; va avec le butin au sol |
| Lumières qui bougent (lanternes, sorts qui éclairent la brume) | Non | Utile | Signature visuelle possible pour Brumeval |
| Caméra qui se resserre au boss | Non | Utile | |
| Montée de niveau marquante | Oui | Indispensable | |
| Fondus et transitions | Oui | Indispensable | |

## 14. Contenu de fin de jeu

| Fonctionnalité | Brumeval | Pour nous | Remarque |
|---|---|---|---|
| Difficultés supérieures après la fin | Non | Plus tard | |
| Donjons courts au hasard, contre la montre | Non | Plus tard | Le vrai moteur de rejouabilité du genre, après la sortie |
| Boss à refaire pour leur butin | Non | Plus tard | À vérifier : le Cerf revient-il ? |
| Collection d'objets uniques | Non | Plus tard | |
| Mode « mort définitive » | Non | Plus tard | |
| Nouvelle partie + | Non | Plus tard | |
| Saisons, défis quotidiens en ligne | Non | Inutile | |

---

## Les 15 manques les plus importants (classés)

1. **Butin qui tombe au sol** avec rareté lisible (lueur, son, nom au sol) : c'est le cœur du genre, absent aujourd'hui.
2. **Objets à propriétés tirées au hasard** et niveau d'objet : sans ça, pas d'envie de refaire une zone.
3. **Monstres d'élite** à pouvoirs, et plus de types de monstres (tireurs, lanceurs de sorts).
4. **Animations d'attaque** des héros et réactions des monstres : le ressenti des coups.
5. **Relever un héros K.O.** en combat : le groupe de 3 n'a pas de sens si un K.O. reste à terre jusqu'à l'auberge.
6. **Contenu de la démo** : Marais des Lanternes avec son mini-boss (en plus du chapitre 1), pour 45 à 60 minutes de jeu.
7. **Prologue jouable** qui apprend à jouer (bouger, frapper, esquiver, changer de héros, portail).
8. **Sauvegarde solide** : fichier avec copie de secours, sauvegarde auto à chaque zone, plusieurs emplacements.
9. **Version Windows / Mac avec Steamworks** (Steam Cloud, lancement par Steam).
10. **Manette complète**, menus compris (Steam Input, Steam Deck).
11. **Réglages PC** : affichage, touches réattribuables, menu pause.
12. **Anglais** : sortir tous les textes du code, puis traduire.
13. **Grande carte et téléportation entre zones**, dès la 3e zone.
14. **Coffre au village et tri du sac**, dès que les objets à propriétés arrivent.
15. **Sons manquants** : monstres, ultimes, portail, interface, ambiances.

Juste après : accessibilité de base (taille du texte, daltonisme, réduire les flashs), succès Steam, forge, objets cassables, lumières dynamiques.

## Ordre proposé des prochaines versions, jusqu'à la démo Steam

Une version = un objectif jouable. Chaque version n'est « prête » qu'après le passage du testeur-qa sur la version en ligne.

| Version | Objectif jouable | Contenu | Accords à demander à Nicolas |
|---|---|---|---|
| **0.8.1** « Valider » | La 0.8 marche sur iPhone de bout en bout | Compiler les 0.6 à 0.8, corriger, test au doigt, rejouer le Cerf à 8 000 PV | Aucun (publication seulement) |
| **0.9** « Le butin » | Un tour de la Lisière donne envie d'en refaire un pour le butin | Butin au sol, propriétés au hasard, niveau d'objet, élites, coffre au village, objets cassables | Icônes de nouveaux objets (chiffrage) |
| **0.10** « Les coups » | Le combat du Cerf est satisfaisant du début à la fin | Animations d'attaque et de coup reçu, relever un K.O., sons manquants, compagnons qui évitent les zones rouges | Images d'animation et sons (chiffrage) |
| **0.11** « Le Marais » | Le Marais est jouable de l'entrée au mini-boss | Carte peinte, 3 à 4 nouveaux monstres dont un tireur, mini-boss, quêtes, grande carte et téléportation | Carte, monstres, musique (chiffrage) ; choix créatifs |
| **0.12** « L'ordinateur » | Le jeu se joue sur PC et Steam Deck à la manette | Version Windows / Mac, manette, réglages d'affichage et de touches, pause, sauvegarde en fichier à plusieurs emplacements, Steam Cloud | Compte Steamworks (100 $ par jeu) |
| **0.13** « L'accueil » | Un joueur anglais inconnu comprend et finit la démo | Prologue jouable, textes en anglais, accessibilité de base, quelques succès | Traduction (outil, relecture) |
| **0.14** « Démo Steam » | La démo est en ligne sur Steam | Prologue + chapitre 1 + Marais, écran de fin de démo, crédits, déclaration IA, page du magasin (images, captures, bande-annonce), test complet sur Steam Deck | Publication, images du magasin, bande-annonce (chiffrage) |

La Crypte du Guetteur, le boss final, la forge, l'appli iPhone native et tout le contenu de fin de jeu restent dans « Plus tard » (jeu complet, après la démo).

---

## Sources

**Trouvées par la recherche GitHub le 19 déc. 2026 — contenu non lu (accès bloqué depuis cet environnement)** :
- Documents de conception de jeux célèbres : https://github.com/gheja/game-design-documents
- Modèle de document de conception en Markdown : https://github.com/LazyHatGuy/GDDMarkdownTemplate
- Convention de document de conception (CC0) : https://github.com/r-lyeh/gamebook
- Modèle pour débutants avec exemples : https://github.com/kosinaz/game-design-document-template-for-beginners
- Réécriture libre de Diablo 2 (liste des systèmes du jeu) : https://github.com/OpenDiablo2/OpenDiablo2 et https://github.com/mofr/Diablerie
- Prototype de jeu façon Diablo sous Unity (liste de fonctionnalités) : https://github.com/lococoder-tx/Diablo-Clone
- Action-RPG roguelite sous Unity : https://github.com/DeanIsseyegh/RogueDungeon
- Guide pratique de publication sur Steam : https://github.com/GameDev-Kit/steam-release-guide
- Liste de promotion pour jeux indépendants : https://github.com/tutsplus/Marketing-Checklist-For-Indie-Game-Developers
- Intégration Steam pour Unity : https://github.com/rlabrecque/Steamworks.NET et https://github.com/Facepunch/Facepunch.Steamworks
- Ressources de conception : https://github.com/Roobyx/awesome-game-design

**Références connues, bloquées par le réseau aujourd'hui (non relues)** :
- Documentation Steamworks (Steam Cloud, succès, Steam Input, Steam Deck, contenu généré par IA) : https://partner.steamgames.com/doc/home
- Guide d'accessibilité des jeux vidéo : https://gameaccessibilityguidelines.com/full-list/
- Article « Action role-playing game » : https://en.wikipedia.org/wiki/Action_role-playing_game

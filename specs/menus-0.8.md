# Bêta 0.8 — Menus façon Diablo / Inotia, portraits d'équipe, portail de retour

Demande de Nicolas (19 déc. 2026) : « les menus ne sont pas faits, le sac, les compétences, la page caractéristiques du personnage, c'est des menus vraiment basiques, il faut qu'ils soient bien. Regarde comment ils étaient faits avant (Inotia 3), regarde ceux de Diablo et inspire-toi-en fortement. » + « un moyen de rentrer en ville à la Diablo avec un portail ». + portraits d'équipe façon Inotia en haut à gauche à la place du bouton « Héros ».

Choix validés : matière **bois sombre, fer forgé et parchemin** ; **6 emplacements d'équipement** façon Diablo (tête, torse, mains, pieds, arme, bijou) avec de nouveaux objets pour les remplir.

## Images (générées, GPT Image 2.6 haute 2K) — découpées dans `Assets/Resources/UI/`
Le découpage est fait à part (script `tools/ui_slice.py`). Noms garantis :
- `UI/cadre` : grand cadre de fenêtre (bois, coins en fer, parchemin au centre), à utiliser en 9-tranches (bords fixes, centre étiré). Les marges de bord sont dans `UI/cadre_marges.txt` (gauche haut droite bas en pixels).
- `UI/case`, `UI/case_or` (sélection), `UI/case_bleue` (objet magique ou survol), `UI/socle_rond` (compétence), `UI/onglet`, `UI/onglet_actif`, `UI/bouton`, `UI/bouton_actif`, `UI/barre_vie` (cadre de jauge), `UI/barre_xp`, `UI/fermer`, `UI/separateur`, `UI/info` (petit parchemin d'infobulle), `UI/cadenas`, `UI/piece`, `UI/cadre_portrait`.
- `UI/sil_tete`, `UI/sil_torse`, `UI/sil_mains`, `UI/sil_pieds`, `UI/sil_arme`, `UI/sil_bijou` : silhouettes grises à dessiner dans une case d'équipement vide.
- `UI/portail`, `UI/portail_ferme` : le portail de ville (ovale bleu-violet, fond transparent) ; `UI/parchemin_portail`.
- `Icons/comp_<id>` : une icône carrée (cadre fer compris) pour chacune des 32 compétences (id de Database).
- `Icons/obj_<id>` : une icône d'objet (fond transparent) pour : potion_soin, potion_mana, arme_fer, arme_veilleur, armure_cuir, armure_ecailles, chapeau, embleme, capuche_cuir, casque_fer, gants_cuir, gantelets_fer, bottes_cuir, bottes_ferrees, amulette_brume, parchemin_portail.
Le code doit marcher même si une image manque (repli sur l'affichage actuel), pour ne jamais planter.

## 1. Portraits d'équipe (en haut à gauche, façon Inotia)
- Supprimer le bouton « Héros » en haut à droite (et la touche Tab garde le changement de héros).
- En haut à gauche : un médaillon rond par héros du groupe (visage recadré dans `heros_<classe>.png`, image de face, haut du corps), dans `UI/cadre_portrait`, avec en dessous une jauge de PV (rouge) et une fine jauge de PM (bleue), le niveau en petit. Le héros contrôlé : médaillon plus grand, liseré doré. Un héros K.O. : portrait grisé + compte à rebours s'il revient.
- Toucher un médaillon = prendre le contrôle de ce héros (avec un petit effet).
- Assez grands pour le pouce (au moins 64 px virtuels), sans gêner la quête affichée dessous.

## 2. Fenêtre de menu (onglets du haut, plein écran à l'horizontale)
Tout dans le cadre `UI/cadre`, onglets en haut (`UI/onglet` / `UI/onglet_actif`) : Personnage, Sac, Compétences, Quêtes, Options. Choix du héros (petits médaillons) en haut à droite de la fenêtre. Bouton fermer `UI/fermer`. Textes clairs sur parchemin sombre (couleur crème, titres dorés), ombres légères. Animation d'ouverture courte (0,15 s, léger zoom + fondu).

### 2.1 Personnage (inspiré du « paper doll » de Diablo + fiche d'Inotia)
- Au centre : le héros en grand (image de face), sur un socle sombre.
- Autour, les 6 cases d'équipement (`UI/case`) : à gauche Tête, Torse, Mains ; à droite Arme, Bijou, Pieds (ou disposition équilibrée façon Diablo). Case vide = silhouette `UI/sil_*`. Case pleine = icône `Icons/obj_*`. Toucher une case = fiche de l'objet + bouton Retirer.
- À droite : les caractéristiques, rangées comme Diablo : bloc « Attributs » (Vie, Mana, Attaque, Défense, Critique, Vitesse d'attaque), bloc « Progression » (niveau, barre d'XP `UI/barre_xp`, or). Chaque valeur montre le total et, en vert, le bonus apporté par l'équipement.

### 2.2 Sac (inspiré de Diablo)
- Grille de cases (`UI/case`), par exemple 8 x 4 = 32 cases, icônes des objets, quantité en bas à droite de la case.
- Toucher un objet : infobulle sur `UI/info` (nom coloré selon la rareté : blanc commun, bleu magique, or unique ; type ; bonus ; comparaison avec l'objet porté en vert/rouge ; prix de revente) et boutons Équiper / Utiliser / Jeter.
- Sur le côté : rappel des 6 emplacements portés (petites cases) pour voir ce qu'on porte en équipant.
- Or affiché avec `UI/piece`.

### 2.3 Compétences (refonte de l'écran de la 0.7, inspiré de la fenêtre de compétences de Diablo)
- En haut : la barre actuelle en grands socles (`UI/socle_rond`) avec les icônes `Icons/comp_*` : Attaque, Mobilité, Compétence 1, Compétence 2, Ultime (socle à liseré doré), Passif.
- Toucher un emplacement ouvre la liste des compétences de sa catégorie en grille d'icônes (bloquées : icône assombrie + `UI/cadenas` + « Niveau N »), et la fiche à droite : grande icône, nom, niveau de compétence et barre d'XP, chiffres réels, paliers 5 et 10, bouton Équiper.
- Le même écran sert aux compagnons (médaillons du haut).

### 2.4 Barre de combat
Les boutons ronds de compétence et de mobilité affichent maintenant l'icône de la compétence (au lieu du texte), avec l'anneau de recharge et le coût en PM en petit. Le gros bouton Attaque garde son style (icône de l'attaque de base en fond discret).

## 3. Équipement à 6 emplacements
- `ItemKind` : Tete, Torse (ancien Armor), Mains, Pieds, Arme (ancien Weapon), Bijou. Conversion des sauvegardes (armure portée → Torse, arme → Arme).
- Nouveaux objets (prix boutique / butin) :
  - capuche_cuir (Tête, +2 DEF, 40 or), casque_fer (Tête, +4 DEF +10 PV, 110 or)
  - gants_cuir (Mains, +1 DEF +3 % critique, 35 or), gantelets_fer (Mains, +3 DEF +2 ATQ, 100 or)
  - bottes_cuir (Pieds, +1 DEF +5 % vitesse de déplacement, 35 or), bottes_ferrees (Pieds, +3 DEF, 90 or)
  - amulette_brume (Bijou, +20 PM +5 % critique, butin rare du Cerf ou 250 or)
- Le marchand du village vend les versions cuir et fer ; les meutes de la Lisière peuvent lâcher les versions cuir (faible chance).
- Rareté : champ `rarity` (0 commun, 1 magique, 2 unique) pour la couleur du nom ; arme_veilleur et amulette_brume en unique.

## 4. Portail de retour en ville (façon Diablo)
- Nouvel objet `parchemin_portail` (consommable, 25 or chez le marchand, on en commence avec 3, butin occasionnel). Aussi un bouton rond « Portail » sur l'écran de combat (près des potions) qui affiche le nombre de parchemins.
- Utilisation hors village : 1,5 s d'incantation (interrompue si on est frappé ou si on bouge : barre de progression au-dessus du héros), puis un portail (`UI/portail`, animé : légère pulsation, rotation lente, lueur, particules) s'ouvre à côté du héros. Marcher dedans (ou le toucher) = fondu et retour au village, devant l'arche du Maître des portails, avec tout le groupe.
- Au village, un portail de retour reste ouvert à côté de l'arche tant qu'on n'est pas revenu : le prendre ramène exactement à l'endroit où on l'a ouvert. Il se referme (`UI/portail_ferme`) après le retour.
- Interdit pendant un combat de boss (message « Le portail refuse de s'ouvrir ici »).
- Sauvegarder la position du portail ouvert (carte + position).

## 5. Clavier / Steam
Tout doit rester jouable au clavier/souris : I = Sac, C = Personnage, K = Compétences, T = Portail, Échap = menu. Souris : survol = infobulle, clic = sélection.

# Bêta 0.10 « Les coups » — ressenti des coups, animations d'attaque, réactions des monstres, sons

Rédigé par le combat-designer le 19 déc. 2026, pour la bêta 0.10 du `cahier-des-charges.md` (objectif : « le combat du Cerf est satisfaisant du début à la fin »). Le programmeur fait la 0.9 en parallèle : **aucun code n'a été modifié** pour cette spec.

Demande de Nicolas : que chaque coup se sente comme dans un bon hack'n'slash mobile (inspiration Diablo 3 et action-RPG mobiles), tout en restant jouable au pouce sur iPhone.

Point de départ relevé dans le code (bêta 0.8) :
- Héros : une feuille 2x2 de repos (face, dos, gauche, droite) et 2 feuilles de marche. Quand il frappe, seule l'image grossit un peu (`punch` = 0,12) ; le coup touche **au même instant que l'appui** (`Actor.Swing`), sans préparation.
- Coup de mêlée : croissant de 22 petits traits (`Fx.Slash`), un seul coup qui se répète toutes les `interval` secondes. Pas de combo.
- Impact : arrêt sur image de 0,045 s (0,09 s en critique) pour le héros contrôlé (`Game.HitStop`), secousse aléatoire (pas dirigée) sur les critiques, recul fixe des monstres (vitesse 4, critique 7, soit 0,33 et 0,58 case), flash blanc 0,1 s.
- Monstres : une seule image, regard à gauche, retournée. Mort : fondu de 0,4 s en rétrécissant, anneau blanc, pièces. Le loup prévient sa morsure (0,25 s) ; le champignon et le slime frappent sans prévenir.
- Chiffres de dégâts : texte qui monte en 0,8 s, 0,34 (critique 0,46, jaune, « ! »).
- Sons : `coup` générique pour tous les impacts de mêlée, `mort_monstre` pour toutes les morts, ultimes et portail absents.

---

## 0. Le ressenti visé, en une phrase par point

1. **J'appuie, il frappe.** La pose « armé » apparaît dans l'image même de l'appui. Le coup touche 0,05 à 0,10 s plus tard (on voit l'élan, on ne sent pas d'attente).
2. **Un, deux… TROIS.** En mêlée, les coups vont par trois : deux coups vifs qui balaient dans un sens puis dans l'autre, et un troisième plus lent, plus large, qui repousse et fait trembler l'écran.
3. **Le monstre accuse le coup.** Il blanchit, s'écrase, recule selon son poids, et l'action se fige un instant au contact.
4. **La mort se voit.** Chaque monstre meurt à sa façon (projeté, éclaté, aplati, dissous), et plus fort si le coup était énorme.
5. **Je peux toujours m'en sortir.** L'esquive, le Bond et le Pas de l'ombre coupent n'importe quel coup à n'importe quel moment.
6. **Je sais pourquoi j'ai pris un coup.** Les monstres se ramassent et grognent avant de frapper ; un coup fort au bon moment les interrompt.

Tous les effets se coupent ou s'atténuent (§ 8).

---

## 1. Animations d'attaque des 6 héros

### 1.1 Combien d'images : 1 feuille par héros

Une seule feuille de plus par héros, **au même format que les feuilles existantes** (1024 x 1024, grille 2x2, cases de 512 px, fond transparent, même échelle), lue par le même découpage que `Art.Sheet` :

| Case | Index `Art.Sheet` | Contenu |
|---|---|---|
| Haut gauche | 0 | **Armé**, de face (le héros frappe vers le bas de l'écran) |
| Haut droite | 1 | **Frappe**, de face |
| Bas gauche | 2 | **Armé**, profil tourné vers la **droite** |
| Bas droite | 3 | **Frappe**, profil tourné vers la droite |

Fichier : `Assets/Resources/Sprites/heros_<classe>_attaque.png` (barbare, templier, voleur, chasseur, pretre, archimage).

- **Profil gauche** = profil droit retourné en miroir (`flipX`). L'arme change de main : invisible à cette taille, déjà le cas sur les feuilles actuelles.
- **De dos** (frapper vers le haut de l'écran) : pas d'image. On garde l'image de dos du repos et on fait tout par déformation (§ 1.3). De dos, l'arme est cachée par le corps : la trace de lame dessinée **devant** le héros suffit à lire le coup. Si le test montre un manque, une 2e feuille « dos » (armé, frappe) coûtera 6 images de plus (option B du § 5).
- Le **coup 3** du combo n'a pas de pose à lui : il réutilise armé et frappe, tenus plus longtemps et plus déformés (§ 1.3). C'est ce qui garde le total à 6 images.
- **Sans la feuille** (fichier absent, ou pas encore générée) : le jeu fait les mêmes déformations sur l'image de repos. Tout le § 1.3 se code et se teste **avant** les images.
- **Mémoire** : 4 Mo de plus par héros du groupe (3 feuilles chargées, comme pour la marche). Si Safari recharge la page, importer ces feuilles à 512 px (le héros n'est jamais affiché plus grand que 256 px à l'écran).

### 1.2 Cadrage exigé (mesuré sur les feuilles actuelles)

Mesures des cases de repos (`heros_*.png`, pixels opaques, case de 512) : le haut de la tête est entre 0 et 28 px du haut de la case, les pieds entre 466 et 492 px. Le pivot du jeu est à 42 % de la hauteur de la case depuis le bas (`Art.Sheet`).

Règles pour les feuilles d'attaque :
- **Corps à la même taille** que la case de repos correspondante (hauteur tête-pieds à ± 3 %).
- **Ligne des pieds** à la même hauteur que le repos, à ± 6 px. Sinon le héros « saute » quand l'image change.
- **Corps centré** : le milieu des pieds au milieu de la case (256 px) à ± 20 px. L'arme peut aller jusqu'au bord, avec 8 px de marge ; elle ne doit **jamais** être coupée par le bord.
- Pour tenir dans la case, **les armes ne montent pas au-dessus de la tête** : l'élan se prend sur le côté ou derrière la hanche, le coup part à l'horizontale ou vers le bas.
- **Pas d'effet dessiné** (traînée, flou, éclair, projectile, ombre au sol) : la trace et l'éclat viennent du code et de la planche d'effets (§ 1.5). Une lueur douce sur le bâton ou le cristal est permise (prêtre, archimage).

Contrôle par le directeur-artistique avant intégration : le même script de mesure que pour la marche (tête, pieds, centre par case) ; recadrer au besoin en déplaçant le contenu de la case, **jamais** en le redimensionnant.

### 1.3 Enchaînement en code : poses + déformations

Le coup se joue en 3 temps (états détaillés au § 3.3). Repères : `k` = intensité, 1 pour les coups 1 et 2, 1,6 pour le coup 3 ; « profil » = seulement quand le héros regarde à gauche ou à droite.

| Temps | Image | Échelle (largeur x hauteur) | Inclinaison (profil) | Déplacement | Effets |
|---|---|---|---|---|---|
| **Préparation** (dès l'appui) | Armé | écrasé : 1 + 0,06 k x 1 - 0,06 k | 6° x k vers l'arrière | recul de l'image de 0,04 case x k (l'image seule, pas le héros) | coup 3 : petit éclat blanc sur l'arme (halo 0,35 case, 0,1 s) |
| **Contact** (1 image) | Frappe | étiré : 1 - 0,08 k x 1 + 0,08 k | 8° x k vers l'avant | **élan réel** vers l'avant : 0,15 case (coup 3 : 0,35) en 0,05 s | trace de lame, rotation de la lame, arrêt sur image (§ 2.1) |
| **Récupération**, 1re moitié | Frappe | retour vers 1 x 1 en 0,08 s | retour à 0° en 0,1 s | — | la trace s'efface |
| **Récupération**, 2e moitié | Repos (ou marche si la manette bouge) | 1 x 1 | 0° | — | — |

- **Inclinaison** : rotation de toute l'image autour du pivot (42 % du bas), seulement de profil. De face et de dos : pas de rotation, mais l'échelle et un léger déplacement de l'image vers la direction du coup (0,05 case x k).
- **Élan réel** : le héros avance vraiment (murs respectés, `Push`). Il s'arrête à 0,6 case d'un ennemi (pas de traversée). Si la cible est à portée + 0,5 case, l'élan se dirige vers elle (petit aimant).
- **Rotation de l'arme** : l'arme est peinte dans l'image, on ne peut pas la tourner. On la fait sentir par une **lame lumineuse** (le même objet que celle du Tourbillon : barre claire du centre du héros jusqu'à la portée) qui balaie l'arc du coup en 0,06 s (coup 3 : 0,09 s) en laissant 3 ou 4 images fantômes (`Fx.Ghost`). Coup 1 : de gauche à droite (dans le sens du regard) ; coup 2 : en sens inverse ; coup 3 : grand balayage sur tout l'arc élargi.
- **Trace** : la trace en croissant suit la lame et **apparaît au contact**, pas à l'appui. Pour un coup vers le haut, elle est dessinée **derrière** le héros (ordre de tri du héros - 1) ; sinon devant.
- **Arrêt sur image** : pendant l'arrêt, le héros reste figé **sur la pose Frappe**, étirée. C'est la meilleure image du coup : elle doit être celle que l'œil retient.

**Tireurs** (chasseur, prêtre, archimage) : même schéma sans combo.
- Préparation : pose Armé, écrasement 1,04 x 0,96 ; lueur à la couleur de la classe au bout de l'arme (halo 0,3 case) qui grossit pendant la préparation.
- Contact : pose Frappe, le projectile part de la lueur ; **recul de l'image** de 0,06 case vers l'arrière (pas du héros) et retour en 0,1 s.
- Récupération : Frappe 0,1 s, puis repos ou marche.

**Compétences** :
- Coup de justice, Double frappe, Mille entailles (chaque frappe) : comme le coup 3 (Armé puis Frappe, k = 1,6). Double frappe : deux contacts à 0,08 s d'écart, Frappe tenue entre les deux.
- Tir perforant, Lumière sacrée, Boule de feu, Pluie de givre, Faiblesse, Soin, Bénédiction : pose Armé pendant le lancement, Frappe au départ du sort.
- Ultimes à incantation (Tir de lanterne, Chute d'étoile, Aube, Rempart, Colosse) : Armé tenu pendant toute la visée ou l'incantation avec la teinte dorée actuelle (`UltCastTint`), Frappe au déclenchement, tenue 0,25 s.
- Tourbillon et Bond : inchangés (ils ont leur propre animation).

### 1.4 Prompts de génération (anglais)

Pour les 6 feuilles : modèle validé (GPT Image 2.6, qualité haute, voir `directeur-artistique`), **deux images de référence jointes** : `heros_<classe>.png` (repos) et `heros_<classe>_marche1.png`. Sortie 1024 x 1024, fond transparent. Chiffrage et accord de Nicolas avant de lancer.

Début commun (à mettre en tête de chaque prompt) :

> Use the attached character sheets as the exact reference for this character: same face, hair, outfit, colors, weapon, proportions, outline thickness and painting style. Create a new 2x2 sprite sheet, 1024x1024 pixels, fully transparent background, four equal 512x512 cells, one full-body pose per cell, no grid lines. Keep exactly the same character size and the same feet line as the reference sheet: top of the head near the top of the cell, feet about 30 pixels above the bottom of the cell, feet centered horizontally in the cell. The weapon must stay entirely inside its cell and never rise above the head. Top-down three-quarter game view, chibi proportions with a big head and a small body, crisp dark outline, detailed painterly rendering, dusk palette. The four poses are keyframes of one attack: top-left = wind-up facing the viewer, top-right = strike facing the viewer, bottom-left = wind-up in side view facing right, bottom-right = strike in side view facing right. No motion blur, no speed lines, no slash trail, no projectile, no ground shadow, no background, no text.

Puis, selon la classe :

**Barbare** (`heros_barbare_attaque.png`)
> Character: young chibi barbarian with messy copper-red hair and amber eyes, large white fur mantle on the shoulders, rust-red tunic with woven geometric pattern, brown leather straps with brass buckles, round brass shoulder medallion, fur-trimmed bracers and boots, huge double-bitted battle axe with grey runed blades, brass fittings and a dark leather-wrapped haft held in both hands.
> Wind-up: knees bent, torso twisted, the axe pulled back low behind the right hip with both hands, fierce focused look.
> Strike: stepping forward, the axe swept forward and across the body at waist height with arms fully extended, the axe head now on the opposite side, mouth open in a battle shout, fur mantle swinging.

**Templier** (`heros_templier_attaque.png`)
> Character: young chibi paladin with tousled blond hair, polished silver plate armor with gold trim, white tabard with a golden lantern emblem, round shield with a gold rim, lantern emblem and laurel pattern on the left arm, short straight sword with a gold crossguard in the right hand.
> Wind-up: shield raised forward as a guard, sword drawn back at shoulder height beside the head, weight on the back foot.
> Strike: lunging forward on the front foot, sword slashing forward at chest height with the arm fully extended, shield pulled close to the body, tabard swinging.

**Voleur** (`heros_voleur_attaque.png`)
> Character: young chibi rogue with a purple hood with gold edging, messy black hair, purple scarf, dark leather armor with brown straps and small pouches, one short curved dagger in each hand.
> Wind-up: crouched low and coiled like a spring, both daggers crossed in front of the chest, eyes narrowed.
> Strike: springing forward in a low lunge, one dagger slashing outward at full arm extension, the other dagger held back, scarf and hood edge flying behind.

**Chasseur de l'ombre** (`heros_chasseur_attaque.png`)
> Character: young chibi hunter with long silver-white hair in a high ponytail tied with a gold ring, dark cloth mask over the lower face, dark green hooded cape with a gold leaf pattern, brown leather armor and belts, a quiver of bolts at the hip, a light wooden crossbow with brass fittings.
> Wind-up: crouched aiming stance, crossbow raised to the shoulder and pointed forward, one eye aiming along the bolt, cape settled.
> Strike: the instant after firing, crossbow kicked slightly upward by the recoil, string released and empty, shoulders pushed back, ponytail and cape swinging.

**Prêtre** (`heros_pretre_attaque.png`)
> Character: young chibi priestess with long wavy light-brown hair, cream veil-hood with a gold cross emblem, white and pale-blue layered robe with gold trim and small gold cross ornaments, tall golden staff topped with a clear white crystal held in gold filigree.
> Wind-up: staff held upright in both hands at chest level, crystal glowing softly white-gold, calm focused face, robe still.
> Strike: staff thrust forward with one hand toward the target, the other hand open and stretched forward, crystal flaring brighter, veil and robe pushed back by the motion.

**Archimage** (`heros_archimage_attaque.png`)
> Character: young chibi archmage in a deep navy hooded robe embroidered with gold stars and swirls, messy black hair, brown eyes, brown leather belts with a satchel, a small book and blue potion vials, gnarled wooden staff with a brass ring and blue gem, a floating blue flame at the top of the staff.
> Wind-up: staff pulled back beside the body, the free hand cupping a small glowing blue orb of light at the palm, robe gathered.
> Strike: staff swung forward and pointed ahead at arm's length, the blue flame flaring larger, free hand flung open, robe and hood flowing forward.

### 1.5 Planche d'effets de coup (1 image)

Aujourd'hui la trace d'un coup est faite de 22 petits rectangles fabriqués par le code, créés et détruits à chaque coup (lourd sur iPhone avec 3 héros). Une planche peinte, **en blanc** pour être teintée par le jeu, la remplace : 4 objets par coup au lieu de 23, et un vrai rendu peint.

Fichier : `Assets/Resources/Sprites/fx_coups.png`, 1024 x 1024, 2x2, fond transparent.

| Case | Contenu | Usage |
|---|---|---|
| 0 haut gauche | croissant fin d'environ 120° | coups 1 et 2, compétences de mêlée |
| 1 haut droite | grand croissant épais d'environ 170° | coup 3, critique de mêlée |
| 2 bas gauche | éclat d'impact en étoile | point de contact de tout coup qui porte |
| 3 bas droite | onde ronde avec petits débris | coup 3, Bond, mort par éclatement |

Prompt (aucune image de référence de personnage ; joindre `fx_anneau` n'aide pas) :

> A 2x2 sprite sheet of painted combat effects for a 2D top-down action RPG, 1024x1024 pixels, fully transparent background, four equal 512x512 cells, each effect centered in its cell with a wide margin, no grid lines. All effects are pure white and very light grey only, with soft glowing edges, so they can be tinted in the game; hand-painted look with a bright core and feathered falloff, no color, no text. Top-left: a thin crescent sword-slash arc of about 120 degrees, tapering to sharp points at both ends, brightest in the middle. Top-right: a wide heavy crescent slash arc of about 170 degrees, thicker, with a few tiny sparks trailing from its outer edge. Bottom-left: a star-shaped hit spark with seven sharp uneven rays and a bright round center. Bottom-right: a round shockwave ring burst with small debris specks flying outward.

Sans le fichier : le jeu garde la trace actuelle (`Fx.Slash`) et un halo (`fx_halo`) comme éclat.

---

## 2. Réactions des monstres

Principe : **aucune nouvelle image de monstre**. Tout passe par des déformations, des teintes et des particules : sur des monstres ronds et trapus (champignon, slime, loup), écrasement et rebond sont crédibles et lisibles. Une seule exception optionnelle : le Cerf cabré (§ 2.6).

### 2.1 Au contact (coups des héros)

| Réaction | Coup 1-2 / tir | Coup 3 | Critique | Ultime | Compagnon (non contrôlé) |
|---|---|---|---|---|---|
| **Arrêt sur image** (héros contrôlé seulement) | 0,05 s (3 images) | 0,08 s (5 images) | 0,10 s (6 images) ; coup 3 critique : 0,12 s (7 images) | 0,13 s (8 images) | aucun |
| **Flash** | blanc 0,06 s plein puis fondu 0,06 s | idem | 0,16 s en tout | 0,16 s | idem, à 60 % d'opacité |
| **Écrasement** (largeur x hauteur) | 1,12 x 0,88, retour en 0,12 s | 1,2 x 0,8 | 1,2 x 0,8 | 1,25 x 0,75 | 1,06 x 0,94 |
| **Inclinaison** à l'opposé du coup | 5° | 10° | 10° | 12° | 0° |
| **Recul** (avant le poids, § 2.2) | 0,2 case (tir : 0,12) | 0,55 case | x 1,5 | réglage actuel de la compétence | x 0,5 |
| **Secousse d'écran** | aucune | 0,05 case, 0,10 s | 0,07 case, 0,12 s | 0,14 case, 0,25 s | aucune (ultime : x 0,5) |
| **Éclat au point de contact** | étoile 0,6 case, 0,1 s | 0,9 case + onde 1,2 case | 1,1 case, teinte or | 1,2 case | 0,45 case, 60 % |
| **Particules de matière** (§ 2.4) | 3 | 6 | 6 | 8 | 0 |

Règles :
- **Point de contact** : sur le monstre, du côté du héros, à mi-hauteur du corps (position du monstre + direction vers le héros x 0,25 case + 0,3 case vers le haut).
- **Arrêt sur image** : le plus long l'emporte, on n'additionne pas. Après un arrêt, aucun autre ne commence pendant 0,08 s, sauf s'il dure 0,10 s ou plus (critique, ultime). Sinon un Tourbillon dans une meute de 5 transforme le combat en diaporama. Tourbillon : 0,03 s par tour au plus.
- **Images par seconde** : si le jeu tourne à 30 images par seconde dans Safari, l'arrêt dure au moins 2 images (`max(valeur, 2 x deltaTime)`).
- **Le recul commence à la fin de l'arrêt sur image** (aujourd'hui, le monstre glisse déjà pendant l'arrêt : le coup paraît mou). Les murs l'arrêtent (`Push`, inchangé).
- **Secousse dirigée** : l'écran bouge **dans le sens du coup** (du héros vers le monstre), en oscillation amortie : `décalage = sens x amplitude x sin(2π x 28 x t) x (1 - t / durée)`. Une secousse aléatoire ne reste que pour le piétinement du Cerf (onde au sol).
- **Coups de monstres sur un héros** : flash rouge actuel. Monstre ordinaire : recul 0,1 case, pas d'arrêt sur image, pas de secousse. Coup du Cerf : recul 0,4 case, arrêt 0,06 s, secousse 0,10 case dans le sens du coup. Héros contrôlé qui perd 10 % de ses PV ou plus d'un coup : bords de l'écran rougis (opacité 0,35, fondu en 0,3 s).
- **Les héros ne sont jamais interrompus** par un coup ordinaire (pas de vacillement) : au pouce, perdre la main sur chaque morsure serait pénible.

### 2.2 Poids et matière des monstres

Nouveaux champs de `MonsterDef` :

| Monstre | `poids` | Recul d'un coup 1 / coup 3 | `matiere` | Écrasement | `flash` | Mort |
|---|---|---|---|---|---|---|
| Champignon rôdeur | 0,7 | 0,29 / 0,79 case | `champignon` | x 1,2 | blanc | Pouf (§ 2.5) |
| Loup gris | 1,0 | 0,2 / 0,55 case | `chair` | x 1 | blanc | Projeté |
| Slime de mousse | 1,4 | 0,14 / 0,39 case | `gelee` | x 1,6 (la gelée s'écrase beaucoup) | blanc | Éclaboussure |
| Grand Cerf blanc | 0 (jamais repoussé) | 0 | `os` | x 0,4 (tremble à peine) | **rouge pâle** (1 ; 0,6 ; 0,6), opacité 0,7 | Dissolution |

- Recul = valeur du § 2.1 / poids, plafonné à 1 case. Poids 0 : aucun recul.
- **Le Cerf est blanc** : un flash blanc ne se voit pas sur lui. D'où le flash rouge pâle.
- Futur : squelettes de la Crypte en `os`, élites de la 0.9 avec poids + 0,5 et mort toujours en éclatement.

### 2.3 Chiffres de dégâts

| Type | Taille | Couleur | Mouvement |
|---|---|---|---|
| Coup du héros contrôlé | 0,40 | blanc chaud (1 ; 0,95 ; 0,85) | apparition en grossissant (1,6 → 1 en 0,08 s), monte de 0,6 case en 0,7 s en ralentissant, part un peu sur le côté opposé au héros (0,3 case) |
| Coup 3 | 0,48 | orange clair (1 ; 0,75 ; 0,35) | idem |
| **Critique** | **0,62** | **or** (1 ; 0,84 ; 0,25) | apparition 2 → 1 en 0,1 s, petit tremblement 0,1 s, reste 0,15 s de plus. Sans « ! » |
| Compagnon | 0,28 | pâle (1 ; 0,88 ; 0,75), opacité 0,7 | monte sans grossir |
| Dégâts reçus par un héros | 0,32 | rouge (1 ; 0,35 ; 0,35) | descend un peu (0,2 case) au lieu de monter : on distingue d'un coup d'œil donné et reçu |
| Soin | inchangé (vert) | | |

- **Contour** : chaque chiffre a une ombre sombre décalée (0,025 case en bas à droite, opacité 0,8). Sur la carte peinte, c'est ce qui rend les chiffres lisibles au soleil.
- **Cumul** : plusieurs coups sur le même monstre en moins de 0,25 s (Tourbillon, Double frappe, Lames jumelles) ne font qu'un chiffre, qui grossit de 10 % à chaque ajout. Un critique dans le lot le passe en or.
- **Plafond** : 14 chiffres à l'écran au plus ; au-delà, on retire d'abord les plus anciens chiffres des compagnons.
- Option « Chiffres de dégâts : Tous / Les miens / Aucun » (§ 8).

### 2.4 Particules de matière (au contact)

| Matière | Particules | Couleur | Mouvement |
|---|---|---|---|
| `chair` | petites gouttes sombres et touffes de poils | rouge brun (0,45 ; 0,12 ; 0,1) et gris | projetées dans le sens du coup, retombent (gravité), 0,3 s. Pas de flaque. |
| `os` | éclats | blanc os (0,95 ; 0,92 ; 0,85) | projetés, rebond, 0,3 s |
| `gelee` | gouttelettes | vert mousse translucide (0,5 ; 0,85 ; 0,35 ; 0,8) | jaillissent vers le haut, retombent, 0,4 s |
| `champignon` | spores | rose pâle et blanc | montent lentement en flottant, 0,6 s |

Ton du jeu : rien de gore. Pas de mare de sang, pas de démembrement.

### 2.5 Morts

À tout kill : flash blanc plein 0,08 s, arrêt sur image + 0,02 s (si c'est le héros contrôlé).

| Style | Monstre | Déroulé | Durée |
|---|---|---|---|
| **Projeté** | Loup | glisse de 0,7 case dans le sens du coup en 0,2 s, bascule de 70° (tombe sur le flanc), puis s'efface ; 4 bouffées de poussière, 6 touffes de poils | 0,6 s |
| **Pouf** | Champignon | s'aplatit (hauteur 1 → 0,35 en 0,15 s, largeur 1,25), puis s'efface ; 10 spores montent lentement | 0,5 s |
| **Éclaboussure** | Slime | gonfle (1,25 en 0,06 s), disparaît d'un coup ; 12 gouttelettes avec gravité ; flaque verte aplatie (halo 1,2 x 0,5 case) qui s'efface | 1,2 s (flaque) |
| **Dissolution** | Cerf (boss) | arrêt sur image 0,25 s ; flash blanc plein écran 0,1 s (opacité 0,5) ; le Cerf monte de 0,3 case et s'efface en grandissant de 5 % ; 30 lueurs lilas et blanches montent ; la lueur ambrée de sa lanterne reste 2 s au sol puis s'éteint ; secousse 0,2 case, 0,4 s ; puis la musique de victoire (actuel) | 2,0 s |
| **Éclatement** | tout monstre ordinaire tué par un coup énorme ; élites (0.9) | onde (planche d'effets, case 3) 1,4 case ; 10 éclats à la couleur du monstre projetés en étoile ; particules de matière x 2 ; l'image disparaît en 0,05 s | 0,4 s |

- **Coup énorme** = le coup qui tue fait au moins 60 % des PV max du monstre, ou c'est un coup 3 critique.
- Le **butin de la 0.9** jaillit 0,2 s après le début de la mort (pas pendant l'arrêt sur image).
- Pas de cadavre qui reste au sol (mémoire de l'iPhone, lisibilité).

### 2.6 Annonce des coups de monstres (déformations)

Ce n'est pas la commande stricte, mais un coup ne se sent bien que si le joueur voit venir celui d'en face. Coût : du code seulement.

| Monstre | Préparation | Ce qu'on voit | Puis |
|---|---|---|---|
| Champignon | **0,35 s** (nouveau) | se tasse sous son chapeau (1,1 x 0,85), teinte ambrée actuelle (`WindupTint`), son `annonce_champignon` | coup de tête : bond de 0,3 case en 0,1 s |
| Slime | **0,4 s** (nouveau) | gonfle par à-coups (1 → 1,12, 2 pulsations), teinte ambrée, son `annonce_slime` | s'aplatit et saute de 0,4 case |
| Loup | 0,25 → **0,3 s** | recule (actuel) + se ramasse (1,08 x 0,92), son `annonce_loup` | morsure (actuel) |
| Cerf, piétinement | `slamDelay` actuel | zone rouge (actuel) + l'image se cabre : inclinaison 12° vers l'arrière et étirement 1,08 en hauteur pendant l'annonce, son `annonce_cerf` au début | retombe : écrasement 1,1 x 0,9, poussière |
| Cerf, charge | `chargeDelay` actuel | bande rouge (actuel) + tête baissée (inclinaison 8° vers l'avant), poussière aux sabots toutes les 0,2 s | charge (actuel) |

- **Interruption** : un coup 3 ou un critique **du héros contrôlé** pendant la préparation d'un monstre ordinaire annule son attaque : il vacille 0,35 s (petite étoile blanche au-dessus de lui, 0,2 s). Ensuite il ne peut plus être interrompu pendant 2 s. Jamais le Cerf.
- Équilibrage : ces préparations retardent un peu les coups du champignon et du slime (environ -10 % de dégâts par seconde de leur part). Les jetons d'attaque (2 par 1,5 s) restent la vraie limite. À vérifier au test de la meute 5 (5 slimes).
- **Option Cerf cabré** (1 image, voir § 5) : si l'inclinaison ne suffit pas à lire le piétinement, une image `monstre_cerf_cabre.png` (même échelle, regard à gauche) remplace l'image du Cerf pendant l'annonce. Prompt :
> Use the attached creature image as the exact reference: same giant mystical white stag with long pale fur, huge branching pale antlers with vines, a small brass lantern hanging from one antler, faint violet glow on its back, same colors, outline and painterly style. Show it rearing up on its hind legs, front hooves raised high, head thrown back in a bellow, facing left, three-quarter top-down game view. Same scale as the reference, the whole creature inside the frame with a margin, 1024x1024, fully transparent background, no ground shadow, no text.

---

## 3. Le rythme

### 3.1 Combo de mêlée à 3 coups

Puissance par coup : **0,6 / 0,6 / 0,95** (Barbare) et **0,6 / 0,6 / 0,9** (Templier, Voleur), en part de la puissance actuelle de l'attaque de base. Les coups sont plus rapides qu'aujourd'hui ; les dégâts par seconde montent de 5 % environ, pour compenser les coups dans le vide du combo.

| Classe | Coup | Préparation | Récupération | Durée totale | Puissance | Arc | Portée en plus | Élan |
|---|---|---|---|---|---|---|---|---|
| **Barbare** | 1 | 0,08 s | 0,52 s | 0,60 s | 0,6 | 100° | — | 0,15 case |
| | 2 | 0,08 s | 0,52 s | 0,60 s | 0,6 | 100° (sens inverse) | — | 0,15 case |
| | 3 | 0,16 s | 0,69 s | 0,85 s | 0,95 | 170° | + 0,4 case | 0,35 case |
| **Templier** | 1 | 0,09 s | 0,56 s | 0,65 s | 0,6 | 100° | — | 0,15 case |
| | 2 | 0,09 s | 0,56 s | 0,65 s | 0,6 | 100° (sens inverse) | — | 0,15 case |
| | 3 (coup d'écu) | 0,18 s | 0,72 s | 0,90 s | 0,9 | 150° | + 0,3 case | 0,35 case |
| **Voleur** | 1 | 0,05 s | 0,35 s | 0,40 s | 0,6 | 90° | — | 0,10 case |
| | 2 | 0,05 s | 0,35 s | 0,40 s | 0,6 | 90° (sens inverse) | — | 0,10 case |
| | 3 | 0,10 s | 0,50 s | 0,60 s | 0,9 | 140° | + 0,3 case | 0,40 case |

Vérification des dégâts par seconde (puissance du combo / durée du combo, contre 1 / `interval` aujourd'hui) :
- Barbare : 2,15 / 2,05 s = **1,05** (avant 1,00).
- Templier : 2,1 / 2,2 s = **0,95** (avant 0,91).
- Voleur : 2,1 / 1,4 s = **1,50** (avant 1,43).

Colosse (+25 % de vitesse d'attaque) : toutes les durées du tableau sont divisées par 1,25.

**PM rendus** : `pmHit` x la puissance du coup (Barbare : 1,8 / 1,8 / 2,85 PM). Les PM sont des nombres à virgule : rien à arrondir. Gain par seconde inchangé à 5 % près.

**XP de l'attaque de base** : même gain par seconde qu'aujourd'hui. Chaque coup qui touche donne `puissance du coup` XP (0,6 / 0,6 / 0,95), cumulés dans un reste à virgule (`skillXp` est entier).

**Paliers 5 existants** (texte à faire valider par le game-designer) :
- Taille (« 1 coup sur 3 frappe en arc ») : devient « le coup 3 frappe à 220° et + 0,5 case ».
- Coup d'écu (« 1 coup sur 4 étourdit 0,5 s ») : devient « le coup 3 étourdit 0,5 s ».
- Lames jumelles (« 10 % de chances de frapper 2 fois ») : inchangé.

### 3.2 Tireurs

Pas de combo : un tir propre, plus vif qu'aujourd'hui, à dégâts par seconde inchangés.

| Classe | Préparation | Récupération | Intervalle (avant) | Puissance par tir | Dégâts par seconde (avant) |
|---|---|---|---|---|---|
| Chasseur | 0,08 s | 0,82 s | 0,90 s (1,1 s) | 0,82 | 0,91 (0,91) |
| Prêtre | 0,12 s | 0,98 s | 1,10 s (1,3 s) | 0,85 | 0,77 (0,77) |
| Archimage | 0,12 s | 0,98 s | 1,10 s (1,3 s) | 0,85 | 0,77 (0,77) |

- Le tireur est immobile pendant la préparation seulement (0,08 à 0,12 s, à peine sensible). Dès le tir parti, il marche librement : la récupération n'est qu'un délai avant le tir suivant. On peut tirer en reculant.
- PM et XP : même règle qu'en mêlée (`pmHit` x puissance du tir).
- Palier 5 du Carreau (« 1 tir sur 4 traverse ») : inchangé.

### 3.3 États d'un coup (pour le programmeur)

Nouveaux états sur le héros : `Aucun → Préparation → Contact → Récupération → Aucun`, plus `comboStep` (0, 1, 2) et `comboUntil`.

| État | Durée | Ce qui se passe | Ce qui peut l'interrompre |
|---|---|---|---|
| **Préparation** | tableau 3.1 / 3.2 | pose Armé dès l'image de l'appui, regard bloqué vers la cible (ou la manette, ou devant), héros immobile | mobilité (le coup est perdu, pas de PM), compétence ou ultime (idem), étourdissement, mort, changement de carte |
| **Contact** | 1 image | pose Frappe, élan, dégâts, trace, arrêt sur image, son | rien |
| **Récupération** | tableau 3.1 / 3.2 | pose Frappe puis repos. Mêlée : la manette peut tourner le héros mais ne le déplace pas pendant les 0,12 premières secondes (Voleur : 0,08 s) ; ensuite, pousser la manette **coupe** la récupération et le héros marche | mobilité, compétence, ultime, manette (après le délai ci-dessus) |
| **Fenêtre de combo** | 0,45 s après la fin de la récupération (ou après une coupure) | rien de visible | un nouvel appui enchaîne le coup suivant ; sans appui, `comboStep` revient à 0 |

Règles :
- **Le combo ne se remet au coup 1 que par le temps** (0,45 s sans frapper). Esquiver ou bondir au milieu ne le casse pas : on peut faire coup 1, coup 2, esquive, coup 3.
- **Maintenir le bouton** enchaîne 1-2-3-1-2-3 sans fin. Au pouce, il n'y a aucun rythme à apprendre : appuyer ou garder appuyé suffit.
- **Mémoire de l'appui** : un appui jusqu'à 0,2 s avant la fin de la récupération est gardé (`SwingBuffer` actuel) et part dès qu'elle finit. Un appui sur la mobilité pendant un arrêt sur image part à la fin de l'arrêt.
- **Coup dans le vide** : il a tous ses temps, sa pose, sa trace et son son (le joueur doit toujours voir que son appui a été pris), et il fait avancer le combo.
- Approche automatique (manette au repos, ennemi à 4 cases) : inchangée ; elle se fait avant la préparation.
- **Compagnons** : mêmes états et mêmes combos ; ils ne déclenchent ni arrêt sur image ni secousse (§ 2.1).
- **Pendant un Tourbillon, un Bond, Mille entailles** : pas de coup de base (inchangé).

### 3.4 Annulation par la mobilité

| Mobilité | Coupe la préparation | Coupe la récupération | Coupe une compétence en cours |
|---|---|---|---|
| Esquive, Bond, Pas de l'ombre (et futures) | oui | oui | non (sauf Tourbillon : le Bond est déjà permis, inchangé) |

- La mobilité est servie **dans l'image de l'appui**, sans attendre la fin de quoi que ce soit (sauf arrêt sur image, voir ci-dessus).
- Une compétence (1, 2, ultime) coupe aussi la préparation et la récupération d'un coup de base.
- Un coup de base ne coupe jamais une compétence : il est mémorisé (0,2 s).

---

## 4. Lisibilité sur petit écran (3 héros + 6 monstres + effets)

- **Couleurs réservées** : rouge = danger venant des monstres (zones, bandes, préparation). Aucun effet des héros n'utilise de rouge vif ; les particules de `chair` sont rouge brun sombre et petites. Or = critique et sorts du groupe.
- **Compagnons en retrait** : leurs traces et éclats à 60 % d'opacité et 80 % de taille, pas de particules sur leurs coups de base, pas d'arrêt sur image, pas de secousse, chiffres petits et pâles.
- **Les annonces au sol passent devant les particules** : les zones rouges sont dessinées au-dessus des particules de sol (flaques, poussière), jamais en dessous.
- **Budget d'effets** : 60 objets d'effet à l'écran au plus (Effets réduits : 30). Au-delà, les nouvelles particules ne sont pas créées (les traces, éclats, chiffres et annonces passent toujours). Les effets passent par une **réserve d'objets réutilisés** (pas de création-destruction à chaque coup), comme le demande la version web sur iPhone.
- **Une meute de 5** frappée par un coup 3 : 5 éclats, 30 particules, 5 chiffres au plus. C'est la situation de test (§ 9).

---

## 5. Chiffrage

### Images

| Lot | Fichiers | Nombre |
|---|---|---|
| **Base** : poses d'attaque | `heros_<classe>_attaque.png` x 6 | 6 |
| **Base** : planche d'effets | `fx_coups.png` | 1 |
| **Total de base** | | **7 images** |
| Option A : Cerf cabré (si le piétinement se lit mal au test) | `monstre_cerf_cabre.png` | + 1 |
| Option B : poses de dos (si les coups vers le haut paraissent vides au test) | `heros_<classe>_attaque_dos.png` (armé dos, frappe dos), x 6 | + 6 |

Prévoir des reprises : des poses cohérentes sur 4 cases sont plus difficiles qu'une marche (compter 2 à 3 images refaites). Repère : les 6 images de la 0.8 (GPT Image 2.6, haute, 2K) ont coûté 12 crédits Higgsfield, soit 2 par image : la base ferait environ 14 crédits, 20 avec les reprises. **Chiffrage officiel à faire par le directeur-artistique avec tous les modèles, puis accord de Nicolas.**

Aucune nouvelle image de monstre dans la base : réactions, morts et annonces sont faites en code (§ 2).

### Sons : 43 fichiers (§ 6)

6 coups dans le vide + 9 impacts par matière + 4 annonces de monstres + 5 morts + 2 héros + 8 ultimes + 9 interface et portail = **43 sons**, environ 30 secondes en tout. Repère : les 11 bruitages de la 0.4 ont coûté environ 27 crédits ElevenLabs (environ 2,5 par son) : environ 105 crédits pour les 43. **Chiffrage officiel par le sound-designer avec tous les modèles, puis accord de Nicolas.**

Si la 0.9 ajoute des objets cassables sans son : + 2 (`impact_bois`, `casse_bois`).

---

## 6. Sons à générer (ElevenLabs Sound Effects)

Format : celui de `sons-classes.md` (OGG mono 44,1 kHz, normalisé au pic, pas de silence au début, queue courte, moins de 25 Ko si possible). ElevenLabs ne descend pas sous 0,5 s : générer à 0,5 s puis couper. Une seule prise par son sauf mention « _1 / _2 » (deux variantes pour les sons les plus fréquents ; le jeu varie déjà la hauteur).

### Un coup en trois couches

| Couche | Fichier | Rôle | Volume |
|---|---|---|---|
| Attaque sèche | `attaque_<classe>` (et `_2`, `_3`) au départ, puis `impact_<classe>` au contact (existent déjà pour les 6 classes) | le geste, puis l'arme qui mord | 0,8 |
| Corps | `impact_<matiere>_1` ou `_2` au contact (au hasard) | ce qui est frappé | 1,0 |
| Queue | `impact_lourd` (coup 3, Bond), `critique` (critique), rien sinon | le poids du coup | 0,7 |

- `impact_<matiere>` remplace `coup` sur les monstres ; `coup` reste le repli.
- Compagnons : seulement la couche Corps, à 55 % (règle actuelle).
- Il faut **6 pistes de combat** au lieu de 3 (`combatSrc`), sinon les couches se coupent entre elles.

### Liste

**Coups dans le vide (combo de mêlée)** — le coup 1 garde `attaque_<classe>` (existant)
1. `attaque_barbare_2` (0,35 s) — Heavy battle axe backswing, deep fast whoosh slightly lower in pitch, no impact.
2. `attaque_barbare_3` (0,5 s) — Huge two-handed axe sweeping swing, long powerful whoosh building up, heavy air rush, no impact.
3. `attaque_templier_2` (0,3 s) — Longsword return slash, crisp metallic swish with a light armor rattle, no impact.
4. `attaque_templier_3` (0,45 s) — Shield bash wind-up into a heavy sword sweep, armor clank and strong whoosh, no impact.
5. `attaque_voleur_2` (0,2 s) — Quick reverse dagger flick, thin sharp blade swish, very short.
6. `attaque_voleur_3` (0,35 s) — Two daggers slashing in a fast spin, double whoosh ending in a sharp blade ring.

**Impacts par matière**
7. `impact_chair_1` (0,3 s) — Blade hitting a furry animal body, short meaty thud with a crisp cut, no voice.
8. `impact_chair_2` (0,3 s) — Weapon striking fur and flesh, dull punchy thump with a slight wet slice, no voice.
9. `impact_os_1` (0,3 s) — Weapon striking hard bone or antler, dry sharp crack with a woody knock.
10. `impact_os_2` (0,3 s) — Heavy blow on thick bone, short hollow crunch, dry and hard.
11. `impact_gelee_1` (0,3 s) — Blade slapping into a jelly slime, wet squelch with a bouncy wobble.
12. `impact_gelee_2` (0,3 s) — Hit on a gooey gelatinous creature, short juicy splat.
13. `impact_champignon_1` (0,3 s) — Strike on a big soft mushroom, spongy muffled thump with a puff of air.
14. `impact_champignon_2` (0,3 s) — Hit on a fleshy mushroom cap, soft fibrous crunch with a dusty spore puff.
15. `impact_lourd` (0,6 s) — Deep heavy impact tail, low sub thump with a short rumble, for a powerful finishing blow.

**Annonces des monstres** (au début de la préparation)
16. `annonce_loup` (0,5 s) — Wolf short aggressive snarl rising just before lunging.
17. `annonce_champignon` (0,5 s) — Small mushroom creature winding up, high squeaky grunt, cute but hostile.
18. `annonce_slime` (0,5 s) — Slime gurgling and swelling up, bubbly wet stretch building tension.
19. `annonce_cerf` (1,2 s) — Giant mystical stag bellowing, deep resonant call with an eerie echo.

**Morts des monstres**
20. `mort_loup` (0,7 s) — Wolf pained yelp then its body falling on grass, short.
21. `mort_champignon` (0,6 s) — Mushroom creature popping and deflating, soft poof with sprinkling spores.
22. `mort_slime` (0,6 s) — Slime bursting, big wet splash with droplets scattering.
23. `mort_cerf` (2,5 s) — Giant spirit stag collapsing, long fading bellow dissolving into shimmering magical chimes and wind.
24. `mort_eclatement` (0,5 s) — Creature bursting apart from a powerful blow, punchy explosive pop with scattering debris, no gore.

**Héros**
25. `heros_touche` (0,3 s) — Small hero getting hit, leather and light armor thud, short, no voice.
26. `heros_ko` (1,0 s) — Hero collapsing to the ground, armor clatter and soft body fall, then a low somber tone.

**Ultimes** (noms attendus par le code actuel : `comp_<id>`)
27. `comp_colosse` (1,5 s) — Barbarian rage power-up, deep war drum hit and a roaring surge of energy rising.
28. `comp_rempart_lumiere` (1,5 s) — Holy dome of light forming, bright choir swell and resonant bell, shimmering shield hum.
29. `comp_mille_entailles` (1,2 s) — Flurry of many rapid blade slashes, swift shadowy whooshes accelerating, ending with a sharp ring.
30. `comp_tir_lanterne` (0,9 s) — Charging a powerful magic crossbow shot, rising warm hum with crackling glow, tension building.
31. `comp_tir_lanterne_tir` (1,0 s) — Massive light beam shot released, bright explosive blast with a long piercing whoosh.
32. `comp_aube` (2,0 s) — Sunrise healing miracle, warm swelling choir chord with bright chimes and a gentle wind.
33. `comp_chute_etoile` (1,0 s) — Falling star summoned from the sky, high whistling descent getting louder.
34. `comp_chute_etoile_impact` (1,5 s) — Star crashing into the ground, huge magical explosion with crystalline shimmer and rumble.

**Interface et portail**
35. `ui_ouvrir` (0,3 s) — Opening a leather-bound book menu, soft leather creak and paper flip, short.
36. `ui_fermer` (0,25 s) — Closing a leather-bound book softly, short muffled thump.
37. `ui_onglet` (0,15 s) — Single parchment page turn, very short and light.
38. `ui_equiper` (0,4 s) — Equipping an armor piece, short metal and leather clink.
39. `ui_achat` (0,5 s) — Coins dropping into a leather pouch, short pleasant jingle.
40. `ui_refus` (0,3 s) — Soft muted wooden knock, short negative interface sound, not harsh.
41. `ultime_pret` (0,8 s) — Ultimate ability ready, bright golden chime with a soft rising shimmer.
42. `portail` (1,5 s) — Magic portal opening, swirling whoosh with a deep hum and sparkles. (Nom déjà attendu par la 0.8.)
43. `portail_passage` (1,2 s) — Stepping through a magic portal, airy rushing swoosh ending in a soft muffled pop.

### Replis (rien ne devient muet si un fichier manque)
`attaque_<c>_2`, `_3` → `attaque_<c>` · `impact_<matiere>_N` → `coup` · `impact_lourd` → rien · `annonce_*` → rien · `mort_<id>` → `mort_monstre` · `mort_eclatement` → `mort_monstre` · `heros_touche` → `coup` · `heros_ko` → rien · ultimes → `critique` (Aube : `soin`) · `ui_*` et `ultime_pret` → `ui` · `portail`, `portail_passage` → `quete`.

---

## 7. Pour le programmeur-unity

Code écrit avec le modèle Fable, comme d'habitude. À faire **après la 0.9** (mêmes fichiers : `Actor.cs`, `Game.cs`, `Fx.cs`).

### Ordre conseillé
1. **Lot A, code seul, testable sans aucun fichier neuf** : états et combos (§ 3), déformations sur les images de repos (§ 1.3), arrêt sur image, recul après l'arrêt, secousse dirigée, flash, écrasement, chiffres (§ 2.1 à 2.3), morts (§ 2.5), préparations des monstres et interruption (§ 2.6), options (§ 8), réserve d'objets d'effet (§ 4).
2. **Lot B, les fichiers** : lecture de `heros_<classe>_attaque.png` (4 cases, profil gauche en miroir), de `fx_coups.png` et des 43 sons avec leurs replis. Rien d'autre à coder quand ils arrivent.

### Données
- `ClassDef` : `HitDef[] combo` (3 coups en mêlée, 1 pour un tireur) avec `windup`, `recover`, `power`, `arc`, `reachBonus`, `lunge`, `knock`, `moveCancel` ; remplace l'usage de `interval` pour l'attaque de base (`interval` reste pour l'IA si besoin).
- `MonsterDef` : `poids`, `matiere`, `flashColor`, `deathStyle` (Projete, Pouf, Eclabousse, Dissolution, Eclatement), et `windup` (existe) pour le champignon (0,35) et le slime (0,4), loup 0,3.
- Aucune donnée de sauvegarde ne change. Les options vont dans `Settings` (clés à part).

### Toutes les valeurs réglables au même endroit
Nouvelle classe statique `Feel` (fichier `Assets/Scripts/Feel.cs`) : durées d'arrêt sur image, délai entre deux arrêts, amplitudes et durées des secousses, fréquence d'oscillation (28 Hz), écrasements, inclinaisons, élans, reculs de base, durée de la fenêtre de combo (0,45 s), délai avant que la manette coupe la récupération, mémoire de l'appui (0,2 s), tailles, couleurs et durées des chiffres, délai de cumul (0,25 s), plafond de chiffres (14), budget d'effets (60 / 30), nombre de particules par cas, durées des morts, préparation et immunité d'interruption des monstres (0,35 s / 2 s), seuil du coup énorme (60 %). Les constantes actuelles qui font la même chose (`HitStop`, `HitStopCrit`, `FlashTime`, `DeathTime`, `SwingArc`, `SwingBuffer`, `KnockDecay`…) y déménagent.

### Points à surveiller
- `Game.Damage` fait aujourd'hui l'arrêt sur image, la secousse, le recul et le son : c'est là que se branchent les couches de son, le poids, la secousse dirigée et la règle « pas de nouvel arrêt pendant 0,08 s ».
- `Actor.Update` applique le recul **avant** de tester l'arrêt sur image : à inverser pour que le recul parte après l'arrêt.
- `Actor.LateUpdate` gère déjà `punch` et l'échelle : y mettre l'écrasement, l'inclinaison et le décalage d'image, sans toucher à `transform.position` (le vrai déplacement reste l'élan).
- Le flash blanc existe (`flash`, `Art.FlashMaterial`) : ajouter la couleur par monstre et le fondu.
- `Fx.Text` crée un `TextMesh` par chiffre : avec le cumul et le plafond, prévoir de réutiliser les objets.
- Le Cerf garde exactement son combat (dégâts, rythme) : seules l'anticipation visuelle, le flash rouge et la mort changent.

---

## 8. Confort : tout se coupe ou s'atténue

Onglet Options, 4 lignes de plus (enregistrées à part de la sauvegarde, comme les autres options) :

| Option | Choix | Effet |
|---|---|---|
| Secousses | Non / Douces / Normales | Douces = amplitudes x 0,5. L'ancien réglage « secousses » oui / non devient Normales / Non. |
| Arrêt sur image | Oui / Non | Non = aucun arrêt (le reste du coup ne change pas). |
| Effets | Complets / Réduits | Réduits = particules divisées par 2, pas de flaque, budget 30, flash plein écran du Cerf et bords rouges à moitié. |
| Chiffres de dégâts | Tous / Les miens / Aucun | Les miens = seulement le héros contrôlé et les dégâts qu'il reçoit. |

Par défaut : Normales, Oui, Complets, Tous. Si le test montre moins de 50 images par seconde sur l'iPhone 16e en meute, passer **Effets : Réduits** par défaut sur téléphone.

---

## 9. Essai demandé au testeur-qa

Question centrale : **le combat est-il plus tendu sans être plus confus ?**

1. **Réactivité** : filmer l'écran au ralenti (iPhone, 240 images/s). Entre le doigt qui touche et la pose Armé : 1 à 2 images de jeu au plus. Même chose pour l'esquive en plein coup 3.
2. **Combo au pouce** : garder le doigt sur Attaque 10 s avec chaque mêlée. Le coup 3 se reconnaît-il sans regarder les chiffres ? Le rythme 1-2-3 se sent-il ?
3. **Lisibilité** : Barbare + Prêtre + Archimage contre la meute 5 (5 slimes), puis contre la meute 4 (loups). Pendant une mêlée, demander au joueur : « où est le prochain danger ? ». Il doit montrer le monstre qui se prépare.
4. **Pourquoi j'ai pris ce coup** : après chaque coup reçu de plus de 10 % des PV, le joueur dit d'où il venait. Objectif : 9 fois sur 10.
5. **Cerf** : le piétinement et la charge se lisent-ils avant la zone rouge (cabré, tête baissée) ? La mort est-elle un moment ?
6. **Équilibre** : temps pour vider la meute 1 au niveau 1 avec chaque mêlée, avant et après : écart de ± 15 % au plus.
7. **Performances** : images par seconde dans Safari en meute avec Effets Complets, puis Réduits. Mémoire : la page ne se recharge pas après 10 minutes de jeu.
8. **Options** : chacune des 4 options a un effet visible, et rien ne reste (secousse, arrêt) quand on coupe.
9. **Sans les fichiers** : retirer une feuille d'attaque, `fx_coups.png` et quelques sons : le jeu marche et reste lisible.

---

## Hors de cette spec (reste de la 0.10 du cahier des charges)
Relever un héros K.O. en combat et compagnons qui sortent des zones rouges : à traiter à part (producteur, game-designer). Le butin qui jaillit et les élites sont dans la 0.9 ; cette spec dit seulement où ils se branchent (§ 2.2 et 2.5).

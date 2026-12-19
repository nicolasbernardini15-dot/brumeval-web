# La langue des Échos — spécification du système

Rédigé par le game-designer le 19 déc. 2026, pour le `programmeur-unity` (modèle Fable). Aucune ligne de code n'est touchée par ce document.
Liens : `specs/echos-bible.md` (narrative-designer, en cours : les mots, leurs glyphes, leur sens, les phrases) ; `specs/chapitre1.md` et `specs/chapitre1-textes.md` (le chapitre) ; `specs/chapitre1-cartes.md` (Galerie) ; `specs/encyclopedie-0.13.md` (onglet Encyclopédie).

**Partage des rôles** : la bible décide **quoi** (quels mots, quels glyphes, quelles phrases, quels monstres sont des Échos). Ce document décide **comment** (données, affichage, apprentissage, déblocages, sauvegarde). Les ids et les phrases donnés ici sont des exemples de forme : ceux de la bible les remplacent avant le code.

---

## 0. Ce que le joueur doit ressentir

- **Avant** : « Ils parlent. Ce n'est pas du bruit, c'est une langue. » Les premières bulles sont 100 % glyphes, belles et illisibles.
- **Le premier mot** : « J'ai compris quelque chose ! » Le glyphe se transforme sous ses yeux en un mot français, couleur de flamme.
- **Ensuite** : chaque bulle devient un petit puzzle (« … lumière … garder … »). Le joueur relit les vieilles phrases et elles ont changé. Le Lexique se remplit : « 6 / 40 ».
- **La récompense** : comprendre ouvre des choses (un coffre caché au chapitre 1 ; une porte, une faiblesse de boss, une quête cachée ensuite).
- Le combat reste roi : les bulles sont **rares, petites et brèves**. Jamais deux à la fois, jamais en rafale.

Rapport aux piliers : pilier 2 (le mystère, le fil rouge de toute l'histoire) et pilier 3 (une progression visible qui n'est ni un chiffre ni un objet).

---

## 1. Données (dans `Database`, nouveau fichier `Langue.cs`, classe partielle comme `Aspects.cs`)

### 1.1 Le mot
```csharp
public class WordDef
{
    public string id;               // « eco_lumiere ». Jamais renommé une fois livré (il est dans les sauvegardes).
    public int glyph;               // case de l'atlas UI/glyphes.png (0 à 63, rangée par rangée, en partant d'en haut à gauche)
    public string strokes = "";     // dessin de repli du glyphe (§ 2.3), tiré de la description de la bible
    public string sens = "";        // le mot français affiché à la place du glyphe : court, minuscules, sans article (« lumière », « garder »)
    public string gloss = "";       // une ou deux phrases pour le Lexique, une fois compris
    public string hint = "";        // indice pour le Lexique tant qu'il n'est pas compris ("" = aucun)
    public int order;               // ordre dans le Lexique (sinon : ordre de déclaration)
    // Source systémique : compris « à force de l'entendre » après N victoires sur ce monstre (0 = non).
    public string killMob = "";
    public int killCount;
    public string where = "";       // texte de la source quand elle n'en a pas un tout fait (scène scriptée), sinon calculé (§ 3.3)
}
```

### 1.2 La phrase
```csharp
public class PhraseDef
{
    public string id;               // « bark_eteignoir_1 », « pierre_galerie », « ancel_dernier »
    public string[] words;          // suite d'ids de mots, dans l'ordre de la langue des Échos (pas celui du français)
    public string tr = "";          // traduction complète en bon français, montrée seulement quand TOUS les mots sont compris ("" = jamais)
}
```
Tables : `Database.Words` (`Dictionary<string, WordDef>` + `List<WordDef> WordList` triée par `order`), `Database.Phrases` (`Dictionary<string, PhraseDef>`).

Règles :
- Une phrase de combat (bulle) : **2 à 4 mots**. Une phrase de dialogue, d'une pierre ou d'une inscription : **12 mots au plus**.
- Les phrases peuvent utiliser des mots qu'on ne peut pas encore apprendre (c'est voulu : au chapitre 1, la plupart des glyphes restent muets).
- Le compteur du Lexique est `connus / Words.Count`. Pour afficher « 6 / 40 » dès le chapitre 1, **les 40 mots sont déclarés dès maintenant** (id, glyphe, sens). Le `sens` d'un mot qu'on ne peut pas encore apprendre peut changer jusqu'au chapitre où il devient apprenable (il n'est dans aucune sauvegarde avant).
- Le glyphe est **toujours une image, jamais un caractère** : la police de la version web n'a ni étoiles ni symboles (constaté en 0.13). C'est la raison du choix de l'atlas.

### 1.3 Champs ajoutés aux données existantes (tous facultatifs, valeur par défaut = rien ne change)
| Classe | Champ | Rôle |
|---|---|---|
| `MonsterDef` | `bool echo` | C'est un Écho (fiche du Bestiaire : « Langue : écho », lien vers le Lexique) |
| `MonsterDef` | `string[] barks` | Phrases de bulle (engagement et repos, § 4.2) |
| `MonsterDef` | `string barkWake, barkP2, barkP3, barkEnd` | Boss : phrase à l'éveil, à la phase 2, à la phase 3, à la défaite (ou au « genou à terre » d'Ancel) |
| `PackDef` | `string bark` | Élite nommée : sa phrase à l'engagement (sinon une des `barks` du monstre) |
| `PropDef` | `string[] words` | Mots appris en le touchant (Pierre d'Écho, page) |
| `PropDef` | `string altCond`, `string[] altLines`, `string altFlag`, `string[] altWords` | Texte en deux états : si `altCond` est vraie au moment de lire, on lit `altLines`, on lève `altFlag` et on apprend `altWords` (déduction, § 3.1). Sert aussi au sceau du Puits fermé / ouvert demandé par `chapitre1-textes.md` § 9.5 |
| `NpcTalk` | `string[] words` | Mots expliqués par un PNJ (appris à la fin de la réplique) |
| `QuestDef` | `string[] rewardWords` | Mots appris en rendant la quête |
| `QuestDef` | `string cond` | Quête proposée seulement si `Game.Cond(cond)` (quête cachée, plus tard) ; vide = comme aujourd'hui |
| `ItemDef` | `string[] words` | Mots appris quand l'objet entre dans le sac pour la première fois (objet clé, page) |

Nouveau type d'objet à toucher : `PropEcho` (**numéro suivant** après ceux du chapitre 1 : 5 si `PropBrazier` vaut 4). Verbe par défaut « Déchiffrer ».

### 1.4 Dans les textes de dialogue
Une réplique (`Say`, `NpcTalk.lines`, `PropDef.lines`, `QuestDef.offer/done`…) peut contenir :
- `{e:phrase_id}` : une phrase des Échos, mot par mot.
- `{w:word_id}` : un seul mot (pierre de Rosette : « Sous le signe {w:eco_lumiere}, une main humaine a gravé : lumière. »).

Le reste de la réplique s'affiche comme du texte normal. **Une réplique sans accolade suit exactement le chemin d'aujourd'hui** (aucun risque pour les 700 lignes existantes).

### 1.5 Vérification au démarrage (éditeur : `Debug.LogError`, jeu : ignoré)
Chaque mot d'une phrase existe ; chaque `words`, `altWords`, `rewardWords`, `killMob` pointe vers quelque chose qui existe ; les cases de glyphe sont uniques et entre 0 et 63 ; aucune phrase de bulle de plus de 4 mots ni de dialogue de plus de 12 ; chaque `{e:…}` et `{w:…}` des textes existe. Un id inconnu s'affiche comme le glyphe de repli n° 0, sans planter.

---

## 2. Le glyphe : comment il est dessiné

### 2.1 L'image (facultative) : `Assets/Resources/UI/glyphes.png`
- **1024 x 1024, 8 x 8 cases de 128 px**, symboles **blancs** sur fond transparent, centrés, marge de 12 px dans chaque case. Le code les teinte. 40 cases servent, 24 restent libres pour l'avenir.
- Trait épais : **au moins 12 px sur 128** (le glyphe est souvent affiché à 20-30 points : un trait fin se casserait).
- Pas de halo dans l'image : la lueur est dessinée par le code derrière (`Art.UiGlow`), pour qu'elle suive la couleur.
- Découpe : le code lit la case `glyph` par ses coordonnées (`GUI.DrawTextureWithTexCoords`, comme `Hud.Part`) ; taille de case = largeur / 8, quelle que soit la taille réelle de l'image.
- Production : `directeur-artistique`, d'après les descriptions de la bible ; une planche se recentre case par case avec un script (même principe que `tools/ui_slice.py`). Chiffrage de tous les modèles et accord de Nicolas avant toute génération.

### 2.2 Coût mémoire
| Choix | Mémoire |
|---|---|
| Atlas 1024 x 1024 non compressé (pire cas sur Safari) | 4 Mo (une image de monstre) |
| Le même, compressé par la version web | environ 1 Mo |
| Avec mipmaps (seulement si les petits glyphes « grésillent » à l'écran) | + 33 % |
| Repli dessiné en code : 40 glyphes de 64 x 64 | 640 Ko, fabriqués à la demande |

Chargé à la première bulle ou à la première ouverture du Lexique, **gardé ensuite** (pas de rechargement en boucle). Réglage d'import : sans mipmaps, filtre bilinéaire, `Clamp`.

### 2.3 Repli dessiné en code (règle du projet : tout fichier de Resources est facultatif)
Si `UI/glyphes.png` manque, chaque glyphe est fabriqué une fois en 64 x 64 (même méthode que `Art.UiStar` : distance aux traits), mis en cache par numéro. Format de `WordDef.strokes`, sur une grille de 5 x 5 points (0 à 4, x vers la droite, y vers le bas), jetons séparés par des espaces :
- `x1y1x2y2` : un trait (« 0044 » = diagonale complète) ;
- `xyoR` : un cercle de centre (x, y), rayon R (1 ou 2) ;
- `xy.` : un point.

Exemple : `"2024 0242 22o1"` = une croix dans un cercle. Six jetons au plus. Trait de 5 px sur 64.
`strokes` vide : le code tire 3 traits d'après le numéro de glyphe (toujours le même dessin pour le même numéro, tous différents). C'est un **filet de sécurité**, pas l'aspect visé : Nicolas trouve en général mauvaises les images faites en code ; l'atlas est la cible.

### 2.4 Couleurs (une seule table en tête de `Langue.cs`)
| Élément | Sur fond sombre (bulles, Lexique, notifications) | Sur parchemin (dialogues) |
|---|---|---|
| Glyphe inconnu | bleu pâle lumineux `#9FDCFF`, lueur `#5FB8FF` à 35 % | encre bleu-vert `#1E5A68`, lueur `#7FD0E8` à 30 % |
| Mot compris | ambre `#FFC46E`, gras | brun flamme `#9A4A12`, gras, souligné de 2 px en bleu-vert (« c'était un glyphe ») |
| Glyphe dans le Lexique, pas encore compris (« silhouette ») | gris-bleu `#55606E` à 45 %, sans lueur | — |

Pourquoi : le bleu froid est la couleur du Guetteur et des Échos ; l'ambre est celle de la Veille. Comprendre, c'est rallumer une flamme. Le jaune et le bleu « de rareté » des objets ne sont jamais utilisés sur un mot (ce sont des teintes différentes, et les bulles ne montrent jamais d'objet).

---

## 3. Apprendre un mot

### 3.1 Les sources
| Source | Données | Quand le mot est appris | Chapitre 1 |
|---|---|---|---|
| **Pierre d'Écho** | `PropDef` `kind = PropEcho`, `lines` (avec `{e:…}` et `{w:…}`), `words` | Au premier toucher, juste avant d'ouvrir la lecture (l'animation se joue dans la lecture, § 5.3) | 1, Galerie |
| Page, gravure | `PropDef` `PropNote` + `words` | Première lecture | page 3 d'Ancel (exemple) |
| **Déduction** | `PropDef.altCond` + `altWords` | Lecture d'une inscription dont on connaît tous les mots sauf un : le dernier se devine (« Par le reste de la phrase, tu devines ce signe : … ») | 1, inscription secrète de la Galerie |
| PNJ | `NpcTalk.words` | À la fin de la réplique | 1 (exemple : Oriane ou Joris) |
| Victoires sur un type | `WordDef.killMob`, `killCount` (compteur existant de l'encyclopédie, `encMobKills`) | À la victoire qui atteint le seuil (`Game.OnKill`, après `EncKill`) | 1 (exemple : Éteignoir, 12) |
| Quête | `QuestDef.rewardWords` | Au rendu | 0 |
| Objet | `ItemDef.words` | Première entrée dans le sac | 0 (possible : lanterne de Lison) |
| Scène scriptée | appel `Game.LearnWords(ids, "s:<scène>")` | Où le script le dit | 0 |

Seuls comptent les victoires « avec récompense » (un invoqué ou un follet qui explose n'est pas compté, comme aujourd'hui). Les élites nommées ont leur propre compteur `id:nom` : elles ne comptent pas pour `killMob` (choix simple, dit sur la fiche).

### 3.2 La fonction unique
`Game.LearnWords(string[] ids, string source)` — tout passe par là :
1. Ignore les ids inconnus et les mots déjà compris (un 2e moyen d'apprendre un mot ne fait rien, sans message).
2. Ajoute les autres à `words` (ordre d'apprentissage) avec leur source, incrémente `wordsStamp` (les affichages refont leur mise en page), les met dans `freshWords` (§ 5.3, pas sauvegardé).
3. **Une seule notification par appel** (jamais une par mot : 3 notifications rempliraient la pile) : `ToastWord` dorée, 4,5 s, avec jusqu'à 3 petits glyphes à gauche qui se changent en mots : « Mot compris : lumière » ou « 3 mots compris : lumière, garder, nous ». Pendant un combat de boss : même chose (c'est court et à gauche).
4. Son `Sfx/mot_appris` (repli `aspect_recueil`, puis `quete`), une fois par appel.
5. Premier mot de la partie : astuce (`Tip`) « Les mots que tu comprends s'affichent traduits. Lexique : Encyclopédie. » (texte final : narrative-designer).
6. `RefreshMarkers()` et `UpdateObjective()` (une quête peut dépendre d'un mot), puis `Save()`. Les portes (`ExitGate`) et les objets sous condition (`Prop`) relisent déjà leur condition toutes les 0,5 s : rien d'autre à faire pour eux.

### 3.3 « Où on l'a appris » (texte calculé, jamais sauvegardé)
La sauvegarde garde une **clé de source**, le texte est refait à l'affichage (on peut donc retoucher les textes sans casser les parties) :
| Clé | Texte du Lexique | Lien |
|---|---|---|
| `p:<propId>` | « Pierre d'Écho — Galerie des Veilleurs » (nom de l'objet — nom de la carte) | fiche du lieu |
| `d:<propId>` | « Deviné : Inscription murale — Galerie des Veilleurs » | fiche du lieu |
| `n:<npcId>` | « Expliqué par Oriane, cueilleuse de joncs » | fiche du PNJ |
| `k:<mobId>` | « À force de les entendre : Éteignoir (12 victoires) » | fiche du monstre |
| `q:<questId>` | « Quête : La nuit bleue » | — |
| `i:<itemId>` | « Objet : Lanterne de papier » | fiche de l'objet |
| `s:<scène>` | `WordDef.where` | — |
| `old` | « Compris avant cette version du jeu » (conversion, § 7) | — |

---

## 4. Les bulles de combat

### 4.1 Forme (règle d'écran : le centre appartient à l'action)
- Dessinées par le `Hud` (IMGUI, passe Repaint), accrochées au-dessus de la tête du monstre (même hauteur que son nom, + 0,3 case), projetées avec `cam.WorldToScreenPoint` comme le portail et le coffre. **Aucun objet dans le monde**, aucune image en plus.
- Petit cadre sombre à 78 % (`Art.UiBox`, fond `#0F141E`, liseré bleu pâle à 50 %), petite pointe vers le monstre.
- Hauteur d'un mot : **22 points** (glyphe 22 x 22 ; mot compris en 17 points gras : jamais sous 14). Écart 5 points. Largeur 300 points au plus.
- Apparition 0,12 s (de 80 % à 100 % de taille, en fondu), disparition en fondu de 0,25 s.
- Durée : **1,6 s + 0,35 s par mot, 3,4 s au plus** (2 mots : 2,3 s ; 4 mots : 3,0 s).
- Gardée dans la zone sûre, sous la bande des portraits, de la barre de boss et des icônes, au-dessus des boutons. Si le monstre sort de l'écran, meurt ou qu'une fenêtre s'ouvre : fondu de sortie. Une bulle qui n'a pas pu commencer n'est **jamais mise en attente** (pas de rattrapage en rafale).
- Pas touchable (aucune interaction en combat).

### 4.2 Quand un Écho parle (réglages en tête de `Langue.cs`)
| Déclencheur | Chance | Qui parle |
|---|---|---|
| **Repos** : meute d'Échos pas encore alertée, héros contrôlé à 6-9 cases, monstre visible à l'écran | 35 %, une fois par meute et par visite | le membre le plus proche, une phrase de `barks` |
| **Engagement** : la meute passe à l'attaque | 50 %, une fois par meute et par visite | idem |
| Élite nommée qui engage | 100 % | `PackDef.bark`, sinon une `barks` |
| Boss : éveil, phase 2, phase 3, défaite | 100 % | `barkWake`, `barkP2`, `barkP3`, `barkEnd` |

Garde-fous :
- **Une seule bulle à l'écran.** Après sa fin, **8 s de silence** pour toutes les bulles (`EchoBarkGap`).
- Une bulle de boss passe toujours : elle remplace celle qui est affichée et ne tient pas compte du silence.
- Jamais deux fois de suite la même phrase pour un même type de monstre (on retient la dernière).
- Rien pendant un dialogue, un menu, une scène, le carton de chapitre.
- Combat refait d'un boss (règle de la 0.14) : bulles identiques (elles sont courtes ; le texte « La brume reforme le Veilleur… » reste une notification).
- Réglage : « Paroles des Échos : oui / non » dans Réglages (clé `brumeval_opt_bulles_echos`, oui par défaut). Coupe les bulles de repos et d'engagement, **jamais** celles des dialogues ni des pierres.

### 4.3 Calcul (script de simulation, 20 000 parties par carte)
Hypothèses : parcours et nombre de meutes de `chapitre1-cartes.md` ; 35 à 70 s entre deux meutes dans la Galerie ; la bulle de repos 5 à 6 s avant l'engagement.
| Carte | Bulles par visite (moyenne ; 95 % des parties) | Par minute | Écart minimal observé entre deux bulles |
|---|---|---|---|
| Galerie (9 meutes dont 2 élites, environ 9 min) | 6,7 ; 9 au plus | 0,7 | 29 s |
| Nuit bleue (exemple : 2 meutes d'Échos) | 1,3 ; 2 | 0,4 | 35 s |
| Ancel (120 s) | 4 | 1,9 | 30 s |

Lecture : environ une bulle par minute de donjon, jamais deux d'affilée ; le silence de 8 s empêche à lui seul « repos puis engagement » de la même meute (5-6 s d'écart). Le combat contre Ancel parle le plus, mais seulement à ses 4 moments clés, déjà annoncés par une notification.

---

## 5. Affichage d'une phrase (bulles, dialogues, Lexique : un seul code)

### 5.1 La mise en page
`EchoLine` (dans `Hud`, nouveau fichier `HudLangue.cs`) découpe une réplique en jetons : texte normal (mot par mot), glyphe, mot compris. Pour chaque jeton : sa largeur (glyphe = carré de la hauteur de ligne ; mot = taille du texte mesurée une fois) ; retour à la ligne quand ça déborde.
**Mise en cache** par (texte de la réplique, taille, `wordsStamp`) : rien n'est recalculé ni fabriqué à chaque image, sauf pendant une animation (§ 5.3). Les `GUIContent` et les chaînes des sens sont préparés une fois.

### 5.2 Dans les dialogues (parchemin)
- Ligne de 30 points (police 26), 3 rangées au plus dans le cadre actuel (128 points de haut) : ça tient 12 mots.
- Lettre par lettre comme aujourd'hui pour le texte ; un glyphe ou un mot compris apparaît **d'un coup**, 0,09 s par jeton. Toucher l'écran affiche la réplique entière, comme aujourd'hui.
- Quand **tous** les mots d'une phrase sont compris et que `tr` existe : la traduction complète s'affiche dessous, en italique, police 22, couleur d'encre à 75 %. C'est la récompense de la Pierre d'Écho au chapitre 1 (sa phrase devient entièrement lisible).
- Le nom au-dessus de la bulle reste celui du locuteur (« Ancel », « Pierre d'Écho »).

### 5.3 L'animation « mot compris »
`freshWords` : mots appris dont la transformation n'a pas encore été vue (session seulement). La première fois qu'un de ces mots est affiché (dialogue, bulle ou notification), son jeton se transforme, en **0,6 s** :
- 0 à 0,2 s : le glyphe s'éclaire (lueur qui passe de 35 % à 90 %), grossit à 125 % ;
- 0,2 à 0,45 s : le glyphe s'efface, une petite étincelle ambre monte de 6 points ;
- 0,25 à 0,6 s : le mot français apparaît en fondu, de 4 points plus bas à sa place ;
- la largeur du jeton passe de celle du glyphe à celle du mot (les jetons voisins glissent doucement).
Plusieurs mots frais dans la même phrase : l'un après l'autre, 0,3 s d'écart, dans l'ordre de lecture. Son facultatif par transformation : `Sfx/glyphe_traduit` (repli : aucun son). Puis le mot sort de `freshWords`.
Un mot appris sans être affiché nulle part (seuil de victoires atteint, sans bulle) se transforme dans la notification.

---

## 6. Le Lexique (6e sous-onglet de l'Encyclopédie)

**C'est la seule partie de l'encyclopédie à découverte progressive** (exception assumée à la règle de la 0.14 : c'est le cœur de l'histoire, et « ce que veut dire ce signe » est précisément ce qu'on cherche).

- Sous-onglet n° 5 (`EncLex`, `EncTabCount = 6`), nom « Lexique » (court et long identiques). Clé de fiche `w:<id>` (`EncTabOf('w')`), pour les liens depuis le Bestiaire. `encFilter` passe à 6 valeurs.
- Ligne d'en-tête à la place de `EncHeadLine` : « La langue des Échos : **6 / 40** mots compris. »
- Pastilles : Tous · Compris · À découvrir.
- **Grille** : 40 cases (8 colonnes x 5 rangées en 16:9, cases de 56 à 96 points comme les autres onglets). Compris : glyphe lumineux bleu pâle, sens en ambre dessous. Pas encore compris : glyphe en silhouette (§ 2.4), case du nom vide. Le glyphe est visible même inconnu : le joueur le reconnaît dans les bulles.
- Petit point doré sur la case d'un mot appris pendant la session et pas encore ouvert, et sur la plaque « Lexique » (session seulement, non sauvegardé ; aucun point ailleurs, l'encyclopédie 0.14 n'en a plus).
- **Fiche d'un mot compris** : grand glyphe (96 points) ; sens (titre, ambre) ; `gloss` ; « Compris : » + texte de la source (§ 3.3, lien) ; « Entendu chez : » monstres dont les `barks` ou les phrases de boss contiennent ce mot (liens vers le Bestiaire) ; « Phrases » : jusqu'à 4 phrases qui le contiennent, affichées comme en jeu (jetons mêlés, nouveau type de ligne `RowEcho`), avec leur `tr` si elle est entièrement comprise.
- **Fiche d'un mot pas encore compris** : silhouette ; « Sens inconnu » ; `hint` s'il existe (« Les Ciriers le répètent sans cesse. ») ; si `killMob` : « Éteignoirs vaincus : 7 / 12 » (le joueur voit la progression) ; « Entendu chez : » (liens).
- Bestiaire : fiche d'un Écho, ligne « Langue : écho — 3 mots compris sur 7 entendus chez lui » avec lien vers le Lexique filtré (pastille « Tous », la grille fait clignoter ses mots 1 s).
- Ouverture directe : toucher la notification « Mot compris » ouvre le Lexique sur ce mot (souhaitable ; si le code des notifications ne le permet pas simplement, « plus tard »).
- Images : glyphes seulement (l'atlas), aucune grande image.

---

## 7. Déblocages par traduction

### 7.1 Conditions (`Game.Cond`, une ligne par forme)
| Forme | Vraie si |
|---|---|
| `mot:<id>` | ce mot est compris |
| `mots:<n>` | au moins n mots compris |
| `phrase:<id>` | tous les mots de la phrase sont compris |
| `!<condition>` | la condition est fausse (générique) |
| `a&b&c` | toutes vraies (générique ; on découpe sur `&` avant le reste) |

Elles servent partout où `Cond` sert déjà : `ExitDef.cond` (porte secrète couverte de brume), `PropDef.cond` (objet qui apparaît, avec son onde dorée), `NpcTalk.cond` (réplique), `QuestDef.stepConds`, et les nouveaux `PropDef.altCond`, `QuestDef.cond`.
Rappel de la règle de la 0.14 : un déblocage ne teste jamais « le monstre est-il debout ».

### 7.2 Le déblocage du chapitre 1 : l'inscription de la Galerie (exemple de données)
Moment voulu : le joueur sort de la Pierre d'Écho avec 3 mots neufs, passe devant un mur gravé qu'il ne pouvait pas lire à l'aller… et le lit.
```csharp
// Pierre d'Écho (sur le chemin, PropEcho) : apprend 3 mots ; sa phrase devient entièrement lisible.
Props["pierre_galerie"] = new PropDef { id = "pierre_galerie", name = "Pierre d'Écho", verb = "Déchiffrer", kind = PropEcho,
    lines = new[] { "(texte de la bible)", "{e:pierre_galerie}" }, words = new[] { "eco_a", "eco_b", "eco_c" }, sfx = "pierre_echo" };
// Inscription (dans une alcôve, PropNote) : illisible avant la pierre ; après, on devine le dernier mot et une dalle bouge.
Props["inscription_galerie"] = new PropDef { id = "inscription_galerie", name = "Inscription murale", verb = "Lire", kind = PropNote,
    lines = new[] { "{e:inscription_galerie}", "(tu ne comprends pas)" },
    altCond = "mot:eco_a&mot:eco_b&mot:eco_c",
    altLines = new[] { "{e:inscription_galerie}", "(tu devines le dernier signe ; une dalle se descelle)" },
    altFlag = "inscription_lue", altWords = new[] { "eco_d" } };
// Coffre de l'alcôve : invisible tant que l'inscription n'est pas comprise.
Props["coffre_inscription"] = new PropDef { id = "coffre_inscription", name = "Niche descellée", verb = "Ouvrir", kind = PropChest,
    cond = "flag:inscription_lue", item = "potion_soin_grande", count = 3, item2 = "potion_mana_grande", count2 = 1 };
```
- `altFlag` est levé **au moment où l'on lit** (pas dès que la condition devient vraie) : le coffre apparaît sous les yeux du joueur, pas à l'autre bout de la carte.
- Contenu du coffre : 3 grandes potions de soin et 1 grande potion de mana (165 or de valeur, prix de Mahaut). Juste avant Ancel, qui demande 3 à 5 potions (`chapitre1-equilibrage.md` § 9.2) : utile tout de suite, sans gonfler l'économie (5 % de l'or de l'acte III).
- Cases de la pierre, de l'inscription et de la niche : `level-designer` (table `PLANNED` de `tools/maps.py`, Galerie). Contrainte : l'inscription est **sur le chemin aller** (on la voit illisible) et la pierre **plus loin** (on revient la lire, 10 cases de détour au plus).

### 7.3 Formats prêts pour plus tard (rien à coder au chapitre 1)
- **Faiblesse de boss** : `MonsterDef.weakCond`, `weakDmg` (+ part de dégâts subis), `weakTip` (astuce à l'éveil). Repère : +10 % (un brasier d'Ancel). À valider avec le `combat-designer` avant tout usage.
- **Quête cachée** : `QuestDef.cond = "phrase:…"` (le PNJ n'a de marqueur de quête que si la condition est vraie).
- **Porte secrète** : `ExitDef.cond = "mot:…"` avec ses cases `gate` (la brume existante se lève).

---

## 8. Sauvegarde

Champs en plus dans `SaveData`, rien de renommé :
```csharp
// Bêta « langue des Échos » : mots compris (ordre d'apprentissage) et clé de leur source (même ordre, § 3.3).
public List<string> words = new List<string>();
public List<string> wordSrc = new List<string>();
```
- `FileVersion` passe à **8**. Si le code du chapitre 1 change aussi la version, **une seule montée à 8** pour les deux.
- Chargement : un id de mot inconnu est ignoré ; `wordSrc` plus court que `words` : source `old`.
- **Rattrapage** (fichier < 8, une fois au chargement, sans animation ni son) : on apprend les mots dont la source est déjà remplie — drapeau `prop_<id>` levé pour une pierre ou une page, drapeau d'une `NpcTalk` déjà dite, quête rendue, objet possédé ou déjà obtenu (`encItemIds`), compteur de victoires atteint. Une seule notification : « Lexique : 2 mots déjà compris. » Les mots appris par déduction ne se rattrapent que si `altFlag` est levé.
- Une sauvegarde 8 ouverte par une version plus ancienne : `JsonUtility` ignore les deux champs, rien ne casse.
- Taille : 40 mots et 40 sources ≈ 1,5 Ko de plus au pire.
- `freshWords`, les points dorés du Lexique, la dernière phrase par monstre, les « une fois par meute » : **non sauvegardés**.

---

## 9. Touches, tactile, performances

- **Clavier** : aucune touche nouvelle. L = Encyclopédie (elle rouvre le dernier sous-onglet, donc le Lexique). Dans un dialogue, Espace / E / toucher : comme aujourd'hui.
- **Tactile (iPhone 16e, horizontal)** : bulles non touchables ; cases du Lexique de 56 points au moins ; 6 plaques d'onglets dans la largeur (« Lexique » est court, le nom court suffit en 4:3). Toucher une phrase dans une fiche du Lexique ne fait rien (pas de piège au doigt).
- **Coût par image** : une bulle = au plus 4 glyphes + 4 lueurs + 4 textes + le cadre (une douzaine de dessins). Dialogue : 12 jetons au plus. Lexique : 40 cases x 2 dessins (comme le Bestiaire). Aucune allocation par image hors animation (mise en page en cache).
- **Raccourcis de test (éditeur, `DebugCheats.cs`)** : F12 = apprendre le prochain mot apprenable ; Maj + F12 = oublier tous les mots ; Ctrl + F12 = faire parler l'Écho le plus proche (ignore la chance et le silence).

---

## 10. Cas limites

| Cas | Comportement |
|---|---|
| Mot appris pendant qu'une bulle ou une réplique le montre | La mise en page est refaite (`wordsStamp`), le jeton se transforme sur place |
| Deux sources pour le même mot | La première gagne ; la seconde ne dit rien (la réplique du PNJ reste, elle) |
| Seuil de victoires atteint par un combat refait | Normal : les victoires refaites comptent (le compteur existe déjà) |
| Monstre invoqué, follet qui explose | Ne compte pas, ne parle pas en mourant |
| Monstres proches pendant la lecture de la Pierre d'Écho | La lecture est un dialogue : le jeu attend l'interface (`Hud.Blocking`), comme pour une page. À vérifier par le `testeur-qa` : si un objet à toucher peut être lu en plein combat, n'en proposer le verbe qu'hors combat (règle de « Ramasser ») |
| Toucher la pierre une 2e fois | Relit les mêmes lignes (désormais traduites), n'apprend rien |
| Atlas absent, ou glyphe hors de l'atlas | Repli dessiné (§ 2.3) |
| Bulle d'un monstre au bord de l'écran | Décalée vers l'intérieur de la zone sûre ; si la tête est hors écran, pas de bulle |
| Réglage « Paroles des Échos : non » | Bulles de repos et d'engagement coupées ; boss, dialogues, pierres, notifications inchangés |
| Phrase entièrement comprise sans `tr` | Les mots traduits suffisent, pas de ligne en dessous |
| Écho d'élite tiré au hasard (1 meute sur 3) | Il parle comme sa meute (pas de phrase à lui) |

---

## 11. Chapitre 1 : ce qu'il faut, et rien de plus

### 11.1 Rythme d'apprentissage visé (exemple chiffré, mots et sources finales : bible)
Repère : chapitre de 70 min ; il faut que le système commence tôt, sinon il ne vit que 15 minutes.
| Minute (joueur qui découvre) | Moment | Lexique |
|---|---|---|
| ≈ 22 | Premières bulles d'Échos (acte II, au Marais) : glyphes seuls | 0 / 40 |
| ≈ 30 | Un PNJ explique un mot qu'il entend chaque nuit (`NpcTalk.words`) | 1 |
| ≈ 40 | Page 3 d'Ancel (ossuaire de la chapelle) : il a noté un glyphe et son sens | 2 |
| ≈ 53 | 12e Éteignoir vaincu (8 la nuit + la 1re meute de la Galerie, calculé sur `chapitre1-cartes.md`) : « à force de les entendre » | 3 |
| ≈ 57 | **Pierre d'Écho** de la Galerie : 3 mots, première phrase entièrement comprise | 6 |
| ≈ 58 | Inscription (retour sur ses pas) : 7e mot deviné, niche, potions | 7 (facultatif) |
| ≈ 66 | Ancel : sa dernière phrase, dont on comprend **un** mot | 6 ou 7 |

Ce rythme suppose qu'au moins un type de monstre de l'acte II est un Écho. Si la bible n'en met qu'à l'acte III, le 1er mot arrive vers la 50e minute : à signaler au producteur.
Un mot appris par les victoires est aussi « entendu » : sur 12 Éteignoirs, avec les réglages du § 4.2, le joueur voit en moyenne 2 à 3 bulles d'Éteignoir avant de le comprendre (le mot visé doit être dans la plupart de leurs `barks`).

### 11.2 Code
1. `Langue.cs` (données, vérification, `Cond`, `LearnWords`, rattrapage) et `HudLangue.cs` (mise en page des jetons, bulles, animation, `ToastWord`).
2. Champs du § 1.3, `PropEcho` (verbe, lueur bleue avant lecture, ambre après ; image facultative `Sprites/pierre_echo.png`, repli : lueur seule sur la pierre peinte), `altCond` / `altLines` / `altFlag` / `altWords`.
3. Accolades `{e:…}` et `{w:…}` dans `Hud.DrawDialogue` (chemin actuel inchangé sans accolade).
4. Bulles de combat (§ 4) et réglage « Paroles des Échos ».
5. Lexique (§ 6) et ligne « Langue : écho » des fiches du Bestiaire.
6. Sauvegarde (§ 8), raccourcis de test (§ 9).

### 11.3 Données (dans `Database`, d'après la bible)
- 40 `WordDef` (dont 6 ou 7 apprenables au chapitre 1) avec `strokes`.
- Phrases : 2 ou 3 `barks` par type d'Écho, 3 ou 4 phrases par boss Écho, la Pierre d'Écho, l'inscription, la dernière phrase d'Ancel (environ 20 phrases).
- `echo = true` et phrases sur les monstres que la bible désigne.
- Props `pierre_galerie`, `inscription_galerie`, `coffre_inscription` ; cases par le `level-designer`.
- Textes du Lexique (`gloss`, `hint`) : narrative-designer.

### 11.4 Ressources (toutes facultatives, chiffrage de tous les modèles et accord de Nicolas avant génération)
| Fichier | Contenu | Repli |
|---|---|---|
| `UI/glyphes.png` | Atlas 1024 x 1024, 8 x 8 cases, 40 glyphes blancs (§ 2.1) | dessin en code |
| `Sprites/pierre_echo.png` | Pierre dressée couverte de glyphes, 512 x 512 transparent (si la pierre n'est pas peinte dans la carte de la Galerie) | lueur sur la carte peinte |
| `Sfx/mot_appris.ogg` | Carillon chaud qui « s'ouvre », 1 s | `aspect_recueil`, puis `quete` |
| `Sfx/glyphe_traduit.ogg` | Tintement très bref (0,2 s), joué à chaque transformation | aucun son |
| `Sfx/echo_voix_1` à `_3.ogg` | Murmures sans mots, 0,6 s, avec une bulle de combat (1 sur 2 au plus) | aucun son |
| `Sfx/pierre_echo.ogg` | Résonance de pierre qui s'éveille | `quete` |

---

## 12. Plus tard (chapitre 2 et suivants)
- Les 33 autres mots deviennent apprenables ; d'autres Pierres d'Écho, chacune plus longue.
- Faiblesses de boss, portes secrètes, quêtes cachées par traduction (formats du § 7.3).
- Parler aux Échos : un choix de réponse en glyphes connus (un dialogue où le joueur compose 2 mots) — à concevoir.
- Un Écho qui ne fuit pas si on lui dit le bon mot (chemin non violent) — à concevoir avec le narrative-designer, cohérent avec la révélation (les Échos sont l'ancienne forme des humains).
- Voix des Échos (une langue chantée générée) : seulement si Nicolas le veut, avec chiffrage.
- Toucher une bulle d'un dialogue pour ouvrir la fiche du mot (appui long).

---

## 13. À signaler
- **combat-designer** : aucun chiffre de combat ne change au chapitre 1 (ni dégâts, ni PV, ni durée de boss). Les bulles ajoutent seulement 4 moments parlés au combat contre Ancel, aux instants déjà annoncés. La faiblesse de boss (§ 7.3) sera à valider avant tout usage.
- **level-designer** : 3 cases dans la Galerie (pierre, inscription, niche), contrainte du § 7.2.
- **narrative-designer** : la bible fournit pour chaque mot `id`, `sens` (un mot, minuscules), une description de glyphe utilisable en `strokes`, `gloss`, `hint` ; et les phrases (2 à 4 mots en combat, 12 au plus ailleurs). Ids figés dès la livraison d'un mot apprenable.
- **producteur** : le système passe après le code du chapitre 1 ou avec lui (mêmes fichiers : `Database.cs`, `Game.cs`, `Hud.cs`, `HudEncyclopedie.cs`) ; une seule montée de version de sauvegarde.

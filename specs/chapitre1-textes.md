# Chapitre 1 — Textes (lot 1 de `specs/chapitre1.md` § 3) — version 2

Écrit par le narrative-designer le 19 déc. 2026. Version 2 le même soir : intrigue des Échos. Aucun fichier de code
touché. La vérité de toute l'histoire est dans `specs/echos-bible.md` ; ce document ne donne que ce qui se lit et
s'entend au chapitre 1.

## 0. Ce qui change dans la version 2

**Nouveau**
1. **Les Échos entrent au chapitre 1** (§ 10). 6 monstres sont des Échos : Lanternier noyé, Sonneur noyé, Armure en
   veille, Cirier pâle, Passeur noyé, le Veilleur sans visage. Ils parlent en glyphes (bulles), avec une traduction
   cachée qui s'affiche mot par mot quand le joueur connaît les mots. La faune et les choses de brume ne parlent pas.
   Chaque fiche du bestiaire reçoit une famille (§ 7.1).
2. **6 mots à apprendre** (§ 11) : « ess » (trois, Oriane), « oun » (rentrer, Maëlle), « aul », « ten », « han »
   (flamme, tenir, porte : Pierre d'Écho de la Galerie), « kel » (fermé, Bram). Les 5 premiers sont sur le chemin
   principal.
3. **La Pierre d'Écho de la Galerie** (§ 4.3), étape obligatoire de `q_oeil`.
4. **La berceuse de Maëlle**, chantée à l'aube de la nuit bleue (§ 4.1), scène obligatoire.
5. **La dernière phrase d'Ancel**, en glyphes, dont on ne comprend que « rentrer » (§ 4.5). Elle revient comme tout
   dernier texte du chapitre (§ 5.5).
6. **Le Carnet des Échos** (§ 12), dans l'onglet Quêtes (pas dans l'Encyclopédie, qui reste complète dès le début).
7. **Textes nouveaux** : introduction (§ 3.0) ; Gaël et « mour » (§ 3.7) ; Oriane, offre et rendu de
   `q_balises` (§ 3.8) ; signe sur la lanterne du Cerf (§ 3.9) ; Gaël au matin (§ 4.2) ; socle effacé (§ 4.3) ;
   cris d'Ancel (§ 4.4) ; Maëlle, Aubin, Sibre et Bram en épilogue (§ 4.7) ; lanterne du Passeur (§ 4.1).

**Modifié**
- `q_oeil` : une étape de plus (Pierre d'Écho). `q_fer` : Bram donne le mot « kel ». `q_rallumer` : deux lignes de
  fin. Page 2 : « ess » ; page 4 : Ancel parle de la langue. Révélation d'Ancel : 2 bulles à la fin. Épilogue de
  Maëlle. § 1 (continuité), § 2 (voix), § 7 (encyclopédie), § 8 (messages), § 9 (points 10 à 15).

**Aligné sur `specs/chapitre1-equilibrage.md`** (validé) : chiffres de `q_lison`, `q_tourbe`, `q_nuit`, `q_fer`
(3 fers à 75 %), `q_sceau` (60 %) ; **Obole du Passeur** (amulette, id `obole_passeur`) à la place de l'Anneau du
Passeur ; renforts du Passeur = Éteignoirs ; mouchage du brasier le plus proche d'Ancel, +15 % par brasier ; messages
« Dans le noir, il s'emballe ! », « Il hésite… », « Les brasiers se rallument seuls. », fin d'un combat refait ;
lanterne du Passeur pour le refaire (ancien point 9.7, réglé).

**Inchangé** : tous les ids existants, la structure des actes, les autres textes de la version 1.

Règles suivies :
- une bulle = 2 lignes au plus sur l'iPhone à l'horizontale (100 caractères au plus, la plupart sous 90) ;
- le héros ne parle pas : les PNJ réagissent à ce qu'il a « dit » hors champ ;
- aucun accord au genre du héros ;
- `[Récit]` = ligne de narration, sans nom au-dessus de la bulle (§ 9, point 1) ;
- `[[ … ]]` = bulle en glyphes (§ 12.2). Un Écho dit 1 à 4 glyphes, jamais plus.

Lieux, objets à toucher et sorties : à placer et valider par le `level-designer`. Chiffres : `game-designer`.

---

## 1. Fiche de continuité

### 1.1 Ce que le joueur apprend, et où
| Révélation | Où | Qui |
|---|---|---|
| Des Échos vivent dans la brume et parlent avec de la lumière | Introduction | Récit |
| Ancel est le Veilleur disparu ; Orso a fait sa Veille avec lui, il est resté en haut | Acte I, après le Cerf | Orso |
| Un signe de lumière tremble sur la lanterne brisée du Cerf | Acte I, Cerf vaincu | Récit (v2) |
| L'homme sans visage a déjà rendu sa lanterne à Lison ; il répare ce qu'il touche | Acte I | Lison (`q_lison`) |
| La flamme penchait vers le nord il y a vingt ans ; Ancel est descendu seul exprès | Acte I | Page 1 |
| Brumeval croit que les Échos « répètent tout » | Acte II | Oriane (v2) |
| Les passeurs comptaient avec un mot du marais : « ess », trois | Acte II | Oriane (v2), Ancien Lanternier |
| Gaël croit que « mour », le mot des Échos, veut dire mourir | Acte II | Gaël (v2) |
| Joris, le passeur, a fait traverser Ancel et devait revenir le chercher | Acte II | Page 2, Oriane, Gaël |
| « Quelqu'un, derrière, attend qu'on éteigne tout » | Acte II | Page 3 (existe) |
| Le village fait le même rêve : une lumière au nord qui attend une réponse | Acte II | Mahaut (`q_tourbe`) |
| La flamme mère revient bleue ; elle ne se laisse pas souffler | Fin de l'acte II | Orso (`q_avaleuse`) |
| La berceuse des nuits de brume ; « oun » veut dire rentre ; un mot doublé, c'est pour tout le monde | Acte III, aube | Maëlle (v2) |
| Le Passeur noyé est Joris ; il criait le compte des passeurs | Acte III, matin | Orso, Gaël |
| Les armures des Veilleurs étaient forgées pour « tenir fermé » ; le trait s'appelle « kel » | Acte III | Bram (`q_fer`) |
| Une Pierre d'Écho : le même texte en glyphes et en vieux parler ; flamme, tenir, porte | Acte III, Galerie | Pierre (v2) |
| Ancel est vivant (encre fraîche) ; il ne fallait rien allumer de bleu ; il a déjà entendu les mots des Échos, enfant | Acte III, Galerie | Page 4 |
| Statue au nom d'Ancel, gravé récemment, sans nombre d'hivers | Acte III, Galerie | 4e lanterne |
| Le signe du sceau est aussi sur un socle de Veilleur dont le nom a été effacé | Acte III, Galerie | Socle (v2, facultatif) |
| Les armures disent « Tiens fermé » : le poinçon de Bram | Galerie, Salle de l'Œil | Armures (v2) |
| Le Veilleur sans visage, quand il résiste, dit « Tenir. Tenir. » | Salle de l'Œil | Ancel (v2) |
| Ancel = la silhouette ; il a tenu la porte vingt ans ; il a pendu sa lanterne au Cerf ; le phare bleu était le signal ; le Guetteur regarde depuis le nord ; les balises étaient une ligne de garde | Acte III, fin | Ancel (scène) |
| Ancel part en écrivant une phrase dont on ne lit que « rentrer » | Acte III, fin ; dernier texte du chapitre | Ancel (v2) |
| Ancel avait dit à Orso : « Si un jour elle brûle bleu, souffle-la » | Acte III, retour | Orso (`q_oeil`) |
| Orso avait dix-sept ans ; il a attendu trois nuits, comme Joris, puis plus personne | Acte III, retour | Orso (`q_pages`) |
| À travers un éclat du sceau : de la neige, des feux sur des tours | Acte III | Aubin (`q_sceau`) |
| Les Pierres d'Écho servaient « à parler à la brume », croit-on ; Aubin en doute | Épilogue | Aubin (v2) |
| Maëlle avait choisi Ancel pour la Veille ; elle a choisi le héros, pas au hasard | Épilogue | Maëlle |
| Une lumière bleue répond au phare doré, au nord | Fin | Scène finale |

### 1.2 Ce qui reste caché (chapitres suivants, voir la bible)
- Ce que crient les Échos : « Rentrez avant la nuit », le dernier vers de la berceuse (ch. 2). « Mour » = nuit.
- Que les Échos sont des gens, et que leur signe est leur nom (ch. 3).
- Que leur langue est l'ancienne langue de Brumeval (ch. 4 ; indices au ch. 1).
- Qu'Ancel a rapporté le héros, enfant, de la brume (ch. 3). Sa dernière phrase le dit déjà.
- Qui est le Guetteur : le signe du sceau veut dire « Veilleur » (ch. 4).
- Les feux sur des tours, dans la neige ; la lumière qui a répondu.
- Pourquoi Maëlle choisit les Veilleurs, et ce que l'Emblème d'éveil éveille.
- Ce qu'Ysolde range à part ; de qui elle tient sa recette.
- Le Colporteur, qui arrive quand la lanterne faiblit.
- Le passage de brume au fond de la Salle de l'Œil, « vers le nord ».
- Ancel, resté derrière la porte.

### 1.3 Ce que chacun sait (et ne dit pas)
| PNJ | Sait | Cache ou tait |
|---|---|---|
| Maëlle | Que la Veille sert à garder quelque chose ; ce que l'Emblème éveille ; la berceuse, sans son sens, sauf « oun » | Elle a choisi Ancel, et choisi le héros pour une raison ; elle sait que les Échos sont des gens |
| Orso | La nuit d'il y a vingt ans ; la consigne d'Ancel sur la flamme bleue | Sa honte : il n'est jamais descendu |
| Oriane | Les 32 balises, Joris, Ancel ; le compte des passeurs | Elle comptait les balises « pour qu'il les retrouve en remontant » |
| Gaël | Joris, ses poissons tournés vers le nord ; le compte des passeurs | Superstitions ; il croit que « mour » veut dire mourir |
| Sibre | Les portails respirent ; un portail au fond de la Salle de l'Œil retient son souffle | Ses arches portent un signe qu'il ne sait pas lire |
| Bram | Son père forgeait les armures des Veilleurs ; le trait des vieux forgerons, « kel » | Il ne savait pas pourquoi « tenir fermé » ; il l'apprend avec le joueur |
| Aubin | Ce que gardent les pierres ; les Pierres d'Écho « pour parler à la brume » | Il a vu le nord dans un éclat ; il doute de l'explication |
| Mahaut | Le rêve commun du village | Elle le fait aussi |
| Lison | L'homme sans visage est gentil | Rien : elle dit tout, personne ne la croit |

---

## 2. Voix des PNJ (rappel pour la réécriture future)
| PNJ | Voix |
|---|---|
| Maëlle | Proverbes sur la brume, calme, dit « petit ». Ne répond jamais à une question directe. Chante quand elle a peur. |
| Orso | Phrases très courtes, répète (« Jamais. », « Elle chauffe. »). Compte en années. Culpabilité. |
| Oriane | Compte tout : planches, balises, jours, barques. Compte « ess » quand c'est trois. |
| Sibre | Parle des portails comme de dormeurs : souffle, respiration. |
| Gaël | Superstitions, le nord, « Chut ». Sûr de lui sur ce qu'il ne comprend pas. |
| Bram | Métal, poinçons, phrases d'artisan. Bourru, juste. |
| Mahaut | « Presque. » Humour sec. |
| Aubin | Pierres qui gardent, ce qui se voit et ne se dit pas. Pose la question que personne ne pose. |
| Lison | Logique d'enfant, phrases directes, « t'as ». |
| Ancel | Phrases usées, lentes, comme quelqu'un qui n'a pas parlé depuis vingt ans. Aucune plainte. À la fin, plus que des lueurs. |
| Les Échos | 1 à 4 glyphes. Jamais d'explication : un ordre, un appel, une promesse, un compte. Ce qu'ils disaient de plus important, de leur vivant. |

---

## 3. Actes I et II : ajouts

### 3.0 Introduction (`Hud.Intro`) — modifiée (v2)
Une bulle ajoutée (la 2e), les autres inchangées :
1. « Brumeval vit sous la brume depuis toujours. Une lanterne la tient à distance. »
2. « Dans la brume rôdent les Échos. Ils parlent avec de la lumière, et personne ne les comprend. »
3. « Chaque hiver, deux jeunes passent la Veille : une nuit de garde au phare. Cette année, c'est ton tour. »
4. « Mais ce matin, la lanterne s'est éteinte. Seule. »
5. « Maëlle l'Ancienne t'attend au nord-ouest du village. Suis la flèche dorée. »

### 3.1 Orso, binôme d'Ancel (acte I, après le Cerf)
`NpcTalk` d'Orso, `cond = "quest:q_cerf"`, `flag = "vu_orso_binome"` :
1. « Maëlle m'a parlé de la lanterne, aux bois du Cerf. »
2. « On avait la même, Ancel et moi. Cet hiver-là, c'est avec lui que j'ai fait ma Veille. »
3. « Il est descendu. Moi, je suis resté là-haut. Il me l'avait demandé. »

### 3.2 Lison : la lanterne de papier (acte I)
Quête `q_lison` au § 5.4. Objet à toucher aux pierres levées de la Lisière (`level-designer`) :

`PropDef` proposé : `id = "lanterne_lison"`, `name = "Lanterne de papier"`, `verb = "Ramasser"`, `kind = PropNote`,
`item = "lanterne_papier"`, `cond = "quest:q_cerf"`.
- « Une lanterne de papier, coincée entre deux pierres levées. Elle n'a pas pris l'eau. »
- « Le papier déchiré a été remplacé par une page pliée, couverte d'une écriture serrée. »
- « On y lit le mot « nord ». Le reste est trop serré pour le lire ici. »

La page est donnée par Lison au rendu (§ 5.4 et § 9, point 2).

Apparition facultative de la silhouette (spec § 2.6), près des pierres, après le Cerf : notification « Une
silhouette, entre les pierres. Elle n'y est plus. Un signe flotte encore dans l'air. », puis la phrase
`[[ven]]` s'inscrit au Carnet (traduction cachée : « Viens. »).

### 3.3 Joris, le passeur (acte II)
Page 2 sur l'îlot secret (§ 6). Répliques dites une fois :

Oriane, `cond = "item:page_ancel_2"`, `flag = "vu_oriane_joris"` :
1. « Joris ? Il faisait traverser les Veilleurs. Il n'a jamais refusé personne. »
2. « La troisième nuit, il est reparti chercher Ancel. Je compte tout. Sa barque, je ne l'ai jamais recomptée. »

Gaël, `cond = "item:page_ancel_2"`, `flag = "vu_gael_joris"` :
1. « Joris… Ne dis pas ce nom au bord de l'eau, petit. Elle écoute. »

Apparition facultative sur l'îlot : « Quelqu'un était assis là. Il n'y a plus personne. », puis `[[tem]]` au Carnet
(traduction cachée : « J'attends. »).

### 3.4 Sibre, après l'Avaleuse (acte II, avant le rendu)
`NpcTalk`, `cond = "boss:avaleuse"`, `flag = "vu_sibre_crypte"` :
1. « Tu as vu la crypte. Pas ce qu'il y a derrière. Pas encore. »

### 3.5 Le phare bleu qui ne s'éteint pas
Rendu modifié de « Ce que boit la brume » (§ 5.1). Le rendu ne finit plus le jeu : il lève le drapeau « phare
bleu », puis Orso propose aussitôt « La nuit bleue » (§ 5.2).

### 3.6 Page 3 (existe)
Inchangée. Seul le nom affiché change (l'id `page_ancel` ne bouge pas) : « Journal d'Ancel, page 3 ».

### 3.7 Gaël et « mour » (acte II) — nouveau (v2)
`NpcTalk` de Gaël, `cond = "quest:q_balises"`, `flag = "vu_gael_mour"` :
1. « Tu les as entendus, au marais ? Ils soufflent tous le même mot. « Mour ». »
2. « Mourir, petit. Pas besoin de savoir lire pour comprendre ça. »

(Faux : « mour » veut dire nuit. Corrigé au chapitre 2. La berceuse de l'aube contient deux fois « mour ».)

### 3.8 Oriane : les Échos, et le compte des passeurs (acte II) — nouveau (v2)
`q_balises` existe ; seuls `offer` et `done` changent, plus un champ (§ 12.3). Bloc complet :
```csharp
Quests.Add(new QuestDef
{
    id = "q_balises", title = "Les balises éteintes", main = true, type = QuestType.Do, target = "balise", count = 3,
    giver = "oriane", turnIn = "oriane", prereq = "q_chemin", xp = 180, gold = 60, rewardItem = "potion_soin", rewardCount = 2,
    giveItem = "braise_veille",
    // teachWord = "ess",                                  // à ajouter (§ 12.3) : appris à la fin du rendu
    summary = "Rallumer les 3 balises du Marais avec la Braise de Veille (îlot sud, îlot est, îlot nord).",
    offer = new[]
    {
        "Trois balises tiennent encore debout. Sud, est, nord.",
        "Prends cette braise. Rallume-les, et la porte de la chapelle te laissera passer.",
        "Une balise allumée, c'est un endroit sûr. Souffle là, pas ailleurs.",
        "Si une lueur te parle, ne réponds pas. Les Échos répètent tout ce qu'on dit."
    },
    progress = new[] { "Trois balises. Je les compte chaque soir, je saurai." },
    done = new[]
    {
        "Trois. « Ess », comme comptaient les passeurs.",
        "(Du bout de sa perche, elle trace trois points dans la vase.)",
        "Tu l'as entendue ? Il n'y a plus de cloche là-haut depuis vingt ans.",
        "Quelque chose t'attend là-dedans. Et il veut que tu le saches."
    }
});
```
Mot appris au rendu : **ess** — trois (§ 11). L'Ancien Lanternier compte « ia, rhé, ess » avant d'appeler ses follets
(§ 10.3) : le joueur y lit « ? · ? · trois ».

### 3.9 La lanterne du Cerf (acte I) — nouveau (v2)
À la mort du Grand Cerf blanc, première victoire seulement, notification : « Sur la lanterne brisée, un signe de
lumière tremble, puis s'éteint. » La phrase `[[ven]]` s'inscrit au Carnet (traduction cachée : « Viens. » C'est
l'appel d'Ancel, qui voulait que quelqu'un descende). C'est le premier glyphe du jeu. Astuce de première fois (§ 8).

---

## 4. Acte III : scènes

### 4.1 La nuit bleue (`brumeval_nuit`)
**Tombée de la nuit** (après l'offre de `q_nuit`, fondu au noir) :
- Notification : « La nuit tombe d'un coup. Les volets claquent dans toute la rue. »
- Notification (son `alarme_village`) : « La cloche d'alarme sonne. »

**Pendant la nuit** :
- Un Éteignoir mouche une lanterne : « Une lanterne s'éteint. » (au plus une fois toutes les 10 s)
- Meute vaincue : « La place est dégagée. » / « La forge est dégagée. » / « Le seuil de l'auberge est dégagé. »
- Sortie vers la Lisière fermée : « La brume a pris la route de la Lisière. Pas cette nuit. »
- Orso, si on lui parle (avancement de `q_nuit`) : « Ils soufflent les lanternes une à une. Ne leur laisse pas la rue. »
- Les Ciriers de la forge parlent (§ 10.3).

**Le Passeur noyé** (les 3 meutes vaincues) :
- Notification : « L'étang de Gaël bouillonne. »
- Éveil : « Une barque remonte du fond. Quelqu'un est debout à la proue. » Puis son cri `[[sé oun · ess mour]]`.
- Sous 50 % (renforts, v2 aligné) : « Des Éteignoirs s'échappent de ses lanternes ! »
- Phase 2 (pluie de lanternes, v2 aligné) : « Ses lanternes de noyés s'ouvrent ! »
- Défaite : « La barque sombre. Sa lanterne roule sur les pavés et s'éteint. » Juste avant, `[[oun]]`.
- Puis, fondu clair : « L'aube se lève sur Brumeval. »

**L'aube : la berceuse de Maëlle** — nouveau (v2), scène obligatoire, juste après « L'aube se lève sur Brumeval »,
sur la carte de nuit (Maëlle n'a pas besoin d'être visible : dialogue scripté, nom « Maëlle »). Les lignes 2 et 3
sont chantées : en italique, sans glyphes.
1. [Récit] « Un volet s'entrouvre au nord-ouest de la place. Maëlle chante, tout bas. »
2. Maëlle : « Mour ven, ten aul. Hal ven, han kel. »
3. Maëlle : « Oun, oun, lenn-a. Oun ar mour. »
4. Maëlle : « Ma grand-mère la chantait les nuits de brume. Je n'ai jamais su ce qu'elle disait. »
5. Maëlle : « Sauf un mot : « oun ». Rentre. On le chantait pour ceux qui étaient restés dehors. »
6. [Récit] « Sur la buée du carreau, elle trace un signe : une flèche qui revient sous une anse. »
7. Maëlle : « Deux fois, c'est pour tout le monde. Va dormir, petit. Si tu peux. »

Mot appris : **oun** — rentrer. Le Carnet reçoit le texte « Berceuse de Maëlle » (§ 12.5). La traduction complète de
la berceuse est dans la bible (§ 5.5) ; au chapitre 1, le joueur n'en lit que des morceaux.

**Lanterne du Passeur** (refaire le Passeur, `chapitre1-equilibrage.md` § 12.3), une fois `q_nuit` rendue, au ponton
de Gaël. `PropDef` `id = "lanterne_passeur"`, `name = "Lanterne du Passeur"`, `verb = "Allumer"` :
- 1er toucher : « Allumer la lanterne du Passeur ? La nuit retombera sur Brumeval. »
- 2e toucher (confirmation), notification : « La mèche prend. L'étang se met à bouillonner. »
- Après le combat refait : « La barque sombre. L'aube revient, comme si de rien n'était. »

### 4.2 Le matin : Sibre et le portail
Quête `q_oeil` au § 5.3. Choix du portail chez Sibre, une fois `q_oeil` acceptée : « Feu de veille du Puits ».
Message au passage : « Le portail souffle. Il fait froid, de l'autre côté. »

Répliques du matin, dites une fois (`cond = "quest:q_nuit"`, rendue) :
| PNJ | flag | Répliques |
|---|---|---|
| Maëlle | `matin_maelle` | « La brume a frappé aux volets, cette nuit. Elle n'avait jamais osé. » / « Sibre te cherche. Lui non plus n'a pas dormi. » |
| Gaël (v2) | `matin_gael` | « C'était Joris, sur la barque. Je l'ai reconnu à sa façon de pousser la gaffe. » / « Et il criait « ess ». Trois. Le compte des passeurs. » / « Il a toujours fini ses traversées. Même celle-là. » (apprend « ess » s'il ne l'est pas encore) |
| Lison (si `q_lison` rendue) | `matin_lison` | « Les bêtes de suie ont soufflé toutes les lanternes de la rue. Pas la mienne. Elle était sous mon lit. » |
| Lison (sinon) | `matin_lison` | « Les bêtes de suie ont soufflé toutes les lanternes de la rue. Toutes. » |
| Ysolde | `matin_ysolde` | « Un de ces machins de suie m'a volé un bougeoir. Un bougeoir ! Qu'est-ce qu'il veut en faire ? » |
| Mahaut | `matin_mahaut` | « J'ai vendu toutes mes fioles de sommeil hier soir. Personne n'a dormi quand même. » |
| Solenn | `matin_solenn` | « Les armures de la Galerie, ma mère en doublait l'intérieur. Du lin, pour qu'elles ne grincent pas la nuit. » |
| Corentin | `matin_corentin` | « Pas de questions, j'ai dit. Mais le lit est gratuit, ce matin. » |
| Le Colporteur | `matin_colporteur` | « Je passe quand la lanterne faiblit. Elle n'avait jamais autant faibli. » |

### 4.3 La Galerie des Veilleurs (`galerie`)
**Puits des Lueurs, nouvelle sortie est** (porte du sceau) :
- Fermée (avant la fin de `q_nuit`) : « La porte scellée ne bouge pas. Elle est tiède. »
- Ouverture : « Le sceau s'est fendu : la porte est entrouverte. »
- Le sceau, une fois ouvert (2e texte du `PropDef` `sceau_guetteur`, § 9, point 5) : « L'œil gravé est ouvert. » /
  « La pierre est froide, maintenant. » Le glyphe du sceau, `[[vel]]`, s'inscrit au Carnet (inconnu au chapitre 1).

**Entrée dans la Galerie** (notification, première fois) : « Des statues, alignées dans le noir. Chacune tient une
lanterne morte. »

**La Pierre d'Écho** — nouveau (v2), obligatoire (étape de `q_oeil`). Près de l'entrée, bien en vue, hors des
meutes (`level-designer`). `PropDef` `id = "pierre_galerie"`, `name = "Pierre d'Écho"`, `verb = "Déchiffrer"`,
`kind = PropNote`, `words = "aul ten han"` (champ à ajouter, § 12.3) :
1. « Une stèle fendue. En haut, des signes de lumière. En bas, des lettres anciennes, rongées par l'eau. »
2. « Les lettres disent : « …ci dorment les Veil… Ils ont tenu la flamme. Ils gardent la porte. » »
3. « Le même texte, deux fois. Sous chaque mot lisible, un signe lui répond. »
4. `[[vel vel · fen · tô · ten · aul · ten · han]]` (les 3 premiers glyphes dessinés brisés ; ils ne s'apprennent pas)
5. « Trois signes se laissent relier. Le début est brisé. »
6. « Sur la tranche, une flèche gravée pointe vers le nord. »

Mots appris (une seule notification) : « 3 mots appris : aul, flamme · ten, tenir · han, porte ». Astuce de première
fois (§ 8). Si le joueur revient la toucher : bulles 2, 4 et 6 seulement.

**Le socle effacé** — nouveau (v2), facultatif, à côté de la statue d'Aude. `PropDef` `id = "socle_efface"`,
`name = "Socle sans statue"`, `verb = "Examiner"`, `kind = PropNote` :
1. « À côté de la statue d'Aude, un socle vide. Le nom a été effacé au burin. »
2. « Il reste un signe, que le burin n'a pas pu entamer. »
3. `[[vel]]`
4. « Le même œil que sur la porte du Puits. »

**Les 4 lanternes de Veilleurs** (`PropBeacon`, `verb = "Allumer"`, `need = "braise_veille"`, soin 0,5). Texte lu
juste après l'allumage (une bulle) :
| id | name | Texte après l'allumage |
|---|---|---|
| `statue_aude` | Lanterne de Veilleur | « Sur le socle : « Aude. La première Veille. Elle a allumé la flamme mère. » » |
| `statue_mathurin` | Lanterne de Veilleur | « Sur le socle : « Mathurin. Onze hivers sans dormir. » » |
| `statue_helis` | Lanterne de Veilleur | « Sur le socle : « Hélis. Elle a planté les trente-deux balises. » » |
| `statue_ancel` | Lanterne de Veilleur | « Sur le socle : « Ancel. » Pas de nombre d'hivers. Le nom est gratté au couteau, récemment. » |

Ids en `statue_…` pour ne pas confondre avec l'objet clé `lanterne_ancel`.
Sans la braise : « La lanterne est froide. Il faudrait une flamme. » La 4e est gardée par le Porte-Bannière.

**Grille du fond** (sortie est vers la Salle de l'Œil) :
- Fermée : « Une grille de fer ferme le fond. Quatre lanternes éteintes la regardent. »
- Ouverture : « La grille remonte dans un grincement de chaînes. »

**Page 4** : § 6. **Coffre** : `name = "Coffre de la Galerie"` (120 or, 2 grandes potions de soin, 1 parchemin de
portail : `chapitre1-equilibrage.md` § 9.3).

### 4.4 La Salle de l'Œil (`oeil`)
**Antichambre** : feu de veille (texte existant). Objet à toucher facultatif `mur_compte`, `name = "Mur gravé"`,
`verb = "Examiner"`, `kind = PropNote` :
- « Des traits gravés par paquets de cinq. Des centaines. Des milliers. »
- « Les derniers paquets ne sont pas finis. Quelqu'un a cessé de compter. »

**Combat contre le Veilleur sans visage** (messages ; ses bulles en glyphes sont au § 10.3) :
- Éveil : « La silhouette lève sa lanterne. Sous la capuche, rien que de la brume. » Puis `[[han kel · vé]]`.
- Astuce (première fois) : « Chaque brasier allumé l'affaiblit. Rallume ceux qu'il souffle. »
- Mouchage : « Il souffle un brasier ! » (bulle `[[nô · nô]]`) / brasier rallumé : « Le brasier reprend. »
- Noir complet (v2 aligné), une fois par combat : « Dans le noir, il s'emballe ! »
- Phase 2 : « L'œil s'ouvre ! » (bulle `[[vi · vi]]`)
- Renforts : « Des armures se relèvent ! »
- Phase 3 : « Le Veilleur résiste ! » puis « Les brasiers se rallument seuls. » (v2 aligné), bulle `[[ten · ten]]`
  (§ 9, point 6 pour le nom). Chaque attaque annulée : « Il hésite… »
- Combat refait (règle de la 0.14), au début : « La brume reforme le Veilleur… » ; à la fin : « La brume relâche le
  Veilleur… pour cette nuit. »

**Passage du fond, vers le nord** (fermé, chapitre 2) : « Une brume froide, qui sent la neige. Pas encore. »

### 4.5 La révélation (scène après le combat, première victoire seulement)
Image `pnj_ancel` à partir de la 2e bulle. Nom au-dessus des bulles : « Ancel ».

1. [Récit] « Le Veilleur tombe à genoux. La brume quitte sa capuche, fil après fil. Dessous, il y a un visage. »
2. Ancel : « …Cette braise. C'est celle d'Oriane. Elle compte toujours ses balises ? »
3. Ancel : « Vingt ans que je tiens cette porte. La brume m'a pris le visage. Pas le reste. »
4. Ancel : « Je suis monté, quelquefois. Jusqu'au marais. Jusqu'à la petite. Personne ne m'entendait. »
5. Ancel : « Alors j'ai pendu ma lanterne aux bois du Cerf. Il fallait que quelqu'un descende. »
6. Ancel : « Quelqu'un est enfin descendu. Puis le phare s'est rallumé. En bleu. »
7. Ancel : « La flamme mère est passée par le ventre de la bête. Elle en est ressortie bleue. La couleur du Guetteur. »
8. Ancel : « Le Guetteur a vu le signal. L'œil s'est ouvert, et la brume m'a repris d'un coup. »
9. Ancel : « Il n'est pas sous Brumeval. Il est au nord. Il regarde à travers toute la brume. »
10. Ancel : « Les balises d'Oriane ne guidaient personne. C'était une ligne de garde, tournée vers le nord. »
11. [Récit] « Il ouvre sa lanterne. Au fond, une braise dorée. »
12. Ancel : « La dernière de la vraie flamme. Je l'ai gardée au chaud vingt ans. »
13. Ancel : « Remonte. Je referme derrière toi. C'est ma Veille, pas la tienne. »
14. Ancel : « Dis à Orso que j'ai tenu ma Veille. »
15. [Récit] « Ancel marche vers la brume du fond. Il ne se retourne pas. »
16. [Récit] (v2) « Sa voix ne porte plus. Dans la brume, il ne reste que des lueurs. »
17. (v2, bulle sans nom, glyphes) `[[oun lenn-a · ar · mour]]` — au chapitre 1 : « rentrer · ? · ? · ? »

Traduction cachée de la bulle 17 : « Rentre, mon petit. Avant la nuit. » (le vers de la berceuse ; la bible, § 5.5,
dit ce qu'elle révèle au chapitre 3). Elle s'inscrit au Carnet comme « Dernière phrase d'Ancel ».

Puis : objet `lanterne_ancel` reçu, notification « Lanterne d'Ancel », étape suivante de `q_oeil`. Retour par le
portail (parchemin ou feu de veille, au choix du programmeur).

### 4.6 Le retour au phare
1. Rendu de `q_oeil` à Orso (§ 5.3) : la consigne « souffle-la ».
2. Orso propose `q_rallumer` : « Va voir qui tu veux voir avant. Je t'attends ici. » Le joueur peut rendre ses
   quêtes secondaires et entendre l'épilogue (§ 4.7).
3. Rendu de `q_rallumer` = scène finale (§ 5.5) : le phare redevient doré, la lumière bleue répond au nord, puis la
   phrase d'Ancel s'écrit dans la brume.

### 4.7 Répliques d'épilogue (après le rendu de `q_oeil`, dites une fois)
| PNJ | flag | cond en plus | Répliques |
|---|---|---|---|
| Maëlle (v2) | `fin_maelle` | — | « Ancel… C'est moi qui l'avais choisi pour la Veille, cet hiver-là. » / « Cette année, c'est toi que j'ai choisi. Je ne choisis jamais au hasard, petit. » / « Il t'a laissé des mots, en partant ? Garde-les. Un jour, tu les liras. » / « Garde l'emblème. Au nord, il servira. » |
| Maëlle (v2) | `vu_maelle_pierre` | `flag:prop_pierre_galerie` | « Tu as lu une pierre, en bas ? Alors tu en sais plus que moi sur ma propre berceuse. » |
| Aubin (v2) | `vu_aubin_pierre` | `flag:prop_pierre_galerie` | « Une pierre d'Écho ? On les appelle comme ça parce que tout y est dit deux fois. » / « Ma grand-mère disait qu'on les gravait pour parler à la brume. Pour qu'elle nous laisse. » / « Moi, je me demande pourquoi la brume aurait besoin qu'on lui traduise. » |
| Sibre (v2) | `vu_sibre_han` | `word:han` | « Tu regardes mes arches ? Ce signe, en haut… tu sais le lire, toi ? » / « « Porte ». Évidemment. Elles ont toujours su ce qu'elles étaient. » |
| Bram (v2) | `vu_bram_kel` | `quest:q_fer` et `phrase:armure_cri` | « Elles le disent, en bas ? « Tiens fermé » ? » / « Mon père le gravait sur chacune. Je ne savais pas qu'on pouvait le dire. » |
| Lison | `fin_lison` | — | « Il avait un visage, alors ? …Il était gentil, son visage ? » |
| Bram | `fin_bram` | — | « Il est vivant ? Alors prends soin de sa cotte. Il voudra peut-être la récupérer. » |
| Gaël | `fin_gael` | — | « Les balises gardaient le nord. Et mes poissons montaient la garde avec. » / « Ce soir, je pêche. Pour Joris. » |
| Sibre | `fin_sibre` | — | « Au fond de cette salle, il y a un portail que je n'entends pas respirer. Celui-là retient son souffle. » |
| Oriane | `fin_oriane` | — | « Trente-deux. Je les comptais pour lui. Pour qu'il les retrouve en remontant. » |

Les répliques d'Aubin, de Sibre et de Bram marquées v2 peuvent se dire dès que leur condition est remplie, sans
attendre `q_oeil`. Après la fin (si la partie continue) : Orso, réplique ordinaire de plus : « Elle chauffe. Vingt
ans que je n'avais pas eu chaud aux mains. »

### 4.8 Cartons de fin
| Champ (`Database`) | Texte |
|---|---|
| `EndTitle` | Fin du chapitre 1 |
| `EndCardBig` | La lanterne éteinte |
| 2e carton (petit / grand) | À suivre / Chapitre 2 : Les Feux du Nord |
| `ChapterTeaser` | Le phare de Brumeval brûle de nouveau, doré et chaud.\nTrès loin au nord, une autre lumière lui a répondu. Bleue. |

Avant les cartons, le dernier texte du chapitre est la phrase d'Ancel (§ 5.5, lignes 7 et 8 du rendu de
`q_rallumer`).

---

## 5. Quêtes (format `QuestDef`, prêtes à coller dans `BuildQuests`)

Les champs marqués `// à ajouter` n'existent pas encore dans `QuestDef` (§ 9 et § 12.3). Les conditions d'étapes
(`flag:nuit_place`…) sont des noms proposés : le programmeur les aligne sur `Game.Cond`. Chiffres :
`chapitre1-equilibrage.md` § 8.

### 5.1 `q_avaleuse` (modifiée : seul `done` change)
```csharp
Quests.Add(new QuestDef
{
    id = "q_avaleuse", title = "Ce que boit la brume", main = true, type = QuestType.Kill, target = "avaleuse", count = 1,
    giver = "oriane", turnIn = "orso", prereq = "q_balises", xp = 400, gold = 120, takeItem = "flamme_mere",
    summary = "Descendre sous la Chapelle engloutie et rapporter la flamme mère.",
    stepConds = new[] { "flag:vu_chapelle", "boss:sonneur", "boss:avaleuse" },
    stepTexts = new[] { "Entrer dans la Chapelle engloutie, au nord-est du Marais.", "Vaincre le Sonneur noyé, dans le chœur de la chapelle.", "Descendre sous la chapelle, derrière l'autel.", "Rapporter la flamme mère à Orso, au village." },
    offer = new[] { "La flamme mère brûlait sous la chapelle. Ancel y descendait chaque hiver.", "Si elle est éteinte, ton phare ne se rallumera jamais.", "Descends. Et ne te fie pas aux lumières, en bas." },
    progress = new[] { "Sous la chapelle. Derrière l'autel. Vas-y avant que je change d'avis." },
    done = new[]
    {
        "C'est elle. Je reconnaîtrais cette flamme entre mille.",
        "Regarde… le phare se rallume.",
        "…Elle est bleue. Elle brûle, mais elle ne chauffe pas.",
        "(Orso souffle sur la flamme. Une fois. Deux fois. Elle ne bouge pas.)",
        "Elle ne s'éteint pas. Une flamme, ça s'éteint toujours. Toujours."
    }
});
```

### 5.2 `q_nuit` — La nuit bleue (principale)
Accroche : le phare bleu attire la brume. Complication : l'attaque passe des petites bêtes au Passeur sorti de
l'étang de Gaël ; à l'aube, Maëlle chante. Dénouement : Orso reconnaît le passeur d'Ancel ; Sibre a frappé chez lui
avant le jour.
```csharp
Quests.Add(new QuestDef
{
    id = "q_nuit", title = "La nuit bleue", main = true, type = QuestType.Kill, target = "passeur", count = 1,
    giver = "orso", turnIn = "orso", prereq = "q_avaleuse", xp = 200, gold = 100,
    rewardItem = "potion_soin_grande", rewardCount = 2,
    summary = "Tenir Brumeval jusqu'à l'aube.",
    stepConds = new[] { "flag:nuit_place", "flag:nuit_forge", "flag:nuit_auberge", "boss:passeur" },
    stepTexts = new[] { "Chasser les Éteignoirs de la place.", "Dégager la forge de Bram.", "Dégager le seuil de l'auberge.", "Vaincre ce qui sort de l'étang de Gaël.", "Retrouver Orso à la porte de l'est." },
    offer = new[]
    {
        "Tu entends ? Plus un chien n'aboie.",
        "La brume monte du marais. Elle vient droit sur la lumière.",
        "Les volets se ferment. Toi, reste dehors avec moi."
    },
    progress = new[] { "Ils soufflent les lanternes une à une. Ne leur laisse pas la rue." },
    done = new[]
    {
        "L'aube. Elle a pris son temps.",
        "Ce passeur… C'est lui qui a fait traverser Ancel, cet hiver-là.",
        "Sibre a frappé chez moi avant le jour. Il ne frappe jamais. Va le voir."
    }
});
```

### 5.3 `q_oeil` — L'œil s'ouvre (principale) — modifiée (v2 : étape de la Pierre)
Accroche : Sibre entend un portail nouveau sous la chapelle. Complication : la Galerie, la Pierre d'Écho, la statue
au nom d'Ancel, l'encre fraîche, puis le Veilleur sans visage. Dénouement : Ancel, la braise dorée, une phrase en
lueurs ; au retour, la consigne « souffle-la » qu'Orso n'a pas pu suivre. Question posée : qui a répondu, au nord ?
```csharp
Quests.Add(new QuestDef
{
    id = "q_oeil", title = "L'œil s'ouvre", main = true, type = QuestType.Kill, target = "ancel", count = 1,
    giver = "portails", turnIn = "orso", prereq = "q_nuit", xp = 450, gold = 150,
    summary = "Franchir la porte du Guetteur, sous la chapelle.",
    stepConds = new[] { "flag:vu_galerie", "flag:prop_pierre_galerie", "flag:lanternes_galerie", "boss:ancel" },
    stepTexts = new[] { "Passer le portail de Sibre, vers le feu de veille du Puits.", "Déchiffrer la Pierre d'Écho de la Galerie.", "Rallumer les 4 lanternes de la Galerie des Veilleurs.", "Affronter le Veilleur sans visage, dans la Salle de l'Œil.", "Rapporter la lanterne d'Ancel à Orso." },
    offer = new[]
    {
        "Tu as vu la crypte. Je t'avais dit qu'on causerait.",
        "Cette nuit, tous mes portails se sont réveillés. La lumière bleue leur parle.",
        "Un nouveau respire sous la chapelle, derrière la pierre tiède. Je t'ouvre le chemin jusqu'au feu de veille.",
        "Après, c'est la porte du Guetteur. Elle est ouverte."
    },
    progress = new[] { "Sibre t'ouvre le chemin. Moi, je garde la flamme. Même bleue." },
    done = new[]
    {
        "Cette lanterne… Je l'ai vue partir, il y a vingt ans.",
        "Il est vivant ? Il t'a dit quelque chose ? Pour moi ?",
        "…Il a tenu sa Veille. Évidemment. C'est tout lui.",
        "En partant, il m'avait dit : « Si un jour elle brûle bleu, souffle-la. »",
        "J'ai soufflé. Elle n'a pas voulu. Vingt ans à attendre, et je n'ai pas su faire ça."
    }
});
```
La grille du fond de la Galerie n'attend pas la Pierre : seule la quête la demande (la flèche d'objectif la montre
avant les lanternes). Règle de `chapitre1-equilibrage.md` § 13.1 gardée : `q_oeil` redonne la Braise de Veille si le
groupe ne l'a plus.

### 5.4 `q_lison` — La lanterne de papier (secondaire, acte I)
Accroche : Lison a perdu sa lanterne près des pierres levées. Complication : le papier a été remplacé par une page
écrite. Dénouement : « Il l'a encore réparée » ; Lison donne la page 1 et son ruban.
```csharp
Quests.Add(new QuestDef
{
    id = "q_lison", title = "La lanterne de papier", type = QuestType.Collect, target = "lanterne_papier", count = 1,
    giver = "enfant", turnIn = "enfant", prereq = "q_cerf", xp = 40, gold = 15, rewardItem = "ruban_lison", rewardCount = 1,
    takeItem = "lanterne_papier",
    // rewardItem2 = "page_ancel_1",                      // à ajouter (§ 9, point 2)
    summary = "Retrouver la lanterne de papier de Lison, près des pierres levées de la Lisière.",
    offer = new[]
    {
        "Le vent a pris ma lanterne de papier, hier soir. Jusqu'aux grosses pierres de la forêt.",
        "Maman veut pas que j'y aille. Toi, t'as le droit.",
        "Une fois, je l'avais déjà perdue. C'est l'homme sans visage qui me l'a rendue."
    },
    progress = new[] { "Près des grosses pierres. Elle est rouge, avec un chat dessus." },
    done = new[]
    {
        "Ma lanterne ! …Hé. C'est pas mon papier. Mon chat a disparu.",
        "Il l'a encore réparée. Tu vois que j'ai pas rêvé.",
        "Garde la feuille écrite, moi je redessinerai un chat. Et prends mon ruban.",
        "Il porte chance. Mais seulement si on revient."
    }
});
```

### 5.5 `q_rallumer` — Rallumer la Veille (principale, fin du chapitre) — modifiée (v2 : 2 lignes de fin)
`ChapterEndQuest = "q_rallumer"`. Le rendu se fait à une 2e conversation (§ 9, point 4).
```csharp
Quests.Add(new QuestDef
{
    id = "q_rallumer", title = "Rallumer la Veille", main = true, type = QuestType.Talk,
    giver = "orso", turnIn = "orso", prereq = "q_oeil", xp = 300, gold = 200, takeItem = "lanterne_ancel",
    summary = "Rallumer le phare avec Orso, avec la braise d'Ancel.",
    offer = new[]
    {
        "La braise est chaude. Vingt ans dans une lanterne, et elle est chaude.",
        "On va remplacer le bleu. Toi et moi, comme une vraie Veille.",
        "Va voir qui tu veux voir avant. Je t'attends ici."
    },
    progress = new[] { "Quand tu veux. La flamme bleue ne bougera pas d'ici." },
    done = new[]
    {
        "Tiens la lanterne droite. Doucement.",
        "(La braise touche la mèche. Le bleu recule, se tord, puis s'éteint d'un coup.)",
        "…Elle chauffe. Tu sens ? Elle chauffe.",
        "Attends. Là-bas, au nord. Tu le vois, toi aussi ?",
        "(Très loin, au-dessus de la brume, une lumière bleue vient de s'allumer.)",
        "Quelqu'un nous répond.",
        "(Au pied du phare, dans la brume, des lueurs s'allument une à une.)",
        "[[oun lenn-a · ar · mour]]"
    }
});
```
Les lignes entre parenthèses sont du récit (sans nom) : le phare passe au doré pendant la 2e, la lumière bleue
s'allume au nord pendant la 5e. La 8e est une bulle en glyphes sans nom, la même que la dernière phrase d'Ancel
(§ 4.5) : « rentrer · ? · ? · ? ». C'est le dernier texte du chapitre ; les cartons suivent.

### 5.6 `q_tourbe` — Cœurs de tourbe (secondaire, acte II)
Accroche : il manque à Mahaut le remède des mauvais rêves. Complication : les cœurs battent encore, et ensemble.
Dénouement : le rêve commun, une lumière au nord qui attend une réponse. (Indice pour plus tard : « à gauche, comme
nous ». Les tourbiers sont les Premiers, bible § 2.2.)
```csharp
Quests.Add(new QuestDef
{
    id = "q_tourbe", title = "Cœurs de tourbe", type = QuestType.Collect, target = "coeur_tourbe", count = 3,
    giver = "apothicaire", turnIn = "apothicaire", prereq = "q_chemin", xp = 100, gold = 50,
    rewardItem = "potion_soin_grande", rewardCount = 3,
    // rewardItem2 = "anneau_tourbe",                     // à ajouter (§ 9, point 2)
    dropMob = "tourbier", dropChance = 0.75f,
    // dropMsg = "Le cœur de tourbe bat encore dans ta main.",   // à ajouter, facultatif (§ 9, point 3)
    summary = "Rapporter à Mahaut 3 cœurs de tourbe, pris sur les tourbiers.",
    offer = new[]
    {
        "J'ai une fiole pour chaque mal. Presque. Il me manque celle des mauvais rêves.",
        "Depuis que la lanterne est morte, la moitié du village fait le même. Moi comprise.",
        "Il me faut des cœurs de tourbe. Pris sur un tourbier, et qui battent encore."
    },
    progress = new[] { "Trois cœurs. Ils le portent à gauche, comme nous." },
    done = new[]
    {
        "Pose-les là. …Tu entends ? Ils battent ensemble.",
        "Pas au rythme de ton cœur. À un autre, plus lent. Plus loin.",
        "Le rêve, c'est une lumière au nord. Elle attend qu'on lui réponde.",
        "Tiens, tes fioles. Le remède, je le garde pour moi."
    }
});
```

### 5.7 `q_pages` — Le journal d'Ancel (secondaire, actes I à III)
Proposée par Orso dès qu'on a une page (§ 9, point 4 : `offerCond`). Rendu après celui de `q_oeil`.
```csharp
Quests.Add(new QuestDef
{
    id = "q_pages", title = "Le journal d'Ancel", type = QuestType.Do, target = "page", count = 4,
    giver = "orso", turnIn = "orso", xp = 200, gold = 0, rewardItem = "insigne_veille", rewardCount = 1,
    // offerCond = "item:page_ancel_1|item:page_ancel_2|item:page_ancel|item:page_ancel_4",   // à ajouter
    // turnInCond = "quest:q_oeil",                                                         // à ajouter
    summary = "Retrouver les 4 pages du journal d'Ancel et les rapporter à Orso.",
    offer = new[]
    {
        "Montre. …C'est son écriture. Il écrivait petit, pour ne pas gâcher le papier.",
        "Il avait un carnet entier, cet hiver-là. Ramène-moi les pages que tu trouves.",
        "Toutes. Même celles que je n'aurai pas envie de lire."
    },
    progress = new[] { "Il écrivait partout. Dans les doublures, sous les pierres. Cherche." },
    done = new[]
    {
        "Quatre pages. La dernière, l'encre est encore fraîche.",
        "Cette nuit-là, on était deux là-haut. Il m'a laissé la lanterne du phare et il a pris la sienne.",
        "J'avais dix-sept ans. J'ai attendu trois nuits, comme Joris. Puis plus personne n'a attendu.",
        "Celui qui ne remonte pas, on l'appelle le Veilleur disparu. Celui qui reste en haut, on ne l'appelle pas.",
        "Son insigne. Il l'avait posé sur la rambarde. Je n'ai jamais osé le porter. Toi, tu peux."
    }
});
```

### 5.8 `q_fer` — Du fer de Veilleur (secondaire, acte III) — modifiée (v2 : « kel », 3 fers)
Accroche : Bram veut voir le poinçon de son père. Complication : un trait sous la marque, qu'il n'avait jamais vu.
Dénouement : le « kel » des forgerons, « tenir fermé » ; les Veilleurs prenaient la brume sur eux. Trace : la
lanterne et le trait du poinçon sont les glyphes « ten kel », ce que crient les armures (§ 10.3).
```csharp
Quests.Add(new QuestDef
{
    id = "q_fer", title = "Du fer de Veilleur", type = QuestType.Collect, target = "fer_veille", count = 3,
    giver = "forgeron", turnIn = "forgeron", prereq = "q_nuit", xp = 150, gold = 60,
    dropMob = "armure_veille", dropChance = 0.75f,
    // teachWord = "kel",                                  // à ajouter (§ 12.3)
    // Récompense : 30 fragments et une arme rare identifiée de la classe du héros contrôlé, niveau d'objet 12 (à coder).
    summary = "Rapporter à Bram 3 fers de veille, pris sur les armures de la Galerie.",
    offer = new[]
    {
        "Les armures de la Galerie… C'est mon père qui les forgeait. Une par Veilleur, pour la tombe.",
        "Sibre dit qu'elles marchent. Rapporte-moi leur fer. Trois morceaux.",
        "Je veux voir son poinçon. Savoir ce qu'il forgeait vraiment."
    },
    progress = new[] { "Trois fers. Il signait sous l'épaule gauche, toujours." },
    done = new[]
    {
        "C'est bien sa marque. Une lanterne, et un trait dessous.",
        "Ce trait, les vieux l'appelaient « kel ». Fermé. Forgé pour tenir fermé.",
        "Pas pour protéger celui qui est dedans. Pour garder dedans ce qu'il portait.",
        "Les Veilleurs prenaient la brume sur eux, toute une vie. Il leur forgeait de quoi la garder.",
        "Tiens. Je l'ai forgée cette nuit. Sans trait dessous."
    }
});
```
Mot appris au rendu : **kel** — fermé.

### 5.9 `q_sceau` — Ce que voit la pierre (secondaire, acte III)
Titre « Ce que voit la pierre » (et non « L'œil dans la pierre », repris par erreur dans
`chapitre1-equilibrage.md` § 8). Proposée par Aubin si le sceau a été examiné (`flag:prop_sceau_guetteur`) et `q_nuit`
rendue.
```csharp
Quests.Add(new QuestDef
{
    id = "q_sceau", title = "Ce que voit la pierre", type = QuestType.Collect, target = "eclat_sceau", count = 3,
    giver = "joaillier", turnIn = "joaillier", prereq = "q_nuit", xp = 150, gold = 80, rewardItem = "jeton_aubin", rewardCount = 1,
    dropMob = "oeil_brume", dropChance = 0.6f,           // L'Œil-Sentinelle : 100 % (dropElite, à coder)
    // offerCond = "flag:prop_sceau_guetteur",            // à ajouter
    summary = "Rapporter à Aubin 3 éclats de sceau, pris sur les yeux de brume de la Galerie.",
    offer = new[]
    {
        "Tu as posé la main sur le sceau du Guetteur. Je le vois à tes ongles.",
        "Toute ma vie, j'ai refusé d'ouvrir certaines pierres. Celle-là, je veux l'ouvrir.",
        "Les yeux qui gardent la Galerie en sont taillés. Rapporte-m'en trois éclats."
    },
    progress = new[] { "Trois éclats. Ne les regarde pas trop longtemps. Eux, si." },
    done = new[]
    {
        "Pose-les sur le velours. Ne les retourne pas.",
        "…On voit à travers. Pas mon établi. De la neige, très loin. Et des feux sur des tours.",
        "Je les enferme. Personne n'ouvrira cette boîte. Pas même moi.",
        "Pour la peine, je t'imprime un pouvoir. Gratuitement. Une fois."
    }
});
```

---

## 6. Le journal d'Ancel

| Page | id objet | Où | Écrite quand |
|---|---|---|---|
| 1 | `page_ancel_1` (nouveau) | Lanterne de Lison, Lisière ; donnée par Lison au rendu de `q_lison` | La veille de sa descente, il y a vingt ans |
| 2 | `page_ancel_2` (nouveau) | Cape de Veilleur sur l'îlot secret du Marais | La nuit de la traversée |
| 3 | `page_ancel` (existe) | Lutrin de l'ossuaire, Chapelle | Devant la porte, il y a vingt ans |
| 4 | `page_ancel_4` (nouveau) | Main d'une statue, Galerie | Récemment (encre fraîche) |

**Page 1** — lue au rendu de `q_lison` (ou dans la fiche de l'objet) :
- « La flamme penche vers le nord. Pas un souffle de vent. Orso dit que c'est la fatigue. »
- « Je descends demain. Seul : il faut quelqu'un en haut. — A. »

**Page 2** (v2 : « ess ») — `PropDef` `id = "cape_ilot"`, `name = "Cape de Veilleur"`, `verb = "Examiner"`,
`kind = PropNote`, `item = "page_ancel_2"`, près du coffre du passeur :
- « Une vieille cape de Veilleur, pliée sur la pierre. Elle est sèche, au milieu de l'eau. »
- « Une page est glissée dans la doublure. »
- « « Joris m'a fait traverser sans un mot. Il reviendra me chercher dans trois nuits. » »
- « « Il a compté sur ses doigts, à la façon des passeurs : ess. » »
- « « Il a promis. Je n'aurais pas dû le laisser promettre. — A. » »

Ne fait pas apprendre « ess » (pas de glyphe sur la page) : c'est Oriane qui le dessine. La page relie le mot à Joris.

**Page 3** — inchangée (lutrin de l'ossuaire).

**Page 4** (v2 : la langue) — `PropDef` `id = "page_galerie"`, `name = "Main de statue"`, `verb = "Lire"`,
`kind = PropNote`, `item = "page_ancel_4"` :
- « Une page glissée entre des doigts de pierre. L'encre est fraîche. Les lettres tremblent. »
- « « Je ne sais plus compter les hivers. Je pousse, la porte tient. » »
- « « Ils écrivent avec de la lumière. Ces mots-là, je les ai déjà entendus. Enfant. » »
- « « Il ne vit pas en bas. Il regarde de très loin, et il attend un signal. » »
- « « Si quelqu'un lit ceci : n'allume rien de bleu. — A. » »

---

## 7. Encyclopédie (même format que `specs/encyclopedie-textes-0.13.md`)

L'encyclopédie est complète dès le début (0.14) : tous ces textes sont lisibles avant d'avoir joué l'acte III. Ils ne
disent jamais que le Veilleur sans visage est Ancel, ni que le Passeur est Joris. Ils donnent la version de Brumeval
(bible § 1), pas la vérité.

### 7.1 Bestiaire — 4 monstres et 2 boss
| id | Nom | Famille (v2) | desc | hint (indice) | Dit par |
|---|---|---|---|---|---|
| `eteignoir` | Éteignoir | Chose de brume | Une boule de suie aux ailes de phalène, une mèche tordue sur la tête. Il cherche les flammes pour les moucher. | « Ils volent droit sur les lanternes. Mets-toi entre eux et la lumière. » | Orso |
| `armure_veille` | Armure en veille | Écho | (v2) L'armure d'un ancien Veilleur, debout. De la brume sort du heaume, et un signe luit derrière la visière. | « Mon père les forgeait. De face, elles encaissent tout. Prends-les de côté. » | Bram |
| `cirier` | Cirier pâle | Écho | (v2) Une silhouette couverte de cire, un cierge bleu à la main. Sous les coulures, un signe de lumière. | « La cire froide colle aux bottes. Ne reste pas dans les flaques. » | Mahaut |
| `oeil_brume` | Œil de brume | Chose de brume | Un œil qui flotte dans un anneau de brume et de vieilles chaînes. Il ne bouge pas. Il regarde. | « Une pierre qui regarde, j'en ai vu une, une fois. Ne te mets jamais dans l'axe. » | Aubin |
| `passeur` | Le Passeur noyé | Écho | (v2) Un passeur trempé, debout sur une barque qui n'existe plus. Un signe de lumière bat sous sa cape. | « Il a toujours fini ses traversées. Ne reste pas sur son chemin. » | Gaël |
| `ancel` | Le Veilleur sans visage | Écho | Une silhouette en cape de Veilleur, une lanterne au bout d'une chaîne. Sous la capuche, rien que de la brume. | « Ce qui vit dans la brume n'aime pas la lumière. Garde les feux allumés. » | Maëlle |

Nom du boss final : « Le Veilleur sans visage » (§ 9, point 6).

#### 7.1.1 Élites nommées (clé `id:nom`)
| id | desc | hint (indice) | Dit par |
|---|---|---|---|
| `armure_veille:Le Porte-Bannière` | Plus haute que les autres, elle tient encore la bannière à la lanterne. Elle garde la dernière statue. | « Celui qui porte la bannière ne recule pour rien au monde. Ne compte pas le repousser. » | Bram |
| `oeil_brume:L'Œil-Sentinelle` | Plus grand, plus vieux que les autres yeux. Il regarde dans trois directions à la fois. | « Trois rayons en éventail. Le plus sûr, c'est d'être collé à lui. » | — |

Garde du Porte-Bannière (`crustText`) : « Garde de fer ».

#### 7.1.2 Familles des monstres existants (v2) et desc retouchées
Champ nouveau `family` (§ 12.3). Seules les desc des deux Échos existants changent (le signe de lumière) :
| id | Famille | desc (v2 si changée) |
|---|---|---|
| `champignon`, `loup`, `slime`, `cerf`, `echassier`, `crapaud` | Faune troublée | inchangées |
| `tourbier` | Faune troublée (erreur voulue de Brumeval, corrigée au ch. 4) | inchangée |
| `follet`, `avaleuse` | Chose de brume | inchangées |
| `lanternier` | Écho | Un ancien allumeur, trempé, sa perche à la main. Sa lanterne brûle violet ; un signe luit sur sa poitrine. |
| `sonneur` | Écho | Un géant noyé qui traîne une cloche fêlée au bout d'une chaîne. Un signe de lumière bat sur son torse. |

#### 7.1.3 Les trois familles (v2) : fiche d'en-tête du filtre du Bestiaire
| Famille | Texte |
|---|---|
| Échos | Ce que la brume fait marcher. Des restes d'habits, un signe de lumière sur la poitrine, et des lueurs que personne ne lit. On dit qu'ils répètent nos mots sans les comprendre, comme un écho. |
| Faune troublée | Les bêtes de la forêt et du marais. La brume les affole, mais elles ne parlent pas : elles fuient, ou elles mordent. |
| Choses de brume | Nées de la brume elle-même : follets, suie, yeux. Ni voix ni signe. Elles ont faim de lumière. |

#### 7.1.4 « Ce qu'il dit » (v2)
Sur la fiche de chaque Écho, sous les notes de veille : ses bulles (§ 10.3), en glyphes, avec la glose des mots
connus et la traduction en clair si la phrase est comprise. Rien de plus : les traductions viennent du Carnet.

### 7.2 Notes de veille
`tips` : une phrase par attaque, dans l'ordre du tableau `skills`, puis le coup de base. L'ordre est aligné sur
`chapitre1-equilibrage.md` § 5.2 et § 6.3.

| id | lore | tips |
|---|---|---|
| `eteignoir` | Les anciens disaient qu'ils naissent des mèches soufflées avec la bouche. On éteignait les lanternes avec deux doigts mouillés. | Morsure (coup de base) : « Il recule d'un coup d'aile avant de mordre : un pas de côté, il mord le vide. » |
| `armure_veille` | Chaque Veilleur était couché dans la sienne, à la Galerie. Le poinçon sous l'épaule dit qui l'a forgée. | Coup d'écu : « Il ramène l'écu contre lui, cône rouge devant : passe dans son dos. » · Coup de base : « Son coup s'annonce longtemps : les héros fragiles ont le temps de reculer. » |
| `cirier` | (v2) Ceux qui gardaient les cierges de la Galerie ne sont jamais partis. La cire a coulé sur eux, hiver après hiver. | Jet de cire (coup de base) : « Sors du cercle avant qu'il soit plein ; la flaque ralentit 3 s. » · En plus (saut en arrière) : « Il recule d'un bond quand on l'approche, puis doit attendre : frappe juste après. » |
| `oeil_brume` | Le sceau de la porte était gravé d'un œil. Ceux-là s'en sont détachés, et gardent les passages comme ils gardaient la porte. | Rayon (coup de base) : « Une ligne rouge part de lui pendant presque une seconde : sors-en par le côté, puis frappe-le. » |
| `passeur` | Il faisait traverser le marais aux Veilleurs, de nuit, sans rien demander. Un hiver, il est reparti seul chercher quelqu'un. | La barque : « Il se ramasse, un long rectangle rougit : sors-en par le côté, il traverse toute la place. » · Pluie de lanternes (phase 2) : « Six cercles tombent : sors de celui qui est sous toi. » · Gaffe (coup de base) : « La gaffe balaie un cône devant lui et repousse : recule ou passe derrière. » · En plus (renforts, v2) : « Quand ses lanternes s'ouvrent, des Éteignoirs en sortent : protège ton soigneur. » |
| `ancel` | La brume le tient comme on tient une marionnette. Mais ses coups hésitent, parfois, comme s'il retenait son bras. | Mouchage (v2) : « Il se tourne vers le brasier le plus proche de lui et le souffle : rallume-le, chaque brasier allumé l'affaiblit. » · Jaillissement (phase 2) : « Il se fond dans la brume ; le cercle te suit puis se fige : bouge à ce moment-là. » · Pluie de cire froide (phase 2) : « Six cercles : sors de celui qui est sous toi. » · Appel des gardiens (phase 2) : « Une armure se relève : qu'un héros l'occupe pendant que les autres frappent. » · Course d'ombre : « Une ligne de 7 cases rougit : sors-en par le côté. » · Fléau-lanterne (coup de base) : « Sa lanterne balaie un large cône devant lui : reste sur son flanc. » · En plus (v2) : « Dans le noir complet, il frappe plus vite. Sous un quart de ses PV, il hésite parfois 2 s : tout donner. » · En plus (`chapitre1-equilibrage.md` § 6.6) : « Seul avec un Templier et un Prêtre ? Engage une troisième lame à l'auberge. » |

#### 7.2.1 Élites nommées
| id | lore |
|---|---|
| `armure_veille:Le Porte-Bannière` | La bannière est celle de la première Veille. Il garde la statue dont le nom est le plus récent. |
| `oeil_brume:L'Œil-Sentinelle` | C'était la pupille du sceau. Même quand tu es devant lui, il regarde vers la porte. |

### 7.3 Lieux — 3 zones
| id | Nom | desc |
|---|---|---|
| `brumeval_nuit` | Brumeval, la nuit | Volets clos, lanternes soufflées. Seul le phare brûle, d'une lumière bleue qui attire la brume. |
| `galerie` | Galerie des Veilleurs | (v2) L'ossuaire des anciens Veilleurs, derrière la porte du sceau. Des statues, des lanternes mortes, et une stèle gravée deux fois. |
| `oeil` | Salle de l'Œil | Une salle ronde, quatre brasiers, un œil immense gravé au mur du fond. Au-delà, une brume qui vient du nord. |

### 7.4 Lieux — PNJ
| id | Nom | role (court) | desc |
|---|---|---|---|
| `ancel` | Ancel | Veilleur disparu | Le Veilleur descendu dans la crypte il y a vingt ans. Sa lanterne est revenue sans lui. |

### 7.5 Objets (`ItemDef.name`, `desc`, et glyphes gravés)
Colonne « Glyphe » (v2) : champ facultatif `glyphs` (§ 12.3). La fiche montre le glyphe, et sa glose s'il est connu.
| id | Nom | Type | desc | Glyphe |
|---|---|---|---|---|
| `lanterne_papier` | Lanterne de papier | Objet de quête | La lanterne de Lison. Quelqu'un l'a recollée avec soin, avec une page écrite. | — |
| `ruban_lison` | Ruban de Lison | Anneau (magique, fixe) | Un ruban rouge noué en anneau. Il porte chance, mais seulement si on revient. | — |
| `coeur_tourbe` | Cœur de tourbe | Objet de quête | Un nœud de racines qui bat encore, lentement. Pour Mahaut. | — |
| `anneau_tourbe` | Anneau de tourbe | Anneau (magique, fixe) | Une racine durcie, polie par Mahaut. On ne fait plus de mauvais rêves. Presque. | — |
| `fer_veille` | Fer de veille | Objet de quête | (v2) Un morceau d'armure de Veilleur. Sous l'épaule, le poinçon : une lanterne et un trait. | `ten kel` |
| `eclat_sceau` | Éclat de sceau | Objet de quête | Un éclat de pierre violette. L'iris gravé dessus bouge quand on ne le regarde pas. | `vi` |
| `insigne_veille` | Insigne de la Veille | Amulette (magique, fixe) | (v2) Une lanterne de fer sur un cordon usé. Vingt ans sur la rambarde du phare. Un signe au dos. | `oun` |
| `obole_passeur` (v2, remplace `anneau_passeur`) | Obole du Passeur | Amulette (légendaire nommé) | Une pièce percée, usée par les doigts des passeurs. On la donnait pour traverser ; on la gardait pour revenir. | `sil` |
| `fleau_ancel` | Fléau des Vingt Hivers | Arme (légendaire nommé) | Une lanterne de Veilleur au bout d'une chaîne. Elle éclaire par à-coups, comme un cœur qui bat. | `aul` |
| `lanterne_ancel` | Lanterne d'Ancel | Objet clé | Une lanterne de Veilleur cabossée. Au fond dort une braise dorée, chaude comme au premier soir. | — |
| `jeton_aubin` (v2) | Jeton d'Aubin | Objet clé | Un jeton de laiton. Aubin imprime un pouvoir, une fois, à qui le lui rend. | `maël` |
| `page_ancel_1` | Journal d'Ancel, page 1 | Objet clé | « La flamme penche vers le nord. Pas un souffle de vent… Je descends demain. Seul : il faut quelqu'un en haut. » | — |
| `page_ancel_2` | Journal d'Ancel, page 2 | Objet clé | « Joris reviendra me chercher dans trois nuits. Il a promis. Je n'aurais pas dû le laisser promettre. » | — |
| `page_ancel` (existe) | Journal d'Ancel, page 3 | Objet clé | (desc inchangée) | — |
| `page_ancel_4` | Journal d'Ancel, page 4 | Objet clé | Encre fraîche. « Il ne vit pas en bas. Il attend un signal. Si quelqu'un lit ceci : n'allume rien de bleu. » | — |
| `arme_veilleur` (existe, v2) | Arme de Veilleur | Arme | desc inchangée (« Gravée d'une lanterne. ») | `ten` |
| `embleme` (existe, v2) | Emblème d'éveil | Objet clé | Un signe y est gravé. Il éveillera une compétence cachée. | `ilé` |

Nom du légendaire d'Ancel : « Fléau des Vingt Hivers » (et non « Fléau-lanterne d'Ancel » de
`chapitre1-equilibrage.md` § 10.2) : sa fiche dit où il tombe, et le nom d'Ancel y révélerait la fin dès le début.
L'id `fleau_ancel` ne bouge pas.

### 7.6 Les 2 aspects inédits (`AspectDef`)
Chiffres et emplacements de `chapitre1-equilibrage.md` § 11 ; textes affichés :
| id | name | suffix | Catégorie | text | tip |
|---|---|---|---|---|---|
| `asp_dernier_passage` | Aspect du Dernier passage | du Dernier passage | Défensif | Quand un héros du groupe tombe à moins de 6 cases du porteur (le porteur compris), il se relève aussitôt avec {v} de ses PV. Une fois toutes les 90 s pour tout le groupe. | Boss longs, groupe dont le soigneur tombe souvent. |
| `asp_lanterne_sourde` | Aspect de la Lanterne sourde | de la Lanterne sourde | Offensif | Toutes les 6 s, le coup de base suivant libère une onde de lumière là où il touche : {v} de l'attaque aux ennemis à 2 cases, ébranlés 2 s. | Meutes serrées et boss : l'ébranlement fait frapper tout le groupe plus fort. |

Légendaires nommés : `Named("obole_passeur", "asp_dernier_passage", 100)`, `Named("fleau_ancel", "asp_lanterne_sourde", 100)` ;
`Signature("passeur", "obole_passeur")`, `Signature("ancel", "fleau_ancel")`.

---

## 8. Messages courts : récapitulatif pour le programmeur
| Où | Champ | Texte |
|---|---|---|
| Passeur | éveil (`sfxWake`) | Une barque remonte du fond. Quelqu'un est debout à la proue. |
| Passeur | `addsMsg` (v2 aligné) | Des Éteignoirs s'échappent de ses lanternes ! |
| Passeur | `phase2Msg` (v2 aligné) | Ses lanternes de noyés s'ouvrent ! |
| Passeur | mort | La barque sombre. Sa lanterne roule sur les pavés et s'éteint. |
| Passeur | après | L'aube se lève sur Brumeval. |
| Veilleur sans visage | éveil | La silhouette lève sa lanterne. Sous la capuche, rien que de la brume. |
| Veilleur sans visage | `phase2Msg` | L'œil s'ouvre ! |
| Veilleur sans visage | phase 3 | Le Veilleur résiste ! / Les brasiers se rallument seuls. |
| Veilleur sans visage | attaque annulée | Il hésite… |
| Veilleur sans visage | noir complet | Dans le noir, il s'emballe ! |
| Veilleur sans visage | `addsMsg` | Des armures se relèvent ! |
| Veilleur sans visage | mouchage / rallumé | Il souffle un brasier ! / Le brasier reprend. |
| Veilleur sans visage | refait (début / fin) | La brume reforme le Veilleur… / La brume relâche le Veilleur… pour cette nuit. |
| Veilleur sans visage | `keyMsg` (après la scène) | Lanterne d'Ancel |
| Porte-Bannière | `crustText` | Garde de fer |
| Grand Cerf blanc (v2) | mort, 1re victoire | Sur la lanterne brisée, un signe de lumière tremble, puis s'éteint. |
| Puits, sortie 2 | `lockMsg` / `openMsg` | La porte scellée ne bouge pas. Elle est tiède. / Le sceau s'est fendu : la porte est entrouverte. |
| Galerie, sortie est | `lockMsg` / `openMsg` | Une grille de fer ferme le fond. Quatre lanternes éteintes la regardent. / La grille remonte dans un grincement de chaînes. |
| Salle de l'Œil, fond | `lockMsg` | Une brume froide, qui sent la neige. Pas encore. |
| Village de nuit, sortie 1 | `lockMsg` | La brume a pris la route de la Lisière. Pas cette nuit. |
| Portail de Sibre | option | Feu de veille du Puits |
| Tombée de la nuit | notification | La nuit tombe d'un coup. Les volets claquent dans toute la rue. |
| Lanterne du Passeur (v2) | confirmation / allumée / fin | Allumer la lanterne du Passeur ? La nuit retombera sur Brumeval. / La mèche prend. L'étang se met à bouillonner. / La barque sombre. L'aube revient, comme si de rien n'était. |
| Mot appris (v2) | notification dorée | Mot appris : oun, rentrer |
| Plusieurs mots (v2) | notification dorée | 3 mots appris : aul, flamme · ten, tenir · han, porte |
| Phrase comprise (v2) | notification dorée | Phrase comprise : « Tiens fermé. » |
| Astuce, 1er glyphe vu (v2) | astuce | Les Échos parlent en signes de lumière. Chaque mot appris s'affichera sous son signe. |
| Astuce, 1er mot appris (v2) | astuce | Mot appris. Retrouve-le dans le Carnet des Échos, onglet Quêtes. |
| Astuce, 1re Pierre d'Écho (v2) | astuce | Une Pierre d'Écho : le même texte, en signes et en lettres. Il y en a d'autres. |

---

## 9. Points pour le programmeur et le producteur
1. **Récit** : les lignes `[Récit]` et les lignes entre parenthèses se montrent sans nom au-dessus de la bulle. Si
   `Say` ne le permet pas, garder les parenthèses dans la bulle du PNJ.
2. **2e récompense** (`rewardItem2`) : `q_lison` (page 1) et `q_tourbe` (Anneau de tourbe). Repli si le champ n'est
   pas ajouté : la lanterne de Lison donne aussi `page_ancel_1` (`item2` du `PropDef`), et la 3e réplique de Lison
   devient « Garde la feuille écrite, moi je redessinerai un chat. Tiens, mon ruban. ».
3. **Message au ramassage** (`dropMsg`, facultatif) : `q_tourbe`, au premier cœur.
4. **Conditions d'offre et de rendu** : `q_pages` proposée dès qu'on a une page (`offerCond`) et rendue seulement
   après `q_oeil` (`turnInCond`). `q_sceau` : sceau examiné. `q_rallumer` (Talk, même donneur et même destinataire) :
   rendue à la conversation suivante. Orso rend `q_oeil`, puis `q_pages`, avant de proposer la fin.
5. **Textes en deux états** : le sceau du Puits (fermé / ouvert), les 4 lanternes de la Galerie, la réplique d'Orso
   après la fin, la Pierre d'Écho (première lecture / relecture).
6. **Divulgation** : boss final nommé « Le Veilleur sans visage » sur la barre de boss et dans l'encyclopédie, et
   message de phase 3 « Le Veilleur résiste ! » (`chapitre1-equilibrage.md` dit « Ancel résiste ! ») ; le nom d'Ancel
   arrive dans la scène. Au producteur de trancher ; la v2 garde « Le Veilleur ».
7. **Passeur refaisable** : réglé par la lanterne du Passeur (`chapitre1-equilibrage.md` § 12.3 ; textes § 4.1).
8. **Obole du Passeur** : amulette (id `obole_passeur`), l'icône prévue devient `obj_obole_passeur`.
9. **Lison en famille** : la chaîne Lison suppose qu'elle reste au village de jour ; la nuit, elle est rentrée.
10. **Bulles des Échos** (v2) : format et règles d'affichage au § 12.2. Elles respectent la règle de l'écran
    (petites, au-dessus de la tête, une seule à la fois).
11. **Carnet des Échos** (v2) : dans l'onglet Quêtes, pas dans l'Encyclopédie (§ 12.5). L'encyclopédie reste
    complète dès le début ; la langue, elle, s'apprend : c'est l'histoire.
12. **Mots appris** (v2) : par une quête (`teachWord`), une réplique (`NpcTalk.teachWord`), un objet à toucher
    (`PropDef.words`) ou un dialogue scripté (aube de Maëlle). Détail § 12.3.
13. **Images des glyphes** (v2) : facultatives, repli texte (§ 12.4). Marque-glyphe des 6 Échos sur leurs images :
    au directeur artistique (retouche ou calque posé par le code), à chiffrer.
14. **Pierre d'Écho obligatoire** (v2) : étape de `q_oeil` ; ne ferme aucune porte.
15. **Famille des monstres** (v2) : champ `family`, filtre du Bestiaire et fiche « Ce qu'il dit » (§ 7.1).

À faire valider : récompenses et XP d'une phrase comprise par le `game-designer` ; placement de la lanterne de Lison,
de la cape de l'îlot, des 4 lanternes, de la Pierre d'Écho, du socle effacé, de la page 4, du mur gravé, de la
lanterne du Passeur et des sorties par le `level-designer`.

---

## 10. Les Échos au chapitre 1 (v2)

### 10.1 Les familles
| Monstre | Famille | Parle ? | Où au ch. 1 |
|---|---|---|---|
| Loup gris, Champignon rôdeur, Slime de mousse, Grand Cerf blanc | Faune troublée | non | Lisière |
| Échassier pâle, Crapaud-falot, Tourbier | Faune troublée | non | Marais, Chapelle, Puits |
| Follet de tourbe, l'Avaleuse de lueurs | Chose de brume | non | Marais, Puits |
| Éteignoir, Œil de brume | Chose de brume | non | Nuit, Galerie, Salle de l'Œil |
| **Lanternier noyé** (et l'Ancien Lanternier) | Écho | oui | Marais, Chapelle, Puits |
| **Le Sonneur noyé** | Écho | oui | Chapelle |
| **Cirier pâle** | Écho | oui | Nuit, Galerie |
| **Armure en veille** (et le Porte-Bannière) | Écho | oui | Galerie, Salle de l'Œil |
| **Le Passeur noyé** | Écho | oui | Nuit |
| **Le Veilleur sans visage** | Écho | oui | Salle de l'Œil |

Les échassiers appelés par le Sonneur et les Éteignoirs du Passeur ne parlent pas.

### 10.2 Quand un Écho parle
- **Cri d'engagement** : une fois par combat, quand la meute engage. Seul le premier membre de la meute parle.
- **Cri d'alerte** : au début de l'annonce de son attaque spéciale, la première fois, puis une fois sur trois.
- **Dernier mot** : à sa chute, s'il en a un.
- **Boss** : chaque bulle une fois par phase.
- Bulle petite, au-dessus de la tête, glyphes d'environ 22 points, 1,6 s ; 2,4 s si la phrase est comprise (la
  traduction en clair remplace alors les gloses). Une seule bulle d'Écho à l'écran ; une nouvelle remplace l'ancienne.
- Chaque phrase entendue s'inscrit au Carnet (avec ses glyphes et son son), même si aucun mot n'est connu.

### 10.3 Leurs répliques
« Lisible au ch. 1 » = ce que le joueur peut lire au mieux en fin de chapitre (gloses). Les traductions cachées ne
s'affichent en clair qu'une fois tous les mots connus.

| id de phrase | Monstre | Moment | Glyphes (son) | Mot à mot | Traduction cachée | Lisible au ch. 1 |
|---|---|---|---|---|---|---|
| `lanternier_cri` | Lanternier noyé | engagement | `nô · aul · iss` | non · allumer · froid | N'allume pas le bleu. | ? · flamme · ? |
| `lanternier_alerte` | Lanternier noyé, Ancien Lanternier | avant l'appel des follets | `ia · rhé · ess` | un · deux · trois | Un, deux, trois. | ? · ? · trois |
| `sonneur_cri` | Le Sonneur noyé | éveil | `oun oun · ar · mour` | rentrer (tous) · avant · nuit | Rentrez avant la nuit. | rentrer · rentrer · ? · ? |
| `sonneur_alerte` | Le Sonneur noyé | avant le glas | `oun oun` | rentrer (tous) | Rentrez ! (l'abri est sous la cloche) | rentrer · rentrer |
| `sonneur_phase2` | Le Sonneur noyé | phase 2 | `mour · ven` | nuit · venir | La nuit vient ! | ? · ? |
| `cirier_cri` | Cirier pâle | engagement | `maël · ané` | souvenir · nous | Souvenez-vous de nous. | ? · ? |
| `cirier_alerte` | Cirier pâle | avant le jet de cire | `nô · tô` | non · ici | Pas là ! | ? · ? |
| `armure_cri` | Armure en veille, Porte-Bannière, armures d'Ancel | engagement | `ten · kel` | tenir · fermé | Tiens fermé. | **tenir · fermé** : phrase comprise si « kel » appris (`q_fer`) |
| `armure_mort` | Armure en veille | chute | `fen` | s'éteindre | Enfin. Je m'éteins. | ? |
| `passeur_cri` | Le Passeur noyé | éveil | `sé oun · ess mour` | moi · rentrer · trois · nuit | Je reviens. Trois nuits. | ? · rentrer · trois · ? |
| `passeur_alerte` | Le Passeur noyé | avant la barque | `sil` | traverser | Je traverse ! | ? |
| `passeur_phase2` | Le Passeur noyé | phase 2 | `tem · sé` | attendre · moi | Attends-moi. | ? · ? |
| `passeur_mort` | Le Passeur noyé | chute | `oun` | rentrer | Je rentre. | rentrer |
| `ancel_cri` | Le Veilleur sans visage | éveil | `han kel · vé` | porte · fermé · partir | La porte est fermée. Va-t'en. | porte · fermé · ? |
| `ancel_alerte` | Le Veilleur sans visage | avant la course d'ombre | `vé` | partir | Écarte-toi ! | ? |
| `ancel_mouchage` | Le Veilleur sans visage | mouchage | `nô · nô` | non · non | Non… non… | ? · ? |
| `ancel_phase2` | Le Veilleur sans visage | phase 2 | `vi · vi` | voir · voir | Il regarde. Il regarde. | ? · ? |
| `ancel_resiste` | Le Veilleur sans visage | phase 3 | `ten · ten` | tenir · tenir | Tenir… tenir… | **tenir · tenir** : phrase comprise (Pierre lue juste avant) |
| `ancel_fin` | Ancel (scène, et fin du chapitre) | après la révélation | `oun lenn-a · ar · mour` | rentrer · mon petit · avant · nuit | Rentre, mon petit. Avant la nuit. | rentrer · ? · ? · ? |
| `cerf_lanterne` | lanterne brisée du Cerf | mort du Cerf | `ven` | venir | Viens. | ? |
| `silhouette_lisiere` | silhouette (facultatif) | Lisière | `ven` | venir | Viens. | ? |
| `silhouette_ilot` | silhouette (facultatif) | îlot du Marais | `tem` | attendre | J'attends. | ? |
| `sceau` | sceau du Guetteur | porte du Puits | `vel` | Veilleur | Veilleur. | ? |

Pourquoi ces phrases (pour la réécriture future, ne pas les changer) : chaque cri d'engagement est ce que l'Écho
disait de plus important de son vivant ; chaque cri d'alerte prévient de sa propre attaque (bible § 2.4). Les deux
moments forts du chapitre 1 : les armures disent le poinçon de Bram, et le Veilleur sans visage, quand il résiste,
dit « Tenir… tenir… » juste après que le joueur a appris « tenir » sur la Pierre.

---

## 11. Les 6 mots du chapitre (v2)

| Mot | Glose | Glyphe | Où | Comment | Obligatoire ? |
|---|---|---|---|---|---|
| **ess** | trois | trois points en triangle | Marais, rendu de `q_balises` | Oriane dit « ess » et trace trois points dans la vase (§ 3.8). Repli : Gaël au matin (§ 4.2). | oui |
| **oun** | rentrer | chevron recourbé sous une anse de lanterne | Village de nuit, aube | Maëlle chante la berceuse, dit le seul mot qu'elle connaît et le trace sur la buée (§ 4.1). | oui |
| **aul** | flamme | goutte, pointe en haut | Galerie | Pierre d'Écho (§ 4.3) | oui |
| **ten** | tenir | carré surmonté d'une anse | Galerie | Pierre d'Écho | oui |
| **han** | porte | deux traits debout sous une anse | Galerie | Pierre d'Écho | oui |
| **kel** | fermé | barre épaisse couchée | Village, rendu de `q_fer` | Bram : « Ce trait, les vieux l'appelaient « kel ». Fermé. » (§ 5.8) | non (secondaire) |

**Ce que le joueur lit, dans une partie normale**
| Moment | Mots connus | Ce qui change |
|---|---|---|
| Acte I-II, avant le rendu de `q_balises` | 0 | Les bulles ne montrent que des glyphes. Le joueur apprend qu'ils existent. |
| Après `q_balises` | ess | L'Ancien Lanternier : « ? · ? · trois ». Il compte. |
| Nuit bleue | ess | Le Passeur : « ? · ? · trois · ? ». Gaël : « C'était Joris. » |
| Aube | ess, oun | La berceuse : le joueur y entend les mots des Échos (« mour », « oun »). |
| Galerie, Pierre lue | + aul, ten, han | Les armures : « tenir · ? ». Les Ciriers ne disent toujours rien de lisible. |
| Après `q_fer` | + kel | Les armures : « Tiens fermé. » (phrase comprise). Bram réagit (§ 4.7). |
| Salle de l'Œil | 5 ou 6 | « porte · fermé · ? » ; en phase 3, « Tenir… tenir… » (phrase comprise). |
| Fin | 5 ou 6 | La dernière phrase d'Ancel : « rentrer · ? · ? · ? ». |

En revenant battre le Sonneur (boss refaisable), le joueur lit « rentrer · rentrer » juste avant le glas : s'il
comprend, il se colle à lui. C'est la première fois que la voix d'un Écho l'aide.

---

## 12. Bulles et Carnet : pour le programmeur et l'ux-mobile (v2)

### 12.1 Table des mots
`Database.Words` : `id` (le son, sans accent pour la clé : `ess`, `oun`, `aul`, `ten`, `han`, `kel`…), `sound`
(« oun »), `gloss` (« rentrer »), `meaning` (« revenir, rentrer chez soi »), `glyph` (image `Glyphes/glyphe_<id>`),
`source` (texte court du Carnet : « Maëlle, à l'aube de la nuit bleue »). La table complète des 40 mots est dans
`echos-bible.md` § 5.4 ; seuls les 26 du § 12.4 servent au chapitre 1.

### 12.2 Bulles en glyphes
- Écriture dans les données : `[[oun oun · ar · mour]]`. Le point médian sépare les mots affichés ; un mot doublé
  (`oun oun`) s'affiche en deux glyphes ; `lenn-a` = glyphe « lenn » avec un point dessous.
- Chaque glyphe : son image (ou le son en italique tant que l'image manque), et dessous sa glose dorée si le mot est
  connu, sinon rien. Quand tous les mots sont connus : la traduction cachée en clair, entre guillemets, à la place.
- Les phrases des monstres : champs nouveaux de `MonsterDef` (`family`, `echoCry`, `echoAlert`, `echoPhase2`,
  `echoPhase3`, `echoDeath`, `echoSnuff`) qui contiennent l'id de phrase du § 10.3. Les phrases : `Database.Phrases`
  (`id`, glyphes, traduction cachée).
- Dans un dialogue (`Say`) : une ligne qui commence par `[[` se montre sans nom, en glyphes.
- Dans les toasts : pas de glyphes (texte seul).

### 12.3 Champs à ajouter
- `QuestDef.teachWord` (mot appris au rendu) : `q_balises` (ess), `q_fer` (kel).
- `NpcTalk.teachWord` : Gaël `matin_gael` (ess, s'il n'est pas déjà connu).
- `PropDef.words` (mots appris à la lecture) : `pierre_galerie` (« aul ten han »).
- Dialogue scripté de l'aube : apprend « oun » et ajoute le texte « Berceuse de Maëlle » au Carnet.
- `ItemDef.glyphs` (facultatif) : glyphe gravé montré sur la fiche (§ 7.5).
- `MonsterDef.family` : 0 Faune troublée, 1 Écho, 2 Chose de brume (§ 10.1).
- Conditions nouvelles pour `Game.Cond` : `word:<id>` (mot connu), `phrase:<id>` (phrase comprise).
- Sauvegarde : deux listes en plus, `words` (mots appris) et `heard` (phrases entendues). Une sauvegarde plus ancienne
  se lit telle quelle ; si `q_balises` y est déjà rendue, donner « ess » ; si la nuit bleue est finie, donner « oun »
  et la berceuse.

### 12.4 Images (facultatives) et sons
- `Assets/Resources/Glyphes/glyphe_<id>.png` : 26 glyphes au chapitre 1 : aul, ten, han, oun, ess, kel, nô, iss, ia,
  rhé, ar, mour, ven, sé, sil, tem, maël, ané, tô, vé, vi, lenn, fen, vel, hal, ilé. Style : `echos-bible.md` § 5.2.
  Repli : le son en italique (« oun »), jamais un dessin fait par le code.
- Sons facultatifs : `mot_appris` (repli `quete`), `phrase_comprise` (repli `quete`), `echo_murmure` à l'apparition
  d'une bulle (repli : rien).

### 12.5 Le Carnet des Échos (onglet Quêtes)
Trois parties, en grandes cases faciles à toucher :
- **Mots** : les glyphes rencontrés. Connu : glyphe, glose, sens, d'où il vient. Vu mais inconnu : glyphe et « ? ».
- **Phrases entendues** : par Écho (ou objet), glyphes, son, gloses connues ; traduction en clair si comprise ;
  « 2 mots sur 4 ».
- **Textes** : « Berceuse de Maëlle » (les 4 vers chantés, les mots connus soulignés en doré), « Pierre d'Écho de la
  Galerie » (lettres et glyphes), « Dernière phrase d'Ancel ».
Point doré sur l'icône Quêtes quand un mot est appris, jusqu'à l'ouverture du Carnet.

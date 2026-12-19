# Chapitre 1 — Textes (lot 1 de `specs/chapitre1.md` § 3)

Écrit par le narrative-designer le 19 déc. 2026. Aucun fichier de code touché.
Ce document donne tous les textes du chapitre complet : ajouts aux actes I-II, scènes de l'acte III, 3 quêtes
principales et 5 secondaires (format `QuestDef`), pages du journal d'Ancel, messages courts, fiches d'encyclopédie.

Règles suivies :
- une bulle = 2 lignes au plus sur l'iPhone à l'horizontale (100 caractères au plus, la plupart sous 90) ;
- le héros ne parle pas : les PNJ réagissent à ce qu'il a « dit » hors champ ;
- aucun accord au genre du héros (« quelqu'un est descendu », « petit » déjà employé par Maëlle et Gaël) ;
- `[Récit]` = ligne de narration, sans nom au-dessus de la bulle (voir § 9, point 1).

Chiffres (XP, or, récompenses) : ceux de `chapitre1.md` § 2.2-2.3, à valider par le `game-designer`.
Lieux, objets à toucher et sorties : à placer et valider par le `level-designer`.

---

## 1. Fiche de continuité

### 1.1 Ce que le joueur apprend, et où
| Révélation | Où | Qui |
|---|---|---|
| Ancel est le Veilleur disparu ; Orso a fait sa Veille avec lui, il est resté en haut | Acte I, après le Cerf | Orso (réplique ajoutée) |
| L'homme sans visage a déjà rendu sa lanterne à Lison ; il répare ce qu'il touche | Acte I | Lison (`q_lison`) |
| La flamme penchait vers le nord il y a vingt ans ; Ancel est descendu seul exprès | Acte I | Page 1 |
| Joris, le passeur, a fait traverser Ancel et devait revenir le chercher | Acte II | Page 2, Oriane, Gaël |
| « Quelqu'un, derrière, attend qu'on éteigne tout » | Acte II | Page 3 (existe) |
| Le village fait le même rêve : une lumière au nord qui attend une réponse | Acte II | Mahaut (`q_tourbe`) |
| La flamme mère revient bleue ; elle ne se laisse pas souffler | Fin de l'acte II | Orso (`q_avaleuse`) |
| Le Passeur noyé est Joris | Acte III, matin | Orso puis Gaël |
| Les armures des Veilleurs étaient forgées pour « tenir fermé » : les Veilleurs prenaient la brume sur eux | Acte III | Bram (`q_fer`) |
| Ancel est vivant (encre fraîche) ; il ne fallait rien allumer de bleu ; le Guetteur attend un signal | Acte III, Galerie | Page 4 |
| Statue au nom d'Ancel, gravé récemment, sans nombre d'hivers | Acte III, Galerie | 4e lanterne |
| Ancel = la silhouette ; il a tenu la porte vingt ans ; il a pendu sa lanterne au Cerf ; le phare bleu était le signal ; le Guetteur regarde depuis le nord ; les balises étaient une ligne de garde | Acte III, fin | Ancel (scène) |
| Ancel avait dit à Orso : « Si un jour elle brûle bleu, souffle-la » | Acte III, retour | Orso (`q_oeil`, rendu) |
| Orso avait dix-sept ans ; il a attendu trois nuits, comme Joris, puis plus personne | Acte III, retour | Orso (`q_pages`, rendu) |
| À travers un éclat du sceau : de la neige, des feux sur des tours | Acte III | Aubin (`q_sceau`) |
| Maëlle avait choisi Ancel pour la Veille ; elle a choisi le héros, pas au hasard | Épilogue | Maëlle |
| Une lumière bleue répond au phare doré, au nord | Fin | Scène finale |

### 1.2 Ce qui reste caché (chapitre 2)
- Qui est le Guetteur, ce qu'il veut, pourquoi il a fait tomber les balises une à une.
- Les feux sur des tours, dans la neige (Aubin) ; la lumière qui a répondu.
- Pourquoi Maëlle choisit les Veilleurs, et ce que l'Emblème d'éveil éveille.
- Ce qu'Ysolde range à part sans jamais le revendre ; de qui elle tient sa recette (`encyclopedie-textes-0.13.md` § 5).
- Le Colporteur, qui arrive quand la lanterne faiblit.
- Le passage de brume au fond de la Salle de l'Œil, « vers le nord ».
- Ancel, resté derrière la porte.

### 1.3 Ce que chacun sait (et ne dit pas)
| PNJ | Sait | Cache ou tait |
|---|---|---|
| Maëlle | Que la Veille sert à garder quelque chose ; ce que l'Emblème éveille | Elle a choisi Ancel, et choisi le héros pour une raison |
| Orso | La nuit d'il y a vingt ans ; la consigne d'Ancel sur la flamme bleue | Sa honte : il n'est jamais descendu |
| Oriane | Les 32 balises, Joris, Ancel | Elle comptait les balises « pour qu'il les retrouve en remontant » |
| Gaël | Joris, ses poissons tournés vers le nord | Superstitions : ne pas dire un nom de noyé au bord de l'eau |
| Sibre | Les portails respirent ; un portail au fond de la Salle de l'Œil retient son souffle | Ce qu'il entend de l'autre côté |
| Bram | Son père forgeait les armures des Veilleurs | Il ne savait pas pourquoi « tenir fermé » ; il l'apprend avec le joueur |
| Aubin | Ce que gardent les pierres | Il a vu le nord dans un éclat, et l'a enfermé |
| Mahaut | Le rêve commun du village | Elle le fait aussi |
| Lison | L'homme sans visage est gentil | Rien : elle dit tout, personne ne la croit |

---

## 2. Voix des PNJ (rappel pour la réécriture future)
| PNJ | Voix |
|---|---|
| Maëlle | Proverbes sur la brume, calme, dit « petit ». Ne répond jamais à une question directe. |
| Orso | Phrases très courtes, répète (« Jamais. », « Elle chauffe. »). Compte en années. Culpabilité. |
| Oriane | Compte tout : planches, balises, jours, barques. |
| Sibre | Parle des portails comme de dormeurs : souffle, respiration. |
| Gaël | Superstitions, le nord, « Chut ». |
| Bram | Métal, poinçons, phrases d'artisan. Bourru, juste. |
| Mahaut | « Presque. » Humour sec. |
| Aubin | Pierres qui gardent, ce qui se voit et ne se dit pas. |
| Lison | Logique d'enfant, phrases directes, « t'as ». |
| Ancel | Phrases usées, lentes, comme quelqu'un qui n'a pas parlé depuis vingt ans. Aucune plainte. |

---

## 3. Actes I et II : ajouts

### 3.1 Orso, binôme d'Ancel (acte I, après le Cerf)
`NpcTalk` d'Orso, `cond = "quest:q_cerf"`, `flag = "vu_orso_binome"` :
1. « Maëlle m'a parlé de la lanterne, aux bois du Cerf. »
2. « On avait la même, Ancel et moi. Cet hiver-là, c'est avec lui que j'ai fait ma Veille. »
3. « Il est descendu. Moi, je suis resté là-haut. Il me l'avait demandé. »

### 3.2 Lison : la lanterne de papier (acte I)
Quête `q_lison` au § 5.4. Objet à toucher aux pierres levées de la Lisière (`level-designer`) :

`PropDef` proposé : `id = "lanterne_lison"`, `name = "Lanterne de papier"`, `verb = "Ramasser"`, `kind = PropNote`,
`item = "lanterne_papier"`, `cond = "quest:q_cerf"` (le Cerf rendu, comme la quête).
- « Une lanterne de papier, coincée entre deux pierres levées. Elle n'a pas pris l'eau. »
- « Le papier déchiré a été remplacé par une page pliée, couverte d'une écriture serrée. »
- « On y lit le mot « nord ». Le reste est trop serré pour le lire ici. »

La page elle-même est donnée par Lison au rendu (voir § 5.4 et § 9, point 2).

Apparition facultative de la silhouette (spec § 2.6), près des pierres, après le Cerf : notification seule,
« Une silhouette, entre les pierres. Elle n'y est plus. »

### 3.3 Joris, le passeur (acte II)
Page 2 sur l'îlot secret (§ 6). Répliques dites une fois :

Oriane, `cond = "item:page_ancel_2"`, `flag = "vu_oriane_joris"` :
1. « Joris ? Il faisait traverser les Veilleurs. Il n'a jamais refusé personne. »
2. « La troisième nuit, il est reparti chercher Ancel. Je compte tout. Sa barque, je ne l'ai jamais recomptée. »

Gaël, `cond = "item:page_ancel_2"`, `flag = "vu_gael_joris"` :
1. « Joris… Ne dis pas ce nom au bord de l'eau, petit. Elle écoute. »

Apparition facultative sur l'îlot (spec § 2.6) : « Quelqu'un était assis là. Il n'y a plus personne. »

### 3.4 Sibre, après l'Avaleuse (acte II, avant le rendu)
`NpcTalk`, `cond = "boss:avaleuse"`, `flag = "vu_sibre_crypte"` :
1. « Tu as vu la crypte. Pas ce qu'il y a derrière. Pas encore. »

### 3.5 Le phare bleu qui ne s'éteint pas
Rendu modifié de « Ce que boit la brume » (bloc complet au § 5.1). Le rendu ne finit plus le jeu : il lève le drapeau
« phare bleu », puis Orso propose aussitôt « La nuit bleue » (§ 5.2).

### 3.6 Page 3 (existe)
Inchangée. Seul le nom affiché change, pour s'aligner sur les 3 autres (l'id `page_ancel` ne bouge pas) :
« Journal d'Ancel, page 3 ».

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
- Orso, si on lui parle (réplique d'avancement de `q_nuit`) : « Ils soufflent les lanternes une à une. Ne leur laisse pas la rue. »

**Le Passeur noyé** (les 3 meutes vaincues) :
- Notification : « L'étang de Gaël bouillonne. »
- Éveil : « Une barque remonte du fond. Quelqu'un est debout à la proue. »
- Sous 50 % (renforts) : « Les noyés le suivent ! »
- Phase 2 (pluie de lanternes) : « Il lève sa lanterne de proue ! »
- Défaite : « La barque sombre. Sa lanterne roule sur les pavés et s'éteint. »
- Puis, fondu clair : « L'aube se lève sur Brumeval. »

### 4.2 Le matin : Sibre et le portail
Quête `q_oeil` au § 5.3. Choix du portail chez Sibre, une fois `q_oeil` acceptée : « Feu de veille du Puits ».
Message au passage : « Le portail souffle. Il fait froid, de l'autre côté. »

Répliques du matin, dites une fois (`cond = "quest:q_nuit"`, rendue) :
| PNJ | flag | Répliques |
|---|---|---|
| Maëlle | `matin_maelle` | « La brume a frappé aux volets, cette nuit. Elle n'avait jamais osé. » / « Sibre te cherche. Lui non plus n'a pas dormi. » |
| Gaël | `matin_gael` | « C'était Joris, sur la barque. Je l'ai reconnu à sa façon de pousser la gaffe. » / « Il a toujours fini ses traversées. Même celle-là. » |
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
- Le sceau, une fois ouvert (2e texte du `PropDef` `sceau_guetteur`, voir § 9, point 5) :
  « L'œil gravé est ouvert. » / « La pierre est froide, maintenant. »

**Entrée dans la Galerie** (notification, première fois) : « Des statues, alignées dans le noir. Chacune tient une lanterne morte. »

**Les 4 lanternes de Veilleurs** (`PropBeacon`, `verb = "Allumer"`, `need = "braise_veille"`). Texte lu juste après
l'allumage (une bulle) :
| id proposé | name | Texte après l'allumage |
|---|---|---|
| `statue_aude` | Lanterne de Veilleur | « Sur le socle : « Aude. La première Veille. Elle a allumé la flamme mère. » » |
| `statue_mathurin` | Lanterne de Veilleur | « Sur le socle : « Mathurin. Onze hivers sans dormir. » » |
| `statue_helis` | Lanterne de Veilleur | « Sur le socle : « Hélis. Elle a planté les trente-deux balises. » » |
| `statue_ancel` | Lanterne de Veilleur | « Sur le socle : « Ancel. » Pas de nombre d'hivers. Le nom est gratté au couteau, récemment. » |

Ids en `statue_…` pour ne pas confondre avec l'objet clé `lanterne_ancel`.
Sans la braise (ne devrait pas arriver) : « La lanterne est froide. Il faudrait une flamme. »
La 4e (`statue_ancel`) est celle que garde le Porte-Bannière.

**Grille du fond** (sortie est vers la Salle de l'Œil) :
- Fermée : « Une grille de fer ferme le fond. Quatre lanternes éteintes la regardent. »
- Ouverture : « La grille remonte dans un grincement de chaînes. »

**Page 4** : voir § 6. **Coffre** : `name = "Coffre de la Galerie"` (contenu : `game-designer`).

### 4.4 La Salle de l'Œil (`oeil`)
**Antichambre** : feu de veille (texte existant). Objet à toucher facultatif :
`PropDef` `id = "mur_compte"`, `name = "Mur gravé"`, `verb = "Examiner"`, `kind = PropNote` :
- « Des traits gravés par paquets de cinq. Des centaines. Des milliers. »
- « Les derniers paquets ne sont pas finis. Quelqu'un a cessé de compter. »

**Combat contre le Veilleur sans visage** :
- Éveil : « La silhouette lève sa lanterne. Sous la capuche, rien que de la brume. »
- Astuce (première fois) : « Chaque brasier allumé l'affaiblit. Rallume ceux qu'il souffle. »
- Mouchage : « Il souffle un brasier ! »
- Brasier rallumé : « Le brasier reprend. »
- Phase 2 : « L'œil s'ouvre ! »
- Renforts : « Des armures se relèvent ! »
- Phase 3 : « Le Veilleur résiste ! » (la spec dit « Ancel résiste ! » : voir § 9, point 6)
- Combat refait (règle de la 0.14) : « La brume reforme le Veilleur… »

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

Puis : objet `lanterne_ancel` reçu, notification « Lanterne d'Ancel », étape suivante de `q_oeil` (« Rapporter la
lanterne d'Ancel à Orso »). Le joueur rentre par le portail (parchemin ou feu de veille, au choix du programmeur).

### 4.6 Le retour au phare
1. Rendu de `q_oeil` à Orso (§ 5.3) : la consigne « souffle-la ».
2. Orso propose `q_rallumer` : « Va voir qui tu veux voir avant. Je t'attends ici. » Le joueur peut rendre ses
   quêtes secondaires et entendre les répliques d'épilogue (§ 4.7).
3. Rendu de `q_rallumer` = scène finale (§ 5.5) : le phare redevient doré, la lumière bleue répond au nord.

### 4.7 Répliques d'épilogue (après le rendu de `q_oeil`, dites une fois)
| PNJ | flag | Répliques |
|---|---|---|
| Maëlle | `fin_maelle` | « Ancel… C'est moi qui l'avais choisi pour la Veille, cet hiver-là. » / « Cette année, c'est toi que j'ai choisi. Je ne choisis jamais au hasard, petit. » / « Garde l'emblème. Au nord, il servira. » |
| Lison | `fin_lison` | « Il avait un visage, alors ? …Il était gentil, son visage ? » |
| Bram | `fin_bram` | « Il est vivant ? Alors prends soin de sa cotte. Il voudra peut-être la récupérer. » |
| Gaël | `fin_gael` | « Les balises gardaient le nord. Et mes poissons montaient la garde avec. » / « Ce soir, je pêche. Pour Joris. » |
| Sibre | `fin_sibre` | « Au fond de cette salle, il y a un portail que je n'entends pas respirer. Celui-là retient son souffle. » |
| Oriane | `fin_oriane` | « Trente-deux. Je les comptais pour lui. Pour qu'il les retrouve en remontant. » |

Après la fin (si la partie continue) : Orso, réplique ordinaire de plus : « Elle chauffe. Vingt ans que je n'avais
pas eu chaud aux mains. »

### 4.8 Cartons de fin
| Champ (`Database`) | Texte |
|---|---|
| `EndTitle` | Fin du chapitre 1 |
| `EndCardBig` | La lanterne éteinte |
| 2e carton (petit / grand) | À suivre / Chapitre 2 : Les Feux du Nord |
| `ChapterTeaser` | Le phare de Brumeval brûle de nouveau, doré et chaud.\nTrès loin au nord, une autre lumière lui a répondu. Bleue. |

L'introduction (`Hud.Intro`) ne change pas.

---

## 5. Quêtes (format `QuestDef`, prêtes à coller dans `BuildQuests`)

Les champs marqués `// à ajouter` n'existent pas encore dans `QuestDef` (voir § 9). Les conditions d'étapes
(`flag:nuit_place`…) sont des noms proposés : le programmeur les aligne sur `Game.Cond`.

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
l'étang de Gaël. Dénouement : Orso reconnaît le passeur d'Ancel ; Sibre a frappé chez lui avant le jour.
```csharp
Quests.Add(new QuestDef
{
    id = "q_nuit", title = "La nuit bleue", main = true, type = QuestType.Kill, target = "passeur", count = 1,
    giver = "orso", turnIn = "orso", prereq = "q_avaleuse", xp = 200, gold = 100,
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

### 5.3 `q_oeil` — L'œil s'ouvre (principale)
Accroche : Sibre entend un portail nouveau sous la chapelle. Complication : la Galerie, la statue au nom d'Ancel,
l'encre fraîche, puis le Veilleur sans visage. Dénouement : Ancel, la braise dorée ; au retour, la consigne
« souffle-la » qu'Orso n'a pas pu suivre. Question posée : qui a répondu, au nord ?
```csharp
Quests.Add(new QuestDef
{
    id = "q_oeil", title = "L'œil s'ouvre", main = true, type = QuestType.Kill, target = "ancel", count = 1,
    giver = "portails", turnIn = "orso", prereq = "q_nuit", xp = 450, gold = 150,
    summary = "Franchir la porte du Guetteur, sous la chapelle.",
    stepConds = new[] { "flag:vu_galerie", "flag:lanternes_galerie", "boss:ancel" },
    stepTexts = new[] { "Passer le portail de Sibre, vers le feu de veille du Puits.", "Rallumer les 4 lanternes de la Galerie des Veilleurs.", "Affronter le Veilleur sans visage, dans la Salle de l'Œil.", "Rapporter la lanterne d'Ancel à Orso." },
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

### 5.4 `q_lison` — La lanterne de papier (secondaire, acte I)
Accroche : Lison a perdu sa lanterne près des pierres levées. Complication : le papier a été remplacé par une page
écrite. Dénouement : « Il l'a encore réparée » ; Lison donne la page 1 et son ruban.
```csharp
Quests.Add(new QuestDef
{
    id = "q_lison", title = "La lanterne de papier", type = QuestType.Collect, target = "lanterne_papier", count = 1,
    giver = "enfant", turnIn = "enfant", prereq = "q_cerf", xp = 40, gold = 0, rewardItem = "ruban_lison", rewardCount = 1,
    takeItem = "lanterne_papier",
    // rewardItem2 = "page_ancel_1",                      // à ajouter (voir § 9, point 2)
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

### 5.5 `q_rallumer` — Rallumer la Veille (principale, fin du chapitre)
`ChapterEndQuest = "q_rallumer"`. Le rendu se fait à une 2e conversation (voir § 9, point 4).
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
        "Quelqu'un nous répond."
    }
});
```
Les deux lignes entre parenthèses sont du récit : la scène finale du programmeur peut les montrer sans nom (le
phare passe au doré pendant la 2e, la lumière bleue s'allume au nord pendant la 5e).

### 5.6 `q_tourbe` — Cœurs de tourbe (secondaire, acte II)
Accroche : il manque à Mahaut le remède des mauvais rêves. Complication : les cœurs battent encore, et ensemble.
Dénouement : le rêve commun, une lumière au nord qui attend une réponse (annonce la fin du chapitre).
```csharp
Quests.Add(new QuestDef
{
    id = "q_tourbe", title = "Cœurs de tourbe", type = QuestType.Collect, target = "coeur_tourbe", count = 3,
    giver = "apothicaire", turnIn = "apothicaire", prereq = "q_chemin", xp = 120, gold = 0,
    rewardItem = "potion_soin_grande", rewardCount = 3,
    // rewardItem2 = "anneau_tourbe",                     // à ajouter (voir § 9, point 2)
    dropMob = "tourbier", dropChance = 0.7f,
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
Proposée par Orso dès qu'on a une page (voir § 9, point 4 : `offerCond`). Rendu après celui de `q_oeil`.
Accroche : Orso reconnaît l'écriture. Complication : la 4e page a l'encre fraîche. Dénouement : la nuit d'il y a
vingt ans racontée par celui qui est resté en haut.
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

### 5.8 `q_fer` — Du fer de Veilleur (secondaire, acte III)
Accroche : Bram veut voir le poinçon de son père. Complication : un trait sous la marque, qu'il n'avait jamais vu.
Dénouement : les armures étaient faites pour « tenir fermé » ; les Veilleurs prenaient la brume sur eux.
```csharp
Quests.Add(new QuestDef
{
    id = "q_fer", title = "Du fer de Veilleur", type = QuestType.Collect, target = "fer_veille", count = 4,
    giver = "forgeron", turnIn = "forgeron", prereq = "q_nuit", xp = 150, gold = 0,
    dropMob = "armure_veille", dropChance = 0.6f,
    // Récompense : 40 fragments et une arme rare générée pour la classe du héros (niveau d'objet 11), à coder.
    summary = "Rapporter à Bram 4 fers de veille, pris sur les armures de la Galerie.",
    offer = new[]
    {
        "Les armures de la Galerie… C'est mon père qui les forgeait. Une par Veilleur, pour la tombe.",
        "Sibre dit qu'elles marchent. Rapporte-moi leur fer. Quatre morceaux.",
        "Je veux voir son poinçon. Savoir ce qu'il forgeait vraiment."
    },
    progress = new[] { "Quatre fers. Il signait sous l'épaule gauche, toujours." },
    done = new[]
    {
        "C'est bien sa marque. Une lanterne, et un trait dessous.",
        "Le trait, je ne l'avais jamais vu. Chez nous, ça veut dire « forgé pour tenir fermé ».",
        "Pas pour protéger celui qui est dedans. Pour garder dedans ce qu'il portait.",
        "Les Veilleurs prenaient la brume sur eux, toute une vie. Il leur forgeait de quoi la garder.",
        "Tiens. Je l'ai forgée cette nuit. Sans trait dessous."
    }
});
```

### 5.9 `q_sceau` — Ce que voit la pierre (secondaire, acte III)
Titre proposé à la place de « L'œil dans la pierre », pour ne pas doubler « L'œil s'ouvre ». Proposée par Aubin si
le sceau a été examiné (`flag:prop_sceau_guetteur`) et `q_nuit` rendue.
Accroche : Aubin veut, pour une fois, ouvrir une pierre. Complication : les éclats regardent. Dénouement : à
travers, de la neige et des feux sur des tours ; il enferme les éclats (ouverture vers le chapitre 2).
```csharp
Quests.Add(new QuestDef
{
    id = "q_sceau", title = "Ce que voit la pierre", type = QuestType.Collect, target = "eclat_sceau", count = 3,
    giver = "joaillier", turnIn = "joaillier", prereq = "q_nuit", xp = 150, gold = 0,
    dropMob = "oeil_brume", dropChance = 0.4f,           // L'Œil-Sentinelle : 100 % (à coder)
    // offerCond = "flag:prop_sceau_guetteur",            // à ajouter
    // Récompense : une impression d'aspect gratuite chez Aubin, à coder.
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

**Page 1** — lue sur la page, au rendu de `q_lison` (ou dans la fiche de l'objet) :
- « La flamme penche vers le nord. Pas un souffle de vent. Orso dit que c'est la fatigue. »
- « Je descends demain. Seul : il faut quelqu'un en haut. — A. »

**Page 2** — `PropDef` `id = "cape_ilot"`, `name = "Cape de Veilleur"`, `verb = "Examiner"`, `kind = PropNote`,
`item = "page_ancel_2"`, près du coffre du passeur (`level-designer`) :
- « Une vieille cape de Veilleur, pliée sur la pierre. Elle est sèche, au milieu de l'eau. »
- « Une page est glissée dans la doublure. »
- « « Joris m'a fait traverser sans un mot. Il reviendra me chercher dans trois nuits. » »
- « « Il a promis. Je n'aurais pas dû le laisser promettre. — A. » »

**Page 3** — inchangée (lutrin de l'ossuaire).

**Page 4** — `PropDef` `id = "page_galerie"`, `name = "Main de statue"`, `verb = "Lire"`, `kind = PropNote`,
`item = "page_ancel_4"` :
- « Une page glissée entre des doigts de pierre. L'encre est fraîche. Les lettres tremblent. »
- « « Je ne sais plus compter les hivers. Je pousse, la porte tient. » »
- « « Il ne vit pas en bas. Il regarde de très loin, et il attend un signal. » »
- « « Si quelqu'un lit ceci : n'allume rien de bleu. — A. » »

---

## 7. Encyclopédie (même format que `specs/encyclopedie-textes-0.13.md`)

L'encyclopédie est complète dès le début (0.14) : tous les textes ci-dessous sont lisibles avant d'avoir joué
l'acte III. Ils ne disent donc jamais que le Veilleur sans visage est Ancel, ni que le Passeur est Joris.

### 7.1 Bestiaire — 4 monstres et 2 boss
| id | Nom | desc | hint (indice) | Dit par |
|---|---|---|---|---|
| `eteignoir` | Éteignoir | Une boule de suie aux ailes de phalène, une mèche tordue sur la tête. Il cherche les flammes pour les moucher. | « Ils volent droit sur les lanternes. Mets-toi entre eux et la lumière. » | Orso |
| `armure_veille` | Armure en veille | L'armure d'un ancien Veilleur, vide et debout. De la brume sort des jointures et du heaume. | « Mon père les forgeait. De face, elles encaissent tout. Prends-les de côté. » | Bram |
| `cirier` | Cirier pâle | Une silhouette de cire blanche à moitié fondue, qui porte un cierge à flamme bleue. | « La cire froide colle aux bottes. Ne reste pas dans les flaques. » | Mahaut |
| `oeil_brume` | Œil de brume | Un œil qui flotte dans un anneau de brume et de vieilles chaînes. Il ne bouge pas. Il regarde. | « Une pierre qui regarde, j'en ai vu une, une fois. Ne te mets jamais dans l'axe. » | Aubin |
| `passeur` | Le Passeur noyé | Un grand passeur trempé, debout sur une barque qui n'existe plus. Des lanternes de noyés pendent à sa coque. | « Il a toujours fini ses traversées. Ne reste pas sur son chemin. » | Gaël |
| `ancel` | Le Veilleur sans visage | Une silhouette en cape de Veilleur, une lanterne au bout d'une chaîne. Sous la capuche, rien que de la brume. | « Ce qui vit dans la brume n'aime pas la lumière. Garde les feux allumés. » | Maëlle |

Nom du boss final : « Le Veilleur sans visage » (pas « Ancel, le Veilleur sans visage » : voir § 9, point 6).

#### 7.1.1 Élites nommées (clé `id:nom`)
| id | desc | hint (indice) | Dit par |
|---|---|---|---|
| `armure_veille:Le Porte-Bannière` | Plus haute que les autres, elle tient encore la bannière à la lanterne. Elle garde la dernière statue. | « Celui qui porte la bannière ne recule pour rien au monde. Ne compte pas le repousser. » | Bram |
| `oeil_brume:L'Œil-Sentinelle` | Plus grand, plus vieux que les autres yeux. Il regarde dans trois directions à la fois. | « Trois rayons en éventail. Le plus sûr, c'est d'être collé à lui. » | — |

### 7.2 Notes de veille
`tips` : une phrase par attaque, dans l'ordre du tableau `skills` proposé, puis le coup de base. L'ordre des
`skills` du Passeur et du Veilleur est une proposition : le `combat-designer` l'aligne sur ses données.

| id | lore | tips |
|---|---|---|
| `eteignoir` | Les anciens disaient qu'ils naissent des mèches soufflées avec la bouche. On éteignait les lanternes avec deux doigts mouillés. | Morsure (coup de base) : « Il recule d'un coup d'aile avant de mordre : un pas de côté, il mord le vide. » |
| `armure_veille` | Chaque Veilleur était couché dans la sienne, à la Galerie. Le poinçon sous l'épaule dit qui l'a forgée. | Coup d'écu : « Il ramène l'écu contre lui, cône rouge devant : passe dans son dos. » · Coup de base : « Son coup s'annonce longtemps : les héros fragiles ont le temps de reculer. » |
| `cirier` | On allumait un cierge par Veilleur mort, à la Galerie. Les cierges ont attendu si longtemps qu'ils ont fini par se lever. | Jet de cire (coup de base) : « Sors du cercle avant qu'il soit plein ; la flaque ralentit 3 s. » · En plus (saut en arrière) : « Il recule d'un bond quand on l'approche, puis doit attendre : frappe juste après. » |
| `oeil_brume` | Le sceau de la porte était gravé d'un œil. Ceux-là s'en sont détachés, et gardent les passages comme ils gardaient la porte. | Rayon (coup de base) : « Une ligne rouge part de lui pendant presque une seconde : sors-en par le côté, puis frappe-le. » |
| `passeur` | Il faisait traverser le marais aux Veilleurs, de nuit, sans rien demander. Un hiver, il est reparti seul chercher quelqu'un. | Barque : « Il se ramasse, un long rectangle rougit : sors-en par le côté, il traverse toute la place. » · Pluie de lanternes (phase 2) : « Six cercles tombent : sors de celui qui est sous toi. » · Gaffe (coup de base) : « La gaffe balaie un cône devant lui et repousse : recule ou passe derrière. » · En plus (renforts) : « Quand l'étang bouillonne, des échassiers sortent : ne te bats pas au bord. » |
| `ancel` | La brume le tient comme on tient une marionnette. Mais ses coups hésitent, parfois, comme s'il retenait son bras. | Mouchage : « Il souffle le brasier le plus proche d'un héros : rallume-le, chaque brasier allumé l'affaiblit. » · Course d'ombre : « Une ligne de 7 cases rougit : sors-en par le côté. » · Plongée (phase 2) : « Il se fond dans la brume ; le cercle te suit puis se fige : bouge à ce moment-là. » · Pluie de cire froide (phase 2) : « Six cercles : sors de celui qui est sous toi. » · Appel des armures (phase 2) : « Deux armures se relèvent : qu'un héros les occupe pendant que les autres frappent. » · Fléau-lanterne (coup de base) : « Sa lanterne balaie un large cône devant lui : reste sur son flanc. » · En plus (phase 3) : « Sous un quart de ses PV, il hésite parfois 2 s : c'est le moment de tout donner. » |

#### 7.2.1 Élites nommées
| id | lore |
|---|---|
| `armure_veille:Le Porte-Bannière` | La bannière est celle de la première Veille. Il garde la statue dont le nom est le plus récent. |
| `oeil_brume:L'Œil-Sentinelle` | C'était la pupille du sceau. Même quand tu es devant lui, il regarde vers la porte. |

### 7.3 Lieux — 3 zones
| id | Nom | desc |
|---|---|---|
| `brumeval_nuit` | Brumeval, la nuit | Volets clos, lanternes soufflées. Seul le phare brûle, d'une lumière bleue qui attire la brume. |
| `galerie` | Galerie des Veilleurs | L'ossuaire des anciens Veilleurs, derrière la porte du sceau. Des statues y tiennent des lanternes mortes. |
| `oeil` | Salle de l'Œil | Une salle ronde, quatre brasiers, un œil immense gravé au mur du fond. Au-delà, une brume qui vient du nord. |

### 7.4 Lieux — PNJ
| id | Nom | role (court) | desc |
|---|---|---|---|
| `ancel` | Ancel | Veilleur disparu | Le Veilleur descendu dans la crypte il y a vingt ans. Sa lanterne est revenue sans lui. |

### 7.5 Objets (`ItemDef.name` et `desc`)
| id | Nom | Type | desc |
|---|---|---|---|
| `lanterne_papier` | Lanterne de papier | Objet de quête | La lanterne de Lison. Quelqu'un l'a recollée avec soin, avec une page écrite. |
| `ruban_lison` | Ruban de Lison | Anneau (magique, fixe) | Un ruban rouge noué en anneau. Il porte chance, mais seulement si on revient. |
| `coeur_tourbe` | Cœur de tourbe | Objet de quête | Un nœud de racines qui bat encore, lentement. Pour Mahaut. |
| `anneau_tourbe` | Anneau de tourbe | Anneau (magique, fixe) | Une racine durcie, polie par Mahaut. On ne fait plus de mauvais rêves. Presque. |
| `fer_veille` | Fer de veille | Objet de quête | Un morceau d'armure de Veilleur. Sous l'épaule, un poinçon : une lanterne et un trait. |
| `eclat_sceau` | Éclat de sceau | Objet de quête | Un éclat de pierre violette. L'iris gravé dessus bouge quand on ne le regarde pas. |
| `insigne_veille` | Insigne de la Veille | Amulette (magique, fixe) | Une lanterne de fer sur un cordon usé. Elle a passé vingt ans sur la rambarde du phare. |
| `anneau_passeur` | Anneau du Passeur | Anneau (légendaire nommé) | Un anneau de fer noirci par l'eau. Les passeurs le tournaient trois fois avant de repartir chercher quelqu'un. |
| `fleau_ancel` | Fléau des Vingt Hivers | Arme (légendaire nommé) | Une lanterne de Veilleur au bout d'une chaîne. Elle éclaire par à-coups, comme un cœur qui bat. |
| `lanterne_ancel` | Lanterne d'Ancel | Objet clé | Une lanterne de Veilleur cabossée. Au fond dort une braise dorée, chaude comme au premier soir. |
| `page_ancel_1` | Journal d'Ancel, page 1 | Objet clé | « La flamme penche vers le nord. Pas un souffle de vent… Je descends demain. Seul : il faut quelqu'un en haut. » |
| `page_ancel_2` | Journal d'Ancel, page 2 | Objet clé | « Joris reviendra me chercher dans trois nuits. Il a promis. Je n'aurais pas dû le laisser promettre. » |
| `page_ancel` (existe) | Journal d'Ancel, page 3 | Objet clé | (desc inchangée) |
| `page_ancel_4` | Journal d'Ancel, page 4 | Objet clé | Encre fraîche. « Il ne vit pas en bas. Il attend un signal. Si quelqu'un lit ceci : n'allume rien de bleu. » |

Nom du légendaire d'Ancel : « Fléau des Vingt Hivers » au lieu de « Fléau-lanterne d'Ancel ». Sa fiche dit où il
tombe (« Le Veilleur sans visage ») : avec le nom d'Ancel, l'encyclopédie révélerait la fin dès le début. L'id
`fleau_ancel` ne bouge pas (il n'est jamais affiché).

### 7.6 Les 2 aspects inédits (`AspectDef`)
| id | name | suffix | Catégorie | min – max | Unité | text | tip |
|---|---|---|---|---|---|---|---|
| `asp_dernier_passage` | Aspect du Dernier passage | du Dernier passage | Défensif | 0,25 – 0,40 | Pct | Quand un allié tombe K.O. à moins de 6 cases, il est relevé aussitôt avec {v} de ses PV. Une fois toutes les 90 s. | Boss longs, groupe dont le soigneur tombe souvent. |
| `asp_lanterne_sourde` | Aspect de la Lanterne sourde | de la Lanterne sourde | Offensif | 1,20 – 1,80 | Pct | Toutes les 6 s, le coup de base suivant libère une onde de lumière : {v} de l'attaque aux ennemis à 2 cases, ébranlés 2 s. | Héros de mêlée au contact d'un boss : l'ébranlement fait frapper tout le groupe plus fort. |

Légendaires nommés : `Named("anneau_passeur", "asp_dernier_passage", 100)`, `Named("fleau_ancel", "asp_lanterne_sourde", 100)` ;
`Signature("passeur", "anneau_passeur")`, `Signature("ancel", "fleau_ancel")`.

---

## 8. Messages courts : récapitulatif pour le programmeur
| Où | Champ | Texte |
|---|---|---|
| Passeur | éveil (`sfxWake`) | Une barque remonte du fond. Quelqu'un est debout à la proue. |
| Passeur | `addsMsg` | Les noyés le suivent ! |
| Passeur | `phase2Msg` | Il lève sa lanterne de proue ! |
| Passeur | mort | La barque sombre. Sa lanterne roule sur les pavés et s'éteint. |
| Passeur | après | L'aube se lève sur Brumeval. |
| Veilleur sans visage | éveil | La silhouette lève sa lanterne. Sous la capuche, rien que de la brume. |
| Veilleur sans visage | `phase2Msg` | L'œil s'ouvre ! |
| Veilleur sans visage | phase 3 | Le Veilleur résiste ! |
| Veilleur sans visage | `addsMsg` | Des armures se relèvent ! |
| Veilleur sans visage | mouchage / rallumé | Il souffle un brasier ! / Le brasier reprend. |
| Veilleur sans visage | refait | La brume reforme le Veilleur… |
| Veilleur sans visage | `keyMsg` (après la scène) | Lanterne d'Ancel |
| Puits, sortie 2 | `lockMsg` / `openMsg` | La porte scellée ne bouge pas. Elle est tiède. / Le sceau s'est fendu : la porte est entrouverte. |
| Galerie, sortie est | `lockMsg` / `openMsg` | Une grille de fer ferme le fond. Quatre lanternes éteintes la regardent. / La grille remonte dans un grincement de chaînes. |
| Salle de l'Œil, fond | `lockMsg` | Une brume froide, qui sent la neige. Pas encore. |
| Village de nuit, sortie 1 | `lockMsg` | La brume a pris la route de la Lisière. Pas cette nuit. |
| Portail de Sibre | option | Feu de veille du Puits |
| Tombée de la nuit | notification | La nuit tombe d'un coup. Les volets claquent dans toute la rue. |

---

## 9. Points pour le programmeur et le producteur
1. **Récit** : les lignes `[Récit]` (scène d'Ancel) et les lignes entre parenthèses (`q_avaleuse`, `q_rallumer`) se
   montrent sans nom au-dessus de la bulle. Si `Say` ne le permet pas, garder les parenthèses dans la bulle du PNJ.
2. **2e récompense** (`rewardItem2`) : `q_lison` (page 1) et `q_tourbe` (Anneau de tourbe). Repli si le champ
   n'est pas ajouté : la lanterne de Lison donne aussi `page_ancel_1` (`item2` du `PropDef`), et la 3e réplique de
   Lison devient « Garde la feuille écrite, moi je redessinerai un chat. Tiens, mon ruban. ».
3. **Message au ramassage** (`dropMsg`, facultatif) : `q_tourbe`, au premier cœur. Sans lui, la surprise passe au
   rendu (les cœurs qui battent ensemble), ce qui suffit.
4. **Conditions d'offre et de rendu** : `q_pages` proposée dès qu'on a une page (`offerCond`) et rendue seulement
   après `q_oeil` (`turnInCond`), sinon « l'encre est fraîche » tombe avant la révélation. `q_sceau` : sceau
   examiné. `q_rallumer` (Talk, même donneur et même destinataire) : rendue à la conversation suivante, jamais dans
   celle de l'offre. Orso rend `q_oeil`, puis `q_pages`, avant de proposer la fin.
5. **Textes en deux états** : le sceau du Puits (fermé / ouvert), les 4 lanternes de la Galerie (texte après
   l'allumage), la réplique d'Orso après la fin. Si `PropDef` n'a pas de 2e texte, garder les textes actuels.
6. **Divulgation** : boss final nommé « Le Veilleur sans visage » sur la barre de boss et dans l'encyclopédie, et
   message de phase 3 « Le Veilleur résiste ! » ; le nom d'Ancel arrive dans la scène. Écart avec la spec (« Ancel,
   le Veilleur sans visage », « Ancel résiste ! ») : au producteur de trancher.
7. **Passeur refaisable** : avec la 0.14, une carte se repeuple boss compris quand on y revient, mais le village
   de nuit n'existe que pendant `q_nuit`. Pour refaire le Passeur (règle de la
   0.14), il faut un autre endroit ou une autre condition (par exemple l'étang de Gaël à la nuit tombée). Au
   producteur et au level-designer.
8. **Anneau du Passeur et catégorie** : « Dernier passage » est défensif, catégorie qu'un anneau ne porte pas dans
   les tirages (`AspectSlots`). `Named` l'impose quand même ; au recueil, il s'imprimera sur Torse, Tête ou
   Amulette. Au `game-designer` de valider (sinon : l'Anneau du Passeur devient une amulette).
9. **Lison en famille** : la chaîne Lison (offre, matin, épilogue) suppose qu'elle reste au village de jour.
   Pendant la nuit, elle est rentrée chez elle comme les autres.

À faire valider : récompenses et chiffres par le `game-designer` ; placement de la lanterne de Lison, de la cape
de l'îlot, des 4 lanternes, de la page 4, du mur gravé et des sorties par le `level-designer`.

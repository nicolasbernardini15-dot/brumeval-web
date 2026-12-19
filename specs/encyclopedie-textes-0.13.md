# Bêta 0.13 — Textes de l'encyclopédie

Textes pour `specs/encyclopedie-0.13.md` (§ 3.2, § 4.1, § 4.5, § 5). Écrits par le narrative-designer le 19 déc. 2026.
Aucun fichier de code touché : le programmeur les colle dans `Database.cs`.

Champs proposés :
- `MonsterDef.desc` : visible dès la rencontre.
- `MonsterDef.hint` (champ nouveau) : l'indice, affiché tant que le monstre n'a pas été vaincu, en italique, suivi
  du nom de celui qui le dit (colonne « Dit par », facultative : on peut ne garder que la phrase).
- `MonsterDef.lore` et `MonsterDef.tips` : les « Notes de veille », visibles une fois le monstre étudié.
- `MapDef.desc`, `NpcDef.desc` (+ `NpcDef.role` court, pour la ligne sous le nom).

Règle de lecture : 2 lignes au plus sur le parchemin de l'iPhone. Les guillemets « » font partie du texte des indices.

---

## 1. Bestiaire — les 11 monstres

| id | Nom | desc | hint (indice) | Dit par |
|---|---|---|---|---|
| `champignon` | Champignon rôdeur | Un champignon qui marche, lentement, et se tasse avant de frapper. On le croirait inoffensif. | « Son chapeau soigne la fièvre de brume. Encore faut-il qu'il te laisse le cueillir. » | Ysolde |
| `loup` | Loup gris | Maigre, gris, toujours en bande. Il mord quand on lui tourne le dos. | « Ils sortent de la forêt depuis que la flamme est morte. Ne leur tourne jamais le dos. » | Orso |
| `slime` | Slime de mousse | Une boule de mousse humide qui gonfle par à-coups avant de bondir. | « Ça mange mon charbon et ça glisse sous la lame. Vise bien. » | Bram |
| `cerf` | Grand Cerf blanc | Le gardien de la forêt des Saules, blanc comme la brume. Quelque chose pend à ses bois. | « Quand il se cabre, écarte-toi. Quand le sol rougit, bouge. » | Maëlle |
| `echassier` | Échassier pâle | Un grand oiseau d'eau tout en os, les plumes collées par la vase. Il replie le cou avant de piquer. | « Quand il replie le cou, fais un pas de côté. Son bec ne va que tout droit. » | Oriane |
| `crapaud` | Crapaud-falot | Gros comme un chien, une petite lanterne de chair sur la tête. De loin, on le prend pour une balise. | « Ils pêchent avec une lanterne sur la tête. Attention, ça crache. » | Gaël |
| `follet` | Follet de tourbe | Une boule de feu froid née de la tourbe, avec deux yeux ronds. Il fonce, gonfle et éclate. | « Si une petite flamme te fonce dessus, ne l'attends pas. Elle éclate. » | Oriane |
| `tourbier` | Tourbier | Un tas de tourbe et de racines qui marche, un vieux pieu planté dans le dos. Rien ne le fait reculer. | « Quand il lève les deux bras, ne reste pas devant lui. » | Oriane |
| `lanternier` | Lanternier noyé | Un ancien allumeur de lanternes, trempé, sa perche à la main. Sa lanterne brûle violet. | « Vise celui qui porte la lanterne. Les petites flammes s'éteignent avec lui. » | Oriane |
| `sonneur` | Le Sonneur noyé | Un géant noyé qui traîne une cloche fêlée au bout d'une chaîne. Il s'en sert comme d'une masse. | « On disait que sous la cloche, c'était le seul endroit où on n'entendait pas le glas. » | Gaël |
| `avaleuse` | L'Avaleuse de lueurs | Une immense lamproie de brume, presque transparente. Dans son ventre flottent des flammes. | « Ne te fie pas aux lumières, en bas. » | Oriane |

### 1.1 Élites nommées (cases à part, clé `id:nom` de la sauvegarde)

| id | desc | hint (indice) | Dit par |
|---|---|---|---|
| `tourbier:Grand Tourbier` | Plus vieux et plus large que les autres, il garde l'îlot est. Une croûte de vase le couvre quand on le blesse. | « Quand la vase le recouvre, attends qu'elle tombe. Frapper la croûte, c'est frapper un mur. » | Oriane |
| `lanternier:Ancien Lanternier` | Le plus vieux des allumeurs, sur l'îlot nord, là où plus rien ne brille. Il appelle plus de follets que les autres. | « Sur la vieille passerelle, il y en a un qui tire trois lueurs à la fois. Ne reste pas en face. » | Oriane |
| `echassier:Échassier-roi` | Plus grand, plus rapide, et son bec pique deux fois à la fois. Les autres échassiers le suivent. | « Deux lignes partent de son bec, pas une. Écarte-toi franchement. » | — |

---

## 2. Notes de veille (monstre étudié)

`lore` : une ligne d'histoire. `tips` : une phrase par attaque, dans l'ordre du tableau `skills` du monstre, puis
le coup de base en dernier (comme le demande la spec). Le nom de l'attaque est donné pour s'y retrouver ; il n'est
pas à afficher s'il figure déjà sur la fiche.

| id | lore | tips (ordre : `skills`, puis coup de base) |
|---|---|---|
| `champignon` | Ils poussent là où la brume reste la nuit. Ysolde sait les cuisiner, et ne dit pas qui le lui a appris. | Coup de base : « Quand il s'écrase sur lui-même, recule d'un pas : son coup ne porte pas loin. » |
| `loup` | Tant que le phare brûlait, aucun loup ne passait la lisière. Ceux-là ne chassent pas : ils fuient quelque chose. | Morsure : « Il recule et se ramasse avant de bondir : écarte-toi, il mord dans le vide. » |
| `slime` | Ils ne s'approchent que du fer rouillé. Depuis que la brume ronge le métal en une nuit, il y en a partout. | Coup de base : « Deux gonflements, puis le bond : compte, et esquive au second. » |
| `cerf` | Il veillait sur les Saules bien avant la première Veille. La lanterne pendue à ses bois était celle du Veilleur qui n'est jamais remonté. | (pas de `skills` : attaques codées à part) Piétinement : « Le sol rougit autour de lui : sors du cercle avant qu'il retombe. » · Charge : « Il baisse la tête et vise une ligne : pas de côté, jamais en arrière. » · Second anneau (sous 50 %) : « Un cercle plus large suit le premier : ne t'arrête pas au bord. » · Coup de bois : « Ses bois portent loin : reste sur son flanc plutôt que face à lui. » |
| `echassier` | Les passeurs disaient qu'ils guettaient les voyageurs tombés des passerelles. Depuis que les balises sont mortes, ils n'attendent plus qu'on tombe. | Coup de bec : « Une fine ligne rouge part de son bec : sors-en par le côté. » |
| `crapaud` | Son leurre imite la flamme des balises. Les voyageurs perdus le suivaient en croyant rentrer chez eux. | Crachat de vase : « Sors du cercle avant qu'il soit plein, et ne reste pas dans la flaque : elle ralentit. » · En plus (saut en arrière) : « Il recule d'un bond quand on l'approche, puis doit attendre : frappe juste après. » |
| `follet` | Une miette de lumière que la tourbe a recrachée. Les follets n'ont pas de mémoire, seulement faim de chaleur. | Embrasement : « Tue-le avant qu'il éclate ou sors de l'anneau. Mieux : laisse-le exploser au milieu des autres monstres. » |
| `tourbier` | Le pieu dans son dos vient d'une balise. Personne ne sait s'il l'a arraché, ou si c'est la balise qui l'a fait naître. | Écrasement : « Il lève les deux bras et un cône rouge s'étend devant lui : passe sur son flanc. » · Poing de tourbe : « Son poing s'annonce à peine : un héros fragile reste à distance. » |
| `lanternier` | Ils allumaient les trente-deux balises du marais. Ils font encore leur tournée chaque nuit, sans voir que leur flamme a changé de couleur. | Appel des follets : « Cercle violet à ses pieds : des follets arrivent. Abats-le, ils s'éteignent tous. » · Lueur froide : « La lueur avance lentement : un pas de côté suffit. » |
| `sonneur` | Il sonnait la Veille du haut de la chapelle. Sa cloche s'est tue l'hiver où le dernier Veilleur est descendu ; elle ne sonne plus que pour ceux qui approchent de l'escalier. | Glas (phase 1) : « Sa cloche s'allume au-dessus de sa tête : colle-toi à lui, dans le disque bleu. » · Double glas (phase 2) : « Deux anneaux à la suite : le disque bleu à ses pieds reste sûr pour les deux. » · Volée de cloche (coup de base) : « Il arme sa cloche, cône rouge devant lui : recule ou passe derrière. » · En plus (renforts) : « Quand l'eau des canaux bouillonne, des échassiers remontent : tiens-toi loin des bords. » |
| `avaleuse` | Elle boit la lumière comme d'autres boivent l'eau. Son nid touche la porte du Guetteur : elle n'a pas trouvé la flamme mère toute seule. | Plongée : « Le cercle te suit puis se fige : bouge à ce moment-là. » · Pluie de lueurs : « Six cercles tombent autour du groupe : sors de celui qui est sous toi. » · Lueurs perdues : « Fais exploser un follet contre elle : elle reste étourdie 2 s. » · Souffle de brume : « Ne reste pas devant sa gueule : le souffle ralentit longtemps. » · Gueule en avant : « Un long rectangle au sol : sors-en par le côté. » · Morsure (coup de base) : « Elle mord de près : les tireurs gardent leurs distances. » |

### 2.1 Élites nommées (étudiées dès la 1re victoire)
Les `tips` sont ceux du monstre de base ; le trait réservé est expliqué par la fiche (spec § 4.1).

| id | lore |
|---|---|
| `tourbier:Grand Tourbier` | Ses racines plongent jusque sous la balise de l'est. On dirait qu'il la protège autant qu'il l'empêche de brûler. |
| `lanternier:Ancien Lanternier` | Il tenait le registre des balises, autrefois. Il compte encore à voix basse, avant chaque appel. |
| `echassier:Échassier-roi` | Il est entré dans la chapelle avec l'eau et n'en est jamais ressorti. Les échassiers du marais semblent l'attendre. |

---

## 3. Lieux — les 5 zones

| id | Nom | desc |
|---|---|---|
| `brumeval` | Brumeval | Village sous la brume, au bord de la forêt des Saules. Le phare-lanterne y veille, ou devrait. |
| `lisiere` | Lisière des Saules | Sentier des saules, étang et cercle de pierres levées. Les loups en sortent depuis que la flamme est morte. |
| `marais` | Marais des Lanternes | Eau noire, îlots de tourbe et passerelles pourries. Trente-deux balises le jalonnaient ; trois tiennent encore debout. |
| `chapelle` | Chapelle engloutie | La chapelle de la Veille, à moitié sous l'eau. Sa cloche est tombée à travers le toit et bouche la nef. |
| `crypte` | Puits des Lueurs | Une salle ronde sous l'autel, quatre bassins qui luisent. Dans le mur est, une porte scellée, tiède au toucher. |

---

## 4. Lieux — les 13 PNJ

| id | Nom | role (court) | desc |
|---|---|---|---|
| `maelle` | Maëlle l'Ancienne | Doyenne du village | La doyenne de Brumeval. Elle parle de la brume comme d'une voisine qu'on connaît trop bien. |
| `orso` | Orso, gardien du phare | Gardien du phare | Vingt ans qu'il garde le phare-lanterne, à la porte de l'est. Il n'avait jamais vu la flamme s'éteindre. |
| `forgeron` | Bram, forgeron | Forgeron | Il forge, améliore et démonte. Son père forgeait pour les Veilleurs, sans jamais dire contre quoi. |
| `marchande` | Ysolde, marchande | Bric-à-brac | Elle rachète tout sans demander d'où ça vient. Certains objets, elle les range à part et ne les revend jamais. |
| `armuriere` | Solenn, armurière | Armurière | Armures, casques, gants et bottes. Sa mère cousait pour les Veilleurs : pour elle, une armure est une promesse de revenir. |
| `joaillier` | Aubin, joaillier | Joaillier | Anneaux et amulettes ; il révèle ce que la brume a voilé. Certaines pierres, il refuse de les ouvrir. |
| `apothicaire` | Mahaut, apothicaire | Apothicaire | Fioles et parchemins, au coin de la place près du puits. Elle a un remède pour chaque mal de la brume. Presque. |
| `colporteur` | Le Colporteur | Marchand de passage | Il vend des sacs fermés dont il ignore le contenu. Il arrive quand la lanterne faiblit, et personne ne l'a vu venir. |
| `aubergiste` | Corentin, aubergiste | Aubergiste | Un lit, une soupe, un coffre pour tes affaires. Jamais de questions, ni posées, ni répondues. |
| `portails` | Sibre, Maître des portails | Maître des portails | Il ramène ceux qui se sont trop éloignés. Il écoute les portails comme on écoute quelqu'un dormir. |
| `enfant` | Lison | Enfant du village | Elle a vu quelqu'un sans visage dans le marais. Personne ne la croit, sauf les traces dans la boue. |
| `pecheur` | Vieux Gaël | Pêcheur | Il connaît les histoires qu'on ne raconte plus. Ses poissons restent au fond, tournés vers le nord. |
| `oriane` | Oriane, cueilleuse de joncs | Cueilleuse de joncs | Elle vit sur pilotis à l'entrée du marais et compte tout : les planches, les balises, les jours. Elle a connu Ancel. |

---

## 5. Fiche de continuité (ce que ces textes ajoutent)

Rien n'est révélé au-delà de ce que disent déjà les PNJ et les objets. Détails nouveaux, à garder en tête pour la suite :
- **Ysolde** range à part certains objets rachetés et ne les revend jamais ; elle tient sa recette de remède de
  quelqu'un qu'elle ne nomme pas. Piste de quête secondaire possible.
- **Le Sonneur** : sa cloche s'est tue l'hiver de la descente du dernier Veilleur (Oriane dit déjà « depuis vingt ans »).
- **L'Avaleuse** n'a pas trouvé la flamme mère seule : son nid touche la porte du Guetteur. C'est la question laissée
  au joueur qui a étudié le boss, cohérente avec la page d'Ancel (« Quelqu'un, derrière, attend… »).
- **L'Ancien Lanternier** tenait le registre des balises (écho d'Oriane, qui compte tout).
- **Les slimes** suivent le fer rouillé : relie la réplique de Bram (« Le fer rouille en une nuit ») et celle de
  Solenn (« le fer, la brume le mange »).
- Le nom d'**Ancel** n'apparaît que dans la fiche d'Oriane (ses quêtes le donnent déjà). La fiche du Cerf dit « le
  Veilleur qui n'est jamais remonté », pour ne pas devancer la page du journal ni la réplique de Bram.
- Les indices « Dit par » ne citent que des répliques ou des savoirs déjà propres à chaque PNJ (Maëlle reprend sa
  consigne de la quête du Cerf, Oriane la sienne pour la crypte).

# Bêta 0.13 — Les légendaires

Demande de Nicolas : « À la Diablo, que les objets aient une couleur : blanc, bleu, jaune, et orange pour les
légendaires. Un objet existe dans toutes les raretés ; plus la rareté est haute, plus il donne de stats ; les
légendaires donnent des effets à eux (exemple : une épée dont le suffixe fait que le Tourbillon étourdit ou gèle).
Un seul légendaire par personnage dans son équipement, mais qui change la façon de jouer. Méthode Diablo 4 (un
pouvoir par légendaire), pas de panoplies. »

Tout est à nous : noms, textes, valeurs. Le principe vient de Diablo 4 (raretés, « aspects » classés par
catégorie, recueil et artisan qui recopie un aspect). Aucune panoplie.

- Calculs : `tools/sim_legendaires.py` (lancer `python3 tools/sim_legendaires.py`).
- L'encyclopédie de la même version (dont l'onglet Aspects = le recueil) : `specs/encyclopedie-0.13.md`.
- Ce document ne touche à aucun fichier de code : c'est la commande pour le `programmeur-unity`. Les fenêtres
  citées sont celles de la 0.12 (écran Sac avec le héros et ses 6 emplacements à gauche, bulle à côté de l'objet
  touché, 4 icônes en haut à droite).

---

## 0. Ce que le joueur doit ressentir

| Moment | Ressenti voulu | Ce qui le produit |
|---|---|---|
| Un faisceau orange monte au loin | « Il y a quelque chose là-bas, j'y cours. » | Faisceau haut (6 cases), point orange sur la mini-carte, son de cloche, petite ligne à gauche |
| Il lit la bulle | « Ça change mon Tourbillon ! » | L'aspect en orange avec une étoile, en une phrase, avec sa valeur |
| Il l'équipe | « Je joue autrement. » | L'effet se voit dès le premier combat (gel bleu, étoiles, rebonds, traînée de feu) |
| Il en trouve un 2e pour le même héros | « Lequel je garde ? » | Un seul légendaire par héros : on choisit, l'autre va à un compagnon ou au recueil |
| Il démonte chez Bram | « Je ne perds rien, je collectionne. » | L'aspect entre au recueil (Encyclopédie > Aspects, 13 / 32) |
| Chez Aubin | « Je fabrique MON objet. » | Il recopie un aspect du recueil sur un objet rare, qui devient orange |

---

## 1. Raretés et couleurs

### 1.1 Les quatre raretés
La couleur existe déjà dans le jeu (lueur au sol, nom). Ce qui change : l'orange n'est plus « unique » (un objet
fixe) mais **légendaire** (un objet généré + un aspect), et chaque rareté donne plus que la précédente.

| Rareté | Couleur | Propriétés tirées | Force de chaque propriété | En plus |
|---|---|---|---|---|
| Commun | blanc | 0 | — | — |
| Magique | bleu | 1 ou 2 | x 1,2 (plus forte que sur un rare) | — |
| Rare | jaune | 3 ou 4 | x 1,0 | tombe non identifié (comme en 0.11) |
| Légendaire | orange | **4** | x 1,1 | **1 aspect** ; jamais non identifié |

- Les **bonus de base** (attaque d'une arme, défense d'une armure) ne dépendent pas de la rareté : ils dépendent
  du niveau d'objet, comme aujourd'hui (+12 % par niveau au-dessus de celui de la base).
- **Tout objet de base existe dans les 4 raretés** : les bases (`baseLv > 0`) servent aussi de base aux
  légendaires. Une « Hache de fer » peut sortir blanche, bleue, jaune ou orange.
- Plafonds des propriétés en pourcentage (`PropCap`) : multipliés par la force de la rareté (critique 10 % sur
  un rare, 11 % sur un légendaire, 12 % sur un magique).

Note moyenne d'un objet (la note de la flèche verte / rouge, `ItemScore`) : « plus la rareté est haute, plus il
donne » se vérifie à tous les niveaux.

| Objet | Niveau d'objet | Commun | Magique | Rare | Légendaire |
|---|---|---|---|---|---|
| Hache (6 att.) | 3 | 21 | 31 | 42 | 47 + aspect |
| | 6 | 30 | 46 | 61 | 69 + aspect |
| | 9 | 36 | 57 | 77 | 87 + aspect |
| Armure de cuir (4 déf.) | 3 | 10 | 19 | 28 | 32 + aspect |
| | 6 | 12 | 26 | 40 | 47 + aspect |
| | 9 | 16 | 35 | 53 | 63 + aspect |

Un légendaire n'écrase pas un bon rare en chiffres (+12 %) : sa vraie valeur, c'est l'aspect. C'est voulu (pas
d'inflation qui casserait les boss).

### 1.2 Nom d'un légendaire : le suffixe
Nom = nom court de la base + suffixe de l'aspect : « Hache **du Vertige** », « Bottes **des Ricochets** »,
« Amulette **de la Mèche** ». Le suffixe ne s'accorde pas (pas de souci de féminin ni de pluriel).
Les légendaires nommés (§ 1.5) gardent leur nom propre.

### 1.3 Chances de chute

| Source | Commun | Magique | Rare | Légendaire | Avant (unique) |
|---|---|---|---|---|---|
| Monstre ordinaire (7 % d'équipement, inchangé) | 58 % | 32 % | 9 % | **1 %** | 0,5 % |
| Élite tirée au hasard | 0 | 55 % | 39 % | **6 %** | 5 % |
| Élite nommée (Grand Tourbier, Ancien Lanternier, Échassier-roi) | 0 | 30 % | 55 % | **15 %** | 5 % |
| Boss (3 objets) | 0 | 30 % | 55 % | **15 %** | 15 % |
| Boss, **première victoire** | le 1er des 3 objets est **toujours légendaire** | | | | — |
| Sac du Colporteur | 0 | 60 % | 33 % | **7 %** | 5 % |
| Vitrine des marchands | 0 | 75 % | 25 % | **0** | 0 |
| Coffres (objets à toucher) | contenu fixe, inchangé | | | | |

Règles en plus :
- **Garde-chance** (« la lueur patiente ») : chaque objet d'élite ou de boss qui n'est pas légendaire ajoute 1 à un
  compteur ; à 15, le prochain objet d'élite ou de boss est légendaire ; le compteur revient à 0 à chaque
  légendaire obtenu (butin ou Colporteur). Invisible pour le joueur. Sauvegardé.
- **Butin malin** : un aspect de classe ne tombe que si une classe du groupe peut s'en servir (même règle que les
  armes de classe aujourd'hui). Tirage pondéré : aspect d'une classe du groupe x 2, aspect commun à tous x 1.
- **Première victoire sur un boss** : le légendaire garanti vise d'abord un héros qui ne porte pas encore de
  légendaire (le héros contrôlé en premier). 75 % : un aspect de sa classe ; 25 % : un aspect commun. Base
  portable par ce héros.
- **Légendaire nommé** (§ 1.5) : quand un légendaire est tiré hors garantie, 20 % de chances que ce soit un
  légendaire nommé de l'emplacement voulu (s'il en existe un qui n'est pas « butin d'un seul endroit »).
- Les élites nommées sont reconnues par `PackDef.eliteName` non vide.

### 1.4 Combien sur la démo (simulation, 20 000 parties)

| Après… | Niveau | Légendaires obtenus en moyenne | 9 parties sur 10 entre |
|---|---|---|---|
| Lisière (1,5 tour, quête d'Orso comprise) | 4-5 | 1,3 | 1 et 2 |
| Grand Cerf | 5 | 3,0 | 2 et 4 |
| Marais + Chapelle | 7-8 | 3,9 | 2 et 6 |
| Sonneur | 8 | 5,3 | 4 et 7 |
| Avaleuse (et son coffre) | 9 | 7,6 | 6 et 10 |

- Premier légendaire : l'Arme de Veilleur, récompense d'Orso (niveau 2-3, voir § 1.5), puis le Cerf (niveau 5,
  garanti). 89 % des parties en trouvent au moins un au hasard avant la fin.
- À la sortie du Cerf, chaque héros d'un groupe de 2 ou 3 peut porter un légendaire : la règle « un seul » joue
  tout de suite. La fin de la démo apporte de quoi changer, démonter, et utiliser le recueil 1 ou 2 fois.
- Rejouer pour le butin : un tour de Lisière (4 min) donne un légendaire toutes les 22 min environ, un tour de
  Marais (5 min) toutes les 18 min.

### 1.5 Les anciens uniques deviennent des **légendaires nommés**
Choix tranché : **pas de 5e couleur**. Les objets fixes de rareté 3 deviennent des légendaires orange avec un nom
propre et un **aspect fixe** (pris dans la liste commune, § 3.3). Ils gardent leur identifiant et leurs chiffres :
les sauvegardes ne bougent pas. Ils comptent pour la règle « un seul légendaire ».

| Objet (id inchangé) | Où on le trouve | Aspect fixe | Qualité |
|---|---|---|---|
| Arme de Veilleur `arme_veilleur` | récompense « Des hurlements à la lisière » + tirages | Mèche | **50** (arme fatiguée : 80 %) |
| Cotte du Dernier Veilleur `cotte_veilleur` | tirages | Écorce | 100 |
| Heaume de la Longue Veille `heaume_veille` | tirages | Brume collante | 100 |
| Poigne de Bram `poigne_bram` | tirages | Économe | 100 |
| Semelles de brume `semelles_brume` | tirages | Vent de lande | 100 |
| Amulette de brume `amulette_brume` | Cerf 40 % ; **retirée de la boutique d'Aubin** | Gourde partagée | 100 |
| Croc de l'Avaleuse `croc_avaleuse` | coffre de l'Avaleuse (fin de démo) | Coup de grâce | 100 |

- Ils ne grandissent pas avec le niveau (objets fixes) : très bons vers les niveaux 3 à 7, dépassés ensuite par un
  légendaire généré. On peut alors les démonter : leur aspect entre au recueil à leur qualité.
- Leur aspect ne peut pas être remplacé chez Aubin (c'est leur identité).
- L'Amulette de brume quitte la boutique d'Aubin : un légendaire à 250 or au niveau 3 court-circuiterait tout.
  (Les listes de boutique ne sont pas sauvegardées : rien à convertir.)
- Les objets magiques fixes (Cotte d'écailles, Bottes d'échassier, Médaillon de passeur, Battant du Sonneur) ne
  changent pas.

---

## 2. Un seul légendaire équipé par héros

### 2.1 Règle
Chaque héros (compagnons et mercenaire compris) porte **au plus un objet orange**, quel que soit l'emplacement.
Le pouvoir de l'aspect ne marche que si le héros a la compétence visée (ou si l'aspect est commun à tous).

### 2.2 Équiper (bulle du Sac)
| Cas | Ce qui se passe |
|---|---|
| Le héros n'a pas de légendaire | Équipement normal. |
| Il en a un **au même emplacement** | Échange normal (l'ancien retourne au sac). |
| Il en a un **à un autre emplacement** | La bulle l'annonce avant (ligne orange : « Remplacera ★ Cotte du Dernier Veilleur (Torse) — un seul légendaire par héros ») et l'emplacement de l'ancien légendaire clignote en orange sur le héros, à côté de l'emplacement visé (doré). Le bouton devient **« Échanger le légendaire »** et demande un 2e toucher (« Confirmer ? », 2 s). Puis : l'ancien légendaire va au sac, l'objet qui occupait l'emplacement visé aussi, le nouveau est équipé. |
| Le sac n'a pas la place pour les deux objets qui reviennent | Refus : « Le sac est plein ». Rien ne bouge. |
| Aspect d'une autre classe | Il s'équipe (ses chiffres comptent), l'aspect est gris : « Sans effet pour le Prêtre : il n'a pas Tourbillon ». |

Message après l'échange (petit, à gauche) : « Maëlys équipe Hache du Vertige — Cotte du Dernier Veilleur rangée
dans le sac ».

### 2.3 Affichage de la règle
- Écran Sac, côté héros : la case du légendaire a le cadre orange et l'étoile ; sous les chiffres du héros, une
  ligne « ★ Aspect du Vertige » (toucher = bulle de l'aspect).
- Grille du Sac : sur un légendaire, la flèche verte ou rouge (les chiffres) garde son sens ; une petite étoile
  orange à côté si le héros choisi n'a pas encore de légendaire (« nouveau pouvoir possible »).
- Fiche d'une compétence : « ★ Modifiée par l'Aspect du Vertige » en orange quand l'aspect porté la touche.

### 2.4 Cas limites
- **Ancienne sauvegarde** où un héros porte plusieurs anciens uniques (Cotte + Heaume, par exemple) : au
  chargement, on garde celui de l'emplacement prioritaire (ordre : Arme, Bijou, Torse, Tête, Mains, Pieds) et les
  autres vont au sac, sinon au coffre. Message : « Un seul légendaire par héros : Heaume de la Longue Veille rangé
  dans le sac ». Si ni le sac ni le coffre n'ont de place : l'objet reste porté, son aspect est inactif (étoile
  grise) jusqu'à ce qu'on le retire. Le calcul des chiffres (`Recompute`) ne prend de toute façon que le premier
  aspect dans cet ordre : la règle ne peut pas être contournée.
- Ré-enchantement chez Aubin : possible sur les 4 propriétés d'un légendaire, jamais sur l'aspect (règle de la
  0.11 inchangée : une seule propriété modifiable par objet).
- Amélioration chez Bram (+1 à +5) : possible ; l'aspect ne bouge pas. Un légendaire nommé amélioré devient un
  exemplaire généré (comme aujourd'hui) **qui garde son aspect et sa qualité**.
- Vendre un légendaire : confirmation « Vendre un légendaire ? Démonte-le chez Bram pour garder son aspect. »
  (le rachat de la 0.11 reste possible).
- Trier : les légendaires d'abord (le tri par rareté le fait déjà).

---

## 3. Les aspects

### 3.1 Catégories et emplacements

| Catégorie | Couleur de l'icône | Emplacements permis |
|---|---|---|
| Offensif | rouge | Arme, Mains, Bijou |
| Défensif | acier | Torse, Tête, Bijou |
| Utilitaire (contrôle) | violet | Tête, Torse, Mains, Bijou |
| Ressource (PM) | bleu | Mains, Bijou |
| Mobilité | vert | Pieds, Bijou |

Le Bijou prend tout (comme l'amulette de Diablo 4). Les Pieds ne prennent que la mobilité : chaque classe a au
moins un aspect de mobilité possible (le sien ou un commun).

> **Bêta 0.14 — 2 anneaux et 1 amulette.** Le « Bijou » n'existe plus : un héros porte 1 Amulette et 2 Anneaux
> (8 emplacements : Tête, Torse, Mains, Pieds, Arme, Amulette, Anneau 1, Anneau 2). Répartition des aspects,
> proche de Diablo 4 (l'amulette prend tout, l'anneau seulement l'offensif et la ressource) :
>
> | Catégorie | Types d'objet permis (0.14) |
> |---|---|
> | Offensif | Arme, Mains, Amulette, Anneau |
> | Défensif | Torse, Tête, Amulette |
> | Utilitaire (contrôle) | Tête, Torse, Mains, Amulette |
> | Ressource (PM) | Mains, Amulette, Anneau |
> | Mobilité | Pieds, Amulette |
>
> Table dans le code : `Database.AspectSlots` (`Aspects.cs`). Ordre de priorité du légendaire actif : Arme,
> Amulette, Anneau 1, Anneau 2, Torse, Tête, Mains, Pieds (`LegendOrder`). La règle « un seul légendaire par
> héros » ne change pas : deux anneaux orange ne donnent qu'un aspect. Propriétés possibles d'un anneau :
> attaque, PV, critique, vitesse d'attaque, PV par coup, PM par coup, réduction de recharge ; l'amulette garde
> la liste de l'ancien bijou.
>
> **Bêta 0.14 — légendaire propre à chaque boss.** Chaque boss a un légendaire nommé qu'on ne trouve que sur
> lui : 12 % à chaque victoire (`BossSignatureChance`), en plus de ses 3 objets ; et le légendaire garanti de
> la 1re victoire est celui-là 1 fois sur 4 (`SignatureInGuarantee`), si le héros visé peut le porter.
> Grand Cerf blanc : Amulette de brume (Gourde partagée ; elle ne sort plus des tirages ordinaires et sa
> ligne à 40 % dans `Database.Loot` est retirée). Sonneur noyé : Chaînon du Sonneur (anneau, Coup de grâce).
> Avaleuse de lueurs : Lueur avalée (amulette, Braises de sentier). Les boss reviennent à chaque retour sur
> leur carte : on peut les refaire.

### 3.2 Valeur et qualité
- Chaque aspect a une valeur **min – max**. La qualité (0 à 100) place la valeur entre les deux :
  `valeur = min + (max - min) x qualité / 100`, arrondie (secondes et cases au dixième, % et PM à l'unité).
- Qualité d'un aspect tombé : `100 x (0,6 x hasard + 0,4 x (niveau d'objet - 1) / 9)`, bornée à 0-100 ;
  **+10 sur un objet de boss**. Plus on avance, meilleurs sont les tirages :

| Niveau d'objet | Qualité tirée | Moyenne |
|---|---|---|
| 2 (Lisière) | 4 à 64 | 34 |
| 5 (élites de Lisière, Cerf) | 17 à 77 (boss : 27 à 87) | 47 |
| 7 (Marais, Chapelle) | 26 à 86 | 56 |
| 9 (Puits, boss du Marais) | 35 à 95 (boss : 45 à 100) | 65 |

- On sauvegarde la **qualité**, pas la valeur : si on rééquilibre un min ou un max plus tard, les objets suivent.
- Bulle : la valeur, puis la fourchette en gris (« 1,2 s [0,8 – 1,4] »).

### 3.3 Catalogue (24 de classe + 8 communs = 32)

Règles communes à tous les aspects de contrôle :
- **Les boss et les élites « Enraciné » ne sont jamais étourdis, gelés, attirés ou repoussés par un aspect.** À la
  place, ils sont **ébranlés** pendant la même durée : +10 % de dégâts subis (texte « Ébranlé », pas de cumul).
  Le combat des boss reste le même ; le contrôle garde une petite valeur contre eux.
- **Gelé** : comme étourdi (ne bouge plus, ne frappe plus, annonce annulée), teinte bleu pâle, ne recule pas,
  **+20 % de dégâts subis** pendant le gel. Texte « Gelé » (déjà dans le jeu).
- Un aspect agit aussi quand c'est un compagnon qui le porte (effets plus discrets : règle des compagnons de la
  0.10).

#### Barbare

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_vertige` | Aspect du Vertige (« du Vertige ») | Offensif | « Le dernier coup du Tourbillon étourdit les ennemis touchés {v}. » | 0,8 – 1,4 s | `WhirlRoutine` : passer à `WhirlHit` un drapeau « dernier coup » (`done == count - 1`) ; sur chaque ennemi touché par ce coup : `Control(étourdi, v)`. Petites étoiles jaunes au-dessus des ennemis. |
| `asp_ronde_gelee` | Aspect de la Ronde gelée (« de la Ronde gelée ») | Offensif | « Un ennemi touché 2 fois par le même Tourbillon gèle {v}. » | 1,0 – 1,6 s | Remplacer `whirlSeen` (liste) par un compteur par ennemi pour l'activation en cours ; au 2e coup sur un ennemi : `Control(gel, v)`. Lame et anneau du Tourbillon teintés bleu glace pendant la rotation. |
| `asp_ricochets` | Aspect des Ricochets (« des Ricochets ») | Mobilité | « Après le Bond, le Barbare rebondit seul 2 fois vers l'ennemi le plus proche ; chaque rebond fait {v} des dégâts du Bond. » | 50 – 80 % | Fin de `LeapLand` : si l'aspect est porté et que ce n'est pas déjà un rebond, lancer une routine de 2 rebonds : ennemi vivant le plus proche entre 0,8 et 3,5 cases ; saut de 0,22 s (intouchable, `leaping`) vers `LandingSpot` à `landGap` de lui ; à l'atterrissage, même onde que `LeapLand` à `puissance x v`, sans charge ni XP en plus. Pas d'ennemi : la routine s'arrête. Coupée par un changement de carte (`StopActions`). |
| `asp_voix_fer` | Aspect de la Voix de fer (« de la Voix de fer ») | Défensif | « Le Cri de guerre protège aussi le groupe : un bouclier de {v} des PV max, 10 s. » | 8 – 14 % | `UseSkill`, cas `BuffAtk` (`cri_guerre`) : pour chaque héros debout, `ward = max(ward, maxHp x v)`, `wardUntil = maintenant + 10`. Nouveau champ `ward` (voir § 3.4), distinct du Bouclier de mana. Anneau acier autour de chaque héros. |

Le bon moment : Vertige = meutes en terrain ouvert (toute la meute étourdie en même temps) ; Ronde gelée = meutes
serrées et élites (gel plus long, +20 % de dégâts) ; Ricochets = nettoyer vite une zone éparpillée ; Voix de fer =
duo sans Templier, juste avant une attaque de boss annoncée.

#### Templier

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_grappin` | Aspect du Grappin de veille (« du Grappin ») | Utilitaire | « Le Coup de justice attire d'abord vers le Templier les ennemis à {v} de la cible, puis les étourdit 0,5 s. » | 2,5 – 3,5 cases | Cas `MeleeSingle`, `coup_justice`, avant les dégâts : pour chaque ennemi à moins de `v` de la cible (boss, `Rooted` et poids ≥ `TooHeavy` : ébranlés à la place) : `knock` réglé pour l'amener à 1 case devant le Templier (`x KnockDecay`), puis `Control(étourdi, 0,5)`. Chaînes de lumière (`Fx.Beam`) de l'ennemi au Templier. |
| `asp_ronces` | Aspect des Ronces de fer (« des Ronces ») | Défensif | « Pendant la Provocation, chaque coup reçu renvoie {v} de l'attaque de l'ennemi. » | 30 – 50 % | Nouveau champ `provokeUntil` posé par le cas `Taunt`. Dans `TakeDamage` d'un héros : si porté, provocation active et attaquant ennemi : `Damage(ce héros, attaquant, attaquant.atk x v / max(1, atk), coup, quiet: true)`. Texte « Ronces » petit sur l'ennemi. Marche sur les boss (ce sont des dégâts). |
| `asp_cierges` | Aspect du Cercle de cierges (« des Cierges ») | Défensif | « La Prière de lumière laisse sous l'allié soigné un cercle de 2 cases, 4 s, qui soigne de {v} des PV max par seconde. » | 2,5 – 4 % | Cas `Heal`, `priere_lumiere`, après le soin : `GroundArea.Spawn(this, w.Pos, 2, 4, doré 0,25, 0, v)` (le soin par seconde existe déjà dans `GroundArea`). |
| `asp_ecu_vagabond` | Aspect de l'Écu vagabond (« de l'Écu vagabond ») | Offensif | « Le 3e coup du combo lance l'écu : il rebondit sur 3 ennemis à 4 cases, à {v} des dégâts du coup, et les ralentit 1,5 s. » | 50 – 80 % | `SwingContact` : si `hit.heavy` et aspect porté, lancer un tir en chaîne (`ChainShot`, § 3.4) depuis la première cible touchée (sinon l'ennemi le plus proche devant, à 4 cases) : 3 rebonds sur des ennemis différents, `puissance x v`, `Control(ralenti, 1,5)`. Disque doré qui tourne. |

Le bon moment : Grappin = regrouper une meute pour le Tourbillon ou la Pluie de givre d'un allié ; Ronces = encaisser
une meute entière ; Cierges = groupe au contact d'un boss ; Écu vagabond = Templier seul ou en duo, qui doit faire
des dégâts.

#### Voleur

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_plaie` | Aspect de la Plaie lente (« de la Plaie lente ») | Offensif | « Double frappe fait saigner : {v} de l'attaque en 3 s. Si la cible meurt en saignant, Double frappe est aussitôt prête. » | 60 – 100 % | Cas `MeleeSingle`, `double_frappe` : `t.Burn(this, v / 3, 3)` (dégâts sur la durée existants), `t.plaieUntil = maintenant + 3`, `t.plaieSrc = this`. À la mort d'un monstre (`Game`) : si `plaieUntil` n'est pas passé et que `plaieSrc` porte l'aspect, remettre la charge de `double_frappe`. Texte « Plaie » rouge sombre. |
| `asp_ombre_chainee` | Aspect de l'Ombre chaînée (« de l'Ombre chaînée ») | Mobilité | « Si le Pas de l'ombre touche, il rebondit sur 2 autres ennemis à 4 cases : un coup chacun à {v}. » | 60 – 90 % | Cas `Dash` avec cible : après le coup, routine de 2 sauts : ennemi vivant pas encore touché, le plus proche à 4 cases ; 0,12 s d'attente ; même placement « dans le dos » ; `Damage(puissance x v)` ; intouchable pendant chaque saut (`dodgeUntil`). Plus d'ennemi : fin. Le « coup suivant critique » reste pour après le dernier saut. |
| `asp_eventail` | Aspect de l'Éventail (« de l'Éventail ») | Offensif | « Le 3e coup des Lames jumelles lance 3 dagues en éventail qui traversent sur 4 cases, à {v} des dégâts. » | 25 – 40 % | `SwingContact`, `hit.heavy`, aspect porté : 3 `Projectile.SpawnFree` vers `dir` tourné de -15°, 0°, +15°, portée 4, `power x v`, traversée `PierceAll`, compétence -1 (ni PM ni XP). Dagues gris clair. |
| `asp_derniere_brume` | Aspect de la Dernière brume (« de la Dernière brume ») | Défensif | « Quand un coup ferait passer le Voleur sous 30 % de ses PV, il devient brume 1,5 s, s'écarte de 3 cases et regagne {v} de ses PV. Une fois toutes les 40 s. » | 10 – 20 % | `TakeDamage` d'un héros, avant d'appliquer : si porté, prêt (`mistReadyAt`) et `hp - dmg < 30 % maxHp` : le coup est encaissé mais ne descend pas sous 1 PV, puis `dodgeUntil = +1,5 s`, saut de 3 cases à l'opposé de l'attaquant (`LandingSpot`), `Heal(maxHp x v)`. Héros à demi transparent 1,5 s. |

Le bon moment : Plaie = enchaîner les cibles moyennes (échassiers) ; Ombre chaînée = meutes éparpillées ;
Éventail = meutes serrées et boss (une ou deux dagues touchent) ; Dernière brume = Voleur contrôlé qui se fait
encercler.

#### Chasseur de l'ombre

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_carreau_fendu` | Aspect du Carreau fendu (« du Carreau fendu ») | Offensif | « À l'impact, le Tir perforant éclate en 3 éclats en éventail qui volent 4 cases, à {v} des dégâts. » | 40 – 65 % | `ProjectileLanded`, `tir_perforant` : 3 `Projectile.SpawnFree` depuis `at + direction x 0,7` (au-delà de la cible), directions -20°, 0°, +20°, portée 4, `power x v`, compétence -1. Ajouter à `SpawnFree` un paramètre « ennemi à ignorer » (la cible). Avec le palier 5 (traverse), l'éclatement se fait sur la 1re cible. |
| `asp_collet` | Aspect du Collet de brume (« du Collet ») | Utilitaire | « Le Piège explose 3 fois (toutes les 0,8 s) au lieu d'une ; chaque explosion fait {v} des dégâts et étourdit 0,6 s. » | 45 – 65 % | `Trap` : champs `bursts = 3`, `every = 0,8` si le poseur porte l'aspect. Une fois déclenché, le piège reste et explose 3 fois sur les ennemis de son rayon (`Damage(mult x v)`, `Control(étourdi, 0,6)`). XP donnée une fois, à la dernière explosion. |
| `asp_contagion` | Aspect de la Contagion (« de la Contagion ») | Utilitaire | « Quand une cible exposée meurt, la Faiblesse saute sur l'ennemi le plus proche (4 cases) pour {v}. 3 sauts au plus. » | 5 – 8 s | Cas `Debuff` : poser `vulnSrc = this`, `vulnJumps = 0`. À la mort d'un monstre exposé dont `vulnSrc` porte l'aspect et `vulnJumps < 3` : ennemi vivant le plus proche à 4 cases → `vulnUntil = maintenant + v`, `vulnK` identique, `vulnJumps + 1`. Trait violet de l'un à l'autre, texte « Exposé ». |
| `asp_repli` | Aspect du Repli de chasse (« du Repli ») | Mobilité | « Après une Esquive, les 3 carreaux suivants partent par trois (éventail de 20°), à {v} des dégâts chacun. » | 50 – 70 % | `Dodge` : si porté, `volleyLeft = 3`, `volleyUntil = +3 s`. `SwingContact` (tireur) : si `volleyLeft > 0` et pas expiré, le tir principal part à `power x v` et 2 `SpawnFree` à ±10° (portée `range`, `power x v`) ; `volleyLeft - 1`. |

Le bon moment : Carreau fendu = meutes en file ; Collet = tenir une meute sur place 2,4 s pendant que le groupe
frappe ; Contagion = nettoyer une meute entière avec une seule Faiblesse ; Repli = jouer à distance, rouler, tirer.

#### Prêtre

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_coupe_pleine` | Aspect de la Coupe pleine (« de la Coupe pleine ») | Défensif | « Le soin du Soin qui dépasse les PV max devient un bouclier (au plus {v} des PV max de l'allié), 6 s. » | 15 – 25 % | Cas `Heal`, `soin` : `trop = montant - soigné` ; si > 0 : `w.ward = min(w.maxHp x v, w.ward + trop)`, `wardUntil = +6 s`. Texte « Bouclier » petit. |
| `asp_prisme` | Aspect du Prisme (« du Prisme ») | Offensif | « La Lumière sacrée rebondit sur 2 autres ennemis à 4 cases, à {v} des dégâts. » | 60 – 85 % | `ProjectileLanded`, `lumiere_sacree` : `ChainShot` depuis la cible, 2 rebonds, portée 4, `power x v`. Rayon blanc doré. |
| `asp_grace` | Aspect de la Grâce partagée (« de la Grâce ») | Ressource | « Pendant la Bénédiction, chaque critique d'un héros du groupe rend {v} PM au Prêtre (4 PM par seconde au plus). » | 1 – 2 PM | `Game.Damage` : critique d'un héros sous Bénédiction (`critBuffUntil`) et un Prêtre du groupe porte l'aspect : `prêtre.mp += v` (part à virgule gardée), plafond 4 par seconde (`graceT`). Pas de cumul si deux porteurs. |
| `asp_sillage` | Aspect du Sillage de cierge (« du Sillage ») | Mobilité | « L'Esquive laisse une traînée de lumière, 3 s : les alliés dedans sont soignés de {v} de leurs PV max par seconde. Une traînée toutes les 6 s au plus. » | 4 – 7 % | `Dodge` : si porté et prêt (`trailReadyAt`) : 3 `GroundArea` de rayon 0,8 le long de la roulade (départ, milieu, arrivée), 3 s, soin `v` par seconde. |

Le bon moment : Coupe pleine = avant une attaque annoncée de boss, groupe déjà soigné ; Prisme = Prêtre en duo qui
doit aider à tuer les meutes ; Grâce = longs combats de boss (le Prêtre ne tombe plus à court de PM) ; Sillage =
groupe au contact, Prêtre qui roule entre eux.

#### Archimage

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_comete` | Aspect de la Comète (« de la Comète ») | Offensif | « La Boule de feu laisse sur son trajet une traînée de feu de 2 s : {v} de l'attaque par seconde. » | 25 – 40 % | `Projectile`, quand la compétence lancée est `boule_feu` et que le tireur porte l'aspect : une `GroundArea` de rayon 0,6, 2 s, `dmg = v`, toutes les 0,15 s de vol (4 à 6 zones). |
| `asp_tempete` | Aspect de la Tempête blanche (« de la Tempête blanche ») | Utilitaire | « La Pluie de givre reste 3 s : elle frappe toutes les 0,75 s à {v} et les ennemis dedans perdent la moitié de leur vitesse. » | 25 – 40 % | Cas `AreaAtTarget`, `pluie_givre` : au lieu d'un seul coup, routine de 4 frappes (0 ; 0,75 ; 1,5 ; 2,25 s) au même endroit, chacune `Power(i) / s.power x v` ; `Control(ralenti 0,5, 1 s)` à chaque frappe. Le palier 5 (gel à la 2e pluie) compte la 1re frappe seulement. Zone bleue qui reste. |
| `asp_miroir` | Aspect du Miroir de givre (« du Miroir de givre ») | Défensif | « Quand le Bouclier de mana casse, les ennemis à 2 cases gèlent {v} et l'Archimage recule de 3 cases. » | 1,0 – 1,6 s | `TakeDamage`, là où le bouclier tombe à 0 : si porté, `Control(gel, v)` sur les ennemis à 2 cases, puis saut de 3 cases à l'opposé de l'ennemi le plus proche (`LandingSpot`). Avec le palier 5, l'onde fait ses dégâts mais ne repousse pas les gelés. |
| `asp_encrier` | Aspect de l'Encrier sans fond (« de l'Encrier ») | Ressource | « Une Étincelle sur 4 rend {v} PM et éclate sur 1 case (50 % des dégâts aux voisins). » | 4 – 7 PM | `BasicLanded`, `etincelle` : compteur `inkCount` ; au 4e tir qui touche : `mp += v`, ennemis à 1 case de la cible (pas elle) : `Damage(power x 0,5)`. Texte « +5 PM » bleu petit. |

Le bon moment : Comète = couloirs (Chapelle), meutes qui foncent sur l'Archimage ; Tempête = tenir une meute loin ;
Miroir = Archimage contrôlé qui se fait rattraper ; Encrier = longs combats, Pluie de givre en boucle.

#### Communs à toutes les classes

| id | Nom (suffixe) | Cat. | Texte affiché | Min – max | À coder |
|---|---|---|---|---|---|
| `asp_coup_grace` | Aspect du Coup de grâce (« du Coup de grâce ») | Offensif | « +{v} de dégâts contre un ennemi étourdi, gelé, ralenti ou ébranlé. » | 15 – 25 % | `Game.Damage` : si la source porte l'aspect et que la cible est sous `stunUntil`, `frozenUntil`, `slowUntil` ou `shakenUntil` : `a x (1 + v)`. |
| `asp_meche` | Aspect de la Mèche (« de la Mèche ») | Offensif | « Un ennemi tué par le porteur explose : {v} de l'attaque aux ennemis à 1,5 case. » | 60 – 100 % | `Game.Damage`, après le coup : si la cible vient de mourir, que la source porte l'aspect et que le coup n'est pas déjà une explosion (`Feel.KindBlast`, nouveau) : `Damage(source, f, v, kind: KindBlast)` sur les ennemis à 1,5 case. **Une explosion n'en déclenche pas d'autre.** Anneau orange, son `mort_eclatement` (existe). |
| `asp_ecorce` | Aspect de l'Écorce (« de l'Écorce ») | Défensif | « Un coup qui retire au moins 12 % des PV max durcit la peau : -{v} de dégâts subis pendant 3 s. Une fois toutes les 10 s. » | 25 – 40 % | `TakeDamage` d'un héros : si `dmg ≥ 12 % maxHp`, porté et prêt : `Guard(3, v)` (existe), `barkReadyAt = +10 s`. Le coup qui déclenche n'est pas réduit. Anneau brun, texte « Écorce ». |
| `asp_gourde` | Aspect de la Gourde partagée (« de la Gourde ») | Défensif | « Quand un héros du groupe boit une potion de soin, les autres reçoivent {v} du même soin. » | 40 – 70 % | `UseItemOn`, potion avec `healHp` : si un héros du groupe porte l'aspect (le plus fort compte, pas de cumul), `Heal(healHp x v)` aux autres héros debout. |
| `asp_brume_collante` | Aspect de la Brume collante (« de la Brume collante ») | Utilitaire | « Les étourdissements, gels et ralentissements du porteur durent {v} de plus. » | 25 – 45 % | Dans `Control` (§ 3.4) : si la source porte l'aspect, `durée x (1 + v)`. Marche aussi sur l'ébranlement des boss. Faire passer par `Control` les contrôles déjà dans le jeu (Coup de justice, Piège, Bond palier 5, Coup d'écu palier 5, Pluie de givre). |
| `asp_econome` | Aspect de l'Économe (« de l'Économe ») | Ressource | « Chaque compétence lancée rend {v} de son coût en PM. » | 15 – 30 % | Fin de `UseSkill`, après `mp -= cost` : si porté, `mp += cost x v`. |
| `asp_vent_lande` | Aspect du Vent de lande (« du Vent de lande ») | Mobilité | « Après une mobilité, +{v} de vitesse de déplacement pendant 2 s, et le coup de base suivant fait +50 % de dégâts. » | 25 – 40 % | Après une Esquive, un Bond ou un Pas de l'ombre réussis : `hasteUntil = +2 s`, `hasteK = v` (à multiplier dans la vitesse de marche, comme `slowK`) ; `nextBasicBonus = 0,5`, consommé par `SwingContact`. |
| `asp_braises` | Aspect des Braises de sentier (« des Braises ») | Mobilité | « Une mobilité laisse une traînée de braises de 2 s : {v} de l'attaque par seconde aux ennemis dessus. » | 30 – 50 % | Après une mobilité : `GroundArea` de rayon 0,6, 2 s, `dmg = v`, toutes les 0,8 case du trajet (Bond : départ → arrivée ; Esquive : début → fin ; Pas de l'ombre : départ → arrivée). |

Le bon moment : Coup de grâce = groupe avec beaucoup de contrôle (Templier, Bond, Givre) ; Mèche = meutes de petits
monstres ; Écorce = boss qui frappe fort ; Gourde = boss longs où les potions sont obligées ; Brume collante =
héros qui contrôle ; Économe = Archimage et Prêtre ; Vent de lande = héros de mêlée qui entre et sort ; Braises =
Barbare et ses 3 Bonds, Voleur.

Aucun aspect ne reprend un palier 5 ou 10 déjà affiché (Tourbillon « aspire », Piège « attire », Soin « 2 alliés »
restent aux paliers).

### 3.4 Ce qu'il faut ajouter dans le code commun (une fois pour tous)
Tout le nouveau va dans deux nouveaux fichiers ; les fichiers existants ne reçoivent que des appels courts.

- **`Assets/Scripts/Aspects.cs`** (partie de `Database`) : `AspectCat`, `AspectDef`, la table `Aspects`,
  `BuildAspects()` (appelée depuis le constructeur de `Database`, après `BuildLootData`), le générateur de
  légendaires, la qualité, le recueil, les réglages du § 7.
- **`Assets/Scripts/ActorAspects.cs`** (rendre `Actor` partiel) : l'aspect actif, `Control`, `ChainShot`, les
  champs et les routines des rebonds.

| Élément | Rôle |
|---|---|
| `Actor.aspect`, `aspV` | Aspect actif et sa valeur, posés par `Recompute` : premier objet orange dans l'ordre Arme, Bijou, Torse, Tête, Mains, Pieds ; nul si l'aspect est d'une autre classe. |
| `Actor.Asp(id)` | Vrai si l'aspect actif est celui-là. Appel court à mettre dans chaque point d'accroche. |
| `Actor.Control(src, type, durée, k)` | Étourdi, gelé ou ralenti. Applique la Brume collante de `src`. Boss ou `Rooted` (et poids trop lourd pour attirer ou repousser) : ébranlé à la place. |
| `frozenUntil`, `shakenUntil` | Gel (+20 % de dégâts subis, teinte bleue, pas de recul) et ébranlement (+10 %), lus dans `Game.Damage`. |
| `ward`, `wardUntil` | Bouclier des aspects (Voix de fer, Coupe pleine), absorbé avant le Bouclier de mana, ne déclenche pas son onde. Expire seul. |
| `ChainShot` (dans `Fx.cs` ou `ActorAspects.cs`) | Tir qui rebondit d'ennemi en ennemi (tous différents) : écu, Prisme. Paramètres : source, première cible, rebonds, portée, puissance, couleur, contrôle éventuel. |
| `Feel.KindBlast = 5` | Nature « explosion » (arrêt sur image léger) ; empêche la Mèche de s'enchaîner. |
| Mort d'un monstre (`Game`) | Lit `plaieSrc` (Plaie lente) et `vulnSrc` (Contagion). |

---

## 4. Le recueil des aspects et l'artisan

### 4.1 Qui
**Aubin, le joaillier**, déjà en place (identifier, ré-enchanter) : pas de nouveau PNJ, pas de nouvelle image.
Nouveau service : **« Aspects »** (`SvImprint = 5`, nom dans `ServiceNames`), ajouté à `services` d'Aubin.
Une réplique de plus pour lui (à reprendre par le `narrative-designer`) : « Une lueur, ça se recopie. Jamais aussi
bien que l'original, mais ça se recopie. »

### 4.2 Remplir le recueil
- **Démonter un légendaire chez Bram** (service existant) : il rend 25 fragments (inchangé) **et son aspect entre au
  recueil**. Confirmation avant : « Démonter Hache du Vertige ? Son aspect entre au recueil. »
- Message après : « Nouvel aspect au recueil : Aspect du Vertige (13 / 32) » (doré, son `aspect_recueil`) ; ou
  « Aspect du Vertige : meilleure qualité enregistrée » ; ou « Déjà connu, en mieux ».
- Le recueil garde, pour chaque aspect, **la meilleure qualité démontée**. Il est commun à toute la partie.
- Remplacer l'aspect d'un légendaire chez Aubin met l'ancien au recueil (on ne perd jamais un aspect).
- Vendre un légendaire ne remplit pas le recueil (l'aspect est seulement « vu » dans l'encyclopédie).

### 4.3 Imprimer un aspect
- **Objet visé** : un objet **rare identifié** (il devient légendaire, orange, nom « base + suffixe ») ou un
  **légendaire généré** (son aspect est remplacé). Pas un légendaire nommé, pas un commun ni un magique.
- **Aspect** : un aspect du recueil dont la catégorie va sur cet emplacement (les autres sont grisés avec la
  raison : « Mobilité : seulement Pieds ou Bijou »).
- **Force** : la copie est imprimée à **85 % de la qualité du recueil** (qualité 100 → 85). Un aspect trouvé sur un
  objet est donc plus fort que sa copie, sauf tirage très bas.
- L'objet garde ses propriétés, son amélioration (+N) et son ré-enchantement. Un rare imprimé garde ses 3 ou 4
  propriétés à x 1,0 (un légendaire trouvé en a 4 à x 1,1 : trouvé > fabriqué, là aussi).
- **Prix** : `60 + 20 x niveau d'objet` or **et 10 fragments**.

| Niveau d'objet | Or | Fragments | Pour comparer |
|---|---|---|---|
| 3 | 120 | 10 | une Hache de fer : 90 or |
| 5 | 160 | 10 | un objet magique en vitrine : 130 à 320 or |
| 7 | 200 | 10 | un légendaire démonté rend 25 fragments |
| 9 | 240 | 10 | revente d'une hache légendaire niveau 8 : 248 or |

- Refus clairs : « Il faut 10 fragments (démonte un objet chez Bram) », « Pas assez d'or », « Objet nommé : son
  aspect ne se remplace pas », « Hugo porte déjà un légendaire : choisis un objet du sac, ou retire-le » (un rare
  porté par un héros qui a déjà un légendaire ne peut pas devenir orange sur lui).

### 4.4 Fenêtre (dans la fenêtre des marchands)
Onglet Services d'Aubin → « Aspects » :
1. À gauche, la grille des objets possibles (sac, puis équipement du héros choisi par les médaillons).
2. À droite, la liste du recueil filtrée pour cet emplacement (icône de catégorie, nom, classe, valeur imprimée).
3. En bas de la fiche : aperçu « Gants de la Mèche — ★ Aspect de la Mèche : 85 % » et le bouton **Imprimer
   (160 or · 10 fragments)**.
Son `aspect_imprime`, éclat orange sur la case, message « Imprimé : Gants de la Mèche ».

**Consulter le recueil ailleurs** : c'est l'onglet **Aspects de l'encyclopédie** (`specs/encyclopedie-0.13.md`,
§ 4.3), en lecture seule hors de chez Aubin. Pas de bouton à part dans le Sac.

---

## 5. Affichage

### 5.1 Couleurs (inchangées, déjà dans `RarityGlow`)
blanc (0,95 ; 0,95 ; 0,95) · bleu (0,4 ; 0,62 ; 1) · jaune (1 ; 0,9 ; 0,3) · orange (1 ; 0,55 ; 0,15).
`RarityNames` devient `{ "Commun", "Magique", "Rare", "Légendaire" }`.

### 5.2 Cases (Sac, Coffre, boutiques, emplacements du héros, vitrines, encyclopédie)
| Rareté | Cadre de la case | En plus |
|---|---|---|
| Commun | cadre normal | — |
| Magique | liseré bleu 2 px | — |
| Rare | liseré jaune 2 px | — |
| Légendaire | liseré orange 3 px, lueur qui respire (2,4 s) | petite étoile orange dans le coin haut droit |

Réglages dans `Database` : `RarityFrame` (couleurs), `RarityFrameWidth = { 0, 2, 2, 3 }`.

### 5.3 Au sol
| Rareté | Lueur | Faisceau | Nom | Son à la pose | Autre |
|---|---|---|---|---|---|
| Commun | blanche, petite | — | — | `butin_tombe` | |
| Magique | bleue | — | — | `butin_tombe` | |
| Rare | jaune, grande | 3,4 cases | à 2,6 cases | `butin_rare` | |
| Légendaire | orange, grande, pulsation plus forte | **6 cases de haut, 0,7 de large**, plus lumineux (0,55 à 0,8), visible de tout l'écran | à **4,5 cases** | **`butin_legendaire`** (repli `butin_rare`, puis `quete`) | anneau orange qui s'élargit à la pose ; **point orange qui pulse sur la mini-carte** tant qu'il est au sol ; ligne à gauche « ★ Légendaire : Hache du Vertige » (petite, règle de l'écran allégé) |

Le son du légendaire part **quand l'objet se pose** (pas à la mort du monstre), pour que l'oreille suive l'œil.

### 5.4 Bulle de l'objet
```
Hache du Vertige                                  (orange)
Hache légendaire · niveau 7 · Barbare             (gris)
+10 Attaque                                       (blanc : base)
+6 Attaque                                        (bleu : propriétés)
+5 % critique
+6 % vitesse d'attaque
+14 % dégâts : Tourbillon (Barbare)
★ Aspect du Vertige                               (orange)
Le dernier coup du Tourbillon étourdit les
ennemis touchés 1,2 s.   [0,8 – 1,4]              (orange, fourchette en gris)
```
- Aspect d'une autre classe que le héros comparé : texte en gris + « Sans effet pour le Prêtre ».
- Comparaison avec l'objet porté : colonnes de chiffres comme en 0.12 ; si les deux ont un aspect, les deux aspects
  l'un sous l'autre (« Porté : ★ Aspect de l'Écorce ») ; si le héros porte un légendaire ailleurs, la ligne
  « Remplacera ★ … » du § 2.2.
- Petit bouton livre « Fiche » : ouvre la fiche de la base dans l'encyclopédie (voir l'autre spec).
- Texte jamais sous 14 points ; la bulle défile si besoin (à vérifier par `ux-mobile`, bulle de 0.12).

### 5.5 En combat
Chaque aspect a sa trace visible et courte (§ 3.3) : étoiles, teinte de gel, chaînes du Grappin, disque de l'écu,
dagues, traînées, anneaux. Texte flottant petit (`Feel.TextSmall`) seulement pour « Gelé », « Ébranlé »,
« Écorce », « Ronces », « Plaie ». Pour un compagnon : effets à 60 % (règle de la 0.10).

---

## 6. Équilibrage

### 6.1 Ce qui ne change pas
- Héros, monstres, boss, formule des dégâts, XP : rien ne bouge.
- **Les boss restent faisables sans légendaire** : les durées de `specs/equilibrage-0.11.md` sont celles d'un groupe
  sans légendaire et restent vraies. Le Cerf se joue d'ailleurs presque toujours sans (le seul possible avant lui :
  l'Arme de Veilleur, dont la Mèche ne fait rien sur un boss seul).

### 6.2 Ce qui change un peu
- Objets magiques : chaque propriété x 1,2 (une propriété d'attaque au niveau 5 : 5 → 6). Vitrines un peu plus
  chères (le prix suit les propriétés). Impact : +2 à +4 % de dégâts pour un héros équipé en bleu.
- Plus de rares sur les monstres ordinaires (7,5 % → 9 % des objets).

### 6.3 Les légendaires contre les boss
Calcul : gain de dégâts sur un boss seul de l'aspect le plus offensif de chaque classe, à qualité moyenne (détail
dans `tools/sim_legendaires.py`, § 3). Les aspects de contrôle ne font presque rien sur un boss (ébranlé +10 %
quelques secondes) : leur moment, ce sont les meutes.

| Boss | Groupe | Sans légendaire | Un légendaire par héros |
|---|---|---|---|
| Grand Cerf (3 200 PV) | Barbare + Prêtre | 62 s | 59 s |
| | Archimage + Prêtre | 74 s | 70 s |
| | Voleur + Prêtre | 46 s | 42 s |
| | Templier + Prêtre | 128 s | 116 s |
| Sonneur (5 200 PV) | Barbare + Prêtre | 65 s | 62 s |
| | Barbare + Prêtre + Chasseur | 38 s | 36 s |
| Avaleuse (8 500 PV) | Barbare + Prêtre | 93 s | 90 s |
| | Archimage + Prêtre + Templier | 90 s | 83 s |

Les boss raccourcissent de 4 à 10 %. Le duo Templier + Prêtre gagne le plus (l'Écu vagabond lui donne enfin des
dégâts). Les aspects défensifs (Écorce, Voix de fer, Coupe pleine, Gourde) font économiser des potions sans les
rendre inutiles : un piétinement du Cerf (15 à 27 % des PV) déclenche l'Écorce, mais le suivant arrive après les
3 s.

### 6.4 Les légendaires contre les meutes
C'est là qu'ils changent le jeu, et c'est voulu.
- Vertige / Ronde gelée : une meute étourdie ou gelée 1 à 1,6 s toutes les 5 s frappe environ 25 % moins.
- Mèche (Arme de Veilleur, 80 %) : Barbare niveau 3, attaque 27 → l'explosion fait 21 dégâts, presque un
  champignon (21 PV) ou les trois quarts d'un loup (29 PV). Une meute de Lisière tombe en 6-7 s au lieu de 10.
  Au Marais (échassier 95 PV, attaque du héros 40) : un tiers des PV par explosion.
- Repère « un monstre normal meurt en 3 à 5 coups » : vrai sans légendaire ; avec un aspect de meute, les derniers
  monstres d'une meute tombent plus vite. C'est la récompense.

### 6.5 Progression attendue
| Temps de jeu | Niveau | Légendaire |
|---|---|---|
| 10 min | 2-3 | Arme de Veilleur (Orso) : le joueur découvre l'orange, l'étoile, la règle |
| 30 min | 5 | Le Cerf en lâche un garanti (pour le héros qui n'en a pas) ; 40 % : Amulette de brume en plus |
| 35-55 min | 6-8 | 0 à 2 au hasard (élites nommées, Colporteur) ; premier démontage, premier aspect au recueil |
| 55-65 min | 8 | Le Sonneur en lâche un garanti ; première impression chez Aubin |
| 70 min | 9 | L'Avaleuse en lâche un garanti, et le Croc dans son coffre |

### 6.6 Pour le `combat-designer`
Changements qui touchent le rythme des combats, à vérifier en jeu :
1. Gel : +20 % de dégâts subis ; ébranlé : +10 % (boss et Enracinés).
2. Mèche : explosions sans chaîne, 60 à 100 % de l'attaque sur 1,5 case.
3. Ricochets du Bond : 2 sauts de plus, intouchable 0,44 s de plus.
4. Dernière brume : le Voleur ne peut pas tomber d'un seul coup plus d'une fois toutes les 40 s.
5. Propriétés des objets magiques x 1,2.
6. Boss -4 à -10 % avec légendaires. Si le Sonneur tombe sous 40 s à trois héros en test, remonter ses PV de 10 %.

---

## 7. Réglages à ajouter dans `Database` (fichier `Aspects.cs`)

| Réglage | Valeur |
|---|---|
| `RarLegend` | 3 (même valeur que `RarUnique`, gardé comme alias) |
| `RarityNames` | Commun, Magique, Rare, Légendaire |
| `RarityPropMin / Max` | { 0, 1, 3, 4 } / { 0, 2, 4, 4 } |
| `RarityPropMult` | { 0 ; 1,2 ; 1,0 ; 1,1 } (valeur et plafond) |
| `RarityPriceMult` | { 1 ; 1 ; 1 ; 1,5 } |
| `RarityNormal` | { 0,58 ; 0,32 ; 0,09 ; 0,01 } |
| `RarityElite` | { 0 ; 0,55 ; 0,39 ; 0,06 } |
| `RarityNamedElite` | { 0 ; 0,30 ; 0,55 ; 0,15 } |
| `RarityBoss` | { 0 ; 0,30 ; 0,55 ; 0,15 } |
| `RarityGamble` | { 0 ; 0,60 ; 0,33 ; 0,07 } |
| `RarityShop` | inchangé { 0 ; 0,75 ; 0,25 ; 0 } |
| `BossFirstLegend` | vrai : 1er objet de la 1re victoire sur chaque boss |
| `LegendPity` | 15 |
| `NamedLegendChance` | 0,2 |
| `ClassAspectWeight / GenericAspectWeight` | 2 / 1 |
| `GuaranteeClassAspect` | 0,75 |
| `AspectQRand / AspectQLevel / AspectQLevels / AspectQBoss` | 0,6 / 0,4 / 9 / 10 |
| `ImprintShare` | 0,85 |
| `ImprintGoldBase / PerLv / Shards` | 60 / 20 / 10 |
| `FreezeVuln / ShakenVuln` | 0,2 / 0,1 |
| `SalvageShards` | inchangé { 2, 5, 12, 25 } |
| Faisceau légendaire | hauteur 6, largeur 0,7, nom à 4,5 cases |
| Sons | `SfxLootLegend = "butin_legendaire"`, `SfxAspectNew = "aspect_recueil"`, `SfxImprint = "aspect_imprime"`, `SfxFreeze = "gel"`, `SfxStun = "etourdi"` |

Données à poser :
- Les 32 `AspectDef` du § 3.3 : `id`, `name`, `suffix`, `cat`, `cls` ("" = commun), `skill` (compétence visée),
  `min`, `max`, `unit` (Pct, Sec, Cases, Pm), `text` avec `{v}`.
- Sur les 7 légendaires nommés (§ 1.5) : `aspectId`, `aspectQ`.
- `ItemDef` : `aspectId = ""`, `aspectQ`, et préparés à la fabrication `aspectVal`, `aspectText`.
- `RollItem` : quand la rareté est légendaire, appeler le générateur de légendaires (choix de l'aspect d'abord,
  puis d'un emplacement permis, puis d'une base portable, puis 4 propriétés x 1,1). Garder l'ancien chemin des
  objets fixes pour la part « légendaire nommé ».
- `MakeItem` : recevoir l'aspect et sa qualité ; un objet fixe passé chez Bram (`Upgraded`) recopie l'aspect de sa
  base.
- `DropLoot` : lire « première victoire » **avant** `bosses.Add(md.id)` (aujourd'hui le boss est ajouté au moment
  de sa mort, avant que le butin tombe) et le passer au tirage ; table des élites nommées ; garde-chance.
- `ShopJoaillier` : retirer `amulette_brume`. Aubin : `services` + `SvImprint`.
- Texte du Colporteur : « 60 % magique, 33 % rare, 7 % légendaire ».
- `Version = "Bêta 0.13"`.

---

## 8. Sauvegarde (champs en plus seulement)

| Où | Champ | Absent d'une ancienne sauvegarde |
|---|---|---|
| `GenItemSave` | `asp` (id de l'aspect, "" = aucun) | "" : pas d'aspect |
| `GenItemSave` | `aspQ` (qualité 0-100) | 0 |
| `SaveData` | `codexIds` (ids d'aspects au recueil) | liste vide |
| `SaveData` | `codexQ` (qualités, même ordre) | liste vide |
| `SaveData` | `legPity` (garde-chance) | 0 |
| `SaveData` | `fileVer` passe à 4 | < 4 : conversion ci-dessous |

(Les champs de l'encyclopédie sont dans `specs/encyclopedie-0.13.md`, § 6.)

Conversion d'une sauvegarde d'avant la 0.13 (`fileVer < 4`), une seule fois :
1. Les anciens uniques portés ou rangés deviennent des légendaires nommés sans rien faire (leur aspect est dans les
   données de l'objet, pas dans la sauvegarde).
2. Un ancien unique amélioré chez Bram (exemplaire généré de rareté 3, sans `asp`) : il reprend l'aspect et la
   qualité de sa base au chargement.
3. Un héros qui porte plusieurs légendaires : règle du § 2.4.
4. Si le Cerf est déjà vaincu, la garantie du Cerf est perdue : on met dans le sac (sinon le coffre) **un
   légendaire garanti** pour le héros contrôlé, avec le message « Nouveauté : les légendaires. Un cadeau t'attend
   dans le sac. » (Utile aussi pour que Nicolas voie tout de suite la nouveauté avec sa partie en cours.)

Règles de prudence :
- Un `asp` inconnu au chargement (aspect retiré un jour) : l'objet redevient un rare (rareté 2), il n'est pas perdu.
- **Ne jamais renommer un id d'aspect** : les sauvegardes et le recueil les retiennent.
- Le butin au sol n'est toujours pas sauvegardé : un légendaire laissé par terre disparaît au changement de carte
  (le point orange de la mini-carte aide à ne pas l'oublier).

---

## 9. Ressources à produire (toutes facultatives : le code a un repli)

Chiffrage indicatif. Règle du projet : avant toute génération, le `directeur-artistique` et le `sound-designer`
demandent la qualité si elle manque, chiffrent avec tous les modèles disponibles, et attendent l'accord de Nicolas.

| Fichier | Contenu | Repli dans le code | Outil indicatif | Coût indicatif |
|---|---|---|---|---|
| `Icons/aspect_offensif.png`, `aspect_defensif`, `aspect_utilitaire`, `aspect_ressource`, `aspect_mobilite` | 5 icônes de catégorie (recueil, bulle) | disque de la couleur de la catégorie | ChatGPT (images comprises dans l'abonnement) | 5 images, sans coût en plus |
| `UI/etoile_legendaire.png` | petite étoile orange, 64 px | « ★ » en texte | ChatGPT | 1 image |
| `UI/cadre_legendaire.png` | cadre de case orange, même format que `UI/case` | `UI/case` teintée + liseré dessiné | ChatGPT | 1 image |
| `Sprites/fx_faisceau.png` | faisceau vertical blanc à teinter, 64 x 512 | halo étiré (actuel) | ChatGPT | 1 image |
| `Sfx/butin_legendaire.ogg` | cloche grave + scintillement, 1,5 s | `butin_rare`, puis `quete` | ElevenLabs Sound Effects | environ 2,5 crédits par essai |
| `Sfx/aspect_recueil.ogg` | page tournée + souffle de lumière | `quete` | ElevenLabs | idem |
| `Sfx/aspect_imprime.ogg` | ciseau sur pierre + bourdonnement | `butin_rare` | ElevenLabs | idem |
| `Sfx/gel.ogg` | craquement de glace court | aucun son | ElevenLabs | idem |
| `Sfx/etourdi.ogg` | tintement sourd | aucun son | ElevenLabs | idem |

Total : 8 images, 5 sons (3 essais par son : environ 40 crédits ElevenLabs, d'après les 27 crédits des 11
bruitages de la 0.4). Aucune nouvelle icône d'objet : un légendaire garde l'image de sa base, avec le cadre orange.
(Les icônes déjà manquantes des légendaires nommés restent sur la liste de la 0.9.) Les images de l'encyclopédie
sont dans l'autre spec.

---

## 10. À tester en premier (`testeur-qa`)
1. Une sauvegarde de la 0.12 avec un héros qui porte la Cotte et le Heaume : conversion, message, cadeau.
2. Le Cerf vaincu la première fois : un objet orange, faisceau, son, point sur la mini-carte, ligne à gauche.
3. Équiper un 2e légendaire sur un héros : ligne d'avertissement, emplacement qui clignote, double toucher, sac plein.
4. Chaque aspect du Barbare (Vertige, Ronde gelée, Ricochets, Voix de fer) sur une meute de Lisière et sur le Cerf
   (ébranlé, jamais étourdi).
5. Démonter chez Bram → recueil → imprimer chez Aubin sur un rare porté et non porté ; refus sans fragments.
6. Bulle d'un légendaire dans le Sac en 16:9, 19,5:9 et 4:3 : rien ne passe sous les boutons.

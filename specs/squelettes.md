# Squelettes — animer les images peintes par déformation

Rédigé par le programmeur-unity le 19 déc. 2026, pour la bêta « coups 0.10 + Marais ».

Décision prise avec Nicolas : pas de logiciel Spine (payant), pas de découpe des personnages. Chaque image reste
d'un seul bloc ; le code pose des **os virtuels** dessus et **déforme l'image entière**. Gratuit, aucun paquet
Unity ajouté, aucune image à refaire.

Fichiers : `Assets/Scripts/Rig.cs` (affichage déformé) et `Assets/Scripts/RigProfils.cs` (os, réglages,
animations). Le branchement de la section 5 est **appliqué** dans `Actor.cs`, `World.cs`, `Game.cs` et `Hud.cs`
(option « Animations détaillées » du menu Options, « oui » par défaut). Pas encore compilé ni joué avec.

---

## 1. Comment ça marche

- L'image est dessinée sur une grille de 6 x 9 carreaux (70 points), resserrée sur la partie opaque de la case.
- Chaque os tire les points proches de lui. Plus un point est loin, moins il suit ; l'atténuation est douce,
  donc pas de cassure visible. Un point suit au plus 4 os.
- Le bas de l'image (les pieds) ne bouge presque pas : le personnage ne « glisse » pas sur le sol.
- Un point ne s'éloigne jamais de plus de 6 à 9 % de la hauteur de la case (`maxDep`) : l'image ne se déchire pas.
- Aucune animation dessinée à la main : tout est calculé à partir du temps (respiration, pas, ressorts).
- Chaque acteur a son décalage et son rythme (± 8 %) : ils ne bougent pas tous en même temps.
- Le `SpriteRenderer` d'origine reste en place et reste le maître : `Actor` continue d'y écrire image, miroir,
  couleur, ordre d'affichage, `enabled`. Le Rig recopie tout à chaque image et dessine à sa place.
- Les déformations de « coups 0.10 » (échelle et inclinaison de l'acteur entier) s'ajoutent par-dessus : le Rig
  ne les refait pas.

Coût : 70 points par personnage, calcul sur le processeur, aucune allocation par image, rien de calculé pour un
personnage hors de l'écran. 40 personnages = 2 800 points par image.

## 2. Les profils

| Profil | Pour | Os | Ce qu'on voit |
|---|---|---|---|
| `humanoide` | les 6 héros (repos, marche, attaque) | bassin, buste, tête, cape en 2 os, bras côté arme | respire, hoche la tête, cape qui ondule ; marche à 2 temps, buste penché, cape qui traîne ; armé = buste en arrière ; frappe = buste projeté, bras qui s'abat, cape qui claque |
| `pnj` | tous les `pnj_*`, Oriane | les mêmes, vue de face | respire, hoche la tête, vêtements qui bougent |
| `quadrupede` | Loup gris | corps, tête, queue en 2 os, échine | trot, queue qui bat, se ramasse puis la tête plonge à l'attaque |
| `cerf` | Grand Cerf blanc | corps, tête, queue, bois | comme le loup ; les bois et la lanterne suivent la tête |
| `gelee` | Slime de mousse | base, dôme | écrasement-étirement, dôme qui tremble |
| `flamme` | Follet | cœur, pointe | flotte, la pointe danse et palpite |
| `plante` | Champignon rôdeur | pied, chapeau, 2 bords | se dandine, chapeau qui rebondit, bords qui battent |
| `oiseau` | Échassier | corps, cou en 2 os, bec, queue | cou qui se replie puis coup de bec |
| `crapaud` | Crapaud | corps, gorge, tête, tige et lanterne | gorge qui gonfle en préparant le coup, lanterne qui se balance |
| `serpent` | Avaleuse | 5 anneaux de la queue à la gueule | ondulation qui remonte le corps, gueule qui s'ouvre et se jette |
| `colosse` | Tourbier, Sonneur | bassin, torse, tête, 2 épaules, charge (cloche ou bras) | pas lourds, épaules qui roulent, cloche qui se lève puis s'abat |
| `spectre` | Lanternier | corps, tête, bas du manteau en 2 os, lanterne, bâton | flotte, manteau qui ondule, lanterne levée |
| `defaut` | toute autre image | base, haut | respire, accuse les coups |

`flamme` n'était pas dans la demande : une boule de flamme animée comme une gelée serait restée collée au sol.

Héros : une feuille a 4 vues. Les os de la vue de dos sont ceux de la vue de face en miroir (l'arme change de
côté) ; ceux du profil droit sont ceux du profil gauche en miroir. Le Rig choisit la vue d'après `Direction`.

Table image → profil : `RigProfils.NomPour("monstre_loup")`. Préfixe `heros_` = `humanoide`, préfixe `pnj_` =
`pnj`, le reste est dans `parImage` (haut de `RigProfils.Construire`). Image inconnue = `defaut`.

## 3. Réglages

Tout est en constantes nommées en haut de `RigProfils.cs`.

- **Communs** : `CadenceMarche` (2 cycles par seconde, calé sur les images de marche), `DureeArme`,
  `DureeFrappe`, `DureeTouche`, `DureeMort`, ressort de la traîne (`Traine…`, `FouetCape`), ressort du recul
  (`Recul…`, `ReculMax` = 6 % de la case).
- **Par famille** : `Hum…` (humanoïdes), `Quad…`, `Gel…`, `Flam…`, `Plante…`, `Ois…`, `Crap…`, `Serp…`, `Col…`,
  `Spec…`. Angles en degrés, déplacements en parts de la hauteur de la case.
- **Par profil** (dans `Construire`) : place des os (x, y de 0 à 1, y = 0 en bas de la case), `rayon`
  d'influence, `pied0` / `pied1` (zone fixe au sol), `ancres` (points fixes en plus : pattes arrière du loup,
  sabots du cerf), `maxDep`.

Pour recaler un squelette : dans l'éditeur, mettre `Rig.Debug = true` et regarder la vue Scène (os en jaune,
points d'attache en rouge).

## 4. API

```csharp
Rig rig = Rig.Attach(sr, RigProfils.NomPour("monstre_loup"));   // renvoie le Rig (null si sr est null)
rig.Etat(RigEtat.Arme, 1f);        // Repos, Marche, Arme, Frappe, Incantation, Touche, Mort ; 2e valeur = intensité
rig.Direction(facing);             // regard ou visée ; choisit aussi la vue d'un héros
rig.Vitesse(v);                    // facultatif : sans appel, le Rig mesure la vitesse sur la position
rig.Impulsion(dir, 1f);            // recul amorti du haut du corps
rig.Flash(couleur);                // silhouette unie déformée par-dessus ; opacité 0 = éteint
rig.fige = true;                   // arrêt sur image ou menu : l'animation se fige
bool b = rig.Affiche;              // vrai quand c'est le Rig qui dessine
Rig.Actif = false;                 // option « Animations détaillées » : retour immédiat à l'image normale
Rig.Debug = true;                  // éditeur : dessine les os
```

- `Etat` peut être appelé **à chaque image** avec l'état du moment : seul un changement déclenche quelque chose.
- `Marche` et `Repos` sont le même état : la marche se déclenche toute seule avec la vitesse.
- `Frappe` est un élan de 0,22 s qui retombe seul. `Touche` est un écrasement de 0,25 s, relancé à chaque appel,
  qui ne change pas l'état en cours.
- Le Rig passe après tous les autres scripts (ordre 1000) : il lit les valeurs écrites par `Actor` le jour même.

## 5. Branchement dans Actor

Sept petits ajouts, déjà en place (chercher `rig` dans `Actor.cs`). Dans le code, `parRig` s'appelle `byRig`.

**1. Champs** (près de `SpriteRenderer sr, ring, flash;`)

```csharp
Rig rig;                      // squelette de déformation (specs/squelettes.md) ; null si non branché
bool rigCast;                 // le monstre préparait son coup à l'image précédente
```

**2. Création** : à la fin de `Create(...)`, juste avant `return a;`

```csharp
a.rig = Rig.Attach(a.sr, RigProfils.NomPour(spriteId));
```

Une ligne suffit pour héros et monstres : le Rig suit tout seul les changements d'image (`UseArt`, marche, poses).

**3. État, direction, arrêt sur image** : dans `LateUpdate`, tout à la fin (après le bloc `ring`)

```csharp
if (rig != null)
{
    rig.fige = halted;
    rig.Direction(facing);
    if (leaping) rig.Vitesse(Vector2.zero);         // en l'air, on ne marche pas
    RigEtat e = RigEtat.Repos;
    if (dead) e = RigEtat.Mort;
    else if (pose == PoseStrike) e = RigEtat.Frappe;
    else if (pose == PoseArmed) e = RigEtat.Arme;
    else if (casting) e = mob != null ? RigEtat.Arme : RigEtat.Incantation;
    // Monstre : la fin de sa préparation, s'il n'a pas été étourdi ou interrompu, c'est son coup qui part.
    else if (mob != null && rigCast && Time.time >= stunUntil) e = RigEtat.Frappe;
    rigCast = mob != null && casting && !dead;
    rig.Etat(e, poseAmount);
}
```

Correspondance avec le coup en 3 temps : préparation (`atkState == AtkWindup`) = `Arme` ; contact (`ShowPose(PoseStrike…)`)
= `Frappe` ; récupération = `Repos`. Visée d'un ultime = `Arme`. Marche : rien à appeler.
Un héros qui lance une compétence sans pose (soin, bonus) peut appeler `rig.Etat(RigEtat.Incantation)` le temps du
lancer ; ce n'est pas nécessaire pour la bêta.

**4. Coup reçu par un monstre** : dans `React(...)`, juste après `reactT = 0f;`

```csharp
if (rig != null)
{
    rig.Etat(RigEtat.Touche);
    rig.Impulsion(dir, lead ? (crit || heavy ? 1.4f : 1f) : 0.5f);
}
```

**5. Coup reçu par un héros** : dans `TakeDamage(...)`, juste après `flashUntil = Time.time + Feel.HeroFlash;`

```csharp
if (rig != null && cls != null)
{
    rig.Etat(RigEtat.Touche);
    rig.Impulsion(hitDir, 1f);
}
```

**6. Mort, réapparition, relèvement** : rien à ajouter. `dead` donne `Mort` par le point 3 ; `sr.enabled = false`
(héros K.O., monstre effacé) cache aussi le Rig ; `Respawn` et `Revive` remettent `sr.enabled = true` et l'état
repasse à `Repos`.

**7. Flash** : dans `LateUpdate`, remplacer le bloc `if (flash != null) { … }` par

```csharp
if (flash != null)
{
    bool on = team == Team.Enemy && flashT < flashFull + flashFade && (!dead || dying);
    bool parRig = rig != null && rig.Affiche;       // le Rig dessine : c'est lui qui flashe, déformé comme le monstre
    if (flash.enabled != (on && !parRig)) flash.enabled = on && !parRig;
    Color flashNow = Color.clear;
    if (on)
    {
        if (!halted) flashT += Time.deltaTime;
        float fa = flashT <= flashFull ? 1f : 1f - (flashT - flashFull) / Mathf.Max(0.01f, flashFade);
        Color fc = mob.flash;
        flashNow = new Color(fc.r, fc.g, fc.b, flashA * Mathf.Clamp01(fa));
        if (!parRig)
        {
            flash.color = flashNow;
            flash.sprite = sr.sprite;
            flash.flipX = sr.flipX;
            flash.sortingOrder = sr.sortingOrder + 1;
        }
    }
    if (rig != null) rig.Flash(parRig ? flashNow : Color.clear);
}
```

L'ancien flash reste donc le repli quand l'option est coupée. Le **halo d'élite** n'a rien à changer : c'est une
lueur au sol, enfant de l'acteur, elle le suit déjà ; la teinte d'élite et d'enragé passe par `sr.color`, que le
Rig recopie.

### PNJ (`World.cs`, `Npc.Create`)

Après le choix de l'image (`if (art != null) … else …`) :

```csharp
Rig.Attach(sr, RigProfils.NomPour("pnj_" + d.id));
```

### Option « Animations détaillées » (`Game.cs`, `Settings` ; `Hud.cs`, menu Options)

```csharp
public static bool rigs = true;                                         // champ
rigs = PlayerPrefs.GetInt(Prefix + "animations_detaillees", 1) == 1;    // dans Load()
Rig.Actif = rigs;                                                       // dans Load(), et quand le bouton change
PlayerPrefs.SetInt(Prefix + "animations_detaillees", rigs ? 1 : 0);     // dans Save()
```

Nouvelle clé, valeur par défaut « oui » : une sauvegarde ancienne n'est pas touchée.

## 6. Limites connues

- Les os sont posés à l'œil sur les images. Ceux des 7 monstres du Marais et d'Oriane sont posés **d'après une
  description**, sans avoir vu les images : à recaler dès qu'elles sont dans `Assets/Resources/Sprites`.
- Tourbier (quatre pattes) et Sonneur (debout, cloche) partagent `colosse`. Si l'un des deux rend mal, lui faire
  son profil (copier `colosse`, déplacer les os, une ligne dans `parImage`).
- L'image floue du tourbillon (`blur`) et les traînées de `Fx` ne sont pas déformées : elles montrent l'image de repos.
- La mort d'un héros ne se voit pas (l'image est cachée tout de suite par la pierre tombale).
- Pendant le tourbillon, l'image change de direction 12 fois par seconde alors que le regard ne change pas : les
  os de la vue ne correspondent pas toujours à l'image. Invisible à cette vitesse, à confirmer.

## 7. À vérifier en jeu

Rien n'a été compilé ni joué : le code a été relu à la main seulement.

1. **Compilation** dans Unity (`Logs/Editor.log`, chercher `error CS`). Points à regarder en premier :
   `Mesh.SetVertices(Vector3[])`, `Mesh.SetUVs(0, Vector2[])`, `Renderer.forceRenderingOff`, `Sprite.vertices`.
2. **Même image qu'avant** : option coupée puis remise, le personnage ne doit ni sauter, ni changer de taille, ni
   de place (pivot à 42 % de la case, échelle, miroir). Tester un héros, le loup retourné (regard à droite), un PNJ.
3. **Zone opaque** : aucune image coupée au bord (hache du Barbare, bois du Cerf, flamme de l'Archimage). Si
   Unity ne détoure pas l'image, la grille couvre toute la case : rien n'est coupé, la déformation est juste un peu moins fine.
4. **Ordre d'affichage** : un héros passe bien devant et derrière un monstre selon sa hauteur à l'écran ; le flash
   reste au-dessus du monstre ; barre de vie et anneau inchangés.
5. **Teinte et fondu** : rouge du héros touché, teinte d'annonce des monstres, élite, enragé, fondu de mort.
6. **Flash** : silhouette blanche (rouge pâle sur le Cerf) bien superposée et déformée comme le monstre.
7. **Pieds** : en marche, les pieds ne glissent pas ; les pattes arrière du loup et les sabots du cerf non plus.
8. **Lisibilité** : aucun pli ni déchirure sur la frappe du coup 3 (intensité la plus forte), sur un critique
   reçu, à la mort. Si ça plie : baisser `maxDep` du profil ou l'angle en cause.
9. **Cumul avec « coups 0.10 »** : écrasement, inclinaison et rebond de l'acteur s'ajoutent. Si c'est trop,
   baisser `HumRebond`, `HumFrappeAvant`, `GelArme`, ou `BobAnimated` côté `Actor`.
10. **Arrêt sur image** : pendant le gel d'un impact, le personnage reste figé sur sa pose.
11. **Cas limites** : héros K.O. puis relevé, groupe de 1, carte sans monstre, changement de carte (pas d'image
    fantôme), monstre qui réapparaît, bond, roulade, tourbillon, image manquante (forme provisoire ronde).
12. **iPhone 16e, Safari** : fluidité avec une meute complète et le boss ; mémoire stable après plusieurs
    changements de carte (le maillage de chaque monstre est détruit avec lui).
13. **Brûlure** : les dégâts réguliers passent-ils par `React` ? Si oui, le monstre tressaille à chaque tic ;
    dans ce cas, ne pas appeler le point 4 pour ces dégâts.

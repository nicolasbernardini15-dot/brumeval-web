# Bêta 0.5 — Bruitages par classe (liste des fichiers attendus)

Le code est prêt (`Game.CombatSfx`, `Actor.BasicAttack`, `Actor.UseSkill`, `Projectile`, `Trap`). Il suffit de déposer les fichiers dans `Assets/Resources/Sfx/` avec **exactement** ces noms. Tant qu'un fichier manque, le jeu joue le son générique d'aujourd'hui (colonne « Repli ») : rien ne devient muet.

Aucune génération sans chiffrage ni accord de Nicolas (voir `sound-designer`).

## Format
- OGG Vorbis, mono, 44,1 kHz, normalisé au pic comme les 11 sons existants. Pas de silence au début (le son doit partir à la première milliseconde), queue courte.
- Une seule version par son : le jeu varie lui-même la hauteur (de 0,93 à 1,07) pour éviter la répétition.
- Les compagnons que l'on ne contrôle pas jouent ces sons à 55 % du volume.
- Viser moins de 25 Ko par fichier (26 fichiers : environ 500 Ko en tout).

## Comment les sons se superposent
- **Corps à corps** (barbare, templier, voleur) : `attaque_<classe>` part au début du coup, et l'impact générique `coup` (ou `critique`) se joue en même temps si le coup porte. Le son d'attaque doit donc être le **geste de l'arme seul** (souffle, lame), sans bruit d'impact.
- **Distance** (chasseur, prêtre, archimage) : `attaque_<classe>` part au tir ; `impact_<classe>` se joue quand le projectile touche (à la place de `coup`). Un critique joue toujours `critique`.
- **Compétences** : `comp_<id>` part au lancement. Si la compétence blesse, l'impact (`coup`, `critique` ou `impact_<classe>` pour un projectile) s'ajoute quand le coup porte. Le son de compétence est donc le **lancement**, pas l'impact.
- Un même son ne se rejoue pas deux fois dans le même vingtième de seconde (un tourbillon sur cinq monstres = un seul impact).

## 1. Attaques de base (6)

| Fichier | Moment | Durée | Repli | Description pour le générateur |
|---|---|---|---|---|
| `attaque_barbare.ogg` | Début du coup de hache | 0,35 s | aucun (l'impact `coup` suffit) | Heavy two-handed battle axe swing, deep fast whoosh through the air, no impact |
| `attaque_templier.ogg` | Début du coup d'épée | 0,30 s | aucun | Longsword swing, clean metallic swish with a faint steel ring, no impact |
| `attaque_voleur.ogg` | Début du coup de dague | 0,20 s | aucun | Very quick dagger slash, short sharp thin blade swish, no impact |
| `attaque_chasseur.ogg` | Tir du carreau | 0,30 s | aucun | Small crossbow firing, trigger click and tight string snap, bolt leaving |
| `attaque_pretre.ogg` | Tir du trait de lumière | 0,35 s | aucun | Small holy light bolt being cast, soft airy shimmer with a gentle bell tone |
| `attaque_archimage.ogg` | Tir du trait magique | 0,35 s | aucun | Small arcane magic bolt being cast, short bright energy zap with a soft whoosh |

## 2. Impacts de projectile (3)

| Fichier | Moment | Durée | Repli | Description pour le générateur |
|---|---|---|---|---|
| `impact_chasseur.ogg` | Le carreau touche | 0,25 s | `coup` | Crossbow bolt hitting a leathery creature, short dry thud with a small wooden knock |
| `impact_pretre.ogg` | Le trait de lumière touche | 0,35 s | `coup` | Small burst of holy light on impact, soft bright sparkle hit with a short chime |
| `impact_archimage.ogg` | Le trait ou la boule de feu touche | 0,40 s | `coup` | Magic bolt impact, short crackling burst of arcane energy with a low thump |

## 3. Compétences actives (16)

| Fichier | Compétence (classe) | Durée | Repli | Description pour le générateur |
|---|---|---|---|---|
| `comp_tourbillon.ogg` | Tourbillon (barbare) | 0,8 s | aucun | Spinning axe whirlwind, two heavy fast whooshes circling around, powerful air movement |
| `comp_cri_guerre.ogg` | Cri de guerre (barbare) | 1,2 s | aucun | Short fierce barbarian battle shout with a low war drum hit underneath |
| `comp_coup_justice.ogg` | Coup de justice (templier) | 0,7 s | aucun | Mighty overhead sword strike charged with holy power, heavy swing and bright metallic ring |
| `comp_provocation.ogg` | Provocation (templier) | 0,9 s | aucun | Sword banged twice against a metal shield, loud taunting clangs |
| `comp_priere_lumiere.ogg` | Prière de lumière (templier) | 1,2 s | `soin` | Warm holy healing prayer, soft choir-like pad swelling with gentle sparkles |
| `comp_double_frappe.ogg` | Double frappe (voleur) | 0,5 s | aucun | Two very fast dagger slashes back to back, sharp double blade swish |
| `comp_pas_ombre.ogg` | Pas de l'ombre (voleur) | 0,6 s | aucun | Shadow dash teleport, dark airy whoosh that vanishes then snaps back |
| `comp_tir_perforant.ogg` | Tir perforant (chasseur) | 0,7 s | aucun | Powerful heavy crossbow shot, strong string snap and a piercing bolt whistle |
| `comp_faiblesse.ogg` | Faiblesse exposée (chasseur) | 0,8 s | aucun | Dark curse marking an enemy, eerie descending tone with a low pulsing hum |
| `comp_piege.ogg` | Piège, pose (chasseur) | 0,6 s | aucun | Metal spring trap being set on the ground, ratchet clicks and a small metal clank |
| `comp_soin.ogg` | Soin (prêtre) | 1,0 s | `soin` | Gentle magical healing spell, rising soft chimes and a warm shimmering glow |
| `comp_benediction.ogg` | Bénédiction (prêtre) | 1,4 s | aucun | Holy blessing cast on a group, bright bell chord with a soft angelic shimmer rising |
| `comp_lumiere_sacree.ogg` | Lumière sacrée (prêtre) | 0,6 s | aucun | Strong beam of sacred light being fired, bright ringing whoosh |
| `comp_boule_feu.ogg` | Boule de feu (archimage) | 0,8 s | aucun | Fireball being cast and launched, flames igniting with a roaring fiery whoosh |
| `comp_pluie_givre.ogg` | Pluie de givre (archimage) | 1,4 s | aucun | Ice shards raining down, crystalline tinkling and cracking with a cold wind gust |
| `comp_bouclier_mana.ogg` | Bouclier de mana (archimage) | 0,9 s | aucun | Magic energy shield forming, rising hum ending in a glassy shimmering lock |

Les deux compétences passives (rage, coups_critiques) n'ont pas de son : elles ne se lancent pas.

## 4. Explosion du piège (1)

| Fichier | Moment | Durée | Repli | Description pour le générateur |
|---|---|---|---|---|
| `comp_piege_explosion.ogg` | Un monstre marche sur le piège | 0,8 s | aucun (l'impact `coup` se joue) | Spring trap snapping shut with a small explosive burst, metal clang and debris |

## Total
6 attaques + 3 impacts + 16 compétences + 1 explosion = **26 fichiers**, environ 18 secondes de son.

## À vérifier à l'oreille une fois les fichiers en place
- Corps à corps : le geste (`attaque_…`) et l'impact (`coup`) ne doivent pas faire doublon. Si c'est trop chargé, baisser le niveau du fichier d'attaque plutôt que de toucher au code.
- Voleur : il frappe toutes les 0,7 s, son `attaque_voleur` doit rester très court et discret.
- Groupe de 3 en plein combat : vérifier que l'ensemble ne sature pas (compagnons à 55 %, réglage `CompanionSfx` dans `Game.cs`).
- iPhone : le son ne démarre qu'après un premier toucher (comportement normal de Safari).

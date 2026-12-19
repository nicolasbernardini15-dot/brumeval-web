# Studio Brumeval — feuille de route

## L'équipe (`.claude/agents/`)
| Métier | Rôle |
|---|---|
| producteur | Découpe les versions, tient cette feuille, protège le périmètre |
| game-designer | Progression, classes, objets, économie, équilibrage chiffré |
| combat-designer | Ressenti des combats, monstres et boss, refonte hack'n'slash |
| level-designer | Zones, grilles de collision, placement, arènes |
| narrative-designer | Histoire, quêtes, dialogues, continuité du mystère |
| directeur-artistique | Images (style validé), formats, intégration |
| sound-designer | Musiques Suno, bruitages ElevenLabs, intégration audio |
| programmeur-unity | Code C#, version web, performances (modèle Fable) |
| ux-mobile | Commandes tactiles, interface, lisibilité iPhone |
| testeur-qa | Tests avant publication, rapports de bugs |

## Fait — bêta 0.4 « Chapitre 1, finition » (18 déc. 2026) — code écrit, à compiler et tester sur le Mac
Spécification : `specs/chapitre1-finition.md`. Aucune nouvelle image ni son : uniquement du code et des données.
- **Démarrage et fin** : écran titre sur la carte peinte (Continuer / Nouvelle partie / Options, « Bêta 0.4 »), choix de classe en cartes avec illustration et phrase de rôle, carton « Chapitre 1 — La lanterne éteinte », fondus au noir (carte, chargement, défaite), écran de fin de chapitre avec temps de jeu, niveau, monstres vaincus et quêtes. Temps de jeu et monstres vaincus sauvegardés (anciennes sauvegardes compatibles).
- **Interface horizontale** : tout dans la zone sûre de l'écran, boutons ronds (état enfoncé, recharge, coût en PM), bouton Esquive, manette flottante ou fixe, barre de boss, portraits compacts avec chiffres, suivi de quête sur une ligne (touchable), flèche d'objectif, 3 notifications empilées, dialogue lettre par lettre, menus à gros boutons avec défilement au doigt, message « Tourne ton téléphone ».
- **Boutons de menu** : ils lisent les mêmes touchers que le jeu (plus de clics simulés par Unity), pour marcher pareil au doigt et à la souris.
- **Combat** : flash blanc sur les monstres touchés, mort en fondu avec pluie de pièces, morsure des loups annoncée, Grand Cerf blanc à 3 attaques (coup de bois, piétinement, charge en ligne) et phase 2 sous 50 % de PV, pas de retour des monstres pendant le boss, secousses désactivables.
- **Confort** : options (volumes, manette, secousses, sauvegarde, écran titre) gardées à part de la sauvegarde, fondu enchaîné des musiques, musique de l'auberge, 3 astuces de première fois.
- **Bruitages** : point d'entrée prêt (`Game.Sfx(id)` lit `Assets/Resources/Sfx/<id>`). Il suffira de déposer les fichiers : coup, critique, esquive, mort_monstre, soin, niveau, quete, ui, pietinement, charge, boss_phase.

## Fait — bêta 0.3 (18 déc. 2026)
- 6 classes, groupe de 3, mercenaire à l'auberge, réglage IA par compétence.
- Village de Brumeval (8 PNJ), Lisière des Saules, boss Grand Cerf blanc, 5 quêtes.
- Équipement, sac, boutique, auberge, sauvegarde, mini-carte, bandeau de cible.
- Images définitives (héros 4 directions, monstres, PNJ, 2 cartes peintes), 8 musiques.
- Version web en ligne, testée au démarrage sur ordinateur.

## Problèmes connus
- Bêta 0.4 : compile sur le Mac (0 erreur) et premier test dans l'éditeur fait. Corrections du 1er retour écrites mais pas encore revues à l'écran : texte des dialogues au survol, place des notifications, caméra qui dépasse le bord de carte, carte peinte recalée sur la grille, flèche d'objectif hors des commandes.
- Cartes peintes : `Assets/Editor/CarteImport.cs` garde leur taille d'origine à l'import. À faire une fois sur le Mac : menu **Brumeval > Réimporter les cartes peintes**.
- Jamais testé au doigt sur un vrai iPhone (manette, boutons, zone sûre, mémoire, son).
- Combats et boss jamais joués de bout en bout : les réglages du Cerf (charge, 2e anneau, rythme en phase 2) et des loups sont des premières valeurs, à équilibrer (`MonsterDef` dans `Database.cs`).
- Flash blanc des monstres : il réutilise le shader des textes. À vérifier à l'écran ; si un rectangle blanc apparaît autour du monstre, le remplacer.
- Zone sûre : dans Safari, Unity peut ne pas signaler l'encoche ; la page web actuelle laisse déjà les marges, à confirmer sur l'iPhone.
- Aucun bruitage (les fichiers manquent, le code est prêt).
- Personnages sans animation de marche (image fixe par direction, petit rebond).
- Interface dessinée par code (formes simples) : pas encore de cadres illustrés.
- Le boss peut être attiré loin de son coin : il abandonne alors le combat et se soigne (comportement de la 0.3, non revu).
- Une sauvegarde faite hors de l'auberge reprend toujours au centre du village.
- Version web lourde (environ 80 Mo) : chargement long.
- La musique de la crypte n'est pas encore utilisée.
- Emblème d'éveil sans effet.
- Pas de message « Tourne ton téléphone » pendant le chargement de la page (à faire dans le modèle de page web, car le build écrase `docs/`).

## Prochaine étape proposée — valider la 0.4
1. Compiler sur le Mac, corriger les erreurs éventuelles, test rapide puis test complet (testeur-qa).
2. Première partie de Nicolas sur iPhone : retours sur la manette, la taille des boutons, la lisibilité (ux-mobile).
3. Équilibrage chiffré de la Lisière et du Cerf (game-designer, combat-designer).
4. Bruitages de base, après chiffrage (sound-designer).
5. Alléger la version web (programmeur-unity).

## Plus tard
- Suite de la refonte hack'n'slash : combos, annonces pour tous les monstres, rôles variés (combat-designer).
- Marais des Lanternes, Crypte du Guetteur (3 étages), boss final, prologue.
- Animations de marche et d'attaque.
- Emblèmes d'éveil, fusion à la forge, portails.
- Interface illustrée.
- Version iPhone native.

## Bruitages (19 déc. 2026)
11 bruitages générés avec ElevenLabs Sound Effects v3 (environ 27 crédits ElevenLabs) : coup, critique, esquive, mort_monstre, soin, niveau, quete, ui, pietinement, charge, boss_phase. Mono, OGG, normalisés au pic (clic d'interface et esquive plus discrets). Dans `Assets/Resources/Sfx`. À valider à l'oreille par Nicolas.

# Grilles de collision calées case par case sur les cartes peintes (carte_brumeval.png, carte_lisiere.png).
# Une case = 1/32 de la largeur et 1/18 de la hauteur de l'image (64 x 64 px sur une image de 2048 x 1152).
# '#' = obstacle (maison, mur, arbre, rocher, clôture, buisson dense), '~' = eau, '.' = sol (chemin, place, herbe).
# Lettres = PNJ, boss, sorties ('1'), points d'arrivée ('@' nouvelle partie, '<' et '>' en venant d'une autre carte).
# Les meutes sont dans Database.cs (MapDef.packs) : le script vérifie les cases de chaque meute sur SA carte.
# Les objets à toucher (balises, coffres, pages : MapDef.props et PropAt) sont vérifiés comme les PNJ.
#
# Lancer depuis la racine du projet : python3 tools/maps.py
#   python3 tools/maps.py --out /tmp/MapData.cs   écrit le fichier ailleurs (vérifier sans toucher Assets/Scripts)
#   python3 tools/maps.py --check                 vérifie seulement, n'écrit rien
# Le script vérifie, avec le vrai rayon du corps du héros (Actor.BodyRadius) et la vraie portée de dialogue
# (Game.TalkRange), qu'on atteint à pied, sur chaque carte, tous les PNJ et objets à toucher, toutes les sorties,
# toutes les meutes de la carte et les boss ; que chaque sortie mène à une case d'arrivée qui existe sur la carte
# d'en face ; que les arènes déclarées (ARENAS) sont libres ; que les salles à entrée obligatoire (ENTRIES) n'ont
# pas d'autre accès.
# MapData.cs n'est écrit que si tout passe.
#
# Chapitre 1 (specs/chapitre1.md, specs/chapitre1-cartes.md) : trois grilles de plus (BrumevalNuit, Galerie, Oeil)
# et la porte du sceau du Puits. Tant que Database.cs ne les déclare pas, leurs PNJ, objets, meutes, boss et sorties
# sont lus dans PLANNED (plus bas) : le script les vérifie comme les autres et liste ce qu'il reste à reporter dans
# Database.cs. Quand une donnée est déclarée dans Database.cs, c'est Database.cs qui fait foi.
import os
import re
import sys
from collections import deque, Counter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
W, H = 32, 18
BLOCK = set("#~")

# ---------------- Brumeval (village)
# Repères de la peinture : auberge au centre-nord (porte en 16,4), maison de Maëlle au nord-ouest (porte en 8,4,
# cour fermée par une clôture, portillon en 9,5), Ysolde au nord-est (porte en 24,4), maison ouest (porte 7,8) et
# maison est (porte 25,8) sans PNJ, puits (20-21, 5-7), place pavée au centre, forge en bas à gauche (cheminée
# 5,10-12, enclume 8,13), portail de Sibre (11-12, 11-13) dans une petite place pavée fermée par des clôtures,
# étang au sud-est. Les lanternes ne bloquent pas : poteaux fins, le héros passe devant (bloquer leur socle le
# faisait buter au milieu de la place, par exemple en allant voir Bram).
# Chemins : grand chemin ouest-est sur la ligne 9 et route pavée vers le sud (colonnes 14-17). PNJ placés pour
# qu'on leur parle sans se faufiler : Maëlle devant son portillon (9,6), Bram sur l'herbe à côté de sa forge (10,11),
# juste sous le grand chemin, Gaël au bord de l'étang (19,14), Orso à la sortie est (29,7).
# Petits écarts assumés avec la peinture pour garder des passages de 2 cases : 22,8 et 22,10 (le chemin passe entre
# deux clôtures, une case de large sur l'image), 27,8 (bout du bûcher) et 28,7 (petite pierre) au virage de la sortie
# est, 21,6 (pied du puits) pour monter chez Lison et Ysolde.
# Reste étroit : l'entrée de la place du portail (12-14, 15), seul passage peint entre la clôture et les buissons.
# Bêta 0.11, quatre marchands de plus (lettres u, k, h, v), jamais sur la route pavée ni sur l'axe du grand chemin :
# Solenn l'armurière (u) devant la maison de l'ouest (6,9), sur le bout du chemin qui ne mène nulle part, à 4 cases
# de la forge de Bram ; Aubin le joaillier (k) sur l'herbe fleurie en face de la maison de l'est (24,10), sous le
# grand chemin ; Mahaut l'apothicaire (h) au coin nord-est de la place, entre la lanterne et le puits (19,5) ; le
# Colporteur (v) sous la lanterne du carrefour sud (18,10), au bord de la route pavée. Aucun n'est à moins de
# 2 cases d'un autre PNJ ni du coffre de l'auberge (17,4) : le bouton « Parler » ne se trompe pas de cible.
VILLAGE = [
    "################################",  # 0
    "################################",  # 1
    "################################",  # 2
    "###########.####################",  # 3
    "########..#.###.i.#####.m#######",  # 4
    "#########.#........h##.....#####",  # 5
    "########.a.##.......#.e.###...##",  # 6
    "##########..........#..#####.o.1",  # 7
    "##########......@......####...>1",  # 8
    "#.....u......................###",  # 9
    "####.####.........v###..k...####",  # 10
    "####.#####b###.....#~~~#...#####",  # 11
    "##############....#~~~~~##.#####",  # 12
    "#########.#.p##...#~~~~~~~######",  # 13
    "#########....##....f~~~~.#######",  # 14
    "##########.#.............#######",  # 15
    "###############..###############",  # 16
    "################################",  # 17
]


# ---------------- Brumeval de nuit (chapitre 1, acte III : la nuit bleue)
# Même image recadrée au pixel près (carte_brumeval_nuit.png = retouche de nuit de carte_brumeval.png) : les
# collisions sont donc EXACTEMENT celles du village. La grille est fabriquée à partir de VILLAGE, jamais recopiée à
# la main : un recalage du village se reporte tout seul sur la nuit.
# Les villageois sont rentrés chez eux : toutes les lettres de PNJ redeviennent du sol, sauf Orso (o), qui reste
# à la sortie est. Le Passeur noyé (x) attend sur la rive nord de l'étang (22,10), au bout du grand chemin : il sort
# de l'eau quand les 3 meutes sont vaincues et se bat sur le grand chemin et la place.
# Meutes (Database.cs, voir PLANNED) : de la plus facile à la plus dure en s'éloignant d'Orso (arrivée « > » 30,8) :
# la place du puits (7 cases d'Orso), l'auberge (15 cases), la forge (23 cases). Au moins 5 cases entre deux meutes.
# Sortie « 1 » vers la Lisière fermée par la brume pendant la nuit (ExitDef.cond).
def _night(rows):
    keep = set("#~.@<>12o")
    out = []
    for y, r in enumerate(rows):
        r = "".join(c if c in keep else "." for c in r)
        if y == 10:
            r = r[:22] + "x" + r[23:]
        out.append(r)
    return out


VILLAGE_NUIT = _night(VILLAGE)

# ---------------- Lisière des Saules
# Repères de la peinture : entrée à l'ouest (sentier en 0-2, 3-5, sous le portique à lanterne), sentier qui
# serpente vers l'est (lanternes 8,3-4, 13,6-8 et 19,9-10), gros rocher (4-5, 5-6), saule et étang au sud-ouest,
# tronc couché au nord (10-12, 3), falaise rocheuse au centre-nord (14-21, 5-8) surmontée d'un plateau (fermé :
# on n'y monterait que par un couloir d'une case entre les buissons et le gros rocher), tronc couché au sud
# (15-18, 13-14), cercle de pierres levées à l'est (arène du Grand Cerf, 21-29, 8-14).
# Entre le petit rocher (5,3) et le gros rocher (4-5, 5-6), le sentier ne fait qu'une case sur la peinture : la case
# 5,3 reste ouverte pour qu'on passe sur 2 cases sans buter dans un coin juste après l'arrivée. Comme au village,
# les lanternes ne bloquent pas (poteaux fins). Les buissons denses, la brume sous les arbres et les feuillages des
# saules bloquent ; l'herbe, le sentier et la terre battue de l'arène sont praticables. Les recoins d'une case
# entre les pierres levées (21,8 / 23,8 / 28,13 / 27,14) sont fermés : le Cerf ne doit coincer personne.
# Sortie est vers le Marais (image retouchée le 19 déc. : les menhirs de droite ont disparu, un chemin part vers la
# droite sur les lignes 10-11) : sortie « 2 » en 31,10-11, arrivée « > » en 28,10 quand on revient du Marais. Tant
# que « Le Cerf blanc » n'est pas rendue, la brume ferme les cases 29-30, 9-12 (ExitDef.gate dans Database.cs) :
# l'arène reste donc fermée pendant le combat.
# Chapitre 1 (PLANNED) : 1re page d'Ancel au bout du tronc couché du nord (14,3), gardée par le trio de champignons ;
# lanterne de papier de Lison au pied de la pierre levée du sud-est (26,13), visible depuis l'arène.
LISIERE = [
    "################################",  # 0
    "################################",  # 1
    "#####..#########################",  # 2
    "1.........###..#################",  # 3
    "1<.......#....##################",  # 4
    "1...##........##################",  # 5
    "###.##........##################",  # 6
    "###.............################",  # 7
    "#########.........##############",  # 8
    "#######...............#.......##",  # 9
    "#########.##.........#...x..>..2",  # 10
    "######~~~~~#..##.....#.........2",  # 11
    "######~~~~~~#.................##",  # 12
    "#####~~~~~~~~..##..........#####",  # 13
    "#####~###~~~##.####........#####",  # 14
    "################################",  # 15
    "################################",  # 16
    "################################",  # 17
]

# ---------------------------------------------------------------- Marais des Lanternes (specs/marais.md § 3)
# Repères : cabane d'Oriane 1-4, 2-5 ; rive 1-6, 6-13 ; passerelle nord 5-8, 3-4 ; îlot nord 9-14, 2-5 ; chapelle
# 19-30, 0-3 (porte 24-25, 3) ; parvis 19-29, 4-6 ; îlot est 25-30, 8-14 ; îlot du milieu (secret) 15-18, 7-9 ;
# pierres plates 11-14, 9-10 ; îlot sud-ouest 8-12, 11-15 ; îlot sud 16-22, 11-15.
# Lettres : n = Oriane, j q y = balises, z = coffres (îlot nord et îlot secret).
# Chapitre 1 (PLANNED) : 2e page d'Ancel sous la vieille cape posée sur la pierre de l'îlot secret (15,8, la cape
# est peinte là), à 2 cases du coffre du passeur.
MARAIS = [
    "################################",  # 0
    "################################",  # 1
    "#####~~~~z.....~~~~#############",  # 2
    "#####..........~~~~#####22######",  # 3
    "#####.....j...................##",  # 4
    "#####..~~...............>.....##",  # 5
    "##..n..~~~~~~~~~~~~~~.........##",  # 6
    "#......~~~~~~~~....~~~~~~~~..###",  # 7
    "1......~~~~~~~~..z.~~~~~~......#",  # 8
    "1.<....~~~~........~~~~~~....q.#",  # 9
    "1......~~~~....~~~~~~~~~~......#",  # 10
    "#............~~~.......~~......#",  # 11
    "#....................y.........#",  # 12
    "###....~.......................#",  # 13
    "########.....~~~.......~~......#",  # 14
    "########.....~~~.......~~~~~~###",  # 15
    "########~~~~~~~~~~~~~~~~~~~~####",  # 16
    "################################",  # 17
]

# ---------------------------------------------------------------- Chapelle engloutie (donjon, étage 1)
# Narthex 3-28, 13-15 ; cloche tombée et gravats 8-23, 9-12 ; bas-côtés 3-7 et 24-28 ; transept 3-28, 4-5 ;
# chœur (arène du Sonneur, 10 x 7 cases sans obstacle) 11-20, 2-8 ; canaux le long des murs (colonnes 2 et 29).
# Lettres : r = le Sonneur noyé, z = coffre, g = page du journal.
CHAPELLE = [
    "################################",  # 0
    "###############22###############",  # 1
    "###z...####..........####...g###",  # 2
    "###.....###.....>....###.....###",  # 3
    "##~..........................~##",  # 4
    "##~............r.............~##",  # 5
    "##~.....###..........###.....~##",  # 6
    "##~.....###..........###.....~##",  # 7
    "##~.....###..........###.....~##",  # 8
    "##~.....################.....~##",  # 9
    "##~.....################.....~##",  # 10
    "##~.....################.....~##",  # 11
    "##~.....################.....~##",  # 12
    "##~..........................~##",  # 13
    "##~..........................~##",  # 14
    "##~............<.............~##",  # 15
    "###############..###############",  # 16
    "###############11###############",  # 17
]

# ---------------------------------------------------------------- Puits des Lueurs (donjon, étage 2, boss)
# Palier de l'escalier 1-5, 6-11 ; galerie à colonnes 6-13, 7-10 ; salle ronde 14-28, 2-15 (arène libre de
# 13 x 10 cases, bassins dans les angles) ; porte scellée dans le mur est.
# Lettres : x = l'Avaleuse de lueurs, j = feu de veille, g = sceau du Guetteur, z = coffre du boss.
# Chapitre 1 : la porte du sceau s'ouvre. Sortie « 2 » en 29,8-9 (le seuil de la porte peinte, colonnes 28,5 à 30,5
# sur l'image), vers la Galerie des Veilleurs ; fermée par la brume tant que « La nuit bleue » n'est pas rendue (ses
# cases font alors mur, au ras du mur peint : aucun renfoncement). Arrivée « > » en 27,8 quand on revient de la
# Galerie. Le sceau (g, 28,9) reste devant la porte, touchable dans les deux états.
CRYPTE = [
    "################################",  # 0
    "################################",  # 1
    "#################....z....######",  # 2
    "###############~~.........~~####",  # 3
    "##############~.............~###",  # 4
    "##############...............###",  # 5
    "#.....########...............###",  # 6
    "1.......#..#.................###",  # 7
    "1.<..................x.....>.2##",  # 8
    "#...........................g2##",  # 9
    "#..j....#..#.................###",  # 10
    "#.....########...............###",  # 11
    "##############...............###",  # 12
    "##############~.............~###",  # 13
    "###############~~.........~~####",  # 14
    "#################.........######",  # 15
    "################################",  # 16
    "################################",  # 17
]

# ---------------------------------------------------------------- Galerie des Veilleurs (donjon de l'acte III)
# L'ossuaire des anciens Veilleurs, en trois lacets superposés reliés par deux montées de 3 cases :
#   allée basse de l'ossuaire 1-28, 13-15 (entrée à l'ouest, vestibule 1-5, 12-15) ; montée est 22-24, 11-12 ;
#   nef des statues 6-25, 7-10 (deux piliers-statues contre le mur nord en 11,7 et 20,7) ; montée ouest 6-8, 5-6 ;
#   allée haute des bannières 2-28, 2-4, qui finit sur la grille de fer (sortie « 2 » en 29,3-4).
# Parcours principal d'environ 70 cases, sans retour en arrière ; deux détours courts et visibles depuis le chemin :
# le bout est de l'allée basse (coffre z, 28,14), la salle du lutrin au bout ouest de l'allée haute (page g, 2,4).
# Lanternes de Veilleurs (objets à toucher, comme les balises) : j vestibule (4,12), q allée basse (13,15),
# y nef (16,7), n allée haute (20,2), la 4e, gardée par le Porte-Bannière. Chaque statue est peinte dans le mur,
# juste derrière la case de sa lanterne (4,11 · 13,16 · 16,6 · 20,1).
# Sortie « 1 » en 0,13-14 vers le Puits (arrivée « > ») ; arrivée « < » en 2,13 ; arrivée « > » en 28,3 en revenant
# de la Salle de l'Œil (à 6 cases des derniers monstres). La grille (29,3-4) fait mur tant que les 4 lanternes ne
# sont pas rallumées.
GALERIE = [
    "################################",  # 0
    "################################",  # 1
    "##..................n........###",  # 2
    "##..........................>2##",  # 3
    "##g..........................2##",  # 4
    "######...#######################",  # 5
    "######...#######################",  # 6
    "######.....#....y...#.....######",  # 7
    "######....................######",  # 8
    "######....................######",  # 9
    "######....................######",  # 10
    "######################...#######",  # 11
    "#...j.################...#######",  # 12
    "1.<..........................###",  # 13
    "1...........................z###",  # 14
    "#............q...............###",  # 15
    "################################",  # 16
    "################################",  # 17
]

# ---------------------------------------------------------------- Salle de l'Œil (arène finale, Ancel)
# Antichambre 1-11, 6-11 (quatre colonnes contre les murs en 5,6 · 8,6 · 5,11 · 8,11), feu de veille j (3,10) :
# point de retour après une défaite (MapDef.restFlag / restMap = « oeil », arrivée « < » 2,8). Une meute de 5
# Éteignoirs devant la porte (vite battue, on la refait après chaque défaite si la carte se repeuple).
# Porte de l'arène 12-14, 8-9 : SEUL accès (vérifié par ENTRIES). Ancel s'éveille quand un héros passe la colonne 16
# (MonsterDef.wakeX = 16, comme l'Avaleuse).
# Arène ronde (octogone) 15-29, 2-15 : 15 x 10 cases libres (15-29, 4-13), Ancel au centre (x, 22,8) ; quatre
# brasiers dans les pans coupés (a 16,3 · b 28,3 · c 16,14 · d 28,14), hors du rectangle libre, touchables depuis
# l'arène ; l'œil gravé sur le mur du fond (colonne 30, lignes 7-10). Au nord, passage noyé de brume « vers le nord »
# (sortie « 2 » en 21-23,1, fermée pendant tout le chapitre 1). Sortie « 1 » en 0,8-9 vers la Galerie (arrivée « > »).
OEIL = [
    "################################",  # 0
    "#####################222########",  # 1
    "###################.......######",  # 2
    "################a...........b###",  # 3
    "###############...............##",  # 4
    "###############...............##",  # 5
    "#....#..#...###...............##",  # 6
    "#...........###...............##",  # 7
    "1.<...................x.......##",  # 8
    "1.............................##",  # 9
    "#..j........###...............##",  # 10
    "#....#..#...###...............##",  # 11
    "###############...............##",  # 12
    "###############...............##",  # 13
    "################c...........d###",  # 14
    "###################.......######",  # 15
    "################################",  # 16
    "################################",  # 17
]

# Nom du tableau C# (Map<Nom>) -> grille. L'identifiant de la carte dans Database.cs est ce nom en minuscules, avec
# un « _ » devant chaque majuscule intérieure : BrumevalNuit -> brumeval_nuit.
MAPS = {"Brumeval": VILLAGE, "BrumevalNuit": VILLAGE_NUIT, "Lisiere": LISIERE, "Marais": MARAIS,
        "Chapelle": CHAPELLE, "Crypte": CRYPTE, "Galerie": GALERIE, "Oeil": OEIL}

# ------------------------------------------------------------------ données prévues, pas encore dans Database.cs
# Par identifiant de carte. « props » : lettre -> objet ; « prop_cells » : (colonne, ligne, objet) ; « npcs » :
# lettre -> PNJ ; « mobs » : lettre -> monstre (boss) ; « packs » : (monstre, [(colonne, ligne), …], note) ;
# « exits » : lettre -> (carte, case d'arrivée). Le code C# à reporter est dans specs/chapitre1-cartes.md.
PLANNED = {
    "lisiere": {
        # La page 1 n'est plus posée à la Lisière (chapitre1-textes.md V2 § 6 : elle est dans la lanterne de Lison).
        "prop_cells": [(26, 13, "lanterne_lison")],
    },
    "marais": {
        "prop_cells": [(15, 8, "cape_ilot")],
    },
    "crypte": {
        "exits": {"2": ("galerie", "<")},
    },
    "brumeval": {
        "prop_cells": [(21, 15, "lanterne_passeur")],      # lanterne du Passeur, rive sud de l'étang (refaire le Passeur)
    },
    "brumeval_nuit": {
        "npcs": {"o": "orso"},
        "mobs": {"x": "passeur"},
        "exits": {"1": ("lisiere", "<")},
        # Cases du level-designer, monstres de l'équilibrage (chapitre1-equilibrage.md § 4 : les monstres du Marais
        # ne feraient plus que 1 à 4 dégâts au niveau 10) : Éteignoirs sur la place et devant l'auberge, Ciriers à la forge.
        "packs": [
            ("eteignoir", [(21, 8), (22, 8), (22, 9), (23, 9), (23, 10)], "place du puits"),
            ("eteignoir", [(11, 5), (12, 5), (13, 6), (14, 5), (15, 6)], "auberge"),
            ("cirier", [(7, 9), (4, 10), (10, 10)], "forge"),
        ],
    },
    "galerie": {
        "props": {"j": "statue_aude", "q": "statue_mathurin", "y": "statue_helis",
                  "n": "statue_ancel", "g": "page_galerie", "z": "coffre_galerie"},
        # Pierre d'Écho : dans le vestibule, bien en vue, à 6 cases de la 1re meute ; socle effacé à côté d'Aude.
        "prop_cells": [(3, 15, "pierre_galerie"), (2, 12, "socle_efface")],
        "exits": {"1": ("crypte", ">"), "2": ("oeil", "<")},
        "packs": [
            ("eteignoir", [(9, 13), (10, 14), (9, 15), (11, 13)], "allée basse"),
            ("armure_veille", [(16, 13), (17, 15)], "allée basse, après la 2e lanterne"),
            ("oeil_brume", [(25, 15), (27, 13)], "sentinelles au pied de la montée est, devant le coffre"),
            ("cirier", [(17, 8), (16, 10), (18, 10)], "nef"),
            ("eteignoir", [(8, 8), (9, 9), (7, 10), (9, 10)], "nef, sous la montée ouest"),
            ("armure_veille", [(13, 3)], "allée haute"),
            ("oeil_brume", [(2, 2)], "élite L'Œil-Sentinelle, salle du lutrin (6,4 cases de la nef : son rayon ne la traverse pas)"),
            ("armure_veille", [(19, 3)], "élite Le Porte-Bannière, devant la 4e lanterne"),
            ("cirier", [(22, 2), (22, 4)], "derrière le Porte-Bannière"),
        ],
    },
    "oeil": {
        "props": {"j": "feu_oeil", "a": "brasier_no", "b": "brasier_ne", "c": "brasier_so", "d": "brasier_se"},
        "prop_cells": [(1, 11, "mur_compte")],              # mur gravé, coin sud-ouest de l'antichambre
        "mobs": {"x": "ancel"},
        "exits": {"1": ("galerie", ">"), "2": ("nord", "<")},   # « 2 » : vers le nord, chapitre 2 (carte à venir, fermée)
        "packs": [
            ("eteignoir", [(9, 8), (10, 9), (9, 10), (11, 8), (11, 10)], "antichambre, devant la porte"),
        ],
    },
}

# Arènes de boss : rectangle (col1, ligne1, col2, ligne2) qui doit être entièrement libre (sans obstacle ni eau).
ARENAS = {
    "chapelle": (11, 2, 20, 8),     # 10 x 7, le Sonneur
    "crypte": (15, 4, 27, 13),      # 13 x 10, l'Avaleuse
    "oeil": (15, 4, 29, 13),        # 15 x 10, Ancel (13 x 10 au moins demandé)
}
# Salles à entrée obligatoire : (colonne c, lignes) = les seules lignes où l'on passe de la colonne c-1 à la colonne c.
# Toute case praticable à partir de la colonne c n'est atteinte que par là (le boss s'éveille en wakeX).
ENTRIES = {
    "crypte": (14, [7, 8, 9, 10]),  # l'Avaleuse, wakeX = 14
    "oeil": (15, [8, 9]),           # Ancel, wakeX = 16 : on entre par la porte de l'ouest, rien d'autre
}


def map_id(name):
    return re.sub(r"(?<!^)(?=[A-Z])", "_", name).lower()


# ------------------------------------------------------------------ lecture des réglages du jeu
def read(path):
    with open(os.path.join(ROOT, path), encoding="utf-8") as f:
        return f.read()


def const(src, name, default):
    m = re.search(name + r"\s*=\s*([0-9.]+)f", src)
    return float(m.group(1)) if m else default


ACTOR = read("Assets/Scripts/Actor.cs")
GAME = read("Assets/Scripts/Game.cs")
DB = read("Assets/Scripts/Database.cs")
BODY = const(ACTOR, "BodyRadius", 0.28)
TALK = const(GAME, "TalkRange", 1.7)
# Dans BuildMaps, chaque carte est une variable : « var l = new MapDef { id = "lisiere", … » puis « l.packs = … »,
# « l.npcs['a'] = … », « l.props['y'] = … », « l.PropAt(9, 2, …) », « l.mobs['x'] = … ». On range tout par carte.
MAP_VARS = dict(re.findall(r'var (\w+) = new MapDef \{ id = "(\w+)"', DB))      # variable -> id de carte


def per_map(pattern):
    out = {}
    for var, val in re.findall(pattern, DB):
        if var in MAP_VARS:
            out.setdefault(MAP_VARS[var], []).append(val)
    return out


PACKS = {}
for var, body in re.findall(r'(\w+)\.packs = new\[\]\s*\{(.*?)\n\s*\};', DB, re.S):
    if var not in MAP_VARS:
        continue
    PACKS[MAP_VARS[var]] = [(mob, list(zip(*[iter(int(t) for t in cells.split(","))] * 2)))
                            for mob, cells in re.findall(r'PackDef \{ mob = "(\w+)", cells = new\[\] \{([^}]*)\}', body)]
NPC_LETTERS = per_map(r"(\w+)\.npcs\['(\w)'\]")
PROP_LETTERS = per_map(r"(\w+)\.props\['(\w)'\]")
MOB_LETTERS = per_map(r"(\w+)\.mobs\['(\w)'\]")
PROP_CELLS = {}
for var, x, y in re.findall(r'(\w+)\.PropAt\((\d+), (\d+),', DB):
    if var in MAP_VARS:
        PROP_CELLS.setdefault(MAP_VARS[var], []).append((int(x), int(y)))
EXITS = {}
for var, ch, dest, spawn in re.findall(r"(\w+)\.exits\['(\w)'\] = new ExitDef\s*\{\s*map = \"(\w+)\", spawn = '(.)'", DB, re.S):
    if var in MAP_VARS:
        EXITS.setdefault(MAP_VARS[var], {})[ch] = (dest, spawn)

# Ce qui reste à reporter dans Database.cs (rempli par merge_planned).
TODO = []


def merge_planned():
    """Ajoute les données de PLANNED qui ne sont pas encore dans Database.cs."""
    for mid, p in PLANNED.items():
        declared = mid in MAP_VARS.values()
        if not declared:
            TODO.append(f"{mid} : carte à déclarer dans BuildMaps (MapDef, rows = Map{''.join(w.title() for w in mid.split('_'))})")
        for kind, table in (("npcs", NPC_LETTERS), ("props", PROP_LETTERS), ("mobs", MOB_LETTERS)):
            for letter, what in p.get(kind, {}).items():
                if letter not in table.get(mid, []):
                    table.setdefault(mid, []).append(letter)
                    TODO.append(f"{mid} : {kind}['{letter}'] = \"{what}\"")
        for x, y, what in p.get("prop_cells", []):
            if (x, y) not in PROP_CELLS.get(mid, []):
                PROP_CELLS.setdefault(mid, []).append((x, y))
                TODO.append(f"{mid} : PropAt({x}, {y}, \"{what}\")")
        for ch, (dest, spawn) in p.get("exits", {}).items():
            if ch not in EXITS.get(mid, {}):
                EXITS.setdefault(mid, {})[ch] = (dest, spawn)
                TODO.append(f"{mid} : exits['{ch}'] vers {dest} (arrivée '{spawn}')")
        if p.get("packs") and mid not in PACKS:
            PACKS[mid] = [(mob, cells) for mob, cells, _ in p["packs"]]
            TODO.append(f"{mid} : {len(p['packs'])} PackDef ({sum(len(c) for _, c, _ in p['packs'])} monstres)")


merge_planned()
GRIDS = {map_id(n): rows for n, rows in MAPS.items()}


def largest_free_rect(blocked):
    """Plus grand rectangle sans obstacle (aire), renvoie (largeur, hauteur, col, ligne)."""
    best = (0, 0, 0, 0)
    heights = [0] * W
    for y in range(H):
        for x in range(W):
            heights[x] = 0 if blocked[y][x] else heights[x] + 1
        for x in range(W):
            h = heights[x]
            if not h:
                continue
            mh = h
            for x2 in range(x, W):
                mh = min(mh, heights[x2])
                if not mh:
                    break
                if (x2 - x + 1) * mh > best[0] * best[1]:
                    best = (x2 - x + 1, mh, x, y - mh + 1)
    return best


# ------------------------------------------------------------------ vérifications
def check(name, rows):
    """Renvoie la liste des problèmes de la carte (vide si tout va bien)."""
    problems = []
    mid = map_id(name)          # identifiant de la carte dans Database.cs
    if mid not in MAP_VARS.values() and mid not in PLANNED:
        problems.append(f"{name} : aucune carte « {mid} » dans Database.cs (BuildMaps)")
    if len(rows) != H or any(len(r) != W for r in rows):
        return [f"{name} : la grille doit faire {W} x {H} cases"], [], []
    blocked = [[c in BLOCK for c in r] for r in rows]

    # 1. Parcours case par case (4 voisins, comme World.BuildAreas) depuis le point de départ.
    start = next((x, y) for y, r in enumerate(rows) for x, c in enumerate(r) if c in "@<")
    seen = {start}
    q = deque([start])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and not blocked[ny][nx]:
                seen.add((nx, ny))
                q.append((nx, ny))
    pockets = [(x, y) for y in range(H) for x in range(W) if not blocked[y][x] and (x, y) not in seen]
    if pockets:
        problems.append(f"{name} : cases praticables isolées (poches fermées) : {pockets}")

    # 2. Parcours fin avec le corps du héros : pas de 0,1 case, même test que World.Walkable
    #    (les 4 coins du carré de côté 2 x BodyRadius, chaque coin arrondi à la case la plus proche).
    S = 10

    def cell_blocked(px, py):
        cx, cy = int(round(px)), int(round(py))
        return cx < 0 or cx >= W or cy < 0 or cy >= H or blocked[cy][cx]

    def walkable(i, j):
        px, py = i / S, j / S
        return not (cell_blocked(px - BODY, py - BODY) or cell_blocked(px + BODY, py - BODY)
                    or cell_blocked(px - BODY, py + BODY) or cell_blocked(px + BODY, py + BODY))

    si, sj = start[0] * S, start[1] * S
    reach = {(si, sj)}
    q = deque([(si, sj)])
    while q:
        i, j = q.popleft()
        for di, dj in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            ni, nj = i + di, j + dj
            if (ni, nj) not in reach and -S // 2 <= ni <= (W - 1) * S + S // 2 and -S // 2 <= nj <= (H - 1) * S + S // 2 \
                    and walkable(ni, nj):
                reach.add((ni, nj))
                q.append((ni, nj))
    pts = [(i / S, j / S) for i, j in reach]

    def near(cx, cy, dist):
        return any((px - cx) ** 2 + (py - cy) ** 2 <= dist * dist for px, py in pts)

    def stands_on(cx, cy):
        return any(round(px) == cx and round(py) == cy for px, py in pts)

    report = []
    for y, r in enumerate(rows):
        for x, c in enumerate(r):
            if c in NPC_LETTERS.get(mid, []) or c in PROP_LETTERS.get(mid, []) or (x, y) in PROP_CELLS.get(mid, []):
                what = "PNJ" if c in NPC_LETTERS.get(mid, []) else "objet"
                ok = near(x, y, TALK - 0.05)
                report.append(f"{what} {c} ({x},{y}) {'à portée' if ok else 'HORS DE PORTÉE'}")
                if not ok:
                    problems.append(f"{name} : {what} {c} en {x},{y} impossible à rejoindre à {TALK} cases")
            elif c in "12" or c in "<>@":
                ok = stands_on(x, y)
                report.append(f"case {c} ({x},{y}) {'atteinte' if ok else 'INATTEIGNABLE'}")
                if not ok:
                    problems.append(f"{name} : case {c} en {x},{y} inatteignable avec le corps du héros")
            elif c in MOB_LETTERS.get(mid, []):
                ok = stands_on(x, y)
                report.append(f"boss ({x},{y}) {'atteint' if ok else 'INATTEIGNABLE'}")
                if not ok:
                    problems.append(f"{name} : boss en {x},{y} inatteignable")
    # Les lettres attendues par Database.cs doivent toutes être dans la grille.
    flat = "".join(rows)
    for c in NPC_LETTERS.get(mid, []) + PROP_LETTERS.get(mid, []) + MOB_LETTERS.get(mid, []):
        # Sur une carte à meutes, les lettres de monstres ordinaires ne sont pas dans la grille : seuls les boss y sont.
        if c not in flat and not (c in MOB_LETTERS.get(mid, []) and mid in PACKS):
            problems.append(f"{name} : la lettre « {c} » de Database.cs n'est pas dans la grille")
    for (x, y) in PROP_CELLS.get(mid, []):
        if blocked[y][x]:
            problems.append(f"{name} : objet posé sur une case bloquée {x},{y}")
    for k, (mob, cells) in enumerate(PACKS.get(mid, [])):
        for (x, y) in cells:
            if not (0 <= x < W and 0 <= y < H) or blocked[y][x]:
                problems.append(f"{name} : meute {k + 1} ({mob}) sur une case bloquée {x},{y}")
            elif not stands_on(x, y):
                problems.append(f"{name} : meute {k + 1} ({mob}) en {x},{y} inatteignable")
        report.append(f"meute {k + 1} {mob} x{len(cells)} {cells}")

    # 3. Sorties : chaque lettre de sortie de la grille est déclarée, et mène à une case d'arrivée qui existe sur la
    #    carte d'en face (on peut toujours revenir en arrière, aucune sortie ne mène dans un mur).
    for c in sorted(set(flat) & set("12")):
        if c not in EXITS.get(mid, {}):
            problems.append(f"{name} : la sortie « {c} » n'est déclarée ni dans Database.cs ni dans PLANNED")
    for c, (dest, spawn) in EXITS.get(mid, {}).items():
        if c not in flat:
            problems.append(f"{name} : la sortie « {c} » (vers {dest}) n'est pas dans la grille")
        if dest in GRIDS and spawn not in "".join(GRIDS[dest]):
            problems.append(f"{name} : la sortie « {c} » mène à « {spawn} » sur {dest}, absent de sa grille")
        report.append(f"sortie {c} -> {dest} '{spawn}'")

    # 4. Arène libre et entrée obligatoire.
    if mid in ARENAS:
        x1, y1, x2, y2 = ARENAS[mid]
        bad = [(x, y) for y in range(y1, y2 + 1) for x in range(x1, x2 + 1) if blocked[y][x]]
        report.append(f"arène {x2 - x1 + 1} x {y2 - y1 + 1} ({x1}-{x2}, {y1}-{y2}) {'libre' if not bad else 'ENCOMBRÉE'}")
        if bad:
            problems.append(f"{name} : arène encombrée en {bad}")
    if mid in ENTRIES:
        col, rows_ok = ENTRIES[mid]
        links = [y for y in range(H) if not blocked[y][col - 1] and not blocked[y][col]]
        report.append(f"entrée de la salle (colonne {col}) : lignes {links}")
        if sorted(links) != sorted(rows_ok):
            problems.append(f"{name} : on entre dans la salle par les lignes {links}, attendu {rows_ok}")
    if MOB_LETTERS.get(mid) and any(c in flat for c in MOB_LETTERS[mid]):
        w, h, x, y = largest_free_rect(blocked)
        report.append(f"plus grand rectangle libre : {w} x {h} en {x},{y}")

    # 5. Passages d'une seule case (le corps y passe, mais il faut être aligné au doigt près).
    narrow = []
    for y in range(H):
        for x in range(W):
            if blocked[y][x]:
                continue
            lr = (x == 0 or blocked[y][x - 1]) and (x == W - 1 or blocked[y][x + 1])
            ud = (y == 0 or blocked[y - 1][x]) and (y == H - 1 or blocked[y + 1][x])
            if lr or ud:
                narrow.append((x, y))
    return problems, report, narrow


def main():
    args = sys.argv[1:]
    out_path = os.path.join(ROOT, "Assets/Scripts/MapData.cs")
    write = "--check" not in args
    if "--out" in args:
        out_path = os.path.abspath(args[args.index("--out") + 1])
    out = ["// Fichier généré par tools/maps.py — ne pas modifier à la main.",
           "// Grilles calées sur les cartes peintes (32 x 18 cases).",
           "namespace Brumeval", "{", "    public static partial class Database", "    {"]
    all_problems = []
    print(f"Rayon du corps : {BODY} case, portée de dialogue : {TALK} cases")
    for name, rows in MAPS.items():
        problems, report, narrow = check(name, rows)
        counts = Counter(c for r in rows for c in r if c not in BLOCK and c != ".")
        print(f"\n{name} ({map_id(name)}) : {dict(counts)}")
        print("\n".join(rows))
        for line in report:
            print("  " + line)
        print(f"  cases d'une seule largeur (culs-de-sac ou passages étroits) : {narrow}")
        all_problems += problems
        out.append(f"        static readonly string[] Map{name} =")
        out.append("        {")
        out += [f'            "{r}",' for r in rows]
        out.append("        };")
    out += ["    }", "}"]
    if TODO:
        print("\nÀ REPORTER DANS Database.cs (lu dans PLANNED, code proposé dans specs/chapitre1-cartes.md) :")
        print("\n".join("  - " + t for t in TODO))
    if all_problems:
        print("\nPROBLÈMES :")
        print("\n".join("  - " + p for p in all_problems))
        print("MapData.cs NON écrit")
        sys.exit(1)
    if not write:
        print("\nAucun problème (vérification seule, rien d'écrit)")
        return
    with open(out_path, "w", encoding="utf-8") as f:
        f.write("\n".join(out) + "\n")
    print(f"\nAucun problème. {out_path} écrit")


if __name__ == "__main__":
    main()

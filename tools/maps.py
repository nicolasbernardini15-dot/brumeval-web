# Grilles de collision calées case par case sur les cartes peintes (carte_brumeval.png, carte_lisiere.png).
# Une case = 1/32 de la largeur et 1/18 de la hauteur de l'image (64 x 64 px sur une image de 2048 x 1152).
# '#' = obstacle (maison, mur, arbre, rocher, clôture, buisson dense), '~' = eau, '.' = sol (chemin, place, herbe).
# Lettres = PNJ, boss, sorties ('1'), points d'arrivée ('@' nouvelle partie, '<' et '>' en venant d'une autre carte).
# Les meutes de la Lisière sont dans Database.cs (MapDef.packs) : le script vérifie aussi leurs cases.
#
# Lancer depuis la racine du projet : python3 tools/maps.py
# Le script vérifie, avec le vrai rayon du corps du héros (Actor.BodyRadius) et la vraie portée de dialogue
# (Game.TalkRange), qu'on atteint à pied tous les PNJ, toutes les sorties, toutes les meutes et le boss.
# MapData.cs n'est écrit que si tout passe.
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
VILLAGE = [
    "################################",  # 0
    "################################",  # 1
    "################################",  # 2
    "###########.####################",  # 3
    "########..#.###.i.#####.m#######",  # 4
    "#########.#.........##.....#####",  # 5
    "########.a.##.......#.e.###...##",  # 6
    "##########..........#..#####.o.1",  # 7
    "##########......@......####...>1",  # 8
    "#............................###",  # 9
    "####.####..........###......####",  # 10
    "####.#####b###.....#~~~#...#####",  # 11
    "##############....#~~~~~##.#####",  # 12
    "#########.#.p##...#~~~~~~~######",  # 13
    "#########....##....f~~~~.#######",  # 14
    "##########.#.............#######",  # 15
    "###############..###############",  # 16
    "################################",  # 17
]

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
    "#######...............#......###",  # 9
    "#########.##.........#...x...###",  # 10
    "######~~~~~#..##.....#.......###",  # 11
    "######~~~~~~#................###",  # 12
    "#####~~~~~~~~..##..........#####",  # 13
    "#####~###~~~##.####........#####",  # 14
    "################################",  # 15
    "################################",  # 16
    "################################",  # 17
]

MAPS = {"Brumeval": VILLAGE, "Lisiere": LISIERE}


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
PACKS = [(mob, list(zip(*[iter(int(t) for t in cells.split(","))] * 2)))
         for mob, cells in re.findall(r'PackDef \{ mob = "(\w+)", cells = new\[\] \{([^}]*)\}', DB)]
NPC_LETTERS = set(re.findall(r"v\.npcs\['(\w)'\]", DB))


# ------------------------------------------------------------------ vérifications
def check(name, rows):
    """Renvoie la liste des problèmes de la carte (vide si tout va bien)."""
    problems = []
    if len(rows) != H or any(len(r) != W for r in rows):
        return [f"{name} : la grille doit faire {W} x {H} cases"]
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
            if name == "Brumeval" and c in NPC_LETTERS:
                ok = near(x, y, TALK - 0.05)
                report.append(f"PNJ {c} ({x},{y}) {'à portée de voix' if ok else 'HORS DE PORTÉE'}")
                if not ok:
                    problems.append(f"{name} : PNJ {c} en {x},{y} impossible à rejoindre à {TALK} cases")
            elif c == "1" or c in "<>@":
                ok = stands_on(x, y)
                report.append(f"case {c} ({x},{y}) {'atteinte' if ok else 'INATTEIGNABLE'}")
                if not ok:
                    problems.append(f"{name} : case {c} en {x},{y} inatteignable avec le corps du héros")
            elif c == "x":
                ok = stands_on(x, y)
                report.append(f"boss ({x},{y}) {'atteint' if ok else 'INATTEIGNABLE'}")
                if not ok:
                    problems.append(f"{name} : boss en {x},{y} inatteignable")
    if name == "Lisiere":
        for k, (mob, cells) in enumerate(PACKS):
            for (x, y) in cells:
                if not (0 <= x < W and 0 <= y < H) or blocked[y][x]:
                    problems.append(f"Lisiere : meute {k + 1} ({mob}) sur une case bloquée {x},{y}")
                elif not stands_on(x, y):
                    problems.append(f"Lisiere : meute {k + 1} ({mob}) en {x},{y} inatteignable")
            report.append(f"meute {k + 1} {mob} x{len(cells)} {cells}")

    # 3. Passages d'une seule case (le corps y passe, mais il faut être aligné au doigt près).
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
    out = ["// Fichier généré par tools/maps.py — ne pas modifier à la main.",
           "// Grilles calées sur les cartes peintes (32 x 18 cases).",
           "namespace Brumeval", "{", "    public static partial class Database", "    {"]
    all_problems = []
    print(f"Rayon du corps : {BODY} case, portée de dialogue : {TALK} cases")
    for name, rows in MAPS.items():
        problems, report, narrow = check(name, rows)
        counts = Counter(c for r in rows for c in r if c not in BLOCK and c != ".")
        print(f"\n{name} : {dict(counts)}")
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
    if all_problems:
        print("\nPROBLÈMES :")
        print("\n".join("  - " + p for p in all_problems))
        print("MapData.cs NON écrit")
        sys.exit(1)
    with open(os.path.join(ROOT, "Assets/Scripts/MapData.cs"), "w", encoding="utf-8") as f:
        f.write("\n".join(out) + "\n")
    print("\nAucun problème. MapData.cs écrit")


if __name__ == "__main__":
    main()

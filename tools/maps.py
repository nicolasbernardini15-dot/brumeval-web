# Cartes calées sur les illustrations peintes (carte_brumeval.png, carte_lisiere.png) : grille 32 x 18.
# '#' = obstacle invisible, '~' = eau, '.' = sol. Lettres = PNJ / monstres / sorties.
from collections import deque, Counter
W, H = 32, 18

def grid():
    return [['.'] * W for _ in range(H)]

def rect(g, x0, y0, x1, y1, ch='#'):
    for y in range(y0, y1 + 1):
        for x in range(x0, x1 + 1):
            g[y][x] = ch

def put(g, x, y, ch):
    assert g[y][x] == '.', (x, y, ch, g[y][x])
    g[y][x] = ch

# ---------------- Brumeval
v = grid()
rect(v, 0, 0, 31, 3)            # forêt et maisons du haut
rect(v, 0, 4, 4, 17)            # forêt ouest
rect(v, 28, 0, 31, 7)           # forêt nord-est
rect(v, 28, 10, 31, 17)         # forêt sud-est
rect(v, 0, 15, 31, 17)          # forêt sud
rect(v, 2, 8, 4, 9, '.')        # chemin vers l'ouest
rect(v, 15, 15, 16, 16, '.')    # chemin vers le sud (cul-de-sac)
rect(v, 4, 5, 8, 7)             # maison ouest
rect(v, 23, 5, 27, 7)           # maison est
rect(v, 19, 5, 21, 6)           # puits
rect(v, 4, 10, 13, 12)          # forge + sanctuaire du portail
rect(v, 4, 14, 9, 14)           # clôture de la forge
rect(v, 19, 10, 21, 10)         # buissons
rect(v, 19, 11, 26, 14, '~')    # étang
rect(v, 27, 11, 27, 14)
put(v, 8, 4, 'a'); put(v, 16, 4, 'i'); put(v, 25, 4, 'm')
put(v, 22, 6, 'e'); put(v, 7, 13, 'b'); put(v, 12, 13, 'p')
put(v, 18, 12, 'f'); put(v, 29, 9 - 0, '.') if False else None
v[8][31] = '1'; v[9][31] = '1'
for y in (8, 9):
    for x in (28, 29, 30):
        v[y][x] = '.'
put(v, 29, 9, 'o'); put(v, 30, 8, '>'); put(v, 16, 8, '@')

# ---------------- Lisière des Saules
l = grid()
rect(l, 0, 0, 31, 1)            # forêt nord
rect(l, 0, 2, 1, 17)            # forêt ouest
rect(l, 23, 2, 31, 6)           # forêt nord-est
rect(l, 30, 7, 31, 17)          # forêt est
rect(l, 0, 15, 31, 17)          # forêt sud
rect(l, 15, 2, 17, 3)           # gros rocher
rect(l, 19, 3, 21, 4)           # tronc du grand saule
rect(l, 14, 4, 22, 7)           # falaise rocheuse
rect(l, 4, 5, 5, 6)             # rocher
rect(l, 7, 8, 8, 8)             # rocher
rect(l, 10, 9, 11, 9)           # rocher
rect(l, 14, 10, 14, 11)         # rocher
rect(l, 4, 10, 5, 11)           # tronc du saule ouest
rect(l, 5, 11, 12, 14, '~')     # étang
rect(l, 5, 14, 7, 14)           # rochers de l'étang
rect(l, 15, 13, 18, 14)         # tronc couché
for (x, y) in [(22, 8), (24, 7), (25, 7), (26, 7), (28, 8), (29, 9), (21, 10), (21, 11), (29, 11), (27, 13), (22, 13)]:
    l[y][x] = '#'                # pierres levées de l'arène
# Sortie vers Brumeval : 3 cases de haut (lignes 3 à 5), sur les colonnes 0 et 1. Avec une seule case de haut,
# il fallait être aligné au pixel près pour entrer dans le couloir (le héros a un rayon de 0,28 case).
for y in (3, 4, 5):
    l[y][0] = '1'
    l[y][1] = '.'
l[4][1] = '<'
for (x, y) in [(8, 6), (12, 7), (17, 10), (3, 13), (19, 12), (11, 3)]:
    put(l, x, y, 'w')
for (x, y) in [(9, 10), (13, 12), (16, 9), (6, 3), (3, 8)]:
    put(l, x, y, 'c')
for (x, y) in [(20, 14), (23, 14), (26, 14), (13, 14), (28, 14), (19, 9), (24, 12)]:
    put(l, x, y, 's')
put(l, 25, 10, 'x')

MAPS = {"Brumeval": v, "Lisiere": l}
BLOCK = set("#~")
out = ["// Fichier généré par tools/maps.py — ne pas modifier à la main.",
       "// Grilles calées sur les cartes peintes (32 x 18 cases).",
       "namespace Brumeval", "{", "    public static partial class Database", "    {"]
ok = True
for name, g in MAPS.items():
    rows = [''.join(r) for r in g]
    start = next((x, y) for y, r in enumerate(rows) for x, c in enumerate(r) if c in "@<")
    seen = {start}; q = deque([start])
    while q:
        x, y = q.popleft()
        for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            nx, ny = x + dx, y + dy
            if 0 <= nx < W and 0 <= ny < H and (nx, ny) not in seen and rows[ny][nx] not in BLOCK:
                seen.add((nx, ny)); q.append((nx, ny))
    special = [(x, y, c) for y, r in enumerate(rows) for x, c in enumerate(r) if c not in BLOCK and c != '.']
    bad = [s for s in special if (s[0], s[1]) not in seen]
    print(name, "entités:", dict(Counter(c for _, _, c in special)), "inaccessibles:", bad)
    print("\n".join(rows)); print()
    if bad: ok = False
    out.append(f"        static readonly string[] Map{name} =")
    out.append("        {")
    out += [f'            "{r}",' for r in rows]
    out.append("        };")
out += ["    }", "}"]
if ok:
    open("Assets/Scripts/MapData.cs", "w").write("\n".join(out) + "\n")
    print("MapData.cs écrit")

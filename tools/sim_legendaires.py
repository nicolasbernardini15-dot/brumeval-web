#!/usr/bin/env python3
"""Simulation des legendaires de la beta 0.13 (specs/legendaires-0.13.md).

Lancer : python3 tools/sim_legendaires.py
Rien ici n'est lu par le jeu : c'est le calcul qui justifie les chiffres de la spec.
"""
import random
import statistics

random.seed(13)

# ---------------------------------------------------------------- 1. stats par rarete
# Reprend Loot.cs : valeur d'une propriete = (base + parNiveau x ilvl) x tirage 0,7-1,3 (moyenne 1).
PROP_BASE = [1, 1, 6, 4, 0.02, 0.03, 0.03, 1, 1, 0.08, 0.03]
PROP_LV = [0.8, 0.6, 4, 2.5, 0.004, 0.004, 0.005, 0.3, 0.15, 0.015, 0.004]
PROP_CAP = [0, 0, 0, 0, 0.10, 0.12, 0.15, 0, 0, 0.30, 0.10]
SCORE_W = [3, 2, 0.3, 0.3, 150, 100, 150, 3, 2, 50, 150]     # Marchands.cs, ScoreWeight
POOL_ARME = [0, 4, 6, 7, 8, 9]
POOL_TORSE = [1, 2, 3, 10]

# Proposition 0.13 : nombre de proprietes et force de chacune, par rarete.
RARITIES = {
    "commun":     (0.0, 0.0),
    "magique":    (1.5, 1.20),   # 1 ou 2 proprietes, x1,2
    "rare":       (3.5, 1.00),   # 3 ou 4 proprietes, x1,0
    "legendaire": (4.0, 1.10),   # 4 proprietes, x1,1 (+ l'aspect)
}


def prop_score(k, ilvl, mult):
    v = (PROP_BASE[k] + PROP_LV[k] * ilvl) * mult
    if PROP_CAP[k] > 0:
        v = min(v, PROP_CAP[k] * mult)
    return v * SCORE_W[k]


def item_score(base_score, pool, ilvl, count, mult):
    avg_prop = statistics.mean(prop_score(k, ilvl, mult) for k in pool)
    return base_score + count * avg_prop


print("=== 1. Note moyenne d'un objet (flèche de comparaison) par rareté ===")
for name, base_stat, w, base_lv, pool in [("Hache (6 att.)", 6, 3, 1, POOL_ARME), ("Armure de cuir (4 déf.)", 4, 2, 1, POOL_TORSE)]:
    print(name)
    for ilvl in (3, 6, 9):
        scale = 1 + 0.12 * max(0, ilvl - base_lv)
        base_score = round(base_stat * scale) * w
        row = []
        for r, (cnt, mult) in RARITIES.items():
            row.append("%s %d" % (r, item_score(base_score, pool, ilvl, cnt, mult)))
        print("  niveau d'objet %d : %s" % (ilvl, " | ".join(row)))

# ---------------------------------------------------------------- 2. legendaires sur la demo
ITEM_CHANCE = 0.07
ELITE_SECOND = 0.35
RAR = {  # chance d'un legendaire (indice 3) dans chaque table
    "normal": 0.01, "elite": 0.06, "boss": 0.15, "gamble": 0.07,
}
PITY = 15           # 15 objets d'elite ou de boss sans legendaire : le suivant l'est
NAMED_CERF = 0.40   # Amulette de brume sur le Cerf (legendaire nomme)

# Parcours type (specs/equilibrage-0.11.md § 2), +30 % de monstres pour les retours de monstres.
# (etape, niveau du heros a la fin, monstres ordinaires, elites tirees, elites nommees, boss, sacs du Colporteur)
# Elites nommees (placees par le level-designer : Grand Tourbier, Ancien Lanternier, Echassier-roi) : table des boss.
PATH = [
    ("Lisière (1,5 tour)", 5, 46, 3.0, 0, None, 0),
    ("Grand Cerf", 5, 0, 0, 0, "cerf", 0),
    ("Marais", 7, 16, 1.4, 2, None, 1),
    ("Chapelle", 8, 12, 1.4, 1, None, 0),
    ("Sonneur", 8, 0, 0, 0, "sonneur", 1),
    ("Puits", 9, 4, 0.7, 0, None, 0),
    ("Avaleuse", 9, 0, 0, 0, "avaleuse", 0),
]


def poisson_int(x):
    n = int(x)
    return n + (1 if random.random() < x - n else 0)


def run_once():
    got = []        # (etape, source)
    pity = 0
    first_random_lv = None
    got.append(("Lisière (1,5 tour)", "quête : Arme de Veilleur"))
    for step, lv, normals, elites, named, boss, gambles in PATH:
        for _ in range(normals):
            if random.random() < ITEM_CHANCE and random.random() < RAR["normal"]:
                got.append((step, "monstre"))
                first_random_lv = first_random_lv or lv
        kinds = ["elite"] * poisson_int(elites) + ["boss"] * named
        for kind in kinds:
            n = 1 + (1 if random.random() < ELITE_SECOND else 0)
            for _ in range(n):
                pity += 1
                if random.random() < RAR[kind] or pity >= PITY:
                    got.append((step, "élite"))
                    pity = 0
                    first_random_lv = first_random_lv or lv
        if boss:
            for i in range(3):
                pity += 1
                if i == 0:       # premiere victoire : le 1er objet est legendaire
                    got.append((step, "boss (garanti)"))
                    pity = 0
                elif random.random() < RAR["boss"] or pity >= PITY:
                    got.append((step, "boss"))
                    pity = 0
                    first_random_lv = first_random_lv or lv
            if boss == "cerf" and random.random() < NAMED_CERF:
                got.append((step, "Amulette de brume"))
            if boss == "avaleuse":
                got.append((step, "coffre : Croc de l'Avaleuse"))
        for _ in range(gambles):
            if random.random() < RAR["gamble"]:
                got.append((step, "Colporteur"))
                pity = 0
    return got, first_random_lv


N = 20000
totals = {s[0]: [] for s in PATH}
first_lv = []
all_counts = []
for _ in range(N):
    got, flv = run_once()
    all_counts.append(len(got))
    acc = 0
    for step, *_ in PATH:
        acc += sum(1 for g in got if g[0] == step)
        totals[step].append(acc)
    if flv:
        first_lv.append(flv)

print("\n=== 2. Légendaires possédés (cumul, moyenne sur %d parties) ===" % N)
for step, *_ in PATH:
    v = totals[step]
    print("  après %-20s : %.1f (10 %% des parties : %d ou moins, 90 %% : %d ou moins)" % (
        step, statistics.mean(v), sorted(v)[N // 10], sorted(v)[9 * N // 10]))
print("  Premier légendaire au hasard (hors quête et boss garantis) avant la fin : %.0f %% des parties"
      % (100 * len(first_lv) / N))
if first_lv:
    for lv in sorted(set(first_lv)):
        print("     au niveau %d : %.0f %%" % (lv, 100 * first_lv.count(lv) / N))

# Farm : un tour de Lisiere au niveau 5+ (23 monstres, 2 elites), un tour de Marais (14 monstres, 3,4 elites)
for name, normals, elites, minutes in [("Lisière", 23, 2.0, 4), ("Marais", 14, 3.4, 5)]:
    p = normals * ITEM_CHANCE * RAR["normal"] + elites * (1 + ELITE_SECOND) * RAR["elite"]
    print("  Farm %s : %.2f légendaire par tour (%d min) -> un toutes les %.0f min" % (name, p, minutes, minutes / p))

# ---------------------------------------------------------------- 3. duree des boss avec legendaires
print("\n=== 3. Durée des boss : effet d'un légendaire par héros (aspects à valeur moyenne) ===")
# Degats par seconde par heros, niveau 5 contre le Cerf (equilibrage 0.11) ; Marais : x1,6 (niv 8-9, arme magique)
DPS = {"barbare": 38, "voleur": 55, "chasseur": 37, "archimage": 29, "pretre": 14, "templier": 11}
# Gain de degats sur un boss seul de l'aspect le plus offensif de chaque classe (calcul dans la spec, § 6)
BEST_BOSS_GAIN = {
    "barbare": 0.03,    # Ronde gelee / Vertige : boss ebranle (+10 %) 1,3 s toutes les 5 s, pour tout le groupe
    "voleur": 0.115,    # Eventail : 1,5 dague sur le boss, 32 % du 3e coup -> +21 % sur le coup de base (55 %)
    "chasseur": 0.06,   # Collet : 3 explosions a 55 % au lieu d'une (piege 10 % des degats) + Repli
    "archimage": 0.065, # Comete : trainee 2 s a 32 %/s, boss dedans la moitie du temps (boule 35 %)
    "pretre": 0.0,      # ses legendaires sont defensifs ou de PM
    "templier": 0.19,   # Ecu vagabond : 65 % du 3e coup sur le boss -> +27 % sur le coup de base (70 %)
}
GENERIC_BOSS = 0.04     # Coup de grace avec boss ebranle ou ralenti par le groupe, a defaut d'aspect de classe
for boss, hp, groups, mult in [("Grand Cerf (3 200 PV)", 3200, [("barbare", "pretre"), ("chasseur", "pretre"), ("archimage", "pretre"), ("voleur", "pretre"), ("templier", "pretre")], 1.0),
                               ("Sonneur (5 200 PV)", 5200, [("barbare", "pretre"), ("voleur", "pretre"), ("barbare", "pretre", "chasseur")], 1.55),
                               ("Avaleuse (8 500 PV)", 8500, [("barbare", "pretre"), ("barbare", "pretre", "chasseur"), ("archimage", "pretre", "templier")], 1.75)]:
    print(boss)
    for g in groups:
        base = sum(DPS[c] for c in g) * mult
        leg = sum(DPS[c] * (1 + max(BEST_BOSS_GAIN[c], GENERIC_BOSS)) for c in g) * mult
        print("  %-28s sans légendaire %3.0f s, avec %3.0f s (%+.0f %%)" % (" + ".join(g), hp / base, hp / leg, 100 * (base / leg - 1)))

# ---------------------------------------------------------------- 4. economie de l'impression
print("\n=== 4. Impression d'un aspect chez Aubin ===")
for ilvl in (3, 5, 7, 9):
    gold = 60 + 20 * ilvl
    print("  objet de niveau %d : %d or + 10 fragments (un légendaire démonté en rend 25)" % (ilvl, gold))
for ilvl in (5, 8):
    price = 90 * (1 + 0.12 * (ilvl - 1)) * (1 + 0.25 * 4) * 1.5
    print("  Hache légendaire niveau %d : valeur %d or, revente %d or" % (ilvl, price, price / 2))

# ---------------------------------------------------------------- 5. qualite des aspects
print("\n=== 5. Qualité d'un aspect tombé (0 = min, 100 = max) ===")
for ilvl in (2, 5, 7, 9):
    t = min(1, max(0, (ilvl - 1) / 9))
    qs = [min(1, 0.6 * random.random() + 0.4 * t) * 100 for _ in range(20000)]
    qs.sort()
    imp = 0.85 * qs[-1]
    print("  niveau d'objet %d : %d à %d (moyenne %d) ; boss +10" % (ilvl, qs[0], qs[-1], statistics.mean(qs)))
print("  Recueil : imprimé à 85 % de la meilleure qualité démontée (une qualité 100 donne 85).")

#!/usr/bin/env python3
"""Equilibrage du chapitre 1 complet (specs/chapitre1-equilibrage.md).

Lancer : python3 tools/sim_chapitre1.py
Rien ici n'est lu par le jeu : c'est le calcul qui justifie les chiffres de la spec.
Methode : specs/equilibrage-0.11.md (formule de Game.Damage, heros controle qui frappe 70 % du temps,
compagnon a 80 % d'un joueur). Le modele est d'abord recale sur les durees publiees en 0.11
(Cerf, Sonneur, Avaleuse), puis applique aux nouveaux monstres.
"""
import math
import random

random.seed(14)

# ---------------------------------------------------------------- formules du jeu
def xp_need(lv):                      # Game.XpNeed
    return round(25 * lv ** 1.6)

CUM = {1: 0}
for _lv in range(1, 20):
    CUM[_lv + 1] = CUM[_lv] + xp_need(_lv)

def level_of(xp):
    lv = 1
    while xp >= CUM[lv + 1]:
        lv += 1
    return lv + (xp - CUM[lv]) / (CUM[lv + 1] - CUM[lv])

def hit(atk, power, dfn):              # Game.Damage, sans le hasard 0,9-1,1
    return max(1.0, atk * power - 0.6 * dfn)

# ---------------------------------------------------------------- classes (Database.BuildClasses)
CLS = {
    #            hp  mp  atk def hpLv atkLv defLv crit  combo [(temps, puissance)]
    "barbare":  (130, 30, 13, 5, 16, 2.6, 1.0, 0.08, [(0.60, .6), (0.60, .6), (0.85, .95)]),
    "templier": (150, 40, 10, 8, 18, 2.0, 1.5, 0.05, [(0.65, .6), (0.65, .6), (0.90, .90)]),
    "voleur":   (95, 35, 14, 4, 11, 3.0, 0.8, 0.15, [(0.40, .6), (0.40, .6), (0.60, .90)]),
    "chasseur": (100, 40, 12, 4, 12, 2.6, 0.8, 0.10, [(0.90, .82)]),
    "pretre":   (90, 70, 9, 3, 10, 1.8, 0.7, 0.05, [(1.10, .85)]),
    "archimage": (80, 80, 13, 2, 9, 2.8, 0.6, 0.06, [(1.10, .85)]),
}
WEAPON = {"barbare": 6, "templier": 4, "voleur": 4, "chasseur": 5, "pretre": 3, "archimage": 5}
WEAPON_CRIT = {"voleur": 0.04, "chasseur": 0.02}
NAME = {"barbare": "Barbare", "templier": "Templier", "voleur": "Voleur", "chasseur": "Chasseur",
        "pretre": "Prêtre", "archimage": "Archimage"}

# Equipement suppose a chaque etape (niveau d'objet porte, part d'attaque tiree, armure legere/lourde).
# Cerf : arme de Bram (niveau 1) et cuir (0.11). Marais : arme magique niveau 7. Acte III : rare au niveau
# du heros - 1, armure un cran en retard (le butin a un temps de retard sur le niveau).
def gear(cls, lv, stage):
    w = WEAPON[cls]
    if stage == "cerf":
        return dict(atk=w, crit=WEAPON_CRIT.get(cls, 0), defe=6, hp=0)
    if stage == "marais":
        il = 7
        atk = w * (1 + 0.12 * (il - 1)) + 0.25 * (1 + 0.8 * il) * 1.2 + 1.0
        return dict(atk=atk, crit=WEAPON_CRIT.get(cls, 0) + 0.03, defe=8 * (1 + 0.12 * (il - 2)), hp=15)
    il = lv - 1                         # acte III
    atk = w * (1 + 0.12 * (il - 1)) + 0.58 * (1 + 0.8 * il)      # rare : 3,5 proprietes sur 6
    atk += 0.5 * (1 + 0.8 * il)                                  # gants, anneaux, amulette : une demi-propriete d'attaque
    arm_il = lv - 2
    defe = 8 * (1 + 0.12 * (arm_il - 1)) + 0.15 * 8 * (1 + 0.12 * (arm_il - 1)) + 3   # cuir + un peu de lourd + une propriete
    hp = 0.6 * (6 + 4 * il) * 0.6 + 10
    return dict(atk=atk, crit=WEAPON_CRIT.get(cls, 0) + 0.06, defe=defe, hp=hp)

def hero(cls, lv, stage):
    hp, mp, atk, dfn, hpLv, atkLv, defLv, crit, combo = CLS[cls]
    g = gear(cls, lv, stage)
    return dict(cls=cls, lv=lv, hp=hp + hpLv * (lv - 1) + g["hp"], atk=atk + atkLv * (lv - 1) + g["atk"],
                defe=dfn + defLv * (lv - 1) + g["defe"], crit=crit + g["crit"], combo=combo)

# ---------------------------------------------------------------- degats par seconde, temps plein
def raw_dps(h, D, sk_lv, solo_boss=True):
    """Degats par seconde d'un heros qui frappe tout le temps (competences des qu'elles sont pretes)."""
    A, c, cls = h["atk"], h["crit"], h["cls"]
    sb = 1 + 0.05 * (sk_lv - 1)                    # attaque de base et competences : +5 % par niveau
    p5 = sk_lv >= 5
    if cls == "voleur":
        c += 0.08 + 0.01 * (sk_lv - 1)             # passif Coups critiques
    cf = 1 + min(c, 1) * 0.8
    T = sum(t for t, _ in h["combo"])
    basic = sum(hit(A, p * sb, D) for _, p in h["combo"]) / T
    busy = 0.0                                     # part du temps prise par les competences
    sk = 0.0
    ult = 0.0
    if cls == "barbare":
        n = 4 if p5 else 3
        sk += n * hit(A, 0.84 * sb, D) / 5; busy += 0.9 / 5
        sk += hit(A, 0.8 * sb, D) / 5               # un Bond utile toutes les 5 s
        ult = 0.875 * 12 * basic / 75               # Colosse : +50 % degats, +25 % vitesse, 12 s / 75 s
    elif cls == "templier":
        sk += hit(A, 1.8 * sb, D) / 6; busy += 0.3 / 6
    elif cls == "voleur":
        sk += (hit(A, 2.2 * sb, D) + (hit(A, 0.6 * sb, D) if p5 else 0)) / 4; busy += 0.3 / 4
        sk += hit(A, 1.5 * sb, D) / 6 + (hit(A, 0.9 * sb, D) * 0.8) / 6   # Pas de l'ombre + coup suivant critique
        ult = 6 * hit(A, 1.2 * sb, D) * 1.8 / 70
    elif cls == "chasseur":
        sk += hit(A, 1.6 * sb, D) / 4 + hit(A, 1.6 * sb, D) / 10; busy += 0.6 / 10 + 0.3 / 4
        ult = hit(A, 9 * sb, D) / 70
    elif cls == "pretre":
        sk += hit(A, 1.6 * sb, D) / 5; busy += 0.3 / 5
    elif cls == "archimage":
        sk += hit(A, 1.8 * sb, D) / 4 + hit(A, 1.2 * sb, D) / 9; busy += 0.6 / 9 + 0.3 / 4
        ult = (hit(A, 10 * sb, D) + 0.5 * 4 * A) / 75
    return (basic * (1 - busy) + sk) * cf + ult

def party_mult(group, sk_lv):
    """Bonus de groupe moyens : Cri de guerre, Faiblesse exposee, Benediction."""
    sb = 1 + 0.05 * (sk_lv - 1)
    m = 1.0
    if "barbare" in group:
        m *= 1 + 0.25 * sb * 10 / 18
    if "chasseur" in group:
        m *= 1 + 0.30 * sb * 8 / 12
    if "pretre" in group:
        m *= 1 + 0.20 * sb * 15 / 20 * 0.8 * 0.75 + (0.10 * 15 / 20 if sk_lv >= 5 else 0)
    return m

U_LEAD, U_COMP = 0.70, 0.25        # heros controle : 70 % du temps a frapper. Compagnon : recale pour qu'un 3e heros
                                   # ajoute environ 55 % (0.11 : +50 % ; 0.7 : +68 %). L'IA lance moins que le calcul.
HEALER_BUSY = 0.75                 # un Pretre compagnon passe un quart de son temps a soigner

def group_dps(group, lv, stage, D, sk_lv, k=1.0):
    tot = 0.0
    for i, cls in enumerate(group):
        h = hero(cls, lv, stage)
        u = U_LEAD if i == 0 else U_COMP
        if cls == "pretre" and i > 0:
            u *= HEALER_BUSY
        tot += raw_dps(h, D, sk_lv) * u
    return tot * party_mult(group, sk_lv) * k

# ---------------------------------------------------------------- 1. recalage sur la 0.11
print("=== 1. Recalage du modèle sur les durées de la 0.11 ===")
REF = [  # (groupe, niveau, etape, defense du boss, niveau des competences, degats/s publies)
    (("barbare", "pretre"), 5, "cerf", 5, 1, 52),
    (("chasseur", "pretre"), 5, "cerf", 5, 1, 51),
    (("archimage", "pretre"), 5, "cerf", 5, 1, 43),
    (("voleur", "pretre"), 5, "cerf", 5, 1, 69),
    (("templier", "pretre"), 5, "cerf", 5, 1, 28),
    (("barbare", "pretre"), 8, "marais", 7, 4, 80),
    (("barbare", "pretre", "chasseur"), 8, "marais", 7, 4, 120),
    (("barbare", "pretre"), 9, "marais", 8, 4, 91),
    (("barbare", "pretre", "chasseur"), 9, "marais", 8, 4, 137),
]
ratios = []
for g, lv, st, D, sl, pub in REF:
    m = group_dps(g, lv, st, D, sl)
    ratios.append(pub / m)
# K est pris sur les repères du Marais (niveaux 8-9, arme magique, compétences niveau 4) : les plus proches de
# l'acte III. Au niveau 5, le modèle sous-estime de 7 à 25 % (équipement de départ) : sans effet ici.
K = sum(ratios[5:]) / len(ratios[5:])
BAND = 0.15                        # incertitude du modèle : durées données à +/- 15 %
print("  facteur de recalage K = %.2f (repères du Marais), incertitude +/- %d %%" % (K, 100 * BAND))
for (g, lv, st, D, sl, pub), r in zip(REF, ratios):
    print("  %-30s niv %d : publié %3d, modèle x K %3.0f" % (" + ".join(NAME[c] for c in g), lv, pub,
                                                          group_dps(g, lv, st, D, sl, K)))

# ---------------------------------------------------------------- 2. heros de reference
print("\n=== 2. Héros de référence (équipement supposé) ===")
for lv in (10, 11, 12):
    row = []
    for cls in CLS:
        h = hero(cls, lv, "III")
        row.append("%s %d PV, att %d, déf %d (-%d)" % (NAME[cls], h["hp"], h["atk"], h["defe"], 0.6 * h["defe"]))
    print("  niveau %d : %s" % (lv, " | ".join(row)))

# ---------------------------------------------------------------- 3. nouveaux monstres
MOBS = {
    # id: (nom, niveau, PV, attaque, defense, xp, or min, or max)
    "eteignoir": ("Éteignoir", 10, 120, 34, 2, 16, 2, 5),
    "armure_veille": ("Armure en veille", 10, 520, 40, 14, 70, 10, 18),
    "cirier": ("Cirier pâle", 11, 200, 38, 4, 40, 5, 11),
    "oeil_brume": ("Œil de brume", 11, 260, 46, 6, 45, 6, 12),
}
SPECIALS = {
    "eteignoir": [("morsure", 1.0)],
    "armure_veille": [("coup", 1.0), ("coup d'écu x1,6", 1.6)],
    "cirier": [("jet de cire", 1.0)],
    "oeil_brume": [("rayon", 1.0)],
}
print("\n=== 3. Nouveaux monstres : coups pour tuer, coups encaissés ===")
LV_FIGHT = {"eteignoir": 10.5, "armure_veille": 11, "cirier": 11, "oeil_brume": 11}
for mid, (nm, mlv, hp, atk, D, xp, g0, g1) in MOBS.items():
    lv = round(LV_FIGHT[mid])
    hits = []
    for cls in ("barbare", "voleur", "chasseur", "archimage", "pretre", "templier"):
        h = hero(cls, lv, "III")
        sb = 1 + 0.05 * 5
        T = sum(t for t, _ in h["combo"])
        avg = sum(hit(h["atk"], p * sb, D) for _, p in h["combo"]) / len(h["combo"])
        hits.append("%s %.1f" % (NAME[cls][:4], hp / avg))
    print("  %-17s %4d PV : coups de base pour tuer  %s" % (nm, hp, ", ".join(hits)))
    for name, mult in SPECIALS[mid]:
        out = []
        for cls in ("barbare", "templier", "pretre", "archimage"):
            h = hero(cls, lv, "III")
            d = hit(atk, mult, h["defe"])
            out.append("%s %d (%d %%, %.0f coups)" % (NAME[cls][:4], d, 100 * d / h["hp"], h["hp"] / d))
        print("      %-18s %s" % (name, " | ".join(out)))
# elites
print("  Élites (x3 PV, x1,5 attaque) :")
for nm, mid in (("Le Porte-Bannière", "armure_veille"), ("L'Œil-Sentinelle", "oeil_brume")):
    _, _, hp, atk, D, *_ = MOBS[mid]
    for grp in (("barbare", "pretre"), ("barbare", "pretre", "chasseur")):
        dps = group_dps(grp, 11, "III", D, 6, K)
        extra = 1.0
        if mid == "armure_veille":
            extra = 1 + 3 * 3 * 0.5 / (3 * hp / dps)     # carapace : 3 fois 3 s a -50 %
        tt = 3 * hp / dps * extra
        if mid == "oeil_brume":
            tt += 2 * hp / dps                       # Bouclier : les 2 Œils de sa meute d'abord
        print("    %-18s %4d PV, att %.0f : %-28s %.0f s (meute entière)" % (nm, 3 * hp, 1.5 * atk, " + ".join(NAME[c] for c in grp), tt))

# Monstres du Marais au niveau 10 : pourquoi on ne les reprend pas pour la nuit
print("  Marais au niveau 10 (coup ordinaire) :")
for nm, atk in (("Échassier pâle", 22), ("Lanternier noyé", 19), ("Tourbier", 28)):
    out = []
    for cls in ("barbare", "pretre"):
        h = hero(cls, 10, "III")
        out.append("%s %d" % (NAME[cls], hit(atk, 1, h["defe"])))
    print("    %-16s %s" % (nm, ", ".join(out)))

# ---------------------------------------------------------------- 4. boss
GROUPS2 = [("barbare", "pretre"), ("chasseur", "pretre"), ("archimage", "pretre"), ("voleur", "pretre"),
           ("templier", "pretre")]
GROUPS3 = [("barbare", "pretre", "chasseur"), ("archimage", "pretre", "templier"), ("voleur", "pretre", "barbare"),
           ("templier", "pretre", "voleur")]

PASSEUR_HP, PASSEUR_DEF = 9000, 9
ANCEL_HP, ANCEL_DEF = 21000, 11
BRASIER = 0.15                     # degats subis en plus par brasier allume
MOUCHE_P1, MOUCHE_P2 = 10.0, 8.0   # un brasier eteint toutes les 10 s (phase 1), 8 s (phase 2)
RELIGHT_DELAY, RELIGHT_COST = 4.0, 1.0   # joueur attentif : rallume 4 s apres, en perdant 1 s de frappe
RESIST_AT, RESIST_TIME = 0.25, 100.0     # « Ancel résiste » : sous 25 % des PV, ou au bout de 100 s de combat

def passeur_time(group, lv, sk=6):
    dps = group_dps(group, lv, "III", PASSEUR_DEF, sk, K)
    t = PASSEUR_HP / dps
    dps_e = group_dps(group, lv, "III", MOBS["eteignoir"][4], sk, K)
    t += 2 * 3 * MOBS["eteignoir"][2] / dps_e      # 2 vagues de 3 Eteignoirs (50 % et 25 %)
    return t, dps

def ancel_time(group, lv, mode, sk=6):
    """mode : 'attentif' (rallume les brasiers) ou 'distrait' (ne les rallume jamais)."""
    base = group_dps(group, lv, "III", ANCEL_DEF, sk, K)
    lead = hero(group[0], lv, "III")
    lead_share = raw_dps(lead, ANCEL_DEF, sk) * U_LEAD * party_mult(group, sk) * K / base
    hp, t, dt = ANCEL_HP, 0.0, 0.25
    lit, last_snuff, armors_done = 4.0, 0.0, False
    resist = False
    while hp > 0:
        frac = hp / ANCEL_HP
        if not resist and (frac <= RESIST_AT or t >= RESIST_TIME):
            resist, lit = True, 4.0                 # les 4 brasiers se rallument, plus de mouchage
        if resist:
            dps = base * (1 + BRASIER * 4) * (1 + 0.10 * 2 / 12)     # 1 attaque sur 3 annulee : 2 s ebranle
        else:
            every = MOUCHE_P1 if frac > 0.60 else MOUCHE_P2
            if t - last_snuff >= every:
                last_snuff = t
                lit = max(0.0, lit - 1)
            if mode == "attentif":
                lit_avg = 4 - RELIGHT_DELAY / every
                dps = base * (1 + BRASIER * lit_avg) * (1 - lead_share * RELIGHT_COST / every)
            else:
                dps = base * (1 + BRASIER * lit)
            if frac <= 0.60 and not armors_done:
                # Armures appelees en phase 2 : environ une et demie a abattre
                armors_done = True
                t += 1.5 * MOBS["armure_veille"][2] / group_dps(group, lv, "III", MOBS["armure_veille"][4], sk, K)
        hp -= dps * dt
        t += dt
    return t, base

def band(t):
    return "%3.0f s (%3.0f-%3.0f)" % (t, t * (1 - BAND), t * (1 + BAND))

print("\n=== 4. Boss ===")
print("Le Passeur noyé (%d PV, déf %d, + 2 vagues de 3 Éteignoirs), héros niveau 10 puis 11, compétences niveau 6 :" % (PASSEUR_HP, PASSEUR_DEF))
for grp in GROUPS2 + GROUPS3:
    a, d = passeur_time(grp, 10)
    b, _ = passeur_time(grp, 11)
    print("  %-34s %3.0f dégâts/s  niv 10 : %s   niv 11 : %s" % (" + ".join(NAME[c] for c in grp), d, band(a), band(b)))
print("Ancel (%d PV, déf %d, brasiers +%d %% chacun), héros niveau 12, compétences niveau 6 :" % (ANCEL_HP, ANCEL_DEF, 100 * BRASIER))
for grp in GROUPS2 + GROUPS3:
    a, d = ancel_time(grp, 12, "attentif")
    b, _ = ancel_time(grp, 12, "distrait")
    print("  %-34s %3.0f dégâts/s  attentif %s   distrait %s" % (" + ".join(NAME[c] for c in grp), d, band(a), band(b)))
# Comparaison : les boss de la 0.11 avec le meme modele
print("Repère, même modèle : Avaleuse (8 500 PV, déf 8) niveau 9, Barbare + Prêtre %.0f s, + Chasseur %.0f s" % (
    8500 / group_dps(("barbare", "pretre"), 9, "marais", 8, 4, K), 8500 / group_dps(("barbare", "pretre", "chasseur"), 9, "marais", 8, 4, K)))

# Coups des boss sur les heros
print("Coups des boss :")
BOSSHITS = [("Passeur", 10, 42, [("gaffe x1,4", 1.4), ("barque x1,8", 1.8), ("pluie x1,0", 1.0), ("coup de base", 1.0)]),
            ("Ancel", 12, 46, [("fléau x1,5", 1.5), ("course x1,8", 1.8), ("jaillissement x1,9", 1.9), ("pluie de cire x1,0", 1.0)])]
for nm, lv, atk, atks in BOSSHITS:
    for an, mult in atks:
        out = []
        for cls in ("barbare", "templier", "pretre", "archimage"):
            h = hero(cls, lv, "III")
            d = hit(atk, mult, h["defe"])
            out.append("%s %d (%d %%)" % (NAME[cls][:4], d, 100 * d / h["hp"]))
        print("  %-8s %-20s %s" % (nm, an, " | ".join(out)))
# Soin du Pretre niveau 12 (Soin 1,6 x attaque, competence niveau 6)
hp_ = hero("pretre", 12, "III")
print("  Soin du Prêtre niveau 12 : %d PV toutes les 5 s ; grande potion 150 PV" % (hp_["atk"] * 1.6 * 1.25))

# ---------------------------------------------------------------- 5. XP et niveaux
print("\n=== 5. XP et niveaux le long du chapitre ===")
PATH = [  # (moment, XP gagnee)
    ("Lisière 1,5 tour + 4 quêtes", 550),
    ("Grand Cerf + sa quête", 370),
    ("Lison (lanterne de papier)", 40),
    ("Retraversée de la Lisière (0.14)", 110),
    ("Marais + Les balises éteintes", 693),
    ("Chapelle + Sonneur", 632),
    ("Puits + Gaël", 225),
    ("Avaleuse", 450),
    ("Ce que boit la brume + Cœurs de tourbe", 400 + 100),
    ("Nuit : 3 meutes (10 Éteignoirs, 3 Ciriers)", 10 * 16 + 3 * 40 + 0.34 * 3 * 2 * 25),
    ("Nuit : Passeur + La nuit bleue", 420 + 200),
    ("Galerie : 6 meutes, 2 élites nommées", None),
    ("Du fer de Veilleur + L'œil dans la pierre", 150 + 150),
    ("Antichambre + Ancel", 4 * 16 + 800),
    ("L'œil s'ouvre + Journal d'Ancel + Rallumer la Veille", 450 + 200 + 300),
]
gal = (2 + 2) * 70 + 3 * 70 * 1 + 3 * 40 + 2 * 45 + 2 * 45 + 3 * 45 + 5 * 16
# Armures : meute 1 (2) + meute du Porte-Bannière (2 + lui x3) ; Œils : meute 3 (2) + meute de la Sentinelle (2 + elle x3)
gal = 2 * 70 + (2 * 70 + 3 * 70) + 3 * 40 + 2 * 45 + (2 * 45 + 3 * 45) + 5 * 16
gal += 0.34 * 4 * 2 * 45          # elites tirees au hasard sur les 4 autres meutes (x3 = +2 parts)
acc = 0
for name, xp in PATH:
    if xp is None:
        xp = gal
    acc += xp
    print("  %-52s +%4d  cumul %5d  niveau %.1f" % (name, xp, acc, level_of(acc)))
print("  Seuils : niv 10 à %d, 11 à %d, 12 à %d, 13 à %d, 14 à %d" % (CUM[10], CUM[11], CUM[12], CUM[13], CUM[14]))

# ---------------------------------------------------------------- 6. or et prix
print("\n=== 6. Or de l'acte III ===")
def mob_gold(mid, n, elite=False):
    _, _, _, _, _, _, g0, g1 = MOBS[mid]
    avg = (g0 + g1) / 2
    return n * avg * (3 if elite else 0.6 * 1.65)
night = mob_gold("eteignoir", 10) + mob_gold("cirier", 3) + 140 + 100
galg = (mob_gold("armure_veille", 4) + mob_gold("armure_veille", 1, True) + mob_gold("cirier", 3)
        + mob_gold("oeil_brume", 4) + mob_gold("oeil_brume", 1, True) + mob_gold("eteignoir", 5))
print("  Nuit : %.0f or (monstres + Passeur 120-160 + quête 100)" % night)
print("  Galerie : %.0f or (monstres) + coffre 120 + quêtes 80 + 60" % galg)
# objets : 7 % par monstre ordinaire, elites 1,35, boss 3 ; valeur moyenne au niveau 11
val11 = 85 * (1 + 0.12 * 10) * (1 + 0.25 * 2.2)
print("  Équipement : un objet de niveau 11 vaut environ %.0f or, se revend %.0f (non identifié : %.0f)" % (
    val11, val11 / 2, val11 / 2 * 0.35))
items3 = (13 + 17 + 4) * 0.07 + 4 * 1.35 + 3 + 3
print("  Objets sur l'acte III : environ %.1f, soit environ %.0f or à la revente" % (items3, items3 * val11 / 2 * 0.8))
up = [40, 80, 140, 220, 320]
print("  Amélioration d'un objet de niveau 11 : %s or (total %d)" % (
    ", ".join(str(round(u * (1 + 0.08 * 11))) for u in up), sum(round(u * (1 + 0.08 * 11)) for u in up)))
print("  Impression niveau 11 : %d or + 10 fragments ; sac du Colporteur niveau 11 : %d à %d or" % (
    60 + 20 * 11, 120 + 12 * 11, (120 + 12 * 11) * 1.3))

# ---------------------------------------------------------------- 7. butin de quete et legendaires propres
print("\n=== 7. Chances ===")
def p_at_least(k, n, p):
    return sum(math.comb(n, i) * p ** i * (1 - p) ** (n - i) for i in range(k, n + 1))
print("  Cœurs de tourbe : 3 sur 4 tourbiers à 75 %% : %.0f %% ; sur 5 : %.0f %%" % (
    100 * p_at_least(3, 4, 0.75), 100 * p_at_least(3, 5, 0.75)))
print("  Fers de veille : 3 sur 5 armures à 75 %% : %.0f %% (4 à 60 %% : %.0f %%)" % (
    100 * p_at_least(3, 5, 0.75), 100 * p_at_least(4, 5, 0.60)))
print("  Éclats de sceau : Sentinelle 1 sûr + 2 sur 4 Œils à 60 %% : %.0f %% (à 40 %% : %.0f %%)" % (
    100 * p_at_least(2, 4, 0.6), 100 * p_at_least(2, 4, 0.4)))
for nm, ch, tries_min in (("Grand Cerf (0.14)", 0.12, 2.8), ("Passeur", 0.15, 3.0), ("Ancel", 0.18, 4.0)):
    # 1re victoire : le legendaire garanti est le legendaire propre 1 fois sur 4 ; ensuite « ch » par victoire ;
    # garde : au plus 7 victoires sans lui, la 8e le donne (proposition).
    N = 40000
    tot, worst = 0, 0
    for _ in range(N):
        n = 1
        if random.random() < 0.25 + 0.75 * ch:
            tot += n
            continue
        while True:
            n += 1
            if random.random() < ch or n >= 8:
                break
        tot += n
        worst = max(worst, n)
    print("  %-18s %2d %% par victoire : %.1f victoires en moyenne (environ %.0f min), jamais plus de 8 avec la garde" % (
        nm, 100 * ch, tot / N, tot / N * tries_min))

# ---------------------------------------------------------------- 8. aspects inedits
print("\n=== 8. Lanterne sourde à 120 %% contre Ancel (déf %d), héros niveau 12 ===" % ANCEL_DEF)
for cls in ("barbare", "voleur", "archimage", "templier", "pretre"):
    h = hero(cls, 12, "III")
    raw = raw_dps(h, ANCEL_DEF, 6)
    onde = hit(h["atk"], 1.2, ANCEL_DEF) * (1 + h["crit"] * 0.8) / 6
    print("  %-9s onde %3.0f dégâts toutes les 6 s : +%.1f dégâts/s, %+.0f %% pour lui ; ébranlé 2 s sur 6 : +3 %% pour le groupe"
          % (NAME[cls], hit(h["atk"], 1.2, ANCEL_DEF), onde, 100 * onde / raw))
for cls in ("pretre", "barbare"):
    h = hero(cls, 12, "III")
    print("  Dernier passage à 40 %% : %s niveau 12 relevé à %d PV" % (NAME[cls], 0.4 * h["hp"]))

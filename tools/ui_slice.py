"""Découpe les planches d'interface générées (bêta 0.8) en images séparées pour Unity.
Usage : python3 tools/ui_slice.py <dossier des planches> <dossier Assets/Resources>"""
import sys, os
from PIL import Image

SRC, DST = sys.argv[1], sys.argv[2]
SK1 = "taille tourbillon cri_guerre rage bond colosse esquive coup_ecu coup_justice provocation priere_lumiere rempart_lumiere lames_jumelles double_frappe pas_ombre coups_critiques".split()
SK2 = "mille_entailles carreau tir_perforant faiblesse piege tir_lanterne trait_lumineux soin benediction lumiere_sacree aube etincelle boule_feu pluie_givre bouclier_mana chute_etoile".split()
OBJ = "potion_soin potion_mana arme_fer arme_veilleur armure_cuir armure_ecailles chapeau embleme capuche_cuir casque_fer gants_cuir gantelets_fer bottes_cuir bottes_ferrees amulette_brume parchemin_portail".split()
KIT = "case case_or case_bleue socle_rond onglet onglet_actif bouton bouton_actif barre_vie barre_xp fermer separateur info cadenas piece cadre_portrait".split()
SIL = "sil_tete sil_torse sil_mains sil_pieds sil_arme sil_bijou portail portail_ferme parchemin_portail".split()

def cells(im, n):
    w, h = im.size
    cw, ch = w // n, h // n
    for r in range(n):
        for c in range(n):
            yield im.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch))

def trim(im, pad=6):
    bb = im.split()[3].point(lambda a: 255 if a > 12 else 0).getbbox()
    if not bb: return im
    l, t, r, b = bb
    return im.crop((max(0, l - pad), max(0, t - pad), min(im.width, r + pad), min(im.height, b + pad)))

def square(im, size):
    s = max(im.size)
    out = Image.new("RGBA", (s, s), (0, 0, 0, 0))
    out.paste(im, ((s - im.width) // 2, (s - im.height) // 2))
    return out.resize((size, size), Image.LANCZOS)

def save(im, rel):
    p = os.path.join(DST, rel + ".png")
    os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(p)

def load(name):
    return Image.open(os.path.join(SRC, name)).convert("RGBA")

for sheet, names in (("icones_competences_1.png", SK1), ("icones_competences_2.png", SK2)):
    for cell, n in zip(cells(load(sheet), 4), names):
        k = cell.width // 64
        save(cell.crop((k, k, cell.width - k, cell.height - k)).resize((256, 256), Image.LANCZOS), "Icons/comp_" + n)

for cell, n in zip(cells(load("icones_objets.png"), 4), OBJ):
    save(square(trim(cell), 256), "Icons/obj_" + n)

for cell, n in zip(cells(load("ui_kit.png"), 4), KIT):
    t = trim(cell, 4)
    save(t.resize((max(1, t.width // 2), max(1, t.height // 2)), Image.LANCZOS), "UI/" + n)

for cell, n in zip(cells(load("ui_silhouettes.png"), 3), SIL):
    save(square(trim(cell), 384 if n.startswith("portail") else 256), "UI/" + n)

cadre = trim(load("ui_cadre.png"), 0)
scale = 1008 / cadre.width
cadre = cadre.resize((1008, round(cadre.height * scale)), Image.LANCZOS)
save(cadre, "UI/cadre")
# Marges de 9 tranches (gauche haut droite bas) : elles englobent les lanternes des coins.
with open(os.path.join(DST, "UI", "cadre_marges.txt"), "w") as f:
    f.write("%d %d %d %d\n" % (round(165), round(150), round(165), round(150)))
print("ok", cadre.size)

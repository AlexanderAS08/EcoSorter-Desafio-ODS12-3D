"""Genera los sprites de objetos de basura (32x32), bomba y explosión."""
import os, math
from pixlib import *

ROOT = os.environ.get("ASSETS", "/home/claude/EcoSorter_ODS12/Assets")
ITEMS = os.path.join(ROOT, "Sprites/Items")
FX = os.path.join(ROOT, "Sprites/FX")
os.makedirs(ITEMS, exist_ok=True)
os.makedirs(FX, exist_ok=True)


def new():
    return Canvas(32, 32)


def fin(cv, name, folder=ITEMS):
    cv.outline()
    cv.save(os.path.join(folder, name + ".png"))


# ======================= PLÁSTICO =======================
def botella_pet():
    c = new()
    c.rect(13, 1, 18, 3, B3)            # tapa
    c.hline(13, 18, 1, B2)
    c.rect(14, 4, 17, 6, B1)            # cuello
    c.hline(13, 18, 5, B2)              # anillo
    c.poly([(14, 7), (17, 7), (21, 11), (10, 11)], B1)  # hombros
    c.rect(10, 11, 21, 28, B1)          # cuerpo
    c.rect(10, 28, 21, 29, B2)
    for x in (11, 14, 17, 20):          # base pétalo
        c.px(x, 29, B1)
    c.rect(10, 15, 21, 21, R1)          # etiqueta
    c.hline(10, 21, 15, R2); c.hline(10, 21, 21, R2)
    for x in range(10, 22):             # ola blanca
        y = 18 + (1 if (x // 2) % 2 else 0)
        c.px(x, y, W1)
    c.vline(11, 8 + 3, 14, W1); c.vline(11, 22, 27, W1)  # brillo
    c.vline(20, 11, 14, B2); c.vline(21, 11, 14, B2)
    c.vline(20, 22, 28, B2); c.vline(21, 22, 28, B2)
    c.hline(11, 20, 24, B2)
    fin(c, "item_plastico_botella_pet")


def vaso_plastico():
    c = new()
    c.line([(20, 0), (18, 9)], R1, 2)   # sorbete
    c.px(20, 1, W1); c.px(19, 4, W1); c.px(19, 7, W1)
    c.poly([(7, 8), (24, 8), (21, 29), (10, 29)], W1)
    c.hline(7, 24, 8, W2); c.hline(7, 24, 9, W2)   # borde
    for y in range(12, 15):                        # franja azul
        c.hline(7 + (y - 8) * 3 // 21, 24 - (y - 8) * 3 // 21, y, B2)
    for y in range(17, 19):
        c.hline(8, 23, y, B1)
    shade_side(c, 6, 25, 10, 29, W1, W2)
    c.vline(10, 11, 27, (255, 255, 255))
    c.hline(10, 21, 29, W3)
    fin(c, "item_plastico_vaso")


def bolsa():
    c = new()
    # asas
    c.rect(8, 3, 13, 12, W2); c.rect(10, 5, 11, 12, (0, 0, 0, 0))
    c.rect(18, 3, 23, 12, W2); c.rect(20, 5, 21, 12, (0, 0, 0, 0))
    c.poly([(6, 11), (25, 11), (27, 26), (24, 29), (7, 29), (4, 26)], W1)
    # arrugas
    c.line([(9, 15), (13, 23)], W3); c.line([(20, 14), (17, 25)], W3)
    c.line([(14, 13), (15, 18)], W2); c.line([(23, 18), (24, 26)], W2)
    c.hline(7, 24, 28, W2); c.hline(8, 23, 29, W3)
    # logo verde
    c.circle(16, 20, 3, E2); c.circle(16, 20, 1, W1)
    fin(c, "item_plastico_bolsa")


def tapa_plastica():
    c = new()
    c.rect(8, 13, 23, 24, B2)            # lateral
    for x in range(9, 23, 2):
        c.vline(x, 15, 23, B3)
    c.hline(8, 23, 24, B4)
    c.ellipse(8, 9, 23, 17, B1)          # cara superior
    c.ellipse(11, 11, 20, 15, (178, 224, 240))
    c.px(12, 12, W1); c.px(13, 12, W1)
    fin(c, "item_plastico_tapa")


# ======================= ORGÁNICOS =======================
def platano():
    c = new()
    c.poly([(12, 12), (9, 18), (5, 26), (8, 28), (12, 21), (14, 16)], Y2)   # gajo izq
    c.poly([(19, 12), (22, 18), (26, 26), (23, 28), (19, 21), (17, 16)], Y2)  # gajo der
    c.poly([(14, 16), (17, 16), (17, 28), (15, 29), (14, 28)], Y2)          # gajo centro
    c.ellipse(12, 7, 19, 19, Y1)          # centro
    c.line([(8, 25), (12, 18)], CREAM); c.line([(23, 25), (19, 18)], CREAM)
    c.vline(15, 19, 27, CREAM)
    c.rect(15, 3, 16, 7, N3); c.px(15, 2, N4)
    for (x, y) in [(13, 10), (18, 13), (7, 25), (24, 24), (16, 26), (11, 20)]:
        c.px(x, y, N2)
    c.vline(18, 9, 15, Y3)
    fin(c, "item_organico_cascara_platano")


def manzana():
    c = new()
    c.ellipse(9, 6, 22, 13, R1)          # parte de arriba
    c.ellipse(10, 21, 21, 28, R2)        # parte de abajo
    c.rect(12, 11, 19, 23, CREAM)         # pulpa
    c.vline(12, 11, 23, P1); c.vline(19, 11, 23, P1)
    c.hline(11, 20, 10, CREAM); c.hline(11, 20, 24, CREAM)
    c.px(15, 15, N4); c.px(16, 17, N4); c.px(15, 19, N4)
    c.rect(15, 2, 16, 6, N3)
    c.poly([(17, 3), (22, 1), (21, 4)], E2)
    c.px(11, 7, (255, 170, 150)); c.px(12, 7, (255, 170, 150))
    c.hline(11, 20, 28, R3)
    fin(c, "item_organico_manzana")


def hueso():
    c = new()
    c.line([(12, 19), (23, 8)], W1, 3)
    c.circle(24, 6, 2, W1); c.circle(26, 9, 2, W1)
    c.line([(13, 20), (23, 10)], W2)
    c.ellipse(4, 15, 17, 28, N1)
    c.ellipse(5, 16, 12, 22, O1)
    c.ellipse(9, 21, 16, 27, N2)
    c.px(7, 18, Y1)
    fin(c, "item_organico_hueso_pollo")


def hojas():
    c = new()
    c.poly([(3, 24), (7, 14), (15, 8), (19, 6), (17, 14), (10, 22)], E2)
    c.line([(4, 24), (18, 7)], E3)
    c.line([(9, 17), (8, 13)], E3); c.line([(12, 14), (14, 18)], E3)
    c.poly([(12, 28), (15, 19), (22, 13), (28, 11), (27, 18), (20, 26)], O1)
    c.line([(12, 29), (27, 12)], O2)
    c.line([(18, 21), (17, 17)], O2); c.line([(21, 18), (24, 20)], O2)
    c.px(2, 25, N3); c.px(11, 29, N3)
    fin(c, "item_organico_hojas")


# ======================= METALES =======================
def lata_atun():
    c = new()
    c.rect(4, 12, 27, 25, G2)
    c.rect(4, 15, 27, 22, B2)            # etiqueta
    c.hline(4, 27, 15, B3); c.hline(4, 27, 22, B3)
    c.ellipse(11, 16, 19, 21, Y1)        # pescado
    c.poly([(19, 18), (22, 16), (22, 21)], Y1)
    c.px(13, 18, OUT)
    c.ellipse(4, 8, 27, 15, G1)          # tapa
    c.ellipse(7, 9, 24, 14, (214, 220, 224))
    c.rect(13, 10, 18, 12, G2)           # anilla
    c.rect(14, 11, 17, 11, (214, 220, 224))
    c.hline(5, 26, 25, G3)
    c.vline(5, 15, 24, G1); c.vline(26, 13, 24, G3)
    fin(c, "item_metal_lata_atun")


def lata_gaseosa():
    c = new()
    c.rect(10, 5, 21, 28, R2)
    c.poly([(10, 13), (21, 9), (21, 13), (10, 17)], W1)   # franja
    c.poly([(10, 20), (21, 16), (21, 18), (10, 22)], Y1)
    c.vline(11, 6, 27, R1); c.vline(20, 6, 27, R3); c.vline(21, 6, 27, R3)
    c.rect(11, 2, 20, 4, G1)             # tapa
    c.hline(10, 21, 4, G2)
    c.rect(13, 2, 16, 3, G3)             # anilla
    c.rect(11, 28, 20, 29, G2)
    c.hline(12, 19, 29, G3)
    fin(c, "item_metal_lata_gaseosa")


def tornillo():
    c = new()
    # dibujado horizontal y luego rotado
    c.ellipse(3, 11, 11, 20, G1)          # cabeza
    c.rect(6, 12, 8, 19, G2)
    c.rect(7, 13, 7, 18, G4)             # ranura
    c.rect(11, 13, 25, 18, G2)           # cuerpo
    for x in range(12, 26, 3):
        c.line([(x, 13), (x + 1, 18)], G3)
    c.poly([(26, 13), (30, 15), (30, 16), (26, 18)], G2)
    c.hline(12, 25, 13, G1)
    c.rotate(-35)
    fin(c, "item_metal_tornillo")


def chapita():
    c = new()
    for i in range(16):                  # borde dentado
        a = i * math.tau / 16
        x, y = 16 + math.cos(a) * 12, 16 + math.sin(a) * 12
        c.circle(round(x), round(y), 1, G2)
    c.circle(16, 16, 11, G2)
    c.circle(16, 16, 9, G1)
    c.circle(16, 16, 6, R2)
    c.circle(16, 16, 4, Y1)
    c.px(12, 10, W1); c.px(11, 11, W1); c.px(13, 9, W1)
    fin(c, "item_metal_tapa_metalica")


# ======================= NO APROVECHABLES =======================
def panal():
    c = new()
    c.poly([(5, 11), (26, 11), (24, 19), (19, 27), (12, 27), (7, 19)], W1)
    c.rect(5, 8, 26, 11, B1)             # cintura
    c.rect(4, 8, 7, 12, B2); c.rect(24, 8, 27, 12, B2)   # cintas
    c.line([(8, 20), (12, 26)], W2); c.line([(23, 20), (19, 26)], W2)
    c.line([(12, 14), (19, 14)], W2)
    c.ellipse(13, 18, 18, 23, (226, 214, 150))  # mancha
    c.px(10, 15, E1); c.px(21, 16, E1); c.px(16, 13, B1)
    fin(c, "item_noaprov_panal")


def colilla():
    c = new()
    c.rect(3, 13, 11, 18, O1)            # filtro
    for (x, y) in [(4, 14), (6, 16), (8, 14), (10, 17), (5, 17), (9, 15)]:
        c.px(x, y, O2)
    c.rect(12, 13, 12, 18, Y2)
    c.rect(13, 13, 24, 18, W1)           # papel
    c.hline(13, 24, 18, W2)
    c.rect(25, 13, 27, 18, G3)           # ceniza
    c.px(28, 14, G4); c.px(28, 16, G4); c.px(26, 13, G4); c.px(27, 17, G4)
    c.px(25, 15, R1)
    c.rotate(25)
    fin(c, "item_noaprov_colilla")


def envoltorio():
    c = new()
    pts = [(6, 9), (8, 6), (10, 9), (12, 6), (14, 9), (16, 6), (18, 9), (20, 6), (22, 9), (24, 6), (26, 9),
           (25, 16), (27, 23), (24, 27), (19, 25), (14, 28), (8, 26), (5, 20)]
    c.poly(pts, Y2)
    c.poly([(7, 13), (25, 13), (24, 19), (8, 20)], R1)
    c.line([(9, 10), (13, 25)], Y3); c.line([(20, 10), (22, 24)], Y3)
    c.line([(14, 15), (18, 18)], R2)
    c.px(11, 15, W1); c.px(12, 15, W1); c.px(21, 14, W1)
    c.ellipse(15, 21, 19, 24, N2); c.ellipse(7, 16, 9, 18, N2); c.px(23, 22, N3)
    fin(c, "item_noaprov_envoltorio_sucio")


def espejo():
    c = new()
    c.rect(7, 3, 24, 28, N2)
    c.rect(8, 4, 23, 27, N1)
    c.rect(9, 5, 22, 26, B1)
    c.line([(10, 12), (15, 7)], W1); c.line([(10, 15), (18, 7)], W1)
    cx, cy = 17, 15
    for (x, y) in [(9, 9), (22, 7), (11, 25), (22, 22), (14, 26), (22, 14)]:
        c.line([(cx, cy), (x, y)], G4)
    c.poly([(17, 15), (22, 18), (22, 24), (19, 22)], B4)   # trozo faltante
    c.vline(24, 4, 28, N3); c.hline(8, 24, 28, N3)
    fin(c, "item_noaprov_espejo_roto")


# ======================= BOMBA =======================
def bomba():
    for frame in range(2):
        c = new()
        body = (52, 52, 66) if frame == 0 else R2
        hl = G3 if frame == 0 else R1
        c.circle(15, 18, 11, body)
        c.circle(12, 15, 3, hl)
        c.px(11, 13, W1 if frame else G2)
        c.rect(19, 5, 24, 10, G3)
        c.hline(19, 24, 5, G2)
        c.line([(22, 5), (24, 2), (27, 2)], N1)
        if frame == 0:
            c.circle(28, 2, 1, Y1); c.px(28, 2, W1)
        else:
            for (x, y) in [(28, 0), (30, 2), (28, 4), (26, 2), (29, 1)]:
                c.px(x, y, O1)
            c.px(28, 2, Y1)
        # calavera pequeña
        skull = W1 if frame == 0 else Y1
        c.rect(13, 19, 18, 22, skull); c.rect(14, 23, 17, 24, skull)
        c.px(14, 20, body); c.px(17, 20, body)
        fin(c, f"bomb_{frame}", ITEMS)


def explosion():
    seq = [(5, 0.0), (10, 0.0), (15, 0.0), (19, 0.0), (21, 0.35), (21, 0.55), (20, 0.72), (18, 0.88)]
    for i, (r, holes) in enumerate(seq):
        c = Canvas(48, 48)
        smoke = i >= 4
        for y in range(48):
            for x in range(48):
                dx, dy = x - 24 + 0.5, y - 24 + 0.5
                wob = 1.5 * math.sin(math.atan2(dy, dx) * 7 + i)
                d = math.hypot(dx, dy) + wob
                if d > r:
                    continue
                n = hash01(x // 2, y // 2, i)
                if n < holes and d > r * 0.25:
                    continue
                t = d / r
                if not smoke:
                    col = W1 if t < 0.3 else Y1 if t < 0.55 else O1 if t < 0.8 else R1
                else:
                    col = G1 if t < 0.4 else G2 if t < 0.75 else G3
                    if i == 4 and t < 0.3:
                        col = O1
                c.px(x, y, col)
        c.outline((54, 34, 40) if not smoke else G4)
        c.save(os.path.join(FX, f"explosion_{i}.png"))


if __name__ == "__main__":
    for f in [botella_pet, vaso_plastico, bolsa, tapa_plastica, platano, manzana, hueso, hojas,
              lata_atun, lata_gaseosa, tornillo, chapita, panal, colilla, envoltorio, espejo, bomba, explosion]:
        f()
    print("items ok")

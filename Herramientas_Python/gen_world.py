"""Genera tachos, cinta, UI, corazones, partículas, logo y fondo del parque."""
import os, math
from pixlib import *

ROOT = os.environ.get("ASSETS", "/home/claude/EcoSorter_ODS12/Assets")
D = {k: os.path.join(ROOT, "Sprites", k) for k in ("Bins", "Belt", "UI", "FX", "Background")}
for p in D.values():
    os.makedirs(p, exist_ok=True)


# ============================ TACHOS ============================
BIN_COLORS = {
    "blanco":   ((238, 238, 230), (204, 204, 198), (160, 160, 158)),
    "marron":   ((156, 104, 66), (122, 80, 52), (90, 58, 40)),
    "amarillo": ((246, 206, 68), (218, 168, 46), (172, 126, 38)),
    "negro":    ((80, 80, 90), (58, 58, 68), (40, 40, 50)),
}


def icon(c, kind, cx, cy):
    """Pictograma dentro del círculo del tacho."""
    if kind == "blanco":      # botella
        c.rect(cx - 1, cy - 6, cx + 1, cy - 5, B3)
        c.rect(cx - 2, cy - 4, cx + 2, cy + 5, B2)
        c.vline(cx - 1, cy - 3, cy + 4, B1)
    elif kind == "marron":    # hoja
        c.poly([(cx - 5, cy + 5), (cx - 4, cy - 1), (cx + 1, cy - 5), (cx + 5, cy - 6), (cx + 4, cy), (cx - 1, cy + 4)], E2)
        c.line([(cx - 5, cy + 5), (cx + 4, cy - 5)], E4)
    elif kind == "amarillo":  # lata
        c.rect(cx - 3, cy - 5, cx + 3, cy + 5, G2)
        c.hline(cx - 3, cx + 3, cy - 5, G1)
        c.rect(cx - 3, cy - 1, cx + 3, cy + 2, R2)
        c.vline(cx - 2, cy - 4, cy + 4, G1)
    else:                     # bolsa tachada
        c.rect(cx - 4, cy - 3, cx + 4, cy + 5, G3)
        c.rect(cx - 2, cy - 6, cx + 2, cy - 3, G3)
        c.line([(cx - 6, cy - 6), (cx + 6, cy + 6)], R2, 2)


def bin_sprite(kind):
    base, shade, dark = BIN_COLORS[kind]
    c = Canvas(48, 56)
    c.poly([(5, 11), (42, 11), (38, 51), (9, 51)], base)        # cuerpo
    for x in (13, 34):
        c.line([(x, 14), (x + (1 if x < 24 else -1), 49)], shade)
    a = 0
    shade_side(c, 4, 43, 12, 51, base, shade)
    c.hline(9, 38, 50, dark); c.hline(9, 38, 51, dark)
    c.rect(2, 6, 45, 11, shade)                                  # tapa
    c.hline(2, 45, 6, base); c.hline(3, 44, 7, base)
    c.hline(2, 45, 11, dark)
    c.rect(19, 2, 28, 5, dark)                                   # asa
    c.rect(21, 3, 26, 5, shade)
    c.circle(13, 52, 3, G4); c.circle(34, 52, 3, G4)             # ruedas
    c.px(13, 52, G2); c.px(34, 52, G2)
    c.circle(24, 29, 9, W1)                                      # placa con icono
    c.circle(24, 29, 9, W1)
    icon(c, kind, 24, 29)
    c.outline()
    # anillo del círculo
    c.save(os.path.join(D["Bins"], f"bin_{kind}.png"))


# ============================ CINTA ============================
def belt():
    c = Canvas(32, 20)
    c.rect(0, 0, 31, 2, G2); c.hline(0, 31, 0, G1)
    c.rect(0, 3, 31, 15, (54, 56, 66))
    c.hline(0, 31, 3, (88, 90, 102))
    for x in range(0, 32, 8):
        c.rect(x, 4, x + 1, 15, (72, 74, 86))
        c.px(x + 4, 9, (46, 48, 56))
    c.rect(0, 16, 31, 19, G3); c.hline(0, 31, 16, G2); c.hline(0, 31, 19, G4)
    for x in (4, 20):
        c.px(x, 17, G1); c.px(x, 18, G4)
    c.save(os.path.join(D["Belt"], "belt_tile.png"))
    # pata de soporte
    l = Canvas(16, 40)
    l.rect(2, 0, 4, 39, G3); l.rect(11, 0, 13, 39, G3)
    l.vline(2, 0, 39, G2); l.vline(11, 0, 39, G2)
    l.line([(4, 4), (11, 18)], G4); l.line([(11, 4), (4, 18)], G4)
    l.line([(4, 20), (11, 34)], G4); l.line([(11, 20), (4, 34)], G4)
    l.rect(0, 37, 6, 39, G4); l.rect(9, 37, 15, 39, G4)
    l.outline()
    l.save(os.path.join(D["Belt"], "belt_leg.png"))
    # rodillo
    r = Canvas(24, 24)
    r.circle(12, 12, 10, G2); r.circle(12, 12, 7, G1); r.circle(12, 12, 3, G3)
    r.outline()
    r.save(os.path.join(D["Belt"], "belt_roller.png"))


# ============================ UI ============================
def panel():
    c = Canvas(48, 48)
    c.rect(1, 0, 46, 47, N3); c.rect(0, 1, 47, 46, N3)            # marco madera
    c.rect(2, 2, 45, 45, N2)
    c.hline(2, 45, 2, N1); c.vline(2, 2, 45, N1)
    c.rect(5, 5, 42, 42, N4)
    c.rect(6, 6, 41, 41, CREAM)
    for y in range(6, 42):
        for x in range(6, 42):
            if hash01(x, y, 3) > 0.93:
                c.px(x, y, (236, 222, 190))
    for (x, y) in [(3, 3), (44, 3), (3, 44), (44, 44)]:
        c.px(x, y, Y2)
    c.outline()
    c.save(os.path.join(D["UI"], "ui_panel.png"))


def button(name, base, light, dark):
    c = Canvas(32, 18)
    c.rect(1, 0, 30, 17, dark); c.rect(0, 1, 31, 16, dark)
    c.rect(1, 1, 30, 13, base)
    c.hline(2, 29, 1, light); c.hline(2, 29, 2, light)
    c.vline(1, 2, 12, light)
    c.hline(1, 30, 14, dark)
    c.outline()
    c.save(os.path.join(D["UI"], f"ui_button_{name}.png"))


def square_button():
    c = Canvas(18, 18)
    c.rect(1, 0, 16, 17, N3); c.rect(0, 1, 17, 16, N3)
    c.rect(1, 1, 16, 13, N1); c.hline(2, 15, 1, Y2)
    c.outline()
    c.save(os.path.join(D["UI"], "ui_button_square.png"))


def icons():
    p = Canvas(16, 16)
    p.rect(4, 3, 6, 12, W1); p.rect(9, 3, 11, 12, W1)
    p.outline(); p.save(os.path.join(D["UI"], "icon_pause.png"))
    for on in (True, False):
        s = Canvas(16, 16)
        s.rect(2, 6, 4, 9, W1)
        s.poly([(5, 6), (8, 3), (8, 12), (5, 9)], W1)
        if on:
            s.vline(10, 6, 9, W1); s.px(11, 5, W1); s.px(11, 10, W1)
            s.vline(12, 6, 9, W1)
        else:
            s.line([(10, 5), (14, 10)], R1, 2); s.line([(14, 5), (10, 10)], R1, 2)
        s.outline()
        s.save(os.path.join(D["UI"], "icon_sound_on.png" if on else "icon_sound_off.png"))
    # corazón
    H = ["..XXX...XXX..",
         ".XXXXX.XXXXX.",
         "XXXXXXXXXXXXX",
         "XXXXXXXXXXXXX",
         "XXXXXXXXXXXXX",
         ".XXXXXXXXXXX.",
         "..XXXXXXXXX..",
         "...XXXXXXX...",
         "....XXXXX....",
         ".....XXX.....",
         "......X......"]
    for full in (True, False):
        h = Canvas(16, 16)
        for y, row in enumerate(H):
            for x, ch in enumerate(row):
                if ch == "X":
                    col = R1 if full else (92, 80, 96)
                    if full and (x + y > 13):
                        col = R2
                    if not full and (x + y > 13):
                        col = (70, 60, 76)
                    h.px(x + 1, y + 2, col)
        hl = W1 if full else (124, 112, 128)
        h.px(3, 4, hl); h.px(3, 5, hl); h.px(4, 4, hl)
        h.outline()
        h.save(os.path.join(D["UI"], "heart_full.png" if full else "heart_empty.png"))
    # barra de progreso
    b = Canvas(16, 8)
    b.rect(0, 0, 15, 7, N4); b.rect(1, 1, 14, 6, (60, 44, 40))
    b.save(os.path.join(D["UI"], "ui_bar_bg.png"))
    f = Canvas(16, 8)
    f.rect(0, 0, 15, 7, E2); f.hline(0, 15, 0, E1); f.hline(0, 15, 1, E1); f.hline(0, 15, 7, E3)
    f.save(os.path.join(D["UI"], "ui_bar_fill.png"))
    # banda superior del HUD
    t = Canvas(16, 16)
    t.rect(0, 0, 15, 15, (40, 34, 44)); t.hline(0, 15, 15, N2); t.hline(0, 15, 14, N1)
    t.save(os.path.join(D["UI"], "ui_hud_bar.png"))
    # pixel blanco (overlays, destellos)
    w = Canvas(4, 4); w.rect(0, 0, 3, 3, (255, 255, 255)); w.save(os.path.join(D["UI"], "ui_white.png"))


def warning():
    c = Canvas(16, 16)
    c.poly([(7, 1), (8, 1), (15, 14), (0, 14)], Y1)
    c.poly([(7, 3), (8, 3), (13, 13), (2, 13)], Y2)
    c.rect(7, 5, 8, 9, OUT); c.rect(7, 11, 8, 12, OUT)
    c.outline()
    c.save(os.path.join(D["FX"], "warning_icon.png"))


def particles():
    cols = [R1, Y1, B2, E1, O1]
    for i, col in enumerate(cols):
        c = Canvas(4, 4)
        c.rect(0, 0, 3, 2, col); c.hline(0, 3, 3, tuple(max(0, v - 50) for v in col))
        c.save(os.path.join(D["FX"], f"particle_confetti_{i}.png"))
    for i, (a, b) in enumerate([(E2, E3), (O1, O2)]):
        c = Canvas(8, 8)
        c.poly([(0, 7), (2, 3), (6, 0), (7, 1), (5, 5), (1, 7)], a)
        c.line([(0, 7), (6, 1)], b)
        c.save(os.path.join(D["FX"], f"particle_leaf_{i}.png"))
    s = Canvas(8, 8)
    s.vline(3, 0, 7, (255, 250, 200)); s.hline(0, 7, 3, (255, 250, 200)); s.px(3, 3, W1)
    s.px(2, 2, Y1); s.px(4, 4, Y1); s.px(4, 2, Y1); s.px(2, 4, Y1)
    s.save(os.path.join(D["FX"], "particle_sparkle.png"))


def logo():
    c = Canvas(32, 32)
    c.circle(15, 17, 12, B2)
    for y in range(32):
        for x in range(32):
            if (x - 15) ** 2 + (y - 17) ** 2 <= 144:
                n = math.sin(x * 0.55) + math.cos(y * 0.6 + x * 0.2) + hash01(x // 3, y // 3, 9) * 0.6
                if n > 0.9:
                    c.px(x, y, E2)
                if n > 1.5:
                    c.px(x, y, E1)
    c.circle(10, 12, 2, B1)
    c.vline(23, 1, 7, N3)
    c.poly([(23, 4), (28, 0), (30, 2), (25, 6)], E1)
    c.poly([(23, 6), (18, 2), (17, 4), (22, 7)], E2)
    c.outline()
    c.save(os.path.join(D["UI"], "logo_tierra.png"))


# ============================ FONDO (480x270, capas tileables) ============================
W, H = 480, 270


def wrap_circle(c, cx, cy, r, col):
    for off in (-W, 0, W):
        c.circle(cx + off, cy, r, col)


def sky():
    c = Canvas(W, H)
    top, bot = (110, 190, 230), (206, 238, 244)
    bands = 10
    for y in range(H):
        t = min(1, y / 170)
        f = t * (bands - 1)
        i = int(f)
        frac = f - i
        def col(k):
            k = k / (bands - 1)
            return tuple(int(top[j] + (bot[j] - top[j]) * k) for j in range(3))
        for x in range(W):
            use_next = frac > 0.5 and ((x + y) % 2 == 0) if frac < 0.75 else frac >= 0.75
            c.px(x, y, col(min(bands - 1, i + 1)) if use_next else col(i))
    c.circle(400, 40, 18, (255, 244, 196))
    c.circle(400, 40, 15, (255, 250, 226))
    c.save(os.path.join(D["Background"], "bg_0_sky.png"))


def hills():
    c = Canvas(W, H)
    for x in range(W):
        y1 = 128 + 10 * math.sin(x * math.tau / 240) + 6 * math.sin(x * math.tau / 96 + 1)
        c.vline(x, int(y1), H - 1, (150, 196, 150))
        y2 = 146 + 8 * math.sin(x * math.tau / 160 + 2) + 4 * math.sin(x * math.tau / 60)
        c.vline(x, int(y2), H - 1, (120, 176, 116))
    # árboles lejanos
    for i in range(16):
        x = i * 30 + 7
        y = 150 + int(6 * math.sin(i * 1.7))
        wrap_circle(c, x, y, 7, (98, 152, 100))
        wrap_circle(c, x + 6, y + 3, 5, (88, 140, 92))
    c.save(os.path.join(D["Background"], "bg_1_hills.png"))


def clouds(name, seed, y0, y1, n, big):
    c = Canvas(W, H)
    for i in range(n):
        x = int(hash01(i, 1, seed) * W)
        y = int(y0 + hash01(i, 2, seed) * (y1 - y0))
        r = int(big * (0.7 + hash01(i, 3, seed) * 0.6))
        for k, (dx, dy, rr) in enumerate([(0, 0, r), (-r, 3, int(r * 0.7)), (r, 3, int(r * 0.75)), (r // 2, -r // 2, int(r * 0.7))]):
            wrap_circle(c, x + dx, y + dy, rr, (240, 248, 252))
        for off in (-W, 0, W):
            c.rect(x - r - r // 2 + off, y + 3, x + r + r // 2 + off, y + r * 0.7, (240, 248, 252))
    c.save(os.path.join(D["Background"], name))


def tree(c, x, y, s, seed):
    trunk = (110, 76, 52)
    c.rect(x - s // 5, y - s, x + s // 5, y, trunk)
    c.vline(x - s // 5, y - s, y, (138, 98, 66))
    for dx, dy, r, col in [(0, -s - s // 2, s, E3), (-s // 2, -s - s // 4, int(s * 0.75), E3), (s // 2, -s - s // 4, int(s * 0.75), E4),
                           (-s // 4, -s - s * 3 // 4, int(s * 0.6), E2), (s // 5, -s - s // 2, int(s * 0.45), E2)]:
        wrap_circle(c, x + dx, y + dy, r, col)
    for k in range(6):
        px = x + int((hash01(k, seed, 5) - 0.5) * s * 1.6)
        py = y - s - int(hash01(k, seed, 6) * s)
        c.px(px % W, py, E1)


def park():
    c = Canvas(W, H)
    # arbustos
    for i in range(12):
        x = i * 40 + 20
        wrap_circle(c, x, 172, 9, E3); wrap_circle(c, x + 8, 175, 7, E4); wrap_circle(c, x - 6, 174, 6, E2)
    for i, (x, s) in enumerate([(30, 22), (150, 26), (270, 20), (330, 28), (440, 24)]):
        tree(c, x, 172, s, i)
    # banca
    bx, by = 205, 176
    c.rect(bx, by - 14, bx + 40, by - 12, N2); c.rect(bx, by - 18, bx + 40, by - 16, N2)
    c.rect(bx - 2, by - 8, bx + 42, by - 6, N1)
    c.rect(bx + 2, by - 6, bx + 4, by, G4); c.rect(bx + 36, by - 6, bx + 38, by, G4)
    # farol
    lx = 390
    c.rect(lx, 110, lx + 2, 176, G4); c.rect(lx - 4, 104, lx + 6, 112, G4); c.rect(lx - 2, 106, lx + 4, 110, Y1)
    c.outline()
    c.save(os.path.join(D["Background"], "bg_3_park.png"))


def ground():
    c = Canvas(W, H)
    c.rect(0, 172, W - 1, H - 1, E2)
    for y in range(172, H):
        for x in range(W):
            n = hash01(x, y, 11)
            if n > 0.92:
                c.px(x, y, E1)
            elif n < 0.08:
                c.px(x, y, E3)
    c.hline(0, W - 1, 172, E1)
    # camino de tierra donde van los tachos
    for y in range(228, H):
        for x in range(W):
            col = (196, 160, 112) if hash01(x // 2, y // 2, 13) > 0.15 else (176, 140, 96)
            c.px(x, y, col)
    c.hline(0, W - 1, 228, (150, 118, 80)); c.hline(0, W - 1, 229, (214, 182, 132))
    for i in range(20):                       # piedritas
        x, y = int(hash01(i, 0, 14) * W), 234 + int(hash01(i, 1, 14) * 30)
        c.rect(x, y, x + 2, y + 1, (160, 126, 88))
    # flores
    for i in range(24):
        x, y = int(hash01(i, 0, 15) * W), 180 + int(hash01(i, 1, 15) * 40)
        col = [Y1, W1, R1, (200, 150, 230)][i % 4]
        c.px(x, y, col); c.px(x + 1, y, col); c.px(x, y + 1, col); c.px(x + 1, y + 1, Y2)
    # basura esparcida (pequeña) — el problema del parque
    trash = [((230, 230, 222), 3, 2), (R1, 2, 2), (B1, 2, 3), (G1, 3, 2), (Y2, 2, 2), (O1, 3, 1)]
    for i in range(26):
        x, y = int(hash01(i, 0, 16) * (W - 4)), 182 + int(hash01(i, 1, 16) * 80)
        col, w, h = trash[i % len(trash)]
        c.rect(x, y, x + w, y + h, col)
        c.hline(x, x + w, y + h + 1, (60, 90, 50) if y < 228 else (150, 118, 80))
    c.save(os.path.join(D["Background"], "bg_4_ground.png"))


if __name__ == "__main__":
    for k in BIN_COLORS:
        bin_sprite(k)
    belt(); panel()
    button("green", E2, E1, E4); button("orange", O1, Y1, O2); button("blue", B2, B1, B4); button("red", R1, (250, 150, 130), R3)
    square_button(); icons(); warning(); particles(); logo()
    sky(); hills()
    clouds("bg_2_clouds_far.png", 1, 25, 70, 6, 9)
    clouds("bg_5_clouds_near.png", 2, 10, 50, 4, 14)
    park(); ground()
    print("world ok")

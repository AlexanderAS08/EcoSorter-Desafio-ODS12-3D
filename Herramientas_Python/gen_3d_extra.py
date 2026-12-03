"""Recursos extra para EcoSorter 3D: íconos de tachos, texturas, partículas y sonido de lanzamiento."""
import os, math, wave
import numpy as np
from pixlib import *
import gen_world
R = os.environ.get("ASSETS3D", "/home/claude/EcoSorter3D/Assets/EcoSorter3D")
for k in ("Sprites/Icons", "Sprites/FX", "Textures", "Audio/SFX"):
    os.makedirs(os.path.join(R, k), exist_ok=True)

# íconos del frente de cada tacho (círculo blanco + pictograma)
for kind, name in [("blanco", "plastico"), ("marron", "organico"), ("amarillo", "metales"), ("negro", "noaprovechable")]:
    c = Canvas(24, 24)
    c.circle(12, 12, 10, W1)
    gen_world.icon(c, kind, 12, 12)
    c.outline()
    c.save(os.path.join(R, "Sprites/Icons", f"icon_{name}.png"))

# texturas repetibles
def tex(name, base, dots, seed, size=32):
    c = Canvas(size, size)
    c.rect(0, 0, size - 1, size - 1, base)
    for y in range(size):
        for x in range(size):
            n = hash01(x, y, seed)
            for thr, col in dots:
                if n > thr:
                    c.px(x, y, col); break
    c.save(os.path.join(R, "Textures", name))
tex("tex_grass.png", E2, [(0.93, E1), (0.86, (100, 160, 66)), (0.80, E3)], 21)
tex("tex_dirt.png", (196, 160, 112), [(0.92, (214, 182, 132)), (0.80, (176, 140, 96)), (0.76, (160, 126, 88))], 22)
tex("tex_wood.png", N2, [(0.9, N1), (0.8, N3)], 23, 16)

# partículas
s = Canvas(32, 32)
for y in range(32):
    for x in range(32):
        d = math.hypot(x - 15.5, y - 15.5) / 15.5
        if d < 1:
            s.img.putpixel((x, y), (255, 255, 255, int(255 * (1 - d) ** 1.5)))
s.save(os.path.join(R, "Sprites/FX", "particle_soft.png"))
q = Canvas(8, 8); q.rect(0, 0, 7, 7, (255, 255, 255)); q.save(os.path.join(R, "Sprites/FX", "particle_square.png"))
st = Canvas(16, 16)
st.vline(7, 1, 14, (255, 255, 255)); st.vline(8, 1, 14, (255, 255, 255)); st.hline(1, 14, 7, (255, 255, 255)); st.hline(1, 14, 8, (255, 255, 255))
st.rect(5, 5, 10, 10, (255, 255, 255))
st.save(os.path.join(R, "Sprites/FX", "particle_star.png"))

# sonido de lanzamiento (silbido descendente)
SR = 22050; d = 0.35; t = np.arange(int(SR * d)) / SR
rng = np.random.default_rng(3)
noise = np.repeat(rng.uniform(-1, 1, len(t) // 3 + 1), 3)[:len(t)]
f = np.linspace(900, 300, len(t)); ph = np.cumsum(f) / SR
x = (0.5 * np.where(ph % 1 < 0.5, 1, -1) + 0.6 * noise) * np.sin(np.pi * t / d) ** 2
x = x / np.abs(x).max() * 0.45
with wave.open(os.path.join(R, "Audio/SFX", "sfx_throw.wav"), "wb") as w:
    w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR); w.writeframes((x * 32767).astype("<i2").tobytes())
print("extra ok")

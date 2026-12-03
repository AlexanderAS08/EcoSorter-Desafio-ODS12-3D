"""Sintetiza efectos chiptune y la música en loop (WAV 16 bits mono)."""
import os, wave
import numpy as np

ROOT = os.environ.get("ASSETS", "/home/claude/EcoSorter_ODS12/Assets")
SFX = os.path.join(ROOT, "Audio/SFX")
MUS = os.path.join(ROOT, "Audio/Music")
os.makedirs(SFX, exist_ok=True)
os.makedirs(MUS, exist_ok=True)
SR = 22050
rng = np.random.default_rng(7)


def t_(dur):
    return np.arange(int(SR * dur)) / SR


def square(freq, dur, duty=0.5):
    f = np.broadcast_to(freq, t_(dur).shape) if np.ndim(freq) else np.full(int(SR * dur), freq)
    phase = np.cumsum(f) / SR
    return np.where((phase % 1.0) < duty, 1.0, -1.0)


def triangle(freq, dur):
    f = np.broadcast_to(freq, t_(dur).shape) if np.ndim(freq) else np.full(int(SR * dur), freq)
    phase = np.cumsum(f) / SR
    return 4 * np.abs((phase % 1.0) - 0.5) - 1


def noise(dur):
    n = int(SR * dur)
    # ruido "chiptune": valores mantenidos por bloques
    blocks = rng.uniform(-1, 1, n // 4 + 1)
    return np.repeat(blocks, 4)[:n]


def env(n, a=0.005, d=0.0, s=1.0, r=0.05):
    e = np.ones(n) * s
    na, nr = int(SR * a), int(SR * r)
    if na:
        e[:na] = np.linspace(0, 1, na)
    nd = int(SR * d)
    if nd:
        e[na:na + nd] = np.linspace(1, s, min(nd, n - na))[: len(e[na:na + nd])]
    if nr:
        e[-nr:] *= np.linspace(1, 0, nr)
    return e


def seq(notes):
    """notes: lista de (frecuencia, duración, onda, volumen)."""
    out = []
    for f, d, w, v in notes:
        n = int(SR * d)
        if f <= 0:
            out.append(np.zeros(n)); continue
        s = square(f, d, 0.25) if w == "sq" else triangle(f, d) if w == "tri" else square(f, d, 0.5)
        out.append(s * env(n, 0.003, 0.0, 1.0, min(0.04, d * 0.5)) * v)
    return np.concatenate(out)


def save(path, x, vol=0.8):
    x = np.clip(x / (np.max(np.abs(x)) + 1e-9) * vol, -1, 1)
    with wave.open(path, "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(SR)
        w.writeframes((x * 32767).astype("<i2").tobytes())


def N(name):
    """Nota a frecuencia, por ejemplo 'C5', 'F#4'."""
    names = {"C": 0, "C#": 1, "D": 2, "D#": 3, "E": 4, "F": 5, "F#": 6, "G": 7, "G#": 8, "A": 9, "A#": 10, "B": 11}
    p, o = name[:-1], int(name[-1])
    return 440.0 * 2 ** ((names[p] + 12 * (o + 1) - 69) / 12)


def sfx():
    save(f"{SFX}/sfx_correct.wav", seq([(N("C5"), .06, "sq", 1), (N("E5"), .06, "sq", 1), (N("G5"), .06, "sq", 1), (N("C6"), .14, "sq", 1)]), 0.6)
    d = .35
    f = np.linspace(330, 110, int(SR * d))
    save(f"{SFX}/sfx_wrong.wav", square(f, d, 0.5) * env(int(SR * d), 0.005, 0, 1, 0.1), 0.55)
    d = .9
    n = noise(d) * np.exp(-t_(d) * 4.5)
    boom = triangle(np.linspace(90, 30, int(SR * d)), d) * np.exp(-t_(d) * 5)
    save(f"{SFX}/sfx_explosion.wav", n * 0.8 + boom * 0.9, 0.9)
    w = np.concatenate([square(N("A5"), .08, .5) * env(int(SR * .08), .002, 0, 1, .02), np.zeros(int(SR * .05))] * 3)
    save(f"{SFX}/sfx_warning.wav", w, 0.5)
    save(f"{SFX}/sfx_level_complete.wav", seq([(N("G4"), .1, "sq", 1), (N("C5"), .1, "sq", 1), (N("E5"), .1, "sq", 1), (N("G5"), .1, "sq", 1),
                                               (N("E5"), .1, "sq", 1), (N("G5"), .35, "sq", 1)]), 0.6)
    mel = seq([(N("C5"), .12, "sq", 1), (N("C5"), .12, "sq", 1), (N("C5"), .12, "sq", 1), (N("C5"), .3, "sq", 1),
               (N("G#4"), .3, "sq", 1), (N("A#4"), .3, "sq", 1), (N("C5"), .15, "sq", 1), (0, .08, "sq", 0), (N("A#4"), .1, "sq", 1), (N("C5"), .6, "sq", 1)])
    bas = seq([(N("C3"), .66, "tri", 1), (N("G#2"), .3, "tri", 1), (N("A#2"), .3, "tri", 1), (N("C3"), .93, "tri", 1)])
    L = max(len(mel), len(bas)); mix = np.zeros(L); mix[:len(mel)] += mel * .7; mix[:len(bas)] += bas * .6
    save(f"{SFX}/sfx_victory.wav", mix, 0.65)
    save(f"{SFX}/sfx_game_over.wav", seq([(N("G4"), .22, "sq", 1), (N("F#4"), .22, "sq", 1), (N("F4"), .22, "sq", 1), (N("E4"), .6, "sq", 1)]), 0.55)
    save(f"{SFX}/sfx_click.wav", square(N("E6"), .04, .5) * env(int(SR * .04), .001, 0, 1, .02), 0.4)
    d = .07
    save(f"{SFX}/sfx_pickup.wav", square(np.linspace(500, 900, int(SR * d)), d, .25) * env(int(SR * d), .001, 0, 1, .03), 0.35)
    d = .08
    save(f"{SFX}/sfx_drop.wav", square(np.linspace(600, 300, int(SR * d)), d, .25) * env(int(SR * d), .001, 0, 1, .03), 0.35)


def music():
    bpm = 120
    beat = 60 / bpm
    bars = 12                       # 12 compases de 4/4 = 24 s
    total = int(SR * beat * 4 * bars)
    out = np.zeros(total)
    step = beat / 2                 # corcheas
    chords = [("C", ["C4", "E4", "G4"]), ("A", ["A3", "C4", "E4"]), ("F", ["F3", "A3", "C4"]), ("G", ["G3", "B3", "D4"])]
    bass_roots = {"C": "C3", "A": "A2", "F": "F2", "G": "G2"}
    melody = [  # 2 compases por frase, 6 frases
        "E5 . G5 E5 D5 . C5 .  D5 E5 . . C5 . . .",
        "A4 . C5 E5 D5 . C5 A4  G4 . A4 . C5 . . .",
        "E5 . G5 A5 G5 . E5 .  D5 . E5 D5 C5 . . .",
        "A4 C5 E5 . D5 C5 B4 .  C5 . . . . . . .",
        "G5 . E5 . C5 . E5 G5  A5 . G5 . E5 . D5 .",
        "C5 . D5 E5 D5 . B4 .  C5 . . . G4 . . .",
    ]
    def put(sig, start):
        s = int(start * SR)
        e = min(total, s + len(sig))
        out[s:e] += sig[: e - s]
    for bar in range(bars):
        root, notes = chords[bar % 4]
        t0 = bar * beat * 4
        # bajo (triangular) en negras con octava
        for b in range(4):
            f = N(bass_roots[root]) * (2 if b % 2 else 1)
            n = int(SR * beat * 0.9)
            put(triangle(f, beat * 0.9) * env(n, 0.005, 0, 1, 0.05) * 0.55, t0 + b * beat)
        # arpegio suave (onda cuadrada 12.5 %)
        for k in range(8):
            f = N(notes[k % 3]) * (2 if k >= 4 else 1)
            n = int(SR * step * 0.8)
            put(square(f, step * 0.8, 0.125) * env(n, 0.002, 0, 1, 0.03) * 0.12, t0 + k * step)
        # percusión: bombo en 1 y 3, caja en 2 y 4, hihat en corcheas
        for b in range(4):
            if b % 2 == 0:
                d = 0.12
                put(triangle(np.linspace(150, 50, int(SR * d)), d) * np.exp(-t_(d) * 25) * 0.7, t0 + b * beat)
            else:
                d = 0.1
                put(noise(d) * np.exp(-t_(d) * 30) * 0.3, t0 + b * beat)
        for k in range(8):
            d = 0.03
            put(noise(d) * np.exp(-t_(d) * 120) * 0.12, t0 + k * step)
    # melodía
    for phrase, line in enumerate(melody):
        tokens = line.split()
        t0 = phrase * 2 * beat * 4
        for i, tok in enumerate(tokens):
            if tok == ".":
                continue
            # duración hasta la próxima nota
            j = i + 1
            while j < len(tokens) and tokens[j] == ".":
                j += 1
            d = (j - i) * step * 0.92
            n = int(SR * d)
            put(square(N(tok), d, 0.25) * env(n, 0.004, 0.08, 0.7, 0.05) * 0.28, t0 + i * step)
    # loop perfecto: los últimos 20 ms se funden con 0 (todas las notas ya terminaron)
    fade = int(SR * 0.02)
    out[-fade:] *= np.linspace(1, 0, fade)
    out[:fade] *= np.linspace(0, 1, fade)
    save(f"{MUS}/music_loop.wav", out, 0.7)


if __name__ == "__main__":
    sfx(); music()
    print("audio ok")

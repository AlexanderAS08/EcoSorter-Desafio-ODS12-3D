"""Pequeña librería de dibujo pixel art para EcoSorter."""
from PIL import Image, ImageDraw
import numpy as np

# ---------------- Paleta cohesiva (tierra y verdes) ----------------
OUT = (34, 28, 36, 255)          # contorno oscuro
W1, W2, W3 = (246, 242, 230), (214, 210, 198), (168, 164, 158)
G1, G2, G3, G4 = (196, 202, 206), (146, 154, 162), (100, 108, 118), (64, 70, 82)
B1, B2, B3, B4 = (156, 212, 234), (92, 160, 210), (54, 106, 164), (36, 66, 112)
R1, R2, R3 = (232, 98, 82), (188, 58, 60), (128, 36, 46)
O1, O2 = (244, 162, 74), (206, 114, 50)
Y1, Y2, Y3 = (252, 230, 116), (236, 188, 66), (186, 134, 46)
N1, N2, N3, N4 = (198, 148, 98), (154, 102, 66), (112, 72, 48), (78, 52, 38)
E1, E2, E3, E4, E5 = (178, 216, 98), (114, 172, 74), (66, 126, 66), (42, 86, 58), (30, 60, 46)
P1 = (240, 208, 172)
CREAM = (246, 236, 208)


def rgba(c, a=255):
    return (c[0], c[1], c[2], a) if len(c) == 3 else c


class Canvas:
    def __init__(self, w, h):
        self.w, self.h = w, h
        self.img = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        self.d = ImageDraw.Draw(self.img)

    # primitivas (coordenadas inclusivas, sin antialias)
    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.img.putpixel((int(x), int(y)), rgba(c))

    def rect(self, x0, y0, x1, y1, c):
        self.d.rectangle([x0, y0, x1, y1], fill=rgba(c))

    def ellipse(self, x0, y0, x1, y1, c):
        self.d.ellipse([x0, y0, x1, y1], fill=rgba(c))

    def circle(self, cx, cy, r, c):
        self.d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=rgba(c))

    def poly(self, pts, c):
        self.d.polygon(pts, fill=rgba(c))

    def line(self, pts, c, w=1):
        self.d.line(pts, fill=rgba(c), width=w)

    def hline(self, x0, x1, y, c):
        self.rect(x0, y, x1, y, c)

    def vline(self, x, y0, y1, c):
        self.rect(x, y0, x, y1, c)

    def recolor_where(self, mask_fn, c):
        a = np.array(self.img)
        h, w = a.shape[:2]
        for y in range(h):
            for x in range(w):
                if a[y, x, 3] > 0 and mask_fn(x, y, tuple(a[y, x])):
                    a[y, x] = rgba(c)
        self.img = Image.fromarray(a)
        self.d = ImageDraw.Draw(self.img)

    def rotate(self, deg):
        self.img = self.img.rotate(deg, resample=Image.NEAREST, expand=False)
        self.d = ImageDraw.Draw(self.img)

    def outline(self, c=OUT, diagonal=False):
        """Agrega un contorno de 1 px alrededor de los píxeles opacos."""
        a = np.array(self.img)
        alpha = a[:, :, 3] > 0
        grow = np.zeros_like(alpha)
        offs = [(-1, 0), (1, 0), (0, -1), (0, 1)]
        if diagonal:
            offs += [(-1, -1), (1, 1), (-1, 1), (1, -1)]
        for dy, dx in offs:
            grow |= np.roll(np.roll(alpha, dy, 0), dx, 1) & self._edge_valid(alpha.shape, dy, dx)
        edge = grow & ~alpha
        a[edge] = rgba(c)
        self.img = Image.fromarray(a)
        self.d = ImageDraw.Draw(self.img)

    @staticmethod
    def _edge_valid(shape, dy, dx):
        m = np.ones(shape, bool)
        if dy == 1: m[0, :] = False
        if dy == -1: m[-1, :] = False
        if dx == 1: m[:, 0] = False
        if dx == -1: m[:, -1] = False
        return m

    def save(self, path, scale=1):
        im = self.img
        if scale != 1:
            im = im.resize((self.w * scale, self.h * scale), Image.NEAREST)
        im.save(path)


def shade_side(cv, x0, x1, y0, y1, base, shade, highlight=None, hl_col=None):
    """Sombrea a la derecha y resalta a la izquierda dentro de una región ya pintada con 'base'."""
    a = np.array(cv.img)
    for y in range(y0, y1 + 1):
        row = [x for x in range(x0, x1 + 1) if a[y, x, 3] > 0 and tuple(a[y, x][:3]) == base]
        if not row:
            continue
        xr = max(row)
        xl = min(row)
        for k in range(2):
            if xr - k >= xl:
                a[y, xr - k] = rgba(shade)
        if highlight is not None and xl + 1 <= xr:
            a[y, xl + 1] = rgba(highlight)
    cv.img = Image.fromarray(a)
    cv.d = ImageDraw.Draw(cv.img)


def hash01(x, y, seed=0):
    """Ruido determinista 0..1."""
    n = (x * 374761393 + y * 668265263 + seed * 982451653) & 0xFFFFFFFF
    n = (n ^ (n >> 13)) * 1274126177 & 0xFFFFFFFF
    return ((n ^ (n >> 16)) & 0xFFFF) / 65535.0

"""
Generates AutoPalace's icon (icon.png, 512x512).

Same panel language as the other GitHixy plugins - deep-navy glass and brass - so they read as
siblings. The subject: the brass arch of the Palace of the Dead with stairs descending into crystal
light, and a small brass "play" badge for the autopilot.

Run from the repository root:  python tools/make_icon.py
"""
from PIL import Image, ImageDraw, ImageFilter

INK_TOP = (0x1A, 0x24, 0x3A)
INK_BOTTOM = (0x05, 0x08, 0x0F)
GOLD = (0xD6, 0xB0, 0x68)
GOLD_BRIGHT = (0xF6, 0xDE, 0xA2)
GOLD_DEEP = (0x8A, 0x6A, 0x2E)
CRYSTAL = (0x6F, 0xB8, 0xE0)
CRYSTAL_HOT = (0xD8, 0xF2, 0xFF)
LINE = (0x2C, 0x38, 0x4D)

SS = 4
SIZE = 512
CORNER = 112


def S(v):
    return int(round(v * SS))


def layer():
    return Image.new('RGBA', (SIZE * SS, SIZE * SS), (0, 0, 0, 0))


def background():
    img = Image.new('RGBA', (SIZE * SS, SIZE * SS))
    d = ImageDraw.Draw(img)
    for y in range(SIZE * SS):
        t = y / (SIZE * SS - 1)
        c = tuple(int(INK_TOP[i] + (INK_BOTTOM[i] - INK_TOP[i]) * t) for i in range(3))
        d.line([(0, y), (SIZE * SS, y)], fill=c + (255,))
    glow = layer()
    g = ImageDraw.Draw(glow)
    g.ellipse([S(130), S(170), S(382), S(470)], fill=CRYSTAL + (90,))
    glow = glow.filter(ImageFilter.GaussianBlur(S(55)))
    img.alpha_composite(glow)
    return img


def arch_polygon(cx, top, half_w, bottom, steps=48):
    """An arch: half-circle on top of a rectangle, as a polygon."""
    import math
    pts = []
    r = half_w
    cy = top + r
    for i in range(steps + 1):
        a = math.pi + math.pi * i / steps
        pts.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    pts.append((cx + half_w, bottom))
    pts.append((cx - half_w, bottom))
    return [(S(x), S(y)) for x, y in pts]


def main():
    img = background()

    # Doorway: dark void with a crystal glow rising from the depths.
    void = layer()
    vd = ImageDraw.Draw(void)
    vd.polygon(arch_polygon(256, 120, 108, 430), fill=(4, 7, 14, 255))
    img.alpha_composite(void)

    light = layer()
    ld = ImageDraw.Draw(light)
    ld.ellipse([S(176), S(330), S(336), S(470)], fill=CRYSTAL + (200,))
    light = light.filter(ImageFilter.GaussianBlur(S(28)))
    mask = Image.new('L', light.size, 0)
    ImageDraw.Draw(mask).polygon(arch_polygon(256, 120, 108, 430), fill=255)
    clipped = layer()
    clipped.paste(light, (0, 0), mask)
    img.alpha_composite(clipped)

    # Stairs descending into the light: steps get narrower and brighter as they go down.
    st = layer()
    sd = ImageDraw.Draw(st)
    for i in range(6):
        y = 250 + i * 30
        w = 92 - i * 11
        t = i / 5
        col = tuple(int(GOLD_DEEP[k] + (CRYSTAL_HOT[k] - GOLD_DEEP[k]) * t) for k in range(3))
        sd.rounded_rectangle([S(256 - w), S(y), S(256 + w), S(y + 12)], S(4), fill=col + (235,))
    img.alpha_composite(st)

    # Brass arch frame with a keystone.
    frame = layer()
    fd = ImageDraw.Draw(frame)
    fd.line(arch_polygon(256, 120, 108, 430)[:-2] + [arch_polygon(256, 120, 108, 430)[-2]], fill=GOLD + (255,), width=S(16), joint='curve')
    fd.line([arch_polygon(256, 120, 108, 430)[0], (S(148), S(430))], fill=GOLD + (255,), width=S(16))
    fd.polygon([(S(256), S(92)), (S(280), S(122)), (S(256), S(152)), (S(232), S(122))], fill=GOLD_BRIGHT + (255,), outline=GOLD_DEEP + (255,))
    fd.rounded_rectangle([S(130), S(426), S(382), S(446)], S(6), fill=GOLD + (255,))
    img.alpha_composite(frame)

    # Autopilot badge.
    badge = layer()
    bd = ImageDraw.Draw(badge)
    bd.ellipse([S(352), S(352), S(472), S(472)], fill=(0x13, 0x19, 0x26, 255), outline=GOLD + (255,), width=S(8))
    bd.polygon([(S(396), S(380)), (S(396), S(444)), (S(448), S(412))], fill=GOLD_BRIGHT + (255,))
    img.alpha_composite(badge)

    # Rounded panel with a thin border.
    mask = Image.new('L', img.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, SIZE * SS - 1, SIZE * SS - 1], S(CORNER), fill=255)
    out = Image.new('RGBA', img.size, (0, 0, 0, 0))
    out.paste(img, (0, 0), mask)
    ImageDraw.Draw(out).rounded_rectangle([S(3), S(3), SIZE * SS - S(4), SIZE * SS - S(4)], S(CORNER - 3), outline=LINE + (255,), width=S(5))

    out.resize((SIZE, SIZE), Image.LANCZOS).save('icon.png')
    print('icon.png written')


if __name__ == '__main__':
    main()

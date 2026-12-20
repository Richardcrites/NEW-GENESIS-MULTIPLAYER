import math, re, sys, io
import cairosvg
from PIL import Image, ImageDraw, ImageFilter, ImageChops

SRC = sys.argv[1]
OUT = sys.argv[2]
S = 512  # work size, downscaled at the end

def emblem_mask(svg_path, size):
    svg = open(svg_path).read()
    svg = re.sub(r'<path d="M0 0h512v512H0z"/>', '', svg)          # drop black background
    png = cairosvg.svg2png(bytestring=svg.encode(), output_width=size, output_height=size)
    im = Image.open(io.BytesIO(png)).convert('RGBA')
    return im.split()[3]

def star_mask(size, points=7):
    m = Image.new('L', (size, size), 0)
    d = ImageDraw.Draw(m)
    c = size / 2; ro = size * 0.48; ri = size * 0.2
    pts = []
    for i in range(points * 2):
        r = ro if i % 2 == 0 else ri
        a = -math.pi / 2 + i * math.pi / points
        pts.append((c + r * math.cos(a), c + r * math.sin(a)))
    d.polygon(pts, fill=255)
    return m

def moon_mask(size):
    m = Image.new('L', (size, size), 0)
    d = ImageDraw.Draw(m)
    d.ellipse((size * 0.08, size * 0.08, size * 0.92, size * 0.92), fill=255)
    d.ellipse((size * 0.30, size * 0.02, size * 1.06, size * 0.78), fill=0)
    return m

def radial(size, inner, outer, cx=0.38, cy=0.32):
    im = Image.new('RGB', (size, size))
    px = im.load()
    for y in range(size):
        for x in range(size):
            d = math.hypot(x / size - cx, y / size - cy) / 0.85
            d = min(1.0, d)
            px[x, y] = tuple(int(inner[i] + (outer[i] - inner[i]) * d) for i in range(3))
    return im

def coin(palette, emblem, emblem_scale=0.62):
    light, mid, dark, deep = palette
    disc = Image.new('L', (S, S), 0)
    ImageDraw.Draw(disc).ellipse((8, 8, S - 8, S - 8), fill=255)
    face = Image.new('L', (S, S), 0)
    ImageDraw.Draw(face).ellipse((44, 44, S - 44, S - 44), fill=255)

    base = radial(S, light, dark)
    field = radial(S, mid, deep, 0.45, 0.4)
    img = Image.composite(field, base, face)

    # beaded border between rim and face
    d = ImageDraw.Draw(img)
    n = 56; rr = S / 2 - 30
    for i in range(n):
        a = 2 * math.pi * i / n
        x = S / 2 + rr * math.cos(a); y = S / 2 + rr * math.sin(a)
        d.ellipse((x - 6, y - 6, x + 6, y + 6), fill=light)

    # struck emblem: raised metal with light from upper-left
    es = int(S * emblem_scale)
    m = Image.new('L', (S, S), 0)
    m.paste(emblem.resize((es, es), Image.LANCZOS), ((S - es) // 2, (S - es) // 2))
    hi = ImageChops.offset(m, -4, -4)
    lo = ImageChops.offset(m, 4, 4)
    img.paste(Image.new('RGB', (S, S), deep), (0, 0), lo)
    img.paste(Image.new('RGB', (S, S), light), (0, 0), hi)
    img.paste(radial(S, light, mid, 0.35, 0.3), (0, 0), m)

    # rim edge shading
    ring = Image.new('L', (S, S), 0)
    ImageDraw.Draw(ring).ellipse((8, 8, S - 8, S - 8), outline=255, width=6)
    img.paste(Image.new('RGB', (S, S), deep), (0, 0), ring)

    out = Image.new('RGBA', (S, S), (0, 0, 0, 0))
    out.paste(img, (0, 0), disc.filter(ImageFilter.GaussianBlur(1)))
    return out

GOLD = ((255, 236, 150), (231, 180, 60), (176, 120, 25), (120, 78, 10))
SILVER = ((250, 250, 252), (200, 205, 214), (140, 146, 158), (92, 96, 108))
COPPER = ((250, 190, 150), (205, 120, 70), (150, 78, 40), (98, 48, 22))

coins = {
    'gold_dragon': coin(GOLD, emblem_mask(f'{SRC}/lorc_hydra.svg', S)),
    'silver_stag': coin(SILVER, emblem_mask(f'{SRC}/lorc_stag-head.svg', S)),
    'silver_moon': coin(SILVER, moon_mask(S), 0.55),
    'copper_star': coin(COPPER, star_mask(S), 0.5),
}
for name, im in coins.items():
    for px in (256, 128, 64, 32):
        im.resize((px, px), Image.LANCZOS).save(f'{OUT}/{name}_{px}.png')

# preview sheet: big, then the sizes a game UI uses, on dark and light backgrounds
sheet = Image.new('RGBA', (len(coins) * 276 + 20, 256 + 120), (40, 36, 32, 255))
for i, (name, im) in enumerate(coins.items()):
    sheet.alpha_composite(im.resize((256, 256), Image.LANCZOS), (20 + i * 276, 10))
    x = 20 + i * 276
    for px in (64, 32):
        sheet.alpha_composite(im.resize((px, px), Image.LANCZOS), (x, 280))
        x += px + 12
    lightbg = Image.new('RGBA', (90, 70), (225, 215, 190, 255))
    lightbg.alpha_composite(im.resize((32, 32), Image.LANCZOS), (8, 19))
    sheet.alpha_composite(lightbg, (x + 10, 280))
sheet.save(f'{OUT}/coins_preview.png')
print('ok')

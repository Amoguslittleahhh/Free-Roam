# Draws the printed things indoors: packets, cans, medicine, books, pictures, menus of the hawker stalls, notices, screens -> Assets/Resources/Art/goods.png, 8 x 16 cells of 256 pixels (see Shell.Cell in InteriorsSkins.cs for what is where).
# Everything is made up here: no brand of the real world.   python -X utf8 Tools/make_goods.py
import math, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter
S = 512; OUT = 256; F = "C:/Windows/Fonts/"; random.seed(65)
def font(n, s): return ImageFont.truetype(F + {"b": "arialbd.ttf", "r": "arial.ttf", "i": "impact.ttf", "g": "georgiab.ttf", "s": "segoeuib.ttf", "k": "ariblk.ttf", "c": "comicbd.ttf", "n": "ARIALNB.TTF"}[n], s)
sheet = Image.new("RGB", (8 * OUT, 16 * OUT), (120, 120, 120))
def put(col, row, im): sheet.paste(im.resize((OUT, OUT), Image.LANCZOS), (col * OUT, row * OUT))
def new(c): im = Image.new("RGB", (S, S), c); return im, ImageDraw.Draw(im)
def fit(d, box, t, f, c, stroke=0, sc=None):
    x0, y0, x1, y1 = box; s = int((y1 - y0) * 1.25); lines = t.split("\n")
    while s > 6:
        ft = font(f, s); w = max(d.textlength(l, font=ft) for l in lines); h = s * 1.02 * len(lines)
        if w <= x1 - x0 and h <= (y1 - y0) * 1.12: break
        s -= 2
    y = (y0 + y1) / 2 - s * 1.02 * (len(lines) - 1) / 2
    for l in lines: d.text(((x0 + x1) / 2, y), l, font=ft, fill=c, anchor="mm", stroke_width=stroke, stroke_fill=sc); y += s * 1.02
def grad(a, b, vert=True):
    im = Image.new("RGB", (S, S)); d = ImageDraw.Draw(im)
    for k in range(S):
        t = k / (S - 1); c = tuple(int(a[i] + (b[i] - a[i]) * t) for i in range(3)); d.line([(0, k), (S, k)] if vert else [(k, 0), (k, S)], fill=c)
    return im, d
def rays(d, cx, cy, c, n=24, r=700):
    for i in range(0, n, 2): a, b = i * 2 * math.pi / n, (i + 1) * 2 * math.pi / n; d.polygon([(cx, cy), (cx + math.cos(a) * r, cy + math.sin(a) * r), (cx + math.cos(b) * r, cy + math.sin(b) * r)], fill=c)
def bowl(d, cx, cy, r, rim, inside, bits, n=40, seed=1):
    q = random.Random(seed); d.ellipse([cx - r, cy - r * .62, cx + r, cy + r * .62], fill=rim); d.ellipse([cx - r * .88, cy - r * .53, cx + r * .88, cy + r * .53], fill=inside)
    for i in range(n):
        a, k = q.uniform(0, 6.283), math.sqrt(q.random()) * .74; x, y = cx + math.cos(a) * k * r, cy + math.sin(a) * k * r * .58; c = q.choice(bits); w = q.uniform(.05, .14) * r; d.ellipse([x - w, y - w * .6, x + w, y + w * .6], fill=c, outline=tuple(int(v * .7) for v in c))
def noodles(d, cx, cy, r, c, n=36, seed=3):
    q = random.Random(seed)
    for i in range(n): a = q.uniform(0, 6.28); x, y = cx + math.cos(a) * r * .4 * q.random(), cy + math.sin(a) * r * .25 * q.random(); w = q.uniform(.2, .42) * r; d.arc([x - w, y - w * .55, x + w, y + w * .55], q.uniform(0, 360), q.uniform(200, 560), fill=c, width=max(3, int(r * .03)))

# ---------- rows 0 and 1: packets and boxes ----------
R, Y, B, G, O, P, W, K, T, C = (196, 30, 34), (246, 190, 30), (24, 74, 156), (22, 122, 66), (236, 112, 26), (120, 40, 120), (246, 244, 236), (24, 24, 28), (30, 146, 150), (250, 240, 214)
pk = [("MAMAK\nMEE", "instant noodles, 5 packs", R, Y, "bowl"), ("KOPI O", "24 bags, dark roast", (62, 34, 20), Y, "cup"), ("SEA CRISP", "prawn crackers", O, W, "waves"), ("RAINTREE", "jasmine rice 5 kg", G, C, "leaf"), ("TEH TARIKU", "80 tea bags", (176, 96, 24), W, "cup"), ("CRUNCH-A", "corn flakes", Y, R, "sun"), ("KOKO JAGA", "malt drink powder", G, Y, "swoosh"), ("GULA", "fine sugar 1 kg", W, B, "dots"),
      ("WAH BISCUIT", "cream crackers", B, Y, "round"), ("SNOWY", "washing powder", (70, 150, 220), W, "stars"), ("KAYA KING", "coconut jam wafers", (70, 130, 60), C, "round"), ("SAMBAL\nCHIPS", "extra hot", K, R, "flame"), ("SOFTI", "tissues, 200 sheets", (238, 180, 196), P, "leaf"), ("OAT & GO", "breakfast bars", (208, 160, 96), (90, 50, 24), "sun"), ("DURI-YUM", "durian candy", (214, 206, 70), G, "spike"), ("PEANUT\nPAPA", "roasted, salted", (240, 214, 150), R, "dots")]
for i, (n, sub, a, b, g) in enumerate(pk):
    im, d = grad(tuple(min(255, int(v * 1.12) + 8) for v in a), tuple(int(v * .82) for v in a)); lum = sum(a) / 3; ink = W if lum < 150 else K
    if g == "sun": rays(d, 256, 330, tuple(min(255, int(v * 1.14) + 14) for v in a))
    if g == "waves": [d.arc([-120 + k * 90, 250 + j * 34, 0 + k * 90, 330 + j * 34], 0, 180, fill=b, width=9) for k in range(8) for j in range(5)]
    if g == "bowl": bowl(d, 256, 372, 176, W, (214, 120, 36), [(250, 220, 120), (90, 160, 60), (230, 90, 50)], 26, i); noodles(d, 256, 360, 170, (250, 218, 120))
    if g == "cup": d.rounded_rectangle([150, 280, 340, 450], 34, fill=W); d.arc([310, 310, 400, 410], -90, 90, fill=W, width=22); d.ellipse([160, 264, 330, 310], fill=(70, 36, 18))
    if g == "leaf": [d.ellipse([180 + 70 * math.cos(k) - 26, 370 + 60 * math.sin(k) - 64, 180 + 70 * math.cos(k) + 100, 370 + 60 * math.sin(k) + 26], fill=tuple(int(v * (.8 + .1 * (k % 3))) for v in b)) for k in range(6)]
    if g == "swoosh": d.polygon([(0, 420), (512, 250), (512, 330), (0, 500)], fill=b); d.polygon([(0, 512), (512, 350), (512, 380), (120, 512)], fill=W)
    if g == "dots": [d.ellipse([x + (y // 64 % 2) * 32, y, x + 26 + (y // 64 % 2) * 32, y + 26], fill=b) for x in range(20, 480, 64) for y in range(270, 470, 32)]
    if g == "round": d.ellipse([126, 236, 386, 496], fill=(222, 170, 96)); d.ellipse([144, 254, 368, 478], outline=(180, 124, 60), width=8); [d.ellipse([256 + math.cos(k) * 70 - 7, 366 + math.sin(k) * 70 - 7, 256 + math.cos(k) * 70 + 7, 366 + math.sin(k) * 70 + 7], fill=(150, 96, 40)) for k in range(7)]
    if g == "stars": [d.regular_polygon((random.randint(30, 480), random.randint(250, 480), random.randint(8, 30)), 4, rotation=random.randint(0, 90), fill=W) for _ in range(26)]
    if g == "flame": [d.polygon([(256 - w, 480), (256 + w, 480), (256 + w * .5, 380), (256 + (k % 3 - 1) * 16, 480 - h), (256 - w * .6, 390)], fill=c) for k, (w, h, c) in enumerate([(150, 260, R), (100, 190, O), (56, 120, Y)])]
    if g == "spike": d.ellipse([140, 250, 372, 480], fill=(150, 150, 40)); [d.regular_polygon((256 + math.cos(k * .7) * (30 + k * 3) , 365 + math.sin(k * .7) * (30 + k * 2.6), 20), 3, rotation=k * 40, fill=(190, 186, 60)) for k in range(26)]
    d.rounded_rectangle([26, 34, 486, 208], 40, fill=b if sum(b) != sum(ink) else K); fit(d, (46, 50, 466, 196), n, "k", a if abs(sum(a) - sum(b)) > 220 else K if sum(b) > 380 else W, 0); fit(d, (40, 214, 472, 246), sub, "b", ink); d.rectangle([0, 494, S, S], fill=tuple(int(v * .6) for v in a)); put(i % 8, i // 8, im)

# ---------- row 2: cans, once around (the front is the middle) ----------
cans = [("KILAT", "energy drink", (18, 40, 120), (250, 220, 40), "bolt"), ("HARIMAU", "MAX", K, O, "stripes"), ("KILAT\nZERO", "no sugar", (190, 198, 206), (30, 90, 170), "bolt"), ("KOLA\nMERAH", "", R, W, "swirl"), ("LIMAU", "lemon lime", (40, 150, 70), Y, "dots"), ("RAFFLE\nLAGER", "beer", (20, 82, 52), (226, 190, 96), "ring"), ("KELAPA", "coconut water", (226, 238, 236), (30, 120, 90), "leaf"), ("PIPING", "sardines", (208, 40, 36), Y, "ring")]
for i, (n, sub, a, b, g) in enumerate(cans):
    im, d = grad(a, tuple(int(v * .75) for v in a))
    if g == "bolt": [d.polygon([(256 + s * 200 + 20, 40), (256 + s * 200 - 60, 280), (256 + s * 200 - 6, 270), (256 + s * 200 - 40, 480), (256 + s * 200 + 60, 220), (256 + s * 200 + 6, 230)], fill=b) for s in (-1, 1)]
    if g == "stripes": [d.polygon([(x, 0), (x + 34, 0), (x + 10 + (x // 60 % 2) * 40, 200 + (x // 60 % 3) * 60), (x - 8, 0)], fill=b) for x in range(0, 512, 52)]; [d.polygon([(x, 512), (x + 34, 512), (x + 20, 340 + (x // 60 % 3) * 40)], fill=b) for x in range(10, 512, 52)]
    if g == "swirl": d.polygon([(0, 330), (120, 290), (260, 340), (400, 390), (512, 330), (512, 390), (400, 450), (250, 400), (110, 350), (0, 390)], fill=b)
    if g == "dots": [d.ellipse([x, y, x + k, y + k], fill=b) for x, y, k in [(random.randint(0, 480), random.randint(0, 480), random.randint(10, 44)) for _ in range(46)]]
    if g == "ring": d.rectangle([0, 60, S, 84], fill=b); d.rectangle([0, 430, S, 454], fill=b)
    if g == "leaf": [d.ellipse([x, 380 + (x // 40 % 2) * 30, x + 90, 420 + (x // 40 % 2) * 40], fill=b) for x in range(0, 512, 60)]
    d.rounded_rectangle([116, 130, 396, 372], 26, fill=a) if g in ("stripes", "dots") else None
    fit(d, (124, 140, 388, 310 if sub else 360), n, "i", b, 5, K if sum(b) > 420 else W); fit(d, (130, 318, 382, 362), sub, "b", b) if sub else None; put(i, 2, im)

# ---------- row 3: bottles, then medicine ----------
for i, (n, sub, a, b) in enumerate([("BUKIT AIR", "drinking water", (226, 240, 250), (28, 100, 180)), ("ISO-GO", "isotonic", (30, 110, 200), W), ("SOYA BEAN", "less sugar", (244, 234, 200), G), ("KICAP MANIS", "sweet soy sauce", (90, 24, 20), Y)]):
    im, d = grad(a, tuple(int(v * .86) for v in a)); d.polygon([(0, 380), (180, 300), (330, 360), (512, 280), (512, 440), (0, 460)], fill=b); fit(d, (90, 110, 422, 250), n, "k", b); fit(d, (110, 256, 402, 292), sub, "b", b); put(i, 3, im)
for i, (n, sub, a) in enumerate([("NURPAIN", "20 tablets, 500 mg", (208, 40, 60)), ("TAMPAL", "waterproof plasters", (240, 150, 60)), ("FIRST AID", "kit for the home", (30, 140, 80)), ("VITAMIN C", "1000 mg, 30 tablets", (246, 140, 20))]):
    im, d = new((248, 248, 246)); d.rectangle([0, 0, S, 120], fill=a); d.rectangle([0, 440, S, S], fill=a); fit(d, (30, 150, 482, 290), n, "k", a); fit(d, (40, 310, 472, 352), sub, "r", (60, 60, 64)); d.rectangle([232, 14, 280, 106], fill=W); d.rectangle([210, 36, 302, 84], fill=W); put(4 + i, 3, im)

# ---------- row 4: backs of books (eight in a cell), then magazines ----------
titles = "THE LAST TRAM|HARBOUR LIGHTS|OF RAIN AND RICE|TEN STOREYS|A MANGO SEASON|THE KAMPONG YEARS|NIGHT FERRY|ORCHIDS|SALT ROAD|TIDES|SMALL ISLAND|LETTERS HOME|CLAY AND SMOKE|THE LIFT|PEPPER|STREET 21|HISTORY OF TIN|MONSOON|QUIET BLOCK|GECKO|TIFFIN|THE BUS UNCLE|BLUE TILES|SUGAR".split("|")
for c in range(3):
    im, d = new(K)
    for k in range(8):
        a = random.choice([(128, 36, 32), (36, 66, 108), (48, 92, 62), (184, 158, 108), (88, 56, 88), (210, 206, 190), (180, 98, 42), (44, 46, 52), (30, 110, 116), (222, 186, 70)]); x = k * 64; ink = W if sum(a) < 400 else K; d.rectangle([x, 0, x + 63, S], fill=a); d.line([x, 0, x, S], fill=tuple(int(v * .5) for v in a), width=5); d.line([x + 60, 0, x + 60, S], fill=tuple(int(v * .7) for v in a), width=5); d.rectangle([x + 6, 40, x + 58, 48], fill=ink); d.rectangle([x + 6, 440, x + 58, 446], fill=ink)
        t = Image.new("L", (380, 50), 0); td = ImageDraw.Draw(t); fit(td, (4, 4, 376, 46), titles[c * 8 + k], random.choice("gbns"), 255); t = t.rotate(-90, expand=True); im.paste(ink, (x + 7, 58), t)
    put(c, 4, im)
for i, (n, a, b) in enumerate([("CITY EATS", (230, 90, 40), "food"), ("DRIVE", (30, 60, 130), "car"), ("RUMAH", (214, 196, 160), "house"), ("ASIA NOW", (180, 26, 30), "sky"), ("PIXEL", (90, 40, 150), "game")]):
    im, d = grad(tuple(min(255, v + 40) for v in a), tuple(int(v * .7) for v in a))
    if b == "food": bowl(d, 256, 320, 190, W, (200, 80, 30), [(250, 210, 110), (80, 150, 60), (240, 120, 80)], 40)
    if b == "car": d.rounded_rectangle([70, 300, 442, 390], 40, fill=R); d.polygon([(140, 305), (200, 230), (330, 230), (390, 305)], fill=(150, 190, 220)); [d.ellipse([x, 350, x + 80, 430], fill=K, outline=(180, 180, 180), width=12) for x in (110, 320)]
    if b == "house": d.rectangle([90, 240, 420, 440], fill=(150, 100, 60)); d.rectangle([120, 330, 300, 430], fill=(90, 130, 130)); d.ellipse([320, 250, 400, 330], fill=(250, 226, 150))
    if b == "sky": [d.rectangle([x, 470 - h, x + 40, 512], fill=(40, 44, 60)) for x, h in zip(range(0, 512, 44), [random.randint(80, 280) for _ in range(12)])]
    if b == "game": [d.rectangle([x * 32, y * 32, x * 32 + 28, y * 32 + 28], fill=random.choice([Y, T, (240, 80, 140), W])) for x in range(4, 12) for y in range(7, 14) if random.random() < .5]
    fit(d, (20, 16, 492, 120), n, "k", W, 3, K); [fit(d, (24, 140 + k * 26, 300, 160 + k * 26), t, "b", W) for k, t in enumerate(["12 pages of new stalls", "What to do when it rains"])]; put(3 + i, 4, im)

# ---------- row 5: pictures for the wall ----------
im, d = grad((250, 170, 110), (90, 60, 110)); d.ellipse([200, 150, 310, 260], fill=(255, 236, 190)); [d.rectangle([x, 300 - h, x + w, 330], fill=(54, 48, 78)) for x, w, h in [(0, 60, 60), (64, 40, 120), (110, 70, 90), (190, 40, 170), (240, 50, 70), (300, 60, 140), (370, 40, 60), (420, 90, 100)]]; d.rectangle([0, 326, S, S], fill=(74, 62, 104)); [d.line([random.randint(120, 380), y, random.randint(200, 430), y], fill=(250, 190, 150), width=3) for y in range(334, 500, 9)]; put(0, 5, im.filter(ImageFilter.GaussianBlur(1.4)))
im, d = new((236, 228, 208)); [d.ellipse([256 + math.cos(k * 1.256) * 90 - 80, 220 + math.sin(k * 1.256) * 90 - 60, 256 + math.cos(k * 1.256) * 90 + 80, 220 + math.sin(k * 1.256) * 90 + 60], fill=(196, 90, 160), outline=(150, 50, 120), width=5) for k in range(5)]; d.ellipse([216, 180, 296, 260], fill=(250, 210, 90)); d.line([256, 270, 230, 500], fill=(60, 110, 50), width=12); [d.ellipse([80 + k * 200, 380, 240 + k * 200, 430], fill=(70, 130, 60)) for k in range(2)]; put(1, 5, im.filter(ImageFilter.GaussianBlur(1)))
im, d = new((228, 220, 200)); [d.rectangle(b, fill=c) for b, c in [((40, 60, 230, 330), (196, 74, 48)), ((210, 200, 420, 460), (36, 74, 92)), ((300, 50, 470, 170), (226, 176, 60)), ((70, 360, 180, 470), (52, 52, 56)), ((250, 120, 290, 480), (240, 236, 226))]]; put(2, 5, im)
im, d = new((26, 70, 90)); [[d.regular_polygon((x + (y // 64 % 2) * 32, y, 30), 8, fill=c, outline=(240, 210, 140), width=3), d.regular_polygon((x + (y // 64 % 2) * 32, y, 12), 6, fill=(240, 210, 140))] for y in range(0, 560, 64) for x, c in zip(range(0, 560, 64), [(170, 60, 50), (40, 120, 110)] * 5)]; put(3, 5, im)
im, d = grad((120, 170, 200), (214, 224, 220)); d.polygon([(0, 330), (120, 200), (220, 300), (340, 170), (512, 320), (512, 380), (0, 380)], fill=(70, 100, 110)); d.rectangle([0, 370, S, S], fill=(96, 140, 150)); [d.polygon([(x, 420), (x + 90, 420), (x + 74, 446), (x + 16, 446)], fill=(80, 40, 24)) or d.polygon([(x + 44, 412), (x + 44, 310), (x + 96, 402)], fill=(236, 226, 206)) for x in (90, 300)]; put(4, 5, im.filter(ImageFilter.GaussianBlur(1.5)))
im, d = new((248, 246, 240)); d.rectangle([0, 0, S, 210], fill=(180, 40, 36)); fit(d, (40, 30, 472, 110), "DECEMBER", "g", W); fit(d, (60, 110, 452, 200), "Tan Seng Hardware", "r", W); [[fit(d, (24 + c * 68, 226 + r * 54, 80 + c * 68, 270 + r * 54), str(r * 7 + c - 1), "b", R if c == 6 else K) for c in range(7) if 0 < r * 7 + c - 1 < 32] for r in range(5)]; put(5, 5, im)
im, d = new((186, 214, 226)); q = random.Random(4); [d.polygon([(x + q.randint(-50, 50), y + q.randint(-34, 34)) for _ in range(7)], fill=(196, 178, 130)) for x, y in [(110, 150), (150, 230), (190, 330), (290, 130), (320, 230), (400, 150), (430, 210), (450, 340)] for _ in range(3)]; [d.line([0, y, S, y], fill=(150, 184, 200), width=2) for y in range(0, S, 64)]; [d.line([x, 0, x, S], fill=(150, 184, 200), width=2) for x in range(0, S, 64)]; fit(d, (120, 440, 392, 492), "THE WORLD", "g", (60, 60, 70)); put(6, 5, im)
im, d = new((30, 30, 36)); [d.ellipse([random.randint(0, 460), random.randint(20, 300), random.randint(0, 460) + 60, random.randint(300, 420)], outline=random.choice([(240, 190, 80), (200, 80, 60), (90, 160, 170)]), width=7) for _ in range(0)]; [d.arc([60 + k * 14, 70 + k * 14, 452 - k * 14, 442 - k * 14], k * 31, k * 31 + 240, fill=[(240, 190, 80), (200, 80, 60), (90, 160, 170), W][k % 4], width=9) for k in range(12)]; put(7, 5, im)

# ---------- rows 6 and 7: menu boards of the stalls ----------
menus = [("CHICKEN RICE", R, "rice", ["Steamed 4.50", "Roasted 4.50", "Half chicken 14", "Soup 1.00"]), ("LAKSA", O, "red", ["Laksa 5.50", "Extra prawn 2.00", "Cockles 1.50"]), ("SATAY", (120, 60, 20), "satay", ["Chicken 0.80", "Beef 0.90", "Mutton 0.90", "Ketupat 0.80"]), ("ROTI PRATA", (180, 120, 20), "prata", ["Plain 1.40", "Egg 2.00", "Cheese 2.60", "Teh tarik 1.70"]), ("FISH SOUP", B, "clear", ["Sliced fish 6.50", "Fried fish 6.50", "With milk 0.50"]), ("KOPI & TEH", (76, 44, 26), "cup", ["Kopi 1.40", "Teh 1.40", "Kopi peng 1.90", "Kaya toast 2.40"]), ("CARROT CAKE", K, "black", ["White 4.00", "Black 4.00", "With prawn 5.50"]), ("NASI LEMAK", G, "lemak", ["Set A wing 4.80", "Set B fish 4.80", "Otah 1.50"]),
         ("WANTON MEE", R, "noodle", ["Dry 4.80", "Soup 4.80", "Dumplings 5.00"]), ("ROJAK", (110, 60, 30), "black", ["Small 4.00", "Large 6.00"]), ("BRIYANI", (190, 90, 20), "orange", ["Chicken 7.00", "Mutton 8.50", "Fish 8.00"]), ("SUGAR CANE", (60, 130, 50), "glass", ["Plain 2.20", "With lemon 2.50", "Lime juice 2.00"]), ("CHAR KWAY\nTEOW", K, "noodle2", ["Small 5.00", "Large 6.50", "Hokkien mee 6.00"]), ("ICE KACHANG", (200, 60, 120), "ice", ["Ice kacang 3.00", "Chendol 3.00", "Mango 3.80"]), ("POPIAH", (160, 60, 60), "popiah", ["Two rolls 3.60", "Kueh pie tee 4.50"]), ("MIXED RICE", (40, 96, 120), "caifan", ["2 dishes 4.20", "3 dishes 5.00", "Extra rice 0.50"])]
for i, (n, a, g, ls) in enumerate(menus):
    im, d = grad(tuple(min(255, int(v * 1.1) + 10) for v in a), tuple(int(v * .8) for v in a)); fit(d, (20, 14, 492, 100 if "\n" not in n else 132), n, "k", Y, 4, K); cx, cy, r = 366, 300, 128; plate = (240, 240, 236)
    if g in ("rice", "lemak", "orange", "caifan"):
        bowl(d, cx, cy, r, plate, (252, 250, 240), [(255, 255, 250)], 0); rc = (250, 246, 226) if g != "orange" else (238, 170, 60); d.ellipse([cx - 80, cy - 62, cx + 14, cy + 34], fill=rc); q = random.Random(i); [d.line([x, y, x + 5, y + 2], fill=tuple(int(v * .88) for v in rc), width=3) for x, y in [(cx - 33 + q.gauss(0, 20), cy - 14 + q.gauss(0, 18)) for _ in range(50)]]
        [d.rounded_rectangle([cx + k * 21 - 14, cy - 26 + k * 5, cx + k * 21 + 14, cy + 46 + k * 3], 9, fill=(228, 190, 130) if g != "caifan" else [(170, 60, 30), (70, 130, 50), (230, 170, 60), (150, 80, 40)][k], outline=(190, 120, 60), width=4) for k in range(4)]
    elif g in ("red", "clear", "noodle", "noodle2", "black"): c = {"red": (226, 110, 40), "clear": (226, 224, 196), "noodle": (190, 120, 50), "noodle2": (96, 52, 26), "black": (110, 66, 34)}[g]; bowl(d, cx, cy, r, plate, c, [(250, 236, 210), (90, 150, 60), (240, 140, 100), (220, 180, 110)], 24, i); noodles(d, cx, cy, r, (250, 226, 160) if g != "noodle2" else (150, 88, 40), 30, i) if g != "black" else None
    elif g == "satay": bowl(d, cx, cy, r, (90, 150, 70), (110, 170, 80), [], 0); [d.line([cx - 110, cy - 40 + k * 18, cx + 110, cy - 54 + k * 18], fill=(220, 190, 130), width=5) or [d.ellipse([cx - 60 + m * 32, cy - 62 + k * 18, cx - 26 + m * 32, cy - 38 + k * 18], fill=(168, 88, 32), outline=(90, 44, 16), width=3) for m in range(4)] for k in range(6)]
    elif g == "prata": bowl(d, cx, cy, r, plate, (246, 246, 240), [], 0); [d.ellipse([cx - 90 + k * 34, cy - 56 + k * 12, cx + 50 + k * 34, cy + 24 + k * 12], fill=(232, 186, 106), outline=(180, 118, 50), width=5) for k in range(2)]
    elif g in ("cup", "glass"): d.rounded_rectangle([cx - 60, cy - 90, cx + 60, cy + 90], 22, fill=(236, 230, 210) if g == "cup" else (214, 214, 110), outline=W, width=8); d.ellipse([cx - 56, cy - 108, cx + 56, cy - 74], fill=(100, 56, 26) if g == "cup" else (230, 230, 150), outline=W, width=5)
    elif g == "ice": bowl(d, cx, cy + 40, r, plate, (240, 240, 250), [], 0); d.polygon([(cx - 90, cy + 40), (cx, cy - 110), (cx + 90, cy + 40)], fill=(250, 240, 246)); d.polygon([(cx - 60, cy - 10), (cx, cy - 110), (cx + 6, cy + 10)], fill=(226, 40, 90)); d.polygon([(cx, cy - 110), (cx + 66, cy), (cx + 10, cy + 12)], fill=(60, 170, 80))
    elif g == "popiah": bowl(d, cx, cy, r, plate, (246, 246, 240), [], 0); [d.rounded_rectangle([cx - 90, cy - 40 + k * 44, cx + 90, cy - 4 + k * 44], 18, fill=(240, 224, 190), outline=(200, 160, 110), width=4) for k in range(2)]
    y = 150
    for l in ls: a1, p = l.rsplit(" ", 1); d.text((22, y), a1, font=font("b", 28), fill=W); d.text((22, y + 28), "$" + p, font=font("k", 34), fill=Y); y += 84
    d.rectangle([0, 0, S - 1, S - 1], outline=(40, 40, 44), width=8); put(i % 8, 6 + i // 8, im)

# ---------- row 8: notices ----------
def note(c, bg, title, lines, ico=None):
    im, d = new(bg); d.rectangle([0, 0, S, 118], fill=c); fit(d, (20, 16, 492, 104), title, "k", W); ico and ico(d)
    for k, l in enumerate(lines): fit(d, (26, 360 + k * 50 if ico else 160 + k * 76, 486, 400 + k * 50 if ico else 214 + k * 76), l, "b", (40, 42, 48))
    return im
put(0, 8, note(G, (240, 246, 238), "RETURN YOUR TRAY", ["It is the law now.", "The birds thank you for", "every tray left behind."], lambda d: (d.rounded_rectangle([110, 200, 402, 320], 20, fill=(190, 90, 40)), d.ellipse([170, 170, 340, 270], fill=W, outline=(150, 150, 150), width=6))))
put(1, 8, note(R, W, "NO SMOKING", ["Fine: $1000"], lambda d: (d.ellipse([166, 140, 346, 320], outline=R, width=22), d.rectangle([190, 220, 322, 244], fill=(120, 120, 120)), d.line([196, 170, 316, 290], fill=R, width=20))))
put(2, 8, note(B, (236, 242, 250), "TOWN COUNCIL", ["Lift upgrading: Blk 412 to 420", "Water off on Tuesday, 9 to 12", "No bicycles in the corridor", "Report leaks early"]))
put(3, 8, note((214, 120, 20), (252, 244, 226), "DENGUE ALERT", ["Tip the vase. Turn the pail.", "Clear the gutter. Wear repellent"], lambda d: (d.ellipse([220, 200, 300, 260], fill=K), [d.line([260, 230, 260 + math.cos(k) * 100, 230 + math.sin(k) * 84], fill=K, width=5) for k in range(6)])))
put(4, 8, note((40, 44, 52), (250, 214, 40), "HOUSE RULES", ["Ears on. Eyes on.", "Muzzle down the lane.", "Finger off until you aim.", "No refunds."]))
put(5, 8, note(P, (248, 240, 250), "KARAOKE FRIDAY", ["Blk 215 void deck, 8 pm", "Aunties welcome", "Bring your own snacks"]))
put(6, 8, note(K, (244, 240, 230), "LOST: ONE CAT", ["Orange, fat, called Kopi", "Last seen at the fish stall", "Reward: kaya toast"], None))
im, d = new((22, 24, 28)); fit(d, (30, 40, 482, 180), "ONE MORE\nREP", "i", Y); [d.rounded_rectangle([x, 240, x + 60, 440], 14, fill=(200, 200, 206)) for x in (80, 150, 302, 372)]; d.rectangle([60, 326, 452, 352], fill=(150, 150, 156)); put(7, 8, im)

# ---------- row 9: screens ----------
im, d = grad((40, 60, 120), (150, 90, 150)); [d.rounded_rectangle([40 + c * 116, 120 + r * 116, 124 + c * 116, 204 + r * 116], 20, fill=random.choice([R, Y, G, O, T, W, (80, 160, 240)])) for c in range(4) for r in range(3)]; fit(d, (150, 30, 362, 96), "10:28", "s", W); put(0, 9, im)
im, d = new((238, 240, 244)); d.rectangle([0, 0, S, 44], fill=(52, 60, 74)); d.rectangle([0, 44, 110, S], fill=(214, 220, 228)); [d.rectangle([126, 64 + k * 26, 126 + random.randint(140, 360), 76 + k * 26], fill=(130, 140, 154)) for k in range(16)]; put(1, 9, im)
im, d = new((250, 250, 250)); d.rectangle([0, 0, S, 40], fill=(24, 120, 76)); [d.line([0, 40 + k * 27, S, 40 + k * 27], fill=(200, 206, 210), width=2) for k in range(18)]; [d.line([k * 64, 40, k * 64, S], fill=(200, 206, 210), width=2) for k in range(9)]; [d.rectangle([c * 64 + 10, 50 + r * 27, c * 64 + random.randint(24, 54), 60 + r * 27], fill=(90, 96, 104)) for c in range(8) for r in range(17) if random.random() < .7]; put(2, 9, im)
im, d = grad((16, 60, 110), (240, 150, 70)); d.polygon([(0, 400), (150, 300), (280, 380), (400, 280), (512, 360), (512, 512), (0, 512)], fill=(20, 40, 50)); d.ellipse([330, 200, 400, 270], fill=(255, 230, 170)); put(3, 9, im)
im, d = new((20, 24, 32)); d.rectangle([0, 60, S, 330], fill=(40, 110, 60)); d.ellipse([190, 130, 322, 262], outline=W, width=6); d.line([256, 60, 256, 330], fill=W, width=5); [d.ellipse([x, y, x + 20, y + 30], fill=c) for x, y, c in [(random.randint(20, 470), random.randint(80, 290), random.choice([R, W])) for _ in range(16)]]; fit(d, (30, 360, 482, 430), "LIONS 2 : 1 TIGERS", "k", Y); put(4, 9, im)
im, d = new((14, 18, 30)); d.rectangle([0, 0, S, 70], fill=R); fit(d, (20, 10, 492, 62), "NEWS NOW", "k", W); [d.rectangle([x, 300 - h, x + 36, 300], fill=(60, 80, 120)) for x, h in zip(range(20, 500, 42), [random.randint(60, 190) for _ in range(12)])]; d.rectangle([0, 390, S, 470], fill=B); fit(d, (20, 400, 492, 460), "Heavy rain expected in the afternoon", "b", W); put(5, 9, im)
im, d = new((6, 20, 12)); [d.line([(x, 256 + (0 if x % 128 > 40 else [0, -20, 0, 30, -170, 110, 0, -34, 0][(x % 128) // 5 % 9])) for x in range(0, 516, 5)], fill=(80, 250, 130), width=7)]; fit(d, (330, 30, 496, 120), "72", "k", (80, 250, 130)); fit(d, (330, 370, 496, 450), "98%", "k", (90, 190, 250)); put(6, 9, im)
im, d = new((230, 236, 240)); fit(d, (40, 30, 472, 110), "NOW SERVING", "b", B); fit(d, (40, 130, 472, 400), "0214", "k", R); fit(d, (60, 420, 452, 480), "Counter 3", "b", K); put(7, 9, im)

# ---------- row 10: for the school, the library, the gun shop, the shelves' price cards ----------
im, d = new((250, 248, 240)); [d.rectangle([20 + c * 26, 60 + r * 46, 43 + c * 26, 102 + r * 46], fill=random.choice([(240, 180, 90), (150, 200, 220), (220, 150, 160), (170, 210, 150)]), outline=K) for r in range(8) for c in range(18) if not (r == 0 and 0 < c < 17) and not (r in (1, 2) and 1 < c < 12)]; fit(d, (100, 8, 412, 54), "PERIODIC TABLE", "b", K); put(0, 10, im)
im, d = new((28, 62, 52)); [d.text((30, 30 + k * 70), t, font=font("c", 44), fill=(232, 236, 226)) for k, t in enumerate(["Science fair today!", "E = m c2", "a2 + b2 = c2", "Homework: p. 42", "Clean the board", "Ms Lim, 3B"])]; put(1, 10, im)
im, d = new((236, 226, 204)); d.line([256, 40, 256, 480], fill=(190, 180, 160), width=4); [[d.line([x, 60 + k * 18, x + random.randint(150, 200), 60 + k * 18], fill=(90, 86, 80), width=4) for k in range(23)] for x in (30, 280)]; put(2, 10, im)
im, d = new((94, 100, 60)); fit(d, (30, 40, 482, 150), "9 x 19 mm", "k", (236, 226, 180)); fit(d, (30, 180, 482, 280), "50 ROUNDS", "k", (236, 226, 180)); fit(d, (30, 320, 482, 380), "FMJ 8.0 g  LOT 04", "b", (236, 226, 180)); d.rectangle([20, 20, 492, 492], outline=(236, 226, 180), width=6); put(3, 10, im)
im, d = new((120, 84, 50)); fit(d, (30, 60, 482, 190), "7.62 x 39", "k", K); fit(d, (30, 220, 482, 320), "440 PCS", "k", K); fit(d, (30, 360, 482, 430), "KEEP DRY", "b", K); d.rectangle([14, 14, 498, 498], outline=K, width=5); put(4, 10, im)
im, d = new((250, 250, 246)); [[d.rectangle([x, y, x + 120, y + 78], fill=random.choice([W, W, (255, 236, 80), (255, 90, 80)]), outline=(160, 160, 160), width=2), fit(d, (x + 8, y + 8, x + 112, y + 44), "$%d.%d0" % (random.randint(1, 12), random.randint(0, 9)), "k", K), [d.line([x + 10 + k * 6, y + 52, x + 10 + k * 6, y + 70], fill=K, width=random.choice([1, 2, 3])) for k in range(16)]] for x in range(4, 500, 127) for y in range(4, 500, 85)]; put(5, 10, im)
im, d = grad((250, 200, 70), (240, 120, 40)); fit(d, (20, 40, 492, 200), "OFFER", "i", R, 6, W); fit(d, (20, 220, 492, 440), "2 for $5", "k", W, 6, R); put(6, 10, im)
im, d = new((60, 40, 26)); [d.rectangle([0, y, S, y + 56], fill=tuple(int(v * random.uniform(.85, 1.1)) for v in (124, 84, 50))) for y in range(0, S, 62)]; fit(d, (50, 120, 462, 260), "BACK ROOM", "i", (226, 206, 160)); fit(d, (50, 280, 462, 390), "cash only", "c", (226, 206, 160)); put(7, 10, im)
sheet.save("Assets/Resources/Art/goods.png"); print("goods.png", sheet.size)

# ---------- the paper on the shooting range: a figure with rings that count, 60 x 90 cm ----------
w, h = 1024, 1536; im = Image.new("RGB", (w, h), (232, 226, 208)); d = ImageDraw.Draw(im); px = w / 0.60; cx, cy = w / 2, h * 0.52
body = [(0, 0)]; dark = (38, 40, 44); d.ellipse([cx - .085 * px, cy - .40 * px, cx + .085 * px, cy - .19 * px], fill=dark); d.rectangle([cx - .045 * px, cy - .25 * px, cx + .045 * px, cy - .15 * px], fill=dark); d.rounded_rectangle([cx - .235 * px, cy - .175 * px, cx + .235 * px, h + 60], int(.09 * px), fill=dark)
for k, r in enumerate([.20, .16, .12, .08, .04]):
    d.ellipse([cx - r * px, cy - r * px, cx + r * px, cy + r * px], outline=(236, 232, 220), width=5); n = str(6 + k); ft = font("b", 40)
    if k < 4: [d.text((cx + s * (r - .02) * px, cy), n, font=ft, fill=(236, 232, 220), anchor="mm") for s in (-1, 1)]; [d.text((cx, cy + s * (r - .02) * px), n, font=ft, fill=(236, 232, 220), anchor="mm") for s in (-1, 1)]
d.ellipse([cx - .02 * px, cy - .02 * px, cx + .02 * px, cy + .02 * px], outline=(236, 232, 220), width=4); d.text((cx, cy), "10", font=font("b", 30), fill=(236, 232, 220), anchor="mm"); d.ellipse([cx - .045 * px, cy - .335 * px, cx + .045 * px, cy - .245 * px], outline=(236, 232, 220), width=5); d.text((cx, cy - .29 * px), "10", font=font("b", 34), fill=(236, 232, 220), anchor="mm")
d.rectangle([14, 14, w - 15, h - 15], outline=(120, 116, 104), width=4); d.text((40, 40), "BACK ROOM RANGE", font=font("k", 34), fill=(90, 86, 78)); d.text((40, 84), "Rings 4 cm apart", font=font("r", 28), fill=(90, 86, 78)); d.text((w - 40, 40), "No. 7", font=font("k", 34), fill=(90, 86, 78), anchor="ra"); im.save("Assets/Resources/Art/target.png"); print("target.png", im.size)

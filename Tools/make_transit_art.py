# Makes the lettering and the printed matter of trains, stations and buses:
#   Resources/Art/transit.png    letters with capitals and small ones, two rows for each pair of colours (Print.Write in Life/TransitArt.cs)
#   Resources/Art/transitpics.png  pictograms, notices, the line map and posters (made-up names)
# and prints the tables TransitArt.cs needs. Everything is drawn here; nothing is taken from anywhere.
import math
from PIL import Image, ImageDraw, ImageFont, ImageFilter
F = "C:/Windows/Fonts/"; SEMI, BOLD, REG = F + "seguisb.ttf", F + "segoeuib.ttf", F + "segoeui.ttf"
CH = ["ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789$", "abcdefghijklmnopqrstuvwxyz&'-.,/#():+!? "]
PAIRS = [((250, 250, 248), (38, 42, 46)), ((24, 26, 28), (244, 244, 240)), ((22, 22, 22), (250, 196, 30)), ((255, 255, 255), (199, 41, 36)), ((255, 170, 60), (10, 10, 11))]   # ink, ground; the last one is a lamp display
W, H, ROW, CAP = 2048, 1024, 100, 60; f = ImageFont.truetype(SEMI, 400); T, B = f.getbbox("H")[1], f.getbbox("H")[3]; k = 1.0 / (B - T)
X, WID = [], []
for r in CH:
    wide = [f.getlength(c) * k for c in r]; px = min(CAP * 1.12, (W - 4) / sum(wide)); xs = [0.0]
    for w in wide: xs.append(xs[-1] + w * px)
    X.append([round(x) for x in xs]); WID.append(wide)
img = Image.new("RGB", (W, H))
for p, (ink, ground) in enumerate(PAIRS):
    for r, row in enumerate(CH):
        m = Image.new("L", (W, ROW), 0)
        for i, c in enumerate(row):
            w = X[r][i + 1] - X[r][i]; g = Image.new("L", (max(1, int(f.getlength(c))), int((B - T) * ROW / CAP)), 0); ImageDraw.Draw(g).text((0, (B - T) * 0.24 - T), c, font=f, fill=255); m.paste(g.resize((max(1, w), ROW), Image.LANCZOS), (X[r][i], 0))
        if p == 4:   # round lamps on a grid
            D = 5; d = Image.new("L", (W, ROW), 0); q = ImageDraw.Draw(d); s = m.load()
            for y in range(D // 2, ROW, D):
                for x in range(D // 2, W, D):
                    if s[x, y] > 105: q.ellipse((x - 2, y - 2, x + 2, y + 2), fill=255)
            m = d
        img.paste(Image.composite(Image.new("RGB", (W, ROW), ink), Image.new("RGB", (W, ROW), ground), m), (0, (p * 2 + r) * ROW))
img.save("Assets/Resources/Art/transit.png")
for r in range(2): print("row", r, "x:", ", ".join(map(str, X[r]))); print("row", r, "w:", ", ".join(str(round(w * 100)) for w in WID[r]))

# ---------- pictures ----------
S = 3; N = 2048; pics = Image.new("RGB", (N, N), (238, 238, 234)); names = []
def font(size, file=SEMI): return ImageFont.truetype(file, int(size))
def put(name, x, y, w, h, draw):
    im = Image.new("RGB", (w * S, h * S), (255, 255, 255)); draw(im, ImageDraw.Draw(im), w * S, h * S); pics.paste(im.resize((w, h), Image.LANCZOS), (x, y)); names.append((name, x, y, w, h))
def mid(d, x, y, s, fnt, fill, anchor="mm"): d.text((x, y), s, font=fnt, fill=fill, anchor=anchor)
WHITE, INK, RED, GREY, YEL, BLUE, GREEN = (250, 250, 248), (24, 26, 28), (199, 41, 36), (38, 42, 46), (250, 196, 30), (20, 74, 150), (18, 116, 72)
def ground(d, w, h, c, r=0.10): d.rectangle((0, 0, w, h), fill=c)
def man(d, x, y, u, c, arms=True):   # a standing figure, u = its height, x its middle, y its feet
    d.ellipse((x - u * .085, y - u, x + u * .085, y - u * .83), fill=c); d.rounded_rectangle((x - u * .14, y - u * .80, x + u * .14, y - u * .42), u * .05, fill=c); d.rectangle((x - u * .115, y - u * .5, x - u * .015, y), fill=c); d.rectangle((x + u * .015, y - u * .5, x + u * .115, y), fill=c)
    if arms: d.rounded_rectangle((x - u * .205, y - u * .79, x - u * .155, y - u * .42), u * .025, fill=c); d.rounded_rectangle((x + u * .155, y - u * .79, x + u * .205, y - u * .42), u * .025, fill=c)
def ban(d, w, h):
    t = int(w * .075); d.ellipse((w * .06, h * .06, w * .94, h * .94), outline=RED, width=t); a = math.radians(45); r = w * .42; d.line((w / 2 - r * math.cos(a), h / 2 - r * math.sin(a), w / 2 + r * math.cos(a), h / 2 + r * math.sin(a)), fill=RED, width=t)
def icon(bg, fn):
    def go(im, d, w, h): ground(d, w, h, bg); fn(d, w, h)
    return go
def train(d, w, h, c=WHITE, hole=RED):
    d.rounded_rectangle((w * .24, h * .12, w * .76, h * .74), w * .13, fill=c); d.rounded_rectangle((w * .31, h * .24, w * .69, h * .47), w * .04, fill=hole); d.rectangle((w * .40, h * .165, w * .60, h * .195), fill=hole)
    for x in (.35, .65): d.ellipse((w * (x - .045), h * .56, w * (x + .045), h * .65), fill=hole)
    d.line((w * .36, h * .76, w * .24, h * .90), fill=c, width=int(w * .05)); d.line((w * .64, h * .76, w * .76, h * .90), fill=c, width=int(w * .05)); d.line((w * .29, h * .84, w * .71, h * .84), fill=c, width=int(w * .04))
def bus(d, w, h):
    c, o = WHITE, GREEN; d.rounded_rectangle((w * .20, h * .14, w * .80, h * .76), w * .07, fill=c); d.rectangle((w * .27, h * .28, w * .73, h * .52), fill=o); d.rectangle((w * .34, h * .185, w * .66, h * .225), fill=o)
    for x in (.31, .69): d.ellipse((w * (x - .045), h * .59, w * (x + .045), h * .68), fill=o); d.rectangle((w * (x - .06), h * .76, w * (x + .06), h * .86), fill=c)
    for x in (.13, .83): d.rectangle((w * x, h * .30, w * (x + .04), h * .46), fill=c)
def lift(d, w, h):
    d.rectangle((w * .16, h * .30, w * .84, h * .90), outline=WHITE, width=int(w * .04))
    for x in (.33, .5, .67): man(d, w * x, h * .85, h * .46, WHITE, False)
    d.polygon([(w * .34, h * .24), (w * .42, h * .10), (w * .50, h * .24)], fill=WHITE); d.polygon([(w * .52, h * .10), (w * .68, h * .10), (w * .60, h * .24)], fill=WHITE)
def esc(d, w, h):
    d.line((w * .10, h * .84, w * .28, h * .84), fill=WHITE, width=int(w * .09)); d.line((w * .26, h * .84, w * .72, h * .44), fill=WHITE, width=int(w * .09)); d.line((w * .70, h * .44, w * .90, h * .44), fill=WHITE, width=int(w * .09)); man(d, w * .50, h * .58, h * .42, WHITE, False); d.polygon([(w * .70, h * .10), (w * .90, h * .10), (w * .90, h * .30)], fill=WHITE)
def stairs(d, w, h):
    p = [(w * .10, h * .88)];
    for i in range(5): p += [(w * (.10 + i * .16), h * (.76 - i * .13)), (w * (.26 + i * .16), h * (.76 - i * .13))]
    d.polygon(p + [(w * .90, h * .88)], fill=WHITE); man(d, w * .42, h * .50, h * .40, WHITE, False)
def wheel(d, w, h):
    t = int(w * .065); d.ellipse((w * .40, h * .08, w * .54, h * .22), fill=WHITE); d.line((w * .47, h * .24, w * .49, h * .54, w * .70, h * .54, w * .80, h * .80), fill=WHITE, width=t, joint="curve"); d.line((w * .48, h * .37, w * .66, h * .37), fill=WHITE, width=t); d.arc((w * .22, h * .42, w * .68, h * .88), 40, 268, fill=WHITE, width=t)
def seat(extra):
    def go(d, w, h):
        t = int(w * .09); d.ellipse((w * .38, h * .12, w * .54, h * .28), fill=WHITE); d.line((w * .46, h * .34, w * .46, h * .62, w * .68, h * .62, w * .68, h * .86), fill=WHITE, width=t, joint="curve"); d.line((w * .26, h * .38, w * .32, h * .74, w * .56, h * .74), fill=WHITE, width=int(w * .05), joint="curve"); extra(d, w, h)
    return go
def stick(d, w, h): d.line((w * .84, h * .44, w * .84, h * .88), fill=WHITE, width=int(w * .04)); d.arc((w * .74, h * .38, w * .86, h * .50), 180, 360, fill=WHITE, width=int(w * .04)); d.line((w * .50, h * .42, w * .76, h * .48), fill=WHITE, width=int(w * .06))
def belly(d, w, h): d.ellipse((w * .46, h * .38, w * .68, h * .60), fill=WHITE)
def child(d, w, h): d.ellipse((w * .58, h * .30, w * .70, h * .42), fill=WHITE); d.rounded_rectangle((w * .56, h * .43, w * .72, h * .60), w * .05, fill=WHITE)
def cup(d, w, h): d.polygon([(w * .30, h * .36), (w * .52, h * .36), (w * .48, h * .72), (w * .34, h * .72)], fill=INK); d.line((w * .44, h * .36, w * .50, h * .20), fill=INK, width=int(w * .03)); d.pieslice((w * .54, h * .42, w * .80, h * .66), 180, 360, fill=INK); d.rectangle((w * .54, h * .56, w * .80, h * .62), fill=INK); d.rounded_rectangle((w * .54, h * .64, w * .80, h * .71), w * .03, fill=INK)
def smoke(d, w, h): d.rectangle((w * .20, h * .54, w * .66, h * .63), fill=INK); d.rectangle((w * .69, h * .54, w * .78, h * .63), fill=INK); d.arc((w * .62, h * .26, w * .82, h * .48), 90, 300, fill=INK, width=int(w * .03))
def flame(d, w, h): d.polygon([(w * .50, h * .20), (w * .68, h * .52), (w * .62, h * .74), (w * .38, h * .74), (w * .32, h * .54), (w * .42, h * .44)], fill=INK); d.ellipse((w * .32, h * .46, w * .68, h * .80), fill=INK); d.ellipse((w * .43, h * .58, w * .57, h * .78), fill=WHITE)
def durian(d, w, h):
    p = [];
    for i in range(36): a = i * math.pi / 18; r = (.27 if i % 2 else .21) * w; p.append((w * .5 + r * math.cos(a), h * .53 + r * 1.05 * math.sin(a)))
    d.polygon(p, fill=INK); d.rectangle((w * .47, h * .18, w * .53, h * .32), fill=INK)
def noentry(fn): return lambda d, w, h: (fn(d, w, h), ban(d, w, h))
def arrow(deg):
    def go(d, w, h):
        a = math.radians(deg); P = [(-.34, -.06), (.06, -.06), (-.10, -.24), (.06, -.24), (.32, 0), (.06, .24), (-.10, .24), (.06, .06), (-.34, .06)]; d.polygon([(w * .5 + w * (x * math.cos(a) - y * math.sin(a)), h * .5 + h * (x * math.sin(a) + y * math.cos(a))) for x, y in P], fill=WHITE)
    return go
def info(d, w, h): mid(d, w * .5, h * .48, "i", font(h * .86, BOLD), WHITE)
def ticket(d, w, h): d.rounded_rectangle((w * .16, h * .30, w * .84, h * .72), w * .05, fill=WHITE); d.rectangle((w * .16, h * .40, w * .84, h * .48), fill=GREY); [d.arc((w * (.30 - i * .04) + w * .3, h * (.52 - i * .03), w * (.42 + i * .04) + w * .3, h * (.64 + i * .03)), -50, 50, fill=GREY, width=int(w * .02)) for i in range(3)]
def cycle(d, w, h):
    t = int(w * .045)
    for x in (.27, .73): d.ellipse((w * (x - .17), h * .46, w * (x + .17), h * .80), outline=WHITE, width=t)
    d.line((w * .27, h * .63, w * .42, h * .36, w * .66, h * .36, w * .50, h * .63, w * .27, h * .63), fill=WHITE, width=t, joint="curve"); d.line((w * .42, h * .36, w * .50, h * .63), fill=WHITE, width=t); d.line((w * .73, h * .63, w * .64, h * .28, w * .74, h * .26), fill=WHITE, width=t); d.line((w * .36, h * .32, w * .48, h * .32), fill=WHITE, width=t)
def taxi(d, w, h): d.rounded_rectangle((w * .12, h * .46, w * .88, h * .72), w * .07, fill=WHITE); d.polygon([(w * .24, h * .48), (w * .34, h * .28), (w * .66, h * .28), (w * .76, h * .48)], fill=WHITE); d.rectangle((w * .42, h * .18, w * .58, h * .28), fill=WHITE); [d.ellipse((w * (x - .08), h * .64, w * (x + .08), h * .80), fill=WHITE, outline=BLUE, width=int(w * .03)) for x in (.28, .72)]
def phone(d, w, h): d.arc((w * .22, h * .22, w * .78, h * .78), 110, 340, fill=WHITE, width=int(w * .11)); d.ellipse((w * .20, h * .56, w * .42, h * .78), fill=WHITE); d.ellipse((w * .62, h * .24, w * .84, h * .46), fill=WHITE)
def fire(d, w, h): d.rounded_rectangle((w * .36, h * .34, w * .64, h * .88), w * .08, fill=WHITE); d.rectangle((w * .45, h * .20, w * .55, h * .36), fill=WHITE); d.line((w * .50, h * .22, w * .72, h * .18), fill=WHITE, width=int(w * .05)); d.arc((w * .20, h * .24, w * .52, h * .70), 170, 280, fill=WHITE, width=int(w * .04))
def cctv(d, w, h): d.polygon([(w * .18, h * .36), (w * .70, h * .24), (w * .76, h * .46), (w * .24, h * .58)], fill=INK); d.rectangle((w * .40, h * .52, w * .47, h * .76), fill=INK); d.rectangle((w * .28, h * .74, w * .60, h * .80), fill=INK); d.ellipse((w * .74, h * .27, w * .86, h * .41), fill=INK)
def gap(d, w, h): d.rectangle((0, h * .72, w * .42, h), fill=INK); d.rectangle((w * .60, h * .72, w, h), fill=INK); man(d, w * .36, h * .70, h * .56, INK); d.line((w * .40, h * .44, w * .60, h * .66), fill=INK, width=int(w * .06))
def toilet(d, w, h): man(d, w * .29, h * .86, h * .70, WHITE); d.rectangle((w * .485, h * .14, w * .515, h * .88), fill=WHITE); man(d, w * .71, h * .86, h * .70, WHITE); d.polygon([(w * .71, h * .30), (w * .56, h * .66), (w * .86, h * .66)], fill=WHITE)
ic = [("train", RED, train), ("bus", GREEN, bus), ("lift", BLUE, lift), ("escalator", BLUE, esc), ("stairs", BLUE, stairs), ("wheelchair", BLUE, wheel), ("elderly", BLUE, seat(stick)), ("pregnant", BLUE, seat(belly)), ("child", BLUE, seat(child)), ("nofood", WHITE, noentry(cup)), ("nosmoke", WHITE, noentry(smoke)), ("noflame", WHITE, noentry(flame)), ("nodurian", WHITE, noentry(durian)),
      ("left", GREY, arrow(180)), ("right", GREY, arrow(0)), ("up", GREY, arrow(-90)), ("down", GREY, arrow(90)), ("info", BLUE, info), ("ticket", GREY, ticket), ("cycle", BLUE, cycle), ("taxi", BLUE, taxi), ("sos", RED, phone), ("fire", RED, fire), ("cctv", YEL, cctv), ("gap", YEL, gap), ("toilet", BLUE, toilet)]
C = 146
for i, (n, bg, fn) in enumerate(ic): put(n, 4 + (i % 14) * C, 4 + (i // 14) * C, 138, 138, icon(bg, fn))
STA = [("LP1", "City Hall"), ("LP2", "Casuarina"), ("LP3", "Eastwater"), ("LP4", "Pearl Bay"), ("LP5", "Terraces"), ("LP6", "Northgate"), ("LP7", "Old Town"), ("LP8", "Market Street")]
def linemap(im, d, w, h):
    ground(d, w, h, WHITE); d.rectangle((0, 0, w, h * .13), fill=GREY); mid(d, w * .03, h * .065, "Loop Line", font(h * .075, BOLD), WHITE, "lm"); mid(d, w * .97, h * .065, "Train and bus map", font(h * .05), WHITE, "rm")
    L, R, U, D = w * .27, w * .73, h * .30, h * .84; d.rectangle((w * .02, h * .16, w * .98, h * .97), fill=(232, 238, 234)); d.polygon([(w * .02, h * .97), (w * .98, h * .97), (w * .98, h * .90), (w * .02, h * .93)], fill=(176, 206, 224)); d.rounded_rectangle((L, U, R, D), w * .06, outline=RED, width=int(w * .017)); mid(d, w * .5, h * .57, "Downtown", font(h * .055), (120, 130, 126)); mid(d, w * .5, h * .955, "Harbour", font(h * .035), (60, 110, 150))
    q = [(L + (R - L) * .25, D, "u"), (L + (R - L) * .75, D, "u"), (R, D - (D - U) * .27, "r"), (R, U + (D - U) * .27, "r"), (L + (R - L) * .75, U, "o"), (L + (R - L) * .25, U, "o"), (L, U + (D - U) * .27, "l"), (L, D - (D - U) * .27, "l")]
    for (code, name), (x, y, s) in zip(STA, q):
        r = h * .026; d.ellipse((x - r, y - r, x + r, y + r), fill=WHITE, outline=INK, width=int(h * .008)); bx, by, an = (x, y + h * .078, "mm") if s == "u" else (x, y - h * .078, "mm") if s == "o" else (x + w * .025, y, "lm") if s == "r" else (x - w * .025, y, "rm"); mid(d, bx, by - h * .018, name, font(h * .044, BOLD), INK, an); mid(d, bx, by + h * .022, code, font(h * .030), RED, an)
def notice(title, lines, ics, bar=RED):
    def go(im, d, w, h):
        ground(d, w, h, WHITE); d.rectangle((0, 0, w, h * .16), fill=bar); mid(d, w * .5, h * .08, title, font(h * .072, BOLD), WHITE if bar != YEL else INK); n = len(ics); z = int(min(h * .42, w * .9 / n)); fns = {a: (b, c) for a, b, c in ic}
        for i, a in enumerate(ics): t = Image.new("RGB", (z, z), fns[a][0]); fns[a][1](ImageDraw.Draw(t), z, z); im.paste(t, (int(w * .5 + (i - n / 2) * z), int(h * .20)))
        for i, s in enumerate(lines): mid(d, w * .5, h * (.70 + i * .10), s, font(h * .062), INK)
    return go
def poster(top, big, small, c0, c1, art):
    def go(im, d, w, h):
        for y in range(h): t = y / h; d.line((0, y, w, y), fill=tuple(int(a + (b - a) * t) for a, b in zip(c0, c1)))
        art(d, w, h); mid(d, w * .5, h * .10, top, font(h * .045), WHITE); mid(d, w * .5, h * .20, big, font(min(h * .10, w * 1.5 / max(6, len(big))), BOLD), WHITE); mid(d, w * .5, h * .93, small, font(h * .034), WHITE)
    return go
def kopi(d, w, h): d.ellipse((w * .16, h * .74, w * .84, h * .84), fill=(240, 236, 224)); d.polygon([(w * .28, h * .44), (w * .72, h * .44), (w * .66, h * .78), (w * .34, h * .78)], fill=(250, 248, 240)); d.ellipse((w * .28, h * .40, w * .72, h * .48), fill=(92, 52, 28)); d.arc((w * .64, h * .48, w * .86, h * .66), -90, 100, fill=(250, 248, 240), width=int(w * .04)); [d.arc((w * (.36 + i * .1), h * .28, w * (.44 + i * .1), h * .38), 90, 270, fill=(255, 240, 220), width=int(w * .015)) for i in range(3)]; d.line((w * .30, h * .56, w * .70, h * .56), fill=(180, 40, 30), width=int(w * .012))
def bank(d, w, h): [d.rounded_rectangle((w * (.14 + i * .19), h * (.72 - .09 * i), w * (.28 + i * .19), h * .82), w * .02, fill=(255, 255, 255 - i * 30)) for i in range(4)]; d.line((w * .16, h * .62, w * .84, h * .32), fill=(255, 214, 90), width=int(w * .03))
def water(d, w, h): d.polygon([(w * .5, h * .32), (w * .70, h * .62), (w * .30, h * .62)], fill=(210, 240, 255)); d.ellipse((w * .285, h * .50, w * .715, h * .80), fill=(210, 240, 255)); d.arc((w * .36, h * .56, w * .60, h * .74), 90, 190, fill=(90, 170, 220), width=int(w * .03))
def kind(d, w, h): man(d, w * .36, h * .84, h * .50, (255, 255, 255)); man(d, w * .66, h * .84, h * .36, (255, 226, 120)); d.ellipse((w * .44, h * .30, w * .54, h * .37), fill=(255, 120, 120)); d.ellipse((w * .52, h * .30, w * .62, h * .37), fill=(255, 120, 120)); d.polygon([(w * .445, h * .345), (w * .615, h * .345), (w * .53, h * .43)], fill=(255, 120, 120))
def fruit(d, w, h): [d.ellipse((w * x, h * y, w * (x + .30), h * (y + .20)), fill=c) for x, y, c in ((.12, .50, (240, 90, 60)), (.38, .44, (250, 190, 50)), (.60, .54, (120, 170, 60)), (.28, .62, (200, 60, 110)))]
def city(d, w, h): [d.rectangle((w * (.06 + i * .11), h * (.80 - [.20, .34, .28, .46, .30, .40, .24, .32][i]), w * (.15 + i * .11), h * .84), fill=(255, 240 - i * 9, 200 - i * 12)) for i in range(8)]; d.ellipse((w * .62, h * .28, w * .80, h * .40), fill=(255, 244, 200))
Y = 4 + 2 * C + 4
put("map", 4, Y, 1016, 520, linemap); put("rules", 1028, Y, 500, 256, notice("Please do not", ["Eat or drink: fine $500", "Smoke: fine $1,000", "Bring durians"], ["nofood", "nosmoke", "noflame", "nodurian"])); put("reserved", 1536, Y, 504, 256, notice("Reserved seats", ["Please offer this seat to", "somebody who needs it more"], ["elderly", "pregnant", "child", "wheelchair"], BLUE)); put("mind", 1028, Y + 264, 500, 256, notice("Mind the gap", ["Stand behind the yellow line", "Let others get off first"], ["gap", "cctv"], YEL)); put("help", 1536, Y + 264, 504, 256, notice("Need help?", ["Press the red button to", "talk to the station staff"], ["sos", "fire", "info"]))
Y2 = Y + 528; ads = [("kopi", poster("Uncle Boon's", "Kopi first.", "At every food centre, from $1.40", (112, 58, 30), (56, 26, 16), kopi)), ("bank", poster("Tembusu Savings", "Grow slowly.", "1 % a day on up to $10,000", (14, 92, 84), (8, 48, 62), bank)), ("water", poster("Every drop counts", "Save water", "Shorter showers, fuller reservoirs", (40, 132, 190), (14, 70, 130), water)), ("kind", poster("On the Loop Line", "Give up a seat", "It costs nothing at all", (212, 88, 60), (150, 44, 60), kind)), ("fruit", poster("Market Street", "Fresh today", "Fruit, fish and flowers from 5 am", (30, 120, 74), (14, 74, 52), fruit)), ("city", poster("Night buses", "Home by bus", "Look for the number at the stop", (40, 40, 92), (150, 74, 90), city))]
for i, (n, fn) in enumerate(ads): put(n, 4 + i * 340, Y2, 332, 500, fn)
Y3 = Y2 + 508
def floorarrow(im, d, w, h): ground(d, w, h, (92, 94, 95)); [d.polygon([(w * x, h * .92), (w * x, h * .40), (w * (x - .07), h * .40), (w * (x + .06), h * .10), (w * (x + .19), h * .40), (w * (x + .12), h * .40), (w * (x + .12), h * .92)], fill=(66, 168, 84)) for x in (.10, .78)]; d.polygon([(w * .44, h * .10), (w * .56, h * .10), (w * .56, h * .62), (w * .64, h * .62), (w * .50, h * .92), (w * .36, h * .62), (w * .44, h * .62)], fill=(236, 186, 40))
def vend(im, d, w, h):
    ground(d, w, h, (34, 40, 48)); d.rounded_rectangle((w * .06, h * .05, w * .94, h * .95), w * .03, fill=(236, 240, 242)); d.rectangle((w * .06, h * .05, w * .94, h * .20), fill=RED); mid(d, w * .5, h * .125, "Top up your card", font(h * .085, BOLD), WHITE)
    for i in range(6): x, y = w * (.12 + (i % 3) * .26), h * (.27 + (i // 3) * .25); d.rounded_rectangle((x, y, x + w * .23, y + h * .20), w * .02, fill=BLUE); mid(d, x + w * .115, y + h * .10, "$" + str([5, 10, 20, 30, 40, 50][i]), font(h * .09, BOLD), WHITE)
    d.rounded_rectangle((w * .12, h * .79, w * .87, h * .90), w * .02, fill=GREEN); mid(d, w * .5, h * .845, "Hold your card here", font(h * .06), WHITE)
def tap(im, d, w, h): ground(d, w, h, (16, 60, 120)); [d.arc((w * (.5 - r), h * (.44 - r), w * (.5 + r), h * (.44 + r)), 200, 340, fill=WHITE, width=int(w * .03)) for r in (.12, .20, .28)]; d.rounded_rectangle((w * .28, h * .46, w * .72, h * .72), w * .04, fill=WHITE); mid(d, w * .5, h * .86, "Tap card", font(h * .13), WHITE)
def ok(im, d, w, h): ground(d, w, h, (10, 110, 60)); mid(d, w * .5, h * .5, "GO", font(h * .5, BOLD), WHITE)
def cam(im, d, w, h):   # keys of a lift
    ground(d, w, h, (150, 154, 158)); [(d.ellipse((w * .26, h * y, w * .74, h * (y + .20)), fill=(232, 234, 236), outline=(90, 94, 98), width=int(w * .03)), mid(d, w * .5, h * (y + .10), s, font(h * .11, BOLD), INK)) for y, s in ((.10, "2"), (.34, "1"))]; d.rectangle((w * .26, h * .64, w * .74, h * .90), fill=(20, 20, 22)); mid(d, w * .5, h * .77, "1", font(h * .20, BOLD), (255, 90, 40))
put("floor", 4, Y3, 400, 300, floorarrow); put("machine", 412, Y3, 400, 300, vend); put("tap", 820, Y3, 200, 200, tap); put("go", 1028, Y3, 200, 100, ok); put("keys", 1236, Y3, 120, 240, cam)
def bay(im, d, w, h): ground(d, w, h, (238, 238, 232)); d.rectangle((0, 0, w, h * .30), fill=GREEN); mid(d, w * .5, h * .15, "Bus stop", font(h * .17, BOLD), WHITE); mid(d, w * .5, h * .55, "Hail the bus", font(h * .13), INK); mid(d, w * .5, h * .78, "Pay by card", font(h * .11), (80, 84, 86))
put("busplate", 1364, Y3, 300, 220, bay); put("white", 1672, Y3, 60, 60, lambda im, d, w, h: ground(d, w, h, (250, 250, 248)))
pics.save("Assets/Resources/Art/transitpics.png"); pics.save("_work/look/transitpics.jpg", quality=88); img.save("_work/look/transitletters.jpg", quality=90)
print("static readonly Dictionary<string, Vector4> spots = new Dictionary<string, Vector4> { " + ", ".join('{ "%s", new Vector4(%d, %d, %d, %d) }' % n for n in names) + " };")

# ---------- floors and ceilings of the stations: tiles that repeat ----------
import numpy as np
rng = np.random.default_rng(7); n = 1024
def blur(a, r): q = np.fft.fftfreq(n); return np.fft.ifft2(np.fft.fft2(a) * np.exp(-2 * (np.pi * r) ** 2 * (q[None, :] ** 2 + q[:, None] ** 2))).real
g = rng.random((n, n)); speck = blur(g, 1.2); speck = (speck - speck.mean()) / speck.std(); cloud = blur(g, 60); cloud = (cloud - cloud.mean()) / cloud.std(); v = 0.60 + 0.030 * speck + 0.012 * cloud; T4 = n // 4   # granite, four tiles of 60 cm each way
for i in range(4):
    for j in range(4): v[i * T4:(i + 1) * T4, j * T4:(j + 1) * T4] += rng.uniform(-0.022, 0.022)
j = np.minimum(np.arange(n) % T4, T4 - np.arange(n) % T4); e = np.minimum(j[None, :], j[:, None]); v = np.where(e < 2, v * 0.62, np.where(e < 4, v * 0.9, v)); rgb = np.stack([v, v * 0.99, v * 0.965], -1); Image.fromarray((np.clip(rgb, 0, 1) * 255).astype("uint8")).save("Assets/Resources/Art/transitfloor.png")
m = 512; x = np.arange(m) % 64; c = np.full((m, m), 0.86); c *= np.where(x < 4, 0.52, np.where(x < 7, 0.8, 1.0))[None, :]; yy, xx = np.mgrid[0:m, 0:m]; hole = ((xx % 8 - 4) ** 2 + (yy % 8 - 4) ** 2 < 3.2) & ((x > 12) & (x < 58))[None, :]; c = np.where(hole, c * 0.78, c); c = np.where((yy % 512) < 3, c * 0.6, c); Image.fromarray((np.stack([c, c, c * 0.985], -1) * 255).astype("uint8")).save("Assets/Resources/Art/transitceiling.png")   # strips of white sheet metal with fine holes, 8 to a metre and a half

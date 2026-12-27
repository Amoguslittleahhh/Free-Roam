# Makes the letters of the big signs (Resources/Art/letters.png): one row for each pair of colours, all letters side by side. City writes names on buildings with them (see CityArt.Write).
# Prints the table of letter widths that CityArt.cs needs (LetterX: where each letter starts, in pixels; LetterW: true width in hundredths of a capital's height).
import sys
from PIL import Image, ImageDraw, ImageFont
CH = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789&'-.,/# "
ROWS = [((255,255,255),(196,26,32)), ((255,255,255),(18,58,140)), ((255,255,255),(12,104,66)), ((22,22,24),(250,190,34)),
        ((250,246,236),(24,26,30)), ((20,44,92),(238,238,234)), ((255,255,255),(226,92,24)), ((255,240,214),(96,34,96))]   # ink, ground
W, H, ROW = 2048, 1024, 128; CAP = 86                       # a capital is 86 px high in a row of 128: the rest keeps the rows apart in the small mip levels
f = ImageFont.truetype("C:/Windows/Fonts/ARIALNB.TTF", 400); capT, capB = f.getbbox("H")[1], f.getbbox("H")[3]; k = 1.0 / (capB - capT)
wide = [f.getlength(c) * k for c in CH]; px = W / (sum(wide) + 0.0); X = [0]
for w in wide: X.append(X[-1] + w * px)
X = [round(x) for x in X]; img = Image.new("RGB", (W, H))
for r, (ink, ground) in enumerate(ROWS):
    big = Image.new("L", (W, ROW), 0)
    for i, c in enumerate(CH):
        w = X[i + 1] - X[i]; g = Image.new("L", (max(1, int(f.getlength(c))), int((capB - capT) * ROW / CAP)), 0); ImageDraw.Draw(g).text((0, (g.height - (capB - capT)) / 2 - capT), c, font=f, fill=255)
        big.paste(g.resize((w, ROW), Image.LANCZOS), (X[i], 0))
    img.paste(Image.composite(Image.new("RGB", (W, ROW), ink), Image.new("RGB", (W, ROW), ground), big), (0, r * ROW))
img.save("Assets/Resources/Art/letters.png")
print("static readonly int[] letterX = { " + ", ".join(map(str, X)) + " };"); print("static readonly int[] letterW = { " + ", ".join(str(round(w * 100)) for w in wide) + " };")

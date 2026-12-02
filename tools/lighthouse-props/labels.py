"""Build the small replacement label atlas with Pillow and a local typeface."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageFont

root = Path(__file__).resolve().parents[2] / "Assets/_Project/Art/Props/Shared/Textures"
root.mkdir(parents=True, exist_ok=True)
source = Path(__file__).parent / "Textures/Lighthouse_Props_Collection_basecolor.jpg"
Image.open(source).resize((2048, 2048), Image.Resampling.LANCZOS).save(
    root / "LighthouseProps_Color.jpg", quality=94, subsampling=0)
image = Image.new("RGBA", (1024, 1024))
draw = ImageDraw.Draw(image)
font = "/System/Library/Fonts/Supplemental/Georgia.ttf"


def text(x, y, label, size, ink=(31, 25, 19)):
    draw.text((x, y), label, font=ImageFont.truetype(font, size), fill=ink, anchor="mm")


draw.rounded_rectangle((9, 9, 502, 133), radius=13, fill="#aba07b", outline="#362e26", width=6)
text(256, 36, "HARROW ROCK   ·   SHORTWAVE", 25)
for i, label in enumerate(("2", "4", "6", "8", "10", "12")):
    x = 48 + i * 83
    draw.line((x, 64, x, 82), fill="#30251b", width=3)
    text(x, 102, label, 22)
draw.rounded_rectangle((520, 10, 1010, 150), radius=14, fill="#3d251d", outline="#8e7659", width=5)
text(765, 80, "RESERVE FUEL", 58, "#d4c7a0")
draw.rounded_rectangle((8, 446, 510, 555), radius=12, fill="#3d251d", outline="#8e7659", width=5)
text(259, 500, "LIGHTHOUSE SERVICE", 34, "#d4c7a0")
draw.ellipse((13, 160, 239, 386), fill="#b4a47b", outline="#322820", width=8)
text(126, 206, "CHARGE", 26)
text(58, 286, "0", 21)
text(193, 286, "MAX", 19)
for i, x in enumerate((258, 500, 742)):
    draw.rounded_rectangle((x + 4, 168, x + 230, 225), radius=5, fill="#aaa082")
    text(x + 118, 196, ("A  LANTERN", "B  ROTATION", "C  AUXILIARY")[i], 25)
draw.rounded_rectangle((258, 250, 970, 410), radius=14, fill="#a69b79", outline="#423022", width=6)
text(614, 291, "HARROW ROCK LIGHTHOUSE", 40)
text(614, 353, "LANTERN  ·  ROTATION  ·  AUXILIARY", 29)
image.save(root / "LighthouseProps_Labels.png")

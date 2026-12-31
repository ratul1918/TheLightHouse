"""Cut the application icon from the login painting."""
from pathlib import Path
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter

ROOT = Path(__file__).resolve().parents[2] / "Assets/_Project"
SIZE = 1024
art = Image.open(ROOT / "Resources/Interface/WatchCoast.png").convert("RGB")
LEFT, TOP, SIDE = 1010, 6, 500
icon = art.crop((LEFT, TOP, LEFT + SIDE, TOP + SIDE)).resize((SIZE, SIZE), Image.LANCZOS)
icon = icon.filter(ImageFilter.UnsharpMask(3, 90, 2))
icon = ImageEnhance.Contrast(ImageEnhance.Brightness(icon).enhance(1.16)).enhance(1.1)

glow = Image.new("L", (SIZE, SIZE), 0)
lamp = ((1271 - LEFT) * SIZE // SIDE, (112 - TOP) * SIZE // SIDE)
ImageDraw.Draw(glow).ellipse((lamp[0] - 120, lamp[1] - 120, lamp[0] + 120, lamp[1] + 120), fill=120)
icon = Image.composite(Image.new("RGB", icon.size, (255, 196, 112)), icon, glow.filter(ImageFilter.GaussianBlur(80)))

mask = Image.new("L", (SIZE * 2, SIZE * 2), 0)
ImageDraw.Draw(mask).rounded_rectangle((0, 0, SIZE * 2 - 1, SIZE * 2 - 1), 400, fill=255)
icon.putalpha(mask.resize(icon.size, Image.LANCZOS))
(ROOT / "Art/Icon").mkdir(parents=True, exist_ok=True)
icon.save(ROOT / "Art/Icon/KeeperIcon.png")

"""Prepare the login painting for the Living Coast shader.

Reads Resources/Interface/WatchCoast.png and writes two companions beside it:
  WatchCoastNight.png  the same view with the painted beam lifted out of the sky
  WatchCoastMask.png   R water, G open sky, B lamp and window light
"""
import cv2
import numpy as np
from pathlib import Path

FOLDER = Path(__file__).resolve().parents[2] / "Assets/_Project/Resources/Interface"
art = cv2.imread(str(FOLDER / "WatchCoast.png"), cv2.IMREAD_COLOR)
H, W = art.shape[:2]


def fill(points, origin=(0, 0), scale=1.0):
    layer = np.zeros((H, W), np.uint8)
    corners = np.array([(origin[0] + x * scale, origin[1] + y * scale) for x, y in points])
    cv2.fillPoly(layer, [corners.round().astype(np.int32)], 255)
    return layer


def soft(layer, radius):
    return cv2.GaussianBlur(layer, (0, 0), radius)


left = dict(origin=(300, 600), scale=.5)
right = dict(origin=(836, 600), scale=.5)
solid = [
    # Headland, from the outer skerry to the edge of the frame.
    fill([(890, 212), (945, 188), (950, 150), (1010, 135), (1065, 138), (1075, 88), (1140, 43), (1235, 43), (1270, -20),
          (2744, -20), (2744, 340), (2300, 330), (2050, 300), (1760, 280), (1580, 258), (1450, 246), (1330, 238),
          (1180, 230), (1100, 226), (975, 226)], **left),
    fill([(485, 690), (560, 580), (588, 480), (636, 360), (700, 341), (755, 341), (880, 368), (905, 392), (943, 386),
          (1000, 346), (1070, 336), (1135, 356), (1195, 398), (1238, 441), (1292, 436), (1354, 488), (1364, 517),
          (1290, 532), (1190, 522), (1160, 547), (1060, 562), (1018, 566), (1052, 600), (1042, 632), (980, 657), (880, 690)], **left),
    fill([(385, 565), (418, 488), (490, 451), (560, 461), (592, 473), (565, 575), (440, 588)], **left),
    fill([(204, 654), (216, 612), (270, 596), (334, 622), (354, 642), (300, 658)], **left),
    fill([(1367, 374), (1436, 374), (1436, 524), (1367, 524)], **left),
    fill([(1040, 690), (1086, 640), (1096, 598), (1150, 578), (1220, 596), (1266, 590), (1264, 532), (1300, 516),
          (1420, 508), (1496, 498), (1503, 466), (1545, 454), (1590, 456), (1590, 690)], **left),
    # Pier, posts, rope and pot.
    fill([(496, 180), (690, 180), (690, 340), (840, 340), (840, 118), (984, 118), (984, 316), (1210, 325),
          (1240, 190), (1400, 30), (1690, 30), (1690, 700), (496, 700)], **right),
]
horizon = round(H * .700)
water = np.zeros((H, W), np.uint8)
water[horizon:] = 255
for part in solid:
    water[part > 0] = 0
water = soft(cv2.erode(water, np.ones((3, 3), np.uint8)), 1.6)

# Open sky, kept off the tower, the cottage and the far island.
s = W / 1600
sky = np.zeros((H, W), np.uint8)
sky[: round(H * .655)] = 255
building = fill([(1128, 480), (1140, 200), (1132, 150), (1160, 80), (1200, 18), (1228, 18), (1275, 80), (1308, 150),
                 (1296, 215), (1310, 330), (1326, 280), (1360, 280), (1362, 312), (1484, 290), (1562, 385), (1552, 415),
                 (1610, 410), (1610, 700), (690, 700), (880, 590), (1030, 480)], scale=s)
island = fill([(500, 610), (640, 568), (770, 510), (800, 510), (900, 552), (930, 640), (500, 640)], scale=s)
sky[(building > 0) | (island > 0)] = 0
sky = soft(cv2.erode(sky, np.ones((9, 9), np.uint8)), 7)

# Warm, bright pixels around the lantern, the door and the cottage window.
colour = art.astype(np.float32) / 255
warmth = np.clip((colour[..., 2] - colour[..., 0] - .16) * 2.6, 0, 1)
near = soft(cv2.bitwise_or(
    fill([(1158, 70), (1270, 70), (1282, 145), (1158, 145)], scale=s),
    cv2.bitwise_or(fill([(1330, 398), (1366, 398), (1366, 450), (1330, 450)], scale=s),
                   fill([(1160, 395), (1190, 395), (1190, 462), (1160, 462)], scale=s))), 5) / 255.
lamps = cv2.GaussianBlur(warmth * near, (0, 0), 1.2)

# Lift the beam. Rebuild the slow colour under it from the sky around, then return cloud grain from below.
beam = fill([(1176, 86), (1176, 130), (1040, 176), (820, 262), (560, 300), (400, 190), (470, -5), (780, -5), (1010, 40)], scale=s)
small = cv2.resize(art, (W // 8, H // 8), interpolation=cv2.INTER_AREA)
hole = cv2.dilate(cv2.resize(beam, (W // 8, H // 8), interpolation=cv2.INTER_NEAREST), np.ones((3, 3), np.uint8))
base = cv2.inpaint(small, hole, 9, cv2.INPAINT_NS)
base = cv2.GaussianBlur(cv2.resize(base, (W, H), interpolation=cv2.INTER_CUBIC), (0, 0), 14).astype(np.float32)
grain = art.astype(np.float32) - cv2.GaussianBlur(art, (0, 0), 26).astype(np.float32)
grain = np.repeat(grain.mean(axis=2, keepdims=True), 3, axis=2)
lift = round(H * .15)
grain = np.roll(grain, -lift, axis=0)
# Below the lantern lies the tower wall, which must not be copied into the sky.
grain *= np.clip((1090 * s - np.arange(W)) / (90 * s), 0, 1)[None, :, None]
clean = np.clip(base + grain * .8, 0, 255)
weight = soft(beam, 11)[..., None] / 255.
keep = soft(fill([(1169, 60), (1290, 60), (1310, 160), (1140, 160), (1140, 142), (1169, 136)], scale=s), 1.5)[..., None] / 255.
weight *= 1 - keep
night = art * (1 - weight) + clean * weight

cv2.imwrite(str(FOLDER / "WatchCoastNight.png"), night.round().astype(np.uint8))
cv2.imwrite(str(FOLDER / "WatchCoastMask.png"), np.dstack([(lamps * 255).round().astype(np.uint8), sky, water]))

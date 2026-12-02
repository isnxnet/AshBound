"""Build the original 32-PPU Ashbound relic sprites and short mono cues."""
import math
import random
import struct
import wave
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"
ART = ROOT / "Art/Relics"
AUDIO = ROOT / "Audio/Relics"
ART.mkdir(parents=True, exist_ok=True)
AUDIO.mkdir(parents=True, exist_ok=True)
INK = "#151422"


def draw_icon():
    image = Image.new("RGBA", (32, 32))
    return image, ImageDraw.Draw(image)


def heart(draw, shell, glow, highlight):
    draw.polygon([(16, 28), (4, 17), (4, 10), (8, 6), (13, 6), (16, 10),
                  (20, 6), (25, 7), (28, 11), (28, 16)], shell, INK, 2)
    draw.polygon([(8, 9), (13, 8), (17, 13), (22, 9), (25, 10), (25, 15),
                  (16, 24), (7, 15)], glow)
    draw.line([(7, 14), (8, 11), (12, 10)], highlight, 2)


img, d = draw_icon()
heart(d, "#70333d", "#e26e3e", "#fff0a6")
d.polygon([(15, 25), (11, 19), (15, 14), (15, 6), (20, 12), (19, 17), (23, 15),
           (22, 21)], "#ffb35c")
d.polygon([(16, 21), (16, 17), (19, 14), (19, 19)], "#fff3ad")
d.point((22, 3), "#ffb769")
img.save(ART / "ember-heart.png")

img, d = draw_icon()
d.polygon([(9, 4), (22, 3), (28, 10), (27, 23), (21, 28), (11, 27), (5, 20), (5, 10)],
          "#79617d", INK, 2)
d.polygon([(10, 7), (21, 6), (25, 11), (24, 21), (20, 25), (12, 24), (8, 19), (8, 11)], "#65a7bd")
d.polygon([(10, 7), (19, 7), (13, 16), (8, 18), (9, 11)], "#b8e4de")
d.line([(21, 7), (16, 15), (20, 16), (17, 20), (19, 26)], "#293851", 2)
d.line([(16, 15), (11, 14), (8, 18)], "#344960", 1)
d.point((23, 11), "#eef5ed")
img.save(ART / "fractured-mirror.png")

img, d = draw_icon()
d.polygon([(9, 5), (20, 5), (20, 17), (27, 19), (29, 24), (26, 28),
           (7, 28), (5, 24), (8, 17)], "#554663", INK, 2)
d.polygon([(10, 7), (18, 7), (17, 20), (25, 21), (26, 24), (10, 24)], "#8b788a")
d.line([(9, 11), (18, 11)], "#ccad87", 2)
d.polygon([(8, 11), (3, 19), (10, 18), (4, 28), (16, 16), (9, 17), (14, 9)], "#f3d67e")
img.save(ART / "thunderstep.png")

img, d = draw_icon()
d.polygon([(6, 23), (20, 9), (27, 3), (26, 13), (13, 26), (16, 28), (14, 30),
           (10, 26), (5, 30), (2, 27), (6, 22)], "#564976", INK, 2)
d.polygon([(8, 23), (21, 9), (27, 3), (24, 12), (11, 25)], "#af9def")
d.line([(11, 22), (25, 6)], "#efe5ff", 2)
d.line([(12, 27), (6, 21)], "#d2b2fa", 2)
img.save(ART / "phantom-blade.png")

img, d = draw_icon()
d.line([(15, 28), (16, 13)], "#58515c", 4)
d.polygon([(16, 25), (8, 23), (5, 19), (12, 20), (16, 22)], "#46877c", INK, 1)
d.polygon([(16, 24), (22, 18), (27, 18), (23, 23)], "#436f70", INK, 1)
for x, y in [(9, 12), (11, 6), (17, 5), (23, 9), (22, 15), (16, 17)]:
    d.polygon([(x - 4, y), (x, y - 4), (x + 4, y - 1), (x + 3, y + 3), (x, y + 4)],
              "#b84a6b", "#542c51", 1)
d.ellipse((12, 8, 20, 16), "#f27a91", "#8d365d", 1)
d.point((15, 10), "#ffd4ac")
img.save(ART / "blood-bloom.png")

img, d = draw_icon()
d.polygon([(8, 6), (19, 3), (26, 8), (28, 20), (21, 27), (11, 26), (5, 20), (4, 11)],
          "#565071", INK, 2)
d.polygon([(7, 11), (10, 7), (18, 5), (24, 9), (20, 18), (10, 21)], "#797597")
d.line([(11, 12), (16, 20), (21, 12)], "#e5adfd", 2)
d.line([(10, 11), (22, 11)], "#b88ce7", 2)
d.point((16, 23), "#f2cefb")
img.save(ART / "gravity-stone.png")

img, d = draw_icon()
d.polygon([(5, 6), (11, 7), (14, 3), (20, 5), (22, 2), (25, 8), (29, 15),
           (27, 24), (22, 29), (17, 28), (10, 30), (4, 25), (5, 19), (2, 14)], "#5d99b7", INK, 2)
d.ellipse((6, 6, 25, 25), "#a3d5df", "#4d647d", 2)
d.ellipse((10, 10, 21, 21), "#3f596f")
d.line([(15, 11), (15, 16), (19, 17)], "#f5e0ab", 2)
d.line([(5, 8), (9, 5), (13, 6)], "#deffff", 1)
img.save(ART / "frozen-clock.png")

img, d = draw_icon()
heart(d, "#4a485c", "#7d8299", "#ddd5bc")
d.polygon([(16, 9), (21, 13), (20, 19), (16, 25), (12, 19), (12, 13)], "#aaa7bc")
d.line([(16, 11), (16, 21)], "#e7d9b3", 2)
d.line([(13, 16), (19, 16)], "#e7d9b3", 2)
img.save(ART / "iron-soul.png")


def effect(name, size, paths, shadow, core, accent):
    image = Image.new("RGBA", size)
    brush = ImageDraw.Draw(image)
    for path in paths:
        brush.line(path, shadow, 5)
        brush.line(path, core, 3)
        brush.line(path, accent, 1)
    image.save(ART / (name + "_fx.png"))


effect("ember-heart", (30, 32), [[(12, 24), (8, 18), (12, 13), (12, 7), (17, 14), (21, 10),
       (22, 18), (18, 24), (12, 24)], [(5, 10), (7, 6)], [(25, 7), (27, 5)]], "#6c303a", "#ec7849", "#ffe6a2")
effect("fractured-mirror", (44, 37), [[(3, 18), (17, 18), (26, 8), (39, 4)], [(17,18), (25,27), (39,31)],
       [(29, 15), (34, 14)]], "#3f4f8b", "#85cada", "#eefafe")
effect("thunderstep", (96, 50), [[(3, 30), (28, 24), (23, 16), (50, 23), (65, 9), (59, 25),
       (90, 22)], [(44, 24), (38, 34), (56, 32), (68, 41)], [(68,29), (80,34)]], "#51456e", "#dfa651", "#fff5b2")
effect("phantom-blade", (78, 31), [[(6, 16), (24, 16), (31, 9), (64, 10), (72, 16), (64, 22),
       (31, 23), (24, 16)], [(22, 8), (22, 24)], [(31,16), (68,16)]], "#4b426d", "#a792dd", "#f1dfff")
effect("blood-bloom", (38, 40), [[(19, 31), (19, 8)], [(8, 20), (30, 20)], [(4, 29), (8, 33)],
       [(29, 8), (33, 4)]], "#743959", "#e78299", "#ffe4ce")
effect("gravity-stone", (128, 40), [[(3, 26), (20, 22), (37, 26), (55, 18), (64, 8), (74, 18), (90, 26),
       (111,22), (125,26)], [(16,29), (41, 33), (61, 27), (80, 31), (109, 31)]], "#584775", "#aa79ce", "#f7d7ff")
effect("frozen-clock", (35, 35), [[(17, 4), (17, 31)], [(5, 10), (30, 26)], [(6, 27), (30, 10)],
       [(12, 8), (17, 13), (22, 8)], [(12, 27), (17, 22), (22, 27)]], "#3d6285", "#8bd0ed", "#e6fbff")

halo = Image.new("RGBA", (48, 48))
halo_draw = ImageDraw.Draw(halo)
halo_draw.ellipse((4, 4, 43, 43), outline=(244, 236, 234, 180), width=2)
for point in [(4, 24), (24, 4), (43, 24), (24, 43)]:
    halo_draw.rectangle((point[0]-1, point[1]-1, point[0]+1, point[1]+1), fill=(253, 244, 235, 225))
halo.save(ART / "pickup_halo.png")

SAMPLE_RATE = 32000


def cue(name, notes, length, noise=0):
    rng = random.Random(name)
    samples = bytearray()
    for sample in range(round(length * SAMPLE_RATE)):
        t = sample / SAMPLE_RATE
        level = noise * rng.uniform(-1, 1) * math.exp(-30 * t)
        for start, pitch, gain in notes:
            age = t - start
            if age >= 0:
                level += gain * math.sin(math.tau * pitch * age) * math.exp(-13 * age) * min(1, age / 0.008)
        fade = min(1, t / 0.005, (length - t) / 0.035)
        samples.extend(struct.pack("<h", round(level * fade * 26000)))
    with wave.open(str(AUDIO / (name + ".wav")), "wb") as output:
        output.setparams((1, 2, SAMPLE_RATE, 0, "NONE", "not compressed"))
        output.writeframes(samples)


cue("acquire", [(0, 330, 0.29), (0.09, 495, 0.28), (0.16, 659, 0.22)], 0.36)
cue("acquire_rare", [(0, 262, 0.30), (0.07, 392, 0.22), (0.14, 523, 0.26), (0.21, 784, 0.20)], 0.43)
cue("ember-heart", [(0, 162, 0.21), (0.03, 308, 0.12)], 0.20, 0.15)
cue("fractured-mirror", [(0, 988, 0.26), (0.025, 745, 0.22), (0.055, 1330, 0.12)], 0.21, 0.11)
cue("thunderstep", [(0, 107, 0.34), (0.028, 271, 0.15)], 0.21, 0.22)
cue("phantom-blade", [(0, 418, 0.20), (0.06, 703, 0.16), (0.11, 276, 0.16)], 0.29, 0.13)
cue("blood-bloom", [(0, 354, 0.23), (0.07, 472, 0.27), (0.12, 596, 0.18)], 0.32)
cue("gravity-stone", [(0, 80, 0.36), (0.026, 193, 0.19), (0.04, 138, 0.13)], 0.23, 0.14)
cue("frozen-clock", [(0, 789, 0.21), (0.027, 1011, 0.19), (0.10, 1312, 0.13)], 0.27, 0.02)

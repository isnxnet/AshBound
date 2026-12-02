"""Build original 32-PPU enemies, telegraphs and short audio cues for Ashbound."""
import math
import random
import struct
import wave
from pathlib import Path

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"
ART, AUDIO = ROOT / "Art/Enemies", ROOT / "Audio/Enemies"
ART.mkdir(parents=True, exist_ok=True)
AUDIO.mkdir(parents=True, exist_ok=True)

INK = "#191622"
PAPER = "#e8d5ad"
STEEL = "#8d899d"
EMBER = "#ffb575"


def poly(draw, points, fill, outline=INK):
    draw.polygon(points, fill=fill, outline=outline, width=1)


def line(draw, points, fill, width=2):
    draw.line(points, fill=fill, width=width)


def figure(name, pose):
    image = Image.new("RGBA", (76, 80))
    d = ImageDraw.Draw(image)
    colors = {
        "archer": ("#584251", "#8c5d69", "#d2ae89"),
        "sentinel": ("#3e3c53", "#726e81", "#b38e72"),
        "bomber": ("#504344", "#9a6656", "#e3ad72"),
        "bat": ("#50395b", "#88577d", "#e28eaa"),
        "acolyte": ("#423454", "#785373", "#d187b1"),
    }
    dark, mid, trim = colors[name]
    attack = pose.endswith("strike")
    windup = pose.endswith("prepare")
    lean = -3 if windup or pose == "hurt" else 4 if attack else 0
    top = 5 if name == "sentinel" else 13
    if pose == "defend":
        top += 3

    if name == "bat":
        spread = 29 if pose == "idle" else 21 if pose == "strike" else 26
        tip = 42 if pose == "stride" else 49 if attack else 35 if windup else 45
        wing = [(34, 57), (26, 49 if not attack else 56), (38 - spread, tip),
                (12, 58), (20, 55), (23, 66), (28, 60), (32, 67)]
        poly(d, wing, dark)
        poly(d, [(76 - x, y - (2 if attack else 0)) for x, y in wing], mid)
        line(d, [(38-spread, tip), (27, 54), (30, 62)], trim, 1)
        line(d, [(38+spread, tip), (48, 53), (45, 62)], trim, 1)
        poly(d, [(31,64), (30,49), (36,53), (40,54), (45,48), (48,60),
                 (46,67), (39,73), (34,71)], mid)
        line(d, [(35,57), (38,58), (44,57)], "#ffd9ae", 2)
        line(d, [(39,68), (42,66), (46,69)], trim, 1)
    else:
        wide = 13 if name == "sentinel" else 9
        for sign in (-1, 1):
            x = 38 + sign*(wide-6)
            step = sign * 4 if pose == "stride" else sign
            poly(d, [(x-4,54), (x+5,54), (x+5+step,68), (x+8+step,72),
                     (x+7+step,75), (x-5+step,75), (x-7+step,70)], dark)
            line(d, [(x-3,61), (x-3+step,69), (x+4+step,69)], mid, 2)
        x = 36 + lean
        poly(d, [(x-wide,28), (x+wide,27), (x+wide+5,36), (x+wide+3,49),
                 (x+wide+5,61), (x-wide-5,65), (x-wide-2,50), (x-wide-4,37)], dark)
        poly(d, [(x-wide,34), (x+wide,32), (x+wide,43), (x+6,48),
                 (x-6,48), (x-wide,42)], mid)
        line(d, [(x-wide,37),(x-3,34),(x+wide,35)], trim, 1)
        line(d, [(x-wide,49),(x+wide+2,49)], "#383044", 3)
        d.rectangle((x+3,48,x+7,52), fill=trim, outline=INK)
        for fold in (-7, 0, 7):
            line(d, [(x+fold,53),(x+fold-2,60)], mid, 1)
        if name == "archer":
            poly(d, [(x-9,top+2),(x-3,top),(x+7,top+2),(x+12,top+8),(x+8,top+15),
                     (x+4,top+18),(x-3,top+15),(x-9,top+11)], "#c9b5a1")
            line(d, [(x-2,top+7),(x+7,top+7),(x+10,top+9)], "#383040", 3)
            line(d, [(x+3,top+13),(x+8,top+12)], PAPER, 2)
            for y in (39,43,47):
                line(d, [(x-4,y),(x+7,y-2)], PAPER, 1)
            bow = 53 if windup else 58 if attack else 48
            line(d, [(bow-6,25),(bow+2,29),(bow+6,38),(bow+5,49),(bow-3,58)], INK, 4)
            line(d, [(bow-6,25),(bow+2,29),(bow+6,38),(bow+5,49),(bow-3,58)], trim, 2)
            line(d, [(bow-6,25),(bow-15 if windup else bow-5,42),(bow-3,58)], PAPER, 1)
            line(d, [(x-8,38),(x+3,44),(bow-4,43)], mid, 4)
            if windup:
                line(d, [(bow-14,42),(bow+10,41)], "#f2ce9f", 1)
                poly(d, [(bow+10,39),(bow+14,41),(bow+10,43)], PAPER)
        elif name == "sentinel":
            poly(d, [(x-12,top+12),(x-9,top+4),(x+1,top),(x+10,top+3),(x+15,top+9),
                     (x+12,top+19),(x+4,top+24),(x-10,top+22)], mid)
            line(d, [(x-7,top+8),(x+8,top+5)], STEEL, 2)
            line(d, [(x-8,top+14),(x+11,top+13)], INK, 4)
            line(d, [(x+2,top+14),(x+9,top+13)], "#ee9479", 2)
            for shoulder in (-12, 12):
                poly(d, [(x+shoulder-7,29),(x+shoulder,24),(x+shoulder+8,27),
                         (x+shoulder+9,36),(x+shoulder-6,38)], mid)
                line(d, [(x+shoulder-4,29),(x+shoulder+4,28)], STEEL, 2)
            grip = (x+10,47)
            if pose == "slam_prepare":
                head = (x-6, 9)
            elif pose == "slam_strike":
                head = (56, 67)
            else:
                head = (x-12, 25) if windup else (65, 44) if attack else (58, 23)
            line(d, [grip, head], INK, 6)
            line(d, [grip, head], trim, 3)
            hx, hy = head
            poly(d, [(hx-10,hy-5),(hx+8,hy-7),(hx+11,hy+1),(hx+8,hy+6),(hx-10,hy+5)], STEEL)
            line(d, [(hx-7,hy-4),(hx+7,hy-5)], "#c9bac2", 2)
            for i in range(3):
                d.ellipse((x-12+i*5,43,x-7+i*5,47), outline=trim)
        elif name == "bomber":
            poly(d, [(x-10,top+11),(x-7,top+3),(x+2,top),(x+8,top+4),(x+11,top+13),
                     (x+6,top+19),(x-8,top+17)], mid)
            d.ellipse((x+1,top+8,x+10,top+15), fill=trim, outline=INK, width=2)
            d.point((x+5,top+10), "#fff1b6")
            for i in range(3):
                d.ellipse((x-8+i*7,52,x-2+i*7,59), fill="#a76d4e", outline=INK)
            bx, by = (x+9,25) if windup else (63,34) if attack else (x+17,48)
            line(d, [(x+3,39),(x+13,40),(bx,by)], mid, 4)
            d.ellipse((bx-6,by-6,bx+6,by+6), fill="#534150", outline=INK, width=2)
            line(d, [(bx+2,by-5),(bx+4,by-9),(bx+7,by-9)], EMBER, 2)
            d.point((bx-2,by-2), trim)
        else:
            poly(d, [(x-10,top+22),(x-8,top+8),(x+1,top),(x+7,top+7),(x+12,top+16),
                     (x+7,top+23),(x-4,top+20)], mid)
            poly(d, [(x-4,top+13),(x+4,top+10),(x+9,top+16),(x+5,top+21),(x-4,top+20)], INK)
            line(d, [(x+1,top+15),(x+6,top+15)], trim, 2)
            line(d, [(x-8,38),(x-4,50),(x-7,64)], trim, 1)
            sx = 55 if windup else 63 if attack else 52
            end = (sx, 19 if windup else 38 if attack else 20)
            if pose == "rune_prepare":
                end = (x-10, 8)
            elif pose == "rune_strike":
                end = (x+14, 59)
            line(d, [(x+8,65),end], INK, 5)
            line(d, [(x+8,65),end], trim, 2)
            ex, ey = end
            poly(d, [(ex,ey-9),(ex+6,ey-3),(ex+4,ey+4),(ex-4,ey+2),(ex-6,ey-3)], "#a34f9b")
            line(d, [(ex-2,ey-3),(ex+1,ey-5),(ex+4,ey-2)], "#ffc3e6", 2)

    if pose == "hurt":
        line(d, [(29,34),(23,30),(20,27)], "#fff4dd", 1)
        line(d, [(48,38),(53,36)], "#fff4dd", 1)
    if pose == "death":
        image = image.rotate(-68, resample=Image.Resampling.NEAREST)
        body = image.getbbox()
        settled = Image.new("RGBA", image.size)
        settled.alpha_composite(image, (0, 75-body[3]))
        image = settled
    return image


for enemy in ("archer", "sentinel", "bomber", "bat", "acolyte"):
    for stance in ("idle", "stride", "prepare", "strike", "defend", "hurt", "death"):
        figure(enemy, stance).save(ART / f"{enemy}_{stance}.png")


for enemy, attack in (("sentinel", "slam"), ("acolyte", "rune")):
    for stage in ("prepare", "strike"):
        name = f"{enemy}_{attack}_{stage}"
        figure(enemy, f"{attack}_{stage}").save(ART / f"{name}.png")


def sprite(name, width, height, render):
    image = Image.new("RGBA", (width, height))
    render(ImageDraw.Draw(image))
    image.save(ART / f"{name}.png")


sprite("arrow", 37, 13, lambda d: (
    line(d, [(2,6),(31,6)], "#4d2b3c", 5), line(d, [(4,6),(30,6)], PAPER, 2),
    poly(d, [(29,1),(36,6),(29,11),(26,6)], "#fff2d4"),
    line(d, [(1,2),(8,6),(1,10)], "#cb766f", 2)))
sprite("arcane", 25, 21, lambda d: (
    poly(d, [(1,10),(8,2),(17,1),(24,10),(17,19),(8,18)], "#8b466e"),
    poly(d, [(8,10),(14,4),(20,10),(14,15)], "#ffb3e6"),
    line(d, [(3,10),(11,10),(19,9)], "#ffe4f4", 2)))
sprite("bomb", 24, 25, lambda d: (
    d.ellipse((1,6,22,23), fill="#583f54", outline=INK, width=2),
    d.ellipse((5,9,18,20), fill="#ad725d", outline="#714453", width=2),
    line(d, [(12,6),(15,3),(20,3)], "#ffa66e", 2), d.point((21,2), "#fff6cb")))
sprite("aim", 72, 19, lambda d: (
    line(d, [(4,9),(16,9)], PAPER, 2), line(d, [(25,9),(37,9)], PAPER, 2),
    line(d, [(46,9),(60,9)], PAPER, 2), poly(d, [(61,3),(70,9),(61,15)], "#fff0d5")))
sprite("sweep", 96, 40, lambda d: (
    poly(d, [(1,39),(7,24),(23,11),(48,3),(72,5),(95,15),(89,23),
             (67,19),(46,20),(24,27),(9,39)], PAPER, "#fffafa"),
    line(d, [(19,28),(40,16),(64,13),(85,17)], "#ffffff", 2)))
sprite("wave", 76, 23, lambda d: (
    poly(d, [(1,22),(7,16),(16,16),(22,11),(32,14),(41,3),(48,12),(59,10),
             (63,16),(71,12),(74,22)], PAPER, "#ffffff"),
    line(d, [(5,19),(22,19),(40,15),(58,17),(71,18)], "#ffffff", 2)))
sprite("rune", 92, 92, lambda d: (
    d.ellipse((1,1,90,90), outline="#ffffff", width=2),
    d.ellipse((7,7,84,84), outline=PAPER, width=1),
    poly(d, [(46,9),(82,46),(46,82),(10,46)], None, "#ffffff"),
    line(d, [(16,46),(76,46)], "#ffffff", 1), line(d, [(46,16),(46,76)], "#ffffff", 1),
    d.ellipse((37,37,54,54), outline=PAPER, width=2)))
sprite("blast", 94, 94, lambda d: (
    d.ellipse((1,1,92,92), outline="#ffffff", width=2),
    poly(d, [(47,4),(56,23),(74,15),(73,38),(90,45),(75,58),(83,77),(60,74),
             (47,91),(39,74),(15,79),(20,62),(3,47),(19,42),(14,21),(34,27)], "#ead3b5", "#ffffff"),
    d.ellipse((28,28,66,66), fill="#fff6df", outline="#ffffff", width=2)))
sprite("fuse", 94, 94, lambda d: (
    [d.arc((1,1,92,92), a, a+26, fill="#ffffff", width=3) for a in range(0, 360, 40)],
    d.ellipse((35,35,58,58), fill="#ae7961", outline="#fff7dc", width=2),
    line(d, [(49,35),(54,27),(62,29)], "#fff4be", 2),
    d.ellipse((59,24,65,30), fill="#fff1ac")))
sprite("embers", 94, 94, lambda d: (
    d.ellipse((1,1,92,92), outline="#ffedd3", width=2),
    [poly(d, [(x-4,y+8),(x-6,y+4),(x-1,y),(x-1,y-8),(x+4,y+2),(x+6,y+8)], PAPER, "#fff3cc")
     for x,y in [(28,37),(46,24),(63,45),(43,63),(25,59),(61,66)]]))
sprite("runeBurst", 92, 92, lambda d: (
    d.ellipse((1,1,90,90), outline="#ffffff", width=2),
    poly(d, [(46,3),(89,46),(46,89),(3,46)], "#c493be", "#ffffff"),
    poly(d, [(46,18),(72,46),(46,73),(18,46)], "#f8e4d8", "#fffafa"),
    line(d, [(46,11),(46,82)], "#ffffff", 3)))
sprite("spark", 24, 24, lambda d: (
    line(d, [(12,1),(12,22)], PAPER, 2), line(d, [(2,12),(22,12)], PAPER, 2),
    line(d, [(6,6),(18,18)], PAPER, 1), line(d, [(6,18),(18,6)], PAPER, 1)))


def cue(name, length, pitch, noise, fall):
    rate = 32000
    rng = random.Random(name)
    data = bytearray()
    for i in range(round(length * rate)):
        t = i / rate
        envelope = min(1, t / 0.006, (length - t) / 0.032) * math.exp(-fall * t)
        voice = 0.33 * math.sin(math.tau * pitch * t * (1 - min(t, 0.2) * 0.85))
        voice += 0.10 * math.sin(math.tau * pitch * 1.52 * t)
        voice += noise * rng.uniform(-1, 1)
        data.extend(struct.pack("<h", round(voice * envelope * 25000)))
    with wave.open(str(AUDIO / (name + ".wav")), "wb") as out:
        out.setparams((1, 2, rate, 0, "NONE", "not compressed"))
        out.writeframes(data)


for name, pitch in [("bow", 288), ("hammer", 108), ("bomb", 196), ("dive", 418), ("cast", 590)]:
    cue(name + "_warn", 0.27, pitch, 0.09, 8)
    cue(name + "_release", 0.22, pitch * 0.69, 0.22, 12)
    cue(name + "_impact", 0.31, pitch * 0.53, 0.18, 9)
cue("enemy_fall", 0.27, 136, 0.14, 11)

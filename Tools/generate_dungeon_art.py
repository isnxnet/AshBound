"""Draw and synthesize the Forgotten Prison's room feedback assets."""
import math
import random
import struct
import wave
from pathlib import Path

from PIL import Image, ImageDraw

OUTPUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Art/Dungeon"
OUTPUT.mkdir(parents=True, exist_ok=True)

slate = "#464456"
edge = "#777083"
iron = "#282739"
black = "#141723"
brass = "#c19762"
light = "#f3d09b"

def gate(name, width, height, accent):
    image = Image.new("RGBA", (width, height))
    draw = ImageDraw.Draw(image)
    center = width // 2
    draw.polygon([(2,height-1),(2,22),(10,9),(center,1),(width-11,9),(width-3,22),(width-3,height-1)],
                 fill=slate, outline=iron, width=2)
    draw.polygon([(7,height-4),(7,24),(14,13),(center,6),(width-15,13),(width-8,24),(width-8,height-4)],
                 fill=black, outline=edge, width=2)
    for y in range(27, height-4, 14):
        draw.line((3,y,7,y), fill=edge)
        draw.line((width-8,y,width-4,y), fill=edge)
    for x in range(15,width-12,8):
        draw.rectangle((x,25,x+2,height-7), fill=slate)
        draw.line((x,26,x,height-13), fill=edge)
    for y in (28,height-16):
        draw.rectangle((9,y,width-10,y+2), fill=iron)
        for x in range(13,width-12,10):
            draw.point((x,y), fill=brass)
    draw.polygon([(center,14),(center+6,20),(center,26),(center-6,20)], fill=accent, outline=iron)
    draw.point((center,19), fill=light)
    draw.rectangle((1,height-5,width-2,height-2), fill=slate)
    draw.line((3,height-6,width-4,height-6), fill=edge)
    image.save(OUTPUT / (name + ".png"))

gate("gate", 60, 78, brass)
gate("hatch", 58, 75, "#70b7ad")
gate("seal", 83, 93, "#d7a26e")

image = Image.new("RGBA", (44, 31))
draw = ImageDraw.Draw(image)
draw.polygon([(1,11),(5,5),(38,5),(42,11),(42,29),(1,29)], fill="#77473b", outline=iron, width=2)
draw.rectangle((4,13,39,18), fill="#392f3b")
draw.line((6,7,36,7), fill="#b27751", width=2)
for x in (5,35):
    draw.rectangle((x,7,x+3,27), fill=brass)
    draw.point((x+1,24), fill=light)
draw.rectangle((18,12,25,20), fill=brass, outline=iron)
draw.point((21,16), fill=black)
draw.line((6,26,36,26), fill="#9f6850")
image.save(OUTPUT / "chest.png")

opened = Image.new("RGBA", image.size)
draw = ImageDraw.Draw(opened)
draw.polygon([(3,17),(7,4),(36,4),(41,17)], fill="#5b3d36", outline=iron, width=2)
draw.line((8,5,35,5), fill="#ad794e", width=2)
draw.polygon([(6,17),(10,9),(34,9),(38,17)], fill="#211c28", outline=brass)
draw.rectangle((1,17,42,29), fill="#77473b", outline=iron, width=2)
draw.line((4,19,39,19), fill="#db9e60", width=2)
for x in (5,35):
    draw.rectangle((x,20,x+3,27), fill=brass)
draw.rectangle((19,20,24,25), fill=brass, outline=iron)
opened.save(OUTPUT / "chest_open.png")

glow = Image.new("RGBA", (128, 128))
for y in range(128):
    for x in range(128):
        distance = math.hypot((x - 63.5) / 62, (y - 63.5) / 62)
        alpha = round(max(0, 1 - distance) ** 2 * 78)
        if alpha:
            glow.putpixel((x, y), (236, 135, 70, alpha))
glow.save(OUTPUT / "lantern_glow.png")

audio = OUTPUT.parents[1] / "Audio" / "Dungeon"
audio.mkdir(parents=True, exist_ok=True)
sample_rate = 32000

def cue(name, duration, synth):
    rng = random.Random(name)
    samples = bytearray()
    for i in range(round(duration * sample_rate)):
        t = i / sample_rate
        edge = min(1, t / 0.004, (duration - t) / 0.022)
        samples.extend(struct.pack("<h", round(synth(t, rng.uniform(-1, 1)) * edge * 22500)))
    with wave.open(str(audio / (name + ".wav")), "wb") as output:
        output.setparams((1, 2, sample_rate, 0, "NONE", "not compressed"))
        output.writeframes(samples)

def ring(t, frequency, decay):
    return math.sin(math.tau * t * frequency) * math.exp(-decay * t)

cue("cache_open", 0.29, lambda t, n: n * 0.27 * math.exp(-34*t)
    + 0.26 * ring(t, 132, 17) + 0.17 * ring(t, 391, 11))
cue("loot_pickup", 0.22, lambda t, n: 0.33 * ring(t, 587, 19)
    + (0.26 * ring(t - 0.046, 880, 17) if t > 0.046 else 0))
cue("weapon_equip", 0.115, lambda t, n: n * 0.22 * math.exp(-46*t)
    + 0.25 * ring(t, 345, 54) + 0.10 * ring(t, 714, 26))
cue("landing", 0.12, lambda t, n: 0.36 * ring(t, 118, 33) + 0.19 * n * math.exp(-42*t))

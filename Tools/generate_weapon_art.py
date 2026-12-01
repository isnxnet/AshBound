"""Draw original weapon sprites and synthesize their sound cues."""
from pathlib import Path
import math
import random
import struct
import wave

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"
ART = ROOT / "Art/Weapons"
AUDIO = ROOT / "Audio/Weapons"
ART.mkdir(parents=True, exist_ok=True)
AUDIO.mkdir(parents=True, exist_ok=True)
INK = "#211d30"


def save(name, size, paint):
    image = Image.new("RGBA", size)
    paint(ImageDraw.Draw(image))
    image.save(ART / (name + ".png"))


def greatsword(d):
    d.polygon([(10,8),(27,4),(65,2),(76,8),(69,17),(25,20),(10,15)], fill="#9b93a4", outline=INK, width=2)
    d.polygon([(23,10),(64,4),(73,8),(64,11),(23,16)], fill="#e3d5be")
    d.line((25,18,67,14), fill="#6f657e", width=2)
    d.rectangle((2,11,15,15), fill="#784f48", outline=INK)
    d.line((14,4,17,20), fill="#d9a569", width=4)
    d.point((17,9), fill="#fff0be")


def staff(d):
    d.line((3,13,50,9), fill=INK, width=7)
    d.line((4,12,51,8), fill="#956c53", width=4)
    d.line((6,11,46,7), fill="#c99d76", width=1)
    d.polygon([(44,8),(50,3),(56,1),(59,5),(57,17),(48,20),(46,13)], fill="#8c7972", outline=INK)
    d.polygon([(52,4),(58,10),(52,16),(47,10)], fill="#5eabbb", outline="#d4fbeb")
    d.line((50,8,52,6), fill="#f0fff2", width=2)
    for x in (11,32,42):
        d.line((x,8,x+1,15), fill="#634653", width=2)


def bolt(d):
    d.polygon([(0,8),(12,3),(25,3),(32,8),(25,13),(12,13)], fill="#508baf")
    d.polygon([(7,8),(19,4),(27,5),(30,8),(25,11),(16,11)], fill="#80d8d0")
    d.line((13,8,27,8),fill="#e8fff2",width=3)
    d.point((3,5),fill="#adf6df")


def impact(d, color):
    d.polygon([(25,0),(28,15),(42,7),(34,21),(49,26),(34,29),(42,45),(28,36),(25,51),
               (20,36),(7,43),(15,30),(0,26),(16,20),(7,7),(21,15)],fill=color)
    d.polygon([(25,9),(33,24),(26,39),(17,25)],fill="#f7ead0")
    d.line((13,24,38,26), fill="#fffbe1", width=2)


def target(d):
    d.polygon([(11,77),(12,69),(23,67),(23,37),(33,37),(33,67),(47,69),(49,77)],fill="#574553",outline=INK,width=2)
    d.ellipse((4,3,55,54),fill="#74636a",outline=INK,width=2)
    d.ellipse((8,7,51,50),fill="#8b614f",outline="#c7a181",width=2)
    d.ellipse((14,13,45,44),outline="#a34248",width=5)
    d.ellipse((24,23,35,34),fill="#d0a06b",outline=INK)
    for x,y in ((8,26),(29,6),(52,26),(29,52)):
        d.point((x,y),fill="#e8c9a0")
    d.line((15,72,44,72),fill="#9f817d",width=2)


def magic_sigil(d):
    d.ellipse((8,9,41,43), outline="#75c4ce", width=3)
    d.ellipse((14,15,35,37), outline="#4084ae", width=2)
    d.polygon([(25,3),(30,14),(25,19),(20,14)], fill="#bcf6e7")
    d.polygon([(25,19),(32,26),(25,34),(18,26)], fill="#c3fdf0")
    d.line((19,26,31,26), fill="#f2fffa", width=2)
    for x,y in ((4,12),(44,14),(7,36),(39,46)):
        d.rectangle((x,y,x+2,y+2), fill="#90d0cd")


def sweep(d, stage):
    reach = (67, 87, 108, 97)[stage]
    top = (20, 9, 2, 12)[stage]
    d.polygon([(1,48),(30,38),(reach-15,23),(reach-6,top),(reach,top+5),(reach-13,33),
               (55,46),(23,51)], fill=("#83575b","#ae6f58","#d89e69","#805463")[stage])
    d.line([(10,47),(48,43),(reach-18,29),(reach-6,top+4)],fill="#ffe0a4", width=3)
    d.line([(22,49),(61,43),(reach-10,27)],fill="#c6936c",width=2)


def sounds():
    rng = random.Random(504)
    cues = {
        "greatsword_windup": (0.23, 128, 211, 0.79),
        "greatsword_impact": (0.25, 72, 34, 0.50),
        "staff_cast": (0.19, 325, 725, 0.16),
        "staff_impact": (0.18, 860, 240, 0.32),
    }
    for name, (duration, start, end, noise_mix) in cues.items():
        phase = 0
        noise = 0
        samples = []
        for i in range(int(duration * 32000)):
            t = i / 32000
            p = t / duration
            phase += math.tau * (start + (end - start) * p) / 32000
            noise = 0.63 * noise + 0.37 * rng.uniform(-1, 1)
            tone = 0.75 * math.sin(phase) + 0.2 * math.sin(phase * 1.51)
            envelope = min(1, t / 0.009) * (1-p)**1.65
            samples.append(int(23500 * envelope * (noise * noise_mix + tone * (1-noise_mix))))
        with wave.open(str(AUDIO / (name + ".wav")), "wb") as output:
            output.setparams((1, 2, 32000, 0, "NONE", "not compressed"))
            output.writeframes(struct.pack("<" + "h" * len(samples), *samples))


if __name__ == "__main__":
    save("greatsword", (78, 22), greatsword)
    save("staff", (60, 23), staff)
    save("bolt", (33, 17), bolt)
    save("training_target", (60, 78), target)
    save("heavy_impact", (50, 52), lambda draw: impact(draw, "#d28c61"))
    save("magic_impact", (50, 52), magic_sigil)
    for frame in range(4):
        save(f"heavy_slash_{frame}", (110, 52), lambda draw: sweep(draw, frame))
    sounds()

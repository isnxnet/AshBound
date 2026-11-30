"""Draw original arena sprites and synthesize mono combat cues locally."""
from pathlib import Path
import math
import random
import struct
import wave

from PIL import Image, ImageDraw

ROOT = Path(__file__).resolve().parents[1] / "Assets/_Game"
ART = ROOT / "Art/Combat"
AUDIO = ROOT / "Audio/Combat"
ART.mkdir(exist_ok=True, parents=True)
AUDIO.mkdir(exist_ok=True, parents=True)

image = Image.new("RGBA", (54, 64))
d = ImageDraw.Draw(image)
ink = "#211e30"
def plate(points, fill):
    d.polygon(points, fill=fill, outline=ink)

# A jailer's segmented iron hood, key ring and overlapping brass-edged shield.
plate([(10,24),(28,23),(33,49),(20,54),(5,53)], "#484554")
for x, foot in [(16,11),(29,34)]:
    plate([(x-4,45),(x+4,46),(foot+3,59),(foot+6,61),(foot+6,63),(foot-4,63)], "#716376")
plate([(12,25),(32,21),(39,28),(34,48),(23,53),(12,43)], "#5c596f")
for y in (30,35,40):
    d.line((16,y,32,y-2), fill="#a39391",width=2)
plate([(16,22),(15,13),(19,7),(24,5),(30,3),(35,8),(37,21),(30,27),(20,26)], "#7c7585")
plate([(16,13),(21,7),(28,6),(23,13),(19,18)], "#b8a394")
plate([(22,16),(37,13),(36,20),(23,21)], ink)
d.line((28,17,34,16), fill="#e8a16b",width=2)
plate([(7,27),(16,24),(25,29),(22,45),(15,51),(7,46),(4,34)], "#a18266")
plate([(8,30),(16,27),(22,30),(19,43),(15,47),(9,43)], "#424c61")
d.line((15,30,13,43),fill="#a68e76",width=2)
d.ellipse((27,43,32,48),outline="#ceaa75")
for x in (28,32):
    d.line((x,47,x,54),fill="#bda077")
    d.line((x,52,x+2,52),fill="#bda077")
image.save(ART / "guard.png")

image = Image.new("RGBA",(44,12))
d = ImageDraw.Draw(image)
plate([(7,5),(35,3),(43,5),(35,8),(8,8)], "#d3c6ba")
d.line((10,5,37,4), fill="#fff0c8")
d.line((10,7,34,6), fill="#89859b")
d.rectangle((1,5,8,7), fill="#8f6553")
d.line((8,2,9,10), fill="#d3a06e",width=2)
image.save(ART / "sword.png")

image = Image.new("RGBA",(52,28))
d = ImageDraw.Draw(image)
d.polygon([(1,24),(15,20),(32,14),(42,6),(43,2),(49,4),(51,8),(44,16),(28,23),(3,26)],fill="#cf925d")
d.line([(7,25),(28,20),(43,12),(49,6)],fill="#ffedc4",width=2)
d.line([(20,16),(32,11),(38,5)],fill="#ecc58e")
image.save(ART / "slash.png")
image = Image.new("RGBA",(4,4))
ImageDraw.Draw(image).polygon([(0,2),(2,0),(3,1),(2,3)],fill="#ffffff")
image.save(ART / "spark.png")

rng = random.Random(231)
for name, duration in (("swing",.16),("impact",.20),("dash",.23),("pogo",.22)):
    samples = []
    freq_phase = noise = 0
    for i in range(int(32000*duration)):
        t = i/32000
        p = t/duration
        noise = .64*noise + .36*rng.uniform(-1,1)
        freq = {"swing":420+620*p,"impact":155-90*p,"dash":260-150*p,"pogo":440+540*p}[name]
        freq_phase += math.tau*freq/32000
        tone = math.sin(freq_phase)
        envelope = min(1,t/.006)*(1-p)**2
        mix = noise*.83+tone*.12 if name in ("swing","dash") else noise*.36+tone*.52
        samples.append(int(22000*mix*envelope))
    with wave.open(str(AUDIO / (name+".wav")),"wb") as out:
        out.setparams((1,2,32000,0,"NONE","not compressed"))
        out.writeframes(struct.pack("<"+"h"*len(samples),*samples))

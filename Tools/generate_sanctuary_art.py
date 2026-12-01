"""Draw original 32 PPU scenery for Ashbound's Sanctuary Hall."""
from pathlib import Path
from random import Random

from PIL import Image, ImageDraw

OUTPUT = Path(__file__).resolve().parents[1] / "Assets/_Game/Art/Sanctuary"
OUTPUT.mkdir(parents=True, exist_ok=True)
INK = "#211c2b"
SLATE = "#575061"
LIP = "#837281"
IRON = "#3d3548"
BRASS = "#c49a68"
WARM = "#ffce87"


def background():
    rng = Random(431)
    width, height = 1024, 464
    image = Image.new("RGBA", (width, height), "#231f2d")
    draw = ImageDraw.Draw(image)
    for y in range(height):
        warm = max(0, 1 - abs(y - 312) / 270)
        draw.line((0, y, width, y), (28 + int(14 * warm), 24 + int(9 * warm), 38 + int(8 * warm)))
    for row, y in enumerate(range(0, height, 26)):
        for x in range(-(row % 2) * 32, width, 64):
            draw.line((x, y, x + 62, y), fill="#363040")
            draw.line((x, y, x, y + 24), fill="#342c3b")
            if rng.random() < 0.4:
                draw.line((x + 4, y + 3, x + rng.randrange(15, 48), y + 3), fill="#413747")

    for x in (84, 298, 512, 726, 940):
        outer = [(x-92, 438), (x-92, 190), (x-70, 127), (x-31, 91),
                 (x, 53), (x+31, 91), (x+70, 127), (x+92, 190), (x+92, 438)]
        inner = [(x-76, 437), (x-76, 194), (x-58, 136), (x-22, 103),
                 (x, 77), (x+22, 103), (x+58, 136), (x+76, 194), (x+76, 437)]
        draw.polygon(outer, fill="#403747", outline="#554657", width=3)
        draw.polygon(inner, fill="#1c1a29", outline="#57495a", width=2)
        for y in range(203, 437, 25):
            draw.line((x-90, y, x-78, y), fill="#292434")
            draw.line((x+78, y, x+91, y), fill="#292434")
        draw.rectangle((x-51, 225, x+51, 416), outline="#292637")
        for y in (255, 292, 329, 366, 403):
            draw.line((x-51, y, x+51, y), fill="#272434")
        for offset in (-35, 35):
            draw.line((x+offset, 225, x+offset, 416), fill="#282435", width=2)

    for x in (190, 406, 618, 832):
        draw.rectangle((x-10, 167, x+11, 438), fill="#433747")
        draw.line((x-8, 167, x-8, 433), fill="#5b4655", width=2)
        for y in range(180, 423, 22):
            draw.line((x-10, y, x+11, y), fill="#302937")
        for y in range(20, 147, 8):
            draw.rectangle((x-3, y, x+3, y+5), outline="#665064")
        draw.line((x-1, 147, x-1, 269), fill="#4a3a4a", width=2)
        flame = 287
        glow = Image.new("RGBA", image.size)
        light = ImageDraw.Draw(glow)
        for radius in range(96, 0, -1):
            alpha = int(72 * ((96-radius)/96) ** 2.1)
            light.ellipse((x-radius, flame-radius, x+radius, flame+radius), fill=(204, 109, 49, alpha))
        image.alpha_composite(glow)
        draw.polygon([(x-7, flame+5),(x-4, flame+22),(x+4, flame+22),(x+7, flame+5)], fill="#5a4244")
        draw.polygon([(x-7, flame+7),(x-5, flame-3),(x-3, flame+1),(x+1, flame-13),
                      (x+4, flame-5),(x+7, flame+5),(x+3, flame+8)], fill="#d78658")
        draw.polygon([(x-3, flame+6),(x+1, flame-4),(x+4, flame+4),(x+1, flame+8)], fill=WARM)
        for n in range(10):
            spark_x = x + rng.randrange(-35, 35)
            spark_y = flame - rng.randrange(12, 105)
            draw.point((spark_x, spark_y), fill=rng.choice(("#70484c", "#9b6050", "#684557")))
    image.save(OUTPUT / "hall.png")


def pedestal():
    im = Image.new("RGBA", (92, 115))
    d = ImageDraw.Draw(im)
    d.polygon([(5,114),(6,97),(14,96),(16,82),(77,82),(79,96),(86,97),(88,114)], fill=SLATE, outline=INK, width=2)
    d.rectangle((13,98,79,106), fill=IRON)
    d.line((10,98,83,98), fill=LIP, width=2)
    d.line((19,84,73,84), fill="#cca688", width=2)
    d.line((11,111,81,111), fill=LIP, width=2)
    d.polygon([(29,80),(28,62),(33,52),(32,34),(36,22),(38,12),(49,8),(59,13),(63,28),
               (62,39),(68,51),(65,80)], fill=SLATE, outline=INK, width=2)
    d.polygon([(34,29),(37,17),(48,12),(55,14),(62,22),(57,34),(45,35),(37,33)],
              fill="#87808e", outline=INK)
    d.line((45,27,61,25), fill="#393345", width=3)
    d.line((51,27,58,26), fill=BRASS)
    d.polygon([(31,65),(44,50),(57,53),(61,78),(37,81)], fill="#494255", outline=INK)
    d.line((36,50,59,47), fill=LIP, width=3)
    d.line((37,58,52,59), fill="#a29292", width=2)
    d.line((39,69,58,70), fill=LIP)
    for x in (20,69):
        d.rectangle((x-2,75,x+2,84), fill="#c4a393")
        d.point((x,74), fill=WARM)
    im.save(OUTPUT / "pedestal.png")


def rack():
    im = Image.new("RGBA", (102, 94))
    d = ImageDraw.Draw(im)
    d.polygon([(8,90),(13,6),(21,6),(23,91)], fill="#593d3f", outline=INK, width=2)
    d.polygon([(78,91),(82,6),(91,6),(97,90)], fill="#593d3f", outline=INK, width=2)
    d.rectangle((12,10,91,20), fill="#775243", outline=INK, width=2)
    d.rectangle((12,65,91,76), fill="#775243", outline=INK, width=2)
    d.rectangle((8,85,97,94), fill="#3c303e", outline=INK)
    for x in (18,86):
        for y in (15,70):
            d.rectangle((x-2,y-2,x+2,y+2), fill=BRASS, outline=INK)
    d.polygon([(23,41),(50,34),(80,28),(85,32),(76,37),(25,45)], fill="#c6bed0", outline=INK)
    d.line((29,41,81,31), fill="#f5d8b0", width=2)
    d.line((24,34,29,48), fill=BRASS, width=3)
    d.line((12,45,25,42), fill="#aa6c51", width=3)
    d.line((23,59,79,59), fill="#473448", width=3)
    d.line((24,14,78,14), fill="#a57256")
    im.save(OUTPUT / "rack.png")


def gate():
    im = Image.new("RGBA", (124, 142))
    d = ImageDraw.Draw(im)
    outer = [(2,137),(2,53),(16,30),(38,17),(62,1),(86,17),(108,30),(121,53),(121,137)]
    inner = [(18,136),(18,57),(27,39),(45,28),(62,15),(79,28),(97,39),(105,57),(105,136)]
    d.polygon(outer, fill=SLATE, outline=INK, width=3)
    d.line(outer[:-1], fill=LIP, width=2)
    d.polygon(inner, fill="#1b1a2b", outline="#937660", width=3)
    for y in range(58, 134, 15):
        for x1, x2 in ((5,17),(106,119)):
            d.line((x1,y,x2,y), fill=IRON, width=2)
            d.line((x1+2,y+2,x2-1,y+2), fill=LIP)
    for x in range(25,104,11):
        d.rectangle((x,56,x+3,134), fill="#5e5367")
        d.line((x,56,x,133), fill="#8d7985")
    for y in (66,105,124):
        d.rectangle((20,y,103,y+3), fill=IRON)
    d.polygon([(62,32),(71,41),(62,51),(53,41)], fill=BRASS, outline=INK, width=2)
    d.polygon([(62,36),(67,41),(62,46),(57,41)], fill=WARM)
    d.rectangle((1,135,123,141), fill=SLATE, outline=INK)
    d.line((4,135,119,135), fill=BRASS, width=2)
    im.save(OUTPUT / "entry.png")


if __name__ == "__main__":
    background()
    pedestal()
    rack()
    gate()

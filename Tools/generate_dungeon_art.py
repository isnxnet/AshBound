"""Draw the Forgotten Prison doorway and supply sprites at 32 pixels per unit."""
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

"""Build the isolated merchant counter, mist, and pixel mote assets for Milestone 10."""
from __future__ import annotations

import math

from PIL import Image, ImageDraw

from ashbound_art.pipeline import ART_OUT, PAL, save_aseprite_asset


def merchant_counter() -> None:
    width, height = 202, 144
    source = Image.open(ART_OUT / "Progression/trader.png").convert("RGBA")
    normal = Image.open(ART_OUT / "Progression/trader_n.png").convert("RGBA")
    mask = Image.new("L", (width, height))
    draw = ImageDraw.Draw(mask)
    draw.rectangle((7, 113, 194, 136), fill=255)
    for x in range(36, 62, 7):
        draw.ellipse((x, 108, x + 6, 113), fill=255)
    masked = Image.new("RGBA", (width, height))
    masked.paste(source, mask=mask)
    save_aseprite_asset("Progression", "trader_counter", masked, normal=normal)


def mist_veil() -> None:
    width, height = 320, 100
    image = Image.new("RGBA", (width, height))
    pixels = image.load()
    for y in range(height):
        for x in range(width):
            u, v = x / (width - 1), y / (height - 1)
            envelope = math.sin(u * math.pi) ** 1.5 * math.sin(v * math.pi) ** 1.7
            folds = (
                math.sin(u * 15 + v * 7) * .16
                + math.sin(u * 35 - v * 9 + 1.7) * .08
                + math.sin(u * 9 + v * 19 + 2) * .14
            )
            alpha = round(174 * envelope * max(.08, .53 + folds))
            pixels[x, y] = (238, 243, 253, alpha)
    save_aseprite_asset("Environment", "mist_veil", image)


def particle_shapes() -> None:
    atlas = Image.new("RGBA", (32, 8))
    draw = ImageDraw.Draw(atlas)
    for index, points in enumerate([
        [(4, 4), (5, 4), (4, 5)],
        [(3, 5), (4, 4), (5, 3), (4, 5)],
        [(3, 3), (5, 4), (4, 5), (3, 5)],
        [(4, 2), (4, 3), (4, 4), (3, 4)],
    ]):
        for j, (x, y) in enumerate(points):
            draw.point((index * 8 + x, y), fill=(255, 255, 255, 225 if j == 0 else 142))
    save_aseprite_asset("Environment", "atmospheric_motes", atlas)
    shard = Image.new("RGBA", (8, 8))
    draw = ImageDraw.Draw(shard)
    draw.polygon([(1, 5), (5, 1), (6, 3), (4, 6)], fill=PAL["stone_hi"])
    draw.line((2, 5, 5, 2), fill=PAL["bone_hi"])
    save_aseprite_asset("Environment", "impact_shard", shard)


if __name__ == "__main__":
    merchant_counter()
    mist_veil()
    particle_shapes()

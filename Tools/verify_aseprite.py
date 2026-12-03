"""Exercise the installed Aseprite CLI with disposable project-local pixel art."""
from __future__ import annotations

import argparse
import json
from pathlib import Path

from PIL import Image, ImageDraw

from ashbound_art.pipeline import REPO_ROOT, find_aseprite, run_aseprite, validate_png


def verify(output: Path) -> None:
    output = output.resolve()
    for production in (REPO_ROOT / "Assets", REPO_ROOT / "ArtSource"):
        if output.is_relative_to(production):
            raise ValueError("Choose a disposable folder outside Assets and ArtSource.")
    output.mkdir(parents=True, exist_ok=True)
    source = output / "Ember.png"
    size = (16, 16)
    image = Image.new("RGBA", size)
    draw = ImageDraw.Draw(image)
    draw.polygon([(7, 2), (10, 8), (8, 12), (5, 9)], fill="#b54826")
    draw.point((7, 8), "#fff6c7")
    draw.point((2, 9), (244, 164, 78, 110))
    image.save(source)

    editable = output / "Ember.aseprite"
    png = output / "Roundtrip.png"
    run_aseprite([str(source), "--save-as", str(editable)], output)
    run_aseprite([str(editable), "--save-as", str(png)], output)
    validate_png(png, size)
    with Image.open(png) as result:
        if result.tobytes() != image.tobytes():
            raise ValueError("PNG round trip changed an RGBA pixel.")

    animation = output / "Ember-loop.aseprite"
    lua = output / "Make-loop.lua"
    lua.write_text(
        f"""local sprite = app.open({json.dumps(editable.as_posix())})
sprite.frames[1].duration = 0.10
local layer = sprite.layers[1]
for index = 2, 3 do
  sprite:newEmptyFrame()
  sprite.frames[index].duration = index * 0.08
  sprite:newCel(layer, index, Image(layer:cel(1).image), Point(index - 1, 0))
end
local tag = sprite:newTag(1, 3)
tag.name = "flicker"
sprite:saveAs({json.dumps(animation.as_posix())})
""",
        encoding="utf-8",
    )
    run_aseprite(["--script", str(lua)], output)
    sheet, meta = output / "Loop-sheet.png", output / "Loop-sheet.json"
    run_aseprite([str(animation), "--list-tags", "--sheet-type", "horizontal",
                  "--sheet", str(sheet), "--data", str(meta), "--format", "json-array"], output)
    validate_png(sheet, (48, 16))
    data = json.loads(meta.read_text(encoding="utf-8"))
    durations = [frame["duration"] for frame in data["frames"]]
    tags = [(tag["name"], tag["from"], tag["to"]) for tag in data["meta"]["frameTags"]]
    if durations != [100, 160, 240] or tags != [("flicker", 0, 2)]:
        raise ValueError(f"Unexpected frame timing or tags: {durations}, {tags}")

    print(f"{find_aseprite()} preserved all 16×16 RGBA pixels, exported three frames, "
          f"durations {durations} ms, and the '{tags[0][0]}' tag.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--output", type=Path, default=REPO_ROOT / "ToolchainAudit" / "Aseprite")
    verify(parser.parse_args().output)

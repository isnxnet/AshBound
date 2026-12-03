"""Reusable Aseprite CLI + NumPy/Pillow pixel-art production and normal-map pipeline."""

from __future__ import annotations

import json
import os
import shutil
import subprocess
import tempfile
from pathlib import Path
from typing import Dict, Iterable, List, Optional, Sequence, Tuple

import numpy as np
from PIL import Image

REPO_ROOT = Path(__file__).resolve().parents[2]
ART_SRC = REPO_ROOT / "ArtSource"
ART_OUT = REPO_ROOT / "Assets" / "_Game" / "Art"
ASEPRITE_DEFAULT = Path(r"D:\Program Files\Aseprite\Aseprite.exe")

# Ashbound unified dark-fantasy palette (hue-shifted shadows -> cool indigo, warm ash highlights)
PAL: Dict[str, Tuple[int, int, int, int]] = {}

_HEX_PALETTE = {
    # Outlines & recesses
    "ink_deep": "#120F1C",
    "ink": "#191526",
    "ink_warm": "#251C2B",
    "abyss_0": "#0C0E18",
    "abyss_1": "#141827",
    "abyss_2": "#1D2236",
    "abyss_3": "#282E46",
    # Forgotten Prison stone (cool slate)
    "stone_0": "#2A2D40",
    "stone_1": "#383C52",
    "stone_2": "#484D66",
    "stone_3": "#5C617D",
    "stone_4": "#737894",
    "stone_hi": "#9396AE",
    # Walkable ledge lip (warm ash/taupe contrast)
    "lip_0": "#5B4E58",
    "lip_1": "#7C6B6E",
    "lip_2": "#9E8983",
    "lip_3": "#C2AB97",
    "lip_hi": "#E0CCB4",
    # Weathered iron & steel
    "iron_0": "#222433",
    "iron_1": "#34384B",
    "iron_2": "#4D536B",
    "iron_3": "#6C738D",
    "iron_4": "#939BB5",
    "iron_hi": "#C5CCDE",
    # Rust & dried blood
    "rust_0": "#3B2028",
    "rust_1": "#5B2F35",
    "rust_2": "#7F4241",
    "rust_3": "#A35C4C",
    # Wood & leather
    "wood_0": "#2B1B22",
    "wood_1": "#452B2D",
    "wood_2": "#633F3A",
    "wood_3": "#825648",
    "wood_hi": "#A5755B",
    # Tarnished brass & gold
    "brass_0": "#4F3626",
    "brass_1": "#785334",
    "brass_2": "#A37642",
    "brass_3": "#CCA058",
    "brass_hi": "#F0CC7D",
    "gold_hi": "#FFF0B3",
    # Exile cloak crimson
    "cloak_0": "#451927",
    "cloak_1": "#6D2637",
    "cloak_2": "#993848",
    "cloak_3": "#C4525D",
    "cloak_hi": "#E67E7B",
    # Warm torch / ember
    "ember_0": "#7A281D",
    "ember_1": "#B54826",
    "ember_2": "#DE7233",
    "ember_3": "#F4A44E",
    "ember_4": "#FFD67D",
    "ember_core": "#FFF6C7",
    # Safe / Sanctuary / Descent teal-mint
    "teal_0": "#1F444A",
    "teal_1": "#2F6868",
    "teal_2": "#489189",
    "teal_3": "#6EC2B2",
    "teal_hi": "#A4EAD6",
    "teal_core": "#DBFFF2",
    # Arcane cyan (Magic Staff)
    "cyan_0": "#1F4263",
    "cyan_1": "#2E6A8F",
    "cyan_2": "#489CB8",
    "cyan_3": "#75D2DB",
    "cyan_hi": "#B4F5EB",
    "cyan_core": "#EEFFFA",
    # Relic Forge / Cursed Violet
    "violet_0": "#36204A",
    "violet_1": "#593578",
    "violet_2": "#824EA8",
    "violet_3": "#B078D6",
    "violet_hi": "#DDAEF5",
    "violet_core": "#F8E5FF",
    # Bone / Parchment
    "bone_0": "#5D4F54",
    "bone_1": "#877470",
    "bone_2": "#B29D8E",
    "bone_3": "#D9C6B0",
    "bone_hi": "#F5E8D3",
    # Hostile Crimson-Magenta
    "crimson_0": "#571728",
    "crimson_1": "#8C2535",
    "crimson_2": "#C43B42",
    "crimson_3": "#ED6B54",
    "crimson_hi": "#FFA878",
    "magenta_1": "#692859",
    "magenta_2": "#9E3E7C",
    "magenta_3": "#D6659F",
    "magenta_hi": "#FFA8CF",
}


def hex_rgba(code: str, alpha: int = 255) -> Tuple[int, int, int, int]:
    h = code.lstrip("#")
    return (int(h[0:2], 16), int(h[2:4], 16), int(h[4:6], 16), alpha)


for _k, _v in _HEX_PALETTE.items():
    PAL[_k] = hex_rgba(_v)


BAYER_4X4 = (
    np.array(
        [
            [0, 8, 2, 10],
            [12, 4, 14, 6],
            [3, 11, 1, 9],
            [15, 7, 13, 5],
        ],
        dtype=np.float32,
    )
    / 16.0
)


def bayer4(x: int, y: int) -> float:
    return float(BAYER_4X4[y & 3, x & 3])


def find_aseprite() -> Optional[Path]:
    env_path = os.environ.get("ASEPRITE_EXE")
    if env_path and Path(env_path).is_file():
        return Path(env_path)
    if ASEPRITE_DEFAULT.is_file():
        return ASEPRITE_DEFAULT
    which = shutil.which("aseprite") or shutil.which("Aseprite")
    return Path(which) if which else None


def _aseprite_env(scratch_root: Path) -> Dict[str, str]:
    env = os.environ.copy()
    env_dir = scratch_root / ".aseprite_env"
    env_dir.mkdir(parents=True, exist_ok=True)
    env["APPDATA"] = str(env_dir)
    env["LOCALAPPDATA"] = str(env_dir)
    env["USERPROFILE"] = str(env_dir)
    return env


def run_aseprite(args: Sequence[str], scratch_root: Optional[Path] = None) -> subprocess.CompletedProcess:
    exe = find_aseprite()
    if exe is None:
        raise FileNotFoundError("Aseprite executable not found. Set ASEPRITE_EXE or verify D:\\Program Files\\Aseprite\\Aseprite.exe")
    scratch = scratch_root or (REPO_ROOT / "ArtSource" / "_tmp")
    scratch.mkdir(parents=True, exist_ok=True)
    proc = subprocess.run(
        [str(exe), "-b", *args],
        env=_aseprite_env(scratch),
        capture_output=True,
        text=True,
        check=False,
    )
    if proc.returncode != 0:
        raise RuntimeError(f"Aseprite failed ({proc.returncode}): {proc.stderr or proc.stdout}")
    return proc


def validate_png(path: Path, expected_size: Optional[Tuple[int, int]] = None) -> Tuple[int, int]:
    if not path.is_file():
        raise FileNotFoundError(f"Missing exported PNG: {path}")
    with Image.open(path) as im:
        if im.mode != "RGBA":
            raise ValueError(f"Expected RGBA mode for {path}, got {im.mode}")
        if expected_size is not None and im.size != expected_size:
            raise ValueError(f"Expected size {expected_size} for {path}, got {im.size}")
        return im.size


def height_to_normal(
    height: np.ndarray,
    alpha: np.ndarray,
    strength: float = 2.6,
    bevel_edge: bool = True,
) -> Image.Image:
    """Convert a float32 heightmap (0..1) + alpha mask (0..255) to a Unity tangent-space pixel normal map."""
    h = height.astype(np.float32).copy()
    mask = alpha > 0

    if bevel_edge and mask.any():
        # Gently slope inward 1px at silhouette boundary for crisp rim-light response
        padded = np.pad(mask.astype(np.float32), 1, mode="constant", constant_values=0.0)
        neighbors = (
            padded[:-2, 1:-1] + padded[2:, 1:-1] + padded[1:-1, :-2] + padded[1:-1, 2:]
        )
        edge = mask & (neighbors < 4.0)
        h[edge] *= 0.65

    padded_h = np.pad(h, 1, mode="edge")
    dx = (padded_h[1:-1, 2:] - padded_h[1:-1, :-2]) * 0.5 * strength
    dy = (padded_h[:-2, 1:-1] - padded_h[2:, 1:-1]) * 0.5 * strength  # +Y is up in Unity normal maps

    nx = -dx
    ny = dy
    nz = np.ones_like(nx, dtype=np.float32)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)
    nx /= length
    ny /= length
    nz /= length

    out = np.zeros((h.shape[0], h.shape[1], 4), dtype=np.uint8)
    out[..., 0] = np.clip((nx * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[..., 1] = np.clip((ny * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[..., 2] = np.clip((nz * 0.5 + 0.5) * 255.0, 0, 255).astype(np.uint8)
    out[..., 3] = 255
    # Neutral flat normal outside mask
    out[~mask] = [128, 128, 255, 255]
    return Image.fromarray(out, mode="RGBA")


def outline_rgba(
    img: Image.Image,
    outline_color: Tuple[int, int, int, int] = (25, 21, 38, 255),
    top_highlight: Optional[Tuple[int, int, int, int]] = None,
) -> Image.Image:
    """Apply clean 1px pixel-art outline around opaque pixels without diagonal bloat."""
    arr = np.array(img.convert("RGBA"), dtype=np.uint8)
    alpha = arr[..., 3] > 0
    padded = np.pad(alpha, 1, mode="constant", constant_values=False)
    up = padded[:-2, 1:-1]
    down = padded[2:, 1:-1]
    left = padded[1:-1, :-2]
    right = padded[1:-1, 2:]
    border = (~alpha) & (up | down | left | right)
    out = arr.copy()
    out[border] = outline_color
    if top_highlight is not None:
        top_edge = border & down & (~up)
        out[top_edge] = top_highlight
    return Image.fromarray(out, mode="RGBA")


def save_aseprite_asset(
    category: str,
    name: str,
    diffuse: Image.Image,
    normal: Optional[Image.Image] = None,
    emission: Optional[Image.Image] = None,
    use_aseprite: bool = True,
) -> Path:
    """Save diffuse (+ optional normal/emission) to ArtSource/*.aseprite and export validated PNGs to Assets/_Game/Art."""
    src_dir = ART_SRC / category
    out_dir = ART_OUT / category
    src_dir.mkdir(parents=True, exist_ok=True)
    out_dir.mkdir(parents=True, exist_ok=True)

    diffuse = diffuse.convert("RGBA")
    out_png = out_dir / f"{name}.png"
    ase_path = src_dir / f"{name}.aseprite"

    if use_aseprite and find_aseprite() is not None:
        with tempfile.TemporaryDirectory() as tmp:
            tmp_dir = Path(tmp)
            diff_tmp = tmp_dir / f"{name}_diffuse.png"
            diffuse.save(diff_tmp)
            norm_tmp = tmp_dir / f"{name}_normal.png"
            emis_tmp = tmp_dir / f"{name}_emission.png"

            lua_lines = [
                f'local spr = Sprite({diffuse.width}, {diffuse.height}, ColorMode.RGB)',
                'local layerDiff = spr.layers[1]',
                'layerDiff.name = "diffuse"',
                f'local imgDiff = Image{{ fromFile="{diff_tmp.as_posix()}" }}',
                'spr:newCel(layerDiff, 1, imgDiff, Point(0, 0))',
            ]
            if normal is not None:
                normal.convert("RGBA").save(norm_tmp)
                lua_lines += [
                    'local layerNorm = spr:newLayer()',
                    'layerNorm.name = "normal"',
                    'layerNorm.isVisible = false',
                    f'local imgNorm = Image{{ fromFile="{norm_tmp.as_posix()}" }}',
                    'spr:newCel(layerNorm, 1, imgNorm, Point(0, 0))',
                ]
            if emission is not None:
                emission.convert("RGBA").save(emis_tmp)
                lua_lines += [
                    'local layerEmis = spr:newLayer()',
                    'layerEmis.name = "emission"',
                    'layerEmis.isVisible = false',
                    f'local imgEmis = Image{{ fromFile="{emis_tmp.as_posix()}" }}',
                    'spr:newCel(layerEmis, 1, imgEmis, Point(0, 0))',
                ]
            lua_lines.append(f'spr:saveAs("{ase_path.as_posix()}")')
            lua_path = tmp_dir / "build.lua"
            lua_path.write_text("\n".join(lua_lines), encoding="utf-8")
            run_aseprite(["--script", str(lua_path)], scratch_root=ART_SRC / "_tmp")
            # Export visible diffuse layer from .aseprite -> runtime PNG via Aseprite CLI
            run_aseprite([str(ase_path), "--save-as", str(out_png)], scratch_root=ART_SRC / "_tmp")
    else:
        diffuse.save(out_png)

    validate_png(out_png, diffuse.size)

    if normal is not None:
        norm_out = out_dir / f"{name}_n.png"
        normal.convert("RGBA").save(norm_out)
        validate_png(norm_out, diffuse.size)
    if emission is not None:
        emis_out = out_dir / f"{name}_e.png"
        emission.convert("RGBA").save(emis_out)
        validate_png(emis_out, diffuse.size)

    return out_png


def save_aseprite_animation(
    category: str,
    sheet_name: str,
    tags: Dict[str, List[Tuple[Image.Image, Optional[Image.Image], Optional[Image.Image], int]]],
    export_individual_frames: Optional[Dict[str, List[str]]] = None,
) -> Path:
    """Assemble multi-frame tagged animation into .aseprite, export sheet+JSON, and optionally per-frame PNGs."""
    src_dir = ART_SRC / category
    out_dir = ART_OUT / category
    src_dir.mkdir(parents=True, exist_ok=True)
    out_dir.mkdir(parents=True, exist_ok=True)

    all_frames = [frame for tag_frames in tags.values() for frame in tag_frames]
    if not all_frames:
        raise ValueError("No frames supplied")
    w, h = all_frames[0][0].size
    ase_path = src_dir / f"{sheet_name}.aseprite"
    sheet_png = out_dir / f"{sheet_name}_sheet.png"
    sheet_json = src_dir / f"{sheet_name}_sheet.json"

    has_norm = any(f[1] is not None for f in all_frames)
    has_emis = any(f[2] is not None for f in all_frames)

    with tempfile.TemporaryDirectory() as tmp:
        tmp_dir = Path(tmp)
        lua_lines = [
            f"local spr = Sprite({w}, {h}, ColorMode.RGB)",
            'local layerDiff = spr.layers[1]',
            'layerDiff.name = "diffuse"',
        ]
        if has_norm:
            lua_lines += ['local layerNorm = spr:newLayer()', 'layerNorm.name = "normal"', 'layerNorm.isVisible = false']
        if has_emis:
            lua_lines += ['local layerEmis = spr:newLayer()', 'layerEmis.name = "emission"', 'layerEmis.isVisible = false']

        frame_idx = 0
        for tag_name, tag_frames in tags.items():
            start_frame = frame_idx + 1
            for diff, norm, emis, dur_ms in tag_frames:
                frame_idx += 1
                if frame_idx > 1:
                    lua_lines.append("spr:newEmptyFrame()")
                lua_lines.append(f"spr.frames[{frame_idx}].duration = {dur_ms / 1000.0:.4f}")
                df = tmp_dir / f"d_{frame_idx}.png"
                diff.convert("RGBA").save(df)
                lua_lines.append(f'spr:newCel(layerDiff, {frame_idx}, Image{{ fromFile="{df.as_posix()}" }}, Point(0, 0))')
                if has_norm and norm is not None:
                    nf = tmp_dir / f"n_{frame_idx}.png"
                    norm.convert("RGBA").save(nf)
                    lua_lines.append(f'spr:newCel(layerNorm, {frame_idx}, Image{{ fromFile="{nf.as_posix()}" }}, Point(0, 0))')
                if has_emis and emis is not None:
                    ef = tmp_dir / f"e_{frame_idx}.png"
                    emis.convert("RGBA").save(ef)
                    lua_lines.append(f'spr:newCel(layerEmis, {frame_idx}, Image{{ fromFile="{ef.as_posix()}" }}, Point(0, 0))')
            end_frame = frame_idx
            lua_lines += [
                f"local t = spr:newTag({start_frame}, {end_frame})",
                f't.name = "{tag_name}"',
            ]

        lua_lines.append(f'spr:saveAs("{ase_path.as_posix()}")')
        lua_path = tmp_dir / "anim.lua"
        lua_path.write_text("\n".join(lua_lines), encoding="utf-8")
        run_aseprite(["--script", str(lua_path)], scratch_root=ART_SRC / "_tmp")
        run_aseprite(
            [
                str(ase_path),
                "--list-tags",
                "--sheet-type",
                "rows",
                "--sheet",
                str(sheet_png),
                "--data",
                str(sheet_json),
                "--format",
                "json-array",
            ],
            scratch_root=ART_SRC / "_tmp",
        )

    validate_png(sheet_png)
    if export_individual_frames:
        for tag_name, filenames in export_individual_frames.items():
            tag_frames = tags[tag_name]
            for i, fname in enumerate(filenames):
                diff, norm, emis, _ = tag_frames[i]
                out_png = out_dir / f"{fname}.png"
                diff.convert("RGBA").save(out_png)
                validate_png(out_png, (w, h))
                if norm is not None:
                    norm.convert("RGBA").save(out_dir / f"{fname}_n.png")
                if emis is not None:
                    emis.convert("RGBA").save(out_dir / f"{fname}_e.png")

    return sheet_png

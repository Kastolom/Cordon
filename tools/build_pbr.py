#!/usr/bin/env python3
"""Build Unity-ready PBR texture sets for the Cordon assets.

Sources:
  Textures/red_brick_03/{diff,nor_gl,rough}.jpg
  Textures/rusty_metal_03/{diff_dark,nor_gl,rough}.jpg
  Textures/_generated/{birch_bark,birch_split_wood}.png

Outputs:
  Textures/pbr/<source>/T_<Material>_{BaseColor,Normal,MetallicSmoothness}.<ext>
  Textures/pbr/_shared/T_White_AO.png
  Textures/pbr/manifest.json
"""

from __future__ import annotations

import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "Textures"
OUT = SRC / "pbr"

RED = SRC / "red_brick_03"
RUST = SRC / "rusty_metal_03"
GEN = SRC / "_generated"


def ensure_dir(path: Path) -> None:
    path.mkdir(parents=True, exist_ok=True)


def copy_base(src: Path, dst: Path) -> None:
    """Copy a base-color map without recompressing it."""
    ensure_dir(dst.parent)
    shutil.copyfile(src, dst)


def normal_from_source(src: Path, dst: Path) -> None:
    """Re-encode an existing normal map losslessly (JPG -> PNG)."""
    ensure_dir(dst.parent)
    Image.open(src).convert("RGB").save(dst, optimize=True)


def normal_from_height(src: Path, dst: Path, strength: float) -> None:
    """Derive a tangent-space normal map from a height-like grayscale image.

    Edges are sampled with wrap-around so tiling textures stay seamless.
    The result is OpenGL-style (Y+); flip the green channel in Unity if the
    lighting reads inverted for a specific material.
    """
    ensure_dir(dst.parent)
    height = Image.open(src).convert("L").filter(ImageFilter.GaussianBlur(1.0))
    h = np.asarray(height, dtype=np.float32) / 255.0
    hp = np.pad(h, ((1, 1), (1, 1)), mode="wrap")

    dx = (hp[1:-1, 2:] - hp[1:-1, :-2]) * strength
    dy = (hp[2:, 1:-1] - hp[:-2, 1:-1]) * strength

    nx = -dx
    ny = -dy
    nz = np.ones_like(h)
    length = np.sqrt(nx * nx + ny * ny + nz * nz)

    rgb = np.dstack((nx / length, ny / length, nz / length)) * 0.5 + 0.5
    Image.fromarray((rgb * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        dst, optimize=True
    )


def metallic_smoothness(
    dst: Path,
    metallic: float,
    rough_src: Path | None = None,
    base_for_variation: Path | None = None,
    smoothness: float | None = None,
    variation: float = 0.0,
) -> None:
    """Pack R=metallic, G/B=1, A=smoothness for URP Lit _MetallicGlossMap."""
    ensure_dir(dst.parent)

    if rough_src is not None:
        rough = np.asarray(Image.open(rough_src).convert("L"), dtype=np.float32) / 255.0
        smooth = 1.0 - rough
    elif base_for_variation is not None and smoothness is not None:
        lum = (
            np.asarray(
                Image.open(base_for_variation).convert("L"), dtype=np.float32
            )
            / 255.0
        )
        smooth = np.clip(smoothness + (lum - 0.5) * variation, 0.02, 0.98)
    elif smoothness is not None:
        # A tiny 8x8 constant map is enough for a uniform material.
        smooth = np.full((8, 8), smoothness, dtype=np.float32)
    else:
        raise ValueError("either rough_src or smoothness must be provided")

    height, width = smooth.shape
    r = np.full((height, width), int(round(metallic * 255.0)), dtype=np.uint8)
    g = np.full((height, width), 255, dtype=np.uint8)
    b = np.full((height, width), 255, dtype=np.uint8)
    a = np.clip(smooth * 255.0, 0, 255).astype(np.uint8)

    Image.fromarray(np.dstack((r, g, b, a)), "RGBA").save(dst, optimize=True)


def flat_ao(dst: Path) -> None:
    ensure_dir(dst.parent)
    Image.new("RGB", (8, 8), (255, 255, 255)).save(dst)


def main() -> None:
    ensure_dir(OUT / "red_brick_03")
    ensure_dir(OUT / "rusty_metal_03")
    ensure_dir(OUT / "_generated")
    ensure_dir(OUT / "_shared")

    manifest: dict[str, dict] = {}

    # --- Red brick ---------------------------------------------------------
    copy_base(
        RED / "diff.jpg", OUT / "red_brick_03" / "T_RedBrick_BaseColor.jpg"
    )
    normal_from_source(
        RED / "nor_gl.jpg", OUT / "red_brick_03" / "T_RedBrick_Normal.png"
    )
    metallic_smoothness(
        OUT / "red_brick_03" / "T_RedBrick_MetallicSmoothness.png",
        metallic=0.0,
        rough_src=RED / "rough.jpg",
    )
    manifest["Mat_RedBrick"] = {
        "base": "red_brick_03/T_RedBrick_BaseColor.jpg",
        "normal": "red_brick_03/T_RedBrick_Normal.png",
        "metallicSmoothness": "red_brick_03/T_RedBrick_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "from rough.jpg",
    }

    # --- Cast iron ---------------------------------------------------------
    copy_base(
        RUST / "diff_dark.jpg", OUT / "rusty_metal_03" / "T_CastIron_BaseColor.jpg"
    )
    normal_from_source(
        RUST / "nor_gl.jpg", OUT / "rusty_metal_03" / "T_CastIron_Normal.png"
    )
    metallic_smoothness(
        OUT / "rusty_metal_03" / "T_CastIron_MetallicSmoothness.png",
        metallic=0.85,
        rough_src=RUST / "rough.jpg",
    )
    manifest["Mat_CastIron"] = {
        "base": "rusty_metal_03/T_CastIron_BaseColor.jpg",
        "normal": "rusty_metal_03/T_CastIron_Normal.png",
        "metallicSmoothness": "rusty_metal_03/T_CastIron_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.85,
        "smoothness": "from rough.jpg",
    }

    # --- Birch bark --------------------------------------------------------
    copy_base(
        GEN / "birch_bark.png", OUT / "_generated" / "T_BirchBark_BaseColor.png"
    )
    normal_from_height(
        GEN / "birch_bark.png",
        OUT / "_generated" / "T_BirchBark_Normal.png",
        strength=1.4,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_BirchBark_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=GEN / "birch_bark.png",
        smoothness=0.15,
        variation=0.10,
    )
    manifest["Mat_BirchBark"] = {
        "base": "_generated/T_BirchBark_BaseColor.png",
        "normal": "_generated/T_BirchBark_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_BirchBark_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.15 +/- 0.05 derived from luminance",
    }

    # --- Split birch wood --------------------------------------------------
    copy_base(
        GEN / "birch_split_wood.png",
        OUT / "_generated" / "T_SplitWood_BaseColor.png",
    )
    normal_from_height(
        GEN / "birch_split_wood.png",
        OUT / "_generated" / "T_SplitWood_Normal.png",
        strength=0.8,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_SplitWood_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=GEN / "birch_split_wood.png",
        smoothness=0.25,
        variation=0.10,
    )
    manifest["Mat_SplitWood"] = {
        "base": "_generated/T_SplitWood_BaseColor.png",
        "normal": "_generated/T_SplitWood_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_SplitWood_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.25 +/- 0.05 derived from luminance",
    }

    # --- Flat AO (SSAO is the real contact-AO source) ----------------------
    flat_ao(OUT / "_shared" / "T_White_AO.png")

    # --- Untextured material scalars used by the Unity setup --------------
    manifest.update(
        {
            "Mat_TinCase": {"metallic": 0.85, "smoothness": 0.60, "baseColor": "#8F9196"},
            "Mat_WhiteEnamel": {
                "metallic": 0.05,
                "smoothness": 0.70,
                "baseColor": "#DBD9C9",
            },
            "Mat_ScaleInk": {
                "metallic": 0.0,
                "smoothness": 0.55,
                "baseColor": "#0B0B0D",
            },
            "Mat_ClearGlass": {
                "metallic": 0.0,
                "smoothness": 0.95,
                "baseColor": "#E6F0F0",
                "transparent": True,
            },
            "Mat_RedAlcohol": {
                "metallic": 0.0,
                "smoothness": 0.90,
                "baseColor": "#6B0405",
            },
            "Mat_Steel_Handle": {
                "metallic": 0.90,
                "smoothness": 0.70,
                "baseColor": "#949490",
            },
            "Mat_EmberBed": {
                "metallic": 0.0,
                "smoothness": 0.10,
                "baseColor": "#0F0B0A",
                "emission": "#FF4A00",
                "emissionStrength": 1.5,
            },
        }
    )

    (OUT / "manifest.json").write_text(
        json.dumps(manifest, indent=2, ensure_ascii=False) + "\n", encoding="utf-8"
    )

    print(f"PBR output: {OUT}")
    for path in sorted(OUT.rglob("*")):
        if path.is_file():
            print(f"  {path.relative_to(OUT)}  {path.stat().st_size / 1024:.0f} KB")


if __name__ == "__main__":
    main()

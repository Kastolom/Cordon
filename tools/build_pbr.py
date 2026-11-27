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


def weathered_from_base(
    src: Path,
    dst: Path,
    desaturate: float = 0.55,
    brightness: float = 0.78,
    tint: tuple[float, float, float] = (1.0, 1.0, 0.97),
) -> None:
    """Turn a saturated wood base map into a grey, sun-bleached variant."""
    ensure_dir(dst.parent)
    arr = np.asarray(Image.open(src).convert("RGB"), dtype=np.float32) / 255.0
    lum = arr[..., 0] * 0.299 + arr[..., 1] * 0.587 + arr[..., 2] * 0.114
    grey = np.dstack((lum, lum, lum))
    out = arr * (1.0 - desaturate) + grey * desaturate
    out = out * brightness
    out = out * np.array(tint, dtype=np.float32)[None, None, :]
    Image.fromarray((out * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        dst, optimize=True
    )


def procedural_rubber(
    height_dst: Path, base_dst: Path, size: int = 256, seed: int = 23
) -> None:
    """Fine rubber grain: height map plus a near-black base colour."""
    ensure_dir(height_dst.parent)
    rng = np.random.default_rng(seed)
    noise = rng.random((size, size)).astype(np.float32)
    img = Image.fromarray((noise * 255.0).astype(np.uint8), "L").filter(
        ImageFilter.GaussianBlur(0.7)
    )
    n = np.asarray(img, dtype=np.float32) / 255.0
    n = (n - n.min()) / max(float(n.max() - n.min()), 1e-6)
    Image.fromarray((n * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    dark = np.array([0.055, 0.055, 0.060], dtype=np.float32)
    light = np.array([0.110, 0.110, 0.115], dtype=np.float32)
    base = dark + (light - dark) * n[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_canvas(
    height_dst: Path,
    base_dst: Path,
    size: int = 256,
    seed: int = 31,
    threads: int = 28,
    rgb: tuple[float, float, float] = (0.62, 0.55, 0.40),
    stain_base: float = 0.86,
    stain_amp: float = 0.20,
) -> None:
    """Plain-weave cloth: woven height, tinted base with worn stains."""
    ensure_dir(height_dst.parent)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    freq = 2.0 * np.pi * threads / size
    weave = 0.5 + 0.5 * np.sin(xx * freq) * np.sin(yy * freq)
    weave = (weave - weave.min()) / max(float(weave.max() - weave.min()), 1e-6)
    Image.fromarray((weave * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    rng = np.random.default_rng(seed)
    stains = rng.random((size, size)).astype(np.float32)
    stains = np.asarray(
        Image.fromarray((stains * 255.0).astype(np.uint8), "L").filter(
            ImageFilter.GaussianBlur(18)
        ),
        dtype=np.float32,
    ) / 255.0
    stains = (stains - stains.min()) / max(float(stains.max() - stains.min()), 1e-6)

    tan = np.array(rgb, dtype=np.float32)
    shade = (0.82 + 0.30 * weave) * (stain_base + stain_amp * stains)
    base = tan[None, None, :] * shade[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_leather(
    height_dst: Path,
    base_dst: Path,
    size: int = 256,
    seed: int = 41,
    rgb: tuple[float, float, float] = (0.36, 0.29, 0.22),
) -> None:
    """Worn leather: fine grain over broad creases, warm brown base."""
    ensure_dir(height_dst.parent)

    def field(seed_value: int, blur: float) -> np.ndarray:
        rng = np.random.default_rng(seed_value)
        arr = (rng.random((size, size)) * 255.0).astype(np.uint8)
        img = Image.fromarray(arr, "L").filter(ImageFilter.GaussianBlur(blur))
        out = np.asarray(img, dtype=np.float32) / 255.0
        return (out - out.min()) / max(float(out.max() - out.min()), 1e-6)

    fine = field(seed, 0.9)
    coarse = field(seed + 1, 5.0)
    h = 0.62 * fine + 0.38 * coarse
    h = (h - h.min()) / max(float(h.max() - h.min()), 1e-6)
    Image.fromarray((h * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    shade = 0.74 + 0.46 * h
    base = np.array(rgb, dtype=np.float32)[None, None, :] * shade[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_fur(
    height_dst: Path,
    base_dst: Path,
    size: int = 256,
    seed: int = 53,
    rgb: tuple[float, float, float] = (0.58, 0.54, 0.49),
) -> None:
    """Short fur: fine grain plus directional strands (elongated along Y)."""
    ensure_dir(height_dst.parent)
    rng = np.random.default_rng(seed)
    noise = (rng.random((size, size)) * 255.0).astype(np.uint8)
    grain = Image.fromarray(noise, "L").filter(ImageFilter.GaussianBlur(0.7))
    # Rotating before a stronger blur stretches the pattern along one axis.
    strands = grain.transpose(Image.ROTATE_90).filter(
        ImageFilter.GaussianBlur(3.5)
    ).transpose(Image.ROTATE_270)

    def norm(img: Image.Image) -> np.ndarray:
        out = np.asarray(img, dtype=np.float32) / 255.0
        return (out - out.min()) / max(float(out.max() - out.min()), 1e-6)

    h = 0.45 * norm(grain) + 0.55 * norm(strands)
    Image.fromarray((h * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    shade = 0.72 + 0.50 * h
    base = np.array(rgb, dtype=np.float32)[None, None, :] * shade[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_rope(
    height_dst: Path,
    base_dst: Path,
    size: int = 256,
    seed: int = 83,
    strands: int = 9,
    rgb: tuple[float, float, float] = (0.55, 0.48, 0.34),
) -> None:
    """Twisted hemp rope: diagonal strands plus fine fibre noise."""
    ensure_dir(height_dst.parent)
    yy, xx = np.mgrid[0:size, 0:size].astype(np.float32)
    freq = 2.0 * np.pi * strands / size
    strands_f = 0.5 + 0.5 * np.sin((xx + yy * 1.7) * freq)

    rng = np.random.default_rng(seed)
    noise = rng.random((size, size)).astype(np.float32)
    noise_img = Image.fromarray((noise * 255.0).astype(np.uint8), "L").filter(
        ImageFilter.GaussianBlur(0.6)
    )
    n = np.asarray(noise_img, dtype=np.float32) / 255.0

    h = 0.72 * strands_f + 0.28 * n
    h = (h - h.min()) / max(float(h.max() - h.min()), 1e-6)
    Image.fromarray((h * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    shade = 0.70 + 0.46 * h
    base = np.array(rgb, dtype=np.float32)[None, None, :] * shade[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_hammered(
    height_dst: Path,
    base_dst: Path,
    size: int = 256,
    seed: int = 101,
    rgb: tuple[float, float, float] = (0.50, 0.51, 0.53),
) -> None:
    """Hammered sheet metal: shallow dents over a fine grain."""
    ensure_dir(height_dst.parent)

    def field(seed_value: int, blur: float) -> np.ndarray:
        rng = np.random.default_rng(seed_value)
        arr = (rng.random((size, size)) * 255.0).astype(np.uint8)
        img = Image.fromarray(arr, "L").filter(ImageFilter.GaussianBlur(blur))
        out = np.asarray(img, dtype=np.float32) / 255.0
        return (out - out.min()) / max(float(out.max() - out.min()), 1e-6)

    dents = field(seed, 6.0)
    grain = field(seed + 1, 0.8)
    h = 0.72 * dents + 0.28 * grain
    h = (h - h.min()) / max(float(h.max() - h.min()), 1e-6)
    Image.fromarray((h * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    shade = 0.80 + 0.34 * h
    base = np.array(rgb, dtype=np.float32)[None, None, :] * shade[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_peeling_paint(
    height_dst: Path,
    base_dst: Path,
    size: int = 256,
    seed: int = 121,
    paint: tuple[float, float, float] = (0.24, 0.31, 0.21),
    metal: tuple[float, float, float] = (0.30, 0.27, 0.24),
) -> None:
    """Green paint with chipped patches revealing darker metal."""
    ensure_dir(height_dst.parent)
    rng = np.random.default_rng(seed)
    noise = (rng.random((size, size)) * 255.0).astype(np.uint8)
    blurred = np.asarray(
        Image.fromarray(noise, "L").filter(ImageFilter.GaussianBlur(3.0)),
        dtype=np.float32,
    ) / 255.0
    blurred = (blurred - blurred.min()) / max(float(blurred.max() - blurred.min()), 1e-6)

    # Chips where the noise is low; soft edge so the mask does not alias.
    mask = np.clip((0.42 - blurred) / 0.10, 0.0, 1.0)
    mask_img = Image.fromarray((mask * 255.0).astype(np.uint8), "L").filter(
        ImageFilter.GaussianBlur(1.2)
    )
    mask = np.asarray(mask_img, dtype=np.float32) / 255.0

    h = 1.0 - 0.55 * mask
    Image.fromarray((h * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    p = np.array(paint, dtype=np.float32)[None, None, :]
    m = np.array(metal, dtype=np.float32)[None, None, :]
    base = p * (1.0 - mask[..., None]) + m * mask[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


def procedural_snow(
    height_dst: Path, base_dst: Path, size: int = 256, seed: int = 17
) -> None:
    """Seamless-ish snow height and a cold white base colour."""
    ensure_dir(height_dst.parent)
    rng = np.random.default_rng(seed)
    noise = rng.random((size, size)).astype(np.float32)
    img = Image.fromarray((noise * 255.0).astype(np.uint8), "L").filter(
        ImageFilter.GaussianBlur(4)
    )
    n = np.asarray(img, dtype=np.float32) / 255.0
    n = (n - n.min()) / max(float(n.max() - n.min()), 1e-6)
    Image.fromarray((n * 255.0).clip(0, 255).astype(np.uint8), "L").save(height_dst)

    shadow = np.array([0.70, 0.77, 0.86], dtype=np.float32)
    lit = np.array([0.96, 0.97, 1.00], dtype=np.float32)
    base = shadow + (lit - shadow) * n[..., None]
    Image.fromarray((base * 255.0).clip(0, 255).astype(np.uint8), "RGB").save(
        base_dst, optimize=True
    )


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

    # --- Weathered grey wood (deadfall, rack in damp corner) ---------------
    weathered_from_base(
        GEN / "birch_split_wood.png",
        OUT / "_generated" / "T_WeatheredWood_BaseColor.png",
        desaturate=0.70,
        brightness=0.56,
    )
    normal_from_height(
        OUT / "_generated" / "T_WeatheredWood_BaseColor.png",
        OUT / "_generated" / "T_WeatheredWood_Normal.png",
        strength=0.7,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_WeatheredWood_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_WeatheredWood_BaseColor.png",
        smoothness=0.18,
        variation=0.08,
    )
    manifest["Mat_WeatheredWood"] = {
        "base": "_generated/T_WeatheredWood_BaseColor.png (desaturated split wood)",
        "normal": "_generated/T_WeatheredWood_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_WeatheredWood_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.18 +/- 0.04 derived from luminance",
    }

    # --- Snow --------------------------------------------------------------
    procedural_snow(
        OUT / "_generated" / "T_Snow_Height.png",
        OUT / "_generated" / "T_Snow_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_Snow_Height.png",
        OUT / "_generated" / "T_Snow_Normal.png",
        strength=0.5,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Snow_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Snow_BaseColor.png",
        smoothness=0.45,
        variation=0.05,
    )
    manifest["Mat_Snow"] = {
        "base": "_generated/T_Snow_BaseColor.png (procedural)",
        "normal": "_generated/T_Snow_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Snow_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.45 +/- 0.025 derived from luminance",
    }

    # --- Rubber ------------------------------------------------------------
    procedural_rubber(
        OUT / "_generated" / "T_Rubber_Height.png",
        OUT / "_generated" / "T_Rubber_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_Rubber_Height.png",
        OUT / "_generated" / "T_Rubber_Normal.png",
        strength=0.9,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Rubber_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Rubber_BaseColor.png",
        smoothness=0.10,
        variation=0.04,
    )
    manifest["Mat_Rubber"] = {
        "base": "_generated/T_Rubber_BaseColor.png (procedural grain)",
        "normal": "_generated/T_Rubber_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Rubber_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.10 +/- 0.02 derived from luminance",
    }

    # --- Canvas ------------------------------------------------------------
    procedural_canvas(
        OUT / "_generated" / "T_Canvas_Height.png",
        OUT / "_generated" / "T_Canvas_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_Canvas_Height.png",
        OUT / "_generated" / "T_Canvas_Normal.png",
        strength=0.8,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Canvas_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Canvas_BaseColor.png",
        smoothness=0.10,
        variation=0.05,
    )
    manifest["Mat_Canvas"] = {
        "base": "_generated/T_Canvas_BaseColor.png (procedural weave)",
        "normal": "_generated/T_Canvas_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Canvas_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.10 +/- 0.025 derived from luminance",
    }

    # --- Leather -----------------------------------------------------------
    procedural_leather(
        OUT / "_generated" / "T_Leather_Height.png",
        OUT / "_generated" / "T_Leather_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_Leather_Height.png",
        OUT / "_generated" / "T_Leather_Normal.png",
        strength=1.1,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Leather_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Leather_BaseColor.png",
        smoothness=0.30,
        variation=0.10,
    )
    manifest["Mat_WornLeather"] = {
        "base": "_generated/T_Leather_BaseColor.png (procedural grain)",
        "normal": "_generated/T_Leather_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Leather_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.30 +/- 0.05 derived from luminance",
    }

    # --- Fur ---------------------------------------------------------------
    procedural_fur(
        OUT / "_generated" / "T_Fur_Height.png",
        OUT / "_generated" / "T_Fur_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_Fur_Height.png",
        OUT / "_generated" / "T_Fur_Normal.png",
        strength=1.3,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Fur_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Fur_BaseColor.png",
        smoothness=0.15,
        variation=0.06,
    )
    manifest["Mat_Fur"] = {
        "base": "_generated/T_Fur_BaseColor.png (procedural strands)",
        "normal": "_generated/T_Fur_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Fur_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.15 +/- 0.03 derived from luminance",
    }

    # --- Wool --------------------------------------------------------------
    procedural_canvas(
        OUT / "_generated" / "T_Wool_Height.png",
        OUT / "_generated" / "T_Wool_BaseColor.png",
        seed=61,
        threads=40,
        rgb=(0.47, 0.46, 0.44),
        stain_base=0.88,
        stain_amp=0.16,
    )
    normal_from_height(
        OUT / "_generated" / "T_Wool_Height.png",
        OUT / "_generated" / "T_Wool_Normal.png",
        strength=0.7,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Wool_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Wool_BaseColor.png",
        smoothness=0.08,
        variation=0.04,
    )
    manifest["Mat_WoolCloth"] = {
        "base": "_generated/T_Wool_BaseColor.png (procedural weave)",
        "normal": "_generated/T_Wool_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Wool_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.08 +/- 0.02 derived from luminance",
    }

    # --- Cotton gauze ------------------------------------------------------
    procedural_canvas(
        OUT / "_generated" / "T_Cotton_Height.png",
        OUT / "_generated" / "T_Cotton_BaseColor.png",
        seed=71,
        threads=52,
        rgb=(0.88, 0.87, 0.83),
        stain_base=0.94,
        stain_amp=0.08,
    )
    normal_from_height(
        OUT / "_generated" / "T_Cotton_Height.png",
        OUT / "_generated" / "T_Cotton_Normal.png",
        strength=0.6,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Cotton_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Cotton_BaseColor.png",
        smoothness=0.10,
        variation=0.04,
    )
    manifest["Mat_Cotton"] = {
        "base": "_generated/T_Cotton_BaseColor.png (procedural gauze)",
        "normal": "_generated/T_Cotton_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Cotton_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.10 +/- 0.02 derived from luminance",
    }

    # --- Burlap ------------------------------------------------------------
    procedural_canvas(
        OUT / "_generated" / "T_Burlap_Height.png",
        OUT / "_generated" / "T_Burlap_BaseColor.png",
        seed=91,
        threads=14,
        rgb=(0.47, 0.40, 0.27),
        stain_base=0.82,
        stain_amp=0.26,
    )
    normal_from_height(
        OUT / "_generated" / "T_Burlap_Height.png",
        OUT / "_generated" / "T_Burlap_Normal.png",
        strength=1.4,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Burlap_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Burlap_BaseColor.png",
        smoothness=0.10,
        variation=0.05,
    )
    manifest["Mat_Burlap"] = {
        "base": "_generated/T_Burlap_BaseColor.png (procedural coarse weave)",
        "normal": "_generated/T_Burlap_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Burlap_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.10 +/- 0.025 derived from luminance",
    }

    # --- Rope --------------------------------------------------------------
    procedural_rope(
        OUT / "_generated" / "T_Rope_Height.png",
        OUT / "_generated" / "T_Rope_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_Rope_Height.png",
        OUT / "_generated" / "T_Rope_Normal.png",
        strength=1.2,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Rope_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_Rope_BaseColor.png",
        smoothness=0.10,
        variation=0.05,
    )
    manifest["Mat_Rope"] = {
        "base": "_generated/T_Rope_BaseColor.png (procedural strands)",
        "normal": "_generated/T_Rope_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_Rope_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.10 +/- 0.025 derived from luminance",
    }

    # --- Aged furniture wood -----------------------------------------------
    weathered_from_base(
        GEN / "birch_split_wood.png",
        OUT / "_generated" / "T_AgedWood_BaseColor.png",
        desaturate=0.16,
        brightness=0.52,
        tint=(1.0, 0.93, 0.84),
    )
    normal_from_height(
        OUT / "_generated" / "T_AgedWood_BaseColor.png",
        OUT / "_generated" / "T_AgedWood_Normal.png",
        strength=0.9,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_AgedWood_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_AgedWood_BaseColor.png",
        smoothness=0.25,
        variation=0.10,
    )
    manifest["Mat_AgedWood"] = {
        "base": "_generated/T_AgedWood_BaseColor.png (warm, darkened split wood)",
        "normal": "_generated/T_AgedWood_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_AgedWood_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.25 +/- 0.05 derived from luminance",
    }

    # --- Hammered metal -----------------------------------------------------
    procedural_hammered(
        OUT / "_generated" / "T_HammeredMetal_Height.png",
        OUT / "_generated" / "T_HammeredMetal_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_HammeredMetal_Height.png",
        OUT / "_generated" / "T_HammeredMetal_Normal.png",
        strength=1.6,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_HammeredMetal_MetallicSmoothness.png",
        metallic=0.75,
        base_for_variation=OUT / "_generated" / "T_HammeredMetal_BaseColor.png",
        smoothness=0.45,
        variation=0.08,
    )
    manifest["Mat_HammeredMetal"] = {
        "base": "_generated/T_HammeredMetal_BaseColor.png (procedural dents)",
        "normal": "_generated/T_HammeredMetal_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_HammeredMetal_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.75,
        "smoothness": "0.45 +/- 0.04 derived from luminance",
    }

    # --- Peeling paint ------------------------------------------------------
    procedural_peeling_paint(
        OUT / "_generated" / "T_PeelingPaint_Height.png",
        OUT / "_generated" / "T_PeelingPaint_BaseColor.png",
    )
    normal_from_height(
        OUT / "_generated" / "T_PeelingPaint_Height.png",
        OUT / "_generated" / "T_PeelingPaint_Normal.png",
        strength=1.2,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_PeelingPaint_MetallicSmoothness.png",
        metallic=0.45,
        base_for_variation=OUT / "_generated" / "T_PeelingPaint_BaseColor.png",
        smoothness=0.40,
        variation=0.08,
    )
    manifest["Mat_PaintedSteel_Peeling"] = {
        "base": "_generated/T_PeelingPaint_BaseColor.png (paint over metal)",
        "normal": "_generated/T_PeelingPaint_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_PeelingPaint_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.45,
        "smoothness": "0.40 +/- 0.04 derived from luminance",
    }

    # --- Axe handle (light birch with varnish) ------------------------------
    weathered_from_base(
        GEN / "birch_split_wood.png",
        OUT / "_generated" / "T_BirchHandle_BaseColor.png",
        desaturate=0.10,
        brightness=1.06,
        tint=(1.02, 1.00, 0.95),
    )
    normal_from_height(
        OUT / "_generated" / "T_BirchHandle_BaseColor.png",
        OUT / "_generated" / "T_BirchHandle_Normal.png",
        strength=0.6,
    )
    metallic_smoothness(
        OUT / "_generated" / "T_BirchHandle_MetallicSmoothness.png",
        metallic=0.0,
        base_for_variation=OUT / "_generated" / "T_BirchHandle_BaseColor.png",
        smoothness=0.40,
        variation=0.08,
    )
    manifest["Mat_BirchHandle"] = {
        "base": "_generated/T_BirchHandle_BaseColor.png (lightened split wood)",
        "normal": "_generated/T_BirchHandle_Normal.png (derived from height)",
        "metallicSmoothness": "_generated/T_BirchHandle_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "0.40 +/- 0.04 derived from luminance",
    }

    # --- Fireclay brick (light lining for the firebox) ----------------------
    weathered_from_base(
        RED / "diff.jpg",
        OUT / "_generated" / "T_Fireclay_BaseColor.png",
        desaturate=0.55,
        brightness=1.70,
        tint=(1.03, 1.00, 0.93),
    )
    normal_from_source(
        RED / "nor_gl.jpg", OUT / "_generated" / "T_Fireclay_Normal.png"
    )
    metallic_smoothness(
        OUT / "_generated" / "T_Fireclay_MetallicSmoothness.png",
        metallic=0.0,
        rough_src=RED / "rough.jpg",
    )
    manifest["Mat_FireclayBrick"] = {
        "base": "_generated/T_Fireclay_BaseColor.png (bleached red brick)",
        "normal": "_generated/T_Fireclay_Normal.png",
        "metallicSmoothness": "_generated/T_Fireclay_MetallicSmoothness.png",
        "ao": "_shared/T_White_AO.png",
        "metallic": 0.0,
        "smoothness": "from rough.jpg",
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
            "Mat_GalvanizedMetal": {
                "metallic": 0.85,
                "smoothness": 0.60,
                "baseColor": "#9AA0A4",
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

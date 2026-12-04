#!/usr/bin/env python3
"""
Deterministic asset normalization pipeline for Crown & Compass (bu_colonization_demo).
Copies and normalizes all assets from Serious Game + Tools/GeneratedArt into
Assets/Art/CrownAndCompass/ with uniform pointy-top hex dimensions, clean alpha,
sanitized filenames, and matching Fog/Dark hex masks.

Run with:
  uv run --with pillow python3 Tools/normalize_serious_game_assets.py
"""
import math
import os
import shutil
from pathlib import Path
from PIL import Image, ImageDraw

SERIOUS_DIR = Path("/Users/pjirawat/Downloads/_Work/Serious Game")
PROJECT_DIR = Path("/Users/pjirawat/Downloads/_Unity Project/bu_colonization_demo")
GENERATED_DIR = PROJECT_DIR / "Tools" / "GeneratedArt"
OUT_ROOT = PROJECT_DIR / "Assets" / "Art" / "CrownAndCompass"

HEX_W = 512
HEX_H = 590


def ensure_dir(path: Path) -> Path:
    path.mkdir(parents=True, exist_ok=True)
    return path


def remove_solid_bg_floodfill(img: Image.Image, tolerance: int = 32) -> Image.Image:
    """
    If corner pixels are opaque (e.g. solid white from generated sprites or solid dark gray
    from village icons), flood-fill from all 4 corners to convert the exterior background
    to transparent RGBA while preserving interior highlights/shadows.
    """
    rgba = img.convert("RGBA")
    px = rgba.load()
    w, h = rgba.size

    corners = [(0, 0), (w - 1, 0), (0, h - 1), (w - 1, h - 1)]
    # Check if already transparent at corners
    if all(px[x, y][3] < 20 for x, y in corners):
        return rgba

    # Sample reference background color from opaque corners
    ref_colors = [px[x, y][:3] for x, y in corners if px[x, y][3] >= 20]
    if not ref_colors:
        return rgba
    ref = tuple(sum(c[i] for c in ref_colors) // len(ref_colors) for i in range(3))

    def color_dist(c1, c2):
        return max(abs(c1[0] - c2[0]), abs(c1[1] - c2[1]), abs(c1[2] - c2[2]))

    visited = bytearray(w * h)
    stack = []
    for x in range(w):
        for y in (0, h - 1):
            if px[x, y][3] >= 20 and color_dist(px[x, y][:3], ref) <= tolerance:
                stack.append((x, y))
    for y in range(h):
        for x in (0, w - 1):
            if px[x, y][3] >= 20 and color_dist(px[x, y][:3], ref) <= tolerance:
                stack.append((x, y))

    while stack:
        cx, cy = stack.pop()
        idx = cy * w + cx
        if visited[idx]:
            continue
        visited[idx] = 1
        r, g, b, a = px[cx, cy]
        d = color_dist((r, g, b), ref)
        if d <= tolerance:
            px[cx, cy] = (r, g, b, 0)
            if cx > 0:
                stack.append((cx - 1, cy))
            if cx + 1 < w:
                stack.append((cx + 1, cy))
            if cy > 0:
                stack.append((cx, cy - 1))
            if cy + 1 < h:
                stack.append((cx, cy + 1))

    # Feather 1px edge halo near transparent pixels that are close to ref color
    feather_tol = tolerance + 28
    px_copy = rgba.copy().load()
    for y in range(1, h - 1):
        for x in range(1, w - 1):
            r, g, b, a = px_copy[x, y]
            if a == 0:
                continue
            if (
                px_copy[x - 1, y][3] == 0
                or px_copy[x + 1, y][3] == 0
                or px_copy[x, y - 1][3] == 0
                or px_copy[x, y + 1][3] == 0
            ):
                d = color_dist((r, g, b), ref)
                if d <= feather_tol:
                    new_a = int(a * max(0.0, (d - tolerance * 0.5) / max(1, feather_tol - tolerance * 0.5)))
                    px[x, y] = (r, g, b, min(a, new_a))

    return rgba


def crop_and_fit(img: Image.Image, target_w: int, target_h: int, pad: int = 0) -> Image.Image:
    rgba = img.convert("RGBA")
    bbox = rgba.getbbox()
    if bbox:
        rgba = rgba.crop(bbox)
    inner_w = target_w - pad * 2
    inner_h = target_h - pad * 2
    scale = min(inner_w / rgba.width, inner_h / rgba.height)
    new_w = max(1, int(round(rgba.width * scale)))
    new_h = max(1, int(round(rgba.height * scale)))
    resized = rgba.resize((new_w, new_h), Image.Resampling.LANCZOS)
    canvas = Image.new("RGBA", (target_w, target_h), (0, 0, 0, 0))
    canvas.paste(resized, ((target_w - new_w) // 2, (target_h - new_h) // 2), resized)
    return canvas


def sanitize_filename(name: str) -> str:
    # Handle macOS colon/slash and accents safely for Unity asset paths
    replacements = {
        ":": "_",
        "/": "_",
        "'": "",
        "\u0301": "",
        "a\u0301": "a",
        "\u00e1": "a",
    }
    out = name
    for k, v in replacements.items():
        out = out.replace(k, v)
    return out.strip()


def generate_hex_mask(color_rgba, out_path: Path):
    """Generates a crisp pointy-top hexagon matching HEX_W x HEX_H."""
    img = Image.new("RGBA", (HEX_W, HEX_H), (0, 0, 0, 0))
    draw = ImageDraw.Draw(img)
    cx, cy = HEX_W / 2.0, HEX_H / 2.0
    rx = HEX_W / 2.0
    ry = HEX_H / 2.0
    pts = [
        (cx, 0),
        (HEX_W, cy - ry * 0.5),
        (HEX_W, cy + ry * 0.5),
        (cx, HEX_H),
        (0, cy + ry * 0.5),
        (0, cy - ry * 0.5),
    ]
    draw.polygon(pts, fill=color_rgba)
    img.save(out_path)


def process_terrain():
    src_dir = SERIOUS_DIR / "Terrain"
    dst_dir = ensure_dir(OUT_ROOT / "Terrain")
    count = 0
    for p in sorted(src_dir.glob("*.png")):
        img = Image.open(p).convert("RGBA")
        bbox = img.getbbox()
        if bbox:
            img = img.crop(bbox)
        # Fit exact pointy-top hex dimensions so every tile snaps on Grid.cellSize (2.55, 2.55)
        normalized = img.resize((HEX_W, HEX_H), Image.Resampling.LANCZOS)
        out_name = sanitize_filename(p.name)
        normalized.save(dst_dir / out_name)
        count += 1

    # Generate matching pointy-top Fog and Dark masks
    generate_hex_mask((10, 22, 30, 140), dst_dir / "HexFog_Normalized.png")
    generate_hex_mask((8, 16, 22, 245), dst_dir / "HexDark_Normalized.png")
    print(f"[Terrain] Normalized {count} hexes + Fog/Dark masks -> {dst_dir}")


def process_ships():
    src_dir = SERIOUS_DIR / "Ship"
    dst_dir = ensure_dir(OUT_ROOT / "Ships")
    count = 0
    for p in sorted(src_dir.glob("*.png")):
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=24)
        fitted = crop_and_fit(img, 256, 256, pad=8)
        fitted.save(dst_dir / sanitize_filename(p.name))
        count += 1
    print(f"[Ships] Normalized {count} ships -> {dst_dir}")


def process_jobs():
    src_dir = SERIOUS_DIR / "Jobs"
    dst_dir = ensure_dir(OUT_ROOT / "Units")
    count = 0
    for p in sorted(src_dir.glob("*.png")):
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=24)
        fitted = crop_and_fit(img, 256, 256, pad=8)
        fitted.save(dst_dir / sanitize_filename(p.name))
        count += 1

    gen_jobs = GENERATED_DIR / "Jobs"
    if gen_jobs.exists():
        for ext in ("*.png", "*.jpg", "*.jpeg"):
            for p in sorted(gen_jobs.glob(ext)):
                img = remove_solid_bg_floodfill(Image.open(p), tolerance=40)
                fitted = crop_and_fit(img, 256, 256, pad=8)
                out_name = sanitize_filename(p.stem) + ".png"
                fitted.save(dst_dir / out_name)
                count += 1
    print(f"[Units] Normalized {count} land unit sprites -> {dst_dir}")


def process_products():
    src_dir = SERIOUS_DIR / "Item Icons"
    dst_dir = ensure_dir(OUT_ROOT / "Products")
    count = 0
    for p in sorted(src_dir.glob("*.png")):
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=22)
        fitted = crop_and_fit(img, 128, 128, pad=4)
        fitted.save(dst_dir / sanitize_filename(p.name))
        count += 1

    # Also import Production Chain 256x256 icons (including _x2 expert badges)
    x2_src = SERIOUS_DIR / "Production Chain" / "Icons_256x256"
    x2_dst = ensure_dir(OUT_ROOT / "Products" / "Badges")
    x2_count = 0
    for p in sorted(x2_src.glob("*.png")):
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=22)
        fitted = crop_and_fit(img, 128, 128, pad=4)
        fitted.save(x2_dst / sanitize_filename(p.name))
        x2_count += 1
    print(f"[Products] Normalized {count} icons + {x2_count} production badges -> {dst_dir}")


def process_buildings():
    iso_src = SERIOUS_DIR / "Town Panel Design" / "Building" / "1B_2D_Painted_Isolated"
    ban_src = SERIOUS_DIR / "Town Panel Design" / "Building" / "2B_2D_Painted_UI_Banner"
    iso_dst = ensure_dir(OUT_ROOT / "Buildings" / "Isolated")
    ban_dst = ensure_dir(OUT_ROOT / "Buildings" / "Banners")

    iso_count = 0
    for p in sorted(iso_src.glob("*.png")):
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=22)
        fitted = crop_and_fit(img, 256, 256, pad=6)
        fitted.save(iso_dst / sanitize_filename(p.name))
        iso_count += 1

    ban_count = 0
    for p in sorted(ban_src.glob("*.png")):
        img = Image.open(p).convert("RGBA")
        # Keep banner crisp at 512x130 for TownPanel performance
        img.thumbnail((512, 160), Image.Resampling.LANCZOS)
        img.save(ban_dst / sanitize_filename(p.name))
        ban_count += 1
    print(f"[Buildings] Normalized {iso_count} isolated + {ban_count} banners")


def process_factions():
    ind_root = SERIOUS_DIR / "Indian"
    nat_flags = ensure_dir(OUT_ROOT / "Factions" / "Native" / "Flags")
    nat_leaders = ensure_dir(OUT_ROOT / "Factions" / "Native" / "Leaders")
    nat_villages = ensure_dir(OUT_ROOT / "Factions" / "Native" / "Villages")

    c_f = c_l = c_v = 0
    for p in sorted((ind_root / "Flags").glob("*.png")):
        img = Image.open(p).convert("RGBA")
        crop_and_fit(img, 256, 256, pad=4).save(nat_flags / sanitize_filename(p.name))
        c_f += 1

    for p in sorted((ind_root / "Leader").glob("*.png")):
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=12)
        crop_and_fit(img, 512, 1024, pad=8).save(nat_leaders / sanitize_filename(p.name))
        c_l += 1

    for p in sorted((ind_root / "Village").glob("*.png")):
        # Villages have exact solid (30,30,30) backdrop; low tolerance preserves stone shadows
        img = remove_solid_bg_floodfill(Image.open(p), tolerance=8)
        crop_and_fit(img, 256, 256, pad=8).save(nat_villages / sanitize_filename(p.name))
        c_v += 1

    # Generated European Viceroys & European Colonial Town
    gen_eu = GENERATED_DIR / "European"
    eu_dst = ensure_dir(OUT_ROOT / "Factions" / "European")
    c_eu = 0
    if gen_eu.exists():
        for ext in ("*.png", "*.jpg", "*.jpeg"):
            for p in sorted(gen_eu.glob(ext)):
                img = remove_solid_bg_floodfill(Image.open(p), tolerance=40)
                out_name = sanitize_filename(p.stem) + ".png"
                if "Town" in p.name:
                    crop_and_fit(img, 256, 256, pad=8).save(eu_dst / out_name)
                else:
                    crop_and_fit(img, 512, 1024, pad=8).save(eu_dst / out_name)
                c_eu += 1

    # Ensure European_Colony_Town.png exists using painted Stockade + Town Hall style
    eu_town_out = eu_dst / "European_Colony_Town.png"
    if not eu_town_out.exists():
        stockade_src = SERIOUS_DIR / "Town Panel Design" / "Building" / "1B_2D_Painted_Isolated" / "Stockade.png"
        if stockade_src.exists():
            img = remove_solid_bg_floodfill(Image.open(stockade_src), tolerance=24)
            crop_and_fit(img, 256, 256, pad=6).save(eu_town_out)
            c_eu += 1

    print(f"[Factions] Native flags={c_f}, leaders={c_l}, villages={c_v}; European={c_eu}")


def process_ui_screens_and_dialogs():
    # 1. Crown & Compass Unity_Assets (Backgrounds, UI_Overlays, Buttons)
    cc_src = SERIOUS_DIR / "Crown_and_Compass_UI_Screens" / "Unity_Assets"
    for sub in ("Backgrounds", "UI_Overlays", "Buttons"):
        dst = ensure_dir(OUT_ROOT / "UI" / "Screens" / sub)
        for p in sorted((cc_src / sub).glob("*.png")):
            shutil.copy2(p, dst / sanitize_filename(p.name))

    # 2. Dialogue UI Design (01_European_Port through 10_Main_Menu)
    dlg_src = SERIOUS_DIR / "Dialogue UI Design"
    dlg_dst = ensure_dir(OUT_ROOT / "UI" / "Dialogs")
    copied = 0
    for folder in sorted(dlg_src.iterdir()):
        if not folder.is_dir():
            continue
        target_folder = ensure_dir(dlg_dst / sanitize_filename(folder.name))
        for p in sorted(folder.rglob("*.png")):
            if p.name == "Sample_Text.png":
                continue  # Skip sample text previews so runtime uses clean Blank/Background/Plate
            rel = p.relative_to(folder)
            out_file = target_folder / Path(*[sanitize_filename(part) for part in rel.parts])
            ensure_dir(out_file.parent)
            shutil.copy2(p, out_file)
            copied += 1

    print(f"[UI] Copied Crown & Compass Screens + {copied} Dialogue UI assets")


def main():
    ensure_dir(OUT_ROOT)
    process_terrain()
    process_ships()
    process_jobs()
    process_products()
    process_buildings()
    process_factions()
    process_ui_screens_and_dialogs()
    print("Asset normalization complete.")


if __name__ == "__main__":
    main()

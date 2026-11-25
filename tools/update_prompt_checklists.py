#!/usr/bin/env python3
"""Insert the shared acceptance checklist into every Cordon asset prompt.

The prompt collection has two layouts:
  * 64 files: ## 6. Чек-лист приёмки -> ## 7. Референс
  * 12 files: ## 5. Чек-лист приёмки -> ## 6. Референс

The script is idempotent and only appends checklist bullets; it never edits
the prompt text, dimensions or material tables.
"""

from __future__ import annotations

import re
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
PROMPTS = ROOT / "Prompts"

MARKER = "Все материалы из списка присутствуют отдельными слотами"
BULLETS = [
    "- [ ] Все материалы из списка присутствуют отдельными слотами; после join/dedupe у каждого материала есть полигоны.",
    "- [ ] Число материалов в FBX/GLB совпадает с ожидаемым; нет материала с нулевым числом полигонов.",
    "- [ ] Unity: Bake Axis Conversion включён, модель вертикальна (высота по Y), у Renderer нет <null> материалов.",
    "- [ ] PBR-карты (BaseColor, Normal, MetallicSmoothness, AO), если предусмотрены, назначены в URP Lit без magenta.",
]
ADDITION = "\n".join(BULLETS) + "\n\n"


def update_file(path: Path) -> str:
    text = path.read_text(encoding="utf-8")
    if MARKER in text:
        normalized = re.sub(
            r"\n{2,}" + re.escape(BULLETS[0]),
            "\n" + BULLETS[0],
            text,
            count=1,
        )
        if normalized != text:
            with path.open("w", encoding="utf-8", newline="\n") as handle:
                handle.write(normalized)
            return "normalized"
        return "already"

    if "## 6. Чек-лист приёмки" in text and "## 7. Референс" in text:
        heading = "## 7. Референс"
        layout = "7-section"
    elif "## 5. Чек-лист приёмки" in text and "## 6. Референс" in text:
        heading = "## 6. Референс"
        layout = "6-section"
    else:
        raise RuntimeError(f"{path}: no known checklist/reference layout")

    updated = re.sub(
        r"\n{2,}" + re.escape(heading),
        "\n" + ADDITION + heading,
        text,
        count=1,
    )
    with path.open("w", encoding="utf-8", newline="\n") as handle:
        handle.write(updated)
    return layout


def main() -> None:
    files = sorted(
        path
        for path in PROMPTS.rglob("*.md")
        if path.name != "README.md"
    )
    counts = {"7-section": 0, "6-section": 0, "already": 0, "normalized": 0}

    for path in files:
        counts[update_file(path)] += 1

    print(f"files: {len(files)}")
    for key, value in counts.items():
        print(f"  {key}: {value}")

    missing = [
        path
        for path in files
        if MARKER not in path.read_text(encoding="utf-8")
    ]
    if missing:
        raise RuntimeError("checklist missing in: " + ", ".join(str(p) for p in missing))
    print("verification: all files contain the shared checklist")


if __name__ == "__main__":
    main()

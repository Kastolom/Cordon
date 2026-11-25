"""Material-slot helpers shared by the Cordon Blender generators.

The common failure mode is calling ``ob.data.materials.clear()`` while
deduplicating slots: Blender resets every polygon's ``material_index`` to 0,
so a joined asset silently loses all materials except the first one.
"""

from __future__ import annotations

import bpy


def dedupe_preserving_materials(ob: bpy.types.Object) -> list[bpy.types.Material]:
    """Remove duplicate material slots without losing per-face assignments.

    Returns the new material list in slot order.
    """
    poly_mats: list[bpy.types.Material | None] = []
    for poly in ob.data.polygons:
        if poly.material_index < len(ob.material_slots):
            poly_mats.append(ob.material_slots[poly.material_index].material)
        else:
            poly_mats.append(None)

    order: list[bpy.types.Material] = []
    seen: set[str] = set()
    for material in poly_mats:
        if material is not None and material.name not in seen:
            seen.add(material.name)
            order.append(material)

    # Clearing resets material_index on every polygon, so restore it below
    # from the per-polygon copy made above.
    ob.data.materials.clear()
    for material in order:
        ob.data.materials.append(material)

    index = {material.name: i for i, material in enumerate(order)}
    for poly, material in zip(ob.data.polygons, poly_mats):
        poly.material_index = index.get(material.name, 0) if material is not None else 0

    return order


def assert_material_slots(
    ob: bpy.types.Object, expected: set[str] | None = None
) -> None:
    """Fail loudly if a slot is empty, duplicated or unused by any polygon."""
    slots = [slot.material for slot in ob.material_slots]
    names = [material.name for material in slots if material is not None]

    if not names:
        raise RuntimeError(f"{ob.name}: no materials on the mesh")

    duplicates = {name for name in names if names.count(name) > 1}
    if duplicates:
        raise RuntimeError(f"{ob.name}: duplicate material slots: {sorted(duplicates)}")

    used_indices = {poly.material_index for poly in ob.data.polygons}
    used_names = {
        slots[i].name
        for i in used_indices
        if i < len(slots) and slots[i] is not None
    }

    unused = [name for name in names if name not in used_names]
    if unused:
        raise RuntimeError(f"{ob.name}: materials with no polygons: {unused}")

    if expected is not None:
        missing = sorted(set(expected) - set(names))
        if missing:
            raise RuntimeError(f"{ob.name}: missing expected materials: {missing}")

"""
Apex Peaks — Extended Blender FBX Asset Generator
Exports:
  - city_bus.fbx
  - sports_car.fbx
  - monster_truck.fbx
  - restaurant.fbx
  - barber_shop.fbx
  - supermarket.fbx
"""

import os
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
OUT_DIR = os.path.normpath(os.path.join(SCRIPT_DIR, "..", "Assets", "Models"))
os.makedirs(OUT_DIR, exist_ok=True)


def reset_scene():
    bpy.ops.wm.read_factory_settings(use_empty=True)


def make_mat(name, color, metallic=0.1, roughness=0.5):
    mat = bpy.data.materials.new(name=name)
    bsdf = mat.node_tree.nodes.get("Principled BSDF") if mat.node_tree else None
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (*color, 1.0)
        bsdf.inputs["Metallic"].default_value = metallic
        bsdf.inputs["Roughness"].default_value = roughness
    return mat


def add_box(name, loc, scale, mat):
    bpy.ops.mesh.primitive_cube_add(size=1.0, location=loc)
    obj = bpy.context.active_object
    obj.name = name
    obj.scale = scale
    bpy.ops.object.transform_apply(scale=True)
    obj.data.materials.append(mat)
    return obj


def add_cyl(name, loc, radius, depth, rot, mat, verts=16):
    bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=radius, depth=depth, location=loc, rotation=rot)
    obj = bpy.context.active_object
    obj.name = name
    obj.data.materials.append(mat)
    return obj


def export_fbx(filename):
    path = os.path.join(OUT_DIR, filename)
    bpy.ops.export_scene.fbx(
        filepath=path,
        use_selection=False,
        axis_forward="-Z",
        axis_up="Y",
        apply_scale_options="FBX_SCALE_UNITS",
    )
    print(f"[EXPORTED] {path}")


def build_city_bus():
    reset_scene()
    body = make_mat("Bus_Body", (0.10, 0.48, 0.85), 0.35, 0.35)
    glass = make_mat("Bus_Glass", (0.06, 0.09, 0.14), 0.85, 0.1)
    tire = make_mat("Bus_Tire", (0.05, 0.05, 0.06), 0.0, 0.9)
    add_box("Body", (0, 1.75, 0), (7.2, 2.2, 2.35), body)
    add_box("Windows", (0.2, 2.15, 0), (6.5, 0.85, 2.40), glass)
    for wx in (-2.4, 2.4):
        for wz in (-1.2, 1.2):
            add_cyl(f"Wheel_{wx}_{wz}", (wx, 0.62, wz), 0.62, 0.48, (1.5708, 0, 0), tire)
    export_fbx("city_bus.fbx")


def build_sports_car():
    reset_scene()
    body = make_mat("SC_Body", (0.92, 0.72, 0.05), 0.65, 0.22)
    glass = make_mat("SC_Glass", (0.05, 0.07, 0.12), 0.9, 0.08)
    tire = make_mat("SC_Tire", (0.04, 0.04, 0.05), 0.0, 0.9)
    add_box("Chassis", (0, 0.68, 0), (4.45, 0.65, 2.02), body)
    add_box("Cabin", (-0.25, 1.22, 0), (1.85, 0.52, 1.76), glass)
    add_box("Spoiler", (-2.05, 1.15, 0), (0.35, 0.10, 1.90), body)
    for wx in (-1.45, 1.45):
        for wz in (-1.02, 1.02):
            add_cyl(f"Wheel_{wx}_{wz}", (wx, 0.45, wz), 0.45, 0.42, (1.5708, 0, 0), tire)
    export_fbx("sports_car.fbx")


def build_monster_truck():
    reset_scene()
    body = make_mat("MT_Body", (0.05, 0.52, 0.88), 0.5, 0.3)
    tire = make_mat("MT_Tire", (0.05, 0.05, 0.06), 0.0, 0.92)
    add_box("Chassis", (0, 1.55, 0), (4.8, 1.10, 2.2), body)
    add_box("Cabin", (0.1, 2.45, 0), (2.1, 0.85, 1.95), body)
    for wx in (-1.75, 1.75):
        for wz in (-1.28, 1.28):
            add_cyl(f"Wheel_{wx}_{wz}", (wx, 0.92, wz), 0.92, 0.72, (1.5708, 0, 0), tire)
    export_fbx("monster_truck.fbx")


def build_restaurant():
    reset_scene()
    wall = make_mat("Rest_Wall", (0.86, 0.78, 0.68), 0.0, 0.7)
    roof = make_mat("Rest_Roof", (0.78, 0.22, 0.16), 0.0, 0.5)
    add_box("Building", (0, 2.2, 0), (8.5, 4.4, 6.2), wall)
    add_box("SignRoof", (0, 4.5, 0), (9.2, 0.6, 6.8), roof)
    export_fbx("restaurant.fbx")


def build_barber_shop():
    reset_scene()
    wall = make_mat("Barb_Wall", (0.90, 0.90, 0.94), 0.0, 0.6)
    stripe = make_mat("Barb_Stripe", (0.15, 0.40, 0.88), 0.1, 0.4)
    add_box("Building", (0, 2.0, 0), (6.0, 4.0, 5.0), wall)
    add_box("Awning", (0, 2.9, 2.9), (6.2, 0.35, 1.2), stripe)
    export_fbx("barber_shop.fbx")


def build_supermarket():
    reset_scene()
    wall = make_mat("Sup_Wall", (0.85, 0.88, 0.90), 0.0, 0.65)
    trim = make_mat("Sup_Trim", (0.12, 0.66, 0.36), 0.0, 0.45)
    add_box("Building", (0, 2.8, 0), (12.0, 5.6, 8.0), wall)
    add_box("RoofTrim", (0, 5.7, 0), (12.4, 0.6, 8.4), trim)
    export_fbx("supermarket.fbx")


if __name__ == "__main__":
    build_city_bus()
    build_sports_car()
    build_monster_truck()
    build_restaurant()
    build_barber_shop()
    build_supermarket()
    print("[DONE] Extra FBX assets exported to:", OUT_DIR)

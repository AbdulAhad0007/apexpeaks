"""
Apex Peaks — Blender Python Asset Generator
Run from terminal once Blender is installed:
  blender --background --python generate_assets.py

Exports FBX models into ../Assets/Models/:
  - suv_offroad.fbx
  - pickup_truck.fbx
  - npc_pedestrian.fbx
  - petrol_station.fbx
  - roadside_shop.fbx
  - garage_building.fbx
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
    mat.use_nodes = True
    bsdf = mat.node_tree.nodes.get("Principled BSDF")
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


def build_suv():
    reset_scene()
    body = make_mat("SUV_Body", (0.88, 0.14, 0.20), metallic=0.5, roughness=0.3)
    glass = make_mat("SUV_Glass", (0.06, 0.09, 0.14), metallic=0.8, roughness=0.12)
    tire = make_mat("SUV_Tire", (0.05, 0.05, 0.06), metallic=0.0, roughness=0.9)
    rim = make_mat("SUV_Rim", (0.78, 0.80, 0.84), metallic=0.85, roughness=0.2)

    add_box("Chassis", (0, 0.95, 0), (4.4, 0.95, 2.0), body)
    add_box("Cabin", (-0.25, 1.75, 0), (2.3, 0.78, 1.82), body)
    add_box("Windshield", (-0.25, 1.78, 0), (2.38, 0.50, 1.88), glass)
    for wx in (-1.5, 1.5):
        for wz in (-1.05, 1.05):
            add_cyl(f"Wheel_{wx}_{wz}", (wx, 0.55, wz), 0.55, 0.45, (1.5708, 0, 0), tire)
            add_cyl(f"Rim_{wx}_{wz}", (wx, 0.55, wz), 0.30, 0.48, (1.5708, 0, 0), rim, 12)
    export_fbx("suv_offroad.fbx")


def build_pickup():
    reset_scene()
    body = make_mat("Pickup_Body", (0.08, 0.42, 0.78), metallic=0.45, roughness=0.35)
    bed = make_mat("Pickup_Bed", (0.12, 0.13, 0.15), metallic=0.1, roughness=0.8)
    tire = make_mat("Pickup_Tire", (0.05, 0.05, 0.06), metallic=0.0, roughness=0.9)

    add_box("Chassis", (0, 0.95, 0), (5.0, 0.90, 2.05), body)
    add_box("Cabin", (0.65, 1.75, 0), (1.9, 0.82, 1.88), body)
    add_box("CargoBed", (-1.3, 1.42, 0), (2.0, 0.25, 1.75), bed)
    for wx in (-1.75, 1.75):
        for wz in (-1.08, 1.08):
            add_cyl(f"Wheel_{wx}_{wz}", (wx, 0.58, wz), 0.58, 0.48, (1.5708, 0, 0), tire)
    export_fbx("pickup_truck.fbx")


def build_npc():
    reset_scene()
    skin = make_mat("NPC_Skin", (0.86, 0.70, 0.56), roughness=0.6)
    shirt = make_mat("NPC_Shirt", (0.20, 0.55, 0.85), roughness=0.7)
    pants = make_mat("NPC_Pants", (0.16, 0.20, 0.28), roughness=0.8)

    add_box("Torso", (0, 1.15, 0), (0.45, 0.65, 0.28), shirt)
    add_box("Head", (0, 1.66, 0), (0.30, 0.30, 0.30), skin)
    add_box("LeftLeg", (-0.11, 0.42, 0), (0.16, 0.82, 0.18), pants)
    add_box("RightLeg", (0.11, 0.42, 0), (0.16, 0.82, 0.18), pants)
    add_box("LeftArm", (-0.32, 1.18, 0), (0.14, 0.58, 0.14), shirt)
    add_box("RightArm", (0.32, 1.18, 0), (0.14, 0.58, 0.14), shirt)
    export_fbx("npc_pedestrian.fbx")


def build_petrol_station():
    reset_scene()
    roof = make_mat("PS_Roof", (0.92, 0.22, 0.18), roughness=0.4)
    wall = make_mat("PS_Wall", (0.90, 0.90, 0.92), roughness=0.6)
    pump = make_mat("PS_Pump", (0.95, 0.72, 0.10), roughness=0.35)

    add_box("Canopy", (0, 4.4, 0), (9.0, 0.5, 5.5), roof)
    for px in (-3.6, 3.6):
        add_box(f"Pillar_{px}", (px, 2.1, 0), (0.45, 4.2, 0.45), wall)
    for x in (-1.6, 1.6):
        add_box(f"Pump_{x}", (x, 0.95, 0), (0.65, 1.9, 0.55), pump)
    add_box("Office", (0, 1.6, -4.8), (6.5, 3.2, 3.2), wall)
    export_fbx("petrol_station.fbx")


def build_shop():
    reset_scene()
    wall = make_mat("Shop_Wall", (0.85, 0.78, 0.68), roughness=0.75)
    awning = make_mat("Shop_Awning", (0.14, 0.56, 0.34), roughness=0.6)
    add_box("Building", (0, 2.0, 0), (5.5, 4.0, 4.2), wall)
    add_box("Awning", (0, 2.6, 2.5), (5.7, 0.3, 1.2), awning)
    export_fbx("roadside_shop.fbx")


def build_garage():
    reset_scene()
    wall = make_mat("Gar_Wall", (0.38, 0.42, 0.48), roughness=0.7)
    door = make_mat("Gar_Door", (0.95, 0.48, 0.12), roughness=0.45)
    add_box("Building", (0, 2.4, 0), (8.0, 4.8, 6.0), wall)
    add_box("ShutterDoor", (0, 1.7, 3.05), (4.6, 3.4, 0.18), door)
    export_fbx("garage_building.fbx")


if __name__ == "__main__":
    build_suv()
    build_pickup()
    build_npc()
    build_petrol_station()
    build_shop()
    build_garage()
    print("[DONE] All FBX assets generated in:", OUT_DIR)

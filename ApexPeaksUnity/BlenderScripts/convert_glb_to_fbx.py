"""
Batch converts downloaded CC0 .glb / .gltf files into Unity-ready .fbx files
with embedded textures into Assets/Game/<Category>/.
"""

import os
import sys
import bpy

SCRIPT_DIR = os.path.dirname(os.path.abspath(__file__))
PROJECT_ROOT = os.path.normpath(os.path.join(SCRIPT_DIR, ".."))
TEMP_ROOT = os.path.join(PROJECT_ROOT, "TempAssets")
GAME_ROOT = os.path.join(PROJECT_ROOT, "Assets", "Game")

FOLDER_MAP = {
    "Vehicles_Car": "Vehicles",
    "Vehicles_Racing": "Vehicles",
    "Characters": "Characters",
    "NPCs": "NPCs",
    "NPCs_Market": "NPCs",
    "Animations": "Animations",
    "Roads": "Roads",
    "Buildings_Com": "Buildings/Commercial",
    "Buildings_Sub": "Buildings/Suburban",
    "Buildings_Ind": "Buildings/Industrial",
    "Shops_Mkt": "Shops",
    "Shops_Food": "Shops",
    "Garages": "Garages",
    "Vegetation": "Vegetation",
    "PH_Props": "Props",
}


def resolve_target_path(src_path):
    rel = os.path.relpath(src_path, TEMP_ROOT)
    parts = rel.split(os.sep)
    top = parts[0]
    target_dir = FOLDER_MAP.get(top, top)
    base_name = os.path.splitext(parts[-1])[0]
    # Put Poly Haven natural boulders/trees into Vegetation
    if top == "PH_Props" and base_name in ("boulder_01", "rock_07", "fir_sapling"):
        target_dir = "Vegetation"
    # Prefix commercial/suburban/industrial building names cleanly
    if top == "Buildings_Com":
        base_name = "com_" + base_name
    elif top == "Buildings_Sub":
        base_name = "sub_" + base_name
    elif top == "Buildings_Ind":
        base_name = "ind_" + base_name
    return os.path.join(GAME_ROOT, target_dir, base_name + ".fbx")


def convert_file(src_path, dst_path):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    ext = os.path.splitext(src_path)[1].lower()
    if ext in (".glb", ".gltf"):
        bpy.ops.import_scene.gltf(filepath=src_path)
    else:
        return

    os.makedirs(os.path.dirname(dst_path), exist_ok=True)
    bpy.ops.export_scene.fbx(
        filepath=dst_path,
        use_selection=False,
        axis_forward="-Z",
        axis_up="Y",
        path_mode="COPY",
        embed_textures=True,
        bake_anim=True,
        add_leaf_bones=False,
    )
    print(f"[FBX] {dst_path}")


def main():
    if not os.path.isdir(TEMP_ROOT):
        print("TempAssets folder not found:", TEMP_ROOT)
        return

    count = 0
    for root, _, files in os.walk(TEMP_ROOT):
        for fn in files:
            ext = os.path.splitext(fn)[1].lower()
            if ext not in (".glb", ".gltf"):
                continue
            src = os.path.join(root, fn)
            dst = resolve_target_path(src)
            if os.path.exists(dst):
                continue
            try:
                convert_file(src, dst)
                count += 1
            except Exception as e:
                print(f"[ERR] {src}: {e}", file=sys.stderr)
    print(f"[DONE] Converted {count} models to FBX.")


if __name__ == "__main__":
    main()

"""
Headless Blender script to clean up mesh geometry (fixing self-intersecting n-gons)
and export an FBX using Unity 2022.3's exact Unity-BlenderToFBX.py settings.

Usage:
    blender --background Assets/Models/b2.1.blend --python Tools/clean_and_export_fbx.py -- Assets/Models/b2.1.fbx

Optional: pass --save-blend <path> to also save a cleaned .blend file:
    blender --background Assets/Models/b2.1.blend --python Tools/clean_and_export_fbx.py -- Assets/Models/b2.1.fbx --save-blend Assets/Models/b2.1_clean.blend
"""

import os
import sys
import bpy
import bmesh


def parse_args():
    argv = sys.argv
    if "--" not in argv:
        raise SystemExit("Usage: blender --background <in.blend> --python clean_and_export_fbx.py -- <out.fbx> [--save-blend <out.blend>]")

    extra = argv[argv.index("--") + 1:]
    if not extra:
        raise SystemExit("Missing output .fbx path after '--'.")

    out_fbx = os.path.abspath(extra[0])
    out_blend = None
    if "--save-blend" in extra:
        idx = extra.index("--save-blend")
        if idx + 1 >= len(extra):
            raise SystemExit("Missing path after '--save-blend'.")
        out_blend = os.path.abspath(extra[idx + 1])

    return out_fbx, out_blend


def clean_all_meshes():
    cleaned_count = 0
    total_ngons = 0

    for mesh in bpy.data.meshes:
        if mesh.users == 0:
            continue

        bm = bmesh.new()
        bm.from_mesh(mesh)

        ngons = sum(1 for f in bm.faces if len(f.verts) > 4)
        total_ngons += ngons

        # 1. Merge overlapping vertices and remove zero-area / degenerate geometry
        bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)
        bmesh.ops.dissolve_degenerate(bm, dist=1e-5, edges=bm.edges[:])

        # 2. Triangulate all faces so Unity never has to triangulate self-intersecting n-gons
        bmesh.ops.triangulate(
            bm,
            faces=bm.faces[:],
            quad_method="BEAUTY",
            ngon_method="BEAUTY",
        )

        # 3. Ensure consistent outward normals
        bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])

        bm.to_mesh(mesh)
        bm.free()
        mesh.update()
        cleaned_count += 1

    print(f"[clean_and_export_fbx] Cleaned & triangulated {cleaned_count} meshes ({total_ngons} n-gons triangulated).")


def export_fbx(out_fbx):
    os.makedirs(os.path.dirname(out_fbx), exist_ok=True)

    # Matches Unity 2022.3's Unity-BlenderToFBX.py export settings so scale,
    # orientation, and object/mesh names stay identical to direct .blend import.
    bpy.ops.export_scene.fbx(
        filepath=out_fbx,
        check_existing=False,
        use_selection=False,
        use_active_collection=False,
        object_types={"ARMATURE", "CAMERA", "LIGHT", "MESH", "OTHER", "EMPTY"},
        use_mesh_modifiers=True,
        mesh_smooth_type="OFF",
        use_custom_props=True,
        bake_anim_use_nla_strips=False,
        bake_anim_use_all_actions=False,
        apply_scale_options="FBX_SCALE_ALL",
    )
    print(f"[clean_and_export_fbx] Exported FBX: {out_fbx}")


def main():
    out_fbx, out_blend = parse_args()
    clean_all_meshes()
    export_fbx(out_fbx)

    if out_blend:
        os.makedirs(os.path.dirname(out_blend), exist_ok=True)
        bpy.ops.wm.save_as_mainfile(filepath=out_blend)
        print(f"[clean_and_export_fbx] Saved cleaned blend: {out_blend}")


if __name__ == "__main__":
    main()

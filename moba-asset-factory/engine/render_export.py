"""GLB export and preview render helpers (run inside Blender headless)."""

import bpy
import json
import os

from context import Context


def export_glb(out_dir, asset_id):
    ctx = Context()
    os.makedirs(out_dir, exist_ok=True)
    path = os.path.join(out_dir, "model.glb")
    if os.path.exists(path):
        os.remove(path)

    bpy.ops.object.select_all(action="SELECT")
    # keep meshes and empties; drop cameras/lights unless preview-specific
    bpy.ops.export_scene.gltf(
        filepath=path,
        export_format="GLB",
        use_selection=False,
        export_yup=True,
        export_apply=True,
    )
    return path


def render_preview(out_dir, asset_id, bounds=None):
    """Render a 512x512 transparent preview from a 3/4 view camera."""
    ctx = Context()
    render = ctx.config.get("defaultRenderSettings", {})
    out_dir = ctx.config.get("project", {}).get("previewRoot", os.path.join(ctx.repo, "moba-asset-factory", "output", "preview"))
    path_dir = os.path.join(ctx.repo, out_dir, asset_id)
    os.makedirs(path_dir, exist_ok=True)

    # camera distance based on content bounds
    cam_dist = render.get("previewCameraDistance", 6.0)
    cam_height = render.get("previewCameraHeight", 2.0)

    # remove pre-existing cameras/lights
    for obj in list(bpy.data.objects):
        if obj.type in ("CAMERA", "LIGHT"):
            bpy.data.objects.remove(obj, do_unlink=True)

    cam_data = bpy.data.cameras.new("PreviewCam")
    cam = bpy.data.objects.new("PreviewCam", cam_data)
    bpy.context.collection.objects.link(cam)
    cam.location = (cam_dist * 0.7, cam_height, cam_dist * 0.7)
    cam.rotation_euler = (1.0, 0.0, 0.75)

    light_data = bpy.data.lights.new("KeyLight", type="SUN")
    light_data.energy = 3.0
    light = bpy.data.objects.new("PreviewLight", light_data)
    bpy.context.collection.objects.link(light)
    light.rotation_euler = (0.9, 0.2, 0.6)

    scene = bpy.context.scene
    scene.camera = cam
    engine_name = render.get("engine", "BLENDER_EEVEE")
    if engine_name not in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        engine_name = "BLENDER_EEVEE"
    scene.render.engine = engine_name
    scene.render.resolution_x = render.get("resolutionX", 512)
    scene.render.resolution_y = render.get("resolutionY", 512)
    scene.render.film_transparent = render.get("transparentBackground", True)
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"

    out_path = os.path.join(path_dir, "preview.png")
    scene.render.filepath = out_path
    bpy.ops.render.render(write_still=True)
    return out_path
# MakeLantern.py - builds the courtyard lantern in Blender and exports it for Unity.
# Run it with:
#   /Applications/Blender.app/Contents/MacOS/Blender --background --python Blender/MakeLantern.py
# It writes Blender/Lantern.blend and Assets/_Project/Models/Lantern.fbx.
#
# Blender is Z-up and uses metres. The lantern is about 0.4 m wide and 1.6 m tall, with its
# origin at the bottom centre, so in Unity it stands on the ground where it is placed.
import math
import os
import bpy

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))   # the project folder

# Start from an empty scene
bpy.ops.wm.read_factory_settings(use_empty=True)

parts = []

def box(name, size, z_bottom, bevel=0.0):
    """A box of size (x, y, z) whose bottom sits at height z_bottom; optional bevelled edges."""
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, z_bottom + size[2] / 2))
    obj = bpy.context.object
    obj.name = name
    obj.scale = size
    bpy.ops.object.transform_apply(scale=True)
    if bevel > 0:
        mod = obj.modifiers.new("Bevel", 'BEVEL')
        mod.width = bevel
        mod.segments = 1
        bpy.ops.object.modifier_apply(modifier=mod.name)
    parts.append(obj)
    return obj

def cylinder(name, radius, height, z_bottom, sides=16, x=0.0, y=0.0):
    """A cylinder standing on z_bottom."""
    bpy.ops.mesh.primitive_cylinder_add(vertices=sides, radius=radius, depth=height,
                                        location=(x, y, z_bottom + height / 2))
    obj = bpy.context.object
    obj.name = name
    parts.append(obj)
    return obj

# --- Base and pole -------------------------------------------------------------
box("Base", (0.36, 0.36, 0.06), 0.0, bevel=0.01)             # flat foot plate
box("Plinth", (0.24, 0.24, 0.08), 0.06, bevel=0.01)          # smaller step on top of it
cylinder("Pole", 0.035, 0.92, 0.14)                          # 0.14 .. 1.06 m
cylinder("Collar", 0.07, 0.04, 1.06)                         # ring under the lamp

# --- Lamp box: bottom plate, glass block, four corner posts, top plate --------------
box("Lamp Bottom", (0.30, 0.30, 0.03), 1.10, bevel=0.005)
box("Glass", (0.22, 0.22, 0.28), 1.13)                       # the lit "glass" part in the middle
for sx in (-1, 1):
    for sy in (-1, 1):
        post = box("Post", (0.03, 0.03, 0.28), 1.13)
        post.location.x = sx * 0.125
        post.location.y = sy * 0.125
        bpy.ops.object.transform_apply(location=True)
box("Lamp Top", (0.32, 0.32, 0.03), 1.41, bevel=0.005)

# --- Roof: a 4-sided pyramid (cone with 4 sides, turned 45 degrees) and a ball on top ---
bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=0.25, radius2=0.02, depth=0.14, location=(0, 0, 1.44 + 0.07))
roof = bpy.context.object
roof.name = "Roof"
roof.rotation_euler.z = math.radians(45)                     # flat sides line up with the box
bpy.ops.object.transform_apply(rotation=True)
parts.append(roof)

bpy.ops.mesh.primitive_uv_sphere_add(segments=10, ring_count=6, radius=0.03, location=(0, 0, 1.58 + 0.0))
finial = bpy.context.object
finial.name = "Finial"
parts.append(finial)

# --- Join everything into one object ------------------------------------------------
bpy.ops.object.select_all(action='DESELECT')
for p in parts:
    p.select_set(True)
bpy.context.view_layer.objects.active = parts[0]
bpy.ops.object.join()
lantern = bpy.context.object
lantern.name = "Lantern"

# Origin at the bottom centre (the base already starts at z = 0, centred on x = y = 0)
bpy.context.scene.cursor.location = (0, 0, 0)
bpy.ops.object.origin_set(type='ORIGIN_CURSOR')

# Smooth shading, but edges sharper than 30 degrees stay hard (box corners, roof edges)
bpy.ops.object.shade_smooth_by_angle(angle=math.radians(30))

# --- UV unwrap: Smart UV Project cuts the mesh into islands at sharp angles (like seams),
# packs them into the 0..1 square without overlaps, with a margin between islands -------
bpy.ops.object.mode_set(mode='EDIT')
bpy.ops.mesh.select_all(action='SELECT')
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.02, scale_to_bounds=False)
bpy.ops.object.mode_set(mode='OBJECT')

# One material slot; the real PBR material is assigned in Unity
lantern.data.materials.append(bpy.data.materials.new("Lantern"))

# Triangle count (each face with n corners = n - 2 triangles)
triangles = sum(len(poly.vertices) - 2 for poly in lantern.data.polygons)
print(f"LANTERN triangles={triangles} height={lantern.dimensions.z:.2f} width={lantern.dimensions.x:.2f}")

# --- Save the .blend and export the FBX for Unity -------------------------------------
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ROOT, "Blender", "Lantern.blend"))
bpy.ops.export_scene.fbx(
    filepath=os.path.join(ROOT, "Assets", "_Project", "Models", "Lantern.fbx"),
    use_selection=True,
    object_types={'MESH'},
    apply_scale_options='FBX_SCALE_ALL',   # Unity gets scale 1 (no 100x / 0.01 factor)
    axis_forward='-Z',
    axis_up='Y',                           # Blender Z-up -> Unity Y-up
    bake_space_transform=True,             # "Apply Transform": no extra rotation on the object
    mesh_smooth_type='FACE',
)
print("LANTERN exported")

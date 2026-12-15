import math
import os
from pathlib import Path

import bpy
from mathutils import Vector


ROOT = Path(__file__).resolve().parents[1]
OUTPUT = ROOT / "docs" / "screenshots" / "battle-modeling-showcase.png"
BLEND_OUTPUT = ROOT / "docs" / "screenshots" / "battle-modeling-showcase.blend"


def material(name, color, metallic=0.0, roughness=0.45, grain=0.0):
    mat = bpy.data.materials.new(name)
    mat.diffuse_color = (*color, 1.0)
    mat.use_nodes = True
    shader = mat.node_tree.nodes.get("Principled BSDF")
    shader.inputs["Base Color"].default_value = (*color, 1.0)
    shader.inputs["Metallic"].default_value = metallic
    shader.inputs["Roughness"].default_value = roughness
    if grain:
        noise = mat.node_tree.nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value = 110
        noise.inputs["Detail"].default_value = 2
        bump = mat.node_tree.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value = grain
        bump.inputs["Distance"].default_value = 0.018
        mat.node_tree.links.new(noise.outputs["Fac"], bump.inputs["Height"])
        mat.node_tree.links.new(bump.outputs["Normal"], shader.inputs["Normal"])
    return mat


def assign(obj, mat):
    obj.data.materials.append(mat)
    return obj


def smooth_sphere(name, location, scale, mat, segments=32, rings=20):
    bpy.ops.mesh.primitive_uv_sphere_add(
        segments=segments, ring_count=rings, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.scale = scale
    assign(obj, mat)
    bpy.ops.object.shade_smooth()
    return obj


def bevel_box(name, location, dimensions, mat, bevel=0.04):
    bpy.ops.mesh.primitive_cube_add(size=1, location=location)
    obj = bpy.context.object
    obj.name = name
    obj.dimensions = dimensions
    bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)
    assign(obj, mat)
    modifier = obj.modifiers.new("Soft forged edges", "BEVEL")
    modifier.width = bevel
    modifier.segments = 4
    modifier.limit_method = "ANGLE"
    normal = obj.modifiers.new("Weighted corner normals", "WEIGHTED_NORMAL")
    normal.keep_sharp = True
    return obj


def rod(name, start, end, radius, mat, radius_end=None, vertices=20):
    start, end = Vector(start), Vector(end)
    direction = end - start
    bpy.ops.mesh.primitive_cone_add(
        vertices=vertices,
        radius1=radius,
        radius2=radius if radius_end is None else radius_end,
        depth=direction.length,
        location=(start + end) / 2,
    )
    obj = bpy.context.object
    obj.name = name
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    assign(obj, mat)
    for polygon in obj.data.polygons:
        polygon.use_smooth = True
    bevel = obj.modifiers.new("Rounded edges", "BEVEL")
    bevel.width = min(radius * 0.18, 0.025)
    bevel.segments = 2
    return obj


def capsule(name, start, end, radius, mat):
    start, end = Vector(start), Vector(end)
    direction = end - start
    obj = smooth_sphere(name, (start + end) / 2,
                        (radius, radius, direction.length / 2 + radius), mat)
    obj.rotation_mode = "QUATERNION"
    obj.rotation_quaternion = direction.to_track_quat("Z", "Y")
    return obj


def curve(name, points, mat, radius=0.025, resolution=3):
    data = bpy.data.curves.new(name, "CURVE")
    data.dimensions = "3D"
    data.resolution_u = 16
    data.bevel_depth = radius
    data.bevel_resolution = resolution
    spline = data.splines.new("BEZIER")
    spline.bezier_points.add(len(points) - 1)
    for point, coordinate in zip(spline.bezier_points, points):
        point.co = coordinate
        point.handle_left_type = "AUTO"
        point.handle_right_type = "AUTO"
    obj = bpy.data.objects.new(name, data)
    bpy.context.collection.objects.link(obj)
    assign(obj, mat)
    return obj


def horse_barrel(name, origin_x, center_z, scale_z=1.0):
    stations = [
        (-1.30, 0.06, 0.09),
        (-1.16, 0.27, 0.29),
        (-0.91, 0.39, 0.43),
        (-0.56, 0.41, 0.48),
        (-0.18, 0.39, 0.46),
        (0.22, 0.40, 0.47),
        (0.56, 0.37, 0.45),
        (0.84, 0.29, 0.38),
        (1.04, 0.17, 0.26),
        (1.13, 0.06, 0.12),
    ]
    radial_segments = 40
    vertices = []
    faces = []
    for x, radius_y, radius_z in stations:
        for segment in range(radial_segments):
            angle = 2 * math.pi * segment / radial_segments
            vertices.append((origin_x + x,
                             radius_y * math.cos(angle),
                             center_z + radius_z * scale_z * math.sin(angle)))
    for ring in range(len(stations) - 1):
        for segment in range(radial_segments):
            current = ring * radial_segments + segment
            following = ring * radial_segments + (segment + 1) % radial_segments
            next_ring = (ring + 1) * radial_segments + segment
            next_following = (ring + 1) * radial_segments + (segment + 1) % radial_segments
            faces.append((current, following, next_following, next_ring))

    mesh = bpy.data.meshes.new(f"{name} sculpted barrel mesh")
    mesh.from_pydata(vertices, [], faces)
    mesh.update()
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    assign(obj, MAT_HORSE)
    for polygon in mesh.polygons:
        polygon.use_smooth = True
    subdivision = obj.modifiers.new("Sculpted muscle flow", "SUBSURF")
    subdivision.levels = 2
    subdivision.render_levels = 2
    return obj


def make_soldier(origin, mounted=False, name="Soldier"):
    ox = origin
    y = -0.34
    ground = 0.0
    hip_z = 2.16 if mounted else 0.96
    torso_z = 2.88 if mounted else 1.67

    # Boots, greaves, and leg armor
    if mounted:
        for side in (-1, 1):
            side_y = y + side * 0.19
            hip = (ox - 0.03, side_y, hip_z + 0.12)
            knee = (ox + 0.47, side_y - 0.02, 1.62)
            ankle = (ox + 0.73, side_y - 0.03, 1.06)
            capsule(f"{name} thigh", hip, knee, 0.14, MAT_LEATHER)
            smooth_sphere(f"{name} knee cop", knee, (0.17, 0.16, 0.14), MAT_STEEL)
            capsule(f"{name} greave", knee, ankle, 0.095, MAT_DARK_STEEL)
            rod(f"{name} greave plate",
                (ankle[0], side_y - 0.08, ankle[2] + 0.02),
                (knee[0], side_y - 0.10, knee[2] - 0.02),
                0.085, MAT_STEEL, 0.065)
            capsule(f"{name} riding boot", ankle,
                    (ox + 0.96, side_y - 0.06, 0.97), 0.09, MAT_LEATHER)
    else:
        for side in (-1, 1):
            leg_x = ox + side * 0.19
            hip = (leg_x, y, hip_z + 0.42)
            knee = (leg_x + side * 0.025, y, hip_z - 0.05)
            ankle = (leg_x + side * 0.03, y, ground + 0.18)
            capsule(f"{name} upper leg", hip, knee, 0.15, MAT_LEATHER)
            smooth_sphere(f"{name} knee", knee, (0.13, 0.13, 0.12), MAT_STEEL)
            capsule(f"{name} greave", knee, ankle, 0.105, MAT_DARK_STEEL)
            bevel_box(f"{name} shin plate",
                      (leg_x, y - 0.105, (knee[2] + ankle[2]) / 2),
                      (0.16, 0.07, 0.33), MAT_STEEL, 0.045)
            smooth_sphere(f"{name} boot", (leg_x + 0.08, y - 0.03, 0.12),
                          (0.19, 0.12, 0.12), MAT_LEATHER)

    # Lamellar skirt and articulated torso
    bevel_box(f"{name} waist guard", (ox, y, torso_z - 0.48),
              (0.68, 0.48, 0.28), MAT_DARK_STEEL, 0.11)
    smooth_sphere(f"{name} cuirass", (ox, y, torso_z),
                  (0.43, 0.30, 0.59), MAT_ARMOR)
    if mounted:
        bevel_box(f"{name} breastplate", (ox + 0.355, y, torso_z + 0.04),
                  (0.12, 0.63, 0.66), MAT_STEEL, 0.12)
    else:
        bevel_box(f"{name} breastplate", (ox + 0.025, y - 0.225, torso_z + 0.04),
                  (0.63, 0.12, 0.66), MAT_STEEL, 0.12)
    bevel_box(f"{name} collar", (ox, y, torso_z + 0.53),
              (0.37, 0.36, 0.14), MAT_DARK_STEEL, 0.06)
    for row in range(4):
        z = torso_z - 0.38 + row * 0.16
        for column in range(4):
            mat = MAT_STEEL if (row + column) % 2 == 0 else MAT_GOLD
            if mounted:
                plate_y = y - 0.24 + column * 0.16
                bevel_box(f"{name} lamellar {row}-{column}",
                          (ox + 0.425, plate_y, z),
                          (0.065, 0.14, 0.115), mat, 0.035)
            else:
                x = ox - 0.25 + column * 0.167
                bevel_box(f"{name} lamellar {row}-{column}",
                          (x, y - 0.305, z), (0.15, 0.065, 0.115), mat, 0.035)
    for side in (-1, 1):
        for row in range(3):
            z = torso_z - 0.34 + row * 0.17
            bevel_box(f"{name} side lamellar", (ox + side * 0.405, y, z),
                      (0.065, 0.18, 0.12), MAT_STEEL, 0.035)

    # Shoulder pauldrons, arms, gloves
    for side in (-1, 1):
        if mounted:
            shoulder = (ox + 0.02, y + side * 0.18, torso_z + 0.36)
            elbow = (ox + 0.31, y + side * 0.18, torso_z + 0.08)
            hand = (ox + 0.58, y + side * 0.16, torso_z - 0.08)
        else:
            shoulder = (ox + side * 0.49, y, torso_z + 0.36)
            elbow = (ox + side * 0.57 + 0.08, y - 0.02, torso_z - 0.02)
            hand = (ox + side * 0.45 + 0.28, y - 0.04, torso_z - 0.43)
        smooth_sphere(f"{name} pauldron", shoulder,
                      (0.25, 0.27, 0.20), MAT_STEEL)
        bevel_box(f"{name} pauldron lame",
                  (shoulder[0], y - 0.24, shoulder[2] - 0.11),
                  (0.32, 0.07, 0.12), MAT_GOLD, 0.045)
        capsule(f"{name} upper arm", shoulder, elbow, 0.12, MAT_ARMOR)
        smooth_sphere(f"{name} elbow", elbow, (0.13, 0.13, 0.13), MAT_STEEL)
        capsule(f"{name} vambrace", elbow, hand, 0.105, MAT_DARK_STEEL)
        smooth_sphere(f"{name} glove", hand, (0.12, 0.12, 0.12), MAT_LEATHER)

    # Neck, profile face, helmet, and horsehair crest
    smooth_sphere(f"{name} neck", (ox, y, torso_z + 0.61),
                  (0.19, 0.18, 0.20), MAT_SKIN)
    head = (ox + 0.035, y - 0.005, torso_z + 0.91)
    smooth_sphere(f"{name} face", head, (0.23, 0.205, 0.29), MAT_SKIN)
    smooth_sphere(f"{name} nose", (head[0] + 0.14, y - 0.02, head[2] - 0.09),
                  (0.13, 0.16, 0.115), MAT_SKIN)
    smooth_sphere(f"{name} visible eye", (head[0] + 0.10, y - 0.188, head[2] + 0.015),
                  (0.027, 0.018, 0.023), MAT_BLACK, 16, 12)
    curve(f"{name} brow", [(head[0] + 0.015, y - 0.19, head[2] + 0.07),
                           (head[0] + 0.105, y - 0.20, head[2] + 0.09),
                           (head[0] + 0.19, y - 0.17, head[2] + 0.045)],
          MAT_DARK_STEEL, 0.018, 2)
    smooth_sphere(f"{name} helmet cap", (ox, y, torso_z + 1.08),
                  (0.28, 0.24, 0.21), MAT_STEEL)
    bevel_box(f"{name} helmet brow", (ox + 0.06, y - 0.22, torso_z + 0.97),
              (0.48, 0.10, 0.075), MAT_GOLD, 0.035)
    for side in (-1, 1):
        bevel_box(f"{name} helmet cheek guard",
                  (ox - 0.12, y + side * 0.17, torso_z + 0.83),
                  (0.13, 0.09, 0.25), MAT_DARK_STEEL, 0.04)
    rod(f"{name} crest socket", (ox, y, torso_z + 1.20),
        (ox - 0.10, y, torso_z + 1.32), 0.07, MAT_GOLD, 0.045)
    curve(f"{name} plume", [(ox - 0.08, y, torso_z + 1.28),
                            (ox - 0.20, y, torso_z + 1.45),
                            (ox - 0.46, y, torso_z + 1.49),
                            (ox - 0.58, y, torso_z + 1.39)],
          MAT_CRIMSON, 0.055)

    # Weapon and tassel
    if mounted:
        rod(f"{name} lance", (ox + 0.60, y - 0.12, torso_z + 0.10),
            (ox + 1.40, y - 0.12, torso_z + 0.92), 0.035, MAT_WOOD, 0.02)
        rod(f"{name} lance tip", (ox + 1.35, y - 0.12, torso_z + 0.87),
            (ox + 1.54, y - 0.12, torso_z + 1.06), 0.075, MAT_STEEL, 0.0, 8)
        curve(f"{name} lance tassel",
              [(ox + 1.28, y - 0.12, torso_z + 0.81),
               (ox + 1.18, y - 0.12, torso_z + 0.68),
               (ox + 1.10, y - 0.12, torso_z + 0.56)], MAT_CRIMSON, 0.035)
    else:
        rod(f"{name} spear", (ox + 0.64, y - 0.1, 0.15),
            (ox + 0.98, y - 0.1, 3.5), 0.032, MAT_WOOD, 0.024)
        rod(f"{name} spearhead", (ox + 0.95, y - 0.1, 3.22),
            (ox + 0.98, y - 0.1, 3.55), 0.09, MAT_STEEL, 0.0, 8)


def make_horse(origin, fallen=False, name="Horse"):
    ox = origin
    y = 0.0
    if fallen:
        body_z = 0.82
        body_scale = (1.22, 0.42, 0.62)
    else:
        body_z = 1.56
        body_scale = (1.18, 0.41, 0.50)

    horse_barrel(f"{name} barrel", ox, body_z,
                 scale_z=1.2 if fallen else 1.0)

    if fallen:
        capsule(f"{name} neck", (ox + 0.64, y, 0.86),
                (ox + 1.34, y, 0.62), 0.31, MAT_HORSE_LIGHT)
        smooth_sphere(f"{name} head", (ox + 1.49, y, 0.59),
                      (0.38, 0.31, 0.31), MAT_HORSE)
        smooth_sphere(f"{name} muzzle", (ox + 1.79, y - 0.02, 0.48),
                      (0.24, 0.23, 0.18), MAT_HORSE_LIGHT)
        leg_points = [
            ((-0.77, -0.28, 0.90), (-0.92, -0.49, 0.38), (-0.53, -0.53, 0.20)),
            ((-0.48, 0.29, 0.88), (-0.24, 0.49, 0.43), (-0.57, 0.54, 0.20)),
            ((0.53, -0.28, 0.89), (0.76, -0.48, 0.42), (0.44, -0.54, 0.20)),
            ((0.72, 0.29, 0.85), (0.48, 0.49, 0.43), (0.81, 0.54, 0.20)),
        ]
    else:
        capsule(f"{name} neck", (ox + 0.69, y, 1.73),
                (ox + 1.12, y, 2.47), 0.30, MAT_HORSE_LIGHT)
        smooth_sphere(f"{name} poll", (ox + 1.18, y, 2.56),
                      (0.34, 0.29, 0.36), MAT_HORSE)
        smooth_sphere(f"{name} muzzle", (ox + 1.47, y - 0.015, 2.38),
                      (0.28, 0.23, 0.19), MAT_HORSE_LIGHT)
        leg_points = [
            ((-0.82, -0.27, 1.45), (-0.91, -0.29, 0.79), (-0.83, -0.30, 0.11)),
            ((-0.60, 0.27, 1.42), (-0.38, 0.29, 0.73), (-0.45, 0.30, 0.11)),
            ((0.60, -0.27, 1.44), (0.70, -0.30, 0.77), (0.77, -0.31, 0.11)),
            ((0.82, 0.27, 1.43), (0.99, 0.29, 0.76), (1.02, 0.30, 0.11)),
        ]

    for leg_index, (hip, knee, hoof) in enumerate(leg_points):
        hip = (ox + hip[0], hip[1], hip[2])
        knee = (ox + knee[0], knee[1], knee[2])
        hoof = (ox + hoof[0], hoof[1], hoof[2])
        capsule(f"{name} upper leg {leg_index}", hip, knee,
                0.13 if not fallen else 0.14, MAT_HORSE)
        smooth_sphere(f"{name} knee {leg_index}", knee,
                  (0.12, 0.12, 0.12), MAT_HORSE)
        capsule(f"{name} cannon {leg_index}", knee, hoof,
                0.075, MAT_HORSE_LIGHT)
        smooth_sphere(f"{name} hoof {leg_index}", hoof,
                      (0.13, 0.11, 0.10), MAT_DARK_STEEL)

    # Mane and tail
    if not fallen:
        curve(f"{name} mane", [(ox + 0.72, -0.03, 1.88),
                               (ox + 0.95, -0.03, 2.17),
                               (ox + 1.12, -0.03, 2.46),
                               (ox + 1.32, -0.03, 2.52)], MAT_HORSE_DARK, 0.12)
        for strand in range(7):
            offset = strand * 0.045
            curve(f"{name} mane strand {strand}",
                  [(ox + 0.82 + offset, -0.15, 2.04),
                   (ox + 1.02 + offset, -0.16, 2.28),
                   (ox + 1.18 + offset, -0.16, 2.40)],
                  MAT_HORSE_DARK, 0.018)
        curve(f"{name} tail", [(ox - 1.10, 0.02, 1.63),
                               (ox - 1.42, 0.02, 1.46),
                               (ox - 1.55, 0.01, 1.12),
                               (ox - 1.42, 0.01, 0.82)], MAT_HORSE_DARK, 0.075)

    # Face, bridle, saddle, and caparison
    head_z = 0.59 if fallen else 2.56
    head_x = ox + (1.49 if fallen else 1.18)
    smooth_sphere(f"{name} eye near", (head_x + 0.03, -0.265, head_z + 0.06),
                  (0.052, 0.026, 0.045), MAT_BLACK)
    smooth_sphere(f"{name} eye glint", (head_x + 0.035, -0.288, head_z + 0.075),
                  (0.014, 0.009, 0.014), MAT_IVORY)
    if not fallen:
        curve(f"{name} brow", [(head_x - 0.12, -0.25, head_z + 0.14),
                               (head_x + 0.02, -0.29, head_z + 0.18),
                               (head_x + 0.16, -0.25, head_z + 0.13)],
              MAT_HORSE_DARK, 0.025)
        for side in (-1, 1):
            rod(f"{name} ear", (head_x - 0.07, side * 0.14, head_z + 0.24),
                (head_x - 0.16, side * 0.16, head_z + 0.55),
                0.09, MAT_HORSE, 0.018, 12)
        smooth_sphere(f"{name} saddle", (ox - 0.04, -0.02, 2.04),
                      (0.55, 0.48, 0.20), MAT_LEATHER)
        bevel_box(f"{name} saddle cloth", (ox - 0.08, -0.015, 1.90),
                  (0.93, 0.84, 0.20), MAT_CRIMSON, 0.12)
        for side in (-1, 1):
            curve(f"{name} saddle trim {side}",
                  [(ox - 0.48, side * 0.41, 1.94),
                   (ox - 0.05, side * 0.43, 1.84),
                   (ox + 0.39, side * 0.40, 1.94)], MAT_GOLD, 0.025)
            curve(f"{name} bridle cheek {side}",
                  [(head_x - 0.17, side * 0.18, head_z + 0.28),
                   (head_x + 0.01, side * 0.27, head_z + 0.02),
                   (ox + 1.55, side * 0.20, 2.36)], MAT_LEATHER, 0.025)
        curve(f"{name} reins", [(ox + 1.52, -0.18, 2.36),
                                (ox + 0.98, -0.30, 2.32),
                                (ox + 0.53, -0.42, 2.82)], MAT_LEATHER, 0.018)
        for side in (-1, 1):
            rod(f"{name} stirrup strap {side}",
                (ox - 0.02, side * 0.37, 2.02),
                (ox + 0.69, side * 0.42, 1.10), 0.025, MAT_LEATHER)
            bevel_box(f"{name} stirrup {side}",
                      (ox + 0.73, side * 0.42, 1.08),
                      (0.24, 0.08, 0.07), MAT_GOLD, 0.025)


def setup_scene():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for datablocks in (bpy.data.materials, bpy.data.curves, bpy.data.meshes,
                       bpy.data.cameras, bpy.data.lights):
        for block in list(datablocks):
            if block.users == 0:
                datablocks.remove(block)

    global MAT_STEEL, MAT_DARK_STEEL, MAT_GOLD, MAT_ARMOR, MAT_LEATHER
    global MAT_SKIN, MAT_CRIMSON, MAT_WOOD, MAT_HORSE, MAT_HORSE_LIGHT
    global MAT_HORSE_DARK, MAT_BLACK, MAT_IVORY
    MAT_STEEL = material("Forged silver", (0.46, 0.54, 0.57), 0.78, 0.24)
    MAT_DARK_STEEL = material("Blued steel", (0.12, 0.18, 0.21), 0.72, 0.28)
    MAT_GOLD = material("Aged brass", (0.62, 0.37, 0.12), 0.74, 0.26)
    MAT_ARMOR = material("Deep jade lacquer", (0.075, 0.22, 0.20), 0.38, 0.3)
    MAT_LEATHER = material("Oiled leather", (0.13, 0.065, 0.035), 0.08, 0.52, 0.09)
    MAT_SKIN = material("Warm skin", (0.48, 0.23, 0.13), 0.0, 0.53)
    MAT_CRIMSON = material("Crimson cloth", (0.34, 0.035, 0.03), 0.08, 0.58)
    MAT_WOOD = material("Lance wood", (0.28, 0.14, 0.055), 0.0, 0.38)
    MAT_HORSE = material("Bay coat", (0.19, 0.075, 0.035), 0.0, 0.48, 0.13)
    MAT_HORSE_LIGHT = material("Chestnut highlights", (0.35, 0.15, 0.065), 0.0, 0.48, 0.11)
    MAT_HORSE_DARK = material("Mane and tail", (0.045, 0.025, 0.02), 0.0, 0.52)
    MAT_BLACK = material("Eyes", (0.018, 0.012, 0.009), 0.0, 0.18)
    MAT_IVORY = material("Eye catchlights", (0.9, 0.84, 0.65), 0.0, 0.18)

    # Three posed models, staged left to right for a readable comparison.
    make_soldier(-4.55, mounted=False, name="Infantry")
    make_horse(-0.15, fallen=False, name="Mounted horse")
    make_soldier(-0.34, mounted=True, name="Cavalry rider")
    make_horse(3.35, fallen=True, name="Fallen horse")
    make_soldier(5.45, mounted=False, name="Dismounted rider")

    ground = material("Studio ground", (0.035, 0.047, 0.055), 0.12, 0.58)
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0, 0, -0.015))
    assign(bpy.context.object, ground)
    bpy.context.object.name = "Matte studio floor"

    world = bpy.data.worlds.new("Deep neutral studio")
    world.use_nodes = True
    world.node_tree.nodes["Background"].inputs["Color"].default_value = (0.022, 0.031, 0.038, 1)
    world.node_tree.nodes["Background"].inputs["Strength"].default_value = 0.32
    bpy.context.scene.world = world

    def area_light(name, location, energy, color, size, target):
        data = bpy.data.lights.new(name, "AREA")
        data.energy = energy
        data.color = color
        data.shape = "DISK"
        data.size = size
        obj = bpy.data.objects.new(name, data)
        bpy.context.collection.objects.link(obj)
        obj.location = location
        obj.rotation_euler = (Vector(target) - obj.location).to_track_quat("-Z", "Y").to_euler()

    area_light("Large warm key", (-5.0, -8.0, 9.0), 1450, (1.0, 0.78, 0.55), 6.0, (0, 0, 1.7))
    area_light("Cool frontal fill", (4.0, -7.0, 5.2), 900, (0.56, 0.72, 1.0), 5.0, (0, 0, 1.7))
    area_light("Amber rim", (1.0, 4.5, 7.0), 1700, (1.0, 0.48, 0.2), 4.0, (0, 0, 1.8))

    camera_data = bpy.data.cameras.new("Battle model showcase camera")
    camera = bpy.data.objects.new("Battle model showcase camera", camera_data)
    bpy.context.collection.objects.link(camera)
    camera.location = (4.8, -20.0, 5.4)
    target = Vector((0.2, 0.0, 2.05))
    camera.rotation_euler = (target - camera.location).to_track_quat("-Z", "Y").to_euler()
    camera_data.type = "ORTHO"
    camera_data.ortho_scale = 13.5
    bpy.context.scene.camera = camera

    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = 32
    scene.cycles.use_denoising = True
    scene.render.resolution_x = 2100
    scene.render.resolution_y = 1200
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "AgX"
    scene.render.film_transparent = False
    scene.camera.data.lens = 50
    scene.render.filepath = str(OUTPUT)
    scene.render.image_settings.color_depth = "8"
    scene.world.color = (0.025, 0.03, 0.035)
    scene.render.resolution_percentage = int(os.environ.get("BLENDER_PREVIEW_SCALE", "100"))

    # Keep the saved project ready to reopen and render without setup work.
    bpy.ops.wm.save_as_mainfile(filepath=str(BLEND_OUTPUT))
    bpy.ops.render.render(write_still=True)


if __name__ == "__main__":
    setup_scene()
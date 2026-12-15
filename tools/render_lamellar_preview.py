from math import cos, sin, sqrt
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


WIDTH, HEIGHT = 1400, 860
SCALE = 850
BACKGROUND = (21, 28, 32)
STEEL = (176, 190, 188)
GOLD = (185, 137, 64)
LIGHT = (-0.45, 0.75, -0.48)


def normalize(vector):
    length = sqrt(sum(value * value for value in vector))
    return tuple(value / length for value in vector)


def subtract(a, b):
    return tuple(a[i] - b[i] for i in range(3))


def dot(a, b):
    return sum(a[i] * b[i] for i in range(3))


def cross(a, b):
    return (a[1] * b[2] - a[2] * b[1],
            a[2] * b[0] - a[0] * b[2],
            a[0] * b[1] - a[1] * b[0])


def add_mesh(vertices, triangles, center, scale, color, meshes):
    transformed = []
    for vertex in vertices:
        transformed.append(tuple(center[i] + vertex[i] * scale[i]
                                 for i in range(3)))
    meshes.append((transformed, triangles, color))


def plate_mesh():
    outline = [(-0.4, -0.5), (0.4, -0.5), (0.5, -0.35),
               (0.5, 0.35), (0.4, 0.5), (-0.4, 0.5),
               (-0.5, 0.35), (-0.5, -0.35)]
    vertices = [(x, y, -0.42) for x, y in outline]
    vertices += [(x, y, 0.42) for x, y in outline]
    vertices += [(0, 0, -0.5), (0, 0, 0.5)]
    front_center, back_center = 16, 17
    triangles = []
    for index in range(8):
        following = (index + 1) % 8
        triangles.extend((front_center, following, index))
        triangles.extend((back_center, 8 + index, 8 + following))
        triangles.extend((index, following, 8 + following))
        triangles.extend((index, 8 + following, 8 + index))
    return vertices, triangles


def cube_mesh():
    vertices = [(-.5, -.5, -.5), (.5, -.5, -.5),
                (.5, .5, -.5), (-.5, .5, -.5),
                (-.5, -.5, .5), (.5, -.5, .5),
                (.5, .5, .5), (-.5, .5, .5)]
    quads = [(0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4),
             (3, 7, 6, 2), (0, 4, 7, 3), (1, 2, 6, 5)]
    triangles = []
    for a, b, c, d in quads:
        triangles.extend((a, b, c, a, c, d))
    return vertices, triangles


def render_group(image, center_x, screen_offset, vertices, triangles, color,
                 smooth_normals=False):
    target = (center_x, 1.16, -0.205)
    camera = (center_x + 1.0, 1.95, -2.0)
    forward = normalize(subtract(target, camera))
    right = normalize(cross(forward, (0, 1, 0)))
    up = cross(right, forward)
    transformed_vertices = []
    for row in range(4):
        for column in range(3):
            plate_color = STEEL if row % 2 == 0 else GOLD
            center = (center_x + (column - 1) * 0.18,
                      1.16 + (1.5 - row) * 0.12, -0.205)
            transformed_vertices.append(([
                tuple(center[i] + vertex[i] * (0.17, 0.09, 0.035)[i]
                      for i in range(3)) for vertex in vertices
            ], plate_color))

    draw = ImageDraw.Draw(image)
    faces = []
    for mesh_vertices, base_color in transformed_vertices:
        vertex_normals = [(0.0, 0.0, 0.0) for _ in mesh_vertices]
        if smooth_normals:
            for index in range(0, len(triangles), 3):
                points = [mesh_vertices[triangles[index + offset]]
                          for offset in range(3)]
                normal = normalize(cross(subtract(points[1], points[0]),
                                         subtract(points[2], points[0])))
                for offset in range(3):
                    vertex_index = triangles[index + offset]
                    vertex_normals[vertex_index] = tuple(
                        vertex_normals[vertex_index][axis] + normal[axis]
                        for axis in range(3))
            vertex_normals = [normalize(normal) for normal in vertex_normals]
        for index in range(0, len(triangles), 3):
            points = [mesh_vertices[triangles[index + offset]]
                      for offset in range(3)]
            normal = normalize(cross(subtract(points[1], points[0]),
                                     subtract(points[2], points[0])))
            if dot(normal, subtract(camera, points[0])) <= 0:
                continue
            if smooth_normals:
                normal = normalize(tuple(
                    sum(vertex_normals[triangles[index + offset]][axis]
                        for offset in range(3))
                    for axis in range(3)))
            brightness = 0.48 + 0.52 * max(0, dot(normal, LIGHT))
            shaded = tuple(int(channel * brightness) for channel in base_color)
            projected = []
            depths = []
            for point in points:
                relative = subtract(point, target)
                projected.append((WIDTH / 2 + screen_offset +
                                  dot(relative, right) * SCALE,
                                  HEIGHT / 2 - 10 - dot(relative, up) * SCALE))
                depths.append(dot(subtract(point, camera), forward))
            faces.append((sum(depths) / 3, projected, shaded))

    for _, projected, shaded in sorted(faces, reverse=True):
        draw.polygon(projected, fill=shaded)


def main():
    image = Image.new("RGB", (WIDTH, HEIGHT), BACKGROUND)
    draw = ImageDraw.Draw(image)
    font_path = "/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf"
    title_font = ImageFont.truetype(font_path, 34)
    label_font = ImageFont.truetype(font_path, 22)
    small_font = ImageFont.truetype(font_path, 17)
    draw.text((64, 42), "LAMELLAR ARMOR | GEOMETRY PREVIEW",
              font=title_font, fill=(230, 233, 226))
    draw.text((64, 98), "Same size, spacing and material colors",
              font=small_font, fill=(154, 168, 164))
    draw.line((700, 160, 700, 730), fill=(58, 69, 71), width=2)
    draw.text((190, 160), "BEFORE  /  BOX PLATES", font=label_font,
              fill=(208, 213, 203))
    draw.text((855, 160), "AFTER  /  BEVELED DOMED PLATES", font=label_font,
              fill=(208, 213, 203))
    draw.text((64, 790), "Offline mesh preview; not a Unity scene capture",
              font=small_font, fill=(138, 151, 149))

    old_vertices, old_triangles = cube_mesh()
    new_vertices, new_triangles = plate_mesh()
    render_group(image, 0, -340, old_vertices, old_triangles, STEEL)
    render_group(image, 0, 340, new_vertices, new_triangles, STEEL,
                 smooth_normals=True)

    output = Path("docs/screenshots/lamellar-plate-render-preview.png")
    output.parent.mkdir(parents=True, exist_ok=True)
    image.save(output)
    print(output)


if __name__ == "__main__":
    main()
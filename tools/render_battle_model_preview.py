from math import sin
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont


WIDTH, HEIGHT = 1600, 980
BACKGROUND = (21, 28, 32)
STEEL = (176, 190, 188)
BRIGHT_STEEL = (224, 226, 215)
GOLD = (185, 137, 64)
DARK_ARMOR = (64, 77, 82)
ARMOR = (96, 145, 136)
LEATHER = (69, 46, 33)
SKIN = (191, 128, 87)
FACTION = (178, 54, 48)
HORSE = (116, 72, 45)
HORSE_LIGHT = (145, 94, 58)


def font(size):
    return ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf", size)


def ellipse(draw, box, fill, outline=None, width=1):
    draw.ellipse(box, fill=fill, outline=outline, width=width)


def rounded_polygon(draw, points, fill, outline=None, width=1):
    draw.polygon(points, fill=fill)
    if outline:
        draw.line(points + [points[0]], fill=outline, width=width, joint="curve")


def draw_soldier(draw, cx, ground, improved=False):
    # Legs
    for side in (-1, 1):
        hip_x = cx + side * 34
        rounded_polygon(draw, [
            (hip_x - 18, ground - 210),
            (hip_x + 18, ground - 210),
            (hip_x + 20, ground - 82),
            (hip_x - 20, ground - 82),
        ], DARK_ARMOR)
        draw.rectangle((hip_x - 18, ground - 72, hip_x + 18, ground - 20),
                       fill=LEATHER)

    # Torso
    if improved:
        rounded_polygon(draw, [
            (cx - 76, ground - 338),
            (cx - 58, ground - 408),
            (cx + 58, ground - 408),
            (cx + 76, ground - 338),
            (cx + 66, ground - 220),
            (cx - 66, ground - 220),
        ], ARMOR, outline=DARK_ARMOR, width=3)
        for row in range(4):
            y = ground - 322 + row * 34
            for column in range(-1, 2):
                x = cx + column * 38
                draw.rounded_rectangle((x - 15, y - 12, x + 15, y + 12),
                                       radius=5,
                                       fill=BRIGHT_STEEL if row % 2 == 0 else GOLD,
                                       outline=DARK_ARMOR)
    else:
        draw.rectangle((cx - 68, ground - 338, cx + 68, ground - 220),
                       fill=ARMOR, outline=DARK_ARMOR, width=3)
        for y in range(ground - 322, ground - 235, 34):
            draw.rectangle((cx - 56, y, cx + 56, y + 23),
                           fill=DARK_ARMOR, outline=(42, 50, 52), width=2)

    # Arms
    for side in (-1, 1):
        shoulder_x = cx + side * 92
        ellipse(draw, (shoulder_x - 24, ground - 380,
                       shoulder_x + 24, ground - 332), STEEL)
        draw.rounded_rectangle((shoulder_x - 18, ground - 336,
                                shoulder_x + 18, ground - 195),
                               radius=8, fill=DARK_ARMOR)

    # Neck, head, helmet
    draw.rectangle((cx - 23, ground - 420, cx + 23, ground - 390), fill=DARK_ARMOR)
    ellipse(draw, (cx - 52, ground - 510, cx + 52, ground - 406), SKIN)
    ellipse(draw, (cx - 58, ground - 550, cx + 58, ground - 425), STEEL)
    draw.rectangle((cx - 68, ground - 448, cx + 68, ground - 430), fill=GOLD)
    draw.rectangle((cx - 7, ground - 565, cx + 7, ground - 492), fill=FACTION)

    # Sword
    draw.rectangle((cx + 112, ground - 245, cx + 125, ground - 190), fill=LEATHER)
    draw.polygon([(cx + 118, ground - 190),
                  (cx + 138, ground - 18),
                  (cx + 128, ground - 18),
                  (cx + 108, ground - 190)], fill=BRIGHT_STEEL)


def draw_profile_soldier(draw, cx, ground, mounted=False):
    if mounted:
        ground -= 155

    # Side-facing helmet and face
    ellipse(draw, (cx - 42, ground - 510, cx + 42, ground - 426), STEEL)
    ellipse(draw, (cx - 44, ground - 455, cx + 20, ground - 395), SKIN)
    draw.rectangle((cx - 48, ground - 438, cx + 35, ground - 420), fill=GOLD)
    draw.rectangle((cx - 5, ground - 540, cx + 8, ground - 485), fill=FACTION)

    # Narrow side profile of torso and lamellar plates
    rounded_polygon(draw, [(cx - 48, ground - 390),
                           (cx + 32, ground - 390),
                           (cx + 42, ground - 220),
                           (cx - 38, ground - 220)], ARMOR,
                    outline=DARK_ARMOR, width=3)
    for row in range(4):
        y = ground - 322 + row * 34
        draw.rounded_rectangle((cx - 31, y - 12, cx + 31, y + 12),
                               radius=5,
                               fill=BRIGHT_STEEL if row % 2 == 0 else GOLD,
                               outline=DARK_ARMOR)

    # Arms and sword
    draw.rounded_rectangle((cx - 8, ground - 360, cx + 22, ground - 190),
                           radius=8, fill=DARK_ARMOR)
    draw.rounded_rectangle((cx + 14, ground - 224, cx + 42, ground - 120),
                           radius=8, fill=LEATHER)
    draw.polygon([(cx + 34, ground - 190),
                  (cx + 54, ground - 18),
                  (cx + 44, ground - 18),
                  (cx + 24, ground - 190)], fill=BRIGHT_STEEL)

    if mounted:
        # Bent riding knees and boots beside the horse
        for side in (-1, 1):
            draw.rounded_rectangle((cx + side * 18 - 18, ground - 210,
                                    cx + side * 18 + 18, ground - 140),
                                   radius=8, fill=DARK_ARMOR)
            draw.rounded_rectangle((cx + side * 36 - 14, ground - 150,
                                    cx + side * 36 + 20, ground - 68),
                                   radius=8, fill=STEEL)
        return

    # Standing dismounted legs
    for side in (-1, 1):
        hip_x = cx + side * 24
        draw.rounded_rectangle((hip_x - 18, ground - 210, hip_x + 18, ground - 72),
                               radius=8, fill=DARK_ARMOR)
        draw.rectangle((hip_x - 24, ground - 72, hip_x + 24, ground - 20),
                       fill=LEATHER)


def draw_horse(draw, cx, ground, fallen=False):
    if fallen:
        rounded_polygon(draw, [(cx - 310, ground - 95),
                               (cx - 210, ground - 190),
                               (cx + 260, ground - 190),
                               (cx + 320, ground - 95)], HORSE)
        ellipse(draw, (cx + 230, ground - 240, cx + 390, ground - 100), HORSE)
        for side in (-1, 1):
            for offset in (-1, 1):
                x = cx + side * 170 + offset * 70
                draw.line((x, ground - 115, x + side * 90, ground - 30),
                          fill=HORSE_LIGHT, width=22)
        return

    # Horse body, neck and head
    draw.rounded_rectangle((cx - 220, ground - 260, cx + 210, ground - 105),
                           radius=82, fill=HORSE)
    rounded_polygon(draw, [(cx + 155, ground - 235),
                           (cx + 230, ground - 330),
                           (cx + 300, ground - 360),
                           (cx + 310, ground - 285),
                           (cx + 210, ground - 195)], HORSE_LIGHT)
    ellipse(draw, (cx + 270, ground - 390, cx + 390, ground - 260), HORSE)
    ellipse(draw, (cx + 320, ground - 335, cx + 405, ground - 270), HORSE_LIGHT)

    # Legs
    for x in (cx - 165, cx - 95, cx + 105, cx + 175):
        draw.rounded_rectangle((x - 18, ground - 145, x + 18, ground - 20),
                               radius=8, fill=HORSE_LIGHT)
        draw.rectangle((x - 28, ground - 28, x + 28, ground - 12), fill=DARK_ARMOR)

    # Saddle and tack
    draw.rounded_rectangle((cx - 85, ground - 290, cx + 65, ground - 245),
                           radius=12, fill=LEATHER)
    draw.line((cx + 285, ground - 300, cx + 390, ground - 220),
              fill=BRIGHT_STEEL, width=5)


def draw_mounted(draw, cx, ground, dismounted=False):
    if dismounted:
        draw_horse(draw, cx - 30, ground, fallen=True)
        draw_profile_soldier(draw, cx + 390, ground - 5, mounted=False)
        return

    draw_horse(draw, cx - 10, ground, fallen=False)
    draw_profile_soldier(draw, cx - 20, ground + 155, mounted=True)


def title_block(draw, title, subtitle, x):
    draw.text((x, 34), title, font=font(34), fill=(232, 235, 228))
    draw.text((x, 82), subtitle, font=font(18), fill=(154, 168, 164))


def soldier_preview():
    image = Image.new("RGB", (WIDTH, 780), BACKGROUND)
    draw = ImageDraw.Draw(image)
    title_block(draw, "BATTLE SOLDIER | MODEL CHANGE", "Box plates to curved lamellar armor", 54)
    draw.line((800, 150, 800, 700), fill=(58, 69, 71), width=2)
    draw.text((250, 145), "BEFORE", font=font(24), fill=(208, 213, 203))
    draw.text((1050, 145), "AFTER", font=font(24), fill=(208, 213, 203))
    draw_soldier(draw, 400, 700, improved=False)
    draw_soldier(draw, 1200, 700, improved=True)
    return image


def mount_preview():
    image = Image.new("RGB", (WIDTH, 820), BACKGROUND)
    draw = ImageDraw.Draw(image)
    title_block(draw, "CAVALRY | MOUNTED AND DISMOUNTED", "Riding pose and fallen-horse transition", 54)
    draw.line((800, 150, 800, 740), fill=(58, 69, 71), width=2)
    draw.text((250, 145), "MOUNTED", font=font(24), fill=(208, 213, 203))
    draw.text((1050, 145), "DISMOUNTED", font=font(24), fill=(208, 213, 203))
    draw_mounted(draw, 400, 675, dismounted=False)
    draw_mounted(draw, 980, 675, dismounted=True)
    return image


def main():
    output_dir = Path("docs/screenshots")
    output_dir.mkdir(parents=True, exist_ok=True)
    soldier_preview().save(output_dir / "battle-soldier-model-preview.png")
    mount_preview().save(output_dir / "battle-cavalry-mount-preview.png")
    print("battle-soldier-model-preview.png")
    print("battle-cavalry-mount-preview.png")


if __name__ == "__main__":
    main()

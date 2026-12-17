"""Generate the AutoClicker application icon (multi-resolution .ico)."""
from pathlib import Path

from PIL import Image, ImageDraw, ImageFilter


SIZE = 1024


def rounded_rect_mask(size, radius):
    mask = Image.new("L", (size, size), 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        (0, 0, size - 1, size - 1), radius=radius, fill=255
    )
    return mask


def make_icon():
    # Diagonal blue -> indigo gradient.
    gradient = Image.new("RGB", (SIZE, SIZE))
    gd = ImageDraw.Draw(gradient)
    start = (86, 158, 255)   # #569EFF
    end = (91, 92, 244)      # #5B5CF4
    for y in range(SIZE):
        for_x_t = y / (SIZE - 1)
        gd.line(
            [(0, y), (SIZE, y)],
            fill=(
                int(start[0] + (end[0] - start[0]) * for_x_t),
                int(start[1] + (end[1] - start[1]) * for_x_t),
                int(start[2] + (end[2] - start[2]) * for_x_t),
            ),
        )
    # Add a soft top-left highlight.
    highlight = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    hd = ImageDraw.Draw(highlight)
    hd.ellipse((-260, -430, 780, 520), fill=(255, 255, 255, 48))
    highlight = highlight.filter(ImageFilter.GaussianBlur(60))
    gradient = Image.alpha_composite(gradient.convert("RGBA"), highlight)

    mask = rounded_rect_mask(SIZE, 228)
    icon = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    icon.paste(gradient, (0, 0), mask)
    draw = ImageDraw.Draw(icon)

    # Subtle inner rim.
    draw.rounded_rectangle(
        (12, 12, SIZE - 13, SIZE - 13),
        radius=218,
        outline=(255, 255, 255, 52),
        width=7,
    )

    # Mouse pointer, scaled from a 48px design grid.
    s = 15.5
    ox, oy = 205, 172
    points = [
        (15.0, 9.0),
        (15.0, 31.0),
        (20.4, 26.3),
        (24.7, 35.5),
        (28.4, 33.8),
        (24.1, 25.4),
        (31.2, 25.4),
    ]
    scaled = [(ox + x * s, oy + y * s) for x, y in points]

    # Soft drop shadow for the pointer.
    shadow = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).polygon(
        [(x + 12, y + 20) for x, y in scaled], fill=(7, 13, 40, 130)
    )
    shadow = shadow.filter(ImageFilter.GaussianBlur(18))
    icon = Image.alpha_composite(icon, shadow)
    draw = ImageDraw.Draw(icon)
    draw.polygon(scaled, fill=(255, 255, 255, 255))
    draw.line(scaled + [scaled[0]], fill=(255, 255, 255, 255), width=8, joint="curve")

    # Small click spark at the tip.
    spark = (255, 209, 102, 255)
    for (x1, y1, x2, y2) in [
        (503, 136, 544, 104),
        (548, 181, 609, 164),
        (470, 105, 486, 62),
        (565, 246, 620, 250),
    ]:
        draw.line((x1, y1, x2, y2), fill=spark, width=24)
        draw.ellipse((x1 - 12, y1 - 12, x1 + 12, y1 + 12), fill=spark)
        draw.ellipse((x2 - 12, y2 - 12, x2 + 12, y2 + 12), fill=spark)
    draw.ellipse((512, 150, 560, 198), fill=spark)

    return icon


def main():
    out = Path(__file__).with_name("icon.ico")
    icon = make_icon()
    icon.save(
        out,
        format="ICO",
        sizes=[(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)],
    )
    print(f"Wrote {out} ({out.stat().st_size} bytes)")


if __name__ == "__main__":
    main()

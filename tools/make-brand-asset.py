#!/usr/bin/env python3
"""Generate the mobile app-bar brand graphic.

The reference screen of "XB Homebrew Vault" shows a small brand mark on the
right hand side of the green app bar: a blue code panel with a white ``</>``
glyph, a light game controller overlapping its lower right corner and a red
circular Xbox badge on the lower left.

This script composites that artwork from assets that already ship with the app
so the mark stays reproducible:

  * the blue panel and the white ``</>`` glyph are drawn here,
  * the controller is recoloured from ``mainwindow-browse-32.png``,
  * the badge glyph is lifted from the Xbox sphere in ``mainwindow-xbox-80.png``.

Usage:  python3 tools/make-brand-asset.py
Output: XBVault/Assets/Views/MobileMainWindow/mobilemainwindow-brand-100.png
"""

import os
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
ASSETS = os.path.join(ROOT, "XBVault", "Assets")
OUT = os.path.join(
    ASSETS, "Views", "MobileMainWindow", "mobilemainwindow-brand-100.png"
)
NAV_INSTALLED_OUT = os.path.join(
    ASSETS, "Views", "MobileMainWindow", "mobilemainwindow-nav-installed-128.png"
)
MENU_LOGS_OUT = os.path.join(
    ASSETS, "Views", "MobileMainWindow", "mobilemainwindow-menu-logs-128.png"
)
MENU_SETTINGS_OUT = os.path.join(
    ASSETS, "Views", "MobileMainWindow", "mobilemainwindow-menu-settings-128.png"
)

# The canvas keeps the proportions of the mark in the reference screen: the
# blue panel is roughly four fifths of the width and the controller reaches
# beyond its right edge.
CANVAS = (100, 88)
PANEL = (8, 0, 90, 61)           # blue code panel
PANEL_RADIUS = 7
PANEL_TOP = (21, 101, 192)       # #1565C0
PANEL_BOTTOM = (38, 198, 218)    # #26C6DA
PANEL_EDGE = (126, 138, 118)

CONTROLLER_BOX = (40, 47, 97, 87)
BADGE_CENTER = (17, 71)
BADGE_RADIUS = 17


def vertical_gradient(size, top, bottom):
    """A vertical gradient as an RGBA image."""
    grad = Image.new("RGBA", (1, size[1]))
    draw = ImageDraw.Draw(grad)
    for y in range(size[1]):
        t = y / max(1, size[1] - 1)
        draw.point(
            (0, y),
            tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3)) + (255,),
        )
    return grad.resize(size, Image.BICUBIC)


def code_glyph(height=32):
    """White ``</>`` glyph drawn with the bundled Oxanium bold face."""
    font_path = os.path.join(ASSETS, "Fonts", "Oxanium-700.ttf")
    font = ImageFont.truetype(font_path, height)
    probe = ImageDraw.Draw(Image.new("RGBA", (1, 1)))
    box = probe.textbbox((0, 0), "</>", font=font)
    pad = 4
    layer = Image.new(
        "RGBA", (box[2] - box[0] + pad * 2, box[3] - box[1] + pad * 2), (0, 0, 0, 0)
    )
    draw = ImageDraw.Draw(layer)
    draw.text((pad - box[0], pad - box[1]), "</>", font=font, fill=(255, 255, 255, 255))
    return layer


def draw_panel(canvas):
    x0, y0, x1, y1 = PANEL
    w, h = x1 - x0, y1 - y0

    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle(
        (0, 0, w - 1, h - 1), radius=PANEL_RADIUS, fill=255
    )
    grad = vertical_gradient((w, h), PANEL_TOP, PANEL_BOTTOM)
    grad.putalpha(mask)
    canvas.alpha_composite(grad, (x0, y0))

    # A thin muted outline keeps the panel readable on the green bar.
    outline = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(outline).rounded_rectangle(
        (x0, y0, x1 - 1, y1 - 1), radius=PANEL_RADIUS, outline=PANEL_EDGE, width=1
    )
    canvas.alpha_composite(outline)

    glyph = code_glyph(34)
    gx = x0 + (w - glyph.width) // 2 + 8
    gy = y0 + (h - glyph.height) // 2 - 3
    canvas.alpha_composite(glyph, (gx, gy))


def recolour_controller():
    """Turn the dark game pad into the light one seen in the reference."""
    src = Image.open(
        os.path.join(ASSETS, "Views", "MainWindow", "mainwindow-browse-32.png")
    ).convert("RGBA")
    box = src.getbbox()
    src = src.crop(box)

    cw = CONTROLLER_BOX[2] - CONTROLLER_BOX[0]
    ch = CONTROLLER_BOX[3] - CONTROLLER_BOX[1]
    scale = min(cw / src.width, ch / src.height)
    new_size = (max(1, int(src.width * scale)), max(1, int(src.height * scale)))
    src = src.resize(new_size, Image.LANCZOS)

    out = Image.new("RGBA", new_size, (0, 0, 0, 0))
    inp = src.load()
    dst = out.load()
    for y in range(new_size[1]):
        for x in range(new_size[0]):
            r, g, b, a = inp[x, y]
            if a == 0:
                continue
            if max(r, g, b) - min(r, g, b) < 40:  # neutral grey body
                lum = (r + g + b) / 3.0
                if lum >= 190:
                    # the light details (the d-pad) turn into dark plastic
                    v = int(min(255, 100 + (lum - 190) * 0.45))
                else:
                    # the dark shell turns into white plastic
                    v = int(max(150, 240 - (190 - lum) * 0.38))
                dst[x, y] = (v, v, v, a)
            else:  # keep the coloured buttons
                dst[x, y] = (r, g, b, a)
    return out


def xbox_x_mask():
    """Alpha mask of the green Xbox X inside the sphere artwork."""
    src = Image.open(
        os.path.join(ASSETS, "Views", "MainWindow", "mainwindow-xbox-80.png")
    ).convert("RGBA")
    mask = Image.new("L", src.size, 0)
    inp = src.load()
    mk = mask.load()
    for y in range(src.height):
        for x in range(src.width):
            r, g, b, a = inp[x, y]
            if a == 0:
                continue
            # the X is the saturated green part of the sphere
            if g > 90 and g > r + 40 and g > b + 40:
                mk[x, y] = a
    bbox = mask.getbbox()
    if bbox:
        mask = mask.crop(bbox)
    return mask


def draw_badge(canvas):
    cx, cy = BADGE_CENTER
    r = BADGE_RADIUS
    draw = ImageDraw.Draw(canvas)
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=(226, 60, 60, 255))

    mask = xbox_x_mask()
    target = int(r * 1.15)
    scale = target / mask.width
    mask = mask.resize(
        (max(1, int(mask.width * scale)), max(1, int(mask.height * scale))), Image.LANCZOS
    )
    glyph = Image.new("RGBA", mask.size, (255, 255, 255, 0))
    glyph.putalpha(mask)
    canvas.alpha_composite(glyph, (cx - mask.width // 2, cy - mask.height // 2))


def build_installed_nav(path_out):
    """The "Installed" tab icon: a disc drive with a cyan disc inside it.

    The reference screen shows a slate drive that holds a pale blue disc, not
    the bare disc that the pictogram set provides.
    """
    size = 128
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))

    # the drive
    box = (16, 14, 112, 116)
    w, h = box[2] - box[0], box[3] - box[1]
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), radius=9, fill=255)
    body = vertical_gradient((w, h), (86, 97, 114), (58, 67, 82)).convert("RGBA")
    body.putalpha(mask)
    canvas.alpha_composite(body, (box[0], box[1]))

    # a lighter lip along the top of the drive
    lip = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    ImageDraw.Draw(lip).rounded_rectangle(
        (box[0] + 2, box[1] + 2, box[2] - 3, box[1] + 14), radius=7, fill=(112, 126, 148, 255)
    )
    canvas.alpha_composite(lip)

    # the disc, seen from slightly above
    cx, cy = 64, 60
    rx, ry = 40, 25
    disc = Image.new("RGBA", (rx * 2 + 4, ry * 2 + 4), (0, 0, 0, 0))
    ddraw = ImageDraw.Draw(disc)
    mid = (rx + 2, ry + 2)
    ddraw.ellipse(
        (mid[0] - rx, mid[1] - ry, mid[0] + rx, mid[1] + ry), fill=(79, 195, 232, 255)
    )
    ddraw.ellipse(
        (mid[0] - rx + 4, mid[1] - ry + 4, mid[0] + rx - 4, mid[1] + ry - 4),
        fill=(108, 210, 240, 255),
    )
    # the hub of the disc
    ddraw.ellipse(
        (mid[0] - 12, mid[1] - 8, mid[0] + 12, mid[1] + 8), fill=(86, 96, 110, 255)
    )
    ddraw.ellipse(
        (mid[0] - 6, mid[1] - 4, mid[0] + 6, mid[1] + 4), fill=(58, 67, 82, 255)
    )
    canvas.alpha_composite(disc, (cx - rx - 2, cy - ry - 2))

    os.makedirs(os.path.dirname(path_out), exist_ok=True)
    canvas.save(path_out)


def build_logs_icon(path_out):
    """The "Logs" entry of the overflow menu.

    The reference draws a pale blue lined notepad with a yellow warning sign
    overlapping its top right corner.  The warning sign is the Noto glyph,
    the notepad is drawn here.
    """
    size = 128
    canvas = Image.new("RGBA", (size, size), (0, 0, 0, 0))

    # the notepad
    pad = (8, 22, 90, 124)
    w, h = pad[2] - pad[0], pad[3] - pad[1]
    mask = Image.new("L", (w, h), 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, w - 1, h - 1), radius=9, fill=255)
    body = vertical_gradient((w, h), (129, 214, 243), (86, 186, 226)).convert("RGBA")
    body.putalpha(mask)
    canvas.alpha_composite(body, (pad[0], pad[1]))

    draw = ImageDraw.Draw(canvas)
    # the ruled lines
    for i in range(6):
        y = pad[1] + 14 + i * 13
        draw.rounded_rectangle(
            (pad[0] + 16, y, pad[2] - 11, y + 6), radius=3, fill=(46, 150, 201, 190)
        )
    # the binding on the left edge
    for i in range(7):
        y = pad[1] + 8 + i * 14
        draw.ellipse(
            (pad[0] - 1, y, pad[0] + 11, y + 11), outline=(40, 146, 198, 230), width=3
        )

    # the warning sign
    warn = Image.open(os.path.join(ROOT, "tools", "noto", "emoji_u26a0.png")).convert("RGBA")
    warn = warn.resize((78, 78), Image.LANCZOS)
    canvas.alpha_composite(warn, (48, -6))

    os.makedirs(os.path.dirname(path_out), exist_ok=True)
    canvas.save(path_out)


def build_settings_icon(path_out):
    """The "Settings" entry of the overflow menu: the crossed tools."""
    src = os.path.join(ROOT, "tools", "noto", "emoji_u1f6e0.png")
    os.makedirs(os.path.dirname(path_out), exist_ok=True)
    with open(src, "rb") as fh:
        data = fh.read()
    with open(path_out, "wb") as fh:
        fh.write(data)


def main():
    canvas = Image.new("RGBA", CANVAS, (0, 0, 0, 0))
    draw_panel(canvas)

    controller = recolour_controller()
    canvas.alpha_composite(controller, (CONTROLLER_BOX[0], CONTROLLER_BOX[1]))

    draw_badge(canvas)

    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    canvas.save(OUT)
    print("wrote", os.path.relpath(OUT, ROOT))

    build_installed_nav(NAV_INSTALLED_OUT)
    print("wrote", os.path.relpath(NAV_INSTALLED_OUT, ROOT))

    build_logs_icon(MENU_LOGS_OUT)
    print("wrote", os.path.relpath(MENU_LOGS_OUT, ROOT))

    build_settings_icon(MENU_SETTINGS_OUT)
    print("wrote", os.path.relpath(MENU_SETTINGS_OUT, ROOT))


if __name__ == "__main__":
    main()

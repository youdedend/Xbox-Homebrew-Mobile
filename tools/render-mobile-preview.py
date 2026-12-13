#!/usr/bin/env python3
"""Render a preview of the Vault One mobile design.

The script mirrors the values that are committed in the XAML
(XBVault/Views/Mobile*.axaml + XBVault/Assets/Themes/BladesTheme.axaml) and
uses the artwork and the bundled "Vault Sans" font of the project itself, so
the preview shows what the phone build looks like.

Usage:
    python tools/render-mobile-preview.py [output-directory]
"""
import os
import sys

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
AV = os.path.join(ROOT, "XBVault", "Assets", "Views")
FONT_DIR = os.path.join(ROOT, "XBVault", "Assets", "Fonts", "Vault")

W, H = 1080, 2316          # device pixels of the reference screenshots
S = W / 411.0              # pixels per DIP

# --- palette (BladesTheme.axaml) -------------------------------------------
BG        = "#0D1017"
SURFACE   = "#1A1D24"
SURFACE2  = "#252831"
BORDER    = "#2A2D34"
ACCENT    = "#9ACA3C"
COMBO     = "#7AA82E"
COMBO_BRD = "#EAF6E4"
TEXT      = "#F0F0F0"
MUTED     = "#8C8D91"
PLACEHOLD = "#5A5E63"
BAR_FG    = "#10160B"
ACTIVE_BG = "#2C3425"
GRAD_L    = "#45803E"
GRAD_R    = "#94C43C"

_fonts = {}


def font(size_dip, weight="Regular"):
    key = (round(size_dip * S), weight)
    if key not in _fonts:
        _fonts[key] = ImageFont.truetype(
            os.path.join(FONT_DIR, "VaultSans-%s.ttf" % weight), key[0])
    return _fonts[key]


def px(v):
    return v * S


def text(draw, x, cap_top, txt, f, fill):
    """Draw text aligned by its cap height (what a designer measures)."""
    bb = f.getbbox(txt)
    draw.text((x, cap_top - bb[1]), txt, font=f, fill=fill)


def text_right(draw, x_right, cap_top, txt, f, fill):
    bb = f.getbbox(txt)
    draw.text((x_right - (bb[2] - bb[0]), cap_top - bb[1]), txt, font=f, fill=fill)


def img(path, w_dip, h_dip):
    im = Image.open(path).convert("RGBA")
    return im.resize((max(1, int(px(w_dip))), max(1, int(px(h_dip)))), Image.LANCZOS)


def rounded(draw, box, radius, fill=None, outline=None, width=1):
    draw.rounded_rectangle([px(box[0]), px(box[1]), px(box[2]), px(box[3])],
                           radius=px(radius), fill=fill, outline=outline,
                           width=max(1, int(px(width))) if outline else 1)


def gradient_bar(size, left, right):
    w, h = size
    g = Image.new("RGB", (w, 1))
    lp = tuple(int(left[i:i + 2], 16) for i in (1, 3, 5))
    rp = tuple(int(right[i:i + 2], 16) for i in (1, 3, 5))
    for x in range(w):
        t = x / max(1, w - 1)
        g.putpixel((x, 0), tuple(int(lp[i] + (rp[i] - lp[i]) * t) for i in range(3)))
    return g.resize((w, h), Image.BILINEAR).convert("RGBA")


def paste_center(canvas, sprite, cx, cy):
    canvas.alpha_composite(sprite, (int(px(cx) - sprite.width / 2),
                                    int(px(cy) - sprite.height / 2)))


def draw_status_bar(canvas, draw):
    draw.rectangle([0, 0, W, px(36)], fill=BG)
    text(draw, px(16), px(9), "12:07", font(12.5, "Medium"), TEXT)
    x = px(300)
    for i in range(4):
        h = 4 + i * 3
        draw.rectangle([x + i * 7, px(24) - px(h), x + i * 7 + px(4), px(24)], fill=TEXT)
    draw.rounded_rectangle([px(345), px(12), px(365), px(24)], radius=px(3),
                           outline=TEXT, width=2)
    draw.rectangle([px(348), px(15), px(360), px(21)], fill=TEXT)
    draw.rectangle([px(365), px(16), px(367), px(20)], fill=TEXT)


def draw_app_bar(canvas, draw):
    top = 36
    bar = gradient_bar((W, int(px(56))), GRAD_L, GRAD_R)
    canvas.alpha_composite(bar, (0, int(px(top))))

    sphere = img(os.path.join(AV, "MobileMainWindow/mobilemainwindow-app-80.png"), 34, 34)
    canvas.alpha_composite(sphere, (int(px(15)), int(px(top + 11))))

    text(draw, px(67), px(55), "XB Homebrew Vault", font(18.5, "Bold"), BAR_FG)

    code = img(os.path.join(AV, "FileExplorerView/fileexplorer-code-24.png"), 13, 13)
    pad = img(os.path.join(AV, "MainWindow/mainwindow-browse-32.png"), 15, 15)
    canvas.alpha_composite(code, (int(px(316)), int(px(top + 9))))
    canvas.alpha_composite(pad, (int(px(323)), int(px(top + 15))))
    draw.ellipse([px(320), px(top + 21), px(327), px(top + 28)], fill="#E23C3C")

    ham = img(os.path.join(AV, "MainWindow/mainwindow-hamburger-20.png"), 20, 20)
    canvas.alpha_composite(ham, (int(px(373)), int(px(top + 20))))


def draw_header(draw, title, subtitle):
    text(draw, px(18), px(108.8), title, font(17.5, "Black"), TEXT)
    text(draw, px(18), px(133.2), subtitle, font(13.5, "Medium"), MUTED)


def draw_search_row(canvas, draw, placeholder):
    band_top, band_bottom = 153, 220
    draw.rectangle([0, px(band_top), W, px(band_bottom)], fill=SURFACE)

    rounded(draw, (17, 165.5, 263, 210.4), 8, fill=SURFACE, outline=BORDER, width=1)
    text(draw, px(32), px(180.4), placeholder, font(15, "Regular"), PLACEHOLD)

    rounded(draw, (273, 165.5, 394, 210.4), 8, fill=SURFACE2)
    icon = img(os.path.join(AV, "ToolsView/tools-install-20.png"), 20, 20)
    canvas.alpha_composite(icon, (int(px(284)), int(px(177))))
    text(draw, px(304.4), px(180.8), "Sideload", font(16.5, "Bold"), TEXT)

    draw.rectangle([0, px(band_bottom), W, px(band_bottom + 1)], fill=BORDER)


def draw_combo(draw, label="All"):
    rounded(draw, (16, 228.9, 394, 263.4), 8, fill=COMBO, outline=COMBO_BRD, width=1)
    text(draw, px(30.4), px(239.8), label, font(14, "Regular"), TEXT)
    cx, cy = px(372), px(246)
    draw.line([(cx - 6, cy - 3), (cx, cy + 3), (cx + 6, cy - 3)], fill="#F0F0F0", width=3)


def draw_card(canvas, draw, artwork, top, name, category, version, description, badge):
    x0, x1 = 16, 394
    art_h = (x1 - x0) / (artwork.width / artwork.height)
    art = artwork.resize((int(px(x1 - x0)), int(px(art_h))), Image.LANCZOS)
    mask = Image.new("L", art.size, 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, art.width, art.height + 40],
                                           radius=px(12), fill=255)
    canvas.paste(art, (int(px(x0)), int(px(top))), mask)

    if badge:
        rounded(draw, (330, top + 10, 382, top + 34), 8, fill="#2ECC71")
        text(draw, px(340), px(top + 15), badge, font(12, "Bold"), "#FFFFFF")

    panel_top = top + art_h
    panel_h = 94
    draw.rectangle([px(x0), px(panel_top), px(x1), px(panel_top + panel_h)], fill=SURFACE)
    draw.ellipse([px(x0), px(panel_top + panel_h - 24), px(x0 + 24), px(panel_top + panel_h + 24)], fill=SURFACE)
    draw.ellipse([px(x1 - 24), px(panel_top + panel_h - 24), px(x1), px(panel_top + panel_h + 24)], fill=SURFACE)
    draw.rectangle([px(x0), px(panel_top), px(x0 + 2), px(panel_top + panel_h)], fill=SURFACE)
    draw.rectangle([px(x1 - 2), px(panel_top), px(x1), px(panel_top + panel_h)], fill=SURFACE)

    text(draw, px(32), px(panel_top + 16), name, font(17.5, "Bold"), TEXT)
    text(draw, px(32), px(panel_top + 45), category, font(13.5, "Medium"), ACCENT)
    text_right(draw, px(377.5), px(panel_top + 43), version, font(12.5, "Regular"), MUTED)
    text(draw, px(32), px(panel_top + 68), description, font(13.5, "Regular"), MUTED)
    return panel_top + panel_h


def draw_bottom_nav(canvas, draw, active=0):
    nav_top = 808.7
    draw.rectangle([0, px(nav_top), W, H], fill=SURFACE)
    labels = ["Browse", "Installed", "Explorer", "Tools"]
    icons = ["MainWindow/mainwindow-browse-32.png",
             "MainWindow/mainwindow-installed-32.png",
             "MainWindow/mainwindow-fileexplorer-32.png",
             "MainWindow/mainwindow-tools-32.png"]
    quarter = 411 / 4
    for i, (label, ico) in enumerate(zip(labels, icons)):
        cx = (i + 0.5) * quarter
        if i == active:
            draw.rectangle([px(i * quarter), px(nav_top), px((i + 1) * quarter), H],
                           fill=ACTIVE_BG)
        sprite = img(os.path.join(AV, ico), 30, 30)
        paste_center(canvas, sprite, cx, nav_top + 24)
        text(draw, px(cx), px(nav_top + 50), label, font(12.5, "Medium"),
             ACCENT if i == active else MUTED)


def draw_flyout(canvas, draw):
    x0, x1 = 176, 394
    y0, y1 = 96, 96 + 216
    rounded(draw, (x0, y0, x1, y1), 14, fill=SURFACE2, outline="#3A3F47", width=1)

    rows = [("ConnectionWindow/connection-connect-20.png", "Connect to Xbox"),
            ("MainWindow/mainwindow-settings-32.png", "Settings"),
            ("LogsView/logs-eventlog-20.png", "Logs"),
            ("MainWindow/mainwindow-about-32.png", "About")]
    y = y0 + 10
    for idx, (ico, label) in enumerate(rows):
        if idx in (1, 3):
            draw.rectangle([px(x0 + 12), px(y), px(x1 - 12), px(y + 1)], fill=BORDER)
            y += 9
        sprite = img(os.path.join(AV, ico), 24, 24)
        canvas.alpha_composite(sprite, (int(px(x0 + 14)), int(px(y + 10))))
        text(draw, px(x0 + 48), px(y + 16), label, font(15.5, "Medium"), TEXT)
        y += 48


def build(flyout=False, out="preview.png"):
    canvas = Image.new("RGBA", (W, H), BG)
    draw = ImageDraw.Draw(canvas)
    draw_status_bar(canvas, draw)
    draw_app_bar(canvas, draw)
    draw_header(draw, "BROWSE", "Discover homebrew apps and emulators")
    draw_search_row(canvas, draw, "Search catalog...")
    draw_combo(draw)

    artwork = Image.open(os.path.join(AV, "InstalledView/installed-banner-generic.jpg")).convert("RGB")
    bottom = draw_card(canvas, draw, artwork, 279, "YouTube Revanced", "Media Apps", "1.0.41",
                       "ReVanced-style YouTube for Xbox Dev Mode", "NEW")
    artwork2 = artwork.resize((int(px(378)), int(px(378 * 0.62))), Image.LANCZOS)
    draw_card(canvas, draw, artwork2, bottom + 16, "Dragon Ball Burst Limit", "Games", "1.0.7",
              "Fan-made fighting game for Xbox Dev Mode", "NEW")

    draw_bottom_nav(canvas, draw, 0)
    if flyout:
        draw_flyout(canvas, draw)
    canvas.convert("RGB").save(out, quality=94)
    print("wrote", out)


def main():
    out_dir = sys.argv[1] if len(sys.argv) > 1 else "."
    os.makedirs(out_dir, exist_ok=True)
    build(False, os.path.join(out_dir, "vault-one-preview-browse.png"))
    build(True, os.path.join(out_dir, "vault-one-preview-flyout.png"))
    return 0


if __name__ == "__main__":
    sys.exit(main())

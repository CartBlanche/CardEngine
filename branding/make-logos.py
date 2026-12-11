#!/usr/bin/env python3
"""Builds the CardEngine logo files with ImageMagick (`magick`) and the engine's Libre Baskerville font (OFL).

    python3 branding/make-logos.py

  mark-{dark,light}.png        the fan of cards, square, transparent (512 px)
  logo-{dark,light}.png        the fan over the name, 1280 x 440, transparent
  icon-tile-512.png, icon-tile-128.png   solid green tile with the fan (NuGet package icon)
  social-preview.png           1280 x 640, opaque (upload it in the repo's Settings > Social preview)

Dark is for dark backgrounds (gold name); light is the same shapes with a darker name for white backgrounds.
The cards carry their own cream and ink outline, so the fan reads on both.
"""
import math, os, subprocess

HERE = os.path.dirname(os.path.abspath(__file__))
FONT = os.path.join(HERE, "..", "2-Core", "Content", "Fonts", "Intro", "LibreBaskerville-Bold.ttf")
CREAM, INK, CRIMSON, GOLD = "#FBF8EF", "#14141A", "#A3182B", "#E6C75A"
NAME = {"dark": "#E6C75A", "light": "#7A5C0E"}
TABLE_CENTRE, TABLE_EDGE = "#16604A", "#061A14"


def magick(*args):
    subprocess.run(["magick", *map(str, args)], check=True)


def card(x, y, angle, face):
    w, h = 150, 210
    parts = [f"push graphic-context translate {x:.1f},{y:.1f} rotate {angle:.2f}",
             f"stroke {INK} stroke-width 4 fill {CREAM} roundrectangle {-w/2},{-h/2} {w/2},{h/2} 14,14"]
    if face:
        parts.append(f"stroke none fill {INK} text -52,56 'C'")
    else:
        i = 9
        parts.append(f"stroke none fill {CRIMSON} roundrectangle {-w/2+i},{-h/2+i} {w/2-i},{h/2-i} 8,8")
        i = 15
        parts.append(f"stroke {GOLD} stroke-width 2 fill none roundrectangle {-w/2+i},{-h/2+i} {w/2-i},{h/2-i} 5,5")
    parts.append("pop graphic-context")
    return " ".join(parts)


def mark(path):
    """Four cards fanned from a pivot below: three backs and a face-up C on top. Wider than tall."""
    pivot, radius = (700, 1000), 430
    draws = []
    for i, a in enumerate((-21, -7, 7, 21)):
        r = math.radians(a)
        draws += ["-draw", card(pivot[0] + math.sin(r) * radius, pivot[1] - math.cos(r) * radius, a, face=(i == 3))]
    magick("-size", "1400x1200", "xc:none", "-font", FONT, "-pointsize", 132, *draws, "-trim", "+repage", "-bordercolor", "none", "-border", 24, path)


def logo(theme, mark_png, path):
    magick("-size", "1280x440", "xc:none",
           "(", mark_png, "-resize", "x270", ")", "-gravity", "North", "-geometry", "+0+0", "-composite",
           "-font", FONT, "-pointsize", 96, "-fill", NAME[theme], "-kerning", 4, "-gravity", "South", "-annotate", "+0+14", "CardEngine", path)


def tile(mark_png, size, path):
    magick("-size", f"{size}x{size}", f"radial-gradient:{TABLE_CENTRE}-{TABLE_EDGE}",
           "(", mark_png, "-resize", f"{int(size*0.8)}x{int(size*0.8)}", ")", "-gravity", "center", "-composite",
           "(", "-size", f"{size}x{size}", "xc:none", "-fill", "white", "-draw", f"roundrectangle 0,0 {size-1},{size-1} {size*0.18},{size*0.18}", ")",
           "-alpha", "set", "-compose", "DstIn", "-composite", path)


def social(logo_png, path):
    magick("-size", "1280x640", f"radial-gradient:{TABLE_CENTRE}-{TABLE_EDGE}",
           "(", logo_png, "-resize", "900x", ")", "-gravity", "center", "-composite", path)


if __name__ == "__main__":
    for theme in ("dark", "light"):
        mark(os.path.join(HERE, f"mark-{theme}.png"))
        logo(theme, os.path.join(HERE, f"mark-{theme}.png"), os.path.join(HERE, f"logo-{theme}.png"))
    tile(os.path.join(HERE, "mark-dark.png"), 512, os.path.join(HERE, "icon-tile-512.png"))
    tile(os.path.join(HERE, "mark-dark.png"), 128, os.path.join(HERE, "icon-tile-128.png"))
    social(os.path.join(HERE, "logo-dark.png"), os.path.join(HERE, "social-preview.png"))
    print("done")

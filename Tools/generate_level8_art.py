#!/usr/bin/env python3
"""Generate crisp pixel-art RGBA sprites for Level 8: Cosmic Aurora Citadel."""
import math
import os
import random
from PIL import Image, ImageDraw

OUT_DIR = "Assets/Level8Art"
os.makedirs(OUT_DIR, exist_ok=True)


def px(draw, x, y, color):
    draw.point((int(x), int(y)), fill=color)


def rect(draw, x0, y0, x1, y1, fill=None, outline=None):
    draw.rectangle([x0, y0, x1, y1], fill=fill, outline=outline)


def add_outline(im, outline_color=(14, 10, 32, 255)):
    """Add a crisp 1px dark cosmic outline around all opaque pixels."""
    w, h = im.size
    src = im.load()
    out = im.copy()
    dst = out.load()
    for y in range(h):
        for x in range(w):
            if src[x, y][3] > 20:
                continue
            for dx, dy in ((-1, 0), (1, 0), (0, -1), (0, 1)):
                nx, ny = x + dx, y + dy
                if 0 <= nx < w and 0 <= ny < h and src[nx, ny][3] > 180:
                    dst[x, y] = outline_color
                    break
    return out


def make_cosmic_pysanka_altar():
    w, h = 128, 168
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w // 2

    # Soft radiant aurora halo behind the floating Pysanka
    halo_y = 56
    for y in range(4, 112):
        for x in range(6, 122):
            dx = x - cx
            dy = y - halo_y
            dist = math.hypot(dx, dy)
            if 10 < dist < 54:
                ang = math.atan2(dy, dx)
                ray = 0.5 + 0.5 * math.cos(ang * 12)
                alpha = int(max(0, (1.0 - dist / 54.0) ** 1.7) * (50 + 55 * ray))
                if alpha > 8:
                    col = (80, 240, 220, alpha) if ray > 0.5 else (195, 110, 255, alpha)
                    d.point((x, y), fill=col)

    # Outer golden orbit ring tilted around egg
    for i in range(180):
        t = i / 180.0 * 2.0 * math.pi
        rx = cx + int(math.cos(t) * 44)
        ry = halo_y + int(math.sin(t) * 14 + math.cos(t) * 6)
        if math.sin(t) < 0:
            col = (255, 224, 120, 230) if i % 4 != 0 else (120, 255, 240, 240)
            rect(d, rx - 1, ry - 1, rx + 1, ry + 1, fill=col)

    # Monumental stepped celestial pedestal (y=102..165)
    ped = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pd = ImageDraw.Draw(ped)
    navy = (30, 24, 68, 255)
    indigo = (52, 42, 112, 255)
    lav = (96, 82, 172, 255)
    gold_d = (176, 122, 34, 255)
    gold = (242, 198, 72, 255)
    gold_hi = (255, 244, 172, 255)
    cyan = (78, 245, 230, 255)

    # Tier 1 wide base
    rect(pd, 18, 152, 110, 165, fill=navy)
    rect(pd, 20, 152, 108, 156, fill=indigo)
    rect(pd, 18, 150, 110, 152, fill=gold)
    rect(pd, 20, 150, 108, 150, fill=gold_hi)
    # Tier 2
    rect(pd, 28, 132, 100, 149, fill=navy)
    rect(pd, 30, 134, 98, 148, fill=indigo)
    rect(pd, 28, 130, 100, 132, fill=gold)
    # Tier 3 altar column
    rect(pd, 40, 108, 88, 129, fill=indigo)
    rect(pd, 44, 110, 84, 127, fill=lav)
    rect(pd, 36, 104, 92, 108, fill=gold_d)
    rect(pd, 38, 104, 90, 106, fill=gold)
    rect(pd, 40, 104, 88, 104, fill=gold_hi)
    # Glowing side braziers
    for bx in (26, 102):
        rect(pd, bx - 4, 122, bx + 4, 130, fill=gold_d)
        rect(pd, bx - 3, 122, bx + 3, 124, fill=gold_hi)
        pd.polygon([(bx - 3, 121), (bx, 110), (bx + 3, 121)], fill=cyan)
        pd.polygon([(bx - 1, 121), (bx, 114), (bx + 1, 121)], fill=(230, 255, 255, 255))
    # Pedestal Tryzub/diamond glyph + gold rivets
    pd.polygon([(cx, 112), (cx + 7, 119), (cx, 126), (cx - 7, 119)], fill=gold)
    pd.polygon([(cx, 115), (cx + 4, 119), (cx, 123), (cx - 4, 119)], fill=cyan)
    for rx in (36, 50, 78, 92):
        rect(pd, rx - 1, 138, rx + 1, 142, fill=gold)
    rect(pd, cx - 8, 134, cx + 8, 149, fill=navy)
    rect(pd, cx - 5, 137, cx + 5, 146, fill=cyan)
    rect(pd, cx - 2, 139, cx + 2, 144, fill=(240, 255, 255, 255))
    ped = add_outline(ped)
    im.alpha_composite(ped)

    # Floating Cosmic Pysanka Egg (y=18..94)
    egg = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ed = ImageDraw.Draw(egg)
    egg_cy = 56
    for y in range(18, 95):
        ny = (y - egg_cy) / 38.0  # -1 top, +1 bottom
        if abs(ny) >= 1.0:
            continue
        # Slightly narrower at top like a real egg
        taper = 1.0 - 0.16 * (-ny)
        hw = int(28 * math.sqrt(1.0 - ny * ny) * taper)
        for x in range(cx - hw, cx + hw + 1):
            nx = (x - cx) / max(1, hw)
            # Base cosmic sapphire-violet shading
            shade = 1.0 - 0.35 * (nx * 0.6 + 0.3) ** 2
            base_r = int(42 * shade + (28 if ny < -0.2 else 0))
            base_g = int(28 * shade + (46 if -0.25 < ny < 0.25 else 0))
            base_b = int(128 * shade + (55 if abs(nx) < 0.45 else 0))
            col = (max(0, min(255, base_r)), max(0, min(255, base_g)), max(0, min(255, base_b)), 255)
            # Traditional Pysanka horizontal bands
            if abs(ny - 0.56) < 0.06 or abs(ny + 0.56) < 0.06:
                col = gold
            elif abs(ny - 0.48) < 0.05 or abs(ny + 0.48) < 0.05:
                col = (232, 62, 134, 255)  # cosmic magenta
            elif abs(ny) < 0.22:
                # Central solar zigzag / Trypillian diamond band
                pat = abs((x - cx) % 12 - 6)
                if abs(ny * 36) <= 6 - pat:
                    col = gold if (abs(ny * 36) < 3 - pat * 0.5) else cyan
                if abs(ny * 36) == 7:
                    col = gold_hi
            elif abs(ny - 0.32) < 0.08 or abs(ny + 0.32) < 0.08:
                if (x // 4 + y // 4) % 2 == 0:
                    col = cyan
                else:
                    col = (255, 210, 82, 255)
            elif abs(ny) > 0.72:
                col = gold if ((x + y) % 5 < 2) else (196, 62, 148, 255)
            # Specular highlight
            if -0.58 < nx < -0.25 and -0.45 < ny < 0.05 and (nx + 0.42) ** 2 + (ny + 0.22) ** 2 < 0.04:
                col = (255, 252, 232, 255)
            ed.point((x, y), fill=col)

    # Central glowing Ukrainian 8-point Ruzha star on the Pysanka
    for dx in range(-9, 10):
        for dy in range(-9, 10):
            if (abs(dx) <= 2 and abs(dy) <= 9) or (abs(dy) <= 2 and abs(dx) <= 9) or (abs(dx) == abs(dy) and abs(dx) <= 6):
                c = gold_hi if abs(dx) + abs(dy) <= 4 else gold
                ed.point((cx + dx, egg_cy + dy), fill=c)
    rect(ed, cx - 2, egg_cy - 2, cx + 2, egg_cy + 2, fill=(255, 255, 255, 255))

    egg = add_outline(egg)
    im.alpha_composite(egg)

    # Front half of golden orbit ring
    for i in range(180):
        t = i / 180.0 * 2.0 * math.pi
        if math.sin(t) >= 0:
            rx = cx + int(math.cos(t) * 44)
            ry = halo_y + int(math.sin(t) * 14 + math.cos(t) * 6)
            col = (255, 224, 120, 245) if i % 4 != 0 else (110, 255, 235, 255)
            rect(d, rx - 1, ry - 1, rx + 1, ry + 1, fill=col)

    # Star sparkles around peak
    for sx, sy, c in [(cx, 6, gold_hi), (20, 32, cyan), (108, 28, (255, 165, 240, 255)), (16, 78, gold), (112, 82, cyan)]:
        rect(d, sx, sy - 4, sx, sy + 4, fill=c)
        rect(d, sx - 4, sy, sx + 4, sy, fill=c)
        rect(d, sx - 1, sy - 1, sx + 1, sy + 1, fill=(255, 255, 255, 255))

    im.save(os.path.join(OUT_DIR, "CosmicPysankaAltar.png"))


def make_inuksuk_constellation():
    w, h = 96, 132
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = w // 2

    # Subtle constellation star-lines drawn behind the stones
    stars = [(16, 28), (30, 12), (66, 10), (80, 26), (12, 74), (84, 70), (22, 106), (76, 104), (cx, 6)]
    edges = [(0, 1), (1, 8), (8, 2), (2, 3), (0, 4), (3, 5), (4, 6), (5, 7)]
    for a, b in edges:
        d.line([stars[a], stars[b]], fill=(120, 225, 255, 155), width=1)
    for sx, sy in stars:
        rect(d, sx - 2, sy, sx + 2, sy, fill=(255, 232, 138, 240))
        rect(d, sx, sy - 2, sx, sy + 2, fill=(255, 232, 138, 240))
        px(d, sx, sy, (255, 255, 255, 255))

    stones = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    sd = ImageDraw.Draw(stones)
    dark = (34, 38, 86, 255)
    mid = (62, 72, 136, 255)
    hi = (108, 126, 206, 255)
    gold = (255, 214, 96, 255)
    cyan = (96, 248, 238, 255)

    def draw_stone(x0, y0, x1, y1):
        sd.rounded_rectangle([x0, y0, x1, y1], radius=4, fill=mid)
        sd.rounded_rectangle([x0 + 2, y0 + 2, x1 - 2, y0 + 6], radius=2, fill=hi)
        sd.rounded_rectangle([x0 + 2, y1 - 5, x1 - 2, y1 - 1], radius=2, fill=dark)

    # Legs
    draw_stone(24, 88, 42, 124)
    draw_stone(54, 88, 72, 124)
    # Base wide slab
    draw_stone(18, 120, 78, 129)
    # Hip cross slab
    draw_stone(20, 76, 76, 90)
    # Torso
    draw_stone(30, 52, 66, 78)
    # Arms (iconic Inuksuk silhouette)
    draw_stone(8, 40, 88, 55)
    # Shoulders/neck
    draw_stone(36, 30, 60, 42)
    # Head stone
    draw_stone(33, 14, 63, 32)

    # Constellation nodes & golden filaments carved onto stones
    nodes = [(cx, 22), (cx, 46), (18, 47), (78, 47), (cx, 66), (34, 83), (62, 83), (33, 108), (63, 108)]
    links = [(0, 1), (1, 2), (1, 3), (1, 4), (4, 5), (4, 6), (5, 7), (6, 8)]
    for a, b in links:
        sd.line([nodes[a], nodes[b]], fill=gold, width=2)
    for nx, ny in nodes:
        rect(sd, nx - 2, ny - 2, nx + 2, ny + 2, fill=cyan)
        px(sd, nx, ny, (255, 255, 255, 255))

    stones = add_outline(stones)
    im.alpha_composite(stones)
    im.save(os.path.join(OUT_DIR, "InuksukConstellation.png"))


def make_final_hero_crown():
    w, h = 48, 44
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    gold_d = (182, 118, 22, 255)
    gold = (248, 200, 56, 255)
    gold_hi = (255, 246, 174, 255)
    velvet = (128, 42, 178, 255)
    cyan = (72, 242, 255, 255)
    ruby = (244, 72, 136, 255)

    # Crown base silhouette
    d.polygon([(6, 36), (4, 15), (15, 23), (24, 6), (33, 23), (44, 15), (42, 36)], fill=gold)
    # Royal violet inner cap
    d.polygon([(11, 27), (15, 21), (24, 14), (33, 21), (37, 27)], fill=velvet)
    # Shaded lower band
    rect(d, 7, 28, 41, 36, fill=gold_d)
    rect(d, 8, 29, 40, 34, fill=gold)
    rect(d, 8, 27, 40, 28, fill=gold_hi)
    # Tips jewels
    for tx, ty, col in [(4, 14, cyan), (24, 5, gold_hi), (44, 14, cyan)]:
        rect(d, tx - 2, ty - 2, tx + 2, ty + 2, fill=col)
        px(d, tx, ty, (255, 255, 255, 255))
    # Central Tryzub sapphire emblem on band
    rect(d, 21, 29, 27, 35, fill=(32, 72, 204, 255))
    px(d, 24, 29, gold_hi)
    rect(d, 24, 30, 24, 34, fill=gold_hi)
    px(d, 22, 31, gold_hi)
    px(d, 26, 31, gold_hi)
    px(d, 22, 32, gold_hi)
    px(d, 26, 32, gold_hi)
    rect(d, 23, 33, 25, 33, fill=gold_hi)
    # Side ruby/cyan gems
    rect(d, 11, 30, 14, 33, fill=ruby)
    rect(d, 34, 30, 37, 33, fill=ruby)
    px(d, 12, 30, (255, 215, 235, 255))
    px(d, 35, 30, (255, 215, 235, 255))
    # Rim sparkle highlights
    rect(d, 14, 22, 16, 23, fill=gold_hi)
    rect(d, 23, 10, 25, 13, fill=gold_hi)
    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "FinalHeroCrown.png"))


def make_cosmic_aurora_banner():
    w, h = 48, 72
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    gold = (248, 202, 76, 255)
    gold_hi = (255, 246, 178, 255)
    gold_d = (168, 114, 28, 255)
    pole = 12

    # Base pedestal
    rect(d, 4, 65, 20, 70, fill=(44, 38, 96, 255))
    rect(d, 6, 62, 18, 65, fill=gold_d)
    rect(d, 7, 62, 17, 63, fill=gold)
    # Staff
    rect(d, pole - 2, 10, pole + 1, 62, fill=gold_d)
    rect(d, pole - 1, 10, pole, 62, fill=gold_hi)
    # Star finial
    d.polygon([(pole, 2), (pole + 4, 7), (pole, 12), (pole - 4, 7)], fill=gold)
    px(d, pole, 7, (110, 255, 245, 255))

    # Waving aurora pennant (cyan-blue top, gold bottom, violet trim)
    for x in range(14, 44):
        t = (x - 14) / 29.0
        wave = int(math.sin(t * math.pi * 1.4) * 2.5)
        y0 = 14 + wave
        y1 = 38 + wave
        # Swallowtail notch
        if x > 35:
            notch = int((x - 35) * 1.2)
            ym = (y0 + y1) // 2
            for y in range(y0, y1 + 1):
                if abs(y - ym) < notch:
                    continue
                if y == y0 or y == y1:
                    col = gold_hi
                elif y < ym:
                    col = (46, 148, 246, 255)
                else:
                    col = (248, 204, 68, 255)
                px(d, x, y, col)
        else:
            for y in range(y0, y1 + 1):
                if y == y0 or y == y1:
                    col = gold_hi
                elif y < (y0 + y1) // 2:
                    col = (46, 148, 246, 255) if t < 0.65 else (98, 232, 224, 255)
                else:
                    col = (248, 204, 68, 255)
                px(d, x, y, col)

    # 8-point Ruzha star on pennant
    sx, sy = 25, 26
    rect(d, sx - 5, sy, sx + 5, sy, fill=gold_hi)
    rect(d, sx, sy - 5, sx, sy + 5, fill=gold_hi)
    for i in range(-3, 4):
        px(d, sx + i, sy + i, (255, 255, 255, 255))
        px(d, sx + i, sy - i, (255, 255, 255, 255))
    rect(d, sx - 1, sy - 1, sx + 1, sy + 1, fill=(214, 72, 180, 255))

    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "CosmicAuroraBanner.png"))


def make_aurora_bounce_pad():
    w, h = 64, 28
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Upward glow chevrons floating right above pad
    for oy, col in [(1, (165, 255, 245, 230)), (5, (230, 125, 255, 230))]:
        for dx in (-10, 0, 10):
            cx = 32 + dx
            d.line([(cx - 4, oy + 4), (cx, oy), (cx + 4, oy + 4)], fill=col, width=2)
    # Base chassis
    base = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    bd = ImageDraw.Draw(base)
    rect(bd, 6, 20, 58, 26, fill=(42, 34, 92, 255))
    rect(bd, 8, 22, 56, 25, fill=(224, 174, 58, 255))
    rect(bd, 14, 15, 20, 21, fill=(138, 124, 206, 255))
    rect(bd, 44, 15, 50, 21, fill=(138, 124, 206, 255))
    # Luminous aurora energy cushion
    bd.rounded_rectangle([3, 10, 61, 18], radius=3, fill=(46, 242, 228, 255))
    rect(bd, 6, 11, 58, 13, fill=(214, 255, 252, 255))
    rect(bd, 6, 15, 58, 17, fill=(192, 82, 244, 255))
    for rx in range(10, 56, 8):
        rect(bd, rx, 12, rx + 2, 15, fill=(255, 255, 255, 255))
    base = add_outline(base)
    im.alpha_composite(base)
    im.save(os.path.join(OUT_DIR, "AuroraBouncePad.png"))


def make_starlight_phase_bridge():
    w, h = 64, 32
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Translucent crystalline indigo core
    rect(d, 0, 2, 63, 29, fill=(52, 76, 168, 215))
    rect(d, 0, 5, 63, 26, fill=(72, 158, 232, 195))
    # Luminous top starlight rail
    rect(d, 0, 0, 63, 3, fill=(142, 255, 245, 255))
    rect(d, 0, 0, 63, 1, fill=(240, 255, 255, 255))
    # Golden filigree bottom rail
    rect(d, 0, 28, 63, 31, fill=(240, 188, 72, 255))
    rect(d, 0, 30, 63, 31, fill=(164, 108, 28, 255))
    # Diagonal crystal shimmer & star diamonds
    for x in range(-20, 80, 16):
        for y in range(4, 28):
            xx = x + (28 - y) // 2
            if 0 <= xx < 64:
                px(d, xx, y, (170, 255, 250, 165))
                if xx + 1 < 64:
                    px(d, xx + 1, y, (220, 180, 255, 110))
    for cx in (16, 48):
        cy = 16
        d.polygon([(cx, cy - 6), (cx + 6, cy), (cx, cy + 6), (cx - 6, cy)], fill=(255, 224, 102, 255))
        d.polygon([(cx, cy - 3), (cx + 3, cy), (cx, cy + 3), (cx - 3, cy)], fill=(255, 255, 255, 255))
    im.save(os.path.join(OUT_DIR, "StarlightPhaseBridge.png"))


def make_comet_mace_orb():
    w, h = 44, 44
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx, cy = 22, 22
    # 8 sharp crystal star spikes
    for i in range(8):
        ang = i * math.pi / 4.0
        tx = cx + math.cos(ang) * 20
        ty = cy + math.sin(ang) * 20
        lx = cx + math.cos(ang + 0.35) * 10
        ly = cy + math.sin(ang + 0.35) * 10
        rx = cx + math.cos(ang - 0.35) * 10
        ry = cy + math.sin(ang - 0.35) * 10
        col = (255, 226, 106, 255) if i % 2 == 0 else (112, 248, 255, 255)
        d.polygon([(tx, ty), (lx, ly), (rx, ry)], fill=col)
    # Glowing core orb
    d.ellipse([cx - 11, cy - 11, cx + 11, cy + 11], fill=(168, 42, 188, 255))
    d.ellipse([cx - 8, cy - 8, cx + 8, cy + 8], fill=(248, 86, 178, 255))
    d.ellipse([cx - 5, cy - 5, cx + 5, cy + 5], fill=(255, 232, 148, 255))
    rect(d, cx - 3, cy - 4, cx - 1, cy - 2, fill=(255, 255, 255, 255))
    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "CometMaceOrb.png"))


def make_comet_chain_link():
    w, h = 12, 12
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([1, 1, 10, 10], fill=(214, 152, 255, 255), outline=(30, 18, 60, 255))
    d.ellipse([3, 3, 8, 8], fill=(120, 248, 255, 255))
    px(d, 4, 4, (255, 255, 255, 255))
    im.save(os.path.join(OUT_DIR, "CometChainLink.png"))


def make_aurora_sentinel_boss():
    """Grand Finale Boss: Astral Knyaz — crowned cosmic guardian with aurora wings."""
    w, h = 96, 84
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    cx = 48

    # Sweeping iridescent Aurora energy wings
    left_wing = [(42, 36), (14, 12), (4, 28), (18, 42), (6, 54), (24, 60), (38, 52)]
    right_wing = [(w - x, y) for x, y in left_wing]
    d.polygon(left_wing, fill=(42, 232, 214, 240))
    d.polygon(right_wing, fill=(42, 232, 214, 240))
    # Violet-magenta wing tips
    d.polygon([(14, 12), (4, 28), (20, 32)], fill=(196, 78, 248, 255))
    d.polygon([(w - 14, 12), (w - 4, 28), (w - 20, 32)], fill=(196, 78, 248, 255))
    d.polygon([(6, 54), (24, 60), (22, 46)], fill=(196, 78, 248, 255))
    d.polygon([(w - 6, 54), (w - 24, 60), (w - 22, 46)], fill=(196, 78, 248, 255))
    # Wing gold veins
    d.line([(40, 38), (14, 18)], fill=(255, 224, 112, 255), width=2)
    d.line([(56, 38), (82, 18)], fill=(255, 224, 112, 255), width=2)

    # Armored celestial body / cloak
    d.polygon([(34, 30), (62, 30), (68, 56), (48, 76), (28, 56)], fill=(38, 30, 88, 255))
    d.polygon([(37, 34), (59, 34), (62, 54), (48, 69), (34, 54)], fill=(66, 48, 146, 255))
    # Glowing chest Pysanka solar core (weak visual focal point)
    d.polygon([(48, 38), (58, 48), (48, 58), (38, 48)], fill=(248, 198, 66, 255))
    d.polygon([(48, 42), (54, 48), (48, 54), (42, 48)], fill=(255, 92, 188, 255))
    rect(d, 46, 46, 50, 50, fill=(255, 255, 232, 255))

    # Helmeted visage
    d.rounded_rectangle([35, 16, 61, 36], radius=6, fill=(28, 22, 66, 255))
    # Blazing aurora eyes
    rect(d, 39, 24, 45, 28, fill=(96, 255, 245, 255))
    rect(d, 51, 24, 57, 28, fill=(96, 255, 245, 255))
    rect(d, 41, 25, 43, 27, fill=(255, 255, 255, 255))
    rect(d, 53, 25, 55, 27, fill=(255, 255, 255, 255))

    # Prominent Golden Halo-Crown (signals stomp target on top!)
    d.polygon([(32, 18), (30, 6), (40, 12), (48, 2), (56, 12), (66, 6), (64, 18)], fill=(250, 206, 72, 255))
    rect(d, 33, 15, 63, 18, fill=(255, 244, 166, 255))
    rect(d, 46, 4, 50, 8, fill=(255, 92, 188, 255))

    # Floating lower tail sparks
    for tx, ty, c in [(48, 78, (108, 255, 240, 255)), (40, 72, (240, 118, 255, 220)), (56, 72, (240, 118, 255, 220))]:
        rect(d, tx - 2, ty - 2, tx + 2, ty + 2, fill=c)

    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "AuroraSentinelBoss.png"))


def make_aurora_boss_orb():
    w, h = 24, 24
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    d.ellipse([2, 2, 21, 21], fill=(224, 62, 198, 255))
    d.ellipse([5, 5, 18, 18], fill=(255, 178, 74, 255))
    d.ellipse([8, 8, 15, 15], fill=(255, 255, 232, 255))
    im = add_outline(im, (48, 12, 64, 255))
    im.save(os.path.join(OUT_DIR, "AuroraBossOrb.png"))


def make_cosmic_pancake():
    w, h = 44, 40
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Plate
    d.ellipse([3, 27, 41, 37], fill=(166, 224, 255, 255))
    d.ellipse([6, 28, 38, 35], fill=(235, 248, 255, 255))
    # 3 golden pancakes
    for py in (22, 16, 10):
        d.ellipse([8, py, 36, py + 10], fill=(198, 122, 34, 255))
        d.ellipse([9, py, 35, py + 7], fill=(248, 196, 86, 255))
    # Maple syrup drizzle
    d.ellipse([11, 10, 33, 16], fill=(138, 62, 18, 255))
    rect(d, 15, 14, 17, 23, fill=(138, 62, 18, 255))
    rect(d, 27, 14, 29, 21, fill=(138, 62, 18, 255))
    # Crispy bacon strips
    for bx in (13, 22):
        rect(d, bx, 6, bx + 9, 11, fill=(196, 52, 66, 255))
        rect(d, bx + 1, 7, bx + 8, 8, fill=(252, 206, 186, 255))
    # Stardust sparkles
    for sx, sy in [(6, 10), (38, 8), (39, 20)]:
        rect(d, sx - 1, sy, sx + 1, sy, fill=(140, 255, 245, 255))
        rect(d, sx, sy - 1, sx, sy + 1, fill=(255, 255, 255, 255))
    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "CosmicBaconPancake.png"))


def make_cosmic_secret_tome():
    w, h = 36, 36
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Book body angled slightly
    d.rounded_rectangle([6, 4, 30, 32], radius=2, fill=(76, 36, 156, 255))
    rect(d, 6, 4, 10, 32, fill=(46, 20, 102, 255))
    # Gold page edges
    rect(d, 28, 7, 30, 29, fill=(252, 242, 208, 255))
    # Gold corner clasps
    for cx0, cy0 in [(6, 4), (25, 4), (6, 27), (25, 27)]:
        rect(d, cx0, cy0, cx0 + 4, cy0 + 4, fill=(250, 202, 72, 255))
    # Glowing aurora star emblem on cover
    sx, sy = 19, 18
    rect(d, sx - 5, sy, sx + 5, sy, fill=(98, 252, 244, 255))
    rect(d, sx, sy - 5, sx, sy + 5, fill=(98, 252, 244, 255))
    d.polygon([(sx, sy - 4), (sx + 4, sy), (sx, sy + 4), (sx - 4, sy)], fill=(255, 218, 92, 255))
    rect(d, sx - 1, sy - 1, sx + 1, sy + 1, fill=(255, 255, 255, 255))
    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "CosmicSecretTome.png"))


def make_cosmic_waving_snail():
    w, h = 48, 42
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    # Soft snail body
    d.rounded_rectangle([8, 26, 40, 36], radius=4, fill=(214, 178, 255, 255))
    # Head + waving eyestalks
    d.ellipse([30, 18, 42, 31], fill=(214, 178, 255, 255))
    d.line([(36, 19), (34, 8)], fill=(214, 178, 255, 255), width=2)
    d.line([(40, 20), (43, 10)], fill=(214, 178, 255, 255), width=2)
    rect(d, 32, 6, 36, 10, fill=(255, 255, 255, 255))
    px(d, 35, 8, (22, 16, 48, 255))
    rect(d, 41, 8, 45, 12, fill=(255, 255, 255, 255))
    px(d, 44, 10, (22, 16, 48, 255))
    # Friendly waving tail/arm!
    d.line([(10, 26), (5, 18)], fill=(120, 250, 240, 255), width=2)
    px(d, 5, 17, (255, 240, 130, 255))
    # Galaxy cosmic shell
    d.ellipse([10, 8, 33, 30], fill=(74, 48, 172, 255))
    d.ellipse([13, 11, 30, 27], fill=(120, 74, 224, 255))
    d.arc([15, 13, 28, 25], start=0, end=290, fill=(252, 208, 78, 255), width=2)
    d.ellipse([19, 17, 24, 22], fill=(96, 250, 242, 255))
    px(d, 16, 14, (255, 255, 255, 255))
    px(d, 27, 21, (255, 255, 255, 255))
    im = add_outline(im)
    im.save(os.path.join(OUT_DIR, "CosmicWavingSnail.png"))


def make_aurora_curtain():
    w, h = 256, 128
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    pxs = im.load()
    for x in range(w):
        t = (x / w) * 2.0 * math.pi
        ridge1 = 48 + math.sin(t * 2.0) * 18 + math.cos(t * 3.0 + 0.7) * 8
        ridge2 = 66 + math.sin(t * 1.0 + 1.4) * 16 + math.sin(t * 4.0) * 6
        for y in range(h):
            r, g, b, a = 0, 0, 0, 0
            # Primary emerald-cyan curtain rising upward from ridge1
            d1 = ridge1 - y
            if -6 < d1 < 44:
                fall = max(0.0, 1.0 - abs(d1 - 6.0) / 38.0) if d1 >= 0 else max(0.0, 1.0 + d1 / 6.0)
                shimmer = 0.65 + 0.35 * math.sin(x * 0.22 + math.sin(t) * 2.0)
                aa = int(fall * shimmer * 138)
                rr = int(38 + (165 - 38) * max(0.0, d1 / 44.0))
                gg = int(238 - (140) * max(0.0, d1 / 44.0))
                bb = int(196 + (54) * max(0.0, d1 / 44.0))
                r, g, b, a = rr, gg, bb, aa
            # Secondary violet-magenta ribbon
            d2 = ridge2 - y
            if -5 < d2 < 36:
                fall2 = max(0.0, 1.0 - abs(d2 - 5.0) / 31.0) if d2 >= 0 else max(0.0, 1.0 + d2 / 5.0)
                shimmer2 = 0.6 + 0.4 * math.cos(x * 0.17 + 1.1)
                aa2 = int(fall2 * shimmer2 * 108)
                if aa2 > a:
                    r, g, b, a = 188, 76, 244, aa2
            if a > 2:
                pxs[x, y] = (r, g, b, min(165, a))
    im.save(os.path.join(OUT_DIR, "AuroraCurtain.png"))


def make_cosmic_starfield():
    w, h = 256, 256
    rng = random.Random(8082026)
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    palette = [
        (255, 255, 255, 240),
        (178, 242, 255, 225),
        (228, 198, 255, 215),
        (255, 232, 152, 230),
        (132, 255, 224, 195),
    ]
    for _ in range(130):
        x = rng.randint(2, w - 3)
        y = rng.randint(2, h - 3)
        col = rng.choice(palette)
        r = rng.random()
        if r < 0.70:
            px(d, x, y, col)
        elif r < 0.90:
            rect(d, x, y, x + 1, y + 1, fill=col)
        else:
            # 4-point pixel sparkle star
            rect(d, x - 2, y, x + 2, y, fill=(col[0], col[1], col[2], 190))
            rect(d, x, y - 2, x, y + 2, fill=(col[0], col[1], col[2], 190))
            px(d, x, y, (255, 255, 255, 255))
    im.save(os.path.join(OUT_DIR, "CosmicStarfield.png"))


def make_aurora_gate_barrier():
    w, h = 32, 128
    im = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    d = ImageDraw.Draw(im)
    rect(d, 8, 0, 23, 127, fill=(182, 58, 228, 175))
    rect(d, 12, 0, 19, 127, fill=(116, 252, 244, 235))
    rect(d, 15, 0, 16, 127, fill=(255, 255, 255, 255))
    for y in range(8, 124, 20):
        d.polygon([(16, y - 6), (26, y), (16, y + 6), (6, y)], fill=(255, 214, 92, 240))
        d.polygon([(16, y - 3), (22, y), (16, y + 3), (10, y)], fill=(255, 255, 255, 255))
    im.save(os.path.join(OUT_DIR, "AuroraGateBarrier.png"))


if __name__ == "__main__":
    make_cosmic_pysanka_altar()
    make_inuksuk_constellation()
    make_final_hero_crown()
    make_cosmic_aurora_banner()
    make_aurora_bounce_pad()
    make_starlight_phase_bridge()
    make_comet_mace_orb()
    make_comet_chain_link()
    make_aurora_sentinel_boss()
    make_aurora_boss_orb()
    make_cosmic_pancake()
    make_cosmic_secret_tome()
    make_cosmic_waving_snail()
    make_aurora_curtain()
    make_cosmic_starfield()
    make_aurora_gate_barrier()
    print(f"Generated 16 sprites in {OUT_DIR}")

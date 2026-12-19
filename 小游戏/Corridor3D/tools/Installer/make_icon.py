# -*- coding: utf-8 -*-
"""生成安装程序 / 卸载程序 / 快捷方式共用的应用图标 tools/Installer/app.ico。

纯 Pillow 绘制（只在重新生成图标时需要 Pillow：pip install pillow）：
深红渐变圆角方块 + 金色描边 + 金色兽爪印（贴合《猛兽派对》的动物主题）。
用法：python tools/Installer/make_icon.py
产物：tools/Installer/app.ico（含 16/24/32/48/64/128/256 多尺寸）
"""
import os
from PIL import Image, ImageDraw, ImageFilter

HERE = os.path.dirname(os.path.abspath(__file__))
OUT_ICO = os.path.join(HERE, "app.ico")
PREVIEW_PNG = os.path.join(os.path.dirname(os.path.dirname(HERE)), "Temp", "app_icon_preview.png")
S = 1024  # 以 1024 超采样绘制


def vertical_gradient(size, top, bottom):
    w, h = size
    img = Image.new("RGB", (1, h))
    px = img.load()
    for y in range(h):
        t = y / max(1, h - 1)
        px[0, y] = tuple(int(top[i] + (bottom[i] - top[i]) * t) for i in range(3))
    return img.resize((w, h))


def main():
    # 背景：圆角方块 + 竖向渐变
    canvas = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    radius = int(S * 0.21)
    mask = Image.new("L", (S, S), 0)
    ImageDraw.Draw(mask).rounded_rectangle([0, 0, S - 1, S - 1], radius=radius, fill=255)
    bg = vertical_gradient((S, S), (168, 26, 36), (74, 10, 18)).convert("RGBA")
    canvas.paste(bg, (0, 0), mask)

    # 顶部柔光（高斯模糊消除硬边）
    glow = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(glow).ellipse([-int(S * 0.25), -int(S * 0.75), int(S * 1.25), int(S * 0.50)],
                                 fill=(255, 150, 120, 70))
    glow = glow.filter(ImageFilter.GaussianBlur(int(S * 0.09)))
    glow.putalpha(Image.composite(glow.split()[3], Image.new("L", (S, S), 0), mask))
    canvas = Image.alpha_composite(canvas, glow)

    # 金色内描边
    ring = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    inset = int(S * 0.055)
    ImageDraw.Draw(ring).rounded_rectangle([inset, inset, S - 1 - inset, S - 1 - inset],
                                           radius=int(radius * 0.82), outline=(240, 196, 90, 235),
                                           width=int(S * 0.018))
    canvas = Image.alpha_composite(canvas, ring)

    # 兽爪印（金色渐变 + 阴影）
    paw_mask = Image.new("L", (S, S), 0)
    d = ImageDraw.Draw(paw_mask)

    def ellipse(cx, cy, rx, ry, angle=0.0):
        """在独立图层画旋转椭圆，再合并进 paw_mask。"""
        layer = Image.new("L", (S, S), 0)
        ld = ImageDraw.Draw(layer)
        ld.ellipse([cx - rx, cy - ry, cx + rx, cy + ry], fill=255)
        if angle:
            layer = layer.rotate(angle, center=(cx, cy), resample=Image.BICUBIC)
        paw_mask.paste(255, (0, 0), layer)

    # 4 个脚趾（外侧两个略大、呈弧形排列）
    ellipse(S * 0.275, S * 0.405, S * 0.088, S * 0.118, angle=24)
    ellipse(S * 0.415, S * 0.300, S * 0.092, S * 0.128, angle=8)
    ellipse(S * 0.585, S * 0.300, S * 0.092, S * 0.128, angle=-8)
    ellipse(S * 0.725, S * 0.405, S * 0.088, S * 0.118, angle=-24)
    # 掌垫：宽椭圆 + 底部略收的圆润轮廓
    ellipse(S * 0.50, S * 0.640, S * 0.225, S * 0.170)
    ellipse(S * 0.50, S * 0.585, S * 0.150, S * 0.120)

    # 阴影
    shadow = paw_mask.filter(ImageFilter.GaussianBlur(int(S * 0.014)))
    shadow_layer = Image.new("RGBA", (S, S), (30, 2, 6, 0))
    shadow_layer.putalpha(shadow.point(lambda v: int(v * 0.55)))
    shifted = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    shifted.paste(shadow_layer, (0, int(S * 0.016)))
    canvas = Image.alpha_composite(canvas, shifted)

    # 金色渐变爪印
    gold = vertical_gradient((S, S), (255, 232, 160), (218, 158, 56)).convert("RGBA")
    canvas.paste(gold, (0, 0), paw_mask)

    # 高光小点（左上）
    shine = Image.new("RGBA", (S, S), (0, 0, 0, 0))
    ImageDraw.Draw(shine).ellipse([int(S * 0.33), int(S * 0.27), int(S * 0.39), int(S * 0.31)],
                                  fill=(255, 255, 255, 90))
    canvas = Image.alpha_composite(canvas, shine)

    os.makedirs(os.path.dirname(PREVIEW_PNG), exist_ok=True)
    canvas.resize((512, 512), Image.LANCZOS).save(PREVIEW_PNG, "PNG")
    sizes = [(256, 256), (128, 128), (64, 64), (48, 48), (32, 32), (24, 24), (16, 16)]
    canvas.save(OUT_ICO, format="ICO", sizes=sizes)
    print("app.ico: %s (%d bytes)" % (OUT_ICO, os.path.getsize(OUT_ICO)))
    print("preview: %s" % PREVIEW_PNG)


if __name__ == "__main__":
    main()

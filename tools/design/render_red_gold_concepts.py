from pathlib import Path
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageColor


W, H = 2560, 1440
SW, SH = 360, 780
GAP = 28
LEFT = (W - (SW * 6 + GAP * 5)) // 2
TOP = 250
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / "docs/design/concepts"
OUT.mkdir(parents=True, exist_ok=True)

REGULAR = r"C:\Windows\Fonts\msyh.ttc"
BOLD = r"C:\Windows\Fonts\msyhbd.ttc"


def font(size, bold=False):
    return ImageFont.truetype(BOLD if bold else REGULAR, size)


def txt(draw, xy, value, size=14, color="#2B1712", bold=False, anchor=None):
    draw.text(xy, value, font=font(size, bold), fill=color, anchor=anchor)


def rr(draw, box, radius, fill, outline=None, width=1):
    draw.rounded_rectangle(box, radius=radius, fill=fill, outline=outline, width=width)


def line(draw, xy, fill, width=1):
    draw.line(xy, fill=fill, width=width)


def lerp_color(a, b, t):
    ar, ag, ab = ImageColor.getrgb(a)
    br, bg, bb = ImageColor.getrgb(b)
    return (int(ar + (br - ar) * t), int(ag + (bg - ag) * t), int(ab + (bb - ab) * t), 255)


def gradient_box(base, box, c1, c2, radius=0, horizontal=False, outline=None, width=1):
    x1, y1, x2, y2 = map(int, box)
    w, h = max(1, x2 - x1), max(1, y2 - y1)
    layer = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    ld = ImageDraw.Draw(layer)
    total = w if horizontal else h
    for i in range(total):
        c = lerp_color(c1, c2, i / max(1, total - 1))
        if horizontal:
            ld.line((i, 0, i, h), fill=c)
        else:
            ld.line((0, i, w, i), fill=c)
    mask = Image.new("L", (w, h), 0)
    md = ImageDraw.Draw(mask)
    md.rounded_rectangle((0, 0, w - 1, h - 1), radius=radius, fill=255)
    base.paste(layer, (x1, y1), mask)
    if outline:
        ImageDraw.Draw(base).rounded_rectangle(box, radius=radius, outline=outline, width=width)


def shadow(base, box, radius=20, alpha=40, blur=12):
    layer = Image.new("RGBA", base.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    x1, y1, x2, y2 = box
    d.rounded_rectangle((x1 + 4, y1 + 8, x2 + 4, y2 + 8), radius=radius, fill=(69, 28, 15, alpha))
    base.alpha_composite(layer.filter(ImageFilter.GaussianBlur(blur)))


def coin(draw, x, y, r, p, alpha=255):
    gold = ImageColor.getrgb(p["gold2"]) + (alpha,)
    dark = ImageColor.getrgb(p["gold3"]) + (alpha,)
    draw.ellipse((x - r, y - r, x + r, y + r), fill=gold, outline=dark, width=max(1, r // 5))
    s = max(3, r // 3)
    draw.rectangle((x - s, y - s, x + s, y + s), fill=p["red_dark"], outline=dark, width=1)


def ingot(draw, x, y, scale, p, alpha=255):
    g1 = ImageColor.getrgb(p["gold1"]) + (alpha,)
    g2 = ImageColor.getrgb(p["gold2"]) + (alpha,)
    g3 = ImageColor.getrgb(p["gold3"]) + (alpha,)
    draw.ellipse((x - 28 * scale, y - 13 * scale, x + 28 * scale, y + 18 * scale), fill=g2, outline=g3, width=max(1, int(2 * scale)))
    draw.polygon([(x - 24 * scale, y), (x - 13 * scale, y + 22 * scale), (x + 13 * scale, y + 22 * scale), (x + 24 * scale, y)], fill=g1, outline=g3)
    draw.ellipse((x - 12 * scale, y - 10 * scale, x + 12 * scale, y + 7 * scale), fill="#FFF1A8", outline=g3)


def cloud(draw, x, y, scale, color, width=2):
    draw.arc((x, y, x + 38 * scale, y + 20 * scale), 180, 360, fill=color, width=width)
    draw.arc((x + 25 * scale, y - 9 * scale, x + 66 * scale, y + 20 * scale), 170, 350, fill=color, width=width)
    draw.arc((x + 54 * scale, y, x + 92 * scale, y + 20 * scale), 180, 360, fill=color, width=width)


def screen_base(base, x, y, p):
    shadow(base, (x, y, x + SW, y + SH), 24)
    d = ImageDraw.Draw(base)
    rr(d, (x, y, x + SW, y + SH), 24, p["page"], p["gold_line"], 2)
    return d


def status(draw, x, y, p, inverse=False):
    c = p["gold1"] if inverse else p["muted"]
    txt(draw, (x + 18, y + 19), "9:41", 10, c, True)
    for i, h in enumerate((3, 5, 7, 9)):
        draw.rectangle((x + 287 + i * 4, y + 24 - h, x + 289 + i * 4, y + 24), fill=c)
    draw.arc((x + 311, y + 15, x + 328, y + 29), 210, 330, fill=c, width=2)
    rr(draw, (x + 331, y + 13, x + 348, y + 26), 4, None, c, 1)


def search_icon(draw, x, y, c):
    draw.ellipse((x, y, x + 12, y + 12), outline=c, width=2)
    line(draw, (x + 10, y + 10, x + 17, y + 17), c, 2)


def chip(draw, x, y, label, p, active=False, w=None):
    if w is None:
        w = max(48, int(draw.textlength(label, font=font(11, active))) + 22)
    if active:
        gradient_box(draw._image, (x, y, x + w, y + 29), p["red"], p["red_dark"], 10, outline=p["gold2"], width=1)
        fg = p["gold1"]
    else:
        rr(draw, (x, y, x + w, y + 29), 10, p["chip"], p["gold_line"])
        fg = p["red_dark"]
    txt(draw, (x + w / 2, y + 14), label, 11, fg, active, "mm")
    return w


def bottom_nav(draw, x, y, p, active):
    top = y + SH - 62
    gradient_box(draw._image, (x + 1, top, x + SW - 1, y + SH - 1), p["red"], p["red_dark"], 0, horizontal=True)
    items = [("首", "首页"), ("分", "分类"), ("推", "推广"), ("我", "我的")]
    for i, (ico, label) in enumerate(items):
        cx = x + 46 + i * 89
        c = p["gold1"] if label == active else p["nav_muted"]
        if label == active:
            draw.ellipse((cx - 13, top + 5, cx + 13, top + 31), fill=p["red_light"], outline=p["gold2"])
        txt(draw, (cx, top + 19), ico, 12, c, True, "mm")
        txt(draw, (cx, top + 46), label, 10, c, label == active, "mm")


def top_title(draw, x, y, p, label, inverse=False):
    c = p["gold1"] if inverse else p["red_dark"]
    txt(draw, (x + 18, y + 55), "‹", 26, c, True, "mm")
    txt(draw, (x + SW / 2, y + 55), label, 17, c, True, "mm")


def screen_login(base, x, y, p, variant):
    d = screen_base(base, x, y, p)
    gradient_box(base, (x + 1, y + 1, x + SW - 1, y + SH - 1), p["pale1"], p["pale2"], 23)
    d = ImageDraw.Draw(base)
    status(d, x, y, p)
    for dx, dy, r in ((28, 78, 10), (330, 112, 13), (45, 690, 12), (315, 640, 9)):
        coin(d, x + dx, y + dy, r, p, 120)
    ingot(d, x + 74, y + 155, 0.75, p, 170)
    ingot(d, x + 292, y + 170, 0.62, p, 150)
    cloud(d, x + 10, y + 230, 0.8, p["gold2"], 2)
    cloud(d, x + 260, y + 260, 0.7, p["gold2"], 2)

    draw_medallion(d, x + SW / 2, y + 175, 58, p, "福" if variant != "market" else "财")
    txt(d, (x + SW / 2, y + 265), "全有料", 38, p["red_dark"], True, "mm")
    txt(d, (x + SW / 2, y + 302), "好内容 · 有价值 · 共分享", 12, p["gold3"], True, "mm")
    rr(d, (x + 30, y + 362, x + 330, y + 585), 18, (255, 255, 255, 220), p["gold2"], 2)
    txt(d, (x + SW / 2, y + 410), "欢迎来到全有料", 21, p["red_dark"], True, "mm")
    txt(d, (x + SW / 2, y + 449), "为了更好的服务", 13, p["body"], False, "mm")
    txt(d, (x + SW / 2, y + 474), "请授权用户信息", 13, p["body"], False, "mm")
    gradient_box(base, (x + 55, y + 515, x + 305, y + 565), p["red"], p["red_dark"], 12, horizontal=True, outline=p["gold1"], width=2)
    d = ImageDraw.Draw(base)
    coin(d, x + 82, y + 540, 9, p)
    txt(d, (x + 184, y + 540), "微信登录", 16, p["gold1"], True, "mm")
    txt(d, (x + SW / 2, y + 706), "返回", 12, p["muted"], False, "mm")


def draw_medallion(draw, cx, cy, r, p, glyph):
    draw.ellipse((cx - r, cy - r, cx + r, cy + r), fill=p["red"], outline=p["gold1"], width=5)
    draw.ellipse((cx - r + 10, cy - r + 10, cx + r - 10, cy + r - 10), outline=p["gold2"], width=2)
    txt(draw, (cx, cy - 2), glyph, int(r * 0.9), p["gold1"], True, "mm")


def article_card(base, x, y, p, title, category, price, hot=False, avatar=False):
    d = ImageDraw.Draw(base)
    rr(d, (x, y, x + 324, y + 104), 14, (255, 255, 255, 235), p["gold_line"], 1)
    if avatar:
        draw_medallion(d, x + 30, y + 33, 17, p, "料")
        tx = x + 58
    else:
        tx = x + 18
    rr(d, (tx, y + 13, tx + 45, y + 34), 7, p["gold_soft"], p["gold2"])
    txt(d, (tx + 22, y + 23), "预测", 10, p["red_dark"], True, "mm")
    if hot:
        txt(d, (x + 300, y + 23), "热", 10, p["red"], True, "mm")
    txt(d, (tx, y + 46), title, 14, p["text"], True)
    txt(d, (tx, y + 73), f"{category} · 今日更新", 10, p["muted"])
    txt(d, (x + 304, y + 80), price, 16, p["gold3"], True, "ra")


def screen_home(base, x, y, p, variant):
    d = screen_base(base, x, y, p)
    gradient_box(base, (x + 1, y + 1, x + SW - 1, y + 190), p["red"], p["red_dark"], 23)
    d = ImageDraw.Draw(base)
    d.rectangle((x + 1, y + 165, x + SW - 1, y + 190), fill=p["red_dark"])
    status(d, x, y, p, True)
    txt(d, (x + 20, y + 58), "全有料", 25, p["gold1"], True)
    txt(d, (x + 20, y + 87), "今日好料，尽在掌握", 11, p["nav_muted"])
    ingot(d, x + 305, y + 66, 0.62, p)
    coin(d, x + 335, y + 93, 9, p)
    rr(d, (x + 18, y + 112, x + 342, y + 151), 12, (255, 248, 228, 240), p["gold1"], 2)
    search_icon(d, x + 31, y + 122, p["gold3"])
    txt(d, (x + 61, y + 132), "搜索预测文章或作者", 11, p["muted"], False, "lm")
    if variant == "festival":
        txt(d, (x + 20, y + 174), "今日推荐：好料已更新", 11, p["gold1"], True)
    elif variant == "elegant":
        txt(d, (x + 20, y + 174), "精选内容 · 严选分析", 11, p["gold1"], True)
    else:
        txt(d, (x + 20, y + 174), "跟着优质作者看好料", 11, p["gold1"], True)

    d.rectangle((x + 1, y + 190, x + SW - 1, y + SH - 62), fill=p["page"])
    chips = ["全部", "福彩3D", "快乐8", "排列3"]
    cx = x + 18
    for i, label in enumerate(chips):
        w = chip(d, cx, y + 207, label, p, i == 0, 60 if i == 0 else 78)
        cx += w + 7
    txt(d, (x + 20, y + 256), "热门好料", 16, p["red_dark"], True)
    txt(d, (x + 336, y + 258), "全部  ›", 10, p["gold3"], False, "ra")
    article_card(base, x + 18, y + 286, p, "福彩3D第20260814期精选", "福彩3D", "¥88", True, variant == "market")
    article_card(base, x + 18, y + 402, p, "快乐8趋势与区间分析", "快乐8", "¥68", False, variant == "market")
    article_card(base, x + 18, y + 518, p, "排列3历史战绩复盘", "排列3", "¥38", False, variant == "market")
    bottom_nav(d, x, y, p, "首页")


def mini_table(draw, x, y, p):
    rr(draw, (x, y, x + 322, y + 102), 10, p["glass"], p["gold_line"])
    txt(draw, (x + 14, y + 17), "历史战绩", 12, p["red_dark"], True)
    line(draw, (x + 12, y + 39, x + 310, y + 39), p["gold_line"])
    headers = ["期次", "推荐", "结果"]
    vals = [("0813", "1 6 8", "命中"), ("0812", "2 4 9", "命中")]
    for i, h in enumerate(headers):
        txt(draw, (x + 50 + i * 102, y + 52), h, 9, p["muted"], False, "mm")
    for row, values in enumerate(vals):
        for col, value in enumerate(values):
            txt(draw, (x + 50 + col * 102, y + 72 + row * 19), value, 10, p["gold3"] if col > 0 else p["text"], col > 0, "mm")


def screen_detail(base, x, y, p, variant):
    d = screen_base(base, x, y, p)
    gradient_box(base, (x + 1, y + 1, x + SW - 1, y + 82), p["red"], p["red_dark"], 23)
    d = ImageDraw.Draw(base)
    d.rectangle((x + 1, y + 60, x + SW - 1, y + 82), fill=p["red_dark"])
    status(d, x, y, p, True)
    top_title(d, x, y, p, "文章详情", True)
    txt(d, (x + 18, y + 104), "福彩3D第20260814期", 18, p["red_dark"], True)
    txt(d, (x + 18, y + 132), "精选预测与历史战绩", 18, p["red_dark"], True)
    draw_medallion(d, x + 39, y + 180, 21, p, "料")
    txt(d, (x + 72, y + 169), "全有料研究室", 12, p["red_dark"], True)
    txt(d, (x + 72, y + 190), "今日 18:30 更新", 10, p["muted"])
    rr(d, (x + 271, y + 163, x + 336, y + 193), 10, p["glass"], p["gold2"])
    txt(d, (x + 303, y + 178), "关注", 11, p["gold3"], True, "mm")
    line(d, (x + 18, y + 216, x + 342, y + 216), p["gold_line"])
    txt(d, (x + 18, y + 240), "免费预览", 13, p["red_dark"], True)
    txt(d, (x + 18, y + 269), "本期关注中段结构，近期形态呈现", 11, p["body"])
    txt(d, (x + 18, y + 292), "稳定变化，建议结合历史战绩阅读。", 11, p["body"])
    mini_table(d, x + 18, y + 323, p)

    # Payment selection modal is shown in-place for the review board.
    overlay = Image.new("RGBA", base.size, (0, 0, 0, 0))
    od = ImageDraw.Draw(overlay)
    od.rectangle((x + 1, y + 430, x + SW - 1, y + SH - 1), fill=(72, 18, 10, 58))
    base.alpha_composite(overlay)
    shadow(base, (x + 15, y + 447, x + 345, y + 747), 18, 55, 9)
    d = ImageDraw.Draw(base)
    rr(d, (x + 15, y + 447, x + 345, y + 747), 18, (255, 253, 246, 248), p["gold2"], 3)
    ingot(d, x + 180, y + 474, 0.45, p)
    txt(d, (x + 180, y + 510), "支付解锁", 19, p["gold3"], True, "mm")
    txt(d, (x + 180, y + 541), "支付 ¥88 解锁完整内容", 14, p["red_dark"], True, "mm")
    pay_row(d, x + 35, y + 564, p, "余", "余额支付", "余额不足", False)
    pay_row(d, x + 35, y + 614, p, "微", "微信支付", "", True, green=True)
    pay_row(d, x + 35, y + 664, p, "支", "支付宝", "", False, blue=True)
    gradient_box(base, (x + 210, y + 706, x + 325, y + 736), p["red"], p["red_dark"], 9, horizontal=True, outline=p["gold1"])
    d = ImageDraw.Draw(base)
    txt(d, (x + 267, y + 721), "立即支付", 12, p["gold1"], True, "mm")
    txt(d, (x + 37, y + 721), "余额不足  去充值", 10, p["red"], True, "lm")


def pay_row(draw, x, y, p, ico, label, note, selected, green=False, blue=False):
    rr(draw, (x, y, x + 290, y + 42), 10, p["glass"], p["gold2"] if selected else p["gold_line"], 2 if selected else 1)
    ic = "#14A86B" if green else "#2774C9" if blue else p["gold2"]
    draw.ellipse((x + 10, y + 8, x + 36, y + 34), fill=ic)
    txt(draw, (x + 23, y + 21), ico, 11, "#FFFFFF", True, "mm")
    txt(draw, (x + 48, y + 21), label, 11, p["text"], True, "lm")
    if note:
        txt(draw, (x + 272, y + 21), note, 9, p["red"], False, "ra")
    draw.ellipse((x + 264, y + 14, x + 278, y + 28), outline=p["gold2"], width=2)
    if selected:
        draw.ellipse((x + 268, y + 18, x + 274, y + 24), fill=p["red"])


def screen_recharge(base, x, y, p, variant):
    d = screen_base(base, x, y, p)
    gradient_box(base, (x + 1, y + 1, x + SW - 1, y + 192), p["pale1"], p["gold_soft"], 23)
    d = ImageDraw.Draw(base)
    status(d, x, y, p)
    top_title(d, x, y, p, "余额充值")
    ingot(d, x + 295, y + 112, 1.05, p, 85)
    coin(d, x + 313, y + 155, 17, p, 80)
    txt(d, (x + 22, y + 102), "当前余额", 11, p["muted"])
    txt(d, (x + 22, y + 146), "¥", 24, p["gold3"], True)
    txt(d, (x + 52, y + 147), "86.50", 34, p["red_dark"], True)
    txt(d, (x + 22, y + 216), "选择充值金额", 15, p["red_dark"], True)
    amounts = ["¥68", "¥128", "¥198", "¥398", "¥688", "¥998"]
    for i, amt in enumerate(amounts):
        bx = x + 18 + (i % 3) * 110
        by = y + 249 + (i // 3) * 68
        selected = i == 1
        if selected:
            gradient_box(base, (bx, by, bx + 102, by + 54), p["red"], p["red_dark"], 10, horizontal=True, outline=p["gold1"], width=2)
        else:
            rr(d, (bx, by, bx + 102, by + 54), 10, p["glass"], p["gold2"])
        txt(d, (bx + 51, by + 27), amt, 16, p["gold1"] if selected else p["red_dark"], True, "mm")
    txt(d, (x + 18, y + 403), "自定义金额", 12, p["red_dark"], True)
    rr(d, (x + 18, y + 430, x + 342, y + 474), 10, p["glass"], p["red"])
    txt(d, (x + 35, y + 452), "¥  请输入充值金额", 11, p["muted"], False, "lm")
    txt(d, (x + 18, y + 502), "支付方式", 12, p["red_dark"], True)
    pay_tile(d, x + 18, y + 529, p, "微", "微信支付", True, "#14A86B")
    pay_tile(d, x + 187, y + 529, p, "支", "支付宝", False, "#2774C9")
    gradient_box(base, (x + 18, y + 642, x + 342, y + 696), p["red"], p["red_dark"], 12, horizontal=True, outline=p["gold1"], width=2)
    d = ImageDraw.Draw(base)
    ingot(d, x + 58, y + 665, 0.35, p)
    txt(d, (x + 192, y + 669), "立即充值", 15, p["gold1"], True, "mm")
    txt(d, (x + SW / 2, y + 725), "充值金额仅用于平台内容消费", 9, p["muted"], False, "mm")


def pay_tile(draw, x, y, p, ico, label, selected, color):
    rr(draw, (x, y, x + 155, y + 82), 12, p["glass"], p["gold2"] if selected else p["gold_line"], 2 if selected else 1)
    draw.ellipse((x + 18, y + 19, x + 54, y + 55), fill=color)
    txt(draw, (x + 36, y + 37), ico, 13, "#FFFFFF", True, "mm")
    txt(draw, (x + 67, y + 38), label, 11, p["text"], True, "lm")
    if selected:
        rr(draw, (x + 57, y + 58, x + 100, y + 74), 5, p["gold_soft"])
        txt(draw, (x + 78, y + 66), "已选择", 8, p["red_dark"], True, "mm")


def menu(draw, x, y, p, glyph, label, value=""):
    draw.ellipse((x, y, x + 31, y + 31), fill=p["gold_soft"], outline=p["gold2"])
    txt(draw, (x + 15, y + 15), glyph, 11, p["red_dark"], True, "mm")
    txt(draw, (x + 45, y + 16), label, 12, p["red_dark"], True, "lm")
    if value:
        txt(draw, (x + 300, y + 16), value, 10, p["gold3"], False, "ra")
    txt(draw, (x + 322, y + 16), "›", 16, p["gold3"], True, "mm")
    line(draw, (x + 45, y + 41, x + 326, y + 41), p["gold_line"])


def screen_profile(base, x, y, p, variant):
    d = screen_base(base, x, y, p)
    gradient_box(base, (x + 1, y + 1, x + SW - 1, y + 250), p["red"], p["red_dark"], 23)
    d = ImageDraw.Draw(base)
    d.rectangle((x + 1, y + 220, x + SW - 1, y + 250), fill=p["red_dark"])
    status(d, x, y, p, True)
    cloud(d, x + 5, y + 80, 0.8, p["gold2"], 2)
    cloud(d, x + 245, y + 110, 0.75, p["gold2"], 2)
    draw_medallion(d, x + 180, y + 110, 43, p, "福")
    txt(d, (x + 180, y + 172), "微信用户_0826", 16, "#FFFFFF", True, "mm")
    txt(d, (x + 180, y + 196), "ID 108826", 10, p["nav_muted"], False, "mm")
    gradient_box(base, (x + 18, y + 218, x + 342, y + 315), p["gold1"], p["gold2"], 14, horizontal=True, outline=p["gold1"], width=2)
    d = ImageDraw.Draw(base)
    txt(d, (x + 36, y + 242), "可用余额", 10, p["red_dark"])
    txt(d, (x + 36, y + 280), "¥86.50", 25, p["red_dark"], True)
    rr(d, (x + 252, y + 249, x + 322, y + 287), 10, p["red"], p["gold1"])
    txt(d, (x + 287, y + 268), "充值", 12, p["gold1"], True, "mm")
    shortcuts = [("单", "我的订单"), ("购", "已购文章"), ("提", "提现")]
    for i, (glyph, label) in enumerate(shortcuts):
        cx = x + 65 + i * 115
        draw_medallion(d, cx, y + 358, 20, p, glyph)
        txt(d, (cx, y + 390), label, 10, p["red_dark"], True, "mm")
    rr(d, (x + 18, y + 420, x + 342, y + 486), 12, p["glass"], p["gold2"])
    ingot(d, x + 47, y + 447, 0.45, p)
    txt(d, (x + 80, y + 441), "推广中心", 13, p["red_dark"], True)
    txt(d, (x + 80, y + 465), "邀请好友赚佣金", 10, p["muted"])
    txt(d, (x + 320, y + 453), "进入 ›", 10, p["gold3"], True, "ra")
    menu(d, x + 18, y + 507, p, "财", "推广钱包", "¥28.60")
    menu(d, x + 18, y + 558, p, "邀", "我的邀请", "6 人")
    menu(d, x + 18, y + 609, p, "客", "在线客服")
    bottom_nav(d, x, y, p, "我的")


def screen_promo(base, x, y, p, variant):
    d = screen_base(base, x, y, p)
    gradient_box(base, (x + 1, y + 1, x + SW - 1, y + 226), p["red"], p["red_dark"], 23)
    d = ImageDraw.Draw(base)
    d.rectangle((x + 1, y + 200, x + SW - 1, y + 226), fill=p["red_dark"])
    status(d, x, y, p, True)
    txt(d, (x + 22, y + 62), "推广中心", 25, p["gold1"], True)
    txt(d, (x + 22, y + 94), "分享好料，收益看得见", 11, p["nav_muted"])
    ingot(d, x + 300, y + 72, 0.75, p)
    coin(d, x + 325, y + 110, 12, p)
    coin(d, x + 282, y + 124, 8, p)
    gradient_box(base, (x + 18, y + 144, x + 342, y + 264), p["gold1"], p["gold2"], 14, horizontal=True, outline=p["gold1"], width=2)
    d = ImageDraw.Draw(base)
    txt(d, (x + 38, y + 169), "累计收益（元）", 10, p["red_dark"])
    txt(d, (x + 38, y + 211), "1,268.60", 28, p["red_dark"], True)
    txt(d, (x + 320, y + 181), "可提现 ¥286.00", 9, p["red_dark"], True, "ra")
    rr(d, (x + 245, y + 205, x + 322, y + 239), 9, p["red"], p["gold1"])
    txt(d, (x + 283, y + 222), "去提现", 11, p["gold1"], True, "mm")
    txt(d, (x + 20, y + 292), "推广数据", 14, p["red_dark"], True)
    stats = [("6", "累计邀请"), ("3", "已消费"), ("2", "今日新增")]
    for i, (v, label) in enumerate(stats):
        cx = x + 66 + i * 114
        txt(d, (cx, y + 333), v, 20, p["gold3"], True, "mm")
        txt(d, (cx, y + 359), label, 9, p["muted"], False, "mm")
    gradient_box(base, (x + 18, y + 389, x + 342, y + 446), p["red"], p["red_dark"], 12, horizontal=True, outline=p["gold1"], width=2)
    d = ImageDraw.Draw(base)
    for angle_x in (38, 320):
        for off in (-10, 0, 10):
            line(d, (x + angle_x, y + 418, x + angle_x + off, y + 396), p["gold1"], 1)
    ingot(d, x + 72, y + 415, 0.32, p)
    txt(d, (x + 194, y + 418), "我要推广", 15, p["gold1"], True, "mm")
    txt(d, (x + 20, y + 478), "邀请记录", 14, p["red_dark"], True)
    invite_row(d, x + 20, y + 509, p, "王先生", "已消费", "今日 10:28")
    invite_row(d, x + 20, y + 566, p, "李女士", "已注册", "昨日 21:06")
    invite_row(d, x + 20, y + 623, p, "陈先生", "已消费", "08-12 18:43")
    bottom_nav(d, x, y, p, "推广")


def invite_row(draw, x, y, p, name, status_value, when):
    draw_medallion(draw, x + 18, y + 20, 16, p, name[0])
    txt(draw, (x + 48, y + 13), name, 11, p["text"], True)
    txt(draw, (x + 48, y + 33), when, 9, p["muted"])
    rr(draw, (x + 258, y + 9, x + 322, y + 32), 7, p["gold_soft"], p["gold2"])
    txt(draw, (x + 290, y + 20), status_value, 9, p["red_dark"], True, "mm")
    line(draw, (x + 48, y + 51, x + 322, y + 51), p["gold_line"])


PALETTES = {
    "festival": {
        "name": "方案 A · 满堂红", "desc": "高饱和中国红 + 明亮鎏金，财富装饰最鲜明，节庆氛围最强",
        "canvas1": "#FFF2C9", "canvas2": "#F2D990", "page": "#FFF8E6", "pale1": "#FFF4C8", "pale2": "#F7D983",
        "red": "#D21620", "red_dark": "#9D0712", "red_light": "#C51922", "gold1": "#FFE17A", "gold2": "#E8AF2E", "gold3": "#9A6204",
        "gold_line": "#E6BE65", "gold_soft": "#FFF0B5", "glass": "#FFFDF5", "chip": "#F7E8C7", "text": "#321610", "body": "#5B3428",
        "muted": "#8B7464", "nav_muted": "#E5BE6A"
    },
    "elegant": {
        "name": "方案 B · 鎏金雅韵", "desc": "深绛红 + 香槟金，减少装饰密度，突出内容阅读与高级质感",
        "canvas1": "#F7EEDD", "canvas2": "#EAD7AF", "page": "#FFFCF5", "pale1": "#FBF2DF", "pale2": "#EAD5A8",
        "red": "#8D1220", "red_dark": "#5D0811", "red_light": "#76111A", "gold1": "#F4D88A", "gold2": "#C99C43", "gold3": "#7D5820",
        "gold_line": "#D8BD7B", "gold_soft": "#F6E8C5", "glass": "#FFFDF8", "chip": "#F3EDE3", "text": "#2F211B", "body": "#5A493F",
        "muted": "#86766B", "nav_muted": "#CBB170"
    },
    "market": {
        "name": "方案 C · 好运市集", "desc": "活力红 + 暖金，作者与推广关系更突出，整体更亲切、更有社区感",
        "canvas1": "#FFF0D7", "canvas2": "#F4D49A", "page": "#FFF9EE", "pale1": "#FFF0C6", "pale2": "#F6C96E",
        "red": "#E33A2F", "red_dark": "#AF1718", "red_light": "#D9312B", "gold1": "#FFE58B", "gold2": "#F3B63B", "gold3": "#9B6200",
        "gold_line": "#E9BD65", "gold_soft": "#FFF0BD", "glass": "#FFFFFA", "chip": "#F8E8D2", "text": "#372019", "body": "#654135",
        "muted": "#8D7164", "nav_muted": "#F0C96F"
    }
}


def render(variant, filename):
    p = PALETTES[variant]
    base = Image.new("RGBA", (W, H), p["canvas1"])
    gradient_box(base, (0, 0, W, H), p["canvas1"], p["canvas2"], 0)
    d = ImageDraw.Draw(base)
    # Quiet coin pattern behind the artboards.
    for yy in range(80, H, 170):
        for xx in range(90 + (yy // 170 % 2) * 70, W, 210):
            coin(d, xx, yy, 14, p, 28)
    txt(d, (LEFT, 72), p["name"], 38, p["red_dark"], True)
    txt(d, (LEFT, 127), p["desc"], 17, p["gold3"])
    txt(d, (LEFT, 176), "登录 / 首页 / 文章详情与支付 / 充值 / 我的 / 推广中心", 14, p["red_dark"], True)
    for i, c in enumerate((p["red_dark"], p["red"], p["gold2"], p["gold1"], p["page"])):
        d.ellipse((W - 335 + i * 48, 112, W - 303 + i * 48, 144), fill=c, outline=p["gold_line"])
    funcs = (screen_login, screen_home, screen_detail, screen_recharge, screen_profile, screen_promo)
    for i, fn in enumerate(funcs):
        fn(base, LEFT + i * (SW + GAP), TOP, p, variant)
    txt(d, (W / 2, 1088), "全有料 · 小程序用户端视觉方向探索", 15, p["red_dark"], True, "mm")
    txt(d, (W / 2, 1122), "元宝、铜钱、祥云均采用低干扰装饰；正文与交易信息保持高对比度", 12, p["gold3"], False, "mm")
    base.convert("RGB").save(OUT / filename, quality=97)


render("festival", "v2-concept-a-festival.png")
render("elegant", "v2-concept-b-elegant.png")
render("market", "v2-concept-c-market.png")
for name in ("v2-concept-a-festival.png", "v2-concept-b-elegant.png", "v2-concept-c-market.png"):
    print((OUT / name).resolve())

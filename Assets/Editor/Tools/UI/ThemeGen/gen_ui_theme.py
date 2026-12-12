#!/usr/bin/env python3
"""UI 테마 아틀라스 생성기 — "어두운 석재 + 청동 + 버건디".

    python gen_ui_theme.py            # 아틀라스 PNG + C# 좌표표 갱신
    python gen_ui_theme.py --preview <out.png>   # 위에 더해 1080p 기준 스타일 시트 미리보기를 쓴다

산출물
  Assets/Art/Sprites/UI/Theme/ui_theme.png        — 모든 조각이 든 단일 아틀라스(텍셀 1칸 = 화면 2px)
  Assets/Script/UI/UIThemeAtlasData.cs            — 조각 좌표·9분할 여백 표(자동 생성, 직접 고치지 않는다)

조각을 바꾸려면 이 파일의 빌더 함수만 고친다. 나중에 아트가 같은 좌표·크기로 PNG를 직접 그려 교체해도 코드는 그대로다.
Unity 쪽 임포트 설정·Addressables 등록은 메뉴 Tools(new)/UI/테마 아틀라스 적용이 한다.
"""
import os
import sys
from PIL import Image, ImageDraw, ImageFont

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "..", ".."))  # Assets/Editor/Tools/UI/ThemeGen → 프로젝트 루트
ATLAS_PATH = os.path.join(ROOT, "Assets", "Art", "Sprites", "UI", "Theme", "ui_theme.png")
TABLE_PATH = os.path.join(ROOT, "Assets", "Script", "UI", "UIThemeAtlasData.cs")
FONT_PATH = os.path.join(ROOT, "Assets", "Resources", "Fonts", "LevelUp", "LevelUp-SemiBold.ttf")
FONT_BOLD_PATH = os.path.join(ROOT, "Assets", "Resources", "Fonts", "LevelUp", "LevelUp-Bold.ttf")


def hexc(s, a=255):
    s = s.lstrip("#")
    return (int(s[0:2], 16), int(s[2:4], 16), int(s[4:6], 16), a)


# ── 팔레트(UITheme.cs의 상수와 같은 값을 쓴다) ──
C = {
    "clear": (0, 0, 0, 0),
    "ink": hexc("0e0d12"),
    "s9": hexc("17151b"), "s8": hexc("201d26"), "s7": hexc("2b2731"), "s6": hexc("3a3541"), "s5": hexc("4a4452"),
    "b0": hexc("3d2d17"), "b1": hexc("5b4426"), "b2": hexc("8c6a35"), "b3": hexc("c49a52"), "b4": hexc("e6c27a"),
    "r0": hexc("2a0f17"), "r1": hexc("3a1620"), "r2": hexc("6b2535"), "r3": hexc("9a3a4c"), "r4": hexc("c05a6c"),
    "u1": hexc("1f3047"), "u2": hexc("2f4867"), "u3": hexc("40628c"), "u4": hexc("7fa3cf"),
    "st1": hexc("433738"), "st2": hexc("7c6c63"), "st3": hexc("a8a294"),
    "h6": hexc("3b2c33"), "h5": hexc("523b43"), "h7": hexc("2e2429"),
    "text": hexc("e8dcc0"), "dim": hexc("a89c84"), "off": hexc("6f6757"),
}


class Tile:
    """한 조각을 텍셀 단위로 그리는 작은 캔버스."""

    def __init__(self, w, h, border):
        self.w, self.h = w, h
        self.border = border  # (좌, 우, 상, 하)
        self.im = Image.new("RGBA", (w, h), C["clear"])

    def px(self, x, y, c):
        if 0 <= x < self.w and 0 <= y < self.h:
            self.im.putpixel((x, y), C[c] if isinstance(c, str) else c)

    def fill(self, x0, y0, x1, y1, c):  # x1,y1 포함
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1):
                self.px(x, y, c)

    def ring(self, i, tl, br=None, mid=None):
        """안쪽으로 i칸 들어온 1px 테두리. tl=위·왼쪽, br=아래·오른쪽(생략하면 같은 색)."""
        br = br or tl
        mid = mid or tl
        x0, y0, x1, y1 = i, i, self.w - 1 - i, self.h - 1 - i
        for x in range(x0, x1 + 1):
            self.px(x, y0, tl)
            self.px(x, y1, br)
        for y in range(y0, y1 + 1):
            self.px(x0, y, tl)
            self.px(x1, y, br)
        self.px(x1, y0, mid)
        self.px(x0, y1, mid)

    def chamfer(self):
        """바깥 네 모서리 한 칸을 비워 각을 죽인다."""
        for x, y in ((0, 0), (self.w - 1, 0), (0, self.h - 1), (self.w - 1, self.h - 1)):
            self.px(x, y, "clear")


# ── 조각 빌더 ──
def panel_main():
    t = Tile(24, 24, (6, 6, 6, 6))
    t.ring(0, "ink")
    t.ring(1, "st3", "st1", "st2")
    t.ring(2, "st2", "st1", "st2")
    t.ring(3, "b1")
    t.fill(4, 4, 19, 19, "s8")
    t.fill(4, 4, 19, 4, "s7")  # 안쪽 윗면 하이라이트
    t.chamfer()
    for (x, y) in ((2, 2), (19, 2), (2, 19), (19, 19)):  # 모서리 리벳
        t.px(x, y, "b4"); t.px(x + 1, y, "b3"); t.px(x, y + 1, "b3"); t.px(x + 1, y + 1, "b1")
    return t


def panel_inset():
    t = Tile(12, 12, (3, 3, 3, 3))
    t.ring(0, "ink", "s6")
    t.ring(1, "s9", "s8")
    t.fill(2, 2, 9, 9, hexc("121015"))
    t.chamfer()
    return t


def panel_header():
    t = Tile(24, 16, (6, 6, 6, 6))
    t.ring(0, "ink")
    t.ring(1, "b3", "b1", "b2")
    t.fill(2, 2, 21, 13, "r2")
    t.fill(2, 2, 21, 2, "r3")  # 윗줄 하이라이트
    t.fill(2, 3, 21, 3, "r3")
    t.fill(2, 11, 21, 12, "r1")
    t.fill(2, 13, 21, 13, "r0")
    t.chamfer()
    for (x, y) in ((2, 2), (21, 2), (2, 13), (21, 13)):
        t.px(x, y, "b3")
    return t


def panel_header_blue():
    t = panel_header()
    for y in range(2, 14):
        for x in range(2, 22):
            c = t.im.getpixel((x, y))
            m = {C["r2"]: "u2", C["r3"]: "u3", C["r1"]: "u1", C["r0"]: "u1", C["b3"]: "b3"}.get(c)
            if m and c != C["b3"]:
                t.px(x, y, m)
    return t


def tooltip():
    t = Tile(12, 12, (4, 4, 4, 4))
    t.ring(0, "ink")
    t.ring(1, "st2", "st1", "st2")
    t.fill(2, 2, 9, 9, "s9")
    t.chamfer()
    return t


def button(fill, outline_tl, outline_br, hi=None, lo=None, inner_tl=None):
    t = Tile(16, 16, (4, 4, 4, 4))
    t.ring(0, "ink")
    t.ring(1, outline_tl, outline_br, outline_br)
    t.fill(2, 2, 13, 13, fill)
    if hi:
        t.fill(2, 2, 13, 2, hi)  # 윗줄 하이라이트
        t.fill(2, 3, 2, 13, hi)
    if lo:
        t.fill(2, 13, 13, 13, lo)  # 아랫줄 그림자
        t.fill(13, 2, 13, 13, lo)
    t.chamfer()
    return t


def btn_normal():  return button("s7", "b2", "b0", hi="s6", lo="s8")
def btn_hover():   return button("h6", "b3", "b1", hi="h5", lo="h7")
def btn_pressed(): return button("s8", "b0", "b2", hi="s9", lo="s7")
def btn_disabled():return button("s8", "s6", "s6", hi=None, lo=None)
def btn_active():  return button("r2", "b4", "b2", hi="r3", lo="r1")
def btn_active_blue(): return button("u2", "b4", "b2", hi="u3", lo="u1")


def tab(active):
    t = Tile(16, 16, (4, 4, 4, 2))
    t.ring(0, "ink")
    if active:
        t.ring(1, "b3", "b2", "b2")
        t.fill(2, 2, 13, 13, "r2")
        t.fill(2, 2, 13, 2, "r3")
        t.fill(2, 14, 13, 15, "r2")  # 아래 열린 쪽은 내용과 이어진다
    else:
        t.ring(1, "b1", "b0", "b0")
        t.fill(2, 2, 13, 13, "s8")
        t.fill(2, 2, 13, 2, "s7")
        t.fill(0, 15, 15, 15, "b0")
    t.chamfer()
    return t


def row(kind):
    t = Tile(8, 8, (2, 2, 2, 2))
    if kind == "normal":
        t.fill(0, 7, 7, 7, hexc("2b2731", 150))
    elif kind == "hover":
        t.fill(0, 0, 7, 6, hexc("2b2731", 200))
        t.fill(0, 7, 7, 7, "s6")
    else:  # selected
        t.fill(0, 0, 7, 6, "r1")
        t.fill(0, 0, 7, 0, "r2")
        t.fill(0, 7, 7, 7, "b2")
        t.fill(0, 0, 1, 7, "b3")
    return t


def bar_track():
    t = Tile(8, 8, (2, 2, 2, 2))
    t.ring(0, "ink", "s6")
    t.fill(1, 1, 6, 6, "s9")
    t.fill(1, 1, 6, 1, hexc("0a090d"))
    t.chamfer()
    return t


def bar_fill(hi, mid, lo):
    t = Tile(8, 8, (2, 2, 2, 2))
    t.fill(0, 0, 7, 7, mid)
    t.fill(0, 0, 7, 1, hi)
    t.fill(0, 6, 7, 7, lo)
    t.px(0, 0, "clear"); t.px(7, 0, "clear"); t.px(0, 7, "clear"); t.px(7, 7, "clear")
    return t


def slot():
    t = Tile(16, 16, (4, 4, 4, 4))
    t.ring(0, "ink")
    t.ring(1, "st1", "st2", "st1")
    t.fill(2, 2, 13, 13, hexc("121015"))
    t.fill(2, 2, 13, 2, hexc("0a090d"))
    for (x, y) in ((1, 1), (14, 1), (1, 14), (14, 14)):
        t.px(x, y, "b2")
    t.chamfer()
    return t


def scroll_track():
    t = Tile(6, 6, (2, 2, 2, 2))
    t.ring(0, "ink")
    t.fill(1, 1, 4, 4, "s9")
    return t


def scroll_thumb():
    t = Tile(6, 6, (2, 2, 2, 2))
    t.ring(0, "ink")
    t.fill(1, 1, 4, 4, "b2")
    t.fill(1, 1, 4, 1, "b3")
    t.fill(1, 4, 4, 4, "b1")
    return t


def divider():
    t = Tile(24, 5, (8, 8, 0, 0))
    t.fill(0, 2, 23, 2, "b2")
    t.fill(0, 1, 23, 1, hexc("5b4426", 140))
    t.fill(0, 3, 23, 3, hexc("0e0d12", 200))
    for (cx) in (3, 20):  # 양 끝 마름모
        t.px(cx, 2, "b4"); t.px(cx - 1, 2, "b3"); t.px(cx + 1, 2, "b3"); t.px(cx, 1, "b3"); t.px(cx, 3, "b3")
    return t


# (열거형 이름, 스프라이트 빌더) — 순서가 곧 enum 값이다.
SLICES = [
    ("PanelMain", panel_main),
    ("PanelInset", panel_inset),
    ("PanelHeader", panel_header),
    ("PanelHeaderBlue", panel_header_blue),
    ("Tooltip", tooltip),
    ("BtnNormal", btn_normal),
    ("BtnHover", btn_hover),
    ("BtnPressed", btn_pressed),
    ("BtnDisabled", btn_disabled),
    ("BtnActive", btn_active),
    ("BtnActiveBlue", btn_active_blue),
    ("TabNormal", lambda: tab(False)),
    ("TabActive", lambda: tab(True)),
    ("RowNormal", lambda: row("normal")),
    ("RowHover", lambda: row("hover")),
    ("RowSelected", lambda: row("selected")),
    ("BarTrack", bar_track),
    ("BarFillRed", lambda: bar_fill("r3", "r2", "r1")),
    ("BarFillBlue", lambda: bar_fill("u3", "u2", "u1")),
    ("BarFillBronze", lambda: bar_fill("b3", "b2", "b1")),
    ("Slot", slot),
    ("ScrollTrack", scroll_track),
    ("ScrollThumb", scroll_thumb),
    ("Divider", divider),
]

PAD = 2  # 조각 사이 여백(Point 필터에서도 번짐이 없도록)
ATLAS_W = 128


def pack(tiles):
    """간단한 선반(shelf) 패킹. 반환: 아틀라스 이미지, [(x, y, tile)]"""
    placed, x, y, shelf_h = [], PAD, PAD, 0
    for t in tiles:
        if x + t.w + PAD > ATLAS_W:
            x, y, shelf_h = PAD, y + shelf_h + PAD, 0
        placed.append((x, y, t))
        x += t.w + PAD
        shelf_h = max(shelf_h, t.h)
    h = y + shelf_h + PAD
    atlas_h = 1
    while atlas_h < h:
        atlas_h *= 2
    atlas = Image.new("RGBA", (ATLAS_W, atlas_h), C["clear"])
    for (px_, py_, t) in placed:
        atlas.paste(t.im, (px_, py_))
    return atlas, placed


def write_table(placed, atlas_w, atlas_h):
    lines = [
        "// 자동 생성 — Assets/Editor/Tools/UI/ThemeGen/gen_ui_theme.py가 쓴다. 직접 고치지 않는다.",
        "// 좌표는 아틀라스 PNG의 좌상단 원점 텍셀이다. 여백은 좌·우·상·하 순서의 9분할 경계(텍셀).",
        "",
        "public enum UISlice",
        "{",
    ]
    for i, (name, _) in enumerate(SLICES):
        lines.append(f"    {name} = {i},")
    lines += ["}", "", "public readonly struct UISliceInfo", "{",
              "    public readonly int X, Y, W, H, BorderL, BorderR, BorderT, BorderB;",
              "    public UISliceInfo(int x, int y, int w, int h, int l, int r, int t, int b)",
              "    {", "        X = x; Y = y; W = w; H = h; BorderL = l; BorderR = r; BorderT = t; BorderB = b;", "    }", "}", "",
              "public static class UIThemeAtlasData", "{",
              f"    public const int Width = {atlas_w};", f"    public const int Height = {atlas_h};", "",
              "    // UISlice 값이 곧 인덱스다.", "    public static readonly UISliceInfo[] Slices =", "    {"]
    for (px_, py_, t), (name, _) in zip(placed, SLICES):
        l, r, tp, b = t.border
        lines.append(f"        new UISliceInfo({px_}, {py_}, {t.w}, {t.h}, {l}, {r}, {tp}, {b}), // {name}")
    lines += ["    };", "}", ""]
    with open(TABLE_PATH, "w", encoding="utf-8", newline="\n") as f:
        f.write("\n".join(lines))


# ── 미리보기: Unity가 그릴 방식(모서리는 정수 배율, 변은 늘림)을 그대로 흉내 낸다 ──
K = 2  # 1080p에서 텍셀 한 칸 = 화면 2px


def nine_slice(dst, atlas, info, rect, k=K, tint=None):
    x, y, w, h, l, r, tp, b = info
    rx, ry, rw, rh = rect
    L, R, T, B = l * k, r * k, tp * k, b * k
    xs = [rx, rx + L, rx + rw - R, rx + rw]
    ys = [ry, ry + T, ry + rh - B, ry + rh]
    sx = [x, x + l, x + w - r, x + w]
    sy = [y, y + tp, y + h - b, y + h]
    for j in range(3):
        for i in range(3):
            dw, dh = xs[i + 1] - xs[i], ys[j + 1] - ys[j]
            sw, sh = sx[i + 1] - sx[i], sy[j + 1] - sy[j]
            if dw <= 0 or dh <= 0 or sw <= 0 or sh <= 0:
                continue
            piece = atlas.crop((sx[i], sy[j], sx[i + 1], sy[j + 1])).resize((dw, dh), Image.NEAREST)
            dst.alpha_composite(piece, (xs[i], ys[j]))


def make_preview(atlas, placed, out):
    info = {name: (px_, py_, t.w, t.h) + t.border for (px_, py_, t), (name, _) in zip(placed, SLICES)}
    W, H = 1180, 900
    sheet = Image.new("RGBA", (W, H), hexc("0b0a0d"))
    d = ImageDraw.Draw(sheet)
    f14 = ImageFont.truetype(FONT_PATH, 14)
    f16 = ImageFont.truetype(FONT_PATH, 16)
    f18b = ImageFont.truetype(FONT_BOLD_PATH, 18)
    f12 = ImageFont.truetype(FONT_PATH, 12)

    def S(name, rect, tint=None):
        nine_slice(sheet, atlas, info[name], rect, K, tint)

    # 큰 창
    S("PanelMain", (20, 20, 460, 330))
    S("PanelHeader", (32, 32, 436, 36))
    d.text((52, 40), "연구 — 인류 방해 대응", font=f18b, fill=C["text"])
    S("PanelInset", (36, 80, 288, 220))
    rows = [("RowSelected", "생명 에너지 정제 I", "진행 62%"), ("RowHover", "시체 보존 기술", "대기"), ("RowNormal", "영혼 파편 증폭", "선행 필요"), ("RowNormal", "함정 은닉 II", "선행 필요"), ("RowNormal", "야간 시야 연구", "선행 필요")]
    for i, (k_, a, b_) in enumerate(rows):
        r = (40, 84 + i * 40, 280, 40)
        S(k_, r)
        d.text((52, r[1] + 5), a, font=f14, fill=C["text"])
        d.text((52, r[1] + 22), b_, font=f12, fill=C["dim"])
    S("Divider", (336, 90, 100, 10))
    d.text((340, 106), "요구 자원", font=f14, fill=C["dim"])
    d.text((340, 128), "생명 에너지  1,250", font=f14, fill=C["text"])
    d.text((340, 148), "영혼 파편      38", font=f14, fill=C["text"])
    S("BarTrack", (340, 190, 120, 16))
    S("BarFillRed", (340, 190, 76, 16))
    S("BtnActive", (340, 230, 120, 34))
    d.text((366, 238), "연구 시작", font=f16, fill=C["text"])
    S("ScrollTrack", (330, 80, 10, 220))
    S("ScrollThumb", (330, 100, 10, 80))

    # 하단 바
    bx = 20
    S("PanelMain", (bx, 380, 1140, 40))
    names = [("BtnActive", "명령"), ("BtnNormal", "설치"), ("BtnNormal", "연구"), ("BtnHover", "도감"), ("BtnPressed", "지도"), ("BtnDisabled", "debug")]
    for i, (n, label) in enumerate(names):
        r = (30 + i * 112, 386, 104, 28)
        S(n, r)
        tc = C["off"] if n == "BtnDisabled" else C["text"]
        w = d.textlength(label, font=f14)
        d.text((r[0] + (r[2] - w) / 2, r[1] + 6), label, font=f14, fill=tc)
    # 탭
    S("PanelMain", (20, 440, 460, 150))
    S("TabActive", (32, 448, 90, 30)); d.text((56, 455), "기본", font=f14, fill=C["text"])
    S("TabNormal", (126, 450, 90, 28)); d.text((150, 456), "스탯", font=f14, fill=C["dim"])
    S("TabNormal", (220, 450, 90, 28)); d.text((244, 456), "스킬", font=f14, fill=C["dim"])
    S("PanelInset", (32, 482, 436, 96))
    d.text((46, 490), "고블린 전사   HP 42/60", font=f14, fill=C["text"])
    S("BarTrack", (46, 516, 200, 14)); S("BarFillRed", (46, 516, 130, 14))
    S("BarTrack", (46, 540, 200, 14)); S("BarFillBlue", (46, 540, 90, 14))
    S("BarTrack", (270, 516, 150, 14)); S("BarFillBronze", (270, 516, 100, 14))
    # 툴팁·슬롯·정보 박스
    S("Tooltip", (500, 20, 220, 50)); d.text((516, 36), "방 정원 3/5 · 이동 중 1", font=f14, fill=C["text"])
    for i in range(5):
        S("Slot", (500 + i * 56, 90, 48, 48))
    S("PanelMain", (500, 160, 300, 170))
    S("PanelHeader", (512, 172, 276, 32)); d.text((528, 179), "건물 정보", font=f16, fill=C["text"])
    d.text((520, 216), "생명 에너지 시설 Lv.2", font=f14, fill=C["text"])
    d.text((520, 238), "효율 85% · 수리 필요", font=f14, fill=hexc("e0a040"))
    S("BtnNormal", (520, 278, 120, 32)); d.text((552, 286), "수리", font=f14, fill=C["text"])
    S("BtnNormal", (650, 278, 120, 32)); d.text((682, 286), "철거", font=f14, fill=C["text"])
    # 인류 화면 변형 + 기존 웨이브 게이지와 나란히
    S("PanelMain", (500, 450, 300, 100))
    S("PanelHeaderBlue", (512, 462, 276, 32)); d.text((528, 469), "인류 도감", font=f16, fill=C["text"])
    S("BtnActiveBlue", (520, 504, 120, 32)); d.text((552, 511), "야전도감", font=f14, fill=C["text"])
    gauge = os.path.join(ROOT, "Assets", "Art", "Sprites", "UI", "KtoDUI_1.png")
    if os.path.exists(gauge):
        g = Image.open(gauge).convert("RGBA")
        g = g.resize((g.width * 2, g.height * 2), Image.NEAREST)
        sheet.alpha_composite(g, (20, 620))
        d.text((20, 604), "기존 웨이브 게이지(KtoDUI_1)", font=f12, fill=C["dim"])
    # 작은 확대본(원본 텍셀 확인용)
    z = atlas.resize((atlas.width * 3, atlas.height * 3), Image.NEAREST)
    bg = Image.new("RGBA", z.size, hexc("1c1a20"))
    bg.alpha_composite(z)
    sheet.alpha_composite(bg, (830, 460))
    d.text((830, 444), f"아틀라스 {atlas.width}x{atlas.height} (3x)", font=f12, fill=C["dim"])
    sheet.convert("RGB").save(out)


def main():
    tiles = [fn() for _, fn in SLICES]
    atlas, placed = pack(tiles)
    os.makedirs(os.path.dirname(ATLAS_PATH), exist_ok=True)
    atlas.save(ATLAS_PATH)
    write_table(placed, atlas.width, atlas.height)
    print(f"atlas {atlas.width}x{atlas.height}, {len(SLICES)} slices → {ATLAS_PATH}")
    if "--preview" in sys.argv:
        out = sys.argv[sys.argv.index("--preview") + 1]
        make_preview(atlas, placed, out)
        print("preview →", out)


if __name__ == "__main__":
    main()

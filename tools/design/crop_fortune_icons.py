from pathlib import Path

from PIL import Image


ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / "docs/design/generated/fortune-icons-sheet-v1-alpha.png"
SPRITE = ROOT / "apps/user-h5/src/static/fortune/sprites/fortune-icons-sheet-v1.png"
ICON_DIR = ROOT / "apps/user-h5/src/static/fortune/icons"

NAMES = [
    "home-active",
    "category-active",
    "promotion-active",
    "profile-active",
    "home",
    "category",
    "promotion",
    "profile",
    "wallet",
    "order",
    "purchased",
    "customer-service",
    "ingots",
    "coin",
    "lucky-bag",
    "lock",
]


def trim_with_padding(image, padding=18):
    alpha = image.getchannel("A")
    bbox = alpha.getbbox()
    if not bbox:
        return image
    x1, y1, x2, y2 = bbox
    x1 = max(0, x1 - padding)
    y1 = max(0, y1 - padding)
    x2 = min(image.width, x2 + padding)
    y2 = min(image.height, y2 + padding)
    return image.crop((x1, y1, x2, y2))


def main():
    source = Image.open(SOURCE).convert("RGBA")
    SPRITE.parent.mkdir(parents=True, exist_ok=True)
    ICON_DIR.mkdir(parents=True, exist_ok=True)
    source.save(SPRITE, format="PNG", optimize=True)

    cell = source.width // 4
    for index, name in enumerate(NAMES):
        row, col = divmod(index, 4)
        icon = source.crop((col * cell, row * cell, (col + 1) * cell, (row + 1) * cell))
        icon = trim_with_padding(icon)
        icon.thumbnail((128, 128), Image.Resampling.LANCZOS)
        canvas = Image.new("RGBA", (128, 128), (0, 0, 0, 0))
        x = (128 - icon.width) // 2
        y = (128 - icon.height) // 2
        canvas.alpha_composite(icon, (x, y))
        canvas.save(ICON_DIR / f"{name}.webp", format="WEBP", lossless=True)


if __name__ == "__main__":
    main()

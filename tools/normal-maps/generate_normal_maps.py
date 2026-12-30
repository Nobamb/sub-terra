"""B-231: 원본 스프라이트의 밝기와 외곽에서 노멀맵을 만든다. 원본 PNG는 읽기만 한다.

사용: python tools/normal-maps/generate_normal_maps.py [원본이름 ...]
필요: Pillow, numpy, scipy
이름을 주지 않으면 1차 대상 11개를 모두 만든다. 임포트 설정과 Secondary Texture 연결은
Unity 메뉴 SubTerra/MVP2/B-231 Apply Normal Maps가 맡는다.
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy.ndimage import gaussian_filter

ART = Path(__file__).resolve().parents[2] / "sub-terra/Assets/_Project/Art"
OUT = ART / "NormalMaps"

# dome: 큰 덩어리 굴곡, detail: 면·결 굴곡, strength: 최종 기울기 배율.
# invert_dome: 가스 타일은 바위 틈이 밝게 빛나므로 큰 덩어리 높이를 뒤집는다.
ROCK = dict(dome=1.0, detail=0.26, strength=10.0, invert_dome=False)
GAS = dict(dome=1.0, detail=0.18, strength=9.0, invert_dome=True)
CRYSTAL = dict(dome=0.9, detail=0.38, strength=7.0, invert_dome=False)

TILES = {
    "ground_normal_01": ("Tiles/Ground", ROCK),
    "ground_gas_01": ("Tiles/Ground", GAS),
    "ore_copper_01": ("Tiles/Ore", ROCK),
    "ore_iron_01": ("Tiles/Ore", ROCK),
    "ore_lithium_01": ("Tiles/Ore", CRYSTAL),
}
GOLD_HEIGHT = 0.06      # 금 조각이 바탕 바위보다 솟는 높이
HIGHLIGHT_FLATTEN = 0.8 # 그려진 하이라이트에서 기울기를 줄이는 정도
TILE_EDGE_FADE = 10     # 타일 가장자리에서 평평한 노멀로 돌아가는 폭(px, 256 기준)
FACILITY = "light_basic_cartoon_v3"
FACILITY_STRENGTH = 5.0


def load(path):
    return np.asarray(Image.open(path).convert("RGBA")).astype(np.float64) / 255.0


def luminance(rgba):
    return rgba[..., :3] @ np.array([0.299, 0.587, 0.114])


def normalized(values, mask=None):
    sample = values if mask is None else values[mask]
    low, high = np.percentile(sample, [2, 98])
    return np.clip((values - low) / max(high - low, 1e-6), 0.0, 1.0)


def tile_height(rgba, dome, detail, invert_dome, **_):
    lum = normalized(luminance(rgba))
    # 그려진 하이라이트·균열이 그대로 뾰족해지지 않도록 큰 덩어리와 결을 나눠 섞는다.
    broad = gaussian_filter(lum, 7.0, mode="nearest")
    # 백분위로 자르면 덩어리 꼭대기가 납작하게 잘려 테두리가 보이므로 S자 곡선으로 부드럽게 눌러 준다.
    broad = 0.5 + 0.5 * np.tanh((broad - np.median(broad)) / max(1.6 * broad.std(), 1e-6))
    if invert_dome:
        broad = 1.0 - broad
    fine = gaussian_filter(lum, 1.6, mode="nearest") - gaussian_filter(lum, 6.0, mode="nearest")
    return dome * broad * 6.0 + detail * fine * 6.0


def gold_height(rgba, base):
    # 바탕 그림과 달라졌고 노란 픽셀만 금 조각이다. 색만 보면 구리 타일의 밝은 면까지 금으로 잡힌다.
    r, g, b = rgba[..., 0], rgba[..., 1], rgba[..., 2]
    changed = np.abs(rgba[..., :3] - base[..., :3]).mean(axis=-1) > 0.10
    mask = changed & (r > 0.5) & (g > b * 1.5) & (r > g * 1.02)
    return gaussian_filter(mask.astype(np.float64), 1.8, mode="nearest") * GOLD_HEIGHT * 12.0


def to_normal(height, strength):
    dy, dx = np.gradient(height)
    # 이미지 행은 아래로 커지고 노멀 Y는 위가 +라서 dy 부호가 뒤집힌다.
    nx, ny = -dx * strength, dy * strength
    return nx, ny


def encode(nx, ny, alpha):
    # 기울기가 너무 커지면 만화풍 면이 거칠어 보이므로 부드럽게 눌러 약 64도에서 막는다.
    slope = np.hypot(nx, ny)
    limited = 2.0 * np.tanh(slope / 2.0)
    scale = np.where(slope > 1e-6, limited / np.maximum(slope, 1e-6), 1.0)
    nx, ny = nx * scale, ny * scale
    length = np.sqrt(nx * nx + ny * ny + 1.0)
    rgb = np.stack([nx / length, ny / length, 1.0 / length], axis=-1)
    out = np.round((rgb * 0.5 + 0.5) * 255.0).astype(np.uint8)
    out[alpha <= 0.0] = (128, 128, 255)
    return Image.fromarray(out, "RGB")


def highlight_calm(rgba):
    # 원래 하얗게 그려진 모서리까지 빛을 세게 받으면 눈부시다. 밝은 곳은 평평하게 눕혀 빛을 덜 받게 한다.
    lum = gaussian_filter(luminance(rgba), 1.2, mode="nearest")
    t = np.clip((lum - 0.28) / (0.55 - 0.28), 0.0, 1.0)
    return 1.0 - HIGHLIGHT_FLATTEN * t * t * (3.0 - 2.0 * t)


def edge_fade(shape, width):
    h, w = shape
    y = np.minimum(np.arange(h), np.arange(h)[::-1])[:, None]
    x = np.minimum(np.arange(w), np.arange(w)[::-1])[None, :]
    t = np.clip(np.minimum(x, y) / width, 0.0, 1.0)
    return t * t * (3.0 - 2.0 * t)


def make_tile(name):
    base = name.replace("_gold_01", "_01")
    folder, profile = TILES[base]
    source = load(ART / folder / f"{name}.png")
    # 금 변형은 바탕 그림의 높이를 그대로 쓰고 금 조각만 더해, 두 타일이 나란히 있어도 같은 바위로 보인다.
    base_image = load(ART / folder / f"{base}.png")
    height = tile_height(base_image, **profile)
    if name != base:
        height = height + gold_height(source, base_image)
    nx, ny = to_normal(height, profile["strength"])
    fade = edge_fade(height.shape, TILE_EDGE_FADE) * highlight_calm(source)
    return encode(nx * fade, ny * fade, source[..., 3])


def make_facility(name):
    source = load(ART / "Facilities/MVP" / f"{name}.png")
    alpha = source[..., 3]
    solid = alpha > 0.5
    lum = normalized(luminance(source), solid) * solid
    # 투명 영역의 값이 외곽으로 번지지 않게 알파로 나눈 블러를 쓴다.
    weight = gaussian_filter(solid.astype(np.float64), 5.0) + 1e-4
    detail = gaussian_filter(lum, 5.0) / weight
    bevel = np.sqrt(np.clip(gaussian_filter(solid.astype(np.float64), 14.0) * 2.0 - 1.0, 0.0, 1.0))
    height = (bevel * 9.0 + detail * 3.0) * solid
    nx, ny = to_normal(height, FACILITY_STRENGTH)
    inner = np.clip(gaussian_filter(solid.astype(np.float64), 2.0) * 2.0 - 1.0, 0.0, 1.0)
    return encode(nx * inner, ny * inner, alpha)


def main():
    targets = sys.argv[1:] or [
        n for base in TILES for n in (base, base.replace("_01", "_gold_01"))
    ] + [FACILITY]
    OUT.mkdir(parents=True, exist_ok=True)
    for name in targets:
        image = make_facility(name) if name == FACILITY else make_tile(name)
        image.save(OUT / f"{name}_n.png", optimize=True)
        slope = np.asarray(image).astype(float)[..., 2] / 127.5 - 1.0
        print(f"{name}_n.png {image.size} mean nz={slope.mean():.3f} min nz={slope.min():.3f}")


if __name__ == "__main__":
    main()

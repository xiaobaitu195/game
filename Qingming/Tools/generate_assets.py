#!/usr/bin/env python3
"""Deterministically generates every texture used by the P1-A scene (no network assets)."""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
MOUNTAIN_DIR = ROOT / "Assets" / "Resources" / "Mountains"
CLOUD_DIR = ROOT / "Assets" / "Resources" / "Clouds"
WIDTH, HEIGHT = 1024, 512


def generate_mountains() -> None:
    MOUNTAIN_DIR.mkdir(parents=True, exist_ok=True)
    x = np.linspace(0.0, 1.0, WIDTH, dtype=np.float64)
    rows = np.arange(HEIGHT, dtype=np.float64)[:, None]
    peak_sets = [
        ((0.12, 0.090, 0.17), (0.32, 0.075, 0.26), (0.52, 0.110, 0.14), (0.72, 0.085, 0.28), (0.91, 0.070, 0.18)),
        ((0.08, 0.080, 0.15), (0.28, 0.095, 0.27), (0.49, 0.075, 0.17), (0.68, 0.105, 0.24), (0.88, 0.080, 0.20)),
        ((0.16, 0.095, 0.19), (0.39, 0.085, 0.25), (0.62, 0.110, 0.18), (0.82, 0.090, 0.26)),
        ((0.10, 0.100, 0.16), (0.34, 0.110, 0.23), (0.58, 0.085, 0.18), (0.79, 0.105, 0.25), (0.94, 0.065, 0.14)),
    ]
    for layer in range(4):
        detail = 1.0 - layer * 0.18
        ridge = (
            0.47
            - layer * 0.012
            + 0.026 * np.sin(2 * np.pi * (x * (2.0 + layer * 0.35) + 0.13 * layer))
            + 0.012 * detail * np.sin(2 * np.pi * (x * (7.0 + layer) + 0.31 + 0.17 * layer))
            + 0.005 * detail * np.sin(2 * np.pi * (x * (19.0 + layer * 2.0) + 0.07 * layer))
        )
        for center, spread, height in peak_sets[layer]:
            ridge -= height * np.exp(-np.abs((x - center) / spread) ** 1.35)
        assert ridge.min() > 0.08 and ridge.max() < 0.68, "Invalid unclipped ridge profile"
        feather = HEIGHT * 0.15
        alpha = np.clip((rows - ridge[None, :] * HEIGHT) / feather, 0.0, 1.0)
        alpha = alpha * alpha * (3.0 - 2.0 * alpha)
        pixels = np.full((HEIGHT, WIDTH, 4), 255, dtype=np.uint8)
        pixels[:, :, 3] = np.rint(alpha * 255).astype(np.uint8)
        Image.fromarray(pixels, "RGBA").save(MOUNTAIN_DIR / f"Far_{layer + 1:02d}.png", optimize=True)


def generate_cloud_noise() -> None:
    CLOUD_DIR.mkdir(parents=True, exist_ok=True)
    size = 256
    rng = np.random.default_rng(41027)
    coords = np.linspace(0.0, 1.0, size, endpoint=False)
    x, y = np.meshgrid(coords, coords)
    field = np.zeros((size, size), dtype=np.float64)
    for _ in range(36):
        kx = int(rng.integers(1, 9))
        ky = int(rng.integers(1, 9))
        phase = rng.uniform(0.0, 2.0 * np.pi)
        amplitude = 1.0 / (kx * kx + ky * ky) ** 0.65
        field += amplitude * np.sin(2.0 * np.pi * (kx * x + ky * y) + phase)
    low, high = np.percentile(field, (2.0, 98.0))
    field = np.clip((field - low) / (high - low), 0.0, 1.0)
    field = field * field * (3.0 - 2.0 * field)
    Image.fromarray(np.rint(field * 255).astype(np.uint8), "L").save(
        CLOUD_DIR / "CloudNoise_256.png", optimize=True
    )


def validate() -> None:
    expected = [MOUNTAIN_DIR / f"Far_{index:02d}.png" for index in range(1, 5)]
    expected.append(CLOUD_DIR / "CloudNoise_256.png")
    for path in expected:
        with Image.open(path) as image:
            assert max(image.size) <= 1024, f"Texture exceeds 1024: {path}"
            print(f"{path.relative_to(ROOT)}: {image.width}x{image.height}, {image.mode}")


if __name__ == "__main__":
    generate_mountains()
    generate_cloud_noise()
    validate()

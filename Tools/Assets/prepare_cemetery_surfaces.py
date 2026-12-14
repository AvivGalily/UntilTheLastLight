"""Retain imagegen albedos unchanged and derive crypt PBR data channels.

The originals and exact prompts live in ArtSource/Cemetery/Materials. Normal,
occlusion, metallic and smoothness channels are technical material derivatives.
"""
import hashlib
import json
import shutil
from pathlib import Path

import numpy as np
from PIL import Image, ImageFilter

ROOT = Path(__file__).resolve().parents[2]
SOURCE = ROOT / 'ArtSource/Cemetery/Materials'
OUT = ROOT / 'Assets/_Game/Art/Textures'


def blur_wrap(values, radius):
    border = int(radius * 4 + 4)
    padded = np.pad(np.uint8(np.clip(values, 0, 1) * 255), border, mode='wrap')
    blurred = np.asarray(Image.fromarray(padded).filter(ImageFilter.GaussianBlur(radius)), dtype=np.float32) / 255
    return blurred[border:-border, border:-border]


def write(name, values):
    path = OUT / (name + '.png')
    Image.fromarray(np.uint8(np.clip(values, 0, 1) * 255)).save(path)
    return path


def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def main():
    OUT.mkdir(parents=True, exist_ok=True)
    records = []
    for key in ('CryptStone', 'CryptBone', 'CryptIron'):
        original = SOURCE / (key + '_Imagegen.png')
        base = OUT / (key + '_BaseColor.png')
        shutil.copyfile(original, base)
        with Image.open(original) as image:
            rgb = np.asarray(image.convert('RGB'), dtype=np.float32) / 255
        lum = rgb @ np.array([.2126, .7152, .0722], dtype=np.float32)
        fine = lum - blur_wrap(lum, 2)
        medium = blur_wrap(lum, 2) - blur_wrap(lum, 12)
        if key == 'CryptStone':
            height = fine * .65 + medium * .9
            metal = np.zeros_like(lum)
            smooth = .14 + np.clip(lum * .1, 0, .1)
            strength = 4.0
        elif key == 'CryptBone':
            height = fine * .7 + medium * .45
            metal = np.zeros_like(lum)
            smooth = .13 + np.clip(lum * .12, 0, .12)
            strength = 3.0
        else:
            rust = np.clip((rgb[..., 0] - rgb[..., 2] - .025) * 8, 0, 1)
            height = fine * .65 + medium * .55 - rust * .025
            metal = .88 - rust * .80
            smooth = .34 - rust * .21 + fine * .12
            strength = 3.5
        dx = (np.roll(height, -1, 1) - np.roll(height, 1, 1)) * strength
        dy = (np.roll(height, -1, 0) - np.roll(height, 1, 0)) * strength
        length = np.sqrt(1 + dx * dx + dy * dy)
        normal = np.stack([.5 - dx / length * .5, .5 + dy / length * .5, .5 + .5 / length], -1)
        ao = np.clip(.98 + height * .7, .76, 1)
        mask = np.stack([metal, ao, np.zeros_like(lum), smooth], -1)
        outputs = [base, write(key + '_Normal', normal), write(key + '_Mask', mask)]
        records.append({'material': key, 'source': str(original.relative_to(ROOT)),
                        'size': [rgb.shape[1], rgb.shape[0]], 'sourceSha256': sha(original),
                        'outputs': {str(path.relative_to(ROOT)): sha(path) for path in outputs},
                        'albedoUnmodified': sha(original) == sha(base),
                        'maskChannels': 'R metallic / G occlusion / B unused / A smoothness'})
    (SOURCE / 'PbrDerivatives.json').write_text(json.dumps(records, indent=2) + '\n', encoding='utf-8')
    print('Prepared three crypt PBR sets; original colour files preserved unchanged.')


if __name__ == '__main__':
    main()

"""Apply the published frame map to a 2048x2048 legacy skin HUD. Requires Pillow."""
import argparse
import json
from pathlib import Path
from PIL import Image

parser = argparse.ArgumentParser()
parser.add_argument("legacy_png", type=Path)
parser.add_argument("output_png", type=Path)
args = parser.parse_args()
if args.output_png.exists():
    parser.error("Choose a new output file")
old = Image.open(args.legacy_png).convert("RGBA")
if old.size != (2048, 2048):
    parser.error("Expected a legacy 2048x2048 HUD")
new = old.copy()
mapping = json.loads(Path(__file__).with_name("hud-layout.json").read_text("utf-8"))
for name, ((source, rotated), (target, target_rotated)) in mapping.items():
    tile = old.crop(source)
    if rotated != target_rotated:
        tile = tile.transpose(Image.Transpose.ROTATE_90 if rotated else Image.Transpose.ROTATE_270)
    if tile.size != (target[2]-target[0], target[3]-target[1]):
        raise ValueError(name)
    new.paste(tile, target)
new.save(args.output_png)

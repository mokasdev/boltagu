from pathlib import Path
from sys import argv
from PIL import Image

frames = Path(argv[1])
out = Path(__file__).resolve().parents[1] / "site/assets/v2/motions"
out.mkdir(exist_ok=True, parents=True)
wheel = {"Wheel", "HopOn", "HopOff", "Tumble"}
names = [first.stem[:-2] for first in frames.glob("*-0.png")]
# One shared crop keeps the hamster the same size from motion to motion.
boxes = [Image.open(f).convert("RGBA").getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox()
         for f in frames.glob("*.png") if f.stem.rsplit("-", 1)[0] not in wheel]
crop = (min(b[0] for b in boxes), min(b[1] for b in boxes), max(b[2] for b in boxes), max(b[3] for b in boxes))
print("crop size", crop[2] - crop[0], crop[3] - crop[1])
for name in names:
    sequence = [Image.open(frames / f"{name}-{i}.png").convert("RGBA") for i in range(18)]
    if name not in wheel:
        sequence = [image.crop(crop) for image in sequence]
    still = {"Boop": 5, "Stuff": 5, "EarFlick": 4, "HighFive": 7, "Delivery": 9, "Wave": 8}.get(name, 7)
    sequence[still].save(out / f"{name}.webp", quality=88)
    sequence[0].save(out / f"{name}-play.webp", save_all=True, append_images=sequence[1:],
                     duration=90, loop=1, quality=78, method=4)

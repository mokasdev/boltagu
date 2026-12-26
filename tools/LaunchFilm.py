"""Hero launch loop rendered by the app's own 3D engine, with transparent background.

python tools/LaunchFilm.py <Boltagu.exe> <work dir> <output dir>
"""
import json, math, subprocess, sys
from pathlib import Path
from PIL import Image, ImageDraw

exe, work = Path(sys.argv[1]).resolve(), Path(sys.argv[2])
root = Path(__file__).resolve().parents[1]
FPS, W, H, GROUND, SCALE = 30, 1920, 680, 640, 2.8
states, props = [], []
clock = 4.0


def smooth(t):
    t = min(1, max(0, t))
    return t * t * (3 - 2 * t)


def shot(mood, seconds, x0, x1=None, facing=0.18, before=None, prop=None, **extra):
    global clock
    frames = round(seconds * FPS)
    last = states[-1] if states else None
    for i in range(frames):
        t = i / FPS
        u = i / max(1, frames - 1)
        clock += 1 / FPS
        state = dict(Mood=mood, MoodTime=t, Clock=clock, Facing=facing,
                     Before=before or (last["Mood"] if last else mood),
                     BeforeTime=last["MoodTime"] if last else 1,
                     x=x0 if x1 is None else x0 + (x1 - x0) * u)
        for key, value in extra.items():
            state[key] = value(t, u) if callable(value) else value
        states.append(state)
        props.append((prop, u, t) if prop else None)


def walk(x0, x1, cheeks=0.0):
    shot("Walk", abs(x1 - x0) / 290, x0, x1, facing=1, Speed=0.88, Cheeks=cheeks)


wheel_angle = lambda t, u: t * 9
walk(-260, 540)
shot("HopOn", 0.55, 540, facing=1, WheelShown=lambda t, u: smooth(u * 1.6))
shot("Wheel", 2.8, 540, facing=1, WheelShown=1, Speed=1, WheelAngle=wheel_angle, prop="keys")
shot("HopOff", 0.6, 540, facing=1, WheelShown=lambda t, u: 1 - smooth(u * 1.4 - 0.4))
walk(540, 1380)
shot("Stuff", 0.9, 1380, prop="file", Cheeks=lambda t, u: 0.55 * smooth(u * 2 - 0.8))
shot("Stuff", 0.9, 1380, prop="file", Cheeks=lambda t, u: 0.55 + 0.45 * smooth(u * 2 - 0.8))
shot("Nuzzle", 2.6, 1380, prop="cursor", Cheeks=1, Touch=1, Touched="Head",
     Stroke=lambda t, u: [0.75 * math.sin(t * 2 * math.pi * 1.2), 0])
shot("Wave", 1.3, 1380, Cheeks=1)
walk(1380, 2190, cheeks=1.0)

work.mkdir(parents=True, exist_ok=True)
(work / "states.json").write_text(json.dumps(states))
subprocess.run(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", str(root / "tools/RenderStates.ps1"),
                "-Exe", str(exe), "-States", str(work / "states.json"), "-Frames", str(work / "sprites"),
                "-Scale", str(SCALE)], check=True)

SS = 3  # overlays are drawn large and reduced for smooth edges


def overlay(size, paint):
    layer = Image.new("RGBA", (size[0] * SS, size[1] * SS))
    paint(ImageDraw.Draw(layer), SS)
    return layer.resize(size, Image.LANCZOS)


def keycap(d, k):
    d.rounded_rectangle([4 * k, 8 * k, 60 * k, 62 * k], 14 * k, fill=(201, 184, 156, 255))
    d.rounded_rectangle([4 * k, 3 * k, 60 * k, 54 * k], 14 * k, fill=(255, 252, 243, 255), outline=(201, 184, 156, 255), width=2 * k)
    d.ellipse([27 * k, 24 * k, 37 * k, 34 * k], fill=(105, 61, 39, 255))


def document(d, k):
    d.polygon([(8 * k, 6 * k), (66 * k, 6 * k), (90 * k, 30 * k), (90 * k, 112 * k), (8 * k, 112 * k)], fill=(255, 252, 243, 255))
    d.polygon([(66 * k, 6 * k), (66 * k, 30 * k), (90 * k, 30 * k)], fill=(218, 206, 188, 255))
    for n, width in enumerate((58, 64, 46, 60)):
        d.rounded_rectangle([20 * k, (46 + 15 * n) * k, (20 + width) * k, (52 + 15 * n) * k], 3 * k, fill=(255, 135, 127, 255) if n == 0 else (223, 164, 45, 190))


def pointer(d, k):
    points = [(6, 4), (6, 58), (20, 45), (30, 68), (41, 63), (31, 41), (50, 40)]
    d.polygon([(x * k, y * k) for x, y in points], fill=(255, 255, 255, 255), outline=(52, 41, 32, 255), width=3 * k)


KEY, FILE, CURSOR = overlay((64, 66), keycap), overlay((98, 120), document), overlay((58, 74), pointer)


def place(canvas, image, cx, cy, alpha=1.0, angle=0.0, scale=1.0):
    if alpha <= 0 or scale <= 0:
        return
    if scale != 1:
        image = image.resize((max(1, round(image.width * scale)), max(1, round(image.height * scale))), Image.LANCZOS)
    if angle:
        image = image.rotate(angle, resample=Image.BICUBIC, expand=True)
    if alpha < 1:
        image = image.copy()
        image.putalpha(image.getchannel("A").point(lambda a: int(a * alpha)))
    canvas.alpha_composite(image, (round(cx - image.width / 2), round(cy - image.height / 2)))


frames = work / "frames"
frames.mkdir(exist_ok=True)
for index, state in enumerate(states):
    canvas = Image.new("RGBA", (W + 1200, H))  # wide margins so a hamster can walk fully off screen
    sprite = Image.open(work / "sprites" / f"{index:04d}.png").convert("RGBA")
    canvas.alpha_composite(sprite, (600 + round(state["x"] - sprite.width / 2), round(GROUND - 205 * SCALE)))
    prop = props[index]
    if prop:
        kind, u, t = prop
        if kind == "keys":
            for n in range(9):
                age = (t - n * 0.28) / 0.9
                if 0 < age < 1:
                    side = -1 if n % 2 else 1
                    place(canvas, KEY, 600 + 540 + side * (295 + 18 * (n % 3)), GROUND - 140 - 250 * age,
                          alpha=min(1, age * 5, (1 - age) * 2.5), angle=side * 12 * (1 - age))
        elif kind == "file":
            a = smooth(u / 0.62)
            if u < 0.66:
                place(canvas, FILE, 600 + 1720 - 340 * a, 110 + (GROUND - 290) * a - 150 * math.sin(math.pi * a),
                      alpha=min(1, u * 6, (0.66 - u) * 8), angle=-18 + 42 * a, scale=1 - 0.65 * smooth(u / 0.62 * 1.6 - 0.6))
        elif kind == "cursor":
            place(canvas, CURSOR, 600 + 1380 + 80 * math.sin(t * 2 * math.pi * 1.2) + 16, GROUND - 320 + 8 * math.cos(t * 2 * math.pi * 2.4),
                  alpha=min(1, u * 7, (1 - u) * 7))
    canvas.crop((600, 0, 600 + W, H)).save(frames / f"{index:04d}.png", compress_level=1)

# Start the loop on the wheel; the seam of the original order is off screen.
start = next(i for i, s in enumerate(states) if s["Mood"] == "Wheel") + 24
ordered = work / "ordered"
ordered.mkdir(exist_ok=True)
for n in range(len(states)):
    (frames / f"{(start + n) % len(states):04d}.png").replace(ordered / f"{n:04d}.png")

out = Path(sys.argv[3])
out.mkdir(parents=True, exist_ok=True)
subprocess.run(["ffmpeg", "-y", "-loglevel", "error", "-framerate", str(FPS), "-i", str(ordered / "%04d.png"),
                "-c:v", "libvpx-vp9", "-pix_fmt", "yuva420p", "-b:v", "0", "-crf", "36", "-row-mt", "1",
                "-auto-alt-ref", "0", "-an", str(out / "launch.webm")], check=True)
Image.open(ordered / "0000.png").save(out / "launch.webp", quality=86)
print("frames", len(states), "seconds", round(len(states) / FPS, 1), "bytes", (out / "launch.webm").stat().st_size)

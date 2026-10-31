from __future__ import annotations

import math
import os
import subprocess
import sys
import wave
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / ".video-tools"
sys.path.insert(0, str(TOOLS))

import imageio.v2 as imageio
import imageio_ffmpeg
import numpy as np
from PIL import Image, ImageDraw, ImageEnhance, ImageFilter, ImageFont


WIDTH = 1080
HEIGHT = 1920
FPS = 24
ASSETS = ROOT / "assets"
CATALOG = ASSETS / "catalog-courses" / "photos"
OUT_DIR = ROOT / "outputs" / "promo-video" / "modern"
OUT_DIR.mkdir(parents=True, exist_ok=True)

FONT_REGULAR = Path("C:/Windows/Fonts/segoeui.ttf")
FONT_SEMIBOLD = Path("C:/Windows/Fonts/seguisb.ttf")
FONT_BOLD = Path("C:/Windows/Fonts/segoeuib.ttf")


def font(size: int, weight: str = "regular") -> ImageFont.FreeTypeFont:
    source = {"regular": FONT_REGULAR, "semibold": FONT_SEMIBOLD, "bold": FONT_BOLD}[weight]
    return ImageFont.truetype(str(source), size)


def ease(value: float) -> float:
    value = max(0.0, min(1.0, value))
    return 1 - (1 - value) ** 3


def cover(source: Image.Image, size: tuple[int, int], focus_x: float = 0.5, focus_y: float = 0.5) -> Image.Image:
    scale = max(size[0] / source.width, size[1] / source.height)
    resized = source.resize((round(source.width * scale), round(source.height * scale)), Image.Resampling.LANCZOS)
    left = max(0, min(round((resized.width - size[0]) * focus_x), resized.width - size[0]))
    top = max(0, min(round((resized.height - size[1]) * focus_y), resized.height - size[1]))
    return resized.crop((left, top, left + size[0], top + size[1])).convert("RGBA")


def rounded_photo(source: Image.Image, size: tuple[int, int], radius: int = 30, focus_x: float = 0.5, focus_y: float = 0.5) -> Image.Image:
    fitted = cover(source, size, focus_x, focus_y)
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0], size[1]), radius=radius, fill=255)
    result = Image.new("RGBA", size, (0, 0, 0, 0))
    result.paste(fitted, (0, 0), mask)
    return result


def darken(image: Image.Image, amount: float = 0.5, tint: tuple[int, int, int] = (8, 16, 24)) -> Image.Image:
    result = ImageEnhance.Brightness(image.convert("RGBA")).enhance(amount)
    overlay = Image.new("RGBA", result.size, (*tint, 74))
    result.alpha_composite(overlay)
    return result


def draw_logo(draw: ImageDraw.ImageDraw, x: int, y: int, scale: float = 1.0, inverted: bool = False) -> None:
    ink = "#101923"
    teal = "#57E6D3"
    box = round(92 * scale)
    background = "#FFFFFF" if inverted else ink
    foreground = ink if inverted else "#FFFFFF"
    draw.rounded_rectangle((x, y, x + box, y + box), radius=round(18 * scale), fill=background)
    width = max(4, round(8 * scale))
    draw.line((x + 20 * scale, y + 32 * scale, x + 35 * scale, y + 61 * scale), fill=foreground, width=width)
    draw.line((x + 35 * scale, y + 61 * scale, x + 50 * scale, y + 32 * scale), fill=teal, width=width)
    draw.text((x + 54 * scale, y + 25 * scale), "R", font=font(round(38 * scale), "bold"), fill=foreground)
    draw.line((x + 17 * scale, y + 73 * scale, x + 77 * scale, y + 73 * scale), fill=teal, width=max(2, round(4 * scale)))


def brand(image: Image.Image, x: int = 62, y: int = 62, light: bool = True, scale: float = 0.62) -> None:
    draw = ImageDraw.Draw(image)
    draw_logo(draw, x, y, scale, inverted=not light)
    color = "#FFFFFF" if light else "#101923"
    draw.text((x + round(108 * scale), y + round(12 * scale)), "VR", font=font(round(32 * scale), "bold"), fill=color)
    draw.text((x + round(108 * scale), y + round(48 * scale)), "ACADEMY", font=font(round(20 * scale), "semibold"), fill=color)


def animated_text(
    image: Image.Image,
    text: str,
    position: tuple[int, int],
    size: int,
    color: str,
    progress: float,
    weight: str = "bold",
    spacing: int = 7,
    align: str = "left",
) -> None:
    progress = ease(progress)
    layer = Image.new("RGBA", (980, max(360, size * 6)), (0, 0, 0, 0))
    draw = ImageDraw.Draw(layer)
    rgba = tuple(int(color[index : index + 2], 16) for index in (1, 3, 5)) + (round(255 * progress),)
    draw.multiline_text((0, 0), text, font=font(size, weight), fill=rgba, spacing=spacing, align=align)
    x, y = position
    image.alpha_composite(layer, (x + round(42 * (1 - progress)), y))


def pill(draw: ImageDraw.ImageDraw, box: tuple[int, int, int, int], text: str, fill: str, text_color: str, size: int = 22) -> None:
    draw.rounded_rectangle(box, radius=(box[3] - box[1]) // 2, fill=fill)
    draw.text(((box[0] + box[2]) // 2, (box[1] + box[3]) // 2 - 1), text, font=font(size, "semibold"), fill=text_color, anchor="mm")


def build_music(path: Path, duration: float, bpm: int, seed: int, energy: float, airy: bool = False) -> None:
    sample_rate = 44100
    samples = int(duration * sample_rate)
    left = np.zeros(samples, dtype=np.float64)
    right = np.zeros(samples, dtype=np.float64)
    rng = np.random.default_rng(seed)

    def add(start_time: float, signal: np.ndarray, pan: float = 0.0) -> None:
        start = max(0, int(start_time * sample_rate))
        length = min(len(signal), samples - start)
        if length <= 0:
            return
        left[start : start + length] += signal[:length] * math.sqrt((1 - pan) / 2)
        right[start : start + length] += signal[:length] * math.sqrt((1 + pan) / 2)

    chords = [
        (110.00, (220.00, 261.63, 329.63)),
        (87.31, (174.61, 220.00, 261.63)),
        (65.41, (196.00, 261.63, 329.63)),
        (98.00, (196.00, 246.94, 293.66)),
    ]
    beat = 60 / bpm
    chord_length = beat * 4
    chord_count = math.ceil(duration / chord_length)
    for index in range(chord_count):
        start = index * chord_length
        root, notes = chords[index % len(chords)]
        length = min(int(chord_length * sample_rate), samples - int(start * sample_rate))
        local = np.arange(length) / sample_rate
        envelope = np.minimum(1.0, local / 0.20) * np.minimum(1.0, (chord_length - local) / 0.30)
        pad_l = sum(np.sin(2 * np.pi * note * local) + 0.18 * np.sin(2 * np.pi * note * 2 * local) for note in notes) / 3
        pad_r = sum(np.sin(2 * np.pi * note * 1.002 * local + 0.13) + 0.18 * np.sin(2 * np.pi * note * 1.998 * local) for note in notes) / 3
        location = int(start * sample_rate)
        left[location : location + length] += (0.105 if airy else 0.082) * envelope * pad_l
        right[location : location + length] += (0.105 if airy else 0.082) * envelope * pad_r

        for step in range(4):
            bass_length = int(0.42 * sample_rate)
            axis = np.arange(bass_length) / sample_rate
            bass = (np.sin(2 * np.pi * root * axis) + 0.12 * np.sin(2 * np.pi * root * 2 * axis)) * np.exp(-4.2 * axis)
            add(start + step * beat, bass * 0.15 * energy)

        pattern = (notes[0], notes[1], notes[2], notes[1], notes[0], notes[1], notes[2], notes[1])
        for step, note in enumerate(pattern):
            note_length = int(0.28 * sample_rate)
            axis = np.arange(note_length) / sample_rate
            pluck = (np.sin(2 * np.pi * note * 2 * axis) + 0.22 * np.sin(2 * np.pi * note * 4 * axis)) * np.exp(-(7.5 if airy else 10.5) * axis)
            add(start + step * beat / 2, pluck * (0.065 if airy else 0.09), -0.38 if step % 2 == 0 else 0.38)

    for beat_index, beat_time in enumerate(np.arange(0, duration - 0.3, beat)):
        axis = np.arange(int(0.20 * sample_rate)) / sample_rate
        kick = np.sin(2 * np.pi * (72 * axis - 30 * axis**2)) * np.exp(-20 * axis)
        if beat_index % 2 == 0:
            add(beat_time, kick * 0.27 * energy)
        if beat_index % 4 in (1, 3) and not airy:
            snare_axis = np.arange(int(0.13 * sample_rate)) / sample_rate
            snare = rng.normal(0, 1, len(snare_axis)) * np.exp(-28 * snare_axis)
            add(beat_time, snare * 0.052 * energy, 0.12)

    if not airy:
        for index, hat_time in enumerate(np.arange(beat / 2, duration - 0.3, beat / 2)):
            axis = np.arange(int(0.045 * sample_rate)) / sample_rate
            hat = rng.normal(0, 1, len(axis)) * np.exp(-68 * axis)
            add(hat_time, hat * 0.014 * energy, -0.44 if index % 2 == 0 else 0.44)

    audio = np.column_stack((left, right))
    fade = int(0.55 * sample_rate)
    audio[:fade] *= np.linspace(0, 1, fade)[:, None]
    audio[-fade:] *= np.linspace(1, 0, fade)[:, None]
    peak = max(0.001, np.max(np.abs(audio)))
    pcm = np.int16(np.clip(audio / peak * 0.80, -1, 1) * 32767)
    with wave.open(str(path), "wb") as output:
        output.setnchannels(2)
        output.setsampwidth(2)
        output.setframerate(sample_rate)
        output.writeframes(pcm.tobytes())


def render_video(name: str, scenes: list[tuple[float, object]], music: dict[str, object]) -> Path:
    duration = sum(scene[0] for scene in scenes)
    video_only = OUT_DIR / f"{name}-video.mp4"
    audio_file = OUT_DIR / f"{name}-audio.wav"
    output = OUT_DIR / f"{name}.mp4"
    cover_file = OUT_DIR / f"{name}-cover.jpg"
    os.environ["IMAGEIO_FFMPEG_EXE"] = imageio_ffmpeg.get_ffmpeg_exe()
    writer = imageio.get_writer(video_only, fps=FPS, codec="libx264", quality=8, macro_block_size=1, pixelformat="yuv420p", ffmpeg_params=["-movflags", "+faststart", "-profile:v", "high"])

    boundaries: list[tuple[float, float, object]] = []
    cursor = 0.0
    for scene_duration, renderer in scenes:
        boundaries.append((cursor, cursor + scene_duration, renderer))
        cursor += scene_duration

    transition = 0.26
    cover_frame = None
    for frame_index in range(round(duration * FPS)):
        absolute = frame_index / FPS
        scene_index = next(index for index, (start, end, _) in enumerate(boundaries) if start <= absolute < end)
        start, end, renderer = boundaries[scene_index]
        frame = renderer(absolute - start, end - start)
        if scene_index < len(boundaries) - 1 and end - absolute < transition:
            next_start, next_end, next_renderer = boundaries[scene_index + 1]
            next_frame = next_renderer(absolute - next_start, next_end - next_start)
            amount = ease(1 - (end - absolute) / transition)
            frame = Image.blend(frame.convert("RGB"), next_frame.convert("RGB"), amount).convert("RGBA")
        if cover_frame is None and absolute >= duration - 2.1:
            cover_frame = frame.convert("RGB")
        writer.append_data(np.asarray(frame.convert("RGB")))
    writer.close()

    build_music(audio_file, duration, **music)
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    subprocess.run([ffmpeg, "-y", "-i", str(video_only), "-i", str(audio_file), "-c:v", "copy", "-c:a", "aac", "-b:a", "192k", "-shortest", "-movflags", "+faststart", str(output)], check=True, capture_output=True)
    if cover_frame is not None:
        cover_frame.save(cover_file, quality=94, optimize=True)
    video_only.unlink(missing_ok=True)
    audio_file.unlink(missing_ok=True)
    print(output)
    return output


def load_assets() -> dict[str, Image.Image]:
    return {
        "hero": Image.open(ASSETS / "hero-vr-training.png").convert("RGB"),
        "fire": Image.open(ASSETS / "fire-protection-vr.png").convert("RGB"),
        "radioactive": Image.open(ASSETS / "radioactive-materials-vr.png").convert("RGB"),
        "height": Image.open(CATALOG / "working-at-heights.jpg").convert("RGB"),
        "forklift": Image.open(CATALOG / "forklift-safety.jpg").convert("RGB"),
        "confined": Image.open(CATALOG / "confined-space-entry.jpg").convert("RGB"),
        "first_aid": Image.open(CATALOG / "first-aid.jpg").convert("RGB"),
        "electrical": Image.open(CATALOG / "electrical-safety.jpg").convert("RGB"),
    }


def energetic_scenes(assets: dict[str, Image.Image]) -> list[tuple[float, object]]:
    ink = "#0B1119"
    mint = "#65F6E3"
    lime = "#D7FF64"
    hero = darken(cover(assets["hero"], (WIDTH, HEIGHT), 0.58), 0.44)
    height = darken(cover(assets["height"], (WIDTH, HEIGHT), 0.48), 0.50)
    forklift = darken(cover(assets["forklift"], (WIDTH, HEIGHT), 0.55), 0.49)

    split = Image.new("RGBA", (WIDTH, HEIGHT), ink)
    split.alpha_composite(rounded_photo(assets["fire"], (940, 690), 34, 0.48), (70, 265))
    split.alpha_composite(rounded_photo(assets["radioactive"], (940, 690), 34, 0.50), (70, 1010))

    def full(base: Image.Image, kicker: str, title: str, note: str, accent: str):
        def render(t: float, duration: float) -> Image.Image:
            image = base.copy()
            draw = ImageDraw.Draw(image)
            brand(image, light=True)
            pill(draw, (66, 250, 390, 312), kicker, accent, ink, 21)
            animated_text(image, title, (66, 370), 82, "#FFFFFF", t / 0.62)
            draw.rectangle((66, 750, 270, 761), fill=accent)
            draw.multiline_text((66, 805), note, font=font(35, "semibold"), fill="#FFFFFF", spacing=8)
            draw.text((66, 1740), "VR SAFETY TRAINING", font=font(23, "semibold"), fill=accent)
            return image
        return render

    def split_render(t: float, duration: float) -> Image.Image:
        image = split.copy()
        draw = ImageDraw.Draw(image)
        brand(image, light=True)
        animated_text(image, "ONE PLATFORM.\nMORE REALITY.", (66, 165), 62, "#FFFFFF", t / 0.58)
        pill(draw, (100, 850, 350, 912), "FIRE RESPONSE", "#FF5A52", "#FFFFFF", 20)
        pill(draw, (100, 1590, 470, 1652), "RADIOACTIVE MATERIALS", "#F2C94C", ink, 20)
        return image

    def system_render(t: float, duration: float) -> Image.Image:
        image = Image.new("RGBA", (WIDTH, HEIGHT), ink)
        draw = ImageDraw.Draw(image)
        brand(image, light=True)
        animated_text(image, "ASSIGN. TRACK.\nCERTIFY.", (66, 280), 76, "#FFFFFF", t / 0.60)
        stats = [("18+", "IMMERSIVE COURSES"), ("100%", "CLEAR RECORDS"), ("24/7", "TEAM ACCESS")]
        for index, (value, label) in enumerate(stats):
            y = 820 + index * 235
            x = 66 + round(35 * (1 - ease((t - index * 0.10) / 0.55)))
            draw.rounded_rectangle((x, y, 1014, y + 180), radius=28, fill="#151F2B", outline="#2A3B49", width=2)
            draw.text((x + 36, y + 31), value, font=font(53, "bold"), fill=mint)
            draw.text((x + 245, y + 56), label, font=font(25, "semibold"), fill="#FFFFFF")
        return image

    def cta(t: float, duration: float) -> Image.Image:
        image = Image.new("RGBA", (WIDTH, HEIGHT), mint)
        draw = ImageDraw.Draw(image)
        draw.ellipse((650, -260, 1280, 370), fill=lime)
        draw.ellipse((-390, 1350, 520, 2260), fill="#B6FFF4")
        draw_logo(draw, 432, 245, 2.25, inverted=False)
        draw.text((WIDTH // 2, 635), "VR ACADEMY", font=font(72, "bold"), fill=ink, anchor="mm")
        draw.multiline_text((WIDTH // 2, 805), "Train for the moment\nbefore it happens.", font=font(46, "semibold"), fill=ink, spacing=10, anchor="ma", align="center")
        draw.rounded_rectangle((170, 1245, 910, 1375), radius=65, fill=ink)
        draw.text((WIDTH // 2, 1310), "vracademy.io", font=font(42, "bold"), fill="#FFFFFF", anchor="mm")
        draw.text((WIDTH // 2, 1615), "IMMERSIVE. MEASURABLE. READY.", font=font(22, "semibold"), fill=ink, anchor="mm")
        return image

    return [
        (2.5, full(hero, "THE NEW STANDARD", "SAFETY.\nNOW IMMERSIVE.", "Real practice.\nZero real-world risk.", mint)),
        (3.0, full(height, "WORKING AT HEIGHT", "DECISIONS\nUNDER PRESSURE.", "Practice procedures\nwhere mistakes matter.", lime)),
        (3.0, full(forklift, "WAREHOUSE SAFETY", "SKILLS THAT\nSTAY READY.", "Repeat. Measure. Improve.", mint)),
        (3.0, split_render),
        (3.5, system_render),
        (3.0, cta),
    ]


def premium_scenes(assets: dict[str, Image.Image]) -> list[tuple[float, object]]:
    paper = "#F3F6F3"
    ink = "#111A24"
    teal = "#159A92"
    orange = "#FF6B45"

    def editorial(source: Image.Image, number: str, label: str, title: str, copy: str, focus_x: float = 0.5):
        photo = rounded_photo(source, (940, 930), 28, focus_x)
        def render(t: float, duration: float) -> Image.Image:
            image = Image.new("RGBA", (WIDTH, HEIGHT), paper)
            draw = ImageDraw.Draw(image)
            brand(image, light=False)
            draw.text((70, 245), number, font=font(24, "semibold"), fill=teal)
            animated_text(image, title, (70, 305), 64, ink, t / 0.62)
            image.alpha_composite(photo, (70, 590))
            draw = ImageDraw.Draw(image)
            pill(draw, (100, 1435, 420, 1497), label, ink, "#FFFFFF", 20)
            draw.multiline_text((70, 1575), copy, font=font(31, "semibold"), fill=ink, spacing=7)
            return image
        return render

    def intro(t: float, duration: float) -> Image.Image:
        image = Image.new("RGBA", (WIDTH, HEIGHT), paper)
        draw = ImageDraw.Draw(image)
        brand(image, light=False)
        draw.text((70, 290), "SAFETY TRAINING / REIMAGINED", font=font(22, "semibold"), fill=teal)
        animated_text(image, "CONFIDENCE\nBEFORE THE\nREAL MOMENT.", (70, 390), 76, ink, t / 0.65)
        draw.rectangle((70, 760, 285, 771), fill=orange)
        image.alpha_composite(rounded_photo(assets["first_aid"], (940, 810), 34, 0.52), (70, 880))
        return image

    def proof(t: float, duration: float) -> Image.Image:
        image = Image.new("RGBA", (WIDTH, HEIGHT), paper)
        draw = ImageDraw.Draw(image)
        brand(image, light=False)
        animated_text(image, "MORE THAN\nA COURSE.", (70, 280), 74, ink, t / 0.6)
        draw.text((70, 585), "A complete safety record for every worker.", font=font(29, "semibold"), fill="#53616D")
        items = [("01", "ASSIGNED", "Right course. Right worker."), ("02", "MEASURED", "Progress visible in real time."), ("03", "CERTIFIED", "Proof that travels with the team.")]
        for index, (number, heading, copy) in enumerate(items):
            y = 760 + index * 285
            draw.line((70, y, 1010, y), fill="#CAD4D1", width=2)
            draw.text((70, y + 50), number, font=font(25, "bold"), fill=teal)
            draw.text((180, y + 38), heading, font=font(38, "bold"), fill=ink)
            draw.text((180, y + 100), copy, font=font(27), fill="#53616D")
        return image

    def cta(t: float, duration: float) -> Image.Image:
        image = Image.new("RGBA", (WIDTH, HEIGHT), paper)
        draw = ImageDraw.Draw(image)
        draw.rectangle((0, 0, 24, HEIGHT), fill=teal)
        draw_logo(draw, 432, 260, 2.25, inverted=False)
        draw.text((WIDTH // 2, 650), "VR ACADEMY", font=font(73, "bold"), fill=ink, anchor="mm")
        draw.multiline_text((WIDTH // 2, 840), "Prepared people.\nStronger teams.", font=font(48, "semibold"), fill=ink, spacing=11, anchor="ma", align="center")
        draw.rounded_rectangle((170, 1250, 910, 1380), radius=65, fill=teal)
        draw.text((WIDTH // 2, 1315), "Discover vracademy.io", font=font(38, "bold"), fill="#FFFFFF", anchor="mm")
        draw.text((WIDTH // 2, 1600), "IMMERSIVE SAFETY TRAINING", font=font(23, "semibold"), fill=orange, anchor="mm")
        return image

    return [
        (3.0, intro),
        (3.4, editorial(assets["radioactive"], "01", "PRECISION", "PRACTICE THE\nCRITICAL STEPS.", "Build calm, repeatable responses\nbefore entering a high-risk environment.", 0.50)),
        (3.4, editorial(assets["confined"], "02", "READINESS", "TRAIN WHERE\nRISK IS REAL.", "Immersive scenarios turn procedures\ninto confident action.", 0.48)),
        (3.4, editorial(assets["first_aid"], "03", "RESPONSE", "MAKE EVERY\nSECOND COUNT.", "Practice decisions that protect people\nwhen pressure is highest.", 0.52)),
        (3.8, proof),
        (3.0, cta),
    ]


def platform_scenes(assets: dict[str, Image.Image]) -> list[tuple[float, object]]:
    ink = "#0F1720"
    panel = "#17232E"
    teal = "#5CE3D3"
    blue = "#76A8FF"

    def shell() -> tuple[Image.Image, ImageDraw.ImageDraw]:
        image = Image.new("RGBA", (WIDTH, HEIGHT), ink)
        draw = ImageDraw.Draw(image)
        brand(image, light=True)
        draw.rounded_rectangle((55, 190, 1025, 1780), radius=36, fill=panel, outline="#2B3B48", width=2)
        return image, draw

    def intro(t: float, duration: float) -> Image.Image:
        image, draw = shell()
        pill(draw, (90, 245, 330, 307), "ONE PLATFORM", teal, ink, 20)
        animated_text(image, "EVERY WORKER.\nEVERY COURSE.\nONE CLEAR VIEW.", (90, 390), 67, "#FFFFFF", t / 0.65)
        draw.rounded_rectangle((90, 980, 990, 1210), radius=28, fill="#21303C")
        draw.text((130, 1025), "TEAM READINESS", font=font(22, "semibold"), fill="#A9BAC6")
        draw.text((130, 1095), "92%", font=font(66, "bold"), fill=teal)
        draw.arc((730, 1010, 920, 1200), 0, 331, fill=teal, width=20)
        draw.text((825, 1105), "92", font=font(36, "bold"), fill="#FFFFFF", anchor="mm")
        draw.text((90, 1645), "TRAINING OPERATIONS / SIMPLIFIED", font=font(22, "semibold"), fill=blue)
        return image

    course_photos = [
        (assets["height"], "Working at heights", "ASSIGNED"),
        (assets["forklift"], "Forklift safety", "IN PROGRESS"),
        (assets["electrical"], "Electrical safety", "COMPLETED"),
    ]

    def catalog(t: float, duration: float) -> Image.Image:
        image, draw = shell()
        draw.text((90, 250), "ASSIGNED COURSES", font=font(25, "semibold"), fill=teal)
        animated_text(image, "THE RIGHT TRAINING.\nALREADY IN MOTION.", (90, 330), 58, "#FFFFFF", t / 0.55)
        for index, (source, label, status) in enumerate(course_photos):
            y = 690 + index * 320
            image.alpha_composite(rounded_photo(source, (250, 250), 24, 0.5), (90, y))
            draw = ImageDraw.Draw(image)
            draw.text((380, y + 32), label, font=font(31, "semibold"), fill="#FFFFFF")
            draw.text((380, y + 92), "Immersive safety scenario", font=font(24), fill="#A9BAC6")
            color = teal if status == "COMPLETED" else blue
            pill(draw, (380, y + 155, 680, y + 215), status, color, ink, 18)
        return image

    def progress(t: float, duration: float) -> Image.Image:
        image, draw = shell()
        draw.text((90, 250), "LIVE PROGRESS", font=font(25, "semibold"), fill=teal)
        animated_text(image, "KNOW WHO IS\nREADY.", (90, 335), 67, "#FFFFFF", t / 0.55)
        percent = round(92 * ease(t / 1.15))
        draw.arc((260, 750, 820, 1310), -90, -90 + round(360 * percent / 100), fill=teal, width=34)
        draw.arc((260, 750, 820, 1310), -90 + round(360 * percent / 100), 270, fill="#2B3B48", width=34)
        draw.text((540, 1005), f"{percent}%", font=font(93, "bold"), fill="#FFFFFF", anchor="mm")
        draw.text((540, 1115), "TEAM READINESS", font=font(24, "semibold"), fill="#A9BAC6", anchor="mm")
        draw.text((90, 1530), "Completion, deadlines and results", font=font(30, "semibold"), fill="#FFFFFF")
        draw.text((90, 1580), "in one reliable record.", font=font(30), fill="#A9BAC6")
        return image

    def certificate(t: float, duration: float) -> Image.Image:
        image, draw = shell()
        draw.text((90, 250), "VERIFIED CERTIFICATES", font=font(25, "semibold"), fill=teal)
        animated_text(image, "PROOF THAT\nSTAYS WITH THEM.", (90, 335), 67, "#FFFFFF", t / 0.55)
        draw.rounded_rectangle((105, 760, 975, 1360), radius=26, fill="#F5F8F7")
        draw.rectangle((105, 760, 975, 778), fill=teal)
        draw_logo(draw, 160, 835, 0.80, inverted=False)
        draw.text((540, 965), "CERTIFICATE", font=font(48, "bold"), fill=ink, anchor="mm")
        draw.text((540, 1040), "OF COMPLETION", font=font(23, "semibold"), fill="#516371", anchor="mm")
        draw.text((540, 1150), "VERIFIED TRAINING RECORD", font=font(25, "semibold"), fill=ink, anchor="mm")
        draw.line((250, 1215, 830, 1215), fill="#B9C8C5", width=2)
        draw.text((540, 1280), "VR ACADEMY", font=font(24, "bold"), fill="#159A92", anchor="mm")
        return image

    def cta(t: float, duration: float) -> Image.Image:
        image = Image.new("RGBA", (WIDTH, HEIGHT), ink)
        draw = ImageDraw.Draw(image)
        draw.rounded_rectangle((100, 170, 980, 1750), radius=52, fill=panel, outline="#2B3B48", width=2)
        draw_logo(draw, 432, 300, 2.25, inverted=True)
        draw.text((540, 700), "VR ACADEMY", font=font(74, "bold"), fill="#FFFFFF", anchor="mm")
        draw.multiline_text((540, 870), "Train. Track.\nProve readiness.", font=font(50, "semibold"), fill="#FFFFFF", spacing=11, anchor="ma", align="center")
        draw.rounded_rectangle((185, 1280, 895, 1410), radius=65, fill=teal)
        draw.text((540, 1345), "vracademy.io", font=font(42, "bold"), fill=ink, anchor="mm")
        draw.text((540, 1580), "BUILT FOR MODERN SAFETY TEAMS", font=font(21, "semibold"), fill=blue, anchor="mm")
        return image

    return [(2.8, intro), (3.7, catalog), (3.4, progress), (3.4, certificate), (3.2, cta)]


def main() -> None:
    assets = load_assets()
    render_video("VR-Academy-Modern-01-Energetic-18s", energetic_scenes(assets), {"bpm": 124, "seed": 101, "energy": 1.0, "airy": False})
    render_video("VR-Academy-Modern-02-Premium-20s", premium_scenes(assets), {"bpm": 102, "seed": 202, "energy": 0.68, "airy": True})
    render_video("VR-Academy-Modern-03-Platform-16s", platform_scenes(assets), {"bpm": 116, "seed": 303, "energy": 0.86, "airy": False})


if __name__ == "__main__":
    main()

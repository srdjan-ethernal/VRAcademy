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
DURATION = 25.0

INK = "#17202A"
MUTED = "#536574"
TEAL = "#159A92"
TEAL_LIGHT = "#8FE0D4"
WHITE = "#FFFFFF"
PALE = "#F4F8F8"
RED = "#E43C32"
YELLOW = "#E7AF16"

ASSETS = ROOT / "assets"
OUT_DIR = ROOT / "outputs" / "promo-video"
OUT_DIR.mkdir(parents=True, exist_ok=True)

VIDEO_ONLY = OUT_DIR / "vr-academy-social-promo-video-only.mp4"
AUDIO_FILE = OUT_DIR / "vr-academy-social-promo-audio.wav"
OUTPUT = OUT_DIR / "VR-Academy-Social-Promo-25s-Vertical.mp4"
COVER = OUT_DIR / "VR-Academy-Social-Promo-cover.jpg"

FONT_REGULAR = Path("C:/Windows/Fonts/segoeui.ttf")
FONT_SEMIBOLD = Path("C:/Windows/Fonts/seguisb.ttf")
FONT_BOLD = Path("C:/Windows/Fonts/segoeuib.ttf")


def font(size: int, weight: str = "regular") -> ImageFont.FreeTypeFont:
    source = {
        "regular": FONT_REGULAR,
        "semibold": FONT_SEMIBOLD,
        "bold": FONT_BOLD,
    }[weight]
    return ImageFont.truetype(str(source), size)


def ease_out(value: float) -> float:
    value = max(0.0, min(1.0, value))
    return 1 - (1 - value) ** 3


def ease_in_out(value: float) -> float:
    value = max(0.0, min(1.0, value))
    return value * value * (3 - 2 * value)


def fade_alpha(local_time: float, duration: float, edge: float = 0.38) -> float:
    fade_in = min(1.0, local_time / edge)
    fade_out = min(1.0, (duration - local_time) / edge)
    return max(0.0, min(fade_in, fade_out))


def cover_image(image: Image.Image, size: tuple[int, int], focus_x: float = 0.5, focus_y: float = 0.5) -> Image.Image:
    target_w, target_h = size
    scale = max(target_w / image.width, target_h / image.height)
    resized = image.resize((round(image.width * scale), round(image.height * scale)), Image.Resampling.LANCZOS)
    left = round((resized.width - target_w) * focus_x)
    top = round((resized.height - target_h) * focus_y)
    left = max(0, min(left, resized.width - target_w))
    top = max(0, min(top, resized.height - target_h))
    return resized.crop((left, top, left + target_w, top + target_h))


def rounded_image(image: Image.Image, size: tuple[int, int], radius: int, focus_x: float = 0.5) -> Image.Image:
    fitted = cover_image(image, size, focus_x=focus_x)
    mask = Image.new("L", size, 0)
    ImageDraw.Draw(mask).rounded_rectangle((0, 0, size[0], size[1]), radius=radius, fill=255)
    result = Image.new("RGBA", size, (0, 0, 0, 0))
    result.paste(fitted.convert("RGBA"), (0, 0), mask)
    return result


def draw_logo(draw: ImageDraw.ImageDraw, x: int, y: int, scale: float = 1.0, dark: bool = True) -> None:
    box = round(96 * scale)
    radius = round(18 * scale)
    background = INK if dark else WHITE
    draw.rounded_rectangle((x, y, x + box, y + box), radius=radius, fill=background)
    width = max(4, round(8 * scale))
    draw.line((x + 22 * scale, y + 34 * scale, x + 36 * scale, y + 62 * scale), fill=WHITE if dark else INK, width=width)
    draw.line((x + 36 * scale, y + 62 * scale, x + 50 * scale, y + 34 * scale), fill=TEAL_LIGHT if dark else TEAL, width=width)
    draw.text((x + 54 * scale, y + 27 * scale), "R", font=font(round(39 * scale), "bold"), fill=WHITE if dark else INK)
    draw.line((x + 18 * scale, y + 75 * scale, x + 78 * scale, y + 75 * scale), fill=TEAL_LIGHT if dark else TEAL, width=max(2, round(4 * scale)))


def brand_lockup(image: Image.Image, x: int, y: int, scale: float = 1.0, dark_icon: bool = True, text_color: str = INK) -> None:
    draw = ImageDraw.Draw(image)
    draw_logo(draw, x, y, scale, dark=dark_icon)
    draw.text((x + round(118 * scale), y + round(14 * scale)), "VR", font=font(round(35 * scale), "bold"), fill=text_color)
    draw.text((x + round(118 * scale), y + round(52 * scale)), "ACADEMY", font=font(round(22 * scale), "semibold"), fill=text_color)


def draw_text_slide(image: Image.Image, position: tuple[int, int], text: str, size: int, fill: str, progress: float, weight: str = "bold", max_width: int = 900) -> None:
    x, y = position
    y += round(34 * (1 - ease_out(progress)))
    alpha = round(255 * ease_out(progress))
    rgba = Image.new("RGBA", (max_width, size * 5), (0, 0, 0, 0))
    layer_draw = ImageDraw.Draw(rgba)
    layer_draw.multiline_text((0, 0), text, font=font(size, weight), fill=fill + f"{alpha:02X}", spacing=8)
    image.alpha_composite(rgba, (x, y))


def base_light() -> Image.Image:
    image = Image.new("RGBA", (WIDTH, HEIGHT), PALE)
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, WIDTH, 12), fill=TEAL)
    draw.ellipse((-260, 1450, 520, 2230), fill="#E4F4F1")
    return image


def scene_intro(t: float, duration: float, hero: Image.Image) -> Image.Image:
    background = cover_image(hero, (WIDTH, HEIGHT), focus_x=0.73).convert("RGBA")
    overlay = Image.new("RGBA", (WIDTH, HEIGHT), (244, 248, 248, 0))
    overlay_draw = ImageDraw.Draw(overlay)
    overlay_draw.rectangle((0, 0, WIDTH, HEIGHT), fill=(244, 248, 248, 88))
    overlay_draw.rectangle((0, 0, WIDTH, 720), fill=(244, 248, 248, 235))
    overlay_draw.rectangle((0, 1450, WIDTH, HEIGHT), fill=(23, 32, 42, 220))
    background.alpha_composite(overlay)
    brand_lockup(background, 70, 90, 0.9)
    progress = ease_out(min(1.0, t / 0.75))
    draw = ImageDraw.Draw(background)
    draw_text_slide(background, (70, 310), "TRAIN BEFORE\nIT MATTERS.", 82, INK, progress, max_width=930)
    draw.rectangle((70, 530, 260, 540), fill=TEAL)
    draw.text((70, 570), "IMMERSIVE SAFETY TRAINING", font=font(28, "semibold"), fill=MUTED)
    draw.text((70, 1570), "Real practice.\nZero real-world risk.", font=font(56, "bold"), fill=WHITE, spacing=10)
    draw.text((70, 1750), "VR ACADEMY", font=font(24, "semibold"), fill=TEAL_LIGHT)
    return background


def scene_feature(t: float, duration: float, source: Image.Image, number: str, title: str, copy: str, accent: str, focus_x: float) -> Image.Image:
    image = base_light()
    draw = ImageDraw.Draw(image)
    brand_lockup(image, 70, 72, 0.64)
    progress = ease_out(min(1.0, t / 0.65))
    draw.text((70, 250), number, font=font(24, "semibold"), fill=accent)
    draw_text_slide(image, (70, 300), title, 68, INK, progress, max_width=930)
    card = rounded_image(source, (940, 610), 28, focus_x=focus_x)
    card_y = 490 + round(22 * (1 - ease_in_out(min(1.0, t / duration))))
    shadow = Image.new("RGBA", (960, 630), (0, 0, 0, 0))
    ImageDraw.Draw(shadow).rounded_rectangle((10, 10, 950, 620), radius=32, fill=(23, 32, 42, 32))
    shadow = shadow.filter(ImageFilter.GaussianBlur(18))
    image.alpha_composite(shadow, (60, card_y + 16))
    image.alpha_composite(card, (70, card_y))
    draw = ImageDraw.Draw(image)
    draw.rectangle((70, 1160, 230, 1170), fill=accent)
    draw.multiline_text((70, 1220), copy, font=font(45, "semibold"), fill=INK, spacing=8)
    draw.text((70, 1480), "Practice decisions, procedures and response", font=font(27), fill=MUTED)
    draw.text((70, 1525), "before entering a real high-risk environment.", font=font(27), fill=MUTED)
    draw.rounded_rectangle((70, 1660, 420, 1730), radius=35, fill=INK)
    draw.text((105, 1676), "VR SAFETY SCENARIO", font=font(21, "semibold"), fill=WHITE)
    return image


def scene_catalog(t: float, duration: float, sources: list[tuple[Image.Image, str, str]]) -> Image.Image:
    image = base_light()
    draw = ImageDraw.Draw(image)
    brand_lockup(image, 70, 72, 0.64)
    progress = ease_out(min(1.0, t / 0.7))
    draw_text_slide(image, (70, 255), "MORE RISKS.\nONE PLATFORM.", 68, INK, progress, max_width=940)
    positions = [(70, 560), (550, 560), (70, 1010), (550, 1010)]
    for index, ((source, label, accent), (x, y)) in enumerate(zip(sources, positions)):
        item_progress = ease_out(max(0.0, min(1.0, (t - 0.15 * index) / 0.75)))
        y_offset = round(25 * (1 - item_progress))
        card = rounded_image(source, (460, 315), 22, focus_x=0.5)
        image.alpha_composite(card, (x, y + y_offset))
        draw = ImageDraw.Draw(image)
        draw.rounded_rectangle((x + 16, y + 245 + y_offset, x + 444, y + 299 + y_offset), radius=16, fill=(23, 32, 42, 220))
        draw.ellipse((x + 32, y + 262 + y_offset, x + 50, y + 280 + y_offset), fill=accent)
        draw.text((x + 66, y + 254 + y_offset), label, font=font(21, "semibold"), fill=WHITE)
    draw = ImageDraw.Draw(image)
    draw.text((70, 1450), "A growing catalog of immersive training", font=font(38, "semibold"), fill=INK)
    draw.text((70, 1510), "for industrial, laboratory and field teams.", font=font(31), fill=MUTED)
    return image


def scene_platform(t: float, duration: float, hero: Image.Image) -> Image.Image:
    image = cover_image(hero, (WIDTH, HEIGHT), focus_x=0.64).convert("RGBA")
    image = ImageEnhance.Brightness(image).enhance(0.55)
    overlay = Image.new("RGBA", (WIDTH, HEIGHT), (23, 32, 42, 135))
    image.alpha_composite(overlay)
    brand_lockup(image, 70, 80, 0.68, dark_icon=False, text_color=WHITE)
    draw = ImageDraw.Draw(image)
    progress = ease_out(min(1.0, t / 0.7))
    draw_text_slide(image, (70, 330), "ASSIGN.\nTRACK.\nCERTIFY.", 78, WHITE, progress, max_width=930)
    items = [
        ("01", "Assign courses"),
        ("02", "Track completion"),
        ("03", "Issue certificates"),
    ]
    for index, (number, label) in enumerate(items):
        y = 920 + index * 155
        reveal = ease_out(max(0.0, min(1.0, (t - 0.25 * index) / 0.7)))
        x = 70 + round(40 * (1 - reveal))
        draw.rounded_rectangle((x, y, x + 850, y + 112), radius=24, fill=(255, 255, 255, 225))
        draw.text((x + 28, y + 28), number, font=font(25, "bold"), fill=TEAL)
        draw.text((x + 115, y + 24), label, font=font(36, "semibold"), fill=INK)
    draw.text((70, 1530), "One clear record for every worker.", font=font(34, "semibold"), fill=WHITE)
    return image


def scene_cta(t: float, duration: float) -> Image.Image:
    image = Image.new("RGBA", (WIDTH, HEIGHT), INK)
    draw = ImageDraw.Draw(image)
    draw.rectangle((0, 0, WIDTH, 14), fill=TEAL_LIGHT)
    draw.ellipse((-350, 1200, 650, 2200), fill="#203541")
    draw.ellipse((700, -260, 1320, 360), fill="#1A474A")
    progress = ease_out(min(1.0, t / 0.75))
    draw_logo(draw, 422, 240, 2.45, dark=False)
    title = "VR ACADEMY"
    title_box = draw.textbbox((0, 0), title, font=font(76, "bold"))
    draw.text(((WIDTH - (title_box[2] - title_box[0])) / 2, 590), title, font=font(76, "bold"), fill=WHITE)
    draw.rectangle((390, 705, 690, 716), fill=TEAL_LIGHT)
    message = "Immersive safety training\nfor modern teams."
    box = draw.multiline_textbbox((0, 0), message, font=font(47, "semibold"), spacing=12, align="center")
    draw.multiline_text(((WIDTH - (box[2] - box[0])) / 2, 790 + round(28 * (1 - progress))), message, font=font(47, "semibold"), fill=WHITE, spacing=12, align="center")
    draw.rounded_rectangle((185, 1190, 895, 1312), radius=61, fill=TEAL_LIGHT)
    url = "vracademy.io"
    url_box = draw.textbbox((0, 0), url, font=font(43, "bold"))
    draw.text(((WIDTH - (url_box[2] - url_box[0])) / 2, 1224), url, font=font(43, "bold"), fill=INK)
    draw.text((WIDTH // 2, 1485), "TRAIN SAFER. PROVE MORE.", font=font(25, "semibold"), fill=TEAL_LIGHT, anchor="ma")
    return image


def crossfade(first: Image.Image, second: Image.Image, amount: float) -> Image.Image:
    return Image.blend(first.convert("RGB"), second.convert("RGB"), ease_in_out(amount)).convert("RGBA")


def build_audio() -> None:
    sample_rate = 44100
    total_samples = int(DURATION * sample_rate)
    time = np.arange(total_samples, dtype=np.float64) / sample_rate
    left = np.zeros(total_samples, dtype=np.float64)
    right = np.zeros(total_samples, dtype=np.float64)
    rng = np.random.default_rng(20261024)

    def add_stereo(start_time: float, signal: np.ndarray, pan: float = 0.0) -> None:
        start = max(0, int(start_time * sample_rate))
        length = min(len(signal), total_samples - start)
        if length <= 0:
            return
        left_gain = math.sqrt((1 - pan) / 2)
        right_gain = math.sqrt((1 + pan) / 2)
        left[start : start + length] += signal[:length] * left_gain
        right[start : start + length] += signal[:length] * right_gain

    progression = [
        (110.00, (220.00, 261.63, 329.63)),
        (87.31, (174.61, 220.00, 261.63)),
        (65.41, (196.00, 261.63, 329.63)),
        (98.00, (196.00, 246.94, 293.66)),
    ]
    chord_length = 2.0
    for chord_index, (start, _) in enumerate((i * chord_length, (i + 1) * chord_length) for i in range(13)):
        root, chord = progression[chord_index % len(progression)]
        length = min(int(chord_length * sample_rate), total_samples - int(start * sample_rate))
        if length <= 0:
            continue
        local = np.arange(length) / sample_rate
        attack = np.minimum(1.0, local / 0.22)
        release = np.minimum(1.0, (chord_length - local) / 0.30)
        envelope = attack * release
        left_pad = sum(
            np.sin(2 * np.pi * frequency * local) + 0.22 * np.sin(2 * np.pi * frequency * 2 * local)
            for frequency in chord
        ) / len(chord)
        right_pad = sum(
            np.sin(2 * np.pi * frequency * 1.003 * local + 0.18) + 0.22 * np.sin(2 * np.pi * frequency * 1.997 * local)
            for frequency in chord
        ) / len(chord)
        position = int(start * sample_rate)
        left[position : position + length] += 0.105 * envelope * left_pad
        right[position : position + length] += 0.105 * envelope * right_pad

        bass_length = min(int(0.55 * sample_rate), total_samples - position)
        bass_time = np.arange(bass_length) / sample_rate
        bass = (
            np.sin(2 * np.pi * root * bass_time)
            + 0.18 * np.sin(2 * np.pi * root * 2 * bass_time)
        ) * np.exp(-2.8 * bass_time)
        for offset in (0.0, 1.0):
            add_stereo(start + offset, 0.19 * bass)

        arpeggio = (chord[0], chord[1], chord[2], chord[1], chord[0], chord[1], chord[2], chord[1])
        for step, note in enumerate(arpeggio):
            note_length = int(0.32 * sample_rate)
            note_time = np.arange(note_length) / sample_rate
            pluck = (
                np.sin(2 * np.pi * note * 2 * note_time)
                + 0.28 * np.sin(2 * np.pi * note * 4 * note_time)
            ) * np.exp(-9.5 * note_time)
            add_stereo(start + step * 0.25, 0.085 * pluck, -0.35 if step % 2 == 0 else 0.35)

    beat = 0.5
    for beat_index, beat_time in enumerate(np.arange(0, 24.5, beat)):
        kick_length = int(0.22 * sample_rate)
        kick_time = np.arange(kick_length) / sample_rate
        kick_phase = 2 * np.pi * (70 * kick_time - 28 * kick_time**2)
        kick = np.sin(kick_phase) * np.exp(-19 * kick_time)
        if beat_index % 2 == 0:
            add_stereo(beat_time, 0.32 * kick)

        if beat_index % 4 in (1, 3):
            snare_length = int(0.16 * sample_rate)
            snare_time = np.arange(snare_length) / sample_rate
            noise = rng.normal(0, 1, snare_length)
            snare = noise * np.exp(-24 * snare_time) + 0.25 * np.sin(2 * np.pi * 180 * snare_time) * np.exp(-18 * snare_time)
            add_stereo(beat_time, 0.075 * snare, 0.08)

    for hat_index, hat_time in enumerate(np.arange(0.25, 24.5, 0.25)):
        hat_length = int(0.055 * sample_rate)
        hat_time_axis = np.arange(hat_length) / sample_rate
        hat = rng.normal(0, 1, hat_length) * np.exp(-58 * hat_time_axis)
        add_stereo(hat_time, 0.018 * hat, -0.42 if hat_index % 2 == 0 else 0.42)

    for transition_time in (2.8, 7.5, 12.2, 16.7, 20.8):
        swell_length = int(0.62 * sample_rate)
        swell_time = np.arange(swell_length) / sample_rate
        swell = np.sin(2 * np.pi * (340 * swell_time + 520 * swell_time**2)) * np.sin(np.pi * swell_time / 0.62) ** 2
        add_stereo(transition_time - 0.32, 0.055 * swell, 0.25)

    audio = np.column_stack((left, right))
    fade = int(0.65 * sample_rate)
    audio[:fade] *= np.linspace(0, 1, fade)[:, None]
    audio[-fade:] *= np.linspace(1, 0, fade)[:, None]
    peak = max(0.001, np.max(np.abs(audio)))
    pcm = np.int16(np.clip(audio / peak * 0.82, -1, 1) * 32767)

    with wave.open(str(AUDIO_FILE), "wb") as output:
        output.setnchannels(2)
        output.setsampwidth(2)
        output.setframerate(sample_rate)
        output.writeframes(pcm.tobytes())


def replace_audio() -> None:
    if not OUTPUT.exists():
        raise FileNotFoundError(f"Video does not exist: {OUTPUT}")

    build_audio()
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    replacement = OUT_DIR / "vr-academy-social-promo-remixed.mp4"
    subprocess.run(
        [
            ffmpeg,
            "-y",
            "-i",
            str(OUTPUT),
            "-i",
            str(AUDIO_FILE),
            "-map",
            "0:v:0",
            "-map",
            "1:a:0",
            "-c:v",
            "copy",
            "-c:a",
            "aac",
            "-b:a",
            "192k",
            "-shortest",
            "-movflags",
            "+faststart",
            str(replacement),
        ],
        check=True,
        capture_output=True,
    )
    os.replace(replacement, OUTPUT)
    AUDIO_FILE.unlink(missing_ok=True)
    print(OUTPUT)


def main() -> None:
    hero = Image.open(ASSETS / "hero-vr-training.png").convert("RGB")
    fire = Image.open(ASSETS / "fire-protection-vr.png").convert("RGB")
    radioactive = Image.open(ASSETS / "radioactive-materials-vr.png").convert("RGB")
    chemical = Image.open(ASSETS / "chemical-waste-vr.png").convert("RGB")
    biomedical = Image.open(ASSETS / "biomedical-waste-vr.png").convert("RGB")

    scenes = [
        (0.0, 2.8, lambda t, d: scene_intro(t, d, hero)),
        (2.8, 7.5, lambda t, d: scene_feature(t, d, fire, "01 / CORE SCENARIO", "FIRE\nPROTECTION", "Build the right response\nbefore the alarm is real.", RED, 0.52)),
        (7.5, 12.2, lambda t, d: scene_feature(t, d, radioactive, "02 / CORE SCENARIO", "RADIOACTIVE\nMATERIALS", "Practice precision where\nthere is no room for error.", YELLOW, 0.49)),
        (12.2, 16.7, lambda t, d: scene_catalog(t, d, [(fire, "Fire protection", RED), (radioactive, "Radioactive materials", YELLOW), (chemical, "Chemical waste", "#2D67E8"), (biomedical, "Biomedical waste", "#159A92")])),
        (16.7, 20.8, lambda t, d: scene_platform(t, d, hero)),
        (20.8, 25.0, lambda t, d: scene_cta(t, d)),
    ]

    os.environ["IMAGEIO_FFMPEG_EXE"] = imageio_ffmpeg.get_ffmpeg_exe()
    writer = imageio.get_writer(
        VIDEO_ONLY,
        fps=FPS,
        codec="libx264",
        quality=8,
        macro_block_size=1,
        pixelformat="yuv420p",
        ffmpeg_params=["-movflags", "+faststart", "-profile:v", "high"],
    )

    transition = 0.34
    cover_frame = None
    for frame_index in range(round(DURATION * FPS)):
        absolute_time = frame_index / FPS
        scene_index = next(index for index, (start, end, _) in enumerate(scenes) if start <= absolute_time < end)
        start, end, renderer = scenes[scene_index]
        local_time = absolute_time - start
        frame = renderer(local_time, end - start)
        if scene_index < len(scenes) - 1 and end - absolute_time < transition:
            next_start, next_end, next_renderer = scenes[scene_index + 1]
            next_frame = next_renderer(absolute_time - next_start, next_end - next_start)
            frame = crossfade(frame, next_frame, 1 - (end - absolute_time) / transition)
        if cover_frame is None and absolute_time >= 21.5:
            cover_frame = frame.convert("RGB")
        writer.append_data(np.asarray(frame.convert("RGB")))
    writer.close()

    build_audio()
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    subprocess.run(
        [
            ffmpeg,
            "-y",
            "-i",
            str(VIDEO_ONLY),
            "-i",
            str(AUDIO_FILE),
            "-c:v",
            "copy",
            "-c:a",
            "aac",
            "-b:a",
            "192k",
            "-shortest",
            "-movflags",
            "+faststart",
            str(OUTPUT),
        ],
        check=True,
        capture_output=True,
    )

    if cover_frame is not None:
        cover_frame.save(COVER, quality=94, optimize=True)

    VIDEO_ONLY.unlink(missing_ok=True)
    AUDIO_FILE.unlink(missing_ok=True)
    print(OUTPUT)


if __name__ == "__main__":
    if "--audio-only" in sys.argv:
        replace_audio()
    else:
        main()

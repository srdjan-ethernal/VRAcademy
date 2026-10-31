from __future__ import annotations

import os
import subprocess
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
TOOLS = ROOT / ".video-tools"
sys.path.insert(0, str(TOOLS))

import imageio_ffmpeg
from PIL import Image, ImageDraw, ImageFont


WIDTH = 1920
HEIGHT = 1080
SOURCE_DIR = ROOT / "outputs" / "promo-video" / "modern"
OUT_DIR = ROOT / "outputs" / "promo-video" / "horizontal"
OUT_DIR.mkdir(parents=True, exist_ok=True)

FONT_REGULAR = Path("C:/Windows/Fonts/segoeui.ttf")
FONT_SEMIBOLD = Path("C:/Windows/Fonts/seguisb.ttf")
FONT_BOLD = Path("C:/Windows/Fonts/segoeuib.ttf")


def font(size: int, weight: str = "regular") -> ImageFont.FreeTypeFont:
    source = {"regular": FONT_REGULAR, "semibold": FONT_SEMIBOLD, "bold": FONT_BOLD}[weight]
    return ImageFont.truetype(str(source), size)


def draw_logo(draw: ImageDraw.ImageDraw, x: int, y: int, scale: float, inverted: bool) -> None:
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


def create_panel(path: Path, style: dict[str, object]) -> None:
    image = Image.new("RGBA", (WIDTH, HEIGHT), (0, 0, 0, 0))
    draw = ImageDraw.Draw(image)
    panel_fill = str(style["panel"])
    text = str(style["text"])
    muted = str(style["muted"])
    accent = str(style["accent"])
    dark = bool(style["dark"])

    draw.rounded_rectangle((790, 62, 1855, 1018), radius=42, fill=panel_fill, outline=str(style["border"]), width=2)
    draw_logo(draw, 875, 130, 1.0, inverted=not dark)
    draw.text((995, 150), "VR", font=font(35, "bold"), fill=text)
    draw.text((995, 194), "ACADEMY", font=font(22, "semibold"), fill=text)
    draw.rounded_rectangle((875, 300, 1185, 354), radius=27, fill=accent)
    draw.text((1030, 327), str(style["eyebrow"]), font=font(18, "semibold"), fill=str(style["accent_text"]), anchor="mm")
    draw.multiline_text((875, 420), str(style["title"]), font=font(66, "bold"), fill=text, spacing=5)
    draw.multiline_text((875, 650), str(style["copy"]), font=font(30, "semibold"), fill=muted, spacing=8)
    draw.rounded_rectangle((875, 835, 1515, 935), radius=50, fill=accent)
    draw.text((1195, 885), "vracademy.io", font=font(35, "bold"), fill=str(style["accent_text"]), anchor="mm")
    image.save(path)


def create_cover(video: Path, cover: Path, time: float = 2.0) -> None:
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    subprocess.run(
        [ffmpeg, "-y", "-hide_banner", "-loglevel", "error", "-ss", str(time), "-i", str(video), "-frames:v", "1", "-q:v", "2", str(cover)],
        check=True,
    )


def create_version(source: Path, output: Path, style: dict[str, object]) -> None:
    panel = OUT_DIR / f"{output.stem}-panel.png"
    create_panel(panel, style)
    ffmpeg = imageio_ffmpeg.get_ffmpeg_exe()
    filter_graph = (
        "[0:v]split=2[background][foreground];"
        "[background]scale=1920:1080:force_original_aspect_ratio=increase,crop=1920:1080,"
        "boxblur=28:12,eq=brightness=-0.34:saturation=0.72[blurred];"
        "[foreground]scale=608:1080[vertical];"
        "[blurred][vertical]overlay=112:0[stage];"
        "[1:v]format=rgba[panel];"
        "[stage][panel]overlay=0:0:shortest=1[video]"
    )
    subprocess.run(
        [
            ffmpeg,
            "-y",
            "-i",
            str(source),
            "-loop",
            "1",
            "-i",
            str(panel),
            "-filter_complex",
            filter_graph,
            "-map",
            "[video]",
            "-map",
            "0:a:0",
            "-c:v",
            "libx264",
            "-preset",
            "medium",
            "-crf",
            "18",
            "-pix_fmt",
            "yuv420p",
            "-c:a",
            "copy",
            "-shortest",
            "-movflags",
            "+faststart",
            str(output),
        ],
        check=True,
        capture_output=True,
    )
    panel.unlink(missing_ok=True)
    create_cover(output, OUT_DIR / f"{output.stem}-cover.jpg")
    print(output)


def main() -> None:
    versions = [
        (
            SOURCE_DIR / "VR-Academy-Modern-01-Energetic-18s.mp4",
            OUT_DIR / "VR-Academy-Modern-01-Energetic-18s-Horizontal.mp4",
            {
                "panel": "#0B1119F2",
                "border": "#394957",
                "text": "#FFFFFF",
                "muted": "#B8C6D0",
                "accent": "#65F6E3",
                "accent_text": "#0B1119",
                "dark": True,
                "eyebrow": "THE NEW STANDARD",
                "title": "SAFETY.\nNOW IMMERSIVE.",
                "copy": "High-risk practice.\nZero real-world risk.",
            },
        ),
        (
            SOURCE_DIR / "VR-Academy-Modern-02-Premium-20s.mp4",
            OUT_DIR / "VR-Academy-Modern-02-Premium-20s-Horizontal.mp4",
            {
                "panel": "#F3F6F3F5",
                "border": "#C8D3CF",
                "text": "#111A24",
                "muted": "#53616D",
                "accent": "#159A92",
                "accent_text": "#FFFFFF",
                "dark": False,
                "eyebrow": "SAFETY REIMAGINED",
                "title": "CONFIDENCE\nBEFORE THE\nREAL MOMENT.",
                "copy": "Prepared people.\nStronger teams.",
            },
        ),
        (
            SOURCE_DIR / "VR-Academy-Modern-03-Platform-16s.mp4",
            OUT_DIR / "VR-Academy-Modern-03-Platform-16s-Horizontal.mp4",
            {
                "panel": "#0F1720F2",
                "border": "#354653",
                "text": "#FFFFFF",
                "muted": "#A9BAC6",
                "accent": "#5CE3D3",
                "accent_text": "#0F1720",
                "dark": True,
                "eyebrow": "ONE PLATFORM",
                "title": "EVERY WORKER.\nONE CLEAR VIEW.",
                "copy": "Assign. Track.\nProve readiness.",
            },
        ),
    ]

    for source, output, style in versions:
        if not source.exists():
            raise FileNotFoundError(source)
        create_version(source, output, style)


if __name__ == "__main__":
    main()

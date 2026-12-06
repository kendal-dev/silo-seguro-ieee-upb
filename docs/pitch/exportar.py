"""Regenera el pitch desde generar-pitch.mjs. Requiere Node, @oai/artifact-tool y Pillow."""
import os
import subprocess
from pathlib import Path
from tempfile import TemporaryDirectory

from PIL import Image

BASE = Path(__file__).resolve().parent


def main():
    with TemporaryDirectory(prefix="silo-pitch-") as preview:
        env = dict(os.environ, PITCH_PREVIEWS=preview)
        node = env.get("PITCH_NODE", "node")
        subprocess.run([node, str(BASE / "generar-pitch.mjs")], check=True, env=env)
        files = sorted(Path(preview).glob("lamina-*.png"))
        images = []
        try:
            for file in files:
                with Image.open(file) as image:
                    images.append(image.convert("RGB"))
            images[0].save(BASE / "silo-seguro-pitch.pdf", save_all=True,
                           append_images=images[1:], resolution=96, quality=95)
        finally:
            for image in images:
                image.close()


if __name__ == "__main__":
    main()


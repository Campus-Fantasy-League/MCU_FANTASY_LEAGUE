"""Copy the league's public club logos into the site's static assets."""

import json
import re
from pathlib import Path
from urllib.request import urlopen

SOURCE = "https://nexliga.onrender.com/api/leagues/mcu-allstar-league"
OUTPUT = Path(__file__).resolve().parents[1] / "FantasyLeague.Web" / "wwwroot" / "images" / "clubs"
MAX_IMAGE_BYTES = 2_000_000


def fetch(url: str) -> bytes:
    with urlopen(url, timeout=30) as response:
        data = response.read(MAX_IMAGE_BYTES + 1)
    if len(data) > MAX_IMAGE_BYTES:
        raise ValueError(f"Image exceeds {MAX_IMAGE_BYTES} bytes")
    return data


def main() -> None:
    league = json.loads(fetch(SOURCE))["league"]
    OUTPUT.mkdir(parents=True, exist_ok=True)
    for team in league["teams"]:
        short_name = team["short_name"].lower()
        if not re.fullmatch(r"[a-z0-9]{2,8}", short_name):
            raise ValueError(f"Invalid club short name: {short_name}")
        url = team.get("logo_url")
        if not url or not url.startswith("https://"):
            raise ValueError(f"Missing HTTPS logo for {short_name}")
        image = fetch(url)
        if not image.startswith(b"\x89PNG\r\n\x1a\n"):
            raise ValueError(f"Expected PNG logo for {short_name}")
        target = OUTPUT / f"{short_name}.png"
        target.write_bytes(image)
        print(f"{short_name}: {len(image)} bytes")


if __name__ == "__main__":
    main()

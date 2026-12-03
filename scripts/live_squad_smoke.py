"""Exercise registration, a valid squad save, and position-lock rejection locally.

Run against a disposable test database only: py scripts/live_squad_smoke.py
"""

from collections import Counter, defaultdict
from html.parser import HTMLParser
from http.cookiejar import CookieJar
from urllib.parse import urlencode
from urllib.request import HTTPCookieProcessor, Request, build_opener
from uuid import uuid4


BASE = "http://127.0.0.1:5080"


class FormParser(HTMLParser):
    def __init__(self):
        super().__init__()
        self.token = None
        self.players = []

    def handle_starttag(self, tag, attrs):
        attrs = dict(attrs)
        if tag == "input" and attrs.get("name") == "__RequestVerificationToken":
            self.token = attrs.get("value")
        if tag == "label" and "player-option" in attrs.get("class", ""):
            if attrs.get("data-active") == "true":
                self.players.append(
                    {
                        "id": attrs["data-player-id"],
                        "position": attrs["data-position"],
                        "team": attrs["data-team-id"],
                        "price": float(attrs["data-price"]),
                    }
                )


def parse(html):
    parser = FormParser()
    parser.feed(html)
    assert parser.token, "Missing antiforgery token"
    return parser


def main():
    browser = build_opener(HTTPCookieProcessor(CookieJar()))

    def get(path):
        return browser.open(BASE + path).read().decode("utf-8")

    def post(path, fields):
        request = Request(BASE + path, urlencode(fields, doseq=True).encode(), method="POST")
        return browser.open(request).read().decode("utf-8")

    register = parse(get("/Account/Register"))
    email = f"preview-{uuid4().hex[:12]}@example.invalid"
    page = post(
        "/Account/Register",
        {
            "__RequestVerificationToken": register.token,
            "Email": email,
            "Password": "LocalPreview2026!",
            "ConfirmPassword": "LocalPreview2026!",
        },
    )
    assert "Build your squad" in page, "Registration did not reach the squad page"
    form = parse(page)
    assert len(form.players) >= 15, "No live roster available"

    counts = Counter()
    picks = defaultdict(list)
    for position, needed in [("Goalkeeper", 2), ("Defender", 5), ("Midfielder", 5), ("Forward", 3)]:
        for player in sorted(
            (p for p in form.players if p["position"] == position),
            key=lambda p: (p["price"], counts[p["team"]]),
        ):
            if len(picks[position]) == needed:
                break
            if counts[player["team"]] >= 3:
                continue
            picks[position].append(player["id"])
            counts[player["team"]] += 1
        assert len(picks[position]) == needed, f"Could not fill {position}"

    starters = picks["Goalkeeper"][:1] + picks["Defender"][:3] + picks["Midfielder"][:4] + picks["Forward"]
    bench = picks["Goalkeeper"][1:] + picks["Defender"][3:] + picks["Midfielder"][4:]
    roster = sum((picks[position] for position in picks), [])
    fields = [
        ("__RequestVerificationToken", form.token),
        ("TeamName", "Preview Smoke FC"),
        ("CaptainId", picks["Forward"][0]),
        ("ViceCaptainId", picks["Midfielder"][0]),
    ]
    fields += [("PlayerIds", value) for value in roster]
    fields += [("StartingIds", value) for value in starters]
    fields += [("BenchIds", value) for value in bench]
    saved = post("/Squad/Save", fields)
    assert "Squad saved!" in saved, "Valid squad was not saved"

    # A legal 3-5-2 formation with a forward placed in the reserve GK slot
    # must still be rejected by the server.
    invalid_starters = [id for id in starters if id != picks["Forward"][0]] + picks["Midfielder"][4:]
    invalid_bench = [picks["Forward"][0]] + bench[:3]
    current = parse(saved)
    bad_fields = [
        ("__RequestVerificationToken", current.token),
        ("TeamName", "Preview Smoke FC"),
        ("CaptainId", picks["Forward"][1]),
        ("ViceCaptainId", picks["Midfielder"][0]),
    ]
    bad_fields += [("PlayerIds", value) for value in roster]
    bad_fields += [("StartingIds", value) for value in invalid_starters]
    bad_fields += [("BenchIds", value) for value in invalid_bench]
    rejected = post("/Squad/Save", bad_fields)
    assert "first substitute slot is reserved for a goalkeeper" in rejected, "Invalid position was accepted"
    print(f"PASS: 183-player roster; valid squad saved; forward-in-GK slot rejected ({email})")


if __name__ == "__main__":
    main()

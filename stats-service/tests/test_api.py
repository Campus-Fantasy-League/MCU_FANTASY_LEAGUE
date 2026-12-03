from fastapi.testclient import TestClient

from app.main import app

client = TestClient(app)


def test_health():
    r = client.get("/health")
    assert r.status_code == 200
    assert r.json()["status"] == "ok"


def test_form_endpoint():
    r = client.post("/form", json={"player_id": 1, "recent_points": [2, 6, 9]})
    assert r.status_code == 200
    assert r.json()["form"] > 0


def test_price_suggestion_endpoint():
    r = client.post("/price-suggestion", json={"player_id": 1, "current_price": 7.0, "recent_points": [8, 9, 10]})
    assert r.json()["suggested_price"] == 7.1


def test_clean_endpoint_drops_bad_rows():
    rows = [
        {"name": " A ", "team": "X", "position": "gk", "price": 4.5},
        {"name": "B", "team": "X", "position": "coach", "price": 5},
    ]
    r = client.post("/players/clean", json=rows)
    assert len(r.json()) == 1


def test_clean_endpoint_accepts_empty_list():
    r = client.post("/players/clean", json=[])
    assert r.status_code == 200
    assert r.json() == []

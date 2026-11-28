from pathlib import Path

from app.services.cleaning import load_players_csv

SAMPLE = Path(__file__).resolve().parent.parent / "data" / "sample_players.csv"


def test_sample_csv_is_cleaned():
    df = load_players_csv(SAMPLE)
    assert list(df.columns) == ["name", "team", "position", "price"]
    assert len(df) == 4                       # duplicate and broken rows dropped
    assert "Chidi Okafor" in df["name"].values  # whitespace stripped
    assert set(df["position"]) <= {"Goalkeeper", "Defender", "Midfielder", "Forward"}

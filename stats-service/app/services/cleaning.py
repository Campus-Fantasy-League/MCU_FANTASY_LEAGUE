"""Clean raw player data (CSV exports, scraped tables) before it reaches the database."""
import pandas as pd

POSITION_ALIASES = {
    "gk": "Goalkeeper", "goalkeeper": "Goalkeeper", "keeper": "Goalkeeper",
    "def": "Defender", "defender": "Defender", "cb": "Defender",
    "mid": "Midfielder", "midfielder": "Midfielder", "cm": "Midfielder",
    "fwd": "Forward", "forward": "Forward", "striker": "Forward", "st": "Forward",
}


def clean_players(df: pd.DataFrame) -> pd.DataFrame:
    if df.empty:
        return pd.DataFrame(columns=["name", "team", "position", "price"])
    out = df.copy()
    out.columns = [c.strip().lower() for c in out.columns]
    out["name"] = out["name"].astype(str).str.strip()
    out["team"] = out["team"].astype(str).str.strip()
    out["position"] = out["position"].astype(str).str.strip().str.lower().map(POSITION_ALIASES)
    out["price"] = pd.to_numeric(out["price"], errors="coerce")
    out = out.dropna(subset=["name", "team", "position", "price"])
    out = out[out["name"] != ""]
    out = out.drop_duplicates(subset=["name", "team"]).reset_index(drop=True)
    return out[["name", "team", "position", "price"]]


def load_players_csv(path_or_buffer) -> pd.DataFrame:
    return clean_players(pd.read_csv(path_or_buffer))

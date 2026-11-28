import pandas as pd
from fastapi import FastAPI

from app.schemas import (
    FormRequest, FormResponse, PriceRequest, PriceResponse, RawPlayer,
)
from app.services.cleaning import clean_players
from app.services.form import suggest_price, weighted_form

app = FastAPI(title="Fantasy League Stats Service", version="0.1.0")


@app.get("/health")
def health():
    return {"status": "ok", "service": "stats-service"}


@app.post("/form", response_model=FormResponse)
def form(req: FormRequest):
    return FormResponse(player_id=req.player_id, form=weighted_form(req.recent_points))


@app.post("/price-suggestion", response_model=PriceResponse)
def price_suggestion(req: PriceRequest):
    f = weighted_form(req.recent_points)
    return PriceResponse(
        player_id=req.player_id,
        form=f,
        current_price=req.current_price,
        suggested_price=suggest_price(req.current_price, f),
    )


@app.post("/players/clean")
def clean(players: list[RawPlayer]):
    df = pd.DataFrame([p.model_dump() for p in players])
    return clean_players(df).to_dict(orient="records")

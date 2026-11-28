from pydantic import BaseModel, Field


class FormRequest(BaseModel):
    player_id: int
    recent_points: list[float] = Field(default_factory=list, description="Oldest first, newest last")


class FormResponse(BaseModel):
    player_id: int
    form: float


class PriceRequest(BaseModel):
    player_id: int
    current_price: float
    recent_points: list[float] = Field(default_factory=list)


class PriceResponse(BaseModel):
    player_id: int
    form: float
    current_price: float
    suggested_price: float


class RawPlayer(BaseModel):
    name: str
    team: str
    position: str
    price: float | str

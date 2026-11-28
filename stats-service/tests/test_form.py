from app.services.form import suggest_price, weighted_form


def test_empty_form_is_zero():
    assert weighted_form([]) == 0.0


def test_recent_games_weigh_more():
    assert weighted_form([2, 10]) > weighted_form([10, 2])


def test_hot_player_price_rises():
    assert suggest_price(7.0, form=8.0) == 7.1


def test_cold_player_price_falls_but_not_below_floor():
    assert suggest_price(7.0, form=1.0) == 6.9
    assert suggest_price(3.0, form=0.0) == 3.0

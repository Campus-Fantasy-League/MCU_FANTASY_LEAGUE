"""Player form and price suggestions. Pure functions: easy to test, no database needed."""


def weighted_form(recent_points: list[float], decay: float = 0.7) -> float:
    """Average of recent gameweek points, newest last, with newer games weighing more."""
    if not recent_points:
        return 0.0
    n = len(recent_points)
    weights = [decay ** (n - 1 - i) for i in range(n)]
    total = sum(p * w for p, w in zip(recent_points, weights))
    return round(total / sum(weights), 2)


def suggest_price(
    current_price: float,
    form: float,
    step: float = 0.1,
    rise_above: float = 6.0,
    fall_below: float = 2.0,
    min_price: float = 3.0,
) -> float:
    """Nudge a price up for hot players, down for cold ones."""
    if form >= rise_above:
        return round(current_price + step, 2)
    if form <= fall_below:
        return round(max(min_price, current_price - step), 2)
    return round(current_price, 2)

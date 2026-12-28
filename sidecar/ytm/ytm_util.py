"""Small helpers shared by the modules of the YouTube Music sidecar."""
import re

VIDEO_ID = re.compile(r"[A-Za-z0-9_-]{11}")

def check(value, pattern, what):
    """The value as text, or ValueError when it is not a whole match of the pattern."""
    value = str(value or "")
    if not pattern.fullmatch(value):
        raise ValueError("Invalid " + what)
    return value

def video_id(params):
    """The `id` parameter of a request about one song or video."""
    return check(params.get("id"), VIDEO_ID, "YouTube video ID")

def digits(value):
    """The digits of a text as a number ("1,234 songs" is 1234); 0 when it has none."""
    found = re.sub(r"\D", "", str(value or ""))
    return int(found) if found else 0

def limit_of(params, default, most):
    """The `limit` parameter, between 1 and `most`."""
    return min(max(int(params.get("limit", default)), 1), most)

def clock(text):
    """'3:21' or '1:02:03' as seconds; 0 when it is not a time."""
    parts = str(text or "").split(":")
    if not 2 <= len(parts) <= 3 or not all(p.isdigit() for p in parts):
        return 0
    total = 0
    for part in parts:
        total = total * 60 + int(part)
    return total

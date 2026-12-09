"""Run against a disposable app database: python3 tests/smoke.py [base_url]."""

from concurrent.futures import ThreadPoolExecutor
from datetime import datetime, timedelta
from http.client import HTTPConnection
import json
import sys
from urllib.error import HTTPError
from urllib.parse import urlsplit
from urllib.request import Request, urlopen
from zoneinfo import ZoneInfo

BASE = sys.argv[1] if len(sys.argv) > 1 else "http://localhost:5225"
DAY = (datetime.now(ZoneInfo("Africa/Cairo")).date() + timedelta(days=2)).isoformat()


def request(path, status, method="GET", body=None):
    data = json.dumps(body).encode() if body is not None else None
    req = Request(BASE + path, data=data, method=method, headers={"Content-Type": "application/json"})
    try:
        response = urlopen(req, timeout=20)
    except HTTPError as error:
        response = error
    with response:
        raw = response.read()
        assert response.code == status, (method, path, status, response.code, raw)
        return json.loads(raw) if raw else None


def booking(start="08:00", end="09:00", room=1, date=DAY, **fields):
    return {
        "roomId": room,
        "title": "HTTP smoke check",
        "bookedBy": "Test Employee",
        "startTime": f"{date}T{start}:00",
        "endTime": f"{date}T{end}:00",
        **fields,
    }


def create(status, **fields):
    return request("/api/bookings", status, "POST", booking(**fields))


def race_request():
    # Separate HTTP connections exercise independent scoped DbContexts.
    target = urlsplit(BASE)
    connection = HTTPConnection(target.netloc, timeout=20)
    try:
        body = json.dumps(booking("15:00", "16:00"))
        connection.request("POST", "/api/bookings", body, {"Content-Type": "application/json"})
        response = connection.getresponse()
        return response.status, json.loads(response.read())
    finally:
        connection.close()


def main():
    assert request("/health", 200)["status"] == "ok"
    assert len(request("/api/rooms", 200)) == 5
    request("/swagger/v1/swagger.json", 200)
    schedule = f"/api/rooms/1/bookings?date={DAY}"
    assert request(schedule, 200) == [], "Use a fresh database for the smoke test"
    request("/api/rooms/1/bookings?date=invalid", 400)
    request(f"/api/rooms/999/bookings?date={DAY}", 404)
    create(400, title="   ")
    create(400, end="08:00")
    create(400, start="07:59")
    create(400, start="19:00", end="20:01")
    create(400, end="12:01")
    create(400, date="2000-01-01")
    create(400, endTime=f"{DAY}T09:00:00Z")
    create(400, endTime="2099-01-02T09:00:00")
    create(404, room=999)

    created = []
    try:
        last = create(201, start="16:00", end="20:00")
        created.append(last["id"])
        first = create(201)
        created.append(first["id"])
        adjacent = create(201, start="09:00", end="10:00")
        created.append(adjacent["id"])
        other_room = create(201, room=2)
        created.append(other_room["id"])
        assert create(409, start="08:30", end="09:30")["detail"]
        assert create(409, start="08:15", end="08:30")["detail"]
        assert create(409, start="08:00", end="10:30")["detail"]
        assert [item["id"] for item in request(schedule, 200)] == [
            first["id"], adjacent["id"], last["id"]
        ]

        with ThreadPoolExecutor(max_workers=2) as executor:
            results = [task.result() for task in [executor.submit(race_request) for _ in range(2)]]
        created.extend(body["id"] for status, body in results if status == 201)
        assert sorted(status for status, _ in results) == [201, 409], results

        request(f'/api/bookings/{first["id"]}', 204, "DELETE")
        created.remove(first["id"])
        request(f'/api/bookings/{first["id"]}', 404, "DELETE")
        created.append(create(201)["id"])
    finally:
        for booking_id in created:
            request(f"/api/bookings/{booking_id}", 204, "DELETE")

    assert request(schedule, 200) == []
    print("API smoke checks passed: validation, overlap, concurrency, order, and cancellation.")


if __name__ == "__main__":
    main()

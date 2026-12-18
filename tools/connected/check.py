"""Run against a disposable loopback PostgreSQL test service only. Creates real QA records."""
import concurrent.futures as pool
import statistics
import sys
import time
import uuid

import json
import urllib.request
import urllib.error

base = "http://127.0.0.1:" + str(int(sys.argv[1]))
timings = []


def call(user, path, data=None, status=200):
    start = time.monotonic()
    req = urllib.request.Request(base + path, headers={**user, "Content-Type": "application/json"},
                                 data=None if data is None else json.dumps(data).encode())
    try:
        response = urllib.request.urlopen(req, timeout=8)
    except urllib.error.HTTPError as error:
        response = error
    with response:
        timings.append((time.monotonic() - start) * 1000)
        assert response.status == status, (path.split("/")[1:3], status, response.status)
        return json.load(response) if status in (200, 201) else None


def account():
    name = "QA" + uuid.uuid4().hex[:9]
    token = call({}, "/auth/register", dict(username=name, password=uuid.uuid4().hex + "B4"),201)["token"]
    return name, {"Authorization": "Bearer " + token}


def command(user, path, action, status=200, **fields):
    fields.setdefault("requestId", str(uuid.uuid4()))
    return call(user, path, dict(action=action, **fields), status)


name, host = account()
operator, guest = account()
_, outside = account()
rooms = "/v2/rooms"
watch = rooms + "/" + call(host, rooms, dict(kind="companion"))["code"]
call(outside, watch, status=403)
assert "messages" not in command(guest, watch, "join")
command(guest, watch, "approve", 403, target=operator)
command(host, watch, "approve", target=operator)
command(guest, watch, "assist", 403, target="fuel-flow", text="Wait")
vitals = dict(health=40, stamina=80, fuel=75, charge=32, noise=10,
              act="Act2", generator="Running", device="fuel-flow", mission="QA")
command(host, watch, "telemetry", vitals=vitals)
command(guest, watch, "telemetry", 403, vitals=vitals)
message = command(guest, watch, "assist", target="fuel-flow", text="Check the outlet")["messages"][0]
assert command(host, watch, "ack", target=str(message["id"]))["messages"][0]["acknowledged"]
command(host, watch, "sos")
command(guest, watch, "respond")
assert command(host, watch, "resolve")["distress"] == "clear"
print("PASS isolation, approval, current device hint, receipt, distress lifecycle")

scores = {"circuit-runner": 3, "fuel-flow": 5, "gear-factory": 1, "power-rush": 2,
          "signal-escape": 6, "mechanical-labyrinth": 3, "lost-memories": 4}
scores["beacon-survival"] = 80
races = []
for game in [*scores, "daily"]:
    kind = "daily" if game == "daily" else "public" if game == "fuel-flow" else "private"
    room = call(host, rooms, dict(kind=kind, game=game))
    path = rooms + "/" + room["code"]
    if kind == "public":
        assert any(r["code"] == room["code"] for r in call(guest, rooms)["rooms"])
    command(guest, path, "join")
    command(guest, path, "start", 403)
    command(host, path, "start", 403)
    command(host, path, "ready")
    command(guest, path, "ready")
    started = command(host, path, "start")
    assert started["start"] == call(guest, path)["start"]
    command(host, path, "finish", 403, score=2)
    races.append((path, scores[room["game"]], started))
time.sleep(3.3)


def finish(args):
    (path, score, started), player = args
    command(player, path, "finish", 400, score=999)
    if started["rule"] in ("charge", "survival"):
        while time.time()*1000 < started["end"]:
            command(player,path,"progress",score=80,assisted=player==guest)
            time.sleep(.52)
    else:
        command(player, path, "progress", score=0)
        time.sleep(3)
    key = str(uuid.uuid4())
    for _ in range(2):
        command(player, path, "finish", requestId=key, amount=2, score=score, assisted=player == guest)
    command(player, path, "finish", 403, score=score)


with pool.ThreadPoolExecutor(18) as workers:
    list(workers.map(finish, [(race, player) for race in races for player in (host, guest)]))
for path, score, started in races:
    room = call(host, path)
    assert room["phase"] == "finished"
    print(room["kind"], room["game"], room["start"], [e["elapsed"] for e in room["entries"]])
for game in [*scores, "daily"]:
    for user, flag in [(name, "false"), (operator, "true")]:
        rows = call(host, "/v2/boards?edition=3.0&category=" + game + "&assisted=" + flag)["rows"]
        assert sum(r["username"] == user for r in rows) == 1

run = call(host, "/runs/start?difficulty=2&edition=2.2", {})["id"]
progress = "/v2/runs/" + run
call(guest, progress, dict(beat="A1-B01"), 404)
call(host, progress, dict(beat="A5-B06"), 400)
for act, count in enumerate([6, 7, 9, 6, 6], 1):
    time.sleep([5,5,85,5,70][act-1]+.1)
    for beat in range(1, count + 1):
        state = call(host, progress, dict(beat=f"A{act}-B0{beat}", deaths=1, retries=1))
assert state["beats"] == 30
end = dict(outcome="completed", deaths=1, durationSeconds=4444)
assert call(host, "/runs/" + run + "/end", end)["durationSeconds"] != 4444
call(host, "/runs/" + run + "/end", end, 409)
for category in ["story", "survival", "act1", "act2", "act3", "act4", "act5"]:
    path = "/v2/boards?category=" + category
    assert name in [r["username"] for r in call(host, path + "&difficulty=2")["rows"]]
    assert name not in [r["username"] for r in call(host, path)["rows"]]
print("PASS 16 boards, retries, order, duplicate protection and difficulty filters")
print("HTTP requests", len(timings), "median ms", round(statistics.median(timings), 2),
      "p95 ms", round(sorted(timings)[int(len(timings)*.95)], 2))

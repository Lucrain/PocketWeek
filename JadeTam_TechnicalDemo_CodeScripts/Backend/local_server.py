# Pocket Week local metrics server: the same API as the AWS Lambda, running on this PC.
#   POST /metrics  -> save one game event (a line in events.jsonl, our "database")
#   GET  /metrics  -> add up every event and return the totals for the dashboard
#   GET  /         -> the dashboard page (index.html)
# Run:  python local_server.py   then open http://localhost:8000

import json
import os
import time
import uuid
from http.server import BaseHTTPRequestHandler, HTTPServer

HERE = os.path.dirname(os.path.abspath(__file__))
EVENTS_FILE = os.path.join(HERE, "events.jsonl")


def save_event(body):
    item = json.loads(body)
    item["id"] = str(uuid.uuid4())
    item["time"] = int(time.time())
    with open(EVENTS_FILE, "a", encoding="utf-8") as f:
        f.write(json.dumps(item) + "\n")


def get_totals():
    items = []
    if os.path.exists(EVENTS_FILE):
        with open(EVENTS_FILE, encoding="utf-8") as f:
            items = [json.loads(line) for line in f if line.strip()]

    totals = {"plays": 0, "retries": 0, "finished": 0, "askedHelp": 0, "usedShield": 0,
              "itemsLetGo": 0, "spend": {}, "choices": {}, "recent": []}

    for item in items:
        kind = item.get("eventType")
        if kind == "run_start":
            totals["plays"] += 1
            if item.get("isRetry"):
                totals["retries"] += 1
        elif kind == "choice":
            card = item.get("cardId", "?")
            side = item.get("choice", "?")
            totals["choices"].setdefault(card, {"left": 0, "right": 0})
            totals["choices"][card][side] = totals["choices"][card].get(side, 0) + 1
            category = item.get("category", "")
            if category:
                totals["spend"][category] = totals["spend"].get(category, 0) + int(item.get("amount", 0))
        elif kind == "run_end":
            totals["finished"] += 1
            if item.get("askedHelp"):
                totals["askedHelp"] += 1
            if item.get("usedShield"):
                totals["usedShield"] += 1
            totals["itemsLetGo"] += int(item.get("itemsLetGo", 0))

    for item in sorted(items, key=lambda i: i.get("time", 0), reverse=True)[:8]:
        totals["recent"].append({"time": item.get("time", 0), "playerId": str(item.get("playerId", ""))[:6],
                                 "eventType": item.get("eventType", ""), "cardId": item.get("cardId", ""),
                                 "choice": item.get("choice", "")})
    return totals


class Handler(BaseHTTPRequestHandler):
    def send(self, status, body, content_type="application/json"):
        data = body.encode("utf-8")
        self.send_response(status)
        self.send_header("Content-Type", content_type)
        self.send_header("Access-Control-Allow-Origin", "*")
        self.send_header("Content-Length", str(len(data)))
        self.end_headers()
        self.wfile.write(data)

    def do_POST(self):
        if self.path != "/metrics":
            return self.send(404, "{}")
        length = int(self.headers.get("Content-Length", 0))
        save_event(self.rfile.read(length).decode("utf-8"))
        self.send(200, '{"saved": true}')

    def do_GET(self):
        if self.path == "/metrics":
            return self.send(200, json.dumps(get_totals()))
        with open(os.path.join(HERE, "index.html"), encoding="utf-8") as f:
            self.send(200, f.read(), "text/html")

    def log_message(self, *args):
        pass  # keep the terminal quiet


if __name__ == "__main__":
    print("Dashboard: http://localhost:8000   (Ctrl+C to stop)")
    HTTPServer(("localhost", 8000), Handler).serve_forever()

# Pocket Week metrics API (AWS Lambda, Python 3.12)
# POST /metrics  -> save one game event to DynamoDB
# GET  /metrics  -> add up every event and return the totals for the dashboard

import json
import time
import uuid
from decimal import Decimal

import boto3

table = boto3.resource("dynamodb").Table("PocketWeekMetrics")

HEADERS = {
    "Content-Type": "application/json",
    "Access-Control-Allow-Origin": "*",  # lets the S3 dashboard read the data
    "Access-Control-Allow-Methods": "GET,POST,OPTIONS",
    "Access-Control-Allow-Headers": "Content-Type",
}


def lambda_handler(event, context):
    # API Gateway HTTP API puts the method here
    method = event["requestContext"]["http"]["method"]

    if method == "POST":
        return save_event(event)
    if method == "GET":
        return reply(200, get_totals())
    return reply(200, {})  # OPTIONS (browser pre-check)


def save_event(event):
    # Unity sends JSON text. parse_float=Decimal because DynamoDB can't store floats.
    item = json.loads(event["body"], parse_float=Decimal)
    item["id"] = str(uuid.uuid4())
    item["time"] = int(time.time())
    table.put_item(Item=item)
    return reply(200, {"saved": True})


def get_totals():
    # Scan reads the whole table. Fine for a demo with a few thousand events.
    items = []
    response = table.scan()
    items += response["Items"]
    while "LastEvaluatedKey" in response:
        response = table.scan(ExclusiveStartKey=response["LastEvaluatedKey"])
        items += response["Items"]

    totals = {
        "plays": 0,          # runs started
        "retries": 0,        # runs started from Try Again
        "finished": 0,       # runs that reached the end
        "askedHelp": 0,      # finished runs where the player asked for help
        "usedShield": 0,     # finished runs where the Streak Shield was used
        "itemsLetGo": 0,     # items dragged into the trash on the let go screen
        "spend": {},         # category -> dollars spent
        "choices": {},       # card -> {"left": n, "right": n}
        "recent": [],        # last few events for the live feed
    }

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

    newest = sorted(items, key=lambda i: i.get("time", 0), reverse=True)[:8]
    for item in newest:
        totals["recent"].append({
            "time": int(item.get("time", 0)),
            "playerId": str(item.get("playerId", ""))[:6],
            "eventType": item.get("eventType", ""),
            "cardId": item.get("cardId", ""),
            "choice": item.get("choice", ""),
        })

    return totals


def reply(status, body):
    return {"statusCode": status, "headers": HEADERS, "body": json.dumps(body, default=int)}

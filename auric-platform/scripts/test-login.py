#!/usr/bin/env python3
import json, urllib.request
req = urllib.request.Request(
    "http://127.0.0.1:4000/v1/auth/login",
    data=json.dumps({"loginId": "admin", "password": "admin"}).encode(),
    headers={"Content-Type": "application/json"},
    method="POST",
)
print(urllib.request.urlopen(req).read().decode())
req2 = urllib.request.Request("http://127.0.0.1:4000/v1/orgs")
# need token - parse first
body = json.loads(urllib.request.urlopen(urllib.request.Request(
    "http://127.0.0.1:4000/v1/auth/login",
    data=json.dumps({"loginId": "admin", "password": "admin"}).encode(),
    headers={"Content-Type": "application/json"},
    method="POST",
)).read().decode())
token = body["token"]
orgs = urllib.request.urlopen(urllib.request.Request(
    "http://127.0.0.1:4000/v1/orgs",
    headers={"Authorization": f"Bearer {token}"},
)).read().decode()
print("ORGS", orgs[:300])

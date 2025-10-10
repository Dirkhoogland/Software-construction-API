# ...existing code...
import pytest
import requests
import os
import json
import hashlib

BASE = "http://localhost:8000"
USERS_PATH = os.path.join(os.path.dirname(__file__), "data", "users.json")
PAYMENTS_PATH = os.path.join(os.path.dirname(__file__), "data", "payments.json")


@pytest.fixture(autouse=True)
def restore_users_file():
    # backup existing users.json and payments.json if present, restore after tests
    users_backup = None
    payments_backup = None
    if os.path.exists(USERS_PATH):
        with open(USERS_PATH, "r", encoding="utf-8") as f:
            users_backup = f.read()
    if os.path.exists(PAYMENTS_PATH):
        with open(PAYMENTS_PATH, "r", encoding="utf-8") as f:
            payments_backup = f.read()
    try:
        yield
    finally:
        if users_backup is not None:
            with open(USERS_PATH, "w", encoding="utf-8") as f:
                f.write(users_backup)
        else:
            try:
                os.remove(USERS_PATH)
            except FileNotFoundError:
                pass
        if payments_backup is not None:
            with open(PAYMENTS_PATH, "w", encoding="utf-8") as f:
                f.write(payments_backup)
        else:
            try:
                os.remove(PAYMENTS_PATH)
            except FileNotFoundError:
                pass


def _md5(pw: str) -> str:
    return hashlib.md5(pw.encode()).hexdigest()


def write_users(users: list[dict]):
    os.makedirs(os.path.dirname(USERS_PATH), exist_ok=True)
    with open(USERS_PATH, "w", encoding="utf-8") as f:
        json.dump(users, f)


def write_payments(payments: list[dict]):
    os.makedirs(os.path.dirname(PAYMENTS_PATH), exist_ok=True)
    with open(PAYMENTS_PATH, "w", encoding="utf-8") as f:
        json.dump(payments, f)


def login(username: str, password: str) -> str:
    r = requests.post(f"{BASE}/login", json={"username": username, "password": password})
    r.raise_for_status()
    return r.json()["session_token"]

# Payments tests (5)
def test_payments_requires_auth():
    r = requests.get(f"{BASE}/payments")
    assert r.status_code == 401


def test_post_payment_creates_payment():
    write_users([{"username": "bob", "password": _md5("pw"), "name": "Bob"}])
    write_payments([])  # start with empty payments store
    token = login("bob", "pw")
    payload = {"transaction": "tx-123", "amount": 42}
    r = requests.post(f"{BASE}/payments", headers={"Authorization": token}, json=payload)
    assert r.status_code == 201
    body = r.json()
    assert "payment" in body
    payment = body["payment"]
    assert payment.get("initiator") == "bob"
    assert payment.get("amount") == 42
    assert "transaction" in payment
    assert "hash" in payment


def test_post_payment_missing_field_returns_401():
    write_users([{"username": "carla", "password": _md5("pw"), "name": "Carla"}])
    write_payments([])
    token = login("carla", "pw")
    payload = {"transaction": "tx-456"}  # missing amount
    r = requests.post(f"{BASE}/payments", headers={"Authorization": token}, json=payload)
    assert r.status_code == 401


def test_refund_requires_admin():
    write_users([
        {"username": "dave", "password": _md5("pw"), "name": "Dave"},
        {"username": "admin", "password": _md5("adminpw"), "name": "Admin", "role": "ADMIN"}
    ])
    write_payments([])
    token = login("dave", "pw")
    payload = {"amount": 10}
    r = requests.post(f"{BASE}/payments/refund", headers={"Authorization": token}, json=payload)
    assert r.status_code == 403


def test_admin_can_refund_and_amount_negative():
    write_users([
        {"username": "erin", "password": _md5("pw"), "name": "Erin"},
        {"username": "admin", "password": _md5("adminpw"), "name": "Admin", "role": "ADMIN"}
    ])
    write_payments([])
    token = login("admin", "adminpw")
    payload = {"amount": 15, "transaction": "tx-ref-1"}
    r = requests.post(f"{BASE}/payments/refund", headers={"Authorization": token}, json=payload)
    assert r.status_code == 201
    body = r.json()
    payment = body["payment"]
    # refund amounts are stored negative in the server
    assert payment["amount"] <= 0
    assert payment.get("processed_by") == "admin"
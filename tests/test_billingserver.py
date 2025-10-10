import pytest
import requests
import os
import json
import hashlib

BASE = "http://localhost:8000"
USERS_PATH = os.path.join(os.path.dirname(__file__), "data", "users.json")


@pytest.fixture(autouse=True)
def restore_users_file():
    # backup existing users.json if present, restore after tests
    backup = None
    if os.path.exists(USERS_PATH):
        with open(USERS_PATH, "r", encoding="utf-8") as f:
            backup = f.read()
    try:
        yield
    finally:
        if backup is not None:
            with open(USERS_PATH, "w", encoding="utf-8") as f:
                f.write(backup)
        else:
            try:
                os.remove(USERS_PATH)
            except FileNotFoundError:
                pass


def _md5(pw: str) -> str:
    return hashlib.md5(pw.encode()).hexdigest()


def write_users(users: list[dict]):
    os.makedirs(os.path.dirname(USERS_PATH), exist_ok=True)
    with open(USERS_PATH, "w", encoding="utf-8") as f:
        json.dump(users, f)


def login(username: str, password: str) -> str:
    r = requests.post(f"{BASE}/login", json={"username": username, "password": password})
    r.raise_for_status()
    return r.json()["session_token"]


def test_billing_requires_auth():
    r = requests.get(f"{BASE}/billing")
    assert r.status_code == 401


def test_billing_with_valid_user_returns_200():
    # create a normal user
    write_users([{"username": "dirk", "password": _md5("secret"), "name": "Dirk"}])
    token = login("dirk", "secret")
    r = requests.get(f"{BASE}/billing", headers={"Authorization": token})
    assert r.status_code == 200
    # response should be JSON array (possibly empty)
    assert isinstance(r.json(), list)


def test_billing_invalid_token_returns_401():
    r = requests.get(f"{BASE}/billing", headers={"Authorization": "not-a-valid-token"})
    assert r.status_code == 401


def test_non_admin_cannot_query_other_user_billing():
    # create two users, normal user will try to access other's billing
    write_users([
        {"username": "dirk", "password": _md5("secret"), "name": "Dirk"},
        {"username": "alice", "password": _md5("pw"), "name": "Alice"}
    ])
    token = login("dirk", "secret")
    r = requests.get(f"{BASE}/billing/alice", headers={"Authorization": token})
    assert r.status_code == 403


def test_admin_can_query_user_billing():
    # create admin and target user
    write_users([
        {"username": "dirk", "password": _md5("secret"), "name": "Dirk"},
        {"username": "admin", "password": _md5("adminpw"), "name": "Admin", "role": "ADMIN"}
    ])
    token = login("admin", "adminpw")
    r = requests.get(f"{BASE}/billing/dirk", headers={"Authorization": token})
    assert r.status_code == 200
    assert isinstance(r.json(), list)




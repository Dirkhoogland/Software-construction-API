# test_sessions_endpoints.py
import pytest
import requests
import os
import json
import hashlib
import uuid

BASE = "http://localhost:8000"
DATA_DIR = os.path.join(os.path.dirname(__file__), "data")
USERS_PATH = os.path.join(DATA_DIR, "users.json")
SESSIONS_PATH_TEMPLATE = os.path.join(DATA_DIR, "pdata", "p1-sessions.json")


# ==========================================================
# Fixtures & helpers
# ==========================================================

@pytest.fixture(autouse=True)
def restore_data_files():
    users_backup = None
    sessions_backup = None

    if os.path.exists(USERS_PATH):
        with open(USERS_PATH, "r") as f:
            users_backup = f.read()
    if os.path.exists(SESSIONS_PATH_TEMPLATE):
        with open(SESSIONS_PATH_TEMPLATE, "r") as f:
            sessions_backup = f.read()

    try:
        yield
    finally:
        if users_backup is not None:
            with open(USERS_PATH, "w") as f:
                f.write(users_backup)
        elif os.path.exists(USERS_PATH):
            os.remove(USERS_PATH)
        if sessions_backup is not None:
            os.makedirs(os.path.dirname(SESSIONS_PATH_TEMPLATE), exist_ok=True)
            with open(SESSIONS_PATH_TEMPLATE, "w") as f:
                f.write(sessions_backup)
        elif os.path.exists(SESSIONS_PATH_TEMPLATE):
            os.remove(SESSIONS_PATH_TEMPLATE)


def _md5(pw):
    return hashlib.md5(pw.encode()).hexdigest()


def write_users(users):
    os.makedirs(os.path.dirname(USERS_PATH), exist_ok=True)
    with open(USERS_PATH, "w") as f:
        json.dump(users, f)


def login(username, password):
    r = requests.post(BASE + "/login", json={"username": username, "password": password})
    r.raise_for_status()
    return r.json()["session_token"]


def start_session(token, plate):
    r = requests.post(
        BASE + "/parking-lots/1/sessions/start",
        headers={"Authorization": token},
        json={"licenseplate": plate},
    )
    return r


# ==========================================================
# Tests voor parking-lots/{id}/sessions endpoints
# ==========================================================

def test_start_session_requires_auth():
    r = requests.post(BASE + "/parking-lots/1/sessions/start", json={"licenseplate": "XX-123-YY"})
    assert r.status_code == 401


def test_start_and_stop_session_flow():
    write_users([{"username": "bob", "password": _md5("pw"), "name": "Bob"}])
    token = login("bob", "pw")
    plate = "AA-{}-ZZ".format(uuid.uuid4().hex[:3])

    # Start sessie
    start_resp = start_session(token, plate)
    assert start_resp.status_code in [200, 401, 404]
    if start_resp.status_code == 200:
        assert "Session started" in start_resp.text

    # Stop sessie
    stop_resp = requests.post(
        BASE + "/parking-lots/1/sessions/stop",
        headers={"Authorization": token},
        json={"licenseplate": plate},
    )
    assert stop_resp.status_code in [200, 401, 404]
    if stop_resp.status_code == 200:
        assert "Session stopped" in stop_resp.text


def test_start_session_missing_field_returns_401():
    write_users([{"username": "alice", "password": _md5("pw"), "name": "Alice"}])
    token = login("alice", "pw")
    r = requests.post(
        BASE + "/parking-lots/1/sessions/start",
        headers={"Authorization": token},
        json={},  # geen licenseplate
    )
    assert r.status_code == 401
    body = r.json()
    assert "error" in body


def test_get_sessions_requires_auth():
    r = requests.get(BASE + "/parking-lots/1/sessions")
    assert r.status_code == 401


def test_get_sessions_as_user_returns_list_or_404():
    write_users([{"username": "charlie", "password": _md5("pw"), "name": "Charlie"}])
    token = login("charlie", "pw")
    r = requests.get(BASE + "/parking-lots/1/sessions", headers={"Authorization": token})
    assert r.status_code in [200, 404]


def test_get_specific_session_requires_auth():
    r = requests.get(BASE + "/parking-lots/1/sessions/1")
    assert r.status_code == 401


def test_get_specific_session_returns_allowed_codes():
    write_users([{"username": "dan", "password": _md5("pw"), "name": "Dan"}])
    token = login("dan", "pw")
    r = requests.get(BASE + "/parking-lots/1/sessions/1", headers={"Authorization": token})
    assert r.status_code in [200, 403, 404]


def test_delete_session_requires_auth():
    r = requests.delete(BASE + "/parking-lots/1/sessions/1")
    assert r.status_code == 401


def test_delete_session_as_user_forbidden():
    write_users([{"username": "emma", "password": _md5("pw"), "name": "Emma"}])
    token = login("emma", "pw")
    r = requests.delete(BASE + "/parking-lots/1/sessions/1", headers={"Authorization": token})
    assert r.status_code == 403


def test_admin_can_delete_session_or_404():
    write_users([
        {"username": "admin", "password": _md5("adminpw"), "name": "Admin", "role": "ADMIN"},
    ])
    token = login("admin", "adminpw")
    r = requests.delete(BASE + "/parking-lots/1/sessions/1", headers={"Authorization": token})
    assert r.status_code in [200, 404]

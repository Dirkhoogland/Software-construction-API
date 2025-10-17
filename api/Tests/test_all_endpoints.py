#Library used for making the request to the endpoints
import requests
import random
import string

# Helperfuncties voor random gebruikers
def gen_username():
    return "User_" + "".join(random.choices(string.ascii_letters + string.digits, k=6))

def gen_password(length=8):
    return "".join(random.choices(string.ascii_letters + string.digits, k=length))

# Globale testgebruiker
TEST_USERNAME = gen_username()
TEST_PASSWORD = gen_password()

def test_register_createUser():
    r = requests.post("http://localhost:8000/register", json={"username": TEST_USERNAME, "password": TEST_PASSWORD})
    assert r.status_code == 201
    assert r.text == "User created"

def test_register_usernameTaken():
    r = requests.post("http://localhost:8000/register", json={"username": TEST_USERNAME, "password": "irrelevant"})
    assert r.status_code == 200
    assert r.text == "Username already taken"

def test_register_shortPassword():
    r = requests.post("http://localhost:8000/register", json={"username": gen_username(), "password": gen_password(1)})
    assert r.status_code == 201
    assert r.text == "User created"

def test_register_longPassword():
    r = requests.post("http://localhost:8000/register", json={"username": gen_username(), "password": gen_password(100)})
    assert r.status_code == 201
    assert r.text == "User created"

def test_login_succes():
    r = requests.post("http://localhost:8000/login", json={"username": TEST_USERNAME, "password": TEST_PASSWORD})
    assert r.status_code == 200
    assert r.text.startswith('{"message": "User logged in", "session_token": "')

def test_login_fail_missingCredentials():
    r = requests.post("http://localhost:8000/login", json={})
    assert r.status_code == 400
    assert r.text == "Missing credentials"

def test_login_fail_notExistingUser():
    r = requests.post("http://localhost:8000/login", json={"username": "NoSuchUser123", "password": "wrongpass"})
    assert r.status_code == 401
    assert r.text == "User not found"

def test_login_fail_wrongPassword():
    r = requests.post("http://localhost:8000/login", json={"username": TEST_USERNAME, "password": "WrongPassword"})
    assert r.status_code == 401
    assert r.text == "Invalid credentials"

def test_logout_succes():
    rLogin = requests.post("http://localhost:8000/login", json={"username": TEST_USERNAME, "password": TEST_PASSWORD})
    assert rLogin.status_code == 200
    token = rLogin.json()["session_token"]

    rLogout = requests.get("http://localhost:8000/logout", headers={"Authorization": token})
    assert rLogout.status_code == 200
    assert rLogout.text == "User logged out"

def test_logout_fail_InvalidToken():
    r = requests.get("http://localhost:8000/logout", headers={"Authorization": ""})
    assert r.status_code == 400
    assert r.text == "Invalid session token"

def test_logout_fail_NoTokenGiven():
    r = requests.get("http://localhost:8000/logout")
    assert r.status_code == 400
    assert r.text == "Invalid session token"

def test_billing_fail_noToken():
    r = requests.get("http://localhost:8000/billing")
    assert r.status_code == 401
    assert "Unauthorized" in r.text

def test_billing_fail_invalidToken():
    r = requests.get("http://localhost:8000/billing", headers={"Authorization": "invalidtoken123"})
    assert r.status_code == 401
    assert "Unauthorized" in r.text

def test_billing_with_test_user():
    rRegister = requests.post(
        "http://localhost:8000/register",
        json={
            "username": "testuser123",
            "password": "mypassword",
            "name": "Test User",
            "role": "ADMIN",
        },
    )
    assert rRegister.status_code in [200, 201]

    rLogin = requests.post(
        "http://localhost:8000/login",
        json={"username": "testuser123", "password": "mypassword"},
    )
    assert rLogin.status_code == 200
    token = rLogin.json()["session_token"]

    # rStart = requests.post(
    #     "http://localhost:8000/parking-lots/1/sessions/start",
    #     headers={"Authorization": token},
    #     json={"licenseplate": "YOUN-123"},
    # )
    # assert rStart.status_code == 200

    # rStop = requests.post(
    #     "http://localhost:8000/parking-lots/1/sessions/stop",
    #     headers={"Authorization": token},
    #     json={"licenseplate": "YOUN-123"},
    # )
    # assert rStop.status_code == 200

    # rGetSessions = requests.get(
    #     "http://localhost:8000/parking-lots/1/sessions",
    #     headers={"Authorization": token},
    # )
    # assert rGetSessions.status_code == 200
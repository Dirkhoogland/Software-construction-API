import os
import time
import uuid
import pytest
import requests

BASE_URL = os.environ.get("AUTH_API_BASE", "http://localhost:5151")
REGISTER_ENDPOINT = f"{BASE_URL}/register"
LOGIN_ENDPOINT = f"{BASE_URL}/login"
PROFILE_ENDPOINT = f"{BASE_URL}/profile"
LOGOUT_ENDPOINT = f"{BASE_URL}/logout"
PROFILE_UPDATE_ENDPOINT = f"{BASE_URL}/profile"

SESSION = requests.Session()
TIMEOUT = 5

pytestmark = pytest.mark.order(1)


def _safe_request(method: str, url: str, **kwargs):
    try:
        return SESSION.request(method=method, url=url, timeout=TIMEOUT, **kwargs)
    except requests.RequestException as e:
        pytest.skip(f"Server unreachable: {e}")


def _unique_username():
    return f"itest_{uuid.uuid4().hex[:10]}"


class TestAuthenticationFlow:
    def test_register_login_profile_logout_flow(self):
        username = _unique_username()
        password = "Test123!"  # Keep simple for test

        # Register
        r = _safe_request(
            "POST",
            REGISTER_ENDPOINT,
            json={"Username": username, "Password": password, "Name": "Test User"},
        )
        assert r.status_code in (
            201,
            200,
        ), f"Unexpected register status {r.status_code}: {r.text}"

        # Login
        r = _safe_request(
            "POST", LOGIN_ENDPOINT, json={"Username": username, "Password": password}
        )
        assert r.status_code == 200, f"Login failed {r.status_code}: {r.text}"
        data = r.json()
        token = data.get("session_token")
        assert token, f"No session_token in response: {data}"

        # API expects the session token via a custom 'Session-Token' header
        headers = {"Session-Token": token}

        # Profile
        r = _safe_request("GET", PROFILE_ENDPOINT, headers=headers)
        assert r.status_code == 200, f"Profile failed {r.status_code}: {r.text}"
        pdata = r.json()
        assert pdata.get("username") == username
        assert "email" in pdata

        # Logout
        r = _safe_request("GET", LOGOUT_ENDPOINT, headers=headers)
        assert r.status_code == 200, f"Logout failed {r.status_code}: {r.text}"

        # Profile after logout should fail
        r = _safe_request("GET", PROFILE_ENDPOINT, headers=headers)
        assert r.status_code in (
            401,
            400,
        ), f"Profile after logout should be unauthorized, got {r.status_code}"

    def test_duplicate_registration_conflict(self):
        username = _unique_username()
        password = "Test123!"

        r1 = _safe_request(
            "POST",
            REGISTER_ENDPOINT,
            json={"Username": username, "Password": password, "Name": "First"},
        )
        assert r1.status_code in (201, 200)

        r2 = _safe_request(
            "POST",
            REGISTER_ENDPOINT,
            json={"Username": username, "Password": password, "Name": "Second"},
        )
        assert (
            r2.status_code == 409
        ), f"Expected 409 on duplicate username, got {r2.status_code}: {r2.text}"

    def test_login_wrong_password(self):
        username = _unique_username()
        password = "Correct123!"
        _safe_request(
            "POST",
            REGISTER_ENDPOINT,
            json={"Username": username, "Password": password, "Name": "User"},
        )

        r = _safe_request(
            "POST", LOGIN_ENDPOINT, json={"Username": username, "Password": "Wrong!"}
        )
        assert (
            r.status_code == 401
        ), f"Expected 401 for wrong password, got {r.status_code}"

    def test_profile_without_token(self):
        r = _safe_request("GET", PROFILE_ENDPOINT)
        assert r.status_code in (
            401,
            400,
        ), f"Expected unauthorized for missing token, got {r.status_code}"

    def test_logout_then_profile_invalid(self):
        username = _unique_username()
        password = "Test123!"
        _safe_request(
            "POST",
            REGISTER_ENDPOINT,
            json={"Username": username, "Password": password, "Name": "Flow"},
        )
        r = _safe_request(
            "POST", LOGIN_ENDPOINT, json={"Username": username, "Password": password}
        )
        token = r.json().get("session_token")
        assert token
        headers = {"Session-Token": token}
        _safe_request("GET", LOGOUT_ENDPOINT, headers=headers)
        r = _safe_request("GET", PROFILE_ENDPOINT, headers=headers)
        assert r.status_code in (
            401,
            400,
        ), f"Expected unauthorized after logout, got {r.status_code}"


@pytest.mark.order(2)
class TestEdgeCases:
    def test_login_nonexistent_user(self):
        r = _safe_request(
            "POST",
            LOGIN_ENDPOINT,
            json={"Username": "no_such_user_xyz", "Password": "Whatever123!"},
        )
        assert (
            r.status_code == 401
        ), f"Expected 401 for non-existent user login, got {r.status_code}"

    def test_register_missing_fields(self):
        r = _safe_request(
            "POST", REGISTER_ENDPOINT, json={"Username": "", "Password": ""}
        )
        assert (
            r.status_code == 400
        ), f"Expected 400 for missing fields, got {r.status_code}"

    def test_profile_with_expired_token(self):
        # Can't easily force expiry without direct DB access; simulate by crafting invalid token
        # Profile requires 'Session-Token' header; use an invalid token
        headers = {"Session-Token": "invalid-token"}
        r = _safe_request("GET", PROFILE_ENDPOINT, headers=headers)
        assert r.status_code in (
            401,
            400,
        ), f"Expected unauthorized for fake token, got {r.status_code}"

    def test_logout_without_token(self):
        r = _safe_request("GET", LOGOUT_ENDPOINT)
        assert r.status_code in (
            401,
            400,
        ), f"Expected bad request/unauthorized without token, got {r.status_code}"


@pytest.mark.order(3)
class TestProfileUpdate:
    def _login_and_get_token(self, username: str, password: str):
        r = _safe_request(
            "POST",
            REGISTER_ENDPOINT,
            json={"Username": username, "Password": password, "Name": "Updater"},
        )
        assert r.status_code in (201, 200), f"Register failed: {r.status_code} {r.text}"
        r = _safe_request(
            "POST", LOGIN_ENDPOINT, json={"Username": username, "Password": password}
        )
        assert r.status_code == 200, f"Login failed: {r.status_code} {r.text}"
        token = r.json().get("session_token")
        assert token, f"No session_token in response: {r.text}"
        return token

    def test_update_password_success(self):
        username = _unique_username()
        old_pw = "OldPass123!"
        new_pw = "NewPass456!"
        token = self._login_and_get_token(username, old_pw)
        headers = {"Session-Token": token}

        # Update password
        r = _safe_request(
            "PUT", PROFILE_UPDATE_ENDPOINT, headers=headers, json={"Password": new_pw}
        )
        assert (
            r.status_code == 200
        ), f"Expected 200 on password update, got {r.status_code}: {r.text}"

        # Re-login with new password to verify change
        r = _safe_request(
            "POST", LOGIN_ENDPOINT, json={"Username": username, "Password": new_pw}
        )
        assert (
            r.status_code == 200
        ), f"Login with new password failed: {r.status_code} {r.text}"

    def test_update_username_success(self):
        username = _unique_username()
        pw = "Pass123!"
        token = self._login_and_get_token(username, pw)
        headers = {"Session-Token": token}
        new_username = _unique_username()

        r = _safe_request(
            "PUT",
            PROFILE_UPDATE_ENDPOINT,
            headers=headers,
            json={"Username": new_username},
        )
        assert (
            r.status_code == 200
        ), f"Expected 200 on username update, got {r.status_code}: {r.text}"
        data = r.json()
        assert (
            data.get("username") == new_username
        ), f"Username not updated in response: {data}"

        # Profile should reflect the new username (session store updates current session username)
        r = _safe_request("GET", PROFILE_ENDPOINT, headers=headers)
        assert (
            r.status_code == 200
        ), f"Profile after username change failed: {r.status_code} {r.text}"
        pdata = r.json()
        assert pdata.get("username") == new_username

        # Old username should fail login now
        r = _safe_request(
            "POST", LOGIN_ENDPOINT, json={"Username": username, "Password": pw}
        )
        assert r.status_code in (
            401,
            400,
        ), f"Login with old username should fail, got {r.status_code}"

    def test_update_username_conflict(self):
        # Create user A and user B
        user_a = _unique_username()
        user_b = _unique_username()
        pw = "Pass123!"
        token_a = self._login_and_get_token(user_a, pw)
        _ = self._login_and_get_token(user_b, pw)

        headers_a = {"Session-Token": token_a}

        # Attempt to change A's username to B's (should conflict)
        r = _safe_request(
            "PUT", PROFILE_UPDATE_ENDPOINT, headers=headers_a, json={"Username": user_b}
        )
        assert (
            r.status_code == 409
        ), f"Expected 409 on username conflict, got {r.status_code}: {r.text}"

    def test_update_password_too_short(self):
        username = _unique_username()
        pw = "Valid123!"
        token = self._login_and_get_token(username, pw)
        headers = {"Session-Token": token}

        r = _safe_request(
            "PUT", PROFILE_UPDATE_ENDPOINT, headers=headers, json={"Password": "123"}
        )
        assert (
            r.status_code == 400
        ), f"Expected 400 for short password, got {r.status_code}: {r.text}"

    def test_update_no_changes(self):
        username = _unique_username()
        pw = "Valid123!"
        token = self._login_and_get_token(username, pw)
        headers = {"Session-Token": token}

        r = _safe_request("PUT", PROFILE_UPDATE_ENDPOINT, headers=headers, json={})
        assert (
            r.status_code == 400
        ), f"Expected 400 for no changes, got {r.status_code}: {r.text}"

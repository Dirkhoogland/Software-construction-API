import os
import uuid
import pytest
import requests
from datetime import datetime, timedelta, timezone

BASE_URL = os.environ.get("API_BASE", "http://localhost:5151")

RES_BASE = f"{BASE_URL}/api/Reservation"
GET_BY_ID = lambda rid: f"{RES_BASE}/{rid}"
GET_BY_USER = lambda uid: f"{RES_BASE}/ReservationsByUserId/{uid}"
POST_RES = RES_BASE
PUT_RES = lambda rid: f"{RES_BASE}/{rid}"
DEL_RES = lambda rid: f"{RES_BASE}/{rid}"

PARKING_LOTS_GET = lambda lid: f"{BASE_URL}/parking-lots/{lid}"

SESSION = requests.Session()
TIMEOUT = 5

pytestmark = pytest.mark.order(3)


def _safe_request(method: str, url: str, **kwargs):
    try:
        return SESSION.request(method=method, url=url, timeout=TIMEOUT, **kwargs)
    except requests.RequestException as e:
        pytest.skip(f"Server unreachable: {e}")


def _find_existing_parking_lot_id(max_probe: int = 10):
    for lid in range(1, max_probe + 1):
        r = _safe_request("GET", PARKING_LOTS_GET(lid))
        if r.status_code == 200:
            data = r.json()
            if isinstance(data, dict) and data.get("id"):
                return data["id"]
    return None


def _now_utc():
    return datetime.now(timezone.utc)


class TestReservationIntegration:
    def test_post_reservation_invalid_user(self):
        lot_id = _find_existing_parking_lot_id()
        if lot_id is None:
            pytest.skip("No parking lot found to test against")

        payload = {
            "UserId": 999999,  # very likely invalid
            "ParkingLotId": lot_id,
            "StartTime": _now_utc().isoformat(),
            "EndTime": (_now_utc() + timedelta(hours=2)).isoformat(),
        }
        r = _safe_request("POST", POST_RES, json=payload)
        assert (
            r.status_code == 400
        ), f"Expected 400 for invalid user, got {r.status_code}: {r.text}"
        assert "User" in r.text or "user" in r.text

    def test_post_reservation_invalid_parking_lot(self):
        # choose some likely user ids to probe, reservation controller responds 400 if user not found
        candidate_users = list(range(1, 6))
        valid_user = None
        for uid in candidate_users:
            payload = {
                "UserId": uid,
                "ParkingLotId": 999999,
                "StartTime": _now_utc().isoformat(),
                "EndTime": (_now_utc() + timedelta(hours=1)).isoformat(),
            }
            r = _safe_request("POST", POST_RES, json=payload)
            # If we get "Parking-Lot not found" we know the user exists
            if r.status_code == 400 and (
                "Parking-Lot" in r.text or "parking" in r.text
            ):
                valid_user = uid
                break
        if valid_user is None:
            pytest.skip(
                "Could not find a valid userId in range 1..5 to proceed with invalid lot test"
            )

        payload = {
            "UserId": valid_user,
            "ParkingLotId": 999999,
            "StartTime": _now_utc().isoformat(),
            "EndTime": (_now_utc() + timedelta(hours=1)).isoformat(),
        }
        r = _safe_request("POST", POST_RES, json=payload)
        assert (
            r.status_code == 400
        ), f"Expected 400 for invalid parking lot, got {r.status_code}: {r.text}"

    def test_full_crud_flow_if_ids_available(self):
        lot_id = _find_existing_parking_lot_id()
        if lot_id is None:
            pytest.skip("No parking lot found to run CRUD flow")

        # identify a valid userId similarly by probing POST error messages
        candidate_users = list(range(1, 11))
        user_id = None
        for uid in candidate_users:
            payload = {
                "UserId": uid,
                "ParkingLotId": lot_id,
                "StartTime": _now_utc().isoformat(),
                "EndTime": (_now_utc() + timedelta(minutes=5)).isoformat(),
            }
            r = _safe_request("POST", POST_RES, json=payload)
            if r.status_code in (201, 200):
                created = r.json()
                res_id = created.get("id") or created.get("ID")
                assert res_id, f"No reservation id in response: {created}"

                # GET by id
                r_get = _safe_request("GET", GET_BY_ID(res_id))
                assert (
                    r_get.status_code == 200
                ), f"GET by id failed: {r_get.status_code} {r_get.text}"
                dto = r_get.json()
                assert dto.get("id") == res_id or dto.get("ID") == res_id

                # PUT update: add 2 hours, try switching lot to same lot (valid)
                new_start = _now_utc() + timedelta(hours=1)
                new_end = new_start + timedelta(hours=2)
                r_put = _safe_request(
                    "PUT",
                    PUT_RES(res_id),
                    json={
                        "UserId": uid,
                        "ParkingLotId": lot_id,
                        "StartTime": new_start.isoformat(),
                        "EndTime": new_end.isoformat(),
                    },
                )
                assert (
                    r_put.status_code == 200
                ), f"Update failed: {r_put.status_code} {r_put.text}"
                updated = r_put.json()
                assert (
                    updated.get("parkingLotId") == lot_id
                    or updated.get("ParkingLotId") == lot_id
                )

                # DELETE
                r_del = _safe_request("DELETE", DEL_RES(res_id))
                assert (
                    r_del.status_code == 200
                ), f"Delete failed: {r_del.status_code} {r_del.text}"
                # Subsequent GET should 404
                r_get2 = _safe_request("GET", GET_BY_ID(res_id))
                assert (
                    r_get2.status_code == 404
                ), f"Expected 404 after delete, got {r_get2.status_code}"

                user_id = uid
                break
            elif r.status_code == 400 and ("User not found" in r.text):
                continue
        if user_id is None:
            pytest.skip("Could not find a working userId in range 1..10 for CRUD flow")

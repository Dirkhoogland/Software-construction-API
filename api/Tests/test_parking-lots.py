import pytest
import requests


@pytest.fixture
def _data():
    return {
        'url': 'http://localhost:8000/parking-lots/',
        'api_key': 'a1b2c3d4e5',   # vervang dit met jouw echte API key
    }


def test_create_parking_lot(_data):
    url = _data['url']
    payload = {"name": "Test Lot", "location": "Center", "capacity": 50}
    response = requests.post(url, json=payload, headers={'API_KEY': _data['api_key']})
    assert response.status_code == 201


def test_get_all_parking_lots(_data):
    url = _data['url']
    response = requests.get(url, headers={'API_KEY': _data['api_key']})
    assert response.status_code == 200


def test_get_specific_parking_lot(_data):
    # Maak eerst een parking lot
    create_url = _data['url']
    payload = {"name": "Lot X", "location": "North", "capacity": 30}
    r1 = requests.post(create_url, json=payload, headers={'API_KEY': _data['api_key']})
    lot_id = r1.json()["id"]

    # Vraag daarna dat specifieke lot op
    url = _data['url'] + str(lot_id)
    r2 = requests.get(url, headers={'API_KEY': _data['api_key']})
    assert r2.status_code == 200


def test_update_parking_lot(_data):
    # Maak eerst een parking lot
    create_url = _data['url']
    payload = {"name": "Lot Y", "location": "East", "capacity": 20}
    r1 = requests.post(create_url, json=payload, headers={'API_KEY': _data['api_key']})
    lot_id = r1.json()["id"]

    # Update dat lot
    url = _data['url'] + str(lot_id)
    update_payload = {"name": "Lot Y Updated", "location": "East", "capacity": 100}
    r2 = requests.put(url, json=update_payload, headers={'API_KEY': _data['api_key']})
    assert r2.status_code == 200


def test_delete_parking_lot(_data):
    # Maak eerst een parking lot
    create_url = _data['url']
    payload = {"name": "Lot Z", "location": "West", "capacity": 10}
    r1 = requests.post(create_url, json=payload, headers={'API_KEY': _data['api_key']})
    lot_id = r1.json()["id"]

    # Delete dat lot
    url = _data['url'] + str(lot_id)
    r2 = requests.delete(url, headers={'API_KEY': _data['api_key']})
    assert r2.status_code in (200, 204)
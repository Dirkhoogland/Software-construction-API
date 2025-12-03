import pytest
import requests


@pytest.fixture(scope="session")
def _data():
    base_url = 'http://localhost:8000/'
    username = 'Hudhud'
    password = '123P'

    # Try to register (ignore if already exists)
    try:
        requests.post(
            base_url + 'register',
            json={'username': username, 'password': password, 'name': 'Integration Tester'},
            timeout=5,
        )
    except Exception:
        pass

    # Login to get session token
    token = None
    try:
        r = requests.post(
            base_url + 'login',
            json={'username': username, 'password': password},
            timeout=5,
        )
        if r.ok:
            token = r.json().get('session_token')
    except Exception:
        token = None


    return {
        'url': base_url,
        'token': token,
    }


def test_get_parking_lot(_data):

    url = _data['url'] + 'parking-lots/1'

    headers = {'Authorization': _data['token']} if _data['token'] else {}
    response = requests.get(url, headers=headers)

    status_code = response.status_code
    assert status_code == 200


def test_get_all_parking_lots(_data):
    url = _data['url'] + 'parking-lots'

    headers = {'Authorization': _data['token']} if _data['token'] else {}
    response = requests.get(url, headers=headers)

    status_code = response.status_code
    assert status_code == 200


def test_create_parking_lot(_data):
    url = _data['url'] + 'parking-lots'

    parking_lot_data = {
        'name': 'Test Parking Lot',
        'location': '123 Test Street',
        'capacity': 100,
        'available': 100,
        'reserved': 0,
        'tariff': 2.50,
        'daytariff': 15.00
    }

    headers = {'Authorization': _data['token']} if _data['token'] else {}
    response = requests.post(url, json=parking_lot_data, headers=headers)

    status_code = response.status_code
    assert status_code in [201, 403]


def test_update_parking_lot(_data):
    url = _data['url'] + 'parking-lots/1'

    update_data = {
        'name': 'Updated Test Parking Lot',
        'location': '456 Updated Street',
        'capacity': 150,
        'available': 120,
        'reserved': 30,
        'tariff': 3.00,
        'daytariff': 18.00
    }

    headers = {'Authorization': _data['token']} if _data['token'] else {}
    response = requests.put(url, json=update_data, headers=headers)

    status_code = response.status_code
    assert status_code in [200, 404, 403]


def test_delete_parking_lot(_data):
    url = _data['url'] + 'parking-lots/999'

    headers = {'Authorization': _data['token']} if _data['token'] else {}
    response = requests.delete(url, headers=headers)

    status_code = response.status_code
    assert status_code in [200, 404, 403]
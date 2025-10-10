import pytest
import requests


@pytest.fixture
def _data():
    return {
        'url': 'http://localhost:8000',
        'api_key': 'a1b2c3d4e5',
        'authorization': 'http://localhost:8000/login -H "Content-Type: application/json" -d "{\"username\":\"DirkHoogland\",\"password\":\"secret\"}"'
    }

def test_get_billingserver(_data: dict[str, str]):
    url = _data['url'] + '/billing/'
    response = requests.get(url, headers={'API_KEY': _data['api_key'], 'Authorization': _data['authorization']})

    status_code = response.status_code
    assert status_code == 200 # (OK)


# user account does not have access to billing endpoints
def test_get_billinginfonoaccess(_data: dict[str, str]):
    url = _data['url'] + '/billing/'
    response = requests.get(url, headers={'API_KEY': _data['api_key'], 'Authorization': _data['authorization']})

    status_code = response.status_code
    assert status_code == 403 # (Forbidden)

def test_get_billingservernouser(_data: dict[str, str]):
    url = _data['url'] + '/billing/'
    response = requests.get(url, headers={'API_KEY': _data['api_key'], 'Authorization': _data['authorization']})

    status_code = response.status_code
    assert status_code == 401 # (Unauthorized) 
#def test_get_warehouse(_data):
    #url = _data['url'] + 'warehouses'

    # Send a GET request to the API
    #response = requests.get(url, headers={'API_KEY': _data['api_key']})

    # Get the status code and response data
    #status_code = response.status_code

    # Verify that the status code is 200 (OK)
    #assert status_code == 200
# name : Dirkhoogland pass secret
# 5ebe2294ecd0e0f08eab7690d2a6ee69
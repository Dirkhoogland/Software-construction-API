import unittest
import pytest
import requests

class TestAPI(unittest.TestCase):
    def test_Unautorized_Vehicles(self):
        _data = {
            'url': 'http://localhost:8000/vehicles',
            'api_key': 'a1b2c3d4e5',
        }
        url = _data['url']

        # Send a GET request to the API
        response = requests.get(url, headers={'API_KEY': _data['api_key']})

        # Get the status code and response data
        status_code = response.status_code

        # Verify that the status code is 401 (Unoutorized)
        assert status_code == 401

    def test_Unautorized_Payments(self):
        _data = {
            'url': 'http://localhost:8000/payments',
            'api_key': 'a1b2c3d4e5',
        }
        url = _data['url']

        # Send a GET request to the API
        response = requests.get(url, headers={'API_KEY': _data['api_key']})

        # Get the status code and response data
        status_code = response.status_code

        # Verify that the status code is 401 (Unoutorized)
        assert status_code == 401

    def test_Unautorized_Blling(self):
        _data = {
            'url': 'http://localhost:8000/billing',
            'api_key': 'a1b2c3d4e5',
        }
        url = _data['url']

        # Send a GET request to the API
        response = requests.get(url, headers={'API_KEY': _data['api_key']})

        # Get the status code and response data
        status_code = response.status_code

        # Verify that the status code is 401 (Unoutorized)
        assert status_code == 401

    # def test_Unautorized_Reservation(self):
    #     _data = {
    #         'url': 'http://localhost:8000/reservations',
    #         'api_key': 'a1b2c3d4e5',
    #     }
    #     url = _data['url']

    #     # Send a GET request to the API
    #     response = requests.get(url, headers={'API_KEY': _data['api_key']})

    #     # Get the status code and response data
    #     status_code = response.status_code

    #     # Verify that the status code is 401 (Unoutorized)
    #     assert status_code == 401
        
    # def test_GET_User_vehicle(self):

    
    # def test_GET_Payment(self):

    
    # def test_GET_User(self):


    # def test_GET_Reservation(self):


    # def test_GET_parking_lot(self):



if __name__ == '__main__':
    unittest.main()



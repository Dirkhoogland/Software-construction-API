import unittest
import pytest
import requests
import json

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

    def test_Login(self):
        # Setup login data
        url = "http://localhost:8000/login"
        login_data = {
            "username": "cindy.leenders42",
            "password": "6b37d1ec969838d29cb611deaff50a6b"
        }

        # Send POST request to the login endpoint
        response = requests.post(
            url,
            data=json.dumps(login_data),
            headers={"Content-Type": "application/json"}
        )

        # Extract status code and response
        status_code = response.status_code
        response_json = {}
        try:
            response_json = response.json()
        except Exception:
            pass  # In case response is not JSON, we just ignore it

        # Assert that login succeeds with HTTP 200
        self.assertEqual(status_code, 200, f"Expected 200, got {status_code}: {response.text}")

        # Optionally check that a session token is returned
        self.assertIn("session_token", response_json, "No session token found in response.")
        print("Login successful:", response_json)

    def test_retrieve_vehicle_status(self):
        # Setup login data
        url = "http://localhost:8000/login"
        login_data = {
            "username": "cindy.leenders42",
            "password": "6b37d1ec969838d29cb611deaff50a6b"
        }

        # Send POST request to the login endpoint
        response = requests.post(
            url,
            data=json.dumps(login_data),
            headers={"Content-Type": "application/json"}
        )

        data = response.json()
        token = data["session_token"]

        print("Session token:", token)

        # Step 2: Use token in Authorization header for /vehicles
        vehicles_url = "http://localhost:8000/vehicles"

        response = requests.get(
            vehicles_url,
            headers={
                "Authorization": token, 
                "Content-Type": "application/json"
            }
        )

        print("Status Code:", response.status_code)
        self.assertEqual(response.status_code, 200)

    def test_retrieve_vehicle_UserId(self):
        # Setup login data
        url = "http://localhost:8000/login"
        login_data = {
            "username": "cindy.leenders42",
            "password": "6b37d1ec969838d29cb611deaff50a6b"
        }

        # Send POST request to the login endpoint
        response = requests.post(
            url,
            data=json.dumps(login_data),
            headers={"Content-Type": "application/json"}
        )

        data = response.json()
        token = data["session_token"]

        print("Session token:", token)

        # Step 2: Use token in Authorization header for /vehicles
        vehicles_url = "http://localhost:8000/vehicles"

        response = requests.get(
            vehicles_url,
            headers={
                "Authorization": token, 
                "Content-Type": "application/json"
            }
        )

        data2 = response.json()
        self.assertGreaterEqual(data.Count, 1) # check if it contains data.
        self.assertEqual(data2[0]["user_id"], 1)

    #  "cindy.leenders42" == "76-KQQ-7"
    def test_retrive_vehicle_licenseplate(self): 
        # Setup login data
        url = "http://localhost:8000/login"
        login_data = {
            "username": "cindy.leenders42",
            "password": "6b37d1ec969838d29cb611deaff50a6b"
        }

        # Send POST request to the login endpoint
        response = requests.post(
            url,
            data=json.dumps(login_data),
            headers={"Content-Type": "application/json"}
        )

        data = response.json()
        token = data["session_token"]

        print("Session token:", token)

        # Step 2: Use token in Authorization header for /vehicles
        vehicles_url = "http://localhost:8000/vehicles"

        response = requests.get(
            vehicles_url,
            headers={
                "Authorization": token, 
                "Content-Type": "application/json"
            }
        )

        data2 = response.json()
        self.assertGreaterEqual(data.Count, 1) # check if it contains data.
        self.assertEqual(data2[0]["license_plate"], "76-KQQ-7")


    # "cindy.leenders42" == "make":"Peugeot", "model":"308"
    def test_retrive_vehicle_make_and_model(self): 
        # Setup login data
        url = "http://localhost:8000/login"
        login_data = {
            "username": "cindy.leenders42",
            "password": "6b37d1ec969838d29cb611deaff50a6b"
        }

        # Send POST request to the login endpoint
        response = requests.post(
            url,
            data=json.dumps(login_data),
            headers={"Content-Type": "application/json"}
        )

        data = response.json()
        token = data["session_token"]

        print("Session token:", token)

        # Step 2: Use token in Authorization header for /vehicles
        vehicles_url = "http://localhost:8000/vehicles"

        response = requests.get(
            vehicles_url,
            headers={
                "Authorization": token, 
                "Content-Type": "application/json"
            }
        )

        data2 = response.json()
        self.assertGreaterEqual(data.Count, 1) # check if it contains data.
        self.assertEqual(data2[0]["make"], "Peugeot")
        self.assertEqual(data2[0]["model"], "308")

if __name__ == '__main__':
    unittest.main()



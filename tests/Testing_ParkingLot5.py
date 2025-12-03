import requests

BASE_URL = "http://localhost:8000"

# Test 1: POST /parking-lots/{id}/sessions/start
def test_start_parking_session():
    # Login wordt getest
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    # Start arkeersessie wordt getest
    response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/start",
        headers=headers,
        json={"licenseplate": "AB-123-CD"}
    )
    assert response.status_code == 200
    assert "Session started" in response.text

def test_start_session_without_auth():
    response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/start",
        json={"licenseplate": "AB-123-CD"}
    )
    assert response.status_code == 401

# Test 2: POST /parking-lots/{id}/sessions/stop
def test_stop_parking_session():
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    # Start eerst een sessie
    requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/start",
        headers=headers,
        json={"licenseplate": "XY-789-ZZ"}
    )
    
    # Stop de sessie
    response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/stop",
        headers=headers,
        json={"licenseplate": "XY-789-ZZ"}
    )
    assert response.status_code == 200
    assert "Session stopped" in response.text

def test_stop_session_without_auth():
    response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/stop",
        json={"licenseplate": "AB-123-CD"}
    )
    assert response.status_code == 401

# Test 3: GET /parking-lots/{id}/sessions
def test_get_parking_sessions():
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    response = requests.get(
        f"{BASE_URL}/parking-lots/1/sessions",
        headers=headers
    )
    assert response.status_code == 200
    assert isinstance(response.json(), list)

def test_get_sessions_without_auth():
    response = requests.get(f"{BASE_URL}/parking-lots/1/sessions")
    assert response.status_code == 401

# Test 4: GET /parking-lots/{id}/sessions/{sid}
def test_get_specific_session():
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    # First create a session to get a valid ID
    start_response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/start",
        headers=headers,
        json={"licenseplate": "TEST-123"}
    )
    
    response = requests.get(
        f"{BASE_URL}/parking-lots/1/sessions/1",
        headers=headers
    )
    # Kan 200, 403 of 404 zijn afhankelijk van rechten en of sessie bestaat
    assert response.status_code in [200, 403, 404]

def test_get_specific_session_without_auth():
    response = requests.get(f"{BASE_URL}/parking-lots/1/sessions/1")
    assert response.status_code == 401

# Test 5: DELETE /parking-lots/{id}/sessions/{sid}
def test_delete_session():
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    # First create a session to delete
    requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/start",
        headers=headers,
        json={"licenseplate": "DELETE-TEST"}
    )
    
    response = requests.delete(
        f"{BASE_URL}/parking-lots/1/sessions/1",
        headers=headers
    )
    # Kan 200, 403 of 404 zijn afhankelijk van rechten
    assert response.status_code in [200, 403, 404]

def test_delete_session_without_auth():
    response = requests.delete(f"{BASE_URL}/parking-lots/1/sessions/1")
    assert response.status_code == 401

# Test 6: Test starting session with missing license plate
def test_start_session_missing_license_plate():
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/start",
        headers=headers,
        json={}  # Missing licenseplate
    )
    assert response.status_code == 401  # Based on Python code, it returns 401 for missing field

# Test 7: Test stopping non-existent session
def test_stop_nonexistent_session():
    login_response = requests.post(
        f"{BASE_URL}/login",
        json={"username": "testuser", "password": "password"}
    )
    token = login_response.json()["session_token"]
    headers = {"Authorization": token, "Content-Type": "application/json"}
    
    response = requests.post(
        f"{BASE_URL}/parking-lots/1/sessions/stop",
        headers=headers,
        json={"licenseplate": "NON-EXISTENT"}
    )
    assert response.status_code in [401, 404]  # Based on Python code logic

#run de testen ziyab
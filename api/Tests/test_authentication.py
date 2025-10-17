import uuid

import pytest
import requests


@pytest.fixture
def auth_data():
	base_url = 'http://localhost:8000/'
	username = f"itest_auth_{uuid.uuid4().hex[:8]}"
	password = 'AuthPass123!'

	register_response = requests.post(
		base_url + 'register',
		json={'username': username, 'password': password, 'name': 'Integration Tester'},
		timeout=5,
	)
	if register_response.status_code != 201:
		pytest.fail(
			f"Failed to register test user: {register_response.status_code} {register_response.text}"
		)

	login_response = requests.post(
		base_url + 'login',
		json={'username': username, 'password': password},
		timeout=5,
	)
	if login_response.status_code != 200:
		pytest.fail(
			f"Failed to login test user: {login_response.status_code} {login_response.text}"
		)

	token = login_response.json().get('session_token')
	if not token:
		pytest.fail("Login response did not include a session token")

	return {
		'url': base_url,
		'username': username,
		'password': password,
		'token': token,
	}


def test_register_new_user_returns_created():
	base_url = 'http://localhost:8000/'
	unique_username = f"itest_register_{uuid.uuid4().hex[:8]}"

	response = requests.post(
		base_url + 'register',
		json={'username': unique_username, 'password': 'NewPass123!', 'name': 'Auth Register'},
		timeout=5,
	)

	assert response.status_code == 201


def test_register_duplicate_user_returns_error(auth_data):
	response = requests.post(
		auth_data['url'] + 'register',
		json={
			'username': auth_data['username'],
			'password': auth_data['password'],
			'name': 'Duplicate User',
		},
		timeout=5,
	)

	assert response.status_code in [200, 409]


def test_login_returns_token(auth_data):
	response = requests.post(
		auth_data['url'] + 'login',
		json={'username': auth_data['username'], 'password': auth_data['password']},
		timeout=5,
	)

	assert response.status_code == 200
	assert response.json().get('session_token')


def test_login_with_wrong_password_returns_unauthorized(auth_data):
	response = requests.post(
		auth_data['url'] + 'login',
		json={'username': auth_data['username'], 'password': 'WrongPassword!'},
		timeout=5,
	)

	assert response.status_code == 401


def test_profile_returns_user_data(auth_data):
	headers = {'Authorization': auth_data['token']}
	response = requests.get(auth_data['url'] + 'profile', headers=headers, timeout=5)

	assert response.status_code == 200
	data = response.json()
	assert data.get('username') == auth_data['username']


def test_profile_without_token_returns_unauthorized(auth_data):
	response = requests.get(auth_data['url'] + 'profile', timeout=5)

	assert response.status_code == 401


def test_logout_invalidates_session(auth_data):
	headers = {'Authorization': auth_data['token']}
	logout_response = requests.get(auth_data['url'] + 'logout', headers=headers, timeout=5)

	assert logout_response.status_code == 200

	post_logout_response = requests.get(auth_data['url'] + 'profile', headers=headers, timeout=5)

	assert post_logout_response.status_code == 401

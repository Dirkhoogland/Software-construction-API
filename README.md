# Parking Management API with Swagger

A comprehensive parking management system API with Swagger/OpenAPI documentation.

## Features

- **User Authentication** - Register, login, logout, profile management
- **Parking Lot Management** - CRUD operations for parking lots (Admin only)
- **Parking Sessions** - Start/stop parking sessions
- **Vehicle Management** - Add, update, delete user vehicles
- **Reservations** - Create, update, delete parking reservations
- **Payments** - Process payments and refunds
- **Billing** - Generate billing information
- **Swagger UI** - Interactive API documentation

## Quick Start

### Option 1: Using the Batch Script (Windows)
1. Double-click `start_api.bat` to start the server
2. Open your browser and go to `http://localhost:8000/swagger/`

### Option 2: Manual Start
1. Install dependencies:
   ```bash
   pip install -r requirements.txt
   ```

2. Navigate to the api directory:
   ```bash
   cd api
   ```

3. Start the Flask server:
   ```bash
   python flask_server.py
   ```

4. Open your browser and visit:
   - API Base URL: `http://localhost:8000/api`
   - Swagger UI: `http://localhost:8000/swagger/`

## API Endpoints

### Authentication
- `POST /api/auth/register` - Register a new user
- `POST /api/auth/login` - Login and get session token
- `GET /api/auth/logout` - Logout user

### Profile
- `GET /api/profile` - Get user profile
- `PUT /api/profile` - Update user profile

### Parking Lots
- `GET /api/parking-lots` - Get all parking lots
- `POST /api/parking-lots` - Create parking lot (Admin)
- `GET /api/parking-lots/{id}` - Get specific parking lot
- `PUT /api/parking-lots/{id}` - Update parking lot (Admin)
- `DELETE /api/parking-lots/{id}` - Delete parking lot (Admin)

### Parking Sessions
- `POST /api/parking-lots/{id}/sessions/start` - Start parking session
- `POST /api/parking-lots/{id}/sessions/stop` - Stop parking session
- `GET /api/parking-lots/{id}/sessions` - Get parking sessions
- `GET /api/parking-lots/{id}/sessions/{session_id}` - Get specific session
- `DELETE /api/parking-lots/{id}/sessions/{session_id}` - Delete session (Admin)

### Reservations
- `POST /api/reservations` - Create reservation
- `GET /api/reservations/{id}` - Get specific reservation
- `PUT /api/reservations/{id}` - Update reservation
- `DELETE /api/reservations/{id}` - Delete reservation

### Vehicles
- `GET /api/vehicles` - Get user vehicles
- `POST /api/vehicles` - Add new vehicle
- `PUT /api/vehicles/{id}` - Update vehicle
- `DELETE /api/vehicles/{id}` - Delete vehicle
- `POST /api/vehicles/{id}/entry` - Vehicle entry validation

### Payments
- `GET /api/payments` - Get user payments
- `POST /api/payments` - Create payment
- `POST /api/payments/refund` - Create refund (Admin)
- `PUT /api/payments/{id}` - Complete payment

### Billing
- `GET /api/billing` - Get user billing
- `GET /api/billing/{username}` - Get user billing (Admin)

## Authentication

Most endpoints require authentication. After logging in, include the session token in the `Authorization` header:

```
Authorization: your-session-token-here
```

## Using Swagger UI

1. Start the server using one of the methods above
2. Open `http://localhost:8000/swagger/` in your browser
3. You'll see the interactive API documentation
4. To test authenticated endpoints:
   - First, use the `/api/auth/login` endpoint to get a session token
   - Click the "Authorize" button (🔓) at the top of the Swagger UI
   - Enter your session token in the "Authorization" field
   - Click "Authorize" and then "Close"
   - Now you can test authenticated endpoints

## Sample API Usage

### 1. Register a User
```bash
curl -X POST "http://localhost:8000/api/auth/register" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "john_doe",
    "password": "password123", 
    "name": "John Doe"
  }'
```

### 2. Login
```bash
curl -X POST "http://localhost:8000/api/auth/login" \
  -H "Content-Type: application/json" \
  -d '{
    "username": "john_doe",
    "password": "password123"
  }'
```

### 3. Get Parking Lots (no auth required)
```bash
curl -X GET "http://localhost:8000/api/parking-lots"
```

### 4. Start Parking Session (requires auth)
```bash
curl -X POST "http://localhost:8000/api/parking-lots/1/sessions/start" \
  -H "Authorization: your-session-token" \
  -H "Content-Type: application/json" \
  -d '{
    "licenseplate": "ABC-123"
  }'
```

## Data Storage

The API uses JSON files for data storage:
- `api/data/users.json` - User accounts
- `api/data/parking-lots.json` - Parking lot information
- `api/data/reservations.json` - Reservations
- `api/data/vehicles.json` - User vehicles
- `api/data/payments.json` - Payment transactions
- `api/data/pdata/p{lot_id}-sessions.json` - Parking sessions per lot

## Original Server

The original HTTP server implementation is still available in `api/server.py` if needed for reference or compatibility.

## Troubleshooting

### Port Already in Use
If port 8000 is already in use, modify the port in `flask_server.py`:
```python
app.run(debug=True, host='localhost', port=8001)  # Change to different port
```

### Missing Dependencies
If you get import errors, ensure all dependencies are installed:
```bash
pip install -r requirements.txt
```

### Data Files Not Found
If you get file not found errors, ensure the data directory and JSON files exist in the `api/data/` directory.
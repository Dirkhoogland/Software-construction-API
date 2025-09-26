import json
import hashlib
import uuid
from datetime import datetime
from flask import Flask, request, jsonify
from flask_restx import Api, Resource, fields, Namespace
from flask_cors import CORS
from storage_utils import load_json, save_data, save_user_data, load_parking_lot_data, save_parking_lot_data, save_reservation_data, load_reservation_data, load_payment_data, save_payment_data
from session_manager import add_session, remove_session, get_session
import session_calculator as sc

app = Flask(__name__)
CORS(app)  # Enable CORS for all domains on all routes

# Configure Flask-RESTX
app.config['RESTX_MASK_SWAGGER'] = False
api = Api(
    app,
    version='1.0',
    title='Parking Management API',
    description='A comprehensive parking management system API',
    doc='/swagger/',  # Swagger UI will be available at /swagger/
    prefix='/api'
)

# Define namespaces
auth_ns = Namespace('auth', description='Authentication operations')
parking_ns = Namespace('parking-lots', description='Parking lot operations')
reservations_ns = Namespace('reservations', description='Reservation operations')
vehicles_ns = Namespace('vehicles', description='Vehicle operations')
payments_ns = Namespace('payments', description='Payment operations')
billing_ns = Namespace('billing', description='Billing operations')
profile_ns = Namespace('profile', description='User profile operations')

api.add_namespace(auth_ns)
api.add_namespace(parking_ns)
api.add_namespace(reservations_ns)
api.add_namespace(vehicles_ns)
api.add_namespace(payments_ns)
api.add_namespace(billing_ns)
api.add_namespace(profile_ns)

# Define models for Swagger documentation
user_register_model = api.model('UserRegister', {
    'username': fields.String(required=True, description='Username', example='john_doe'),
    'password': fields.String(required=True, description='Password', example='password123'),
    'name': fields.String(required=True, description='Full name', example='John Doe')
})

user_login_model = api.model('UserLogin', {
    'username': fields.String(required=True, description='Username', example='john_doe'),
    'password': fields.String(required=True, description='Password', example='password123')
})

parking_lot_model = api.model('ParkingLot', {
    'name': fields.String(required=True, description='Parking lot name', example='Downtown Parking'),
    'location': fields.String(required=True, description='Location', example='123 Main St'),
    'capacity': fields.Integer(required=True, description='Total capacity', example=100),
    'available': fields.Integer(required=True, description='Available spots', example=75),
    'reserved': fields.Integer(description='Reserved spots', example=10),
    'tariff': fields.Float(required=True, description='Hourly rate', example=2.50),
    'daytariff': fields.Float(description='Daily rate', example=15.00)
})

session_start_model = api.model('SessionStart', {
    'licenseplate': fields.String(required=True, description='License plate', example='ABC-123')
})

reservation_model = api.model('Reservation', {
    'licenseplate': fields.String(required=True, description='License plate', example='ABC-123'),
    'startdate': fields.String(required=True, description='Start date', example='2023-12-01 10:00:00'),
    'enddate': fields.String(required=True, description='End date', example='2023-12-01 18:00:00'),
    'parkinglot': fields.String(required=True, description='Parking lot ID', example='1'),
    'user': fields.String(description='Username (admin only)', example='john_doe')
})

vehicle_model = api.model('Vehicle', {
    'name': fields.String(required=True, description='Vehicle name', example='My Honda'),
    'license_plate': fields.String(required=True, description='License plate', example='ABC-123')
})

payment_model = api.model('Payment', {
    'transaction': fields.String(required=True, description='Transaction ID'),
    'amount': fields.Float(required=True, description='Payment amount', example=25.50)
})

payment_complete_model = api.model('PaymentComplete', {
    't_data': fields.Raw(description='Transaction data'),
    'validation': fields.String(required=True, description='Validation hash')
})

refund_model = api.model('Refund', {
    'amount': fields.Float(required=True, description='Refund amount', example=10.00),
    'transaction': fields.String(description='Original transaction ID'),
    'coupled_to': fields.String(description='Coupled transaction')
})

profile_update_model = api.model('ProfileUpdate', {
    'name': fields.String(description='Full name'),
    'password': fields.String(description='New password')
})

# Helper function to check authentication
def require_auth():
    """Check if request has valid authentication token"""
    token = request.headers.get('Authorization')
    if not token or not get_session(token):
        api.abort(401, 'Unauthorized: Invalid or missing session token')
    return get_session(token)

def require_admin():
    """Check if request has valid admin authentication"""
    session_user = require_auth()
    if session_user.get('role') != 'ADMIN':
        api.abort(403, 'Access denied: Admin role required')
    return session_user

# Authentication endpoints
@auth_ns.route('/register')
class Register(Resource):
    @auth_ns.expect(user_register_model)
    @auth_ns.doc('register_user')
    def post(self):
        """Register a new user"""
        data = request.get_json()
        username = data.get("username")
        password = data.get("password")
        name = data.get("name")
        
        if not all([username, password, name]):
            return {'error': 'Missing required fields'}, 400
            
        hashed_password = hashlib.md5(password.encode()).hexdigest()
        users = load_json('data/users.json')
        
        for user in users:
            if username == user['username']:
                return {'error': 'Username already taken'}, 409
                
        users.append({
            'username': username,
            'password': hashed_password,
            'name': name
        })
        save_user_data(users)
        return {'message': 'User created successfully'}, 201

@auth_ns.route('/login')
class Login(Resource):
    @auth_ns.expect(user_login_model)
    @auth_ns.doc('login_user')
    def post(self):
        """Login user and get session token"""
        data = request.get_json()
        username = data.get("username")
        password = data.get("password")
        
        if not username or not password:
            return {'error': 'Missing credentials'}, 400
            
        hashed_password = hashlib.md5(password.encode()).hexdigest()
        users = load_json('data/users.json')
        
        for user in users:
            if user.get("username") == username and user.get("password") == hashed_password:
                token = str(uuid.uuid4())
                add_session(token, user)
                return {'message': 'User logged in', 'session_token': token}, 200
                
        return {'error': 'Invalid credentials'}, 401

@auth_ns.route('/logout')
class Logout(Resource):
    @auth_ns.doc('logout_user', security='apikey')
    def get(self):
        """Logout user"""
        token = request.headers.get('Authorization')
        if token and get_session(token):
            remove_session(token)
            return {'message': 'User logged out'}, 200
        return {'error': 'Invalid session token'}, 400

# Profile endpoints
@profile_ns.route('')
class Profile(Resource):
    @profile_ns.doc('get_profile', security='apikey')
    def get(self):
        """Get user profile"""
        session_user = require_auth()
        return session_user, 200
    
    @profile_ns.expect(profile_update_model)
    @profile_ns.doc('update_profile', security='apikey')
    def put(self):
        """Update user profile"""
        session_user = require_auth()
        data = request.get_json()
        
        data["username"] = session_user["username"]
        if data.get("password"):
            data["password"] = hashlib.md5(data["password"].encode()).hexdigest()
        
        save_user_data(data)
        return {'message': 'User updated successfully'}, 200

# Parking lot endpoints
@parking_ns.route('')
class ParkingLots(Resource):
    @parking_ns.doc('get_parking_lots')
    def get(self):
        """Get all parking lots"""
        parking_lots = load_parking_lot_data()
        return parking_lots, 200
    
    @parking_ns.expect(parking_lot_model)
    @parking_ns.doc('create_parking_lot', security='apikey')
    def post(self):
        """Create a new parking lot (Admin only)"""
        require_admin()
        data = request.get_json()
        
        parking_lots = load_parking_lot_data()
        new_lid = str(len(parking_lots) + 1)
        parking_lots[new_lid] = data
        save_parking_lot_data(parking_lots)
        
        return {'message': f'Parking lot saved under ID: {new_lid}'}, 201

@parking_ns.route('/<string:lot_id>')
class ParkingLot(Resource):
    @parking_ns.doc('get_parking_lot')
    def get(self, lot_id):
        """Get specific parking lot"""
        parking_lots = load_parking_lot_data()
        if lot_id not in parking_lots:
            return {'error': 'Parking lot not found'}, 404
        return parking_lots[lot_id], 200
    
    @parking_ns.expect(parking_lot_model)
    @parking_ns.doc('update_parking_lot', security='apikey')
    def put(self, lot_id):
        """Update parking lot (Admin only)"""
        require_admin()
        parking_lots = load_parking_lot_data()
        
        if lot_id not in parking_lots:
            return {'error': 'Parking lot not found'}, 404
            
        data = request.get_json()
        parking_lots[lot_id] = data
        save_parking_lot_data(parking_lots)
        
        return {'message': 'Parking lot modified'}, 200
    
    @parking_ns.doc('delete_parking_lot', security='apikey')
    def delete(self, lot_id):
        """Delete parking lot (Admin only)"""
        require_admin()
        parking_lots = load_parking_lot_data()
        
        if lot_id not in parking_lots:
            return {'error': 'Parking lot not found'}, 404
            
        del parking_lots[lot_id]
        save_parking_lot_data(parking_lots)
        
        return {'message': 'Parking lot deleted'}, 200

@parking_ns.route('/<string:lot_id>/sessions/start')
class StartSession(Resource):
    @parking_ns.expect(session_start_model)
    @parking_ns.doc('start_parking_session', security='apikey')
    def post(self, lot_id):
        """Start a parking session"""
        session_user = require_auth()
        data = request.get_json()
        
        if 'licenseplate' not in data:
            return {'error': 'License plate required'}, 400
            
        sessions = load_json(f'data/pdata/p{lot_id}-sessions.json')
        filtered = {key: value for key, value in sessions.items() 
                   if value.get("licenseplate") == data['licenseplate'] and not value.get('stopped')}
                   
        if len(filtered) > 0:
            return {'error': 'Cannot start a session when another session for this license plate is already started'}, 409
            
        session = {
            "licenseplate": data['licenseplate'],
            "started": datetime.now().strftime("%d-%m-%Y %H:%M:%S"),
            "stopped": None,
            "user": session_user["username"]
        }
        sessions[str(len(sessions) + 1)] = session
        save_data(f'data/pdata/p{lot_id}-sessions.json', sessions)
        
        return {'message': f'Session started for: {data["licenseplate"]}'}, 200

@parking_ns.route('/<string:lot_id>/sessions/stop')
class StopSession(Resource):
    @parking_ns.expect(session_start_model)
    @parking_ns.doc('stop_parking_session', security='apikey')
    def post(self, lot_id):
        """Stop a parking session"""
        require_auth()
        data = request.get_json()
        
        if 'licenseplate' not in data:
            return {'error': 'License plate required'}, 400
            
        sessions = load_json(f'data/pdata/p{lot_id}-sessions.json')
        filtered = {key: value for key, value in sessions.items() 
                   if value.get("licenseplate") == data['licenseplate'] and not value.get('stopped')}
                   
        if len(filtered) == 0:
            return {'error': 'Cannot stop a session when there is no active session for this license plate'}, 404
            
        sid = next(iter(filtered))
        sessions[sid]["stopped"] = datetime.now().strftime("%d-%m-%Y %H:%M:%S")
        save_data(f'data/pdata/p{lot_id}-sessions.json', sessions)
        
        return {'message': f'Session stopped for: {data["licenseplate"]}'}, 200

@parking_ns.route('/<string:lot_id>/sessions')
class ParkingSessions(Resource):
    @parking_ns.doc('get_parking_sessions', security='apikey')
    def get(self, lot_id):
        """Get parking sessions for a lot"""
        session_user = require_auth()
        parking_lots = load_parking_lot_data()
        
        if lot_id not in parking_lots:
            return {'error': 'Parking lot not found'}, 404
            
        sessions = load_json(f'data/pdata/p{lot_id}-sessions.json')
        
        if session_user.get('role') == 'ADMIN':
            return sessions, 200
        else:
            user_sessions = {k: v for k, v in sessions.items() if v.get('user') == session_user['username']}
            return user_sessions, 200

@parking_ns.route('/<string:lot_id>/sessions/<string:session_id>')
class ParkingSession(Resource):
    @parking_ns.doc('get_parking_session', security='apikey')
    def get(self, lot_id, session_id):
        """Get specific parking session"""
        session_user = require_auth()
        sessions = load_json(f'data/pdata/p{lot_id}-sessions.json')
        
        if session_id not in sessions:
            return {'error': 'Session not found'}, 404
            
        session = sessions[session_id]
        if session_user.get('role') != 'ADMIN' and session_user["username"] != session.get("user"):
            return {'error': 'Access denied'}, 403
            
        return session, 200
    
    @parking_ns.doc('delete_parking_session', security='apikey')
    def delete(self, lot_id, session_id):
        """Delete parking session (Admin only)"""
        require_admin()
        sessions = load_json(f'data/pdata/p{lot_id}-sessions.json')
        
        if session_id not in sessions:
            return {'error': 'Session not found'}, 404
            
        del sessions[session_id]
        save_data(f'data/pdata/p{lot_id}-sessions.json', sessions)
        
        return {'message': 'Session deleted'}, 200

# Reservation endpoints
@reservations_ns.route('')
class Reservations(Resource):
    @reservations_ns.expect(reservation_model)
    @reservations_ns.doc('create_reservation', security='apikey')
    def post(self):
        """Create a new reservation"""
        session_user = require_auth()
        data = request.get_json()
        
        required_fields = ["licenseplate", "startdate", "enddate", "parkinglot"]
        for field in required_fields:
            if field not in data:
                return {'error': f'Required field missing: {field}'}, 400
                
        reservations = load_reservation_data()
        parking_lots = load_parking_lot_data()
        
        if data.get("parkinglot") not in parking_lots:
            return {'error': 'Parking lot not found'}, 404
            
        if session_user.get('role') == 'ADMIN':
            if "user" not in data:
                return {'error': 'Required field missing: user'}, 400
        else:
            data["user"] = session_user["username"]
            
        rid = str(len(reservations) + 1)
        reservations[rid] = data
        data["id"] = rid
        
        parking_lots[data["parkinglot"]]["reserved"] = parking_lots[data["parkinglot"]].get("reserved", 0) + 1
        save_reservation_data(reservations)
        save_parking_lot_data(parking_lots)
        
        return {'status': 'Success', 'reservation': data}, 201

@reservations_ns.route('/<string:reservation_id>')
class Reservation(Resource):
    @reservations_ns.doc('get_reservation', security='apikey')
    def get(self, reservation_id):
        """Get specific reservation"""
        session_user = require_auth()
        reservations = load_reservation_data()
        
        if reservation_id not in reservations:
            return {'error': 'Reservation not found'}, 404
            
        reservation = reservations[reservation_id]
        if (session_user.get('role') != 'ADMIN' and 
            session_user["username"] != reservation.get("user")):
            return {'error': 'Access denied'}, 403
            
        return reservation, 200
    
    @reservations_ns.expect(reservation_model)
    @reservations_ns.doc('update_reservation', security='apikey')
    def put(self, reservation_id):
        """Update reservation"""
        session_user = require_auth()
        reservations = load_reservation_data()
        
        if reservation_id not in reservations:
            return {'error': 'Reservation not found'}, 404
            
        data = request.get_json()
        required_fields = ["licenseplate", "startdate", "enddate", "parkinglot"]
        for field in required_fields:
            if field not in data:
                return {'error': f'Required field missing: {field}'}, 400
                
        if session_user.get('role') == 'ADMIN':
            if "user" not in data:
                return {'error': 'Required field missing: user'}, 400
        else:
            data["user"] = session_user["username"]
            
        reservations[reservation_id] = data
        save_reservation_data(reservations)
        
        return {'status': 'Updated', 'reservation': data}, 200
    
    @reservations_ns.doc('delete_reservation', security='apikey')
    def delete(self, reservation_id):
        """Delete reservation"""
        session_user = require_auth()
        reservations = load_reservation_data()
        parking_lots = load_parking_lot_data()
        
        if reservation_id not in reservations:
            return {'error': 'Reservation not found'}, 404
            
        reservation = reservations[reservation_id]
        if (session_user.get('role') != 'ADMIN' and 
            session_user["username"] != reservation.get("user")):
            return {'error': 'Access denied'}, 403
            
        pid = reservation["parkinglot"]
        if pid in parking_lots:
            parking_lots[pid]["reserved"] = max(0, parking_lots[pid].get("reserved", 0) - 1)
            
        del reservations[reservation_id]
        save_reservation_data(reservations)
        save_parking_lot_data(parking_lots)
        
        return {'status': 'Deleted'}, 200

# Vehicle endpoints
@vehicles_ns.route('')
class Vehicles(Resource):
    @vehicles_ns.doc('get_vehicles', security='apikey')
    def get(self):
        """Get user vehicles"""
        session_user = require_auth()
        vehicles = load_json("data/vehicles.json")
        return vehicles.get(session_user["username"], {}), 200
    
    @vehicles_ns.expect(vehicle_model)
    @vehicles_ns.doc('create_vehicle', security='apikey')
    def post(self):
        """Add a new vehicle"""
        session_user = require_auth()
        data = request.get_json()
        
        required_fields = ["name", "license_plate"]
        for field in required_fields:
            if field not in data:
                return {'error': f'Required field missing: {field}'}, 400
                
        vehicles = load_json("data/vehicles.json")
        uvehicles = vehicles.get(session_user["username"], {})
        lid = data["license_plate"].replace("-", "")
        
        if lid in uvehicles:
            return {'error': 'Vehicle already exists', 'data': uvehicles.get(lid)}, 409
            
        if session_user["username"] not in vehicles:
            vehicles[session_user["username"]] = {}
            
        vehicles[session_user["username"]][lid] = {
            "licenseplate": data["license_plate"],
            "name": data["name"],
            "created_at": datetime.now(),
            "updated_at": datetime.now()
        }
        save_data("data/vehicles.json", vehicles)
        
        return {'status': 'Success', 'vehicle': data}, 201

@vehicles_ns.route('/<string:vehicle_id>')
class Vehicle(Resource):
    @vehicles_ns.expect(vehicle_model)
    @vehicles_ns.doc('update_vehicle', security='apikey')
    def put(self, vehicle_id):
        """Update vehicle"""
        session_user = require_auth()
        data = request.get_json()
        
        if "name" not in data:
            return {'error': 'Required field missing: name'}, 400
            
        vehicles = load_json("data/vehicles.json")
        if session_user["username"] not in vehicles:
            vehicles[session_user["username"]] = {}
            
        uvehicles = vehicles[session_user["username"]]
        
        if vehicle_id not in uvehicles:
            vehicles[session_user["username"]][vehicle_id] = {
                "licenseplate": data.get("license_plate"),
                "name": data["name"],
                "created_at": datetime.now(),
                "updated_at": datetime.now()
            }
        else:
            vehicles[session_user["username"]][vehicle_id]["name"] = data["name"]
            vehicles[session_user["username"]][vehicle_id]["updated_at"] = datetime.now()
            
        save_data("data/vehicles.json", vehicles)
        
        return {'status': 'Success', 'vehicle': vehicles[session_user["username"]][vehicle_id]}, 200
    
    @vehicles_ns.doc('delete_vehicle', security='apikey')
    def delete(self, vehicle_id):
        """Delete vehicle"""
        session_user = require_auth()
        vehicles = load_json("data/vehicles.json")
        uvehicles = vehicles.get(session_user["username"], {})
        
        if vehicle_id not in uvehicles:
            return {'error': 'Vehicle not found'}, 404
            
        del vehicles[session_user["username"]][vehicle_id]
        save_data("data/vehicles.json", vehicles)
        
        return {'status': 'Deleted'}, 200

@vehicles_ns.route('/<string:vehicle_id>/entry')
class VehicleEntry(Resource):
    @vehicles_ns.doc('vehicle_entry', security='apikey')
    def post(self, vehicle_id):
        """Vehicle entry validation"""
        session_user = require_auth()
        data = request.get_json()
        
        if "parkinglot" not in data:
            return {'error': 'Required field missing: parkinglot'}, 400
            
        vehicles = load_json("data/vehicles.json")
        uvehicles = vehicles.get(session_user["username"], {})
        
        if vehicle_id not in uvehicles:
            return {'error': 'Vehicle does not exist'}, 404
            
        return {'status': 'Accepted', 'vehicle': uvehicles[vehicle_id]}, 200

# Payment endpoints
@payments_ns.route('')
class Payments(Resource):
    @payments_ns.doc('get_payments', security='apikey')
    def get(self):
        """Get user payments"""
        session_user = require_auth()
        payments = []
        
        for payment in load_payment_data():
            if payment.get("initiator") == session_user["username"] or payment.get("username") == session_user["username"]:
                payments.append(payment)
                
        return payments, 200
    
    @payments_ns.expect(payment_model)
    @payments_ns.doc('create_payment', security='apikey')
    def post(self):
        """Create a new payment"""
        session_user = require_auth()
        data = request.get_json()
        
        required_fields = ["transaction", "amount"]
        for field in required_fields:
            if field not in data:
                return {'error': f'Required field missing: {field}'}, 400
                
        payment = {
            "transaction": data.get("transaction"),
            "amount": data.get("amount", 0),
            "initiator": session_user["username"],
            "created_at": datetime.now().strftime("%d-%m-%Y %H:%M:%S"),
            "completed": False,
            "hash": sc.generate_transaction_validation_hash()
        }
        
        payments = load_payment_data()
        payments.append(payment)
        save_payment_data(payments)
        
        return {'status': 'Success', 'payment': payment}, 201

@payments_ns.route('/refund')
class PaymentRefund(Resource):
    @payments_ns.expect(refund_model)
    @payments_ns.doc('create_refund', security='apikey')
    def post(self):
        """Create a refund (Admin only)"""
        session_user = require_admin()
        data = request.get_json()
        
        if "amount" not in data:
            return {'error': 'Required field missing: amount'}, 400
            
        payment = {
            "transaction": data.get("transaction", sc.generate_payment_hash(session_user["username"], str(datetime.now()))),
            "amount": -abs(data.get("amount", 0)),
            "coupled_to": data.get("coupled_to"),
            "processed_by": session_user["username"],
            "created_at": datetime.now().strftime("%d-%m-%Y %H:%M:%S"),
            "completed": False,
            "hash": sc.generate_transaction_validation_hash()
        }
        
        payments = load_payment_data()
        payments.append(payment)
        save_payment_data(payments)
        
        return {'status': 'Success', 'payment': payment}, 201

@payments_ns.route('/<string:payment_id>')
class Payment(Resource):
    @payments_ns.expect(payment_complete_model)
    @payments_ns.doc('complete_payment', security='apikey')
    def put(self, payment_id):
        """Complete a payment"""
        require_auth()
        data = request.get_json()
        
        required_fields = ["t_data", "validation"]
        for field in required_fields:
            if field not in data:
                return {'error': f'Required field missing: {field}'}, 400
                
        payments = load_payment_data()
        payment = next((p for p in payments if p.get("transaction") == payment_id), None)
        
        if not payment:
            return {'error': 'Payment not found'}, 404
            
        if payment["hash"] != data.get("validation"):
            return {'error': 'Validation failed', 'info': 'The validation of the security hash could not be validated for this transaction.'}, 401
            
        payment["completed"] = datetime.now().strftime("%d-%m-%Y %H:%M:%S")
        payment["t_data"] = data.get("t_data", {})
        save_payment_data(payments)
        
        return {'status': 'Success', 'payment': payment}, 200

# Billing endpoints
@billing_ns.route('')
class Billing(Resource):
    @billing_ns.doc('get_billing', security='apikey')
    def get(self):
        """Get user billing information"""
        session_user = require_auth()
        data = []
        
        for pid, parkinglot in load_parking_lot_data().items():
            try:
                sessions = load_json(f'data/pdata/p{pid}-sessions.json')
                for sid, session in sessions.items():
                    if session.get("user") == session_user["username"]:
                        amount, hours, days = sc.calculate_price(parkinglot, sid, session)
                        transaction = sc.generate_payment_hash(sid, session)
                        payed = sc.check_payment_amount(transaction)
                        
                        session_info = {k: v for k, v in session.items() if k in ["licenseplate", "started", "stopped"]}
                        session_info.update({"hours": hours, "days": days})
                        
                        parking_info = {k: v for k, v in parkinglot.items() if k in ["name", "location", "tariff", "daytariff"]}
                        
                        data.append({
                            "session": session_info,
                            "parking": parking_info,
                            "amount": amount,
                            "thash": transaction,
                            "payed": payed,
                            "balance": amount - payed
                        })
            except FileNotFoundError:
                continue
                
        return data, 200

@billing_ns.route('/<string:username>')
class UserBilling(Resource):
    @billing_ns.doc('get_user_billing', security='apikey')
    def get(self, username):
        """Get billing information for specific user (Admin only)"""
        require_admin()
        data = []
        
        for pid, parkinglot in load_parking_lot_data().items():
            try:
                sessions = load_json(f'data/pdata/p{pid}-sessions.json')
                for sid, session in sessions.items():
                    if session.get("user") == username:
                        amount, hours, days = sc.calculate_price(parkinglot, sid, session)
                        transaction = sc.generate_payment_hash(sid, session)
                        payed = sc.check_payment_amount(transaction)
                        
                        session_info = {k: v for k, v in session.items() if k in ["licenseplate", "started", "stopped"]}
                        session_info.update({"hours": hours, "days": days})
                        
                        parking_info = {k: v for k, v in parkinglot.items() if k in ["name", "location", "tariff", "daytariff"]}
                        
                        data.append({
                            "session": session_info,
                            "parking": parking_info,
                            "amount": amount,
                            "thash": transaction,
                            "payed": payed,
                            "balance": amount - payed
                        })
            except FileNotFoundError:
                continue
                
        return data, 200

# Add security definitions for Swagger UI
authorizations = {
    'apikey': {
        'type': 'apiKey',
        'in': 'header',
        'name': 'Authorization'
    }
}

api.authorizations = authorizations

if __name__ == '__main__':
    app.run(debug=True, host='localhost', port=8000)
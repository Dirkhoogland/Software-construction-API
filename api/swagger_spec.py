"""
OpenAPI specification for the Parking Management API
"""

openapi_spec = {
    "openapi": "3.0.0",
    "info": {
        "title": "Parking Management API",
        "description": "A comprehensive parking management system API",
        "version": "1.0.0"
    },
    "servers": [
        {
            "url": "http://localhost:8000",
            "description": "Development server"
        }
    ],
    "components": {
        "securitySchemes": {
            "ApiKeyAuth": {
                "type": "apiKey",
                "in": "header",
                "name": "Authorization"
            }
        },
        "schemas": {
            "UserRegister": {
                "type": "object",
                "required": ["username", "password", "name"],
                "properties": {
                    "username": {"type": "string", "example": "john_doe"},
                    "password": {"type": "string", "example": "password123"},
                    "name": {"type": "string", "example": "John Doe"}
                }
            },
            "UserLogin": {
                "type": "object",
                "required": ["username", "password"],
                "properties": {
                    "username": {"type": "string", "example": "john_doe"},
                    "password": {"type": "string", "example": "password123"}
                }
            },
            "ParkingLot": {
                "type": "object",
                "required": ["name", "location", "capacity", "available", "tariff"],
                "properties": {
                    "name": {"type": "string", "example": "Downtown Parking"},
                    "location": {"type": "string", "example": "123 Main St"},
                    "capacity": {"type": "integer", "example": 100},
                    "available": {"type": "integer", "example": 75},
                    "reserved": {"type": "integer", "example": 10},
                    "tariff": {"type": "number", "format": "float", "example": 2.50},
                    "daytariff": {"type": "number", "format": "float", "example": 15.00}
                }
            },
            "SessionStart": {
                "type": "object",
                "required": ["licenseplate"],
                "properties": {
                    "licenseplate": {"type": "string", "example": "ABC-123"}
                }
            },
            "Reservation": {
                "type": "object",
                "required": ["licenseplate", "startdate", "enddate", "parkinglot"],
                "properties": {
                    "licenseplate": {"type": "string", "example": "ABC-123"},
                    "startdate": {"type": "string", "example": "2023-12-01 10:00:00"},
                    "enddate": {"type": "string", "example": "2023-12-01 18:00:00"},
                    "parkinglot": {"type": "string", "example": "1"},
                    "user": {"type": "string", "example": "john_doe"}
                }
            },
            "Vehicle": {
                "type": "object",
                "required": ["name", "license_plate"],
                "properties": {
                    "name": {"type": "string", "example": "My Honda"},
                    "license_plate": {"type": "string", "example": "ABC-123"}
                }
            },
            "Payment": {
                "type": "object",
                "required": ["transaction", "amount"],
                "properties": {
                    "transaction": {"type": "string", "example": "txn_123456"},
                    "amount": {"type": "number", "format": "float", "example": 25.50}
                }
            },
            "Error": {
                "type": "object",
                "properties": {
                    "error": {"type": "string"},
                    "message": {"type": "string"}
                }
            }
        }
    },
    "paths": {
        "/register": {
            "post": {
                "summary": "Register a new user",
                "tags": ["Authentication"],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/UserRegister"}
                        }
                    }
                },
                "responses": {
                    "201": {"description": "User created successfully"},
                    "409": {"description": "Username already taken"},
                    "400": {"description": "Missing required fields"}
                }
            }
        },
        "/login": {
            "post": {
                "summary": "Login user and get session token",
                "tags": ["Authentication"],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/UserLogin"}
                        }
                    }
                },
                "responses": {
                    "200": {
                        "description": "Login successful",
                        "content": {
                            "application/json": {
                                "schema": {
                                    "type": "object",
                                    "properties": {
                                        "message": {"type": "string"},
                                        "session_token": {"type": "string"}
                                    }
                                }
                            }
                        }
                    },
                    "401": {"description": "Invalid credentials"},
                    "400": {"description": "Missing credentials"}
                }
            }
        },
        "/logout": {
            "get": {
                "summary": "Logout user",
                "tags": ["Authentication"],
                "security": [{"ApiKeyAuth": []}],
                "responses": {
                    "200": {"description": "User logged out"},
                    "400": {"description": "Invalid session token"}
                }
            }
        },
        "/profile": {
            "get": {
                "summary": "Get user profile",
                "tags": ["Profile"],
                "security": [{"ApiKeyAuth": []}],
                "responses": {
                    "200": {
                        "description": "User profile",
                        "content": {
                            "application/json": {
                                "schema": {
                                    "type": "object",
                                    "properties": {
                                        "username": {"type": "string"},
                                        "name": {"type": "string"},
                                        "role": {"type": "string"}
                                    }
                                }
                            }
                        }
                    },
                    "401": {"description": "Unauthorized"}
                }
            },
            "put": {
                "summary": "Update user profile",
                "tags": ["Profile"],
                "security": [{"ApiKeyAuth": []}],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {
                                "type": "object",
                                "properties": {
                                    "name": {"type": "string"},
                                    "password": {"type": "string"}
                                }
                            }
                        }
                    }
                },
                "responses": {
                    "200": {"description": "Profile updated"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/parking-lots": {
            "get": {
                "summary": "Get all parking lots",
                "tags": ["Parking Lots"],
                "responses": {
                    "200": {
                        "description": "List of parking lots",
                        "content": {
                            "application/json": {
                                "schema": {
                                    "type": "object",
                                    "additionalProperties": {"$ref": "#/components/schemas/ParkingLot"}
                                }
                            }
                        }
                    }
                }
            },
            "post": {
                "summary": "Create a new parking lot (Admin only)",
                "tags": ["Parking Lots"],
                "security": [{"ApiKeyAuth": []}],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/ParkingLot"}
                        }
                    }
                },
                "responses": {
                    "201": {"description": "Parking lot created"},
                    "403": {"description": "Access denied"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/parking-lots/{lot_id}": {
            "get": {
                "summary": "Get specific parking lot",
                "tags": ["Parking Lots"],
                "parameters": [
                    {
                        "name": "lot_id",
                        "in": "path",
                        "required": True,
                        "schema": {"type": "string"}
                    }
                ],
                "responses": {
                    "200": {
                        "description": "Parking lot details",
                        "content": {
                            "application/json": {
                                "schema": {"$ref": "#/components/schemas/ParkingLot"}
                            }
                        }
                    },
                    "404": {"description": "Parking lot not found"}
                }
            },
            "put": {
                "summary": "Update parking lot (Admin only)",
                "tags": ["Parking Lots"],
                "security": [{"ApiKeyAuth": []}],
                "parameters": [
                    {
                        "name": "lot_id",
                        "in": "path",
                        "required": True,
                        "schema": {"type": "string"}
                    }
                ],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/ParkingLot"}
                        }
                    }
                },
                "responses": {
                    "200": {"description": "Parking lot updated"},
                    "404": {"description": "Parking lot not found"},
                    "403": {"description": "Access denied"},
                    "401": {"description": "Unauthorized"}
                }
            },
            "delete": {
                "summary": "Delete parking lot (Admin only)",
                "tags": ["Parking Lots"],
                "security": [{"ApiKeyAuth": []}],
                "parameters": [
                    {
                        "name": "lot_id",
                        "in": "path",
                        "required": True,
                        "schema": {"type": "string"}
                    }
                ],
                "responses": {
                    "200": {"description": "Parking lot deleted"},
                    "404": {"description": "Parking lot not found"},
                    "403": {"description": "Access denied"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/parking-lots/{lot_id}/sessions/start": {
            "post": {
                "summary": "Start a parking session",
                "tags": ["Parking Sessions"],
                "security": [{"ApiKeyAuth": []}],
                "parameters": [
                    {
                        "name": "lot_id",
                        "in": "path",
                        "required": True,
                        "schema": {"type": "string"}
                    }
                ],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/SessionStart"}
                        }
                    }
                },
                "responses": {
                    "200": {"description": "Session started"},
                    "409": {"description": "Session already exists for license plate"},
                    "400": {"description": "License plate required"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/parking-lots/{lot_id}/sessions/stop": {
            "post": {
                "summary": "Stop a parking session",
                "tags": ["Parking Sessions"],
                "security": [{"ApiKeyAuth": []}],
                "parameters": [
                    {
                        "name": "lot_id",
                        "in": "path",
                        "required": True,
                        "schema": {"type": "string"}
                    }
                ],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/SessionStart"}
                        }
                    }
                },
                "responses": {
                    "200": {"description": "Session stopped"},
                    "404": {"description": "No active session found"},
                    "400": {"description": "License plate required"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/reservations": {
            "post": {
                "summary": "Create a new reservation",
                "tags": ["Reservations"],
                "security": [{"ApiKeyAuth": []}],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/Reservation"}
                        }
                    }
                },
                "responses": {
                    "201": {"description": "Reservation created"},
                    "404": {"description": "Parking lot not found"},
                    "400": {"description": "Missing required fields"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/vehicles": {
            "get": {
                "summary": "Get user vehicles",
                "tags": ["Vehicles"],
                "security": [{"ApiKeyAuth": []}],
                "responses": {
                    "200": {
                        "description": "User vehicles",
                        "content": {
                            "application/json": {
                                "schema": {
                                    "type": "object",
                                    "additionalProperties": {"$ref": "#/components/schemas/Vehicle"}
                                }
                            }
                        }
                    },
                    "401": {"description": "Unauthorized"}
                }
            },
            "post": {
                "summary": "Add a new vehicle",
                "tags": ["Vehicles"],
                "security": [{"ApiKeyAuth": []}],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/Vehicle"}
                        }
                    }
                },
                "responses": {
                    "201": {"description": "Vehicle added"},
                    "409": {"description": "Vehicle already exists"},
                    "400": {"description": "Missing required fields"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/payments": {
            "get": {
                "summary": "Get user payments",
                "tags": ["Payments"],
                "security": [{"ApiKeyAuth": []}],
                "responses": {
                    "200": {
                        "description": "User payments",
                        "content": {
                            "application/json": {
                                "schema": {
                                    "type": "array",
                                    "items": {"$ref": "#/components/schemas/Payment"}
                                }
                            }
                        }
                    },
                    "401": {"description": "Unauthorized"}
                }
            },
            "post": {
                "summary": "Create a new payment",
                "tags": ["Payments"],
                "security": [{"ApiKeyAuth": []}],
                "requestBody": {
                    "required": True,
                    "content": {
                        "application/json": {
                            "schema": {"$ref": "#/components/schemas/Payment"}
                        }
                    }
                },
                "responses": {
                    "201": {"description": "Payment created"},
                    "400": {"description": "Missing required fields"},
                    "401": {"description": "Unauthorized"}
                }
            }
        },
        "/billing": {
            "get": {
                "summary": "Get user billing information",
                "tags": ["Billing"],
                "security": [{"ApiKeyAuth": []}],
                "responses": {
                    "200": {
                        "description": "Billing information",
                        "content": {
                            "application/json": {
                                "schema": {
                                    "type": "array",
                                    "items": {
                                        "type": "object",
                                        "properties": {
                                            "session": {"type": "object"},
                                            "parking": {"type": "object"},
                                            "amount": {"type": "number"},
                                            "thash": {"type": "string"},
                                            "payed": {"type": "number"},
                                            "balance": {"type": "number"}
                                        }
                                    }
                                }
                            }
                        }
                    },
                    "401": {"description": "Unauthorized"}
                }
            }
        }
    }
}
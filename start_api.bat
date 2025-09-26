@echo off
echo Starting Parking Management API with Swagger UI...
echo.
echo API will be available at: http://localhost:8000/api
echo Swagger UI will be available at: http://localhost:8000/swagger/
echo.
cd /d "%~dp0api"
C:\Users\User\Documents\GitHub\Software-construction-API\.venv\Scripts\python.exe flask_server.py
pause
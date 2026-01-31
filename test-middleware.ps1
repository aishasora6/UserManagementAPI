#!/usr/bin/env pwsh

# Test Script for User Management API Middleware
# This script tests:
# 1. Health endpoint (no authentication required)
# 2. Valid token requests
# 3. Invalid token requests (missing or too short)
# 4. Error handling

$BaseUrl = "http://localhost:5120"
$ValidToken = "validtoken1234567890"
$InvalidToken = "short"

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "User Management API Middleware Tests" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""

# Test 1: Health check (no authentication required)
Write-Host "Test 1: Health Check Endpoint (no token required)" -ForegroundColor Green
try {
    $response = Invoke-WebRequest -Uri "$BaseUrl/health" -Method Get -ErrorAction Stop
    Write-Host "✓ Status: $($response.StatusCode)" -ForegroundColor Green
    Write-Host "  Response: $($response.Content)" -ForegroundColor Green
} catch {
    Write-Host "✗ Failed: $($_.Exception.Message)" -ForegroundColor Red
}
Write-Host ""

# Test 2: GET /users with valid token
Write-Host "Test 2: GET /users with Valid Token" -ForegroundColor Green
try {
    $headers = @{
        "Authorization" = "Bearer $ValidToken"
    }
    $response = Invoke-WebRequest -Uri "$BaseUrl/users" -Method Get -Headers $headers -ErrorAction Stop
    Write-Host "✓ Status: $($response.StatusCode)" -ForegroundColor Green
    Write-Host "  Response: $($response.Content)" -ForegroundColor Green
} catch {
    Write-Host "✗ Failed: $($_.Exception.Message)" -ForegroundColor Red
}
Write-Host ""

# Test 3: GET /users without token
Write-Host "Test 3: GET /users Without Token (should fail)" -ForegroundColor Yellow
try {
    $response = Invoke-WebRequest -Uri "$BaseUrl/users" -Method Get -ErrorAction Stop
    Write-Host "✗ Unexpected success: $($response.StatusCode)" -ForegroundColor Red
} catch {
    if ($_.Exception.Response.StatusCode -eq 401) {
        Write-Host "✓ Correctly rejected with 401 Unauthorized" -ForegroundColor Green
        $responseStream = $_.Exception.Response.GetResponseStream()
        $reader = [System.IO.StreamReader]::new($responseStream)
        Write-Host "  Response: $($reader.ReadToEnd())" -ForegroundColor Green
        $reader.Dispose()
    } else {
        Write-Host "✗ Unexpected error: $($_.Exception.Message)" -ForegroundColor Red
    }
}
Write-Host ""

# Test 4: GET /users with invalid (too short) token
Write-Host "Test 4: GET /users with Invalid Token (too short)" -ForegroundColor Yellow
try {
    $headers = @{
        "Authorization" = "Bearer $InvalidToken"
    }
    $response = Invoke-WebRequest -Uri "$BaseUrl/users" -Method Get -Headers $headers -ErrorAction Stop
    Write-Host "✗ Unexpected success: $($response.StatusCode)" -ForegroundColor Red
} catch {
    if ($_.Exception.Response.StatusCode -eq 401) {
        Write-Host "✓ Correctly rejected with 401 Unauthorized" -ForegroundColor Green
        $responseStream = $_.Exception.Response.GetResponseStream()
        $reader = [System.IO.StreamReader]::new($responseStream)
        Write-Host "  Response: $($reader.ReadToEnd())" -ForegroundColor Green
        $reader.Dispose()
    } else {
        Write-Host "✗ Unexpected error: $($_.Exception.Message)" -ForegroundColor Red
    }
}
Write-Host ""

# Test 5: Create a user with valid token
Write-Host "Test 5: POST /users with Valid Token" -ForegroundColor Green
try {
    $headers = @{
        "Authorization" = "Bearer $ValidToken"
        "Content-Type" = "application/json"
    }
    $body = @{
        FirstName = "John"
        LastName = "Doe"
        Email = "john.doe@example.com"
        Role = "Admin"
    } | ConvertTo-Json
    
    $response = Invoke-WebRequest -Uri "$BaseUrl/users" -Method Post -Headers $headers -Body $body -ErrorAction Stop
    Write-Host "✓ Status: $($response.StatusCode)" -ForegroundColor Green
    Write-Host "  Response: $($response.Content)" -ForegroundColor Green
} catch {
    Write-Host "✗ Failed: $($_.Exception.Message)" -ForegroundColor Red
}
Write-Host ""

Write-Host "========================================" -ForegroundColor Cyan
Write-Host "Tests Complete" -ForegroundColor Cyan
Write-Host "========================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Check the API logs above for:" -ForegroundColor Yellow
Write-Host "  - Request/response logging for all endpoints" -ForegroundColor Yellow
Write-Host "  - Authentication validation logs" -ForegroundColor Yellow
Write-Host "  - Error handling logs" -ForegroundColor Yellow

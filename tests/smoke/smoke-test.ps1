<#
.SYNOPSIS
    Automated Production / Staging Smoke Test Suite for BusinessManagement ERP.
.DESCRIPTION
    Validates API liveness, readiness, security headers, unauthenticated gate enforcement,
    and authentication endpoints against a running deployment target.
#>
param (
    [string]$BaseUrl = "http://localhost:5000"
)

$ErrorActionPreference = "Continue"

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host " BUSINESS MANAGEMENT ERP - SMOKE TEST VERIFICATION SUITE" -ForegroundColor Cyan
Write-Host " Target URL: $BaseUrl" -ForegroundColor Cyan
Write-Host " Timestamp:  $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')" -ForegroundColor Cyan
Write-Host "============================================================" -ForegroundColor Cyan

$Passed = 0
$Failed = 0

function Test-Endpoint {
    param (
        [string]$Name,
        [string]$Path,
        [int]$ExpectedStatusCode,
        [scriptblock]$ExtraAssertion = $null
    )

    $Url = "$BaseUrl$Path"
    try {
        $Response = Invoke-WebRequest -Uri $Url -Method GET -SkipHttpErrorCheck -TimeoutSec 10
        $Status = [int]$Response.StatusCode

        if ($Status -eq $ExpectedStatusCode) {
            $ExtraPassed = $true
            if ($ExtraAssertion) {
                $ExtraPassed = & $ExtraAssertion $Response
            }

            if ($ExtraPassed) {
                Write-Host " [PASS] $Name -> HTTP $Status" -ForegroundColor Green
                $script:Passed++
                return
            }
        }

        Write-Host " [FAIL] $Name -> Expected HTTP $ExpectedStatusCode, Got $Status" -ForegroundColor Red
        $script:Failed++
    }
    catch {
        Write-Host " [FAIL] $Name -> Exception: $($_.Exception.Message)" -ForegroundColor Red
        $script:Failed++
    }
}

# 1. Liveness Probe
Test-Endpoint -Name "API Liveness Probe" -Path "/health" -ExpectedStatusCode 200 -ExtraAssertion {
    param($res)
    $res.Content -like "*Healthy*"
}

# 2. Readiness Probe
Test-Endpoint -Name "API Readiness Probe" -Path "/health/ready" -ExpectedStatusCode 200

# 3. Security Headers
Test-Endpoint -Name "Security Headers Check" -Path "/health" -ExpectedStatusCode 200 -ExtraAssertion {
    param($res)
    $hasSniff = $res.Headers["X-Content-Type-Options"] -eq "nosniff"
    $hasFrame = $res.Headers["X-Frame-Options"] -eq "DENY"
    $hasSniff -and $hasFrame
}

# 4. Unauthenticated Rejection (Sales Orders)
Test-Endpoint -Name "Security Gate: Sales Orders Rejection" -Path "/api/v1/sales-orders" -ExpectedStatusCode 401

# 5. Unauthenticated Rejection (Purchase Bills)
Test-Endpoint -Name "Security Gate: Purchase Bills Rejection" -Path "/api/v1/purchase-bills" -ExpectedStatusCode 401

# 6. Unauthenticated Rejection (Finance Accounts)
Test-Endpoint -Name "Security Gate: Accounts Rejection" -Path "/api/v1/finance/accounts" -ExpectedStatusCode 401

# 7. Unauthenticated Rejection (Audit Log)
Test-Endpoint -Name "Security Gate: Audit Trail Rejection" -Path "/api/v1/audit" -ExpectedStatusCode 401

Write-Host "============================================================" -ForegroundColor Cyan
Write-Host " SMOKE TEST RESULTS: $Passed Passed, $Failed Failed" -ForegroundColor $(if ($Failed -eq 0) { "Green" } else { "Red" })
Write-Host "============================================================" -ForegroundColor Cyan

if ($Failed -gt 0) {
    exit 1
}
exit 0

#!/usr/bin/env bash
# ==============================================================================
# Automated Production / Staging Smoke Test Suite (Bash)
# ==============================================================================

set -uo pipefail

BASE_URL="${1:-http://localhost:5000}"

echo "============================================================"
echo " BUSINESS MANAGEMENT ERP - SMOKE TEST VERIFICATION SUITE"
echo " Target URL: ${BASE_URL}"
echo " Timestamp:  $(date '+%Y-%m-%d %H:%M:%S')"
echo "============================================================"

PASSED=0
FAILED=0

test_endpoint() {
    local name="$1"
    local path="$2"
    local expected_code="$3"

    local status
    status=$(curl -s -o /dev/null -w "%{http_code}" --connect-timeout 5 "${BASE_URL}${path}" || echo "000")

    if [[ "$status" == "$expected_code" ]]; then
        echo -e "\033[0;32m [PASS] ${name} -> HTTP ${status}\033[0m"
        ((PASSED++))
    else
        echo -e "\033[0;31m [FAIL] ${name} -> Expected HTTP ${expected_code}, Got ${status}\033[0m"
        ((FAILED++))
    fi
}

# 1. Probes
test_endpoint "API Liveness Probe" "/health" "200"
test_endpoint "API Readiness Probe" "/health/ready" "200"

# 2. Security Rejection Gates
test_endpoint "Security Gate: Sales Orders Rejection" "/api/v1/sales-orders" "401"
test_endpoint "Security Gate: Purchase Bills Rejection" "/api/v1/purchase-bills" "401"
test_endpoint "Security Gate: Finance Accounts Rejection" "/api/v1/finance/accounts" "401"
test_endpoint "Security Gate: Audit Trail Rejection" "/api/v1/audit" "401"
test_endpoint "Security Gate: Notifications Rejection" "/api/v1/notifications" "401"

echo "============================================================"
if [[ $FAILED -eq 0 ]]; then
    echo -e "\033[0;32m ALL SMOKE TESTS PASSED (${PASSED}/${PASSED})\033[0m"
    exit 0
else
    echo -e "\033[0;31m SMOKE TESTS FAILED: ${PASSED} Passed, ${FAILED} Failed\033[0m"
    exit 1
fi

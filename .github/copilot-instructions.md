# Copilot Instructions

## Project Guidelines
- M3 HIU Consent Module refactoring completed: Frontend sends only payload, no Authorization header required. API handles ABDM token generation internally via IAuthorizationService.GetAccessTokenForAbdmCallAsync(). Updated 3 controller endpoints (init, status, fetch) and corresponding service methods to remove manual token extraction. Comprehensive API documentation created in Documentation\API\CONSENT_API_INTEGRATION_GUIDE.md and CONSENT_API_QUICK_REFERENCE.md
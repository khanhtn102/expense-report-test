# Task 2: Login Improvement

## Description

Add a new login mechanism that allows users to input a username and password; the system needs to manage the user credentials. This is an additional login method and does not replace the current one.

**Acceptance Criteria**

- A new sign-in API that allows users to input a username and password for authentication.
- The user password should be encrypted in the database; salt should be used.
- The authentication data after sign-in should follow the structure of the SSO flow.
- The JWT token should follow the standard, including `iss`, `sub`, etc. (https://datatracker.ietf.org/doc/html/rfc7519)
- JWT validation should follow the SSO flow — add a new setting for the self-managed password flow.
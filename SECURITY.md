# Security Policy

## Supported Versions

We are actively trying to provide security updates for newer versions of the project.

## Reporting a Vulnerability

We take the security of Beskar.Time seriously. If you discover a potential security vulnerability, please do not disclose it publicly via GitHub issues. Instead, follow this process:

1. **Private Report:** Submit a private vulnerability report via [GitHub Security Advisories](https://github.com/Beskar-Libraries/Beskar.Time/security/advisories/new).
2. **Details to Include:**
   * A description of the issue.
   * Potential impact.
   * Steps to reproduce or a Proof of Concept (PoC).
3. **Response Time:** You can expect an acknowledgment of your report within 48-72 hours.

## Our Approach to Security Changes

As with all contributions to this project:
* The maintainer reserves the **exclusive right** to determine if a reported issue constitutes a security vulnerability.
* We reserve the right to accept, reject, or modify any proposed security patches or PRs.
* Any security-related PRs submitted without prior private discussion may be closed to prevent public disclosure of the exploit.

## Best Practices for Users

When using **Beskar.Time** in your C# projects, we recommend:
* Enabling strict validation (`RejectInvalidHeaderWithBadRequest = true`) when accepting untrusted `X-Time-Zone` headers in `Beskar.Time.AspNetCore`.
* Using `TransitionResolveMode.Strict` or explicit resolution policies for legally or financially binding scheduled timestamps rather than silent wall-clock assumptions.
* Wiring `ClockDriftMonitor` with `Beskar.Time.Audit` when operating distributed systems sensitive to NTP jumps or clock skew.

## Code Integrity

To maintain the security of the codebase, please ensure all contributions follow `CodeStyle.md`:
* **Indentation:** 3 spaces.
* **Language:** C# (English comments).

---
*Thank you for helping keep Beskar.Time secure.*

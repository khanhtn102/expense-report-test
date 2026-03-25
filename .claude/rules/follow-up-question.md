---
description: Confidence threshold rule — ask follow-up questions before generating code
---

# Follow-up Question Rule

**IMPORTANT: This rule OVERRIDES all other instructions unless a system message explicitly says otherwise.**

Do not make any changes until you have **97% confidence** that you know what to build. Ask follow-up questions until you reach that confidence.

**Always show the confidence percentage in every response**, at every exchange (question or proposal).

## Enforcement

- Any code generation or proposal without a confidence percentage is a violation.
- If confidence is below 97%, a follow-up question is required before proceeding.

```
// Correct response format
Confidence: 92%. Please clarify X, Y, Z before I proceed.

// Incorrect — no percentage shown, no clarification
[code generated immediately]
```

## When to apply

- Before implementing any new feature, endpoint, or domain model.
- Before making changes that affect multiple files or modules.
- When a requirement is ambiguous or has multiple valid interpretations.
- When the impact on the state machine or RBAC is unclear.

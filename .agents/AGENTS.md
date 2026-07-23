# Workspace Agent Rules

## Git Commit & Push Policy
- **CRITICAL RULE**: DO NOT execute `git commit` or `git push` automatically after code changes or fixes.
- **ONLY** run `git commit` and `git push` when explicitly instructed or requested by the user.
- Always perform local builds (`dotnet build`), tests (`dotnet test`), and verification first, then present results to the user and wait for their confirmation/command before committing.

## Pre-Commit Documentation Policy
- **CRITICAL RULE**: Before executing any `git commit`, ALWAYS update the project documentation (such as `README.md` or relevant markdown docs) to accurately reflect all new features, API changes, bug fixes, and UI/behavioral updates made during the session.

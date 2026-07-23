# Workspace Agent Rules

## Git Commit & Push Policy
- **CRITICAL RULE**: DO NOT execute `git commit` or `git push` automatically after code changes or fixes.
- **ONLY** run `git commit` and `git push` when explicitly instructed or requested by the user.
- Always perform local builds (`dotnet build`), tests (`dotnet test`), and verification first, then present results to the user and wait for their confirmation/command before committing.

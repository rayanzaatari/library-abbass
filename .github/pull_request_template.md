## What does this PR do?
<!-- Describe the change in 1-3 sentences. Link the issue, e.g. Closes #7 -->

## How to test it
<!-- Steps the reviewer can follow to check the change -->
1. Pull the branch and run `dotnet build`
2. Run `dotnet test`
3. If there is a new migration, run `dotnet ef database update --project src/LibrarySystem.Infrastructure --startup-project src/LibrarySystem.Web`
4. Run the app and check the changed feature

## Checklist
- [ ] The project builds with no errors
- [ ] All tests pass
- [ ] I added a migration if I changed an entity or configuration
- [ ] I updated the README if setup or usage changed
- [ ] The PR targets the right branch (not main)
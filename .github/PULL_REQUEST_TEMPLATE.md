## Summary

Briefly describe what this pull request changes and why.

## Related issue

Fixes # (issue number)

## Type of change

- [ ] Bug fix (non-breaking change that fixes an issue)
- [ ] New feature (non-breaking change that adds functionality)
- [ ] Breaking change (fix or feature that changes existing behavior)
- [ ] Documentation only

## Checklist

- [ ] I opened an issue before this pull request (or it is a trivial fix)
- [ ] `dotnet format --verify-no-changes`, `dotnet build` and `dotnet test` pass
- [ ] Every new public member has a doc comment and its line in `src/MastoSharp/PublicAPI.Unshipped.txt`
- [ ] One type per file, named after it, none nested
- [ ] New endpoints and entities are ticked in `docs/coverage.md`
- [ ] Test fixtures are hand-written with invented content (`alice`, `bob`, `example.com`)
- [ ] A changed README example has its `ReadmeExampleTests` change
- [ ] `CHANGELOG.md` has a line under `[Unreleased]` for any caller-visible change

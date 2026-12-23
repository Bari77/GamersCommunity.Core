# Publishing (version bump → tag, Release + packages)

## Principle

`.github/workflows/release.yml` runs when the `<Version>` of `GamersCommunity.Core.csproj` changes on `main`
(or when a `vX.Y.Z` tag is pushed by hand). When that version has no tag yet, it:

1. Aligns NuGet package versions with the version
2. Packs + pushes to **GitHub Packages** (`nuget.pkg.github.com/GamersCommunity-Dev`)
3. Creates the `vX.Y.Z` tag and a **GitHub Release** with `.nupkg` attachments
4. Wakes Renovate so consumers get their bump

Both packages (`GamersCommunity.Core` and `GamersCommunity.Core.Logging`) **share the same version** (e.g. `9.5.0` → tag `v9.5.0`).
A push to `main` whose version is already tagged releases nothing.

## Publish

Set the same `<Version>` in both csproj files, commit, and push to `main`. Pushing a tag by hand still works:

```bash
git tag v9.5.0
git push origin v9.5.0
```

## Consume (game teams)

`nuget.config` (already in game repos) points at GitHub Packages. Local auth (once):

```powershell
# GitHub PAT with read:packages (and write:packages for leads)
dotnet nuget update source github `
  --username YOUR_USER `
  --password ghp_xxx `
  --store-password-in-clear-text
```

Then in the `.csproj`:

```xml
<PackageReference Include="GamersCommunity.Core" Version="9.5.0" />
<PackageReference Include="GamersCommunity.Core.Logging" Version="9.5.0" />
```

No Core repo checkout is required for game teams.

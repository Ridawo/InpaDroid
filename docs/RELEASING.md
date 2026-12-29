# Releasing

Releases are built by `.github/workflows/release.yml` when a tag starting with `v` is pushed. The tag must have the form `vMAJOR.MINOR.PATCH` (see [Versioning](#versioning)).

```sh
git tag v0.1.0
git push origin v0.1.0
```

The workflow builds the Release APK, signs it and attaches `InpaDroid-<tag>.apk` and its checksum `InpaDroid-<tag>.apk.sha256` to a GitHub Release with auto-generated notes. Verify a download with `sha256sum -c InpaDroid-<tag>.apk.sha256`.

## Versioning

The tag is the only source of the version of a release. The workflow passes it to `dotnet publish`:

| Android | MSBuild property | Value for tag `v1.2.3` |
|---|---|---|
| `versionName` | `ApplicationDisplayVersion` | `1.2.3` (the tag without `v`) |
| `versionCode` | `ApplicationVersion` | `1002003` |

`versionCode = MAJOR * 1000000 + MINOR * 1000 + PATCH`, so a higher semantic version always gets a higher code (`v0.1.0` is 1000, `v0.1.10` is 1010, `v0.2.0` is 2000, `v1.0.0` is 1000000).

Limits, checked in the first step of the workflow:

- `MAJOR` is 0 to 2099 (Android tooling caps `versionCode` at 2100000000); `MINOR` and `PATCH` are 0 to 999.
- No leading zeros, and `v0.0.0` is rejected because its code would be 0.
- Pre-release and build suffixes (`v1.2.3-beta`, `v1.2.3+5`) are rejected: they would share the code of the final version.

A patch to an older line (`v0.1.1` after `v0.2.0`) gets a lower code than the newer release, so it does not install as an update over it.

Do not add `android:versionCode` or `android:versionName` to `AndroidManifest.xml`: values there take precedence over the MSBuild properties and would override the tag. Local builds use the defaults in `InpaDroid.csproj`.

## Release checklist

1. Update `main` (`git switch main && git pull`) and check that CI is green on that commit.
2. Run the tests: `dotnet test tests/InpaDroid.Tests`.
3. Check that the four [signing secrets](#signing-secrets) are set; otherwise the result is a debug-signed pre-release.
4. Optionally set the local defaults in `InpaDroid.csproj` to the new version (through a pull request).
5. Tag and push: `git tag vX.Y.Z && git push origin vX.Y.Z`.
6. Download the APK and its `.sha256` file into one directory and verify them with the Android SDK build tools:

   ```sh
   sha256sum -c InpaDroid-vX.Y.Z.apk.sha256
   apksigner verify --print-certs InpaDroid-vX.Y.Z.apk   # the certificate must be yours, not "CN=Android Debug"
   aapt2 dump badging InpaDroid-vX.Y.Z.apk | head -1     # versionName and versionCode must match the tag
   ```

## Signing secrets

Set these under Settings > Secrets and variables > Actions:

| Secret | Content |
|---|---|
| `ANDROID_KEYSTORE_BASE64` | The release keystore file, base64-encoded |
| `ANDROID_KEYSTORE_PASSWORD` | Keystore password |
| `ANDROID_KEY_ALIAS` | Alias of the signing key |
| `ANDROID_KEY_PASSWORD` | Password of that key |

Create a keystore and encode it:

```sh
keytool -genkeypair -v -keystore release.keystore -alias inpadroid \
  -keyalg RSA -keysize 2048 -validity 10000
base64 -w0 release.keystore > release.keystore.b64   # paste the content into the secret
```

Keep `release.keystore` somewhere safe and out of the repo (`*.keystore` is git-ignored). If you lose it you cannot publish updates that install over existing ones.

## Missing secrets

If any of the four secrets is empty, the workflow prints a warning, signs with a throwaway debug key and marks the release as a pre-release. Such an APK is fine for testing but should not be distributed as an official build, and it cannot be upgraded over one signed with the real key.

## SBOM (TODO)

The release does not publish a software bill of materials yet. A CycloneDX or SPDX step would have to use an action pinned by full commit SHA (like the rest of the workflow) or `dotnet CycloneDX` from a pinned tool version. It is not added until a verified SHA is available. Meanwhile, the dependencies are listed in [THIRD_PARTY_NOTICES.md](../THIRD_PARTY_NOTICES.md).

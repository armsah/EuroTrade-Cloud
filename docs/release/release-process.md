# EuroTrade Cloud — Release Process

## 1. Overview

EuroTrade Cloud uses GitHub Actions for continuous integration, security validation and versioned application releases.

The release process includes automated testing, database migration validation, artifact packaging, Software Bill of Materials (SBOM) generation and artifact attestations.

Release generation does not require active Azure infrastructure.

---

## 2. Automated Workflows

| Workflow                                         | Responsibility                                        |
| ------------------------------------------------ | ----------------------------------------------------- |
| [CI](../../.github/workflows/ci.yml)             | Build, database migrations and automated tests        |
| [Security](../../.github/workflows/security.yml) | CodeQL analysis and dependency review                 |
| [Release](../../.github/workflows/release.yml)   | Versioned artifacts, SBOM, checksums and attestations |

CI and release builds use the .NET Release configuration with warnings treated as errors.

Temporary PostgreSQL infrastructure is provided through Docker Compose and removed after validation.

---

## 3. Creating a Release

Releases originate from a validated commit on `main` and use version tags following the `vMAJOR.MINOR.PATCH` convention.

Before creating a release, confirm that CI and security validation have passed, the working tree is clean and the intended commit is synchronized with GitHub.

```powershell
git status
git pull --ff-only origin main
git log --oneline -5
```

Create and push an annotated tag using an unused version number.

```powershell
git tag -a v1.0.3 -m "EuroTrade Cloud v1.0.3"
git push origin v1.0.3
```

Pushing the tag triggers the release workflow.

---

## 4. Release Validation

The release workflow restores dependencies, builds the solution, starts PostgreSQL, applies EF Core migrations and executes automated tests.

After successful validation, the workflow publishes the API, packages the application archive, generates an SPDX JSON SBOM and calculates SHA-256 checksums.

GitHub artifact attestations provide build provenance and associate the SBOM with the release archive.

The workflow retains build artifacts for 30 days and publishes the release assets through GitHub Releases.

---

## 5. Release Artifacts and Integrity

The validated `v1.0.2` release contains:

| Artifact                                | Purpose                         |
| --------------------------------------- | ------------------------------- |
| `eurotrade-api-v1.0.2-linux-x64.tar.gz` | Published application archive   |
| `eurotrade-api-v1.0.2.spdx.json`        | Software Bill of Materials      |
| `SHA256SUMS`                            | Artifact integrity verification |

After downloading the release assets, verify their checksums on Linux:

```bash
sha256sum -c SHA256SUMS
```

Checksums verify file integrity, while artifact attestations provide additional evidence of build provenance and SBOM association.

---

## 6. Failed Releases and Version History

Release tags must not be moved or overwritten.

If release validation fails, investigate the failure, apply the correction to `main`, confirm successful validation and create a new patch version.

| Version  | Release validation |
| -------- | ------------------ |
| `v1.0.0` | Failed             |
| `v1.0.1` | Failed             |
| `v1.0.2` | Passed             |

The successful `v1.0.2` release includes automated test validation, database migration validation, SBOM generation, checksums and artifact attestations.

Failed tags remain in the repository history for traceability.

---

## 7. Infrastructure Independence

GitHub-hosted runners perform build, testing and release operations independently of the Azure demonstration environment.

Azure infrastructure is required for cloud deployment and runtime validation, not application release generation.

This separation reduces infrastructure costs and allows release validation without continuously running cloud resources.

---

## 8. Related Documentation

- [GitHub Releases](https://github.com/armsah/EuroTrade-Cloud/releases)
- [Architecture overview](../architecture/overview.md)
- [Non-functional requirements](../architecture/nfrs.md)
- [Infrastructure costs](../cost/overview.md)
- [Testing strategy](../testing/strategy.md)
- [Operational runbooks](../runbooks/overview.md)

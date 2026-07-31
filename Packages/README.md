# Packages

Reusable UnityResDB UPM package sources live under this directory.

- `com.rice.unity-resdb`: Editor-only resource-index package.

The repository-owned Unity fixture is only a development and validation
consumer. It references the package through a local `file:` dependency;
fixture-specific assets and settings stay outside the package.

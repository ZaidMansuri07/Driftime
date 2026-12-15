# Code signing

**Driftime releases are not signed.** Windows SmartScreen may show "Windows protected your PC"
the first time you run the downloaded exe (More info > Run anyway). Every release lists the
SHA-256 so you can verify the file, and you can always build it yourself from source with
`scripts\build.ps1` (it uses the compiler that ships with Windows).

## Why it isn't signed yet

Signing needs a code-signing certificate issued to a verified identity, which costs money or
needs an application. A self-signed certificate does **not** help: SmartScreen ignores it.

## Options

| Option | Cost | Notes |
|---|---|---|
| [SignPath Foundation](https://signpath.org/) | free for open source | Application and review required; integrates with GitHub Actions |
| Azure Trusted Signing | about 10 USD / month | Identity validation required; works with GitHub Actions |
| OV / EV certificate from a CA | roughly 100-400 USD / year | EV builds SmartScreen reputation fastest |

## When you have a certificate

```powershell
.\scripts\build.ps1
.\scripts\sign.ps1 -Pfx C:\path\cert.pfx -Password (Read-Host -AsSecureString)
```

Then attach the signed exe to the release instead of the CI-built one.

# winget manifests (prepared, not submitted)

These files follow the winget 1.6 manifest schema for a **portable** package. They are
ready to submit to [microsoft/winget-pkgs](https://github.com/microsoft/winget-pkgs) once:

1. a release exists (v1.1.0), and
2. `InstallerSha256` below is replaced with the real SHA-256 of the released `Driftime.exe`
   (`Get-FileHash Driftime.exe -Algorithm SHA256`), and
3. you decide to submit (that is a public pull request under your name).

Validate locally with `winget validate packaging\winget` and test with
`winget install --manifest packaging\winget`.

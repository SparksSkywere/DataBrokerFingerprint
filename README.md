# Data Broker Fingerprint

Local, session-only Windows app that maps where your personal information is published so you can file removal requests. Nothing about you is stored.

## Requirements

- Windows 10/11
- For building: [.NET 10 SDK](https://dotnet.microsoft.com/download)

## Install (release packages)

Build installers:

```powershell
powershell -ExecutionPolicy Bypass -File .\build-installer.ps1
```

The installer creates **Start Menu** and **Desktop** shortcuts under Skywere Industries (both on by default; you can uncheck them).

### GUI

1. Enter a name, email, phone, or username (your information only)
2. Confirm the consent boxes and start the fingerprint (F5)
3. Review **Fingerprint** and **Findings**
4. On **Removal**, open each opt-out page or copy a deletion request
5. **Wipe session** (or quit) — identifiers live in RAM only

## License
This repository is licensed under the MIT License as provided in the LICENSE file included with the project.

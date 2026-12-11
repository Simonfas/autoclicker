# Privacy / Privatliv

SF Autoclicker processes mouse and keyboard events locally to implement hotkeys and automation safety controls. It does not record typed text, transmit input events, collect analytics, show ads, or require an account. There is no telemetry code in this source release.

## Local data
Settings, profiles (including point coordinates, target process names and hotkeys) and session statistics are saved to `%AppData%\SF Autoclicker`. In portable mode (portable.flag beside the executable), these files are stored in the adjacent data folder, and the startup setting is unavailable. Statistics include session timing, click/cycle counts, profile and stop reason. CSV export writes to the location you choose. Windows startup is optional and creates a per-user registry entry. Uninstall preserves your settings; delete the AppData folder yourself if you want to erase these records.

## Network access
No application-initiated network connection is required for clicking. Update checks are disabled by default. If a release repository is configured, explicitly checking or enabling startup checks requests public release metadata from `api.github.com` over HTTPS. GitHub and any network intermediaries may process your IP address, request time, repository name and the application's version in its User-Agent. No profiles, coordinates, session logs or input events are sent by the checker. The release page opens in your browser only when requested. No installer is downloaded or run automatically. Windows itself, antivirus software, and browsers may make independent network requests.

The included website has no analytics, remote fonts, cookies or external scripts. Your hosting provider may retain access logs; a deployed website operator must describe those separately. Developer build/signing tools may contact package sources, certificate validation and timestamp services; those are not click-engine telemetry.

## Dansk
Programmet behandler tastatur- og musehændelser lokalt til genveje og sikkerhed. Det logger ikke indtastet tekst, sender ikke input, har ingen reklamer, telemetri eller konto. Profiler, koordinater, programnavne og sessionsstatistik gemmes i `%AppData%\SF Autoclicker`. I portable-tilstand (portable.flag ved EXE-filen) gemmes data i undermappen data, og Windows-start kan ikke aktiveres. Du kan selv slette mappen. Afinstallation bevarer data. Opdateringstjek er frivilligt og slået fra som standard; det henter offentlig versionsmetadata via GitHub API. GitHub kan se IP-adresse, tidspunkt, repository og programversion. Ingen profiler eller sessionsdata sendes. Udgivelsessiden åbnes kun på din anmodning, og installation er manuel. Hjemmesiden indeholder ingen indbyggede sporingsscripts; hostingudbyderen kan føre egne adgangslogs.

## Click recording and keyboard automation (1.1.0)

Recording is explicitly started by the operator and captures physical mouse-click positions, mouse-button identity and inter-click timing during a 15-second session. It does not record keyboard text, screenshots, drags or mouse movement. Recorded points are stored in the edited local profile only when saved. Keyboard automation sends a user-selected virtual key; it does not persist typed text. Hotkey suppression is optional. CLI exports and benchmark CSV files are written only to paths chosen by the operator. They are not uploaded automatically.

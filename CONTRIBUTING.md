# Contributing

Open an issue for reproducible bugs or discuss substantial changes before writing code. Use a branch and pull request. By contributing, you agree to license your contributions under MIT. Do not include proprietary code, secrets or personal profile data.

Build and run `build.ps1 -Test` on Windows. Run `test-profiles.bat` in an interactive session and add regression tests for scheduler, hooks, persistence or UI changes. Include Windows version, steps, and test output in your PR. Use C# 5-compatible syntax for the .NET Framework compiler. Avoid blocking native hooks or calling WinForms from them. Never inject input outside a user-authorized target or bypass safety controls.

Translations: edit `languages/en.lang` and `languages/da.lang`, one stable key per line, separated from its UTF-8 value by a tab. Keep placeholders, punctuation and significant trailing spaces. Add new stable keys to both files and reference `L.Tr("ui.key")` in code. The build embeds resources into both executables. Legacy stored text is accepted for compatibility.

### Additional languages

Copy `languages/en.lang` to a new locale file, e.g. `de.lang`, keep the stable keys and tab separator, and translate only the values. Keep format placeholders such as `{0}` intact. Put the file in a `languages` directory next to the executable; it appears under the language submenu without recompilation. Restarting applies the selected file. Missing keys fall back to English; embedded Danish and English work without external files. Have native speakers review translations and UI layout before listing a language as supported. Only two languages have existing translations; no unreviewed language is claimed as complete.

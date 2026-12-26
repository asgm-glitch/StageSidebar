# Contributing to Stage Sidebar

Thank you for your interest in contributing to **Stage Sidebar**! Both English and Arabic issues/PRs are welcome.

## Ways to Contribute

- **Report bugs** using the [Bug Report](.github/ISSUE_TEMPLATE/bug_report.yml) template.
- **Suggest features** using the [Feature Request](.github/ISSUE_TEMPLATE/feature_request.yml) template.
- **High-impact areas looking for help:**
  - English UI localization alongside the existing Arabic UI
  - Customizable global hotkeys
  - Windows Virtual Desktop awareness

## Before Submitting a Pull Request

1. Open an Issue first for large changes or behavior changes.
2. Keep each PR focused, minimal, and clear about *why* the change is needed.
3. Verify a clean Release build on Windows:
   ```powershell
   dotnet build .\StageSidebar.csproj -c Release
   ```
4. If you change UI or Windows-specific behavior, briefly describe how you tested it and on which Windows version.
5. Do **not** commit `bin/`, `obj/`, `artifacts/`, secrets, or logs containing personal data.

## Privacy Note for Crash Logs

Before attaching `%AppData%\StageSidebar\crash.log` to an issue, review it and remove any personal info or sensitive window titles.

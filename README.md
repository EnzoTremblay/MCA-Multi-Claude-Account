<div align="center">
  <img src="wwwroot/logo.png" width="96" alt="MCA logo">
  <h1>MultiClaudeAccount (MCA)</h1>
  <p><b>Manage and launch multiple Claude Desktop accounts on one Windows PC.</b></p>
  <p>🌐 <b>English</b> · <a href="README.fr.md">Français</a></p>
</div>

---

MCA is a small Windows 11 desktop app that lets you create, launch and organize as many
Claude Desktop accounts as you want — each with its **own isolated session**. Stay signed in
to several accounts at once and switch between them in a click.

- 🔍 Instant search across your accounts
- ➕ Add an account in one click (creates the script + opens sign-in)
- 🗂️ Open folder · edit script · rename · move · archive · delete
- 🌗 Automatic light/dark theme · 🌐 bilingual UI (EN/FR) · ⓘ built-in help
- 🪶 Lightweight: .NET + WebView2 (no bundled Chromium)

## Installation

### Easiest — via Claude Code

Paste this into **Claude Code** (or a **PowerShell** terminal):

```powershell
$d="$env:USERPROFILE\MCA-src"; if(Test-Path $d){git -C $d pull} else {git clone https://github.com/EnzoTremblay/MCA-Multi-Claude-Account.git $d}; & "$d\install.ps1"
```

That's it. The app builds, a **MultiClaudeAccount** shortcut appears on your Desktop, and MCA
launches.

> **Requirements**: Windows 11, **Claude Desktop** installed, and the **.NET 10 SDK**.
> If the SDK is missing, install it first:
> ```powershell
> winget install Microsoft.DotNet.SDK.10
> ```

### Manual install

```powershell
git clone https://github.com/EnzoTremblay/MCA-Multi-Claude-Account.git
cd MCA-Multi-Claude-Account
./install.ps1
```

## Usage

1. Launch **MultiClaudeAccount** from the Desktop shortcut.
2. Click **+ Add**, name the account, then sign in inside the Claude window that opens.
3. Afterwards, one click on an account relaunches its session.

Open the **ⓘ** button in the app for the step-by-step guide. Two important reminders there:

- **Close the Claude windows** left open in the taskbar before adding a new account.
- For a first sign-in, use your **email address** rather than Google, so the new account
  connects cleanly and separately.

Switch the interface language anytime with the **EN / FR** button in the top-right corner.

## How it works

Each account is a folder containing a `.vbs` script that launches
`Claude.exe --user-data-dir=...` toward a dedicated profile. The account list lives in
`%USERPROFILE%\Claude-Accounts\accounts.json`. MCA embeds no browser: it uses the **WebView2**
runtime already present on Windows 11.

## License

[MIT](LICENSE)

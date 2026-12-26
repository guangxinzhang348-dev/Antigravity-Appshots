# Antigravity Appshots

[简体中文](README.md) · MIT · Windows x64 · v1.0.0

An independent Windows system-tray companion that captures the active application window as a PNG when you press **Scroll Lock**, then attempts to attach it to a Google Antigravity Desktop draft. It never presses Enter or sends a message. No API key, account login, client modifications, or copied Codex components.

## Features

- Native Windows PrintWindow capture of the foreground window, not the entire screen.
- Guarded, single-attempt image paste into a uniquely identified Antigravity composer. If the target, focus, selection, or clipboard is uncertain, stop and keep the local files.
- Opt-in UI Automation context: window title, application name, and limited visible control text. Disabled by default. Saves a companion TXT and attempts an additional text paste.
- Local history in `%LOCALAPPDATA%\AntigravityAppshots-Public\Captures`; tray controls for auto attach, accessibility text, opening captures, start at Windows login (off by default), and exit.
- Independent implementation using Windows and .NET Framework APIs; no native Codex capture binaries, internal JavaScript, or private protocols.

## Use

Download [AntigravityAppshots.exe](bin/AntigravityAppshots.exe), optionally check [SHA256SUMS.txt](SHA256SUMS.txt), then run it. The executable is not Authenticode-signed; review/build the source if preferred. Do not disable Windows security protections.

Open Antigravity, switch to the application to capture and press Scroll Lock without other modifier keys. Check the destination draft before sending. If the guarded paste is skipped or not accepted, manually attach the PNG and optional TXT from the captures folder. Exit another screenshot tool if it has already registered the hotkey.

## Build and test

Requires Windows x64, PowerShell and the Windows .NET Framework 4.x C# compiler.

```powershell
.\build.ps1
$p = Start-Process .\bin\AntigravityAppshots.exe -ArgumentList '--self-test' -PassThru -Wait
$p.ExitCode
```

Exit 0 indicates that synthetic window capture, blank-image rejection, composer name checks and UI Automation text extraction passed. The optional read-only `--probe-target` returns 0 for a recognized unique composer, 20 for no unique target window, 21 for no unique composer and 22 for an inspection error.

## Privacy and limitations

- No network or telemetry by this program. Capture happens only on the hotkey. Images, titles and optional accessibility text can contain private information; review before sending. Skip sensitive windows.
- UI Automation skips controls marked as passwords and offscreen controls and does not read ordinary edit-field values; it cannot guarantee complete redaction. Clipboard restoration is best effort, and Windows clipboard history may retain temporary data.
- Local PNG resolution is preserved; Antigravity or its model may rescale attachments.
- Some GPU applications, minimized or protected windows cannot be captured reliably using PrintWindow. Empty black images are rejected; there is no full-screen fallback or native Codex transition animation.
- Automatic paste requires a single visible instance at the default Antigravity install path and a uniquely identifiable accessible composer. The app skips ambiguous targets, nonempty selections, unexpected clipboard formats or changed focus. It does not verify attachment ingestion; inspect the draft.
- Synthetic Windows x64 checks passed. Real Antigravity attachment compatibility depends on the desktop version and must be validated separately.
- Local capture files are not automatically deleted.

MIT license. Unofficial community tool, not affiliated with Google or OpenAI; product names and trademarks belong to their respective owners.


# <img src="src/MouseXbox/Assets/MouseXbox.png" alt="" width="44" align="center"> MouseXbox

Control your Windows desktop with an Xbox controller. Move the pointer, click, open Start, and type with the Windows touch keyboard.

[**Download MouseXbox.msi**](https://github.com/X4V13R95/MouseXbox/releases/latest/download/MouseXbox.msi) · [Release notes and SHA-256](https://github.com/X4V13R95/MouseXbox/releases/latest)

## Get started

1. Run **MouseXbox.msi**. It installs for your Windows account in `%LOCALAPPDATA%\Programs\MouseXbox`. Standard users can install it without administrator privileges on systems that allow per-user MSI packages.
2. Select your language. The setup window updates immediately, and MouseXbox uses that language for the tray menu, status, and notifications.
3. Choose any combination of **Desktop**, **Start menu**, and **Start with Windows**. Only the Start menu shortcut is selected by default.
4. Select **Launch MouseXbox now** on the last page to launch immediately, or open MouseXbox later from a shortcut or its installation folder.
5. Connect an XInput-compatible controller over Bluetooth, USB, or a wireless adapter. If the controller is off, MouseXbox waits for it to connect.

MouseXbox targets .NET Framework 4.8 and was tested on Windows 11. The MSI is unsigned, so Windows may show a security warning.

**Switching from the portable version?** Choose **Exit** in its tray menu before launching the installed app. Select **Replace existing startup shortcut** during setup to replace the old startup shortcut. Leaving the option unchecked preserves any existing startup shortcut. To disable startup entirely, uncheck it in the portable app before exiting.

To uninstall, exit MouseXbox and open **Settings → Apps → Installed apps → MouseXbox → Uninstall**.

## Display language

On first use, setup checks your Windows display language. It tries an exact match, then a supported regional variant of the same language, and finally English. To change the saved language, exit MouseXbox, reopen the MSI, select a language and choose **Repair**. The Windows touch keyboard keeps your active input layout.

The [language catalog](shared/Languages.txt) covers all 40 locales in the WiX 5 UI library, including both Portuguese variants and three Chinese variants. Arabic and Hebrew use a right-to-left layout. Windows controls the language of its own security prompts. If a system policy disables embedded MSI interfaces, the standard English setup is used instead.

## Type with the controller

Click a text field with **A**, then press **X**. Use the left stick to point to a key and **A** to type it. Press **X** again to close the keyboard. Windows chooses the layout from your active input language.

The touch keyboard uses the Windows touch input service and an undocumented Windows interface. Availability may vary by Windows build.

## Controls

| Controller | Action |
| --- | --- |
| Left stick | Move the pointer. Tilt farther to move faster. |
| A | Left-click. Hold to drag. |
| B | Right-click. |
| X | Open or close the Windows touch keyboard. Holding X toggles it only once. |
| R3 (click the right stick) | Press the Windows key. Tap to open Start or hold for shortcuts. |
| L3 (click the left stick) | Default shortcut to pause or resume desktop controls. |
| View + Menu | Hold both for about one second as an alternative when using the default L3 shortcut. |

**In Start and Windows Search**, use the left stick to point and **A** or **B** to click. While desktop controls are active, MouseXbox filters the extra gamepad navigation keys Windows generates for these controls. Keyboard arrows and the D-pad still work. The filter applies to all controllers while these windows have focus. Pause MouseXbox to restore native gamepad navigation.

**Before playing a game**, press your shortcut to pause MouseXbox. The tray icon changes from <img src="src/MouseXbox/Assets/MouseXbox.png" alt="Active" width="22"> to <img src="src/MouseXbox/Assets/Pause.png" alt="Paused" width="22">. Press the same shortcut again when you return to the desktop.

## Customize the pause shortcut

1. Right-click the tray icon and choose **Change pause/resume button combination…**.
2. Press one, two, or three controller buttons together. For example, hold **L3** and press **X + A**. The window shows the buttons as you press them.
3. Release all buttons to save. Hover over the tray icon to check your current shortcut. **Cancel**, **Esc**, or a 20-second timeout keeps your previous choice.

You can use A, B, X, Y, LB, RB, LT, RT, L3, R3, View, Menu, and D-pad directions. Press triggers at least halfway. The Xbox and Share buttons are unavailable through XInput.

The shortcut works while paused and replaces the default shortcuts. Record **L3** alone to restore both defaults. If you assign a single button such as **A**, it becomes the pause shortcut instead of its regular action. For combinations, press the buttons together so MouseXbox can distinguish the shortcut from a click or drag. Shared buttons wait up to 180 ms for the other buttons, or longer while you hold a modifier such as L3.

## Tray menu

Right-click the icon in the Windows notification area, or point to it and press **B**.

1. **Change pause/resume button combination…** — Record a shortcut for your Windows account.
2. **Start with Windows** — Check to start MouseXbox when you sign in to Windows. Uncheck to remove the shortcut from your Startup folder.
3. **Pause** — Pause controller input. Choose **Resume** to resume.
4. **Exit** — Close MouseXbox without changing your preferences.

## Build from source

Open [MouseXbox.sln](MouseXbox.sln) in Visual Studio 2022 or later with the **.NET desktop development** workload and the **.NET Framework 4.8 targeting pack**. Install the HeatWave extension for WiX project support in Visual Studio, or build the solution with the .NET SDK from PowerShell. Set **MouseXbox** as the startup project. Exit any running copy before starting a debugging session.

| Project | Contents |
| --- | --- |
| [MouseXbox](src/MouseXbox) | Tray application, controller mapping in `Input`, native integrations in `Windows`, and icons in `Assets` |
| [MouseXbox.Installer](installer) | Per-user Windows Installer package built with WiX Toolset 5 |
| [MouseXbox.Setup](installer/ui) | Embedded multilingual setup window. The installer and the app share the [same translations](shared). |
| [MouseXbox.Tests](tests/MouseXbox.Tests) | Console tests for input, pause, reconnection, and the tray menu. They use a temporary folder for shortcuts and send no desktop input. |
| [MakeIcons](tools/MakeIcons) | Generates the ICO and PNG assets |

To build and run the tests from PowerShell, install the .NET SDK and run the following command in the repository root.

```powershell
.\build.ps1
```

The first build downloads the WiX SDK and UI extension from NuGet. After the tests pass, the script writes `build\MouseXbox.exe` and `build\MouseXbox.msi` and prints the MSI's SHA-256 checksum. To regenerate the icons before building, run `.\build.ps1 -RegenerateIcons`.

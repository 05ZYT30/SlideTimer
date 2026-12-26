# SlideTimer 1.1.0-beta

[Download SlideTimer-Setup.exe](https://github.com/05ZYT30/SlideTimer/releases/download/v1.1.0-beta/SlideTimer-Setup.exe)

Close PowerPoint and double-click the unsigned installer. Yes installs or updates, No uninstalls. No ZIP required. Build with .\Build.ps1 on Windows. ZIP instructions below are for source installs.

SHA-256: E97979365B002AC3EA77F34EC6B0706DEFF861059175E122129766525B69B5E6

A configurable PowerPoint section countdown for Windows.

Select Timer settings → + Custom, enter slides 3 through 5 and 02:45 for a shared 165-second timer. Click Add, apply settings and save the deck. Licensed under MIT.

## Install
Extract the entire ZIP, save and close PowerPoint, then double-click Install.cmd.
The script builds the add-in using the Windows .NET Framework compiler, runs core unit tests, and registers a per-user COM add-in. No Visual Studio, Internet, VBA macros, or admin access are needed under normal Windows policies.
Open desktop PowerPoint and find the SlideTimer ribbon tab (放映计时 on Chinese UI).

Target: Windows 10/11, Microsoft PowerPoint desktop (2016 or newer, x86/x64), .NET Framework 4.8, Windows PowerShell 5.1.
This beta is unsigned. PowerPoint integration still requires manual verification. The installation performs compilation, timer-core tests and COM activation checks; it does not certify Office integration. Organizational policies may block unsigned add-ins. Do not change global security policies.

## Use
1. Open a normal PPTX, then SlideTimer → Timer settings.
2. Click + 5 min. Set Start slide = 3, End slide = 5.
3. Click + 3 min. Set Start slide = 7, End slide = 7.
4. Add more non-overlapping groups if desired, up to 100. Durations accept whole minutes (5), mm:ss (03:00), or hh:mm:ss.
5. Choose warning seconds (0 means red only at expiry), timer size, and light/dark background.
6. Apply settings, press Ctrl+S, then press F5 or start the show normally.

Within a section, the timer continues on navigation; entering a different section starts its timer. Leaving and returning restarts it, including adjacent groups of equal length. At zero, the timer remains red at 00:00 without changing slides. Unconfigured slides have no timer. Time continues while the screen is blank or another app is active.

## Distribution and limits
Share this entire ZIP with others. Each user installs locally. Settings travel with the saved PowerPoint file as tags, but viewers without SlideTimer will not see any timer. Slides are not modified with timer shapes, and exports remain unchanged.
The timer is a click-through Windows overlay on the audience slide-show screen. Use full-screen slide show initially. Test Presenter View, second screens and DPI on the target machine before relying on it. Sharing only the PowerPoint window or PowerPoint Live may omit the overlay; whole-screen capture is recommended. Single simultaneous show only. The overlay hides if the audience window cannot be located and when another app has focus.
Page ranges are actual slide indices; recheck after moving or deleting slides. No telemetry or network access is implemented. The optional error log is local: %LOCALAPPDATA%\SlideTimer\SlideTimer.log.

If no tab appears, check File → Options → Add-ins → Manage COM Add-ins or Disabled Items. Respect organizational restrictions. To remove it, close PowerPoint and run Uninstall.cmd. PPT files and saved timer metadata are preserved.
See README.md and ACCEPTANCE.md for the detailed Chinese guide and verification checklist.

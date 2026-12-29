# SlideTimer

**Section countdowns for PowerPoint on Windows** · [简体中文](README.md)

Give each part of a talk, demo, or team presentation its own time limit. A countdown appears in the upper-right corner of the slide show when you enter a timed section. Moving between slides in that section keeps the clock running.

**[Download the installer from Releases](https://github.com/05ZYT30/SlideTimer/releases)**

## Install

1. Under **Assets**, download **SlideTimer-Setup.exe**. This is the only file you need.
2. Save your work and close all PowerPoint windows. Run the installer and choose **Yes**.
3. Reopen PowerPoint and go to **SlideTimer → Timer settings**.

Designed for desktop Microsoft PowerPoint on Windows 10 and 11. The installer is unsigned. Download it from this repository’s Releases page.

## Set up a countdown

For a talk with two timed sections, choose **+ Custom** and add each group below.

| Section | Start slide | End slide | Duration (mm:ss) |
| --- | ---: | ---: | ---: |
| Project overview | 3 | 5 | 05:00 |
| Live demo | 7 | 7 | 03:00 |

Choose **Apply settings**, press **Ctrl+S** to save, then press **F5** to start the show. Slides 3–5 share five minutes. The timer disappears on slide 6 and starts a fresh three-minute countdown on slide 7.

- **Beeps** — Enter up to 32 remaining times in seconds, e.g. `60, 30, 0`. All groups share the list. Duplicates merge and times longer than the group are ignored. Leave blank for silence. Test sound previews the short 1 kHz tone.
- **Time warnings** — The timer turns red and stops at 00:00 without advancing the slide. Set **Red before expiry (s)** to 30 for an earlier warning.
- **Revisiting a section** — Leaving a group and returning to it restarts its countdown.
- **Appearance** — Adjust the font size and background. The timer appears only during the slide show and stays out of exported PDFs and images.

## Present on another computer

Timer settings travel with the saved presentation. Install SlideTimer on the presenting computer to display the countdown. Without the add-in, the slides still play normally. Check your ranges after adding, deleting, or reordering slides.

## Update or uninstall

Close PowerPoint and run the installer again. Choose **Yes** to update or **No** to uninstall. Uninstalling preserves the timer settings in your presentations.

[Report an issue](https://github.com/05ZYT30/SlideTimer/issues) · [MIT License](LICENSE)

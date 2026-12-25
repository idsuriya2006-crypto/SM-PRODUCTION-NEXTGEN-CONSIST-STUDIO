# SM PRODUCTION – NEXTGEN CONSIST STUDIO

Native Windows desktop application for inspecting MSTS consists and trainset stock.

## Current build
- Native Windows Forms desktop app (.NET 8); no browser or Python runtime.
- Select the MSTS `TRAINS` directory once. The scanner expects `CONSISTS` and `TRAINSET` below it.
- Recursively indexes `.con`, `.eng`, and `.wag` files.
- Lists consists, stock files, and missing stock references.
- Selecting a consist displays its source text.

## Build
The GitHub Actions workflow builds a self-contained Windows x64 executable. Open **Actions**, select **Build Windows Desktop App**, and download the artifact after the workflow succeeds.

To publish a versioned release, push a tag such as `v0.1.0`.

## Important
This is the initial scanner/editor foundation. Automated replacement, full MSTS consist grammar editing, activity/static editing, installer packaging, and in-app update delivery are not yet implemented. Always back up MSTS files before editing.

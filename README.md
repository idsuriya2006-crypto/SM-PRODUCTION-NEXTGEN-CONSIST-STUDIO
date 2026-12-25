# SM PRODUCTION — NEXTGEN CONSIST STUDIO

Native Windows desktop application for Microsoft Train Simulator (MSTS).

## Current features
- Select the MSTS main folder or the `TRAINS` folder.
- Recursively scan `CONSISTS` and `TRAINSET`.
- Inventory locomotive `.eng` and wagon `.wag` stock files.
- List all `.con` files and inspect their source text.
- Check consist Engine/Wagon references against installed stock.
- Preview bulk replacement mappings before editing.
- **One-click Replace All** across every scanned consist.
- **Replace Full Consist** by replacing a selected `.con` file with another `.con` file.
- Automatic timestamped backup of every changed consist before writing.

## Build and download
Every push to `main` starts the Windows x64 self-contained build workflow.
Open the repository's **Actions** tab, select the latest successful **Build Windows Desktop App** run, and download:
`SM-Production-NextGen-Consist-Studio-Windows-x64`.

The workflow also publishes a downloadable EXE release when a version tag such as `v0.2.0` is pushed.

## Bulk replacement
1. Select your MSTS main folder (or its `TRAINS` folder).
2. Open **ONE-CLICK REPLACE**.
3. Add one mapping per line: `OLD_STOCK_NAME = NEW_STOCK_NAME`.
4. The new stock name must exist as an `.eng` or `.wag` file in `TRAINSET`.
5. Preview the changes, then select **REPLACE ALL — ONE CLICK**.
6. The app creates a timestamped backup under `TRAINS/CONSISTS` before saving.

## Full consist replacement
Select a consist in **STOCK SCANNER**, open **ONE-CLICK REPLACE**, choose **REPLACE FULL CONSIST**, and select the replacement `.con` file. The replacement is checked against installed stock and the original target is backed up first.

## Scope and safety
- The application edits `.con` files only; it does not modify `.eng` or `.wag` source files.
- Always test on a copy of your MSTS installation first.
- Native MSTS `.s/.sd` 3D geometry rendering is not implemented in this build. A real 3D preview requires a dedicated shape parser and renderer; it will be added as a separate development milestone.

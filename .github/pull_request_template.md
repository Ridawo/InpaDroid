<!-- One logical change per PR. Rules: CONTRIBUTING.md -->

## Why

<!-- Why the change is needed, not only what it does. -->

## Testing

- [ ] `dotnet test tests/InpaDroid.Tests` passes

Tested on (tick one):

- [ ] A real car (chassis, ECU and adapter: )
- [ ] A device or emulator, no car
- [ ] Neither

## Checks

- [ ] No BMW proprietary files (`.prg`, `.grp`, `.ipo`, INPA or EDIABAS data) and no VIN in the diff or screenshots
- [ ] Catalog changes: job and result names checked against the `.prg` (F7 or `tools/PrgProbe/`)

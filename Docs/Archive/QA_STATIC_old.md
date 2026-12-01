# Verification record

* Roslyn compiled the runtime and Editor scripts against the installed Unity 6000.6.7f1 managed APIs. Legacy API and unused-field warnings remain.
* Inspected 409 asset GUIDs for duplicates and 289 text-serialized assets for repeated object IDs and unresolved local object references. Both checks passed.
* Each of the three enabled gameplay scenes references its own chapter prefab. Every chapter has an arrival trigger, a bridge reference and an exit reference. The build list contains MainMenu followed by the three stages.
* Compared 12 Session 3 scripts against the instructor package, normalizing line endings. 8 matched.
* External asset GUIDs outside project, built-in IDs and the installed package metadata scanned: 0a4d49736c271cf4b9051d823e91478c, a018f7286cfbbfb40aea2628727d1697, f84bc385b345e614b8e4fd482327050c.
* These checks do not measure physics, shader appearance, input timing or frame rate. See Reports/PlaytestReport.md and Reports/ValidationReport.md for the live Unity checks of the submitted version. External GUIDs are listed for investigation across the whole source tree, including unused instructor examples.

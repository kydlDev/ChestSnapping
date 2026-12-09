# SonarQube ChestSnapping - OK (Medium/High impact issues: 0; Sonar server gate: ERROR)

Run 2026-12-09 01:24:18, http://localhost:9000/dashboard?id=ChestSnapping

| Measure | Value |
|---|---|
| branch_coverage | 100.0 |
| bugs | 0 |
| code_smells | 28 |
| coverage | 100.0 |
| duplicated_lines_density | 0.0 |
| line_coverage | 100.0 |
| ncloc | 5516 |
| reliability_rating | 1.0 |
| security_hotspots | 0 |
| security_rating | 1.0 |
| sqale_rating | 1.0 |
| vulnerabilities | 0 |

## Open issues (28), most severe first

- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Bootstrap/Plugin.cs :81 - Make 'Start' a static method. (csharpsquid:S2325)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Presentation/Hub/Pages/AdjustmentsPage.cs :131 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Presentation/Console/Commands.cs :123 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/StackPlacementHooks.cs :128 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/StackPlacementHooks.cs :336 - Define a constant instead of using this literal '0.000' 10 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/HookFailure.cs :11 - Make this class name end with 'Exception'. (csharpsquid:S3376)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Adjustments/Infrastructure/AdjustmentSections.cs :134 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Configuration/ModSettings.cs :121 - Define a constant instead of using this literal 'Prefabs' 8 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Bootstrap/Plugin.cs :60 - Remove the unused local variable 'adminShared'. (csharpsquid:S1481)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Adjustments/Infrastructure/AdjustmentSections.cs :143 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Snapping/Infrastructure/SnapMarkers.cs :40 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Configuration/ModSettings.cs :121 - Define a constant instead of using this literal 'Enable' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :160 - Loop should be simplified by calling Select(piece => piece.transform) (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :224 - Define a constant instead of using this literal '0.000' 7 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :238 - Use a StringBuilder instead. (csharpsquid:S1643)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Adjustments/Infrastructure/AdjustmentSections.cs :270 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Configuration/ModSettings.cs :117 - Define a constant instead of using this literal 'General' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :224 - Use a StringBuilder instead. (csharpsquid:S1643)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :244 - Use a StringBuilder instead. (csharpsquid:S1643)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :91 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :66 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/DomainLoggingTests.cs :77 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :66 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/DomainLoggingTests.cs :65 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :75 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :57 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/DomainLoggingTests.cs :56 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :84 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)

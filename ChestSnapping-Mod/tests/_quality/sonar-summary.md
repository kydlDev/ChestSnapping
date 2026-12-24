# SonarQube ChestSnapping - OK (Medium/High impact issues: 0; Sonar server gate: ERROR)

Run 2026-12-24 15:45:43, http://localhost:9000/dashboard?id=ChestSnapping

| Measure | Value |
|---|---|
| branch_coverage | 100.0 |
| bugs | 0 |
| code_smells | 28 |
| coverage | 100.0 |
| duplicated_lines_density | 0.0 |
| line_coverage | 100.0 |
| ncloc | 5453 |
| reliability_rating | 1.0 |
| security_hotspots | 0 |
| security_rating | 1.0 |
| sqale_rating | 1.0 |
| vulnerabilities | 0 |

## Open issues (28), most severe first

- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Bootstrap/Plugin.cs :78 - Make 'Start' a static method. (csharpsquid:S2325)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Presentation/Hub/Pages/AdjustmentsPage.cs :124 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Configuration/ModSettings.cs :73 - Define a constant instead of using this literal 'Enable' 4 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Configuration/ModSettings.cs :68 - Define a constant instead of using this literal 'General' 6 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Presentation/Console/Commands.cs :121 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/StackPlacementHooks.cs :127 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/StackPlacementHooks.cs :335 - Define a constant instead of using this literal '0.000' 10 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/HookFailure.cs :11 - Make this class name end with 'Exception'. (csharpsquid:S3376)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Adjustments/Infrastructure/AdjustmentSections.cs :132 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Configuration/ModSettings.cs :73 - Define a constant instead of using this literal 'Prefabs' 8 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Bootstrap/Plugin.cs :56 - Remove the unused local variable 'adminShared'. (csharpsquid:S1481)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Adjustments/Infrastructure/AdjustmentSections.cs :141 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Snapping/Infrastructure/SnapMarkers.cs :39 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :160 - Loop should be simplified by calling Select(piece => piece.transform) (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :224 - Define a constant instead of using this literal '0.000' 7 times. (csharpsquid:S1192)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :238 - Use a StringBuilder instead. (csharpsquid:S1643)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Features/Adjustments/Infrastructure/AdjustmentSections.cs :268 - Loops should be simplified using the "Where" LINQ method (csharpsquid:S3267)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :224 - Use a StringBuilder instead. (csharpsquid:S1643)
- [MINOR CODE_SMELL] ChestSnapping-Mod/src/Testing/TestHooks/PlacedPieceHooks.cs :244 - Use a StringBuilder instead. (csharpsquid:S1643)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :90 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :65 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/DomainLoggingTests.cs :76 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :65 - Use Assert.That(<collection>, Has.Count.EqualTo(<value>) (external_roslyn:NUnit2046)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/DomainLoggingTests.cs :64 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :74 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :56 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/DomainLoggingTests.cs :55 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)
- [INFO CODE_SMELL] ChestSnapping-Mod/tests/Unit/PrefabNamesLoggingTests.cs :83 - Call independent Assert statements from inside an Assert.Multiple (external_roslyn:NUnit2045)

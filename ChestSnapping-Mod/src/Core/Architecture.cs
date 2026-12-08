// Architecture.cs - Marks this build as the KydlDev spec layout (MIGRATION_PLAN A1); ...

namespace ChestSnapping.Core;

/// <summary>
///     Marks this build as the KydlDev spec layout (MIGRATION_PLAN A1); ArchitectureRulesTests looks for the tag in the
///     built DLL.
/// </summary>
internal static class Architecture
{
    internal static readonly string Tag = "ChestSnapping-KYDL-SPEC-V1";
}

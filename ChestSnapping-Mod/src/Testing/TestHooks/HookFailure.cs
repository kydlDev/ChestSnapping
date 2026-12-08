// HookFailure.cs - the exception a DrakesTestLab hook throws when what it needs is not there

using System;

namespace ChestSnapping.Testing.TestHooks;

/// <summary>
///     A test hook could not do its job (prefab missing, no bounds, no chest): DrakesTestLab shows the message as the
///     failure reason of the step.
/// </summary>
internal sealed class HookFailure : Exception
{
    internal HookFailure(string message) : base(message)
    {
    }
}

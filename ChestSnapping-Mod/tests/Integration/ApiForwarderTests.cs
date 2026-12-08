// ApiForwarderTests.cs - other mods find "ChestSnapping.ChestSnappingApi" by reflection: that name must stay (D-006).

using System;
using System.Linq;
using System.Reflection;
using ChestSnapping.Tests.Common;

namespace ChestSnapping.Tests.Integration;

/// <summary>
///     The public API keeps its reflection name "ChestSnapping.ChestSnappingApi" after the namespace = folder move: the
///     type is public and static, and the four public methods other mods call are still there.
/// </summary>
[TestFixture]
public class ApiForwarderTests
{
    private const string ApiName = "ChestSnapping.ChestSnappingApi";

    private static Type Api()
    {
        return ModAssembly.Load().GetType(ApiName, false);
    }

    [Test]
    public void ApiType_IsFoundByItsOldReflectionName_PublicAndStatic()
    {
        Type api = Api();
        Assert.That(api, Is.Not.Null, ApiName + " is how other mods find the API (D-006)");
        Assert.That(api.IsPublic && api.IsAbstract && api.IsSealed, Is.True, "public static class expected");
    }

    [TestCase("RegisterChest", 1)]
    [TestCase("UnregisterChest", 1)]
    [TestCase("IsChest", 1)]
    [TestCase("IsStackingOn", 0)]
    public void ApiType_KeepsTheMethodsOtherModsCall(string method, int parameters)
    {
        MethodInfo m = Api().GetMethods(BindingFlags.Public | BindingFlags.Static)
            .FirstOrDefault(x => x.Name == method);
        Assert.That(m, Is.Not.Null, method + " must stay public");
        Assert.That(m.GetParameters(), Has.Length.EqualTo(parameters));
        Assert.That(m.ReturnType, Is.EqualTo(typeof(bool)));
    }
}

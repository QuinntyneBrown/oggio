using System.Runtime.CompilerServices;
namespace Oggio.Tests;

internal static class TestHosts
{
    /// <summary>
    /// Each test host would otherwise watch its settings files for changes. Hundreds of watchers
    /// took more than half the time of the whole suite, and no test edits those files.
    /// </summary>
    [ModuleInitializer]
    internal static void ReadSettingsOnce() =>
        Environment.SetEnvironmentVariable("DOTNET_hostBuilder__reloadConfigOnChange", "false");
}

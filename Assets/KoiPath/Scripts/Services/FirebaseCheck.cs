using System.Threading.Tasks;
using Firebase;

namespace KoiPath.Game
{
    /// <summary>
    /// One Firebase dependency check shared by Analytics, Crashlytics and Remote Config. A second
    /// CheckAndFixDependenciesAsync made while the first is still running fails ("Don't call other Firebase functions
    /// while CheckDependencies is running"); on the first device test (2026-12-07) that left Crashlytics and Remote
    /// Config off.
    /// </summary>
    public static class FirebaseCheck
    {
        static Task<DependencyStatus> _task;

        public static Task<DependencyStatus> Run() => _task ??= FirebaseApp.CheckAndFixDependenciesAsync();
    }
}

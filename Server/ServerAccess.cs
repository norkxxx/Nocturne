using SPTarkov.Server.Core.Models.Spt.Mod;

namespace Nocturne;

internal static class ServerAccess
{
    // Use SPT's loaded mod list on the server, never a flag, name or address from the request.
    internal static bool Solo(IReadOnlyList<SptMod> mods)
    {
        if (mods == null || mods.Count == 0) return false;
        foreach (var mod in mods)
        {
            var id = mod?.ModMetadata?.ModGuid;
            if (string.IsNullOrWhiteSpace(id) || SessionPolicy.IsFika(id)) return false;
        }
        return !AppDomain.CurrentDomain.GetAssemblies().Any(a => SessionPolicy.IsFika(a.GetName().Name!));
    }

    internal static ValueTask<string> Denied() => ValueTask.FromResult(SessionPolicy.Locked);
}

namespace DataBrokerFingerprint.Core.Privacy;

public static class MemoryWipe
{
    /// <summary>
    /// Best-effort collection after a session wipe. .NET strings are immutable; this cannot
    /// guarantee a forensic RAM erase, which is disclosed in the UI.
    /// </summary>
    public static void Collect()
    {
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
        GC.WaitForPendingFinalizers();
        GC.Collect(GC.MaxGeneration, GCCollectionMode.Aggressive, blocking: true, compacting: true);
    }
}

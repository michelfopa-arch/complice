namespace Complice.Tests;

/// <summary>
/// The xUnit collection of test classes that delete old rows across the whole database: ops.Retention_Purge, and
/// ops.ToolEmail_Queue, which also clears tool-email counts older than 30 days. Run in parallel, one of them could delete
/// another test's old rows before that test counts them, which made RetentionTests fail now and then.
/// </summary>
public static class RetentionPurge
{
    public const string Collection = "Retention purge";
}

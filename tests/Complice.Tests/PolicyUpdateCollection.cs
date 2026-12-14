namespace Complice.Tests;

// The policy update tests add old versions of shared templates (rules data that every business reads). Run in
// parallel with other database tests they deadlock, so this collection runs alone, after the parallel ones.
[CollectionDefinition("PolicyUpdate", DisableParallelization = true)]
public sealed class PolicyUpdateCollection
{
}

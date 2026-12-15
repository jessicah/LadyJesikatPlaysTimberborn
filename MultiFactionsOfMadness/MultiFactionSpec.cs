using System.Collections.Immutable;
using Timberborn.BlueprintSystem;

namespace MultiFactionsOfMadness;

public record MultiFactionSpec : ComponentSpec
{
    [Serialize]
    public string Id { get; init; } = null!;

    [Serialize]
    public ImmutableArray<string> FactionIds { get; init; }
}
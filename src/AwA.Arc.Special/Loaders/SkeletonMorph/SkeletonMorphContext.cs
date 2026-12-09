namespace AwA.Arc.Special;

/// <summary>
/// Stable reference context provided by <see cref="SkeletonMorph"/> to descendant <see cref="MorphBlock"/> components
/// via <see cref="AwAUI.UI.Context.Provide{T}"/> so blocks automatically bind to their nearest owning region
/// (excluding nested <see cref="SkeletonMorph"/> regions) without triggering subtree rebuilds.
/// </summary>
internal sealed class SkeletonMorphContext
{
    public SkeletonMorphContext(SkeletonMorph owner) => Owner = owner;

    public SkeletonMorph Owner { get; }
}

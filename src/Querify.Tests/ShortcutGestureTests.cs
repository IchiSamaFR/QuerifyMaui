using Querify.Core.Enums.Settings;
using Querify.Core.Models.Settings;
using Xunit;

namespace Querify.Tests;

/// <summary>Raccourcis enregistres dans les preferences : relus a l'identique, conflits detectes.</summary>
public sealed class ShortcutGestureTests
{
    [Fact]
    public void EveryDefault_RoundTripsThroughItsText()
    {
        foreach (var definition in ShortcutCatalog.All.Where(d => d.Default is not null))
        {
            Assert.True(ShortcutGesture.TryParse(definition.Default!.ToString(), out var parsed));
            Assert.Equal(definition.Default, parsed);
        }
    }

    [Fact]
    public void EveryCommand_IsInTheCatalog()
        => Assert.Equal(Enum.GetValues<ShortcutCommand>().Where(c => c != ShortcutCommand.None), ShortcutCatalog.All.Select(d => d.Command).Order());

    [Fact]
    public void ChordPrefix_Overlaps()
    {
        ShortcutGesture.TryParse("Ctrl+K", out var prefix);
        var comment = ShortcutCatalog.Get(ShortcutCommand.CommentLines).Default!;
        var uncomment = ShortcutCatalog.Get(ShortcutCommand.UncommentLines).Default!;

        Assert.True(prefix!.Overlaps(comment));
        Assert.False(comment.Overlaps(uncomment));
    }

    [Fact]
    public void DisplayText_IsInFrench()
        => Assert.Equal("Ctrl+Maj+Espace", ShortcutCatalog.Get(ShortcutCommand.TriggerSignatureHelp).Default!.DisplayText);
}

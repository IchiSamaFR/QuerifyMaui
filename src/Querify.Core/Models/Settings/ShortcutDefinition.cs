using Querify.Core.Enums.Settings;

namespace Querify.Core.Models.Settings;

/// <summary>Action assignable : ou elle agit, comment elle s'affiche et son raccourci d'origine (null = aucun).</summary>
public sealed record ShortcutDefinition(ShortcutCommand Command, ShortcutScope Scope, string Category, string Label, ShortcutGesture? Default);

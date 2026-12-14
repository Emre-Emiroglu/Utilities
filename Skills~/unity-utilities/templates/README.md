# Templates

Starting points for the project-side scripts that use the Utilities package. Replace the
placeholders, rename the file to `{Name}.cs`, and move it to the user's scripts folder and namespace.

| Placeholder | Meaning |
|---|---|
| `__NAMESPACE__` | The user's namespace (match neighbouring files) |
| `__NAME__` | The new class name (PascalCase) |
| `__TAGS__` | Comma-separated C# string literals, e.g. `"Enemy", "Coin"` (`ProjectSetupMenu` only) |

| File | Uses | Purpose |
|---|---|---|
| `FormattedLabel.cs.txt` | `TextFormatter`, `TimeFormattingTypes` | TMP label that shows a short number or a duration, culture-safe, reformatting only on change |
| `FadingPanel.cs.txt` | `RuntimeUtilities.SetCanvasGroupAlpha` | Show/hide a `CanvasGroup` with a fade, input toggling, coroutine handle and an unscaled (pause menu) mode |
| `ProjectSetupMenu.cs.txt` | `EditorUtilities.CreateTag` | Editor menu item that creates the project's tags (goes in an `Editor` folder) |

Remember to tell the user which Inspector fields to fill in (label, CanvasGroup, durations, formats)
and that `ProjectSetupMenu` must live in an `Editor` folder or an editor-only asmdef.

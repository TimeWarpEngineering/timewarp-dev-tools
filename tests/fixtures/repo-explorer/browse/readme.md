# Browse fixture

Folders for the Repo Explorer's browse control tests (`folder-browser.list.cs`, `standalone-host.browser.cs`).

- `without-solution/` has no `.slnx` at its root, so the browse control does not mark it and opening it shows the no-solution message.
- `.hidden-folder/` is hidden, so the browse control does not list it.
- This file is a file, so the browse control does not list it.

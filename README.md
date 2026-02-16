# Omnarium

Local Markdown knowledge base for Windows Phone 8.1.

---

## Features

**Notes**
- Create and edit notes in Markdown
- Editor toolbar: H1, H2, **B**, *I*, ~~S~~, `code`, [[wiki-link]], #tag, list, checkbox
- Preview with full Markdown rendering (headings, lists, tables, quotes, code)
- `[[Wiki Links]]` support with navigation between notes
- Backlinks displayed at the bottom of each note
- Pin notes — pinned notes appear at the top of the list

**File System**
- Folder navigation like a file manager
- Current path breadcrumbs (`/Projects/Notes/`)
- Create new folders
- Long-press context menu on folder: rename, delete
- Long-press context menu on note: delete, move
- Multi-select notes: bulk delete and move
- New notes are created in the currently opened folder

**Images**
- Obsidian-style syntax support: `![[image.png]]`
- Images loaded from Vault via `ms-appdata:///local/Vault/` URI
- Standard Markdown support: `![alt](url)`

**Knowledge Graph**
- Interactive visualization of links between notes
- Force-directed layout with adaptive physics
- Drag nodes — connected nodes follow (spring model)
- Pan by swiping empty space
- Zoom controls: +, −, fit all
- Tap a node to open the note
- Node size depends on number of connections

**Import**
- Import `.md` and `.txt` files via system FileOpenPicker
- Import entire folder with preserved structure (FolderPicker)
- Progress indicator during import
- Recursive subfolder copying

**Sync (WebDAV)**
- Presets for Yandex.Disk and Mail.ru Cloud in settings
- Custom WebDAV server support
- Upload all notes to server
- Download notes from server
- Basic Auth (login + app password)

**Pin to Start**
- Pin note as a live tile
- Wide tile with title and content preview
- Tap tile to open note directly

---

## Build

**Requirements:**
- Visual Studio 2015 with Windows Phone 8.1 SDK
- Visual Studio 2013 Update 4+


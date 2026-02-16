using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Windows.Storage;
using Windows.Storage.Pickers;
using Omnarium.Models;

namespace Omnarium.Services
{
    public class StorageService
    {
        private StorageFolder _vaultFolder;
        private StorageFolder _metaFolder;
        public List<Note> AllNotes { get; private set; }

        public StorageService() { AllNotes = new List<Note>(); }

        public async Task InitializeAsync()
        {
            _vaultFolder = await ApplicationData.Current.LocalFolder.CreateFolderAsync("Vault", CreationCollisionOption.OpenIfExists);
            _metaFolder = await ApplicationData.Current.LocalFolder.CreateFolderAsync(".meta", CreationCollisionOption.OpenIfExists);
            MarkdownParser.SetVaultPath(_vaultFolder.Path);
            await LoadAllNotesAsync();
        }

        public async Task LoadAllNotesAsync()
        {
            AllNotes.Clear();
            var entries = await ScanFolder(_vaultFolder, "");
            foreach (var e in entries)
            {
                try
                {
                    var content = await FileIO.ReadTextAsync(e.Item1);
                    var note = Parse(e.Item1.Name, e.Item2, content);
                    note.CreatedAt = e.Item1.DateCreated;
                    var props = await e.Item1.GetBasicPropertiesAsync();
                    note.ModifiedAt = props.DateModified;
                    AllNotes.Add(note);
                }
                catch { }
            }
            RebuildBacklinks();
            await LoadPinned();
        }

        private async Task<List<Tuple<StorageFile, string>>> ScanFolder(StorageFolder folder, string rel)
        {
            var result = new List<Tuple<StorageFile, string>>();
            foreach (var f in await folder.GetFilesAsync())
                if (f.Name.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                    result.Add(new Tuple<StorageFile, string>(f, rel));
            foreach (var sub in await folder.GetFoldersAsync())
            {
                if (sub.Name.StartsWith(".")) continue;
                string p = string.IsNullOrEmpty(rel) ? sub.Name : rel + "\\" + sub.Name;
                result.AddRange(await ScanFolder(sub, p));
            }
            return result;
        }

        private Note Parse(string fileName, string folderPath, string content)
        {
            string id = fileName.EndsWith(".md", StringComparison.OrdinalIgnoreCase) ? fileName.Substring(0, fileName.Length - 3) : fileName;
            var note = new Note { Id = id, Title = id, Content = content, FolderPath = folderPath, Tags = LinkExtractor.ExtractTags(content), OutgoingLinks = LinkExtractor.ExtractWikiLinks(content) };
            foreach (var line in content.Split('\n'))
            {
                var tr = line.Trim();
                if (tr.StartsWith("# ")) { note.Title = tr.Substring(2).Trim(); break; }
                if (!string.IsNullOrWhiteSpace(tr)) break;
            }
            return note;
        }

        private void RebuildBacklinks()
        {
            foreach (var n in AllNotes) n.IncomingLinks.Clear();
            foreach (var n in AllNotes)
                foreach (var link in n.OutgoingLinks)
                {
                    var tgt = AllNotes.FirstOrDefault(x => string.Equals(x.Id, link, StringComparison.OrdinalIgnoreCase));
                    if (tgt != null && !tgt.IncomingLinks.Contains(n.Id)) tgt.IncomingLinks.Add(n.Id);
                }
        }

        public async Task<Note> CreateNoteAsync(string title, string folderPath = "")
        {
            string id = Sanitize(title);
            if (string.IsNullOrEmpty(id)) id = "Note_" + DateTime.Now.ToString("yyyyMMdd_HHmmss");
            int c = 1; string baseId = id;
            while (AllNotes.Any(n => string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase))) { id = baseId + "_" + c; c++; }
            var folder = _vaultFolder;
            if (!string.IsNullOrEmpty(folderPath)) folder = await _vaultFolder.CreateFolderAsync(folderPath, CreationCollisionOption.OpenIfExists);
            var file = await folder.CreateFileAsync(id + ".md", CreationCollisionOption.GenerateUniqueName);
            string content = "# " + title + "\n\n";
            await FileIO.WriteTextAsync(file, content);
            var note = new Note { Id = id, Title = title, Content = content, FolderPath = folderPath };
            AllNotes.Add(note);
            return note;
        }

        public async Task SaveNoteAsync(Note note)
        {
            note.ModifiedAt = DateTimeOffset.Now;
            note.Tags = LinkExtractor.ExtractTags(note.Content);
            note.OutgoingLinks = LinkExtractor.ExtractWikiLinks(note.Content);
            var folder = _vaultFolder;
            if (!string.IsNullOrEmpty(note.FolderPath)) folder = await _vaultFolder.CreateFolderAsync(note.FolderPath, CreationCollisionOption.OpenIfExists);
            var file = await folder.CreateFileAsync(note.Id + ".md", CreationCollisionOption.ReplaceExisting);
            await FileIO.WriteTextAsync(file, note.Content);
            RebuildBacklinks();
            await SavePinned();
        }

        public async Task DeleteNoteAsync(Note note)
        {
            try
            {
                var folder = _vaultFolder;
                if (!string.IsNullOrEmpty(note.FolderPath)) folder = await _vaultFolder.GetFolderAsync(note.FolderPath);
                var file = await folder.GetFileAsync(note.Id + ".md");
                await file.DeleteAsync();
            }
            catch { }
            AllNotes.Remove(note);
            RebuildBacklinks();
        }

        public async Task DeleteMultipleAsync(List<Note> notes)
        {
            foreach (var n in notes) await DeleteNoteAsync(n);
        }

        public async Task MoveNoteAsync(Note note, string newFolder)
        {
            try
            {
                var srcFolder = _vaultFolder;
                if (!string.IsNullOrEmpty(note.FolderPath)) srcFolder = await _vaultFolder.GetFolderAsync(note.FolderPath);
                var file = await srcFolder.GetFileAsync(note.Id + ".md");
                var dstFolder = _vaultFolder;
                if (!string.IsNullOrEmpty(newFolder)) dstFolder = await _vaultFolder.CreateFolderAsync(newFolder, CreationCollisionOption.OpenIfExists);
                await file.MoveAsync(dstFolder, file.Name, NameCollisionOption.GenerateUniqueName);
                note.FolderPath = newFolder;
            }
            catch { }
        }

        public async Task RenameFolderAsync(string oldName, string newName)
        {
            try
            {
                var folder = await _vaultFolder.GetFolderAsync(oldName);
                await folder.RenameAsync(newName, NameCollisionOption.GenerateUniqueName);
                foreach (var n in AllNotes.Where(n => string.Equals(n.FolderPath, oldName, StringComparison.OrdinalIgnoreCase)))
                    n.FolderPath = newName;
            }
            catch { }
        }

        public async Task DeleteFolderAsync(string folderName)
        {
            try
            {
                var folder = await _vaultFolder.GetFolderAsync(folderName);
                await folder.DeleteAsync(StorageDeleteOption.PermanentDelete);
                AllNotes.RemoveAll(n => string.Equals(n.FolderPath, folderName, StringComparison.OrdinalIgnoreCase));
                RebuildBacklinks();
            }
            catch { }
        }

        public void LaunchFilePicker()
        {
            var picker = new FileOpenPicker();
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            picker.FileTypeFilter.Add(".md");
            picker.FileTypeFilter.Add(".txt");
            picker.PickMultipleFilesAndContinue();
        }

        public void LaunchFolderPicker()
        {
            var picker = new FolderPicker();
            picker.SuggestedStartLocation = PickerLocationId.DocumentsLibrary;
            picker.FileTypeFilter.Add("*");
            picker.PickFolderAndContinue();
        }

        public async Task<int> ImportFromPickedFiles(IReadOnlyList<StorageFile> files)
        {
            if (files == null || files.Count == 0) return 0;
            int count = 0;
            foreach (var src in files)
            {
                try
                {
                    string name = src.Name;
                    if (name.EndsWith(".txt", StringComparison.OrdinalIgnoreCase)) name = name.Substring(0, name.Length - 4) + ".md";
                    if (!name.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) name = name + ".md";
                    await src.CopyAsync(_vaultFolder, name, NameCollisionOption.GenerateUniqueName);
                    count++;
                }
                catch { }
            }
            if (count > 0) await LoadAllNotesAsync();
            return count;
        }

        public async Task<int> ImportFromPickedFolder(StorageFolder folder)
        {
            if (folder == null) return 0;
            int count = await CopyFolderRecursive(folder, _vaultFolder);
            if (count > 0) await LoadAllNotesAsync();
            return count;
        }

        private async Task<int> CopyFolderRecursive(StorageFolder src, StorageFolder dst)
        {
            int count = 0;
            foreach (var f in await src.GetFilesAsync())
            {
                try { await f.CopyAsync(dst, f.Name, NameCollisionOption.GenerateUniqueName); count++; }
                catch { }
            }
            foreach (var sub in await src.GetFoldersAsync())
            {
                if (sub.Name.StartsWith(".")) continue;
                var dstSub = await dst.CreateFolderAsync(sub.Name, CreationCollisionOption.OpenIfExists);
                count += await CopyFolderRecursive(sub, dstSub);
            }
            return count;
        }

        public List<Note> Search(string query)
        {
            if (string.IsNullOrWhiteSpace(query)) return AllNotes.ToList();
            query = query.ToLower();
            return AllNotes.Where(n => n.Title.ToLower().Contains(query) || n.Content.ToLower().Contains(query)).OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.ModifiedAt).ToList();
        }

        public List<Note> GetByFolder(string folder) { return AllNotes.Where(n => string.Equals(n.FolderPath ?? "", folder ?? "", StringComparison.OrdinalIgnoreCase)).ToList(); }
        public List<string> GetAllFolders()
        {
            var set = new List<string>();
            foreach (var n in AllNotes) { var fp = n.FolderPath ?? ""; if (!string.IsNullOrEmpty(fp) && !set.Contains(fp)) set.Add(fp); }
            set.Sort(); return set;
        }
        public string[] GetAllNoteIds() { return AllNotes.Select(n => n.Id).ToArray(); }
        public Note GetNoteById(string id) { return AllNotes.FirstOrDefault(n => string.Equals(n.Id, id, StringComparison.OrdinalIgnoreCase)); }
        public string VaultPath { get { return _vaultFolder != null ? _vaultFolder.Path : ""; } }

        private async Task SavePinned()
        { try { var f = await _metaFolder.CreateFileAsync("pinned.txt", CreationCollisionOption.ReplaceExisting); await FileIO.WriteTextAsync(f, string.Join("\n", AllNotes.Where(n => n.IsPinned).Select(n => n.Id))); } catch { } }

        private async Task LoadPinned()
        { try { var f = await _metaFolder.GetFileAsync("pinned.txt"); foreach (var id in (await FileIO.ReadTextAsync(f)).Split('\n')) { var n = GetNoteById(id.Trim()); if (n != null) n.IsPinned = true; } } catch { } }

        private string Sanitize(string name) { foreach (var c in new[] { '<', '>', ':', '"', '/', '\\', '|', '?', '*' }) name = name.Replace(c, '_'); return name.Trim(); }
    }
}

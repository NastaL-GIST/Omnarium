using System;
using System.Collections.Generic;
using System.Linq;
using Windows.UI;
using Windows.UI.Popups;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Input;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Omnarium.Models;
using Omnarium.Services;

namespace Omnarium.Pages
{
    public sealed partial class MainPage : Page, IImportHandler
    {
        private string _currentPath = "";
        private bool _selectMode;
        private HashSet<string> _selectedIds;

        public MainPage()
        {
            this.InitializeComponent();
            _selectedIds = new HashSet<string>();
        }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            SearchBox.PlaceholderText = Loc.Search;
            LoadingText.Text = Loc.Loading;
            LoadingPanel.Visibility = Visibility.Visible;
            ContentScroll.Visibility = Visibility.Collapsed;
            await App.EnsureInitializedAsync();
            LoadingPanel.Visibility = Visibility.Collapsed;
            ContentScroll.Visibility = Visibility.Visible;
            Rebuild();
        }

        public void OnImportComplete(int count)
        {
            LoadingPanel.Visibility = Visibility.Collapsed;
            ContentScroll.Visibility = Visibility.Visible;
            if (count > 0) Rebuild();
        }

        private void Rebuild()
        {
            PathText.Text = string.IsNullOrEmpty(_currentPath) ? "/" : "/" + _currentPath.Replace("\\", "/") + "/";
            BackFolderBtn.Visibility = string.IsNullOrEmpty(_currentPath) ? Visibility.Collapsed : Visibility.Visible;
            ItemsPanel.Children.Clear();

            var subfolders = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var n in App.Storage.AllNotes)
            {
                string fp = n.FolderPath ?? "";
                if (string.IsNullOrEmpty(_currentPath))
                {
                    if (!string.IsNullOrEmpty(fp))
                    {
                        string top = fp.Contains("\\") ? fp.Substring(0, fp.IndexOf('\\')) : fp;
                        subfolders.Add(top);
                    }
                }
                else if (fp.Length > _currentPath.Length && fp.StartsWith(_currentPath + "\\", StringComparison.OrdinalIgnoreCase))
                {
                    string rest = fp.Substring(_currentPath.Length + 1);
                    string next = rest.Contains("\\") ? rest.Substring(0, rest.IndexOf('\\')) : rest;
                    subfolders.Add(next);
                }
            }

            foreach (var sf in subfolders.OrderBy(x => x))
                ItemsPanel.Children.Add(BuildFolderRow(sf));

            var notes = App.Storage.AllNotes
                .Where(n => string.Equals(n.FolderPath ?? "", _currentPath, StringComparison.OrdinalIgnoreCase))
                .OrderByDescending(n => n.IsPinned).ThenByDescending(n => n.ModifiedAt);
            foreach (var n in notes)
                ItemsPanel.Children.Add(BuildNoteRow(n));
        }

        private Border BuildFolderRow(string name)
        {
            var sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock { Text = "\xE188", FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 24, Foreground = (Brush)Application.Current.Resources["PhoneAccentBrush"], VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) });
            sp.Children.Add(new TextBlock { Text = name, FontSize = 20, FontWeight = Windows.UI.Text.FontWeights.SemiLight, Foreground = new SolidColorBrush(Colors.White), VerticalAlignment = VerticalAlignment.Center });
            var border = new Border
            {
                Padding = new Thickness(16, 14, 16, 14),
                Background = new SolidColorBrush(Color.FromArgb(255, 15, 15, 15)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(255, 30, 30, 30)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Tag = name, Child = sp
            };
            border.Tapped += (s, e) =>
            {
                _currentPath = string.IsNullOrEmpty(_currentPath) ? name : _currentPath + "\\" + name;
                Rebuild();
            };
            border.Holding += async (s, e) =>
            {
                if (e.HoldingState != Windows.UI.Input.HoldingState.Started) return;
                string full = string.IsNullOrEmpty(_currentPath) ? name : _currentPath + "\\" + name;
                var menu = new PopupMenu();
                menu.Commands.Add(new UICommand(Loc.Rename, async cmd => { await App.Storage.RenameFolderAsync(full, name + "_renamed"); await App.Storage.LoadAllNotesAsync(); Rebuild(); }));
                menu.Commands.Add(new UICommand(Loc.Delete, async cmd =>
                {
                    var dlg = new MessageDialog(string.Format(Loc.DeleteFolder, name));
                    dlg.Commands.Add(new UICommand(Loc.Delete, async d => { await App.Storage.DeleteFolderAsync(full); Rebuild(); }));
                    dlg.Commands.Add(new UICommand(Loc.Cancel));
                    await dlg.ShowAsync();
                }));
                var pt = e.GetPosition(this);
                try { await menu.ShowForSelectionAsync(new Windows.Foundation.Rect(pt.X, pt.Y, 2, 2)); } catch { }
            };
            return border;
        }

        private Border BuildNoteRow(Note note)
        {
            var grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var stack = new StackPanel();
            var titleTb = new TextBlock { Text = note.Title, FontSize = 20, FontWeight = Windows.UI.Text.FontWeights.SemiLight, Foreground = new SolidColorBrush(Colors.White), TextTrimming = TextTrimming.CharacterEllipsis };
            stack.Children.Add(titleTb);
            stack.Children.Add(new TextBlock { Text = note.Preview, FontSize = 14, Foreground = new SolidColorBrush(Color.FromArgb(255, 128, 128, 128)), TextTrimming = TextTrimming.CharacterEllipsis, MaxLines = 2, Margin = new Thickness(0, 2, 0, 0) });

            var meta = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 4, 0, 0) };
            var diff = DateTimeOffset.Now - note.ModifiedAt;
            string time = diff.TotalMinutes < 1 ? Loc.Now : diff.TotalHours < 1 ? (int)diff.TotalMinutes + Loc.MinAgo : diff.TotalDays < 1 ? (int)diff.TotalHours + Loc.HoursAgo : diff.TotalDays < 7 ? (int)diff.TotalDays + Loc.DaysAgo : note.ModifiedAt.ToString("dd.MM.yyyy");
            meta.Children.Add(new TextBlock { Text = time, FontSize = 12, Foreground = new SolidColorBrush(Color.FromArgb(255, 80, 80, 80)) });
            if (note.IsPinned)
                meta.Children.Add(new TextBlock { Text = "\xE141", FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 12, Foreground = (Brush)Application.Current.Resources["PhoneAccentBrush"], Margin = new Thickness(8, 0, 0, 0) });
            stack.Children.Add(meta);
            Grid.SetColumn(stack, 0);
            grid.Children.Add(stack);

            var arrow = new TextBlock { Text = "\xE0E3", FontFamily = new FontFamily("Segoe UI Symbol"), FontSize = 16, Foreground = new SolidColorBrush(Color.FromArgb(255, 64, 64, 64)), VerticalAlignment = VerticalAlignment.Center };
            Grid.SetColumn(arrow, 1);
            grid.Children.Add(arrow);

            var border = new Border
            {
                Padding = new Thickness(16, 12, 16, 12),
                Background = new SolidColorBrush(Color.FromArgb(255, 10, 10, 10)),
                BorderBrush = new SolidColorBrush(Color.FromArgb(255, 26, 26, 26)),
                BorderThickness = new Thickness(0, 0, 0, 1),
                Tag = note.Id, Child = grid
            };
            border.Tapped += (s, e) =>
            {
                if (_selectMode)
                {
                    string id = (s as Border).Tag as string;
                    if (_selectedIds.Contains(id)) _selectedIds.Remove(id); else _selectedIds.Add(id);
                    UpdateSelectCount(); return;
                }
                Frame.Navigate(typeof(ViewerPage), note.Id);
            };
            border.Holding += async (s, e) =>
            {
                if (e.HoldingState != Windows.UI.Input.HoldingState.Started) return;
                var menu = new PopupMenu();
                menu.Commands.Add(new UICommand(Loc.Delete, async cmd => { await App.Storage.DeleteNoteAsync(note); Rebuild(); }));
                menu.Commands.Add(new UICommand(Loc.Move, async cmd =>
                {
                    var folders = App.Storage.GetAllFolders(); folders.Insert(0, "");
                    var dlg = new MessageDialog(Loc.Move);
                    for (int i = 0; i < Math.Min(folders.Count, 3); i++)
                    {
                        string f = folders[i];
                        dlg.Commands.Add(new UICommand(string.IsNullOrEmpty(f) ? "/" : f, async d =>
                        { await App.Storage.MoveNoteAsync(note, f); await App.Storage.LoadAllNotesAsync(); Rebuild(); }));
                    }
                    await dlg.ShowAsync();
                }));
                menu.Commands.Add(new UICommand(Loc.Cancel));
                var pt = e.GetPosition(this);
                try { await menu.ShowForSelectionAsync(new Windows.Foundation.Rect(pt.X, pt.Y, 2, 2)); } catch { }
            };
            return border;
        }

        private void BackFolder_Click(object s, RoutedEventArgs e)
        {
            if (string.IsNullOrEmpty(_currentPath)) return;
            int idx = _currentPath.LastIndexOf('\\');
            _currentPath = idx >= 0 ? _currentPath.Substring(0, idx) : "";
            Rebuild();
        }

        private async void NewFolder_Click(object s, RoutedEventArgs e)
        {
            string name = "Folder_" + DateTime.Now.ToString("HHmmss");
            string full = string.IsNullOrEmpty(_currentPath) ? name : _currentPath + "\\" + name;
            var vault = await Windows.Storage.ApplicationData.Current.LocalFolder.GetFolderAsync("Vault");
            await vault.CreateFolderAsync(full, Windows.Storage.CreationCollisionOption.OpenIfExists);
            await App.Storage.CreateNoteAsync("New Note", full);
            await App.Storage.LoadAllNotesAsync();
            Rebuild();
        }

        private void SearchBox_TextChanged(object s, TextChangedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(SearchBox.Text)) { Rebuild(); return; }
            ItemsPanel.Children.Clear();
            foreach (var n in App.Storage.Search(SearchBox.Text)) ItemsPanel.Children.Add(BuildNoteRow(n));
        }

        private async void NewNote_Click(object s, RoutedEventArgs e)
        {
            var note = await App.Storage.CreateNoteAsync("Note " + DateTime.Now.ToString("dd.MM HH:mm"), _currentPath);
            Frame.Navigate(typeof(EditorPage), note.Id);
        }

        private void ToggleSelect_Click(object s, RoutedEventArgs e)
        {
            _selectMode = !_selectMode; _selectedIds.Clear();
            SelectBar.Visibility = _selectMode ? Visibility.Visible : Visibility.Collapsed;
            UpdateSelectCount();
        }

        private void UpdateSelectCount() { SelectCountText.Text = _selectedIds.Count > 0 ? Loc.Selected + _selectedIds.Count : ""; }

        private void SelectAll_Click(object s, RoutedEventArgs e)
        {
            var all = App.Storage.AllNotes.Where(n => string.Equals(n.FolderPath ?? "", _currentPath, StringComparison.OrdinalIgnoreCase)).ToList();
            if (_selectedIds.Count == all.Count) _selectedIds.Clear();
            else { foreach (var n in all) _selectedIds.Add(n.Id); }
            UpdateSelectCount();
        }

        private async void DeleteSelected_Click(object s, RoutedEventArgs e)
        {
            if (_selectedIds.Count == 0) return;
            var dlg = new MessageDialog(Loc.DeleteSelected + " (" + _selectedIds.Count + ")?");
            dlg.Commands.Add(new UICommand(Loc.Delete, async cmd =>
            {
                var toDelete = App.Storage.AllNotes.Where(n => _selectedIds.Contains(n.Id)).ToList();
                await App.Storage.DeleteMultipleAsync(toDelete);
                _selectedIds.Clear(); _selectMode = false; SelectBar.Visibility = Visibility.Collapsed; Rebuild();
            }));
            dlg.Commands.Add(new UICommand(Loc.Cancel));
            await dlg.ShowAsync();
        }

        private async void MoveSelected_Click(object s, RoutedEventArgs e)
        {
            if (_selectedIds.Count == 0) return;
            var folders = App.Storage.GetAllFolders(); folders.Insert(0, "");
            var dlg = new MessageDialog(Loc.MoveSelected);
            for (int i = 0; i < Math.Min(folders.Count, 3); i++)
            {
                string f = folders[i];
                dlg.Commands.Add(new UICommand(string.IsNullOrEmpty(f) ? "/" : f, async cmd =>
                {
                    foreach (var id in _selectedIds.ToList()) { var n = App.Storage.GetNoteById(id); if (n != null) await App.Storage.MoveNoteAsync(n, f); }
                    await App.Storage.LoadAllNotesAsync();
                    _selectedIds.Clear(); _selectMode = false; SelectBar.Visibility = Visibility.Collapsed; Rebuild();
                }));
            }
            dlg.Commands.Add(new UICommand(Loc.Cancel));
            await dlg.ShowAsync();
        }

        private void Import_Click(object s, RoutedEventArgs e) { LoadingText.Text = Loc.Importing; LoadingPanel.Visibility = Visibility.Visible; App.Storage.LaunchFilePicker(); }
        private void Graph_Click(object s, RoutedEventArgs e) { Frame.Navigate(typeof(GraphPage)); }
        private void Settings_Click(object s, RoutedEventArgs e) { Frame.Navigate(typeof(SettingsPage)); }
    }
}

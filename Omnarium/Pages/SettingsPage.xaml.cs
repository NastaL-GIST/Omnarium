using System;
using System.Linq;
using Windows.UI;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Media;
using Windows.UI.Xaml.Navigation;
using Omnarium.Services;

namespace Omnarium.Pages
{
    public sealed partial class SettingsPage : Page, IImportHandler
    {
        public SettingsPage() { this.InitializeComponent(); }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            ApplyLang();
            UpdateUI();
        }

        private void ApplyLang()
        {
            TitleText.Text = Loc.Settings;
            LangLabel.Text = Loc.Language;
            VaultLabel.Text = Loc.Vault;
            ImportLabel.Text = Loc.Import;
            SyncLabel.Text = Loc.Sync + " (WebDAV)";
            ImportFilesBtn.Content = Loc.ImportFiles;
            ImportFolderBtn.Content = Loc.ImportFolder;
            SaveTestBtn.Content = Loc.SaveAndTest;
            UploadLabel.Text = Loc.Upload;
            DownloadLabel.Text = Loc.Download;
            ClearBtn.Content = Loc.ClearSettings;
            TestNotesBtn.Content = Loc.CreateTestNotes;
            ServerLabel.Text = Loc.Server;
            LoginLabel.Text = Loc.Login;
            PasswordLabel.Text = Loc.AppPassword;
            AboutText.Text = Loc.LocalKnowledgeBase;

            var accent = (Brush)Application.Current.Resources["PhoneAccentBrush"];
            var transp = new SolidColorBrush(Colors.Transparent);
            BtnRu.Background = Loc.IsRu ? accent : transp;
            BtnEn.Background = Loc.IsRu ? transp : accent;
            BtnRu.BorderThickness = new Thickness(Loc.IsRu ? 0 : 2.5);
            BtnEn.BorderThickness = new Thickness(Loc.IsRu ? 2.5 : 0);
        }

        private void LangRu_Click(object s, RoutedEventArgs e) { Loc.SetLang(true); ApplyLang(); }
        private void LangEn_Click(object s, RoutedEventArgs e) { Loc.SetLang(false); ApplyLang(); }

        public void OnImportComplete(int count)
        {
            ImportProgress.Visibility = Visibility.Collapsed;
            ImportStatusText.Text = count > 0 ? Loc.Imported + count : Loc.Cancelled;
            UpdateUI();
        }

        private void UpdateUI()
        {
            VaultPathText.Text = App.Storage.VaultPath;
            VaultStatsText.Text = string.Format(Loc.NotesFmt, App.Storage.AllNotes.Count, App.Storage.AllNotes.Sum(n => n.OutgoingLinks.Count));
            ServerBox.Text = App.Sync.ServerUrl;
            LoginBox.Text = App.Sync.Login;
            SyncStatusText.Text = App.Sync.IsConfigured ? Loc.Configured : Loc.NotConfigured;
        }

        private void ImportFiles_Click(object s, RoutedEventArgs e)
        {
            ImportStatusText.Text = Loc.Importing;
            ImportProgress.Visibility = Visibility.Visible;
            App.Storage.LaunchFilePicker();
        }

        private void ImportFolder_Click(object s, RoutedEventArgs e)
        {
            ImportStatusText.Text = Loc.Importing;
            ImportProgress.Visibility = Visibility.Visible;
            App.Storage.LaunchFolderPicker();
        }

        private void PresetYa_Click(object s, RoutedEventArgs e) { ServerBox.Text = "https://webdav.yandex.ru"; }
        private void PresetMail_Click(object s, RoutedEventArgs e) { ServerBox.Text = "https://webdav.cloud.mail.ru"; }

        private async void SaveTest_Click(object s, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(ServerBox.Text) || string.IsNullOrWhiteSpace(LoginBox.Text) || string.IsNullOrWhiteSpace(PasswordBox.Password))
            { SyncStatusText.Text = Loc.FillAllFields; return; }
            App.Sync.Configure(ServerBox.Text, LoginBox.Text, PasswordBox.Password);
            SyncStatusText.Text = Loc.Testing;
            await App.Sync.TestAsync();
            SyncStatusText.Text = App.Sync.StatusMessage;
        }

        private async void Upload_Click(object s, RoutedEventArgs e)
        {
            if (!App.Sync.IsConfigured) { SyncStatusText.Text = Loc.ConfigureFirst; return; }
            SyncStatusText.Text = Loc.Uploading;
            var v = await Windows.Storage.ApplicationData.Current.LocalFolder.GetFolderAsync("Vault");
            await App.Sync.UploadAsync(v);
            SyncStatusText.Text = App.Sync.StatusMessage;
        }

        private async void Download_Click(object s, RoutedEventArgs e)
        {
            if (!App.Sync.IsConfigured) { SyncStatusText.Text = Loc.ConfigureFirst; return; }
            SyncStatusText.Text = Loc.Downloading;
            var v = await Windows.Storage.ApplicationData.Current.LocalFolder.GetFolderAsync("Vault");
            await App.Sync.DownloadAsync(v);
            await App.Storage.LoadAllNotesAsync();
            SyncStatusText.Text = App.Sync.StatusMessage;
            UpdateUI();
        }

        private void Logout_Click(object s, RoutedEventArgs e) { App.Sync.Logout(); ServerBox.Text = ""; LoginBox.Text = ""; PasswordBox.Password = ""; UpdateUI(); }

        private async void TestNotes_Click(object s, RoutedEventArgs e)
        {
            var n1 = await App.Storage.CreateNoteAsync("Welcome");
            n1.Content = "# Welcome to Omnarium\n\nYour local **Markdown** knowledge base.\n\n- Create notes in Markdown\n- Link them via [[Wiki Links]]\n- View the [[Knowledge Graph]]\n\nTry linking to [[Project Ideas]].\n\n#start #guide";
            await App.Storage.SaveNoteAsync(n1);
            var n2 = await App.Storage.CreateNoteAsync("Wiki Links");
            n2.Content = "# Wiki Links\n\n`[[Note Name]]` - simple link\n`[[Note|Display]]` - aliased\n\nBack to [[Welcome]] or see [[Knowledge Graph]].\n\n#syntax";
            await App.Storage.SaveNoteAsync(n2);
            var n3 = await App.Storage.CreateNoteAsync("Knowledge Graph");
            n3.Content = "# Knowledge Graph\n\nShows all notes and connections.\n\nDrag nodes, pinch to zoom, pan around.\n\nLinked: [[Wiki Links]], [[Welcome]]\n\n#graph";
            await App.Storage.SaveNoteAsync(n3);
            var n4 = await App.Storage.CreateNoteAsync("Project Ideas");
            n4.Content = "# Project Ideas\n\n- [ ] Improve [[Knowledge Graph]]\n- [ ] PDF export\n- [x] Dark theme\n\nSee: [[Welcome]]\n\n#projects";
            await App.Storage.SaveNoteAsync(n4);
            await App.Storage.LoadAllNotesAsync();
            UpdateUI();
        }

        private void Back_Click(object s, RoutedEventArgs e) { if (Frame.CanGoBack) Frame.GoBack(); }
    }
}

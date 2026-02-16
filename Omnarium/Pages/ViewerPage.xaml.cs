using System;
using Windows.UI.Popups;
using Windows.UI.StartScreen;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using Omnarium.Models;
using Omnarium.Services;

namespace Omnarium.Pages
{
    public sealed partial class ViewerPage : Page
    {
        private Note _note;

        public ViewerPage() { this.InitializeComponent(); }

        protected override async void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            BacklinksLabel.Text = Loc.Backlinks;
            await App.EnsureInitializedAsync();
            var id = e.Parameter as string;
            if (id != null) LoadNote(id);
        }

        private void LoadNote(string id)
        {
            _note = App.Storage.GetNoteById(id);
            if (_note == null) return;
            TitleDisplay.Text = _note.Title;
            var html = MarkdownParser.ToHtml(_note.Content, App.Storage.GetAllNoteIds(), _note.FolderPath ?? "");
            ContentWebView.NavigateToString(html);
            if (_note.IncomingLinks.Count > 0) { BacklinksPanel.Visibility = Visibility.Visible; BacklinksList.ItemsSource = _note.IncomingLinks; }
            else BacklinksPanel.Visibility = Visibility.Collapsed;
        }

        private async void WebView_ScriptNotify(object sender, NotifyEventArgs e)
        {
            string v = e.Value;
            if (v.StartsWith("note:"))
            {
                string tid = v.Substring(5);
                var tgt = App.Storage.GetNoteById(tid);
                if (tgt != null) LoadNote(tgt.Id);
                else
                {
                    var dlg = new MessageDialog(string.Format(Loc.CreateNote, tid));
                    dlg.Commands.Add(new UICommand(Loc.Create, async cmd => { var n = await App.Storage.CreateNoteAsync(tid); Frame.Navigate(typeof(EditorPage), n.Id); }));
                    dlg.Commands.Add(new UICommand(Loc.Cancel));
                    await dlg.ShowAsync();
                }
            }
            else if (v.StartsWith("url:")) { try { await Windows.System.Launcher.LaunchUriAsync(new Uri(v.Substring(4))); } catch { } }
        }

        private void Edit_Click(object s, RoutedEventArgs e) { if (_note != null) Frame.Navigate(typeof(EditorPage), _note.Id); }
        private async void Pin_Click(object s, RoutedEventArgs e) { if (_note != null) { _note.IsPinned = !_note.IsPinned; await App.Storage.SaveNoteAsync(_note); } }

        private async void PinToStart_Click(object s, RoutedEventArgs e)
        {
            if (_note == null) return;
            string tileId = "omnote" + Math.Abs(_note.Id.GetHashCode()).ToString();
            if (SecondaryTile.Exists(tileId)) return;

            var tile = new SecondaryTile(
                tileId,
                _note.Title,
                _note.Id,
                new Uri("ms-appx:///Assets/Logo.scale-240.png"),
                TileSize.Wide310x150);
            tile.VisualElements.ShowNameOnSquare150x150Logo = true;
            tile.VisualElements.ShowNameOnWide310x150Logo = true;
            tile.VisualElements.Wide310x150Logo = new Uri("ms-appx:///Assets/WideLogo.scale-240.png");

            bool created = await tile.RequestCreateAsync();
            if (created)
            {
                try
                {
                    var updater = Windows.UI.Notifications.TileUpdateManager.CreateTileUpdaterForSecondaryTile(tileId);
                    var xml = Windows.UI.Notifications.TileUpdateManager.GetTemplateContent(Windows.UI.Notifications.TileTemplateType.TileWide310x150Text09);
                    var textNodes = xml.GetElementsByTagName("text");
                    textNodes[0].InnerText = _note.Title;
                    string preview = (_note.Content ?? "").Replace("#", "").Replace("*", "").Replace("[", "").Replace("]", "").Trim();
                    if (preview.Length > 180) preview = preview.Substring(0, 180);
                    textNodes[1].InnerText = preview;
                    updater.Update(new Windows.UI.Notifications.TileNotification(xml));
                }
                catch { }
            }
        }

        private async void Delete_Click(object s, RoutedEventArgs e)
        {
            if (_note == null) return;
            var dlg = new MessageDialog(string.Format(Loc.DeleteNote, _note.Title));
            dlg.Commands.Add(new UICommand(Loc.Delete, async cmd => { await App.Storage.DeleteNoteAsync(_note); if (Frame.CanGoBack) Frame.GoBack(); }));
            dlg.Commands.Add(new UICommand(Loc.Cancel));
            await dlg.ShowAsync();
        }

        private void Backlink_Click(object s, RoutedEventArgs e) { var b = s as Button; if (b != null) { var id = b.Content as string; if (id != null) LoadNote(id); } }
        private void Back_Click(object s, RoutedEventArgs e) { if (Frame.CanGoBack) Frame.GoBack(); }
    }
}

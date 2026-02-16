using System;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.UI.Xaml.Navigation;
using Omnarium.Models;

namespace Omnarium.Pages
{
    public sealed partial class EditorPage : Page
    {
        private Note _note;
        private bool _dirty;

        public EditorPage() { this.InitializeComponent(); }

        protected override void OnNavigatedTo(NavigationEventArgs e)
        {
            base.OnNavigatedTo(e);
            var id = e.Parameter as string;
            if (id != null)
            {
                _note = App.Storage.GetNoteById(id);
                if (_note != null) { TitleDisplay.Text = _note.Title; EditorBox.Text = _note.Content ?? ""; }
            }
            EditorBox.TextChanged += (s, a) => { _dirty = true; };
        }

        protected override async void OnNavigatedFrom(NavigationEventArgs e)
        {
            base.OnNavigatedFrom(e);
            if (_dirty && _note != null) await DoSave();
        }

        private async System.Threading.Tasks.Task DoSave()
        {
            if (_note == null) return;
            _note.Content = EditorBox.Text;
            foreach (var line in _note.Content.Split('\n'))
            {
                var tr = line.Trim();
                if (tr.StartsWith("# ")) { _note.Title = tr.Substring(2).Trim(); TitleDisplay.Text = _note.Title; break; }
            }
            await App.Storage.SaveNoteAsync(_note);
            _dirty = false;
        }

        private async void Save_Click(object s, RoutedEventArgs e) { await DoSave(); }

        private async void Back_Click(object s, RoutedEventArgs e)
        {
            if (_dirty) await DoSave();
            if (Frame.CanGoBack) Frame.GoBack();
        }

        private void Preview_Click(object s, RoutedEventArgs e)
        {
            if (_note != null) { _note.Content = EditorBox.Text; Frame.Navigate(typeof(ViewerPage), _note.Id); }
        }

        private void Ins(object s, RoutedEventArgs e)
        {
            var b = s as Button; if (b == null || b.Tag == null) return;
            string t = b.Tag.ToString(); int p = EditorBox.SelectionStart;
            EditorBox.Text = (EditorBox.Text ?? "").Insert(p, t);
            EditorBox.SelectionStart = p + t.Length;
            EditorBox.Focus(FocusState.Programmatic); _dirty = true;
        }

        private void Wrap(object s, RoutedEventArgs e)
        {
            var b = s as Button; if (b == null || b.Tag == null) return;
            string w = b.Tag.ToString(); string txt = EditorBox.Text ?? "";
            int st = EditorBox.SelectionStart; int ln = EditorBox.SelectionLength;
            if (ln > 0)
            {
                string sel = txt.Substring(st, ln);
                EditorBox.Text = txt.Remove(st, ln).Insert(st, w + sel + w);
                EditorBox.SelectionStart = st + w.Length; EditorBox.SelectionLength = ln;
            }
            else
            {
                EditorBox.Text = txt.Insert(st, w + "text" + w);
                EditorBox.SelectionStart = st + w.Length; EditorBox.SelectionLength = 4;
            }
            EditorBox.Focus(FocusState.Programmatic); _dirty = true;
        }

        private void InsLink(object s, RoutedEventArgs e)
        {
            string txt = EditorBox.Text ?? ""; int st = EditorBox.SelectionStart; int ln = EditorBox.SelectionLength;
            if (ln > 0)
            {
                string sel = txt.Substring(st, ln);
                EditorBox.Text = txt.Remove(st, ln).Insert(st, "[[" + sel + "]]");
                EditorBox.SelectionStart = st + 2 + sel.Length + 2;
            }
            else
            {
                EditorBox.Text = txt.Insert(st, "[[]]");
                EditorBox.SelectionStart = st + 2;
            }
            EditorBox.Focus(FocusState.Programmatic); _dirty = true;
        }
    }
}

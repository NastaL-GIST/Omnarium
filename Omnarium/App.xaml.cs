using System;
using System.Collections.Generic;
using Windows.ApplicationModel;
using Windows.ApplicationModel.Activation;
using Windows.Phone.UI.Input;
using Windows.Storage;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Omnarium.Services;

namespace Omnarium
{
    public sealed partial class App : Application
    {
        public static StorageService Storage { get; private set; }
        public static SyncService Sync { get; private set; }
        public static bool IsInitialized { get; private set; }

        public App()
        {
            this.InitializeComponent();
            this.Suspending += OnSuspending;
            HardwareButtons.BackPressed += OnBackPressed;
            Storage = new StorageService();
            Sync = new SyncService();
        }

        private void OnBackPressed(object sender, BackPressedEventArgs e)
        {
            var frame = Window.Current.Content as Frame;
            if (frame != null && frame.CanGoBack)
            {
                e.Handled = true;
                frame.GoBack();
            }
        }

        protected override void OnLaunched(LaunchActivatedEventArgs e)
        {
            Frame rootFrame = Window.Current.Content as Frame;
            if (rootFrame == null)
            {
                rootFrame = new Frame();
                rootFrame.CacheSize = 3;
                Window.Current.Content = rootFrame;
            }
            if (rootFrame.Content == null)
            {
                if (!string.IsNullOrEmpty(e.Arguments))
                    rootFrame.Navigate(typeof(Omnarium.Pages.ViewerPage), e.Arguments);
                else
                    rootFrame.Navigate(typeof(Omnarium.Pages.MainPage));
            }
            Window.Current.Activate();
        }

        protected override void OnActivated(IActivatedEventArgs args)
        {
            base.OnActivated(args);
            var frame = Window.Current.Content as Frame;
            if (frame == null) { frame = new Frame(); Window.Current.Content = frame; }
            if (frame.Content == null) frame.Navigate(typeof(Omnarium.Pages.MainPage));

            if (args.Kind == ActivationKind.PickFileContinuation)
            {
                var fa = args as FileOpenPickerContinuationEventArgs;
                if (fa != null && fa.Files != null && fa.Files.Count > 0)
                    HandleFiles(fa.Files);
            }
            else if (args.Kind == ActivationKind.PickFolderContinuation)
            {
                var fa = args as FolderPickerContinuationEventArgs;
                if (fa != null && fa.Folder != null)
                    HandleFolder(fa.Folder);
            }
            Window.Current.Activate();
        }

        private async void HandleFiles(IReadOnlyList<StorageFile> files)
        {
            await EnsureInitializedAsync();
            int c = await Storage.ImportFromPickedFiles(files);
            var h = GetHandler(); if (h != null) h.OnImportComplete(c);
        }

        private async void HandleFolder(StorageFolder folder)
        {
            await EnsureInitializedAsync();
            int c = await Storage.ImportFromPickedFolder(folder);
            var h = GetHandler(); if (h != null) h.OnImportComplete(c);
        }

        private Pages.IImportHandler GetHandler()
        {
            var f = Window.Current.Content as Frame;
            return f != null ? f.Content as Pages.IImportHandler : null;
        }

        public static async System.Threading.Tasks.Task EnsureInitializedAsync()
        {
            if (!IsInitialized) { await Storage.InitializeAsync(); IsInitialized = true; }
        }

        private void OnSuspending(object s, SuspendingEventArgs e) { e.SuspendingOperation.GetDeferral().Complete(); }
    }
}

using System.Linq;
using Windows.Storage;

namespace Omnarium.Services
{
    public static class Loc
    {
        private static bool _ru;
        private const string LANG_KEY = "app_lang";

        static Loc()
        {
            var s = ApplicationData.Current.LocalSettings;
            object v;
            if (s.Values.TryGetValue(LANG_KEY, out v) && v is string)
                _ru = (string)v == "ru";
            else
            {
                try { var l = Windows.Globalization.ApplicationLanguages.Languages.FirstOrDefault() ?? ""; _ru = l.StartsWith("ru"); }
                catch { _ru = false; }
            }
        }

        public static bool IsRu { get { return _ru; } }

        public static void SetLang(bool ru)
        {
            _ru = ru;
            ApplicationData.Current.LocalSettings.Values[LANG_KEY] = ru ? "ru" : "en";
        }

        public static string Search { get { return _ru ? "поиск..." : "search..."; } }
        public static string Settings { get { return _ru ? "настройки" : "settings"; } }
        public static string Graph { get { return _ru ? "граф" : "graph"; } }
        public static string Vault { get { return _ru ? "ХРАНИЛИЩЕ" : "VAULT"; } }
        public static string Import { get { return _ru ? "ИМПОРТ" : "IMPORT"; } }
        public static string Sync { get { return _ru ? "СИНХРОНИЗАЦИЯ" : "SYNC"; } }
        public static string ImportFiles { get { return _ru ? "импорт файлов" : "import files"; } }
        public static string ImportFolder { get { return _ru ? "импорт папки" : "import folder"; } }
        public static string SaveAndTest { get { return _ru ? "сохранить и проверить" : "save & test"; } }
        public static string Upload { get { return _ru ? "выгрузить" : "upload"; } }
        public static string Download { get { return _ru ? "скачать" : "download"; } }
        public static string ClearSettings { get { return _ru ? "очистить настройки" : "clear settings"; } }
        public static string CreateTestNotes { get { return _ru ? "тестовые заметки" : "test notes"; } }
        public static string Server { get { return _ru ? "сервер" : "server"; } }
        public static string Login { get { return _ru ? "логин" : "login"; } }
        public static string AppPassword { get { return _ru ? "пароль приложения" : "app password"; } }
        public static string ConfigureFirst { get { return _ru ? "сначала настройте" : "configure first"; } }
        public static string FillAllFields { get { return _ru ? "заполните все поля" : "fill all fields"; } }
        public static string Configured { get { return _ru ? "настроено" : "configured"; } }
        public static string NotConfigured { get { return _ru ? "не настроено" : "not configured"; } }
        public static string Testing { get { return _ru ? "проверка..." : "testing..."; } }
        public static string Uploading { get { return _ru ? "загрузка..." : "uploading..."; } }
        public static string Downloading { get { return _ru ? "скачивание..." : "downloading..."; } }
        public static string Imported { get { return _ru ? "импортировано: " : "imported: "; } }
        public static string Cancelled { get { return _ru ? "отменено" : "cancelled"; } }
        public static string Delete { get { return _ru ? "Удалить" : "Delete"; } }
        public static string Cancel { get { return _ru ? "Отмена" : "Cancel"; } }
        public static string Create { get { return _ru ? "Создать" : "Create"; } }
        public static string Rename { get { return _ru ? "Переименовать" : "Rename"; } }
        public static string Move { get { return _ru ? "Переместить в..." : "Move to..."; } }
        public static string CopyTo { get { return _ru ? "Копировать в..." : "Copy to..."; } }
        public static string DeleteNote { get { return _ru ? "Удалить \"{0}\"?" : "Delete \"{0}\"?"; } }
        public static string CreateNote { get { return _ru ? "Создать \"{0}\"?" : "Create \"{0}\"?"; } }
        public static string Backlinks { get { return _ru ? "ОБРАТНЫЕ ССЫЛКИ" : "BACKLINKS"; } }
        public static string AllFolders { get { return _ru ? "все" : "all"; } }
        public static string NotesFmt { get { return _ru ? "{0} заметок, {1} связей" : "{0} notes, {1} links"; } }
        public static string Now { get { return _ru ? "сейчас" : "now"; } }
        public static string MinAgo { get { return _ru ? " мин" : " min"; } }
        public static string HoursAgo { get { return _ru ? " ч" : " h"; } }
        public static string DaysAgo { get { return _ru ? " дн" : " d"; } }
        public static string LocalKnowledgeBase { get { return _ru ? "локальная база знаний" : "local knowledge base"; } }
        public static string Loading { get { return _ru ? "загрузка..." : "loading..."; } }
        public static string Importing { get { return _ru ? "импорт..." : "importing..."; } }
        public static string Language { get { return _ru ? "ЯЗЫК" : "LANGUAGE"; } }
        public static string SelectAll { get { return _ru ? "выбрать все" : "select all"; } }
        public static string DeleteSelected { get { return _ru ? "удалить" : "delete"; } }
        public static string MoveSelected { get { return _ru ? "переместить" : "move"; } }
        public static string Selected { get { return _ru ? "выбрано: " : "selected: "; } }
        public static string NewFolder { get { return _ru ? "Новая папка" : "New folder"; } }
        public static string FolderName { get { return _ru ? "Имя папки:" : "Folder name:"; } }
        public static string DeleteFolder { get { return _ru ? "Удалить папку \"{0}\" и все заметки?" : "Delete folder \"{0}\" and all notes?"; } }
        public static string RenameFolder { get { return _ru ? "Новое имя:" : "New name:"; } }
    }
}

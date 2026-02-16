using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Windows.Storage;

namespace Omnarium.Services
{
    public class SyncService
    {
        private HttpClient _http;
        private string _serverUrl;
        private string _login;
        private string _password;
        private const string FOLDER = "Omnarium";

        public bool IsConfigured { get { return !string.IsNullOrEmpty(_serverUrl) && !string.IsNullOrEmpty(_login) && !string.IsNullOrEmpty(_password); } }
        public string StatusMessage { get; private set; }
        public string ServerUrl { get { return _serverUrl ?? ""; } }
        public string Login { get { return _login ?? ""; } }

        public SyncService()
        {
            _http = new HttpClient();
            _http.Timeout = TimeSpan.FromSeconds(30);
            Load();
        }

        public void Configure(string server, string login, string pwd)
        {
            _serverUrl = server.TrimEnd('/'); _login = login; _password = pwd;
            SetAuth(); Save(); StatusMessage = "Saved";
        }

        public async Task<bool> TestAsync()
        {
            if (!IsConfigured) { StatusMessage = "Not configured"; return false; }
            try
            {
                SetAuth();
                var rq = new HttpRequestMessage(new HttpMethod("PROPFIND"), _serverUrl + "/");
                rq.Headers.Add("Depth", "0");
                rq.Content = new StringContent("<?xml version=\"1.0\"?><propfind xmlns=\"DAV:\"><prop><resourcetype/></prop></propfind>", Encoding.UTF8, "application/xml");
                var rs = await _http.SendAsync(rq);
                if (rs.StatusCode == HttpStatusCode.Unauthorized) { StatusMessage = "Auth failed"; return false; }
                if ((int)rs.StatusCode == 207 || rs.IsSuccessStatusCode) { StatusMessage = "OK"; return true; }
                StatusMessage = "Error " + (int)rs.StatusCode; return false;
            }
            catch (Exception ex) { StatusMessage = ex.Message; return false; }
        }

        public void Logout() { _serverUrl = _login = _password = null; Save(); StatusMessage = "Cleared"; }

        public async Task<bool> UploadAsync(StorageFolder vault)
        {
            if (!IsConfigured) { StatusMessage = "Not configured"; return false; }
            try
            {
                SetAuth(); StatusMessage = "Uploading...";
                await Mkcol(FOLDER);
                int ok = 0;
                foreach (var f in await vault.GetFilesAsync())
                {
                    if (!f.Name.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) continue;
                    var data = await FileIO.ReadTextAsync(f);
                    var ct = new ByteArrayContent(Encoding.UTF8.GetBytes(data));
                    ct.Headers.ContentType = new MediaTypeHeaderValue("text/markdown");
                    var r = await _http.PutAsync(_serverUrl + "/" + FOLDER + "/" + Uri.EscapeDataString(f.Name), ct);
                    if (r.IsSuccessStatusCode || (int)r.StatusCode == 201 || (int)r.StatusCode == 204) ok++;
                }
                StatusMessage = "Uploaded: " + ok; return true;
            }
            catch (Exception ex) { StatusMessage = ex.Message; return false; }
        }

        public async Task<bool> DownloadAsync(StorageFolder vault)
        {
            if (!IsConfigured) { StatusMessage = "Not configured"; return false; }
            try
            {
                SetAuth(); StatusMessage = "Downloading...";
                var names = await ListFiles(FOLDER);
                if (names.Count == 0) { StatusMessage = "Empty"; return false; }
                int ok = 0;
                foreach (var nm in names)
                {
                    if (!nm.EndsWith(".md", StringComparison.OrdinalIgnoreCase)) continue;
                    var r = await _http.GetAsync(_serverUrl + "/" + FOLDER + "/" + Uri.EscapeDataString(nm));
                    if (!r.IsSuccessStatusCode) continue;
                    var bytes = await r.Content.ReadAsByteArrayAsync();
                    var f = await vault.CreateFileAsync(nm, CreationCollisionOption.ReplaceExisting);
                    await FileIO.WriteTextAsync(f, Encoding.UTF8.GetString(bytes, 0, bytes.Length));
                    ok++;
                }
                StatusMessage = "Downloaded: " + ok; return true;
            }
            catch (Exception ex) { StatusMessage = ex.Message; return false; }
        }

        private async Task Mkcol(string name)
        { try { await _http.SendAsync(new HttpRequestMessage(new HttpMethod("MKCOL"), _serverUrl + "/" + name + "/")); } catch { } }

        private async Task<List<string>> ListFiles(string name)
        {
            var res = new List<string>();
            try
            {
                var rq = new HttpRequestMessage(new HttpMethod("PROPFIND"), _serverUrl + "/" + name + "/");
                rq.Headers.Add("Depth", "1");
                rq.Content = new StringContent("<?xml version=\"1.0\"?><propfind xmlns=\"DAV:\"><prop><displayname/></prop></propfind>", Encoding.UTF8, "application/xml");
                var rs = await _http.SendAsync(rq);
                if ((int)rs.StatusCode != 207) return res;
                var xml = await rs.Content.ReadAsStringAsync();
                foreach (Match m in Regex.Matches(xml, @"<[dD]:href[^>]*>([^<]+)</[dD]:href>", RegexOptions.IgnoreCase))
                {
                    var href = Uri.UnescapeDataString(m.Groups[1].Value);
                    if (href.TrimEnd('/').EndsWith(name, StringComparison.OrdinalIgnoreCase)) continue;
                    var fn = href; int sl = fn.TrimEnd('/').LastIndexOf('/');
                    if (sl >= 0) fn = fn.Substring(sl + 1).TrimEnd('/');
                    if (!string.IsNullOrEmpty(fn) && fn.Contains(".")) res.Add(fn);
                }
            }
            catch { }
            return res;
        }

        private void SetAuth()
        {
            if (!string.IsNullOrEmpty(_login) && !string.IsNullOrEmpty(_password))
                _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Basic",
                    Convert.ToBase64String(Encoding.UTF8.GetBytes(_login + ":" + _password)));
        }

        private void Save()
        {
            var s = ApplicationData.Current.LocalSettings;
            s.Values["sv"] = _serverUrl ?? ""; s.Values["sl"] = _login ?? ""; s.Values["sp"] = _password ?? "";
        }

        private void Load()
        {
            var s = ApplicationData.Current.LocalSettings; object v;
            if (s.Values.TryGetValue("sv", out v)) _serverUrl = v as string;
            if (s.Values.TryGetValue("sl", out v)) _login = v as string;
            if (s.Values.TryGetValue("sp", out v)) _password = v as string;
            if (IsConfigured) SetAuth();
        }
    }
}

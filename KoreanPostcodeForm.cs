using System.Text.Json;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace AuraComNext;

/// <summary>다음(카카오) 우편번호 검색 — 한국 주소 자동 입력.</summary>
public sealed class KoreanPostcodeForm : Form
{
    private readonly WebView2 _web = new() { Dock = DockStyle.Fill };

    public string ZoneCode { get; private set; } = "";
    public string RoadAddress { get; private set; } = "";
    public string JibunAddress { get; private set; } = "";

    public KoreanPostcodeForm()
    {
        Text = AppUiLanguage.T("우편번호 검색", "Postal code search");
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.Sizable;
        MinimizeBox = false;
        Size = new Size(520, 620);
        MinimumSize = new Size(420, 480);
        Controls.Add(_web);
        Shown += async (_, _) => await InitAsync();
    }

    private async Task InitAsync()
    {
        try
        {
            var userData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "AURIC", "WebView2");
            Directory.CreateDirectory(userData);
            var env = await CoreWebView2Environment.CreateAsync(null, userData);
            await _web.EnsureCoreWebView2Async(env);
            _web.CoreWebView2.Settings.AreDefaultContextMenusEnabled = false;
            _web.CoreWebView2.WebMessageReceived += OnWebMessage;
            _web.NavigateToString(BuildHtml());
        }
        catch (Exception ex)
        {
            MessageBox.Show(this,
                AppUiLanguage.T(
                    "우편번호 검색을 열 수 없습니다.\r\nWebView2 런타임이 필요할 수 있습니다.\r\n\r\n",
                    "Unable to open postal search.\r\nWebView2 Runtime may be required.\r\n\r\n")
                + ex.Message,
                Text, MessageBoxButtons.OK, MessageBoxIcon.Warning);
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }

    private void OnWebMessage(object? sender, CoreWebView2WebMessageReceivedEventArgs e)
    {
        try
        {
            var json = e.WebMessageAsJson;
            if (string.IsNullOrWhiteSpace(json)) return;
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;
            ZoneCode = root.TryGetProperty("zonecode", out var z) ? z.GetString() ?? "" : "";
            RoadAddress = root.TryGetProperty("roadAddress", out var r) ? r.GetString() ?? "" : "";
            JibunAddress = root.TryGetProperty("jibunAddress", out var j) ? j.GetString() ?? "" : "";
            if (string.IsNullOrWhiteSpace(RoadAddress))
                RoadAddress = JibunAddress;
            BeginInvoke(new Action(() =>
            {
                DialogResult = DialogResult.OK;
                Close();
            }));
        }
        catch { }
    }

    private static string BuildHtml() => """
        <!DOCTYPE html>
        <html>
        <head>
          <meta charset="utf-8"/>
          <style>
            html, body { margin:0; padding:0; width:100%; height:100%; overflow:hidden; }
            #wrap { width:100%; height:100%; }
          </style>
          <script src="https://t1.daumcdn.net/mapjsapi/bundle/postcode/prod/postcode.v2.js"></script>
        </head>
        <body>
          <div id="wrap"></div>
          <script>
            function send(data) {
              var payload = {
                zonecode: data.zonecode || '',
                roadAddress: data.roadAddress || '',
                jibunAddress: data.jibunAddress || ''
              };
              if (window.chrome && window.chrome.webview)
                window.chrome.webview.postMessage(payload);
            }
            new daum.Postcode({
              oncomplete: function(data) { send(data); },
              width: '100%',
              height: '100%'
            }).embed(document.getElementById('wrap'));
          </script>
        </body>
        </html>
        """;
}

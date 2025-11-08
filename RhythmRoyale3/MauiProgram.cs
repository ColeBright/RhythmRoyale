using Microsoft.Extensions.Logging;
using RhythmRoyale3.Services;
using RhythmRoyale3.ViewModels;
using System.Text.Json;

namespace RhythmRoyale3
{
    public static class MauiProgram
    {
        public static MauiApp CreateMauiApp()
        {
            var builder = MauiApp.CreateBuilder();
            builder
                .UseMauiApp<App>()
                .ConfigureFonts(fonts =>
                {
                    fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                    fonts.AddFont("Headstone DEMO.ttf", "Headstone");
                });

            builder.Services.AddMauiBlazorWebView();

            // Register services
            builder.Services.AddSingleton<ILocationService, MauiLocationService>();
            builder.Services.AddSingleton<IGeocodingService, HttpGeocodingService>();

            var endpoint = new Uri("https://localhost:7113/api/ZipEmbed");

            var defaultEmbed = @"
<iframe width=""100%"" height=""300"" scrolling=""no"" frameborder=""no"" allow=""autoplay""
src=""https://w.soundcloud.com/player/?url=https%3A//api.soundcloud.com/tracks/1461392287&color=%23ff5500&auto_play=false&hide_related=false&show_comments=true&show_user=true&show_reposts=false&show_teaser=true&visual=true""></iframe>
<div style=""font-size:10px;color:#cccccc;line-break:anywhere;word-break:normal;overflow:hidden;white-space:nowrap;text-overflow:ellipsis;font-family:Interstate,Lucida Grande,Lucida Sans Unicode,Lucida Sans,Garuda,Verdana,Tahoma,sans-serif;font-weight:100;"">
<a href=""https://soundcloud.com/cole-bright-575702871"" title=""Cole Bright"" target=""_blank"" style=""color:#cccccc;text-decoration:none;"">Cole Bright</a> ·
<a href=""https://soundcloud.com/cole-bright-575702871/decolonized"" title=""Decolonize(featuring Zxyvixs)"" target=""_blank"" style=""color:#cccccc;text-decoration:none;"">Decolonize(featuring Zxyvixs)</a>
</div>";

            // Register HttpClient for the call (short-lived use only)
            builder.Services.AddHttpClient("seedClient", client =>
            {
                client.BaseAddress = new Uri(endpoint.GetLeftPart(UriPartial.Authority));
                client.Timeout = TimeSpan.FromSeconds(8);
            });

            builder.Services.AddSingleton<IZipCodeLookupService>(sp =>
            {
                // Example: exact ZIP and 3-digit prefix fallback
//                var embed60625 = @"
//<iframe width=""100%"" height=""300"" scrolling=""no"" frameborder=""no"" allow=""autoplay""
//src=""https://w.soundcloud.com/player/?url=https%3A//api.soundcloud.com/tracks/1461392287&color=%23ff5500&auto_play=false&hide_related=false&show_comments=true&show_user=true&show_reposts=false&show_teaser=true&visual=true""></iframe>
//<div style=""font-size:10px;color:#cccccc;line-break:anywhere;word-break:normal;overflow:hidden;white-space:nowrap;text-overflow:ellipsis;font-family:Interstate,Lucida Grande,Lucida Sans Unicode,Lucida Sans,Garuda,Verdana,Tahoma,sans-serif;font-weight:100;"">
//<a href=""https://soundcloud.com/cole-bright-575702871"" title=""Cole Bright"" target=""_blank"" style=""color:#cccccc;text-decoration:none;"">Cole Bright</a> ·
//<a href=""https://soundcloud.com/cole-bright-575702871/decolonized"" title=""Decolonize(featuring Zxyvixs)"" target=""_blank"" style=""color:#cccccc;text-decoration:none;"">Decolonize(featuring Zxyvixs)</a>
//</div>";

//                var embed60106 = @"
//<iframe width=""100%"" height=""300"" scrolling=""no"" frameborder=""no"" allow=""autoplay""
//src=""https://w.soundcloud.com/player/?url=https%3A//api.soundcloud.com/tracks/soundcloud%253Atracks%253A1255857928&color=%23ff5500&auto_play=false&hide_related=false&show_comments=true&show_user=true&show_reposts=false&show_teaser=true&visual=true""></iframe>
//<div style=""font-size: 10px; color: #cccccc;line-break: anywhere;word-break: normal;overflow: hidden;white-space: nowrap;text-overflow: ellipsis; font-family: Interstate,Lucida Grande,Lucida Sans Unicode,Lucida Sans,Garuda,Verdana,Tahoma,sans-serif;font-weight: 100;"">
//<a href=""https://soundcloud.com/rick-astley-official"" title=""Rick Astley"" target=""_blank"" style=""color: #cccccc; text-decoration: none;"">Rick Astley</a> · 
//<a href=""https://soundcloud.com/rick-astley-official/never-gonna-give-you-up-2022"" title=""Never Gonna Give You Up (2022 Remaster)"" target=""_blank"" style=""color: #cccccc; text-decoration: none;"">Never Gonna Give You Up (2022 Remaster)</a>
//</div>";

                var httpFactory = sp.GetRequiredService<IHttpClientFactory>();
                var client = httpFactory.CreateClient("seedClient");

                Dictionary<string, string> seed = null!;

                try
                {
                    var json = client.GetStringAsync(endpoint.PathAndQuery).GetAwaiter().GetResult();

                    var options = new JsonSerializerOptions{
                        PropertyNameCaseInsensitive = true
                    };

                    var list = JsonSerializer.Deserialize<List<ZipEmbedDto>>(json, options) ?? new List<ZipEmbedDto>();

                    seed = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    foreach (var entry in list)
                    {
                        var zip = NormalizeZip(entry.ZipCode);
                        if (string.IsNullOrEmpty(zip)) continue;

                        var html = string.IsNullOrEmpty(entry.EmbedUrl) ? defaultEmbed : entry.EmbedUrl!;

                        seed[zip] = html;
                    }
                }
                catch(Exception ex)
                {
                    seed = new Dictionary<string, string>
                    {
                        //["60625"] = defaultEmbed,  // exact ZIP
                        ["60106"] = defaultEmbed,
                        ["606"] = defaultEmbed,  // fallback for 606xx if you want
                    };
                }

                //var seed = new Dictionary<string, string>
                //{
                //    ["60625"] = embed60625,  // exact ZIP
                //    ["60106"] = embed60106,
                //    ["606"] = embed60625,  // fallback for 606xx if you want
                //};

                return new ZipCodeLookupService(seed);
            });
            builder.Services.AddSingleton<IZipChangeMonitor, ZipChangeMonitor>();

            builder.Services.AddTransient<MainPageViewModel>();
            builder.Services.AddTransient<MainPage>();

#if DEBUG
            builder.Services.AddBlazorWebViewDeveloperTools();
    		builder.Logging.AddDebug();
#endif

            return builder.Build();
        }

        private class ZipEmbedDto
        {
            public int Id { get; set; }
            public string? ZipCode { get; set; }
            public string? EmbedUrl { get; set; }
            public DateTime CreatedAt { get; set; }
            public DateTime LastModified { get; set; }
        }

        // Normalize zip to 5-digit string (pad/truncate)
        private static string NormalizeZip(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return string.Empty;
            var s = raw!.Trim();
            if (s.Contains('-')) s = s.Split('-')[0];
            // strip non-digits (if needed)
            s = new string(System.Linq.Enumerable.Where(s, char.IsDigit).ToArray());
            if (s.Length == 0) return string.Empty;
            if (s.Length < 5) s = s.PadLeft(5, '0');
            if (s.Length > 5) s = s.Substring(0, 5);
            return s;
        }
    }
}

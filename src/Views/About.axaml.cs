using System;
using System.Reflection;
using System.Text.RegularExpressions;
using Avalonia.Interactivity;

namespace SourceGit.Views
{
    public partial class About : ChromelessWindow
    {
        public About()
        {
            CloseOnESC = true;
            InitializeComponent();

            var assembly = Assembly.GetExecutingAssembly();
            var version = assembly.GetName().Version;
            var versionTag = version == null ? string.Empty : Models.Version.FormatTag(version);
            var meta = assembly.GetCustomAttributes<AssemblyMetadataAttribute>();
            var foundFriendlyVersion = false;
            foreach (var attr in meta)
            {
                if (attr.Key.Equals("BuildDate", StringComparison.OrdinalIgnoreCase) && DateTime.TryParse(attr.Value, out var date))
                {
                    TxtReleaseDate.Text = string.Format("Release Date: {0}", Models.DateTimeFormat.Format(date, true));
                }
                else if (attr.Key.Equals("FriendlyVersion", StringComparison.OrdinalIgnoreCase) &&
                         REG_FRIENDLY_VERSION().IsMatch(attr.Value) &&
                         (attr.Value == versionTag || attr.Value.StartsWith(versionTag + "-", StringComparison.Ordinal)))
                {
                    foundFriendlyVersion = true;
                    TxtVersion.Text = attr.Value;
                }
            }

            if (!foundFriendlyVersion && version != null)
                TxtVersion.Text = versionTag;

            var copyright = assembly.GetCustomAttribute<AssemblyCopyrightAttribute>();
            if (copyright != null)
                TxtCopyright.Text = copyright.Copyright;
        }

        private void OnVisitReleaseNotes(object _, RoutedEventArgs e)
        {
            var ver = TxtVersion.Text ?? string.Empty;
            var endOfTagIdx = ver.IndexOf('-');
            if (endOfTagIdx > 0)
                ver = ver.Substring(0, endOfTagIdx);

            Native.OS.OpenBrowser($"https://github.com/Garraty/gugit/releases/tag/{ver}");
            e.Handled = true;
        }

        private void OnVisitReleases(object _, RoutedEventArgs e)
        {
            Native.OS.OpenBrowser("https://github.com/Garraty/gugit/releases");
            e.Handled = true;
        }

        private void OnVisitSourceCode(object _, RoutedEventArgs e)
        {
            Native.OS.OpenBrowser("https://github.com/Garraty/gugit");
            e.Handled = true;
        }

        [GeneratedRegex(@"^v\d{4}\.\d{1,2}(?:\.\d{2})?(?:\-\d+\-[0-9a-f]{8})?(?:\-dirty)?$")]
        private static partial Regex REG_FRIENDLY_VERSION();
    }
}

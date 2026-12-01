using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using static PlayMore35.Properties.Resources;

namespace PlayMore35.UI {
    /// <summary>
    /// Centralizes loading and caching of the embedded Scala Sans font across the UI.
    /// </summary>
    public static class AppFonts {
        public const float DefaultSize = 9.75f;

        [DllImport("gdi32.dll")]
        private static extern IntPtr AddFontMemResourceEx(IntPtr pbFont, uint cbFont, IntPtr pdv, [In] ref uint pcFonts);

        // Keep PrivateFontCollection alive for the process lifetime so GDI+ retains the font family.
        private static readonly PrivateFontCollection _fonts = new PrivateFontCollection();
        private static readonly ConcurrentDictionary<(float Size, FontStyle Style), Font> _cache = new();

        public static FontFamily ScalaFamily { get; }
        public static Font Default { get; }

        static AppFonts() {
            IntPtr fontPtr = Marshal.AllocCoTaskMem(Scala_SansRegular_LF.Length);
            try {
                Marshal.Copy(Scala_SansRegular_LF, 0, fontPtr, Scala_SansRegular_LF.Length);
                _fonts.AddMemoryFont(fontPtr, Scala_SansRegular_LF.Length);
                uint installedFontCount = 0;
                AddFontMemResourceEx(fontPtr, (uint)Scala_SansRegular_LF.Length, IntPtr.Zero, ref installedFontCount);
            } finally {
                Marshal.FreeCoTaskMem(fontPtr);
            }

            ScalaFamily = _fonts.Families[0];
            Default = Scala(DefaultSize, FontStyle.Regular);
        }

        public static Font Scala(float size, FontStyle style = FontStyle.Regular) {
            return _cache.GetOrAdd((size, style), key => new Font(ScalaFamily, key.Size, key.Style));
        }
    }
}

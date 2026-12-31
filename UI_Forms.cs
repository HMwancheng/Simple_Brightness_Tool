using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows.Forms;
using SimpleBrightness;
using Microsoft.Win32;

namespace SimpleBrightness
{
    // ================== Theme Mode Enum ==================
    public enum ThemeMode
    {
        Light = 0,
        Dark = 1,
        System = 2
    }

    // ================== Theme Manager (Auto-detect System Theme) ==================
    public static class ThemeManager
    {
        private static ThemeMode _themeMode = ThemeMode.System;
        private static bool _isDarkMode = true;
        
        public static ThemeMode ThemeMode
        {
            get => _themeMode;
            set
            {
                _themeMode = value;
                ApplyThemeMode();
            }
        }
        
        public static bool IsDarkMode 
        { 
            get => _isDarkMode;
            set => _isDarkMode = value;
        }
        
        // Apply theme mode
        private static void ApplyThemeMode()
        {
            switch (_themeMode)
            {
                case ThemeMode.Light:
                    _isDarkMode = false;
                    break;
                case ThemeMode.Dark:
                    _isDarkMode = true;
                    break;
                case ThemeMode.System:
                default:
                    AutoDetectTheme();
                    break;
            }
        }
        
        // Auto-detect system theme from Windows registry
        public static void AutoDetectTheme()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize"))
                {
                    if (key != null)
                    {
                        var value = key.GetValue("AppsUseLightTheme");
                        if (value is int lightTheme)
                        {
                            // AppsUseLightTheme = 0 means dark mode, 1 means light mode
                            _isDarkMode = lightTheme == 0;
                        }
                    }
                }
            }
            catch
            {
                // Default to dark mode if detection fails
                _isDarkMode = true;
            }
        }
        
        // Get system accent color
        public static Color GetSystemAccentColor()
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\DWM"))
                {
                    if (key != null)
                    {
                        var value = key.GetValue("AccentColor");
                        if (value is int accentColor)
                        {
                            // Convert from ABGR to RGB
                            int r = accentColor & 0xFF;
                            int g = (accentColor >> 8) & 0xFF;
                            int b = (accentColor >> 16) & 0xFF;
                            return Color.FromArgb(r, g, b);
                        }
                    }
                }
            }
            catch { }
            // Default accent color
            return Color.FromArgb(0, 120, 212);
        }
        
        // Dark Mode Colors
        public static class Dark
        {
            public static readonly Color Background = Color.FromArgb(32, 32, 32);
            public static readonly Color Surface = Color.FromArgb(45, 45, 45);
            public static readonly Color Text = Color.FromArgb(255, 255, 255);
            public static readonly Color TextSecondary = Color.FromArgb(200, 200, 200);
            public static readonly Color Track = Color.FromArgb(80, 80, 80);
            public static readonly Color Border = Color.FromArgb(60, 60, 60);
            public static readonly Color Thumb = Color.FromArgb(200, 200, 200);
        }
        
        // Light Mode Colors
        public static class Light
        {
            public static readonly Color Background = Color.FromArgb(243, 243, 243);
            public static readonly Color Surface = Color.FromArgb(255, 255, 255);
            public static readonly Color Text = Color.FromArgb(0, 0, 0);
            public static readonly Color TextSecondary = Color.FromArgb(80, 80, 80);
            public static readonly Color Track = Color.FromArgb(200, 200, 200);
            public static readonly Color Border = Color.FromArgb(200, 200, 200);
            public static readonly Color Thumb = Color.FromArgb(100, 100, 100);
        }
        
        public static Color Background => IsDarkMode ? Dark.Background : Light.Background;
        public static Color Surface => IsDarkMode ? Dark.Surface : Light.Surface;
        public static Color Text => IsDarkMode ? Dark.Text : Light.Text;
        public static Color TextSecondary => IsDarkMode ? Dark.TextSecondary : Light.TextSecondary;
        public static Color Accent => GetSystemAccentColor();
        public static Color Track => IsDarkMode ? Dark.Track : Light.Track;
        public static Color Border => IsDarkMode ? Dark.Border : Light.Border;
        public static Color Thumb => IsDarkMode ? Dark.Thumb : Light.Thumb;
    }

    // ================== Windows 11 Style Helper ==================
    public static class Windows11Style
    {
        public static bool IsWindows11() => Environment.OSVersion.Version.Build >= 22000;
        
        public static void ApplyWindowStyle(Form form, bool darkMode = true, bool mica = true)
        {
            if (!IsWindows11()) return;
            
            // Apply corner preference (rounded corners)
            int corner = 2; // DWMWCP_ROUND
            NativeMethods.DwmSetWindowAttribute(form.Handle, 33, ref corner, sizeof(int));
            
            // Apply dark mode
            int dark = darkMode ? 1 : 0;
            NativeMethods.DwmSetWindowAttribute(form.Handle, 20, ref dark, sizeof(int));
            
            // Apply Mica backdrop
            if (mica)
            {
                int backdrop = 2; // DWMSBT_MAINWINDOW
                NativeMethods.DwmSetWindowAttribute(form.Handle, 38, ref backdrop, sizeof(int));
            }
        }
    }
    
    // ================== DPI 缩放辅助 ==================
    public static class DpiUtil
    {
        [DllImport("shcore.dll")]
        private static extern int GetDpiForMonitor(IntPtr hmonitor, int dpiType, out uint dpiX, out uint dpiY);

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromPoint(Point pt, uint dwFlags);

        private const uint MONITOR_DEFAULTTONEAREST = 2;
        private const int MDT_EFFECTIVE_DPI = 0;

        /// <summary>取指定屏幕的有效 DPI，失败时回退到系统 DPI</summary>
        public static int GetDpi(Screen screen)
        {
            try
            {
                var center = new Point(screen.Bounds.Left + screen.Bounds.Width / 2,
                                       screen.Bounds.Top + screen.Bounds.Height / 2);
                IntPtr hMonitor = MonitorFromPoint(center, MONITOR_DEFAULTTONEAREST);
                if (hMonitor != IntPtr.Zero &&
                    GetDpiForMonitor(hMonitor, MDT_EFFECTIVE_DPI, out uint dpiX, out _) == 0 && dpiX > 0)
                {
                    return (int)dpiX;
                }
            }
            catch { }

            using (Graphics g = Graphics.FromHwnd(IntPtr.Zero))
                return (int)Math.Round(g.DpiX);
        }

        public static float Scale(Screen screen) => GetDpi(screen) / 96f;

        public static int ScalePx(Screen screen, int px) => (int)Math.Round(px * Scale(screen));
    }

    /// <summary>
    /// 统一启用 Per-Monitor DPI 自动缩放的基础窗体。
    /// 普通子控件（Label/Slider/Button…）的尺寸与坐标由 WinForms 自动等比换算，
    /// 自绘控件内部再用 DeviceDpi 换算自己的绘制常量。
    /// </summary>
    public class DpiForm : Form
    {
        public DpiForm()
        {
            AutoScaleMode = AutoScaleMode.Dpi;
            AutoScaleDimensions = new SizeF(96F, 96F);
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            // 高缩放下固定尺寸窗口可能超出工作区，先限制到当前屏幕内
            if (AutoSize || WindowState != FormWindowState.Normal) return;
            var workArea = Screen.FromControl(this).WorkingArea;
            int width = Math.Min(Width, Math.Max(320, workArea.Width - 24));
            int height = Math.Min(Height, Math.Max(240, workArea.Height - 24));
            if (width != Width || height != Height)
                Size = new Size(width, height);
        }
    }

    // ================== Dark Mode Scrollable Panel ==================
    public class DarkScrollPanel : Panel
    {
        private VScrollBar _customScrollBar;
        private Control? _contentControl;

        public DarkScrollPanel()
        {
            this.BackColor = ThemeManager.Background;
            this.AutoScroll = false;
            
            // Create custom scrollbar
            _customScrollBar = new VScrollBar
            {
                Dock = DockStyle.Right,
                Visible = false,
                Width = 12,
                BackColor = ThemeManager.Background
            };
            _customScrollBar.ValueChanged += (s, e) => {
                UpdateContentPosition();
            };
            this.Controls.Add(_customScrollBar);
        }

        protected override void OnControlAdded(ControlEventArgs e)
        {
            base.OnControlAdded(e);
            if (e.Control != _customScrollBar && _contentControl == null && e.Control != null)
            {
                _contentControl = e.Control;
                _contentControl.LocationChanged += (s, ev) => UpdateScrollBar();
                _contentControl.SizeChanged += (s, ev) => UpdateScrollBar();
            }
        }

        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateScrollBar();
        }

        private void UpdateContentPosition()
        {
            if (_contentControl != null)
            {
                _contentControl.Top = -_customScrollBar.Value;
            }
        }

        private void UpdateScrollBar()
        {
            if (_contentControl == null) return;

            int contentHeight = _contentControl.Height;
            int viewHeight = this.ClientSize.Height;
            bool needScrollBar = contentHeight > viewHeight;
            
            if (needScrollBar)
            {
                int maxScroll = contentHeight - viewHeight;
                _customScrollBar.Maximum = maxScroll + _customScrollBar.LargeChange - 1;
                _customScrollBar.LargeChange = Math.Max(20, viewHeight / 5);
                _customScrollBar.SmallChange = 30;
                _customScrollBar.Visible = true;
                
                // Style the scrollbar
                _customScrollBar.BackColor = ThemeManager.IsDarkMode ? Color.FromArgb(45, 45, 45) : Color.FromArgb(230, 230, 230);
                
                // Adjust content width to make room for scrollbar
                _contentControl.Width = this.ClientSize.Width - _customScrollBar.Width;
            }
            else
            {
                _customScrollBar.Visible = false;
                _contentControl.Top = 0;
                _contentControl.Width = this.ClientSize.Width;
            }
        }

        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (_customScrollBar.Visible)
            {
                int delta = e.Delta / 3;
                int newValue = _customScrollBar.Value - delta;
                newValue = Math.Max(0, Math.Min(newValue, _customScrollBar.Maximum - _customScrollBar.LargeChange + 1));
                _customScrollBar.Value = newValue;
            }
        }
    }
    
    // ================== Windows 11 Style TrackBar (6px with Double Circle Thumb) ==================
    public class Win11TrackBar : Control
    {
        private int _value = 50;
        private int _minimum = 0;
        private int _maximum = 100;
        private bool _isDragging = false;
        private Rectangle _trackRect;
        private Rectangle _thumbRect;
        // 按当前 DPI 换算绘制常量（控件本身的尺寸由 WinForms 自动缩放）
        // 基础数值回到原始设计尺寸，避免叠加 DPI 缩放后偏大
        private int ThumbOuterSize => S(20);
        private int ThumbInnerSize => S(10);
        private int TrackHeight => S(5);
        private int S(int px) => (int)Math.Round(px * DeviceDpi / 96f);
        
        public event EventHandler? ValueChanged;
        public event EventHandler? Scroll;
        
        public int Value
        {
            get => _value;
            set
            {
                int newValue = Math.Clamp(value, _minimum, _maximum);
                if (_value != newValue)
                {
                    _value = newValue;
                    UpdateThumbPosition();
                    Invalidate();
                    ValueChanged?.Invoke(this, EventArgs.Empty);
                }
            }
        }
        
        public int Minimum
        {
            get => _minimum;
            set { _minimum = value; Invalidate(); }
        }
        
        public int Maximum
        {
            get => _maximum;
            set { _maximum = value; Invalidate(); }
        }
        
        public Win11TrackBar()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | 
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | 
                     ControlStyles.SupportsTransparentBackColor, true);
            Height = 36; // Increased to accommodate larger thumb
            Cursor = Cursors.Hand;
            // Make background transparent to blend with parent
            this.BackColor = Color.Transparent;
        }
        
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            UpdateThumbPosition();
        }
        
        private void UpdateThumbPosition()
        {
            int pad = S(4);
            int trackWidth = Width - ThumbOuterSize - pad * 2;
            float ratio = _maximum > _minimum ? (float)(_value - _minimum) / (_maximum - _minimum) : 0;
            int thumbX = (int)(pad + ratio * Math.Max(0, trackWidth));
            _thumbRect = new Rectangle(thumbX, (Height - ThumbOuterSize) / 2, ThumbOuterSize, ThumbOuterSize);
            _trackRect = new Rectangle(pad, (Height - TrackHeight) / 2, Math.Max(0, Width - pad * 2), TrackHeight);
        }
        
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            
            UpdateThumbPosition();
            
            // Draw track background (darker in dark mode, lighter in light mode)
            Color trackColor = ThemeManager.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.FromArgb(200, 200, 200);
            using (var trackBrush = new SolidBrush(trackColor))
            using (var trackPath = GetRoundedRect(_trackRect, TrackHeight / 2))
            {
                g.FillPath(trackBrush, trackPath);
            }
            
            // Draw track fill (system accent color)
            if (_value > _minimum)
            {
                int fillWidth = (int)((float)(_value - _minimum) / (_maximum - _minimum) * _trackRect.Width);
                var fillRect = new Rectangle(_trackRect.X, _trackRect.Y, fillWidth, _trackRect.Height);
                using (var fillBrush = new SolidBrush(ThemeManager.Accent))
                using (var fillPath = GetRoundedRect(fillRect, TrackHeight / 2))
                {
                    g.FillPath(fillBrush, fillPath);
                }
            }
            
            // Draw double circle thumb (like reference image)
            // Outer circle (white in dark mode, gray in light mode)
            Color outerColor = ThemeManager.IsDarkMode ? Color.FromArgb(200, 200, 200) : Color.White;
            using (var outerBrush = new SolidBrush(outerColor))
            using (var outerPath = GetCirclePath(_thumbRect))
            {
                g.FillPath(outerBrush, outerPath);
            }
            
            // Outer circle border
            Color borderColor = ThemeManager.IsDarkMode ? Color.FromArgb(100, 100, 100) : Color.FromArgb(150, 150, 150);
            using (var borderPen = new Pen(borderColor, 1))
            using (var borderPath = GetCirclePath(_thumbRect))
            {
                g.DrawPath(borderPen, borderPath);
            }
            
            // Inner circle (system accent color)
            // 用浮点坐标居中，避免奇数像素差导致两个圆看起来不同心
            float innerX = _thumbRect.X + (_thumbRect.Width - ThumbInnerSize) / 2f;
            float innerY = _thumbRect.Y + (_thumbRect.Height - ThumbInnerSize) / 2f;
            var innerRect = new RectangleF(innerX, innerY, ThumbInnerSize, ThumbInnerSize);
            using (var innerBrush = new SolidBrush(ThemeManager.Accent))
            using (var innerPath = GetCirclePath(innerRect))
            {
                g.FillPath(innerBrush, innerPath);
            }
        }
        
        private GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int diameter = radius * 2;
            path.AddArc(rect.X, rect.Y, diameter, diameter, 180, 90);
            path.AddArc(rect.Right - diameter, rect.Y, diameter, diameter, 270, 90);
            path.AddArc(rect.Right - diameter, rect.Bottom - diameter, diameter, diameter, 0, 90);
            path.AddArc(rect.X, rect.Bottom - diameter, diameter, diameter, 90, 90);
            path.CloseFigure();
            return path;
        }
        
        private GraphicsPath GetCirclePath(RectangleF rect)
        {
            var path = new GraphicsPath();
            path.AddEllipse(rect);
            return path;
        }
        
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Left)
            {
                _isDragging = true;
                UpdateValueFromPosition(e.X);
                Scroll?.Invoke(this, EventArgs.Empty);
            }
        }
        
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_isDragging)
            {
                UpdateValueFromPosition(e.X);
                Scroll?.Invoke(this, EventArgs.Empty);
            }
            Invalidate();
        }
        
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isDragging = false;
            Invalidate();
        }
        
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            Invalidate();
        }
        
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            int change = e.Delta > 0 ? 1 : -1;
            Value = Math.Clamp(Value + change, Minimum, Maximum);
            Scroll?.Invoke(this, EventArgs.Empty);
        }
        
        private void UpdateValueFromPosition(int x)
        {
            int pad = S(4);
            int trackWidth = Width - ThumbOuterSize - pad * 2;
            if (trackWidth <= 0) return;
            float ratio = (float)(x - pad) / trackWidth;
            ratio = Math.Clamp(ratio, 0, 1);
            Value = (int)(Minimum + ratio * (Maximum - Minimum));
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            UpdateThumbPosition();
            Invalidate();
        }
        
        protected override void OnSizeChanged(EventArgs e)
        {
            base.OnSizeChanged(e);
            UpdateThumbPosition();
            Invalidate();
        }
    }
    
    // ================== Windows 11 Style Button ==================
    // 直接继承 Control 而不是 Button，避免系统绘制按钮边框/焦点框
    public class Win11Button : Control, IButtonControl
    {
        private bool _isHovering = false;
        private bool _isPressed = false;

        public DialogResult DialogResult { get; set; } = DialogResult.None;

        /// <summary>药丸形（圆角半径 = 高度/2）</summary>
        public bool PillStyle { get; set; } = false;
        /// <summary>半透明玻璃风格（与卡片/磨砂背景融合）</summary>
        public bool GlassStyle { get; set; } = false;
        /// <summary>Segoe MDL2 Assets 图标（可选，绘制在文字左侧）</summary>
        public string? IconGlyph { get; set; }
        
        public Win11Button()
        {
            BackColor = ThemeManager.Accent;
            ForeColor = Color.White;
            Font = new Font("Segoe UI Variable Text", 10f);
            Cursor = Cursors.Hand;
            TabStop = true;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.Selectable, true);
        }

        public void NotifyDefault(bool value) { }

        public void PerformClick()
        {
            if (!Enabled) return;

            Form? form = DialogResult != DialogResult.None ? FindForm() : null;
            if (form != null) form.DialogResult = DialogResult;

            OnClick(EventArgs.Empty);

            // 与原 Button 行为一致：设置了 DialogResult 时点击后关闭对话框
            if (form != null && form.Visible) form.Close();
        }

        protected override bool IsInputKey(Keys keyData) =>
            keyData == Keys.Enter || keyData == Keys.Space || base.IsInputKey(keyData);

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter || e.KeyCode == Keys.Space)
            {
                PerformClick();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }

        // 先铺父容器底色（保证无残影），再用抗锯齿绘制药丸，边缘平滑
        protected override void OnPaintBackground(PaintEventArgs e)
        {
            Color bg = Parent?.BackColor ?? ThemeManager.Background;
            if (bg.A < 255) bg = ThemeManager.Background;
            using (var brush = new SolidBrush(bg))
                e.Graphics.FillRectangle(brush, ClientRectangle);
        }
        
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color bg = Parent?.BackColor ?? ThemeManager.Background;
            if (bg.A < 255) bg = ThemeManager.Background;

            Color backColor = _isPressed ? Color.FromArgb(0, 100, 180) :
                             _isHovering ? Color.FromArgb(0, 130, 230) : BackColor;
            if (backColor.A < 255) backColor = Color.FromArgb(255, backColor);

            // 玻璃风格改为与底色混合成不透明色，避免半透明叠加产生残影
            Color fillColor = backColor;
            if (GlassStyle)
            {
                int alpha = _isPressed ? 190 : (_isHovering ? 170 : 135);
                fillColor = Blend(backColor, bg, alpha);
            }

            // 内缩 1px，圆角半径取 (Height-1)/2，避免弧线被控件边缘裁切
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            int radius = PillStyle
                ? Math.Max(1, (Height - 1) / 2)
                : Math.Max(2, (int)Math.Round(6 * DeviceDpi / 96f));
            using (var brush = new SolidBrush(fillColor))
            using (var path = GetRoundedRect(rect, radius))
            {
                g.FillPath(brush, path);
            }

            if (string.IsNullOrEmpty(IconGlyph))
            {
                TextRenderer.DrawText(g, Text, Font, rect, ForeColor,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            }
            else
            {
                using var iconFont = new Font("Segoe MDL2 Assets", Font.Size * 0.95f);
                Size iconSize = TextRenderer.MeasureText(g, IconGlyph, iconFont, new Size(1000, Height), TextFormatFlags.NoPadding);
                Size textSize = TextRenderer.MeasureText(g, Text, Font, new Size(1000, Height), TextFormatFlags.NoPadding);
                int gap = Math.Max(2, (int)Math.Round(6 * DeviceDpi / 96f));
                int totalWidth = iconSize.Width + gap + textSize.Width;
                int x = Math.Max(0, (Width - totalWidth) / 2);
                int iconY = (Height - iconSize.Height) / 2;
                int textY = (Height - textSize.Height) / 2;
                TextRenderer.DrawText(g, IconGlyph, iconFont, new Point(x, iconY), ForeColor, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, Text, Font, new Point(x + iconSize.Width + gap, textY), ForeColor, TextFormatFlags.NoPadding);
            }
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            Invalidate();
        }
        
        private static Color Blend(Color fg, Color bg, int alpha)
        {
            int a = Math.Clamp(alpha, 0, 255);
            return Color.FromArgb(
                255,
                (fg.R * a + bg.R * (255 - a)) / 255,
                (fg.G * a + bg.G * (255 - a)) / 255,
                (fg.B * a + bg.B * (255 - a)) / 255);
        }

        private GraphicsPath GetRoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
        
        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _isHovering = true;
            Invalidate();
        }
        
        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _isHovering = false;
            Invalidate();
        }
        
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            _isPressed = true;
            Invalidate();
        }
        
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _isPressed = false;
            Invalidate();
        }
    }
    
    // ================== Icon ==================
    public static class IconDrawer {
        // 缓存图标
        private static Dictionary<string, Icon> _iconCache = new Dictionary<string, Icon>();
        
        /// <summary>
        /// 从嵌入资源加载任务栏图标
        /// </summary>
        /// <param name="style">图标样式: Hybrid, Minimalist, Transparent</param>
        public static Icon LoadTrayIcon(string style) {
            string iconName = style switch {
                "Minimalist" => "Icon_Tray_Minimalist.ico",
                "Transparent" => "Icon_Tray_Transparent.ico",
                _ => "Icon_Tray_Hybrid.ico"  // 默认 Hybrid
            };
            
            // 检查缓存
            if (_iconCache.ContainsKey(iconName)) {
                return _iconCache[iconName];
            }
            
            // 从嵌入资源加载图标
            string resourceName = $"SimpleBrightness.app.ico.{iconName}";
            try {
                var assembly = System.Reflection.Assembly.GetExecutingAssembly();
                using (Stream? stream = assembly.GetManifestResourceStream(resourceName)) {
                    if (stream != null) {
                        Icon icon = new Icon(stream);
                        _iconCache[iconName] = icon;
                        return icon;
                    }
                }
            }
            catch { }
            
            // 如果资源加载失败，使用程序生成的图标作为后备
            return DrawNativeIconFallback();
        }
        
        /// <summary>
        /// 加载应用程序图标
        /// </summary>
        public static Icon LoadAppIcon() {
            // 应用程序图标已通过 ApplicationIcon 属性嵌入
            // 返回任务栏默认图标作为后备
            return LoadTrayIcon("Hybrid");
        }
        
        public static void ClearCache() {
            foreach (var icon in _iconCache.Values) {
                icon.Dispose();
            }
            _iconCache.Clear();
        }
        
        // 后备图标生成（当ICO文件不存在时使用）
        private static Icon DrawNativeIconFallback() {
            int iconSize = GetTrayIconSize();
            int fontSize = Math.Max(12, iconSize);
            
            using (Bitmap bmp = new Bitmap(iconSize, iconSize, System.Drawing.Imaging.PixelFormat.Format32bppArgb)) {
                using (Graphics g = Graphics.FromImage(bmp)) {
                    g.SmoothingMode = SmoothingMode.HighQuality;
                    g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                    g.Clear(Color.Transparent);
                    
                    using (Font iconFont = new Font("Segoe MDL2 Assets", fontSize, GraphicsUnit.Pixel)) {
                        SizeF textSize = g.MeasureString("\uE706", iconFont);
                        float x = (float)Math.Round((iconSize - textSize.Width) / 2);
                        float y = (float)Math.Round((iconSize - textSize.Height) / 2) + 2;
                        
                        using (Brush brush = new SolidBrush(Color.White)) {
                            g.DrawString("\uE706", iconFont, brush, x, y);
                        }
                    }
                }
                
                IntPtr hIcon = bmp.GetHicon();
                Icon icon = Icon.FromHandle(hIcon);
                return (Icon)icon.Clone();
            }
        }

        private static int GetTrayIconSize() {
            float dpiScale = GetSystemDpiScale();
            int systemIconSize = GetSystemMetrics(SM_CXSMICON);
            if (systemIconSize > 0) {
                return systemIconSize;
            }
            
            if (dpiScale >= 2.0f) return 32;
            if (dpiScale >= 1.5f) return 24;
            if (dpiScale >= 1.25f) return 20;
            return 16;
        }

        private static float GetSystemDpiScale() {
            try {
                using (Graphics g = Graphics.FromHwnd(IntPtr.Zero)) {
                    return g.DpiX / 96.0f;
                }
            }
            catch {
                return 1.0f;
            }
        }
        
        private const int SM_CXSMICON = 49;
        
        [DllImport("user32.dll")]
        private static extern int GetSystemMetrics(int nIndex);
    }

    // ================== Native Windows Style OSD (Multiple Monitors Support) ==================
    public class NativeOsdForm : Form
    {
        private readonly System.Windows.Forms.Timer _timer;
        private List<MonitorInfo> _monitors;
        private float _scale = 1f;
        
        // Colors that adapt to theme
        private Color _bgColor => ThemeManager.IsDarkMode ? Color.FromArgb(40, 40, 40) : Color.FromArgb(240, 240, 240);
        private Color _textColor => ThemeManager.IsDarkMode ? Color.FromArgb(255, 255, 255) : Color.FromArgb(0, 0, 0);
        private Color _trackColor => ThemeManager.IsDarkMode ? Color.FromArgb(80, 80, 80) : Color.FromArgb(200, 200, 200);

        // OSD 内部全部按屏幕 DPI 换算；禁用 WinForms 自动缩放避免双重缩放
        private int S(int px) => (int)Math.Round(px * _scale, MidpointRounding.AwayFromZero);
        
        public NativeOsdForm(List<MonitorInfo> monitors)
        {
            _monitors = monitors;
            this.FormBorderStyle = FormBorderStyle.None;
            this.ShowInTaskbar = false;
            this.TopMost = true;
            this.DoubleBuffered = true;
            this.StartPosition = FormStartPosition.Manual;
            this.AutoScaleMode = AutoScaleMode.None;

            ApplyLayoutForScreen(Screen.FromPoint(Cursor.Position));
            
            _timer = new System.Windows.Forms.Timer { Interval = 2000 };
            _timer.Tick += (s, e) => this.Hide();
        }

        protected override bool ShowWithoutActivation => true;

        public void UpdateMonitors(List<MonitorInfo> monitors)
        {
            _monitors = monitors;
        }

        private void ApplyLayoutForScreen(Screen screen)
        {
            _scale = DpiUtil.Scale(screen);
            // 对齐 Windows 原生 OSD：单条约 71px @150%（47 DIP），宽度约 290px
            int itemHeight = S(4) + S(17);   // 与 OnPaint 中的 itemHeight 保持一致
            int monitorGap = S(12);
            int padding = S(13);
            int width = S(192);
            int count = Math.Max(1, _monitors.Count);
            int contentHeight = count * itemHeight + Math.Max(0, count - 1) * monitorGap;
            this.Size = new Size(width, contentHeight + padding * 2);
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            ApplyWindowCorners();
        }

        // 用 GraphicsPath 生成 Region，避免 CreateRoundRectRgn 的 GDI 句柄泄漏
        private void ApplyWindowCorners()
        {
            try
            {
                if (Windows11Style.IsWindows11())
                {
                    int corner = 2;
                    NativeMethods.DwmSetWindowAttribute(this.Handle, 33, ref corner, sizeof(int));
                }

                int radius = Math.Max(2, S(8));
                using (var path = new GraphicsPath())
                {
                    int d = radius * 2;
                    var rect = new Rectangle(0, 0, Width, Height);
                    path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                    path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                    path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                    path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                    path.CloseFigure();

                    var old = this.Region;
                    this.Region = new Region(path);
                    old?.Dispose();
                }
            }
            catch { }
        }

        public void ShowForMonitor(int monitorIndex)
        {
            var screen = Screen.FromPoint(Cursor.Position);
            ApplyLayoutForScreen(screen);
            ApplyWindowCorners();
            
            // 距任务栏上沿 21px（150%）：原生包含 2px 阴影，这里窗口底边同样含阴影
            int gap = DpiUtil.ScalePx(screen, 14);
            this.Location = new Point(
                screen.Bounds.X + (screen.Bounds.Width - Width) / 2,
                screen.WorkingArea.Bottom - Height - gap
            );

            if (!this.Visible) this.Show();
            // 用 Invalidate 让连续滚轮合并成一次绘制
            this.Invalidate();
            _timer.Stop();
            _timer.Start();
        }

        public void UpdateDisplay()
        {
            if (!this.Visible) this.Show();
            this.Invalidate();
            _timer.Stop();
            _timer.Start();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) _timer?.Dispose();
            base.Dispose(disposing);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            // 背景填充；阴影交给 Windows 自带的窗口阴影
            g.Clear(_bgColor);

            if (_monitors.Count == 0) return;
            
            // Auto-calculate layout with equal margins（全部按屏幕 DPI 换算）
            int barHeight = S(4);            // Progress bar height（原生约 6px @150%）
            int margin = S(12);              // Equal margin on left and right
            int leftIconPadding = S(4);      // Extra padding on left of icon
            int elementGap = S(8);           // Gap between icon/bar/value
            int iconWidth = S(18);           // Width allocated for icon
            int monitorGap = S(12);          // Gap between monitors
            int valWidth = S(28);            // Width for value text
            
            // Calculate available width with equal left/right margins
            int availableContentWidth = this.Width - (margin * 2);
            int totalGaps = elementGap * 2;
            int barWidth = availableContentWidth - leftIconPadding - iconWidth - totalGaps - valWidth;
            
            // Calculate positions - equal left/right margins
            int iconX = margin + leftIconPadding - S(2);  // 图标左移
            int barLeft = iconX + iconWidth + elementGap + S(2);  // 滑块中心点右移
            int valX = barLeft + barWidth + elementGap + S(6);  // 数值右移
            barWidth += S(4);  // 滑块延长
            
            // Auto-calculate item height with generous padding
            int itemHeight = barHeight + S(17);  // 上下留白
            
            // Calculate OSD height based on content with monitor gaps（尺寸已在 ShowForMonitor 里设置好）
            int totalContentHeight = (_monitors.Count * itemHeight) + ((_monitors.Count - 1) * monitorGap);
            
            // Starting Y with equal margin（垂直居中）
            int startY = Math.Max(0, (this.Height - totalContentHeight) / 2);
            
            // Icon font for brightness symbol - use EC8A icon
            using (Font iconFont = new Font("Segoe MDL2 Assets", 12, FontStyle.Regular))
            using (Brush iconBrush = new SolidBrush(_textColor))
            {
                // Draw ALL monitors
                for (int i = 0; i < _monitors.Count; i++)
                {
                    var monitor = _monitors[i];
                    int brightness = monitor.LastBrightness;
                    // Add gap between monitors
                    int currentY = startY + (i * (itemHeight + monitorGap));
                    
                    // Vertical center of the item - all elements align to this center line
                    int centerY = currentY + itemHeight / 2;
                    int barTop = centerY - barHeight / 2;

                    // Draw brightness icon - use EC8A, vertically centered (moved down 1px)
                    Size iconTextSize = TextRenderer.MeasureText("\uEC8A", iconFont);
                    int iconDrawX = iconX + (iconWidth - iconTextSize.Width) / 2;  // Center in iconWidth space
                    int iconDrawY = centerY - iconTextSize.Height / 2 + S(1);  // Vertically center with bar, +1px down
                    TextRenderer.DrawText(g, "\uEC8A", iconFont, new Point(iconDrawX, iconDrawY), _textColor);

                    // Progress bar - 6px height with rounded corners
                    using (Brush trackBrush = new SolidBrush(_trackColor))
                    {
                        FillRoundedRectangle(g, trackBrush, barLeft, barTop, barWidth, barHeight, barHeight / 2);
                    }
                    
                    // Fill (system accent color)
                    int fillW = (int)(barWidth * (brightness / 100.0f));
                    if (fillW > 0)
                    {
                        using (Brush fillBrush = new SolidBrush(ThemeManager.Accent))
                        {
                            FillRoundedRectangle(g, fillBrush, barLeft, barTop, fillW, barHeight, barHeight / 2);
                        }
                    }

                    // Value text - vertically centered with the bar using TextRenderer
                    using (Font valFont = new Font("Segoe UI", 10, FontStyle.Regular))
                    {
                        string valText = brightness.ToString();
                        Size valTextSize = TextRenderer.MeasureText(valText, valFont);
                        int valDrawX = valX + (valWidth - valTextSize.Width) / 2;  // Center in valWidth
                        // TextRenderer 的字形基线偏低，向上补偿 1 DIP（150% 下即 2px）与滑块中心对齐
                        int valDrawY = centerY - valTextSize.Height / 2 - S(1);
                        TextRenderer.DrawText(g, valText, valFont, new Point(valDrawX, valDrawY), _textColor);
                    }
                }
            }
        }
        
        private void FillRoundedRectangle(Graphics g, Brush brush, float x, float y, float w, float h, float r)
        {
            if (r > h / 2) r = h / 2;
            if (r > w / 2) r = w / 2;
            using (GraphicsPath path = new GraphicsPath())
            {
                path.AddArc(x, y, r * 2, r * 2, 180, 90);
                path.AddLine(x + r, y, x + w - r, y);
                path.AddArc(x + w - 2 * r, y, 2 * r, 2 * r, 270, 90);
                path.AddLine(x + w, y + r, x + w, y + h - r);
                path.AddArc(x + w - 2 * r, y + h - 2 * r, 2 * r, 2 * r, 0, 90);
                path.AddLine(x + w - r, y + h, x + r, y + h);
                path.AddArc(x, y + h - 2 * r, 2 * r, 2 * r, 90, 90);
                path.CloseFigure();
                g.FillPath(brush, path);
            }
        }
    }

    // ================== HelpForm ==================
    public class HelpForm : DpiForm {
        public HelpForm() {
            this.Text = "使用说明";
            this.Size = new Size(520, 440); 
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog; 
            this.MaximizeBox = false; 
            this.MinimizeBox = false;
            this.BackColor = ThemeManager.Background;
            this.ForeColor = ThemeManager.Text;
            
            this.HandleCreated += (s, e) => {
                Windows11Style.ApplyWindowStyle(this, ThemeManager.IsDarkMode, false);
            };
            
            Label title = new Label { 
                Text = "HM's Simple Brightness Tool", 
                Top = 24, 
                Left = 24, 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Display", 18, FontStyle.Regular),
                ForeColor = ThemeManager.Text
            };
            
            TextBox info = new TextBox { 
                Multiline = true, 
                ReadOnly = true, 
                ScrollBars = ScrollBars.Vertical,
                Top = 70, 
                Left = 24, 
                Width = 456, 
                Height = 280,
                BackColor = ThemeManager.Surface, 
                ForeColor = ThemeManager.TextSecondary, 
                BorderStyle = BorderStyle.None,
                Font = new Font("Segoe UI Variable Text", 10),
                Padding = new Padding(12),
                Text = @"【快捷操作】
- 滚轮调节: 鼠标悬停托盘图标, 滚动调整亮度。
- 中键同步: 对着图标按中键, 强制同步所有屏幕。

【特色功能】
- 曲线编辑: 在控制中心自定义亮度映射, 解决副屏太暗/太亮的非线性问题。
- 电源模式: 支持 DDC/CI (硬关机) 与 Windows API (软黑屏)。

【常见问题】
- 调节卡顿: 请在设置中调高响应延迟 (推荐 200ms+)。
- 无法控制: 部分显示器需在 OSD 菜单开启 DDC/CI 支持。"
            };
            info.SelectionLength = 0;
            
            Win11Button btnOk = new Win11Button { 
                Text = "明白", 
                Top = 365, 
                Left = 380, 
                Width = 100, 
                Height = 36,
                PillStyle = true,
                DialogResult = DialogResult.OK
            };
            
            this.Controls.Add(title); 
            this.Controls.Add(info); 
            this.Controls.Add(btnOk);
        }
    }

    // ================== SettingsForm (with Scroll Support and Theme Selection) ==================
    public class SettingsForm : DpiForm {
        public bool HotkeysChanged { get; private set; } = false;
        public string NewHotkeyIncrease { get; private set; } = "";
        public string NewHotkeyDecrease { get; private set; } = "";
        public bool MonitorFilterChanged { get; private set; } = false;
        public bool UiStyleChanged { get; private set; } = false;
        public bool TrayIconChanged { get; private set; } = false;
        public string NewTrayIconStyle { get; private set; } = "";
        
        public SettingsForm(AppConfig config) { 
            this.Text = "设置"; 
            // Increased default size
            this.Size = new Size(450, 580); 
            this.StartPosition = FormStartPosition.CenterScreen; 
            this.FormBorderStyle = FormBorderStyle.FixedDialog; 
            this.MaximizeBox = false;
            this.BackColor = ThemeManager.Background;
            this.ForeColor = ThemeManager.Text;
            
            this.HandleCreated += (s, e) => {
                Windows11Style.ApplyWindowStyle(this, ThemeManager.IsDarkMode, false);
            };
            
            // Create scrollable container with custom scrollbar
            DarkScrollPanel scrollContainer = new DarkScrollPanel {
                Dock = DockStyle.Fill,
                Padding = new Padding(0)
            };
            this.Controls.Add(scrollContainer);
            
            FlowLayoutPanel panel = new FlowLayoutPanel { 
                FlowDirection = FlowDirection.TopDown, 
                WrapContents = false, 
                AutoSize = true, 
                AutoSizeMode = AutoSizeMode.GrowAndShrink, 
                Padding = new Padding(24), 
                Width = 400,
                BackColor = ThemeManager.Background
            };
            scrollContainer.Controls.Add(panel);
            
            Label lblTitle = new Label { 
                Text = "设置", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Display", 20, FontStyle.Bold),
                ForeColor = ThemeManager.Text,
                Margin = new Padding(0, 0, 0, 20)
            };
            panel.Controls.Add(lblTitle);
            
            // Theme Mode Selection
            Label lblTheme = new Label { 
                Text = "主题颜色:", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 5)
            };
            panel.Controls.Add(lblTheme);
            
            ComboBox cmbTheme = new ComboBox { 
                Width = 320, 
                DropDownStyle = ComboBoxStyle.DropDownList, 
                Margin = new Padding(0, 0, 0, 20),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                FlatStyle = FlatStyle.Flat
            };
            cmbTheme.Items.Add("浅色");
            cmbTheme.Items.Add("深色");
            cmbTheme.Items.Add("跟随系统");
            // Map config theme mode to combo box index
            cmbTheme.SelectedIndex = config.ThemeMode switch {
                ThemeMode.Light => 0,
                ThemeMode.Dark => 1,
                ThemeMode.System => 2,
                _ => 2
            };
            StyleCombo(cmbTheme);
            panel.Controls.Add(cmbTheme);
            
            CheckBox chkAuto = new CheckBox { 
                Text = "开机自动启动", 
                AutoSize = true, 
                Checked = IsAutoStart(), 
                Font = new Font("Segoe UI Variable Text", 10), 
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 20) 
            }; 
            panel.Controls.Add(chkAuto);
            
            Label lblStep = new Label { 
                Text = "滚轮步长 (1-20):", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary
            }; 
            panel.Controls.Add(lblStep);
            
            NumericUpDown numStep = new NumericUpDown { 
                Minimum = 1, 
                Maximum = 20, 
                Width = 120, 
                Value = Math.Clamp(config.ScrollStep, 1, 20), 
                Margin = new Padding(0, 5, 0, 20),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI Variable Text", 10.5f),
                BorderStyle = BorderStyle.FixedSingle
            }; 
            panel.Controls.Add(numStep);
            
            Label lblDelay = new Label { 
                Text = "调节响应延迟 (防卡顿 ms):", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary
            }; 
            panel.Controls.Add(lblDelay);
            
            NumericUpDown numDelay = new NumericUpDown { 
                Minimum = 0, 
                Maximum = 2000, 
                Width = 120, 
                Value = Math.Clamp(config.DebounceTime, 0, 2000), 
                Margin = new Padding(0, 5, 0, 20),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI Variable Text", 10.5f),
                BorderStyle = BorderStyle.FixedSingle
            }; 
            panel.Controls.Add(numDelay);

            Label lblPower = new Label { 
                Text = "关闭显示器模式:", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary
            };
            panel.Controls.Add(lblPower);
            
            ComboBox cmbPower = new ComboBox { 
                Width = 320, 
                DropDownStyle = ComboBoxStyle.DropDownList, 
                Margin = new Padding(0, 5, 0, 5),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                FlatStyle = FlatStyle.Flat
            };
            cmbPower.Items.Add("待机 (0x04)");
            cmbPower.Items.Add("关机 (0x05)");
            cmbPower.SelectedIndex = config.PowerOffMode == 5 ? 1 : 0;
            StyleCombo(cmbPower);
            panel.Controls.Add(cmbPower);

            // Tray Icon Style Selection
            Label lblTrayIcon = new Label { 
                Text = "任务栏图标样式:", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 5)
            };
            panel.Controls.Add(lblTrayIcon);
            
            ComboBox cmbTrayIcon = new ComboBox { 
                Width = 320, 
                DropDownStyle = ComboBoxStyle.DropDownList, 
                Margin = new Padding(0, 5, 0, 20),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                FlatStyle = FlatStyle.Flat
            };
            cmbTrayIcon.Items.Add("Hybrid (默认)");
            cmbTrayIcon.Items.Add("Minimalist (简约)");
            cmbTrayIcon.Items.Add("Transparent (透明)");
            cmbTrayIcon.SelectedIndex = config.TrayIconStyle switch {
                "Minimalist" => 1,
                "Transparent" => 2,
                _ => 0
            };
            StyleCombo(cmbTrayIcon);
            panel.Controls.Add(cmbTrayIcon);

            CheckBox chkUnsupported = new CheckBox {
                Text = "显示不支持亮度控制的显示器\n（如 DisplayHDR 虚拟屏）",
                AutoSize = false,
                Width = 352,
                Height = 44,
                Checked = config.ShowUnsupportedMonitors,
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 12)
            };
            panel.Controls.Add(chkUnsupported);

            CheckBox chkTransparent = new CheckBox {
                Text = "半透明窗口\n（关闭则标题栏与主体统一为不透明主题）",
                AutoSize = false,
                Width = 352,
                Height = 44,
                Checked = config.TransparentWindow,
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 8)
            };
            panel.Controls.Add(chkTransparent);

            Label lblOpacity = new Label {
                Text = "窗口透明度 (50-100%):",
                AutoSize = true,
                Font = new Font("Segoe UI Variable Text", 10),
                ForeColor = ThemeManager.TextSecondary
            };
            panel.Controls.Add(lblOpacity);

            NumericUpDown numOpacity = new NumericUpDown {
                Minimum = 50,
                Maximum = 100,
                Width = 120,
                Value = Math.Clamp(config.WindowOpacity, 50, 100),
                Margin = new Padding(0, 5, 0, 16),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI Variable Text", 10.5f),
                BorderStyle = BorderStyle.FixedSingle
            };
            panel.Controls.Add(numOpacity);

            // 分组分割线
            panel.Controls.Add(new Panel {
                Size = new Size(320, 1),
                BackColor = ThemeManager.Border,
                Margin = new Padding(0, 4, 0, 14)
            });

            // Hotkey Configuration
            Label lblHotkeyTitle = new Label { 
                Text = "快捷键设置:", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 10, FontStyle.Bold),
                ForeColor = ThemeManager.Text,
                Margin = new Padding(0, 10, 0, 10)
            };
            panel.Controls.Add(lblHotkeyTitle);
            
            // Hotkey capture controls
            string capturedIncrease = config.HotkeyIncrease;
            string capturedDecrease = config.HotkeyDecrease;
            
            Label lblHotkeyDecrease = new Label { 
                Text = "降低亮度快捷键 (点击输入框后按快捷键):", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 9),
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 5)
            };
            panel.Controls.Add(lblHotkeyDecrease);
            
            HotkeyCaptureBox txtHotkeyDecrease = new HotkeyCaptureBox { 
                Width = 320, 
                Hotkey = config.HotkeyDecrease,
                Margin = new Padding(0, 0, 0, 15),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI", 10)
            };
            txtHotkeyDecrease.HotkeyChanged += (hk) => capturedDecrease = hk;
            panel.Controls.Add(txtHotkeyDecrease);
            
            Label lblHotkeyIncrease = new Label { 
                Text = "增加亮度快捷键 (点击输入框后按快捷键):", 
                AutoSize = true, 
                Font = new Font("Segoe UI Variable Text", 9),
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 0, 0, 5)
            };
            panel.Controls.Add(lblHotkeyIncrease);
            
            HotkeyCaptureBox txtHotkeyIncrease = new HotkeyCaptureBox { 
                Width = 320, 
                Hotkey = config.HotkeyIncrease,
                Margin = new Padding(0, 0, 0, 15),
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI", 10)
            };
            txtHotkeyIncrease.HotkeyChanged += (hk) => capturedIncrease = hk;
            panel.Controls.Add(txtHotkeyIncrease);

            Win11Button btnClearHidden = new Win11Button { 
                Text = $"重置隐藏显示器 ({config.HiddenMonitors.Count})", 
                Width = 350, 
                Height = 40, 
                Margin = new Padding(0, 10, 0, 60),
                BackColor = Color.FromArgb(60, 60, 60)
            }; 
            btnClearHidden.Click += (s, e) => { 
                config.HiddenMonitors.Clear(); 
                MessageBox.Show("已重置，请重启软件。", "提示"); 
            }; 
            panel.Controls.Add(btnClearHidden);
            
            // Floating save button at bottom right
            Win11Button btnOk = new Win11Button { 
                Text = "保存设置", 
                Width = 120, 
                Height = 44, 
                PillStyle = true,
                DialogResult = DialogResult.OK
            }; 
            btnOk.Click += (s, e) => { 
                config.ScrollStep = (int)numStep.Value; 
                config.DebounceTime = (int)numDelay.Value; 
                config.PowerOffMode = cmbPower.SelectedIndex == 1 ? 5 : 4;
                if (config.ShowUnsupportedMonitors != chkUnsupported.Checked) {
                    config.ShowUnsupportedMonitors = chkUnsupported.Checked;
                    this.MonitorFilterChanged = true;
                }
                bool newTransparent = chkTransparent.Checked;
                int newOpacity = (int)numOpacity.Value;
                if (config.TransparentWindow != newTransparent || config.WindowOpacity != newOpacity) {
                    config.TransparentWindow = newTransparent;
                    config.WindowOpacity = newOpacity;
                    this.UiStyleChanged = true;
                }
                // Save hotkeys
                string newIncrease = capturedIncrease;
                string newDecrease = capturedDecrease;
                if (newIncrease != config.HotkeyIncrease || newDecrease != config.HotkeyDecrease)
                {
                    this.HotkeysChanged = true;
                    this.NewHotkeyIncrease = newIncrease;
                    this.NewHotkeyDecrease = newDecrease;
                }
                config.HotkeyIncrease = newIncrease;
                config.HotkeyDecrease = newDecrease;
                // Save theme mode
                bool wasDarkMode = ThemeManager.IsDarkMode;
                config.ThemeMode = cmbTheme.SelectedIndex switch {
                    0 => ThemeMode.Light,
                    1 => ThemeMode.Dark,
                    _ => ThemeMode.System
                };
                // Apply theme mode immediately
                ThemeManager.ThemeMode = config.ThemeMode;
                // 控件底色/字色在创建时就固定了，明暗切换后需要重建主窗口才能整体换色
                if (ThemeManager.IsDarkMode != wasDarkMode)
                    this.UiStyleChanged = true;
                // Save tray icon style
                string newTrayIconStyle = cmbTrayIcon.SelectedIndex switch {
                    1 => "Minimalist",
                    2 => "Transparent",
                    _ => "Hybrid"
                };
                if (newTrayIconStyle != config.TrayIconStyle) {
                    this.TrayIconChanged = true;
                    this.NewTrayIconStyle = newTrayIconStyle;
                }
                config.TrayIconStyle = newTrayIconStyle;
                SetAutoStart(chkAuto.Checked); 
                this.Close(); 
            }; 
            
            // 底部固定栏：给浮动按钮提供单一同色背景，避免按钮矩形底与滚动内容产生色差
            Panel footer = new Panel {
                Dock = DockStyle.Bottom,
                Height = 64,
                BackColor = ThemeManager.Background
            };
            this.Controls.Add(footer);

            // 顶部分隔线 + 左侧版本号
            Panel footerDivider = new Panel {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = ThemeManager.Border
            };
            footer.Controls.Add(footerDivider);

            string shortVersion = Application.ProductVersion.Split('+')[0];
            Label lblVersion = new Label {
                Text = $"v{shortVersion}",
                AutoSize = true,
                ForeColor = ThemeManager.TextSecondary,
                Font = new Font("Segoe UI", 9),
                BackColor = ThemeManager.Background
            };
            footer.Controls.Add(lblVersion);
            lblVersion.Location = new Point(20, (footer.Height - lblVersion.Height) / 2);

            btnOk.Anchor = AnchorStyles.Right;
            btnOk.Location = new Point(footer.ClientSize.Width - btnOk.Width - 20, (footer.Height - btnOk.Height) / 2);
            footer.Controls.Add(btnOk);
            footer.Resize += (s, e) => {
                btnOk.Location = new Point(footer.ClientSize.Width - btnOk.Width - 20, (footer.Height - btnOk.Height) / 2);
                lblVersion.Location = new Point(20, (footer.Height - lblVersion.Height) / 2);
            };
        } 
        private static void StyleCombo(ComboBox combo)
        {
            combo.FlatStyle = FlatStyle.Flat;
            combo.Font = new Font("Segoe UI Variable Text", 10);
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = 24;
            combo.BackColor = ThemeManager.Surface;
            combo.ForeColor = ThemeManager.Text;
            combo.DrawItem += ComboDrawItem;
        }

        private static void ComboDrawItem(object? sender, DrawItemEventArgs e)
        {
            if (sender is not ComboBox combo || e.Index < 0) return;

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            Color back = selected ? ThemeManager.Accent : ThemeManager.Surface;
            Color fore = selected ? Color.White : ThemeManager.Text;

            using (var brush = new SolidBrush(back))
                e.Graphics.FillRectangle(brush, e.Bounds);

            string text = combo.Items[e.Index]?.ToString() ?? "";
            TextRenderer.DrawText(e.Graphics, text, combo.Font,
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y, Math.Max(0, e.Bounds.Width - 8), e.Bounds.Height),
                fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
        }

        private bool IsAutoStart() { using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", false)) return key?.GetValue("SimpleBrightness") != null; } 
        private void SetAutoStart(bool enable) { using (var key = Registry.CurrentUser.OpenSubKey(@"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", true)) { if (enable) key?.SetValue("SimpleBrightness", Application.ExecutablePath); else key?.DeleteValue("SimpleBrightness", false); } } 
    }

    // ================== Title Bar Button（自绘，保证字形居中且不受系统按钮样式影响） ==================
    public class TitleBarButton : Control
    {
        private bool _hover;
        private bool _pressed;

        public TitleBarButton(string glyph)
        {
            SetStyle(ControlStyles.SupportsTransparentBackColor |
                     ControlStyles.OptimizedDoubleBuffer |
                     ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.UserPaint, true);
            BackColor = Color.Transparent;
            Text = glyph;
            Font = new Font("Segoe MDL2 Assets", 9.5f);
            Cursor = Cursors.Hand;
            TabStop = false;
        }

        protected override void OnMouseEnter(EventArgs e) { _hover = true; Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { _hover = false; _pressed = false; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseDown(MouseEventArgs e) { if (e.Button == MouseButtons.Left) { _pressed = true; Invalidate(); } base.OnMouseDown(e); }
        protected override void OnMouseUp(MouseEventArgs e) { _pressed = false; Invalidate(); base.OnMouseUp(e); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;

            Color parentColor = Parent?.BackColor ?? ThemeManager.Background;
            using (var bg = new SolidBrush(parentColor))
                g.FillRectangle(bg, ClientRectangle);

            if (_hover || _pressed)
            {
                int alpha = _pressed ? 60 : 32;
                using (var glow = new SolidBrush(Color.FromArgb(alpha, ThemeManager.Text)))
                using (var path = RoundedRect(ClientRectangle, 4))
                    g.FillPath(glow, path);
            }

            using (var brush = new SolidBrush(ThemeManager.Text))
            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
            {
                g.DrawString(Text, Font, brush, new RectangleF(0, 0, Width, Height), sf);
            }
        }

        private static GraphicsPath RoundedRect(Rectangle rect, int radius)
        {
            var path = new GraphicsPath();
            int d = radius * 2;
            path.AddArc(rect.X, rect.Y, d, d, 180, 90);
            path.AddArc(rect.Right - d - 1, rect.Y, d, d, 270, 90);
            path.AddArc(rect.Right - d - 1, rect.Bottom - d - 1, d, d, 0, 90);
            path.AddArc(rect.X, rect.Bottom - d - 1, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }
    }

    /// <summary>圆角卡片容器：绘制主题 Surface 背景，用于突出显示器控件范围</summary>
    public class RoundedCardPanel : FlowLayoutPanel
    {
        public RoundedCardPanel()
        {
            SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint | ControlStyles.ResizeRedraw, true);
            DoubleBuffered = true;
        }

        protected override void OnPaintBackground(PaintEventArgs e)
        {
            var g = e.Graphics;
            using (var backBrush = new SolidBrush(ThemeManager.Background))
                g.FillRectangle(backBrush, ClientRectangle);

            int radius = Math.Min(
                Math.Max(2, (int)Math.Round(8 * DeviceDpi / 96f)),
                Math.Min(Width, Height) / 2);
            if (radius <= 0) return;

            int d = radius * 2;
            var rect = new Rectangle(0, 0, Width - 1, Height - 1);
            using (var path = new GraphicsPath())
            {
                path.AddArc(rect.X, rect.Y, d, d, 180, 90);
                path.AddArc(rect.Right - d, rect.Y, d, d, 270, 90);
                path.AddArc(rect.Right - d, rect.Bottom - d, d, d, 0, 90);
                path.AddArc(rect.X, rect.Bottom - d, d, d, 90, 90);
                path.CloseFigure();
                using (var brush = new SolidBrush(ThemeManager.Surface))
                    g.FillPath(brush, path);
            }
        }
    }

    // ================== BrightnessForm (Control Center) ==================
    public class BrightnessForm : DpiForm
    {
        private List<MonitorInfo> _monitors; 
        private AppConfig _config; 
        private MyCustomApplicationContext _context; 
        private Dictionary<string, Win11TrackBar> _sliders = new Dictionary<string, Win11TrackBar>(); 
        private Dictionary<string, Label> _valLabels = new Dictionary<string, Label>(); 
        private FlowLayoutPanel _mainPanel;
        private Panel _scrollHost;
        private Panel _titleBar;
        private Label _titleLabel;
        private TitleBarButton _btnMenu;
        private TitleBarButton _btnClose;
        private ContextMenuStrip _contextMenu;
        // 构造时可见显示器的 ID 顺序，供外部校验窗口列表是否过期（显示器断开重连后）
        private readonly List<string> _visibleIds = new List<string>();
        public IReadOnlyList<string> VisibleMonitorIds => _visibleIds;
        
        private bool IsMonitorHidden(MonitorInfo m, int index) {
            if (_config.HiddenMonitors.Contains(m.UniqueId)) return true;
            
            if (m.UniqueId.StartsWith("DDC_") && m.UniqueId.Contains("_H")) {
                string[] parts = m.UniqueId.Split('_');
                if (parts.Length >= 4) {
                    string nameHash = parts[1];
                    string oldId = $"DDC_{nameHash}_IDX_{index}";
                    if (_config.HiddenMonitors.Contains(oldId)) {
                        _config.HiddenMonitors.Add(m.UniqueId);
                        return true;
                    }
                    
                    var hiddenList = _config.HiddenMonitors.ToList();
                    foreach (var hiddenId in hiddenList)
                    {
                        if (hiddenId.StartsWith($"DDC_{nameHash}_H") && hiddenId != m.UniqueId)
                        {
                            _config.HiddenMonitors.Remove(hiddenId);
                            _config.HiddenMonitors.Add(m.UniqueId);
                            return true;
                        }
                    }
                }
            }
            return false;
        }
        
        public BrightnessForm(List<MonitorInfo> monitors, AppConfig config, MyCustomApplicationContext context, ContextMenuStrip menu) {
            _monitors = monitors; 
            _config = config; 
            _context = context; 
            
            this.Text = "HM's Simple Brightness Tool";
            this.FormBorderStyle = FormBorderStyle.None; 
            this.ShowInTaskbar = false; 
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.BackColor = ThemeManager.Background; 
            this.StartPosition = FormStartPosition.Manual; 
            this.TopMost = true; 
            this.AutoSize = false;
            this.Padding = new Padding(0);
            _contextMenu = menu;
            
            this.HandleCreated += (s, e) => {
                ApplyWindowRegion();
                ApplyUiStyle();
            };
            this.SizeChanged += (s, e) => {
                ApplyWindowRegion();
                LayoutTitleBar();
            };
            this.DpiChanged += (s, e) => {
                ApplyWindowRegion();
                LayoutTitleBar();
            };
            
            this.Deactivate += (s, e) => { 
                if (Application.OpenForms.OfType<CurveEditorForm>().Any() || 
                    Application.OpenForms.OfType<SettingsForm>().Any() || 
                    Application.OpenForms.OfType<InputBox>().Any() || 
                    Application.OpenForms.OfType<HelpForm>().Any()) return; 
                if (!this.Bounds.Contains(Cursor.Position)) this.Hide(); 
                else this.Activate(); 
            };
            
            // 自定义标题栏（与主体同一底色，透明模式下一起磨砂）
            _titleBar = new Panel {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = ThemeManager.Background
            };
            _btnMenu = CreateTitleBarButton("\uE700");
            _btnClose = CreateTitleBarButton("\uE711");
            _titleLabel = new Label {
                Text = "HM's Simple Brightness Tool",
                AutoSize = true,
                ForeColor = ThemeManager.TextSecondary,
                Font = new Font("Segoe UI Variable Text", 9.5f),
                BackColor = ThemeManager.Background
            };
            _btnMenu.Click += (s, e) => {
                if (_contextMenu != null)
                    _contextMenu.Show(_btnMenu, new Point(0, _btnMenu.Height));
            };
            _btnClose.Click += (s, e) => this.Close();
            _titleBar.Controls.Add(_titleLabel);
            _titleBar.Controls.Add(_btnMenu);
            _titleBar.Controls.Add(_btnClose);
            _titleBar.MouseDown += TitleBar_MouseDown;
            _titleBar.SizeChanged += (s, e) => LayoutTitleBar();

            _scrollHost = new Panel {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = ThemeManager.Background
            };
            this.Controls.Add(_scrollHost);
            this.Controls.Add(_titleBar);

            _mainPanel = new FlowLayoutPanel { 
                FlowDirection = FlowDirection.TopDown, 
                WrapContents = false, 
                AutoSize = true, 
                AutoSizeMode = AutoSizeMode.GrowAndShrink, 
                Padding = new Padding(16, 12, 16, 12), 
                BackColor = ThemeManager.Background, 
                MaximumSize = new Size(520, 2000),
                Location = new Point(0, 0)
            }; 
            _scrollHost.Controls.Add(_mainPanel);
            
            var visibleMonitors = new List<MonitorInfo>();
            int idx = 0;
            foreach (var m in _monitors) {
                if (!IsMonitorHidden(m, idx)) visibleMonitors.Add(m);
                idx++;
            }
            if (visibleMonitors.Count == 0) visibleMonitors = _monitors; 
            _visibleIds.AddRange(visibleMonitors.Select(m => m.UniqueId));
            
            foreach (var m in visibleMonitors) {
                RoundedCardPanel card = new RoundedCardPanel { 
                    FlowDirection = FlowDirection.TopDown, 
                    WrapContents = false, 
                    AutoSize = true, 
                    AutoSizeMode = AutoSizeMode.GrowAndShrink, 
                    Width = 460, 
                    Padding = new Padding(12, 10, 12, 10), 
                    Margin = new Padding(0, 0, 0, 12),
                    BackColor = ThemeManager.Surface
                };
                
                Panel row1 = new Panel { Size = new Size(436, 32), Margin = new Padding(0, 0, 0, 8), BackColor = ThemeManager.Surface }; 
                Label lblName = new Label { 
                    Text = m.Name, 
                    Location = new Point(0, 4), 
                    ForeColor = ThemeManager.TextSecondary, 
                    AutoSize = true, 
                    Font = new Font("Segoe UI Variable Text", 11), 
                    Cursor = Cursors.Hand, 
                    MaximumSize = new Size(340, 30) 
                }; 
                SetupNameMenu(lblName, m); 
                Label lblVal = new Label { 
                    Text = $"{m.LastBrightness}%", 
                    Location = new Point(376, 4), 
                    ForeColor = ThemeManager.Accent, 
                    AutoSize = true, 
                    Font = new Font("Segoe UI Variable Text", 12, FontStyle.Bold) 
                }; 
                _valLabels[m.UniqueId] = lblVal; 
                row1.Controls.Add(lblName); 
                row1.Controls.Add(lblVal); 
                card.Controls.Add(row1);
                
                // Use custom Win11 style TrackBar (6px with double circle thumb, larger thumb)
                Win11TrackBar slider = new Win11TrackBar { 
                    Size = new Size(436, 36), // Increased height for larger thumb
                    Maximum = 100, 
                    Minimum = 0, 
                    Value = m.LastBrightness, 
                    Margin = new Padding(0, 2, 0, 6)
                }; 
                _sliders[m.UniqueId] = slider; 
                
                Action<int> updateLogic = (newVal) => { 
                    lblVal.Text = $"{newVal}%"; 
                    _context.ApplyBrightness(m, newVal, false); 
                }; 
                
                slider.Scroll += (s, e) => updateLogic(slider.Value); 
                slider.MouseWheel += (s, e) => { 
                    int change = e.Delta > 0 ? _config.ScrollStep : -_config.ScrollStep; 
                    slider.Value = Math.Clamp(slider.Value + change, 0, 100); 
                    updateLogic(slider.Value); 
                    ((HandledMouseEventArgs)e).Handled = true; 
                }; 
                card.Controls.Add(slider);
                
                if (m.Type == MonitorType.DDC) { 
                    FlowLayoutPanel btnRow = new FlowLayoutPanel { 
                        AutoSize = true, 
                        AutoSizeMode = AutoSizeMode.GrowAndShrink, 
                        FlowDirection = FlowDirection.LeftToRight, 
                        Margin = new Padding(0, 4, 0, 0),
                        BackColor = ThemeManager.Surface
                    }; 
                    
                    Win11Button btnCurve = new Win11Button { 
                        Text = "编辑曲线", 
                        Size = new Size(110, 34),
                        PillStyle = true,
                        GlassStyle = true
                    }; 
                    btnCurve.Click += (s, e) => { var editor = new CurveEditorForm(m, _config, _context); editor.Show(this); }; 
                    btnRow.Controls.Add(btnCurve); 
                    
                    Win11Button btnPower = new Win11Button { 
                        Text = "电源", 
                        IconGlyph = "\uE7E8",
                        Size = new Size(90, 34),
                        BackColor = Color.FromArgb(70, 70, 70),
                        PillStyle = true,
                        GlassStyle = true
                    }; 
                    btnPower.MouseDown += (s, e) => { 
                        Task.Run(() => BrightnessController.SetPowerState(m, e.Button == MouseButtons.Left, _config.PowerOffMode)); 
                    }; 
                    ToolTip tip = new ToolTip(); 
                    tip.SetToolTip(btnPower, "左键：开启 (On)\n右键：关闭 (Off)");
                    btnRow.Controls.Add(btnPower); 
                    card.Controls.Add(btnRow); 
                }
                
                _mainPanel.Controls.Add(card);
            }
        }
        
        protected override void OnLoad(EventArgs e) { 
            base.OnLoad(e); 
            var screen = Screen.FromPoint(Cursor.Position); 
            int margin = DpiUtil.ScalePx(screen, 10);

            // 高度按内容自适应，但不超过工作区；超出时出现滚动条（4-5 个显示器内通常无需滚动）
            UpdateTitleBarHeight();
            var pref = _mainPanel.PreferredSize;
            int totalPref = _titleBar.Height + pref.Height;
            int maxHeight = screen.WorkingArea.Height - margin * 2;
            bool needScroll = totalPref > maxHeight;
            int scrollbar = SystemInformation.VerticalScrollBarWidth + 2;
            this.ClientSize = new Size(pref.Width + (needScroll ? scrollbar : 0), Math.Min(totalPref, maxHeight));

            PerformLayout();
            LayoutTitleBar();
            ApplyWindowRegion();
            ApplyUiStyle();

            int x = screen.WorkingArea.Right - this.Width - margin; 
            int y = screen.WorkingArea.Bottom - this.Height - margin; 
            if (y < screen.WorkingArea.Top) y = screen.WorkingArea.Top + DpiUtil.ScalePx(screen, 50); 
            if (x < screen.WorkingArea.Left) x = screen.WorkingArea.Left + margin; 
            this.Location = new Point(x, y); 
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            PerformLayout();
            LayoutTitleBar();
            ApplyWindowRegion();
            // 等首帧绘制完成后再应用透明度，避免启动瞬间的透明/白底闪烁
            BeginInvoke(new Action(ApplyUiStyle));
        }

        protected override CreateParams CreateParams
        {
            get {
                var cp = base.CreateParams;
                cp.ClassStyle |= 0x00020000; // CS_DROPSHADOW
                return cp;
            }
        }

        private TitleBarButton CreateTitleBarButton(string glyph)
        {
            return new TitleBarButton(glyph);
        }

        private void UpdateTitleBarHeight()
        {
            if (_titleBar == null || _btnMenu == null || _btnClose == null) return;

            var screen = Screen.FromControl(this);
            float scale = DpiUtil.GetDpi(screen) / 96f;

            // 按目标屏幕 DPI 直接给按钮定尺寸，不依赖 WinForms 自动缩放
            int buttonWidth = Math.Max(24, (int)Math.Round(36 * scale));
            int buttonHeight = Math.Max(20, (int)Math.Round(30 * scale));
            var buttonSize = new Size(buttonWidth, buttonHeight);
            if (_btnMenu.Size != buttonSize) _btnMenu.Size = buttonSize;
            if (_btnClose.Size != buttonSize) _btnClose.Size = buttonSize;

            int radius = Math.Max(2, (int)Math.Round(8 * scale));
            int pad = Math.Max((int)Math.Round(6 * scale), radius);
            int height = buttonHeight + pad * 2;
            if (_titleBar.Height != height) _titleBar.Height = height;
        }

        private void LayoutTitleBar()
        {
            if (_titleBar == null || _btnMenu == null || _btnClose == null) return;

            UpdateTitleBarHeight();

            if (_titleBar.Width <= 0) return;

            var screen = Screen.FromControl(this);
            float scale = DpiUtil.GetDpi(screen) / 96f;
            int radius = Math.Max(2, (int)Math.Round(8 * scale));
            int rightMargin = radius + (int)Math.Round(4 * scale);
            int gap = 2;
            int y = (_titleBar.Height - _btnClose.Height) / 2;
            _btnClose.Location = new Point(_titleBar.Width - _btnClose.Width - rightMargin, y);
            _btnMenu.Location = new Point(_btnClose.Left - _btnMenu.Width - gap, y);

            if (_titleLabel != null)
            {
                _titleLabel.Location = new Point(rightMargin, (_titleBar.Height - _titleLabel.Height) / 2);
            }
        }

        private void TitleBar_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left) return;
            NativeMethods.ReleaseCapture();
            NativeMethods.SendMessage(this.Handle, 0xA1, 0x2, 0); // WM_NCLBUTTONDOWN / HTCAPTION
        }

        private void ApplyWindowRegion()
        {
            if (Width <= 0 || Height <= 0) return;
            int radius = Math.Max(2, DpiUtil.ScalePx(Screen.FromControl(this), 8));
            using (var path = new GraphicsPath())
            {
                int d = radius * 2;
                path.AddArc(0, 0, d, d, 180, 90);
                path.AddArc(Width - d, 0, d, d, 270, 90);
                path.AddArc(Width - d, Height - d, d, d, 0, 90);
                path.AddArc(0, Height - d, d, d, 90, 90);
                path.CloseFigure();

                var old = Region;
                Region = new Region(path);
                old?.Dispose();
            }
        }

        /// <summary>应用半透明/不透明样式；标题栏与主体使用同一底色</summary>
        public void ApplyUiStyle()
        {
            bool transparent = _config.TransparentWindow;
            double opacity = transparent ? Math.Clamp(_config.WindowOpacity, 50, 100) / 100.0 : 1.0;

            Color bg = ThemeManager.Background;
            this.BackColor = bg;
            if (_titleBar != null) _titleBar.BackColor = bg;
            if (_titleLabel != null) _titleLabel.BackColor = bg;
            if (_btnMenu != null) _btnMenu.BackColor = bg;
            if (_btnClose != null) _btnClose.BackColor = bg;
            if (_scrollHost != null) _scrollHost.BackColor = bg;
            if (_mainPanel != null) _mainPanel.BackColor = bg;

            // 半透明用窗口 Opacity 实现；窗口还没显示时先不设置，避免启动瞬间出现白底/黑框
            if (this.Visible)
                this.Opacity = opacity;
            ApplyWindowRegion();
            Invalidate(true);
        }
        
        private void SetupNameMenu(Label lbl, MonitorInfo m) { 
            ContextMenuStrip menu = new ContextMenuStrip(); 
            menu.Items.Add("重命名", null, (s, e) => { 
                InputBox input = new InputBox("重命名", "输入新名称:", m.Name); 
                if (input.ShowDialog() == DialogResult.OK) { 
                    _config.CustomNames[m.UniqueId] = input.ResultText; 
                    _config.Save(); 
                    _context.ReloadMonitorsSafe();
                    this.Close(); 
                } 
            }); 
            menu.Items.Add("隐藏", null, (s, e) => { 
                _config.HiddenMonitors.Add(m.UniqueId); 
                _config.Save(); 
                this.Close(); 
            }); 
            lbl.MouseClick += (s, e) => { if (e.Button == MouseButtons.Right) menu.Show(Cursor.Position); }; 
        }
        
        public void UpdateSlider(string id, int val) { 
            if (IsDisposed) return;
            if (_sliders.ContainsKey(id)) { 
                _sliders[id].Value = val; 
                _valLabels[id].Text = val + "%"; 
                return;
            }
            
            var allMonitors = _context.GetMonitors();
            for (int i = 0; i < allMonitors.Count; i++) {
                if (allMonitors[i].UniqueId == id) {
                    int visibleIndex = 0;
                    for (int j = 0; j < allMonitors.Count && j <= i; j++) {
                        if (!IsMonitorHidden(allMonitors[j], j)) {
                            if (j == i) {
                                var sliderKeys = _sliders.Keys.ToList();
                                if (visibleIndex < sliderKeys.Count) {
                                    string key = sliderKeys[visibleIndex];
                                    _sliders[key].Value = val;
                                    _valLabels[key].Text = val + "%";
                                }
                                return;
                            }
                            visibleIndex++;
                        }
                    }
                    return;
                }
            }
        }
    }

    // ================== CurveEditorForm (Visual Graph Version) ==================
    public class CurveEditorForm : DpiForm {
        private MonitorInfo _monitor;
        private AppConfig _config;
        private MyCustomApplicationContext? _context;
        private Dictionary<int, int> _points;
        private Dictionary<int, int> _savedPoints = new Dictionary<int, int>();
        private CurveGraphControl _graph;
        private ToolTip _tooltip;
        private bool _showMinMaxUnlock = false;
        private bool _isClosing = false;
        
        private Dictionary<int, int> GetCurveWithFallback() {
            if (_config.Curves.TryGetValue(_monitor.UniqueId, out var curve) && curve.Count >= 2) return curve;
            
            if (_monitor.UniqueId.StartsWith("DDC_") && _monitor.UniqueId.Contains("_H")) {
                string[] parts = _monitor.UniqueId.Split('_');
                if (parts.Length >= 4) {
                    string nameHash = parts[1];
                    string idxStr = parts[parts.Length - 1];

                    // 与主逻辑一致：优先采用旧别名中“唯一不同”的那条（最近一次编辑）
                    var editedCurve = _config.FindOutlierCurve(nameHash);
                    if (editedCurve != null) {
                        _config.Curves[_monitor.UniqueId] = editedCurve;
                        return editedCurve;
                    }

                    string oldId = $"DDC_{nameHash}_IDX_{idxStr}";
                    if (_config.Curves.TryGetValue(oldId, out var oldCurve) && oldCurve.Count >= 2) {
                        _config.Curves[_monitor.UniqueId] = oldCurve;
                        return oldCurve;
                    }
                    
                    var curveKeys = _config.Curves.Keys.ToList();
                    foreach (var curveId in curveKeys) {
                        if (curveId.StartsWith($"DDC_{nameHash}_H") && curveId != _monitor.UniqueId) {
                            var savedCurve = _config.Curves[curveId];
                            if (savedCurve.Count < 2) continue;
                            _config.Curves[_monitor.UniqueId] = savedCurve;
                            return savedCurve;
                        }
                    }
                }
            }
            return new Dictionary<int, int> { { 0, 0 }, { 100, 100 } };
        }
        
        public CurveEditorForm(MonitorInfo monitor, AppConfig config, MyCustomApplicationContext? context = null) {
            _monitor = monitor;
            _config = config;
            _context = context;
            _points = new Dictionary<int, int>(GetCurveWithFallback());
            _tooltip = new ToolTip();
            
            this.Size = new Size(1050, 850);
            this.BackColor = ThemeManager.Background;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "曲线编辑器";
            this.ForeColor = ThemeManager.Text;
            this.KeyPreview = true;
            
            this.HandleCreated += (s, e) => {
                Windows11Style.ApplyWindowStyle(this, ThemeManager.IsDarkMode, false);
            };
            
            // Main TableLayoutPanel
            TableLayoutPanel mainTable = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                RowCount = 3,
                ColumnCount = 1,
                BackColor = ThemeManager.Background
            };
            mainTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 130)); // Top panel with controls (increased from 120)
            mainTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // Graph
            mainTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));  // Bottom panel with description
            this.Controls.Add(mainTable);
            
            // Top panel - title and controls
            Panel topPanel = new Panel {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.Surface,
                Padding = new Padding(20, 15, 20, 10)  // Increased top padding from 10 to 15
            };
            mainTable.Controls.Add(topPanel, 0, 0);
            
            // Top panel layout
            TableLayoutPanel topTable = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 3,
                BackColor = ThemeManager.Surface
            };
            topTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 35)); // Title row (increased from 30)
            topTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 60)); // Controls row
            topTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));    // Checkboxes
            topTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100)); // Spacer
            topTable.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));    // Selected point + Save
            topPanel.Controls.Add(topTable);
            
            // Row 0: Title (spans all columns)
            Label title = new Label { 
                Text = $"编辑: {monitor.Name}", 
                AutoSize = true, 
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI Variable Display", 14),
                Dock = DockStyle.Left
            };
            topTable.Controls.Add(title, 0, 0);
            topTable.SetColumnSpan(title, 3);
            
            // Row 1: Controls - Left side (Checkboxes)
            FlowLayoutPanel leftControls = new FlowLayoutPanel {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                BackColor = ThemeManager.Surface,
                Dock = DockStyle.Left,
                Margin = new Padding(0, 15, 0, 0)
            };
            topTable.Controls.Add(leftControls, 0, 1);
            
            CheckBox chkPreview = new CheckBox {
                Text = "实时预览",
                AutoSize = true,
                ForeColor = ThemeManager.TextSecondary,
                Checked = false,
                Margin = new Padding(0, 5, 20, 0)
            };
            leftControls.Controls.Add(chkPreview);
            
            CheckBox chkUnlock = new CheckBox {
                Text = "解锁 0%/100%",
                AutoSize = true,
                ForeColor = ThemeManager.TextSecondary,
                Checked = false,
                Margin = new Padding(0, 5, 20, 0)
            };
            leftControls.Controls.Add(chkUnlock);
            
            // Row 1: Controls - Right side (Selected point + Save)
            FlowLayoutPanel rightControls = new FlowLayoutPanel {
                FlowDirection = FlowDirection.LeftToRight,
                AutoSize = true,
                BackColor = ThemeManager.Surface,
                Dock = DockStyle.Right,
                Margin = new Padding(0, 10, 0, 0)
            };
            topTable.Controls.Add(rightControls, 2, 1);
            
            Label lblSelected = new Label {
                Text = "选中节点:",
                AutoSize = true,
                ForeColor = ThemeManager.TextSecondary,
                Margin = new Padding(0, 8, 5, 0)
            };
            rightControls.Controls.Add(lblSelected);
            
            Label lblSelectedValue = new Label {
                Text = "无",
                AutoSize = true,
                ForeColor = ThemeManager.Text,
                Font = new Font("Segoe UI", 9, FontStyle.Bold),
                Margin = new Padding(0, 8, 20, 0)
            };
            rightControls.Controls.Add(lblSelectedValue);
            
            Win11Button saveBtn = new Win11Button { 
                Text = "保存并生效", 
                Size = new Size(120, 36),
                PillStyle = true,
                BackColor = ThemeManager.Accent
            };
            rightControls.Controls.Add(saveBtn);
            
            // Graph control
            _graph = new CurveGraphControl(_points, monitor, config) {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.Background
            };
            mainTable.Controls.Add(_graph, 0, 1);
            
            // Bottom panel - description and help
            Panel bottomPanel = new Panel {
                Dock = DockStyle.Fill,
                BackColor = ThemeManager.Surface,
                Padding = new Padding(20, 10, 20, 10)
            };
            mainTable.Controls.Add(bottomPanel, 0, 2);
            
            // Bottom layout
            TableLayoutPanel bottomTable = new TableLayoutPanel {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                BackColor = ThemeManager.Surface
            };
            bottomTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            bottomTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 22));
            bottomPanel.Controls.Add(bottomTable);
            
            // Description
            Label lblDesc = new Label {
                Text = "💡 输入亮度 = 软件界面显示值  |  输出亮度 = 显示器实际亮度",
                AutoSize = true,
                ForeColor = ThemeManager.TextSecondary,
                Font = new Font("Segoe UI", 9),
                Dock = DockStyle.Left
            };
            bottomTable.Controls.Add(lblDesc, 0, 0);
            
            // Help text
            Label lblInfo = new Label {
                Text = "🖱️ 点击选中/添加 | 拖拽移动 | Ctrl+↑↓调整输出 | Ctrl+←→调整输入 | Ctrl+Z撤销 | 右键删除",
                AutoSize = true,
                ForeColor = ThemeManager.Accent,
                Font = new Font("Segoe UI", 9),
                Dock = DockStyle.Left
            };
            bottomTable.Controls.Add(lblInfo, 0, 1);
            
            // Key event handler
            this.KeyPreview = true;
            this.KeyDown += (s, e) => {
                // Ctrl+Z for undo
                if (e.Control && e.KeyCode == Keys.Z) {
                    _graph.Undo();
                    // Update display after undo - check if selected point still exists
                    if (_graph.SelectedPoint.HasValue) {
                        int sx = _graph.SelectedPoint.Value;
                        if (_points.ContainsKey(sx)) {
                            lblSelectedValue.Text = $"输入{sx}% → 输出{_points[sx]}%";
                        } else {
                            lblSelectedValue.Text = "无";
                        }
                    } else {
                        lblSelectedValue.Text = "无";
                    }
                    e.Handled = true;
                    return;
                }
                
                // Arrow keys for adjusting selected point
                if (_graph.SelectedPoint.HasValue) {
                    int x = _graph.SelectedPoint.Value;
                    if (!_points.ContainsKey(x)) return;
                    
                    int y = _points[x];
                    bool isFixed = (x == 0 || x == 100);
                    
                    switch (e.KeyCode) {
                        case Keys.Up:
                            if (!isFixed || _showMinMaxUnlock) {
                                _graph.SaveStateForUndo();
                                y = Math.Min(100, y + 1);
                                _points[x] = y;
                                lblSelectedValue.Text = $"输入{x}% → 输出{y}%";
                                _graph.Invalidate();
                                if (_graph.EnablePreview) {
                                    _graph.ApplyPreview(x, y);
                                }
                            }
                            e.Handled = true;
                            break;
                        case Keys.Down:
                            if (!isFixed || _showMinMaxUnlock) {
                                _graph.SaveStateForUndo();
                                y = Math.Max(0, y - 1);
                                _points[x] = y;
                                lblSelectedValue.Text = $"输入{x}% → 输出{y}%";
                                _graph.Invalidate();
                                if (_graph.EnablePreview) {
                                    _graph.ApplyPreview(x, y);
                                }
                            }
                            e.Handled = true;
                            break;
                        case Keys.Left:
                            if (!isFixed) {
                                int newX = Math.Max(1, x - 1);
                                if (!_points.ContainsKey(newX)) {
                                    _graph.SaveStateForUndo();
                                    _points.Remove(x);
                                    _points[newX] = y;
                                    _graph.SetSelectedPoint(newX);
                                    lblSelectedValue.Text = $"输入{newX}% → 输出{y}%";
                                    _graph.Invalidate();
                                }
                            }
                            e.Handled = true;
                            break;
                        case Keys.Right:
                            if (!isFixed) {
                                int newX = Math.Min(99, x + 1);
                                if (!_points.ContainsKey(newX)) {
                                    _graph.SaveStateForUndo();
                                    _points.Remove(x);
                                    _points[newX] = y;
                                    _graph.SetSelectedPoint(newX);
                                    lblSelectedValue.Text = $"输入{newX}% → 输出{y}%";
                                    _graph.Invalidate();
                                }
                            }
                            e.Handled = true;
                            break;
                    }
                }
            };
            
            saveBtn.Click += (s, e) => {
                if (SaveCurve()) this.Close();
            };
            
            chkUnlock.CheckedChanged += (s, e) => {
                _showMinMaxUnlock = chkUnlock.Checked;
                _graph.ShowMinMaxEdit = _showMinMaxUnlock;
                _graph.Invalidate();
            };
            
            chkPreview.CheckedChanged += (s, e) => {
                _graph.EnablePreview = chkPreview.Checked;
            };
            
            _graph.PointSelected += (x, y) => {
                lblSelectedValue.Text = $"输入{x}% → 输出{y}%";
            };
            
            _graph.PointDeleted += (x) => {
                if (x != 0 && x != 100) {
                    _points.Remove(x);
                    lblSelectedValue.Text = "无";
                    _graph.Invalidate();
                }
            };
            
            _graph.PointAdded += (x, y) => {
                _points[x] = y;
                lblSelectedValue.Text = $"输入{x}% → 输出{y}%";
                _graph.Invalidate();
            };
            
            _graph.ActionUndone += () => {
                if (_graph.SelectedPoint.HasValue && _points.TryGetValue(_graph.SelectedPoint.Value, out int value)) {
                    lblSelectedValue.Text = $"输入{_graph.SelectedPoint.Value}% → 输出{value}%";
                } else {
                    lblSelectedValue.Text = "无";
                }
            };
            
            if (!_points.ContainsKey(0)) _points[0] = 0;
            if (!_points.ContainsKey(100)) _points[100] = 100;
            _savedPoints = new Dictionary<int, int>(_points);
        }

        /// <summary>
        /// 保存曲线：优先写到“当前”显示器 ID（句柄可能已经变化），并清理同名旧 ID，
        /// 避免出现“保存成功但主界面仍然读旧曲线”的情况。
        /// </summary>
        private bool SaveCurve()
        {
            EnsureEndpoints();

            string targetId = _monitor.UniqueId;
            if (_context != null) {
                var current = _context.FindMonitorByUniqueIdOrHash(_monitor.UniqueId);
                if (current != null) {
                    _monitor = current;
                    targetId = current.UniqueId;
                }
            }

            var newCurve = new Dictionary<int, int>(_points);
            _config.Curves[targetId] = newCurve;

            // 同步到同一显示器的所有历史 ID（旧版本用物理句柄生成 ID，唤醒后会留下大量别名）。
            // 否则下次迁移可能从某个旧别名读到过期曲线，表现为“保存后过一会儿又变回去”。
            if (targetId.StartsWith("DDC_")) {
                string[] parts = targetId.Split('_');
                if (parts.Length >= 4) {
                    string aliasPrefix = $"DDC_{parts[1]}_";
                    foreach (var key in _config.Curves.Keys.ToList()) {
                        if (key == targetId || !key.StartsWith(aliasPrefix)) continue;
                        _config.Curves[key] = new Dictionary<int, int>(_points);
                    }
                }
            }

            if (!_config.SaveChecked(out string error)) {
                MessageBox.Show(this, "曲线保存失败：" + error, "保存失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            _savedPoints = new Dictionary<int, int>(_points);

            // 立即按新曲线重新应用到硬件，用户能马上看到效果（关闭窗口时跳过，避免与重扫冲突）
            if (!_isClosing) {
                try { _context?.ReapplyBrightness(_monitor); } catch { }
            }
            return true;
        }

        private void EnsureEndpoints()
        {
            // 仅在曲线为空时补默认端点；解锁后用户移动过 0/100 节点时不要强行加回来
            if (_points.Count == 0) {
                _points[0] = 0;
                _points[100] = 100;
            }
        }

        private bool IsDirty()
        {
            if (_savedPoints.Count != _points.Count) return true;
            foreach (var kv in _points) {
                if (!_savedPoints.TryGetValue(kv.Key, out int saved) || saved != kv.Value) return true;
            }
            return false;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // 没点“保存并生效”直接关窗口时自动保存，避免修改丢失
            _isClosing = true;
            if (IsDirty() && !SaveCurve()) {
                _isClosing = false;
                e.Cancel = true;
                return;
            }
            base.OnFormClosing(e);
        }
    }
    
    // ================== Curve Graph Control ==================
    public class CurveGraphControl : Control {
        private Dictionary<int, int> _points;
        private MonitorInfo _monitor;
        private AppConfig _config;
        private int? _hoveredPoint = null;
        private int? _selectedPoint = null;
        private bool _isDragging = false;
        private Point _dragStartPos;
        private int _lastDragX = 0; // Store last drag position for preview
        private int _lastDragY = 0;
        private bool _dragMoved = false;      // 本次按下是否真的拖动过
        private bool _suppressClick = false;  // 拖拽结束后不要误触发“添加节点”
        // 自绘常量按控件 DPI 换算
        private int S(int px) => (int)Math.Round(px * DeviceDpi / 96f);
        private int PointRadius => S(6);
        private int HitRadius => S(12);
        private int DragThreshold => S(5);
        private int Pad => S(66);
        
        // Undo stack
        private Stack<Dictionary<int, int>> _undoStack = new Stack<Dictionary<int, int>>();
        private const int MaxUndoDepth = 20;
        
        public bool ShowMinMaxEdit { get; set; } = false;
        public bool EnablePreview { get; set; } = false;
        public int? SelectedPoint => _selectedPoint;
        public bool IsCapturingKey => _isDragging;
        
        public void SetSelectedPoint(int x)
        {
            if (_points.ContainsKey(x))
            {
                _selectedPoint = x;
                this.Invalidate();
            }
        }
        
        public event Action<int, int>? PointSelected;
        public event Action<int>? PointDeleted;
        public event Action<int, int>? PointAdded;
        public event Action? ActionUndone;
        
        public CurveGraphControl(Dictionary<int, int> points, MonitorInfo monitor, AppConfig config) {
            _points = points;
            _monitor = monitor;
            _config = config;
            this.DoubleBuffered = true;
            this.SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | 
                         ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            this.TabStop = true; // Enable keyboard focus
        }
        
        public void SaveStateForUndo() {
            // Save current state
            var stateCopy = new Dictionary<int, int>(_points);
            _undoStack.Push(stateCopy);
            
            // Limit stack size
            while (_undoStack.Count > MaxUndoDepth) {
                var temp = _undoStack.ToArray();
                _undoStack.Clear();
                for (int i = 1; i < temp.Length; i++) {
                    _undoStack.Push(temp[i]);
                }
            }
        }
        
        public void Undo() {
            if (_undoStack.Count > 0) {
                var previousState = _undoStack.Pop();
                _points.Clear();
                foreach (var kvp in previousState) {
                    _points[kvp.Key] = kvp.Value;
                }
                ActionUndone?.Invoke();
                this.Invalidate();
            }
        }
        
        public void ApplyPreview(int inputBrightness, int outputBrightness) {
            // Apply the brightness to show real-time preview
            if (_monitor.Type == MonitorType.WMI) {
                Task.Run(() => BrightnessController.SetBrightnessImmediate(_monitor, outputBrightness));
            } else {
                BrightnessController.SetBrightnessDebounced(_monitor, outputBrightness, 50);
            }
        }
        
        protected override void OnPaint(PaintEventArgs e) {
            base.OnPaint(e);
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            
            // Background
            g.Clear(BackColor);
            
            int width = this.Width - Pad * 2;
            int height = this.Height - Pad * 2;
            if (width <= 0 || height <= 0) return;
            int left = Pad;
            int top = Pad;
            int right = left + width;
            int bottom = top + height;
            
            // Draw grid
            using (Pen gridPen = new Pen(ThemeManager.IsDarkMode ? Color.FromArgb(60, 60, 60) : Color.FromArgb(220, 220, 220), 1))
            using (Pen axisPen = new Pen(ThemeManager.TextSecondary, 1))
            {
                // Grid lines every 10%
                for (int i = 0; i <= 10; i++) {
                    int x = left + (width * i / 10);
                    int y = bottom - (height * i / 10); // Y from bottom to top
                    
                    // Vertical grid
                    g.DrawLine(gridPen, x, top, x, bottom);
                    // Horizontal grid
                    g.DrawLine(gridPen, left, y, right, y);
                    
                    // Labels
                    string label = (i * 10).ToString();
                    using (Font font = new Font("Segoe UI", 8))
                    using (Brush brush = new SolidBrush(ThemeManager.TextSecondary)) {
                        // X axis labels (0-100 from left to right)
                        SizeF size = g.MeasureString(label, font);
                        g.DrawString(label, font, brush, x - size.Width / 2, bottom + S(5));
                        
                        // Y axis labels (0-100 from bottom to top)
                        size = g.MeasureString(label, font);
                        g.DrawString(label, font, brush, left - size.Width - S(5), y - size.Height / 2);
                    }
                }
                
                // Axes
                g.DrawLine(axisPen, left, top, left, bottom);
                g.DrawLine(axisPen, left, bottom, right, bottom);
            }
            
            // Draw axis titles
            using (Font titleFont = new Font("Segoe UI", 9, FontStyle.Bold))
            using (Brush titleBrush = new SolidBrush(ThemeManager.Text)) {
                // X axis title
                g.DrawString("输入亮度 (%)", titleFont, titleBrush, left + width / 2 - S(40), bottom + S(25));
                
                // Y axis title (rotated)
                g.TranslateTransform(S(15), top + height / 2);
                g.RotateTransform(-90);
                g.DrawString("输出亮度 (%)", titleFont, titleBrush, -S(40), 0);
                g.ResetTransform();
            }
            
            // Sort points for line drawing
            var sortedPoints = _points.OrderBy(p => p.Key).ToList();
            
            // Draw curve line
            if (sortedPoints.Count >= 2) {
                using (Pen curvePen = new Pen(ThemeManager.Accent, 2)) {
                    Point[] linePoints = sortedPoints.Select(p => {
                        int x = left + (width * p.Key / 100);
                        int y = bottom - (height * p.Value / 100);
                        return new Point(x, y);
                    }).ToArray();
                    
                    g.DrawCurve(curvePen, linePoints, 0.3f);
                }
            }
            
            // Draw points
            foreach (var point in sortedPoints) {
                int px = left + (width * point.Key / 100);
                int py = bottom - (height * point.Value / 100);
                bool isFixed = (point.Key == 0 || point.Key == 100);
                bool isHovered = (_hoveredPoint == point.Key);
                bool isSelected = (_selectedPoint == point.Key);
                
                // Point circle
                Color pointColor = isFixed && !ShowMinMaxEdit ? Color.Gray : ThemeManager.Accent;
                if (isSelected) pointColor = Color.Orange;
                
                using (Brush brush = new SolidBrush(pointColor))
                using (Pen pen = new Pen(isHovered ? Color.White : pointColor, isHovered ? 2 : 1)) {
                    int r = isHovered ? PointRadius + S(2) : PointRadius;
                    g.FillEllipse(brush, px - r, py - r, r * 2, r * 2);
                    g.DrawEllipse(pen, px - r, py - r, r * 2, r * 2);
                }
                
                // Value tooltip on hover
                if (isHovered || isSelected) {
                    using (Font font = new Font("Segoe UI", 9, FontStyle.Bold))
                    using (Brush brush = new SolidBrush(ThemeManager.Text)) {
                        string text = $"({point.Key}, {point.Value})";
                        SizeF size = g.MeasureString(text, font);
                        g.DrawString(text, font, brush, px - size.Width / 2, py - S(25));
                    }
                }
            }
            
            // Draw diagonal reference line (y=x)
            using (Pen refPen = new Pen(Color.FromArgb(100, ThemeManager.TextSecondary), 1) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash }) {
                g.DrawLine(refPen, left, bottom, right, top);
            }
        }
        
        private int? HitTestPoint(Point location)
        {
            int width = this.Width - Pad * 2;
            int height = this.Height - Pad * 2;
            if (width <= 0 || height <= 0) return null;

            int left = Pad;
            int bottom = Pad + height;

            foreach (var point in _points) {
                int px = left + (width * point.Key / 100);
                int py = bottom - (height * point.Value / 100);
                double dist = Math.Sqrt(Math.Pow(location.X - px, 2) + Math.Pow(location.Y - py, 2));
                if (dist <= HitRadius) return point.Key;
            }
            return null;
        }

        protected override void OnMouseMove(MouseEventArgs e) {
            base.OnMouseMove(e);
            
            int width = this.Width - Pad * 2;
            int height = this.Height - Pad * 2;
            if (width <= 0 || height <= 0) return;

            int left = Pad;
            int top = Pad;
            int bottom = top + height;
            
            int? newHovered = HitTestPoint(e.Location);
            
            if (_hoveredPoint != newHovered) {
                _hoveredPoint = newHovered;
                this.Cursor = _hoveredPoint.HasValue ? Cursors.Hand : Cursors.Default;
                this.Invalidate();
            }
            
            // Handle dragging
            if (_isDragging && _selectedPoint.HasValue && e.Button == MouseButtons.Left) {
                // Check if moved enough to start dragging (prevent accidental drags)
                double moveDist = Math.Sqrt(Math.Pow(e.X - _dragStartPos.X, 2) + Math.Pow(e.Y - _dragStartPos.Y, 2));
                if (moveDist < DragThreshold) return;
                
                bool isFixed = (_selectedPoint == 0 || _selectedPoint == 100);
                if (!isFixed || ShowMinMaxEdit) {
                    int newX = Math.Max(0, Math.Min(100, (e.X - left) * 100 / width));
                    int newY = Math.Max(0, Math.Min(100, (bottom - e.Y) * 100 / height));
                    int oldX = _selectedPoint.Value;

                    // 目标 X 上已有别的节点时不要覆盖（否则用户会看到节点“消失”）
                    if (newX != oldX && _points.ContainsKey(newX)) return;

                    _lastDragX = newX;
                    _lastDragY = newY;
                    _dragMoved = true;

                    _points.Remove(oldX);
                    _points[newX] = newY;
                    _selectedPoint = newX;
                    _hoveredPoint = newX;
                    
                    PointSelected?.Invoke(newX, newY);
                    this.Invalidate();
                }
            }
        }
        
        protected override void OnMouseDown(MouseEventArgs e) {
            base.OnMouseDown(e);
            this.Focus(); // Take focus for keyboard events

            _dragMoved = false;
            _suppressClick = false;

            // 点击时重新命中测试，避免依赖上一次 MouseMove 的 hover 结果
            int? hit = HitTestPoint(e.Location);
            _hoveredPoint = hit;

            if (hit.HasValue) {
                _selectedPoint = hit;
                if (e.Button == MouseButtons.Left) {
                    _isDragging = true;
                    _dragStartPos = e.Location;
                    // Save state for undo when starting to drag
                    SaveStateForUndo();
                }
                PointSelected?.Invoke(_selectedPoint.Value, _points[_selectedPoint.Value]);
                this.Invalidate();
            } else {
                _selectedPoint = null;
                _isDragging = false;
                this.Invalidate();
            }
        }
        
        protected override void OnMouseUp(MouseEventArgs e) {
            base.OnMouseUp(e);
            
            if (_isDragging) {
                // 撤销点在 MouseDown 时已经压栈，这里只处理预览
                if (EnablePreview && _dragMoved) {
                    ApplyPreview(_lastDragX, _lastDragY);
                }
                // 拖拽结束后的 MouseClick 不应该再当作“空白处添加节点”
                if (_dragMoved) _suppressClick = true;
            }
            
            _isDragging = false;
        }
        
        protected override void OnMouseClick(MouseEventArgs e) {
            base.OnMouseClick(e);

            if (_suppressClick) {
                _suppressClick = false;
                return;
            }
            
            if (e.Button == MouseButtons.Right && _hoveredPoint.HasValue) {
                bool isFixed = (_hoveredPoint == 0 || _hoveredPoint == 100);
                if (!isFixed) {
                    SaveStateForUndo();
                    PointDeleted?.Invoke(_hoveredPoint.Value);
                }
            }
            else if (e.Button == MouseButtons.Left && !_hoveredPoint.HasValue && !_isDragging) {
                // Left click on empty space - add new point
                int width = this.Width - Pad * 2;
                int height = this.Height - Pad * 2;
                if (width <= 0 || height <= 0) return;

                int left = Pad;
                int top = Pad;
                int bottom = top + height;
                
                // Calculate grid position
                int gridX = Math.Max(0, Math.Min(100, (e.X - left) * 100 / width));
                int gridY = Math.Max(0, Math.Min(100, (bottom - e.Y) * 100 / height));
                
                // Snap to nearest 5 for easier use
                gridX = (gridX / 5) * 5;
                gridY = (gridY / 5) * 5;
                
                // Don't add if too close to existing point or at boundaries (unless unlocked)
                if (gridX > 0 && gridX < 100) {
                    bool tooClose = false;
                    foreach (var pt in _points) {
                        if (Math.Abs(pt.Key - gridX) < 5) {
                            tooClose = true;
                            break;
                        }
                    }
                    
                    if (!tooClose) {
                        SaveStateForUndo();
                        PointAdded?.Invoke(gridX, gridY);
                    }
                }
            }
        }

        protected override void OnDpiChangedAfterParent(EventArgs e)
        {
            base.OnDpiChangedAfterParent(e);
            this.Invalidate();
        }
    }

    // ================== InputBox ==================
    public class InputBox : DpiForm {
        public string ResultText { get; private set; } = "";
        
        public InputBox(string title, string prompt, string defaultText) {
            this.Size = new Size(380, 200);
            this.Text = title;
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.BackColor = ThemeManager.Background;
            this.ForeColor = ThemeManager.Text;
            
            this.HandleCreated += (s, e) => {
                Windows11Style.ApplyWindowStyle(this, ThemeManager.IsDarkMode, false);
            };
            
            Label l = new Label { 
                Text = prompt, 
                Top = 20, 
                Left = 24, 
                AutoSize = true,
                ForeColor = ThemeManager.Text
            };
            
            TextBox t = new TextBox { 
                Text = defaultText, 
                Top = 50, 
                Left = 24, 
                Width = 320,
                BackColor = ThemeManager.Surface,
                ForeColor = ThemeManager.Text,
                BorderStyle = BorderStyle.FixedSingle
            };
            
            Win11Button b = new Win11Button { 
                Text = "确定", 
                Top = 100, 
                Left = 250, 
                Size = new Size(100, 36),
                PillStyle = true,
                DialogResult = DialogResult.OK
            };
            b.Click += (s, e) => { ResultText = t.Text; this.Close(); };
            
            this.Controls.AddRange(new Control[] { l, t, b });
            this.AcceptButton = b;
        }
    }

    // ================== Hotkey Capture Box ==================
    public class HotkeyCaptureBox : TextBox
    {
        private bool _isCapturing = false;
        private string _hotkey = "";
        
        public string Hotkey
        {
            get => _hotkey;
            set
            {
                _hotkey = value;
                this.Text = string.IsNullOrEmpty(value) ? "点击此处按快捷键..." : value;
            }
        }
        
        public event Action<string>? HotkeyChanged;
        
        public HotkeyCaptureBox()
        {
            this.ReadOnly = true;
            this.Text = "点击此处按快捷键...";
            this.BackColor = ThemeManager.Surface;
            this.ForeColor = ThemeManager.Text;
            this.BorderStyle = BorderStyle.FixedSingle;
            this.Cursor = Cursors.Hand;
            
            this.Enter += (s, e) => StartCapture();
            this.Leave += (s, e) => StopCapture();
            this.KeyDown += HotkeyCaptureBox_KeyDown;
            this.KeyUp += HotkeyCaptureBox_KeyUp;
        }
        
        private void StartCapture()
        {
            _isCapturing = true;
            this.Text = "请按下快捷键...";
            this.BackColor = Color.FromArgb(60, 60, 80);
        }
        
        private void StopCapture()
        {
            _isCapturing = false;
            this.Text = string.IsNullOrEmpty(_hotkey) ? "点击此处按快捷键..." : _hotkey;
            this.BackColor = ThemeManager.Surface;
        }
        
        private void HotkeyCaptureBox_KeyDown(object? sender, KeyEventArgs e)
        {
            if (!_isCapturing) return;
            
            e.Handled = true;
            e.SuppressKeyPress = true;
            
            // Build hotkey string
            List<string> parts = new List<string>();
            
            if (e.Control) parts.Add("Ctrl");
            if (e.Alt) parts.Add("Alt");
            if (e.Shift) parts.Add("Shift");
            
            // Get the key (ignore modifiers)
            Keys keyCode = e.KeyCode;
            if (keyCode != Keys.ControlKey && keyCode != Keys.ShiftKey && keyCode != Keys.Menu &&
                keyCode != Keys.LControlKey && keyCode != Keys.RControlKey &&
                keyCode != Keys.LShiftKey && keyCode != Keys.RShiftKey &&
                keyCode != Keys.LMenu && keyCode != Keys.RMenu)
            {
                string keyName = keyCode.ToString();
                
                // Convert function keys
                if (keyCode >= Keys.F1 && keyCode <= Keys.F24)
                {
                    parts.Add(keyName);
                }
                // Convert number keys
                else if (keyCode >= Keys.D0 && keyCode <= Keys.D9)
                {
                    parts.Add(keyName.Replace("D", ""));
                }
                // Convert letter keys
                else if (keyCode >= Keys.A && keyCode <= Keys.Z)
                {
                    parts.Add(keyName);
                }
                // Other allowed keys
                else if (keyCode == Keys.Space)
                {
                    parts.Add("Space");
                }
                else if (keyCode == Keys.Up || keyCode == Keys.Down || keyCode == Keys.Left || keyCode == Keys.Right)
                {
                    parts.Add(keyName);
                }
                else if (keyCode == Keys.PageUp || keyCode == Keys.PageDown)
                {
                    parts.Add(keyName);
                }
                else if (keyCode == Keys.Home || keyCode == Keys.End)
                {
                    parts.Add(keyName);
                }
                else if (keyCode == Keys.Insert || keyCode == Keys.Delete)
                {
                    parts.Add(keyName);
                }
                else if (keyCode == Keys.Oemtilde)
                {
                    parts.Add("`");
                }
                else if (keyCode == Keys.OemMinus)
                {
                    parts.Add("-");
                }
                else if (keyCode == Keys.Oemplus)
                {
                    parts.Add("=");
                }
                else if (keyCode == Keys.OemOpenBrackets)
                {
                    parts.Add("[");
                }
                else if (keyCode == Keys.OemCloseBrackets)
                {
                    parts.Add("]");
                }
                else if (keyCode == Keys.OemPipe)
                {
                    parts.Add("\\");
                }
                else if (keyCode == Keys.OemSemicolon)
                {
                    parts.Add(";");
                }
                else if (keyCode == Keys.OemQuotes)
                {
                    parts.Add("'");
                }
                else if (keyCode == Keys.Oemcomma)
                {
                    parts.Add(",");
                }
                else if (keyCode == Keys.OemPeriod)
                {
                    parts.Add(".");
                }
                else if (keyCode == Keys.OemQuestion)
                {
                    parts.Add("/");
                }
                
                if (parts.Count > 0)
                {
                    _hotkey = string.Join("+", parts);
                    this.Text = _hotkey;
                    HotkeyChanged?.Invoke(_hotkey);
                    
                    // Stop capturing after valid key
                    this.Parent?.Focus();
                }
            }
        }
        
        private void HotkeyCaptureBox_KeyUp(object? sender, KeyEventArgs e)
        {
            if (!_isCapturing) return;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }
    }
}


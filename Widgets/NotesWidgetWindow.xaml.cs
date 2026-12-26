using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;

namespace IOSClockWidget.Widgets
{
    public partial class NotesWidgetWindow : Window
    {
        private readonly AppSettings _settings;
        private readonly Action _onCustomize;
        private readonly Action _onHide;
        private bool _isInitializing = true;

        public NotesWidgetWindow(AppSettings settings, Action onCustomize, Action onHide)
        {
            InitializeComponent();
            _settings = settings;
            _onCustomize = onCustomize;
            _onHide = onHide;
            LocationChanged += Window_LocationChanged;
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            ApplySettings();
            Win32GlassHelper.RestorePosition(
                this,
                _settings.NotesX,
                _settings.NotesY,
                SystemParameters.PrimaryScreenWidth - Width - 32,
                408
            );
            _isInitializing = false;
        }

        public void ApplySettings()
        {
            Win32GlassHelper.ApplyCardStyle(this, CardBorder, _settings);
            TitleText.Foreground = Win32GlassHelper.GetAccentBrush(_settings);
            RenderItems();
        }

        public void ResetPosition()
        {
            Win32GlassHelper.RestorePosition(
                this, -1, -1,
                SystemParameters.PrimaryScreenWidth - Width - 32,
                408
            );
            _settings.NotesX = Left;
            _settings.NotesY = Top;
        }

        private void RenderItems()
        {
            ItemsPanel.Children.Clear();
            int pending = _settings.NotesItems.Count(n => !n.IsDone);
            CountText.Text = pending.ToString();

            for (int i = 0; i < _settings.NotesItems.Count; i++)
            {
                var item = _settings.NotesItems[i];
                var row = new Grid { Margin = new Thickness(0, 2, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                var textBlock = new TextBlock
                {
                    Text = item.Text,
                    Foreground = item.IsDone
                        ? new SolidColorBrush(Color.FromArgb(120, 255, 255, 255))
                        : Brushes.White,
                    FontSize = 11.5,
                    TextWrapping = TextWrapping.Wrap,
                    TextDecorations = item.IsDone ? TextDecorations.Strikethrough : null
                };

                var check = new CheckBox
                {
                    IsChecked = item.IsDone,
                    Content = textBlock,
                    VerticalContentAlignment = VerticalAlignment.Center
                };
                check.Checked += (s, e) => { item.IsDone = true; _settings.Save(); RenderItems(); };
                check.Unchecked += (s, e) => { item.IsDone = false; _settings.Save(); RenderItems(); };

                var delBtn = new Button
                {
                    Content = "×",
                    Width = 20,
                    Height = 20,
                    Background = Brushes.Transparent,
                    Foreground = new SolidColorBrush(Color.FromArgb(130, 255, 255, 255)),
                    BorderThickness = new Thickness(0),
                    FontSize = 12,
                    Cursor = Cursors.Hand,
                    VerticalAlignment = VerticalAlignment.Center,
                    ToolTip = "Delete"
                };
                delBtn.Click += (s, e) => { _settings.NotesItems.Remove(item); _settings.Save(); RenderItems(); };

                Grid.SetColumn(check, 0);
                Grid.SetColumn(delBtn, 1);
                row.Children.Add(check);
                row.Children.Add(delBtn);

                ItemsPanel.Children.Add(row);
            }
        }

        private void AddNote()
        {
            string text = NewNoteInput.Text.Trim();
            if (string.IsNullOrEmpty(text)) return;

            _settings.NotesItems.Add(new NoteItem { Text = text, IsDone = false });
            NewNoteInput.Text = string.Empty;
            _settings.Save();
            RenderItems();
        }

        private void AddNote_Click(object sender, RoutedEventArgs e) => AddNote();

        private void NewNoteInput_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                AddNote();
                e.Handled = true;
            }
        }

        private void ClearDone_Click(object sender, RoutedEventArgs e)
        {
            _settings.NotesItems.RemoveAll(n => n.IsDone);
            _settings.Save();
            RenderItems();
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ChangedButton == MouseButton.Left &&
                e.OriginalSource is not TextBox &&
                e.OriginalSource is not Button &&
                e.OriginalSource is not CheckBox)
            {
                try { DragMove(); } catch { }
            }
        }

        private void Window_LocationChanged(object? sender, EventArgs e)
        {
            if (_isInitializing) return;
            _settings.NotesX = Left;
            _settings.NotesY = Top;
            _settings.Save();
        }

        private void Customize_Click(object sender, RoutedEventArgs e) => _onCustomize();
        private void Hide_Click(object sender, RoutedEventArgs e) => _onHide();
    }
}

using System;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace GnomeBar
{
    internal sealed class CalendarPopup : PopupWindow
    {
        private readonly TextBlock _title;
        private readonly UniformGrid _days;
        private DateTime _month;
        private DateTime _selected;

        public CalendarPopup()
            : base(320)
        {
            _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _selected = DateTime.Today;

            StackPanel body = new StackPanel();

            Grid header = new Grid();
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            Border previous = Theme.Clickable(
                Theme.Fluent("\uE76B", 12, Theme.TextBrush),
                delegate { ChangeMonth(-1); },
                new Thickness(7, 4, 7, 4), 7);
            previous.ToolTip = "Previous month";
            Grid.SetColumn(previous, 0);
            header.Children.Add(previous);

            _title = Theme.TextBlock("", 15, FontWeights.SemiBold, Theme.TextBrush);
            _title.HorizontalAlignment = HorizontalAlignment.Center;
            Grid.SetColumn(_title, 1);
            header.Children.Add(_title);

            Border next = Theme.Clickable(
                Theme.Fluent("\uE76C", 12, Theme.TextBrush),
                delegate { ChangeMonth(1); },
                new Thickness(7, 4, 7, 4), 7);
            next.ToolTip = "Next month";
            Grid.SetColumn(next, 2);
            header.Children.Add(next);

            body.Children.Add(header);
            body.Children.Add(MakeWeekdayHeader());

            _days = new UniformGrid();
            _days.Columns = 7;
            _days.Rows = 6;
            _days.Margin = new Thickness(0, 4, 0, 6);
            body.Children.Add(_days);

            Border footerLine = new Border();
            footerLine.Height = 1;
            footerLine.Background = Theme.DividerBrush;
            footerLine.Margin = new Thickness(0, 0, 0, 10);
            body.Children.Add(footerLine);

            Grid footer = new Grid();
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            footer.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            TextBlock today = Theme.TextBlock(DateTime.Today.ToString("dddd, MMMM d", CultureInfo.CurrentCulture),
                11, FontWeights.Normal, Theme.MutedBrush);
            Grid.SetColumn(today, 0);
            footer.Children.Add(today);

            Border open = Theme.Clickable(
                Theme.TextBlock("Open Calendar", 11, FontWeights.SemiBold, Theme.AccentBrush),
                delegate
                {
                    Dismiss();
                    try
                    {
                        Theme.OpenUri("outlookcal:");
                    }
                    catch
                    {
                        Theme.OpenUri("ms-clock:");
                    }
                },
                new Thickness(6, 3, 6, 3), 6);
            Grid.SetColumn(open, 1);
            footer.Children.Add(open);
            body.Children.Add(footer);

            SetBody(body);
            Refresh();
        }

        private static UIElement MakeWeekdayHeader()
        {
            string[] names = new string[] { "Mo", "Tu", "We", "Th", "Fr", "Sa", "Su" };
            UniformGrid header = new UniformGrid();
            header.Columns = 7;
            header.Margin = new Thickness(0, 10, 0, 0);

            for (int i = 0; i < names.Length; i++)
            {
                TextBlock label = Theme.TextBlock(names[i], 10, FontWeights.SemiBold, Theme.MutedBrush);
                label.HorizontalAlignment = HorizontalAlignment.Center;
                header.Children.Add(label);
            }

            return header;
        }

        protected override void OnShown()
        {
            _month = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            _selected = DateTime.Today;
            Refresh();
        }

        private void ChangeMonth(int delta)
        {
            _month = _month.AddMonths(delta);
            Refresh();
        }

        private void Refresh()
        {
            _title.Text = _month.ToString("MMMM yyyy", CultureInfo.CurrentCulture);
            _days.Children.Clear();

            DateTime first = _month;
            int offset = ((int)first.DayOfWeek + 6) % 7;
            DateTime start = first.AddDays(-offset);

            for (int i = 0; i < 42; i++)
            {
                DateTime date = start.AddDays(i);
                _days.Children.Add(MakeDayCell(date));
            }
        }

        private UIElement MakeDayCell(DateTime date)
        {
            bool inMonth = date.Month == _month.Month && date.Year == _month.Year;
            bool isToday = date.Date == DateTime.Today;
            bool isSelected = date.Date == _selected.Date;

            Grid cell = new Grid();
            cell.Height = 34;
            cell.Background = Brushes.Transparent;
            cell.Cursor = Cursors.Hand;

            Border circle = new Border();
            circle.Width = 30;
            circle.Height = 28;
            circle.CornerRadius = new CornerRadius(9);
            circle.HorizontalAlignment = HorizontalAlignment.Center;
            circle.VerticalAlignment = VerticalAlignment.Center;
            circle.Background = Brushes.Transparent;

            Brush foreground = inMonth ? Theme.TextBrush : Theme.MutedBrush;
            if (isToday)
            {
                circle.Background = Theme.AccentBrush;
                foreground = Theme.OnAccentBrush;
            }
            else if (isSelected)
            {
                circle.Background = new SolidColorBrush(Color.FromArgb(0x30, 0x89, 0xB4, 0xFA));
                foreground = Theme.AccentBrush;
            }
            else if (date.DayOfWeek == DayOfWeek.Saturday || date.DayOfWeek == DayOfWeek.Sunday)
            {
                foreground = inMonth ? Theme.MutedBrush : Theme.DividerBrush;
            }

            TextBlock text = Theme.TextBlock(date.Day.ToString(CultureInfo.InvariantCulture),
                11.5, isToday ? FontWeights.Bold : FontWeights.Normal, foreground);
            text.HorizontalAlignment = HorizontalAlignment.Center;
            circle.Child = text;
            cell.Children.Add(circle);

            if (!isToday)
            {
                Brush idle = circle.Background;
                cell.MouseEnter += delegate { circle.Background = Theme.HoverBrush; };
                cell.MouseLeave += delegate { circle.Background = idle; };
            }

            cell.MouseLeftButtonUp += delegate
            {
                _selected = date;
                if (!inMonth)
                {
                    _month = new DateTime(date.Year, date.Month, 1);
                }
                Refresh();
            };

            return cell;
        }
    }
}

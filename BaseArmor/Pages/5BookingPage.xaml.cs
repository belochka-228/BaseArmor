using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.IO;

namespace BaseArmor.Pages
{
    /// <summary>
    /// Логика взаимодействия для _5BookingPage.xaml
    /// </summary>
    public partial class _5BookingPage : Page
    {
        private DiningTable svobodstol = null;

        public _5BookingPage()
        {
            InitializeComponent();
            Loaded += Page_Loaded;
        }

        private void Page_Loaded(object sender, RoutedEventArgs e)
        {
            if (UserData.CurrentUser == null)
            {
                MessageBox.Show("Пользователь не авторизован. Войдите заново.");
                NavigationService?.Navigate(new _1LoginPage());
                return;
            }

            if (UserData.SelectedRestaurant == null || UserData.SelectedHall == null)
            {
                MessageBox.Show("Не выбран ресторан или зал");
                NavigationService?.Navigate(new _3RestoranPage());
                return;
            }

            LoadInfo();
        }

        private void LoadInfo()
        {
            var r = UserData.SelectedRestaurant;
            var h = UserData.SelectedHall;

            txtRestaurantName.Text = r.name;
            txtRestaurantAddress.Text = $"Адрес: {r.address}";
            txtRestaurantRating.Text = $"Рейтинг: {r.rating}";
            txtRestaurantCheck.Text = $"Средний чек: {r.average_check} ₽";
            txtRestaurantDescription.Text = r.description;

            LoadImageSafe(imgRestaurant, r.photo_url);

            txtHallName.Text = h.name;
            txtHallDeposit.Text = h.has_deposit
                ? (h.deposit_amount.HasValue ? $"Депозит: {h.deposit_amount.Value:0.##} ₽" : "Депозит: Да")
                : "Депозит: Нет";
            txtHallCapacity.Text = $"Вместимость: {h.capacity} чел.";
            txtHallDescription.Text = h.description;

            LoadImageSafe(imgHall, h.photo_url);
        }
        private void LoadImageSafe(Image imageControl, string photoUrl)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(photoUrl))
                {
                    imageControl.Source = null;
                    return;
                }

                string fileName = System.IO.Path.GetFileName(photoUrl);
                imageControl.Source = new BitmapImage(new Uri($"pack://application:,,,/Images/{fileName}"));
            }
            catch
            {
                imageControl.Source = null;
            }
        }
        private void ResetFoundTable()
        {
            if (svobodstol != null || !string.IsNullOrEmpty(SvobodStol.Text))
            {
                svobodstol = null;
                SvobodStol.Text = "";
                btnBook.Content = "Забронировать";
            }
        }
        private void dpDate_SelectedDateChanged(object sender, SelectionChangedEventArgs e)
        {
            ResetFoundTable();
        }
        private void txtTime_TextChanged(object sender, TextChangedEventArgs e)
        {
            txtTimeHint.Visibility = string.IsNullOrEmpty(txtTime.Text) ? Visibility.Visible : Visibility.Collapsed;
            ResetFoundTable();
        }

        private void txtTimeHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            txtTime.Focus();
        }

        private void txtEndTime_TextChanged(object sender, TextChangedEventArgs e)
        {
            txtEndTimeHint.Visibility = string.IsNullOrEmpty(txtEndTime.Text)
                ? Visibility.Visible : Visibility.Collapsed;
            ResetFoundTable();
        }

        private void txtEndTimeHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            txtEndTime.Focus();
        }

        private void txtGuests_TextChanged(object sender, TextChangedEventArgs e)
        {
            txtGuestsHint.Visibility = string.IsNullOrEmpty(txtGuests.Text) ? Visibility.Visible : Visibility.Collapsed;
            ResetFoundTable();
        }

        private void txtGuestsHint_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
        {
            txtGuests.Focus();
        }

        private bool TryGetValidBookingInput(out DateTime startDateTime, out DateTime endDateTime, out int guest)
        {
            startDateTime = default;
            endDateTime = default;
            guest = 0;

            if (string.IsNullOrWhiteSpace(txtTime.Text) || dpDate.SelectedDate == null
                || string.IsNullOrWhiteSpace(txtEndTime.Text) || string.IsNullOrWhiteSpace(txtGuests.Text))
            {
                MessageBox.Show("Заполните дату, время начала, время окончания и количество гостей!");
                return false;
            }

            if (!TimeSpan.TryParse(txtTime.Text, out TimeSpan startTime))
            {
                MessageBox.Show("Неверный формат времени начала, пример 18:00");
                return false;
            }

            if (!TimeSpan.TryParse(txtEndTime.Text, out TimeSpan endTime))
            {
                MessageBox.Show("Неверный формат времени окончания, пример 21:00");
                return false;
            }

            if (!int.TryParse(txtGuests.Text, out guest) || guest <= 0)
            {
                MessageBox.Show("Неверно введено количество гостей!");
                return false;
            }

            if (UserData.SelectedHall.capacity.HasValue && guest > UserData.SelectedHall.capacity.Value)
            {
                MessageBox.Show($"Зал вмещает не более {UserData.SelectedHall.capacity} человек!");
                return false;
            }

            startDateTime = dpDate.SelectedDate.Value.Date + startTime;
            endDateTime = dpDate.SelectedDate.Value.Date + endTime;

            if (endDateTime <= startDateTime)
            {
                MessageBox.Show("Время окончания должно быть позже времени начала.");
                return false;
            }

            if (startDateTime < DateTime.Now)
            {
                MessageBox.Show("Нельзя забронировать в прошлом!");
                return false;
            }

            return true;
        }

        private void Book_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetValidBookingInput(out DateTime startDateTime, out DateTime endDateTime, out int guest))
                return;

            if (svobodstol != null)
            {
                var booking = new Booking
                {
                    user_id = UserData.CurrentUser.id,
                    table_id = svobodstol.id,
                    start_datatime = startDateTime,
                    end_datatime = endDateTime,
                    guests_count = guest,
                    status_id = 1,
                    comment = txtComment.Text
                };
                Core.Context.Booking.Add(booking);
                Core.Context.SaveChanges();

                svobodstol = null;

                if (UserData.SelectedHall.has_deposit)
                {
                    decimal depositAmount = UserData.SelectedHall.deposit_amount ?? 1500m;

                    var depozit = new Deposit
                    {
                        id = booking.id,
                        amount = depositAmount,
                        status_id = 1,
                        method_id = 1,
                        payment_date = DateTime.Now
                    };
                    Core.Context.Deposit.Add(depozit);
                    Core.Context.SaveChanges();

                    UserData.CurrentDepozit = depozit;

                    MessageBox.Show($"Бронь успешно создана, требуется оплата депозита ({depositAmount:0.##} ₽)!");
                    NavigationService?.Navigate(new _9DepozitPay());
                }
                else
                {
                    MessageBox.Show("Бронь успешно создана!");
                    NavigationService?.Navigate(new _6UseProfPage());
                }
                return;
            }

            var existingWaitlist = Core.Context.Waitlist.FirstOrDefault(w => w.user_id == UserData.CurrentUser.id
                            && w.restaurant_id == UserData.SelectedRestaurant.id && w.desired_datetime == startDateTime);

            if (existingWaitlist != null)
            {
                MessageBox.Show("Вы уже в листе ожидания на это время.");
                return;
            }

            var waitlist = new Waitlist
            {
                user_id = UserData.CurrentUser.id,
                restaurant_id = UserData.SelectedRestaurant.id,
                hall_id = UserData.SelectedHall.id,
                guests_count = guest,
                desired_datetime = startDateTime
            };
            Core.Context.Waitlist.Add(waitlist);
            Core.Context.SaveChanges();

            MessageBox.Show("Вы добавлены в лист ожидания.");
            NavigationService?.Navigate(new _6UseProfPage());
        }

        private void BtnPoiskStolikov_Click(object sender, RoutedEventArgs e)
        {
            if (!TryGetValidBookingInput(out DateTime startDateTime, out DateTime endDateTime, out int guest))
                return;

            var userBookings = Core.Context.Booking.Where(b => b.user_id == UserData.CurrentUser.id).Where(b => b.status_id == 1 || b.status_id == 2).ToList();

            var overlap = userBookings.Any(b => b.start_datatime < endDateTime
                && b.end_datatime > startDateTime);

            if (overlap)
            {
                MessageBox.Show("У вас уже есть бронь на это время. Нельзя быть в двух местах одновременно.");
                return;
            }

            var allBooking = Core.Context.Booking.Where(b => b.status_id == 1 || b.status_id == 2).ToList();
            var busyTableIds = allBooking.Where(b => b.start_datatime < endDateTime && b.end_datatime > startDateTime)
                .Select(b => b.table_id).ToList();

            var availableTables = Core.Context.DiningTable.Where(t => t.hall_id == UserData.SelectedHall.id)
                .Where(t => !busyTableIds.Contains(t.id)).Where(t => t.TypeTable.count_sit >= guest).Where(t => t.is_active == true).ToList();

            SvobodStol.Text = availableTables.Count.ToString();

            if (availableTables.Count > 0)
            {
                svobodstol = availableTables.First();
                btnBook.Content = "Забронировать";
                MessageBox.Show($"Найдено {availableTables.Count} свободных столов. Можно бронировать.");
            }
            else
            {
                svobodstol = null;
                btnBook.Content = "В лист ожидания";
                MessageBox.Show("Свободных столов нет. Нажмите «В лист ожидания» — как появится столик, будет отображено в профиле.");
            }
        }

        private void OtmenaBroni_Click(object sender, RoutedEventArgs e)
        {
            svobodstol = null;
            SvobodStol.Text = "";
            MessageBox.Show("Поиск сброшен.");
            UserData.SelectedRestaurant = null;
            UserData.SelectedHall = null;
            NavigationService?.Navigate(new _3RestoranPage());
        }
    }
}

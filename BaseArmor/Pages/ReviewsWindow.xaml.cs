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
using System.Windows.Shapes;

namespace BaseArmor.Pages
{
    /// <summary>
    /// Логика взаимодействия для ReviewsWindow.xaml
    /// </summary>
    public partial class ReviewsWindow : Window
    {
        private int _restaurantId;

        public ReviewsWindow(int restaurantId)
        {
            InitializeComponent();
            _restaurantId = restaurantId;
            try
            {
                LoadReviews();
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка загрузки отзывов:\n{ex.Message}\n\n{ex.InnerException?.Message}");
                Close();
            }
        }

        private void LoadReviews()
        {
            var restaurant = Core.Context.Restaurants.FirstOrDefault(r => r.id == _restaurantId);
            if (restaurant == null) { Close(); return; }

            txtHeader.Text = $"Отзывы: {restaurant.name} (рейтинг {restaurant.rating:0.0})";

            var reviews = Core.Context.Reviews
                .Where(r => r.restaurant_id == _restaurantId)
                .OrderByDescending(r => r.created_date)
                .ToList()
                .Select(r => new
                {
                    UserName = $"{r.Users.last_name} {r.Users.first_name}",
                    RatingText = new string('★', r.rating) + new string('☆', 5 - r.rating),
                    Comment = string.IsNullOrWhiteSpace(r.comment) ? "(без комментария)" : r.comment,
                    CreatedText = r.created_date.ToString("dd.MM.yyyy HH:mm")
                })
                .ToList();

            LstReviews.ItemsSource = reviews;

            // Может ли текущий пользователь оставить отзыв
            if (UserData.CurrentUser == null)
            {
                PnlAdd.Visibility = Visibility.Collapsed;
                return;
            }

            bool visited = Core.Context.Booking.Any(b =>
                b.user_id == UserData.CurrentUser.id &&
                b.status_id == 4 &&   // Завершено
                b.DiningTable.Halls.restaurant_id == _restaurantId);

            bool alreadyReviewed = Core.Context.Reviews.Any(r =>
                r.user_id == UserData.CurrentUser.id &&
                r.restaurant_id == _restaurantId);

            PnlAdd.Visibility = (visited && !alreadyReviewed)
                ? Visibility.Visible
                : Visibility.Collapsed;
        }

        private void BtnSendReview_Click(object sender, RoutedEventArgs e)
        {
            if (CmbRating.SelectedIndex < 0) return;

            int rating = 5 - CmbRating.SelectedIndex; // 5,4,3,2,1

            var review = new Reviews
            {
                user_id = UserData.CurrentUser.id,
                restaurant_id = _restaurantId,
                rating = rating,
                comment = TxtComment.Text.Trim(),
                created_date = DateTime.Now
            };
            Core.Context.Reviews.Add(review);
            Core.Context.SaveChanges();

            Core.RecalculateRestaurantRating(_restaurantId);

            MessageBox.Show("Спасибо за отзыв!");
            LoadReviews();
        }

        private void BtnClose_Click(object sender, RoutedEventArgs e) => Close();
    }
}

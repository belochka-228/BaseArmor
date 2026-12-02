using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace BaseArmor
{
    public static class Core
    {
        public static ArmorBaseEntities Context = new ArmorBaseEntities();

        public static void RecalculateRestaurantRating(int restaurantId)
        {
            var restaurant = Context.Restaurants.FirstOrDefault(r => r.id == restaurantId);
            if (restaurant == null) return;

            var reviews = Context.Reviews.Where(r => r.restaurant_id == restaurantId).ToList();

            restaurant.rating = reviews.Count == 0
                ? 0f
                : (float)Math.Round(reviews.Average(r => (double)r.rating), 1);

            Context.SaveChanges();
        }

        public static void RecalculateAllRatings()
        {
            var restaurantIds = Context.Restaurants.Select(r => r.id).ToList();
            foreach (var id in restaurantIds)
            {
                RecalculateRestaurantRating(id);
            }
        }
    }
}


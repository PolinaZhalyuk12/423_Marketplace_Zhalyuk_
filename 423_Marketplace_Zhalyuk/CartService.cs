using System.Collections.Generic;

namespace _423_Marketplace_Zhalyuk
{
    public static class CartService
    {
        public static Dictionary<int, int> Items { get; private set; }
            = new Dictionary<int, int>();

        public static int GetQuantity(int productId)
        {
            int quantity;

            return Items.TryGetValue(productId, out quantity)
                ? quantity
                : 0;
        }

        public static void Add(int productId, int stock)
        {
            int current = GetQuantity(productId);

            if (current < stock)
                Items[productId] = current + 1;
        }

        public static void SetQuantity(int productId, int quantity)
        {
            if (quantity <= 0)
                Items.Remove(productId);
            else
                Items[productId] = quantity;
        }

        public static void Remove(int productId)
        {
            Items.Remove(productId);
        }

        public static void Clear()
        {
            Items.Clear();
        }
    }
}
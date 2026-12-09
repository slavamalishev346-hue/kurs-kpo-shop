using System;
using System.Windows;
using Shop.Interfaces.DTO;

namespace Shop.Views
{
    public partial class WriteOffWindow : Window
    {
        private readonly SupplyItemDto _batch;

        public int Quantity { get; private set; }
        public string Reason { get; private set; }
        public DateTime Date { get; private set; }

        public WriteOffWindow(SupplyItemDto batch)
        {
            InitializeComponent();

            _batch = batch;

            tbProduct.Text = batch.ProductName;
            tbArticle.Text = "Артикул: " + batch.Article;
            tbRemain.Text = "Остаток: " + batch.QuantityRemain + " шт";
            tbExpiry.Text = "Срок годности: " +
                (batch.ExpiryDate.HasValue ? batch.ExpiryDate.Value.ToString("dd.MM.yyyy") : "—");

            txtQuantity.Text = batch.QuantityRemain.ToString();

            cmbReason.Items.Add("Просрочка");
            cmbReason.Items.Add("Повреждение");
            cmbReason.Items.Add("Недостача");
            cmbReason.Items.Add("Другое");
            cmbReason.SelectedIndex = 0;

            dpDate.SelectedDate = DateTime.Today;
        }

        private void Save_Click(object sender, RoutedEventArgs e)
        {
            if (!int.TryParse(txtQuantity.Text, out int quantity) || quantity <= 0)
            {
                MessageBox.Show("Введите корректное количество (больше 0).", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            if (quantity > _batch.QuantityRemain)
            {
                MessageBox.Show($"Нельзя списать больше остатка ({_batch.QuantityRemain} шт).", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            string reason = cmbReason.Text?.Trim();
            if (string.IsNullOrWhiteSpace(reason))
            {
                MessageBox.Show("Укажите причину списания.", "Ошибка",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            Quantity = quantity;
            Reason = reason;
            Date = dpDate.SelectedDate ?? DateTime.Today;

            DialogResult = true;
            Close();
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            DialogResult = false;
            Close();
        }
    }
}

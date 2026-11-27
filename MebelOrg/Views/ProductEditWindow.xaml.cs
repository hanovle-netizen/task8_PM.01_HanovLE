using System.Globalization;
using System.IO;
using System.Windows;
using MebelOrg.Data;
using Microsoft.Win32;

namespace MebelOrg.Views;

public partial class ProductEditWindow : Window
{
    private readonly string? editedArticle;
    private string? oldPhotoFile;
    private string? newPhotoSource;
    private bool isPhotoReset;

    // article == null: добавление нового товара, иначе редактирование существующего
    public ProductEditWindow(string? article)
    {
        InitializeComponent();
        editedArticle = article;

        bool isNew = article == null;
        Title = isNew ? "МебельОрг — Добавление товара" : "МебельОрг — Редактирование товара";
        HeaderTextBlock.Text = isNew ? "Добавление товара" : "Редактирование товара";

        // Артикул — ключ товара: у существующего товара он только для чтения
        DeleteButton.Visibility = isNew ? Visibility.Collapsed : Visibility.Visible;
        ArticleTextBox.IsReadOnly = !isNew;
        if (!isNew)
        {
            ArticleTextBox.Background = System.Windows.Media.Brushes.WhiteSmoke;
        }

        Loaded += (_, _) => LoadData();
    }

    public bool IsChanged { get; private set; }

    private void LoadData()
    {
        try
        {
            using MebelOrgContext context = new MebelOrgContext();
            CategoryComboBox.ItemsSource = context.Categories.OrderBy(item => item.CategoryName).ToList();
            ManufacturerComboBox.ItemsSource = context.Manufacturers.OrderBy(item => item.ManufacturerName).ToList();
            SupplierComboBox.ItemsSource = context.Suppliers.OrderBy(item => item.SupplierName).ToList();
            UnitComboBox.ItemsSource = context.Units.OrderBy(item => item.UnitName).ToList();

            if (editedArticle == null)
            {
                StockTextBox.Text = "0";
                DiscountTextBox.Text = "0";
                UpdatePhotoPreview();
                return;
            }

            Product? product = context.Products.FirstOrDefault(item => item.Article == editedArticle);
            if (product == null)
            {
                ShowError("Товар не найден: возможно, его уже удалил другой пользователь. Список товаров будет обновлён.",
                    "Товар не найден");
                IsChanged = true;
                Close();
                return;
            }

            ArticleTextBox.Text = product.Article;
            NameTextBox.Text = product.ProductName;
            DescriptionTextBox.Text = product.Description ?? "";
            PriceTextBox.Text = product.Price.ToString("0.00", CultureInfo.CurrentCulture);
            StockTextBox.Text = product.Stock.ToString();
            DiscountTextBox.Text = product.Discount.ToString();
            SelectBy(CategoryComboBox, (Category item) => item.CategoryId == product.CategoryId);
            SelectBy(ManufacturerComboBox, (Manufacturer item) => item.ManufacturerId == product.ManufacturerId);
            SelectBy(SupplierComboBox, (Supplier item) => item.SupplierId == product.SupplierId);
            SelectBy(UnitComboBox, (Unit item) => item.UnitId == product.UnitId);
            oldPhotoFile = product.Photo;
            UpdatePhotoPreview();
        }
        catch (Exception exception)
        {
            ShowError("Не удалось загрузить данные товара из базы данных. Проверьте подключение к серверу.\n\n"
                + exception.Message, "Ошибка загрузки данных");
            Close();
        }
    }

    private static void SelectBy<T>(System.Windows.Controls.ComboBox comboBox, Func<T, bool> match)
    {
        comboBox.SelectedItem = ((IEnumerable<T>)comboBox.ItemsSource).FirstOrDefault(match);
    }

    // Предпросмотр: выбранный файл, иначе текущее фото товара (если его не сбросили), иначе заглушка
    private void UpdatePhotoPreview()
    {
        if (newPhotoSource != null)
        {
            PhotoImage.Source = PhotoStorage.LoadFromFile(newPhotoSource);
            PhotoStateTextBlock.Text = "Новое фото: " + Path.GetFileName(newPhotoSource) + " (сохранится по кнопке «Сохранить»)";
        }
        else if (!isPhotoReset && !string.IsNullOrWhiteSpace(oldPhotoFile))
        {
            PhotoImage.Source = PhotoStorage.Load(oldPhotoFile);
            PhotoStateTextBlock.Text = "Текущее фото: " + oldPhotoFile;
        }
        else
        {
            PhotoImage.Source = PhotoStorage.Placeholder();
            PhotoStateTextBlock.Text = isPhotoReset
                ? "Фото будет удалено при сохранении, вместо него — заглушка"
                : "Фото не выбрано, показывается заглушка";
        }

        ResetPhotoButton.IsEnabled = newPhotoSource != null || (!isPhotoReset && !string.IsNullOrWhiteSpace(oldPhotoFile));
    }

    private void ChoosePhotoButton_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialog = new OpenFileDialog
        {
            Title = "Выбор фото товара",
            InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            Filter = "Изображения (*.jpg;*.jpeg;*.png;*.bmp)|*.jpg;*.jpeg;*.png;*.bmp"
        };
        if (dialog.ShowDialog(this) != true)
        {
            return;
        }

        string? previous = newPhotoSource;
        try
        {
            newPhotoSource = dialog.FileName;
            UpdatePhotoPreview();
        }
        catch (UnauthorizedAccessException)
        {
            newPhotoSource = previous;
            UpdatePhotoPreview();
            ShowError("Нет доступа к выбранному файлу. Выберите другой файл.", "Нет доступа");
        }
        catch (Exception)
        {
            newPhotoSource = previous;
            UpdatePhotoPreview();
            ShowError("Выбранный файл не удалось открыть как изображение. Выберите файл JPG, PNG или BMP.",
                "Неверный файл");
        }
    }

    private void ResetPhotoButton_Click(object sender, RoutedEventArgs e)
    {
        newPhotoSource = null;
        isPhotoReset = !string.IsNullOrWhiteSpace(oldPhotoFile);
        UpdatePhotoPreview();
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        string? errors = Validate(out decimal price, out int stock, out byte discount);
        if (errors != null)
        {
            MessageBox.Show("Товар не сохранён. Исправьте ошибки:\n\n" + errors,
                "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        string article = ArticleTextBox.Text.Trim();

        // 1. Новое фото готовится во временный файл: основной файл пока не трогаем
        string? tempPath = null;
        if (newPhotoSource != null)
        {
            try
            {
                tempPath = PhotoStorage.PrepareTemp(newPhotoSource);
            }
            catch (UnauthorizedAccessException)
            {
                ShowError("Нет прав на запись в папку Images приложения. Запустите приложение из папки, "
                    + "куда разрешена запись, или сохраните товар без нового фото.", "Нет доступа к папке");
                return;
            }
            catch (Exception exception)
            {
                ShowError("Не удалось подготовить фото: " + exception.Message, "Ошибка фото");
                return;
            }
        }

        string? newPhotoFile = null;
        PhotoReplacement? replacement = null;
        try
        {
            using MebelOrgContext context = new MebelOrgContext();
            Product? product;
            if (editedArticle == null)
            {
                if (context.Products.Any(item => item.Article == article))
                {
                    PhotoStorage.DeleteQuietly(tempPath);
                    MessageBox.Show($"Товар с артикулом «{article}» уже есть. Укажите другой артикул.",
                        "Ошибка ввода данных", MessageBoxButton.OK, MessageBoxImage.Warning);
                    return;
                }

                product = new Product { Article = article };
                context.Products.Add(product);
            }
            else
            {
                product = context.Products.FirstOrDefault(item => item.Article == editedArticle);
                if (product == null)
                {
                    PhotoStorage.DeleteQuietly(tempPath);
                    ShowError("Товар не найден: возможно, его уже удалили. Закройте окно и обновите список.",
                        "Товар не найден");
                    return;
                }
            }

            product.ProductName = NameTextBox.Text.Trim();
            string description = DescriptionTextBox.Text.Trim();
            product.Description = description.Length == 0 ? null : description;
            product.CategoryId = ((Category)CategoryComboBox.SelectedItem).CategoryId;
            product.ManufacturerId = ((Manufacturer)ManufacturerComboBox.SelectedItem).ManufacturerId;
            product.SupplierId = ((Supplier)SupplierComboBox.SelectedItem).SupplierId;
            product.UnitId = ((Unit)UnitComboBox.SelectedItem).UnitId;
            product.Price = price;
            product.Stock = stock;
            product.Discount = discount;

            // 2. Временный файл встаёт на место основного, прежний файл с тем же именем уходит в резервную копию
            if (tempPath != null)
            {
                newPhotoFile = PhotoStorage.FileNameFor(article);
                replacement = PhotoStorage.Replace(tempPath, newPhotoFile);
                tempPath = null;
                product.Photo = newPhotoFile;
            }
            else if (isPhotoReset)
            {
                product.Photo = null;
            }

            // 3. Запись в БД
            context.SaveChanges();
        }
        catch (Exception exception) when (exception is UnauthorizedAccessException or IOException)
        {
            replacement?.Rollback();
            PhotoStorage.DeleteQuietly(tempPath);
            ShowError("Не удалось записать файл фото в папку Images: файл занят другой программой или нет прав "
                + "на запись. Товар не сохранён.\n\n" + exception.Message, "Ошибка доступа к файлу");
            return;
        }
        catch (Exception exception)
        {
            // Запись в БД не прошла: возвращаем прежний файл фото
            replacement?.Rollback();
            PhotoStorage.DeleteQuietly(tempPath);
            ShowError("Не удалось сохранить товар в базе данных. Проверьте подключение к серверу и повторите попытку.\n\n"
                + exception.GetBaseException().Message, "Ошибка сохранения");
            return;
        }

        replacement?.Complete();

        // 4. Старый файл удаляем, только если он больше не используется
        bool oldFileUnused = !string.IsNullOrWhiteSpace(oldPhotoFile)
            && (isPhotoReset && newPhotoFile == null
                || newPhotoFile != null && !string.Equals(oldPhotoFile, newPhotoFile, StringComparison.OrdinalIgnoreCase));
        string? deleteError = oldFileUnused ? PhotoStorage.TryDelete(oldPhotoFile) : null;

        IsChanged = true;
        MessageBox.Show(deleteError == null ? "Товар сохранён." : "Товар сохранён, но старое фото не удалено.\n" + deleteError,
            "Сохранение", MessageBoxButton.OK,
            deleteError == null ? MessageBoxImage.Information : MessageBoxImage.Warning);
        Close();
    }

    private string? Validate(out decimal price, out int stock, out byte discount)
    {
        List<string> errors = new List<string>();

        string article = ArticleTextBox.Text.Trim();
        if (article.Length == 0)
        {
            errors.Add("• Укажите артикул товара.");
        }
        else if (article.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 || article.Contains(' '))
        {
            errors.Add("• Артикул может содержать только буквы и цифры, без пробелов и знаков \\ / : * ? \" < > |.");
        }

        if (NameTextBox.Text.Trim().Length == 0)
        {
            errors.Add("• Укажите наименование товара.");
        }

        if (CategoryComboBox.SelectedItem == null)
        {
            errors.Add("• Выберите категорию товара из списка.");
        }

        if (ManufacturerComboBox.SelectedItem == null)
        {
            errors.Add("• Выберите производителя из списка.");
        }

        if (SupplierComboBox.SelectedItem == null)
        {
            errors.Add("• Выберите поставщика из списка.");
        }

        if (UnitComboBox.SelectedItem == null)
        {
            errors.Add("• Выберите единицу измерения из списка.");
        }

        // Принимаем и запятую, и точку как разделитель копеек
        string priceText = PriceTextBox.Text.Trim().Replace(',', '.');
        if (!decimal.TryParse(priceText, NumberStyles.Number, CultureInfo.InvariantCulture, out price)
            || price < 0 || price > 99_999_999.99m || decimal.Round(price, 2) != price)
        {
            errors.Add("• Цена должна быть числом не меньше 0, не более двух знаков после запятой (например, 1500,50).");
        }

        if (!int.TryParse(StockTextBox.Text.Trim(), out stock) || stock < 0)
        {
            errors.Add("• Количество на складе должно быть целым числом не меньше 0.");
        }

        if (!byte.TryParse(DiscountTextBox.Text.Trim(), out discount) || discount > 100)
        {
            errors.Add("• Скидка должна быть целым числом от 0 до 100.");
        }

        return errors.Count == 0 ? null : string.Join("\n", errors);
    }

    private void DeleteButton_Click(object sender, RoutedEventArgs e)
    {
        try
        {
            using MebelOrgContext context = new MebelOrgContext();
            if (context.OrderItems.Any(item => item.Article == editedArticle))
            {
                MessageBox.Show("Этот товар есть в заказах, поэтому удалить его нельзя. "
                    + "Можно установить количество на складе равным 0.",
                    "Удаление запрещено", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult answer = MessageBox.Show(
                $"Удалить товар «{NameTextBox.Text}» (артикул {editedArticle})? Это действие нельзя отменить.",
                "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning, MessageBoxResult.No);
            if (answer != MessageBoxResult.Yes)
            {
                return;
            }

            Product? product = context.Products.FirstOrDefault(item => item.Article == editedArticle);
            if (product != null)
            {
                context.Products.Remove(product);
                context.SaveChanges();
            }
        }
        catch (Exception exception)
        {
            ShowError("Не удалось удалить товар. Проверьте подключение к серверу и повторите попытку.\n\n"
                + exception.GetBaseException().Message, "Ошибка удаления");
            return;
        }

        // Товар удалён из БД — его фото больше не нужно
        string? deleteError = PhotoStorage.TryDelete(oldPhotoFile);
        IsChanged = true;
        MessageBox.Show(deleteError == null ? "Товар удалён." : "Товар удалён, но файл фото не удалён.\n" + deleteError,
            "Удаление", MessageBoxButton.OK,
            deleteError == null ? MessageBoxImage.Information : MessageBoxImage.Warning);
        Close();
    }

    private void BackButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }

    private void ShowError(string message, string caption)
    {
        MessageBox.Show(message, caption, MessageBoxButton.OK, MessageBoxImage.Error);
    }
}

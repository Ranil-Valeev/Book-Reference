using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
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
using Справочник_Книг.model;
using static Справочник_Книг.User_Pages.User_Window;


namespace Справочник_Книг.User_Pages
{
    /// <summary>
    /// Логика взаимодействия для BookDetails.xaml
    /// </summary>
    public partial class BookDetails : Page
    {
        private readonly Справочник_книгEntities _context = Справочник_книгEntities.GetContext();
        private readonly int _bookId;

        public BookDetails(int bookId)
        {
            InitializeComponent();
            _bookId = bookId;
            LoadBook();
        }

        private void LoadBook()
        {
            var book = _context.Книги.FirstOrDefault(b => b.ID_Книги == _bookId);
            if (book == null) return;

            // Основные данные книги
            BookTitle.Text = book.Название ?? "Без названия";
            BookYear.Text = $"Год издания: {book.Год_Издания?.ToString() ?? "Неизвестен"}";
            Bookhistory.Text = book.Описание;

            // Жанр
            string genreName = book?.Жанры?.Название ?? "Неизвестен";
            BookGenre.Text = $"Жанр: {genreName}";

            // Средняя оценка
            var ratings = _context.Оценки.Where(r => r.ID_Книги == _bookId && r.Оценка != null).Select(r => (double)r.Оценка).ToList();
            if (ratings.Any())
                BookRating.Text = $"Средняя оценка: {ratings.Average():F1} из 5 ({ratings.Count} шт.)";
            else
                BookRating.Text = "Нет оценок";

            // Отзывы
            var reviews = (from r in _context.Оценки
                           join u in _context.Пользователи on r.ID_Пользователя equals u.ID_Пользователя
                           where r.ID_Книги == _bookId
                           orderby r.Дата descending
                           select new
                           {
                               Пользователь = u.Логин,
                               Оценка = r.Оценка,
                               Комментарий = r.Комментарий,
                               Дата = r.Дата
                           }).ToList();
            ReviewsList.ItemsSource = reviews;

            // Фото книги
            if (!string.IsNullOrEmpty(book.Image))
            {
                try
                {
                    string path = Directory.GetCurrentDirectory() + @"\Images\" + book.Image.Trim();
                    if (File.Exists(path))
                    {
                        BitmapImage bitmap = new BitmapImage();
                        bitmap.BeginInit();
                        bitmap.UriSource = new Uri(path, UriKind.Absolute);
                        bitmap.CacheOption = BitmapCacheOption.OnLoad;
                        bitmap.EndInit();
                        Image.Source = bitmap;
                    }
                }
                catch
                {
                    Image.Source = null; // заглушка
                }
            }
        }

        private void ADD_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                int userId = Client.Id;
                int bookId = _bookId;

                var existing = _context.Прочитанные_Книги
                    .FirstOrDefault(p => p.ID_Пользователя == userId && p.ID_Книги == bookId);

                if (existing != null)
                {
                    MessageBox.Show("Эта книга уже есть в списке прочитанных.", "Информация", MessageBoxButton.OK, MessageBoxImage.Information);
                    return;
                }

                var newEntry = new Прочитанные_Книги
                {
                    ID_Пользователя = userId,
                    ID_Книги = bookId,
                    Дата_Прочтения = DateTime.Now
                };

                _context.Прочитанные_Книги.Add(newEntry);
                _context.SaveChanges();

                MessageBox.Show("Книга добавлена в список прочитанных!", "Успех", MessageBoxButton.OK, MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Ошибка при добавлении книги: {ex.Message}", "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}

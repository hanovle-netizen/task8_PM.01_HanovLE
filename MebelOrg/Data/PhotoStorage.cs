using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace MebelOrg.Data;

// Фото товаров лежат в папке Images рядом с exe. В БД хранится только имя файла (относительный путь),
// поэтому приложение можно переносить в любую папку
public static class PhotoStorage
{
    public const int MaxWidth = 300;
    public const int MaxHeight = 200;

    public static string Folder => Path.Combine(AppContext.BaseDirectory, "Images");

    public static string FullPath(string fileName) => Path.Combine(Folder, fileName);

    public static ImageSource Load(string? fileName)
    {
        if (!string.IsNullOrWhiteSpace(fileName))
        {
            string path = FullPath(fileName);
            if (File.Exists(path))
            {
                try
                {
                    return LoadFromFile(path);
                }
                catch (Exception)
                {
                    // Битый или занятый файл: показываем заглушку, список товаров не должен падать
                }
            }
        }

        return Placeholder();
    }

    public static ImageSource Placeholder()
    {
        return new BitmapImage(new Uri("pack://application:,,,/Resources/picture.png"));
    }

    // Файл читается в память целиком, файловый поток закрывается сразу (ReadAllBytes).
    // Картинка декодируется из MemoryStream, поэтому файл не остаётся занятым
    // и его можно перезаписать или удалить, пока фото показано на экране
    public static BitmapImage LoadFromFile(string path)
    {
        byte[] bytes = File.ReadAllBytes(path);
        using MemoryStream stream = new MemoryStream(bytes);
        BitmapImage image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.CreateOptions = BitmapCreateOptions.IgnoreColorProfile;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    public static string FileNameFor(string article) => article + ".jpg";

    // Уменьшает выбранную картинку до 300×200 с сохранением пропорций и пишет её во временный файл
    // в папке Images. Основной файл в этот момент не трогается
    public static string PrepareTemp(string sourcePath)
    {
        BitmapImage source = LoadFromFile(sourcePath);
        double scale = Math.Min(1.0, Math.Min((double)MaxWidth / source.PixelWidth, (double)MaxHeight / source.PixelHeight));
        BitmapSource resized = scale < 1.0
            ? new TransformedBitmap(source, new ScaleTransform(scale, scale))
            : source;

        Directory.CreateDirectory(Folder);
        string tempPath = Path.Combine(Folder, $"~{Guid.NewGuid():N}.tmp");

        JpegBitmapEncoder encoder = new JpegBitmapEncoder { QualityLevel = 90 };
        encoder.Frames.Add(BitmapFrame.Create(resized));
        using (FileStream stream = new FileStream(tempPath, FileMode.CreateNew, FileAccess.Write))
        {
            encoder.Save(stream);
        }

        return tempPath;
    }

    // Ставит временный файл на место основного. Если файл с таким именем уже был, он сохраняется
    // в резервную копию: при ошибке записи в БД его можно вернуть (Rollback)
    public static PhotoReplacement Replace(string tempPath, string fileName)
    {
        string target = FullPath(fileName);
        string? backup = null;
        if (File.Exists(target))
        {
            backup = target + ".bak";
            File.Copy(target, backup, overwrite: true);
        }

        File.Move(tempPath, target, overwrite: true);
        return new PhotoReplacement(target, backup);
    }

    // Удаление файла фото. Возвращает текст ошибки, если файл занят или нет прав
    public static string? TryDelete(string? fileName)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            return null;
        }

        try
        {
            string path = FullPath(fileName);
            if (File.Exists(path))
            {
                File.Delete(path);
            }

            return null;
        }
        catch (UnauthorizedAccessException)
        {
            return $"Нет прав на удаление файла «{fileName}» в папке Images.";
        }
        catch (IOException exception)
        {
            return $"Файл «{fileName}» занят другой программой и не удалён: {exception.Message}";
        }
    }

    public static void DeleteQuietly(string? path)
    {
        try
        {
            if (path != null && File.Exists(path))
            {
                File.Delete(path);
            }
        }
        catch (Exception)
        {
            // Временный файл не критичен
        }
    }
}

public sealed class PhotoReplacement
{
    private readonly string target;
    private readonly string? backup;

    public PhotoReplacement(string target, string? backup)
    {
        this.target = target;
        this.backup = backup;
    }

    // БД сохранена: резервная копия больше не нужна
    public void Complete()
    {
        PhotoStorage.DeleteQuietly(backup);
    }

    // БД не сохранилась: возвращаем прежний файл или убираем новый
    public void Rollback()
    {
        try
        {
            if (backup != null)
            {
                File.Move(backup, target, overwrite: true);
            }
            else
            {
                PhotoStorage.DeleteQuietly(target);
            }
        }
        catch (Exception)
        {
            // Откат файла не удался: данные в БД не изменились, приложение продолжает работу
        }
    }
}

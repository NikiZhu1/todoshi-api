using BusinessLogic.Services.Interfaces;
using DataAccess.Models;
using DataAccess.Repositories.Interfaces;
using System.Security.Cryptography;
using System.Text;

namespace BusinessLogic.Services;

internal class UserCalendarService(IUserCalendarRepository userCalendarRepository) : IUserCalendarService
{
    private const string IcsFormat = "ics";
    private const string GoogleFormat = "google";
    private const string EncryptionKeyName = "USER_CALENDAR_ICS_KEY";

    public async Task<UserCalendar> AddAsync(UserCalendar userCalendar)
    {
        //Шифруем ссылку перед записью
        PrepareForWrite(userCalendar);
        //Записываем календарь с зашифрованной ссылкой
        await userCalendarRepository.AddAsync(userCalendar);

        return PrepareForRead(userCalendar);
    }

    public async Task<bool> UpdateAsync(UserCalendar userCalendar)
    {
        var existingCalendar = await userCalendarRepository.GetByIdAsync(userCalendar.UserCalendarId);
        if (existingCalendar == null)
            return false;

        // Копируем значения из пришедшего экземпляра в существующий
        existingCalendar.Title = userCalendar.Title;
        existingCalendar.Link = userCalendar.Link;
        existingCalendar.Format = userCalendar.Format;

        PrepareForWrite(existingCalendar);
        await userCalendarRepository.UpdateAsync(existingCalendar);
        return true;
    }

    public async Task<bool> DeleteAsync(int id)
    {
        var existingCalendar = await userCalendarRepository.GetByIdAsync(id);
        if (existingCalendar == null)
            return false;

        await userCalendarRepository.DeleteAsync(id);
        return true;
    }

    public async Task<UserCalendar?> GetByIdAsync(int id)
    {
        var calendar = await userCalendarRepository.GetByIdAsync(id);
        if (calendar == null)
            return null;

        return PrepareForRead(calendar);
    }

    public async Task<UserCalendar?> GetByIdWithActualLinkAsync(int id)
    {
        var calendar = await userCalendarRepository.GetByIdAsync(id);
        if (calendar == null)
            return null;

        return PrepareForRead(calendar);
    }

    public async Task<IEnumerable<UserCalendar>> GetByUserIdAsync(int userId)
    {
        var calendars = await userCalendarRepository.GetByUserIdAsync(userId);
        return calendars.Select(PrepareForRead).ToList();
    }

    private static UserCalendar PrepareForRead(UserCalendar userCalendar)
    {
        var safeCopy = new UserCalendar
        {
            UserCalendarId = userCalendar.UserCalendarId,
            UserId = userCalendar.UserId,
            Title = userCalendar.Title,
            Format = userCalendar.Format,
            Link = userCalendar.Link
        };

        if (string.Equals(safeCopy.Format, IcsFormat, StringComparison.OrdinalIgnoreCase))
            safeCopy.Link = TryDecrypt(safeCopy.Link);

        return safeCopy;
    }

    //Шифруем ical ссылку 
    private void PrepareForWrite(UserCalendar userCalendar)
    {
        userCalendar.Format = NormalizeFormat(userCalendar.Format);

        if (string.Equals(userCalendar.Format, IcsFormat, StringComparison.OrdinalIgnoreCase))
            userCalendar.Link = Encrypt(userCalendar.Link);
    }

    private static string NormalizeFormat(string format)
    {
        if (string.IsNullOrWhiteSpace(format))
            throw new ArgumentException("Format is required.");

        var normalized = format.Trim().ToLowerInvariant();
        if (normalized != IcsFormat && normalized != GoogleFormat)
            throw new ArgumentException("Format must be either 'ics' or 'google'.");

        return normalized;
    }

    private static string TryDecrypt(string payload)
    {
        if (string.IsNullOrWhiteSpace(payload))
            return payload;

        try
        {
            return Decrypt(payload);
        }
        catch (FormatException)
        {
            return payload;
        }
        catch (CryptographicException)
        {
            return payload;
        }
    }

    private string Encrypt(string plainText)
    {
        if (string.IsNullOrWhiteSpace(plainText))
            return plainText;

        using var aes = Aes.Create();
        aes.Key = BuildAesKey();
        aes.GenerateIV();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        using var encryptor = aes.CreateEncryptor();
        var cipherBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var result = new byte[aes.IV.Length + cipherBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, result, 0, aes.IV.Length);
        Buffer.BlockCopy(cipherBytes, 0, result, aes.IV.Length, cipherBytes.Length);

        return Convert.ToBase64String(result);
    }

    private static string Decrypt(string cipherPayload)
    {
        var fullCipher = Convert.FromBase64String(cipherPayload);
        if (fullCipher.Length <= 16)
            throw new FormatException("Invalid cipher payload.");

        using var aes = Aes.Create();
        aes.Key = BuildAesKey();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        var iv = new byte[16];
        var cipher = new byte[fullCipher.Length - iv.Length];
        Buffer.BlockCopy(fullCipher, 0, iv, 0, iv.Length);
        Buffer.BlockCopy(fullCipher, iv.Length, cipher, 0, cipher.Length);
        aes.IV = iv;

        using var decryptor = aes.CreateDecryptor();
        var plainBytes = decryptor.TransformFinalBlock(cipher, 0, cipher.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }

    private static byte[] BuildAesKey()
    {
        var source = Environment.GetEnvironmentVariable(EncryptionKeyName);
        if (string.IsNullOrWhiteSpace(source))
            throw new InvalidOperationException($"Environment variable '{EncryptionKeyName}' is not configured.");

        return SHA256.HashData(Encoding.UTF8.GetBytes(source));
    }
}

using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Station;

static class CatalogTrial
{
    internal const string Cabinet = "https://azs.168-222-140-255.sslip.io";
    internal static async Task Send(string json, string code, bool demo = false)
    {
        code = code.Trim().ToLowerInvariant();
        if (code.Length != 20 || !code.All(Uri.IsHexDigit))
            throw new InvalidDataException("Нужен одноразовый код из 20 символов из раздела «Тестовая отправка».");
        var bytes = Encoding.UTF8.GetBytes(json);
        if (bytes.Length > 8 * 1024 * 1024)
            throw new InvalidDataException("Выгрузка больше 8 МиБ. Пакет не отправлен.");
        using var client = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            { Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = 16384 };
        using var req = new HttpRequestMessage(HttpMethod.Put, Cabinet + "/v1/catalog-trial");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", code);
        if (demo) req.Headers.Add("X-Trial-Sample", "1");
        req.Content = new ByteArrayContent(bytes);
        req.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        using var res = await client.SendAsync(req);
        if (res.StatusCode != HttpStatusCode.OK)
            throw new InvalidDataException((int)res.StatusCode switch {
                401 => "Код неверен, уже использован или истёк. Получите новый код.",
                413 => "Размер пакета превышает лимит сервера.",
                422 => "Сервер отклонил структуру данных магазина. Проверьте таблицы и точность чисел.",
                429 => "Слишком много попыток. Повторите через минуту.",
                _ => $"Сервер вернул код {(int)res.StatusCode}. Получение не подтверждено."
            });
        using var reply = JsonDocument.Parse(await res.Content.ReadAsByteArrayAsync());
        var root = reply.RootElement;
        if (!root.GetProperty("trial").GetBoolean() ||
            root.GetProperty("digest").GetString() != Convert.ToHexStringLower(SHA256.HashData(bytes)))
            throw new InvalidDataException("Ответ сервера не соответствует отправленному пакету.");
        var result = root.GetProperty("result");
        int Count(string key) => result.GetProperty(key).GetInt32();
        Console.WriteLine(demo ? "Проверка на примере завершена." : "Тестовая отправка подтверждена сервером.");
        Console.WriteLine($"Карточек {Count("items")}, кодов {Count("codes")}, цен {Count("prices")}, складов {Count("warehouses")}.");
        Console.WriteLine($"Строк rgItemRests {Count("rests")}, rgItemRestsChange {Count("changes")}.");
        Console.WriteLine("Рабочий каталог и остатки не изменены. Итоги доступны в настройках кабинета.");
        if (Count("items")==0 || Count("prices")==0 || Count("rests")+Count("changes")==0)
            Console.WriteLine("Внимание! Есть пустые разделы. Сверьте результат до установки службы.");
    }
}

using System.Globalization;
using System.Reflection;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using RobotArm.Simulation;

namespace RobotArm.Api.Controllers;

/// <summary>
/// Parametre dosyası yüklemede sunucu denetimi (WEB.S.8; kılavuz Tablo 6 adım 6, 7.7). Sorumlu: Yavuz Selim.
/// <para>
/// Sayfa yüklenen dosyanın içeriğini olduğu gibi gönderir ve dosyayı kendisi hiç yorumlamaz: dosyayı okumak, eksik alanı
/// varsayılanla doldurmak, bilinmeyen alanı atmak ve kuralları denetlemek sunucunun işidir. Geçerliyse sayfa panele
/// sunucunun döndürdüğü ayarları koyar; böylece panelde görünen, sunucunun anladığıyla aynıdır.
/// </para>
/// </summary>
[ApiController]
[Route("api/simulation")]
public sealed class ParametersController(IOptions<Microsoft.AspNetCore.Mvc.JsonOptions> json)
    : Microsoft.AspNetCore.Mvc.ControllerBase
{
    /// <summary>
    /// Gövdedeki RobotArmParameters'ı okur ve Problems() ile denetler; koşu başlatmaz.
    /// Geçerliyse 200 + okunan (eksik alanları varsayılanla dolmuş, bilinmeyen alanları atılmış) parametreler; kurala
    /// uymuyorsa 400 + mesaj listesi; JSON okunamıyorsa da 400 + hangi alanda ne beklendiğini söyleyen mesaj.
    /// Dosyadaki bilinmeyen alanlar (ör. parametre dosyasının "fileFormat", "fileVersion", "savedAt" alanları ya da eski
    /// dosyalardaki "speedFactor") yok sayılır.
    /// </summary>
    [HttpPost("validate")]
    public async Task<IActionResult> Validate()
    {
        string body;
        using (var reader = new StreamReader(Request.Body, Encoding.UTF8))
            body = await reader.ReadToEndAsync(HttpContext.RequestAborted);

        var (parameters, unreadable) = ParameterReader.Read(body, json.Value.JsonSerializerOptions);
        if (parameters is null) return BadRequest(unreadable);

        List<string> problems;
        try
        {
            problems = parameters.Problems();
        }
        catch (Exception ex)
        {
            // Kurallardaki bir hata kullanıcının hatası değildir: 500, ama gövde yine mesaj listesi (sözleşme 3).
            return StatusCode(StatusCodes.Status500InternalServerError,
                new List<string> { $"sunucu: ayarlar denetlenirken beklenmeyen bir hata oluştu ({ex.GetType().Name}: {ex.Message})." });
        }
        return problems.Count > 0 ? BadRequest(problems) : Ok(parameters);
    }
}

/// <summary>
/// Gövdeyi RobotArmParameters olarak okur. Okunamazsa nedeni "alanAdı: Türkçe açıklama" biçiminde döner: sözdizimi
/// hatasında satır ve sütun, tür uyuşmazlığında alanın adı, beklenen tür ve dosyada bulunan değer.
/// </summary>
public static class ParameterReader
{
    /// <summary>Okunan parametreler ya da (okunamadıysa) mesaj listesi.</summary>
    public static (RobotArmParameters? Parameters, List<string> Problems) Read(string body, JsonSerializerOptions options)
    {
        if (string.IsNullOrWhiteSpace(body))
            return (null, ["gövde: boş; parametre dosyasının içeriği (bir JSON nesnesi) bekleniyordu."]);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(body);
        }
        catch (JsonException ex)
        {
            return (null, [$"gövde: geçerli bir JSON değil ({Where(ex)}); eksik ya da fazla virgül, tırnak veya parantez olabilir."]);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Object)
                return (null, [$"gövde: bir JSON nesnesi ({{ … }}) bekleniyordu, {Found(document.RootElement)} bulundu."]);
            try
            {
                var parameters = JsonSerializer.Deserialize<RobotArmParameters>(body, options);
                return parameters is null
                    ? (null, ["gövde: bir JSON nesnesi ({ … }) bekleniyordu, null bulundu."])
                    : (parameters, []);
            }
            catch (JsonException ex)
            {
                return (null, [Mismatch(ex, document.RootElement)]);
            }
        }
    }

    // Tür uyuşmazlığı: "stepS: bir sayı bekleniyordu, metin "abc" bulundu (satır 3, sütun 12)."
    private static string Mismatch(JsonException ex, JsonElement root)
    {
        List<object> path = Segments(ex.Path);
        string field = Field(path);
        Type? expected = TypeAt(path);
        JsonElement? found = ElementAt(root, path);
        string what = expected is null ? "başka bir değer" : Expected(expected);
        string got = found is { } element ? $", {Found(element)} bulundu" : "";
        return $"{(field.Length == 0 ? "gövde" : field)}: {what} bekleniyordu{got} ({Where(ex)}).";
    }

    private static string Where(JsonException ex) =>
        ex.LineNumber is { } line
            ? $"satır {line + 1}, sütun {(ex.BytePositionInLine ?? 0) + 1}"
            : "konumu bilinmiyor";

    // "$.taskSettings.circle.radiusM" → ["taskSettings", "circle", "radiusM"]; "$.q0Rad[2]" → ["q0Rad", 2].
    private static List<object> Segments(string? path)
    {
        var segments = new List<object>();
        if (string.IsNullOrEmpty(path)) return segments;
        int i = path.StartsWith('$') ? 1 : 0;
        while (i < path.Length)
        {
            if (path[i] == '.')
            {
                int end = i + 1;
                while (end < path.Length && path[end] != '.' && path[end] != '[') end++;
                segments.Add(path[(i + 1)..end]);
                i = end;
            }
            else if (path[i] == '[')
            {
                int end = path.IndexOf(']', i);
                if (end < 0) break;
                string inside = path[(i + 1)..end];
                if (inside.Length >= 2 && inside.StartsWith('\'') && inside.EndsWith('\'')) segments.Add(inside[1..^1]);
                else if (int.TryParse(inside, NumberStyles.None, CultureInfo.InvariantCulture, out int index)) segments.Add(index);
                i = end + 1;
            }
            else i++;
        }
        return segments;
    }

    // Sözleşmedeki alan adı biçimi: "taskSettings.circle.radiusM", "q0Rad[2]".
    private static string Field(List<object> path)
    {
        var text = new StringBuilder();
        foreach (object segment in path)
        {
            if (segment is int index) text.Append('[').Append(index).Append(']');
            else text.Append(text.Length == 0 ? "" : ".").Append(segment);
        }
        return text.ToString();
    }

    // Yolun gösterdiği alanın C# türü (camelCase ad, büyük/küçük harf ayırmadan).
    private static Type? TypeAt(List<object> path)
    {
        Type? type = typeof(RobotArmParameters);
        foreach (object segment in path)
        {
            if (type is null) return null;
            type = segment is int ? ElementType(type) : Property(type, (string)segment)?.PropertyType;
        }
        return type;
    }

    private static PropertyInfo? Property(Type type, string name) =>
        type.GetProperties(BindingFlags.Public | BindingFlags.Instance)
            .FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));

    private static Type? ElementType(Type type) =>
        type.IsArray ? type.GetElementType()
        : type.IsGenericType && type.GetGenericArguments() is [Type item] && typeof(System.Collections.IEnumerable).IsAssignableFrom(type) ? item
        : null;

    private static JsonElement? ElementAt(JsonElement root, List<object> path)
    {
        JsonElement current = root;
        foreach (object segment in path)
        {
            if (segment is int index)
            {
                if (current.ValueKind != JsonValueKind.Array || index >= current.GetArrayLength()) return null;
                current = current[index];
                continue;
            }
            if (current.ValueKind != JsonValueKind.Object) return null;
            bool found = false;
            foreach (JsonProperty property in current.EnumerateObject())
            {
                if (!string.Equals(property.Name, (string)segment, StringComparison.OrdinalIgnoreCase)) continue;
                current = property.Value;
                found = true;
                break;
            }
            if (!found) return null;
        }
        return current;
    }

    private static string Expected(Type type)
    {
        if (Nullable.GetUnderlyingType(type) is { } inner) return $"{Expected(inner)} ya da null";
        if (type.IsEnum)
        {
            var values = Enum.GetValues(type).Cast<object>().Select(v => Convert.ToInt32(v, CultureInfo.InvariantCulture));
            return $"bir tam sayı ({string.Join(", ", values)} değerlerinden biri)";
        }
        if (type == typeof(double) || type == typeof(float) || type == typeof(decimal)) return "bir sayı (ondalık ayırıcı nokta, ör. 0.5)";
        if (type == typeof(int) || type == typeof(long)) return "bir tam sayı";
        if (type == typeof(bool)) return "true ya da false";
        if (type == typeof(string)) return "bir metin";
        if (ElementType(type) is { } element) return $"bir dizi ([ … ], öğeleri: {Expected(element)})";
        return "bir nesne ({ … })";
    }

    private static string Found(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.String => $"metin \"{Short(element.GetString() ?? "")}\"",
        JsonValueKind.Number => $"sayı {Short(element.GetRawText())}",
        JsonValueKind.True => "true",
        JsonValueKind.False => "false",
        JsonValueKind.Null => "null",
        JsonValueKind.Array => $"{element.GetArrayLength()} öğeli bir dizi",
        JsonValueKind.Object => "bir nesne",
        _ => "tanınmayan bir değer",
    };

    private static string Short(string text) => text.Length <= 40 ? text : text[..40] + "…";
}

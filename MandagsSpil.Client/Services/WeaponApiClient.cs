using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using MandagsSpil.Shared.Contracts;

namespace MandagsSpil.Client.Services;

public sealed record ApiResult<T>(bool IsSuccess, T? Data, string? Error)
{
    public static ApiResult<T> Success(T data) => new(true, data, null);

    public static ApiResult<T> Failure(string error) => new(false, default, error);
}

/// <summary>
/// HTTP client for the weapons CRUD endpoints exposed by MandagsSpil.Api.
/// </summary>
public sealed class WeaponApiClient
{
    private const string WeaponsPath = "api/weapons";

    // The API serializes enums (NationEnum) as strings, so the client must do the same.
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly HttpClient _httpClient;

    public WeaponApiClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    public async Task<ApiResult<IReadOnlyList<WeaponDto>>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var weapons = await _httpClient.GetFromJsonAsync<List<WeaponDto>>(WeaponsPath, JsonOptions, cancellationToken);
            return ApiResult<IReadOnlyList<WeaponDto>>.Success(weapons ?? []);
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            return ApiResult<IReadOnlyList<WeaponDto>>.Failure(DescribeFailure(exception));
        }
    }

    public async Task<ApiResult<IReadOnlyList<WeaponDto>>> GetByNationAsync(
        NationEnum nation,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var weapons = await _httpClient.GetFromJsonAsync<List<WeaponDto>>(
                $"{WeaponsPath}/by-nation/{nation}", JsonOptions, cancellationToken);
            return ApiResult<IReadOnlyList<WeaponDto>>.Success(weapons ?? []);
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            return ApiResult<IReadOnlyList<WeaponDto>>.Failure(DescribeFailure(exception));
        }
    }

    /// <summary>
    /// Replaces the complete weapon list for a nation. Weapons with an id are updated,
    /// weapons without an id are created and weapons missing from the list are deleted.
    /// The API rejects the save unless the weights total <c>weapon count * 5</c>.
    /// </summary>
    public async Task<ApiResult<IReadOnlyList<WeaponDto>>> SaveNationAsync(
        NationEnum nation,
        IReadOnlyList<SaveNationWeaponItem> weapons,
        CancellationToken cancellationToken = default)
    {
        try
        {
            using var response = await _httpClient.PutAsJsonAsync(
                $"{WeaponsPath}/nation/{nation}", weapons, JsonOptions, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<IReadOnlyList<WeaponDto>>.Failure(
                    await ReadErrorAsync(response, cancellationToken));
            }

            var saved = await response.Content.ReadFromJsonAsync<List<WeaponDto>>(JsonOptions, cancellationToken);
            return ApiResult<IReadOnlyList<WeaponDto>>.Success(saved ?? []);
        }
        catch (Exception exception) when (IsRequestFailure(exception))
        {
            return ApiResult<IReadOnlyList<WeaponDto>>.Failure(DescribeFailure(exception));
        }
    }

    private static bool IsRequestFailure(Exception exception) =>
        exception is HttpRequestException or TaskCanceledException or JsonException;

    private static string DescribeFailure(Exception exception) => exception switch
    {
        TaskCanceledException => "The request to the weapons API timed out.",
        JsonException => "The weapons API returned an unexpected response.",
        _ => "Could not reach the weapons API. Is the backend running?"
    };

    private static async Task<string> ReadErrorAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        var body = await response.Content.ReadAsStringAsync(cancellationToken);

        if (!string.IsNullOrWhiteSpace(body))
        {
            return body.Trim();
        }

        return $"The weapons API returned {(int)response.StatusCode} ({response.ReasonPhrase}).";
    }
}

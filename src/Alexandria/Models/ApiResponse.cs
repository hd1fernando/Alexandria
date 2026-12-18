namespace Alexandria.Models;

/// <summary>
/// Modelo padrão para respostas da API.
/// </summary>
/// <typeparam name="T">Tipo do dado retornado.</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Indica se a requisição foi processada com sucesso.
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Dados retornados pela requisição.
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Mensagem descritiva do resultado.
    /// </summary>
    public string? Message { get; set; }

    /// <summary>
    /// Data e hora (UTC) em que a resposta foi gerada.
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

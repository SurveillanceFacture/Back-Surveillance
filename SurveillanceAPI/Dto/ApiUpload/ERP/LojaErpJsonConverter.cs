using System.Text.Json;
using System.Text.Json.Serialization;

namespace SurveillanceAPI.Dto.ApiUpload.ERP;

// O JSON do ERP traz "loja": "L01" (só o código). Aceita também o objeto {codigo, nome, cnpj, cidade, uf}.
public sealed class LojaErpJsonConverter : JsonConverter<LojaDto>
{
    public override LojaDto Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.String)
            return new LojaDto { Codigo = reader.GetString() ?? string.Empty };

        if (reader.TokenType != JsonTokenType.StartObject)
            throw new JsonException("O campo loja deve ser um texto (código da loja) ou um objeto.");

        using var documento = JsonDocument.ParseValue(ref reader);
        var raiz = documento.RootElement;
        return new LojaDto
        {
            Codigo = Texto(raiz, "codigo"),
            Nome = Texto(raiz, "nome"),
            Cnpj = Texto(raiz, "cnpj"),
            Cidade = Texto(raiz, "cidade"),
            Uf = Texto(raiz, "uf")
        };
    }

    public override void Write(Utf8JsonWriter writer, LojaDto value, JsonSerializerOptions options)
    {
        writer.WriteStartObject();
        writer.WriteString("codigo", value.Codigo);
        writer.WriteString("nome", value.Nome);
        writer.WriteString("cnpj", value.Cnpj);
        writer.WriteString("cidade", value.Cidade);
        writer.WriteString("uf", value.Uf);
        writer.WriteEndObject();
    }

    private static string Texto(JsonElement objeto, string nome) =>
        objeto.TryGetProperty(nome, out var valor) && valor.ValueKind == JsonValueKind.String
            ? valor.GetString() ?? string.Empty
            : string.Empty;
}
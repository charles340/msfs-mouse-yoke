using System.Text.Json;
using System.Text.Json.Serialization;
using MsfsMouseYoke.Core.Input;

namespace MsfsMouseYoke.Core.Settings;

/// <summary>Reads and writes bindings as text such as "Ctrl+MouseBack".</summary>
public sealed class InputBindingJsonConverter : JsonConverter<InputBinding>
{
    public override InputBinding Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
    {
        if (reader.TokenType == JsonTokenType.Null)
            return InputBinding.None;
        if (reader.TokenType != JsonTokenType.String)
            throw new JsonException("Expected a binding such as \"Ctrl+Y\" or \"MouseMiddle\".");

        string? text = reader.GetString();
        if (!InputBinding.TryParse(text, out var binding))
            throw new JsonException($"Unknown key or mouse button \"{text}\".");
        return binding;
    }

    public override void Write(Utf8JsonWriter writer, InputBinding value, JsonSerializerOptions options)
    {
        writer.WriteStringValue(value.ToString());
    }
}

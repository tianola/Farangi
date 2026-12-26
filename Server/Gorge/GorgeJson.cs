#nullable enable
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using StorybookFarm.Gorge;

namespace StorybookFarm.Server.Gorge;

/// <summary>Writes the public fields only, the way Unity does, so both sides see the same text.</summary>
public sealed class GorgeJson : IGorgeJson
{
    public static readonly GorgeJson One = new();
    private static readonly JsonSerializerOptions Options = new()
    {
        IncludeFields = true, MaxDepth = 12, DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull, // what is not there reads as nothing
        TypeInfoResolver = new DefaultJsonTypeInfoResolver { Modifiers = { FieldsOnly } }
    };

    private static void FieldsOnly(JsonTypeInfo type)
    {
        for (var i = type.Properties.Count - 1; i >= 0; i--)
            if (type.Properties[i].AttributeProvider is not FieldInfo field || field.IsNotSerialized) type.Properties.RemoveAt(i);
    }

    public string Write<T>(T value) => JsonSerializer.Serialize(value, Options);
    public T Read<T>(string text) => JsonSerializer.Deserialize<T>(text, Options) ?? throw new JsonException("Nothing in it.");
}
